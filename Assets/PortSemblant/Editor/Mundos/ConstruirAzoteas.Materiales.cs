using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    public static partial class ConstruirAzoteas
    {
        struct PaletaAzotea
        {
            public string Clave;
            public Color Primario;     // acento fuerte de tela / pintura
            public Color Secundario;   // contraste complementario
            public Color Acento;       // luz cálida / detalles
            public Color Suelo;        // baldosa / argamasa pintada
            public Color PretilInt;    // cara interior del pretil
            public Color Madera;       // madera cálida pintada
            public Color Barro;        // barro y cerámica
            public Color Hoja;         // verde vegetal vivo
            public Color Veta;         // color de la veta de CaminoDeTinta
            public bool EsNoche;
        }

        // 1. Mercado Sur (Sábana): amanecer cálido en ocre terracota, turquesa hondo y crema luminosa.
        static readonly PaletaAzotea PaletaSabana = new()
        {
            Clave = "Sabana",
            Primario = new Color(0.88f, 0.36f, 0.18f),
            Secundario = new Color(0.14f, 0.54f, 0.62f),
            Acento = new Color(0.95f, 0.74f, 0.22f),
            Suelo = new Color(0.92f, 0.80f, 0.62f),
            PretilInt = new Color(0.94f, 0.84f, 0.68f),
            Madera = new Color(0.68f, 0.44f, 0.24f),
            Barro = new Color(0.84f, 0.42f, 0.24f),
            Hoja = new Color(0.22f, 0.64f, 0.38f),
            Veta = new Color(0.88f, 0.34f, 0.18f),
            EsNoche = false,
        };

        // 2. Mercado Norte (Trenzar): buganvilla hondo, verde turquesa, oro suave y cal cálida.
        static readonly PaletaAzotea PaletaTrenzar = new()
        {
            Clave = "Trenzar",
            Primario = new Color(0.76f, 0.20f, 0.42f),
            Secundario = new Color(0.14f, 0.60f, 0.56f),
            Acento = new Color(0.94f, 0.72f, 0.22f),
            Suelo = new Color(0.90f, 0.84f, 0.72f),
            PretilInt = new Color(0.94f, 0.86f, 0.78f),
            Madera = new Color(0.64f, 0.42f, 0.26f),
            Barro = new Color(0.78f, 0.36f, 0.30f),
            Hoja = new Color(0.18f, 0.62f, 0.44f),
            Veta = new Color(0.76f, 0.20f, 0.44f),
            EsNoche = false,
        };

        // 3. Almacenes (Cocinar): azafrán, tomate bermellón, verde hierba y piedra tibia de media mañana.
        static readonly PaletaAzotea PaletaCocinar = new()
        {
            Clave = "Cocinar",
            Primario = new Color(0.86f, 0.28f, 0.18f),
            Secundario = new Color(0.20f, 0.56f, 0.40f),
            Acento = new Color(0.95f, 0.66f, 0.16f),
            Suelo = new Color(0.90f, 0.78f, 0.58f),
            PretilInt = new Color(0.92f, 0.82f, 0.64f),
            Madera = new Color(0.66f, 0.42f, 0.22f),
            Barro = new Color(0.82f, 0.34f, 0.20f),
            Hoja = new Color(0.24f, 0.62f, 0.32f),
            Veta = new Color(0.90f, 0.48f, 0.16f),
            EsNoche = false,
        };

        // 4. Barrio Viejo (Afinar, noche): ámbar de linterna, cerúleo marino, rosa viejo y crema tibia.
        static readonly PaletaAzotea PaletaAfinar = new()
        {
            Clave = "Afinar",
            Primario = new Color(0.96f, 0.66f, 0.18f),
            Secundario = new Color(0.18f, 0.58f, 0.76f),
            Acento = new Color(0.88f, 0.42f, 0.48f),
            Suelo = new Color(0.88f, 0.74f, 0.54f),
            PretilInt = new Color(0.86f, 0.76f, 0.62f),
            Madera = new Color(0.76f, 0.48f, 0.24f),
            Barro = new Color(0.86f, 0.46f, 0.34f),
            Hoja = new Color(0.24f, 0.66f, 0.48f),
            Veta = new Color(0.96f, 0.68f, 0.22f),
            EsNoche = true,
        };

        static readonly string[] NombresFbx =
        {
            "azotea_cesta_ropa",
            "azotea_taburete",
            "azotea_trenza_pelo",
            "azotea_peine_cuenco",
            "azotea_anafe_olla",
            "azotea_cuchara_madera",
            "azotea_cuatro",
            "azotea_cajon",
            "azotea_linterna",
            "azotea_maceta_planta",
            "azotea_alfombra",
            "azotea_tela_cornisa",
            "azotea_prenda_tendida",
            "azotea_tabla_cuencos",
            "azotea_vapor",
            "azotea_charco_agua",
            "azotea_ropa_suelo",
            "azotea_estera_cocina",
            "azotea_manta_retazos",
            "azotea_jardinera_hierbas",
            "azotea_maceta_alta_agave",
            "azotea_maceta_colgante",
            "azotea_rostro_a",
            "azotea_rostro_b",
            "azotea_rostro_c",
            "azotea_rostro_d",
        };

        static bool recursosListos;
        static readonly Dictionary<string, Material> cacheMat = new(StringComparer.Ordinal);
        static readonly Dictionary<string, GameObject> cacheFbx = new(StringComparer.Ordinal);

        static void PrepararRecursosAzoteas()
        {
            if (recursosListos) return;
            Directory.CreateDirectory(CarpetaMateriales);
            Directory.CreateDirectory(CarpetaMallas);
            cacheMat.Clear();
            cacheMatPorFirma.Clear();
            cacheFbx.Clear();

            ConfigurarImportacionModelos();
            ConfigurarImportacionSonidos();
            recursosListos = true;
        }

        static void ConfigurarImportacionModelos()
        {
            foreach (string nombre in NombresFbx)
            {
                string ruta = CarpetaModelos + nombre + ".fbx";
                if (!File.Exists(ruta))
                    throw new FileNotFoundException("[ConstruirAzoteas] Falta el modelo FBX: " + ruta);

                var imp = AssetImporter.GetAtPath(ruta) as ModelImporter;
                if (imp)
                {
                    bool dirty = false;
                    if (!imp.isReadable) { imp.isReadable = true; dirty = true; }
                    if (imp.importAnimation) { imp.importAnimation = false; dirty = true; }
                    if (imp.animationType != ModelImporterAnimationType.None)
                    {
                        imp.animationType = ModelImporterAnimationType.None;
                        dirty = true;
                    }
                    if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
                    {
                        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                        dirty = true;
                    }
                    if (dirty) imp.SaveAndReimport();
                }

                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                if (!go) throw new InvalidOperationException("[ConstruirAzoteas] No se pudo cargar el FBX: " + ruta);
                cacheFbx[nombre] = go;
            }
        }

        static void ConfigurarImportacionSonidos()
        {
            if (!Directory.Exists(CarpetaSonido)) return;
            foreach (string archivo in Directory.GetFiles(CarpetaSonido, "*.wav"))
            {
                string ruta = archivo.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(ruta) as AudioImporter;
                if (!imp) continue;
                if (ImportadorDePeso43.TryObtenerPerfilAudio(ruta, out ImportadorDePeso43.PerfilAudio perfil)
                    && ImportadorDePeso43.AplicarPerfilAudio(imp, perfil))
                    imp.SaveAndReimport();
            }
        }

        static AudioClip[] CargarClips(params string[] nombres)
        {
            var lista = new List<AudioClip>(nombres.Length);
            foreach (string n in nombres)
            {
                AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(CarpetaSonido + n + ".wav");
                if (c) lista.Add(c);
            }
            return lista.ToArray();
        }

        static readonly Dictionary<string, Material> cacheMatPorFirma = new(StringComparer.Ordinal);

        static string FirmaAzotea(float valor, Vector4 tinte) =>
            $"{Mathf.RoundToInt(valor * 1000f)}|{Mathf.RoundToInt(tinte.x * 1000f)}|{Mathf.RoundToInt(tinte.y * 1000f)}|{Mathf.RoundToInt(tinte.z * 1000f)}|{Mathf.RoundToInt(tinte.w * 1000f)}";

        static Material MaterialGris(string nombre, float valor)
        {
            if (cacheMat.TryGetValue(nombre, out Material existente) && existente)
                return existente;

            string firma = FirmaAzotea(valor, Vector4.zero);
            if (cacheMatPorFirma.TryGetValue(firma, out Material canonico) && canonico)
            {
                cacheMat[nombre] = canonico;
                return canonico;
            }

            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) throw new InvalidOperationException("Falta el shader PortSemblant/Grisalla");

            Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            bool nuevo = !m;
            if (nuevo)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, ruta);
            }
            bool cambio = nuevo
                || m.shader != sh
                || Mathf.Abs(m.GetFloat("_Valor") - valor) > 1e-4f
                || Mathf.Abs(m.GetFloat("_Pigmento") - 3f) > 1e-4f
                || m.GetVector("_TinteDirecto").sqrMagnitude > 1e-6f
                || !m.enableInstancing;
            if (cambio)
            {
                m.shader = sh;
                m.SetFloat("_Valor", valor);
                m.SetFloat("_Pigmento", 3f);
                m.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
                m.SetVector("_TinteDirecto", Vector4.zero);
                m.SetVector("_Franjas", Vector4.zero);
                m.SetFloat("_SoloConColor", 0f);
                m.DisableKeyword("_SOLOCONCOLOR_ON");
                m.DisableKeyword("_TRAZOTEXTO_ON");
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
            }
            cacheMat[nombre] = m;
            cacheMatPorFirma[firma] = m;
            return m;
        }

        /// <summary>
        /// Crea o actualiza un material <c>PortSemblant/Grisalla</c> con color vivo contenido mediante
        /// <c>_TinteDirecto</c> en espacio lineal, sin usar ni consumir plazas de <c>ZonaDeColor</c>.
        /// </summary>
        static Material MaterialPintado(string nombre, float valor, Color colorSrgb, float fuerza = 1f)
        {
            if (cacheMat.TryGetValue(nombre, out Material existente) && existente)
                return existente;

            Color lin = colorSrgb.linear;
            Vector4 tinte = new(lin.r, lin.g, lin.b, Mathf.Clamp01(fuerza));
            string firma = FirmaAzotea(valor, tinte);
            if (cacheMatPorFirma.TryGetValue(firma, out Material canonico) && canonico)
            {
                cacheMat[nombre] = canonico;
                return canonico;
            }

            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) throw new InvalidOperationException("Falta el shader PortSemblant/Grisalla");

            Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            bool nuevo = !m;
            if (nuevo)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, ruta);
            }
            bool cambio = nuevo
                || m.shader != sh
                || Mathf.Abs(m.GetFloat("_Valor") - valor) > 1e-4f
                || Mathf.Abs(m.GetFloat("_Pigmento") - 3f) > 1e-4f
                || (m.GetVector("_TinteDirecto") - tinte).sqrMagnitude > 1e-5f
                || !m.enableInstancing;
            if (cambio)
            {
                m.shader = sh;
                m.SetFloat("_Valor", valor);
                m.SetFloat("_Pigmento", 3f);
                m.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
                m.SetVector("_TinteDirecto", tinte);
                m.SetVector("_Franjas", Vector4.zero);
                m.SetFloat("_SoloConColor", 0f);
                m.DisableKeyword("_SOLOCONCOLOR_ON");
                m.DisableKeyword("_TRAZOTEXTO_ON");
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
            }
            cacheMat[nombre] = m;
            cacheMatPorFirma[firma] = m;
            return m;
        }

        static Material MaterialRanuraProp(string ranura, PaletaAzotea p)
        {
            float bonusNoche = p.EsNoche ? 0.12f : 0f;
            string clave = ranura.Split('.')[0].Trim().ToLowerInvariant();
            return clave switch
            {
                "madera" => MaterialPintado($"Az_{p.Clave}_Madera", Mathf.Min(0.82f, 0.56f + bonusNoche), p.Madera),
                "madera_oscura" => MaterialPintado($"Az_{p.Clave}_MaderaOsc", Mathf.Min(0.56f, 0.34f + bonusNoche), p.Madera * 0.65f),
                "mimbre" => MaterialPintado($"Az_{p.Clave}_Mimbre", Mathf.Min(0.88f, 0.66f + bonusNoche), Color.Lerp(p.Suelo, p.Acento, 0.38f)),
                "barro" => MaterialPintado($"Az_{p.Clave}_Barro", Mathf.Min(0.80f, 0.52f + bonusNoche), p.Barro),
                "ceramica" => MaterialPintado($"Az_{p.Clave}_Ceramica", Mathf.Min(0.92f, 0.76f + bonusNoche), Color.Lerp(Color.white, p.Secundario, 0.35f)),
                "hierro" => MaterialPintado($"Az_{p.Clave}_Hierro", 0.24f, new Color(0.28f, 0.34f, 0.42f), 0.70f),
                "tela_a" => MaterialPintado($"Az_{p.Clave}_TelaA", Mathf.Min(0.86f, 0.58f + bonusNoche), p.Primario),
                "tela_b" => MaterialPintado($"Az_{p.Clave}_TelaB", Mathf.Min(0.84f, 0.56f + bonusNoche), p.Secundario),
                "acento" => MaterialPintado($"Az_{p.Clave}_Acento", Mathf.Min(0.92f, 0.68f + bonusNoche), p.Acento),
                "pelo" => MaterialPintado($"Az_{p.Clave}_Pelo", 0.22f, new Color(0.24f, 0.16f, 0.14f), 0.75f),
                "cinta" => MaterialPintado($"Az_{p.Clave}_Cinta", Mathf.Min(0.88f, 0.62f + bonusNoche), p.Primario),
                "brasa" => MaterialPintado($"Az_{p.Clave}_Brasa", 0.90f, new Color(0.98f, 0.38f, 0.10f), 1.0f),
                "guiso" => MaterialPintado($"Az_{p.Clave}_Guiso", 0.74f, new Color(0.92f, 0.44f, 0.12f), 1.0f),
                "cuerda" => MaterialPintado($"Az_{p.Clave}_Cuerda", 0.88f, new Color(0.96f, 0.90f, 0.72f), 0.90f),
                "luz" => MaterialPintado($"Az_{p.Clave}_Luz", 0.98f, new Color(1.00f, 0.84f, 0.38f), 0.95f),
                "vapor" => MaterialPintado($"Az_{p.Clave}_Vapor", 0.95f, new Color(0.99f, 0.92f, 0.76f), 0.58f),
                "agua" => MaterialPintado($"Az_{p.Clave}_Agua", 0.74f, new Color(0.26f, 0.62f, 0.76f), 0.80f),
                "agua_clara" => MaterialPintado($"Az_{p.Clave}_AguaClara", 0.90f, new Color(0.64f, 0.86f, 0.94f), 0.62f),
                "tinta" => MaterialGris($"Az_{p.Clave}_TintaRostro", 0.04f),
                "hoja" => MaterialPintado($"Az_{p.Clave}_Hoja", Mathf.Min(0.76f, 0.48f + bonusNoche), p.Hoja),
                _ => MaterialPintado($"Az_{p.Clave}_Base", 0.64f, p.Suelo),
            };
        }

        static Transform InstanciarProp(
            string nombreFbx,
            Transform padre,
            Vector3 posLocal,
            Vector3 rotEulerLocal,
            string nombreObjeto,
            PaletaAzotea paleta,
            bool conColision = false,
            bool proyectarSombra = true,
            Vector3? escala = null,
            Material matTelaAOverride = null)
        {
            if (!cacheFbx.TryGetValue(nombreFbx, out GameObject origen) || !origen)
                throw new InvalidOperationException("[ConstruirAzoteas] FBX no cargado: " + nombreFbx);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(origen);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = nombreObjeto;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.transform.localRotation = Quaternion.Euler(rotEulerLocal);
            go.transform.localScale = escala ?? Vector3.one;

            foreach (MeshRenderer mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] mats = mr.sharedMaterials;
                var nuevos = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    string nombreSlot = mats[i] ? mats[i].name : "base";
                    string claveSlot = nombreSlot.Split('.')[0].Trim().ToLowerInvariant();
                    nuevos[i] = matTelaAOverride && claveSlot == "tela_a"
                        ? matTelaAOverride
                        : MaterialRanuraProp(nombreSlot, paleta);
                }
                mr.sharedMaterials = nuevos;
                if (!proyectarSombra) mr.shadowCastingMode = ShadowCastingMode.Off;
            }

            if (conColision)
            {
                var bc = go.AddComponent<BoxCollider>();
                Bounds b = new Bounds(go.transform.position, Vector3.zero);
                bool hay = false;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (!hay) { b = r.bounds; hay = true; }
                    else b.Encapsulate(r.bounds);
                }
                if (hay)
                {
                    bc.center = go.transform.InverseTransformPoint(b.center);
                    bc.size = new Vector3(
                        Mathf.Max(0.15f, b.size.x / Mathf.Max(0.01f, go.transform.lossyScale.x)),
                        Mathf.Max(0.15f, b.size.y / Mathf.Max(0.01f, go.transform.lossyScale.y)),
                        Mathf.Max(0.15f, b.size.z / Mathf.Max(0.01f, go.transform.lossyScale.z)));
                }
            }

            return go.transform;
        }

        /// <summary>
        /// Instancia un personaje existente de la ciudad sin <c>HabitanteEnEscena</c> ni <c>idPersona</c>,
        /// oculta herramientas de otro barrio, tiñe sus ranuras con pigmentos vivos y dignos
        /// y monta los rasgos completos de trazo de tinta (cejas, nariz, mirada serena y boca, sin ojos blancos)
        /// directamente sobre el hueso <c>Cabeza</c>.
        /// </summary>
        static Transform InstanciarPersonaAzotea(
            string rutaPrefab,
            Transform padre,
            Vector3 posLocal,
            float giroY,
            string nombreObjeto,
            PaletaAzotea paleta,
            Color colorPrenda,
            Color colorSecundaria,
            Color colorCuerpo,
            float valorCuerpo,
            Color colorOscuro,
            string rostroFbx,
            Vector3 centroCabezaRaiz,
            Vector3 radiosCabeza)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab)
                throw new FileNotFoundException("[ConstruirAzoteas] Falta el prefab de personaje: " + rutaPrefab);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = nombreObjeto;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.transform.localRotation = Quaternion.Euler(0f, giroY, 0f);
            go.transform.localScale = Vector3.one;

            foreach (HabitanteEnEscena h in go.GetComponentsInChildren<HabitanteEnEscena>(true))
                h.enabled = false;
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb is IComportamientoHabitante)
                    mb.enabled = false;
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
                col.enabled = false;

            Transform huesoCabeza = null;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.Replace('_', '.');
                if (n == "Objeto.D" || n == "Objeto.I")
                    t.localScale = Vector3.zero;
                else if (n == "Cabeza")
                    huesoCabeza = t;
            }

            float bonus = paleta.EsNoche ? 0.14f : 0f;
            string prefijo = $"Az_{paleta.Clave}_{nombreObjeto}";
            Material mPrenda = MaterialPintado(prefijo + "_Prenda", Mathf.Min(0.84f, 0.54f + bonus), colorPrenda);
            Material mSec = MaterialPintado(prefijo + "_Sec", Mathf.Min(0.88f, 0.64f + bonus), colorSecundaria);
            Material mCuerpo = MaterialPintado(prefijo + "_Cuerpo", Mathf.Min(0.76f, valorCuerpo + bonus * 0.7f), colorCuerpo, 0.92f);
            Material mOscuro = MaterialPintado(prefijo + "_Osc", Mathf.Min(0.42f, 0.22f + bonus * 0.5f), colorOscuro, 0.85f);
            Material mTinta = MaterialGris(prefijo + "_Tinta", 0.04f);

            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer smr)
                    OptimizadorEscenas46.OptimizarSkinnedPersonaje(smr);
                Material[] prev = r.sharedMaterials;
                var map = new Material[prev.Length];
                for (int i = 0; i < prev.Length; i++)
                {
                    string nm = prev[i] ? prev[i].name.ToLowerInvariant() : string.Empty;
                    if (nm.Contains("tinta")) map[i] = mTinta;
                    else if (nm.Contains("oscuro")) map[i] = mOscuro;
                    else if (nm.Contains("cuerpo")) map[i] = mCuerpo;
                    else if (nm.Contains("secundaria")) map[i] = mSec;
                    else map[i] = mPrenda;
                }
                r.sharedMaterials = map;
            }

            // Monta los rasgos de tinta completos en espacio de raíz del personaje y los fija al hueso Cabeza.
            if (!string.IsNullOrEmpty(rostroFbx) && huesoCabeza)
            {
                Transform rostro = InstanciarProp(
                    rostroFbx, go.transform, centroCabezaRaiz, Vector3.zero,
                    "RasgosRostro", paleta, conColision: false, proyectarSombra: false, escala: radiosCabeza);
                rostro.SetParent(huesoCabeza, worldPositionStays: true);
            }

            return go.transform;
        }

        static Transform Caja(
            string nombre, Transform padre,
            float x, float y, float z,
            float sx, float sy, float sz,
            Material mat, bool colision = true, bool sombra = true)
        {
            Transform t = MaterialesBase.Caja(nombre, padre, x, y, z, sx, sy, sz, mat, colision);
            if (!sombra)
            {
                Renderer r = t.GetComponent<Renderer>();
                if (r) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            return t;
        }
    }
}
