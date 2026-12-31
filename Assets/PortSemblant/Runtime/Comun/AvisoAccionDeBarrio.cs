using System;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PortSemblant.Comun
{
    /// <summary>Datos de un aviso contextual de la línea de tinta en los barrios 2 a 5.</summary>
    public readonly struct DatosAvisoAccion
    {
        public readonly string ClaveVerboPrincipal;
        public readonly string ClaveVerboSecundario;
        public readonly Vector3 PuntoMundo;
        public readonly bool EnAlcance;
        public readonly float Distancia;
        public readonly bool SoloSecundario;

        public DatosAvisoAccion(
            string claveVerboPrincipal,
            Vector3 puntoMundo,
            bool enAlcance = true,
            float distancia = 1.5f,
            string claveVerboSecundario = null,
            bool soloSecundario = false)
        {
            ClaveVerboPrincipal = claveVerboPrincipal;
            ClaveVerboSecundario = claveVerboSecundario;
            PuntoMundo = puntoMundo;
            EnAlcance = enAlcance;
            Distancia = distancia;
            SoloSecundario = soloSecundario;
        }

        public bool EsValido =>
            !string.IsNullOrWhiteSpace(ClaveVerboPrincipal) ||
            !string.IsNullOrWhiteSpace(ClaveVerboSecundario);
    }

    /// <summary>
    /// Línea única de papel y tinta para los barrios 2 a 5 que muestra la acción contextual del botón
    /// de la línea con el control vigente (reasignable, teclado o mando), respetando contraste alto,
    /// letra muy grande, movimiento reducido, sin flechas y sin solaparse con el aviso de mancha ni
    /// con la tarjeta de objetivo.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class AvisoAccionDeBarrio : MonoBehaviour
    {
        Canvas lienzo;
        RectTransform rectTransformLienzo;
        RectTransform tarjeta;
        Image hoja;
        Text etiqueta;
        CanvasGroup grupo;
        readonly TextGenerator generadorTexto = new();

        AvisoCaminoDeTinta avisoMancha;
        ManchaDeTinta manchaFigura;
        Camera camaraActiva;
        Transform transformFigura;
        RectTransform rectTarjetaObjetivo;

        bool deseaMostrarse;
        bool visible;
        bool usaMando;
        string textoPlano = string.Empty;
        string textoRico = string.Empty;
        Vector3 puntoMundoObjetivo;
        float distanciaAccion;
        bool accionEnAlcance;
        bool teniaPosicion;
        Vector2 posPantallaSuave;

        bool cacheTextoValido;
        string cacheClavePrincipal;
        string cacheClaveSecundaria;
        bool cacheEnAlcance;
        bool cacheSoloSecundario;
        bool cacheUsaMando;
        IdiomaJuego cacheIdioma;
        int versionEstiloOControles;
        int cacheVersionEstiloOControles = -1;
        bool tamanoHojaSucio = true;
        int ultimoContrasteAplicado = -1;
        bool tienePosAnclada;
        Vector2 ultimaPosAnclada;

        public bool Visible => visible && lienzo && lienzo.gameObject.activeSelf;
        public string TextoActual => Visible ? textoPlano : string.Empty;
        public string TextoConFormato => Visible && etiqueta ? etiqueta.text : string.Empty;
        public RectTransform RectTarjeta => tarjeta;
        public Text ComponenteTexto => etiqueta;
        public bool UsaMando => usaMando;

        public void Configurar(AvisoCaminoDeTinta avisoCamino, ManchaDeTinta mancha, Transform figura)
        {
            avisoMancha = avisoCamino;
            manchaFigura = mancha;
            transformFigura = figura;
        }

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
            cacheTextoValido = false;
            tamanoHojaSucio = true;
            ultimoContrasteAplicado = -1;
            if (!lienzo) return;
            EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
            if (visible)
            {
                AjustarTamanoHoja();
                tamanoHojaSucio = false;
            }
        }

        public void Ocultar()
        {
            if (!deseaMostrarse && !visible && (!lienzo || !lienzo.gameObject.activeSelf)) return;
            deseaMostrarse = false;
            visible = false;
            teniaPosicion = false;
            tienePosAnclada = false;
            textoPlano = string.Empty;
            textoRico = string.Empty;
            cacheTextoValido = false;
            if (lienzo && lienzo.gameObject.activeSelf)
                lienzo.gameObject.SetActive(false);
        }

        public void MostrarAccion(AccionDeLinea accion, Vector3 puntoMundo, Camera cam, RectTransform tarjetaObjetivo,
            bool enAlcance = true, float distancia = 1.5f, string claveSecundaria = null)
        {
            string clavePrincipal = AprendizajeDeLinea.ClaveVerboDeAccion(accion);
            ActualizarContenido(
                new DatosAvisoAccion(clavePrincipal, puntoMundo, enAlcance, distancia, claveSecundaria),
                cam,
                tarjetaObjetivo);
        }

        public void ActualizarContenido(DatosAvisoAccion datos, Camera cam, RectTransform tarjetaObjetivo)
        {
            camaraActiva = cam;
            rectTarjetaObjetivo = tarjetaObjetivo;

            if (MedirAplicacion.EstaActivo || !cam || !datos.EsValido)
            {
                Ocultar();
                return;
            }

            AsegurarInterfaz();
            usaMando = EtiquetasDeGuia.DetectarMando(usaMando);

            IdiomaJuego idiomaActual = TextosDelJuego.IdiomaActual;
            bool cambioContenido = !cacheTextoValido
                || cacheUsaMando != usaMando
                || cacheEnAlcance != datos.EnAlcance
                || cacheSoloSecundario != datos.SoloSecundario
                || cacheIdioma != idiomaActual
                || cacheVersionEstiloOControles != versionEstiloOControles
                || !string.Equals(cacheClavePrincipal, datos.ClaveVerboPrincipal, StringComparison.Ordinal)
                || !string.Equals(cacheClaveSecundaria, datos.ClaveVerboSecundario, StringComparison.Ordinal);

            if (cambioContenido)
            {
                string teclaAccion = EtiquetasDeGuia.De(AccionControl.Encuadrar, usaMando);
                string teclaSec = EtiquetasDeGuia.De(AccionControl.SoltarDibujo, usaMando);
                string teclaAccionRica = EtiquetasDeGuia.Tecla(teclaAccion);
                string teclaSecRica = EtiquetasDeGuia.Tecla(teclaSec);

                bool tieneSec = !string.IsNullOrWhiteSpace(datos.ClaveVerboSecundario);
                string verboSec = tieneSec ? TextosDelJuego.Obtener(datos.ClaveVerboSecundario) : string.Empty;

                if (datos.SoloSecundario && tieneSec)
                {
                    textoPlano = TextosDelJuego.Formatear("mercado.accion.formato", teclaSec, verboSec);
                    textoRico = TextosDelJuego.Formatear("mercado.accion.formato", teclaSecRica, verboSec);
                }
                else if (datos.EnAlcance && !string.IsNullOrWhiteSpace(datos.ClaveVerboPrincipal))
                {
                    string verbo = TextosDelJuego.Obtener(datos.ClaveVerboPrincipal);
                    if (tieneSec)
                    {
                        textoPlano = TextosDelJuego.Formatear("mercado.accion.formato_doble", teclaAccion, verbo, teclaSec, verboSec);
                        textoRico = TextosDelJuego.Formatear("mercado.accion.formato_doble", teclaAccionRica, verbo, teclaSecRica, verboSec);
                    }
                    else
                    {
                        textoPlano = TextosDelJuego.Formatear("mercado.accion.formato", teclaAccion, verbo);
                        textoRico = TextosDelJuego.Formatear("mercado.accion.formato", teclaAccionRica, verbo);
                    }
                }
                else
                {
                    string acercarse = TextosDelJuego.Obtener("mercado.accion.acercarse");
                    if (tieneSec)
                    {
                        textoPlano = TextosDelJuego.Formatear("mercado.accion.formato_acercarse_soltar", acercarse, teclaSec, verboSec);
                        textoRico = TextosDelJuego.Formatear("mercado.accion.formato_acercarse_soltar", acercarse, teclaSecRica, verboSec);
                    }
                    else
                    {
                        textoPlano = acercarse;
                        textoRico = acercarse;
                    }
                }

                cacheTextoValido = true;
                cacheClavePrincipal = datos.ClaveVerboPrincipal;
                cacheClaveSecundaria = datos.ClaveVerboSecundario;
                cacheEnAlcance = datos.EnAlcance;
                cacheSoloSecundario = datos.SoloSecundario;
                cacheUsaMando = usaMando;
                cacheIdioma = idiomaActual;
                cacheVersionEstiloOControles = versionEstiloOControles;
                tamanoHojaSucio = true;
            }

            puntoMundoObjetivo = datos.PuntoMundo + Vector3.up * 0.68f;
            distanciaAccion = datos.Distancia;
            accionEnAlcance = datos.EnAlcance;
            deseaMostrarse = true;

            if (!visible || !Application.isPlaying)
            {
                if (!ResolverExclusividadConMancha()) return;
                AplicarTextoYPosicion(snap: !visible);
            }
        }

        void LateUpdate()
        {
            if (!deseaMostrarse || !lienzo || !camaraActiva) return;
            if (!ResolverExclusividadConMancha()) return;
            AplicarTextoYPosicion(snap: !visible);
        }

        bool ResolverExclusividadConMancha()
        {
            if (!avisoMancha || !avisoMancha.Visible) return true;

            bool ganaAccion = false;
            if (accionEnAlcance && manchaFigura && manchaFigura.CaminoCercano && transformFigura)
            {
                Vector3 posMancha = manchaFigura.CaminoCercano.PosicionAviso(manchaFigura.CercanoDesdeArriba);
                float dMancha = Vector2.Distance(
                    new Vector2(transformFigura.position.x, transformFigura.position.z),
                    new Vector2(posMancha.x, posMancha.z));
                ganaAccion = distanciaAccion + 0.15f < dMancha;
            }

            if (ganaAccion)
            {
                avisoMancha.Ocultar();
                return true;
            }

            visible = false;
            if (lienzo && lienzo.gameObject.activeSelf) lienzo.gameObject.SetActive(false);
            return false;
        }

        void AplicarTextoYPosicion(bool snap)
        {
            if (!lienzo || !camaraActiva || !etiqueta || !tarjeta) return;

            int contrasteInt = (int)OpcionesDelJuego.Contraste;
            if (contrasteInt != ultimoContrasteAplicado)
            {
                hoja.color = EstiloPapelTinta.PapelBase(OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto);
                ultimoContrasteAplicado = contrasteInt;
            }
            if (!string.Equals(etiqueta.text, textoRico, StringComparison.Ordinal))
            {
                etiqueta.text = textoRico;
                tamanoHojaSucio = true;
            }

            if (tamanoHojaSucio)
            {
                AjustarTamanoHoja();
                tamanoHojaSucio = false;
            }

            Vector3 punto = puntoMundoObjetivo;
            Vector3 vp = camaraActiva.WorldToViewportPoint(punto);
            if (vp.z <= 0.08f && transformFigura)
            {
                punto = transformFigura.position + Vector3.up * 2.15f;
                vp = camaraActiva.WorldToViewportPoint(punto);
            }
            if (vp.z <= 0.05f)
            {
                visible = false;
                if (lienzo.gameObject.activeSelf) lienzo.gameObject.SetActive(false);
                return;
            }

            Rect rectLienzo = rectTransformLienzo.rect;
            Vector2 deseada = new(vp.x * rectLienzo.width, vp.y * rectLienzo.height);
            Rect rectTarjeta = PosicionadorDeAvisoEnPantalla.RectanguloTarjetaObjetivo(rectTarjetaObjetivo, rectLienzo);
            PosicionadorDeAvisoEnPantalla.TryObtenerRectanguloCabeza(transformFigura, camaraActiva, rectLienzo, out Rect rectCabeza);
            Vector2 destino = PosicionadorDeAvisoEnPantalla.Resolver(
                deseada,
                tarjeta.sizeDelta,
                rectLienzo,
                rectTarjeta,
                rectCabeza,
                margenBorde: 22f);
            if (snap || !teniaPosicion || OpcionesDelJuego.ReducirMovimiento)
            {
                posPantallaSuave = destino;
                teniaPosicion = true;
            }
            else
            {
                posPantallaSuave = Vector2.Lerp(posPantallaSuave, destino, 1f - Mathf.Exp(-18f * Mathf.Min(Time.unscaledDeltaTime, 0.05f)));
            }

            if (!tienePosAnclada || (posPantallaSuave - ultimaPosAnclada).sqrMagnitude > 0.01f)
            {
                tarjeta.anchoredPosition = posPantallaSuave;
                ultimaPosAnclada = posPantallaSuave;
                tienePosAnclada = true;
            }
            visible = true;
            if (!lienzo.gameObject.activeSelf) lienzo.gameObject.SetActive(true);
            if (grupo.alpha != 1f) grupo.alpha = 1f;
        }

        void AjustarTamanoHoja()
        {
            if (!etiqueta || !tarjeta) return;

            float esc = OpcionesDelJuego.EscalaTexto;
            TextGenerationSettings ajAncho = etiqueta.GetGenerationSettings(new Vector2(2000f, 200f));
            ajAncho.richText = true;
            ajAncho.scaleFactor = 1f;
            float anchoTexto = generadorTexto.GetPreferredWidth(etiqueta.text, ajAncho);

            float anchoMin = Mathf.Round(190f * Mathf.Lerp(1f, esc, 0.45f));
            float anchoMax = Mathf.Round(Mathf.Min(1380f, 820f * Mathf.Lerp(1f, esc, 0.65f)));
            float ancho = Mathf.Clamp(Mathf.Ceil(anchoTexto) + 52f, anchoMin, anchoMax);

            TextGenerationSettings ajAlto = etiqueta.GetGenerationSettings(new Vector2(Mathf.Max(60f, ancho - 40f), 0f));
            ajAlto.richText = true;
            ajAlto.scaleFactor = 1f;
            float altoTexto = generadorTexto.GetPreferredHeight(etiqueta.text, ajAlto);
            float altoMin = Mathf.Round(58f * Mathf.Lerp(1f, esc, 0.55f));
            float alto = Mathf.Max(altoMin, Mathf.Ceil(altoTexto * 1.10f) + 30f);

            tarjeta.sizeDelta = new Vector2(ancho, alto);
        }

        void AsegurarInterfaz()
        {
            if (lienzo) return;
            var go = new GameObject("AvisoAccionDeBarrio");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            rectTransformLienzo = (RectTransform)lienzo.transform;
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 40;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject hojaGo = EstiloPapelTinta.CrearHoja(go.transform, "HojaAvisoAccionBarrio", new Vector2(330f, 56f));
            tarjeta = hojaGo.GetComponent<RectTransform>();
            tarjeta.anchorMin = tarjeta.anchorMax = Vector2.zero;
            tarjeta.pivot = new Vector2(0.5f, 0.5f);
            hoja = hojaGo.GetComponent<Image>();
            hoja.raycastTarget = false;
            grupo = hojaGo.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
            grupo.interactable = false;

            etiqueta = EstiloPapelTinta.CrearTexto(
                hojaGo.transform, "TextoAvisoAccionBarrio", string.Empty, 22,
                RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 48f);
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
