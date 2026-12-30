using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Mercado;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Capturas observables (antes y después):
    /// cuatro puestos en grisalla y color, versión 320 px en grises, lámina de control con rótulos tapados,
    /// reverso 360° de los tableros, hueco del río, línea de flotación de los barcos de la orilla este
    /// y medida de fotograma mediano en el Mercado.
    /// </summary>
    public static class CapturarMercado63
    {
        const string RaizCapturas = "Capturas/mercado-63";

        // Vistas desde la distancia real de quien camina por el pasillo frente a cada puesto, despejadas de columnas
        // y mostrando enteras la hilera de peces, los baldes+pez, la sartén+fuego+humo y los bloques+tenazas+vapor.
        static readonly (string id, string nombreObj, Vector3 posCam, Vector3 mira)[] VistasPuestos =
        {
            ("seco",  "Puesto: Seca el pescado",  new Vector3(-2.30f, 2.35f, 18.65f), new Vector3(-7.80f, 2.55f, 19.00f)),
            ("vivo",  "Puesto: Lo trae vivo",     new Vector3( 2.65f, 1.95f, 18.65f), new Vector3( 7.80f, 1.45f, 19.00f)),
            ("frito", "Puesto: Lo fríe",          new Vector3(-2.60f, 1.98f, 30.15f), new Vector3(-7.80f, 1.90f, 29.55f)),
            ("hielo", "Puesto: Solo vende hielo", new Vector3( 2.90f, 1.98f, 30.80f), new Vector3( 7.80f, 1.78f, 29.10f)),
        };

        public static void Antes()
        {
            EjecutarCaptura(Path.Combine(RaizCapturas, "antes"), incluirRevelado: false, medirRendimiento: false);
        }

        public static void Despues()
        {
            EjecutarCaptura(Path.Combine(RaizCapturas, "despues"), incluirRevelado: true, medirRendimiento: true);
        }

        public static void ReconstruirYCapturarDespues()
        {
            Mundos.ConstruirMundo1.ReconstruirSoloMercado();
            Despues();
        }

        public static void EjecutarCaptura(string carpeta, bool incluirRevelado, bool medirRendimiento)
        {
            AbrirEscenasMercado();
            Directory.CreateDirectory(carpeta);

            Camera cam = Camera.main;
            if (!cam) throw new InvalidOperationException("No hay Camera.main en Base.unity.");
            cam.fieldOfView = 46f;
            cam.aspect = 16f / 9f;

            // Aparta la figura fuera del encuadre de las vistas fijas de inspección.
            Transform figura = Object.FindAnyObjectByType<MovimientoFigura>()?.transform;
            if (figura) figura.position = new Vector3(0f, 0.05f, -35f);

            // Asegura grisalla base (aguada) sin zonas activas para las vistas de grisalla.
            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla) grisalla.Actual = 0;
            foreach (SignoEnEscena s in Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None))
                s.RetirarRehecho();

            // Descarte inicial para que URP actualice shaders y buffers globales.
            GrabarDescarte(cam);

            var celdasTapadasGris = new List<Texture2D>(4);
            var celdasTapadasColor = new List<Texture2D>(4);

            // 1. Los cuatro puestos en grisalla (1280x720, 320px gris y rótulo tapado).
            foreach (var (id, nombreObj, posCam, mira) in VistasPuestos)
            {
                cam.transform.SetPositionAndRotation(posCam, Quaternion.LookRotation(mira - posCam, Vector3.up));
                Texture2D img = Renderizar(cam, 1280, 720);
                GuardarPng(img, Path.Combine(carpeta, $"puesto_{id}_grisalla.png"));

                Texture2D img320Gris = ReducirYGrises(img, 320, 180, aGrises: true);
                GuardarPng(img320Gris, Path.Combine(carpeta, $"puesto_{id}_320_gris.png"));
                Object.DestroyImmediate(img320Gris);

                // Tapa el rótulo impreso proyectando los límites exactos del letrero en pantalla.
                GameObject puestoGo = GameObject.Find(nombreObj);
                Rect rectRotulo = CalcularRectRotuloEnPantalla(cam, puestoGo, 1280, 720);
                Texture2D tapada = ClonarYTapar(img, rectRotulo);
                Texture2D tapada320Color = ReducirYGrises(tapada, 320, 180, aGrises: false);
                Texture2D tapada320Gris = ReducirYGrises(tapada, 320, 180, aGrises: true);
                GuardarPng(tapada320Gris, Path.Combine(carpeta, $"puesto_{id}_sin_rotulo_320.png"));

                celdasTapadasColor.Add(tapada320Color);
                celdasTapadasGris.Add(tapada320Gris);

                Object.DestroyImmediate(tapada);
                Object.DestroyImmediate(img);

                // Vista cercana del reverso del tablero (desde detrás y a 3/4) con cámara libre.
                if (puestoGo)
                {
                    Transform p = puestoGo.transform;
                    Vector3 centroTablero = p.TransformPoint(new Vector3(0f, 2.55f, 1.75f));
                    Vector3 camDetras = p.TransformPoint(new Vector3(0.45f, 2.38f, -0.55f));
                    cam.transform.SetPositionAndRotation(camDetras, Quaternion.LookRotation(centroTablero - camDetras, Vector3.up));
                    Texture2D rev = Renderizar(cam, 1280, 720);
                    GuardarPng(rev, Path.Combine(carpeta, $"reverso_{id}.png"));
                    Object.DestroyImmediate(rev);

                    Vector3 camTresCuartos = p.TransformPoint(new Vector3(-2.45f, 2.52f, 0.35f));
                    cam.transform.SetPositionAndRotation(camTresCuartos, Quaternion.LookRotation(centroTablero - camTresCuartos, Vector3.up));
                    Texture2D rev34 = Renderizar(cam, 1280, 720);
                    GuardarPng(rev34, Path.Combine(carpeta, $"reverso_{id}_3cuartos.png"));
                    Object.DestroyImmediate(rev34);
                }
            }

            // Láminas de control 2x2 con CUATRO imágenes de 320 px CADA UNA (642 x 362 px), en grises y con rótulos tapados.
            GuardarLamina2x2(celdasTapadasGris, Path.Combine(carpeta, "lamina_control_cuatro_puestos_gris.png"), anchoCelda: 320, altoCelda: 180);
            GuardarLamina2x2(celdasTapadasGris, Path.Combine(carpeta, "lamina_control_320px_gris.png"), anchoCelda: 320, altoCelda: 180);
            GuardarLamina2x2(celdasTapadasColor, Path.Combine(carpeta, "lamina_control_cuatro_puestos_color.png"), anchoCelda: 320, altoCelda: 180);
            foreach (Texture2D t in celdasTapadasGris) Object.DestroyImmediate(t);
            foreach (Texture2D t in celdasTapadasColor) Object.DestroyImmediate(t);

            // 2. Vista general de la nave con los cuatro puestos (despejada del toldo_0).
            CapturarPunto(cam, new Vector3(0.4f, 2.5f, 16.2f), new Vector3(0f, 2.0f, 29.0f), Path.Combine(carpeta, "nave_cuatro_puestos.png"));

            // 3. Umbral de las cestas.
            CapturarPunto(cam, new Vector3(-2.3f, 2.0f, 2.8f), new Vector3(-6.2f, 1.15f, 5.2f), Path.Combine(carpeta, "umbral_cestas.png"));

            // 4. Hueco del río (x de 12,6 a 21, z de 43,52 a 45,30 junto al toldo a rayas).
            CapturarPunto(cam, new Vector3(9.6f, 1.95f, 44.35f), new Vector3(15.2f, 0.55f, 44.35f), Path.Combine(carpeta, "hueco_rio_frente.png"));
            CapturarPunto(cam, new Vector3(10.6f, 2.45f, 42.10f), new Vector3(13.2f, 0.50f, 44.55f), Path.Combine(carpeta, "hueco_rio_angulo.png"));

            // 5. Los dos barcos de la orilla este y su línea de flotación sobre Mar (y = -0,78).
            CapturarPunto(cam, new Vector3(19.4f, 2.35f, 26.5f), new Vector3(46.0f, -0.35f, 26.0f), Path.Combine(carpeta, "barcos_orilla_este_general.png"));
            CapturarPunto(cam, new Vector3(26.0f, 1.15f, 20.0f), new Vector3(44.0f, -0.55f, 20.0f), Path.Combine(carpeta, "barco_orilla_este_sur.png"));
            CapturarPunto(cam, new Vector3(36.0f, 1.15f, 38.0f), new Vector3(56.0f, -0.55f, 38.0f), Path.Combine(carpeta, "barco_orilla_este_norte.png"));

            // 6. Vistas con color y letrero manual revelado (solo en «después»).
            if (incluirRevelado)
            {
                CapturarReveladosYIdiomas(cam, carpeta);
            }

            // 7. Medida de fotograma mediano a 2560x1440 (igual que Medir.Fotogramas).
            if (medirRendimiento)
            {
                MedirMercado2560(cam, carpeta);
            }

            cam.ResetAspect();
            Debug.Log($"[CapturarMercado63] Capturas guardadas en {carpeta}.");
        }

        static void CapturarReveladosYIdiomas(Camera cam, string carpeta)
        {
            var signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
            var oficios = Object.FindObjectsByType<OficioDePuesto>(FindObjectsSortMode.None);

            // A. Revelado inmediato + zona de color seca en cada uno de los 4 puestos y umbral (en español).
            TextosDelJuego.IdiomaActual = IdiomaJuego.Espanol;
            foreach (var (id, nombreObj, posCam, mira) in VistasPuestos)
            {
                SignoEnEscena signo = signos.FirstOrDefault(s => s.Datos && s.Datos.idSigno == id);
                OficioDePuesto oficio = oficios.FirstOrDefault(o => o.IdSigno == id);
                if (!signo || !oficio) continue;

                string persona = signo.Datos.usos[0].idPersona;
                string paleta = signo.Datos.usos[0].idPaleta;
                string forma = signo.Datos.formas[0].id;
                signo.AplicarRehecho(forma, persona, paleta, null, inmediato: true);
                oficio.FijarRevelado(true, inmediato: true);

                // Vista frente completo con color y letrero manual.
                cam.transform.SetPositionAndRotation(posCam, Quaternion.LookRotation(mira - posCam, Vector3.up));
                Texture2D col = Renderizar(cam, 1280, 720);
                GuardarPng(col, Path.Combine(carpeta, $"puesto_{id}_color_revelado.png"));
                Texture2D col320 = ReducirYGrises(col, 320, 180, aGrises: false);
                GuardarPng(col320, Path.Combine(carpeta, $"puesto_{id}_color_320.png"));
                Object.DestroyImmediate(col320);
                Object.DestroyImmediate(col);

                // Primer plano del letrero revelado en español (y en los tres idiomas en frito).
                Transform p = signo.transform;
                Vector3 camCerca = p.TransformPoint(new Vector3(0.15f, 2.52f, 5.15f));
                Vector3 miraLet = p.TransformPoint(new Vector3(0f, 2.55f, 1.75f));
                CapturarConIdiomaEnEditor(cam, oficio.RaizReverso, "es", camCerca, miraLet, Path.Combine(carpeta, $"letrero_manual_{id}_es.png"));
                if (id == "frito")
                {
                    CapturarConIdiomaEnEditor(cam, oficio.RaizReverso, "en", camCerca, miraLet, Path.Combine(carpeta, "letrero_manual_frito_en.png"));
                    CapturarPunto(cam, camCerca, miraLet, Path.Combine(carpeta, "letrero_manual_frito_fr.png"));
                }

                // Primer plano a medio despegar por la esquina (muestra el afiche doblado y el letrero manual detrás).
                if (id == "seco" || id == "frito")
                {
                    oficio.PosarDespegueParaCaptura(0.55f);
                    CapturarConIdiomaEnEditor(cam, oficio.RaizReverso, "es", camCerca, miraLet, Path.Combine(carpeta, $"despegue_esquina_{id}.png"));
                }

                signo.RetirarRehecho();
                oficio.FijarRevelado(false, inmediato: true);
            }

            // Umbral revelado (en español).
            SignoEnEscena sUmbral = signos.FirstOrDefault(s => s.Datos && s.Datos.idSigno == "umbral-cestas");
            OficioDePuesto oUmbral = oficios.FirstOrDefault(o => o.IdSigno == "umbral-cestas");
            if (sUmbral && oUmbral)
            {
                sUmbral.AplicarRehecho("gaviota", "quien-recoge-cestas", "cestas", null, inmediato: true);
                oUmbral.FijarRevelado(true, inmediato: true);
                CapturarConIdiomaEnEditor(cam, oUmbral.RaizReverso, "es", new Vector3(-2.3f, 2.0f, 2.8f), new Vector3(-6.2f, 1.15f, 5.2f), Path.Combine(carpeta, "umbral_cestas_revelado.png"));
                sUmbral.RetirarRehecho();
                oUmbral.FijarRevelado(false, inmediato: true);
            }
        }

        static void CapturarConIdiomaEnEditor(Camera cam, Transform raiz, string codigoIdioma, Vector3 pos, Vector3 mira, string ruta)
        {
            var restaurar = new List<(Renderer r, Material orig, Material copia)>();
            try
            {
                if (raiz)
                {
                    foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
                    {
                        Material orig = r ? r.sharedMaterial : null;
                        if (!orig || !orig.HasProperty("_MainTex")) continue;
                        Texture tex = orig.GetTexture("_MainTex");
                        if (!tex || string.IsNullOrEmpty(tex.name)) continue;
                        Texture2D trad = Resources.Load<Texture2D>($"Laminas/{codigoIdioma}/{tex.name}");
                        if (!trad) continue;
                        var copia = new Material(orig) { hideFlags = HideFlags.DontSave };
                        copia.SetTexture("_MainTex", trad);
                        r.sharedMaterial = copia;
                        restaurar.Add((r, orig, copia));
                    }
                }
                CapturarPunto(cam, pos, mira, ruta);
            }
            finally
            {
                foreach (var (r, orig, copia) in restaurar)
                {
                    if (r) r.sharedMaterial = orig;
                    if (copia) Object.DestroyImmediate(copia);
                }
            }
        }

        static void MedirMercado2560(Camera cam, string carpeta)
        {
            var destino = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            RenderTexture prev = cam.targetTexture;
            cam.targetTexture = destino;
            cam.aspect = 16f / 9f;

            var lineas = new List<string>();
            var puntos = new (string nombre, Vector3 pos, Vector3 mira)[]
            {
                ("mercado_nave", new Vector3(1.5f, 2.4f, 8.0f), new Vector3(0f, 1.8f, 26.0f)),
                ("mercado_medio", new Vector3(0.2f, 2.3f, 20.5f), new Vector3(-0.4f, 1.8f, 30.0f)),
                ("hueco_rio", new Vector3(9.6f, 1.95f, 44.35f), new Vector3(15.2f, 0.55f, 44.35f)),
            };

            try
            {
                foreach (var (nombre, pos, mira) in puntos)
                {
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(mira - pos, Vector3.up));
                    double med = Mediana(cam, destino);
                    string linea = $"[Medida63] {nombre}: {med:0.00} ms";
                    Debug.Log(linea);
                    lineas.Add(linea);
                }

                // Comparativa del coste propio añadido por Encargo 63 en el mismo punto (con vs sin Oficio_*).
                cam.transform.SetPositionAndRotation(new Vector3(1.5f, 2.4f, 8.0f), Quaternion.Euler(4f, 0f, 0f));
                double medCon = Mediana(cam, destino);
                var ocultos = new List<GameObject>();
                foreach (OficioDePuesto of in Object.FindObjectsByType<OficioDePuesto>(FindObjectsSortMode.None))
                    if (of && of.RaizOficio && of.RaizOficio.gameObject.activeSelf)
                    {
                        of.RaizOficio.gameObject.SetActive(false);
                        ocultos.Add(of.RaizOficio.gameObject);
                    }
                double medSin = Mediana(cam, destino);
                foreach (GameObject go in ocultos) if (go) go.SetActive(true);
                string lComp = $"[Medida63] mercado_medir_estandar_con_oficios: {medCon:0.00} ms | sin_oficios: {medSin:0.00} ms | delta: {(medCon - medSin):+0.00;-0.00;0.00} ms";
                Debug.Log(lComp);
                lineas.Add(lComp);

                // También con el puesto clave en color.
                SignoEnEscena clave = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None)
                    .FirstOrDefault(s => s.Datos && s.Datos.idSigno == "seco");
                if (clave)
                {
                    cam.transform.SetPositionAndRotation(new Vector3(1.5f, 2.4f, 8.0f), Quaternion.LookRotation(new Vector3(0f, 1.8f, 26.0f) - new Vector3(1.5f, 2.4f, 8.0f), Vector3.up));
                    clave.AplicarRehecho("pescado-tendido", "quien-seca", "seco", null, inmediato: false).Fijar(4f);
                    double medCol = Mediana(cam, destino);
                    string linea = $"[Medida63] mercado_nave_con_color: {medCol:0.00} ms";
                    Debug.Log(linea);
                    lineas.Add(linea);
                    clave.RetirarRehecho();
                }
            }
            finally
            {
                cam.targetTexture = prev;
                Object.DestroyImmediate(destino);
            }

            File.WriteAllLines(Path.Combine(carpeta, "medidas_2560x1440.txt"), lineas);
        }

        static double Mediana(Camera cam, RenderTexture destino)
        {
            var tiempos = new double[120];
            var reloj = new Stopwatch();
            for (int i = -25; i < tiempos.Length; i++)
            {
                reloj.Restart();
                cam.Render();
                AsyncGPUReadback.Request(destino, 0, 0, 1, 0, 1, 0, 1).WaitForCompletion();
                if (i >= 0) tiempos[i] = reloj.Elapsed.TotalMilliseconds;
            }
            return tiempos.OrderBy(t => t).ElementAt(tiempos.Length / 2);
        }

        static void AbrirEscenasMercado()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);
        }

        static void CapturarPunto(Camera cam, Vector3 pos, Vector3 mira, string ruta)
        {
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(mira - pos, Vector3.up));
            Texture2D tex = Renderizar(cam, 1280, 720);
            GuardarPng(tex, ruta);
            Object.DestroyImmediate(tex);
        }

        static void GrabarDescarte(Camera cam)
        {
            var rt = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32);
            RenderTexture prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            Object.DestroyImmediate(rt);
        }

        static Texture2D Renderizar(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            RenderTexture prevT = cam.targetTexture;
            RenderTexture prevA = RenderTexture.active;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                return tex;
            }
            finally
            {
                cam.targetTexture = prevT;
                RenderTexture.active = prevA;
                Object.DestroyImmediate(rt);
            }
        }

        static Rect CalcularRectRotuloEnPantalla(Camera cam, GameObject puestoGo, int w, int h)
        {
            if (!puestoGo) return Rect.zero;
            Transform letrero = puestoGo.transform.Find("Letrero");
            if (!letrero) return Rect.zero;

            Bounds b = default;
            bool tiene = false;
            foreach (Renderer r in letrero.GetComponentsInChildren<Renderer>(false))
            {
                if (!tiene) { b = r.bounds; tiene = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!tiene) return Rect.zero;

            float minX = w, minY = h, maxX = 0f, maxY = 0f;
            Vector3 c = b.center, e = b.extents;
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                    for (int iz = -1; iz <= 1; iz += 2)
                    {
                        Vector3 corner = c + new Vector3(e.x * ix, e.y * iy, e.z * iz);
                        Vector3 vp = cam.WorldToViewportPoint(corner);
                        if (vp.z <= 0f) continue;
                        float px = vp.x * w;
                        float py = vp.y * h;
                        minX = Mathf.Min(minX, px);
                        minY = Mathf.Min(minY, py);
                        maxX = Mathf.Max(maxX, px);
                        maxY = Mathf.Max(maxY, py);
                    }

            if (maxX <= minX || maxY <= minY) return Rect.zero;
            const float pad = 8f;
            return Rect.MinMaxRect(
                Mathf.Clamp(minX - pad, 0f, w),
                Mathf.Clamp(minY - pad, 0f, h),
                Mathf.Clamp(maxX + pad, 0f, w),
                Mathf.Clamp(maxY + pad, 0f, h));
        }

        static Texture2D ClonarYTapar(Texture2D origen, Rect rectPx)
        {
            int w = origen.width, h = origen.height;
            Color32[] px = origen.GetPixels32();
            var barra = new Color32(58, 56, 54, 255);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(rectPx.xMin), 0, w - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(rectPx.xMax), 0, w - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(rectPx.yMin), 0, h - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(rectPx.yMax), 0, h - 1);
            for (int y = y0; y <= y1; y++)
            {
                int row = y * w;
                for (int x = x0; x <= x1; x++)
                    px[row + x] = barra;
            }
            var copia = new Texture2D(w, h, TextureFormat.RGB24, false);
            copia.SetPixels32(px);
            copia.Apply();
            return copia;
        }

        static Texture2D ReducirYGrises(Texture2D origen, int w, int h, bool aGrises)
        {
            int sw = origen.width, sh = origen.height;
            Color32[] src = origen.GetPixels32();
            var dst = new Color32[w * h];
            float rx = (float)sw / w;
            float ry = (float)sh / h;

            for (int y = 0; y < h; y++)
            {
                int sy0 = Mathf.Clamp(Mathf.FloorToInt(y * ry), 0, sh - 1);
                int sy1 = Mathf.Clamp(Mathf.CeilToInt((y + 1) * ry), sy0 + 1, sh);
                for (int x = 0; x < w; x++)
                {
                    int sx0 = Mathf.Clamp(Mathf.FloorToInt(x * rx), 0, sw - 1);
                    int sx1 = Mathf.Clamp(Mathf.CeilToInt((x + 1) * rx), sx0 + 1, sw);
                    long sr = 0, sg = 0, sb = 0, n = 0;
                    for (int sy = sy0; sy < sy1; sy++)
                    {
                        int row = sy * sw;
                        for (int sx = sx0; sx < sx1; sx++)
                        {
                            Color32 c = src[row + sx];
                            sr += c.r; sg += c.g; sb += c.b; n++;
                        }
                    }
                    byte r = (byte)(sr / n);
                    byte g = (byte)(sg / n);
                    byte b = (byte)(sb / n);
                    if (aGrises)
                    {
                        byte lum = (byte)Mathf.Clamp(Mathf.RoundToInt(0.299f * r + 0.587f * g + 0.114f * b), 0, 255);
                        dst[y * w + x] = new Color32(lum, lum, lum, 255);
                    }
                    else
                    {
                        dst[y * w + x] = new Color32(r, g, b, 255);
                    }
                }
            }

            var res = new Texture2D(w, h, TextureFormat.RGB24, false);
            res.SetPixels32(dst);
            res.Apply();
            return res;
        }

        static void GuardarLamina2x2(List<Texture2D> cuatro, string ruta, int anchoCelda, int altoCelda)
        {
            if (cuatro.Count < 4) return;
            const int sep = 2;
            int W = anchoCelda * 2 + sep;
            int H = altoCelda * 2 + sep;
            var lienzo = new Texture2D(W, H, TextureFormat.RGB24, false);
            var fondo = new Color32[W * H];
            Array.Fill(fondo, new Color32(34, 34, 34, 255));
            lienzo.SetPixels32(fondo);

            // Orden: fila superior (seco, vivo), fila inferior (frito, hielo). En Texture2D y=0 es abajo.
            (int ox, int oy)[] pos =
            {
                (0, altoCelda + sep),
                (anchoCelda + sep, altoCelda + sep),
                (0, 0),
                (anchoCelda + sep, 0),
            };

            for (int i = 0; i < 4; i++)
            {
                Texture2D celda = (cuatro[i].width == anchoCelda && cuatro[i].height == altoCelda)
                    ? cuatro[i]
                    : ReducirYGrises(cuatro[i], anchoCelda, altoCelda, aGrises: false);
                lienzo.SetPixels32(pos[i].ox, pos[i].oy, anchoCelda, altoCelda, celda.GetPixels32());
                if (celda != cuatro[i]) Object.DestroyImmediate(celda);
            }

            lienzo.Apply();
            GuardarPng(lienzo, ruta);
            Object.DestroyImmediate(lienzo);
        }

        static void GuardarPng(Texture2D tex, string ruta)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta));
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
        }
    }
}
