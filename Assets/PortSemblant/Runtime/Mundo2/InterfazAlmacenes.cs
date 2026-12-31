using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.UI;

namespace PortSemblant.Mundo2
{
    /// <summary>
    /// Interfaz ligera en papel y tinta del barrio Almacenes:
    /// - Aviso de acción único abajo al centro (nunca sobre la cabeza de círculo abierto de la figura).
    /// - Barra limpia de humedad de la tinta al beber una mancha.
    /// - Nota breve de reacción o escena de error, adaptable a Contraste Alto, Letra Muy Grande y tres idiomas.
    /// </summary>
    public sealed class InterfazAlmacenes : MonoBehaviour
    {
        Canvas lienzo;
        GameObject panelAviso;
        RectTransform rectAviso;
        Image fondoAviso;
        Text textoAviso;

        GameObject panelHumedad;
        Image fondoHumedad;
        Image rellenoHumedad;

        GameObject panelNota;
        RectTransform rectNota;
        Image fondoNota;
        Text textoNota;

        string claveNotaActual = string.Empty;
        string textoNotaFijo = string.Empty;
        float tiempoRestanteNota;
        bool usaMando;

        public bool AvisoVisible => panelAviso && panelAviso.activeSelf;
        public bool NotaVisible => panelNota && panelNota.activeSelf;
        public bool HumedadVisible => panelHumedad && panelHumedad.activeSelf;
        public string TextoAvisoActual => textoAviso && AvisoVisible ? textoAviso.text : string.Empty;
        public string TextoNotaActual => textoNota && NotaVisible ? textoNota.text : string.Empty;
        public RectTransform RectAviso => rectAviso;
        public RectTransform RectNota => rectNota;
        public RectTransform RectHumedad => panelHumedad ? panelHumedad.GetComponent<RectTransform>() : null;

        public void AsegurarConstruida()
        {
            if (lienzo) return;

            var go = new GameObject("InterfazAlmacenes");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 40;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            // 1. Aviso de acción abajo al centro (despejado de la cabeza de la figura y de la tarjeta superior izquierda).
            panelAviso = EstiloPapelTinta.CrearHoja(go.transform, "AvisoAccionAlmacenes", new Vector2(360f, 58f));
            rectAviso = panelAviso.GetComponent<RectTransform>();
            rectAviso.anchorMin = rectAviso.anchorMax = rectAviso.pivot = new Vector2(0.5f, 0f);
            rectAviso.anchoredPosition = new Vector2(0f, 36f);
            fondoAviso = panelAviso.GetComponent<Image>();
            fondoAviso.raycastTarget = false;

            var hl = panelAviso.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(24, 24, 12, 12);
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            var fitterAviso = panelAviso.AddComponent<ContentSizeFitter>();
            fitterAviso.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitterAviso.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            textoAviso = CrearTexto(panelAviso.transform, "TextoAvisoAlmacenes", 24, RolTexto.Cuerpo, FontStyle.Bold, TextAnchor.MiddleCenter);
            panelAviso.SetActive(false);

            // 2. Indicador limpio de humedad de la línea justo encima del aviso inferior.
            panelHumedad = new GameObject("BarraHumedadAlmacenes");
            panelHumedad.transform.SetParent(go.transform, false);
            var rtHum = panelHumedad.AddComponent<RectTransform>();
            rtHum.anchorMin = rtHum.anchorMax = rtHum.pivot = new Vector2(0.5f, 0f);
            rtHum.anchoredPosition = new Vector2(0f, 108f);
            rtHum.sizeDelta = new Vector2(260f, 14f);
            fondoHumedad = panelHumedad.AddComponent<Image>();
            fondoHumedad.color = new Color(0.10f, 0.10f, 0.12f, 0.45f);
            fondoHumedad.raycastTarget = false;

            var relGo = new GameObject("RellenoHumedad");
            relGo.transform.SetParent(panelHumedad.transform, false);
            var rtRel = relGo.AddComponent<RectTransform>();
            rtRel.anchorMin = new Vector2(0f, 0f);
            rtRel.anchorMax = new Vector2(1f, 1f);
            rtRel.offsetMin = new Vector2(2f, 2f);
            rtRel.offsetMax = new Vector2(-2f, -2f);
            rellenoHumedad = relGo.AddComponent<Image>();
            rellenoHumedad.type = Image.Type.Filled;
            rellenoHumedad.fillMethod = Image.FillMethod.Horizontal;
            rellenoHumedad.raycastTarget = false;
            panelHumedad.SetActive(false);

            // 3. Nota breve de escena de error o respuesta del barrio (abajo-izquierda/centro despejado, nunca tapa tarjeta ni cabeza).
            panelNota = EstiloPapelTinta.CrearHoja(go.transform, "NotaEscenaAlmacenes", new Vector2(560f, 84f));
            rectNota = panelNota.GetComponent<RectTransform>();
            rectNota.anchorMin = rectNota.anchorMax = rectNota.pivot = new Vector2(0.5f, 0f);
            rectNota.anchoredPosition = new Vector2(0f, 134f);
            fondoNota = panelNota.GetComponent<Image>();
            fondoNota.raycastTarget = false;

            var vl = panelNota.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(24, 24, 14, 14);
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            var fitterNota = panelNota.AddComponent<ContentSizeFitter>();
            fitterNota.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitterNota.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            textoNota = CrearTexto(panelNota.transform, "TextoNotaAlmacenes", 24, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter);
            panelNota.SetActive(false);

            OpcionesDelJuego.AlCambiar += RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;
            RefrescarEstilo();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
        }

