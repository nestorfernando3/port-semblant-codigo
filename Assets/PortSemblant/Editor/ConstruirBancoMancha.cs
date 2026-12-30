using System;
using System.IO;
using PortSemblant.Edicion.Mundos;
using PortSemblant.Marco;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Construye los materiales propios en <c>Runtime/Tinta/Resources/Tinta/</c> y la escena de banco
    /// <c>BancoSaltoYMancha.unity</c> (fuera de Build Settings): calle clara, cajas bajas, bordillo,
    /// escalón de margen de borde, fachada pintada con cornisa saliente, azotea y dos caminos de tinta.
    /// </summary>
    public static class ConstruirBancoMancha
    {
        public const string RutaEscena = "Assets/PortSemblant/Escenas/BancoSaltoYMancha.unity";
        const string CarpetaRecursosTinta = "Assets/PortSemblant/Runtime/Tinta/Resources/Tinta/";

        [MenuItem("Port-Semblant/Reconstruir solo banco de salto y mancha")]
        public static void ReconstruirSoloBancoMancha()
        {
            AsegurarMaterialesDeTinta();

            var materiales = new MaterialesBase();
            Scene escena = MaterialesBase.NuevaEscena();

            // Luz diurna suave igual que en Base, sin luces adicionales por píxel.
            var sol = new GameObject("Luz banco").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.48f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(24f, -42f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.46f, 0.46f, 0.46f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.78f, 0.78f);
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 260f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.skybox = MaterialesBase.Cargar("Cielo", "PortSemblant/CieloGrisalla");

            // Grisalla aguada existente (solo lectura).
            var estiloAguada = AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Aguada.asset");
            if (estiloAguada)
            {
                var g = new GameObject("Grisalla").AddComponent<Grisalla>();
                g.Variantes = new[] { estiloAguada };
                g.Actual = 0;
            }

            // Materiales de grisalla con suelo claro para lectura limpia de figura, salto y mancha.
            Material sueloClaro = MaterialesBase.Gris("BancoMancha_SueloClaro", 0.90f);
            Material fachadaClara = MaterialesBase.Gris("BancoMancha_Fachada", 0.84f);
            Material cornisaMat = MaterialesBase.Gris("BancoMancha_Cornisa", 0.66f);
            Material cajaMat = MaterialesBase.Gris("BancoMancha_Caja", 0.56f);
            Material marcoMat = MaterialesBase.Gris("BancoMancha_Marco", 0.34f);

            Transform escenario = new GameObject("EscenarioBanco").transform;

            // Suelo amplio y claro.
            MaterialesBase.Caja("SueloCalle", escenario, 0f, -0.25f, 4f, 44f, 0.5f, 44f, sueloClaro, colision: true);
            // Adoquines sutiles pintados (sin colisión) para dar referencia de avance y altura.
            for (int i = -6; i <= 6; i++)
            {
                MaterialesBase.Caja($"Loseta_{i}", escenario, i * 2.2f, 0.004f, -1.2f, 1.85f, 0.01f, 1.4f, materiales.Claro, colision: false);
            }

            // Límites del banco (altos, imposibles de saltar).
            Transform limites = MaterialesBase.Contenedor("Limites", escenario);
            MaterialesBase.Limite("LimiteOeste", limites, -20f, 4f, 0.5f, 42f);
            MaterialesBase.Limite("LimiteEste", limites, 20f, 4f, 0.5f, 42f);
            MaterialesBase.Limite("LimiteSur", limites, 0f, -15f, 42f, 0.5f);
            MaterialesBase.Limite("LimiteNorte", limites, 0f, 22f, 42f, 0.5f);

            // Zona de salto corto (izquierda y centro): caja baja, bordillo, plataforma de borde (coyote) y muro alto.
            Transform zonaSalto = MaterialesBase.Contenedor("ZonaSalto", escenario);
            MaterialesBase.Caja("CajaBaja", zonaSalto, -5.5f, 0.275f, -0.5f, 1.25f, 0.55f, 1.25f, cajaMat, colision: true);
            MaterialesBase.Caja("CajaBajaTapa", zonaSalto, -5.5f, 0.56f, -0.5f, 1.32f, 0.04f, 1.32f, cornisaMat, colision: false);

            MaterialesBase.Caja("Bordillo", zonaSalto, -8.4f, 0.19f, -0.5f, 2.6f, 0.38f, 1.5f, cornisaMat, colision: true);
            MaterialesBase.Caja("PlataformaBorde", zonaSalto, -5.5f, 0.32f, -5.2f, 2.8f, 0.64f, 2.4f, fachadaClara, colision: true);
            MaterialesBase.Caja("PlataformaDestino", zonaSalto, -5.5f, 0.32f, -9.2f, 2.8f, 0.64f, 2.4f, fachadaClara, colision: true);
            MaterialesBase.Caja("MuroAltoNoSaltable", zonaSalto, -12.5f, 1.4f, 5.5f, 0.5f, 2.8f, 3.6f, marcoMat, colision: true);

            // Edificio principal con fachada, cornisa saliente y azotea transitable.
            Transform edificio = MaterialesBase.Contenedor("EdificioFachada", escenario);
            // Cuerpo principal: x [-5..5], z [5..13], y [0..5.2]
            MaterialesBase.Caja("BloqueEdificio", edificio, 0f, 2.6f, 9.0f, 10.0f, 5.2f, 8.0f, fachadaClara, colision: true);
            // Zócalo inferior rasante para que la veta de tinta corra continua desde el suelo sin enterrarse.
            MaterialesBase.Caja("Zocalo", edificio, 0f, 0.36f, 4.99f, 10.04f, 0.72f, 0.04f, cornisaMat, colision: false);
            // Pilastras y vanos pintados, dejando libres las dos franjas verticales del camino (-1.6 y +1.6).
            foreach (float px in new[] { -4.75f, -2.62f, -0.78f, 0.78f, 2.62f, 4.75f })
                MaterialesBase.Caja($"Pilastra_{px:0.0}", edificio, px, 2.6f, 4.96f, 0.28f, 5.2f, 0.10f, cornisaMat, colision: false);
            // Ventanas y puerta centrada limpiamente entre pilastras (nunca partidas ni tapando la veta).
            foreach (float vx in new[] { -3.68f, 3.68f })
            {
                MaterialesBase.Caja($"VentanaBaja_{vx:0.0}", edificio, vx, 1.75f, 4.97f, 1.12f, 1.45f, 0.08f, marcoMat, colision: false);
                MaterialesBase.Caja($"AlfeizarBajo_{vx:0.0}", edificio, vx, 1.00f, 4.88f, 1.26f, 0.10f, 0.22f, cornisaMat, colision: false);
            }
            MaterialesBase.Caja("PuertaCentral", edificio, 0.0f, 1.25f, 4.97f, 1.04f, 2.40f, 0.08f, marcoMat, colision: false);
            foreach (float vx in new[] { -3.68f, 0.0f, 3.68f })
            {
                MaterialesBase.Caja($"VentanaAlta_{vx:0.0}", edificio, vx, 4.35f, 4.97f, 1.04f, 1.12f, 0.08f, marcoMat, colision: false);
            }
            // Cornisa saliente continua a media fachada (y = 3.22..3.58, cara delantera en z = 4.50).
            MaterialesBase.Caja("CornisaPrincipal", edificio, 0f, 3.40f, 4.75f, 10.35f, 0.36f, 0.50f, cornisaMat, colision: true);
            MaterialesBase.Caja("MolduraCornisaSup", edificio, 0f, 3.60f, 4.72f, 10.45f, 0.06f, 0.56f, materiales.Papel, colision: false);
            // Borde superior y petril de la azotea (abierto donde llega el camino de tinta en x = 1.6).
            MaterialesBase.Caja("AzoteaPavimento", edificio, 0f, 5.21f, 9.0f, 9.8f, 0.04f, 7.8f, sueloClaro, colision: false);
            MaterialesBase.Caja("PetrilSurIzq", edificio, -2.25f, 5.46f, 5.12f, 5.3f, 0.52f, 0.24f, cornisaMat, colision: true);
            MaterialesBase.Caja("PetrilSurDer", edificio, 3.95f, 5.46f, 5.12f, 2.0f, 0.52f, 0.24f, cornisaMat, colision: true);
            MaterialesBase.Caja("PetrilOeste", edificio, -4.88f, 5.46f, 9.0f, 0.24f, 0.52f, 8.0f, cornisaMat, colision: true);
            MaterialesBase.Caja("PetrilNorte", edificio, 0f, 5.46f, 12.88f, 10.0f, 0.52f, 0.24f, cornisaMat, colision: true);
            MaterialesBase.Caja("PetrilEsteSur", edificio, 4.88f, 5.46f, 6.6f, 0.24f, 0.52f, 3.0f, cornisaMat, colision: true);
            MaterialesBase.Caja("PetrilEsteNorte", edificio, 4.88f, 5.46f, 11.4f, 0.24f, 0.52f, 3.0f, cornisaMat, colision: true);
            // Detalle reconocible en la azotea: chimenea y tragaluz pintados.
            MaterialesBase.Caja("TragaluzAzotea", edificio, -2.2f, 5.55f, 9.5f, 2.2f, 0.68f, 1.8f, fachadaClara, colision: true);
            MaterialesBase.Caja("ChimeneaAzotea", edificio, 3.4f, 6.05f, 10.8f, 0.85f, 1.7f, 0.85f, cornisaMat, colision: true);

            // Camino principal: sube fachada (-1.6), sale y recorre la cornisa hasta (+1.6), sube a la azotea.
            CrearCamino(
                edificio,
                "Camino_FachadaCornisa",
                "banco-fachada-cornisa",
                abajoPos: new Vector3(-1.6f, 0.05f, 4.05f),
                arribaPos: new Vector3(1.6f, 5.25f, 6.15f),
                ancho: 0.54f,
                puntosDatos: new (Vector3 pos, Vector3 normal)[]
                {
                    (new Vector3(-1.6f, 0.26f, 4.96f), Vector3.back),
                    (new Vector3(-1.6f, 3.16f, 4.96f), Vector3.back),
                    (new Vector3(-1.6f, 3.40f, 4.48f), Vector3.back),
                    (new Vector3( 1.6f, 3.40f, 4.48f), Vector3.back),
                    (new Vector3( 1.6f, 3.68f, 4.96f), Vector3.back),
                    (new Vector3( 1.6f, 5.14f, 4.96f), Vector3.back),
                });

            // Segundo camino lateral recto en fachada este (normal +X) para probar otras orientaciones.
            CrearCamino(
                edificio,
                "Camino_LateralEste",
                "banco-lateral-este",
                abajoPos: new Vector3(5.95f, 0.05f, 9.0f),
                arribaPos: new Vector3(3.85f, 5.25f, 9.0f),
                ancho: 0.50f,
                puntosDatos: new (Vector3 pos, Vector3 normal)[]
                {
                    (new Vector3(5.00f, 0.14f, 9.0f), Vector3.right),
                    (new Vector3(5.00f, 2.70f, 9.0f), Vector3.right),
                    (new Vector3(5.00f, 5.18f, 9.0f), Vector3.right),
                });

            // Figura desde el prefab oficial (sin modificar Figura.prefab).
            GameObject prefabFigura = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirFigura.RutaPrefab);
            if (!prefabFigura) throw new InvalidOperationException("Falta " + ConstruirFigura.RutaPrefab);
            var figura = (GameObject)PrefabUtility.InstantiatePrefab(prefabFigura, escena);
            figura.transform.SetPositionAndRotation(new Vector3(-1.6f, 0.05f, 1.5f), Quaternion.identity);

            // Cámara compuesta con PaseoLibre activo.
            var camGo = new GameObject("Cámara") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 46f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(-1.6f, 3.2f, -5.5f);

            var mov = figura.GetComponent<MovimientoFigura>();
            var camComp = camGo.AddComponent<CamaraCompuesta>();
            camComp.Preparar(figura.transform, mov, ModoCamara.ConMargen);
            camComp.PaseoLibre = true;
            mov.Camara = camGo.transform;

            // Encuadre base que cubre todo el banco para orientar la cámara libre al entrar.
            Transform encuadres = MaterialesBase.Contenedor("Encuadres", escenario);
            MaterialesBase.CrearEncuadre(
                "EncuadreBanco",
                encuadres,
                new Vector3(0f, 4f, 3f),
                new Vector3(44f, 18f, 42f),
                new Vector3(0f, 1f, 3f),
                new Vector3(-1.6f, 3.2f, -5.5f),
                new Vector3(0f, 2.2f, 5.0f),
                46f,
                new Vector2(18f, 12f),
                0);

            FundidoDePapel.Asegurar(escenario);

            MaterialesBase.GuardarEscena(escena, "BancoSaltoYMancha");
            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] BancoSaltoYMancha reconstruido (fuera de Build Settings).");
        }

        public static void AsegurarMaterialesDeTinta()
        {
            Directory.CreateDirectory(CarpetaRecursosTinta);
            AssetDatabase.Refresh();
            CrearOGuardarMaterial(CarpetaRecursosTinta + "VetaDeTinta.mat", "PortSemblant/VetaDeTinta");
            CrearOGuardarMaterial(CarpetaRecursosTinta + "ManchaDeTinta.mat", "PortSemblant/ManchaDeTinta");
            AssetDatabase.SaveAssets();
        }

        static Material CrearOGuardarMaterial(string ruta, string nombreShader)
        {
            Shader s = Shader.Find(nombreShader);
            if (!s) throw new InvalidOperationException("No se encontró el shader " + nombreShader);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = s;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static CaminoDeTinta CrearCamino(
            Transform padre,
            string nombreGo,
            string id,
            Vector3 abajoPos,
            Vector3 arribaPos,
            float ancho,
            (Vector3 pos, Vector3 normal)[] puntosDatos)
        {
            var go = new GameObject(nombreGo);
            go.transform.SetParent(padre, false);

            var abajo = new GameObject("LlegadaAbajo").transform;
            abajo.SetParent(go.transform, false);
            abajo.position = abajoPos;

            var arriba = new GameObject("LlegadaArriba").transform;
            arriba.SetParent(go.transform, false);
            arriba.position = arribaPos;

            var puntos = new Transform[puntosDatos.Length];
            for (int i = 0; i < puntosDatos.Length; i++)
            {
                var p = new GameObject("P" + i).transform;
                p.SetParent(go.transform, false);
                p.position = puntosDatos[i].pos;
                Vector3 n = puntosDatos[i].normal.normalized;
                Vector3 arribaRef = Mathf.Abs(Vector3.Dot(n, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
                p.rotation = Quaternion.LookRotation(n, arribaRef);
                puntos[i] = p;
            }

            var camino = go.AddComponent<CaminoDeTinta>();
            camino.Configurar(id, puntos, abajo, arriba, ancho);
            return camino;
        }
    }
}
