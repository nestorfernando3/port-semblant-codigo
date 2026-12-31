using System;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Cuatro viñetas a pantalla completa al empezar una partida nueva (y repetibles desde «Cómo se juega»):
    /// cuentan el sentido del juego en cuatro frases, sin voz ni texto extra. Se pasan con cualquier botón
    /// y se saltan enteras manteniendo pulsado, con aviso y avance visibles. Con Reducir movimiento, solo fundidos.
    /// </summary>
    public sealed class VinetasDeInicio : MonoBehaviour
    {
        public const int TotalVinetas = 4;
        public const float DuracionMantenerSaltar = 0.75f;
        const float DuracionFundido = 0.32f;

        /// <summary>Las pruebas automatizadas omiten las viñetas automáticas salvo cuando las prueban.</summary>
        public static bool ActivarEnPruebas { get; set; }

        GestorDeMundo gestor;
        Canvas lienzo;
        CanvasGroup grupoRaiz;
        CanvasGroup grupoContenido;
        UnityEngine.UI.Image fondoPapel;
        UnityEngine.UI.RawImage imagenVineta;
        RectTransform rectImagen;
        UnityEngine.UI.Image veloSuperior;
        UnityEngine.UI.Image fondoFranja;
        RectTransform franjaTexto;
        UnityEngine.UI.Text textoFrase;
        UnityEngine.UI.Text textoAviso;
        UnityEngine.UI.Image barraSaltoFondo;
        UnityEngine.UI.Image barraSaltoRelleno;
        UnityEngine.UI.LayoutElement layoutPie;
        readonly UnityEngine.UI.Image[] puntosProgreso = new UnityEngine.UI.Image[TotalVinetas];
        readonly Texture2D[] texturas = new Texture2D[TotalVinetas];

        static Sprite spriteDegradadoFranja;
        static Sprite spriteDegradadoSuperior;

        bool activa;
        bool bloqueoAplicado;
        int indiceActual;
        float tiempoTransicion;
        float progresoSalto;
        bool manteniendo;
        bool esperandoSoltarInicial;
        int fotogramaApertura = -1;
        Action alTerminarActual;

        public bool Activa => activa;
        public int IndiceActual => indiceActual;
        public float ProgresoSalto => progresoSalto;
        public string FraseActual => textoFrase ? textoFrase.text : string.Empty;
        public string AvisoActual => textoAviso ? textoAviso.text : string.Empty;
        public Canvas Lienzo => lienzo;
        public RectTransform FranjaTexto => franjaTexto;

        public static bool DebeMostrarAlEmpezar() =>
            !MedirAplicacion.EstaActivo &&
            (ActivarEnPruebas || !MenuDePartida.EsEjecucionDePruebasAutomatizadas());

        public void Preparar(GestorDeMundo g)
        {
            gestor = g;
            ConstruirInterfaz();
            OcultarInmediato();
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiar += RefrescarEstiloYTextos;
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= RefrescarEstiloYTextos;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            if (bloqueoAplicado) BloquearMundo(false);
        }

        public void Mostrar(Action alTerminar = null)
        {
            ConstruirInterfaz();
            CargarTexturas();

            alTerminarActual = alTerminar;
            activa = true;
            indiceActual = 0;
            tiempoTransicion = 0f;
            progresoSalto = 0f;
            manteniendo = false;
            esperandoSoltarInicial = AlgunBotonPulsado();
            fotogramaApertura = Time.frameCount;

            BloquearMundo(true);
            lienzo.gameObject.SetActive(true);
            AplicarVineta(0, inmediato: false);
            ActualizarBarraSalto();
            gestor?.AvisoVisual?.RefrescarAhora();
        }

        public void Avanzar()
        {
            if (!activa) return;
            progresoSalto = 0f;
            manteniendo = false;
            if (indiceActual + 1 < TotalVinetas)
            {
                indiceActual++;
                tiempoTransicion = 0f;
                AplicarVineta(indiceActual, inmediato: false);
                ActualizarBarraSalto();
            }
            else
            {
                CerrarYNotificar();
            }
        }

        public void Saltar()
        {
            if (!activa) return;
            CerrarYNotificar();
        }

        /// <summary>Fija una viñeta exacta a plena opacidad para capturas deterministas.</summary>
        public void FijarVinetaParaCaptura(int indice)
        {
            ConstruirInterfaz();
            CargarTexturas();
            activa = true;
            indiceActual = Mathf.Clamp(indice, 0, TotalVinetas - 1);
            tiempoTransicion = DuracionFundido;
            progresoSalto = 0f;
            manteniendo = false;
            esperandoSoltarInicial = false;
            BloquearMundo(true);
            lienzo.gameObject.SetActive(true);
            AplicarVineta(indiceActual, inmediato: true);
            ActualizarBarraSalto();
        }

        public void OcultarInmediato()
        {
            activa = false;
            progresoSalto = 0f;
            manteniendo = false;
            alTerminarActual = null;
            if (lienzo) lienzo.gameObject.SetActive(false);
            if (bloqueoAplicado) BloquearMundo(false);
        }

        void Update()
        {
            if (!activa) return;

            float dt = Mathf.Min(Mathf.Max(Time.unscaledDeltaTime, Time.deltaTime), 0.05f);
            if (tiempoTransicion < DuracionFundido)
            {
                tiempoTransicion = Mathf.Min(DuracionFundido, tiempoTransicion + dt);
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempoTransicion / DuracionFundido));
                if (grupoContenido) grupoContenido.alpha = u;
                if (rectImagen)
                {
                    // Con Reducir movimiento, solo fundido puro sin desplazamiento.
                    float derivaX = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Lerp(10f, 0f, u);
                    rectImagen.anchoredPosition = new Vector2(derivaX, 0f);
                }
            }

            if (Time.frameCount <= fotogramaApertura) return;

            bool pulsado = AlgunBotonPulsado();
            if (esperandoSoltarInicial)
            {
                if (!pulsado) esperandoSoltarInicial = false;
                return;
            }

            if (pulsado)
            {
                manteniendo = true;
                progresoSalto = Mathf.Clamp01(progresoSalto + dt / DuracionMantenerSaltar);
                ActualizarBarraSalto();
                if (progresoSalto >= 1f)
                    Saltar();
            }
            else if (manteniendo)
            {
                manteniendo = false;
                progresoSalto = 0f;
                ActualizarBarraSalto();
                Avanzar();
            }
        }

        void CerrarYNotificar()
        {
            Action callback = alTerminarActual;
            alTerminarActual = null;
            activa = false;
            progresoSalto = 0f;
            manteniendo = false;
            if (lienzo) lienzo.gameObject.SetActive(false);

            if (callback != null)
            {
                bloqueoAplicado = false;
                callback.Invoke();
            }
            else
            {
                BloquearMundo(false);
                gestor?.AvisoVisual?.RefrescarAhora();
            }
        }

        void BloquearMundo(bool bloquear)
        {
            bloqueoAplicado = bloquear;
            bool menuControla = gestor && gestor.Menu && (gestor.Menu.Abierto || gestor.Menu.EnSecuenciaFinal);
            if (gestor?.Camara)
            {
                if (bloquear)
                {
                    gestor.Camara.BloquearInteraccionExterna = true;
                }
                else if (!menuControla && !gestor.EnTransicionDeMundo)
                {
                    gestor.Camara.BloquearInteraccionExterna = false;
                    gestor.Camara.IgnorarEntradaEnEsteFotograma();
                }
            }
            if (gestor?.Movimiento)
            {
                if (bloquear)
                {
                    gestor.Movimiento.Bloqueado = true;
                }
                else if (gestor.Camara && !gestor.Camara.EstaEncuadrando &&
                         !gestor.EnTransicionDeMundo && !menuControla)
                {
                    gestor.Movimiento.Bloqueado = false;
                }
            }
        }

        void AplicarVineta(int indice, bool inmediato)
        {
            if (imagenVineta) imagenVineta.texture = texturas[indice];
            RefrescarEstiloYTextos();
            if (grupoContenido) grupoContenido.alpha = inmediato ? 1f : 0f;
            if (rectImagen) rectImagen.anchoredPosition = inmediato || OpcionesDelJuego.ReducirMovimiento ? Vector2.zero : new Vector2(10f, 0f);
        }

        void AlCambiarIdioma(IdiomaJuego _)
        {
            if (activa)
            {
                CargarTexturas();
                if (imagenVineta) imagenVineta.texture = texturas[indiceActual];
            }
            RefrescarEstiloYTextos();
        }

        public void RefrescarEstiloYTextos()
        {
            if (!lienzo) return;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            Color papel = EstiloPapelTinta.PapelBase(alto);
            papel.a = 1f;
            if (fondoPapel) fondoPapel.color = papel;
            if (veloSuperior) veloSuperior.color = papel;
            if (fondoFranja) fondoFranja.color = new Color(papel.r, papel.g, papel.b, 1f);

            if (textoFrase) textoFrase.text = TextosDelJuego.Obtener("sentido.vineta." + (indiceActual + 1));
            if (textoAviso) textoAviso.text = TextosDelJuego.Obtener("sentido.vineta.aviso");

            for (int i = 0; i < TotalVinetas; i++)
            {
                if (!puntosProgreso[i]) continue;
                puntosProgreso[i].sprite = DibujanteDeMiniaturas.SpriteMarcaTinta(i == indiceActual, alto);
                puntosProgreso[i].color = Color.white;
            }

            if (barraSaltoFondo)
            {
                Color tint = EstiloPapelTinta.TintaSecundaria(alto);
                barraSaltoFondo.color = new Color(tint.r, tint.g, tint.b, 0.25f);
            }
            if (barraSaltoRelleno)
                barraSaltoRelleno.color = EstiloPapelTinta.TintaPrincipal(alto);

            if (layoutPie)
            {
                float altoPie = Mathf.Round(56f * Mathf.Lerp(1f, OpcionesDelJuego.EscalaTexto, 0.55f));
                layoutPie.minHeight = altoPie;
                layoutPie.preferredHeight = altoPie;
            }
            if (franjaTexto)
            {
                float altoFranja = Mathf.Round(278f * Mathf.Lerp(1f, OpcionesDelJuego.EscalaTexto, 0.58f));
                franjaTexto.sizeDelta = new Vector2(0f, altoFranja);
            }

            EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
            Canvas.ForceUpdateCanvases();
        }

        void ActualizarBarraSalto()
        {
            if (!barraSaltoRelleno) return;
            RectTransform rt = barraSaltoRelleno.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(progresoSalto), 1f);
            barraSaltoRelleno.enabled = progresoSalto > 0.01f;
        }

        void CargarTexturas()
        {
            for (int i = 0; i < TotalVinetas; i++)
            {
                texturas[i] = LaminasDeCiudad.CargarDibujo("Sentido", "vineta_" + (i + 1));
            }
        }

        static bool AlgunBotonPulsado()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.isPressed)
                return true;
            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
                return true;
            Gamepad pad = Gamepad.current;
            if (pad != null && (
                pad.buttonSouth.isPressed || pad.buttonEast.isPressed ||
                pad.buttonWest.isPressed || pad.buttonNorth.isPressed ||
                pad.leftShoulder.isPressed || pad.rightShoulder.isPressed ||
                pad.leftTrigger.isPressed || pad.rightTrigger.isPressed ||
                pad.startButton.isPressed || pad.selectButton.isPressed))
            {
                return true;
            }
            return false;
        }

        void ConstruirInterfaz()
        {
            if (lienzo) return;

            var go = new GameObject("VinetasDeInicio");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 70;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            grupoRaiz = go.AddComponent<CanvasGroup>();
            grupoRaiz.blocksRaycasts = true;
            grupoRaiz.interactable = true;

            var fondoGo = new GameObject("FondoPapelVinetas");
            fondoGo.transform.SetParent(go.transform, false);
            var rtFondo = fondoGo.AddComponent<RectTransform>();
            rtFondo.anchorMin = Vector2.zero;
            rtFondo.anchorMax = Vector2.one;
            rtFondo.offsetMin = Vector2.zero;
            rtFondo.offsetMax = Vector2.zero;
            fondoPapel = fondoGo.AddComponent<UnityEngine.UI.Image>();
            fondoPapel.raycastTarget = true;

            var contGo = new GameObject("ContenidoVineta");
            contGo.transform.SetParent(go.transform, false);
            var rtCont = contGo.AddComponent<RectTransform>();
            rtCont.anchorMin = Vector2.zero;
            rtCont.anchorMax = Vector2.one;
            rtCont.offsetMin = Vector2.zero;
            rtCont.offsetMax = Vector2.zero;
            grupoContenido = contGo.AddComponent<CanvasGroup>();

            // Ilustración a pantalla completa manteniendo proporción 16:9 dentro del papel.
            var marcoImg = new GameObject("MarcoIlustracion");
            marcoImg.transform.SetParent(contGo.transform, false);
            var rtMarco = marcoImg.AddComponent<RectTransform>();
            rtMarco.anchorMin = Vector2.zero;
            rtMarco.anchorMax = Vector2.one;
            rtMarco.offsetMin = Vector2.zero;
            rtMarco.offsetMax = Vector2.zero;

            var imgGo = new GameObject("IlustracionVineta");
            imgGo.transform.SetParent(marcoImg.transform, false);
            rectImagen = imgGo.AddComponent<RectTransform>();
            rectImagen.anchorMin = Vector2.zero;
            rectImagen.anchorMax = Vector2.one;
            rectImagen.offsetMin = Vector2.zero;
            rectImagen.offsetMax = Vector2.zero;
            imagenVineta = imgGo.AddComponent<UnityEngine.UI.RawImage>();
            imagenVineta.raycastTarget = false;
            var fitter = imgGo.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;

            // Velo superior de aguada para que el borde alto se funda en el papel en pantallas 16:10.
            var supGo = new GameObject("VeloSuperiorVineta");
            supGo.transform.SetParent(imgGo.transform, false);
            var rtSup = supGo.AddComponent<RectTransform>();
            rtSup.anchorMin = new Vector2(0f, 1f);
            rtSup.anchorMax = new Vector2(1f, 1f);
            rtSup.pivot = new Vector2(0.5f, 1f);
            rtSup.anchoredPosition = Vector2.zero;
            rtSup.sizeDelta = new Vector2(0f, 44f);
            veloSuperior = supGo.AddComponent<UnityEngine.UI.Image>();
            veloSuperior.sprite = SpriteDegradadoSuperior();
            veloSuperior.raycastTarget = false;

            // Franja inferior con degradado suave al papel para la frase grande y el aviso de saltar.
            var franjaGo = new GameObject("FranjaFraseVineta");
            franjaGo.transform.SetParent(contGo.transform, false);
            franjaTexto = franjaGo.AddComponent<RectTransform>();
            franjaTexto.anchorMin = new Vector2(0f, 0f);
            franjaTexto.anchorMax = new Vector2(1f, 0f);
            franjaTexto.pivot = new Vector2(0.5f, 0f);
            franjaTexto.anchoredPosition = Vector2.zero;
            franjaTexto.sizeDelta = new Vector2(0f, 278f);
            fondoFranja = franjaGo.AddComponent<UnityEngine.UI.Image>();
            fondoFranja.sprite = SpriteDegradadoFranja();
            fondoFranja.raycastTarget = false;

            var vl = franjaGo.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(84, 84, 48, 18);
            vl.spacing = 10f;
            vl.childAlignment = TextAnchor.LowerCenter;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            textoFrase = EstiloPapelTinta.CrearTexto(
                franjaGo.transform, "FraseVineta", string.Empty,
                30, RolTexto.Cabecera, FontStyle.Bold, TextAnchor.MiddleCenter, 126f);
            var leFrase = textoFrase.GetComponent<UnityEngine.UI.LayoutElement>();
            leFrase.flexibleHeight = 1f;

            // Pie discreto: cuatro marcas de tinta a la izquierda y aviso + barra de mantener a la derecha.
            var pieGo = new GameObject("PieVineta");
            pieGo.transform.SetParent(franjaGo.transform, false);
            layoutPie = pieGo.AddComponent<UnityEngine.UI.LayoutElement>();
            layoutPie.minHeight = 56f;
            layoutPie.preferredHeight = 56f;
            var hlPie = pieGo.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlPie.spacing = 24f;
            hlPie.childAlignment = TextAnchor.MiddleCenter;
            hlPie.childControlWidth = true;
            hlPie.childControlHeight = true;
            hlPie.childForceExpandWidth = false;
            hlPie.childForceExpandHeight = true;

            var grupoPuntos = new GameObject("PuntosVinetas");
            grupoPuntos.transform.SetParent(pieGo.transform, false);
            var lePuntos = grupoPuntos.AddComponent<UnityEngine.UI.LayoutElement>();
            lePuntos.minWidth = 128f;
            lePuntos.preferredWidth = 128f;
            var hlPuntos = grupoPuntos.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlPuntos.spacing = 12f;
            hlPuntos.childAlignment = TextAnchor.MiddleLeft;
            hlPuntos.childControlWidth = false;
            hlPuntos.childControlHeight = false;
            hlPuntos.childForceExpandWidth = false;
            hlPuntos.childForceExpandHeight = false;

            for (int i = 0; i < TotalVinetas; i++)
            {
                var pGo = new GameObject("Punto_" + (i + 1));
                pGo.transform.SetParent(grupoPuntos.transform, false);
                var rtP = pGo.AddComponent<RectTransform>();
                rtP.sizeDelta = new Vector2(20f, 20f);
                var imgP = pGo.AddComponent<UnityEngine.UI.Image>();
                imgP.raycastTarget = false;
                puntosProgreso[i] = imgP;
            }

            var bloqueAviso = new GameObject("BloqueAvisoSalto");
            bloqueAviso.transform.SetParent(pieGo.transform, false);
            var leAviso = bloqueAviso.AddComponent<UnityEngine.UI.LayoutElement>();
            leAviso.flexibleWidth = 1f;
            var vlAviso = bloqueAviso.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlAviso.spacing = 4f;
            vlAviso.childAlignment = TextAnchor.MiddleRight;
            vlAviso.childControlWidth = true;
            vlAviso.childControlHeight = true;
            vlAviso.childForceExpandWidth = true;
            vlAviso.childForceExpandHeight = false;

            textoAviso = EstiloPapelTinta.CrearTexto(
                bloqueAviso.transform, "AvisoSaltoVineta", string.Empty,
                24, RolTexto.Secundario, FontStyle.Normal, TextAnchor.MiddleRight, 34f);

            var barraGo = new GameObject("BarraSaltoFondo");
            barraGo.transform.SetParent(bloqueAviso.transform, false);
            var leBarra = barraGo.AddComponent<UnityEngine.UI.LayoutElement>();
            leBarra.minHeight = 6f;
            leBarra.preferredHeight = 6f;
            barraSaltoFondo = barraGo.AddComponent<UnityEngine.UI.Image>();
            barraSaltoFondo.raycastTarget = false;

            var rellGo = new GameObject("BarraSaltoRelleno");
            rellGo.transform.SetParent(barraGo.transform, false);
            var rtRell = rellGo.AddComponent<RectTransform>();
            rtRell.anchorMin = Vector2.zero;
            rtRell.anchorMax = new Vector2(0f, 1f);
            rtRell.offsetMin = Vector2.zero;
            rtRell.offsetMax = Vector2.zero;
            barraSaltoRelleno = rellGo.AddComponent<UnityEngine.UI.Image>();
            barraSaltoRelleno.raycastTarget = false;
            barraSaltoRelleno.enabled = false;
        }

        static Sprite SpriteDegradadoFranja()
        {
            if (spriteDegradadoFranja) return spriteDegradadoFranja;
            const int W = 4, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "UI_DegradadoFranjaVineta",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float ny = (float)y / (H - 1);
                // Base sólida del 0% al 76%, transición suave de papel del 76% al 100%.
                float alfa = ny <= 0.76f ? 1f : Mathf.SmoothStep(1f, 0f, (ny - 0.76f) / 0.24f);
                var c = new Color(1f, 1f, 1f, alfa);
                for (int x = 0; x < W; x++) pix[y * W + x] = c;
            }
            tex.SetPixels(pix);
            tex.Apply();
            spriteDegradadoFranja = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            spriteDegradadoFranja.hideFlags = HideFlags.HideAndDontSave;
            return spriteDegradadoFranja;
        }

        static Sprite SpriteDegradadoSuperior()
        {
            if (spriteDegradadoSuperior) return spriteDegradadoSuperior;
            const int W = 4, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "UI_DegradadoSuperiorVineta",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float ny = (float)y / (H - 1);
                float alfa = Mathf.SmoothStep(0f, 1f, ny);
                var c = new Color(1f, 1f, 1f, alfa);
                for (int x = 0; x < W; x++) pix[y * W + x] = c;
            }
            tex.SetPixels(pix);
            tex.Apply();
            spriteDegradadoSuperior = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            spriteDegradadoSuperior.hideFlags = HideFlags.HideAndDontSave;
            return spriteDegradadoSuperior;
        }
    }
}
