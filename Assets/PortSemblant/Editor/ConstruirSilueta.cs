using System;
using System.IO;
using PortSemblant.Edicion.Mundos;
using PortSemblant.Marco;
using PortSemblant.Silueta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Construye las mallas persistidas, los cuatro materiales de <c>PortSemblant/Impreso</c> (<see cref="PaletaImpresa"/>),
    /// el prefab único <c>Assets/PortSemblant/Silueta/Silueta.prefab</c>, la escena de banco <c>BancoSilueta.unity</c>
    /// (fuera de Build Settings) y las capturas de inspección en <c>Capturas/silueta/</c>.
    /// </summary>
    public static class ConstruirSilueta
    {
        public const string Carpeta = "Assets/PortSemblant/Silueta/";
        public const string CarpetaMallas = Carpeta + "Mallas/";
        public const string CarpetaMateriales = Carpeta + "Materiales/";
        public const string RutaPrefab = ControladorSilueta.RutaPrefab;
        public const string RutaEscenaBanco = "Assets/PortSemblant/Escenas/BancoSilueta.unity";
        public const string CarpetaCapturas = "Capturas/silueta";

        static readonly int IdColor = Shader.PropertyToID("_Color");

        [MenuItem("Port-Semblant/Reconstruir Silueta")]
        public static GameObject Ejecutar()
        {
            Directory.CreateDirectory(CarpetaMallas);
            Directory.CreateDirectory(CarpetaMateriales);
            AssetDatabase.Refresh();

            Material matNegro = MaterialImpreso("Silueta_Negro", PaletaImpresa.Negro);
            Material matCarmin = MaterialImpreso("Silueta_Carmin", PaletaImpresa.Carmin);
            Material matCrema = MaterialImpreso("Silueta_Crema", PaletaImpresa.Crema);
            Material matMostaza = MaterialImpreso("Silueta_Mostaza", PaletaImpresa.Mostaza);

            float grosor = ReglasSilueta.GrosorLaminaMetros;

            Mesh mCanto = GuardarMalla(MallasSilueta.CrearMallaContornoTunica(0.014f, grosor * 0.62f), "CantoCarton");
            Mesh mTorso = GuardarMalla(MallasSilueta.CrearMallaTorso(grosor), "TorsoNegro");
            Mesh mFaldaBorde = GuardarMalla(MallasSilueta.CrearMallaBordeFalda(0.014f, grosor * 0.86f), "FaldaBordeNegro");
            Mesh mFalda = GuardarMalla(MallasSilueta.CrearMallaFalda(grosor), "FaldaCarmin");
            Mesh mPliegues = GuardarMalla(MallasSilueta.CrearMallaPliegues(grosor + 0.006f), "PlieguesCrema");
            Mesh mFaja = GuardarMalla(MallasSilueta.CrearMallaFaja(grosor + 0.008f), "FajaNegra");
            Mesh mCuello = GuardarMalla(MallasSilueta.CrearMallaCuello(grosor * 0.92f), "Cuello");
            Mesh mPierna = GuardarMalla(MallasSilueta.CrearMallaPierna(grosor * 0.72f), "Pierna");

            Mesh mAroExt = GuardarMalla(MallasSilueta.CrearAroCerrado("Silueta_AroExt", 0.198f, 0.222f, grosor + 0.004f), "AroExterior");
            Mesh mAroCarmin = GuardarMalla(MallasSilueta.CrearAroCerrado("Silueta_AroCarmin", 0.122f, 0.200f, grosor + 0.006f), "AroCarmin");
            Mesh mAroInt = GuardarMalla(MallasSilueta.CrearAroCerrado("Silueta_AroInt", 0.108f, 0.124f, grosor + 0.006f), "AroInterior");
            Mesh mDiscoCentro = GuardarMalla(MallasSilueta.CrearDisco("Silueta_DiscoCentro", 0.110f, grosor, 36), "DiscoCentral");

            Mesh mBrazo = GuardarMalla(MallasSilueta.CrearMallaBrazo(grosor * 0.88f), "Brazo");
            Mesh mManoBorde = GuardarMalla(MallasSilueta.CrearDisco("Silueta_ManoBorde", 0.062f, grosor * 0.90f, 24), "ManoBorde");
            Mesh mManoCrema = GuardarMalla(MallasSilueta.CrearDisco("Silueta_ManoCrema", 0.048f, grosor * 0.98f, 24), "ManoCrema");

            Mesh mHaloTunicaCrema = GuardarMalla(MallasSilueta.CrearMallaContornoTunica(0.032f, grosor * 0.42f), "HaloTunicaCrema");
            Mesh mHaloTunicaNegro = GuardarMalla(MallasSilueta.CrearMallaContornoTunica(0.048f, grosor * 0.24f), "HaloTunicaNegro");
            Mesh mHaloCabCrema = GuardarMalla(MallasSilueta.CrearAroCerrado("Silueta_HaloCabCrema", 0.220f, 0.252f, grosor * 0.55f), "HaloCabezaCrema");
            Mesh mHaloCabNegro = GuardarMalla(MallasSilueta.CrearAroCerrado("Silueta_HaloCabNegro", 0.250f, 0.272f, grosor * 0.35f), "HaloCabezaNegro");

            Mesh mAccSelloBase = GuardarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccSelloBase",
                new[] { new Vector2(-0.08f, -0.14f), new Vector2(0.08f, -0.14f), new Vector2(0.08f, -0.02f), new Vector2(-0.08f, -0.02f) }, grosor * 0.9f), "AccSelloBase");
            Mesh mAccSelloCarmin = GuardarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccSelloCarmin",
                new[] { new Vector2(-0.065f, -0.155f), new Vector2(0.065f, -0.155f), new Vector2(0.065f, -0.120f), new Vector2(-0.065f, -0.120f) }, grosor * 0.96f), "AccSelloCarmin");
            Mesh mAccSelloMostaza = GuardarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccSelloMostaza",
                new[] { new Vector2(-0.045f, -0.09f), new Vector2(0.045f, -0.09f), new Vector2(0.045f, -0.045f), new Vector2(-0.045f, -0.045f) }, grosor * 0.98f), "AccSelloMostaza");

            Mesh mAccReglaV = GuardarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccReglaV",
                new[] { new Vector2(-0.020f, -0.52f), new Vector2(0.048f, -0.52f), new Vector2(0.048f, 0.08f), new Vector2(-0.020f, 0.08f) }, grosor * 0.85f), "AccReglaV");
            Mesh mAccReglaB = GuardarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccReglaB",
                new[] { new Vector2(0.036f, -0.52f), new Vector2(0.060f, -0.52f), new Vector2(0.060f, 0.08f), new Vector2(0.036f, 0.08f) }, grosor * 0.92f), "AccReglaB");
            Mesh mAccReglaH = GuardarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccReglaH",
                new[] { new Vector2(-0.14f, 0.02f), new Vector2(0.060f, 0.02f), new Vector2(0.060f, 0.08f), new Vector2(-0.14f, 0.08f) }, grosor * 0.92f), "AccReglaH");

            Mesh mAccPliegoBorde = GuardarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccPliegoBorde",
                new[] { new Vector2(-0.11f, -0.22f), new Vector2(0.11f, -0.22f), new Vector2(0.11f, 0.08f), new Vector2(-0.11f, 0.08f) }, grosor * 0.78f), "AccPliegoBorde");
            Mesh mAccPliegoHoja = GuardarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccPliegoHoja",
                new[] { new Vector2(-0.092f, -0.20f), new Vector2(0.092f, -0.20f), new Vector2(0.092f, 0.06f), new Vector2(-0.092f, 0.06f) }, grosor * 0.88f), "AccPliegoHoja");
            Mesh mAccPliegoSello = GuardarMalla(MallasSilueta.CrearDisco("Silueta_AccPliegoSello", 0.042f, grosor * 0.96f, 20), "AccPliegoSello");

            Mesh mAccHilo = GuardarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccHiloRecto",
                new[] { new Vector2(-0.016f, -0.58f), new Vector2(0.016f, -0.58f), new Vector2(0.016f, 0.01f), new Vector2(-0.016f, 0.01f) }, grosor * 0.72f), "AccHiloRecto");
            Mesh mAccPlomo = GuardarMalla(MallasSilueta.CrearDisco("Silueta_AccPlomo", 0.040f, grosor * 0.88f, 20), "AccPlomo");
            Mesh mAccPlomoBorde = GuardarMalla(MallasSilueta.CrearAroCerrado("Silueta_AccPlomoBorde", 0.036f, 0.050f, grosor * 0.94f, 20), "AccPlomoBorde");

            var raiz = new GameObject("Silueta");
            var controlador = raiz.AddComponent<ControladorSilueta>();
            var cuerpo = raiz.AddComponent<CuerpoImpresoSilueta>();
            var visuales = raiz.AddComponent<VisualesModoSilueta>();

            Transform lamina = new GameObject("LaminaSilueta").transform;
            lamina.SetParent(raiz.transform, false);

            Parte("CantoCarton", lamina, mCanto, matCrema, Vector3.zero);
            Parte("TorsoNegro", lamina, mTorso, matNegro, Vector3.zero);
            Parte("FaldaBordeNegro", lamina, mFaldaBorde, matNegro, Vector3.zero);
            Parte("FaldaCarmin", lamina, mFalda, matCarmin, Vector3.zero);
            Parte("PlieguesCrema", lamina, mPliegues, matCrema, Vector3.zero);
            Parte("FajaNegra", lamina, mFaja, matNegro, Vector3.zero);
            Parte("Cuello", lamina, mCuello, matNegro, Vector3.zero);

            Transform piernaD = new GameObject("PiernaDelantera").transform;
            piernaD.SetParent(lamina, false);
            piernaD.localPosition = new Vector3(0.045f, 0.405f, 0.005f);
            Parte("LaminaPiernaD", piernaD, mPierna, matNegro, Vector3.zero);

            Transform piernaT = new GameObject("PiernaTrasera").transform;
            piernaT.SetParent(lamina, false);
            piernaT.localPosition = new Vector3(-0.045f, 0.405f, -0.005f);
            Parte("LaminaPiernaT", piernaT, mPierna, matNegro, Vector3.zero);

            Transform cabeza = new GameObject("CirculoCerrado").transform;
            cabeza.SetParent(lamina, false);
            cabeza.localPosition = new Vector3(0f, 1.735f, 0f);
            Parte("AroBordeExterior", cabeza, mAroExt, matNegro, Vector3.zero);
            MeshRenderer rAro = Parte("AroCarminCerrado", cabeza, mAroCarmin, matCarmin, Vector3.zero);
            Parte("AroBordeInterior", cabeza, mAroInt, matNegro, Vector3.zero);
            MeshRenderer rDisco = Parte("DiscoCentral", cabeza, mDiscoCentro, matMostaza, Vector3.zero);

            Transform brazo = new GameObject("BrazoImpreso").transform;
            brazo.SetParent(lamina, false);
            brazo.localPosition = new Vector3(0.115f, 1.32f, 0f);
            Parte("BrazoTinta", brazo, mBrazo, matNegro, Vector3.zero);
            Parte("ManoBorde", brazo, mManoBorde, matNegro, new Vector3(0.460f, -0.152f, 0f));
            Parte("ManoCrema", brazo, mManoCrema, matCrema, new Vector3(0.460f, -0.152f, 0f));

            Transform halo = new GameObject("ContornoAltoContraste").transform;
            halo.SetParent(lamina, false);
            Parte("HaloTunicaCrema", halo, mHaloTunicaCrema, matCrema, Vector3.zero);
            Parte("HaloTunicaNegro", halo, mHaloTunicaNegro, matNegro, Vector3.zero);
            Parte("HaloCabezaCrema", halo, mHaloCabCrema, matCrema, new Vector3(0f, 1.735f, 0f));
            Parte("HaloCabezaNegro", halo, mHaloCabNegro, matNegro, new Vector3(0f, 1.735f, 0f));
            halo.gameObject.SetActive(false);

            Vector3 posMano = new(0.490f, -0.175f, 0f);

            var accAlm = new GameObject("Accesorio_Almacenes_Sello");
            accAlm.transform.SetParent(brazo, false);
            accAlm.transform.localPosition = posMano;
            Parte("SelloBase", accAlm.transform, mAccSelloBase, matNegro, Vector3.zero);
            Parte("SelloCarmin", accAlm.transform, mAccSelloCarmin, matCarmin, Vector3.zero);
            Parte("SelloMostaza", accAlm.transform, mAccSelloMostaza, matMostaza, Vector3.zero);
            accAlm.SetActive(false);

            var accPas = new GameObject("Accesorio_Pasaje_Regla");
            accPas.transform.SetParent(brazo, false);
            accPas.transform.localPosition = posMano;
            Parte("ReglaVertical", accPas.transform, mAccReglaV, matCarmin, Vector3.zero);
            Parte("ReglaBorde", accPas.transform, mAccReglaB, matNegro, Vector3.zero);
            Parte("ReglaEscuadra", accPas.transform, mAccReglaH, matCrema, Vector3.zero);
            accPas.SetActive(false);

            var accCiu = new GameObject("Accesorio_CiudadAlta_Pliego");
            accCiu.transform.SetParent(brazo, false);
            accCiu.transform.localPosition = posMano;
            Parte("PliegoBorde", accCiu.transform, mAccPliegoBorde, matNegro, Vector3.zero);
            Parte("PliegoHoja", accCiu.transform, mAccPliegoHoja, matCrema, Vector3.zero);
            Parte("PliegoSello", accCiu.transform, mAccPliegoSello, matCarmin, new Vector3(0.02f, -0.11f, 0f));
            accCiu.SetActive(false);

            var accBar = new GameObject("Accesorio_BarrioViejo_HiloImpreso");
            accBar.transform.SetParent(brazo, false);
            accBar.transform.localPosition = posMano;
            Parte("HiloRectoCarmin", accBar.transform, mAccHilo, matCarmin, Vector3.zero);
            Parte("PlomoMostaza", accBar.transform, mAccPlomo, matMostaza, new Vector3(0f, -0.59f, 0f));
            Parte("PlomoBorde", accBar.transform, mAccPlomoBorde, matNegro, new Vector3(0f, -0.59f, 0f));
            accBar.SetActive(false);

            cuerpo.ConfigurarDesdeEditor(
                lamina, cabeza, brazo, piernaD, piernaT, halo, rDisco, rAro,
                accAlm, accPas, accCiu, accBar,
                matNegro, matCarmin, matCrema, matMostaza);
            controlador.ConfigurarComponentesEnEditor(cuerpo, visuales);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
            Object.DestroyImmediate(raiz);
            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Prefab Silueta construido en " + RutaPrefab);
            return prefab;
        }

        /// <summary>
        /// Construye la escena de banco <c>BancoSilueta.unity</c> (fuera de Build Settings) con grisalla aguada,
        /// muro con el cartel original del muelle, la Figura de círculo abierto para contraste y estaciones
        /// de prueba para los cuatro modos (M2 a M5).
        /// </summary>
        [MenuItem("Port-Semblant/Reconstruir solo banco de Silueta")]
        public static void ReconstruirSoloBancoSilueta()
        {
            GameObject prefabSilueta = Ejecutar();
            Scene escena = MaterialesBase.NuevaEscena();

            var sol = new GameObject("Luz banco Silueta").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.48f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(24f, -38f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.48f, 0.48f, 0.48f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.82f, 0.82f, 0.82f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 260f;
            RenderSettings.reflectionIntensity = 0f;
            Material cielo = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Cielo.mat");
            if (cielo) RenderSettings.skybox = cielo;

            var estiloAguada = AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Aguada.asset");
            if (estiloAguada)
            {
                var g = new GameObject("Grisalla").AddComponent<Grisalla>();
                g.Variantes = new[] { estiloAguada };
                g.Actual = 0;
            }

            // Materiales propios del banco guardados exclusivamente bajo Assets/PortSemblant/Silueta/Materiales/.
            Material suelo = MaterialGrisallaBanco("BancoSilueta_Suelo", 0.90f);
            Material muro = MaterialGrisallaBanco("BancoSilueta_Muro", 0.82f);
            Material zocalo = MaterialGrisallaBanco("BancoSilueta_Zocalo", 0.64f);
            Material utileria = MaterialGrisallaBanco("BancoSilueta_Utileria", 0.56f);
            Material tintaMarco = MaterialGrisallaBanco("BancoSilueta_MarcoTinta", 0.14f);
            Material matNegro = MaterialImpreso("Silueta_Negro", PaletaImpresa.Negro);

            Transform escenario = new GameObject("EscenarioBancoSilueta").transform;
            MaterialesBase.Caja("SueloCalle", escenario, 0f, -0.25f, 4f, 64f, 0.5f, 40f, suelo, colision: true);

            // Muro de fondo con el cartel LA FIGURE del muelle (lectura directa del material existente sin modificarlo).
            MaterialesBase.Caja("MuroFondo", escenario, 0f, 2.4f, 8.5f, 52f, 4.8f, 0.5f, muro, colision: true);
            MaterialesBase.Caja("ZocaloFondo", escenario, 0f, 0.35f, 8.22f, 52f, 0.70f, 0.12f, zocalo, colision: false);
            Transform placaCartel = MaterialesBase.Caja("CartelOrigenMuelle", escenario, 0f, 2.05f, 8.20f, 1.56f, 2.20f, 0.08f, matNegro, colision: false);
            PegarLaminaSoloLectura(placaCartel, "cartel_figure");

            // Referencias de entorno mínimas por estación (separadas para que ninguna se cuele en la vista de otra).
            Transform estM2 = MaterialesBase.Contenedor("Estacion_M2_Almacenes", escenario);
            MaterialesBase.Caja("CajaAlmacen_0", estM2, -17.2f, 0.55f, 5.2f, 1.1f, 1.1f, 1.1f, utileria, colision: false);
            MaterialesBase.Caja("CajaAlmacen_1", estM2, -15.9f, 0.42f, 5.5f, 0.84f, 0.84f, 0.84f, zocalo, colision: false);

            Transform estM3 = MaterialesBase.Contenedor("Estacion_M3_Pasaje", escenario);
            ConstruirMarcoReferenciaPasaje(estM3, new Vector3(-8.5f, 0f, 3.0f), 4.2f, 3.0f, tintaMarco);

            Transform estM4 = MaterialesBase.Contenedor("Estacion_M4_CiudadAlta", escenario);
            MaterialesBase.Caja("PedestalPlaca", estM4, 8.5f, 0.65f, 3.2f, 0.70f, 1.30f, 0.40f, zocalo, colision: false);
            Transform placaCiudad = MaterialesBase.Caja("PlacaOficialBanco", estM4, 8.5f, 1.54f, 3.2f, 1.62f, 0.56f, 0.10f, matNegro, colision: false);
            PegarLaminaTexturaBanco(placaCiudad, "ville_port_semblant", "BancoSilueta_LaminaPlaca");

            Transform estM5 = MaterialesBase.Contenedor("Estacion_M5_BarrioViejo", escenario);
            MaterialesBase.Caja("ArcoPatioIzq", estM5, 16.5f, 1.4f, 5.5f, 0.5f, 2.8f, 0.5f, utileria, colision: false);
            MaterialesBase.Caja("ArcoPatioDer", estM5, 20.5f, 1.4f, 5.5f, 0.5f, 2.8f, 0.5f, utileria, colision: false);
            MaterialesBase.Caja("ArcoPatioDintel", estM5, 18.5f, 2.85f, 5.5f, 4.6f, 0.45f, 0.55f, zocalo, colision: false);

            // Figura de referencia con círculo abierto (sin modificar Figura.prefab).
            GameObject prefabFigura = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirFigura.RutaPrefab);
            if (prefabFigura)
            {
                var fig = (GameObject)PrefabUtility.InstantiatePrefab(prefabFigura, escena);
                fig.name = "FiguraReferencia";
                fig.transform.SetPositionAndRotation(new Vector3(-1.35f, 0.02f, 2.5f), Quaternion.Euler(0f, 180f, 0f));
                var et = fig.GetComponent<FiguraEterea>();
                if (et) et.Definicion = 0.75f;
            }

            // Instancia principal del prefab de la Silueta.
            var silGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabSilueta, escena);
            silGo.name = "SiluetaBanco";
            silGo.transform.SetPositionAndRotation(new Vector3(0.85f, 0f, 2.5f), Quaternion.Euler(0f, 180f, 0f));

            // Cámara principal.
            var camGo = new GameObject("Cámara") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.farClipPlane = 260f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            camGo.transform.SetPositionAndRotation(new Vector3(-0.2f, 1.65f, -3.2f), Quaternion.LookRotation(new Vector3(-0.2f, 1.1f, 2.5f) - new Vector3(-0.2f, 1.65f, -3.2f)));

            MaterialesBase.GuardarEscena(escena, "BancoSilueta");
            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] BancoSilueta.unity reconstruido (fuera de Build Settings).");
        }

        /// <summary>
        /// Toma capturas limpias (1600x900) en <c>Capturas/silueta/</c>: frente, perfil y canto plano,
        /// contraste alto y los cuatro modos de barrio (M2 a M5) para verificación en color, grises y 320 px.
        /// </summary>
        [MenuItem("Port-Semblant/Capturar galería de Silueta")]
        public static void CapturarGaleria()
        {
            ReconstruirSoloBancoSilueta();
            Scene escena = EditorSceneManager.OpenScene(RutaEscenaBanco, OpenSceneMode.Single);
            Directory.CreateDirectory(CarpetaCapturas);

            Camera cam = Camera.main;
            ControladorSilueta silueta = Object.FindAnyObjectByType<ControladorSilueta>();
            FiguraEterea figura = Object.FindAnyObjectByType<FiguraEterea>();
            if (!cam || !silueta)
                throw new InvalidOperationException("Falta cámara o ControladorSilueta en BancoSilueta.unity.");

            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            OpcionesDelJuego.AplicarAjustesVisualesDeShader();

            if (figura)
            {
                figura.Definicion = 0.8f;
                figura.CuerpoDeTinta?.Recolocar();
                figura.AvanzarPostura(1f / 60f);
                var hilo = figura.GetComponentInChildren<HiloDeTinta>();
                if (hilo) { hilo.Reiniciar(); hilo.Simular(120); }
            }

            // Primera pasada de calentamiento para asegurar shaders compilados.
            cam.Render();

            // 1. Frente junto a la Figura (círculo cerrado impreso frente a círculo abierto de tinta).
            silueta.OrientacionVisual = OrientacionVisualSilueta.DeFrente;
            silueta.MostrarVisualesDeModo = false;
            silueta.ActivarModo(ModoSilueta.HuellasAlmacenes, new Vector3(0.95f, 0f, 2.5f), Vector3.back);
            silueta.Cuerpo.FijarOrientacion(OrientacionVisualSilueta.DeFrente);
            silueta.Cuerpo.AplicarAccesorioPorModo(ModoSilueta.Inactiva);
            GrabarVista(cam, "01-frente-y-figura", new Vector3(-0.20f, 1.55f, -2.55f), new Vector3(-0.15f, 1.15f, 2.5f));

            // 2. Perfil de marcha + muestra lateral de canto plano (sin solapar el cartel de fondo).
            GameObject muestraCanto = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab), escena);
            muestraCanto.name = "MuestraCantoPlano";
            var ctrlCanto = muestraCanto.GetComponent<ControladorSilueta>();
            ctrlCanto.MostrarVisualesDeModo = false;
            ctrlCanto.OrientacionVisual = OrientacionVisualSilueta.DePerfil;
            ctrlCanto.ActivarModo(ModoSilueta.HuellasAlmacenes, new Vector3(2.35f, 0f, 2.5f), Vector3.back);
            ctrlCanto.Cuerpo.AplicarAccesorioPorModo(ModoSilueta.Inactiva);

            silueta.OrientacionVisual = OrientacionVisualSilueta.DePerfil;
            silueta.ActivarModo(ModoSilueta.HuellasAlmacenes, new Vector3(0.95f, 0f, 2.5f), Vector3.right);
            silueta.Cuerpo.AplicarAccesorioPorModo(ModoSilueta.Inactiva);
            silueta.Cuerpo.ActualizarAnimacion(0.18f, EstadoActividadSilueta.Caminando, 1.7f, 0f, reducirMovimiento: false);
            GrabarVista(cam, "02-perfil-y-canto", new Vector3(0.55f, 1.48f, -2.85f), new Vector3(0.65f, 1.05f, 2.5f));
            Object.DestroyImmediate(muestraCanto);

            // 3. Contraste alto (doble contorno crema/negro y centro crema dentro de PaletaImpresa).
            OpcionesDelJuego.FijarContrasteDeTinta(ContrasteDeTinta.Alto, guardar: false);
            silueta.OrientacionVisual = OrientacionVisualSilueta.DeFrente;
            silueta.ActivarModo(ModoSilueta.HuellasAlmacenes, new Vector3(0.95f, 0f, 2.5f), Vector3.back);
            silueta.Cuerpo.AplicarAccesorioPorModo(ModoSilueta.Inactiva);
            silueta.RefrescarAccesibilidad();
            GrabarVista(cam, "03-contraste-alto", new Vector3(-0.20f, 1.55f, -2.55f), new Vector3(-0.15f, 1.15f, 2.5f));

            OpcionesDelJuego.FijarContrasteDeTinta(ContrasteDeTinta.Normal, guardar: false);
            silueta.RefrescarAccesibilidad();
            silueta.MostrarVisualesDeModo = true;

            // 4. Modo 2 (Almacenes): caminando de perfil estampando huellas impresas idénticas.
            var rutaM2 = new[] { new Vector3(-18.5f, 0f, 2.8f), new Vector3(-12.5f, 0f, 2.8f) };
            silueta.OrientacionVisual = OrientacionVisualSilueta.DePerfil;
            silueta.Almacenes.ConfigurarRuta("cafe", rutaM2, velocidadMetrosPorSegundo: 1.7f, pasoFijoMetros: 0.78f, duracionSecadoSegundos: 25f, rutaCiclica: false);
            silueta.ActivarParaMundo(2, rutaM2[0], Vector3.right);
            for (int i = 0; i < 24; i++) silueta.Avanzar(0.1f);
            GrabarVista(cam, "04-modo2-almacenes", new Vector3(-15.6f, 3.05f, -2.4f), new Vector3(-15.7f, 0.70f, 2.8f));

            // 5. Modo 3 (El Pasaje): recortando el lado derecho del marco callejero.
            var marcoM3 = new RectMarcoCalle(new Vector3(-8.5f, 0f, 3.0f), ancho: 4.2f, alto: 3.0f);
            silueta.OrientacionVisual = OrientacionVisualSilueta.DePerfil;
            silueta.Pasaje.FijarParametrosRecorte(fraccionRecorteObjetivo: 0.34f, velocidadMetrosPorSegundo: 2.5f, velocidadCierre: 0.8f);
            silueta.ActivarParaMundo(3, new Vector3(-5.6f, 0f, 3.0f), Vector3.left);
            silueta.Pasaje.ActualizarMarcoObjetivo(marcoM3, LadoDeMarco.Derecho);
            for (int i = 0; i < 25; i++) silueta.Avanzar(0.1f);
            GrabarVista(cam, "05-modo3-pasaje", new Vector3(-8.2f, 3.35f, -2.5f), new Vector3(-8.3f, 0.75f, 3.0f));

            // 6. Modo 4 (Ciudad Alta): juntando firmas impresas idénticas en anillo frente a la placa PORT-SEMBLANT.
            silueta.OrientacionVisual = OrientacionVisualSilueta.DePerfil;
            silueta.CiudadAlta.ConfigurarPlaca(new Vector3(8.5f, 0f, 3.2f), nuevoRadioAnillo: 2.25f, nuevoIntervaloFirma: 0.45f, nuevoMaximoFirmas: 10);
            silueta.ActivarParaMundo(4, new Vector3(10.75f, 0f, 3.2f), Vector3.back);
            for (int i = 0; i < 30; i++) silueta.Avanzar(0.1f);
            // Coloca la Silueta en perfil legible en el cuadrante delantero derecho estampando junto a las firmas.
            silueta.transform.SetPositionAndRotation(new Vector3(10.45f, 0f, 1.95f), Quaternion.LookRotation(new Vector3(-0.92f, 0f, 0.38f), Vector3.up));
            silueta.Cuerpo.ActualizarAnimacion(0.1f, EstadoActividadSilueta.Actuando, 0f, 0.85f, reducirMovimiento: false);
            GrabarVista(cam, "06-modo4-ciudad-alta", new Vector3(8.5f, 3.15f, -2.6f), new Vector3(8.7f, 0.85f, 3.0f));

            // 7. Modo 5 (Barrio Viejo): eco retrasado repitiendo los pasos de la Figura + doble lámina impresa.
            silueta.OrientacionVisual = OrientacionVisualSilueta.DePerfil;
            silueta.BarrioViejo.ConfigurarEco(nuevoRetrasoSegundos: 1.0f);
            silueta.ActivarParaMundo(5, new Vector3(16.0f, 0f, 2.5f), Vector3.right);
            for (int i = 0; i < 28; i++)
            {
                Vector3 posJug = new(16.0f + i * 0.16f, 0f, 2.5f);
                if (i == 12) silueta.BarrioViejo.RegistrarGesto(posJug, Vector3.right, TipoGestoEco.MarcarRitmo, "carnaval");
                else silueta.BarrioViejo.RegistrarEstadoJugador(posJug, Vector3.right);
                silueta.Avanzar(0.1f);
            }
            if (figura)
            {
                figura.transform.SetPositionAndRotation(new Vector3(20.3f, 0.02f, 2.5f), Quaternion.Euler(0f, 90f, 0f));
                figura.CuerpoDeTinta?.Recolocar();
                figura.AvanzarPostura(1f / 60f);
                var hilo = figura.GetComponentInChildren<HiloDeTinta>();
                if (hilo) { hilo.Reiniciar(); hilo.Simular(90); }
            }
            GrabarVista(cam, "07-modo5-barrio-viejo", new Vector3(18.7f, 2.50f, -2.6f), new Vector3(18.7f, 1.05f, 2.6f));

            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            Debug.Log("[Port-Semblant] Galería de capturas de Silueta escrita en " + CarpetaCapturas);
        }

        static void ConstruirMarcoReferenciaPasaje(Transform padre, Vector3 centro, float ancho, float alto, Material matTinta)
        {
            const float g = 0.07f;
            float y = 0.03f;
            MaterialesBase.Caja("MarcoBordeSur", padre, centro.x, y, centro.z - alto * 0.5f, ancho + g, 0.03f, g, matTinta, colision: false);
            MaterialesBase.Caja("MarcoBordeNorte", padre, centro.x, y, centro.z + alto * 0.5f, ancho + g, 0.03f, g, matTinta, colision: false);
            MaterialesBase.Caja("MarcoBordeOeste", padre, centro.x - ancho * 0.5f, y, centro.z, g, 0.03f, alto, matTinta, colision: false);
            MaterialesBase.Caja("MarcoBordeEste", padre, centro.x + ancho * 0.5f, y, centro.z, g, 0.03f, alto, matTinta, colision: false);
        }

        static void GrabarVista(Camera cam, string nombre, Vector3 posCam, Vector3 mira)
        {
            cam.transform.position = posCam;
            cam.transform.LookAt(mira);

            const int ancho = 1600;
            const int alto = 900;
            var destino = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = destino;
            cam.Render();
            RenderTexture.active = destino;
            var img = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
            img.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            File.WriteAllBytes(Path.Combine(CarpetaCapturas, nombre + ".png"), img.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(img);
            Object.DestroyImmediate(destino);
        }

        static MeshRenderer Parte(string nombre, Transform padre, Mesh malla, Material mat, Vector3 posLocal)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        static Mesh GuardarMalla(Mesh m, string nombre)
        {
            string ruta = CarpetaMallas + nombre + ".asset";
            var previa = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (!previa)
            {
                AssetDatabase.CreateAsset(m, ruta);
                return m;
            }
            previa.Clear();
            previa.name = m.name;
            previa.vertices = m.vertices;
            previa.normals = m.normals;
            if (m.uv != null && m.uv.Length == m.vertexCount) previa.uv = m.uv;
            previa.triangles = m.triangles;
            previa.bounds = m.bounds;
            EditorUtility.SetDirty(previa);
            Object.DestroyImmediate(m);
            return previa;
        }

        static Material MaterialImpreso(string nombre, Color color)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader s = Shader.Find(CuerpoImpresoSilueta.NombreShaderImpreso);
            if (!s) throw new InvalidOperationException("Falta el shader " + CuerpoImpresoSilueta.NombreShaderImpreso);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = s;
            mat.SetColor(IdColor, color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material MaterialGrisallaBanco(string nombre, float valor)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader s = Shader.Find("PortSemblant/Grisalla");
            if (!s) throw new InvalidOperationException("Falta el shader PortSemblant/Grisalla");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = s;
            mat.SetFloat("_Valor", valor);
            mat.SetFloat("_Pigmento", 3f);
            mat.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            mat.SetVector("_Franjas", Vector4.zero);
            mat.SetFloat("_SoloConColor", 0f);
            mat.DisableKeyword("_SOLOCONCOLOR_ON");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void PegarLaminaSoloLectura(Transform placa, string nombreLamina)
        {
            Material matLamina = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Laminas/Lamina_" + nombreLamina + ".mat");
            if (!matLamina) return;
            float z = 0.5f + 0.004f / Mathf.Max(0.001f, placa.localScale.z);
            MaterialesBase.Pieza(PrimitiveType.Quad, "Lamina_" + nombreLamina, placa, new Vector3(0f, 0f, -z), Vector3.one, matLamina, false);
        }

        static void PegarLaminaTexturaBanco(Transform placa, string nombreLamina, string nombreMaterialBanco)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PortSemblant/Texturas/Laminas/" + nombreLamina + ".png");
            if (!tex) return;
            Material mat = MaterialImpreso(nombreMaterialBanco, Color.white);
            mat.SetTexture("_MainTex", tex);
            EditorUtility.SetDirty(mat);
            float z = 0.5f + 0.004f / Mathf.Max(0.001f, placa.localScale.z);
            MaterialesBase.Pieza(PrimitiveType.Quad, "Lamina_" + nombreLamina, placa, new Vector3(0f, 0f, -z), Vector3.one, mat, false);
        }
    }
}
