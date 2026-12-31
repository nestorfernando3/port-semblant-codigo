using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using PortSemblant.Juego;
using PortSemblant.Sonido;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Auditoría de solo lectura (equipo 46) de escenas, mallas, materiales, sombras, colisionadores,
    /// prefabs de personajes e integridad de signos/sonido/idPersona.
    /// </summary>
    public static class AuditarEscenas46
    {
        static readonly string[] EscenasBuild =
        {
            "Base", "Muelle", "Mercado", "Almacenes", "Pasaje", "CiudadAlta", "BarrioViejo", "Regreso"
        };

        public static void Ejecutar()
        {
            string salida = Environment.GetEnvironmentVariable("PS_AUDITORIA_SALIDA");
            if (string.IsNullOrWhiteSpace(salida))
                salida = "Logs/auditoria-46.txt";

            Directory.CreateDirectory(Path.GetDirectoryName(salida) ?? "Logs");
            var sb = new StringBuilder(65536);
            sb.AppendLine("=== AUDITORIA ESCENAS EQUIPO 46 ===");
            sb.AppendLine("Fecha UTC: " + DateTime.UtcNow.ToString("O"));
            sb.AppendLine();

            var usoMaterialEnEscenas = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            var resumenEscenas = new List<string>();

            foreach (string nombre in EscenasBuild)
            {
                string ruta = MaterialesBase.CarpetaEscenas + nombre + ".unity";
                if (!File.Exists(ruta))
                {
                    sb.AppendLine($"[FALTA] {ruta}");
                    continue;
                }

                Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
                AuditarEscena(escena, sb, usoMaterialEnEscenas, resumenEscenas);
            }

            sb.AppendLine("============================================================");
            sb.AppendLine("RESUMEN COMPARATIVO POR ESCENA");
            sb.AppendLine("Escena | GOs | Rends(act) | MeshR | SkinR | Tris(act) | MatsDist | SinInst | SombrasOn | TrisSombra | Cols | MeshCols | StaticOcc | UmbraB");
            foreach (string linea in resumenEscenas)
                sb.AppendLine(linea);
            sb.AppendLine();

            AuditarMaterialesGlobales(sb, usoMaterialEnEscenas);
            AuditarPrefabsPersonajes(sb);

            File.WriteAllText(salida, sb.ToString(), Encoding.UTF8);
            Debug.Log($"[AuditarEscenas46] Informe escrito en {salida} ({sb.Length} caracteres).");
        }

        static void AuditarEscena(
            Scene escena,
            StringBuilder sb,
            Dictionary<string, HashSet<string>> usoMaterialEnEscenas,
            List<string> resumenEscenas)
        {
            GameObject[] raices = escena.GetRootGameObjects();
            var todosGo = new List<GameObject>(2048);
            foreach (GameObject raiz in raices)
                foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                    todosGo.Add(t.gameObject);

            int gosActivos = todosGo.Count(g => g.activeInHierarchy);
            int staticOcc = 0;
            int staticBatch = 0;
            foreach (GameObject g in todosGo)
            {
                StaticEditorFlags f = GameObjectUtility.GetStaticEditorFlags(g);
                if ((f & (StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic)) != 0) staticOcc++;
                if ((f & StaticEditorFlags.BatchingStatic) != 0) staticBatch++;
            }

            var renderers = new List<Renderer>(1024);
            var colliders = new List<Collider>(512);
            foreach (GameObject raiz in raices)
            {
                renderers.AddRange(raiz.GetComponentsInChildren<Renderer>(true));
                colliders.AddRange(raiz.GetComponentsInChildren<Collider>(true));
            }

            int rendActivos = 0, meshR = 0, skinR = 0, lineR = 0, otroR = 0;
            long trisActivos = 0, vertsActivos = 0;
            int sombrasOn = 0, sombrasTwo = 0, sombrasOnly = 0, sombrasOff = 0;
            long trisSombra = 0;
            int sombrasImpreso = 0, sombrasChicas25 = 0, sombrasChicas45 = 0, sombrasSuelo = 0;
            int receiveShadowsImpreso = 0;
            int conFranjas = 0, conSoloConColor = 0, conTrazoTexto = 0;

            var matsDistintos = new HashSet<Material>();
            var matsPorUso = new Dictionary<Material, (int count, long tris)>();
            var shadersPorUso = new Dictionary<string, (int count, long tris)>();
            var mallasPorUso = new Dictionary<string, (int count, int trisUnidad, long trisTotal, int sombrasCount, bool readable, string ruta)>();
            var sombrasTop = new List<(string nombre, int tris, float maxDim, string mat, string ruta)>();

            foreach (Renderer r in renderers)
            {
                bool activo = r.gameObject.activeInHierarchy && r.enabled;
                if (activo) rendActivos++;

                Mesh malla = null;
                if (r is MeshRenderer)
                {
                    if (activo) meshR++;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf) malla = mf.sharedMesh;
                }
                else if (r is SkinnedMeshRenderer smr)
                {
                    if (activo) skinR++;
                    malla = smr.sharedMesh;
                }
                else if (r is LineRenderer)
                {
                    if (activo) lineR++;
                }
                else if (activo)
                {
                    otroR++;
                }

                int tris = 0;
                int verts = 0;
                if (malla)
                {
                    verts = malla.vertexCount;
                    for (int s = 0; s < malla.subMeshCount; s++)
                        tris += (int)(malla.GetIndexCount(s) / 3);
                }

                Material[] mats = r.sharedMaterials;
                foreach (Material m in mats)
                {
                    if (!m) continue;
                    matsDistintos.Add(m);
                    string rutaMat = AssetDatabase.GetAssetPath(m);
                    if (!string.IsNullOrEmpty(rutaMat))
                    {
                        if (!usoMaterialEnEscenas.TryGetValue(rutaMat, out HashSet<string> set))
                        {
                            set = new HashSet<string>(StringComparer.Ordinal);
                            usoMaterialEnEscenas[rutaMat] = set;
                        }
                        set.Add(escena.name);
                    }
                }

                if (!activo) continue;

                trisActivos += tris;
                vertsActivos += verts;

                Material mat0 = r.sharedMaterial;
                string shaderNombre = mat0 && mat0.shader ? mat0.shader.name : "(null)";
                if (!shadersPorUso.TryGetValue(shaderNombre, out var shEst)) shEst = (0, 0);
                shadersPorUso[shaderNombre] = (shEst.count + 1, shEst.tris + tris);

                if (mat0)
                {
                    if (!matsPorUso.TryGetValue(mat0, out var mEst)) mEst = (0, 0);
                    matsPorUso[mat0] = (mEst.count + 1, mEst.tris + tris);

                    if (shaderNombre == "PortSemblant/Grisalla")
                    {
                        Vector4 fr = mat0.GetVector("_Franjas");
                        if (fr.x != 0f || fr.y != 0f) conFranjas++;
                        if (mat0.GetFloat("_SoloConColor") > 0.5f) conSoloConColor++;
                        if (mat0.IsKeywordEnabled("_TRAZOTEXTO_ON")) conTrazoTexto++;
                    }
                    else if (shaderNombre == "PortSemblant/Impreso" && r.receiveShadows)
                    {
                        receiveShadowsImpreso++;
                    }
                }

                bool castSombra = r.shadowCastingMode != ShadowCastingMode.Off;
                switch (r.shadowCastingMode)
                {
                    case ShadowCastingMode.On: sombrasOn++; break;
                    case ShadowCastingMode.TwoSided: sombrasTwo++; break;
                    case ShadowCastingMode.ShadowsOnly: sombrasOnly++; break;
                    case ShadowCastingMode.Off: sombrasOff++; break;
                }

                if (castSombra)
                {
                    trisSombra += tris;
                    if (shaderNombre == "PortSemblant/Impreso") sombrasImpreso++;
                    Vector3 tam = r.bounds.size;
                    float maxDim = Mathf.Max(tam.x, Mathf.Max(tam.y, tam.z));
                    if (maxDim < 0.25f) sombrasChicas25++;
                    else if (maxDim < 0.45f) sombrasChicas45++;
                    if (tam.y < 0.25f && Mathf.Max(tam.x, tam.z) > 8f && r.bounds.max.y <= 0.35f) sombrasSuelo++;

                    if (tris >= 200)
                        sombrasTop.Add((RutaTransform(r.transform), tris, maxDim, mat0 ? mat0.name : "(null)", malla ? AssetDatabase.GetAssetPath(malla) : ""));
                }

                if (malla)
                {
                    string rutaMalla = AssetDatabase.GetAssetPath(malla);
                    string claveMalla = string.IsNullOrEmpty(rutaMalla) ? malla.name : $"{malla.name} [{rutaMalla}]";
                    if (!mallasPorUso.TryGetValue(claveMalla, out var ml))
                        ml = (0, tris, 0, 0, malla.isReadable, rutaMalla);
                    mallasPorUso[claveMalla] = (ml.count + 1, tris, ml.trisTotal + tris, ml.sombrasCount + (castSombra ? 1 : 0), malla.isReadable, rutaMalla);
                }
            }

            int sinInst = matsDistintos.Count(m => m && !m.enableInstancing);
            int boxCol = 0, meshCol = 0, sphCol = 0, capCol = 0, trigCol = 0, colActivos = 0;
            long meshColTris = 0;
            foreach (Collider c in colliders)
            {
                if (c.gameObject.activeInHierarchy && c.enabled) colActivos++;
                if (c.isTrigger) trigCol++;
                if (c is BoxCollider) boxCol++;
                else if (c is MeshCollider mc)
                {
                    meshCol++;
                    if (mc.sharedMesh)
                    {
                        for (int s = 0; s < mc.sharedMesh.subMeshCount; s++)
                            meshColTris += mc.sharedMesh.GetIndexCount(s) / 3;
                    }
                }
                else if (c is SphereCollider) sphCol++;
                else if (c is CapsuleCollider) capCol++;
            }

            int umbraBytes = StaticOcclusionCulling.umbraDataSize;

            resumenEscenas.Add(
                $"{escena.name} | {todosGo.Count} ({gosActivos}) | {rendActivos}/{renderers.Count} | {meshR} | {skinR} | {trisActivos} | {matsDistintos.Count} | {sinInst} | {sombrasOn + sombrasTwo + sombrasOnly} | {trisSombra} | {colActivos}/{colliders.Count} | {meshCol} ({meshColTris}t) | {staticOcc} | {umbraBytes}");

            sb.AppendLine($"============================================================");
            sb.AppendLine($"ESCENA: {escena.name}");
            sb.AppendLine($"  GameObjects: {todosGo.Count} total, {gosActivos} activos | StaticOcc: {staticOcc}, BatchingStatic: {staticBatch}, UmbraData: {umbraBytes} B");
            sb.AppendLine($"  Renderers: {renderers.Count} total, {rendActivos} activos (MeshR={meshR}, SkinR={skinR}, LineR={lineR}, Otros={otroR})");
            sb.AppendLine($"  Geometria activa: {trisActivos:N0} tris, {vertsActivos:N0} verts");
            sb.AppendLine($"  Materiales distintos: {matsDistintos.Count} ({sinInst} sin GPU Instancing) | Franjas={conFranjas}, SoloConColor={conSoloConColor}, TrazoTexto={conTrazoTexto}");
            sb.AppendLine($"  Sombras (activos): On={sombrasOn}, TwoSided={sombrasTwo}, Only={sombrasOnly}, Off={sombrasOff} | TrisSombra={trisSombra:N0}");
            sb.AppendLine($"    Detalle sombras: ImpresoConSombraOn={sombrasImpreso}, ImpresoReceiveShadows={receiveShadowsImpreso}, Dim<0.25m={sombrasChicas25}, Dim0.25-0.45m={sombrasChicas45}, SuelosGrandes={sombrasSuelo}");
            sb.AppendLine($"  Colisionadores: {colliders.Count} total ({colActivos} activos, {trigCol} triggers) -> Box={boxCol}, Mesh={meshCol} ({meshColTris:N0} tris), Sphere={sphCol}, Capsule={capCol}");

            sb.AppendLine("  Shaders:");
            foreach (var kv in shadersPorUso.OrderByDescending(k => k.Value.count))
                sb.AppendLine($"    - {kv.Key}: {kv.Value.count} renderers, {kv.Value.tris:N0} tris");

            sb.AppendLine("  Top 15 mallas por numero de instancias:");
            foreach (var kv in mallasPorUso.OrderByDescending(k => k.Value.count).Take(15))
                sb.AppendLine($"    - {kv.Key}: x{kv.Value.count} ({kv.Value.trisUnidad} tris c/u, {kv.Value.trisTotal:N0} total, sombraOn={kv.Value.sombrasCount}, readable={kv.Value.readable})");

            sb.AppendLine("  Top 15 mallas por triangulos totales:");
            foreach (var kv in mallasPorUso.OrderByDescending(k => k.Value.trisTotal).Take(15))
                sb.AppendLine($"    - {kv.Key}: {kv.Value.trisTotal:N0} tris (x{kv.Value.count}, {kv.Value.trisUnidad} c/u, sombraOn={kv.Value.sombrasCount})");

            sb.AppendLine("  Top 15 materiales por renderers:");
            foreach (var kv in matsPorUso.OrderByDescending(k => k.Value.count).Take(15))
                sb.AppendLine($"    - {kv.Key.name} [{AssetDatabase.GetAssetPath(kv.Key)}]: x{kv.Value.count} ({kv.Value.tris:N0} tris, inst={kv.Key.enableInstancing})");

            sb.AppendLine("  Top 15 proyectores de sombra pesados (>=200 tris):");
            foreach (var s in sombrasTop.OrderByDescending(x => x.tris).Take(15))
                sb.AppendLine($"    - {s.tris:N0} tris | dim={s.maxDim:0.00}m | mat={s.mat} | {s.nombre}");

            // Manifiesto de integridad: signos, habitantes, zonas, sonido.
            var signos = raices.SelectMany(r => r.GetComponentsInChildren<SignoEnEscena>(true))
                .Select(s => s.Datos ? s.Datos.idSigno : "(sin Datos)")
                .OrderBy(x => x, StringComparer.Ordinal).ToList();
            var habitantes = raices.SelectMany(r => r.GetComponentsInChildren<HabitanteEnEscena>(true))
                .Select(h => h.IdPersona ?? "(null)")
                .OrderBy(x => x, StringComparer.Ordinal).ToList();
            var zonas = raices.SelectMany(r => r.GetComponentsInChildren<ZonaDeColor>(true)).ToList();
            var sonSim = raices.SelectMany(r => r.GetComponentsInChildren<SonidoSimulacro>(true)).ToList();
            var sonPuesto = raices.SelectMany(r => r.GetComponentsInChildren<SonidoPuesto>(true)).ToList();
            var sonVivo = raices.SelectMany(r => r.GetComponentsInChildren<SonidoVivoPuesto>(true)).ToList();

            sb.AppendLine($"  Integridad: Signos={signos.Count} [{string.Join(", ", signos)}]");
            sb.AppendLine($"  Integridad: Habitantes={habitantes.Count} [{string.Join(", ", habitantes)}]");
            sb.AppendLine($"  Integridad: ZonasDeColor={zonas.Count} | SonidoSimulacro={sonSim.Count} | SonidoPuesto={sonPuesto.Count} | SonidoVivoPuesto={sonVivo.Count}");
            sb.AppendLine();
        }

        static void AuditarMaterialesGlobales(StringBuilder sb, Dictionary<string, HashSet<string>> usoMaterialEnEscenas)
        {
            sb.AppendLine("============================================================");
            sb.AppendLine("AUDITORIA GLOBAL DE MATERIALES");
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/PortSemblant" });
            var porFirma = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var porCarpeta = new Dictionary<string, int>(StringComparer.Ordinal);
            int total = 0, sinInstGrisalla = 0, sinInstImpreso = 0, sinInstOtros = 0;

            foreach (string guid in guids)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                if (!mat) continue;
                total++;

                string carpeta = Path.GetDirectoryName(ruta)?.Replace('\\', '/') ?? "";
                porCarpeta.TryGetValue(carpeta, out int c);
                porCarpeta[carpeta] = c + 1;

                string sh = mat.shader ? mat.shader.name : "(null)";
                if (!mat.enableInstancing)
                {
                    if (sh == "PortSemblant/Grisalla") sinInstGrisalla++;
                    else if (sh == "PortSemblant/Impreso") sinInstImpreso++;
                    else sinInstOtros++;
                }

                string firma = FirmaDeMaterial(mat);
                if (!porFirma.TryGetValue(firma, out List<string> lista))
                {
                    lista = new List<string>();
                    porFirma[firma] = lista;
                }
                lista.Add(ruta);
            }

            sb.AppendLine($"  Total materiales en Assets/PortSemblant: {total}");
            sb.AppendLine($"  Sin GPU Instancing: Grisalla={sinInstGrisalla}, Impreso={sinInstImpreso}, Otros={sinInstOtros}");
            sb.AppendLine("  Por carpeta:");
            foreach (var kv in porCarpeta.OrderByDescending(k => k.Value))
                sb.AppendLine($"    - {kv.Key}: {kv.Value}");

            var duplicados = porFirma.Where(kv => kv.Value.Count > 1).OrderByDescending(kv => kv.Value.Count).ToList();
            int extras = duplicados.Sum(d => d.Value.Count - 1);
            sb.AppendLine($"  Grupos de materiales identicos (shader + keywords + propiedades): {duplicados.Count} grupos ({extras} duplicados sobrantes)");
            foreach (var grp in duplicados)
            {
                sb.AppendLine($"    * Grupo ({grp.Value.Count}): {grp.Key}");
                foreach (string r in grp.Value.OrderBy(x => x, StringComparer.Ordinal))
                {
                    string esc = usoMaterialEnEscenas.TryGetValue(r, out var s) ? string.Join(",", s.OrderBy(x => x)) : "-";
                    sb.AppendLine($"        - {r}  [escenas: {esc}]");
                }
            }
            sb.AppendLine();
        }

        static string FirmaDeMaterial(Material mat)
        {
            string sh = mat.shader ? mat.shader.name : "(null)";
            string kws = string.Join(",", mat.shaderKeywords.OrderBy(k => k, StringComparer.Ordinal));
            var sb = new StringBuilder();
            sb.Append(sh).Append("|rq=").Append(mat.renderQueue).Append("|kw=[").Append(kws).Append("]");

            if (!mat.shader) return sb.ToString();
            int n = mat.shader.GetPropertyCount();
            for (int i = 0; i < n; i++)
            {
                string prop = mat.shader.GetPropertyName(i);
                ShaderPropertyType tipo = mat.shader.GetPropertyType(i);
                sb.Append('|').Append(prop).Append('=');
                switch (tipo)
                {
                    case ShaderPropertyType.Float:
                    case ShaderPropertyType.Range:
                        sb.Append(mat.GetFloat(prop).ToString("0.####", CultureInfo.InvariantCulture));
                        break;
                    case ShaderPropertyType.Int:
                        sb.Append(mat.GetInteger(prop));
                        break;
                    case ShaderPropertyType.Color:
                        Color c = mat.GetColor(prop);
                        sb.AppendFormat(CultureInfo.InvariantCulture, "({0:0.####},{1:0.####},{2:0.####},{3:0.####})", c.r, c.g, c.b, c.a);
                        break;
                    case ShaderPropertyType.Vector:
                        Vector4 v = mat.GetVector(prop);
                        sb.AppendFormat(CultureInfo.InvariantCulture, "({0:0.####},{1:0.####},{2:0.####},{3:0.####})", v.x, v.y, v.z, v.w);
                        break;
                    case ShaderPropertyType.Texture:
                        Texture tex = mat.GetTexture(prop);
                        sb.Append(tex ? AssetDatabase.GetAssetPath(tex) : "null");
                        break;
                }
            }
            return sb.ToString();
        }

        static void AuditarPrefabsPersonajes(StringBuilder sb)
        {
            sb.AppendLine("============================================================");
            sb.AppendLine("AUDITORIA DE PREFABS DE PERSONAJES");
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/PortSemblant/Personajes" });
            int totalPrefabs = 0, totalRends = 0, totalSombras = 0, totalSombrasChicas = 0, totalCols = 0;
            long totalTris = 0;
            var detalles = new List<string>();

            foreach (string guid in guids)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                if (!prefab) continue;
                totalPrefabs++;

                Renderer[] rends = prefab.GetComponentsInChildren<Renderer>(true);
                Collider[] cols = prefab.GetComponentsInChildren<Collider>(true);
                int tris = 0, sombras = 0, sombrasChicas = 0, meshR = 0, skinR = 0;
                var mats = new HashSet<Material>();
                foreach (Renderer r in rends)
                {
                    Mesh m = null;
                    if (r is MeshRenderer)
                    {
                        meshR++;
                        var mf = r.GetComponent<MeshFilter>();
                        if (mf) m = mf.sharedMesh;
                    }
                    else if (r is SkinnedMeshRenderer smr)
                    {
                        skinR++;
                        m = smr.sharedMesh;
                    }
                    if (m)
                    {
                        for (int s = 0; s < m.subMeshCount; s++)
                            tris += (int)(m.GetIndexCount(s) / 3);
                    }
                    foreach (Material mat in r.sharedMaterials)
                        if (mat) mats.Add(mat);

                    if (r.shadowCastingMode != ShadowCastingMode.Off)
                    {
                        sombras++;
                        if (m)
                        {
                            Vector3 sz = Vector3.Scale(m.bounds.size, r.transform.lossyScale);
                            float maxD = Mathf.Max(Mathf.Abs(sz.x), Mathf.Max(Mathf.Abs(sz.y), Mathf.Abs(sz.z)));
                            if (maxD < 0.20f) sombrasChicas++;
                        }
                    }
                }

                totalRends += rends.Length;
                totalTris += tris;
                totalSombras += sombras;
                totalSombrasChicas += sombrasChicas;
                totalCols += cols.Length;
                detalles.Add($"  - {ruta}: Rends={rends.Length} (M={meshR},S={skinR}), Tris={tris}, Mats={mats.Count}, Sombras={sombras} (chicas<0.2m={sombrasChicas}), Cols={cols.Length}");
            }

            sb.AppendLine($"  Prefabs: {totalPrefabs} | Rends totales={totalRends} | Tris totales={totalTris:N0} | Sombras={totalSombras} (chicas<0.2m={totalSombrasChicas}) | Cols={totalCols}");
            foreach (string d in detalles.OrderBy(x => x, StringComparer.Ordinal))
                sb.AppendLine(d);
            sb.AppendLine();
        }

        static string RutaTransform(Transform t)
        {
            var partes = new Stack<string>();
            for (Transform cur = t; cur; cur = cur.parent) partes.Push(cur.name);
            return string.Join("/", partes);
        }
    }
}
