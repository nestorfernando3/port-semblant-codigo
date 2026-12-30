using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PortSemblant.Continuidad;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Constructor aislado (cesta remendada y gesto del nudo):
    /// importa los 3 WAV a 48 kHz mono PCM, importa el FBX con materiales <c>PortSemblant/Grisalla</c>,
    /// genera el prefab en <c>Modelos/Continuidad/Resources/Continuidad/CestaRemendada.prefab</c>,
    /// construye la escena propia <c>Escenas/CestaRemendada.unity</c> (fuera de compilación)
    /// y genera las capturas de revisión en <c>Capturas/cesta/</c>.
    /// </summary>
    public static class ConstruirCestaRemendada
    {
        public const string CarpetaModelos = "Assets/PortSemblant/Modelos/Continuidad/";
        public const string CarpetaMateriales = CarpetaModelos + "Materiales/";
        public const string CarpetaRecursosPrefab = CarpetaModelos + "Resources/Continuidad/";
        public const string RutaFbx = CarpetaModelos + "cesta_remendada.fbx";
        public const string RutaPrefab = CarpetaRecursosPrefab + "CestaRemendada.prefab";
        public const string CarpetaSonido = "Assets/PortSemblant/Sonido/Continuidad/";
        public const string RutaEscena = "Assets/PortSemblant/Escenas/CestaRemendada.unity";
        public const string CarpetaCapturas = "Capturas/cesta/";
        public const string CarpetaCapturasBarrios = "Capturas/cesta-barrios/";
        public const string NombreCaminanteMercado = "Transeunte · Cesta del Mercado";
        const string ShaderGrisalla = "PortSemblant/Grisalla";

        static readonly string[] NombresSonidoDobles =
        {
            "cesta_nudo_01",
            "cesta_nudo_02",
            "cesta_nudo_03",
        };

        static readonly string[] NombresSonidoUnicos =
        {
            "cesta_nudo_uno_01",
            "cesta_nudo_uno_02",
        };

        struct FichaPersonaBarrio
        {
            public int Mundo;
            public string Nombre;
            public string RutaPrefab;
            public EstadoCestaRemendada Estado;
            public int Semilla;
            public float GiroY;
        }

        // Una persona ya existente por barrio (misma selección que la propuesta de colocación).
        static readonly FichaPersonaBarrio[] CincoPersonas =
        {
            new()
            {
                Mundo = 1,
                Nombre = "Barrio1_TranseunteMochila",
                RutaPrefab = "Assets/PortSemblant/Personajes/TranseunteMochila.prefab",
                Estado = EstadoCestaRemendada.Vacia,
                Semilla = 5401,
                GiroY = 158f,
            },
            new()
            {
                Mundo = 2,
                Nombre = "Barrio2_AmbMesaOrigen",
                RutaPrefab = "Assets/PortSemblant/Personajes/Mundo2/AmbMesaOrigen.prefab",
                Estado = EstadoCestaRemendada.ConCarga,
                Semilla = 5402,
                GiroY = 160f,
            },
            new()
            {
                Mundo = 3,
                Nombre = "Barrio3_QuienMiraPasaje",
                RutaPrefab = "Assets/PortSemblant/Personajes/Mundo3/QuienMiraPasaje.prefab",
                Estado = EstadoCestaRemendada.ConCarga,
                Semilla = 5403,
                GiroY = 162f,
            },
            new()
            {
                Mundo = 4,
                Nombre = "Barrio4_AmbienteLectorBib",
                RutaPrefab = "Assets/PortSemblant/Personajes/Mundo4/AmbienteLectorBib.prefab",
                Estado = EstadoCestaRemendada.ConRemiendoExtra,
                Semilla = 5404,
                GiroY = 160f,
            },
            new()
            {
                Mundo = 5,
                Nombre = "Barrio5_VecinaYaViviaAqui",
                RutaPrefab = "Assets/PortSemblant/Personajes/Mundo5/VecinaYaViviaAqui.prefab",
                Estado = EstadoCestaRemendada.ConRemiendoExtra,
                Semilla = 5405,
                GiroY = 158f,
            },
        };

        /// <summary>
        /// Modo rápido: reconstruye únicamente los recursos, prefab y escena propia
        /// <c>CestaRemendada.unity</c> sin tocar los cinco mundos ni escenas compartidas.
        /// </summary>
        [MenuItem("Port-Semblant/Reconstruir solo cesta remendada")]
        public static void ReconstruirSoloCestaRemendada()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            Directory.CreateDirectory(CarpetaRecursosPrefab);
            AssetDatabase.Refresh();

            AudioClip[] clipsDobles = ConfigurarImportacionSonido(NombresSonidoDobles);
            AudioClip[] clipsUnicos = ConfigurarImportacionSonido(NombresSonidoUnicos);
            ConfigurarImportadorFbx();
            AssetDatabase.Refresh();

            Dictionary<string, Material> mats = PrepararMateriales();
            ConstruirPrefabCesta(mats, clipsDobles, clipsUnicos);
            ConstruirEscenaPropia();

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Cesta remendada, prefab, sonido y escena CestaRemendada.unity listos.");
        }

        /// <summary>Reconstruye el paquete 54 y saca todas las capturas de revisión en Capturas/cesta/.</summary>
        [MenuItem("Port-Semblant/Reconstruir y capturar cesta remendada")]
        public static void ReconstruirYCapturar()
        {
            ReconstruirSoloCestaRemendada();
            CapturarTodo();
        }

        /// <summary>
        /// Monta la caminante independiente con cesta vacía en el Mercado de Hierro:
        /// sin <see cref="RecorridoTranseunte"/> ni <c>CompradorDelMercado</c> para que camine
        /// sin comprar, truequear ni atender ningún puesto.
        /// </summary>
        public static GestoDelNudo MontarCaminanteEnMercado(Transform padreTranseuntes)
        {
            if (!padreTranseuntes) return null;

            Transform previo = padreTranseuntes.Find(NombreCaminanteMercado);
            if (previo) Object.DestroyImmediate(previo.gameObject);

            string rutaPrefab = ConstruirPersonajes.RutaPrefab(RolPersonaje.TranseunteMochila);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab)
                throw new InvalidOperationException("Falta el prefab de caminante para el Mercado: " + rutaPrefab);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = NombreCaminanteMercado;
            go.transform.SetParent(padreTranseuntes, false);
            // Posición inicial en el tramo despejado de la nave central, libre de postes y de las visuales de los 6 signos.
            go.transform.SetLocalPositionAndRotation(new Vector3(1.15f, 0f, 23.2f), Quaternion.Euler(0f, 165f, 0f));

            var comp = go.GetComponent<ComportamientoPersonaje>() ?? go.AddComponent<ComportamientoPersonaje>();
            comp.Configurar(RolPersonaje.TranseunteMochila, 31.7f);

            var paseo = go.GetComponent<PaseoConCesta>() ?? go.AddComponent<PaseoConCesta>();
            paseo.Configurar(
                new[]
                {
                    new Vector3(1.15f, 0f, 23.2f),
                    new Vector3(1.75f, 0f, 30.8f),
                    new Vector3(1.25f, 0f, 37.8f),
                    new Vector3(-1.25f, 0f, 36.8f),
                    new Vector3(-1.55f, 0f, 26.2f),
                    new Vector3(-0.95f, 0f, 16.2f),
                    new Vector3(1.35f, 0f, 16.6f),
                },
                nuevaVelocidad: 1.05f,
                pausa: 2.2f);

            CestaRemendada cesta = CestaRemendada.Crear(go.transform, EstadoCestaRemendada.Vacia);
            var gesto = go.GetComponent<GestoDelNudo>() ?? go.AddComponent<GestoDelNudo>();
            gesto.ConfigurarReferenciasEscena(go.transform, cesta, nuevaSemilla: 5401, lado: -1);
            return gesto;
        }

        /// <summary>
        /// Monta la cesta remendada, <see cref="GestoDelNudo"/> y <see cref="DisparadorGestoPorHecho"/>
        /// sobre el cuerpo articulado ya montado de un habitante de ambiente de los barrios 2 a 5,
        /// sin tocar poses en edición ni alterar ningún <c>idPersona</c>.
        /// </summary>
        public static GestoDelNudo MontarEnHabitanteDeBarrio(
            Transform raizPersonaje,
            EstadoCestaRemendada estado,
            int semilla,
            int lado = -1,
            bool liberarAmbienteSinSigno = false,
            float radioCercania = 6.2f)
        {
            if (!raizPersonaje) return null;

            foreach (CestaRemendada vieja in raizPersonaje.GetComponentsInChildren<CestaRemendada>(true))
                if (vieja) Object.DestroyImmediate(vieja.gameObject);

            CestaRemendada cesta = CestaRemendada.Crear(raizPersonaje, estado);
            var gesto = raizPersonaje.GetComponent<GestoDelNudo>() ?? raizPersonaje.gameObject.AddComponent<GestoDelNudo>();
            gesto.ConfigurarReferenciasEscena(raizPersonaje, cesta, semilla, lado);

            var disparador = raizPersonaje.GetComponent<DisparadorGestoPorHecho>()
                          ?? raizPersonaje.gameObject.AddComponent<DisparadorGestoPorHecho>();
            disparador.Configurar(gesto, radio: radioCercania, enfriamientoSegundos: 45f,
                liberarAmbienteSinSigno: liberarAmbienteSinSigno);
            return gesto;
        }

        /// <summary>
        /// Reconstruye los cinco barrios usando únicamente los métodos <c>ReconstruirSolo...</c> de cada uno
        /// y saca las capturas reales de juego en <c>Capturas/cesta-barrios/</c>.
        /// </summary>
        [MenuItem("Port-Semblant/Reconstruir cinco barrios con cesta y capturar")]
        public static void ReconstruirCincoBarriosYCapturar()
        {
            ReconstruirSoloCestaRemendada();
            Mundos.ConstruirMundo1.ReconstruirSoloMercado();
            Mundos.ConstruirMundo2.ReconstruirSoloAlmacenes();
            Mundos.ConstruirMundo3.ReconstruirSoloPasajeYRegreso();
            Mundos.ConstruirMundo4.ReconstruirSoloCiudadAlta();
            Mundos.ConstruirMundo5.ReconstruirSoloBarrioViejo();
            CapturarTodo();
            CapturarCincoBarrios();
        }

        /// <summary>
        /// Captura cada uno de los cinco barrios reales desde distancia de juego (en gris y en color)
        /// y un plano más cercano del gesto del nudo en <c>Capturas/cesta-barrios/</c>.
        /// </summary>
        [MenuItem("Port-Semblant/Capturar cesta en los cinco barrios")]
        public static void CapturarCincoBarrios()
        {
            Directory.CreateDirectory(CarpetaCapturasBarrios);
            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);

            var barrios = new (string prefijo, string escena, string rutaDatos, int varianteGrisalla, float zHora, Color[] paletaRespaldo, float distJuego, float yawCam, float yawGesto)[]
            {
                ("barrio1-mercado",      "Mercado",     "Assets/PortSemblant/Datos/Mundo1/Mundo1_Mercado.asset",     0, 24f,  new[] { new Color(0.87f, 0.25f, 0.17f), new Color(0.95f, 0.68f, 0.20f), new Color(0.05f, 0.50f, 0.54f), new Color(0.90f, 0.72f, 0.50f) }, 6.4f,  18f,  18f),
                ("barrio2-almacenes",    "Almacenes",   "Assets/PortSemblant/Datos/Mundo2/Mundo2_Almacenes.asset",   0, 70f,  new[] { new Color(0.76f, 0.28f, 0.16f), new Color(0.22f, 0.50f, 0.58f), new Color(0.92f, 0.66f, 0.20f), new Color(0.88f, 0.80f, 0.68f) }, 6.4f, -98f, -84f),
                ("barrio3-pasaje",       "Pasaje",      "Assets/PortSemblant/Datos/Mundo3/Mundo3_Pasaje.asset",      0, 20f,  new[] { new Color(0.84f, 0.16f, 0.34f), new Color(0.18f, 0.58f, 0.72f), new Color(0.96f, 0.72f, 0.18f), new Color(0.92f, 0.86f, 0.76f) }, 6.2f,  86f,  68f),
                ("barrio4-ciudad-alta",  "CiudadAlta",  "Assets/PortSemblant/Datos/Mundo4/Mundo4_CiudadAlta.asset",  0, 108f, new[] { new Color(0.18f, 0.44f, 0.62f), new Color(0.84f, 0.36f, 0.22f), new Color(0.92f, 0.74f, 0.32f), new Color(0.90f, 0.86f, 0.76f) }, 6.4f,  12f,  10f),
                ("barrio5-barrio-viejo", "BarrioViejo", "Assets/PortSemblant/Datos/Mundo5/Mundo5_BarrioViejo.asset", 1, 32f,  new[] { new Color(0.90f, 0.54f, 0.14f), new Color(0.18f, 0.34f, 0.72f), new Color(0.84f, 0.20f, 0.24f), new Color(0.90f, 0.82f, 0.66f) }, 6.4f,  24f,  22f),
            };

            foreach (var b in barrios)
                CapturarUnBarrio(b.prefijo, b.escena, b.rutaDatos, b.varianteGrisalla, b.zHora, b.paletaRespaldo, b.distJuego, b.yawCam, b.yawGesto);

            Debug.Log("[Port-Semblant] Capturas de los cinco barrios guardadas en " + CarpetaCapturasBarrios);
        }

        static void CapturarUnBarrio(
            string prefijo, string nombreEscena, string rutaDatosMundo, int varianteGrisalla, float zHora,
            Color[] paletaRespaldo, float distJuego, float yawCamGrados, float yawGestoGrados)
        {
            EditorSceneManager.OpenScene("Assets/PortSemblant/Escenas/Base.unity", OpenSceneMode.Single);
            Scene escBarrio = EditorSceneManager.OpenScene("Assets/PortSemblant/Escenas/" + nombreEscena + ".unity", OpenSceneMode.Additive);

            Light sol = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l && l.type == LightType.Directional);
            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla)
            {
                grisalla.Actual = varianteGrisalla;
                if (grisalla.Variantes != null && varianteGrisalla < grisalla.Variantes.Length)
                    grisalla.Variantes[varianteGrisalla]?.Aplicar();
            }

            var hora = Object.FindAnyObjectByType<HoraDelDia>();
            Datos.DatosDeMundo datosMundo = AssetDatabase.LoadAssetAtPath<Datos.DatosDeMundo>(rutaDatosMundo);
            if (hora)
            {
                hora.Preparar(sol, null);
                hora.FijarMundo(datosMundo ? datosMundo.luz : null);
                hora.AplicarParaZ(zHora);
            }

            GestoDelNudo gesto = null;
            foreach (GameObject raiz in escBarrio.GetRootGameObjects())
            {
                gesto = raiz.GetComponentInChildren<GestoDelNudo>(true);
                if (gesto) break;
            }
            if (!gesto)
                throw new InvalidOperationException("No se encontró GestoDelNudo montado en " + nombreEscena);

            // Oculta la figura de Base para que no interfiera en la toma desde la distancia de juego.
            var fig = Object.FindAnyObjectByType<FiguraEterea>();
            if (fig) fig.gameObject.SetActive(false);

            Transform r = gesto.RaizEsqueleto;
            AvanzarComportamientoBase(r, 0.9f);
            gesto.FijarInstanteParaCaptura(1.62f, mantenerFijo: true, tirones: 2, lado: gesto.LadoCesta);

            var camGo = new GameObject("CamCapturaBarrio54");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 260f;
            cam.clearFlags = CameraClearFlags.Skybox;

            // Encuadre despejado a distancia de juego (comprueba que ningún muro o columna tape a la persona).
            Vector3 centro = r.position + Vector3.up * 1.02f;
            Vector3 posJuego = ElegirCamaraDespejada(r, centro, distJuego, yawCamGrados, alturaExtra: 0.78f);
            cam.transform.position = posJuego;
            cam.transform.LookAt(centro);

            // 1. Distancia de juego en GRISES (sin zonas de color activas).
            foreach (ZonaDeColor z in Object.FindObjectsByType<ZonaDeColor>(FindObjectsSortMode.None))
                z.Retirar();
            Texture2D texGris = Tomar(cam, 1440, 810);
            GuardarPng(CarpetaCapturasBarrios + prefijo + "-gris.png", texGris);
            Object.DestroyImmediate(texGris);

            // 2. Distancia de juego en COLOR (con la paleta real del barrio; nunca se guarda en la escena).
            var zonaTempGo = new GameObject("ZonaCapturaTemporal54");
            zonaTempGo.transform.position = centro;
            var zonaTemp = zonaTempGo.AddComponent<ZonaDeColor>();
            zonaTemp.Preparar(null, Array.Empty<Renderer>(), paletaRespaldo, 28f);
            zonaTemp.Tecnica = nombreEscena == "BarrioViejo" ? TecnicaDeColor.Oleo
                             : nombreEscena == "CiudadAlta" ? TecnicaDeColor.AcrilicoDenso
                             : nombreEscena == "Pasaje" ? TecnicaDeColor.Acrilico
                             : TecnicaDeColor.Acuarela;
            zonaTemp.Fijar(zonaTemp.Total);

            Texture2D texColor = Tomar(cam, 1440, 810);
            GuardarPng(CarpetaCapturasBarrios + prefijo + "-color.png", texColor);
            Object.DestroyImmediate(texColor);

            // 3. Plano cercano del GESTO en el propio barrio (verifica pulgar-nudo y cero choques con muebles/muros).
            cam.fieldOfView = 30f;
            Vector3 focoGesto = gesto.Cesta ? gesto.Cesta.PuntoNudoMundo * 0.55f + centro * 0.45f : centro;
            cam.transform.position = ElegirCamaraDespejada(r, focoGesto, 2.30f, yawGestoGrados, alturaExtra: 0.24f);
            cam.transform.LookAt(focoGesto);

            Texture2D texGesto = Tomar(cam, 1280, 720);
            GuardarPng(CarpetaCapturasBarrios + prefijo + "-gesto.png", texGesto);
            Object.DestroyImmediate(texGesto);

            zonaTemp.Retirar();
            Object.DestroyImmediate(zonaTempGo);
            Object.DestroyImmediate(camGo);
        }

        static Vector3 ElegirCamaraDespejada(Transform persona, Vector3 objetivo, float distancia, float yawGrados, float alturaExtra)
        {
            float[] angulos = { yawGrados, -yawGrados, 0f, 48f, -48f, 72f, -72f, 130f, -130f };
            float mejorDist = -1f;
            Vector3 mejorPos = objetivo + persona.forward * distancia + Vector3.up * alturaExtra;

            foreach (float ang in angulos)
            {
                Vector3 dir = Quaternion.AngleAxis(ang, Vector3.up) * persona.forward;
                dir.y = 0f;
                if (dir.sqrMagnitude < 1e-4f) continue;
                dir.Normalize();

                Vector3 cand = objetivo + dir * distancia + Vector3.up * alturaExtra;
                Vector3 rayVec = cand - objetivo;
                float rayDist = rayVec.magnitude;
                if (!Physics.Raycast(objetivo, rayVec / rayDist, out RaycastHit hit, rayDist - 0.15f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore))
                    return cand;

                if (hit.distance > mejorDist)
                {
                    mejorDist = hit.distance;
                    mejorPos = objetivo + (rayVec / rayDist) * Mathf.Max(1.4f, hit.distance - 0.25f);
                }
            }
            return mejorPos;
        }

        public static void CapturarTodo()
        {
            if (!File.Exists(RutaEscena))
                ReconstruirSoloCestaRemendada();

            EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);
            Directory.CreateDirectory(CarpetaCapturas);

            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);

            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla) grisalla.Actual = 0;

            ZonaDeColor zona = Object.FindAnyObjectByType<ZonaDeColor>();
            Camera cam = Camera.main;
            if (!cam) throw new InvalidOperationException("Falta cámara principal en CestaRemendada.unity.");

            GestoDelNudo[] gestos = ObtenerGestosOrdenados();
            if (gestos.Length != 5)
                throw new InvalidOperationException($"Se esperaban 5 personas en CestaRemendada.unity y hay {gestos.Length}.");

            cam.Render();

            // 1. Captura «ANTES»: las cinco personas existentes en su postura propia, sin cesta ni gesto.
            if (zona) zona.Retirar();
            foreach (GestoDelNudo g in gestos)
            {
                if (g.Cesta) g.Cesta.gameObject.SetActive(false);
                g.enabled = false;
                AvanzarComportamientoBase(g.RaizEsqueleto, 0.8f);
                // Restaura escala de objetos propios solo para la referencia de "antes".
                Transform objD = g.Esqueleto.ObtenerTransform("Objeto.D");
                Transform objI = g.Esqueleto.ObtenerTransform("Objeto.I");
                if (objD) objD.localScale = Vector3.one;
                if (objI) objI.localScale = Vector3.one;
            }
            EncuadrarFilaCinco(cam);
            Texture2D texAntes = Tomar(cam, 1600, 720);
            GuardarPng(CarpetaCapturas + "antes-cinco-personas.png", texAntes);
            Object.DestroyImmediate(texAntes);

            // Reactiva cestas y gestos en el momento exacto del segundo tirón (pulgar firme sobre el nudo).
            foreach (GestoDelNudo g in gestos)
            {
                if (g.Cesta) g.Cesta.gameObject.SetActive(true);
                g.enabled = true;
            }
            PosarTodosEnInstante(gestos, 1.62f);

            // 2. Las cinco personas en GRISES (grisalla de aguada) realizando el gesto del nudo.
            if (zona) zona.Retirar();
            EncuadrarFilaCinco(cam);
            Texture2D texGrises = Tomar(cam, 1600, 720);
            GuardarPng(CarpetaCapturas + "cinco-personas-grises.png", texGrises);

            // 3. Versión a 320 px de ancho en grises.
            Texture2D texGrises320 = Redimensionar(texGrises, 320);
            GuardarPng(CarpetaCapturas + "cinco-personas-grises-320px.png", texGrises320);
            Object.DestroyImmediate(texGrises320);
            Object.DestroyImmediate(texGrises);

            // 4. Las cinco personas en COLOR (acuarela) realizando el gesto del nudo.
            if (zona) zona.Fijar(zona.Total);
            EncuadrarFilaCinco(cam);
            Texture2D texColor = Tomar(cam, 1600, 720);
            GuardarPng(CarpetaCapturas + "cinco-personas-color.png", texColor);

            // 5. Versión a 320 px de ancho en color.
            Texture2D texColor320 = Redimensionar(texColor, 320);
            GuardarPng(CarpetaCapturas + "cinco-personas-color-320px.png", texColor320);
            Object.DestroyImmediate(texColor320);
            Object.DestroyImmediate(texColor);

            // 6. Detalle del pulgar sobre el nudo en los cinco esqueletos (tira de 5 planos cerrados en color).
            CapturarDetallePulgarCinco(cam, gestos, zona);

            // 7. Tres estados de la misma cesta lado a lado (arriba grises, abajo color).
            CapturarTresEstados(cam, zona);

            // 8. Silueta real a 20 metros en grises (asa torcida y nudo que sobresale).
            CapturarSilueta20m(cam, gestos[2], zona);

            // 9. Vuelta completa de 360° (frente, costado exterior, espalda y tres cuartos interior).
            Capturar360(cam, gestos[0], zona);

            // 10. Cuatro fases del gesto: reposo, apoyo en cadera, paso del pulgar y segundo tirón.
            CapturarFasesGesto(cam, gestos[4], zona);

            // 11. Cambio de lado bilateral: izquierda (pulgar derecho) frente a derecha (pulgar izquierdo).
            CapturarCambioDeLado(cam, gestos[2], zona);

            // Restaura escena limpia para pruebas.
            if (zona) zona.Retirar();
            foreach (GestoDelNudo g in gestos) g.LiberarCaptura();

            Debug.Log("[Port-Semblant] Todas las capturas del Encargo 54 guardadas en " + CarpetaCapturas);
        }

        static AudioClip[] ConfigurarImportacionSonido(string[] nombres)
        {
            var clips = new AudioClip[nombres.Length];
            for (int i = 0; i < nombres.Length; i++)
            {
                string ruta = CarpetaSonido + nombres[i] + ".wav";
                var imp = AssetImporter.GetAtPath(ruta) as AudioImporter;
                if (!imp)
                    throw new InvalidOperationException("Falta el sonido de la cesta: " + ruta);

                var ajustes = imp.defaultSampleSettings;
                bool cambia = !imp.forceToMono
                    || imp.loadInBackground
                    || ajustes.loadType != AudioClipLoadType.DecompressOnLoad
                    || ajustes.compressionFormat != AudioCompressionFormat.PCM
                    || ajustes.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate
                    || !ajustes.preloadAudioData;

                if (cambia)
                {
                    imp.forceToMono = true;
                    imp.loadInBackground = false;
                    ajustes.loadType = AudioClipLoadType.DecompressOnLoad;
                    ajustes.compressionFormat = AudioCompressionFormat.PCM;
                    ajustes.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                    ajustes.preloadAudioData = true;
                    imp.defaultSampleSettings = ajustes;
                    imp.SaveAndReimport();
                }

                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
                if (!clips[i])
                    throw new InvalidOperationException("No se pudo cargar AudioClip: " + ruta);
            }
            return clips;
        }

        static void ConfigurarImportadorFbx()
        {
            var imp = AssetImporter.GetAtPath(RutaFbx) as ModelImporter;
            if (!imp)
                throw new InvalidOperationException("Falta el modelo FBX de la cesta: " + RutaFbx);

            bool reimportar = false;
            if (!imp.isReadable) { imp.isReadable = true; reimportar = true; }
            if (imp.importAnimation) { imp.importAnimation = false; reimportar = true; }
            if (imp.animationType != ModelImporterAnimationType.None)
            {
                imp.animationType = ModelImporterAnimationType.None;
                reimportar = true;
            }
            if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                reimportar = true;
            }
            if (reimportar) imp.SaveAndReimport();
        }

        static Dictionary<string, Material> PrepararMateriales()
        {
            // _ColorPropio solo actúa donde llega el color (en grisalla queda 100 % valor puro),
            // para que la misma cesta conserve su palma ocre cálida y su hilo de tinta negra en los cinco barrios.
            var definiciones = new (string nombre, float valor, int pigmento, Color colorPropio)[]
            {
                ("Mat_CestaPalma",       0.74f, 1, new Color(0.86f, 0.64f, 0.24f, 0.90f)),
                ("Mat_CestaPalmaOscura", 0.46f, 0, new Color(0.62f, 0.42f, 0.16f, 0.90f)),
                ("Mat_CestaInterior",    0.22f, 0, new Color(0.32f, 0.20f, 0.10f, 0.88f)),
                ("Mat_CestaHiloTinta",   0.02f, 2, new Color(0.04f, 0.04f, 0.05f, 0.96f)),
                ("Mat_CestaCargaClara",  0.86f, 3, new Color(0.92f, 0.86f, 0.74f, 0.85f)),
                ("Mat_CestaCargaMedia",  0.38f, 2, new Color(0.18f, 0.46f, 0.52f, 0.75f)),
            };

            Shader shader = Shader.Find(ShaderGrisalla);
            if (!shader)
                throw new InvalidOperationException("Falta el shader " + ShaderGrisalla);

            var mapa = new Dictionary<string, Material>(definiciones.Length);
            foreach (var (nombre, valor, pigmento, colorPropio) in definiciones)
            {
                string rutaMat = CarpetaMateriales + nombre + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
                if (!m)
                {
                    m = new Material(shader);
                    AssetDatabase.CreateAsset(m, rutaMat);
                }
                m.shader = shader;
                m.SetFloat("_Valor", valor);
                m.SetFloat("_Pigmento", pigmento);
                m.SetColor("_ColorPropio", colorPropio);
                m.SetVector("_Franjas", Vector4.zero);
                m.SetFloat("_SoloConColor", 0f);
                EditorUtility.SetDirty(m);
                mapa[nombre] = m;
            }
            return mapa;
        }

        static GameObject ConstruirPrefabCesta(Dictionary<string, Material> mats, AudioClip[] clipsDobles, AudioClip[] clipsUnicos)
        {
            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaFbx);
            if (!modelo)
                throw new InvalidOperationException("No se pudo cargar " + RutaFbx);

            var instancia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            PrefabUtility.UnpackPrefabInstance(instancia, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instancia.name = "CestaRemendada";

            // Si Blender creó un contenedor raíz duplicado "CestaRemendada", promueve sus hijos o trabaja directo.
            Transform contenedor = instancia.transform.Find("CestaRemendada") ?? instancia.transform;
            if (contenedor != instancia.transform)
            {
                var hijos = new List<Transform>();
                for (int i = 0; i < contenedor.childCount; i++) hijos.Add(contenedor.GetChild(i));
                foreach (Transform h in hijos) h.SetParent(instancia.transform, true);
                Object.DestroyImmediate(contenedor.gameObject);
            }

            foreach (MeshRenderer mr in instancia.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] orig = mr.sharedMaterials;
                var nuevos = new Material[orig.Length];
                for (int i = 0; i < orig.Length; i++)
                {
                    string n = orig[i] ? orig[i].name : "";
                    nuevos[i] = ResolverMaterial(n, mats);
                }
                mr.sharedMaterials = nuevos;
            }

            Transform puntoCadera = BuscarHijo(instancia.transform, "PuntoCadera");
            Transform puntoAsa = BuscarHijo(instancia.transform, "PuntoAsa");
            Transform puntoNudo = BuscarHijo(instancia.transform, "PuntoNudo");
            Transform grupoNudo = BuscarHijo(instancia.transform, "CestaNudo");
            Transform grupoCarga = BuscarHijo(instancia.transform, "CestaCarga");
            Transform grupoRemiendo = BuscarHijo(instancia.transform, "CestaRemiendoExtra");

            if (!puntoCadera || !puntoAsa || !puntoNudo || !grupoNudo || !grupoCarga || !grupoRemiendo)
                throw new InvalidOperationException("Faltan subobjetos o anclas en cesta_remendada.fbx.");

            // Hace a PuntoNudo hijo de CestaNudo para que al tensarse el nudo se mueva exactamente con la malla.
            puntoNudo.SetParent(grupoNudo, true);

            var comp = instancia.AddComponent<CestaRemendada>();
            comp.ConfigurarReferencias(
                puntoCadera,
                puntoAsa,
                puntoNudo,
                grupoNudo,
                grupoCarga.gameObject,
                grupoRemiendo.gameObject,
                clipsDobles,
                clipsUnicos);
            comp.AplicarEstado(EstadoCestaRemendada.Vacia);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instancia, RutaPrefab);
            Object.DestroyImmediate(instancia);
            Debug.Log("[Port-Semblant] Prefab guardado en " + RutaPrefab);
            return prefab;
        }

        static Material ResolverMaterial(string nombreSlot, Dictionary<string, Material> mats)
        {
            foreach (KeyValuePair<string, Material> kv in mats)
                if (nombreSlot.Contains(kv.Key, StringComparison.OrdinalIgnoreCase))
                    return kv.Value;
            return mats["Mat_CestaPalma"];
        }

        static void ConstruirEscenaPropia()
        {
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Luz direccional única (sin luces puntuales por píxel adicionales para mantener < 8 ms).
            var sol = new GameObject("Luz del amanecer").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.48f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(24f, 34f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.80f, 0.79f, 0.76f);
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 280f;
            RenderSettings.reflectionIntensity = 0f;

            Material cielo = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Cielo.mat");
            if (cielo) RenderSettings.skybox = cielo;

            var estilo = new GameObject("Grisalla").AddComponent<Grisalla>();
            estilo.Variantes = new[]
            {
                AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Aguada.asset"),
                AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Empaste.asset"),
            };

            // Suelo claro de papel pintado (regla de comun-paralelo.md).
            Material papel = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_1_Papel.mat");
            GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            suelo.name = "Suelo claro";
            suelo.transform.position = new Vector3(0f, -0.5f, 0f);
            suelo.transform.localScale = new Vector3(70f, 1f, 70f);
            if (papel) suelo.GetComponent<Renderer>().sharedMaterial = papel;

            // Fila despejada de las cinco personas (una de cada barrio, giro libre 360° sin paredes detrás).
            Transform fila = new GameObject("CincoPersonas").transform;
            const float paso = 2.15f;
            float x0 = -paso * 2f;
            var gestos = new GestoDelNudo[CincoPersonas.Length];

            for (int i = 0; i < CincoPersonas.Length; i++)
            {
                FichaPersonaBarrio ficha = CincoPersonas[i];
                GameObject prefabPersona = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaPrefab);
                if (!prefabPersona)
                    throw new InvalidOperationException("Falta el prefab de habitante: " + ficha.RutaPrefab);

                var persona = (GameObject)PrefabUtility.InstantiatePrefab(prefabPersona, escena);
                persona.name = ficha.Nombre;
                persona.transform.SetParent(fila, false);
                persona.transform.SetPositionAndRotation(
                    new Vector3(x0 + i * paso, 0f, 0f),
                    Quaternion.Euler(0f, ficha.GiroY, 0f));

                // No se fuerza la pose antes de guardar la escena: Comportamiento*.Awake debe leer
                // la pose de reposo intacta del FBX al abrir la escena (evita doble aplicación).
                CestaRemendada cesta = CestaRemendada.Crear(persona.transform, ficha.Estado);
                var gesto = persona.AddComponent<GestoDelNudo>();
                gesto.ConfigurarReferenciasEscena(persona.transform, cesta, ficha.Semilla);
                gestos[i] = gesto;
            }

            // Expositor lateral con los tres estados de la misma cesta lado a lado (fuera del fondo de las 5 personas).
            Transform expositor = new GameObject("ExpositorTresEstados").transform;
            expositor.position = new Vector3(22.0f, 0f, 0f);
            Material claro = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_2_Claro.mat");

            GameObject mesa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesa.name = "BaseExpositor";
            mesa.transform.SetParent(expositor, false);
            mesa.transform.localPosition = new Vector3(0f, 0.30f, 0f);
            mesa.transform.localScale = new Vector3(2.8f, 0.60f, 0.90f);
            if (claro) mesa.GetComponent<Renderer>().sharedMaterial = claro;

            var estadosExp = new[]
            {
                EstadoCestaRemendada.Vacia,
                EstadoCestaRemendada.ConCarga,
                EstadoCestaRemendada.ConRemiendoExtra,
            };
            for (int i = 0; i < estadosExp.Length; i++)
            {
                CestaRemendada c = CestaRemendada.Crear(expositor, estadosExp[i]);
                c.name = "Muestra_" + estadosExp[i];
                c.transform.localPosition = new Vector3(-0.82f + i * 0.82f, 0.60f, 0f);
                c.transform.localRotation = Quaternion.Euler(0f, -55f, 0f);
            }

            // Zona de color amplia (paleta cálida caribeña de acuarela) cubriendo personas y expositor.
            var zonaGo = new GameObject("Zona · Color Cesta");
            zonaGo.transform.position = new Vector3(8.0f, 1.2f, 0f);
            var zona = zonaGo.AddComponent<ZonaDeColor>();
            zona.Preparar(
                null,
                Array.Empty<Renderer>(),
                new[]
                {
                    new Color(0.84f, 0.27f, 0.19f),
                    new Color(0.92f, 0.66f, 0.22f),
                    new Color(0.08f, 0.48f, 0.54f),
                    new Color(0.89f, 0.74f, 0.52f),
                },
                32f);

            var camGo = new GameObject("Cámara") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 32f;
            cam.farClipPlane = 240f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            EncuadrarFilaCinco(cam);

            var visor = camGo.AddComponent<VisorCestaRemendada>();
            visor.Preparar(gestos, zona, cam);

            if (!EditorSceneManager.SaveScene(escena, RutaEscena))
                throw new IOException("No se pudo guardar " + RutaEscena);
        }

        static void EncuadrarFilaCinco(Camera cam)
        {
            cam.fieldOfView = 28f;
            cam.transform.position = new Vector3(0.0f, 1.38f, -12.6f);
            cam.transform.LookAt(new Vector3(0.0f, 0.96f, 0.0f));
        }

        static void PosarTodosEnInstante(GestoDelNudo[] gestos, float segundos)
        {
            foreach (GestoDelNudo g in gestos)
            {
                AvanzarComportamientoBase(g.RaizEsqueleto, 0.8f);
                g.FijarInstanteParaCaptura(segundos, mantenerFijo: true);
            }
        }

        static void CapturarDetallePulgarCinco(Camera cam, GestoDelNudo[] gestos, ZonaDeColor zona)
        {
            if (zona) zona.Fijar(zona.Total);
            PosarTodosEnInstante(gestos, 1.62f);

            var paneles = new Texture2D[gestos.Length];
            cam.fieldOfView = 26f;
            for (int i = 0; i < gestos.Length; i++)
            {
                GestoDelNudo g = gestos[i];
                Vector3 nudo = g.Cesta.PuntoNudoMundo;
                Vector3 frente = g.RaizEsqueleto.forward;
                Vector3 izq = -g.RaizEsqueleto.right;
                cam.transform.position = nudo + frente * 1.18f + izq * 0.62f + Vector3.up * 0.24f;
                cam.transform.LookAt(nudo + Vector3.down * 0.04f);
                paneles[i] = Tomar(cam, 420, 420);
            }
            GuardarCuadricula(CarpetaCapturas + "detalle-pulgar-nudo.png", paneles, 5, 1);
            foreach (Texture2D t in paneles) Object.DestroyImmediate(t);
        }

        static void CapturarTresEstados(Camera cam, ZonaDeColor zona)
        {
            cam.fieldOfView = 26f;
            cam.transform.position = new Vector3(22.0f, 1.32f, -3.5f);
            cam.transform.LookAt(new Vector3(22.0f, 0.88f, 0.0f));

            if (zona) zona.Retirar();
            Texture2D gris = Tomar(cam, 1500, 460);

            if (zona) zona.Fijar(zona.Total);
            Texture2D col = Tomar(cam, 1500, 460);

            GuardarCuadricula(CarpetaCapturas + "cesta-tres-estados.png", new[] { gris, col }, 1, 2);
            Object.DestroyImmediate(gris);
            Object.DestroyImmediate(col);
        }

        static void CapturarSilueta20m(Camera cam, GestoDelNudo persona, ZonaDeColor zona)
        {
            if (zona) zona.Retirar();
            GestoDelNudo[] todos = ObtenerGestosOrdenados();
            foreach (GestoDelNudo g in todos)
            {
                AvanzarComportamientoBase(g.RaizEsqueleto, 0.8f);
                g.FijarInstanteParaCaptura(1.62f, mantenerFijo: true);
            }

            // Cámara a 20,0 metros reales en grisalla (silueta de asa torcida y nudo que sobresale).
            Vector3 centro = persona.RaizEsqueleto.position + Vector3.up * 0.92f;
            Vector3 dirCam = (persona.RaizEsqueleto.forward * 0.88f - persona.RaizEsqueleto.right * 0.47f).normalized;
            cam.fieldOfView = 22f;
            cam.transform.position = centro + dirCam * 20.0f + Vector3.up * 0.45f;
            cam.transform.LookAt(centro);

            Texture2D lejana = Tomar(cam, 1280, 720);
            GuardarPng(CarpetaCapturas + "cesta-silueta-20m.png", lejana);
            Object.DestroyImmediate(lejana);
        }

        static void Capturar360(Camera cam, GestoDelNudo persona, ZonaDeColor zona)
        {
            if (zona) zona.Fijar(zona.Total);
            AvanzarComportamientoBase(persona.RaizEsqueleto, 0.8f);
            persona.FijarInstanteParaCaptura(1.62f, mantenerFijo: true);

            Vector3 c = persona.RaizEsqueleto.position + Vector3.up * 0.88f;
            Transform r = persona.RaizEsqueleto;
            Vector3[] offsets =
            {
                r.forward * 2.55f - r.right * 0.55f + Vector3.up * 0.25f,  // frente 3/4
                -r.right * 2.65f + r.forward * 0.35f + Vector3.up * 0.22f, // costado exterior (cesta)
                -r.forward * 2.55f - r.right * 0.65f + Vector3.up * 0.28f, // espalda 3/4
                r.right * 2.45f + r.forward * 0.85f + Vector3.up * 0.28f,  // costado interior (brazo pulgar)
            };

            cam.fieldOfView = 30f;
            var paneles = new Texture2D[4];
            for (int i = 0; i < 4; i++)
            {
                cam.transform.position = c + offsets[i];
                cam.transform.LookAt(c);
                paneles[i] = Tomar(cam, 620, 620);
            }
            GuardarCuadricula(CarpetaCapturas + "cesta-360-grados.png", paneles, 2, 2);
            foreach (Texture2D t in paneles) Object.DestroyImmediate(t);
        }

        static void CapturarFasesGesto(Camera cam, GestoDelNudo persona, ZonaDeColor zona)
        {
            if (zona) zona.Fijar(zona.Total);
            float[] instantes = { 0.0f, 0.48f, 0.82f, 1.62f };
            Vector3 c = persona.RaizEsqueleto.position + Vector3.up * 0.92f;
            Transform r = persona.RaizEsqueleto;

            cam.fieldOfView = 28f;
            cam.transform.position = c + r.forward * 2.45f - r.right * 0.92f + Vector3.up * 0.22f;
            cam.transform.LookAt(c);

            var paneles = new Texture2D[instantes.Length];
            for (int i = 0; i < instantes.Length; i++)
            {
                AvanzarComportamientoBase(persona.RaizEsqueleto, 0.8f);
                persona.FijarInstanteParaCaptura(instantes[i], mantenerFijo: true);
                paneles[i] = Tomar(cam, 440, 520);
            }
            GuardarCuadricula(CarpetaCapturas + "fases-gesto.png", paneles, 4, 1);
            foreach (Texture2D t in paneles) Object.DestroyImmediate(t);
        }

        static void CapturarCambioDeLado(Camera cam, GestoDelNudo persona, ZonaDeColor zona)
        {
            if (zona) zona.Fijar(zona.Total);
            Transform r = persona.RaizEsqueleto;
            Vector3 c = r.position + Vector3.up * 0.96f;

            cam.fieldOfView = 28f;
            var paneles = new Texture2D[2];

            // Panel 0: cadera izquierda (pulgar derecho en el nudo).
            AvanzarComportamientoBase(r, 0.8f);
            persona.FijarInstanteParaCaptura(1.62f, mantenerFijo: true, tirones: 2, lado: -1);
            cam.transform.position = c + r.forward * 2.25f - r.right * 0.72f + Vector3.up * 0.16f;
            cam.transform.LookAt(c);
            paneles[0] = Tomar(cam, 540, 560);

            // Panel 1: cadera derecha tras cambiar de lado (pulgar izquierdo en el nudo).
            AvanzarComportamientoBase(r, 0.8f);
            persona.FijarInstanteParaCaptura(1.18f, mantenerFijo: true, tirones: 1, lado: 1);
            cam.transform.position = c + r.forward * 2.25f + r.right * 0.72f + Vector3.up * 0.16f;
            cam.transform.LookAt(c);
            paneles[1] = Tomar(cam, 540, 560);

            // Devuelve al lado izquierdo por defecto.
            persona.FijarInstanteParaCaptura(0f, mantenerFijo: false, tirones: 2, lado: -1);
            GuardarCuadricula(CarpetaCapturas + "cambio-de-lado-y-tiron.png", paneles, 2, 1);
            foreach (Texture2D t in paneles) Object.DestroyImmediate(t);
        }

        static GestoDelNudo[] ObtenerGestosOrdenados() =>
            Object.FindObjectsByType<GestoDelNudo>(FindObjectsSortMode.None)
                .OrderBy(g => g.RaizEsqueleto.position.x)
                .ToArray();

        static void ForzarEstadoPropio(Transform persona)
        {
            if (persona.GetComponent<ComportamientoPersonaje>() is ComportamientoPersonaje c1 && c1)
                c1.ForzarEstado(true, true);
            else if (persona.GetComponent<ComportamientoMundo2>() is ComportamientoMundo2 c2 && c2)
                c2.ForzarEstado(true, true);
            else if (persona.GetComponent<ComportamientoMundo3>() is ComportamientoMundo3 c3 && c3)
                c3.ForzarEstado(true, true);
            else if (persona.GetComponent<ComportamientoMundo4>() is ComportamientoMundo4 c4 && c4)
                c4.ForzarEstado(true, true);
            else if (persona.GetComponent<ComportamientoMundo5>() is ComportamientoMundo5 c5 && c5)
                c5.ForzarEstado(true, true);
        }

        static void AvanzarComportamientoBase(Transform persona, float dt)
        {
            if (persona.GetComponent<ComportamientoPersonaje>() is ComportamientoPersonaje c1 && c1)
            { c1.ForzarEstado(true, true); c1.Avanzar(dt); }
            else if (persona.GetComponent<ComportamientoMundo2>() is ComportamientoMundo2 c2 && c2)
            { c2.ForzarEstado(true, true); c2.Avanzar(dt); }
            else if (persona.GetComponent<ComportamientoMundo3>() is ComportamientoMundo3 c3 && c3)
            { c3.ForzarEstado(true, true); c3.Avanzar(dt); }
            else if (persona.GetComponent<ComportamientoMundo4>() is ComportamientoMundo4 c4 && c4)
            { c4.ForzarEstado(true, true); c4.Avanzar(dt); }
            else if (persona.GetComponent<ComportamientoMundo5>() is ComportamientoMundo5 c5 && c5)
            { c5.ForzarEstado(true, true); c5.Avanzar(dt); }
        }

        static Transform BuscarHijo(Transform raiz, string nombre)
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t;
            return null;
        }

        static Texture2D Tomar(Camera cam, int ancho, int alto)
        {
            foreach (SkinnedMeshRenderer smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                smr.forceMatrixRecalculationPerRender = true;
                smr.updateWhenOffscreen = true;
            }
            var rt = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            return tex;
        }

        static Texture2D Redimensionar(Texture2D origen, int nuevoAncho)
        {
            int nuevoAlto = Mathf.Max(1, Mathf.RoundToInt(origen.height * (nuevoAncho / (float)origen.width)));
            var rt = new RenderTexture(nuevoAncho, nuevoAlto, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(origen, rt);
            RenderTexture previo = RenderTexture.active;
            RenderTexture.active = rt;
            var salida = new Texture2D(nuevoAncho, nuevoAlto, TextureFormat.RGB24, false);
            salida.ReadPixels(new Rect(0, 0, nuevoAncho, nuevoAlto), 0, 0);
            salida.Apply();
            RenderTexture.active = previo;
            Object.DestroyImmediate(rt);
            return salida;
        }

        static void GuardarPng(string ruta, Texture2D tex) =>
            File.WriteAllBytes(ruta, tex.EncodeToPNG());

        static void GuardarCuadricula(string ruta, Texture2D[] paneles, int cols, int filas)
        {
            int w = paneles[0].width, h = paneles[0].height;
            const int borde = 6;
            int totalW = cols * w + (cols - 1) * borde;
            int totalH = filas * h + (filas - 1) * borde;
            var lienzo = new Texture2D(totalW, totalH, TextureFormat.RGB24, false);
            var fondo = new Color[totalW * totalH];
            var grisBorde = new Color(0.14f, 0.13f, 0.12f);
            for (int i = 0; i < fondo.Length; i++) fondo[i] = grisBorde;
            lienzo.SetPixels(fondo);

            for (int f = 0; f < filas; f++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int idx = f * cols + c;
                    if (idx >= paneles.Length) continue;
                    int px = c * (w + borde);
                    int py = (filas - 1 - f) * (h + borde);
                    lienzo.SetPixels(px, py, w, h, paneles[idx].GetPixels());
                }
            }
            lienzo.Apply();
            File.WriteAllBytes(ruta, lienzo.EncodeToPNG());
            Object.DestroyImmediate(lienzo);
        }
    }
}
