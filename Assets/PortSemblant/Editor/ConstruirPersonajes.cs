using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PortSemblant.Continuidad;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Configura los FBX de personajes, genera sus materiales en PortSemblant/Grisalla,
    /// crea un prefab por personaje, construye la escena Escenas/Elenco.unity (fuera de compilación)
    /// y ofrece MontarPersonajes para sustituir a la gente provisional en escenas abiertas sin guardarlas.
    /// </summary>
    public static class ConstruirPersonajes
    {
        public const string Carpeta = "Assets/PortSemblant/Personajes/";
        public const string CarpetaMateriales = Carpeta + "Materiales/";
        public const string RutaElenco = ConstruirEscenas.Carpeta + "Elenco.unity";
        public const int LimiteTriangulos = 5000;

        struct DefinicionPersonaje
        {
            public RolPersonaje Rol;
            public string Nombre;
            public float Semilla;
            // Posición en espacio raíz de la frente, ligeramente delante del rostro, para el ancla ApoyoMascara.
            public Vector3 PosicionMascara;
            // (valor, pigmento) para las seis ranuras: Prenda, Secundaria, Cuerpo, Oscuro, Tinta, Objeto.
            // Ningún *_Cuerpo usa el pigmento 3 (papel); los valores medios se reparten entre los seis.
            public (float valor, int pigmento)[] Materiales;
        }

        static readonly DefinicionPersonaje[] Elenco =
        {
            new()
            {
                Rol = RolPersonaje.SecaPescado, Nombre = "QuienSeca", Semilla = 1.7f,
                PosicionMascara = new Vector3(0f, 1.835f, 0.170f),
                Materiales = new[] { (0.36f, 2), (0.72f, 3), (0.44f, 0), (0.16f, 2), (0.04f, 3), (0.62f, 1) },
            },
            new()
            {
                Rol = RolPersonaje.TraeVivo, Nombre = "QuienTraeVivo", Semilla = 4.3f,
                PosicionMascara = new Vector3(0f, 1.495f, 0.170f),
                Materiales = new[] { (0.46f, 0), (0.34f, 2), (0.36f, 1), (0.14f, 0), (0.04f, 3), (0.68f, 3) },
            },
            new()
            {
                Rol = RolPersonaje.FriePescado, Nombre = "QuienFrie", Semilla = 7.9f,
                PosicionMascara = new Vector3(0f, 1.670f, 0.180f),
                Materiales = new[] { (0.58f, 1), (0.34f, 0), (0.52f, 2), (0.14f, 0), (0.04f, 3), (0.72f, 3) },
            },
            new()
            {
                Rol = RolPersonaje.VendeHielo, Nombre = "QuienVendeHielo", Semilla = 11.1f,
                PosicionMascara = new Vector3(0f, 1.793f, 0.180f),
                Materiales = new[] { (0.38f, 0), (0.68f, 3), (0.62f, 1), (0.16f, 0), (0.04f, 3), (0.90f, 3) },
            },
            new()
            {
                Rol = RolPersonaje.TranseunteParaguas, Nombre = "TranseunteParaguas", Semilla = 15.6f,
                PosicionMascara = new Vector3(0f, 1.770f, 0.170f),
                Materiales = new[] { (0.26f, 0), (0.64f, 3), (0.48f, 2), (0.14f, 0), (0.04f, 3), (0.32f, 1) },
            },
            new()
            {
                Rol = RolPersonaje.TranseunteMochila, Nombre = "TranseunteMochila", Semilla = 19.4f,
                PosicionMascara = new Vector3(0f, 1.408f, 0.158f),
                Materiales = new[] { (0.50f, 2), (0.70f, 3), (0.40f, 0), (0.14f, 2), (0.04f, 3), (0.58f, 1) },
            },
        };

        static readonly string[] SufijosMaterial = { "Prenda", "Secundaria", "Cuerpo", "Oscuro", "Tinta", "Objeto" };

        public static string RutaPrefab(RolPersonaje rol) => Carpeta + DatosRolPersonaje.NombreArchivo(rol) + ".prefab";

        [MenuItem("Port-Semblant/Reconstruir personajes y elenco")]
        public static void Ejecutar()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            AssetDatabase.Refresh();

            var prefabs = new Dictionary<RolPersonaje, GameObject>();
            foreach (DefinicionPersonaje def in Elenco)
                prefabs[def.Rol] = ConstruirPrefab(def);

            // Usa el prefab existente de la figura sin regenerarlo si ya está en el proyecto.
            GameObject prefabFigura = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirFigura.RutaPrefab)
                ?? ConstruirFigura.Ejecutar();
            ConstruirEscenaElenco(prefabs, prefabFigura);

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Personajes, prefabs y escena Elenco reconstruidos.");
        }

        /// <summary>
        /// Reconstruye los 51 prefabs y materiales de los cinco mundos (Mercado y Mundos 2 a 5)
        /// sin tocar Figura ni escenas.
        /// </summary>
        [MenuItem("Port-Semblant/Reconstruir personajes de los cinco mundos")]
        public static void ReconstruirTodosLosMundos()
        {
            Directory.CreateDirectory(CarpetaMateriales);
            AssetDatabase.Refresh();

            foreach (DefinicionPersonaje def in Elenco)
                ConstruirPrefab(def);

            ConstruirPersonajesMundo2.Ejecutar();
            ConstruirPersonajesMundo3.Ejecutar();
            ConstruirPersonajesMundo4.Ejecutar();
            ConstruirPersonajesMundo5.Ejecutar();

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Los 51 prefabs de personajes de Mercado y Mundos 2 a 5 están reconstruidos.");
        }

        /// <summary>
        /// Reconstruye los 51 prefabs de los cinco mundos y captura todo el «después» en una sola
        /// ejecución de Unity (ahorra turnos compartidos en el Mac).
        /// </summary>
        public static void ReconstruirYCapturarDespues()
        {
            ReconstruirTodosLosMundos();
            CapturarEncargo90Fase("despues");
        }

        /// <summary>
        /// Captura el conjunto reproducible (antes o después según PS_FASE):
        /// filas completas de los 51 personajes en grisalla y color, giros de frente/perfil/espaldas
        /// y primer plano de manos/pies, secuencias de movimiento y contacto en CestaRemendada.
        /// </summary>
        public static void CapturarEncargo90()
        {
            string fase = Environment.GetEnvironmentVariable("PS_FASE");
            if (string.IsNullOrWhiteSpace(fase)) fase = "antes";
            CapturarEncargo90Fase(fase);
        }

        static void CapturarEncargo90Fase(string fase)
        {
            string dir = Path.Combine("Capturas", "encargo90-personas", fase);
            string dirMov = Path.Combine(dir, "movimiento");
            Directory.CreateDirectory(dir);
            Directory.CreateDirectory(dirMov);

            // 1. Filas completas de los cinco mundos (grisalla y color con técnica y paleta reales).
            CapturarFilaMundo(dir, "01_mercado", 1, false,
                Elenco.Select(d => RutaPrefab(d.Rol)).ToArray(), 1920, 900, 2.15f, null);

            var rM2 = ((RolMundo2[])Enum.GetValues(typeof(RolMundo2)))
                .Select(ConstruirPersonajesMundo2.RutaPrefab).ToArray();
            CapturarFilaMundo(dir, "02_mundo2", 2, false, rM2, 2200, 900, 1.95f, null);

            var rM3 = ((RolMundo3[])Enum.GetValues(typeof(RolMundo3)))
                .Select(ConstruirPersonajesMundo3.RutaPrefab).ToArray();
            CapturarFilaMundo(dir, "03_mundo3", 3, false, rM3, 2200, 900, 1.95f, null);

            var todosM4 = ((RolMundo4[])Enum.GetValues(typeof(RolMundo4)))
                .Select(ConstruirPersonajesMundo4.RutaPrefab).ToArray();
            CapturarFilaMundo(dir, "04a_mundo4_a", 4, false, todosM4.Take(9).ToArray(), 2200, 900, 1.95f, null);
            CapturarFilaMundo(dir, "04b_mundo4_b", 4, true, todosM4.Skip(9).ToArray(), 2200, 900, 1.95f, null);

            var rolesM5 = (RolMundo5[])Enum.GetValues(typeof(RolMundo5));
            var rM5 = rolesM5.Select(ConstruirPersonajesMundo5.RutaPrefab).ToArray();
            var mascarasM5 = new Dictionary<int, int>();
            int idxMasc = 0;
            for (int i = 0; i < rolesM5.Length; i++)
            {
                if (DatosRolMundo5.LlevaMascaraDeCarnaval(rolesM5[i]))
                    mascarasM5[i] = (idxMasc++) % ConstruirMascaras.Cantidad;
            }
            CapturarFilaMundo(dir, "05_mundo5", 5, true, rM5, 2200, 900, 1.90f, mascarasM5);

            // 2. Vistas de detalle: frente 3/4, perfil, espaldas y primer plano de manos/pies.
            CapturarDetallePareja(dir, "06_detalle_mercado", 1, false,
                RutaPrefab(RolPersonaje.SecaPescado), -1,
                RutaPrefab(RolPersonaje.FriePescado), -1);
            CapturarDetallePareja(dir, "06b_detalle_mercado_2", 1, true,
                RutaPrefab(RolPersonaje.TraeVivo), -1,
                RutaPrefab(RolPersonaje.TranseunteParaguas), -1);
            CapturarDetallePareja(dir, "07_detalle_mundo2_y_3", 2, false,
                ConstruirPersonajesMundo2.RutaPrefab(RolMundo2.QuienCarga), -1,
                ConstruirPersonajesMundo3.RutaPrefab(RolMundo3.LaVendedora), -1);
            CapturarDetallePareja(dir, "08_detalle_mundo4_y_5", 5, true,
                ConstruirPersonajesMundo4.RutaPrefab(RolMundo4.QuienCuidaBiblioteca), -1,
                ConstruirPersonajesMundo5.RutaPrefab(RolMundo5.ComparsaImprovisa), 2);

            // 3. Secuencias de movimiento (despertar de pose cooptada a gesto propio) para tiras y vídeo corto.
            CapturarSecuenciaMovimiento(dir, dirMov, "mercado", 1, false, new[]
            {
                (RutaPrefab(RolPersonaje.SecaPescado), -1),
                (RutaPrefab(RolPersonaje.FriePescado), -1),
                (RutaPrefab(RolPersonaje.TraeVivo), -1),
                (RutaPrefab(RolPersonaje.TranseunteParaguas), -1),
            });
            CapturarSecuenciaMovimiento(dir, dirMov, "mundos2a5", 4, false, new[]
            {
                (ConstruirPersonajesMundo2.RutaPrefab(RolMundo2.QuienCarga), -1),
                (ConstruirPersonajesMundo3.RutaPrefab(RolMundo3.LaVendedora), -1),
                (ConstruirPersonajesMundo4.RutaPrefab(RolMundo4.QuienCantaPlaza), -1),
                (ConstruirPersonajesMundo5.RutaPrefab(RolMundo5.FiestaCalle), 0),
            });

            // 4. Contacto pulgar-nudo de CestaRemendada en los cinco mundos (sin guardar la escena).
            CapturarCestaEncargo90(dir);

            // 5. Lámina clásica de Elenco.unity en la misma carpeta de fase.
            CapturarPersonajes.Lamina();
            if (File.Exists("Capturas/personajes-lamina.png"))
                File.Copy("Capturas/personajes-lamina.png", Path.Combine(dir, "12_elenco_lamina.png"), true);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Debug.Log("[Port-Semblant] Capturas Encargo 90 guardadas en " + dir);
        }

        static (Camera cam, ZonaDeColor zona) PrepararEstudioCaptura(int ordenMundo, bool usarPaletaB)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sol = new GameObject("Luz estudio").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.55f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(24f, 36f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.74f, 0.74f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 360f;
            RenderSettings.reflectionIntensity = 0f;
            Material cielo = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Cielo.mat");
            if (cielo) RenderSettings.skybox = cielo;

            string rutaEstilo = ordenMundo == 5
                ? "Assets/PortSemblant/Settings/Grisalla_Empaste.asset"
                : "Assets/PortSemblant/Settings/Grisalla_Aguada.asset";
            var estilo = AssetDatabase.LoadAssetAtPath<EstiloGrisalla>(rutaEstilo);
            if (estilo) estilo.Aplicar();

            Material papel = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_1_Papel.mat");
            Material claro = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_2_Claro.mat");

            GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            suelo.name = "Suelo";
            suelo.transform.position = new Vector3(0f, -0.5f, 0f);
            suelo.transform.localScale = new Vector3(56f, 1f, 32f);
            if (papel) suelo.GetComponent<Renderer>().sharedMaterial = papel;

            GameObject muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
            muro.name = "Fondo";
            muro.transform.position = new Vector3(0f, 4.0f, 4.8f);
            muro.transform.localScale = new Vector3(48f, 9f, 0.4f);
            if (claro) muro.GetComponent<Renderer>().sharedMaterial = claro;

            PaletasDeRegreso.DefinicionMundoClave def = PaletasDeRegreso.ObtenerDefinicion(ordenMundo);
            Color[] paleta = usarPaletaB ? def.PaletaUsoB : def.PaletaUsoA;
            var zGo = new GameObject("Zona Estudio");
            zGo.transform.position = new Vector3(0f, 1.2f, 0f);
            var zona = zGo.AddComponent<ZonaDeColor>();
            zona.Preparar(null, Array.Empty<Renderer>(), paleta, 24f, def.Tecnica);
            zona.Retirar();

            var camGo = new GameObject("Cámara") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 28f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 180f;
            cam.clearFlags = CameraClearFlags.Skybox;
            return (cam, zona);
        }

        static GameObject InstanciarEnEstudio(string rutaPrefab, Vector3 pos, float rotY, int indiceMascara)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab) throw new InvalidOperationException("Falta prefab para captura: " + rutaPrefab);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, rotY, 0f));
            if (indiceMascara >= 0)
            {
                Transform apoyo = BuscarHijo(go.transform, "ApoyoMascara");
                if (apoyo)
                {
                    GameObject masc = ConstruirMascaras.Poner(apoyo, indiceMascara);
                    if (masc) masc.transform.localScale = Vector3.one * 1.15f;
                }
            }
            return go;
        }

        static void PosarHabitante(GameObject go, bool propio, bool inmediato, float avanzarDt)
        {
            if (go.GetComponent<ComportamientoPersonaje>() is ComportamientoPersonaje c1 && c1)
            {
                c1.FijarObjetivoMirada(null);
                c1.ForzarEstado(propio, inmediato);
                if (avanzarDt > 0f) c1.Avanzar(avanzarDt);
            }
            else if (go.GetComponent<ComportamientoMundo2>() is ComportamientoMundo2 c2 && c2)
            {
                c2.FijarObjetivoMirada(null);
                c2.ForzarEstado(propio, inmediato);
                if (avanzarDt > 0f) c2.Avanzar(avanzarDt);
            }
            else if (go.GetComponent<ComportamientoMundo3>() is ComportamientoMundo3 c3 && c3)
            {
                c3.FijarObjetivoMirada(null);
                c3.ForzarEstado(propio, inmediato);
                if (avanzarDt > 0f) c3.Avanzar(avanzarDt);
            }
            else if (go.GetComponent<ComportamientoMundo4>() is ComportamientoMundo4 c4 && c4)
            {
                c4.FijarObjetivoMirada(null);
                c4.ForzarEstado(propio, inmediato);
                if (avanzarDt > 0f) c4.Avanzar(avanzarDt);
            }
            else if (go.GetComponent<ComportamientoMundo5>() is ComportamientoMundo5 c5 && c5)
            {
                c5.FijarObjetivoMirada(null);
                c5.ForzarEstado(propio, inmediato);
                if (avanzarDt > 0f) c5.Avanzar(avanzarDt);
            }
        }

        static void CapturarFilaMundo(
            string dir, string prefijo, int ordenMundo, bool usarPaletaB,
            string[] rutasPrefab, int ancho, int alto, float paso, Dictionary<int, int> mascaras)
        {
            var (cam, zona) = PrepararEstudioCaptura(ordenMundo, usarPaletaB);
            int n = rutasPrefab.Length;
            float x0 = -0.5f * (n - 1) * paso;
            for (int i = 0; i < n; i++)
            {
                int idxMasc = mascaras != null && mascaras.TryGetValue(i, out int m) ? m : -1;
                GameObject go = InstanciarEnEstudio(rutasPrefab[i], new Vector3(x0 + i * paso, 0f, 0f), 164f, idxMasc);
                PosarHabitante(go, true, true, 1.35f);
            }

            float semiancho = 0.5f * (n - 1) * paso + 1.85f;
            float aspecto = (float)ancho / alto;
            float tanH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * aspecto;
            float dist = Mathf.Max(7.4f, semiancho / Mathf.Max(tanH, 0.1f) + 1.0f);
            cam.transform.position = new Vector3(0f, 1.24f, -dist);
            cam.transform.LookAt(new Vector3(0f, 0.96f, 0f));

            // Calentamiento de URP y PasadaDeTinta.
            cam.Render();

            zona.Retirar();
            Shader.SetGlobalFloat("_PSZonas", 0f);
            Texture2D tGris = TomarCapturaEstudio(cam, ancho, alto);
            File.WriteAllBytes(Path.Combine(dir, prefijo + "_grisalla.png"), tGris.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tGris);

            zona.Fijar(zona.Total);
            Texture2D tColor = TomarCapturaEstudio(cam, ancho, alto);
            File.WriteAllBytes(Path.Combine(dir, prefijo + "_color.png"), tColor.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tColor);
            zona.Retirar();
        }

        static void CapturarDetallePareja(
            string dir, string nombreBase, int ordenMundo, bool usarPaletaB,
            string rutaA, int mascA, string rutaB, int mascB)
        {
            var (cam, zona) = PrepararEstudioCaptura(ordenMundo, usarPaletaB);
            cam.fieldOfView = 26f;

            var rutas = new[] { (rutaA, mascA), (rutaB, mascB) };
            var panelesColor = new Texture2D[8];
            var panelesGris = new Texture2D[8];
            float[] giros = { 162f, 92f, 0f, 162f };

            for (int r = 0; r < 2; r++)
            {
                GameObject go = InstanciarEnEstudio(rutas[r].Item1, Vector3.zero, 162f, rutas[r].Item2);
                PosarHabitante(go, true, true, 1.4f);
                if (r == 0) cam.Render();

                for (int c = 0; c < 4; c++)
                {
                    go.transform.rotation = Quaternion.Euler(0f, giros[c], 0f);
                    if (c < 3)
                    {
                        // Cuerpo entero desde pies en y=0 hasta coronilla.
                        cam.transform.position = new Vector3(0f, 1.08f, -5.05f);
                        cam.transform.LookAt(new Vector3(0f, 0.96f, 0f));
                    }
                    else
                    {
                        // Primer plano de torso, cuello, hombros, manos y rostro/máscara.
                        cam.transform.position = new Vector3(0.28f, 1.32f, -2.55f);
                        cam.transform.LookAt(new Vector3(0f, 1.24f, 0f));
                    }

                    int idx = r * 4 + c;
                    zona.Retirar();
                    Shader.SetGlobalFloat("_PSZonas", 0f);
                    panelesGris[idx] = TomarCapturaEstudio(cam, 600, 720);

                    zona.Fijar(zona.Total);
                    panelesColor[idx] = TomarCapturaEstudio(cam, 600, 720);
                }

                UnityEngine.Object.DestroyImmediate(go);
            }

            zona.Retirar();
            GuardarCuadriculaEstudio(Path.Combine(dir, nombreBase + "_color.png"), panelesColor, 4, 2);
            GuardarCuadriculaEstudio(Path.Combine(dir, nombreBase + "_grisalla.png"), panelesGris, 4, 2);
            foreach (Texture2D t in panelesColor) UnityEngine.Object.DestroyImmediate(t);
            foreach (Texture2D t in panelesGris) UnityEngine.Object.DestroyImmediate(t);
        }

        static void CapturarSecuenciaMovimiento(
            string dir, string dirMov, string etiqueta, int ordenMundo, bool usarPaletaB,
            (string ruta, int masc)[] sujetos)
        {
            var (cam, zona) = PrepararEstudioCaptura(ordenMundo, usarPaletaB);
            cam.fieldOfView = 28f;

            var insts = new GameObject[sujetos.Length];
            const float paso = 2.05f;
            float x0 = -0.5f * (sujetos.Length - 1) * paso;
            for (int i = 0; i < sujetos.Length; i++)
            {
                insts[i] = InstanciarEnEstudio(sujetos[i].ruta, new Vector3(x0 + i * paso, 0f, 0f), 164f, sujetos[i].masc);
                PosarHabitante(insts[i], false, true, 0f);
            }

            cam.transform.position = new Vector3(0f, 1.20f, -8.6f);
            cam.transform.LookAt(new Vector3(0f, 0.98f, 0f));
            cam.Render();
            zona.Fijar(zona.Total);

            int[] claves = { 0, 5, 10, 15, 22, 29 };
            var tira = new List<Texture2D>(claves.Length);

            const int totalCuadros = 30;
            for (int f = 0; f < totalCuadros; f++)
            {
                if (f == 3)
                {
                    // Comienza el despertar desde las manos hacia el cuerpo entero.
                    foreach (GameObject go in insts)
                        PosarHabitante(go, true, false, 0f);
                }
                foreach (GameObject go in insts)
                    AvanzarHabitante(go, 0.14f);

                Texture2D cuadro = TomarCapturaEstudio(cam, 1280, 720);
                File.WriteAllBytes(Path.Combine(dirMov, $"{etiqueta}_{f:0000}.png"), cuadro.EncodeToPNG());
                if (Array.IndexOf(claves, f) >= 0)
                    tira.Add(cuadro);
                else
                    UnityEngine.Object.DestroyImmediate(cuadro);
            }

            GuardarCuadriculaEstudio(Path.Combine(dir, $"09_tira_movimiento_{etiqueta}.png"), tira.ToArray(), 3, 2);
            foreach (Texture2D t in tira) UnityEngine.Object.DestroyImmediate(t);
            zona.Retirar();
        }

        static void AvanzarHabitante(GameObject go, float dt)
        {
            if (go.GetComponent<ComportamientoPersonaje>() is ComportamientoPersonaje c1 && c1) c1.Avanzar(dt);
            else if (go.GetComponent<ComportamientoMundo2>() is ComportamientoMundo2 c2 && c2) c2.Avanzar(dt);
            else if (go.GetComponent<ComportamientoMundo3>() is ComportamientoMundo3 c3 && c3) c3.Avanzar(dt);
            else if (go.GetComponent<ComportamientoMundo4>() is ComportamientoMundo4 c4 && c4) c4.Avanzar(dt);
            else if (go.GetComponent<ComportamientoMundo5>() is ComportamientoMundo5 c5 && c5) c5.Avanzar(dt);
        }

        static void CapturarCestaEncargo90(string dir)
        {
            EditorSceneManager.OpenScene(ConstruirCestaRemendada.RutaEscena, OpenSceneMode.Single);
            var estilo = AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Aguada.asset");
            if (estilo) estilo.Aplicar();

            Camera cam = Camera.main;
            if (!cam) return;
            cam.fieldOfView = 26f;

            GestoDelNudo[] gestos = UnityEngine.Object.FindObjectsByType<GestoDelNudo>(FindObjectsSortMode.None)
                .OrderBy(g => g.RaizEsqueleto.position.x)
                .ToArray();
            ZonaDeColor zona = UnityEngine.Object.FindAnyObjectByType<ZonaDeColor>();
            if (zona) zona.Fijar(zona.Total);

            foreach (GestoDelNudo g in gestos)
            {
                PosarHabitante(g.RaizEsqueleto.gameObject, true, true, 1.2f);
                g.FijarInstanteParaCaptura(1.62f, mantenerFijo: true, tirones: 2, lado: -1);
            }

            cam.Render();
            var paneles = new List<Texture2D>(6);

            // Panel 0: plano general de los cinco mundos sosteniendo la cesta.
            cam.transform.position = new Vector3(0f, 1.25f, -15.2f);
            cam.transform.LookAt(new Vector3(0f, 0.92f, 0f));
            paneles.Add(TomarCapturaEstudio(cam, 640, 480));

            // Paneles 1 a 5: primer plano del pulgar en el nudo para cada uno de los cinco mundos.
            for (int i = 0; i < gestos.Length && i < 5; i++)
            {
                Vector3 nudo = gestos[i].Cesta.PuntoNudoMundo;
                cam.transform.position = nudo + new Vector3(-0.36f, 0.14f, -1.05f);
                cam.transform.LookAt(nudo + new Vector3(0.02f, -0.02f, 0f));
                paneles.Add(TomarCapturaEstudio(cam, 640, 480));
            }

            GuardarCuadriculaEstudio(Path.Combine(dir, "11_cesta_contacto_manos.png"), paneles.ToArray(), 3, 2);
            foreach (Texture2D t in paneles) UnityEngine.Object.DestroyImmediate(t);
            if (zona) zona.Retirar();
        }

        static Texture2D TomarCapturaEstudio(Camera cam, int ancho, int alto)
        {
            foreach (var smr in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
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
            UnityEngine.Object.DestroyImmediate(rt);
            return tex;
        }

        static void GuardarCuadriculaEstudio(string ruta, Texture2D[] paneles, int cols, int filas)
        {
            if (paneles == null || paneles.Length == 0) return;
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
            UnityEngine.Object.DestroyImmediate(lienzo);
        }

        /// <summary>
        /// Sustituye a la gente provisional sobre las escenas abiertas sin guardar ninguna escena.
        /// </summary>
        [MenuItem("Port-Semblant/Montar personajes en escenas abiertas")]
        public static List<ComportamientoPersonaje> MontarPersonajes()
        {
            MontadorDePersonajes.Catalogo cat = CargarCatalogo();
            return MontadorDePersonajes.MontarEnEscenasAbiertas(cat, (prefab, escena) =>
            {
                if (Application.isPlaying)
                {
                    GameObject go = UnityEngine.Object.Instantiate(prefab);
                    if (escena.IsValid()) SceneManager.MoveGameObjectToScene(go, escena);
                    return go;
                }
                return (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
            });
        }

        public static MontadorDePersonajes.Catalogo CargarCatalogo() => new()
        {
            SecaPescado = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.SecaPescado)),
            TraeVivo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.TraeVivo)),
            FriePescado = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.FriePescado)),
            VendeHielo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.VendeHielo)),
            TranseunteParaguas = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.TranseunteParaguas)),
            TranseunteMochila = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab(RolPersonaje.TranseunteMochila)),
        };

        static GameObject ConstruirPrefab(DefinicionPersonaje def)
        {
            string rutaFbx = Carpeta + def.Nombre + ".fbx";
            var importador = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
            if (!importador)
                throw new InvalidOperationException("Falta el modelo FBX: " + rutaFbx);

            bool reimportar = false;
            if (!importador.isReadable) { importador.isReadable = true; reimportar = true; }
            if (importador.importAnimation) { importador.importAnimation = false; reimportar = true; }
            if (importador.animationType != ModelImporterAnimationType.Generic)
            {
                importador.animationType = ModelImporterAnimationType.Generic;
                reimportar = true;
            }
            // Conserva las seis sub-mallas de material exportadas por Blender para mapear _Valor y _Pigmento por parte.
            if (importador.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
            {
                importador.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                reimportar = true;
            }
            if (importador.importNormals != ModelImporterNormals.Import)
            {
                importador.importNormals = ModelImporterNormals.Import;
                reimportar = true;
            }
            if (importador.meshCompression != ModelImporterMeshCompression.Low)
            {
                importador.meshCompression = ModelImporterMeshCompression.Low;
                reimportar = true;
            }
            if (reimportar) importador.SaveAndReimport();

            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(rutaFbx);
            if (!modelo) throw new InvalidOperationException("No se pudo cargar el FBX: " + rutaFbx);

            var instancia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            PrefabUtility.UnpackPrefabInstance(instancia, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instancia.name = def.Nombre;

            // Quita cualquier Animator automático para que ComportamientoPersonaje mande sobre los huesos.
            foreach (Animator anim in instancia.GetComponentsInChildren<Animator>(true))
                UnityEngine.Object.DestroyImmediate(anim);

            Material[] mats = new Material[6];
            for (int i = 0; i < 6; i++)
                mats[i] = MaterialGrisalla($"{def.Nombre}_{SufijosMaterial[i]}", def.Materiales[i].valor, def.Materiales[i].pigmento);

            int triangulos = 0;
            int totalHuesos = 0;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            foreach (SkinnedMeshRenderer smr in instancia.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterials = MapearMateriales(smr.sharedMaterials, mats);
                smr.quality = SkinQuality.Bone4;
                smr.updateWhenOffscreen = false;
                smr.forceMatrixRecalculationPerRender = true;
                totalHuesos += smr.bones != null ? smr.bones.Length : 0;
                if (smr.sharedMesh)
                {
                    triangulos += smr.sharedMesh.triangles.Length / 3;
                    minY = Mathf.Min(minY, smr.bounds.min.y);
                    maxY = Mathf.Max(maxY, smr.bounds.max.y);
                }
            }
            foreach (MeshRenderer mr in instancia.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.sharedMaterials = MapearMateriales(mr.sharedMaterials, mats);
                var mf = mr.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh) triangulos += mf.sharedMesh.triangles.Length / 3;
            }

            if (totalHuesos < 19)
            {
                UnityEngine.Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} importó solo {totalHuesos} huesos (se esperaban >= 19).");
            }

            if (triangulos <= 0 || triangulos > LimiteTriangulos)
            {
                UnityEngine.Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} tiene {triangulos} triángulos (límite {LimiteTriangulos}).");
            }

            var comp = instancia.AddComponent<ComportamientoPersonaje>();
            comp.Configurar(def.Rol, def.Semilla);

            // Ancla vacía de máscara sobre la frente, hija del hueso Cabeza, mirando hacia +Z del personaje.
            Transform huesoCabeza = BuscarHijo(instancia.transform, "Cabeza");
            if (!huesoCabeza)
            {
                UnityEngine.Object.DestroyImmediate(instancia);
                throw new InvalidOperationException($"{def.Nombre} no tiene hueso Cabeza para ApoyoMascara.");
            }
            Transform apoyoMascara = huesoCabeza.Find("ApoyoMascara");
            if (!apoyoMascara)
            {
                apoyoMascara = new GameObject("ApoyoMascara").transform;
                apoyoMascara.SetParent(huesoCabeza, false);
                apoyoMascara.SetPositionAndRotation(def.PosicionMascara, instancia.transform.rotation);
            }

            string rutaOut = Carpeta + def.Nombre + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instancia, rutaOut);
            UnityEngine.Object.DestroyImmediate(instancia);
            Debug.Log($"[Port-Semblant] Prefab {rutaOut} listo ({triangulos} triángulos, {totalHuesos} huesos, y={minY:0.000}..{maxY:0.000}).");
            return prefab;
        }

        static Transform BuscarHijo(Transform raiz, string nombre)
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t;
            return null;
        }

        static Material[] MapearMateriales(Material[] originales, Material[] paleta)
        {
            if (originales == null || originales.Length == 0) return paleta;
            var salida = new Material[originales.Length];
            for (int i = 0; i < originales.Length; i++)
            {
                string n = originales[i] ? originales[i].name : "";
                if (n.Contains("PrendaPrincipal")) salida[i] = paleta[0];
                else if (n.Contains("PrendaSecundaria")) salida[i] = paleta[1];
                else if (n.Contains("Cuerpo")) salida[i] = paleta[2];
                else if (n.Contains("Oscuro")) salida[i] = paleta[3];
                else if (n.Contains("Tinta")) salida[i] = paleta[4];
                else if (n.Contains("Objeto")) salida[i] = paleta[5];
                else salida[i] = paleta[Mathf.Clamp(i, 0, paleta.Length - 1)];
            }
            return salida;
        }

        static Material MaterialGrisalla(string nombre, float valor, int pigmento)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader s = Shader.Find("PortSemblant/Grisalla");
            if (!s) throw new InvalidOperationException("Falta el shader PortSemblant/Grisalla");

            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = s;
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Pigmento", pigmento);
            // Alfa 0: nunca ignora la paleta de la zona (no hay color de piel).
            m.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", Vector4.zero);
            m.SetFloat("_SoloConColor", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Escena propia de taller (fuera de EditorBuildSettings) con los seis personajes y la figura,
        /// luz de amanecer, grisalla de aguada y dos zonas de color listas para revisar ambos estados.
        /// </summary>
        static void ConstruirEscenaElenco(Dictionary<RolPersonaje, GameObject> prefabs, GameObject prefabFigura)
        {
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sol = new GameObject("Luz del amanecer").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.5f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(20f, 38f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.74f, 0.74f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 360f;
            RenderSettings.reflectionIntensity = 0f;
            Material cielo = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Cielo.mat");
            if (cielo) RenderSettings.skybox = cielo;

            var estilo = new GameObject("Grisalla").AddComponent<Grisalla>();
            estilo.Variantes = new[]
            {
                AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Aguada.asset"),
                AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Empaste.asset"),
            };

            Material papel = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_1_Papel.mat");
            Material claro = AssetDatabase.LoadAssetAtPath<Material>("Assets/PortSemblant/Materiales/Gris_2_Claro.mat");

            GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            suelo.name = "Suelo del elenco";
            suelo.transform.position = new Vector3(0f, -0.5f, 0f);
            suelo.transform.localScale = new Vector3(40f, 1f, 30f);
            if (papel) suelo.GetComponent<Renderer>().sharedMaterial = papel;

            GameObject muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
            muro.name = "Fondo de papel";
            muro.transform.position = new Vector3(0f, 3.5f, 4.2f);
            muro.transform.localScale = new Vector3(28f, 8f, 0.4f);
            if (claro) muro.GetComponent<Renderer>().sharedMaterial = claro;

            // Los seis personajes en fila, con aire suficiente para que ningún utensilio cruce al vecino.
            Transform fila = new GameObject("Elenco").transform;
            float paso = 2.30f;
            float x0 = -paso * 3f;
            for (int i = 0; i < Elenco.Length; i++)
            {
                DefinicionPersonaje def = Elenco[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[def.Rol], escena);
                go.transform.SetParent(fila, false);
                go.transform.SetPositionAndRotation(new Vector3(x0 + i * paso, 0f, 0f), Quaternion.Euler(0f, 162f, 0f));
            }

            // La figura junto al elenco para comparar estatura, presencia y ligereza.
            if (prefabFigura)
            {
                var fig = (GameObject)PrefabUtility.InstantiatePrefab(prefabFigura, escena);
                fig.transform.SetParent(fila, false);
                fig.transform.SetPositionAndRotation(new Vector3(x0 + Elenco.Length * paso, 0f, 0f), Quaternion.Euler(0f, 166f, 0f));
                var mov = fig.GetComponent<MovimientoFigura>();
                if (mov) mov.enabled = false;
            }

            // Dos zonas de color (mismas paletas del puesto del mercado) para revisar la acuarela en Elenco.
            CrearZona("Zona · Paleta quien seca", new Vector3(-1f, 1.2f, 0f), 14f,
                new Color(0.87f, 0.25f, 0.17f), new Color(0.95f, 0.68f, 0.20f), new Color(0.05f, 0.50f, 0.54f), new Color(0.90f, 0.72f, 0.50f));
            CrearZona("Zona · Paleta quien pesca", new Vector3(1f, 1.2f, 0f), 14f,
                new Color(0.12f, 0.31f, 0.70f), new Color(0.20f, 0.62f, 0.52f), new Color(0.94f, 0.50f, 0.14f), new Color(0.50f, 0.68f, 0.80f));

            var camGo = new GameObject("Cámara") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 32f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 1.55f, -12.6f);
            camGo.transform.LookAt(new Vector3(0f, 1.05f, 0f));

            if (!EditorSceneManager.SaveScene(escena, RutaElenco))
                throw new IOException("No se pudo guardar " + RutaElenco);
        }

        static ZonaDeColor CrearZona(string nombre, Vector3 pos, float alcance, params Color[] paleta)
        {
            var go = new GameObject(nombre);
            go.transform.position = pos;
            var z = go.AddComponent<ZonaDeColor>();
            z.Preparar(null, Array.Empty<Renderer>(), paleta, alcance);
            return z;
        }
    }
}
