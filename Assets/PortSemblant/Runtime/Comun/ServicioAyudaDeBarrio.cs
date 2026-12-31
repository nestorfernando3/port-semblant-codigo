using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PortSemblant.Comun
{
    /// <summary>
    /// Servicio reutilizable de ayuda progresiva y discreta para los barrios 2 a 5.
    /// Reutiliza las opciones del jugador (<see cref="OpcionesDelJuego.AyudaDeBarrios"/>), la escalera
    /// de cinco umbrales (30, 60, 120, 180 y 300 s), el estilo de papel y tinta (sin flechas),
    /// el respeto por contraste alto, letra muy grande y movimiento reducido, y la oferta voluntaria
    /// de localizar mediante el aro abierto de tinta.
    /// </summary>
    public sealed class ServicioAyudaDeBarrio : MonoBehaviour
    {
        enum ModoVisual
        {
            Oculto = 0,
            Indicacion = 1,
            Oferta = 2,
        }

        static readonly string[] CandidatosAceptarTeclado =
        {
            "<Keyboard>/enter",
            "<Keyboard>/h",
            "<Keyboard>/f",
            "<Keyboard>/1",
        };

        static readonly string[] CandidatosRechazarTeclado =
        {
            "<Keyboard>/backspace",
            "<Keyboard>/n",
            "<Keyboard>/tab",
            "<Keyboard>/2",
        };

        static readonly string[] CandidatosAceptarMando =
        {
            "<Gamepad>/buttonNorth",
            "<Gamepad>/rightShoulder",
            "<Gamepad>/select",
        };

        static readonly string[] CandidatosRechazarMando =
        {
            "<Gamepad>/buttonEast",
            "<Gamepad>/rightTrigger",
            "<Gamepad>/leftTrigger",
        };

        readonly EscaleraDeAyudaDeBarrio escalera = new();

        GestorDeMundo gestor;
        HiloDeTinta hiloFigura;
        GloboDePapelComun globos;

        Canvas lienzo;
        RectTransform rectTransformLienzo;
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
        LayoutElement layoutAceptar;
        Text textoAceptar;
        Image lineaBaseAceptar;
        Button botonRechazar;
        LayoutElement layoutRechazar;
        Text textoRechazar;
        Image lineaBaseRechazar;
        RectTransform aroRespaldo;

        InputAction accionAceptar;
        InputAction accionRechazar;
        string rutaAceptarTeclado = "<Keyboard>/enter";
        string rutaRechazarTeclado = "<Keyboard>/backspace";
        string rutaAceptarMando = "<Gamepad>/buttonNorth";
        string rutaRechazarMando = "<Gamepad>/buttonEast";

        ModoVisual modoVisual = ModoVisual.Oculto;
        float visibilidad;
        float ultimaVisibilidadAplicada = -1f;
        float ultimoDesplYAplicado = float.NaN;
        bool hojaOcultaLimpia = true;
        bool cursorSolicitado;
        bool usaMando;
        bool hiloControladoPorAyuda;
        bool ofertaMostradaEnFotogramaAnterior;
        int fotogramaInicioOferta = -1;
        ContextoDeAyudaDeBarrio ultimoContexto;

        int versionTextoOControles;
        bool cacheOfertaValida;
        bool cacheOfertaMando;
        IdiomaJuego cacheOfertaIdioma;
        int cacheOfertaVersion = -1;
        string cachePreguntaOferta = string.Empty;
        string cacheLblAceptar = string.Empty;
        string cacheLblRechazar = string.Empty;

        bool cacheIndicacionValida;
        bool cacheIndicacionMando;
        IdiomaJuego cacheIndicacionIdioma;
        int cacheIndicacionVersion = -1;
        string cacheClaveIndicacion;
        string cacheClaveZona;
        string cacheTextoIndicacion = string.Empty;

        public event Action<ContextoDeAyudaDeBarrio> AlEmitirIndicioAmbiental;
        public event Action<ContextoDeAyudaDeBarrio> AlEmitirComentario;
        public event Action AlCambiarLocalizacion;

        public EscaleraDeAyudaDeBarrio Escalera => escalera;
        public bool Visible => hojaGo && hojaGo.activeSelf && modoVisual != ModoVisual.Oculto;
        public bool MostrandoIndicacion => Visible && modoVisual == ModoVisual.Indicacion;
        public bool MostrandoOferta => Visible && modoVisual == ModoVisual.Oferta;
        public bool LocalizacionAceptada => OpcionesDelJuego.AyudaDeBarrios == ModoAyudaMercado.Completa && escalera.SenalarLugarActivo;
        public Transform LugarSenaladoSiAceptado => LocalizacionAceptada ? ultimoContexto.DestinoTransform : null;
        public bool AroRespaldoVisible => aroRespaldo && aroRespaldo.gameObject.activeSelf;
        public RectTransform RectHoja => rectHoja;
        public string TextoPrincipalActual => Visible && textoPrincipal ? textoPrincipal.text : string.Empty;

        public void Preparar(GestorDeMundo g, HiloDeTinta hilo, GloboDePapelComun globosComunes)
        {
            gestor = g;
            hiloFigura = hilo;
            globos = globosComunes;
            ConstruirInterfaz();
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAtajos;
            OpcionesDelJuego.AlCambiarControles += ReconstruirAtajos;
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            OpcionesDelJuego.AlCambiar += RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;
            ReconstruirAtajos();
            RefrescarEstilo();
            OcultarTodo();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAtajos;
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            LiberarAtajos();
            SoltarHiloSiPropio();
            if (cursorSolicitado && gestor && gestor.Camara) gestor.Camara.SoltarCursorLibre(this);
            cursorSolicitado = false;
        }

        public void Reiniciar()
        {
            escalera.Reiniciar();
            ofertaMostradaEnFotogramaAnterior = false;
            ultimoContexto = default;
            OcultarTodo();
        }

        public void RegistrarAvanceReal()
        {
            bool senalabaAntes = escalera.SenalarLugarActivo;
            escalera.RegistrarAvanceReal();
            ofertaMostradaEnFotogramaAnterior = false;
            OcultarTodo();
            if (senalabaAntes) AlCambiarLocalizacion?.Invoke();
        }

        public void OcultarTodo()
        {
            SoltarHiloSiPropio();
            OcultarHoja();
            if (aroRespaldo && aroRespaldo.gameObject.activeSelf)
                aroRespaldo.gameObject.SetActive(false);
        }

        public bool NecesitaContexto(bool relojPausado) =>
            !MedirAplicacion.EstaActivo
            && !relojPausado
            && OpcionesDelJuego.AyudaDeBarrios != ModoAyudaMercado.Ninguna;

        public PasoDeAyudaDeBarrio ActualizarSinContexto(float dt, bool relojPausado)
        {
            if (MedirAplicacion.EstaActivo)
            {
                OcultarTodo();
                return default;
            }
            ModoAyudaMercado modo = OpcionesDelJuego.AyudaDeBarrios;
            bool senalarAntes = escalera.SenalarLugarActivo;
            PasoDeAyudaDeBarrio paso = escalera.Avanzar(dt, relojPausado, modo, string.Empty);
            OcultarTodo();
            if (senalarAntes != escalera.SenalarLugarActivo)
                AlCambiarLocalizacion?.Invoke();
            return paso;
        }

        public PasoDeAyudaDeBarrio Actualizar(float dt, bool relojPausado, ContextoDeAyudaDeBarrio contexto, Camera camara)
        {
            ultimoContexto = contexto;
            ModoAyudaMercado modo = OpcionesDelJuego.AyudaDeBarrios;
            bool senalarAntes = escalera.SenalarLugarActivo;

            if (!contexto.EsValido || MedirAplicacion.EstaActivo)
            {
                OcultarTodo();
                return default;
            }

            PasoDeAyudaDeBarrio paso = escalera.Avanzar(dt, relojPausado, modo, contexto.Huella);

            if (relojPausado || modo == ModoAyudaMercado.Ninguna)
            {
                OcultarTodo();
                if (senalarAntes != escalera.SenalarLugarActivo)
                    AlCambiarLocalizacion?.Invoke();
                return paso;
            }

            if (paso.EmitirPulsoAmbiental)
                AlEmitirIndicioAmbiental?.Invoke(contexto);

            if (paso.EmitirComentario)
            {
                if (AlEmitirComentario != null)
                    AlEmitirComentario.Invoke(contexto);
                else if (globos && !string.IsNullOrEmpty(contexto.ClaveComentario))
                    globos.Mostrar(contexto.ClaveComentario, contexto.AnclaComentario, Vector3.up * 2.5f, 4.6f);
            }

            ActualizarInclinacionHilo(paso.HiloInclinadoActivo, contexto);

            usaMando = EtiquetasDeGuia.DetectarMando(usaMando);
            if (paso.OfertaLocalizarActiva)
            {
                if (!ofertaMostradaEnFotogramaAnterior)
                {
                    fotogramaInicioOferta = Time.frameCount;
                    ofertaMostradaEnFotogramaAnterior = true;
                }
                ProcesarEntradaOferta();
                if (escalera.OfertaLocalizarActiva)
                {
                    AsegurarTextosOferta(usaMando);
                    MostrarOferta(cachePreguntaOferta, cacheLblAceptar, cacheLblRechazar, dt);
                }
            }
            else
            {
                ofertaMostradaEnFotogramaAnterior = false;
                if (paso.IndicacionConcretaActiva && !string.IsNullOrEmpty(contexto.ClaveIndicacion))
                    MostrarIndicacion(ObtenerTextoIndicacion(contexto, usaMando), dt);
                else
                    OcultarHoja();
            }

            bool tarjetaVisible = gestor && gestor.TarjetaObjetivo && gestor.TarjetaObjetivo.Visible;
            bool usarAroRespaldo = paso.SenalarLugarActivo && !tarjetaVisible && contexto.DestinoTransform;
            ActualizarAroRespaldo(usarAroRespaldo, contexto.DestinoTransform, camara);

            if (senalarAntes != escalera.SenalarLugarActivo)
                AlCambiarLocalizacion?.Invoke();

            return paso;
        }

        public void AceptarOferta()
        {
            if (!escalera.AceptarOferta()) return;
            ofertaMostradaEnFotogramaAnterior = false;
            OcultarHoja();
            AlCambiarLocalizacion?.Invoke();
        }

        public void RechazarOferta()
        {
            if (!escalera.RechazarOferta()) return;
            ofertaMostradaEnFotogramaAnterior = false;
            OcultarHoja();
            if (aroRespaldo) aroRespaldo.gameObject.SetActive(false);
            AlCambiarLocalizacion?.Invoke();
        }

        void ProcesarEntradaOferta()
        {
            if (Time.frameCount <= fotogramaInicioOferta) return;
            if (accionAceptar != null && accionAceptar.WasPerformedThisFrame()) AceptarOferta();
            else if (accionRechazar != null && accionRechazar.WasPerformedThisFrame()) RechazarOferta();
        }

        void AsegurarTextosOferta(bool mando)
        {
            IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
            if (cacheOfertaValida && cacheOfertaMando == mando && cacheOfertaIdioma == idioma && cacheOfertaVersion == versionTextoOControles)
                return;

            cachePreguntaOferta = TextosDelJuego.Obtener("mercado.ayuda.oferta.pregunta");
            string teclaAc = EtiquetasDeGuia.Tecla(MapaDeControles.EtiquetaControl(mando ? rutaAceptarMando : rutaAceptarTeclado));
            string teclaRe = EtiquetasDeGuia.Tecla(MapaDeControles.EtiquetaControl(mando ? rutaRechazarMando : rutaRechazarTeclado));
            cacheLblAceptar = TextosDelJuego.Formatear("mercado.ayuda.oferta.aceptar", teclaAc);
            cacheLblRechazar = TextosDelJuego.Formatear("mercado.ayuda.oferta.rechazar", teclaRe);
            cacheOfertaMando = mando;
            cacheOfertaIdioma = idioma;
            cacheOfertaVersion = versionTextoOControles;
            cacheOfertaValida = true;
        }

        string ObtenerTextoIndicacion(ContextoDeAyudaDeBarrio ctx, bool mando)
        {
            IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
            if (cacheIndicacionValida
                && cacheIndicacionMando == mando
                && cacheIndicacionIdioma == idioma
                && cacheIndicacionVersion == versionTextoOControles
                && string.Equals(cacheClaveIndicacion, ctx.ClaveIndicacion, StringComparison.Ordinal)
                && string.Equals(cacheClaveZona, ctx.ClaveZona, StringComparison.Ordinal))
            {
                return cacheTextoIndicacion;
            }

            cacheTextoIndicacion = FormatearIndicacion(ctx, mando);
            cacheIndicacionMando = mando;
            cacheIndicacionIdioma = idioma;
            cacheIndicacionVersion = versionTextoOControles;
            cacheClaveIndicacion = ctx.ClaveIndicacion;
            cacheClaveZona = ctx.ClaveZona;
            cacheIndicacionValida = true;
            return cacheTextoIndicacion;
        }

        static string FormatearIndicacion(ContextoDeAyudaDeBarrio ctx, bool mando)
        {
            string teclaActuar = EtiquetasDeGuia.Tecla(EtiquetasDeGuia.De(AccionControl.Encuadrar, mando));
            string teclaMover = EtiquetasDeGuia.Tecla(EtiquetasDeGuia.Mover(mando));
            string teclaSec = EtiquetasDeGuia.Tecla(EtiquetasDeGuia.De(AccionControl.SoltarDibujo, mando));
            string zona = string.IsNullOrEmpty(ctx.ClaveZona) ? string.Empty : TextosDelJuego.Obtener(ctx.ClaveZona);
            return TextosDelJuego.Formatear(ctx.ClaveIndicacion, teclaActuar, string.IsNullOrEmpty(zona) ? teclaMover : zona, teclaSec);
        }

        void ActualizarInclinacionHilo(bool activo, ContextoDeAyudaDeBarrio ctx)
        {
            if (!activo || !hiloFigura || (!ctx.TieneDestino && !ctx.DestinoTransform))
            {
                SoltarHiloSiPropio();
                return;
            }
            if (hiloFigura.AnclaExterna.HasValue || hiloFigura.MarcoActivo || hiloFigura.LineaSuelta)
            {
                SoltarHiloSiPropio();
                return;
            }

            Vector3 destino = ctx.DestinoTransform ? ctx.DestinoTransform.position : ctx.DestinoMundo;
            Vector3 origen = hiloFigura.OrigenMundo;
            Vector3 hacia = destino - origen;
            hacia.y = 0f;
            if (hacia.sqrMagnitude < 0.04f)
            {
                SoltarHiloSiPropio();
                return;
            }

            hiloFigura.SolicitarAtraccionPunta(this, origen + hacia.normalized * 2.4f + Vector3.up * 0.22f);
            hiloControladoPorAyuda = true;
        }

        void SoltarHiloSiPropio()
        {
            if (!hiloControladoPorAyuda) return;
            hiloControladoPorAyuda = false;
            if (hiloFigura) hiloFigura.SoltarAtraccionPunta(this);
        }

        void MostrarIndicacion(string textoFormateado, float dt)
        {
            if (!hojaGo) ConstruirInterfaz();
            if (string.IsNullOrWhiteSpace(textoFormateado))
            {
                OcultarHoja();
                return;
            }

            bool cambio = modoVisual != ModoVisual.Indicacion ||
                          !string.Equals(textoPrincipal.text, textoFormateado, StringComparison.Ordinal);
            modoVisual = ModoVisual.Indicacion;
            hojaOcultaLimpia = false;

            if (iconoAroOferta && iconoAroOferta.gameObject.activeSelf) iconoAroOferta.gameObject.SetActive(false);
            if (separadorOferta && separadorOferta.gameObject.activeSelf) separadorOferta.gameObject.SetActive(false);
            if (filaBotonesOferta && filaBotonesOferta.activeSelf) filaBotonesOferta.SetActive(false);
            if (raycaster && raycaster.enabled) raycaster.enabled = false;
            if (cursorSolicitado && gestor && gestor.Camara)
            {
                gestor.Camara.SoltarCursorLibre(this);
                cursorSolicitado = false;
            }
            if (grupoHoja)
            {
                if (grupoHoja.blocksRaycasts) grupoHoja.blocksRaycasts = false;
                if (grupoHoja.interactable) grupoHoja.interactable = false;
            }

            if (cambio) textoPrincipal.text = textoFormateado;
            if (!hojaGo.activeSelf)
            {
                visibilidad = OpcionesDelJuego.ReducirMovimiento ? 1f : 0.25f;
                ultimaVisibilidadAplicada = -1f;
                ultimoDesplYAplicado = float.NaN;
                hojaGo.SetActive(true);
            }
            if (cambio) AjustarTamanoYEstilo();
            ActualizarTransicion(dt);
        }

        void MostrarOferta(string pregunta, string lblAceptar, string lblRechazar, float dt)
        {
            if (!hojaGo) ConstruirInterfaz();
            bool cambio = modoVisual != ModoVisual.Oferta ||
                          !string.Equals(textoPrincipal.text, pregunta, StringComparison.Ordinal) ||
                          !string.Equals(textoAceptar.text, lblAceptar, StringComparison.Ordinal) ||
                          !string.Equals(textoRechazar.text, lblRechazar, StringComparison.Ordinal);
            modoVisual = ModoVisual.Oferta;
            hojaOcultaLimpia = false;

            if (iconoAroOferta && !iconoAroOferta.gameObject.activeSelf) iconoAroOferta.gameObject.SetActive(true);
            if (separadorOferta && !separadorOferta.gameObject.activeSelf) separadorOferta.gameObject.SetActive(true);
            if (filaBotonesOferta && !filaBotonesOferta.activeSelf) filaBotonesOferta.SetActive(true);
            if (raycaster && !raycaster.enabled) raycaster.enabled = true;
            if (!cursorSolicitado && gestor && gestor.Camara)
            {
                gestor.Camara.SolicitarCursorLibre(this);
                cursorSolicitado = true;
            }
            if (grupoHoja)
            {
                if (!grupoHoja.blocksRaycasts) grupoHoja.blocksRaycasts = true;
                if (!grupoHoja.interactable) grupoHoja.interactable = true;
            }

            if (cambio)
            {
                textoPrincipal.text = pregunta;
                textoAceptar.text = lblAceptar;
                textoRechazar.text = lblRechazar;
            }
            if (!hojaGo.activeSelf)
            {
                visibilidad = OpcionesDelJuego.ReducirMovimiento ? 1f : 0.25f;
                ultimaVisibilidadAplicada = -1f;
                ultimoDesplYAplicado = float.NaN;
                hojaGo.SetActive(true);
            }
            if (cambio) AjustarTamanoYEstilo();
            ActualizarTransicion(dt);
        }

        void OcultarHoja()
        {
            if (hojaOcultaLimpia && modoVisual == ModoVisual.Oculto && (!hojaGo || !hojaGo.activeSelf))
                return;
            hojaOcultaLimpia = true;
            modoVisual = ModoVisual.Oculto;
            visibilidad = 0f;
            ultimaVisibilidadAplicada = 0f;
            ultimoDesplYAplicado = float.NaN;
            if (raycaster && raycaster.enabled) raycaster.enabled = false;
            if (cursorSolicitado && gestor && gestor.Camara)
            {
                gestor.Camara.SoltarCursorLibre(this);
                cursorSolicitado = false;
            }
            if (grupoHoja)
            {
                grupoHoja.alpha = 0f;
                grupoHoja.blocksRaycasts = false;
                grupoHoja.interactable = false;
            }
            if (hojaGo && hojaGo.activeSelf) hojaGo.SetActive(false);
        }

        void ActualizarAroRespaldo(bool mostrar, Transform lugar, Camera camara)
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

            Rect rectLienzo = rectTransformLienzo.rect;
            aroRespaldo.anchoredPosition = new Vector2(puntoVp.x * rectLienzo.width, puntoVp.y * rectLienzo.height);
            float pulso = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Sin(Time.unscaledTime * 3.0f) * 5f;
            aroRespaldo.sizeDelta = Vector2.one * ((dentro ? 76f : 58f) + pulso);
            if (!aroRespaldo.gameObject.activeSelf) aroRespaldo.gameObject.SetActive(true);
        }

        void AlCambiarIdioma(IdiomaJuego _) => RefrescarEstilo();

        void RefrescarEstilo()
        {
            versionTextoOControles++;
            cacheOfertaValida = false;
            cacheIndicacionValida = false;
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

            float anchoBase = modoVisual == ModoVisual.Oferta ? 880f : 1060f;
            float ancho = Mathf.Clamp(Mathf.Round(anchoBase * Mathf.Lerp(1f, esc, 0.68f)), 840f, 1380f);
            rectHoja.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ancho);

            float altoBtn = Mathf.Round(52f * Mathf.Lerp(1f, esc, 0.65f));
            AjustarBoton(layoutAceptar, altoBtn);
            AjustarBoton(layoutRechazar, altoBtn);

            EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rectHoja);
        }

        static void AjustarBoton(LayoutElement le, float alto)
        {
            if (!le) return;
            le.minHeight = alto;
            le.preferredHeight = alto;
        }

        void ActualizarTransicion(float dt)
        {
            if (!grupoHoja || !rectHoja) return;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            visibilidad = reducir ? 1f : Mathf.MoveTowards(visibilidad, 1f, Mathf.Max(dt, Time.unscaledDeltaTime) * 6f);
            if (Mathf.Abs(visibilidad - ultimaVisibilidadAplicada) > 0.001f)
            {
                grupoHoja.alpha = visibilidad;
                ultimaVisibilidadAplicada = visibilidad;
            }
            float desplY = reducir ? 0f : (1f - visibilidad) * -10f;
            if (float.IsNaN(ultimoDesplYAplicado) || Mathf.Abs(desplY - ultimoDesplYAplicado) > 0.01f)
            {
                rectHoja.anchoredPosition = new Vector2(0f, 26f + desplY);
                ultimoDesplYAplicado = desplY;
            }
        }

        void ReconstruirAtajos()
        {
            versionTextoOControles++;
            cacheOfertaValida = false;
            cacheIndicacionValida = false;
            LiberarAtajos();
            OpcionesDelJuego.AsegurarInicializado();
            MapaDeControles mapa = OpcionesDelJuego.Controles;

            rutaAceptarTeclado = ElegirRutaLibre(mapa, DispositivoControl.Teclado, CandidatosAceptarTeclado, null);
            rutaRechazarTeclado = ElegirRutaLibre(mapa, DispositivoControl.Teclado, CandidatosRechazarTeclado, rutaAceptarTeclado);
            rutaAceptarMando = ElegirRutaLibre(mapa, DispositivoControl.Mando, CandidatosAceptarMando, null);
            rutaRechazarMando = ElegirRutaLibre(mapa, DispositivoControl.Mando, CandidatosRechazarMando, rutaAceptarMando);

            accionAceptar = new InputAction("AceptarLocalizarBarrio", InputActionType.Button);
            accionAceptar.AddBinding(rutaAceptarTeclado);
            accionAceptar.AddBinding(rutaAceptarMando);
            accionAceptar.Enable();

            accionRechazar = new InputAction("RechazarLocalizarBarrio", InputActionType.Button);
            accionRechazar.AddBinding(rutaRechazarTeclado);
            accionRechazar.AddBinding(rutaRechazarMando);
            accionRechazar.Enable();
        }

        static string ElegirRutaLibre(MapaDeControles mapa, DispositivoControl disp, string[] candidatos, string excluir)
        {
            for (int i = 0; i < candidatos.Length; i++)
            {
                string cand = candidatos[i];
                if (!string.IsNullOrEmpty(excluir) && string.Equals(cand, excluir, StringComparison.OrdinalIgnoreCase))
                    continue;
                bool ocupada = false;
                var acciones = MapaDeControles.Acciones;
                for (int a = 0; a < acciones.Count; a++)
                {
                    if (string.Equals(mapa.ObtenerRuta(acciones[a], disp), cand, StringComparison.OrdinalIgnoreCase))
                    {
                        ocupada = true;
                        break;
                    }
                }
                if (!ocupada) return cand;
            }
            return candidatos[0];
        }

        void LiberarAtajos()
        {
            if (accionAceptar != null) { accionAceptar.Disable(); accionAceptar.Dispose(); accionAceptar = null; }
            if (accionRechazar != null) { accionRechazar.Disable(); accionRechazar.Dispose(); accionRechazar = null; }
        }

        void ConstruirInterfaz()
        {
            if (lienzo) return;

            var go = new GameObject("InterfazAyudaDeBarrio");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            rectTransformLienzo = (RectTransform)lienzo.transform;
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 41;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            raycaster = go.AddComponent<GraphicRaycaster>();
            raycaster.enabled = false;

            var aroGo = new GameObject("AroRespaldoAyudaBarrio");
            aroGo.transform.SetParent(go.transform, false);
            aroRespaldo = aroGo.AddComponent<RectTransform>();
            aroRespaldo.anchorMin = aroRespaldo.anchorMax = Vector2.zero;
            aroRespaldo.sizeDelta = new Vector2(76f, 76f);
            var imgAro = aroGo.AddComponent<Image>();
            imgAro.sprite = DibujanteDeMiniaturas.SpriteAroAbierto();
            imgAro.raycastTarget = false;
            aroGo.SetActive(false);

            hojaGo = EstiloPapelTinta.CrearHoja(go.transform, "HojaAyudaBarrio", new Vector2(900f, 110f));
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

            var cabGo = new GameObject("CabeceraAyudaBarrio");
            cabGo.transform.SetParent(hojaGo.transform, false);
            var hlCab = cabGo.AddComponent<HorizontalLayoutGroup>();
            hlCab.spacing = 14f;
            hlCab.childAlignment = TextAnchor.MiddleCenter;
            hlCab.childControlWidth = true;
            hlCab.childControlHeight = true;
            hlCab.childForceExpandWidth = false;
            hlCab.childForceExpandHeight = false;

            var icoGo = new GameObject("IconoAroOfertaBarrio");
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

            var txtGo = new GameObject("TextoAyudaBarrio");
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

            separadorOferta = EstiloPapelTinta.CrearSeparador(hojaGo.transform, "SeparadorOfertaBarrio");
            separadorOferta.gameObject.SetActive(false);

            filaBotonesOferta = new GameObject("BotonesOfertaBarrio");
            filaBotonesOferta.transform.SetParent(hojaGo.transform, false);
            var hlBtns = filaBotonesOferta.AddComponent<HorizontalLayoutGroup>();
            hlBtns.spacing = 24f;
            hlBtns.childAlignment = TextAnchor.MiddleCenter;
            hlBtns.childControlWidth = true;
            hlBtns.childControlHeight = true;
            hlBtns.childForceExpandWidth = true;
            hlBtns.childForceExpandHeight = false;

            botonAceptar = EstiloPapelTinta.CrearBoton(
                filaBotonesOferta.transform, "BotonAceptarLocalizarBarrio", string.Empty,
                out textoAceptar, AceptarOferta, alto: 54f, tamanoBase: 23,
                alineacion: TextAnchor.MiddleCenter, compacto: true);
            layoutAceptar = botonAceptar.GetComponent<LayoutElement>();
            textoAceptar.supportRichText = true;
            textoAceptar.verticalOverflow = VerticalWrapMode.Overflow;
            lineaBaseAceptar = AnadirSubrayadoSuave(botonAceptar.transform, "TrazoBaseAceptarBarrio");

            botonRechazar = EstiloPapelTinta.CrearBoton(
                filaBotonesOferta.transform, "BotonRechazarLocalizarBarrio", string.Empty,
                out textoRechazar, RechazarOferta, alto: 54f, tamanoBase: 23,
                alineacion: TextAnchor.MiddleCenter, compacto: true);
            layoutRechazar = botonRechazar.GetComponent<LayoutElement>();
            textoRechazar.supportRichText = true;
            textoRechazar.verticalOverflow = VerticalWrapMode.Overflow;
            lineaBaseRechazar = AnadirSubrayadoSuave(botonRechazar.transform, "TrazoBaseRechazarBarrio");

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
