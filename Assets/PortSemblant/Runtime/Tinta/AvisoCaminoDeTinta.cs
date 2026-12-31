using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>
    /// Señal discreta sobre papel y tinta junto a un <see cref="CaminoDeTinta"/> cuando la figura se acerca.
    /// Muestra siempre el botón asignado (teclado o mando) según <see cref="MapaDeControles"/>.
    /// </summary>
    public sealed class AvisoCaminoDeTinta : MonoBehaviour
    {
        Canvas lienzo;
        RectTransform rectTransformLienzo;
        RectTransform tarjeta;
        UnityEngine.UI.Image hoja;
        UnityEngine.UI.Text etiqueta;
        CanvasGroup grupo;
        readonly TextGenerator generadorTexto = new();

        bool usaMando;
        bool visible;
        bool tienePosAnclada;
        Vector2 ultimaPosAnclada;

        bool textoCacheValido;
        bool cacheUsaMando;
        bool cacheUnToque;
        IdiomaJuego cacheIdioma;
        ContrasteDeTinta cacheContraste;
        float cacheEscalaTexto;
        int versionEstiloOControles;
        int cacheVersionEstiloOControles = -1;
        bool tamanoHojaSucio = true;

        public bool Visible => visible && lienzo && lienzo.gameObject.activeSelf;
        public string TextoActual => Visible && etiqueta ? etiqueta.text : string.Empty;
        public RectTransform RectTarjeta => tarjeta;
        public UnityEngine.UI.Text ComponenteTexto => etiqueta;

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiar += RefrescarEstilo;
            OpcionesDelJuego.AlCambiarControles += RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            OpcionesDelJuego.AlCambiarControles -= RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            Ocultar();
        }

        void AlCambiarIdioma(IdiomaJuego _) => RefrescarEstilo();

        void RefrescarEstilo()
        {
            versionEstiloOControles++;
            textoCacheValido = false;
            tamanoHojaSucio = true;
            if (!lienzo) return;
            EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
            if (visible)
            {
                ActualizarTextoYEstiloSiCambio();
                AjustarTamanoHoja();
                tamanoHojaSucio = false;
            }
        }

        public void Ocultar()
        {
            if (!visible && (!lienzo || !lienzo.gameObject.activeSelf)) return;
            visible = false;
            tienePosAnclada = false;
            if (lienzo && lienzo.gameObject.activeSelf) lienzo.gameObject.SetActive(false);
        }

        public void MostrarEn(Vector3 posicionMundo, Camera cam)
        {
            if (MedirAplicacion.EstaActivo || !cam)
            {
                Ocultar();
                return;
            }

            AsegurarInterfaz();
            Vector3 vp = cam.WorldToViewportPoint(posicionMundo);
            if (vp.z <= 0.05f)
            {
                Ocultar();
                return;
            }

            usaMando = EtiquetasDeGuia.DetectarMando(usaMando);
            if (!lienzo.gameObject.activeSelf) lienzo.gameObject.SetActive(true);

            ActualizarTextoYEstiloSiCambio();
            if (tamanoHojaSucio)
            {
                AjustarTamanoHoja();
                tamanoHojaSucio = false;
            }

            Rect rectLienzo = rectTransformLienzo.rect;
            float mitadW = tarjeta.sizeDelta.x * 0.5f + 22f;
            float mitadH = tarjeta.sizeDelta.y * 0.5f + 22f;
            float minX = Mathf.Min(mitadW, rectLienzo.width * 0.5f);
            float maxX = Mathf.Max(minX, rectLienzo.width - mitadW);
            float minY = Mathf.Min(mitadH, rectLienzo.height * 0.5f);
            float maxY = Mathf.Max(minY, rectLienzo.height - mitadH);
            float x = Mathf.Clamp(vp.x * rectLienzo.width, minX, maxX);
            float y = Mathf.Clamp(vp.y * rectLienzo.height, minY, maxY);
            Vector2 nuevaPos = new(x, y);
            if (!tienePosAnclada || (nuevaPos - ultimaPosAnclada).sqrMagnitude > 0.01f)
            {
                tarjeta.anchoredPosition = nuevaPos;
                ultimaPosAnclada = nuevaPos;
                tienePosAnclada = true;
            }

            visible = true;
            if (grupo.alpha != 1f) grupo.alpha = 1f;
        }

        void ActualizarTextoYEstiloSiCambio()
        {
            if (!etiqueta || !hoja) return;

            bool unToque = OpcionesDelJuego.SubirManchaUnToque;
            IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
            ContrasteDeTinta contraste = OpcionesDelJuego.Contraste;
            float esc = OpcionesDelJuego.EscalaTexto;

            bool cambio = !textoCacheValido
                || cacheUsaMando != usaMando
                || cacheUnToque != unToque
                || cacheIdioma != idioma
                || cacheContraste != contraste
                || !Mathf.Approximately(cacheEscalaTexto, esc)
                || cacheVersionEstiloOControles != versionEstiloOControles;

            if (!cambio) return;

            string tecla = EtiquetasDeGuia.Tecla(EtiquetasDeGuia.De(AccionControl.HacerseMancha, usaMando));
            string clave = unToque ? "mancha.aviso.un_toque" : "mancha.aviso.mantener";
            etiqueta.text = TextosDelJuego.Formatear(clave, tecla);
            hoja.color = EstiloPapelTinta.PapelBase(contraste == ContrasteDeTinta.Alto);

            textoCacheValido = true;
            cacheUsaMando = usaMando;
            cacheUnToque = unToque;
            cacheIdioma = idioma;
            cacheContraste = contraste;
            cacheEscalaTexto = esc;
            cacheVersionEstiloOControles = versionEstiloOControles;
            tamanoHojaSucio = true;
        }

        void AjustarTamanoHoja()
        {
            if (!etiqueta || !tarjeta) return;

            float esc = OpcionesDelJuego.EscalaTexto;
            TextGenerationSettings ajAncho = etiqueta.GetGenerationSettings(new Vector2(2000f, 200f));
            ajAncho.richText = true;
            float ppuAncho = Mathf.Max(0.01f, ajAncho.scaleFactor);
            float anchoTexto = generadorTexto.GetPreferredWidth(etiqueta.text, ajAncho) / ppuAncho;

            float anchoMin = Mathf.Round(240f * Mathf.Lerp(1f, esc, 0.45f));
            float anchoMax = Mathf.Round(Mathf.Min(1380f, 820f * Mathf.Lerp(1f, esc, 0.65f)));
            float ancho = Mathf.Clamp(Mathf.Ceil(anchoTexto) + 48f, anchoMin, anchoMax);

            TextGenerationSettings ajAlto = etiqueta.GetGenerationSettings(new Vector2(Mathf.Max(60f, ancho - 36f), 0f));
            ajAlto.richText = true;
            float ppuAlto = Mathf.Max(0.01f, ajAlto.scaleFactor);
            float altoTexto = generadorTexto.GetPreferredHeight(etiqueta.text, ajAlto) / ppuAlto;
            float altoMin = Mathf.Round(56f * Mathf.Lerp(1f, esc, 0.55f));
            float alto = Mathf.Max(altoMin, Mathf.Ceil(altoTexto) + 20f);

            tarjeta.sizeDelta = new Vector2(ancho, alto);
        }

        void AsegurarInterfaz()
        {
            if (lienzo) return;
            var go = new GameObject("AvisoCaminoDeTinta");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            rectTransformLienzo = (RectTransform)lienzo.transform;
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 40;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject hojaGo = EstiloPapelTinta.CrearHoja(go.transform, "HojaAvisoMancha", new Vector2(330f, 56f));
            tarjeta = hojaGo.GetComponent<RectTransform>();
            tarjeta.anchorMin = tarjeta.anchorMax = Vector2.zero;
            tarjeta.pivot = new Vector2(0.5f, 0.5f);
            hoja = hojaGo.GetComponent<UnityEngine.UI.Image>();
            hoja.raycastTarget = false;
            grupo = hojaGo.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
            grupo.interactable = false;

            etiqueta = EstiloPapelTinta.CrearTexto(hojaGo.transform, "TextoAvisoMancha", string.Empty, 22, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 48f);
            etiqueta.supportRichText = true;
            etiqueta.horizontalOverflow = HorizontalWrapMode.Wrap;
            etiqueta.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rtTxt = etiqueta.rectTransform;
            rtTxt.anchorMin = Vector2.zero;
            rtTxt.anchorMax = Vector2.one;
            rtTxt.offsetMin = new Vector2(18f, 4f);
            rtTxt.offsetMax = new Vector2(-18f, -4f);

            go.SetActive(false);
        }
    }
}
