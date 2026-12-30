using System;
using System.IO;
using System.Linq;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Capturas reproducibles de antes y después para el punto 3 (personas):
    /// primeros planos de rostro, cuello y cabello, cuerpo entero en estudio y vistas en escena
    /// a distancia de juego en Mercado y Ciudad Alta (sin guardar ninguna escena).
    /// </summary>
    public static class CapturarPersonas86
    {
        public static void Ejecutar()
        {
            string fase = Environment.GetEnvironmentVariable("PS_FASE");
            if (string.IsNullOrWhiteSpace(fase)) fase = "antes";
            CapturarFase(fase);
        }

        public static void ReconstruirYCapturarDespues()
        {
            ConstruirPersonajes.ReconstruirTodosLosMundos();
            CapturarFase("despues");
        }

        static void CapturarFase(string fase)
        {
            string dir = Path.Combine("Capturas", "encargo-86-personas", fase);
            Directory.CreateDirectory(dir);

            string rutaSeca = ConstruirPersonajes.RutaPrefab(RolPersonaje.SecaPescado);
            string rutaBib = ConstruirPersonajesMundo4.RutaPrefab(RolMundo4.QuienCuidaBiblioteca);
            string rutaLector = ConstruirPersonajesMundo4.RutaPrefab(RolMundo4.AmbienteLectorBib);

            // 1. QuienSeca: primeros planos en reposo (frente, 3/4 izq, 3/4 der, perfil) y en gesto propio.
            CapturarQuienSecaCerca(dir, rutaSeca);

            // 2. Gente de la biblioteca (QuienCuidaBiblioteca y AmbienteLectorBib): frente, 3/4 y perfil.
            CapturarBibliotecaCerca(dir, rutaBib, rutaLector);

            // 3. Muestra de 8 personajes afectados (cuellos largos, cabello ladeado y los 4 estilos de rostro).
            CapturarMuestraCerca(dir, "03_muestra_cerca", new (string ruta, int mundo, bool palB, float dist)[]
            {
                (ConstruirPersonajesMundo4.RutaPrefab(RolMundo4.AmbienteMandaB), 4, true, 1.24f),
                (ConstruirPersonajesMundo5.RutaPrefab(RolMundo5.FiestaCalle), 5, true, 1.24f),
                (ConstruirPersonajesMundo3.RutaPrefab(RolMundo3.TallerTelon), 3, false, 1.24f),
                (ConstruirPersonajesMundo2.RutaPrefab(RolMundo2.HabitanteInventario), 2, false, 1.12f),
                (ConstruirPersonajesMundo3.RutaPrefab(RolMundo3.QuienFotografia), 3, false, 1.14f),
                (ConstruirPersonajes.RutaPrefab(RolPersonaje.FriePescado), 1, false, 1.16f),
                (ConstruirPersonajesMundo2.RutaPrefab(RolMundo2.QuienCarga), 2, false, 1.26f),
                (ConstruirPersonajesMundo4.RutaPrefab(RolMundo4.RespaldoPortSemblant), 4, false, 1.18f),
            });

            // 3b. Los 6 personajes completos del Mercado en primer plano de rostro y cuello.
            CapturarMuestraCerca(dir, "03b_mercado_todos_cerca", new (string ruta, int mundo, bool palB, float dist)[]
            {
                (ConstruirPersonajes.RutaPrefab(RolPersonaje.SecaPescado), 1, false, 1.20f),
                (ConstruirPersonajes.RutaPrefab(RolPersonaje.TraeVivo), 1, true, 1.10f),
                (ConstruirPersonajes.RutaPrefab(RolPersonaje.FriePescado), 1, false, 1.16f),
                (ConstruirPersonajes.RutaPrefab(RolPersonaje.VendeHielo), 1, false, 1.18f),
                (ConstruirPersonajes.RutaPrefab(RolPersonaje.TranseunteParaguas), 1, true, 1.16f),
                (ConstruirPersonajes.RutaPrefab(RolPersonaje.TranseunteMochila), 1, false, 1.06f),
            }, cols: 3, filas: 2);

            // 4. Fila de cuerpo entero a distancia de estudio (proporciones generales y alturas).
            CapturarFilaCuerpoEntero(dir, new[]
            {
                rutaSeca,
                rutaBib,
                rutaLector,
                ConstruirPersonajesMundo4.RutaPrefab(RolMundo4.AmbienteMandaB),
                ConstruirPersonajesMundo3.RutaPrefab(RolMundo3.TallerTelon),
                ConstruirPersonajesMundo2.RutaPrefab(RolMundo2.HabitanteInventario),
                ConstruirPersonajesMundo3.RutaPrefab(RolMundo3.QuienFotografia),
                ConstruirPersonajesMundo4.RutaPrefab(RolMundo4.RespaldoPortSemblant),
            });

            // 5 y 6. En escena Mercado: quien-seca (distancia de juego y plano medio) y charla.firma (biblioteca en recoveco).
            CapturarEnEscenaMercado(dir);

            // 7. En escena Ciudad Alta (Mundo 4): Biblioteca de Hierro (QuienCuidaBiblioteca, RespaldoPortSemblant y AmbienteLectorBib).
            CapturarEnEscenaMundo4(dir);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Debug.Log("[Port-Semblant] Capturas Encargo 86 (personas) guardadas en " + dir);
        }

        static void CapturarQuienSecaCerca(string dir, string rutaSeca)
        {
            var (cam, zona) = PrepararEstudio(1, false);
            cam.fieldOfView = 26f;

            // En postura erguida de reposo: cámara anclada a Pecho para comparar altura de cuello antes vs después.
            GameObject go = Instanciar(rutaSeca, Vector3.zero, 180f);
            float yPecho = AlturaHueso(go.transform, "Pecho", 1.36f);
            float yCabeza = AlturaHueso(go.transform, "Cabeza", 1.80f);
            float yCentroHombroCab = yPecho + 0.40f;
            float yCara = yCabeza + 0.06f;
            cam.Render();

            var vistas = new (float yaw, float dist, float yLook, float yCam)[]
            {
                (180f, 1.24f, yCentroHombroCab, yCentroHombroCab + 0.03f),
                (158f, 0.80f, yCara, yCara + 0.02f),
                (202f, 0.80f, yCara, yCara + 0.02f),
                (94f,  1.24f, yCentroHombroCab, yCentroHombroCab + 0.03f),
            };

            var col = new Texture2D[4];
            var gris = new Texture2D[4];
            for (int i = 0; i < vistas.Length; i++)
            {
                go.transform.rotation = Quaternion.Euler(0f, vistas[i].yaw, 0f);
                cam.transform.position = new Vector3(0f, vistas[i].yCam, -vistas[i].dist);
                cam.transform.LookAt(new Vector3(0f, vistas[i].yLook, 0f));

                zona.Retirar();
                Shader.SetGlobalFloat("_PSZonas", 0f);
                gris[i] = Tomar(cam, 720, 720);

                zona.Fijar(zona.Total);
                col[i] = Tomar(cam, 720, 720);
            }

            zona.Retirar();
            GuardarCuadricula(Path.Combine(dir, "01_quien_seca_cerca.png"), col, 2, 2);
            GuardarCuadricula(Path.Combine(dir, "01_quien_seca_cerca_grisalla.png"), gris, 2, 2);
            Liberar(col);
            Liberar(gris);

            // También captura posado en gesto propio enfocando directamente el hueso Cabeza real.
            go.transform.rotation = Quaternion.Euler(0f, 168f, 0f);
            PosarHabitante(go, true, true, 1.35f);
            Vector3 pCab = PosicionHueso(go.transform, "Cabeza", new Vector3(0f, 1.75f, 0f));
            Vector3 pPec = PosicionHueso(go.transform, "Pecho", new Vector3(0f, 1.36f, 0f));
            Vector3 focoMedio = Vector3.Lerp(pPec, pCab, 0.72f);

            var posados = new Texture2D[2];
            zona.Fijar(zona.Total);
            cam.transform.position = focoMedio + new Vector3(0.18f, 0.08f, -1.35f);
            cam.transform.LookAt(focoMedio);
            posados[0] = Tomar(cam, 720, 720);

            cam.transform.position = pCab + new Vector3(-0.12f, 0.06f, -0.82f);
            cam.transform.LookAt(pCab + Vector3.up * 0.04f);
            posados[1] = Tomar(cam, 720, 720);

            GuardarCuadricula(Path.Combine(dir, "01b_quien_seca_posado.png"), posados, 2, 1);
            Liberar(posados);
            zona.Retirar();
            Object.DestroyImmediate(go);
        }

        static void CapturarBibliotecaCerca(string dir, string rutaBib, string rutaLector)
        {
            var (cam, zona) = PrepararEstudio(4, false);
            cam.fieldOfView = 26f;

            var sujetos = new (string ruta, float offY, float dist)[]
            {
                (rutaBib, 0.42f, 1.34f),
                (rutaLector, 0.34f, 1.04f),
            };
            float[] yaws = { 180f, 158f, 96f };

            var col = new Texture2D[6];
            var gris = new Texture2D[6];

            for (int r = 0; r < sujetos.Length; r++)
            {
                GameObject go = Instanciar(sujetos[r].ruta, Vector3.zero, 180f);
                float yPecho = AlturaHueso(go.transform, "Pecho", 1.30f);
                float yLook = yPecho + sujetos[r].offY;
                if (r == 0) cam.Render();

                for (int c = 0; c < yaws.Length; c++)
                {
                    int idx = r * 3 + c;
                    go.transform.rotation = Quaternion.Euler(0f, yaws[c], 0f);
                    cam.transform.position = new Vector3(0f, yLook + 0.03f, -sujetos[r].dist);
                    cam.transform.LookAt(new Vector3(0f, yLook, 0f));

                    zona.Retirar();
                    Shader.SetGlobalFloat("_PSZonas", 0f);
                    gris[idx] = Tomar(cam, 640, 680);

                    zona.Fijar(zona.Total);
                    col[idx] = Tomar(cam, 640, 680);
                }

                Object.DestroyImmediate(go);
            }

            zona.Retirar();
            GuardarCuadricula(Path.Combine(dir, "02_biblioteca_cerca.png"), col, 3, 2);
            GuardarCuadricula(Path.Combine(dir, "02_biblioteca_cerca_grisalla.png"), gris, 3, 2);
            Liberar(col);
            Liberar(gris);
        }

        static void CapturarMuestraCerca(
            string dir, string nombreBase,
            (string ruta, int mundo, bool palB, float dist)[] lista,
            int cols = 4, int filas = 2)
        {
            var col = new Texture2D[lista.Length];
            var gris = new Texture2D[lista.Length];

            for (int i = 0; i < lista.Length; i++)
            {
                var item = lista[i];
                var (cam, zona) = PrepararEstudio(item.mundo, item.palB);
                cam.fieldOfView = 26f;

                GameObject go = Instanciar(item.ruta, Vector3.zero, 164f);
                float yPecho = AlturaHueso(go.transform, "Pecho", 1.25f);
                float yCabeza = AlturaHueso(go.transform, "Cabeza", yPecho + 0.32f);
                float yLook = Mathf.Lerp(yPecho, yCabeza, 0.78f) + 0.08f;

                cam.transform.position = new Vector3(0f, yLook + 0.03f, -item.dist);
                cam.transform.LookAt(new Vector3(0f, yLook, 0f));
                cam.Render();

                zona.Retirar();
                Shader.SetGlobalFloat("_PSZonas", 0f);
                gris[i] = Tomar(cam, 560, 640);

                zona.Fijar(zona.Total);
                col[i] = Tomar(cam, 560, 640);
                zona.Retirar();
            }

            GuardarCuadricula(Path.Combine(dir, nombreBase + ".png"), col, cols, filas);
            GuardarCuadricula(Path.Combine(dir, nombreBase + "_grisalla.png"), gris, cols, filas);
            Liberar(col);
            Liberar(gris);
        }

        static void CapturarFilaCuerpoEntero(string dir, string[] rutas)
        {
            var (cam, zona) = PrepararEstudio(4, false);
            cam.fieldOfView = 26f;
            float paso = 1.65f;
            float x0 = -0.5f * (rutas.Length - 1) * paso;
            for (int i = 0; i < rutas.Length; i++)
            {
                GameObject go = Instanciar(rutas[i], new Vector3(x0 + i * paso, 0f, 0f), 168f);
                PosarHabitante(go, true, true, 1.35f);
            }

            cam.transform.position = new Vector3(0f, 1.22f, -13.6f);
            cam.transform.LookAt(new Vector3(0f, 1.04f, 0f));
            cam.Render();

            zona.Retirar();
            Shader.SetGlobalFloat("_PSZonas", 0f);
            Texture2D tGris = Tomar(cam, 1920, 820);
            File.WriteAllBytes(Path.Combine(dir, "04_cuerpo_entero_estudio_grisalla.png"), tGris.EncodeToPNG());
            Object.DestroyImmediate(tGris);

            zona.Fijar(zona.Total);
            Texture2D tCol = Tomar(cam, 1920, 820);
            File.WriteAllBytes(Path.Combine(dir, "04_cuerpo_entero_estudio.png"), tCol.EncodeToPNG());
            Object.DestroyImmediate(tCol);
            zona.Retirar();
        }

        static void CapturarEnEscenaMercado(string dir)
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);

            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla) grisalla.Actual = 0;

            var mov = Object.FindAnyObjectByType<MovimientoFigura>();
            if (mov) mov.enabled = false;
            var camComp = Object.FindAnyObjectByType<CamaraCompuesta>();
            if (camComp) camComp.enabled = false;

            SignoEnEscena signoSeco = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None)
                .FirstOrDefault(s => s.Datos && s.Datos.idSigno == "seco");
            if (signoSeco)
            {
                ZonaDeColor z = signoSeco.AplicarRehecho("pescado-tendido", "quien-seca", "seco", null, inmediato: true);
                if (z) z.Fijar(z.Total);
            }

            HabitanteEnEscena habSeca = Object.FindObjectsByType<HabitanteEnEscena>(FindObjectsSortMode.None)
                .FirstOrDefault(h => h.IdPersona == "quien-seca");

            Camera cam = Camera.main;
            cam.fieldOfView = 36f;
            cam.Render();

            if (habSeca)
            {
                PosarHabitanteEnHijos(habSeca.gameObject, true, true, 0.35f);
                Vector3 pos = habSeca.transform.position;
                Vector3 pCab = PosicionHueso(habSeca.transform, "Cabeza", pos + Vector3.up * 1.75f);
                Vector3 fwd = habSeca.transform.forward;
                Vector3 right = habSeca.transform.right;

                // Distancia de juego (~4.5 m) desde el pasillo bajo el toldo mirando el puesto y a quien-seca.
                cam.transform.position = pos + fwd * 3.85f + right * 2.15f + Vector3.up * 1.48f;
                cam.transform.LookAt(pos + Vector3.up * 1.38f);
                GuardarPng(cam, Path.Combine(dir, "05_juego_mercado_quien_seca.png"), 1600, 900);

                // Plano cercano en escena (~1.5 m) desde el costado abierto del puesto hacia su rostro y cuello.
                cam.fieldOfView = 26f;
                cam.transform.position = pCab + fwd * 1.05f + right * 1.05f + Vector3.up * 0.04f;
                cam.transform.LookAt(pCab + Vector3.up * 0.00f);
                GuardarPng(cam, Path.Combine(dir, "05b_juego_mercado_quien_seca_cerca.png"), 1280, 900);
            }

            // Recoveco charla.firma: AmbienteLectorBib + QuienCuidaBiblioteca en Mercado.
            GameObject charlaFirma = GameObject.Find("Charla · charla.firma");
            if (charlaFirma)
            {
                foreach (ZonaDeColor z in charlaFirma.GetComponentsInChildren<ZonaDeColor>(true))
                    z.Fijar(z.Total);
                Transform figA = charlaFirma.transform.Find("FiguranteA_charla.firma");
                Transform figB = charlaFirma.transform.Find("FiguranteB_charla.firma");
                Vector3 centro = charlaFirma.transform.position;
                if (figA && figB) centro = (figA.position + figB.position) * 0.5f;

                cam.fieldOfView = 34f;
                cam.transform.position = centro + new Vector3(-0.35f, 1.80f, 3.65f);
                cam.transform.LookAt(centro + Vector3.up * 1.28f);
                GuardarPng(cam, Path.Combine(dir, "06_juego_mercado_charla_firma.png"), 1600, 900);
            }
        }

        static void CapturarEnEscenaMundo4(string dir)
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "CiudadAlta.unity", OpenSceneMode.Additive);

            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla) grisalla.Actual = 0;

            var mov = Object.FindAnyObjectByType<MovimientoFigura>();
            if (mov) mov.enabled = false;
            var camComp = Object.FindAnyObjectByType<CamaraCompuesta>();
            if (camComp) camComp.enabled = false;

            foreach (ZonaDeColor z in Object.FindObjectsByType<ZonaDeColor>(FindObjectsSortMode.None))
            {
                if (z.name.IndexOf("biblioteca", StringComparison.OrdinalIgnoreCase) >= 0)
                    z.Fijar(z.Total);
            }

            HabitanteEnEscena[] habs = Object.FindObjectsByType<HabitanteEnEscena>(FindObjectsSortMode.None);
            HabitanteEnEscena habBib = habs.FirstOrDefault(h => h.IdPersona == "quien-cuida-biblioteca");
            HabitanteEnEscena habLector = habs.FirstOrDefault(h => h.IdPersona == "ambiente-lector-bib");
            HabitanteEnEscena habRespPort = habs.FirstOrDefault(h => h.IdPersona == "respaldo-port-semblant");

            if (habBib) PosarHabitanteEnHijos(habBib.gameObject, true, true, 0.35f);
            if (habLector) PosarHabitanteEnHijos(habLector.gameObject, true, true, 0.35f);
            if (habRespPort) PosarHabitanteEnHijos(habRespPort.gameObject, true, true, 0.35f);

            Camera cam = Camera.main;
            cam.fieldOfView = 36f;
            cam.Render();

            if (habBib)
            {
                Vector3 pos = habBib.transform.position;
                Vector3 pCab = PosicionHueso(habBib.transform, "Cabeza", pos + Vector3.up * 1.75f);
                Vector3 fwd = habBib.transform.forward;
                Vector3 right = habBib.transform.right;

                // Distancia de juego en Plaza Alta junto a la Biblioteca de Hierro.
                cam.transform.position = pos + fwd * 4.4f - right * 1.4f + Vector3.up * 2.10f;
                cam.transform.LookAt(pos + Vector3.up * 1.30f);
                GuardarPng(cam, Path.Combine(dir, "07_juego_mundo4_biblioteca.png"), 1600, 900);

                // Plano cercano en escena de quien cuida la biblioteca.
                cam.fieldOfView = 26f;
                cam.transform.position = pCab + fwd * 1.55f - right * 0.42f + Vector3.up * 0.10f;
                cam.transform.LookAt(pCab + Vector3.up * 0.04f);
                GuardarPng(cam, Path.Combine(dir, "07b_juego_mundo4_biblioteca_cerca.png"), 1280, 900);
            }

            if (habLector)
            {
                Vector3 pos = habLector.transform.position;
                Vector3 fwd = habLector.transform.forward;
                Vector3 right = habLector.transform.right;

                cam.fieldOfView = 34f;
                cam.transform.position = pos + fwd * 3.8f + right * 1.2f + Vector3.up * 1.85f;
                cam.transform.LookAt(pos + Vector3.up * 1.18f);
                GuardarPng(cam, Path.Combine(dir, "07c_juego_mundo4_lector_bib.png"), 1600, 900);
            }
        }

        static float AlturaHueso(Transform raiz, string nombre, float porDefecto)
        {
            Transform t = BuscarHijo(raiz, nombre);
            return t ? t.position.y : porDefecto;
        }

        static Vector3 PosicionHueso(Transform raiz, string nombre, Vector3 porDefecto)
        {
            Transform t = BuscarHijo(raiz, nombre);
            return t ? t.position : porDefecto;
        }

        static Transform BuscarHijo(Transform raiz, string nombre)
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t;
            return null;
        }

        static (Camera cam, ZonaDeColor zona) PrepararEstudio(int ordenMundo, bool usarPaletaB)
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
            cam.fieldOfView = 26f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 180f;
            cam.clearFlags = CameraClearFlags.Skybox;
            return (cam, zona);
        }

        static GameObject Instanciar(string rutaPrefab, Vector3 pos, float rotY)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab) throw new InvalidOperationException("Falta prefab para captura: " + rutaPrefab);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, rotY, 0f));
            return go;
        }

        static void PosarHabitanteEnHijos(GameObject raiz, bool propio, bool inmediato, float avanzarDt)
        {
            PosarHabitante(raiz, propio, inmediato, avanzarDt);
            for (int i = 0; i < raiz.transform.childCount; i++)
                PosarHabitante(raiz.transform.GetChild(i).gameObject, propio, inmediato, avanzarDt);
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

        static void GuardarPng(Camera cam, string ruta, int ancho, int alto)
        {
            Texture2D tex = Tomar(cam, ancho, alto);
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static Texture2D Tomar(Camera cam, int ancho, int alto)
        {
            foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                smr.forceMatrixRecalculationPerRender = true;
                smr.updateWhenOffscreen = true;
            }
            var rt = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
            };
            tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            return tex;
        }

        static void GuardarCuadricula(string ruta, Texture2D[] paneles, int cols, int filas)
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
                    if (idx >= paneles.Length || !paneles[idx]) continue;
                    int px = c * (w + borde);
                    int py = (filas - 1 - f) * (h + borde);
                    lienzo.SetPixels(px, py, w, h, paneles[idx].GetPixels());
                }
            }
            lienzo.Apply();
            File.WriteAllBytes(ruta, lienzo.EncodeToPNG());
            Object.DestroyImmediate(lienzo);
        }

        static void Liberar(Texture2D[] arr)
        {
            if (arr == null) return;
            foreach (Texture2D t in arr)
                if (t) Object.DestroyImmediate(t);
        }
    }
}