        public void MostrarNota(string clave, float duracionSegundos = 4.2f, params object[] args)
        {
            AsegurarConstruida();
            claveNotaActual = clave ?? string.Empty;
            textoNotaFijo = args is { Length: > 0 }
                ? TextosRespaldoAlmacenes.Formatear(claveNotaActual, args)
                : TextosRespaldoAlmacenes.Obtener(claveNotaActual);
            tiempoRestanteNota = Mathf.Max(0.5f, duracionSegundos);
            if (textoNota) textoNota.text = textoNotaFijo;
            if (panelNota)
            {
                panelNota.SetActive(!string.IsNullOrEmpty(textoNotaFijo));
                LayoutRebuilder.ForceRebuildLayoutImmediate(rectNota);
            }
        }

        public void OcultarTodo()
        {
            if (panelAviso) panelAviso.SetActive(false);
            if (panelHumedad) panelHumedad.SetActive(false);
            if (panelNota) panelNota.SetActive(false);
            tiempoRestanteNota = 0f;
        }

        string ultimaClaveAviso;
        string ultimaTeclaAviso;
        IdiomaJuego ultimoIdiomaAviso;
        bool ultimoUsaMandoAviso;
        bool avisoTextoValido;
        TipoRastroAlmacenes ultimoRastroColor;
        bool ultimoAltoContrasteColor;
        bool colorHumedadValido;

        public void Actualizar(
            float dt,
            bool ocultarPorMenu,
            AccionEvaluadaAlmacenes accion,
            LogicaSecadoYSeguimiento seguimiento)
        {
            AsegurarConstruida();
            if (ocultarPorMenu)
            {
                if (panelAviso && panelAviso.activeSelf) panelAviso.SetActive(false);
                if (panelHumedad && panelHumedad.activeSelf) panelHumedad.SetActive(false);
                if (panelNota && panelNota.activeSelf) panelNota.SetActive(false);
                return;
            }

            usaMando = EtiquetasDeGuia.DetectarMando(usaMando);

            // Aviso de acción única con el control real reasignable.
            bool mostrarAccion = accion.EsValida && !string.IsNullOrEmpty(accion.ClaveAviso);
            if (panelAviso && panelAviso.activeSelf != mostrarAccion) panelAviso.SetActive(mostrarAccion);
            if (mostrarAccion && textoAviso)
            {
                string tecla = EtiquetasDeGuia.Tecla(EtiquetasDeGuia.De(AccionControl.Encuadrar, usaMando));
                IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
                if (!avisoTextoValido ||
                    ultimoUsaMandoAviso != usaMando ||
                    ultimoIdiomaAviso != idioma ||
                    !string.Equals(ultimaClaveAviso, accion.ClaveAviso, System.StringComparison.Ordinal) ||
                    !string.Equals(ultimaTeclaAviso, tecla, System.StringComparison.Ordinal))
                {
                    avisoTextoValido = true;
                    ultimoUsaMandoAviso = usaMando;
                    ultimoIdiomaAviso = idioma;
                    ultimaClaveAviso = accion.ClaveAviso;
                    ultimaTeclaAviso = tecla;
                    string verbo = TextosRespaldoAlmacenes.Obtener(accion.ClaveAviso);
                    textoAviso.text = $"{tecla} · {verbo}";
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rectAviso);
                }
            }

