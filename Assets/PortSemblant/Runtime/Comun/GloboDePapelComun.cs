using System;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.UI;

namespace PortSemblant.Comun
{
    /// <summary>
    /// Globo único de papel y tinta reutilizable en los barrios 2 a 5 para respuestas de habitantes,
    /// escenas de error comprensibles y comentarios de ayuda progresiva.
    /// Garantiza letra adaptable (>= 24 px), contraste alto, sin flechas, dentro de pantalla y sin tapar
    /// la tarjeta de objetivo.
    /// </summary>
    public sealed class GloboDePapelComun : MonoBehaviour
    {
        public const int MaximoRenglones = 3;
        const float MargenBorde = 24f;

        readonly TextGenerator generadorTexto = new();
        Canvas lienzo;
        RectTransform rectTransformLienzo;
        RectTransform rectGlobo;
        Image imagenHoja;
        Text textoGlobo;
        CanvasGroup grupo;

        Transform ancla;
        Transform transformFigura;
        Vector3 desplazamientoMundo;
        string claveActiva;
        string textoDirecto;
        float tiempoRestante;
        bool activo;
        bool tienePosicionSuave;
        Vector2 posSuave;
        bool tienePosAnclada;
        Vector2 ultimaPosAnclada;
        float ultimoAlpha = -1f;

        public bool Activo => activo;
        public bool Visible => activo && lienzo && lienzo.gameObject.activeSelf;
        public string TextoActual => Visible && textoGlobo ? textoGlobo.text : string.Empty;
        public RectTransform RectGlobo => rectGlobo;
        public Text ComponenteTexto => textoGlobo;
        public int TamanoFuenteActual => textoGlobo ? textoGlobo.fontSize : 0;

        public void ConfigurarFigura(Transform figura) => transformFigura = figura;

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiar += RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            Ocultar();
        }

        void AlCambiarIdioma(IdiomaJuego _) => RefrescarTextoYEstilo();

        void RefrescarEstilo() => RefrescarTextoYEstilo();

        /// <summary>Muestra un texto traducido por clave anclado sobre un punto o habitante.</summary>
        public void Mostrar(string claveTexto, Transform objetivo, Vector3 desplazamiento, float duracion = 3.6f)
        {
            if (string.IsNullOrWhiteSpace(claveTexto))
            {
                Ocultar();
                return;
            }
            AsegurarInterfaz();
            claveActiva = claveTexto;
            textoDirecto = null;
            ancla = objetivo;
            desplazamientoMundo = desplazamiento;
            tiempoRestante = Mathf.Max(0.4f, duracion);
            activo = true;
            tienePosicionSuave = false;
            RefrescarTextoYEstilo();
        }

        /// <summary>Muestra un texto ya formateado (por ejemplo, con controles vigentes) anclado al mundo.</summary>
        public void MostrarFormateado(string textoYaFormateado, Transform objetivo, Vector3 desplazamiento, float duracion = 3.6f)
        {
            if (string.IsNullOrWhiteSpace(textoYaFormateado))
            {
                Ocultar();
                return;
            }
            AsegurarInterfaz();
            claveActiva = null;
            textoDirecto = textoYaFormateado;
            ancla = objetivo;
            desplazamientoMundo = desplazamiento;
            tiempoRestante = Mathf.Max(0.4f, duracion);
            activo = true;
            tienePosicionSuave = false;
            RefrescarTextoYEstilo();
        }

        public void Ocultar()
        {
            if (!activo && (!lienzo || !lienzo.gameObject.activeSelf)) return;
            activo = false;
            tiempoRestante = 0f;
            claveActiva = null;
            textoDirecto = null;
            ancla = null;
            tienePosicionSuave = false;
            tienePosAnclada = false;
            ultimoAlpha = -1f;
            if (lienzo && lienzo.gameObject.activeSelf)
                lienzo.gameObject.SetActive(false);
        }

