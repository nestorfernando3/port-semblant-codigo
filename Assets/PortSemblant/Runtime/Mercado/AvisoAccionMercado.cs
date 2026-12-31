using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Línea única de papel y tinta con el mismo estilo que <see cref="AvisoCaminoDeTinta"/>.
    /// Muestra exactamente la acción calculada en <see cref="AccionSenalada"/> con el control real asignado
    /// (y la acción de soltar mientras se lleva una hoja), sin superponerse jamás con el aviso de mancha ni
    /// con la tarjeta de objetivo.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class AvisoAccionMercado : MonoBehaviour
    {
        Canvas lienzo;
        RectTransform tarjeta;
        UnityEngine.UI.Image hoja;
        UnityEngine.UI.Text etiqueta;
        CanvasGroup grupo;

        AvisoCaminoDeTinta avisoMancha;
        ManchaDeTinta manchaFigura;
        Camera camaraActiva;
        Transform transformFigura;
        RectTransform rectTarjetaObjetivo;

        readonly TextGenerator generadorTexto = new();

        bool deseaMostrarse;
        bool visible;
        bool usaMando;
        string textoPlano = string.Empty;
        string textoRico = string.Empty;
        Vector3 puntoMundoObjetivo;
        float distanciaAccion;
        bool accionEnAlcance;
        TipoAccionMercado tipoActual;
        bool teniaPosicion;
        Vector2 posPantallaSuave;

        // Caché de contenido formateado y tamaño para 0 B de GC por fotograma en estado estable.
        bool contenidoCacheValido;
        bool cacheLlevaDibujo;
        bool cacheSoloSoltar;
        bool cacheUsaMando;
        bool cacheAccionValida;
        bool cacheAccionEnAlcance;
        TipoAccionMercado cacheAccionTipo;
        string cacheClaveVerbo = string.Empty;
        IdiomaJuego cacheIdioma;
        ContrasteDeTinta cacheContraste;
        float cacheEscalaTexto;
        int versionEstiloOControles;
        int cacheVersionEstiloOControles = -1;
        bool tamanoHojaSucio = true;

        public bool Visible => visible && lienzo && lienzo.gameObject.activeSelf;
        public string TextoActual => Visible ? textoPlano : string.Empty;
        public string TextoConFormato => Visible && etiqueta ? etiqueta.text : string.Empty;
        public RectTransform RectTarjeta => tarjeta;
        public UnityEngine.UI.Text ComponenteTexto => etiqueta;
        public bool UsaMando => usaMando;

        public void Configurar(AvisoCaminoDeTinta avisoCamino, ManchaDeTinta mancha, Transform figura)
        {
            avisoMancha = avisoCamino;
            manchaFigura = mancha;
            transformFigura = figura;
        }

        public void NotificarDispositivo(InputDevice dispositivo)
        {
            if (dispositivo is Gamepad) usaMando = true;
            else if (dispositivo is Keyboard or Mouse) usaMando = false;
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
            contenidoCacheValido = false;
            tamanoHojaSucio = true;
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
            deseaMostrarse = false;
            visible = false;
            teniaPosicion = false;
            contenidoCacheValido = false;
            tamanoHojaSucio = true;
            textoPlano = string.Empty;
            textoRico = string.Empty;
            if (lienzo && lienzo.gameObject.activeSelf)
                lienzo.gameObject.SetActive(false);
        }

        public void ActualizarContenido(
            AccionSenalada accion,
            bool llevaDibujo,
            bool soloConTeclaSoltar,
            Camera cam,
            RectTransform tarjetaObjetivo)
        {
            camaraActiva = cam;
            rectTarjetaObjetivo = tarjetaObjetivo;

            if (MedirAplicacion.EstaActivo || !cam || (!accion.EsValida && !llevaDibujo))
            {
                Ocultar();
                return;
            }

            AsegurarInterfaz();
            usaMando = DetectarDispositivoMando(usaMando);

            IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
            ContrasteDeTinta contraste = OpcionesDelJuego.Contraste;
            float escala = OpcionesDelJuego.EscalaTexto;

            bool cambioTexto = !contenidoCacheValido ||
                               cacheLlevaDibujo != llevaDibujo ||
                               cacheSoloSoltar != soloConTeclaSoltar ||
                               cacheUsaMando != usaMando ||
                               cacheAccionValida != accion.EsValida ||
                               cacheAccionEnAlcance != accion.EnAlcance ||
                               cacheAccionTipo != accion.Tipo ||
                               !string.Equals(cacheClaveVerbo, accion.ClaveVerbo, System.StringComparison.Ordinal) ||
                               cacheIdioma != idioma ||
                               cacheContraste != contraste ||
                               !Mathf.Approximately(cacheEscalaTexto, escala) ||
                               cacheVersionEstiloOControles != versionEstiloOControles;

            if (cambioTexto)
            {
                string teclaAccion = EtiquetasDeGuia.De(AccionControl.Encuadrar, usaMando);
                string teclaSoltar = EtiquetasDeGuia.De(AccionControl.SoltarDibujo, usaMando);
                string teclaAccionRica = EtiquetasDeGuia.Tecla(teclaAccion);
                string teclaSoltarRica = EtiquetasDeGuia.Tecla(teclaSoltar);
                string verboSoltar = TextosDelJuego.Obtener("mercado.accion.soltar");

                if (llevaDibujo)
                {
                    if (accion.EsValida && !soloConTeclaSoltar && accion.Tipo != TipoAccionMercado.SoltarDibujo)
                    {
                        if (accion.EnAlcance)
                        {
                            string verbo = TextosDelJuego.Obtener(accion.ClaveVerbo);
                            textoPlano = TextosDelJuego.Formatear("mercado.accion.formato_doble", teclaAccion, verbo, teclaSoltar, verboSoltar);
                            textoRico = TextosDelJuego.Formatear("mercado.accion.formato_doble", teclaAccionRica, verbo, teclaSoltarRica, verboSoltar);
                        }
                        else
                        {
                            string acercarse = TextosDelJuego.Obtener("mercado.accion.acercarse");
                            textoPlano = TextosDelJuego.Formatear("mercado.accion.formato_acercarse_soltar", acercarse, teclaSoltar, verboSoltar);
                            textoRico = TextosDelJuego.Formatear("mercado.accion.formato_acercarse_soltar", acercarse, teclaSoltarRica, verboSoltar);
                        }
                    }
                    else
                    {
                        textoPlano = TextosDelJuego.Formatear("mercado.accion.formato", teclaSoltar, verboSoltar);
                        textoRico = TextosDelJuego.Formatear("mercado.accion.formato", teclaSoltarRica, verboSoltar);
                    }
                }
                else if (accion.EnAlcance)
                {
                    string verbo = TextosDelJuego.Obtener(accion.ClaveVerbo);
                    textoPlano = TextosDelJuego.Formatear("mercado.accion.formato", teclaAccion, verbo);
                    textoRico = TextosDelJuego.Formatear("mercado.accion.formato", teclaAccionRica, verbo);
                }
                else
                {
                    string acercarse = TextosDelJuego.Obtener("mercado.accion.acercarse");
                    textoPlano = acercarse;
                    textoRico = acercarse;
                }

                contenidoCacheValido = true;
                cacheLlevaDibujo = llevaDibujo;
                cacheSoloSoltar = soloConTeclaSoltar;
                cacheUsaMando = usaMando;
                cacheAccionValida = accion.EsValida;
                cacheAccionEnAlcance = accion.EnAlcance;
                cacheAccionTipo = accion.Tipo;
                cacheClaveVerbo = accion.ClaveVerbo ?? string.Empty;
                cacheIdioma = idioma;
                cacheContraste = contraste;
                cacheEscalaTexto = escala;
                cacheVersionEstiloOControles = versionEstiloOControles;
                tamanoHojaSucio = true;
            }

            if (llevaDibujo && (!accion.EsValida || soloConTeclaSoltar || accion.Tipo == TipoAccionMercado.SoltarDibujo))
            {
                puntoMundoObjetivo = transformFigura
                    ? transformFigura.position + Vector3.up * 2.18f
                    : accion.Punto + Vector3.up * 0.55f;
            }
            else
            {
                puntoMundoObjetivo = PuntoVisualDeAviso(accion);
            }

            distanciaAccion = accion.EsValida ? accion.Distancia : 99f;
            accionEnAlcance = accion.EsValida && accion.EnAlcance;
            tipoActual = accion.Tipo;
            deseaMostrarse = true;

            if (!ResolverExclusividadConMancha())
                return;

            AplicarTextoYPosicion(snap: !visible);
            fotogramaAplicado = Time.frameCount;
            ultimoAvisoManchaVisible = avisoMancha && avisoMancha.Visible;
            if (camaraActiva)
            {
                ultimaCamPosAviso = camaraActiva.transform.position;
                ultimaCamRotAviso = camaraActiva.transform.rotation;
            }
        }

        int fotogramaAplicado = -1;
        bool ultimoAvisoManchaVisible;
        Vector3 ultimaCamPosAviso;
        Quaternion ultimaCamRotAviso;

        void LateUpdate()
        {
            if (!deseaMostrarse || !lienzo || !camaraActiva) return;
            bool manchaVis = avisoMancha && avisoMancha.Visible;
            if (fotogramaAplicado == Time.frameCount &&
                visible &&
                manchaVis == ultimoAvisoManchaVisible &&
                camaraActiva.transform.position == ultimaCamPosAviso &&
                camaraActiva.transform.rotation == ultimaCamRotAviso)
                return;
            if (!ResolverExclusividadConMancha()) return;
            AplicarTextoYPosicion(snap: !visible);
        }

        bool ResolverExclusividadConMancha()
        {
            // Nunca dos avisos a la vez: aviso de mancha y aviso de acción no se superponen jamás.
            if (!avisoMancha || !avisoMancha.Visible) return true;

            bool ganaAccion = false;
            if (accionEnAlcance && tipoActual != TipoAccionMercado.SoltarDibujo &&
                manchaFigura && manchaFigura.CaminoCercano && transformFigura)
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

            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            hoja.color = EstiloPapelTinta.PapelBase(alto);
            if (!string.Equals(etiqueta.text, textoRico, System.StringComparison.Ordinal))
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

            Rect rectLienzo = ((RectTransform)lienzo.transform).rect;
            float mitadW = tarjeta.sizeDelta.x * 0.5f + 22f;
            float mitadH = tarjeta.sizeDelta.y * 0.5f + 22f;
            float x = Mathf.Clamp(vp.x * rectLienzo.width, mitadW, Mathf.Max(mitadW, rectLienzo.width - mitadW));
            float y = Mathf.Clamp(vp.y * rectLienzo.height, mitadH, Mathf.Max(mitadH, rectLienzo.height - mitadH));

            Vector2 destino = EvitarSuperposicionConTarjeta(new Vector2(x, y), tarjeta.sizeDelta, rectLienzo);
            if (snap || !teniaPosicion || OpcionesDelJuego.ReducirMovimiento)
            {
                posPantallaSuave = destino;
                teniaPosicion = true;
            }
            else
            {
                posPantallaSuave = Vector2.Lerp(posPantallaSuave, destino, 1f - Mathf.Exp(-18f * Mathf.Min(Time.unscaledDeltaTime, 0.05f)));
            }

            tarjeta.anchoredPosition = posPantallaSuave;
            visible = true;
            if (!lienzo.gameObject.activeSelf) lienzo.gameObject.SetActive(true);
            grupo.alpha = 1f;
        }

        void AjustarTamanoHoja()
        {
            if (!etiqueta || !tarjeta) return;

            float esc = OpcionesDelJuego.EscalaTexto;
            TextGenerationSettings ajAncho = etiqueta.GetGenerationSettings(new Vector2(2000f, 200f));
            ajAncho.richText = true;
            float anchoTexto = generadorTexto.GetPreferredWidth(etiqueta.text, ajAncho) / Mathf.Max(1f, etiqueta.pixelsPerUnit);

            float anchoMin = Mathf.Round(190f * Mathf.Lerp(1f, esc, 0.45f));
            float anchoMax = Mathf.Round(Mathf.Min(1380f, 820f * Mathf.Lerp(1f, esc, 0.65f)));
            float ancho = Mathf.Clamp(Mathf.Ceil(anchoTexto) + 46f, anchoMin, anchoMax);

            TextGenerationSettings ajAlto = etiqueta.GetGenerationSettings(new Vector2(Mathf.Max(60f, ancho - 36f), 0f));
            ajAlto.richText = true;
            float altoTexto = generadorTexto.GetPreferredHeight(etiqueta.text, ajAlto) / Mathf.Max(1f, etiqueta.pixelsPerUnit);
            float altoMin = Mathf.Round(56f * Mathf.Lerp(1f, esc, 0.55f));
            float alto = Mathf.Max(altoMin, Mathf.Ceil(altoTexto) + 18f);

            tarjeta.sizeDelta = new Vector2(ancho, alto);
        }

        Vector2 EvitarSuperposicionConTarjeta(Vector2 pos, Vector2 tam, Rect rectLienzo)
        {
            if (!rectTarjetaObjetivo || !rectTarjetaObjetivo.gameObject.activeInHierarchy)
                return pos;

            // La tarjeta de objetivo vive arriba a la izquierda; si el aviso cae encima, lo baja justo debajo.
            float anchoObj = rectTarjetaObjetivo.rect.width + 36f;
            float altoObj = rectTarjetaObjetivo.rect.height + 34f;
            float limIzq = pos.x - tam.x * 0.5f;
            float limArriba = pos.y + tam.y * 0.5f;
            float fondoObj = rectLienzo.height - altoObj;

            if (limIzq < anchoObj && limArriba > fondoObj)
            {
                float nuevoY = fondoObj - tam.y * 0.5f - 12f;
                pos.y = Mathf.Max(tam.y * 0.5f + 22f, nuevoY);
            }
            return pos;
        }

        Vector3 PuntoVisualDeAviso(AccionSenalada accion)
        {
            if (accion.Tipo == TipoAccionMercado.ColgarDibujo || accion.Tipo == TipoAccionMercado.DescolgarDibujo)
                return accion.Punto + Vector3.up * 0.68f;
            if (accion.Tipo == TipoAccionMercado.DistraerSilueta)
                return accion.Punto + Vector3.up * 0.95f;
            if (accion.Tipo == TipoAccionMercado.TirarObjeto && accion.Tirable != null)
            {
                return accion.Tirable.Familia switch
                {
                    FamiliaTirable.Toldo => accion.Punto + Vector3.up * 0.52f,
                    FamiliaTirable.CuerdaColgada => accion.Punto + Vector3.up * 0.55f,
                    FamiliaTirable.Lona or FamiliaTirable.TapaDeBalde or FamiliaTirable.Cesta => accion.Punto + Vector3.up * 0.72f,
                    _ => accion.Punto + Vector3.up * 0.68f,
                };
            }
            return accion.Punto + Vector3.up * 0.65f;
        }

        static bool DetectarDispositivoMando(bool anterior)
        {
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.leftStick.ReadValue().sqrMagnitude > 0.06f ||
                    pad.rightStick.ReadValue().sqrMagnitude > 0.06f ||
                    pad.dpad.ReadValue().sqrMagnitude > 0.05f ||
                    pad.buttonSouth.isPressed || pad.buttonSouth.wasPressedThisFrame ||
                    pad.buttonEast.isPressed || pad.buttonEast.wasPressedThisFrame ||
                    pad.buttonWest.isPressed || pad.buttonWest.wasPressedThisFrame ||
                    pad.buttonNorth.isPressed || pad.buttonNorth.wasPressedThisFrame ||
                    pad.leftShoulder.isPressed || pad.leftShoulder.wasPressedThisFrame ||
                    pad.rightShoulder.isPressed || pad.rightShoulder.wasPressedThisFrame ||
                    pad.leftTrigger.isPressed || pad.leftTrigger.wasPressedThisFrame ||
                    pad.rightTrigger.isPressed || pad.rightTrigger.wasPressedThisFrame ||
                    pad.startButton.isPressed || pad.startButton.wasPressedThisFrame ||
                    pad.selectButton.isPressed || pad.selectButton.wasPressedThisFrame ||
                    pad.dpad.down.isPressed || pad.dpad.down.wasPressedThisFrame ||
                    pad.dpad.up.isPressed || pad.dpad.up.wasPressedThisFrame ||
                    pad.dpad.left.isPressed || pad.dpad.left.wasPressedThisFrame ||
                    pad.dpad.right.isPressed || pad.dpad.right.wasPressedThisFrame)
                    return true;
            }

            Keyboard teclado = Keyboard.current;
            Mouse raton = Mouse.current;
            if ((teclado != null && (teclado.anyKey.isPressed || teclado.anyKey.wasPressedThisFrame)) ||
                (raton != null && (raton.leftButton.isPressed || raton.leftButton.wasPressedThisFrame || raton.delta.ReadValue().sqrMagnitude > 4f)))
                return false;

            return anterior;
        }

        void AsegurarInterfaz()
        {
            if (lienzo) return;
            var go = new GameObject("AvisoAccionMercado");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 40;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject hojaGo = EstiloPapelTinta.CrearHoja(go.transform, "HojaAvisoAccion", new Vector2(330f, 56f));
            tarjeta = hojaGo.GetComponent<RectTransform>();
            tarjeta.anchorMin = tarjeta.anchorMax = Vector2.zero;
            tarjeta.pivot = new Vector2(0.5f, 0.5f);
            hoja = hojaGo.GetComponent<UnityEngine.UI.Image>();
            hoja.raycastTarget = false;
            grupo = hojaGo.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
            grupo.interactable = false;

            etiqueta = EstiloPapelTinta.CrearTexto(hojaGo.transform, "TextoAvisoAccion", string.Empty, 22, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 48f);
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