            // Barra de humedad del tinte en la línea.
            bool mojada = seguimiento != null && seguimiento.EstaMojada;
            if (panelHumedad && panelHumedad.activeSelf != mojada) panelHumedad.SetActive(mojada);
            if (mojada && rellenoHumedad)
            {
                rellenoHumedad.fillAmount = seguimiento.HumedadNormalizada;
                bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
                if (!colorHumedadValido || ultimoRastroColor != seguimiento.RastroActivo || ultimoAltoContrasteColor != alto)
                {
                    colorHumedadValido = true;
                    ultimoRastroColor = seguimiento.RastroActivo;
                    ultimoAltoContrasteColor = alto;
                    Color col = DatosRastroAlmacenes.ColorDeRastro(seguimiento.RastroActivo);
                    rellenoHumedad.color = alto ? Color.Lerp(col, Color.black, 0.35f) : col;
                }
            }

            // Nota breve de escena/error.
            if (tiempoRestanteNota > 0f)
            {
                tiempoRestanteNota = Mathf.Max(0f, tiempoRestanteNota - dt);
                bool mostrarNota = tiempoRestanteNota > 0f && !string.IsNullOrEmpty(textoNotaFijo);
                if (panelNota && panelNota.activeSelf != mostrarNota) panelNota.SetActive(mostrarNota);
            }
            else if (panelNota && panelNota.activeSelf)
            {
                panelNota.SetActive(false);
            }
        }

        void AlCambiarIdioma(IdiomaJuego _)
        {
            avisoTextoValido = false;
            RefrescarEstilo();
        }

        void RefrescarEstilo()
        {
            if (!lienzo) return;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            float escala = OpcionesDelJuego.EscalaTexto;
            if (fondoAviso) fondoAviso.color = EstiloPapelTinta.PapelBase(alto);
            if (fondoNota) fondoNota.color = EstiloPapelTinta.PapelBase(alto);
            if (fondoHumedad) fondoHumedad.color = alto ? new Color(0.05f, 0.05f, 0.07f, 0.88f) : new Color(0.10f, 0.10f, 0.12f, 0.45f);
            if (rectNota)
            {
                float ancho = Mathf.Clamp(560f * Mathf.Lerp(1f, escala, 0.55f), 540f, 960f);
                rectNota.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ancho);
                float yNota = escala > 1.25f ? 168f : (escala > 1.05f ? 150f : 134f);
                rectNota.anchoredPosition = new Vector2(0f, yNota);
            }
            if (panelHumedad)
            {
                RectTransform rtHum = panelHumedad.GetComponent<RectTransform>();
                if (rtHum)
                    rtHum.anchoredPosition = new Vector2(0f, escala > 1.25f ? 136f : (escala > 1.05f ? 120f : 108f));
            }
            EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
            if (!string.IsNullOrEmpty(claveNotaActual) && tiempoRestanteNota > 0f && textoNota)
            {
                textoNotaFijo = TextosRespaldoAlmacenes.Obtener(claveNotaActual);
                textoNota.text = textoNotaFijo;
                LayoutRebuilder.ForceRebuildLayoutImmediate(rectNota);
            }
        }

        static Text CrearTexto(Transform padre, string nombre, int tamBase, RolTexto rol, FontStyle estilo, TextAnchor alin)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<RectTransform>();
            var t = go.AddComponent<Text>();
            t.font = EstiloPapelTinta.Fuente;
            t.fontStyle = estilo;
            t.alignment = alin;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            go.AddComponent<TextoAdaptable>().Configurar(t, tamBase, rol, colorPropio: false, altoBase: 0f);
            return t;
        }
    }
}
