using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Utilidades del equipo 46 para optimizar escenas sin alterar la imagen pintada ni las mecánicas:
    /// mallas ligeras de sustitución para primitivas pequeñas, combinación espacial de estáticos preservando
    /// contornos de tinta y franjas, higiene de sombras/sondas y ajuste de SkinnedMeshRenderer en personajes.
    /// Todas las mallas generadas se guardan bajo <c>Assets/PortSemblant/Escenas/Lotes/</c>.
    /// </summary>
    public static class OptimizadorEscenas46
    {
        public const string CarpetaLotes = MaterialesBase.CarpetaEscenas + "Lotes/";
        public const string CarpetaComunes = CarpetaLotes + "Comunes/";

        static readonly int IdFranjas = Shader.PropertyToID("_Franjas");
        static readonly Vector3 CentroBoundsPersonaje = new(0f, 1.05f, 0f);
        static readonly Vector3 TamanoMinBoundsPersonaje = new(2.2f, 2.7f, 2.2f);

        static Mesh cacheEsferaBaja;
        static Mesh cacheEsferaMedia;
        static Mesh cacheGranoBajo;
        static Mesh cacheHojaEnredadera;
        static Mesh cacheCilindro12;
        static Mesh cacheRolloSoga;
        static Mesh cacheCoronaGirasol;
        static Mesh cacheBloquesHielo;
        static Mesh cacheCharcoTinta;
        static Mesh cacheCharcoPigmento;
        static Mesh cacheManchaReal;
        static Mesh cacheManchaFalsa;
        static Mesh cacheAroRespuesta;

        // =====================================================================
        // MALLAS PROCEDIMENTALES LIGERAS (EQUIVALENTES EN ESCALA A PRIMITIVAS)
        // =====================================================================

        /// <summary>Icosfera de 42 vértices / 80 triángulos con diámetro 1 m (sustituye Sphere de 768 tris).</summary>
        public static Mesh MallaEsferaBaja()
        {
            if (cacheEsferaBaja) return cacheEsferaBaja;
            cacheEsferaBaja = AsegurarIcosfera("EsferaBaja_80t", subdivisiones: 1);
            return cacheEsferaBaja;
        }

        /// <summary>Icosfera de 162 vértices / 320 triángulos con diámetro 1 m para volúmenes curvos medianos.</summary>
        public static Mesh MallaEsferaMedia()
        {
            if (cacheEsferaMedia) return cacheEsferaMedia;
            cacheEsferaMedia = AsegurarIcosfera("EsferaMedia_320t", subdivisiones: 2);
            return cacheEsferaMedia;
        }

        /// <summary>Icosaedro de 12 vértices / 20 triángulos con diámetro 1 m para granos y migas diminutas.</summary>
        public static Mesh MallaGranoBajo()
        {
            if (cacheGranoBajo) return cacheGranoBajo;
            cacheGranoBajo = AsegurarIcosfera("GranoBajo_20t", subdivisiones: 0);
            return cacheGranoBajo;
        }

        /// <summary>Hoja de enredadera de 10 vértices / 16 triángulos con caja unitaria [-0.5, 0.5] (sustituye Sphere 768t).</summary>
        public static Mesh MallaHojaEnredadera()
        {
            if (cacheHojaEnredadera) return cacheHojaEnredadera;
            string ruta = CarpetaComunes + "HojaEnredadera_16t.asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount == 10 && existente.isReadable)
            {
                cacheHojaEnredadera = existente;
                return existente;
            }

            // Bipirámide suave de 8 lados ecuatoriales + 2 polos con radio 0.5 (encaja exactamente en el espacio de Sphere).
            const int lados = 8;
            var verts = new Vector3[lados + 2];
            var norms = new Vector3[lados + 2];
            var uvs = new Vector2[lados + 2];
            verts[0] = new Vector3(0f, 0.5f, 0f);
            norms[0] = Vector3.up;
            uvs[0] = new Vector2(0.5f, 1f);

            verts[1] = new Vector3(0f, -0.5f, 0f);
            norms[1] = Vector3.down;
            uvs[1] = new Vector2(0.5f, 0f);

            for (int i = 0; i < lados; i++)
            {
                float ang = i * (Mathf.PI * 2f / lados);
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                Vector3 v = new(c * 0.5f, 0f, s * 0.5f);
                verts[i + 2] = v;
                norms[i + 2] = new Vector3(c, 0f, s).normalized;
                uvs[i + 2] = new Vector2((float)i / lados, 0.5f);
            }

            var tris = new int[lados * 6];
            int k = 0;
            for (int i = 0; i < lados; i++)
            {
                int a = 2 + i;
                int b = 2 + (i + 1) % lados;
                // Casquete superior (winding saliente +Y)
                tris[k++] = 0; tris[k++] = b; tris[k++] = a;
                // Casquete inferior (winding saliente -Y)
                tris[k++] = 1; tris[k++] = a; tris[k++] = b;
            }

            cacheHojaEnredadera = GuardarMallaAsset(ruta, "HojaEnredadera_16t", verts, norms, uvs, tris);
            return cacheHojaEnredadera;
        }

        /// <summary>Cilindro de 12 lados (48 triángulos frente a 80 del Cylinder estándar), radio 0.5 y altura 2 (-1..+1).</summary>
        public static Mesh MallaCilindro12()
        {
            if (cacheCilindro12) return cacheCilindro12;
            string ruta = CarpetaComunes + "CilindroBajo_12.asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount > 0 && existente.isReadable)
            {
                cacheCilindro12 = existente;
                return existente;
            }

            const int segs = 12;
            var verts = new List<Vector3>(segs * 4 + 2);
            var norms = new List<Vector3>(segs * 4 + 2);
            var uvs = new List<Vector2>(segs * 4 + 2);
            var tris = new List<int>(segs * 12);

            // Lateral
            int baseLat = verts.Count;
            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                Vector3 n = new(c, 0f, s);
                verts.Add(new Vector3(c * 0.5f, 1f, s * 0.5f)); norms.Add(n); uvs.Add(new Vector2(u, 1f));
                verts.Add(new Vector3(c * 0.5f, -1f, s * 0.5f)); norms.Add(n); uvs.Add(new Vector2(u, 0f));
            }
            for (int i = 0; i < segs; i++)
            {
                int a = baseLat + i * 2;
                tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
            }

            // Tapa superior (+Y)
            int centroSup = verts.Count;
            verts.Add(new Vector3(0f, 1f, 0f)); norms.Add(Vector3.up); uvs.Add(new Vector2(0.5f, 0.5f));
            int bordeSup = verts.Count;
            for (int i = 0; i < segs; i++)
            {
                float ang = (float)i / segs * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                verts.Add(new Vector3(c * 0.5f, 1f, s * 0.5f)); norms.Add(Vector3.up); uvs.Add(new Vector2(0.5f + c * 0.5f, 0.5f + s * 0.5f));
            }
            for (int i = 0; i < segs; i++)
            {
                tris.Add(centroSup); tris.Add(bordeSup + (i + 1) % segs); tris.Add(bordeSup + i);
            }

            // Tapa inferior (-Y)
            int centroInf = verts.Count;
            verts.Add(new Vector3(0f, -1f, 0f)); norms.Add(Vector3.down); uvs.Add(new Vector2(0.5f, 0.5f));
            int bordeInf = verts.Count;
            for (int i = 0; i < segs; i++)
            {
                float ang = (float)i / segs * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                verts.Add(new Vector3(c * 0.5f, -1f, s * 0.5f)); norms.Add(Vector3.down); uvs.Add(new Vector2(0.5f + c * 0.5f, 0.5f + s * 0.5f));
            }
            for (int i = 0; i < segs; i++)
            {
                tris.Add(centroInf); tris.Add(bordeInf + i); tris.Add(bordeInf + (i + 1) % segs);
            }

            cacheCilindro12 = GuardarMallaAsset(ruta, "CilindroBajo_12", verts.ToArray(), norms.ToArray(), uvs.ToArray(), tris.ToArray());
            return cacheCilindro12;
        }

        /// <summary>Rollo de soga de tres vueltas en una sola malla (reemplaza 3 cilindros por rollo).</summary>
        public static Mesh MallaRolloDeSoga()
        {
            if (cacheRolloSoga) return cacheRolloSoga;
            string ruta = CarpetaComunes + "RolloDeSoga.asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount > 0 && existente.isReadable) { cacheRolloSoga = existente; return existente; }

            Mesh cil = MallaCilindro12();
            var combines = new CombineInstance[3];
            for (int i = 0; i < 3; i++)
            {
                float r = 0.54f - i * 0.08f;
                combines[i] = new CombineInstance
                {
                    mesh = cil,
                    transform = Matrix4x4.TRS(
                        new Vector3(i * 0.02f, 0.045f + i * 0.07f, -i * 0.015f),
                        Quaternion.identity,
                        new Vector3(r, 0.038f, r)),
                };
            }
            cacheRolloSoga = GuardarCombinacionComun(ruta, "RolloDeSoga", combines);
            return cacheRolloSoga;
        }

        /// <summary>Corona de 16 pétalos de girasol en una sola malla (reemplaza 16 cubos por flor).</summary>
        public static Mesh MallaCoronaGirasol()
        {
            if (cacheCoronaGirasol) return cacheCoronaGirasol;
            string ruta = CarpetaComunes + "CoronaGirasol.asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount > 0 && existente.isReadable) { cacheCoronaGirasol = existente; return existente; }

            Mesh cubo = ObtenerCuboUnidad();
            const int nPet = 16;
            var combines = new CombineInstance[nPet];
            for (int i = 0; i < nPet; i++)
            {
                float ang = i * Mathf.PI * 2f / nPet;
                combines[i] = new CombineInstance
                {
                    mesh = cubo,
                    transform = Matrix4x4.TRS(
                        new Vector3(Mathf.Cos(ang) * 0.27f, Mathf.Sin(ang) * 0.27f, 0.01f),
                        Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg),
                        new Vector3(0.20f, 0.078f, 0.022f)),
                };
            }
            cacheCoronaGirasol = GuardarCombinacionComun(ruta, "CoronaGirasol", combines);
            return cacheCoronaGirasol;
        }

        /// <summary>Tres bloques de hielo inclinados en una sola malla para PilaDeHielo.</summary>
        public static Mesh MallaBloquesDeHielo()
        {
            if (cacheBloquesHielo) return cacheBloquesHielo;
            string ruta = CarpetaComunes + "BloquesDeHielo.asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount > 0 && existente.isReadable) { cacheBloquesHielo = existente; return existente; }

            Mesh cubo = ObtenerCuboUnidad();
            var combines = new[]
            {
                new CombineInstance { mesh = cubo, transform = Matrix4x4.TRS(new Vector3(-0.22f, 0.30f, -0.05f), Quaternion.Euler(4f, 12f, -6f), new Vector3(0.46f, 0.36f, 0.44f)) },
                new CombineInstance { mesh = cubo, transform = Matrix4x4.TRS(new Vector3(0.24f, 0.27f, 0.08f), Quaternion.Euler(-5f, -18f, 8f), new Vector3(0.42f, 0.30f, 0.40f)) },
                new CombineInstance { mesh = cubo, transform = Matrix4x4.TRS(new Vector3(0.02f, 0.58f, -0.02f), Quaternion.Euler(8f, 26f, -12f), new Vector3(0.38f, 0.32f, 0.36f)) },
            };
            cacheBloquesHielo = GuardarCombinacionComun(ruta, "BloquesDeHielo", combines);
            return cacheBloquesHielo;
        }

        /// <summary>Orilla + gota de tinta para extremos de CaminoDeTinta en azoteas.</summary>
        public static Mesh MallaCharcoTinta()
        {
            if (cacheCharcoTinta) return cacheCharcoTinta;
            string ruta = CarpetaComunes + "CharcoExtremo_Tinta.asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount > 0 && existente.isReadable) { cacheCharcoTinta = existente; return existente; }

            Mesh cil = MallaCilindro12();
            var combines = new[]
            {
                new CombineInstance { mesh = cil, transform = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.48f, 0.006f, 0.58f)) },
                new CombineInstance { mesh = cil, transform = Matrix4x4.TRS(new Vector3(0.17f, 0.004f, 0.36f), Quaternion.identity, new Vector3(0.09f, 0.005f, 0.12f)) },
            };
            cacheCharcoTinta = GuardarCombinacionComun(ruta, "CharcoExtremo_Tinta", combines);
            return cacheCharcoTinta;
        }

        /// <summary>Núcleo + gota de pigmento para extremos de CaminoDeTinta en azoteas.</summary>
        public static Mesh MallaCharcoPigmento()
        {
            if (cacheCharcoPigmento) return cacheCharcoPigmento;
            string ruta = CarpetaComunes + "CharcoExtremo_Pigmento.asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount > 0 && existente.isReadable) { cacheCharcoPigmento = existente; return existente; }

            Mesh cil = MallaCilindro12();
            var combines = new[]
            {
                new CombineInstance { mesh = cil, transform = Matrix4x4.TRS(new Vector3(0.02f, 0.005f, 0.03f), Quaternion.identity, new Vector3(0.30f, 0.006f, 0.38f)) },
                new CombineInstance { mesh = cil, transform = Matrix4x4.TRS(new Vector3(-0.18f, 0.004f, 0.28f), Quaternion.identity, new Vector3(0.11f, 0.005f, 0.15f)) },
            };
            cacheCharcoPigmento = GuardarCombinacionComun(ruta, "CharcoExtremo_Pigmento", combines);
            return cacheCharcoPigmento;
        }

        /// <summary>Mancha de tinta de Almacenes (cuerpo + 3 gotas en una malla a radio 1; escalar X/Z por radio).</summary>
        public static Mesh MallaManchaAlmacenes(bool esFalsa)
        {
            Mesh cache = esFalsa ? cacheManchaFalsa : cacheManchaReal;
            if (cache) return cache;
            string nombre = esFalsa ? "ManchaAlmacenes_Falsa" : "ManchaAlmacenes_Real";
            string ruta = CarpetaComunes + nombre + ".asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount > 0 && existente.isReadable)
            {
                if (esFalsa) cacheManchaFalsa = existente; else cacheManchaReal = existente;
                return existente;
            }

            Mesh cil = MallaCilindro12();
            var combines = new CombineInstance[4];
            combines[0] = new CombineInstance
            {
                mesh = cil,
                transform = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1.45f, 0.008f, 1.25f)),
            };
            for (int i = 0; i < 3; i++)
            {
                float ang = esFalsa ? i * 120f * Mathf.Deg2Rad : (i * 105f + 22f) * Mathf.Deg2Rad;
                float dist = esFalsa ? 0.88f : 0.72f + (i % 2) * 0.28f;
                float esc = esFalsa ? 0.34f : 0.26f + i * 0.08f;
                combines[i + 1] = new CombineInstance
                {
                    mesh = cil,
                    transform = Matrix4x4.TRS(
                        new Vector3(Mathf.Cos(ang) * dist, 0.001f, Mathf.Sin(ang) * dist),
                        Quaternion.identity,
                        new Vector3(esc, 0.007f, esc * (esFalsa ? 1.0f : 0.78f))),
                };
            }
            Mesh creada = GuardarCombinacionComun(ruta, nombre, combines);
            if (esFalsa) cacheManchaFalsa = creada; else cacheManchaReal = creada;
            return creada;
        }

        /// <summary>Aro segmentado de 10 piezas para respuesta de manchas en Almacenes (diámetro 1 m; escalar X/Z por diámetro).</summary>
        public static Mesh MallaAroRespuesta()
        {
            if (cacheAroRespuesta) return cacheAroRespuesta;
            string ruta = CarpetaComunes + "AroRespuesta_10.asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount > 0 && existente.isReadable) { cacheAroRespuesta = existente; return existente; }

            Mesh cubo = ObtenerCuboUnidad();
            const int segmentos = 10;
            const float r = 0.5f;
            float largoSeg = 2f * Mathf.PI * r / segmentos * 0.86f;
            var combines = new CombineInstance[segmentos];
            for (int i = 0; i < segmentos; i++)
            {
                float ang = (i / (float)segmentos) * Mathf.PI * 2f;
                combines[i] = new CombineInstance
                {
                    mesh = cubo,
                    transform = Matrix4x4.TRS(
                        new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r),
                        Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f),
                        new Vector3(largoSeg, 0.012f, 0.085f)),
                };
            }
            cacheAroRespuesta = GuardarCombinacionComun(ruta, "AroRespuesta_10", combines);
            return cacheAroRespuesta;
        }

        static Mesh ObtenerCuboUnidad()
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh m = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);
            return m;
        }

        static Mesh GuardarCombinacionComun(string ruta, string nombre, CombineInstance[] combines)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta) ?? CarpetaComunes);
            Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (!malla)
            {
                malla = new Mesh { name = nombre };
                AssetDatabase.CreateAsset(malla, ruta);
            }
            else
            {
                malla.Clear();
            }
            malla.CombineMeshes(combines, mergeSubMeshes: true, useMatrices: true, hasLightmapData: false);
            malla.tangents = null; // Ningún shader del juego las usa.
            malla.RecalculateBounds();
            EditorUtility.SetDirty(malla);
            return malla;
        }

        /// <summary>Crea una pieza con una malla compartida ligera, sin colisionador ni sombra opcional.</summary>
        public static Transform PiezaMalla(
            string nombre, Transform padre, Mesh malla, Vector3 pos, Vector3 escala, Material m,
            bool proyectarSombra = true, bool recibirSombra = true)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = proyectarSombra ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = recibirSombra;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return go.transform;
        }

        // =====================================================================
        // COMBINACIÓN ESPACIAL DE MALLAS ESTÁTICAS (PRESERVA TINTA Y FRANJAS)
        // =====================================================================

        /// <summary>
        /// Combina una lista de <see cref="MeshFilter"/> estáticos agrupados por zona espacial, material y sombra.
        /// Nunca combina materiales con <c>_Franjas != 0</c>, objetos con <c>MonoBehaviour</c>, prefabs
        /// (salvo autorización explícita) ni mallas no legibles. Las mallas resultantes se guardan en
        /// <c>Assets/PortSemblant/Escenas/Lotes/&lt;carpetaEscena&gt;/</c> con <c>isReadable = true</c>.
        /// Si <paramref name="separarColisionador"/> es cierto, los objetos que solo tienen colisionador + malla
        /// conservan su GameObject, nombre y Collider intactos y solo se retiran sus MeshFilter/MeshRenderer.
        /// </summary>
        public static int CombinarPorZonas(
            string carpetaEscena,
            string prefijoLote,
            Transform raizReferencia,
            IEnumerable<MeshFilter> candidatos,
            Func<MeshFilter, string> claveZona,
            Transform contenedorLotes = null,
            HashSet<Transform> protegidos = null,
            bool separarColisionador = false,
            bool permitirImpreso = false,
            bool limpiarSobrantes = false,
            bool limpiarContenedoresVacios = false)
        {
            if (!raizReferencia || candidatos == null) return 0;

            bool EstaProtegido(Transform t)
            {
                if (protegidos == null) return false;
                for (Transform cur = t; cur && cur != raizReferencia; cur = cur.parent)
                    if (protegidos.Contains(cur)) return true;
                return false;
            }

            var grupos = new Dictionary<(string zona, Material mat, ShadowCastingMode sombra, bool recSombra), List<MeshFilter>>();
            foreach (MeshFilter mf in candidatos)
            {
                if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
                GameObject go = mf.gameObject;
                if (!go.activeInHierarchy) continue;
                if (EstaProtegido(mf.transform)) continue;
                if (PrefabUtility.IsPartOfAnyPrefab(go)) continue;
                if (go.GetComponent<MonoBehaviour>() != null) continue;
                if (go.GetComponent<Animator>() != null) continue;

                bool tieneCol = go.GetComponent<Collider>() != null;
                bool tieneHijos = mf.transform.childCount > 0;
                if ((tieneCol || tieneHijos) && !separarColisionador) continue;

                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (!mr || !mr.enabled || mr.sharedMaterials.Length != 1 || !mr.sharedMaterial) continue;
                Material mat = mr.sharedMaterial;
                if (!mat.shader) continue;

                string sh = mat.shader.name;
                if (sh == "PortSemblant/Impreso" && !permitirImpreso) continue;
                if (sh == "PortSemblant/Grisalla" && mat.HasProperty(IdFranjas))
                {
                    Vector4 fr = mat.GetVector(IdFranjas);
                    if (fr.x != 0f || fr.y != 0f) continue;
                }

                string zona = claveZona != null ? (claveZona(mf) ?? "Z0") : "Z0";
                var clave = (zona, mat, mr.shadowCastingMode, mr.receiveShadows);
                if (!grupos.TryGetValue(clave, out List<MeshFilter> lista))
                {
                    lista = new List<MeshFilter>(32);
                    grupos[clave] = lista;
                }
                lista.Add(mf);
            }

            string dirLotes = CarpetaLotes + carpetaEscena + "/";
            Directory.CreateDirectory(dirLotes);

            var claves = new List<(string zona, Material mat, ShadowCastingMode sombra, bool recSombra)>(grupos.Keys);
            claves.Sort((a, b) =>
            {
                int cmp = string.CompareOrdinal(a.zona, b.zona);
                if (cmp != 0) return cmp;
                cmp = string.CompareOrdinal(a.mat.name, b.mat.name);
                if (cmp != 0) return cmp;
                cmp = a.sombra.CompareTo(b.sombra);
                return cmp != 0 ? cmp : a.recSombra.CompareTo(b.recSombra);
            });

            Transform padreLotes = contenedorLotes ? contenedorLotes : MaterialesBase.Contenedor($"Lotes_{prefijoLote}", raizReferencia);
            int indice = 0;
            int combinados = 0;

            foreach (var clave in claves)
            {
                List<MeshFilter> lista = grupos[clave];
                if (lista.Count < 2) continue;

                // Ubica el lote en el centroide de sus piezas para que OrigenObjeto() sea estable y distinto por zona.
                Vector3 centroMundo = Vector3.zero;
                for (int i = 0; i < lista.Count; i++)
                    centroMundo += lista[i].transform.position;
                centroMundo /= lista.Count;

                var goLote = new GameObject($"{prefijoLote}_{indice:D2}_{clave.zona}_{clave.mat.name}");
                goLote.transform.SetParent(padreLotes, false);
                goLote.transform.position = centroMundo;
                goLote.transform.rotation = Quaternion.identity;
                goLote.transform.localScale = Vector3.one;

                Matrix4x4 invLote = goLote.transform.worldToLocalMatrix;
                var combines = new CombineInstance[lista.Count];
                int totalVerts = 0;
                for (int i = 0; i < lista.Count; i++)
                {
                    MeshFilter mf = lista[i];
                    totalVerts += mf.sharedMesh.vertexCount;
                    combines[i] = new CombineInstance
                    {
                        mesh = mf.sharedMesh,
                        transform = invLote * mf.transform.localToWorldMatrix,
                    };
                }

                string nombreMalla = $"{prefijoLote}_{indice:D2}";
                string rutaMalla = dirLotes + nombreMalla + ".asset";
                Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(rutaMalla);
                if (!malla)
                {
                    malla = new Mesh { name = nombreMalla };
                    AssetDatabase.CreateAsset(malla, rutaMalla);
                }
                else
                {
                    malla.Clear();
                }

                malla.indexFormat = totalVerts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                malla.CombineMeshes(combines, mergeSubMeshes: true, useMatrices: true, hasLightmapData: false);
                malla.tangents = null; // Ningún shader del juego las usa.
                malla.RecalculateBounds();
                EditorUtility.SetDirty(malla);

                goLote.AddComponent<MeshFilter>().sharedMesh = malla;
                var mrLote = goLote.AddComponent<MeshRenderer>();
                mrLote.sharedMaterial = clave.mat;
                mrLote.shadowCastingMode = clave.sombra;
                mrLote.receiveShadows = clave.recSombra;
                mrLote.lightProbeUsage = LightProbeUsage.Off;
                mrLote.reflectionProbeUsage = ReflectionProbeUsage.Off;
                mrLote.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

                for (int i = 0; i < lista.Count; i++)
                {
                    MeshFilter mf = lista[i];
                    if (!mf) continue;
                    GameObject go = mf.gameObject;
                    bool mantenerGo = go.GetComponent<Collider>() != null || go.transform.childCount > 0;
                    if (mantenerGo)
                    {
                        MeshRenderer mr = go.GetComponent<MeshRenderer>();
                        if (mr) Object.DestroyImmediate(mr);
                        Object.DestroyImmediate(mf);
                    }
                    else
                    {
                        Object.DestroyImmediate(go);
                    }
                    combinados++;
                }

                indice++;
            }

            if (limpiarSobrantes)
                LimpiarLotesSobrantes(dirLotes, prefijoLote, indice);

            if (limpiarContenedoresVacios)
            {
                bool borro;
                do
                {
                    borro = false;
                    foreach (Transform t in raizReferencia.GetComponentsInChildren<Transform>(true))
                    {
                        if (!t || t == raizReferencia || t == padreLotes || EstaProtegido(t)) continue;
                        if (t.childCount > 0) continue;
                        if (PrefabUtility.IsPartOfAnyPrefab(t.gameObject)) continue;
                        if (t.GetComponents<Component>().Length > 1) continue;
                        Object.DestroyImmediate(t.gameObject);
                        borro = true;
                    }
                } while (borro);
            }

            return combinados;
        }

        public static void LimpiarLotesSobrantes(string dirLotes, string prefijoLote, int desdeIndice)
        {
            if (!Directory.Exists(dirLotes)) return;
            foreach (string archivo in Directory.GetFiles(dirLotes, $"{prefijoLote}_*.asset"))
            {
                string nombre = Path.GetFileNameWithoutExtension(archivo);
                string sufijo = nombre.Substring(prefijoLote.Length + 1);
                if (int.TryParse(sufijo, out int num) && num >= desdeIndice)
                    AssetDatabase.DeleteAsset(archivo.Replace('\\', '/'));
            }
        }

        // =====================================================================
        // HIGIENE DE SOMBRAS, SONDAS Y PERSONAJES (PREFABS Y ESCENAS)
        // =====================================================================

        /// <summary>
        /// Higiene segura sin impacto visual para cualquier escena recién construida:
        /// - Todo renderer con shader <c>PortSemblant/Impreso</c> apaga <c>shadowCastingMode</c> y <c>receiveShadows</c>
        ///   (el shader no tiene pase de sombra ni recibe sombras).
        /// - Apaga consultas de LightProbe, ReflectionProbe y MotionVectors en todos los renderers de escena
        ///   (la iluminación es plana sin sondas ni TAA).
        /// - Ajusta <see cref="SkinnedMeshRenderer"/> de habitantes/figurantes (nunca de Figura) con bounds holgados
        ///   y <c>updateWhenOffscreen = false</c>.
        /// </summary>
        public static void AplicarHigieneDeEscena(Scene escena)
        {
            if (!escena.IsValid()) return;
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r) continue;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

                    Material m = r.sharedMaterial;
                    if (m && m.shader && m.shader.name == "PortSemblant/Impreso")
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }

                    if (r is SkinnedMeshRenderer smr && !EsRendererDeFigura(smr.transform))
                        OptimizarSkinnedPersonaje(smr);
                }
            }
        }

        /// <summary>
        /// Optimiza un <see cref="SkinnedMeshRenderer"/> de personaje: desactiva el coste de recalcular bounds
        /// fuera de pantalla (<c>updateWhenOffscreen = false</c>) conservando el <c>localBounds</c> exacto del esqueleto
        /// (solo lo recalcula si está vacío o degenerado), y desactiva vectores de movimiento y sondas sin uso.
        /// </summary>
        public static bool OptimizarSkinnedPersonaje(SkinnedMeshRenderer smr)
        {
            if (!smr) return false;
            bool cambio = false;

            Vector3 extActual = smr.localBounds.extents;
            bool boundsDegenerados = extActual.x < 0.15f || extActual.y < 0.45f || extActual.z < 0.12f
                || extActual.x > 1.5f || extActual.y > 1.6f || extActual.z > 1.2f;
            if (boundsDegenerados)
            {
                Bounds deseado = CalcularBoundsHolgadosPersonaje(smr);
                if ((smr.localBounds.center - deseado.center).sqrMagnitude > 1e-4f ||
                    (smr.localBounds.size - deseado.size).sqrMagnitude > 1e-4f)
                {
                    smr.localBounds = deseado;
                    cambio = true;
                }
            }
            if (smr.updateWhenOffscreen)
            {
                smr.updateWhenOffscreen = false;
                cambio = true;
            }
            if (smr.skinnedMotionVectors)
            {
                smr.skinnedMotionVectors = false;
                cambio = true;
            }
            if (smr.motionVectorGenerationMode != MotionVectorGenerationMode.ForceNoMotion)
            {
                smr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                cambio = true;
            }
            if (smr.lightProbeUsage != LightProbeUsage.Off)
            {
                smr.lightProbeUsage = LightProbeUsage.Off;
                cambio = true;
            }
            if (smr.reflectionProbeUsage != ReflectionProbeUsage.Off)
            {
                smr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                cambio = true;
            }
            return cambio;
        }

        /// <summary>
        /// Aplica <see cref="OptimizarSkinnedPersonaje"/> a todos los prefabs bajo <paramref name="carpeta"/>
        /// (por defecto todos los de <c>Assets/PortSemblant/Personajes</c>).
        /// </summary>
        public static int OptimizarPrefabsDePersonajes(string carpeta = "Assets/PortSemblant/Personajes")
        {
            if (!AssetDatabase.IsValidFolder(carpeta)) return 0;
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { carpeta });
            int actualizados = 0;
            foreach (string guid in guids)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                GameObject contenido = PrefabUtility.LoadPrefabContents(ruta);
                if (!contenido) continue;
                try
                {
                    bool cambio = false;
                    foreach (SkinnedMeshRenderer smr in contenido.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        cambio |= OptimizarSkinnedPersonaje(smr);
                    if (cambio)
                    {
                        PrefabUtility.SaveAsPrefabAsset(contenido, ruta);
                        actualizados++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contenido);
                }
            }
            return actualizados;
        }

        /// <summary>Punto de entrada de batchmode para optimizar todos los prefabs de personajes.</summary>
        public static void EjecutarOptimizarPrefabsPersonajes()
        {
            int n = OptimizarPrefabsDePersonajes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[OptimizadorEscenas46] Prefabs de personajes optimizados: {n}.");
        }

        /// <summary>Activa <c>enableInstancing</c> en todos los materiales propios bajo <c>Assets/PortSemblant/Materiales</c> salvo el cielo.</summary>
        public static void ActivarInstanciadoEnMaterialesPropios()
        {
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/PortSemblant/Materiales" });
            int actualizados = 0;
            foreach (string guid in guids)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                if (!mat || !mat.shader) continue;
                if (mat.shader.name == "PortSemblant/CieloGrisalla") continue;
                if (!mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                    actualizados++;
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[OptimizadorEscenas46] Materiales propios actualizados con GPU Instancing: {actualizados}.");
        }

        /// <summary>Reconstruye únicamente Muelle.unity y Mercado.unity (con sonido y azoteas) y ejecuta la auditoría.</summary>
        public static void ReconstruirMuelleYMercado()
        {
            OptimizarPrefabsDePersonajes();
            var m = new MaterialesBase();
            FabricaDeModelos.PrepararMaterialesCompartidos();
            ConstruirMuelle.Ejecutar(m);
            ConstruirMundo1.ReconstruirSoloMercado();
            AuditarEscenas46.Ejecutar();
        }

        /// <summary>Reoptimiza prefabs de personajes, reconstruye BarrioViejo.unity y ejecuta la auditoría en un solo turno.</summary>
        public static void ReconstruirBarrioViejoYAuditar()
        {
            OptimizarPrefabsDePersonajes();
            AssetDatabase.SaveAssets();
            ConstruirMundo5.ReconstruirSoloBarrioViejo();
            AuditarEscenas46.Ejecutar();
        }

        /// <summary>Reconstruye Regreso.unity y ejecuta la auditoría en un solo turno.</summary>
        public static void ReconstruirRegresoYAuditar()
        {
            ConstruirMundo3.ReconstruirSoloRegreso();
            AuditarEscenas46.Ejecutar();
        }

        /// <summary>Optimiza los 51 prefabs conservando sus bounds exactos, reconstruye todas las escenas y audita.</summary>
        public static void ReconstruirTodoYAuditar()
        {
            OptimizarPrefabsDePersonajes();
            AssetDatabase.SaveAssets();
            ConstruirEscenas.Ejecutar();
            OptimizarPrefabsDePersonajes();
            AssetDatabase.SaveAssets();
            AuditarEscenas46.Ejecutar();
        }

        /// <summary>
        /// Evalúa experimentalmente StaticOcclusionCulling (Umbra) en Mercado y Pasaje sin guardar cambios
        /// en las escenas ni dejar artefactos binarios: mide tiempo de horneado, tamaño Umbra y comprueba
        /// si la carga aditiva sobre Base.unity (sin SetActiveScene) conserva o descarta los datos de ocultación.
        /// </summary>
        public static void EvaluarOcultacionExperimental()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== EXPERIMENTO DE OCULTACION (UMBRA) EQUIPO 46 ===");
            foreach (string nombre in new[] { "Mercado", "Pasaje" })
            {
                string ruta = MaterialesBase.CarpetaEscenas + nombre + ".unity";
                string carpetaOcc = MaterialesBase.CarpetaEscenas + nombre;
                bool existiaCarpeta = Directory.Exists(carpetaOcc);

                Scene sc = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
                int oclusores = 0, ocluidos = 0;
                foreach (GameObject raiz in sc.GetRootGameObjects())
                {
                    foreach (MeshRenderer mr in raiz.GetComponentsInChildren<MeshRenderer>(false))
                    {
                        if (!mr || !mr.enabled) continue;
                        if (mr.GetComponentInParent<PortSemblant.Juego.SignoEnEscena>(true) != null) continue;
                        if (mr.GetComponentInParent<PortSemblant.Juego.HabitanteEnEscena>(true) != null) continue;
                        if (mr.GetComponentInParent<PortSemblant.ZonaDeColor>(true) != null) continue;
                        if (mr.GetComponent<MonoBehaviour>() != null) continue;
                        Material mat = mr.sharedMaterial;
                        if (!mat || !mat.shader || mat.shader.name == "PortSemblant/Impreso") continue;
                        if (mat.HasProperty("_SoloConColor") && mat.GetFloat("_SoloConColor") > 0.5f) continue;

                        Vector3 sz = mr.bounds.size;
                        float dimMax = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
                        bool esOclusor = dimMax >= 2.5f && sz.y >= 2.0f;
                        var flags = GameObjectUtility.GetStaticEditorFlags(mr.gameObject);
                        flags |= StaticEditorFlags.OccludeeStatic;
                        if (esOclusor) { flags |= StaticEditorFlags.OccluderStatic; oclusores++; }
                        ocluidos++;
                        GameObjectUtility.SetStaticEditorFlags(mr.gameObject, flags);
                    }
                }

                var sw = Stopwatch.StartNew();
                bool ok = StaticOcclusionCulling.Compute();
                sw.Stop();
                int bytesSolo = StaticOcclusionCulling.umbraDataSize;

                // Comprueba carga aditiva real del juego: Base.unity como escena activa + mundo aditivo sin SetActiveScene.
                EditorSceneManager.OpenScene(MaterialesBase.CarpetaEscenas + "Base.unity", OpenSceneMode.Single);
                EditorSceneManager.OpenScene(ruta, OpenSceneMode.Additive);
                int bytesAditivoSinGuardar = StaticOcclusionCulling.umbraDataSize;

                // Limpieza total: restaura sin guardar la escena y borra datos temporales si se crearon.
                EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
                StaticOcclusionCulling.Clear();
                if (!existiaCarpeta && Directory.Exists(carpetaOcc))
                    AssetDatabase.DeleteAsset(carpetaOcc);

                sb.AppendLine($"Escena: {nombre} | Compute={ok} | Tiempo={sw.Elapsed.TotalSeconds:F2}s | Occluders={oclusores} | Occludees={ocluidos} | UmbraSolo={bytesSolo} B | UmbraAditivoSobreBase={bytesAditivoSinGuardar} B");
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/experimento-ocultacion-46.txt", sb.ToString());
            Debug.Log(sb.ToString());
        }

        public static Bounds CalcularBoundsHolgadosPersonaje(SkinnedMeshRenderer smr)
        {
            if (smr.sharedMesh && smr.rootBone)
            {
                Bounds mb = smr.sharedMesh.bounds;
                Matrix4x4 aRoot = smr.rootBone.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                Vector3 c = aRoot.MultiplyPoint3x4(mb.center);
                Vector3 ext = mb.extents;
                Vector3 r0 = aRoot.GetColumn(0), r1 = aRoot.GetColumn(1), r2 = aRoot.GetColumn(2);
                Vector3 extRoot = new(
                    Mathf.Abs(r0.x) * ext.x + Mathf.Abs(r1.x) * ext.y + Mathf.Abs(r2.x) * ext.z,
                    Mathf.Abs(r0.y) * ext.x + Mathf.Abs(r1.y) * ext.y + Mathf.Abs(r2.y) * ext.z,
                    Mathf.Abs(r0.z) * ext.x + Mathf.Abs(r1.z) * ext.y + Mathf.Abs(r2.z) * ext.z);
                extRoot = new Vector3(
                    Mathf.Max(extRoot.x + 0.02f, 0.25f),
                    Mathf.Max(extRoot.y + 0.06f, 0.70f),
                    Mathf.Max(extRoot.z + 0.01f, 0.22f));
                return new Bounds(c, extRoot * 2f);
            }
            Bounds b = smr.localBounds;
            Vector3 e = b.extents;
            return new Bounds(b.center, new Vector3(
                Mathf.Max(e.x + 0.02f, 0.25f),
                Mathf.Max(e.y + 0.06f, 0.70f),
                Mathf.Max(e.z + 0.01f, 0.22f)) * 2f);
        }

        public static void ApagarSombraEn(Transform t, bool tambienRecibir = false)
        {
            if (!t) return;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (!r) continue;
                r.shadowCastingMode = ShadowCastingMode.Off;
                if (tambienRecibir) r.receiveShadows = false;
            }
        }

        static bool EsRendererDeFigura(Transform t)
        {
            for (Transform cur = t; cur; cur = cur.parent)
                if (cur.GetComponent<FiguraEterea>() != null) return true;
            return false;
        }

        // =====================================================================
        // CONSTRUCCIÓN DE ICOSFERA
        // =====================================================================

        static Mesh AsegurarIcosfera(string nombre, int subdivisiones)
        {
            string ruta = CarpetaComunes + nombre + ".asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount > 0 && existente.isReadable)
                return existente;

            float phi = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var verts = new List<Vector3>
            {
                new Vector3(-1,  phi, 0).normalized, new Vector3( 1,  phi, 0).normalized,
                new Vector3(-1, -phi, 0).normalized, new Vector3( 1, -phi, 0).normalized,
                new Vector3( 0, -1,  phi).normalized, new Vector3( 0,  1,  phi).normalized,
                new Vector3( 0, -1, -phi).normalized, new Vector3( 0,  1, -phi).normalized,
                new Vector3( phi, 0, -1).normalized, new Vector3( phi, 0,  1).normalized,
                new Vector3(-phi, 0, -1).normalized, new Vector3(-phi, 0,  1).normalized,
            };

            var tris = new List<int>
            {
                0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
                1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
                3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
                4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1,
            };

            for (int s = 0; s < subdivisiones; s++)
            {
                var cache = new Dictionary<long, int>();
                var nuevos = new List<int>(tris.Count * 4);
                int PuntoMedio(int a, int b)
                {
                    long menor = a < b ? a : b;
                    long mayor = a < b ? b : a;
                    long clave = (menor << 32) | mayor;
                    if (cache.TryGetValue(clave, out int idx)) return idx;
                    Vector3 m = (verts[a] + verts[b]).normalized;
                    idx = verts.Count;
                    verts.Add(m);
                    cache[clave] = idx;
                    return idx;
                }

                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = PuntoMedio(a, b);
                    int bc = PuntoMedio(b, c);
                    int ca = PuntoMedio(c, a);
                    nuevos.Add(a); nuevos.Add(ab); nuevos.Add(ca);
                    nuevos.Add(b); nuevos.Add(bc); nuevos.Add(ab);
                    nuevos.Add(c); nuevos.Add(ca); nuevos.Add(bc);
                    nuevos.Add(ab); nuevos.Add(bc); nuevos.Add(ca);
                }
                tris = nuevos;
            }

            // Radio 0.5 (diámetro 1.0, igual que PrimitiveType.Sphere).
            var pos = new Vector3[verts.Count];
            var norms = new Vector3[verts.Count];
            var uvs = new Vector2[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 n = verts[i].normalized;
                norms[i] = n;
                pos[i] = n * 0.5f;
                uvs[i] = new Vector2(0.5f + Mathf.Atan2(n.z, n.x) / (2f * Mathf.PI), 0.5f + Mathf.Asin(Mathf.Clamp(n.y, -1f, 1f)) / Mathf.PI);
            }

            return GuardarMallaAsset(ruta, nombre, pos, norms, uvs, tris.ToArray());
        }

        static Mesh GuardarMallaAsset(string ruta, string nombre, Vector3[] verts, Vector3[] norms, Vector2[] uvs, int[] tris)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta) ?? CarpetaComunes);
            Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (!malla)
            {
                malla = new Mesh { name = nombre };
                AssetDatabase.CreateAsset(malla, ruta);
            }
            else
            {
                malla.Clear();
            }
            malla.indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            malla.vertices = verts;
            malla.normals = norms;
            malla.uv = uvs;
            malla.triangles = tris;
            malla.RecalculateBounds();
            EditorUtility.SetDirty(malla);
            return malla;
        }
    }
}
