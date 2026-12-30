using System;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.UI;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Interfaz discreta en papel y tinta para los escalones altos de la ayuda del Mercado:
    /// - A los 180 s: tira inferior con la indicación concreta y el control vigente (sin capturar ratón).
    /// - A los 300 s: oferta voluntaria de localizar con botones de aceptar y rechazar (ratón, teclado y mando).
    /// - Aro abierto de respaldo solo si se acepta localizar con la tarjeta de objetivo desactivada.
    /// Respeta idioma (ES/FR/EN), tres tamaños de letra, contraste alto y movimiento reducido. Sin flechas.
    /// </summary>
    public sealed class InterfazAyudaMercado : MonoBehaviour
    {
        enum ModoVisual
        {
            Oculto = 0,
            Indicacion = 1,
            Oferta = 2,
        }

        Canvas lienzo;
        GraphicRaycaster raycaster;
        GameObject hojaGo;
        RectTransform rectHoja;
        Image imagenHoja;
        CanvasGroup grupoHoja;

        Image iconoAroOferta;
        Text textoPrincipal;
        Image separadorOferta;
        GameObject filaBotonesOferta;
        Button botonAceptar;
        Text textoAceptar;
        Image lineaBaseAceptar;
        Button botonRechazar;
        Text textoRechazar;
        Image lineaBaseRechazar;

        RectTransform aroRespaldo;
        Image imagenAroRespaldo;

        Action alAceptar;
        Action alRechazar;
        ModoVisual modoActual = ModoVisual.Oculto;
        float visibilidad;

        public bool Visible => hojaGo && hojaGo.activeSelf && modoActual != ModoVisual.Oculto;
        public bool MostrandoIndicacion => Visible && modoActual == ModoVisual.Indicacion;
        public bool MostrandoOferta => Visible && modoActual == ModoVisual.Oferta;
        public bool AroRespaldoVisible => aroRespaldo && aroRespaldo.gameObject.activeSelf;
        public Canvas Lienzo => lienzo;
        public RectTransform RectHoja => rectHoja;
        public Text TextoPrincipal => textoPrincipal;
        public Text TextoAceptar => textoAceptar;
        public Text TextoRechazar => textoRechazar;
        public Button BotonAceptar => botonAceptar;
        public Button BotonRechazar => botonRechazar;
        public string TextoPrincipalActual => Visible && textoPrincipal ? textoPrincipal.text : string.Empty;
        public string TextoAceptarActual => MostrandoOferta && textoAceptar ? textoAceptar.text : string.Empty;
        public string TextoRechazarActual => MostrandoOferta && textoRechazar ? textoRechazar.text : string.Empty;

        public void Configurar(Action onAceptar, Action onRechazar)
        {
            alAceptar = onAceptar;
            alRechazar = onRechazar;
            ConstruirInterfaz();
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            OpcionesDelJuego.AlCambiar += RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;
            RefrescarEstilo();
            Ocultar();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
        }

        public void MostrarIndicacion(string textoFormateado, float dt)
        {
            if (!hojaGo) ConstruirInterfaz();
            if (string.IsNullOrWhiteSpace(textoFormateado))
            {
                Ocultar();
                return;
            }

            bool cambio = modoActual != ModoVisual.Indicacion || !string.Equals(textoPrincipal.text, textoFormateado, StringComparison.Ordinal);
            modoActual = ModoVisual.Indicacion;

            if (iconoAroOferta) iconoAroOferta.gameObject.SetActive(false);
            if (separadorOferta) separadorOferta.gameObject.SetActive(false);
            if (filaBotonesOferta) filaBotonesOferta.SetActive(false);
            if (raycaster) raycaster.enabled = false;
            if (grupoHoja)
            {
                grupoHoja.blocksRaycasts = false;
                grupoHoja.interactable = false;
            }

            textoPrincipal.text = textoFormateado;
            if (!hojaGo.activeSelf)
            {
                visibilidad = OpcionesDelJuego.ReducirMovimiento ? 1f : 0.25f;
                hojaGo.SetActive(true);
            }

            if (cambio) AjustarTamanoYEstilo();
            ActualizarTransicion(dt);
        }

        public void MostrarOferta(string textoPregunta, string etiquetaAceptar, string etiquetaRechazar, float dt)
        {
            if (!hojaGo) ConstruirInterfaz();

            bool cambio = modoActual != ModoVisual.Oferta ||
                          !string.Equals(textoPrincipal.text, textoPregunta, StringComparison.Ordinal) ||
                          !string.Equals(textoAceptar.text, etiquetaAceptar, StringComparison.Ordinal) ||
                          !string.Equals(textoRechazar.text, etiquetaRechazar, StringComparison.Ordinal);
            modoActual = ModoVisual.Oferta;

            if (iconoAroOferta) iconoAroOferta.gameObject.SetActive(true);
            if (separadorOferta) separadorOferta.gameObject.SetActive(true);
            if (filaBotonesOferta) filaBotonesOferta.SetActive(true);
            if (raycaster) raycaster.enabled = true;
            if (grupoHoja)
            {
                grupoHoja.blocksRaycasts = true;
                grupoHoja.interactable = true;
            }

            textoPrincipal.text = textoPregunta;
            textoAceptar.text = etiquetaAceptar;
            textoRechazar.text = etiquetaRechazar;

            if (!hojaGo.activeSelf)
            {
                visibilidad = OpcionesDelJuego.ReducirMovimiento ? 1f : 0.25f;
                hojaGo.SetActive(true);
            }

            if (cambio) AjustarTamanoYEstilo();
            ActualizarTransicion(dt);
        }

        public void Ocultar()
        {
            modoActual = ModoVisual.Oculto;
            visibilidad = 0f;
            if (raycaster) raycaster.enabled = false;
            if (grupoHoja)
            {
                grupoHoja.alpha = 0f;
                grupoHoja.blocksRaycasts = false;
                grupoHoja.interactable = false;
            }
            if (hojaGo && hojaGo.activeSelf) hojaGo.SetActive(false);
        }

        public void ActualizarAroRespaldo(bool mostrar, Transform lugar, Camera camara)
        {
            if (!aroRespaldo) return;
            if (!mostrar || !lugar || !camara)
            {
                if (aroRespaldo.gameObject.activeSelf) aroRespaldo.gameObject.SetActive(false);
                return;
            }

            Vector3 vp = camara.WorldToViewportPoint(lugar.position);
            bool dentro = vp.z > 0.05f && vp.x >= 0.05f && vp.x <= 0.95f && vp.y >= 0.06f && vp.y <= 0.94f;
            Vector2 puntoVp;
            if (dentro)
            {
                puntoVp = new Vector2(vp.x, vp.y);
            }
            else
            {
                Vector2 dir = vp.z > 0f
                    ? new Vector2(vp.x - 0.5f, vp.y - 0.5f)
                    : new Vector2(0.5f - vp.x, 0.5f - vp.y);
                if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
                dir.Normalize();
                float tx = Mathf.Abs(dir.x) > 0.0001f ? 0.44f / Mathf.Abs(dir.x) : float.PositiveInfinity;
                float ty = Mathf.Abs(dir.y) > 0.0001f ? 0.40f / Mathf.Abs(dir.y) : float.PositiveInfinity;
                float t = Mathf.Min(tx, ty);
                puntoVp = new Vector2(0.5f + dir.x * t, 0.5f + dir.y * t);
            }

            Rect rectLienzo = ((RectTransform)lienzo.transform).rect;
            aroRespaldo.anchoredPosition = new Vector2(puntoVp.x * rectLienzo.width, puntoVp.y * rectLienzo.height);
            float pulso = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Sin(Time.unscaledTime * 3.0f) * 5f;
            float tamBase = dentro ? 76f : 58f;
            aroRespaldo.sizeDelta = Vector2.one * (tamBase + pulso);
            if (!aroRespaldo.gameObject.activeSelf) aroRespaldo.gameObject.SetActive(true);
        }

        void AlCambiarIdioma(IdiomaJuego _) => RefrescarEstilo();

        public void RefrescarEstilo()
        {
            if (!lienzo) return;
            AjustarTamanoYEstilo();
        }

        void AjustarTamanoYEstilo()
        {
            if (!hojaGo || !rectHoja) return;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            float esc = OpcionesDelJuego.EscalaTexto;

            if (imagenHoja) imagenHoja.color = EstiloPapelTinta.PapelBase(alto);
            if (separadorOferta) separadorOferta.color = new Color(0.08f, 0.08f, 0.10f, alto ? 0.72f : 0.34f);
            if (lineaBaseAceptar) lineaBaseAceptar.color = EstiloPapelTinta.SubrayadoPestanaActiva(alto);
            if (lineaBaseRechazar) lineaBaseRechazar.color = new Color(0.12f, 0.11f, 0.13f, alto ? 0.62f : 0.34f);

            float anchoBase = modoActual == ModoVisual.Oferta ? 880f : 1060f;
            float ancho = Mathf.Clamp(Mathf.Round(anchoBase * Mathf.Lerp(1f, esc, 0.68f)), 840f, 1380f);
            rectHoja.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ancho);

            float altoBtn = Mathf.Round(52f * Mathf.Lerp(1f, esc, 0.65f));
            AjustarBoton(botonAceptar, altoBtn);
            AjustarBoton(botonRechazar, altoBtn);

            EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rectHoja);
        }

        static void AjustarBoton(Button btn, float alto)
        {
            if (!btn) return;
            var le = btn.GetComponent<LayoutElement>();
            if (le)
            {
                le.minHeight = alto;
                le.preferredHeight = alto;
            }
        }

        void ActualizarTransicion(float dt)
        {
            if (!grupoHoja || !rectHoja) return;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            visibilidad = reducir ? 1f : Mathf.MoveTowards(visibilidad, 1f, Mathf.Max(dt, Time.unscaledDeltaTime) * 6f);
            grupoHoja.alpha = visibilidad;
            float desplY = reducir ? 0f : (1f - visibilidad) * -10f;
            rectHoja.anchoredPosition = new Vector2(0f, 26f + desplY);
        }

        void ConstruirInterfaz()
        {
            if (lienzo) return;

            var go = new GameObject("InterfazAyudaMercado");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 41;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            raycaster = go.AddComponent<GraphicRaycaster>();
            raycaster.enabled = false;

            // Aro abierto de respaldo (solo se muestra si TarjetaObjetivo está apagada y se aceptó localizar).
            var aroGo = new GameObject("AroRespaldoAyuda");
            aroGo.transform.SetParent(go.transform, false);
            aroRespaldo = aroGo.AddComponent<RectTransform>();
            aroRespaldo.anchorMin = aroRespaldo.anchorMax = Vector2.zero;
            aroRespaldo.sizeDelta = new Vector2(76f, 76f);
            imagenAroRespaldo = aroGo.AddComponent<Image>();
            imagenAroRespaldo.sprite = DibujanteDeMiniaturas.SpriteAroAbierto();
            imagenAroRespaldo.raycastTarget = false;
            aroGo.SetActive(false);

            // Hoja inferior de papel rasgado con altura automática según el tamaño de letra.
            hojaGo = EstiloPapelTinta.CrearHoja(go.transform, "HojaAyudaMercado", new Vector2(900f, 110f));
            rectHoja = hojaGo.GetComponent<RectTransform>();
            rectHoja.anchorMin = rectHoja.anchorMax = new Vector2(0.5f, 0f);
            rectHoja.pivot = new Vector2(0.5f, 0f);
            rectHoja.anchoredPosition = new Vector2(0f, 26f);

            imagenHoja = hojaGo.GetComponent<Image>();
            imagenHoja.raycastTarget = false;

            grupoHoja = hojaGo.AddComponent<CanvasGroup>();
            grupoHoja.blocksRaycasts = false;
            grupoHoja.interactable = false;

            var vl = hojaGo.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(34, 34, 20, 20);
            vl.spacing = 12f;
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            var fitter = hojaGo.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Cabecera: aro abierto discreto (solo en la oferta) + texto adaptable con envoltura limpia.
            var cabGo = new GameObject("CabeceraAyuda");
            cabGo.transform.SetParent(hojaGo.transform, false);
            var hlCab = cabGo.AddComponent<HorizontalLayoutGroup>();
            hlCab.spacing = 14f;
            hlCab.childAlignment = TextAnchor.MiddleCenter;
            hlCab.childControlWidth = true;
            hlCab.childControlHeight = true;
            hlCab.childForceExpandWidth = false;
            hlCab.childForceExpandHeight = false;

            var icoGo = new GameObject("IconoAroOferta");
            icoGo.transform.SetParent(cabGo.transform, false);
            var leIco = icoGo.AddComponent<LayoutElement>();
            leIco.minWidth = leIco.preferredWidth = 34f;
            leIco.minHeight = leIco.preferredHeight = 34f;
            leIco.flexibleWidth = 0f;
            iconoAroOferta = icoGo.AddComponent<Image>();
            iconoAroOferta.sprite = DibujanteDeMiniaturas.SpriteAroAbierto();
            iconoAroOferta.preserveAspect = true;
            iconoAroOferta.raycastTarget = false;
            icoGo.SetActive(false);

            var txtGo = new GameObject("TextoAyudaMercado");
            txtGo.transform.SetParent(cabGo.transform, false);
            var leTxt = txtGo.AddComponent<LayoutElement>();
            leTxt.flexibleWidth = 1f;
            textoPrincipal = txtGo.AddComponent<Text>();
            textoPrincipal.font = EstiloPapelTinta.Fuente;
            textoPrincipal.supportRichText = true;
            textoPrincipal.alignment = TextAnchor.MiddleCenter;
            textoPrincipal.horizontalOverflow = HorizontalWrapMode.Wrap;
            textoPrincipal.verticalOverflow = VerticalWrapMode.Overflow;
            textoPrincipal.raycastTarget = false;
            txtGo.AddComponent<TextoAdaptable>().Configurar(textoPrincipal, 24, RolTexto.Cuerpo, colorPropio: false, altoBase: 0f);

            // Separador y fila de dos botones reales para la oferta de los 300 s.
            separadorOferta = EstiloPapelTinta.CrearSeparador(hojaGo.transform, "SeparadorOfertaAyuda");
            separadorOferta.gameObject.SetActive(false);

            filaBotonesOferta = new GameObject("BotonesOfertaAyuda");
            filaBotonesOferta.transform.SetParent(hojaGo.transform, false);
            var hlBtns = filaBotonesOferta.AddComponent<HorizontalLayoutGroup>();
            hlBtns.spacing = 24f;
            hlBtns.childAlignment = TextAnchor.MiddleCenter;
            hlBtns.childControlWidth = true;
            hlBtns.childControlHeight = true;
            hlBtns.childForceExpandWidth = true;
            hlBtns.childForceExpandHeight = false;

            botonAceptar = EstiloPapelTinta.CrearBoton(
                filaBotonesOferta.transform,
                "BotonAceptarLocalizar",
                string.Empty,
                out textoAceptar,
                () => alAceptar?.Invoke(),
                alto: 54f,
                tamanoBase: 23,
                alineacion: TextAnchor.MiddleCenter,
                compacto: true);
            textoAceptar.supportRichText = true;
            textoAceptar.verticalOverflow = VerticalWrapMode.Overflow;
            lineaBaseAceptar = AnadirSubrayadoSuave(botonAceptar.transform, "TrazoBaseAceptar");

            botonRechazar = EstiloPapelTinta.CrearBoton(
                filaBotonesOferta.transform,
                "BotonRechazarLocalizar",
                string.Empty,
                out textoRechazar,
                () => alRechazar?.Invoke(),
                alto: 54f,
                tamanoBase: 23,
                alineacion: TextAnchor.MiddleCenter,
                compacto: true);
            textoRechazar.supportRichText = true;
            textoRechazar.verticalOverflow = VerticalWrapMode.Overflow;
            lineaBaseRechazar = AnadirSubrayadoSuave(botonRechazar.transform, "TrazoBaseRechazar");

            filaBotonesOferta.SetActive(false);
            hojaGo.SetActive(false);
        }

        static Image AnadirSubrayadoSuave(Transform boton, string nombre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(boton, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.14f, 0f);
            rt.anchorMax = new Vector2(0.86f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(0f, 2f);
            rt.offsetMax = new Vector2(0f, 7f);
            var img = go.AddComponent<Image>();
            img.sprite = EstiloPapelTinta.SpriteLineaTinta();
            img.raycastTarget = false;
            return img;
        }
    }
}