        public void Actualizar(float dt, Camera cam, bool bloqueado, RectTransform rectTarjetaObjetivo, Transform figura = null)
        {
            if (figura) transformFigura = figura;
            if (!activo) return;
            if (bloqueado || MedirAplicacion.EstaActivo || !cam || !lienzo)
            {
                if (lienzo && lienzo.gameObject.activeSelf)
                    lienzo.gameObject.SetActive(false);
                return;
            }

            tiempoRestante -= Mathf.Max(0f, dt);
            if (tiempoRestante <= 0f)
            {
                Ocultar();
                return;
            }

            Vector3 puntoMundo = ancla ? ancla.position + desplazamientoMundo : desplazamientoMundo;
            Vector3 vp = cam.WorldToViewportPoint(puntoMundo);
            if (vp.z <= 0.05f)
            {
                if (lienzo.gameObject.activeSelf) lienzo.gameObject.SetActive(false);
                return;
            }

            if (!lienzo.gameObject.activeSelf)
                lienzo.gameObject.SetActive(true);

            Rect rectLienzo = rectTransformLienzo.rect;
            Vector2 tam = rectGlobo.sizeDelta;
            Vector2 deseada = new(vp.x * rectLienzo.width, vp.y * rectLienzo.height);
            Rect rectTarjeta = PosicionadorDeAvisoEnPantalla.RectanguloTarjetaObjetivo(rectTarjetaObjetivo, rectLienzo);
            PosicionadorDeAvisoEnPantalla.TryObtenerRectanguloCabeza(transformFigura, cam, rectLienzo, out Rect rectCabeza);
            Vector2 destino = PosicionadorDeAvisoEnPantalla.Resolver(
                deseada,
                tam,
                rectLienzo,
                rectTarjeta,
                rectCabeza,
                MargenBorde);
            if (!tienePosicionSuave || OpcionesDelJuego.ReducirMovimiento)
            {
                posSuave = destino;
                tienePosicionSuave = true;
            }
            else
            {
                posSuave = Vector2.Lerp(posSuave, destino, 1f - Mathf.Exp(-14f * Mathf.Clamp(dt, 0.001f, 0.05f)));
            }

            if (!tienePosAnclada || (posSuave - ultimaPosAnclada).sqrMagnitude > 0.01f)
            {
                rectGlobo.anchoredPosition = posSuave;
                ultimaPosAnclada = posSuave;
                tienePosAnclada = true;
            }
            if (grupo)
            {
                float salida = tiempoRestante < 0.35f ? Mathf.Clamp01(tiempoRestante / 0.35f) : 1f;
                float alpha = OpcionesDelJuego.ReducirMovimiento ? 1f : salida;
                if (Mathf.Abs(alpha - ultimoAlpha) > 0.002f)
                {
                    grupo.alpha = alpha;
                    ultimoAlpha = alpha;
                }
            }
        }

        void RefrescarTextoYEstilo()
        {
            if (!lienzo || !textoGlobo || !rectGlobo) return;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            float esc = OpcionesDelJuego.EscalaTexto;

            if (imagenHoja) imagenHoja.color = EstiloPapelTinta.PapelBase(alto);
            string contenido = !string.IsNullOrEmpty(claveActiva)
                ? TextosDelJuego.Obtener(claveActiva)
                : (textoDirecto ?? string.Empty);
            textoGlobo.text = contenido;

            EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);

            const float rellenoHorizontal = 56f;
            const float rellenoVertical = 44f;

            // Mide siempre en unidades de referencia del lienzo (scaleFactor = 1) para que el tamaño
            // del papel nunca se encoja cuando el lienzo está inactivo o la ventana escala por debajo de 1600x900.
            float anchoMax = Mathf.Clamp(Mathf.Round(560f * Mathf.Lerp(1f, esc, 0.65f)), 480f, 800f);
            float anchoMin = Mathf.Round(220f * Mathf.Lerp(1f, esc, 0.45f));
            TextGenerationSettings ajAncho = textoGlobo.GetGenerationSettings(new Vector2(anchoMax - rellenoHorizontal, 0f));
            ajAncho.richText = true;
            ajAncho.scaleFactor = 1f;
            float prefW = generadorTexto.GetPreferredWidth(contenido, ajAncho);
            float ancho = Mathf.Clamp(Mathf.Ceil(prefW) + rellenoHorizontal + 8f, anchoMin, anchoMax);

            TextGenerationSettings ajAlto = textoGlobo.GetGenerationSettings(new Vector2(Mathf.Max(80f, ancho - rellenoHorizontal), 0f));
            ajAlto.richText = true;
            ajAlto.scaleFactor = 1f;
            float prefH = generadorTexto.GetPreferredHeight(contenido, ajAlto);
            float altoMin = Mathf.Round(72f * Mathf.Lerp(1f, esc, 0.55f));
            // Holgura extra para los bordes rasgados de SpriteHojaPapel (~12 px por lado) y textos de 3 líneas.
            float altoHoja = Mathf.Max(altoMin, Mathf.Ceil(prefH * 1.15f) + rellenoVertical);

            rectGlobo.sizeDelta = new Vector2(ancho, altoHoja);
        }

        void AsegurarInterfaz()
        {
            if (lienzo) return;

            var go = new GameObject("GloboDePapelComun");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            rectTransformLienzo = (RectTransform)lienzo.transform;
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 39;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject hojaGo = EstiloPapelTinta.CrearHoja(go.transform, "HojaGloboComun", new Vector2(360f, 76f));
            rectGlobo = hojaGo.GetComponent<RectTransform>();
            rectGlobo.anchorMin = rectGlobo.anchorMax = Vector2.zero;
            rectGlobo.pivot = new Vector2(0.5f, 0.5f);
            imagenHoja = hojaGo.GetComponent<Image>();
            imagenHoja.raycastTarget = false;

            grupo = hojaGo.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
            grupo.interactable = false;

            textoGlobo = EstiloPapelTinta.CrearTexto(
                hojaGo.transform, "TextoGloboComun", string.Empty, 24,
                RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 48f);
            textoGlobo.supportRichText = true;
            textoGlobo.horizontalOverflow = HorizontalWrapMode.Wrap;
            textoGlobo.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rtTxt = textoGlobo.rectTransform;
            rtTxt.anchorMin = Vector2.zero;
            rtTxt.anchorMax = Vector2.one;
            rtTxt.offsetMin = new Vector2(28f, 18f);
            rtTxt.offsetMax = new Vector2(-28f, -18f);

            go.SetActive(false);
        }
    }
}
