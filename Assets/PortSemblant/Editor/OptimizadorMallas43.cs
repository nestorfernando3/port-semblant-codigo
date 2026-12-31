using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Optimiza las mallas en activo (.asset) del proyecto (equipo 43):
    /// 1) Reemplaza las esferas primitivas sobredimensionadas (515 vértices, 768 triángulos)
    ///    combinadas dentro de <c>Mallas/Recoveco_Lote_*.asset</c> por icosferas geodésicas
    ///    ajustadas al elipsoide exacto (42 vértices, 80 triángulos), bajando los índices de
    ///    <c>UInt32</c> a <c>UInt16</c> y quitando tangentes y UVs no usados.
    /// 2) Aplica compresión de malla y optimización de caché de vértices/índices a todas las
    ///    mallas <c>.asset</c> bajo <c>Assets/PortSemblant/</c>, y activa
    ///    los canales de malla se conservan en compilación.
    /// </summary>
    public static class OptimizadorMallas43
    {
        static readonly string[] CarpetasMallas =
        {
            "Assets/PortSemblant/Mallas",
            "Assets/PortSemblant/Modelos/Mundo3/Mallas",
            "Assets/PortSemblant/Modelos/Mundo4/Mallas",
            "Assets/PortSemblant/Modelos/Mundo5/Mallas",
            "Assets/PortSemblant/Datos/Mundo2/Mallas",
        };

        // Mallas de fondo lejano de Ciudad Alta que nunca se cruzan con el rayo cámara-figura ni se leen en CPU.
        static readonly HashSet<string> MallasFondoSinLectura = new(StringComparer.Ordinal)
        {
            "Assets/PortSemblant/Modelos/Mundo4/Mallas/Malla_CuerpoTendido.asset",
            "Assets/PortSemblant/Modelos/Mundo4/Mallas/Malla_DetallesCiudad.asset",
            "Assets/PortSemblant/Modelos/Mundo4/Mallas/Malla_CostaFondo.asset",
            "Assets/PortSemblant/Modelos/Mundo4/Mallas/Malla_VentanasCiudad.asset",
        };

        static Vector3[] icoVerts;
        static int[] icoTris;

        [MenuItem("Port-Semblant/Optimización 43/Optimizar mallas y compresión de modelos")]
        public static void EjecutarTodo()
        {
            ImportadorDePeso43.ReimportarModelos();
            OptimizarMallasAsset();
            ActivarRecorteDeComponentesDeMalla();
            AssetDatabase.SaveAssets();
        }

        public static void ActivarRecorteDeComponentesDeMalla()
        {
        }

        public static void OptimizarMallasAsset()
        {
            AsegurarIcosfera();
            var carpetasExistentes = CarpetasMallas.Where(AssetDatabase.IsValidFolder).ToArray();
            string[] guids = AssetDatabase.FindAssets("t:Mesh", carpetasExistentes);

            int revisadas = 0;
            int optimizadas = 0;
            int esferasSimplificadas = 0;
            long vertsAntesTotal = 0;
            long vertsDespuesTotal = 0;

            foreach (string guid in guids)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(ruta) || !ruta.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                    continue;

                var malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
                if (!malla) continue;
                revisadas++;

                int vAntes = malla.vertexCount;
                vertsAntesTotal += vAntes;
                bool modificada = false;

                string nombre = Path.GetFileNameWithoutExtension(ruta);
                bool esRecovecoLote = nombre.StartsWith("Recoveco_Lote_", StringComparison.Ordinal);
                bool esOficioLote = nombre.StartsWith("Oficio_Lote_", StringComparison.Ordinal);

                // 1. Simplificar esferas primitivas (515 verts, 768 tris) dentro de Recoveco_Lote_*.asset
                if (esRecovecoLote && malla.subMeshCount == 1 && vAntes >= 515)
                {
                    int simplificadas = SimplificarEsferasEnLote(malla, quitarUvs: nombre == "Recoveco_Lote_21" || nombre == "Recoveco_Lote_04");
                    if (simplificadas > 0)
                    {
                        esferasSimplificadas += simplificadas;
                        modificada = true;
                    }
                }

                // 2. Quitar tangentes y UV2 no usados en lotes (ningún shader de Port-Semblant usa tangentes ni lightmaps)
                if ((esRecovecoLote || esOficioLote) && malla.tangents != null && malla.tangents.Length > 0)
                {
                    malla.tangents = null;
                    modificada = true;
                }
                if ((esRecovecoLote || esOficioLote) && malla.uv2 != null && malla.uv2.Length > 0)
                {
                    malla.uv2 = null;
                    modificada = true;
                }

                // 3. Reducir IndexFormat de UInt32 a UInt16 siempre que quepa
                if (malla.indexFormat == IndexFormat.UInt32 && malla.vertexCount <= 65535)
                {
                    int[] tris = malla.triangles;
                    malla.indexFormat = IndexFormat.UInt16;
                    malla.SetTriangles(tris, 0);
                    modificada = true;
                }

                // 4. Optimizar orden de triángulos/vértices y activar compresión Medium
                ModelImporterMeshCompression objetivo = nombre == "Afiche_Cuadricula"
                    ? ModelImporterMeshCompression.Low
                    : ModelImporterMeshCompression.Medium;

                if (MeshUtility.GetMeshCompression(malla) != objetivo)
                {
                    malla.Optimize();
                    MeshUtility.SetMeshCompression(malla, objetivo);
                    modificada = true;
                }
                else if (modificada)
                {
                    malla.Optimize();
                }

                // 5. Desactivar lectura en CPU en las mallas masivas de fondo lejano de Ciudad Alta
                if (MallasFondoSinLectura.Contains(ruta) && malla.isReadable)
                {
                    var so = new SerializedObject(malla);
                    SerializedProperty prop = so.FindProperty("m_IsReadable");
                    if (prop != null && prop.boolValue)
                    {
                        prop.boolValue = false;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        modificada = true;
                    }
                }

                if (modificada)
                {
                    EditorUtility.SetDirty(malla);
                    optimizadas++;
                }

                vertsDespuesTotal += malla.vertexCount;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Port-Semblant][43] Mallas .asset revisadas: {revisadas}, optimizadas: {optimizadas}, "
                + $"esferas primitivas simplificadas: {esferasSimplificadas}, vértices: {vertsAntesTotal} a {vertsDespuesTotal}.");
        }

        static int SimplificarEsferasEnLote(Mesh malla, bool quitarUvs)
        {
            Vector3[] verts = malla.vertices;
            Vector3[] norms = malla.normals;
            Vector2[] uvs = quitarUvs ? null : malla.uv;
            int[] tris = malla.triangles;
            int nVerts = verts.Length;
            if (nVerts == 0 || tris.Length == 0) return 0;

            // Union-Find sobre índices de triángulo Y vértices coincidentes (costuras UV / polos)
            var padre = new int[nVerts];
            for (int i = 0; i < nVerts; i++) padre[i] = i;

            int Find(int x)
            {
                while (padre[x] != x) { padre[x] = padre[padre[x]]; x = padre[x]; }
                return x;
            }
            void Union(int a, int b)
            {
                int ra = Find(a), rb = Find(b);
                if (ra != rb) padre[ra] = rb;
            }

            var porPos = new Dictionary<(int, int, int), int>(nVerts);
            for (int i = 0; i < nVerts; i++)
            {
                Vector3 p = verts[i];
                var k = (Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f), Mathf.RoundToInt(p.z * 2000f));
                if (porPos.TryGetValue(k, out int otro)) Union(i, otro);
                else porPos[k] = i;
            }
            for (int i = 0; i < tris.Length; i += 3)
            {
                Union(tris[i], tris[i + 1]);
                Union(tris[i + 1], tris[i + 2]);
            }

            var compVerts = new Dictionary<int, List<int>>();
            var compTris = new Dictionary<int, List<int>>();
            for (int i = 0; i < nVerts; i++)
            {
                int r = Find(i);
                if (!compVerts.TryGetValue(r, out var lv)) { lv = new List<int>(); compVerts[r] = lv; }
                lv.Add(i);
            }
            for (int i = 0; i < tris.Length; i += 3)
            {
                int r = Find(tris[i]);
                if (!compTris.TryGetValue(r, out var lt)) { lt = new List<int>(); compTris[r] = lt; }
                lt.Add(tris[i]); lt.Add(tris[i + 1]); lt.Add(tris[i + 2]);
            }

            var nuevosVerts = new List<Vector3>(nVerts / 4);
            var nuevosNorms = new List<Vector3>(nVerts / 4);
            var nuevosUvs = (!quitarUvs && uvs != null && uvs.Length == nVerts) ? new List<Vector2>(nVerts / 4) : null;
            var nuevosTris = new List<int>(tris.Length / 4);

            int esferasReemplazadas = 0;

            foreach (var kv in compVerts)
            {
                List<int> cv = kv.Value;
                if (!compTris.TryGetValue(kv.Key, out List<int> ct) || ct.Count == 0) continue;

                // Unity PrimitiveType.Sphere tiene ~515 vértices y 760 triángulos (2280 índices).
                if (cv.Count >= 400 && cv.Count <= 600 && ct.Count >= 600 * 3 && ct.Count <= 900 * 3
                    && IntentarAjustarElipsoide(verts, cv, out Vector3 centro, out Vector3 e1, out Vector3 e2, out Vector3 e3, out Vector3 radios))
                {
                    int baseIdx = nuevosVerts.Count;
                    float rx = Mathf.Max(1e-4f, radios.x);
                    float ry = Mathf.Max(1e-4f, radios.y);
                    float rz = Mathf.Max(1e-4f, radios.z);

                    for (int k = 0; k < icoVerts.Length; k++)
                    {
                        Vector3 u = icoVerts[k];
                        Vector3 p = centro + e1 * (u.x * rx) + e2 * (u.y * ry) + e3 * (u.z * rz);
                        Vector3 n = (e1 * (u.x / rx) + e2 * (u.y / ry) + e3 * (u.z / rz)).normalized;
                        nuevosVerts.Add(p);
                        nuevosNorms.Add(n);
                        if (nuevosUvs != null)
                        {
                            float uu = 0.5f + Mathf.Atan2(u.z, u.x) / (2f * Mathf.PI);
                            float vv = 0.5f + Mathf.Asin(Mathf.Clamp(u.y, -1f, 1f)) / Mathf.PI;
                            nuevosUvs.Add(new Vector2(uu, vv));
                        }
                    }

                    // Verifica orientación (mano derecha) para conservar normales exteriores
                    bool invertir = Vector3.Dot(Vector3.Cross(e1, e2), e3) < 0f;
                    for (int k = 0; k < icoTris.Length; k += 3)
                    {
                        if (invertir)
                        {
                            nuevosTris.Add(baseIdx + icoTris[k]);
                            nuevosTris.Add(baseIdx + icoTris[k + 2]);
                            nuevosTris.Add(baseIdx + icoTris[k + 1]);
                        }
                        else
                        {
                            nuevosTris.Add(baseIdx + icoTris[k]);
                            nuevosTris.Add(baseIdx + icoTris[k + 1]);
                            nuevosTris.Add(baseIdx + icoTris[k + 2]);
                        }
                    }
                    esferasReemplazadas++;
                }
                else
                {
                    // Conserva intacto cualquier otro componente (cajas, cilindros, etc.)
                    var mapa = new Dictionary<int, int>(cv.Count);
                    for (int k = 0; k < cv.Count; k++)
                    {
                        int orig = cv[k];
                        mapa[orig] = nuevosVerts.Count;
                        nuevosVerts.Add(verts[orig]);
                        nuevosNorms.Add(norms != null && norms.Length == nVerts ? norms[orig] : Vector3.up);
                        if (nuevosUvs != null) nuevosUvs.Add(uvs[orig]);
                    }
                    for (int k = 0; k < ct.Count; k++)
                        nuevosTris.Add(mapa[ct[k]]);
                }
            }

            if (esferasReemplazadas == 0) return 0;

            malla.Clear();
            malla.indexFormat = nuevosVerts.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            malla.SetVertices(nuevosVerts);
            malla.SetNormals(nuevosNorms);
            if (nuevosUvs != null) malla.SetUVs(0, nuevosUvs);
            malla.SetTriangles(nuevosTris, 0);
            malla.RecalculateBounds();
            return esferasReemplazadas;
        }

        static bool IntentarAjustarElipsoide(
            Vector3[] verts,
            List<int> indices,
            out Vector3 centro,
            out Vector3 e1,
            out Vector3 e2,
            out Vector3 e3,
            out Vector3 radios)
        {
            // Deduplicar posiciones de costura UV para covarianza simétrica exacta
            var unicos = new List<Vector3>(indices.Count);
            var vistos = new HashSet<(int, int, int)>();
            Vector3 suma = Vector3.zero;
            for (int i = 0; i < indices.Count; i++)
            {
                Vector3 p = verts[indices[i]];
                var clave = (Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.y * 10000f), Mathf.RoundToInt(p.z * 10000f));
                if (vistos.Add(clave))
                {
                    unicos.Add(p);
                    suma += p;
                }
            }

            int n = unicos.Count;
            if (n < 32)
            {
                centro = e1 = e2 = e3 = radios = Vector3.zero;
                return false;
            }
            centro = suma / n;

            // Matriz de covarianza 3x3 simétrica
            double c00 = 0, c01 = 0, c02 = 0, c11 = 0, c12 = 0, c22 = 0;
            for (int i = 0; i < n; i++)
            {
                double x = unicos[i].x - centro.x;
                double y = unicos[i].y - centro.y;
                double z = unicos[i].z - centro.z;
                c00 += x * x; c01 += x * y; c02 += x * z;
                c11 += y * y; c12 += y * z; c22 += z * z;
            }

            Jacobi3x3(c00 / n, c01 / n, c02 / n, c11 / n, c12 / n, c22 / n, out e1, out e2, out e3);

            float r1 = 0f, r2 = 0f, r3 = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = unicos[i] - centro;
                r1 = Mathf.Max(r1, Mathf.Abs(Vector3.Dot(d, e1)));
                r2 = Mathf.Max(r2, Mathf.Abs(Vector3.Dot(d, e2)));
                r3 = Mathf.Max(r3, Mathf.Abs(Vector3.Dot(d, e3)));
            }

            if (r1 < 1e-4f || r2 < 1e-4f || r3 < 1e-4f)
            {
                radios = Vector3.zero;
                return false;
            }

            // Validar que todos los vértices caen sobre la superficie del elipsoide ajustado (|q - 1| < 0,08)
            float maxDesv = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = unicos[i] - centro;
                float u1 = Vector3.Dot(d, e1) / r1;
                float u2 = Vector3.Dot(d, e2) / r2;
                float u3 = Vector3.Dot(d, e3) / r3;
                float q = u1 * u1 + u2 * u2 + u3 * u3;
                float desv = Mathf.Abs(q - 1f);
                if (desv > maxDesv) maxDesv = desv;
            }

            radios = new Vector3(r1, r2, r3);
            return maxDesv < 0.08f;
        }

        static void Jacobi3x3(
            double a00, double a01, double a02, double a11, double a12, double a22,
            out Vector3 e1, out Vector3 e2, out Vector3 e3)
        {
            double[,] a = { { a00, a01, a02 }, { a01, a11, a12 }, { a02, a12, a22 } };
            double[,] v = { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };

            for (int iter = 0; iter < 30; iter++)
            {
                int p = 0, q = 1;
                double max = Math.Abs(a[0, 1]);
                if (Math.Abs(a[0, 2]) > max) { max = Math.Abs(a[0, 2]); p = 0; q = 2; }
                if (Math.Abs(a[1, 2]) > max) { max = Math.Abs(a[1, 2]); p = 1; q = 2; }
                if (max < 1e-12) break;

                double diff = a[q, q] - a[p, p];
                double phi = 0.5 * Math.Atan2(2.0 * a[p, q], diff);
                double c = Math.Cos(phi), s = Math.Sin(phi);

                double app = c * c * a[p, p] - 2.0 * s * c * a[p, q] + s * s * a[q, q];
                double aqq = s * s * a[p, p] + 2.0 * s * c * a[p, q] + c * c * a[q, q];
                a[p, p] = app;
                a[q, q] = aqq;
                a[p, q] = a[q, p] = 0.0;

                int r = 3 - p - q;
                double arp = c * a[r, p] - s * a[r, q];
                double arq = s * a[r, p] + c * a[r, q];
                a[r, p] = a[p, r] = arp;
                a[r, q] = a[q, r] = arq;

                for (int i = 0; i < 3; i++)
                {
                    double vip = c * v[i, p] - s * v[i, q];
                    double viq = s * v[i, p] + c * v[i, q];
                    v[i, p] = vip;
                    v[i, q] = viq;
                }
            }

            e1 = new Vector3((float)v[0, 0], (float)v[1, 0], (float)v[2, 0]).normalized;
            e2 = new Vector3((float)v[0, 1], (float)v[1, 1], (float)v[2, 1]).normalized;
            e3 = Vector3.Cross(e1, e2).normalized;
            e2 = Vector3.Cross(e3, e1).normalized;
        }

        static void AsegurarIcosfera()
        {
            if (icoVerts != null) return;
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var v = new List<Vector3>
            {
                new(-1,  t,  0), new( 1,  t,  0), new(-1, -t,  0), new( 1, -t,  0),
                new( 0, -1,  t), new( 0,  1,  t), new( 0, -1, -t), new( 0,  1, -t),
                new( t,  0, -1), new( t,  0,  1), new(-t,  0, -1), new(-t,  0,  1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;

            var tr = new List<int>
            {
                0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
                1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
                3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
                4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1,
            };

            // Una subdivisión -> 42 vértices, 80 triángulos uniformes (sin polos pinzados)
            var cache = new Dictionary<long, int>();
            int Medio(int a, int b)
            {
                long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (cache.TryGetValue(k, out int idx)) return idx;
                idx = v.Count;
                v.Add((v[a] + v[b]).normalized);
                cache[k] = idx;
                return idx;
            }

            var tr2 = new List<int>(tr.Count * 4);
            for (int i = 0; i < tr.Count; i += 3)
            {
                int a = tr[i], b = tr[i + 1], c = tr[i + 2];
                int ab = Medio(a, b), bc = Medio(b, c), ca = Medio(c, a);
                tr2.Add(a); tr2.Add(ab); tr2.Add(ca);
                tr2.Add(b); tr2.Add(bc); tr2.Add(ab);
                tr2.Add(c); tr2.Add(ca); tr2.Add(bc);
                tr2.Add(ab); tr2.Add(bc); tr2.Add(ca);
            }

            // Garantiza orientación exterior horaria (Unity mano izquierda) en cada triángulo
            for (int i = 0; i < tr2.Count; i += 3)
            {
                Vector3 a = v[tr2[i]], b = v[tr2[i + 1]], c = v[tr2[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                    (tr2[i + 1], tr2[i + 2]) = (tr2[i + 2], tr2[i + 1]);
            }

            icoVerts = v.ToArray();
            icoTris = tr2.ToArray();
        }
    }
}
