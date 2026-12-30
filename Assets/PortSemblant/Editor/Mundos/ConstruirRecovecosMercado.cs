using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Juego;
using PortSemblant.Mercado;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Construye las dos zonas detrás de los puestos del Mercado de Hierro (x en ±[12,5..21], z en [10,8..43,2]):
    /// - Oeste: el callejón de quienes pintan (casas traseras con ventanas/enredaderas, tabiques con vanos, W1..W5).
    /// - Este: la orilla de atrás (tablones sobre el agua, pilotes, muelle corto, tabiques abiertos, E1..E5).
    /// Cada recoveco agrupa entre 14 y 18 objetos temáticos a tres alturas, algo en movimiento, posturas
    /// variadas en sus dos figurantes y una ZonaDeColor propia (radio 5,2 m) que tiñe el recoveco entero.
    /// </summary>
    public static partial class ConstruirRecovecosMercado
    {
        public const string CarpetaTexturasMercado = "Assets/PortSemblant/Texturas/Mercado/";
        public const string CarpetaMaterialesMercado = "Assets/PortSemblant/Materiales/Mercado/";

        // Diez paletas distintas (una por recoveco) para que cada rincón florezca con pigmentos propios al oír su charla.
        static readonly Color[] PaletaW1Pez =
        {
            new(0.86f, 0.34f, 0.20f), new(0.94f, 0.72f, 0.24f), new(0.20f, 0.44f, 0.68f), new(0.95f, 0.89f, 0.76f),
        };
        static readonly Color[] PaletaW2Palabra =
        {
            new(0.78f, 0.56f, 0.20f), new(0.32f, 0.48f, 0.58f), new(0.76f, 0.36f, 0.26f), new(0.93f, 0.88f, 0.75f),
        };
        static readonly Color[] PaletaW3Humo =
        {
            new(0.88f, 0.44f, 0.14f), new(0.68f, 0.22f, 0.18f), new(0.46f, 0.34f, 0.44f), new(0.92f, 0.84f, 0.70f),
        };
        static readonly Color[] PaletaW4Plano =
        {
            new(0.18f, 0.42f, 0.66f), new(0.34f, 0.64f, 0.68f), new(0.66f, 0.48f, 0.28f), new(0.92f, 0.91f, 0.84f),
        };
        static readonly Color[] PaletaW5Retrato =
        {
            new(0.58f, 0.28f, 0.44f), new(0.44f, 0.58f, 0.42f), new(0.84f, 0.54f, 0.46f), new(0.94f, 0.88f, 0.82f),
        };
        static readonly Color[] PaletaE1Gusto =
        {
            new(0.72f, 0.20f, 0.30f), new(0.24f, 0.60f, 0.62f), new(0.90f, 0.70f, 0.26f), new(0.94f, 0.90f, 0.80f),
        };
        static readonly Color[] PaletaE2Original =
        {
            new(0.78f, 0.38f, 0.22f), new(0.28f, 0.52f, 0.68f), new(0.86f, 0.66f, 0.36f), new(0.92f, 0.87f, 0.78f),
        };
        static readonly Color[] PaletaE3Gesto =
        {
            new(0.16f, 0.48f, 0.62f), new(0.30f, 0.70f, 0.60f), new(0.90f, 0.46f, 0.36f), new(0.88f, 0.91f, 0.85f),
        };
        static readonly Color[] PaletaE4Firma =
        {
            new(0.24f, 0.30f, 0.62f), new(0.32f, 0.54f, 0.38f), new(0.78f, 0.22f, 0.28f), new(0.94f, 0.88f, 0.74f),
        };
        static readonly Color[] PaletaE5Girasol =
        {
            new(0.95f, 0.74f, 0.12f), new(0.28f, 0.62f, 0.34f), new(0.84f, 0.42f, 0.16f), new(0.95f, 0.90f, 0.74f),
        };

        sealed class ContextoAnimacion
        {
            public readonly List<Transform> Telas = new(24);
            public readonly List<Transform> HumosChimenea = new(8);
            public Vector3 OrigenHumoChimenea;
            public readonly List<Transform> HumosOlla = new(6);
            public Vector3 OrigenHumoOlla;
            public readonly List<Transform> Lamparas = new(6);
            public readonly List<Transform> Gatos = new(2);
            public readonly List<Transform> Pajaros = new(6);
            public readonly List<Transform> FlotantesAgua = new(4);
            public readonly List<Transform> Girasoles = new(8);
        }

        sealed class MaterialesRecovecos
        {
            public MaterialesBase Base;
            public Material Piedra;
            public Material PiedraClara;
            public Material Madera;
            public Material MaderaOsc;
            public Material MaderaEst;
            public Material Hierro;
            public Material Tela;
            public Material TelaToldo;
            public Material Cuerda;
            public Material Acento;
            public Material Hoja;
            public Material Barro;
            public Material ManchaA;
            public Material ManchaB;
            public Material CartelRasgado;
        }

        public static void ConstruirEnMercado(Transform raizMercado, MaterialesBase m)
        {
            Directory.CreateDirectory(CarpetaMaterialesMercado);
            ImportarTexturasMercado();

            Transform cont = MaterialesBase.Contenedor("Recovecos del mercado", raizMercado);

            var mr = new MaterialesRecovecos
            {
                Base = m,
                Piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Medio,
                PiedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro,
                Madera = FabricaDeModelos.MaterialModelo("Modelo_Madera") ?? m.Mostrador,
                MaderaOsc = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro,
                MaderaEst = FabricaDeModelos.MaterialModelo("Modelo_Madera_Estructura") ?? m.Claro,
                Hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta,
                Tela = FabricaDeModelos.MaterialModelo("Modelo_Tela") ?? m.Toldo,
                TelaToldo = FabricaDeModelos.MaterialModelo("Modelo_Tela_Toldo") ?? m.Toldo,
                Cuerda = FabricaDeModelos.MaterialModelo("Modelo_Cuerda") ?? m.Tinta,
                Acento = FabricaDeModelos.MaterialModelo("Modelo_Pescado") ?? m.Pescado,
                Hoja = MaterialGrisallaRecoveco("Mat_Rec_Hoja", 0.44f, pigmento: 1),
                Barro = MaterialGrisallaRecoveco("Mat_Rec_Barro", 0.56f, pigmento: 0),
                ManchaA = MaterialGrisallaRecoveco("Mat_Rec_ManchaA", 0.48f, pigmento: 0),
                ManchaB = MaterialGrisallaRecoveco("Mat_Rec_ManchaB", 0.58f, pigmento: 2),
                CartelRasgado = MaterialGrisallaPintado("Mat_Arte_CartelRasgado", "M1_Arte_cartel_rasgado", 0.90f, 0.14f, 0.52f, 3, 0, 2, false),
            };

            Dictionary<string, GameObject> prefJuego = ConstruirMercadoEscondites.AsegurarPrefabs();
            var animCtx = new ContextoAnimacion();

            // 1. Callejón oeste: casas traseras + tabiques rotos con vanos/estantes/enredaderas + W1..W5.
            ConstruirCallejonOeste(cont, mr, prefJuego, animCtx);

            // 2. Orilla este: agua portuaria, tablones, pilotes, tabiques abiertos + E1..E5.
            ConstruirOrillaEste(cont, mr, prefJuego, animCtx);

            // 3. Las 10 conversaciones (20 figurantes distintos con posturas variadas y 10 paletas únicas).
            ConstruirLasDiezConversaciones(cont);

            // 4. Las 12 cosas tirables nuevas en los recovecos (sin tocar sus ubicaciones ni sorpresas).
            ConstruirDoceTirablesEnRecovecos(cont, m, prefJuego, mr.Madera, mr.MaderaOsc, mr.Cuerda, mr.Tela);

            // 5. Las 5 pizarras volteadas en los puestos (aprobadas en encargo 44: intactas).
            ConstruirPizarrasDePuestos(raizMercado, m, mr.MaderaOsc);

            // 6. Los 6 soportes del muro de hallazgos junto a la puerta norte (aprobado en encargo 44: intacto).
            ConstruirMuroDeHallazgos(cont, m);

            // 7. Animador unificado de vida en todos los recovecos (respeta Reducir movimiento).
            var anim = cont.gameObject.AddComponent<AnimadorEntornoRecovecos>();
            anim.ConfigurarEnEditor(
                animCtx.Telas.ToArray(),
                animCtx.HumosChimenea.ToArray(),
                animCtx.OrigenHumoChimenea,
                animCtx.HumosOlla.ToArray(),
                animCtx.OrigenHumoOlla,
                animCtx.Lamparas.ToArray(),
                animCtx.Gatos.ToArray(),
                animCtx.Pajaros.ToArray(),
                animCtx.FlotantesAgua.ToArray(),
                animCtx.Girasoles.ToArray());

            // 8. Combina la geometría decorativa estática sin colisión por material y sombra para mantener
            //    la carga de Mercado.unity liviana (< 45 ms) y el rendimiento sobrado a 2560 x 1440.
            CombinarDecoradoEstatico(cont, animCtx);
        }

        static void CombinarDecoradoEstatico(Transform cont, ContextoAnimacion animCtx)
        {
            var protegidos = new HashSet<Transform>();
            void Proteger(Transform t) { if (t) protegidos.Add(t); }
            Proteger(cont.Find("Conversaciones de los recovecos"));
            Proteger(cont.Find("Cosas tirables de los recovecos"));
            Proteger(cont.Find("MuroDeHallazgos"));
            foreach (Transform t in cont.GetComponentsInChildren<Transform>(true))
                if (t.name == "TablonesOrillaEste") Proteger(t);

            foreach (Transform t in animCtx.Telas) Proteger(t);
            foreach (Transform t in animCtx.HumosChimenea) Proteger(t);
            foreach (Transform t in animCtx.HumosOlla) Proteger(t);
            foreach (Transform t in animCtx.Lamparas) Proteger(t);
            foreach (Transform t in animCtx.Gatos) Proteger(t);
            foreach (Transform t in animCtx.Pajaros) Proteger(t);
            foreach (Transform t in animCtx.FlotantesAgua) Proteger(t);
            foreach (Transform t in animCtx.Girasoles) Proteger(t);

            bool EstaProtegido(Transform t)
            {
                for (Transform cur = t; cur && cur != cont; cur = cur.parent)
                    if (protegidos.Contains(cur)) return true;
                return false;
            }

            // Agrupa separando lado oeste y lado este para no crear AABB que crucen la nave central
            // (frustum culling limpio y sin interferir con las pruebas de encuadre de los puestos).
            var grupos = new Dictionary<(bool ladoOeste, Material mat, ShadowCastingMode sombra), List<MeshFilter>>();
            foreach (MeshFilter mf in cont.GetComponentsInChildren<MeshFilter>(false))
            {
                if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
                GameObject go = mf.gameObject;
                if (EstaProtegido(mf.transform)) continue;
                if (mf.transform.childCount > 0) continue;
                if (PrefabUtility.IsPartOfAnyPrefab(go)) continue;
                if (go.GetComponent<Collider>() != null) continue;
                if (go.GetComponent<MonoBehaviour>() != null) continue;

                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (!mr || !mr.enabled || mr.sharedMaterials.Length != 1 || !mr.sharedMaterial) continue;

                bool ladoOeste = mf.transform.position.x < 0f;
                var clave = (ladoOeste, mr.sharedMaterial, mr.shadowCastingMode);
                if (!grupos.TryGetValue(clave, out List<MeshFilter> lista))
                {
                    lista = new List<MeshFilter>(64);
                    grupos[clave] = lista;
                }
                lista.Add(mf);
            }

            Transform lotes = MaterialesBase.Contenedor("Decorado combinado de recovecos", cont);
            Matrix4x4 invCont = lotes.worldToLocalMatrix;
            Directory.CreateDirectory("Assets/PortSemblant/Mallas");

            var clavesOrdenadas = new List<(bool ladoOeste, Material mat, ShadowCastingMode sombra)>(grupos.Keys);
            clavesOrdenadas.Sort((a, b) =>
            {
                int cmpLado = a.ladoOeste.CompareTo(b.ladoOeste);
                if (cmpLado != 0) return cmpLado;
                int cmp = string.CompareOrdinal(a.mat.name, b.mat.name);
                return cmp != 0 ? cmp : a.sombra.CompareTo(b.sombra);
            });

            int indiceLote = 0;
            foreach (var clave in clavesOrdenadas)
            {
                List<MeshFilter> lista = grupos[clave];
                if (lista.Count < 2) continue;

                var combines = new CombineInstance[lista.Count];
                int totalVerts = 0;
                for (int i = 0; i < lista.Count; i++)
                {
                    MeshFilter mf = lista[i];
                    totalVerts += mf.sharedMesh.vertexCount;
                    combines[i] = new CombineInstance
                    {
                        mesh = mf.sharedMesh,
                        transform = invCont * mf.transform.localToWorldMatrix,
                    };
                }

                string rutaMalla = $"Assets/PortSemblant/Mallas/Recoveco_Lote_{indiceLote:D2}.asset";
                Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(rutaMalla);
                if (!malla)
                {
                    malla = new Mesh { name = $"Recoveco_Lote_{indiceLote:D2}" };
                    AssetDatabase.CreateAsset(malla, rutaMalla);
                }
                else
                {
                    malla.Clear();
                }

                malla.indexFormat = totalVerts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                malla.CombineMeshes(combines, mergeSubMeshes: true, useMatrices: true);
                malla.RecalculateBounds();
                EditorUtility.SetDirty(malla);

                string sufLado = clave.ladoOeste ? "Oeste" : "Este";
                var goLote = new GameObject($"Lote_{indiceLote:D2}_{sufLado}_{clave.mat.name}");
                goLote.transform.SetParent(lotes, false);
                goLote.isStatic = true;
                goLote.AddComponent<MeshFilter>().sharedMesh = malla;
                var mrLote = goLote.AddComponent<MeshRenderer>();
                mrLote.sharedMaterial = clave.mat;
                mrLote.shadowCastingMode = clave.sombra;

                for (int i = 0; i < lista.Count; i++)
                    Object.DestroyImmediate(lista[i].gameObject);

                indiceLote++;
            }

            // Elimina mallas sobrantes de corridas anteriores si bajó el número de lotes.
            for (int extra = indiceLote; extra < 80; extra++)
            {
                string sobrante = $"Assets/PortSemblant/Mallas/Recoveco_Lote_{extra:D2}.asset";
                if (File.Exists(sobrante)) AssetDatabase.DeleteAsset(sobrante);
            }

            // Limpia contenedores vacíos que quedaron sin hijos ni componentes tras combinar sus piezas.
            bool borro;
            do
            {
                borro = false;
                foreach (Transform t in cont.GetComponentsInChildren<Transform>(true))
                {
                    if (!t || t == cont || t == lotes || EstaProtegido(t)) continue;
                    if (t.childCount > 0) continue;
                    if (PrefabUtility.IsPartOfAnyPrefab(t.gameObject)) continue;
                    if (t.GetComponents<Component>().Length > 1) continue;
                    Object.DestroyImmediate(t.gameObject);
                    borro = true;
                }
            } while (borro);
        }

        static Material MaterialGrisallaRecoveco(string nombreMat, float valor, int pigmento)
        {
            Directory.CreateDirectory(CarpetaMaterialesMercado);
            string ruta = CarpetaMaterialesMercado + nombreMat + ".mat";
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = sh;
            mat.SetFloat("_Valor", valor);
            mat.SetFloat("_Pigmento", pigmento);
            mat.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            mat.SetFloat("_SoloConColor", 0f);
            mat.DisableKeyword("_SOLOCONCOLOR_ON");
            mat.DisableKeyword("_TRAZOTEXTO_ON");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Crea o actualiza un material PortSemblant/Grisalla con trazo pintado (_TRAZOTEXTO_ON).</summary>
        public static Material MaterialGrisallaPintado(
            string nombreMat,
            string nombreTextura,
            float valorFondo,
            float valorTrazo,
            float valorAcento,
            int pigFondo,
            int pigTrazo,
            int pigAcento,
            bool soloConColor)
        {
            Directory.CreateDirectory(CarpetaMaterialesMercado);
            string ruta = CarpetaMaterialesMercado + nombreMat + ".mat";
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) throw new InvalidOperationException("Falta el shader PortSemblant/Grisalla");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = sh;
            Texture2D tex = MaterialesBase.ImportarLamina(CarpetaTexturasMercado + nombreTextura + ".png");
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Valor", valorFondo);
            mat.SetFloat("_ValorTrazo", valorTrazo);
            mat.SetFloat("_ValorAcento", valorAcento);
            mat.SetFloat("_Pigmento", pigFondo);
            mat.SetFloat("_PigmentoTrazo", pigTrazo);
            mat.SetFloat("_PigmentoAcento", pigAcento);
            mat.SetFloat("_SoloConColor", soloConColor ? 1f : 0f);
            mat.EnableKeyword("_TRAZOTEXTO_ON");
            if (soloConColor) mat.EnableKeyword("_SOLOCONCOLOR_ON");
            else mat.DisableKeyword("_SOLOCONCOLOR_ON");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void ImportarTexturasMercado()
        {
            if (!Directory.Exists(CarpetaTexturasMercado)) return;
            foreach (string ruta in Directory.GetFiles(CarpetaTexturasMercado, "*.png"))
                MaterialesBase.ImportarLamina(ruta.Replace('\\', '/'));
        }

        // =========================================================================
        // 1. ZONA OESTE: EL CALLEJÓN DE QUIENES PINTAN (x in [-21, -12.5], z in [11, 43])
        // =========================================================================

        static void ConstruirCallejonOeste(
            Transform padre, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform oeste = MaterialesBase.Contenedor("Zona Oeste: Callejón de quienes pintan", padre);

            var casas = new (float z, float fondo, float alto)[]
            {
                (14.0f, 6.4f, 6.6f),
                (20.6f, 6.6f, 7.6f),
                (27.4f, 6.8f, 6.8f),
                (34.2f, 6.8f, 8.0f),
                (40.8f, 6.2f, 7.0f),
            };
            for (int i = 0; i < casas.Length; i++)
            {
                var c = casas[i];
                Material matFach = i % 2 == 0 ? mr.PiedraClara : mr.Piedra;
                Transform casa = MaterialesBase.Contenedor("CasaCallejon_" + i, oeste);
                casa.localPosition = new Vector3(-24.0f, 0f, c.z);
                MaterialesBase.Caja("CuerpoCasa", casa, 0f, c.alto * 0.5f, 0f, 5.6f, c.alto, c.fondo + 0.45f, matFach, true);
                SinSombra(MaterialesBase.Caja("ZocaloCasa", casa, 2.82f, 0.45f, 0f, 0.14f, 0.90f, c.fondo + 0.45f, mr.Piedra, false));
                SinSombra(MaterialesBase.Caja("CornisaCasa", casa, 2.84f, c.alto - 0.12f, 0f, 0.28f, 0.24f, c.fondo, mr.MaderaOsc, false));
                MaterialesBase.Caja("TejadoCasa", casa, -0.1f, c.alto + 0.55f, 0f, 6.0f, 1.1f, c.fondo + 0.10f, mr.MaderaOsc, false)
                    .localRotation = Quaternion.Euler(0f, 0f, -8f);

                // Puerta trasera con dintel, postigos entreabiertos, repisa jardinera y manchas/enredadera en fachada.
                SinSombra(MaterialesBase.Caja("PuertaMarco", casa, 2.83f, 1.15f, -0.7f, 0.12f, 2.30f, 1.18f, mr.MaderaOsc, false));
                SinSombra(MaterialesBase.Caja("PuertaHoja", casa, 2.86f, 1.12f, -0.7f, 0.08f, 2.16f, 0.98f, mr.Madera, false));
                SinSombra(MaterialesBase.Caja("DintelPuerta", casa, 2.88f, 2.34f, -0.7f, 0.18f, 0.12f, 1.38f, mr.MaderaOsc, false));

                foreach (float wz in new[] { -1.35f, 1.35f })
                {
                    SinSombra(MaterialesBase.Caja("VentanaMarco", casa, 2.84f, 4.15f, wz, 0.12f, 1.35f, 1.05f, mr.MaderaOsc, false));
                    SinSombra(MaterialesBase.Caja("VentanaVidrio", casa, 2.86f, 4.15f, wz, 0.06f, 1.15f, 0.86f, mr.Hierro, false));
                    // Postigos entreabiertos rompiendo la simetría
                    Transform pI = SinSombra(MaterialesBase.Caja("PostigoI", casa, 2.94f, 4.15f, wz - 0.56f, 0.06f, 1.24f, 0.42f, mr.Madera, false));
                    pI.localRotation = Quaternion.Euler(0f, 26f + i * 7f, 0f);
                    Transform pD = SinSombra(MaterialesBase.Caja("PostigoD", casa, 2.94f, 4.15f, wz + 0.56f, 0.06f, 1.24f, 0.42f, mr.Madera, false));
                    pD.localRotation = Quaternion.Euler(0f, -22f - i * 5f, 0f);
                    SinSombra(MaterialesBase.Caja("RepisaVentana", casa, 2.94f, 3.44f, wz, 0.24f, 0.08f, 1.20f, mr.PiedraClara, false));
                }

                // Trepadoras y manchas de pintura rompiendo el muro trasero de cada casa.
                CrearEnredadera(casa, new Vector3(2.88f, 2.85f, i % 2 == 0 ? 1.85f : -2.10f), 90f, 1.65f, mr.Hoja, mr.MaderaOsc);
                if (i == 0 || i == 1 || i == 4)
                    CrearManchaPintura(casa, new Vector3(2.85f, 1.55f, 1.65f), 90f, i % 2 == 0 ? mr.ManchaA : mr.ManchaB, 0.85f);
            }

            // Cierres sur y norte del callejón (con repisas, carteles rasgados y trepadoras para no dejar paños lisos).
            Transform muroSur = MaterialesBase.Contenedor("MuroSurCallejon", oeste);
            muroSur.localPosition = new Vector3(-16.8f, 0f, 10.65f);
            MaterialesBase.Caja("Cuerpo", muroSur, 0f, 1.55f, 0f, 8.8f, 3.1f, 0.34f, mr.Piedra, true);
            SinSombra(MaterialesBase.Caja("Remate", muroSur, 0f, 3.14f, 0f, 8.9f, 0.14f, 0.44f, mr.MaderaOsc, false));
            CrearCartelRasgado(muroSur, new Vector3(-1.4f, 1.65f, 0.20f), 0f, 0.62f, 0.78f, mr.CartelRasgado, -5f);
            CrearEstanteConObjetos(muroSur, new Vector3(1.1f, 1.48f, 0.30f), 0f, 1.55f, mr);
            CrearEnredadera(muroSur, new Vector3(-2.6f, 2.65f, 0.22f), 0f, 1.30f, mr.Hoja, mr.MaderaOsc);

            Transform muroNorte = MaterialesBase.Contenedor("MuroNorteCallejon", oeste);
            muroNorte.localPosition = new Vector3(-16.8f, 0f, 43.35f);
            MaterialesBase.Caja("Cuerpo", muroNorte, 0f, 1.65f, 0f, 8.8f, 3.3f, 0.34f, mr.Piedra, true);
            SinSombra(MaterialesBase.Caja("Remate", muroNorte, 0f, 3.34f, 0f, 8.9f, 0.14f, 0.44f, mr.MaderaOsc, false));
            CrearEnredadera(muroNorte, new Vector3(-1.8f, 2.75f, -0.22f), 180f, 1.55f, mr.Hoja, mr.MaderaOsc);
            CrearEstanteConObjetos(muroNorte, new Vector3(0.9f, 1.55f, -0.30f), 180f, 1.60f, mr);

            // Faroles y banderolas de entrada en el borde este del callejón.
            FabricaDeModelos.Farol(oeste, new Vector3(-13.4f, 0f, 12.2f), 110f);
            FabricaDeModelos.Farol(oeste, new Vector3(-13.4f, 0f, 22.8f), 100f);
            FabricaDeModelos.Farol(oeste, new Vector3(-13.4f, 0f, 35.6f), 95f);

            anim.Telas.Add(CrearCortinaDeEntrada(oeste, "TelaEntradaOeste_1", new Vector3(-12.9f, 0f, 15.35f), 90f, mr.TelaToldo, mr.MaderaOsc));
            anim.Telas.Add(CrearCortinaDeEntrada(oeste, "TelaEntradaOeste_2", new Vector3(-12.9f, 0f, 25.55f), 90f, mr.Tela, mr.MaderaOsc));
            anim.Telas.Add(CrearCortinaDeEntrada(oeste, "TelaEntradaOeste_3", new Vector3(-12.9f, 0f, 38.65f), 90f, mr.TelaToldo, mr.MaderaOsc));

            // ---- Separadores en zigzag con vanos, estantes, carteles rasgados, manchas y enredaderas ----
            CrearTabiqueConVano(oeste, "Baffle_W1_W2", new Vector3(-18.2f, 0f, 17.2f), 5.8f, 2.72f, mr, mr.PiedraClara, conManchas: true, conEnredadera: true, conEstanteSur: true, conEstanteNorte: true, anim);
            CrearTabiqueCelosia(oeste, "Baffle_W2_W3", new Vector3(-15.1f, 0f, 23.2f), 4.9f, 2.60f, mr, mr.Tela, conManchas: true, anim);
            CrearTabiqueConVano(oeste, "Baffle_W3_W4", new Vector3(-18.2f, 0f, 29.8f), 5.8f, 2.75f, mr, mr.Piedra, conManchas: true, conEnredadera: true, conEstanteSur: true, conEstanteNorte: true, anim);
            CrearTabiqueCelosia(oeste, "Baffle_W4_W5", new Vector3(-15.1f, 0f, 36.0f), 5.0f, 2.60f, mr, mr.TelaToldo, conManchas: true, anim);

            // ---- Los 5 recovecos temáticos del oeste (15..18 objetos cada uno a 3 alturas) ----
            PoblarRecovecoW1PezPintado(oeste, mr, prefJuego, anim);
            PoblarRecovecoW2Palabra(oeste, mr, prefJuego, anim);
            PoblarRecovecoW3Humo(oeste, mr, prefJuego, anim);
            PoblarRecovecoW4Plano(oeste, mr, prefJuego, anim);
            PoblarRecovecoW5Retrato(oeste, mr, prefJuego, anim);
        }

        // =========================================================================
        // 2. ZONA ESTE: LA ORILLA DE ATRÁS (x in [12.5, 21], z in [11, 43])
        // =========================================================================

        static void ConstruirOrillaEste(
            Transform padre, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform este = MaterialesBase.Contenedor("Zona Este: Orilla de atrás", padre);

            MaterialesBase.Caja("MarOrillaEste", este, 111.0f, -1.15f, 28.0f, 197.2f, 0.22f, 36.2f, mr.Base.Mar, false);
            MaterialesBase.Caja("CantilPiedraEste", este, 12.55f, -0.60f, 28.0f, 0.36f, 1.22f, 36.2f, mr.Piedra, false);

            Transform muroSur = MaterialesBase.Contenedor("MuroSurOrilla", este);
            muroSur.localPosition = new Vector3(16.8f, 0f, 10.65f);
            MaterialesBase.Caja("Cuerpo", muroSur, 0f, 1.20f, 0f, 8.8f, 2.4f, 0.34f, mr.Piedra, true);
            SinSombra(MaterialesBase.Caja("Remate", muroSur, 0f, 2.44f, 0f, 8.9f, 0.12f, 0.42f, mr.MaderaOsc, false));
            CrearCartelRasgado(muroSur, new Vector3(-1.2f, 1.40f, 0.20f), 0f, 0.56f, 0.72f, mr.CartelRasgado, 6f);
            CrearEnredadera(muroSur, new Vector3(1.9f, 2.10f, 0.22f), 0f, 1.20f, mr.Hoja, mr.MaderaOsc);

            Transform muroNorte = MaterialesBase.Contenedor("MuroNorteOrilla", este);
            muroNorte.localPosition = new Vector3(16.8f, 0f, 43.35f);
            MaterialesBase.Caja("Cuerpo", muroNorte, 0f, 1.25f, 0f, 8.8f, 2.5f, 0.34f, mr.Piedra, true);
            SinSombra(MaterialesBase.Caja("Remate", muroNorte, 0f, 2.54f, 0f, 8.9f, 0.12f, 0.42f, mr.MaderaOsc, false));
            CrearEnredadera(muroNorte, new Vector3(1.5f, 2.25f, -0.22f), 180f, 1.35f, mr.Hoja, mr.MaderaOsc);
            CrearEstanteConObjetos(muroNorte, new Vector3(-1.2f, 1.40f, -0.28f), 180f, 1.50f, mr);

            // Tablones sobre el agua: el nombre incluye «Tablones» para pisadas de madera en PasosFigura.
            Transform deck = MaterialesBase.Contenedor("TablonesOrillaEste", este);
            Transform colSueloMadera = MaterialesBase.Caja("TablonesOrillaEste_Base", deck, 16.85f, -0.13f, 27.0f, 8.6f, 0.26f, 32.6f, mr.MaderaOsc, true);
            colSueloMadera.GetComponent<Renderer>().enabled = false;

            for (int i = 0; i < 8; i++)
            {
                float cz = 12.8f + i * 4.05f;
                Material matTabla = i % 2 == 0 ? mr.Madera : mr.MaderaEst;
                MaterialesBase.Caja("TablonesOrillaEste_Tramo_" + i, deck, 16.85f, -0.06f, cz, 8.55f, 0.12f, 3.92f, matTabla, false);
                SinSombra(MaterialesBase.Caja("VigaOrilla_" + i, deck, 16.85f, -0.22f, cz - 1.95f, 8.65f, 0.18f, 0.20f, mr.MaderaOsc, false));
                FabricaDeModelos.Pilote(deck, new Vector3(13.2f, -2.55f, cz), i * 31f);
                FabricaDeModelos.Pilote(deck, new Vector3(17.0f, -2.55f, cz), i * 47f + 15f);
                FabricaDeModelos.Pilote(deck, new Vector3(20.7f, -2.55f, cz), -i * 39f);
            }

            MaterialesBase.Caja("BordeMaderaAgua", deck, 21.08f, 0.12f, 27.0f, 0.24f, 0.24f, 32.6f, mr.MaderaOsc, false);
            for (int b = 0; b < 5; b++)
                FabricaDeModelos.Bolardo(este, new Vector3(20.65f, 0f, 13.4f + b * 6.8f), b * 23f);

            // El mar del Muelle subió a y = -0,78 (26 cm sobre MarOrillaEste en -1,04): elevamos los dos barcos esos 26 cm.
            FabricaDeModelos.Barco(este, new Vector3(44f, -1.89f, 20f), -12f, proyectarSombra: false);
            FabricaDeModelos.Barco(este, new Vector3(56f, -1.89f, 38f), 165f, proyectarSombra: false);

            FabricaDeModelos.Farol(este, new Vector3(13.4f, 0f, 12.2f), -110f);
            FabricaDeModelos.Farol(este, new Vector3(13.4f, 0f, 22.8f), -100f);
            FabricaDeModelos.Farol(este, new Vector3(13.4f, 0f, 37.0f), -95f);

            anim.Telas.Add(CrearCortinaDeEntrada(este, "RedEntradaEste_1", new Vector3(12.95f, 0f, 15.55f), -90f, mr.Tela, mr.MaderaOsc));
            anim.Telas.Add(CrearCortinaDeEntrada(este, "RedEntradaEste_2", new Vector3(12.95f, 0f, 25.55f), -90f, mr.TelaToldo, mr.MaderaOsc));
            anim.Telas.Add(CrearCortinaDeEntrada(este, "RedEntradaEste_3", new Vector3(12.95f, 0f, 39.65f), -90f, mr.Tela, mr.MaderaOsc));

            // ---- Separadores en zigzag con vanos, estantes, carteles rasgados y trepadoras ----
            CrearTabiqueCelosia(este, "Baffle_E1_E2", new Vector3(18.2f, 0f, 17.4f), 5.3f, 2.55f, mr, mr.Tela, conManchas: false, anim);
            CrearTabiqueConVano(este, "Baffle_E2_E3", new Vector3(15.1f, 0f, 23.2f), 5.0f, 2.55f, mr, mr.MaderaEst, conManchas: false, conEnredadera: true, conEstanteSur: true, conEstanteNorte: true, anim);
            CrearTabiqueCelosia(este, "Baffle_E3_E4", new Vector3(18.3f, 0f, 30.2f), 5.1f, 2.55f, mr, mr.Tela, conManchas: false, anim);
            CrearTabiqueConVano(este, "Baffle_E4_E5", new Vector3(15.05f, 0f, 37.2f), 4.9f, 2.55f, mr, mr.MaderaEst, conManchas: false, conEnredadera: true, conEstanteSur: true, conEstanteNorte: true, anim);

            // ---- Los 5 recovecos temáticos del este (15..18 objetos cada uno a 3 alturas) ----
            PoblarRecovecoE1Gusto(este, mr, prefJuego, anim);
            PoblarRecovecoE2Original(este, mr, prefJuego, anim);
            PoblarRecovecoE3Gesto(este, mr, prefJuego, anim);
            PoblarRecovecoE4Firma(este, mr, prefJuego, anim);
            PoblarRecovecoE5Girasol(este, mr, prefJuego, anim);
        }

        // =========================================================================
        // 3. DIEZ CONVERSACIONES (20 FIGURANTES DISTINTOS, POSTURAS VARIADAS, 10 PALETAS)
        // =========================================================================

        static void ConstruirLasDiezConversaciones(Transform padre)
        {
            Transform grupoRaiz = MaterialesBase.Contenedor("Conversaciones de los recovecos", padre);

            var grupos = new (
                string id,
                string prefA, Vector3 posA, PosturaFigurante postA, Vector3? miraA,
                string prefB, Vector3 posB, PosturaFigurante postB, Vector3? miraB,
                Vector3 centroZona, Color[] paleta, int semA, int semB)[]
            {
                // Oeste (5)
                ("charla.pez_pintado",
                    "Assets/PortSemblant/Personajes/Mundo2/QuienRepinta.prefab",       new(-16.55f, 0f, 14.35f), PosturaFigurante.Pintando,      new Vector3(-17.4f, 0f, 15.1f),
                    "Assets/PortSemblant/Personajes/Mundo3/TallerTelon.prefab",        new(-15.35f, 0f, 13.75f), PosturaFigurante.Apoyado,       null,
                    new(-16.9f, 1.2f, 14.2f), PaletaW1Pez, 101, 102),
                ("charla.palabra",
                    "Assets/PortSemblant/Personajes/Mundo3/QuienPusoNombre.prefab",    new(-18.0f, 0f, 20.6f),   PosturaFigurante.Sentado,       null,
                    "Assets/PortSemblant/Personajes/Mundo2/QuienEstibaCajas.prefab",   new(-16.1f, 0f, 19.9f),   PosturaFigurante.Sentado,       null,
                    new(-17.0f, 1.2f, 20.2f), PaletaW2Palabra, 103, 104),
                ("charla.humo",
                    "Assets/PortSemblant/Personajes/Mundo3/QuienLavaTazas.prefab",     new(-16.25f, 0f, 27.35f), PosturaFigurante.Agachado,      new Vector3(-14.6f, 0f, 27.6f),
                    "Assets/PortSemblant/Personajes/Mundo5/HabitanteVecino.prefab",    new(-16.15f, 0f, 25.95f), PosturaFigurante.InclinadoMesa, null,
                    new(-16.9f, 1.2f, 26.6f), PaletaW3Humo, 105, 106),
                ("charla.plano",
                    "Assets/PortSemblant/Personajes/Mundo2/HabitanteInventario.prefab", new(-18.85f, 0f, 32.75f), PosturaFigurante.InclinadoMesa, new Vector3(-20.1f, 0f, 33.2f),
                    "Assets/PortSemblant/Personajes/Mundo4/RespaldoPortSemblant.prefab", new(-17.65f, 0f, 34.15f), PosturaFigurante.Apoyado,     null,
                    new(-17.4f, 1.2f, 33.0f), PaletaW4Plano, 107, 108),
                ("charla.retrato",
                    "Assets/PortSemblant/Personajes/Mundo5/VecinaYaViviaAqui.prefab",  new(-16.85f, 0f, 39.45f), PosturaFigurante.Sentado,       new Vector3(-18.4f, 0f, 40.7f),
                    "Assets/PortSemblant/Personajes/Mundo3/QuienFotografia.prefab",    new(-17.45f, 0f, 41.35f), PosturaFigurante.Agachado,      new Vector3(-18.4f, 0f, 40.7f),
                    new(-17.2f, 1.2f, 40.2f), PaletaW5Retrato, 109, 110),

                // Este (5)
                ("charla.gusto",
                    "Assets/PortSemblant/Personajes/Mundo5/VecinaFachada.prefab",      new(15.45f, 0f, 14.75f),  PosturaFigurante.DePie,         new Vector3(13.25f, 0f, 15.6f),
                    "Assets/PortSemblant/Personajes/Mundo3/LaVendedora.prefab",        new(16.25f, 0f, 16.05f),  PosturaFigurante.Sentado,       new Vector3(13.25f, 0f, 15.6f),
                    new(16.6f, 1.2f, 14.8f), PaletaE1Gusto, 111, 112),
                ("charla.original",
                    "Assets/PortSemblant/Personajes/Mundo4/QuienAnotaCaja.prefab",     new(15.35f, 0f, 19.65f),  PosturaFigurante.Agachado,      new Vector3(16.8f, 0f, 20.1f),
                    "Assets/PortSemblant/Personajes/Mundo4/RespaldoLaOtraOrilla.prefab", new(15.45f, 0f, 21.15f), PosturaFigurante.Apoyado,      new Vector3(16.8f, 0f, 20.6f),
                    new(16.9f, 1.2f, 20.4f), PaletaE2Original, 113, 114),
                ("charla.gesto",
                    "Assets/PortSemblant/Personajes/Mundo4/AmbienteMandaA.prefab",     new(19.35f, 0f, 27.10f),  PosturaFigurante.Sentado,       new Vector3(18.6f, 0f, 28.4f),
                    "Assets/PortSemblant/Personajes/Mundo4/AmbienteMandaB.prefab",     new(19.35f, 0f, 28.70f),  PosturaFigurante.Sentado,       new Vector3(18.6f, 0f, 27.3f),
                    new(17.4f, 1.2f, 27.6f), PaletaE3Gesto, 115, 116),
                ("charla.firma",
                    "Assets/PortSemblant/Personajes/Mundo4/AmbienteLectorBib.prefab",  new(16.85f, 0f, 31.65f),  PosturaFigurante.InclinadoMesa, new Vector3(17.85f, 0f, 32.1f),
                    "Assets/PortSemblant/Personajes/Mundo4/QuienCuidaBiblioteca.prefab", new(18.85f, 0f, 32.75f), PosturaFigurante.Apoyado,      null,
                    new(17.2f, 1.2f, 33.2f), PaletaE4Firma, 117, 118),
                ("charla.girasol",
                    "Assets/PortSemblant/Personajes/Mundo2/QuienCultiva.prefab",       new(16.85f, 0f, 40.55f),  PosturaFigurante.Agachado,      new Vector3(18.2f, 0f, 41.2f),
                    "Assets/PortSemblant/Personajes/Mundo4/QuienCantaPlaza.prefab",    new(17.55f, 0f, 39.20f),  PosturaFigurante.Apoyado,       null,
                    new(17.2f, 1.2f, 40.4f), PaletaE5Girasol, 119, 120),
            };

            foreach (var g in grupos)
            {
                Transform raizGrupo = MaterialesBase.Contenedor("Charla · " + g.id, grupoRaiz);
                Vector3 centro = (g.posA + g.posB) * 0.5f;
                raizGrupo.position = centro;

                FiguranteConversacion figA = InstanciarFigurante(g.prefA, raizGrupo, g.posA, g.miraA ?? g.posB, "FiguranteA_" + g.id, g.semA, g.postA);
                FiguranteConversacion figB = InstanciarFigurante(g.prefB, raizGrupo, g.posB, g.miraB ?? g.posA, "FiguranteB_" + g.id, g.semB, g.postB);

                // ZonaDeColor de acuarela centrada en el recoveco (radio 5,2 m) para teñirlo entero al oír la charla.
                Vector3 offsetZonaLocal = g.centroZona - centro;
                ZonaDeColor zona = MaterialesBase.Zona(
                    raizGrupo, g.id, offsetZonaLocal,
                    ConversacionRecoveco.RadioColorRecoveco, null, Array.Empty<Renderer>(), g.paleta);

                var comp = raizGrupo.gameObject.AddComponent<ConversacionRecoveco>();
                comp.ConfigurarEnEditor(g.id, figA, figB, zona);
            }
        }

        static FiguranteConversacion InstanciarFigurante(
            string rutaPrefab, Transform padre, Vector3 posMundo, Vector3 mirarA, string nombre, int semillaVoz, PosturaFigurante postura)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab)
                throw new FileNotFoundException("Falta el prefab de personaje para conversación: " + rutaPrefab);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = nombre;
            go.transform.SetParent(padre, true);

            Vector3 dir = mirarA - posMundo;
            dir.y = 0f;
            Quaternion rot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.identity;
            go.transform.SetPositionAndRotation(posMundo, rot);
            go.transform.localScale = Vector3.one;

            // Conserva el vínculo al prefab de Mundo 2..5 y desactiva sus comportamientos de trabajo.
            foreach (HabitanteEnEscena hab in go.GetComponentsInChildren<HabitanteEnEscena>(true))
                hab.enabled = false;
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb is IComportamientoHabitante)
                    mb.enabled = false;
            foreach (Collider colPrev in go.GetComponentsInChildren<Collider>(true))
                colPrev.enabled = false;

            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.Replace('_', '.');
                if (n == "Objeto.D" || n == "Objeto.I")
                    t.localScale = Vector3.zero;
            }

            float altoCol = postura == PosturaFigurante.Agachado ? 1.24f : (postura == PosturaFigurante.Sentado ? 1.44f : 1.76f);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, altoCol * 0.5f, 0f);
            col.size = new Vector3(0.46f, altoCol, 0.46f);

            var fig = go.AddComponent<FiguranteConversacion>();
            fig.ConfigurarEnEditor(semillaVoz, postura);
            return fig;
        }

        // =========================================================================
        // 4. DOCE COSAS TIRABLES NUEVAS EN LOS RECOVECOS (LAS 12 SORPRESAS EXISTENTES)
        // =========================================================================

        static void ConstruirDoceTirablesEnRecovecos(
            Transform padre, MaterialesBase m, Dictionary<string, GameObject> prefJuego,
            Material madera, Material maderaOsc, Material cuerda, Material tela)
        {
            Transform grp = MaterialesBase.Contenedor("Cosas tirables de los recovecos", padre);

            GameObject pLona = prefJuego["mercado_lona"];
            GameObject pBarril = prefJuego["mercado_barril"];
            GameObject pGato = prefJuego["mercado_gato"];
            GameObject pZapato = prefJuego["mercado_zapato"];
            GameObject pBotella = prefJuego["mercado_botella"];
            GameObject pOlla = prefJuego["mercado_olla"];
            GameObject pCangrejo = prefJuego["mercado_cangrejo"];
            GameObject pPezVivo = FabricaDeModelos.CargarPrefab("Pez_Vivo");

            ConstruirMercadoEscondites.CrearPilaDeCajasTirable(grp, "rec_w1_cajas", new Vector3(-19.5f, 0f, 15.8f), 18f, madera, maderaOsc, TipoSorpresaMercado.TorreCajasCae, null);
            ConstruirMercadoEscondites.CrearBarrilTirable(grp, "rec_w2_barril", new Vector3(-19.4f, 0f, 18.6f), -22f, pBarril, TipoSorpresaMercado.ChorroBarril, null);
            ConstruirMercadoEscondites.CrearLonaTirable(grp, "rec_w3_lona", new Vector3(-19.4f, 0f, 27.6f), 28f, pLona, TipoSorpresaMercado.OllaRodando, pOlla, maderaOsc);
            ConstruirMercadoEscondites.CrearCuerdaDeMercado(grp, "rec_w3_cuerda", new Vector3(-19.3f, 0f, 25.0f), 90f, 2.2f, pOlla, maderaOsc, cuerda, tela, TipoSorpresaMercado.PajarosAlVuelo, null);
            ConstruirMercadoEscondites.CrearPilaDeCajasTirable(grp, "rec_w4_cajas", new Vector3(-14.6f, 0f, 32.2f), -16f, madera, maderaOsc, TipoSorpresaMercado.GatoCorriendo, pGato);
            ConstruirMercadoEscondites.CrearCestaTirable(grp, "rec_w5_cesta", new Vector3(-14.8f, 0f, 40.6f), 32f, m, TipoSorpresaMercado.ZapatoViejo, pZapato);
            ConstruirMercadoEscondites.CrearBarrilTirable(grp, "rec_w5_barril", new Vector3(-19.6f, 0f, 38.4f), 14f, pBarril, TipoSorpresaMercado.DurmienteBosteza, null);
            ConstruirMercadoEscondites.CrearBarrilTirable(grp, "rec_e1_barril", new Vector3(19.3f, 0f, 12.6f), -18f, pBarril, TipoSorpresaMercado.PezSalta, pPezVivo);
            ConstruirMercadoEscondites.CrearCestaTirable(grp, "rec_e2_cesta", new Vector3(19.3f, 0f, 21.8f), 25f, m, TipoSorpresaMercado.CangrejoLateral, pCangrejo);
            ConstruirMercadoEscondites.CrearPilaDeCajasTirable(grp, "rec_e3_cajas", new Vector3(14.3f, 0f, 28.8f), 12f, madera, maderaOsc, TipoSorpresaMercado.NubeDeSal, null);
            ConstruirMercadoEscondites.CrearLonaTirable(grp, "rec_e4_lona", new Vector3(14.2f, 0f, 32.4f), -24f, pLona, TipoSorpresaMercado.BotellaRodando, pBotella, maderaOsc);
            ConstruirMercadoEscondites.CrearCestaTirable(grp, "rec_e5_cesta", new Vector3(19.4f, 0f, 39.2f), -30f, m, TipoSorpresaMercado.NaranjasRodando, null);
        }

        // =========================================================================
        // 5. CINCO PIZARRAS VOLTEADAS EN LOS PUESTOS (APROBADAS EN ENCARGO 44)
        // =========================================================================

        static void ConstruirPizarrasDePuestos(Transform raizMercado, MaterialesBase m, Material maderaOsc)
        {
            // Apartadas al extremo lateral exterior y bajas para no tapar jamás el oficio desde el frente del puesto.
            var puestos = new (string nombreObj, string idSigno, float xLocal, float zLocal)[]
            {
                ("Puesto: Seca el pescado",   "seco",   -2.46f, 0.92f),
                ("Puesto: Lo trae vivo",      "vivo",    2.46f, 0.92f),
                ("Puesto: Lo fríe",           "frito",  -2.46f, 0.92f),
                ("Puesto: Solo vende hielo",  "hielo",   2.46f, 0.92f),
                ("Desarrollo: Los toldos",    "toldos",  2.02f, 1.15f),
            };

            Transform grpPizarras = MaterialesBase.Contenedor("Pizarras de los puestos", raizMercado);

            foreach (var (nombreObj, idSigno, xLocal, zLocal) in puestos)
            {
                Transform puesto = raizMercado.Find(nombreObj);
                if (!puesto) continue;

                Vector3 posMundo = puesto.TransformPoint(new Vector3(xLocal, 0f, zLocal));
                Quaternion rotMundo = puesto.rotation;

                Transform raiz = MaterialesBase.Contenedor("Pizarra_" + idSigno, grpPizarras);
                raiz.SetPositionAndRotation(posMundo, rotMundo);

                MaterialesBase.Caja("PiePizarra", raiz, 0f, 0.22f, 0f, 0.08f, 0.44f, 0.08f, maderaOsc, false);
                MaterialesBase.Caja("BasePizarra", raiz, 0f, 0.03f, 0f, 0.42f, 0.06f, 0.28f, maderaOsc, false);

                Transform pivote = MaterialesBase.Contenedor("PivotePizarra", raiz);
                pivote.localPosition = new Vector3(0f, 0.62f, 0f);

                MaterialesBase.Caja("TableroMadera", pivote, 0f, 0f, 0f, 0.62f, 0.40f, 0.040f, maderaOsc, false);

                Material matPizarra = MaterialGrisallaPintado(
                    "Mat_Pizarra_" + idSigno,
                    "M1_Pint_pizarra_" + idSigno,
                    valorFondo: 0.14f,
                    valorTrazo: 0.93f,
                    valorAcento: 0.84f,
                    pigFondo: 3,
                    pigTrazo: 3,
                    pigAcento: 3,
                    soloConColor: false);

                Transform caraTiza = MaterialesBase.Pieza(PrimitiveType.Quad, "CaraTiza_" + idSigno, pivote,
                    new Vector3(0f, 0f, 0.024f), new Vector3(0.56f, 0.35f, 1f), matPizarra, false);
                caraTiza.localRotation = Quaternion.Euler(0f, 180f, 0f);

                Transform ancla = new GameObject("AnclaHilo").transform;
                ancla.SetParent(raiz, false);
                ancla.localPosition = new Vector3(0f, 0.64f, 0.06f);

                var tirable = raiz.gameObject.AddComponent<CosaTirable>();
                tirable.ConfigurarEnEditor("pizarra_" + idSigno, FamiliaTirable.PilaDeCajas, pivote, ancla, 3.15f);

                var pizarra = raiz.gameObject.AddComponent<PizarraDePuesto>();
                pizarra.ConfigurarEnEditor(idSigno, pivote, cerrada: 180f, abierta: 0f);
                pivote.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        // =========================================================================
        // 6. MURO DE HALLAZGOS JUNTO A LA PUERTA DEL FONDO (APROBADO EN ENCARGO 44)
        // =========================================================================

        static void ConstruirMuroDeHallazgos(Transform padre, MaterialesBase m)
        {
            Transform muro = MaterialesBase.Contenedor("MuroDeHallazgos", padre);
            float[] xs = { 4.92f, 5.90f, 6.88f };
            float[] ys = { 2.30f, 1.54f };
            float[] giros = { -3.2f, 2.4f, -1.8f, 2.8f, -2.5f, 1.9f };

            Shader shHallazgo = Shader.Find("PortSemblant/HallazgoMuro");
            int idx = 0;
            for (int fila = 0; fila < 2; fila++)
            {
                for (int col = 0; col < 3; col++)
                {
                    string id = GestorHallazgosMercado.IdsHallazgos[idx];
                    Material matPin = CrearMaterialHallazgoMuro(id, idx + 1, shHallazgo, m.Papel);
                    Transform pin = MaterialesBase.Pieza(
                        PrimitiveType.Quad,
                        "Pin_" + id,
                        muro,
                        new Vector3(xs[col], ys[fila], 45.14f),
                        new Vector3(0.68f, 0.68f, 1f),
                        matPin,
                        false);
                    pin.localRotation = Quaternion.Euler(0f, 0f, giros[idx]);
                    pin.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    pin.gameObject.SetActive(false);
                    idx++;
                }
            }
        }

        static Material CrearMaterialHallazgoMuro(string idHallazgo, int indice, Shader sh, Material respaldo)
        {
            if (!sh) return respaldo;
            Directory.CreateDirectory(CarpetaMaterialesMercado);
            string rutaMat = CarpetaMaterialesMercado + "Mat_HallazgoMuro_" + idHallazgo.Substring(idHallazgo.Length - 2) + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
            if (!mat)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, rutaMat);
            }
            mat.shader = sh;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PortSemblant/Resources/Hallazgos/" + idHallazgo + ".png");
            if (tex) mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Opacidad", 1f);
            mat.SetFloat("_Semilla", indice);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
