using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Mercado.Intercambio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Construye la vida cotidiana del Mercado de Hierro:
    /// - Importa los 14 FBX y 6 texturas propias en <c>Modelos/IntercambioMercado/</c>.
    /// - Monta <see cref="GestorDeIntercambioMercado"/> con sus prefabs de trato y sus 10 sonidos breves.
    /// - Coloca huellas de uso en puestos y recovecos (tabla con cortes, papel de envolver, escamas,
    ///   charcos, cuentas a tiza y delantales colgados) sin parecer escondites ni responder al hilo.
    /// - Monta atmósfera sin luces extra: vapor del freidor, vapor del hielo, franjas de luz de amanecer
    ///   bajo la cubierta y agua en el suelo, cuidando suelo claro y visibilidad de todas las pistas.
    /// Todo vive en el contenedor hermano «Vida del mercado» (fuera de SignoEnEscena y sin tocar Regreso).
    /// </summary>
    public static class ConstruirMercadoVida
    {
        public const string CarpetaBase = "Assets/PortSemblant/Modelos/IntercambioMercado/";
        public const string CarpetaPrefabs = CarpetaBase + "Prefabs/";
        public const string CarpetaTexturas = CarpetaBase + "Texturas/";
        public const string CarpetaMateriales = CarpetaBase + "Materiales/";
        public const string CarpetaSonido = "Assets/PortSemblant/Sonido/IntercambioMercado/";

        static readonly string[] NombresFbx =
        {
            "trato_paquete_papel",
            "trato_cucurucho_frito",
            "trato_bloque_hielo",
            "trato_balde_vivo",
            "trato_atado_seco",
            "trato_pesca_fresca",
            "trato_rollo_lona",
            "trato_romana",
            "trato_moneda",
            "trato_huevo",
            "huella_tabla_cortes",
            "huella_papel_envolver",
            "huella_escamas",
            "huella_delantal_colgado",
        };

        /// <summary>
        /// Reconstruye únicamente <c>Mercado.unity</c> con sonido montado, sin tocar el resto de escenas.
        /// </summary>
        [MenuItem("Port-Semblant/Reconstruir solo Mercado (Encargo 53)")]
        public static void ReconstruirSoloMercado()
        {
            AssetDatabase.Refresh();
            ConstruirSonido.ConfigurarImportacion();

            var materiales = new MaterialesBase();
            FabricaDeModelos.PrepararMaterialesCompartidos();
            new ConstruirMundo1().Construir(materiales);

            Scene escenaMercado = EditorSceneManager.OpenScene(
                MaterialesBase.CarpetaEscenas + "Mercado.unity",
                OpenSceneMode.Single);
            ConstruirSonido.MontarSonido();
            ConstruirSonidoMundos.MontarMercadoSeleccion(escenaMercado);
            ConstruirAzoteas.AplicarA(escenaMercado);
            EditorSceneManager.SaveScene(escenaMercado);
            AssetDatabase.SaveAssets();

            Debug.Log("[Port-Semblant] Mercado.unity reconstruida con vida, intercambios, atmósfera y sonido.");
        }

        public static void ConstruirEnMercado(Transform raizMercado, MaterialesBase m)
        {
            Directory.CreateDirectory(CarpetaPrefabs);
            Directory.CreateDirectory(CarpetaMateriales);
            FabricaDeModelos.PrepararMaterialesCompartidos();

            var prefabs = AsegurarPrefabs();
            var mats = PrepararMaterialesVida();

            Transform cont = MaterialesBase.Contenedor("Vida del mercado", raizMercado);

            // 1. Gestor de intercambios visibles en todos los puestos del Mercado.
            MontarGestorDeIntercambio(cont, prefabs);

            // 2. Huellas de uso en puestos y recovecos (sin CosaTirable ni colisionadores que estorben).
            var delantales = new List<Transform>(10);
            var brillosAgua = new List<Transform>(12);
            Transform grpHuellas = MaterialesBase.Contenedor("Huellas de uso", cont);
            ColocarHuellasEnPuestos(raizMercado, grpHuellas, prefabs, mats, delantales, brillosAgua);
            ColocarHuellasEnRecovecos(grpHuellas, prefabs, mats, delantales, brillosAgua);

            // 3. Atmósfera del amanecer: vapor del freidor, vapor del hielo, franjas de luz y agua en el suelo.
            Transform grpAtmosfera = MaterialesBase.Contenedor("Atmosfera del amanecer", cont);
            ColocarLuzDeAmanecer(grpAtmosfera, mats);
            ColocarAguaDeNave(grpAtmosfera, mats, brillosAgua);

            Transform[] vaporesFrito = ColocarVaporFreidor(raizMercado, grpAtmosfera, mats, out Vector3 origenFritoLocal);
            Transform[] vaporesHielo = ColocarVaporHielo(raizMercado, grpAtmosfera, mats, out Vector3 origenHieloLocal);

            // 4. Animador liviano (congela limpiamente con Reducir movimiento).
            var animador = cont.gameObject.AddComponent<AnimadorVidaMercado>();
            animador.ConfigurarEnEditor(
                vaporesFrito, origenFritoLocal,
                vaporesHielo, origenHieloLocal,
                delantales.ToArray(),
                brillosAgua.ToArray());

            AssetDatabase.SaveAssets();
        }

        // =========================================================================
        // 1. PREFABS Y MATERIALES PROPIOS EN IntercambioMercado/
        // =========================================================================

        static Dictionary<string, GameObject> AsegurarPrefabs()
        {
            var prefabs = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            foreach (string nombre in NombresFbx)
            {
                string rutaFbx = CarpetaBase + nombre + ".fbx";
                if (!File.Exists(rutaFbx))
                    throw new FileNotFoundException("Falta el FBX del encargo 53: " + rutaFbx);

                ConfigurarImportadorModelo(rutaFbx);
                prefabs[nombre] = CrearOActualizarPrefab(nombre, rutaFbx);
            }
            return prefabs;
        }

        static void ConfigurarImportadorModelo(string rutaFbx)
        {
            var imp = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
            if (!imp) return;

            bool cambio = false;
            void Fijar<T>(T actual, T deseado, Action aplicar)
            {
                if (!EqualityComparer<T>.Default.Equals(actual, deseado)) { aplicar(); cambio = true; }
            }

            Fijar(imp.globalScale, 1f, () => imp.globalScale = 1f);
            Fijar(imp.useFileScale, true, () => imp.useFileScale = true);
            Fijar(imp.importCameras, false, () => imp.importCameras = false);
            Fijar(imp.importLights, false, () => imp.importLights = false);
            Fijar(imp.importAnimation, false, () => imp.importAnimation = false);
            Fijar(imp.animationType, ModelImporterAnimationType.None, () => imp.animationType = ModelImporterAnimationType.None);
            Fijar(imp.importNormals, ModelImporterNormals.Import, () => imp.importNormals = ModelImporterNormals.Import);
            Fijar(imp.importTangents, ModelImporterTangents.None, () => imp.importTangents = ModelImporterTangents.None);
            Fijar(imp.addCollider, false, () => imp.addCollider = false);
            Fijar(imp.isReadable, true, () => imp.isReadable = true);
            Fijar(imp.materialImportMode, ModelImporterMaterialImportMode.ImportStandard, () => imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard);

            if (cambio) imp.SaveAndReimport();
        }

        static GameObject CrearOActualizarPrefab(string nombre, string rutaFbx)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(rutaFbx);
            if (!fbx) throw new InvalidOperationException("No se pudo cargar " + rutaFbx);

            MeshFilter[] filtros = fbx.GetComponentsInChildren<MeshFilter>(true);
            if (filtros.Length == 0)
                throw new InvalidOperationException("El FBX no contiene mallas: " + rutaFbx);

            var raiz = new GameObject(nombre);
            if (filtros.Length == 1)
            {
                MeshFilter mf = filtros[0];
                MeshRenderer mrOrigen = mf.GetComponent<MeshRenderer>();
                raiz.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                MeshRenderer mr = raiz.AddComponent<MeshRenderer>();
                mr.sharedMaterials = ResolverMateriales(mrOrigen ? mrOrigen.sharedMaterials : null);
            }
            else
            {
                foreach (MeshFilter mf in filtros)
                {
                    MeshRenderer mrOrigen = mf.GetComponent<MeshRenderer>();
                    var parte = new GameObject(mf.gameObject.name);
                    parte.transform.SetParent(raiz.transform, false);
                    parte.transform.SetLocalPositionAndRotation(mf.transform.localPosition, mf.transform.localRotation);
                    parte.transform.localScale = Vector3.one;
                    parte.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    MeshRenderer mr = parte.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = ResolverMateriales(mrOrigen ? mrOrigen.sharedMaterials : null);
                }
            }

            string rutaPrefab = CarpetaPrefabs + nombre + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, rutaPrefab);
            Object.DestroyImmediate(raiz);
            return prefab;
        }

        static Material[] ResolverMateriales(Material[] origen)
        {
            Material respaldo = FabricaDeModelos.MaterialModelo("Modelo_Piedra");
            if (origen == null || origen.Length == 0) return new[] { respaldo };

            var salida = new Material[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                string clave = origen[i] ? origen[i].name : "";
                int punto = clave.IndexOf('.');
                if (punto > 0) clave = clave.Substring(0, punto);
                clave = clave.Trim().ToLowerInvariant();

                string nombreMat = clave switch
                {
                    "madera" => "Modelo_Madera",
                    "madera_oscura" => "Modelo_Madera_Oscura",
                    "madera_clara" => "Modelo_Madera_Estructura",
                    "hierro" => "Modelo_Hierro",
                    "tela" => "Modelo_Tela",
                    "tela_toldo" => "Modelo_Tela_Toldo",
                    "piedra" => "Modelo_Piedra",
                    "piedra_clara" => "Modelo_Piedra_Clara",
                    "pescado" => "Modelo_Pescado",
                    "hielo" => "Modelo_Hielo",
                    "agua" => "Modelo_Agua",
                    "red" => "Modelo_Red",
                    "humo" => "Modelo_Humo",
                    "cuerda" => "Modelo_Cuerda",
                    "vidrio" => "Modelo_Vidrio",
                    _ => "Modelo_Piedra",
                };
                salida[i] = FabricaDeModelos.MaterialModelo(nombreMat) ?? respaldo;
            }
            return salida;
        }

        sealed class MaterialesVida
        {
            public Material CuentasTiza;
            public Material TablaCortes;
            public Material CharcoAgua;
            public Material VaporFreidor;
            public Material VaporHielo;
            public Material HazAmanecer;
            public Material LuzSuelo;
            public Material MaderaOscura;
        }

        static MaterialesVida PrepararMaterialesVida()
        {
            Texture2D texTiza = ImportarTextura(CarpetaTexturas + "M1_Vida_cuentas_tiza.png", transparente: false);
            Texture2D texCortes = ImportarTextura(CarpetaTexturas + "M1_Vida_tabla_cortes.png", transparente: false);
            Texture2D texCharco = ImportarTextura(CarpetaTexturas + "M1_Vida_charco_agua.png", transparente: true);
            Texture2D texVapor = ImportarTextura(CarpetaTexturas + "M1_Vida_vapor.png", transparente: true);
            string rutaHumoOficio = "Assets/PortSemblant/Texturas/Mercado/M1_Oficio_humo_voluta.png";
            string rutaVeloOficio = "Assets/PortSemblant/Texturas/Mercado/M1_Oficio_vapor_velo.png";
            Texture2D texHumoOficio = File.Exists(rutaHumoOficio) ? ImportarTextura(rutaHumoOficio, transparente: true) : texVapor;
            Texture2D texVeloOficio = File.Exists(rutaVeloOficio) ? ImportarTextura(rutaVeloOficio, transparente: true) : texVapor;
            Texture2D texHaz = ImportarTextura(CarpetaTexturas + "M1_Vida_franja_amanecer.png", transparente: true);
            Texture2D texLuzSuelo = ImportarTextura(CarpetaTexturas + "M1_Vida_luz_suelo.png", transparente: true);

            return new MaterialesVida
            {
                CuentasTiza = CrearMaterialGrisallaTrazo(
                    "Mat_Vida_CuentasTiza", texTiza,
                    valorFondo: 0.16f, valorTrazo: 0.94f, valorAcento: 0.44f,
                    pigFondo: 3, pigTrazo: 3, pigAcento: 1),
                TablaCortes = CrearMaterialGrisallaTrazo(
                    "Mat_Vida_TablaCortes", texCortes,
                    valorFondo: 0.72f, valorTrazo: 0.16f, valorAcento: 0.56f,
                    pigFondo: 1, pigTrazo: 0, pigAcento: 2),
                // Aguada clara de charco con reflejo pálido de cielo: conserva el suelo claro y no imita el charco oscuro de la pista.
                CharcoAgua = CrearMaterialUnlitTransparente(
                    "Mat_Vida_CharcoAgua", texCharco,
                    new Color(0.86f, 0.93f, 0.98f, 0.60f),
                    cola: 3001),
                // Sistema único de humo oscuro transparente de bordes deshechos (fino abajo, ancho y alto arriba).
                VaporFreidor = CrearMaterialUnlitTransparente(
                    "Mat_Vida_VaporFreidor", texHumoOficio,
                    new Color(0.06f, 0.06f, 0.07f, 0.64f),
                    cola: 3006),
                // Sistema único de vapor frío pálido en velos difusos superpuestos (baja opacidad por capa para fundirse en bruma).
                VaporHielo = CrearMaterialUnlitTransparente(
                    "Mat_Vida_VaporHielo", texVeloOficio,
                    new Color(0.97f, 0.99f, 1.00f, 0.34f),
                    cola: 3006),
                HazAmanecer = CrearMaterialUnlitTransparente(
                    "Mat_Vida_HazAmanecer", texHaz,
                    new Color(1.00f, 0.94f, 0.80f, 0.24f),
                    cola: 3005),
                LuzSuelo = CrearMaterialUnlitTransparente(
                    "Mat_Vida_LuzSuelo", texLuzSuelo,
                    new Color(1.00f, 0.96f, 0.86f, 0.34f),
                    cola: 3002),
                MaderaOscura = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura"),
            };
        }

        static Texture2D ImportarTextura(string ruta, bool transparente)
        {
            if (!File.Exists(ruta))
                throw new FileNotFoundException("Falta la textura del encargo 53: " + ruta);

            var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (imp)
            {
                bool cambio = false;
                if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; cambio = true; }
                if (imp.sRGBTexture != transparente) { imp.sRGBTexture = transparente; cambio = true; }
                TextureImporterAlphaSource alphaDeseado = transparente
                    ? TextureImporterAlphaSource.FromInput
                    : TextureImporterAlphaSource.None;
                if (imp.alphaSource != alphaDeseado) { imp.alphaSource = alphaDeseado; cambio = true; }
                if (imp.alphaIsTransparency != transparente) { imp.alphaIsTransparency = transparente; cambio = true; }
                if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; cambio = true; }
                if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; cambio = true; }
                if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; cambio = true; }
                if (cambio) imp.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            if (!tex) throw new InvalidOperationException("No se pudo cargar textura: " + ruta);
            return tex;
        }

        static Material CrearMaterialGrisallaTrazo(
            string nombreMat, Texture2D tex,
            float valorFondo, float valorTrazo, float valorAcento,
            int pigFondo, int pigTrazo, int pigAcento)
        {
            string ruta = CarpetaMateriales + nombreMat + ".mat";
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) throw new InvalidOperationException("Falta el shader PortSemblant/Grisalla");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = sh;
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Valor", valorFondo);
            mat.SetFloat("_ValorTrazo", valorTrazo);
            mat.SetFloat("_ValorAcento", valorAcento);
            mat.SetFloat("_Pigmento", pigFondo);
            mat.SetFloat("_PigmentoTrazo", pigTrazo);
            mat.SetFloat("_PigmentoAcento", pigAcento);
            mat.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            mat.SetFloat("_SoloConColor", 0f);
            mat.EnableKeyword("_TRAZOTEXTO_ON");
            mat.DisableKeyword("_SOLOCONCOLOR_ON");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material CrearMaterialUnlitTransparente(string nombreMat, Texture2D tex, Color tinte, int cola)
        {
            string ruta = CarpetaMateriales + nombreMat + ".mat";
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (!sh) throw new InvalidOperationException("Falta el shader Universal Render Pipeline/Unlit");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = sh;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tinte);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f); // Doble cara para cámara libre desde cualquier ángulo
            mat.SetFloat("_AlphaClip", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = cola;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // =========================================================================
        // 2. GESTOR DE INTERCAMBIO
        // =========================================================================

        static void MontarGestorDeIntercambio(Transform padre, Dictionary<string, GameObject> prefabs)
        {
            Transform nodo = MaterialesBase.Contenedor("Gestor de intercambio del mercado", padre);
            var gestor = nodo.gameObject.AddComponent<GestorDeIntercambioMercado>();

            AudioClip CargarClip(string nombre)
            {
                string ruta = CarpetaSonido + nombre + ".wav";
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
                if (!clip)
                    Debug.LogWarning("[Port-Semblant] Falta el sonido de intercambio: " + ruta);
                return clip;
            }

            gestor.PrepararEnEditor(
                prefabs["trato_paquete_papel"],
                prefabs["trato_cucurucho_frito"],
                prefabs["trato_bloque_hielo"],
                prefabs["trato_balde_vivo"],
                prefabs["trato_atado_seco"],
                prefabs["trato_pesca_fresca"],
                prefabs["trato_rollo_lona"],
                prefabs["trato_romana"],
                prefabs["trato_moneda"],
                prefabs["trato_huevo"],
                CargarClip("intercambio_papel"),
                CargarClip("intercambio_moneda"),
                CargarClip("intercambio_huevo"),
                CargarClip("intercambio_apreton"),
                CargarClip("intercambio_hielo_peso"),
                CargarClip("intercambio_freir"),
                CargarClip("intercambio_romana"),
                CargarClip("intercambio_regateo"),
                CargarClip("intercambio_reparto"),
                CargarClip("intercambio_lona"));
        }

        // =========================================================================
        // 3. HUELLAS DE USO EN PUESTOS Y RECOVECOS
        // =========================================================================

        static void ColocarHuellasEnPuestos(
            Transform raizMercado,
            Transform grpHuellas,
            Dictionary<string, GameObject> prefabs,
            MaterialesVida mats,
            List<Transform> delantales,
            List<Transform> brillosAgua)
        {
            Transform pCestas = raizMercado.Find("Umbral: Dos cestas");
            Transform pSeco = raizMercado.Find("Puesto: Seca el pescado");
            Transform pVivo = raizMercado.Find("Puesto: Lo trae vivo");
            Transform pFrito = raizMercado.Find("Puesto: Lo fríe");
            Transform pHielo = raizMercado.Find("Puesto: Solo vende hielo");
            Transform pToldos = raizMercado.Find("Desarrollo: Los toldos");

            // -- Umbral: Dos cestas --
            if (pCestas)
            {
                ColocarHuellaEnPuesto(pCestas, grpHuellas, prefabs["huella_escamas"], "Huella_Escamas_Cestas",
                    new Vector3(-1.12f, 0.008f, 1.38f), 28f, Vector3.one * 0.92f);
                ColocarHuellaEnPuesto(pCestas, grpHuellas, prefabs["huella_papel_envolver"], "Huella_Papel_Cestas",
                    new Vector3(-1.88f, 0.006f, 0.42f), -18f, Vector3.one * 0.90f);
                brillosAgua.Add(ColocarCharco(grpHuellas, "Huella_Charco_Cestas",
                    pCestas.TransformPoint(new Vector3(-0.92f, 0.011f, 1.56f)), 1.38f, 0.96f, 22f, mats.CharcoAgua));
            }

            // -- Puesto: Seca el pescado --
            if (pSeco)
            {
                ColocarTablaCortesEnPuesto(pSeco, grpHuellas, prefabs["huella_tabla_cortes"], "Huella_Tabla_Seco",
                    new Vector3(-1.35f, 1.004f, 0.72f), 12f, mats.TablaCortes);
                ColocarHuellaEnPuesto(pSeco, grpHuellas, prefabs["huella_papel_envolver"], "Huella_Papel_Seco",
                    new Vector3(0.45f, 1.004f, 0.88f), -14f, Vector3.one * 0.92f);
                ColocarHuellaEnPuesto(pSeco, grpHuellas, prefabs["huella_escamas"], "Huella_Escamas_Seco",
                    new Vector3(-1.28f, 1.005f, 0.98f), -32f, Vector3.one * 0.80f);
                ColocarHuellaEnPuesto(pSeco, grpHuellas, prefabs["huella_escamas"], "Huella_EscamasSuelo_Seco",
                    new Vector3(1.52f, 0.008f, 1.48f), 42f, Vector3.one * 0.95f);
                ColocarCuentasTizaEnPuesto(pSeco, grpHuellas, "Huella_Cuentas_Seco",
                    new Vector3(-1.25f, 0.62f, 1.225f), 0f, mats);
                delantales.Add(ColocarDelantalEnPuesto(pSeco, grpHuellas, prefabs["huella_delantal_colgado"], "Huella_Delantal_Seco",
                    new Vector3(2.18f, 1.54f, 1.08f), -72f));
            }

            // -- Puesto: Lo trae vivo -- (mantiene despejado HuecoVendedor en x = +0,55..+1,55)
            if (pVivo)
            {
                ColocarTablaCortesEnPuesto(pVivo, grpHuellas, prefabs["huella_tabla_cortes"], "Huella_Tabla_Vivo",
                    new Vector3(0.32f, 1.004f, 0.72f), -16f, mats.TablaCortes);
                ColocarHuellaEnPuesto(pVivo, grpHuellas, prefabs["huella_escamas"], "Huella_Escamas_Vivo",
                    new Vector3(0.24f, 1.005f, 0.95f), 22f, Vector3.one * 0.85f);
                ColocarHuellaEnPuesto(pVivo, grpHuellas, prefabs["huella_escamas"], "Huella_EscamasSuelo_Vivo",
                    new Vector3(-0.78f, 0.008f, 1.62f), -24f, Vector3.one * 1.05f);
                ColocarCuentasTizaEnPuesto(pVivo, grpHuellas, "Huella_Cuentas_Vivo",
                    new Vector3(1.35f, 0.62f, 1.225f), 0f, mats);
                delantales.Add(ColocarDelantalEnPuesto(pVivo, grpHuellas, prefabs["huella_delantal_colgado"], "Huella_Delantal_Vivo",
                    new Vector3(-2.18f, 1.54f, 1.08f), 72f));
                brillosAgua.Add(ColocarCharco(grpHuellas, "Huella_Charco_Vivo",
                    pVivo.TransformPoint(new Vector3(-0.82f, 0.022f, 1.78f)), 1.75f, 1.18f, -14f, mats.CharcoAgua));
            }

            // -- Puesto: Lo fríe -- (mantiene despejado HuecoVendedor en x = +0,55..+1,55)
            if (pFrito)
            {
                ColocarTablaCortesEnPuesto(pFrito, grpHuellas, prefabs["huella_tabla_cortes"], "Huella_Tabla_Frito",
                    new Vector3(0.28f, 1.004f, 0.56f), 8f, mats.TablaCortes);
                ColocarHuellaEnPuesto(pFrito, grpHuellas, prefabs["huella_papel_envolver"], "Huella_Papel_Frito",
                    new Vector3(0.32f, 1.004f, 0.94f), 19f, Vector3.one * 0.92f);
                ColocarCuentasTizaEnPuesto(pFrito, grpHuellas, "Huella_Cuentas_Frito",
                    new Vector3(1.10f, 0.68f, 1.225f), 0f, mats);
                delantales.Add(ColocarDelantalEnPuesto(pFrito, grpHuellas, prefabs["huella_delantal_colgado"], "Huella_Delantal_Frito",
                    new Vector3(2.18f, 1.54f, 1.08f), -72f));
            }

            // -- Puesto: Solo vende hielo -- (mantiene despejado HuecoVendedor en x = +0,55..+1,55)
            if (pHielo)
            {
                ColocarHuellaEnPuesto(pHielo, grpHuellas, prefabs["huella_papel_envolver"], "Huella_Papel_Hielo",
                    new Vector3(1.74f, 1.004f, 0.72f), -22f, Vector3.one * 0.94f);
                ColocarCuentasTizaEnPuesto(pHielo, grpHuellas, "Huella_Cuentas_Hielo",
                    new Vector3(1.35f, 0.62f, 1.225f), 0f, mats);
                delantales.Add(ColocarDelantalEnPuesto(pHielo, grpHuellas, prefabs["huella_delantal_colgado"], "Huella_Delantal_Hielo",
                    new Vector3(-2.18f, 1.54f, 1.08f), 72f));
                brillosAgua.Add(ColocarCharco(grpHuellas, "Huella_Charco_Hielo",
                    pHielo.TransformPoint(new Vector3(-0.72f, 0.022f, 1.76f)), 1.92f, 1.24f, 11f, mats.CharcoAgua));
            }

            // -- Desarrollo: Los toldos --
            if (pToldos)
            {
                ColocarHuellaEnPuesto(pToldos, grpHuellas, prefabs["huella_papel_envolver"], "Huella_Papel_Toldos",
                    new Vector3(1.42f, 1.004f, 0.72f), 15f, Vector3.one * 0.95f);
                ColocarCuentasTizaEnPuesto(pToldos, grpHuellas, "Huella_Cuentas_Toldos",
                    new Vector3(1.25f, 0.62f, 1.225f), 0f, mats);
                delantales.Add(ColocarDelantalEnPuesto(pToldos, grpHuellas, prefabs["huella_delantal_colgado"], "Huella_Delantal_Toldos",
                    new Vector3(-2.18f, 1.54f, 1.08f), 72f));
            }
        }

        static void ColocarHuellasEnRecovecos(
            Transform grpHuellas,
            Dictionary<string, GameObject> prefabs,
            MaterialesVida mats,
            List<Transform> delantales,
            List<Transform> brillosAgua)
        {
            // Todos los puntos quedan a >= 1,8 m de las 12 cosas tirables de los recovecos y de lona_1/lona_3/toldo_3.

            // W1 (taller pez pintado): papel sobre caja del modelo + delantal colgado en tabique sur.
            InstanciarHuella(prefabs["huella_papel_envolver"], grpHuellas, "Huella_Papel_W1",
                new Vector3(-18.62f, 0.564f, 14.32f), 26f, Vector3.one * 0.86f);
            delantales.Add(InstanciarDelantal(prefabs["huella_delantal_colgado"], grpHuellas, "Huella_Delantal_W1",
                new Vector3(-15.85f, 1.38f, 16.96f), 180f));

            // W2 (palabras): cuentas a tiza en zócalo del tabique + papel en mesa-caja.
            ColocarCuentasTizaMundo(grpHuellas, "Huella_Cuentas_W2",
                new Vector3(-16.70f, 0.94f, 23.02f), 180f, mats);
            InstanciarHuella(prefabs["huella_papel_envolver"], grpHuellas, "Huella_Papel_W2",
                new Vector3(-17.32f, 0.484f, 21.14f), -18f, Vector3.one * 0.82f);

            // W3 (cocina de atrás): tabla con cortes junto a la sartén + delantal colgado + charco junto al cubo de agua.
            ColocarTablaCortesMundo(grpHuellas, prefabs["huella_tabla_cortes"], "Huella_Tabla_W3",
                new Vector3(-17.02f, 0.854f, 28.56f), -24f, mats.TablaCortes);
            delantales.Add(InstanciarDelantal(prefabs["huella_delantal_colgado"], grpHuellas, "Huella_Delantal_W3",
                new Vector3(-15.42f, 1.46f, 29.62f), 180f));
            brillosAgua.Add(ColocarCharco(grpHuellas, "Huella_Charco_W3",
                new Vector3(-15.48f, 0.011f, 27.32f), 1.28f, 0.92f, 18f, mats.CharcoAgua));

            // W4 (plano del mercado): cuentas a tiza en la cara norte del tabique W3/W4.
            ColocarCuentasTizaMundo(grpHuellas, "Huella_Cuentas_W4",
                new Vector3(-16.45f, 1.04f, 30.01f), 0f, mats);

            // E1 (orilla este): charco sobre tablones húmedos + escamas junto a la cesta.
            brillosAgua.Add(ColocarCharco(grpHuellas, "Huella_Charco_E1",
                new Vector3(17.65f, 0.011f, 14.48f), 1.45f, 1.05f, -22f, mats.CharcoAgua));
            InstanciarHuella(prefabs["huella_escamas"], grpHuellas, "Huella_Escamas_E1",
                new Vector3(18.12f, 0.008f, 15.86f), 35f, Vector3.one * 0.95f);

            // E2 (orilla jarrones y barca): escamas cerca de la barca volcada.
            InstanciarHuella(prefabs["huella_escamas"], grpHuellas, "Huella_Escamas_E2",
                new Vector3(18.38f, 0.008f, 19.52f), -18f, Vector3.one * 0.92f);

            // E3 (muelle corto y redes): charco junto al muelle + escamas junto a la red (a >= 2,5 m de lona_3).
            brillosAgua.Add(ColocarCharco(grpHuellas, "Huella_Charco_E3",
                new Vector3(18.68f, 0.011f, 27.95f), 1.50f, 1.08f, 14f, mats.CharcoAgua));
            InstanciarHuella(prefabs["huella_escamas"], grpHuellas, "Huella_Escamas_E3",
                new Vector3(18.08f, 0.008f, 25.68f), 48f, Vector3.one * 0.96f);

            // E4 (carta sin firma): cuentas a tiza en tabique + papel de envolver en mesa de escriba.
            ColocarCuentasTizaMundo(grpHuellas, "Huella_Cuentas_E4",
                new Vector3(16.40f, 0.96f, 30.39f), 0f, mats);
            InstanciarHuella(prefabs["huella_papel_envolver"], grpHuellas, "Huella_Papel_E4",
                new Vector3(19.72f, 0.784f, 31.86f), -12f, Vector3.one * 0.84f);
        }

        static Transform ColocarHuellaEnPuesto(
            Transform puesto, Transform padre, GameObject prefab, string nombre,
            Vector3 posLocal, float giroLocalY, Vector3 escala)
        {
            Vector3 posMundo = puesto.TransformPoint(posLocal);
            float giroMundo = puesto.eulerAngles.y + giroLocalY;
            return InstanciarHuella(prefab, padre, nombre, posMundo, giroMundo, escala);
        }

        static Transform InstanciarHuella(
            GameObject prefab, Transform padre, string nombre, Vector3 posMundo, float giroY, Vector3 escala)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetPositionAndRotation(posMundo, Quaternion.Euler(0f, giroY, 0f));
            go.transform.localScale = escala;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        static void ColocarTablaCortesEnPuesto(
            Transform puesto, Transform padre, GameObject prefab, string nombre,
            Vector3 posLocal, float giroLocalY, Material matCortes)
        {
            Vector3 posMundo = puesto.TransformPoint(posLocal);
            float giroMundo = puesto.eulerAngles.y + giroLocalY;
            ColocarTablaCortesMundo(padre, prefab, nombre, posMundo, giroMundo, matCortes);
        }

        static void ColocarTablaCortesMundo(
            Transform padre, GameObject prefab, string nombre, Vector3 posMundo, float giroY, Material matCortes)
        {
            Transform tabla = InstanciarHuella(prefab, padre, nombre, posMundo, giroY, Vector3.one);
            // Capa pintada de marcas de cuchillo sobre la cara superior de la tabla (en PortSemblant/Grisalla).
            Transform marcas = MaterialesBase.Pieza(
                PrimitiveType.Quad,
                "MarcasCuchillo",
                tabla,
                new Vector3(-0.02f, 0.031f, 0f),
                new Vector3(0.36f, 0.25f, 1f),
                matCortes,
                colision: false);
            marcas.localRotation = Quaternion.Euler(90f, 0f, 0f);
            marcas.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void ColocarCuentasTizaEnPuesto(
            Transform puesto, Transform padre, string nombre,
            Vector3 posLocal, float giroLocalY, MaterialesVida mats)
        {
            Vector3 posMundo = puesto.TransformPoint(posLocal);
            float giroMundo = puesto.eulerAngles.y + giroLocalY;
            ColocarCuentasTizaMundo(padre, nombre, posMundo, giroMundo, mats);
        }

        static void ColocarCuentasTizaMundo(
            Transform padre, string nombre, Vector3 posMundo, float giroY, MaterialesVida mats)
        {
            // Tablilla plana pegada a la madera del puesto o tabique (nunca de pie ni giratoria como PizarraDePuesto).
            Transform raiz = MaterialesBase.Contenedor(nombre, padre);
            raiz.SetPositionAndRotation(posMundo, Quaternion.Euler(0f, giroY, 0f));

            Transform soporte = MaterialesBase.Caja(
                "MaderaCuentas", raiz, 0f, 0f, -0.012f, 0.56f, 0.40f, 0.022f, mats.MaderaOscura, colision: false);
            soporte.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform cara = MaterialesBase.Pieza(
                PrimitiveType.Quad, "TarjasTiza", raiz,
                new Vector3(0f, 0f, 0.002f), new Vector3(0.50f, 0.34f, 1f),
                mats.CuentasTiza, colision: false);
            cara.localRotation = Quaternion.Euler(0f, 180f, 0f);
            cara.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static Transform ColocarDelantalEnPuesto(
            Transform puesto, Transform padre, GameObject prefab, string nombre,
            Vector3 posLocal, float giroLocalY)
        {
            Vector3 posMundo = puesto.TransformPoint(posLocal);
            float giroMundo = puesto.eulerAngles.y + giroLocalY;
            return InstanciarDelantal(prefab, padre, nombre, posMundo, giroMundo);
        }

        static Transform InstanciarDelantal(
            GameObject prefab, Transform padre, string nombre, Vector3 posMundo, float giroY)
        {
            // Pivote en la clavija superior para mecerse suavemente con la brisa.
            Transform pivote = MaterialesBase.Contenedor(nombre, padre);
            pivote.SetPositionAndRotation(posMundo, Quaternion.Euler(0f, giroY, 0f));
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "MallaDelantal";
            go.transform.SetParent(pivote, false);
            go.transform.localPosition = new Vector3(0f, -0.68f, 0f);
            go.transform.localRotation = Quaternion.identity;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = ShadowCastingMode.Off;
            return pivote;
        }

        static Transform ColocarCharco(
            Transform padre, string nombre, Vector3 posMundo,
            float ancho, float fondo, float giroY, Material matCharco)
        {
            Transform q = MaterialesBase.Pieza(
                PrimitiveType.Quad, nombre, padre,
                posMundo, new Vector3(ancho, fondo, 1f), matCharco, colision: false);
            q.localRotation = Quaternion.Euler(90f, giroY, 0f);
            Renderer r = q.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q;
        }

        // =========================================================================
        // 4. ATMÓSFERA DEL AMANECER (CERO LUCES EXTRA, SUELO CLARO, PISTAS NÍTIDAS)
        // =========================================================================

        static void ColocarLuzDeAmanecer(Transform grpAtmosfera, MaterialesVida mats)
        {
            Transform luz = MaterialesBase.Contenedor("Luz de amanecer en franjas", grpAtmosfera);

            // Cinco franjas oblicuas que entran por el lucernario este (+X, del mar) hacia el pasillo central (-X),
            // repartidas por los tramos abiertos de la nave sin cruzar la visual de ningún letrero ni de los toldos.
            float[] zsFranjas = { 16.0f, 22.4f, 25.8f, 33.4f, 36.8f };
            float[] anchosSuelo = { 6.2f, 5.8f, 6.4f, 5.9f, 5.6f };
            float[] fondosSuelo = { 1.85f, 1.75f, 1.95f, 1.80f, 1.75f };

            for (int i = 0; i < zsFranjas.Length; i++)
            {
                float z = zsFranjas[i];

                // Franja luminosa de amanecer sobre el empedrado claro (y = 0,008 m -> bounds.min.y < 1,5 m).
                Transform franjaSuelo = MaterialesBase.Pieza(
                    PrimitiveType.Quad,
                    $"FranjaLuzSuelo_{i}",
                    luz,
                    new Vector3(0.45f, 0.008f, z),
                    new Vector3(anchosSuelo[i], fondosSuelo[i], 1f),
                    mats.LuzSuelo,
                    colision: false);
                franjaSuelo.localRotation = Quaternion.Euler(90f, -16f, 0f);
                Renderer rSuelo = franjaSuelo.GetComponent<Renderer>();
                rSuelo.shadowCastingMode = ShadowCastingMode.Off;
                rSuelo.receiveShadows = false;

                // Haz aéreo oblicuo en doble lámina cruzada suave desde el lucernario este (+4,7; y=6,4) hasta el suelo (-1,3; y=0,02).
                // Toca y=0,02 m para que bounds.min.y < 1,5 m (PruebasCamaraLibre) y se lea desde cualquier ángulo de cámara libre.
                Vector3 origenAlto = new(4.75f, 6.45f, z - 0.55f);
                Vector3 pieSuelo = new(-1.35f, 0.02f, z + 0.45f);
                Vector3 centroHaz = (origenAlto + pieSuelo) * 0.5f;
                Vector3 ejeHaz = origenAlto - pieSuelo;
                float largoHaz = ejeHaz.magnitude;
                Vector3 dirArriba = ejeHaz.normalized;

                Transform hazRaiz = MaterialesBase.Contenedor($"HazAmanecer_{i}", luz);
                hazRaiz.position = centroHaz;

                // Lámina A (orientada al eje norte-sur de la nave) y lámina B (inclinada 55° para no desaparecer de perfil).
                float[] girosLamina = { 0f, 55f };
                for (int k = 0; k < girosLamina.Length; k++)
                {
                    Vector3 refFrente = Quaternion.Euler(0f, girosLamina[k], 0f) * Vector3.forward;
                    Vector3 derecha = Vector3.Cross(dirArriba, refFrente).normalized;
                    Vector3 frente = Vector3.Cross(derecha, dirArriba).normalized;

                    Transform lamina = MaterialesBase.Pieza(
                        PrimitiveType.Quad,
                        $"LaminaHaz_{i}_{k}",
                        hazRaiz,
                        Vector3.zero,
                        new Vector3(k == 0 ? 1.95f : 1.55f, largoHaz, 1f),
                        mats.HazAmanecer,
                        colision: false);
                    lamina.rotation = Quaternion.LookRotation(frente, dirArriba);
                    Renderer rHaz = lamina.GetComponent<Renderer>();
                    rHaz.shadowCastingMode = ShadowCastingMode.Off;
                    rHaz.receiveShadows = false;
                }
            }
        }

        static void ColocarAguaDeNave(Transform grpAtmosfera, MaterialesVida mats, List<Transform> brillosAgua)
        {
            Transform agua = MaterialesBase.Contenedor("Agua en el suelo", grpAtmosfera);

            // Tres charcos claros junto a las cunetas de la nave, todos a >= 4 m de cada lona y cada balde.
            var charcosNave = new (string nombre, Vector3 pos, float ancho, float fondo, float giro)[]
            {
                ("AguaSuelo_NaveOesteSur",   new(-4.35f, 0.011f, 20.65f), 1.85f, 1.15f,  16f),
                ("AguaSuelo_NaveEsteSur",    new(4.35f,  0.011f, 20.35f), 1.95f, 1.22f, -19f),
                ("AguaSuelo_NaveOesteNorte", new(-4.65f, 0.011f, 28.75f), 1.72f, 1.10f,  24f),
            };
            foreach (var c in charcosNave)
                brillosAgua.Add(ColocarCharco(agua, c.nombre, c.pos, c.ancho, c.fondo, c.giro, mats.CharcoAgua));
        }

        static Transform[] ColocarVaporFreidor(
            Transform raizMercado, Transform grpAtmosfera, MaterialesVida mats, out Vector3 origenLocal)
        {
            Transform pFrito = raizMercado.Find("Puesto: Lo fríe");
            // Nace justo encima de la gran sartén (local x=-0,78, y=1,44, z=1,42) y sube curvándose
            // limpiamente alrededor del borde derecho del cartel (+Z mundo = local -X) abriéndose ancho hasta y ≈ 4,65 m
            // sin invadir nunca el rayo frontal de Letrero ni SoporteFormas (local z <= 1,50).
            Vector3 origenMundo = pFrito
                ? pFrito.TransformPoint(new Vector3(-0.78f, 1.44f, 1.42f))
                : new Vector3(-6.98f, 1.44f, 29.78f);

            Transform cont = MaterialesBase.Contenedor("Vapor del freidor", grpAtmosfera);
            cont.position = origenMundo;
            origenLocal = Vector3.zero;

            // Sistema único de 20 volutas transparentes de humo oscuro: finas abajo (0,28 m), anchas y altas arriba (y ≈ 4,65 m),
            // cada quad <= 0,60 m para que su AABB no alcance nunca 0,90 m bajo ningún giro de cámara libre.
            var piezas = new Transform[20];
            for (int i = 0; i < piezas.Length; i++)
            {
                float u = i / (float)piezas.Length;
                float abanicoZ = ((i % 5) - 2) * 0.25f * Mathf.Pow(u, 1.05f);
                float derivaZ = Mathf.Sin(u * Mathf.PI * 0.80f) * 1.02f + abanicoZ;
                float derivaX = -u * 0.22f + Mathf.Sin(u * 3.8f + i * 1.3f) * (0.04f + 0.12f * u);
                float tam = Mathf.Lerp(0.28f, 0.60f, Mathf.Pow(u, 0.65f));
                Transform q = MaterialesBase.Pieza(
                    PrimitiveType.Quad,
                    $"VolutaFreidor_{i}",
                    cont,
                    new Vector3(derivaX, u * 3.22f, derivaZ),
                    new Vector3(tam, tam * 0.94f, 1f),
                    mats.VaporFreidor,
                    colision: false);
                q.localRotation = Quaternion.Euler(0f, -90f, (i * 37f) % 360f);
                Renderer r = q.GetComponent<Renderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                piezas[i] = q;
            }
            return piezas;
        }

        static Transform[] ColocarVaporHielo(
            Transform raizMercado, Transform grpAtmosfera, MaterialesVida mats, out Vector3 origenLocal)
        {
            Transform pHielo = raizMercado.Find("Puesto: Solo vende hielo");
            // Nace justo al borde del cajón oscuro bajo los 3 bloques cúbicos de hielo (local x=-0,76, y=0,82, z=1,60),
            // rebosando en un velo continuo delante de la madera oscura hacia la tarima oscura del suelo.
            Vector3 origenMundo = pHielo
                ? pHielo.TransformPoint(new Vector3(-0.76f, 0.82f, 1.60f))
                : new Vector3(6.80f, 0.82f, 29.76f);

            Transform cont = MaterialesBase.Contenedor("Vapor del hielo", grpAtmosfera);
            cont.position = origenMundo;
            origenLocal = Vector3.zero;

            // Sistema único de 18 capas difusas; el reparto lo fija AnimadorVidaMercado para que escena y juego coincidan.
            var piezas = new Transform[18];
            for (int i = 0; i < piezas.Length; i++)
            {
                Transform q = MaterialesBase.Pieza(
                    PrimitiveType.Quad,
                    $"VolutaHielo_{i}",
                    cont,
                    Vector3.zero,
                    Vector3.one,
                    mats.VaporHielo,
                    colision: false);
                AnimadorVidaMercado.ColocarVeloHielo(q, i, piezas.Length, 0f, Vector3.zero);
                Renderer r = q.GetComponent<Renderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                piezas[i] = q;
            }
            return piezas;
        }
    }
}
