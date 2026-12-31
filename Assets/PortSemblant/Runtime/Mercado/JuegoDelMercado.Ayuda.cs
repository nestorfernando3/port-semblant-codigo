using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Ayuda progresiva, opcional y discreta del Mercado de Hierro.
    /// Implementa los enganches parciales de <see cref="JuegoDelMercado"/> con una sola voz y escalera
    /// en tiempo jugable sin avance real (30 s, 60 s, 120 s, 180 s, 300 s con oferta voluntaria).
    /// </summary>
    public sealed partial class JuegoDelMercado
    {
        struct ContextoAyudaMercado
        {
            public SituacionAyudaMercado Situacion;
            public string Huella;
            public string IdBusqueda;
            public string ClaveZona;
            public string ClaveComentario;
            public string ClaveIndicacion;
            public Transform DestinoTransform;
            public Vector3 DestinoMundo;
            public CosaTirable TirableObjetivo;
            public OficioDePuesto OficioObjetivo;
            public AudioClip ClipAmbiental;
            public bool UsaControlMover;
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

        static readonly Vector3[] PuntosDespejadosSoltarPez =
        {
            new(0f, 0.90f, 11.4f),
            new(0f, 0.90f, 23.6f),
            new(0f, 0.90f, 35.8f),
        };

        static readonly string[] HuellasGaviota = { "busq:gaviota:0", "busq:gaviota:1", "busq:gaviota:2", "busq:gaviota:3", "busq:gaviota:4" };
        static readonly string[] HuellasSartenSinProbar = { "busq:sarten:0:sin-probar", "busq:sarten:1:sin-probar", "busq:sarten:2:sin-probar", "busq:sarten:3:sin-probar", "busq:sarten:4:sin-probar", "busq:sarten:5:sin-probar", "busq:sarten:6:sin-probar", "busq:sarten:7:sin-probar" };
        static readonly string[] HuellasSartenProbada = { "busq:sarten:0:probada", "busq:sarten:1:probada", "busq:sarten:2:probada", "busq:sarten:3:probada", "busq:sarten:4:probada", "busq:sarten:5:probada", "busq:sarten:6:probada", "busq:sarten:7:probada" };
        static readonly string[] HuellasHielo = { "busq:hielo:0", "busq:hielo:1", "busq:hielo:2", "busq:hielo:3", "busq:hielo:4", "busq:hielo:5", "busq:hielo:6" };
        static readonly string[] HuellasAgua = { "busq:agua:0", "busq:agua:1", "busq:agua:2", "busq:agua:3", "busq:agua:4", "busq:agua:5" };

        readonly EscaleraAyudaMercado escaleraAyuda = new();
        readonly HashSet<string> hojasBuenasRegistradasAyuda = new(StringComparer.Ordinal);
        readonly Dictionary<string, OficioDePuesto> oficiosPorIdAyuda = new(StringComparer.Ordinal);
        readonly Dictionary<Transform, CosaTirable> tirablesPorTransformAyuda = new();
        readonly Dictionary<int, string> huellasToldosCache = new();
        readonly Dictionary<string, string> huellasHojaCache = new(StringComparer.Ordinal);
        readonly Dictionary<string, string> huellasSiluetaCache = new(StringComparer.Ordinal);
        readonly Dictionary<string, string> huellasPezCache = new(StringComparer.Ordinal);
        readonly Dictionary<string, string> huellasSueltoCache = new(StringComparer.Ordinal);

        InterfazAyudaMercado interfazAyuda;
        EfectosAyudaMercado efectosAyuda;
        Transform anclaSoltarPezAyuda;
        InputAction accionAceptarOferta;
        InputAction accionRechazarOferta;

        ContextoAyudaMercado contextoAyudaActual;
        readonly object duenoHiloAyuda = new();
        bool hiloControladoPorAyuda;
        bool usaMandoAyuda;
        int semillaAyudaRastreada;
        int fotogramaInicioOferta = -1;
        string rutaAceptarTeclado = "<Keyboard>/enter";
        string rutaRechazarTeclado = "<Keyboard>/backspace";
        string rutaAceptarMando = "<Gamepad>/buttonNorth";
        string rutaRechazarMando = "<Gamepad>/buttonEast";
        bool ofertaMostradaEnFotogramaAnterior;
        ModoAyudaMercado ultimoModoOpcionesAyuda;
        int versionControlesAyuda;

        // Caché de textos formateados para evitar asignaciones GC en cada fotograma de 180 s / 300 s.
        string indCacheClave;
        string indCacheZona;
        SituacionAyudaMercado indCacheSituacion;
        bool indCacheMando;
        IdiomaJuego indCacheIdioma;
        ContrasteDeTinta indCacheContraste;
        int indCacheVersionControles = -1;
        string indCacheTexto = string.Empty;

        bool ofertaCacheValida;
        bool ofertaCacheMando;
        IdiomaJuego ofertaCacheIdioma;
        ContrasteDeTinta ofertaCacheContraste;
        int ofertaCacheVersionControles = -1;
        string ofertaCachePregunta = string.Empty;
        string ofertaCacheAceptar = string.Empty;
        string ofertaCacheRechazar = string.Empty;

        public EscaleraAyudaMercado EscaleraAyuda => escaleraAyuda;
        public InterfazAyudaMercado InterfazAyuda => interfazAyuda;
        public EfectosAyudaMercado EfectosAyuda => efectosAyuda;
        public SituacionAyudaMercado SituacionAyudaActual => contextoAyudaActual.Situacion;
        public string IdBusquedaAyudaActual => contextoAyudaActual.IdBusqueda ?? string.Empty;
        public string ClaveZonaAyudaActual => contextoAyudaActual.ClaveZona ?? string.Empty;
        public string ClaveComentarioAyudaActual => contextoAyudaActual.ClaveComentario ?? string.Empty;
        public Vector3 DestinoAyudaMundoActual => contextoAyudaActual.DestinoMundo;
        public Transform DestinoAyudaTransformActual => contextoAyudaActual.DestinoTransform;
        public bool PulsoAmbientalAyudaActivo => efectosAyuda && efectosAyuda.PulsoActivo;
        public bool HiloInclinadoPorAyuda => hiloControladoPorAyuda || (efectosAyuda && efectosAyuda.HebraAuxiliarVisible);
        public bool OfertaLocalizarVisible => interfazAyuda && interfazAyuda.MostrandoOferta;
        public bool LocalizacionAyudaAceptada => escaleraAyuda.SenalarLugarActivo;

        public string RutaAceptarOfertaActual(bool mando) => mando ? rutaAceptarMando : rutaAceptarTeclado;
        public string RutaRechazarOfertaActual(bool mando) => mando ? rutaRechazarMando : rutaRechazarTeclado;

        partial void IniciarAyuda()
        {
            RecopilarOficiosParaAyuda();

            if (!anclaSoltarPezAyuda)
            {
                var goAncla = new GameObject("AnclaSoltarPezAyuda");
                goAncla.transform.SetParent(transform, false);
                anclaSoltarPezAyuda = goAncla.transform;
            }

            if (!efectosAyuda)
            {
                var goEf = new GameObject("EfectosAyudaMercado");
                goEf.transform.SetParent(transform, false);
                efectosAyuda = goEf.AddComponent<EfectosAyudaMercado>();
            }

            if (!interfazAyuda)
            {
                var goUi = new GameObject("UiAyudaMercado");
                goUi.transform.SetParent(transform, false);
                interfazAyuda = goUi.AddComponent<InterfazAyudaMercado>();
                interfazAyuda.Configurar(AceptarOfertaDeAyuda, RechazarOfertaDeAyuda);
            }

            OpcionesDelJuego.AlCambiarControles -= ReconstruirAtajosOfertaAyuda;
            OpcionesDelJuego.AlCambiarControles += ReconstruirAtajosOfertaAyuda;
            OpcionesDelJuego.AlCambiar -= AlCambiarOpcionesDeAyuda;
            OpcionesDelJuego.AlCambiar += AlCambiarOpcionesDeAyuda;
            busquedas.AlAvanzarBusqueda -= AyudaAlAvanzarDesdeBusqueda;
            busquedas.AlAvanzarBusqueda += AyudaAlAvanzarDesdeBusqueda;
            if (gestor)
            {
                gestor.AlRestaurarEstado -= ReiniciarAyudaPorPartida;
                gestor.AlRestaurarEstado += ReiniciarAyudaPorPartida;
            }

            ultimoModoOpcionesAyuda = OpcionesDelJuego.AyudaMercado;
            ReconstruirAtajosOfertaAyuda();
            ReiniciarAyudaPorPartida();
        }

        partial void LiberarAyuda()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAtajosOfertaAyuda;
            OpcionesDelJuego.AlCambiar -= AlCambiarOpcionesDeAyuda;
            busquedas.AlAvanzarBusqueda -= AyudaAlAvanzarDesdeBusqueda;
            if (gestor) gestor.AlRestaurarEstado -= ReiniciarAyudaPorPartida;
            LiberarAtajosOfertaAyuda();
            SoltarHiloDeAyuda();
            if (efectosAyuda) efectosAyuda.OcultarTodo();
            if (interfazAyuda) interfazAyuda.Ocultar();
            SincronizarCursorYGuiaDeAyuda();
        }

        partial void AyudaAlAvanzar()
        {
            escaleraAyuda.RegistrarAvanceReal();
            tiempoSinAvance = 0f;
            ofertaMostradaEnFotogramaAnterior = false;
            SoltarHiloDeAyuda();
            if (efectosAyuda) efectosAyuda.OcultarTodo();
            if (interfazAyuda)
            {
                interfazAyuda.Ocultar();
                interfazAyuda.ActualizarAroRespaldo(false, null, null);
            }
            SincronizarCursorYGuiaDeAyuda();
            ActualizarObjetivo(notificarSiCambia: true);
        }

        void AyudaAlAvanzarDesdeBusqueda() => AyudaAlAvanzar();

        void AlCambiarOpcionesDeAyuda()
        {
            ModoAyudaMercado modo = OpcionesDelJuego.AyudaMercado;
            if (modo == ultimoModoOpcionesAyuda) return;
            ultimoModoOpcionesAyuda = modo;

            if (modo != ModoAyudaMercado.Completa)
            {
                SoltarHiloDeAyuda();
                if (interfazAyuda)
                {
                    interfazAyuda.Ocultar();
                    interfazAyuda.ActualizarAroRespaldo(false, null, null);
                }
            }
            if (modo == ModoAyudaMercado.Ninguna && efectosAyuda)
                efectosAyuda.OcultarTodo();

            SincronizarCursorYGuiaDeAyuda();
            ActualizarObjetivo(notificarSiCambia: true);
        }

        void ReiniciarAyudaPorPartida()
        {
            semillaAyudaRastreada = semillaBusquedasActiva;
            hojasBuenasRegistradasAyuda.Clear();
            escaleraAyuda.Reiniciar();
            tiempoSinAvance = 0f;
            ofertaMostradaEnFotogramaAnterior = false;
            SoltarHiloDeAyuda();
            if (efectosAyuda) efectosAyuda.OcultarTodo();
            if (interfazAyuda)
            {
                interfazAyuda.Ocultar();
                interfazAyuda.ActualizarAroRespaldo(false, null, null);
            }
            SincronizarCursorYGuiaDeAyuda();
        }

        void SincronizarCursorYGuiaDeAyuda()
        {
            bool ofertaVisible = interfazAyuda && interfazAyuda.MostrandoOferta;
            bool avisoAyudaVisible = interfazAyuda && interfazAyuda.Visible;
            if (camaraCompuesta)
                camaraCompuesta.SolicitarCursorLibre(this, ofertaVisible);
            if (gestor && gestor.Guia)
                gestor.Guia.SolicitarOcultarPorAyudaExterna(this, avisoAyudaVisible);
        }

        partial void ActualizarAyuda(float dt, bool bloqueado)
        {
            if (!inicializado) return;

            if (!EsMundo1Activo())
            {
                SoltarHiloDeAyuda();
                if (efectosAyuda) efectosAyuda.OcultarTodo();
                if (interfazAyuda)
                {
                    interfazAyuda.Ocultar();
                    interfazAyuda.ActualizarAroRespaldo(false, null, null);
                }
                SincronizarCursorYGuiaDeAyuda();
                return;
            }

            // Detecta reinicio de semilla o restauración de partida (SincronizarDesdeProgreso pone tiempoSinAvance a 0).
            if (semillaBusquedasActiva != semillaAyudaRastreada ||
                (escaleraAyuda.TiempoSinAvance > 0.05f && tiempoSinAvance + 0.001f < escaleraAyuda.TiempoSinAvance))
            {
                ReiniciarAyudaPorPartida();
            }

            // Coger por primera vez una hoja nueva que sirve cuenta como avance real; repetirla o coger el pez cualquiera, no.
            if (dibujoLlevado != null &&
                !dibujoLlevado.Definicion.esAmbiguo &&
                !EstaDibujoYaConsumidoPorProgreso(dibujoLlevado.IdDibujo) &&
                hojasBuenasRegistradasAyuda.Add(dibujoLlevado.IdDibujo))
            {
                AyudaAlAvanzar();
            }

            bool enVinetas = gestor && gestor.Vinetas && gestor.Vinetas.Activa;
            bool enCierre = gestor && gestor.CierreDeBarrio && gestor.CierreDeBarrio.Visible;
            bool enMancha = gestor && gestor.Movimiento && gestor.Movimiento.EstaEnMancha;
            bool enRescate = gestor && gestor.SueloSeguro && gestor.SueloSeguro.EstaRescatando;
            bool relojPausado = bloqueado ||
                                modoSoloTirarSinDibujos ||
                                enVinetas ||
                                enCierre ||
                                enMancha ||
                                enRescate ||
                                Time.timeScale <= 0.0001f;

            ModoAyudaMercado modo = OpcionesDelJuego.AyudaMercado;
            bool ofertaAntes = escaleraAyuda.OfertaLocalizarActiva;
            bool senalarAntes = escaleraAyuda.SenalarLugarActivo;

            if (relojPausado || modo == ModoAyudaMercado.Ninguna)
            {
                escaleraAyuda.Avanzar(dt, relojPausado, modo, string.Empty);
                tiempoSinAvance = escaleraAyuda.TiempoSinAvance;
                SoltarHiloDeAyuda();
                if (efectosAyuda)
                {
                    if (modo == ModoAyudaMercado.Ninguna) efectosAyuda.OcultarTodo();
                    else efectosAyuda.ActualizarHebraAuxiliar(false, Vector3.zero, Vector3.zero);
                }
                if (interfazAyuda)
                {
                    interfazAyuda.Ocultar();
                    interfazAyuda.ActualizarAroRespaldo(false, null, null);
                }
                SincronizarCursorYGuiaDeAyuda();
                if (senalarAntes != escaleraAyuda.SenalarLugarActivo)
                    ActualizarObjetivo(notificarSiCambia: true);
                return;
            }

            contextoAyudaActual = ResolverContextoDeAyuda();
            PasoAyudaResultado paso = escaleraAyuda.Avanzar(dt, relojPausado: false, modo, contextoAyudaActual.Huella);

            // Mantiene JuegoDelMercado.TiempoSinAvance alineado exactamente con el reloj jugable pausable.
            tiempoSinAvance = escaleraAyuda.TiempoSinAvance;

            // 1. Escalón 30 s (activo en Completa y SoloAmbiental): sonido suave + claridad/contorno sin luz por píxel.
            if (paso.EmitirPulsoAmbiental)
                EmitirIndicioAmbiental(contextoAyudaActual);
            if (efectosAyuda)
                efectosAyuda.ActualizarPulso(dt, pausado: false);

            // 2. Escalón 60 s (solo Completa): comentario contextual de alguien cercano mirando a la pista real.
            if (paso.EmitirComentario)
                EmitirComentarioCercano(contextoAyudaActual);

            // 3. Escalón 120 s (solo Completa): el hilo se inclina hacia la pista útil.
            ActualizarInclinacionHiloAyuda(paso.HiloInclinadoActivo, contextoAyudaActual);

            // 4 y 5. Escalones 180 s (indicación concreta) y 300 s (oferta voluntaria de localizar).
            usaMandoAyuda = DetectarMandoParaAyuda(usaMandoAyuda);
            if (paso.OfertaLocalizarActiva)
            {
                if (!ofertaMostradaEnFotogramaAnterior)
                {
                    fotogramaInicioOferta = Time.frameCount;
                    ofertaMostradaEnFotogramaAnterior = true;
                }

                ProcesarEntradaOfertaAyuda();

                if (escaleraAyuda.OfertaLocalizarActiva && interfazAyuda)
                {
                    IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
                    ContrasteDeTinta contraste = OpcionesDelJuego.Contraste;
                    if (!ofertaCacheValida ||
                        ofertaCacheMando != usaMandoAyuda ||
                        ofertaCacheIdioma != idioma ||
                        ofertaCacheContraste != contraste ||
                        ofertaCacheVersionControles != versionControlesAyuda)
                    {
                        ofertaCacheValida = true;
                        ofertaCacheMando = usaMandoAyuda;
                        ofertaCacheIdioma = idioma;
                        ofertaCacheContraste = contraste;
                        ofertaCacheVersionControles = versionControlesAyuda;
                        ofertaCachePregunta = TextosDelJuego.Obtener("mercado.ayuda.oferta.pregunta");
                        string teclaAc = FormatearTeclaAyuda(MapaDeControles.EtiquetaControl(RutaAceptarOfertaActual(usaMandoAyuda)));
                        string teclaRe = FormatearTeclaAyuda(MapaDeControles.EtiquetaControl(RutaRechazarOfertaActual(usaMandoAyuda)));
                        ofertaCacheAceptar = TextosDelJuego.Formatear("mercado.ayuda.oferta.aceptar", teclaAc);
                        ofertaCacheRechazar = TextosDelJuego.Formatear("mercado.ayuda.oferta.rechazar", teclaRe);
                    }
                    interfazAyuda.MostrarOferta(ofertaCachePregunta, ofertaCacheAceptar, ofertaCacheRechazar, dt);
                }
            }
            else
            {
                ofertaMostradaEnFotogramaAnterior = false;
                if (paso.IndicacionConcretaActiva && interfazAyuda)
                {
                    string textoInd = ConstruirTextoIndicacionConcreta(contextoAyudaActual, usaMandoAyuda);
                    interfazAyuda.MostrarIndicacion(textoInd, dt);
                }
                else if (interfazAyuda)
                {
                    interfazAyuda.Ocultar();
                }
            }

            // Si la tarjeta de objetivo está desactivada pero el jugador aceptó localizar, muestra el aro abierto de respaldo.
            bool usarAroRespaldo = paso.SenalarLugarActivo &&
                                   !(gestor && gestor.TarjetaObjetivo && gestor.TarjetaObjetivo.Visible);
            if (interfazAyuda)
            {
                interfazAyuda.ActualizarAroRespaldo(
                    usarAroRespaldo,
                    contextoAyudaActual.DestinoTransform,
                    camaraEscena ? camaraEscena : Camera.main);
            }

            if (ofertaAntes != escaleraAyuda.OfertaLocalizarActiva ||
                senalarAntes != escaleraAyuda.SenalarLugarActivo ||
                (paso.SenalarLugarActivo && ultimoLugarSenalado != contextoAyudaActual.DestinoTransform))
            {
                ActualizarObjetivo(notificarSiCambia: true);
            }
            SincronizarCursorYGuiaDeAyuda();
        }

        bool DebeSenalarLugarDeAyuda() =>
            OpcionesDelJuego.AyudaMercado == ModoAyudaMercado.Completa &&
            escaleraAyuda.SenalarLugarActivo;

        Transform CalcularLugarDeAyudaContextual()
        {
            ContextoAyudaMercado ctx = ResolverContextoDeAyuda();
            return ctx.DestinoTransform;
        }

        void AceptarOfertaDeAyuda()
        {
            if (!escaleraAyuda.AceptarOferta()) return;
            ofertaMostradaEnFotogramaAnterior = false;
            if (interfazAyuda) interfazAyuda.Ocultar();
            SincronizarCursorYGuiaDeAyuda();
            ActualizarObjetivo(notificarSiCambia: true);
        }

        void RechazarOfertaDeAyuda()
        {
            if (!escaleraAyuda.RechazarOferta()) return;
            ofertaMostradaEnFotogramaAnterior = false;
            if (interfazAyuda)
            {
                interfazAyuda.Ocultar();
                interfazAyuda.ActualizarAroRespaldo(false, null, null);
            }
            SincronizarCursorYGuiaDeAyuda();
            ActualizarObjetivo(notificarSiCambia: true);
        }

        void ProcesarEntradaOfertaAyuda()
        {
            if (Time.frameCount <= fotogramaInicioOferta) return;

            if (accionAceptarOferta != null && accionAceptarOferta.WasPerformedThisFrame())
            {
                AceptarOfertaDeAyuda();
                return;
            }
            if (accionRechazarOferta != null && accionRechazarOferta.WasPerformedThisFrame())
            {
                RechazarOfertaDeAyuda();
            }
        }

        void EmitirIndicioAmbiental(ContextoAyudaMercado ctx)
        {
            if (ctx.Situacion == SituacionAyudaMercado.Ninguna) return;

            if (ctx.OficioObjetivo)
                ctx.OficioObjetivo.SenalarPista(4.5f);

            if (ctx.Situacion == SituacionAyudaMercado.PezCualquieraEnMano && dibujoLlevado)
                dibujoLlevado.FijarFoco(0.95f, halo: 0.90f);
            else if (ctx.Situacion == SituacionAyudaMercado.DibujoUtilSuelto && ctx.DestinoTransform &&
                     ctx.DestinoTransform.TryGetComponent(out DibujoSueltoMercado dibSuelto))
                dibSuelto.FijarFoco(1f, halo: 1f);

            if (efectosAyuda)
                efectosAyuda.DispararPulsoAmbiental(ctx.DestinoTransform, ctx.DestinoMundo, ctx.TirableObjetivo);

            if (ctx.ClipAmbiental)
                ReproducirSfx(ctx.ClipAmbiental, 0.44f);
        }

        void EmitirComentarioCercano(ContextoAyudaMercado ctx)
        {
            if (!figura || !globos || string.IsNullOrEmpty(ctx.ClaveComentario)) return;

            Transform persona = BuscarPersonaParaComentarioDeAyuda(figura.transform.position, out CompradorDelMercado comprador);
            if (!persona) return;

            if (comprador)
                comprador.PararseYMirarHacia(ctx.DestinoMundo, 4.5f);

            globos.Mostrar(ctx.ClaveComentario, persona, Vector3.up * 2.58f, 4.8f);
        }

        Transform BuscarPersonaParaComentarioDeAyuda(Vector3 posFig, out CompradorDelMercado compradorElegido)
        {
            compradorElegido = null;
            Transform mejor = null;
            float menorDist = float.PositiveInfinity;

            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c || !c.gameObject.activeInHierarchy || c.EnIntercambio) continue;
                float d = DistanciaXZ(c.transform.position, posFig);
                if (d < menorDist)
                {
                    menorDist = d;
                    mejor = c.transform;
                    compradorElegido = c;
                }
            }

            FiguranteConversacion figCercano = conversaciones.BuscarFiguranteMasCercano(posFig, out float distFig);
            if (figCercano && distFig < menorDist)
            {
                menorDist = distFig;
                mejor = figCercano.transform;
                compradorElegido = null;
            }

            if (!mejor)
            {
                for (int i = 0; i < puestos.Count; i++)
                {
                    if (EstaEnTrato(puestos[i])) continue;
                    Transform ancla = BuscarAnclaVendedorDePuesto(puestos[i]);
                    if (!ancla) continue;
                    float d = DistanciaXZ(ancla.position, posFig);
                    if (d < menorDist)
                    {
                        menorDist = d;
                        mejor = ancla;
                        compradorElegido = null;
                    }
                }
            }

            return mejor;
        }

        void ActualizarInclinacionHiloAyuda(bool activo, ContextoAyudaMercado ctx)
        {
            if (!activo || !figura || !hiloFigura || ctx.Situacion == SituacionAyudaMercado.Ninguna)
            {
                SoltarHiloDeAyuda();
                if (efectosAyuda) efectosAyuda.ActualizarHebraAuxiliar(false, Vector3.zero, Vector3.zero);
                return;
            }

            Vector3 origen = hiloFigura.OrigenMundo;
            Vector3 hacia = ctx.DestinoMundo - origen;
            hacia.y = 0f;
            if (hacia.sqrMagnitude < 0.04f)
            {
                SoltarHiloDeAyuda();
                if (efectosAyuda) efectosAyuda.ActualizarHebraAuxiliar(false, Vector3.zero, Vector3.zero);
                return;
            }

            Vector3 dir = hacia.normalized;
            bool puedeGuiarHiloPrincipal = dibujoLlevado == null &&
                                           relojLatigazo <= 0f &&
                                           tirables.Enfocada == null;

            if (puedeGuiarHiloPrincipal)
            {
                hiloFigura.SolicitarAtraccionPunta(duenoHiloAyuda, origen + dir * 2.45f + Vector3.up * 0.22f);
                hiloControladoPorAyuda = true;
                if (efectosAyuda) efectosAyuda.ActualizarHebraAuxiliar(false, Vector3.zero, Vector3.zero);
            }
            else
            {
                SoltarHiloDeAyuda();
                if (efectosAyuda)
                    efectosAyuda.ActualizarHebraAuxiliar(true, origen, ctx.DestinoMundo);
            }
        }

        void SoltarHiloDeAyuda()
        {
            if (!hiloControladoPorAyuda) return;
            hiloControladoPorAyuda = false;
            if (hiloFigura)
                hiloFigura.SoltarAtraccionPunta(duenoHiloAyuda);
        }

        ContextoAyudaMercado ResolverContextoDeAyuda()
        {
            Vector3 posFig = figura ? figura.transform.position : Vector3.zero;

            // 1. Salida abierta.
            if (EstadoProgreso.Terminado)
            {
                Transform sal = gestor && gestor.SalidaActiva ? gestor.SalidaActiva.transform : null;
                return new ContextoAyudaMercado
                {
                    Situacion = SituacionAyudaMercado.SalidaAbierta,
                    Huella = "salida",
                    ClaveComentario = "mercado.ayuda.voz.salida",
                    ClaveIndicacion = "mercado.ayuda.ind.salida",
                    DestinoTransform = sal,
                    DestinoMundo = sal ? sal.position + Vector3.up * 1.5f : new Vector3(0f, 1.5f, 44.5f),
                    ClipAmbiental = sfxContenta,
                    UsaControlMover = true,
                };
            }

            // 2. Silueta amenazando un letrero.
            if (silueta && silueta.Activa && silueta.AmenazandoLetrero && !SiluetaSiguiendoSenueloPez)
            {
                string idObj = silueta.Logica.IdSignoObjetivo ?? string.Empty;
                if (!huellasSiluetaCache.TryGetValue(idObj, out string huellaSil))
                {
                    huellaSil = "silueta:" + idObj;
                    huellasSiluetaCache[idObj] = huellaSil;
                }
                return new ContextoAyudaMercado
                {
                    Situacion = SituacionAyudaMercado.SiluetaEnCamino,
                    Huella = huellaSil,
                    ClaveComentario = "mercado.ayuda.voz.silueta",
                    ClaveIndicacion = "mercado.ayuda.ind.silueta",
                    DestinoTransform = silueta.transform,
                    DestinoMundo = silueta.Posicion + Vector3.up * 1.25f,
                    ClipAmbiental = sfxHojas,
                };
            }

            // 3. Pez cualquiera en la mano: explicar que no sirve y dónde soltarlo.
            if (dibujoLlevado && dibujoLlevado.Definicion.esAmbiguo)
            {
                Vector3 puntoSoltar = CalcularPuntoParaSoltarPez(posFig);
                if (anclaSoltarPezAyuda) anclaSoltarPezAyuda.position = puntoSoltar;
                string idPez = dibujoLlevado.IdDibujo ?? string.Empty;
                if (!huellasPezCache.TryGetValue(idPez, out string huellaPez))
                {
                    huellaPez = "pez:" + idPez;
                    huellasPezCache[idPez] = huellaPez;
                }
                return new ContextoAyudaMercado
                {
                    Situacion = SituacionAyudaMercado.PezCualquieraEnMano,
                    Huella = huellaPez,
                    ClaveComentario = "mercado.ayuda.voz.pez",
                    ClaveIndicacion = "mercado.ayuda.ind.pez",
                    DestinoTransform = anclaSoltarPezAyuda,
                    DestinoMundo = puntoSoltar,
                    ClipAmbiental = sfxArrugar,
                };
            }

            // 4. Hoja buena en la mano: señalar el oficio al que corresponde (nunca el nombre del cartel).
            if (dibujoLlevado && tabla != null && tabla.BuscarAciertoDeDibujo(dibujoLlevado.IdDibujo, out ReglaAciertoPuesto acierto))
            {
                puestosPorId.TryGetValue(acierto.idSigno, out PuestoMercadoJuego dest);
                oficiosPorIdAyuda.TryGetValue(acierto.idSigno, out OficioDePuesto oficio);
                Transform anclaDest = oficio ? oficio.PuntoPista : (dest != null ? dest.AnclaDelLetrero(contenedorHuecos) : null);
                Vector3 posDest = anclaDest ? anclaDest.position : (dest != null ? dest.PosicionLetreroMundo : posFig + Vector3.forward * 4f);

                if (!huellasHojaCache.TryGetValue(dibujoLlevado.IdDibujo, out string huellaHoja))
                {
                    huellaHoja = "hoja:" + dibujoLlevado.IdDibujo + ":" + acierto.idSigno;
                    huellasHojaCache[dibujoLlevado.IdDibujo] = huellaHoja;
                }

                return new ContextoAyudaMercado
                {
                    Situacion = SituacionAyudaMercado.HojaBuenaEnMano,
                    Huella = huellaHoja,
                    ClaveComentario = ClaveVozOficioParaSigno(acierto.idSigno),
                    ClaveIndicacion = ClaveIndOficioParaSigno(acierto.idSigno),
                    DestinoTransform = anclaDest,
                    DestinoMundo = posDest,
                    OficioObjetivo = oficio,
                    ClipAmbiental = ClipAmbientalDeOficio(acierto.idSigno),
                };
            }

            // 5. Dibujo útil ya suelto en el mercado (esperando ser recogido).
            DibujoSueltoMercado dibujoSuelto = BuscarDibujoUtilSueltoMasCercano(posFig);
            if (dibujoSuelto)
            {
                string idSuelto = dibujoSuelto.IdDibujo ?? string.Empty;
                if (!huellasSueltoCache.TryGetValue(idSuelto, out string huellaSuelto))
                {
                    huellaSuelto = "suelto:" + idSuelto;
                    huellasSueltoCache[idSuelto] = huellaSuelto;
                }
                return new ContextoAyudaMercado
                {
                    Situacion = SituacionAyudaMercado.DibujoUtilSuelto,
                    Huella = huellaSuelto,
                    ClaveComentario = "mercado.ayuda.voz.dibujo_suelto",
                    ClaveIndicacion = "mercado.ayuda.ind.dibujo_suelto",
                    DestinoTransform = dibujoSuelto.transform,
                    DestinoMundo = dibujoSuelto.PosicionCaptura,
                    ClipAmbiental = sfxAtrapar,
                };
            }

            // 6. Sin nada en la mano: la búsqueda abierta más cercana con el escondite real de esta partida.
            IBusquedaDelMercado cercana = busquedas.BusquedaMasCercanaSinResolver(posFig, EstadoProgreso);
            if (cercana != null)
                return ConstruirContextoDeBusqueda(cercana);

            return default;
        }

        CosaTirable ResolverTirableDePuntoAyuda(Transform punto)
        {
            if (!punto) return null;
            if (tirablesPorTransformAyuda.TryGetValue(punto, out CosaTirable enCache))
                return enCache;
            CosaTirable encontrado = punto.GetComponentInParent<CosaTirable>();
            tirablesPorTransformAyuda[punto] = encontrado;
            return encontrado;
        }

        ContextoAyudaMercado ConstruirContextoDeBusqueda(IBusquedaDelMercado busqueda)
        {
            Transform punto = busqueda.PuntoDeAyuda;
            Vector3 pos = busqueda.PosicionDelEscondite;
            CosaTirable tirable = ResolverTirableDePuntoAyuda(punto);

            switch (busqueda.IdBusqueda)
            {
                case "gaviota":
                {
                    string claveZona, claveVoz;
                    if (pos.x < -6.5f)
                    {
                        claveZona = "mercado.ayuda.zona.gaviota_oeste";
                        claveVoz = "mercado.ayuda.voz.gaviota_oeste";
                    }
                    else if (Mathf.Abs(pos.x + 2.2f) < 1.2f && Mathf.Abs(pos.z - 6.2f) < 1.5f)
                    {
                        claveZona = "mercado.ayuda.zona.gaviota_barril";
                        claveVoz = "mercado.ayuda.voz.gaviota_barril";
                    }
                    else
                    {
                        claveZona = "mercado.ayuda.zona.gaviota_cestas";
                        claveVoz = "mercado.ayuda.voz.gaviota_cestas";
                    }

                    int idxG = busqueda.IndiceGanador;
                    string huellaG = (uint)idxG < (uint)HuellasGaviota.Length ? HuellasGaviota[idxG] : "busq:gaviota";

                    return new ContextoAyudaMercado
                    {
                        Situacion = SituacionAyudaMercado.BusquedaAbierta,
                        Huella = huellaG,
                        IdBusqueda = busqueda.IdBusqueda,
                        ClaveZona = claveZona,
                        ClaveComentario = claveVoz,
                        ClaveIndicacion = "mercado.ayuda.ind.gaviota",
                        DestinoTransform = punto,
                        DestinoMundo = pos,
                        TirableObjetivo = tirable,
                        ClipAmbiental = bancoSonido != null ? bancoSonido.gaviotaPapel : sfxAtrapar,
                    };
                }

                case "sarten":
                {
                    bool huyendo = busquedas.Sarten != null && busquedas.Sarten.Huyendo;
                    if (huyendo)
                    {
                        return new ContextoAyudaMercado
                        {
                            Situacion = SituacionAyudaMercado.BusquedaAbierta,
                            Huella = "busq:sarten:rodando",
                            IdBusqueda = busqueda.IdBusqueda,
                            ClaveComentario = "mercado.ayuda.voz.sarten_rodando",
                            ClaveIndicacion = "mercado.ayuda.ind.sarten_rodando",
                            DestinoTransform = punto,
                            DestinoMundo = pos,
                            ClipAmbiental = bancoSonido != null ? bancoSonido.sorpresaRodar : sfxAtrapar,
                        };
                    }

                    bool ladoOeste = busqueda.IndiceGanador < 4;
                    bool probada = busquedas.Sarten != null && busquedas.Sarten.SartenMudaDelatadaPorSonido;
                    int idxS = busqueda.IndiceGanador;
                    string[] tablaS = probada ? HuellasSartenProbada : HuellasSartenSinProbar;
                    string huellaS = (uint)idxS < (uint)tablaS.Length ? tablaS[idxS] : "busq:sarten";

                    return new ContextoAyudaMercado
                    {
                        Situacion = SituacionAyudaMercado.BusquedaAbierta,
                        Huella = huellaS,
                        IdBusqueda = busqueda.IdBusqueda,
                        ClaveZona = ladoOeste ? "mercado.ayuda.zona.cuerda_oeste" : "mercado.ayuda.zona.cuerda_este",
                        ClaveComentario = probada
                            ? LogicaUltimoPuestoMercado.ClaveSartenProbada
                            : ladoOeste ? "mercado.ayuda.voz.sarten_oeste" : "mercado.ayuda.voz.sarten_este",
                        ClaveIndicacion = "mercado.ayuda.ind.sarten",
                        DestinoTransform = punto,
                        DestinoMundo = pos,
                        TirableObjetivo = tirable,
                        ClipAmbiental = bancoSonido != null ? bancoSonido.sartenMuda : sfxAtrapar,
                    };
                }

                case "hielo":
                {
                    string claveZona, claveVoz;
                    if (pos.x < -12.0f) { claveZona = "mercado.ayuda.zona.callejon_oeste"; claveVoz = "mercado.ayuda.voz.hielo_callejon_oeste"; }
                    else if (pos.x > 12.0f) { claveZona = "mercado.ayuda.zona.orilla_este"; claveVoz = "mercado.ayuda.voz.hielo_orilla_este"; }
                    else if (pos.z < 19.0f && pos.x < 0f) { claveZona = "mercado.ayuda.zona.nave_entrada_oeste"; claveVoz = "mercado.ayuda.voz.hielo_nave_entrada_oeste"; }
                    else if (pos.z < 19.0f) { claveZona = "mercado.ayuda.zona.nave_entrada_este"; claveVoz = "mercado.ayuda.voz.hielo_nave_entrada_este"; }
                    else if (pos.z >= 29.0f) { claveZona = "mercado.ayuda.zona.nave_fondo_oeste"; claveVoz = "mercado.ayuda.voz.hielo_nave_fondo_oeste"; }
                    else { claveZona = "mercado.ayuda.zona.nave_centro_este"; claveVoz = "mercado.ayuda.voz.hielo_nave_centro_este"; }

                    int idxH = busqueda.IndiceGanador;
                    string huellaH = (uint)idxH < (uint)HuellasHielo.Length ? HuellasHielo[idxH] : "busq:hielo";

                    return new ContextoAyudaMercado
                    {
                        Situacion = SituacionAyudaMercado.BusquedaAbierta,
                        Huella = huellaH,
                        IdBusqueda = busqueda.IdBusqueda,
                        ClaveZona = claveZona,
                        ClaveComentario = claveVoz,
                        ClaveIndicacion = "mercado.ayuda.ind.hielo",
                        DestinoTransform = punto,
                        DestinoMundo = pos,
                        TirableObjetivo = tirable,
                        ClipAmbiental = bancoSonido != null ? bancoSonido.frio : sfxAtrapar,
                    };
                }

                case "pescado-en-agua":
                {
                    int balde = busquedas.PescadoAgua != null ? busquedas.PescadoAgua.BaldeActualDelPez : 0;
                    bool filaInterior = balde < 3;
                    string huellaA = (uint)balde < (uint)HuellasAgua.Length ? HuellasAgua[balde] : "busq:agua";

                    return new ContextoAyudaMercado
                    {
                        Situacion = SituacionAyudaMercado.BusquedaAbierta,
                        Huella = huellaA,
                        IdBusqueda = busqueda.IdBusqueda,
                        ClaveZona = filaInterior ? "mercado.ayuda.zona.baldes_interior" : "mercado.ayuda.zona.baldes_exterior",
                        ClaveComentario = filaInterior ? "mercado.ayuda.voz.agua_interior" : "mercado.ayuda.voz.agua_exterior",
                        ClaveIndicacion = "mercado.ayuda.ind.agua",
                        DestinoTransform = punto,
                        DestinoMundo = pos,
                        TirableObjetivo = tirable,
                        ClipAmbiental = bancoSonido != null ? bancoSonido.sorpresaChapoteo : sfxAtrapar,
                    };
                }

                default: // "toldos-seco"
                {
                    int sufId;
                    string claveZona, claveVoz;
                    if (pos.x > 12.0f) { sufId = 0; claveZona = "mercado.ayuda.zona.orilla_este"; claveVoz = "mercado.ayuda.voz.toldos_orilla_este"; }
                    else if (pos.x < -5.0f) { sufId = 1; claveZona = "mercado.ayuda.zona.nave_lado_oeste"; claveVoz = "mercado.ayuda.voz.toldos_nave_lado_oeste"; }
                    else if (pos.x > 5.0f) { sufId = 2; claveZona = "mercado.ayuda.zona.nave_lado_este"; claveVoz = "mercado.ayuda.voz.toldos_nave_lado_este"; }
                    else if (pos.z > 30.0f) { sufId = 3; claveZona = "mercado.ayuda.zona.nave_fondo_centro"; claveVoz = "mercado.ayuda.voz.toldos_nave_fondo_centro"; }
                    else { sufId = 4; claveZona = "mercado.ayuda.zona.nave_entrada_centro"; claveVoz = "mercado.ayuda.voz.toldos_nave_entrada_centro"; }

                    int claveToldo = busqueda.IndiceGanador * 8 + sufId;
                    if (!huellasToldosCache.TryGetValue(claveToldo, out string huellaT))
                    {
                        huellaT = $"busq:toldos:{busqueda.IndiceGanador}:{sufId}";
                        huellasToldosCache[claveToldo] = huellaT;
                    }

                    return new ContextoAyudaMercado
                    {
                        Situacion = SituacionAyudaMercado.BusquedaAbierta,
                        Huella = huellaT,
                        IdBusqueda = busqueda.IdBusqueda,
                        ClaveZona = claveZona,
                        ClaveComentario = claveVoz,
                        ClaveIndicacion = "mercado.ayuda.ind.toldos",
                        DestinoTransform = punto,
                        DestinoMundo = pos,
                        TirableObjetivo = tirable,
                        ClipAmbiental = bancoSonido != null ? bancoSonido.tirarToldo : sfxAtrapar,
                    };
                }
            }
        }

        string ConstruirTextoIndicacionConcreta(ContextoAyudaMercado ctx, bool mando)
        {
            if (string.IsNullOrEmpty(ctx.ClaveIndicacion)) return string.Empty;

            IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
            ContrasteDeTinta contraste = OpcionesDelJuego.Contraste;
            if (indCacheVersionControles == versionControlesAyuda &&
                indCacheMando == mando &&
                indCacheIdioma == idioma &&
                indCacheContraste == contraste &&
                indCacheSituacion == ctx.Situacion &&
                string.Equals(indCacheClave, ctx.ClaveIndicacion, StringComparison.Ordinal) &&
                string.Equals(indCacheZona, ctx.ClaveZona, StringComparison.Ordinal))
            {
                return indCacheTexto;
            }

            string teclaActuar = FormatearTeclaAyuda(EtiquetasDeGuia.De(
                ctx.Situacion == SituacionAyudaMercado.PezCualquieraEnMano ? AccionControl.SoltarDibujo : AccionControl.Encuadrar, mando));
            string resultado;
            if (ctx.UsaControlMover)
            {
                string teclaMover = FormatearTeclaAyuda(EtiquetasDeGuia.Mover(mando));
                resultado = TextosDelJuego.Formatear(ctx.ClaveIndicacion, teclaActuar, teclaMover);
            }
            else
            {
                string zona = string.IsNullOrEmpty(ctx.ClaveZona) ? string.Empty : TextosDelJuego.Obtener(ctx.ClaveZona);
                resultado = TextosDelJuego.Formatear(ctx.ClaveIndicacion, teclaActuar, zona);
            }

            indCacheClave = ctx.ClaveIndicacion;
            indCacheZona = ctx.ClaveZona;
            indCacheSituacion = ctx.Situacion;
            indCacheMando = mando;
            indCacheIdioma = idioma;
            indCacheContraste = contraste;
            indCacheVersionControles = versionControlesAyuda;
            indCacheTexto = resultado;
            return resultado;
        }

        static string FormatearTeclaAyuda(string etiqueta)
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            string hex = alto ? "#050508" : "#8A2036";
            return $"<b><color={hex}>{etiqueta}</color></b>";
        }

        DibujoSueltoMercado BuscarDibujoUtilSueltoMasCercano(Vector3 posFig)
        {
            DibujoSueltoMercado mejor = null;
            float menor = float.PositiveInfinity;
            for (int i = 0; i < dibujos.Count; i++)
            {
                DibujoSueltoMercado d = dibujos[i];
                if (!d || !d.PuedeSerAtrapado || d.Definicion.esAmbiguo || d.Definicion.esOpcional) continue;
                if (tabla != null && tabla.BuscarAciertoDeDibujo(d.IdDibujo, out ReglaAciertoPuesto r) && EstaRehecho(r.idSigno))
                    continue;
                float dist = DistanciaXZ(posFig, d.PosicionCaptura);
                if (dist < menor)
                {
                    menor = dist;
                    mejor = d;
                }
            }
            return mejor;
        }

        Vector3 CalcularPuntoParaSoltarPez(Vector3 posFig)
        {
            Vector3 mejor = PuntosDespejadosSoltarPez[1];
            float menor = float.PositiveInfinity;
            for (int i = 0; i < PuntosDespejadosSoltarPez.Length; i++)
            {
                float d = DistanciaXZ(posFig, PuntosDespejadosSoltarPez[i]);
                if (d < menor)
                {
                    menor = d;
                    mejor = PuntosDespejadosSoltarPez[i];
                }
            }
            return mejor;
        }

        static string ClaveVozOficioParaSigno(string idSigno) => idSigno switch
        {
            "umbral-cestas" => "mercado.ayuda.voz.oficio.cestas",
            "frito" => "mercado.ayuda.voz.oficio.frito",
            "hielo" => "mercado.ayuda.voz.oficio.hielo",
            "vivo" => "mercado.ayuda.voz.oficio.vivo",
            "seco" => "mercado.ayuda.voz.oficio.seco",
            "toldos" => "mercado.ayuda.voz.oficio.toldos",
            _ => "mercado.ayuda.voz.oficio.seco",
        };

        static string ClaveIndOficioParaSigno(string idSigno) => idSigno switch
        {
            "umbral-cestas" => "mercado.ayuda.ind.oficio.cestas",
            "frito" => "mercado.ayuda.ind.oficio.frito",
            "hielo" => "mercado.ayuda.ind.oficio.hielo",
            "vivo" => "mercado.ayuda.ind.oficio.vivo",
            "seco" => "mercado.ayuda.ind.oficio.seco",
            "toldos" => "mercado.ayuda.ind.oficio.toldos",
            _ => "mercado.ayuda.ind.oficio.seco",
        };

        AudioClip ClipAmbientalDeOficio(string idSigno) => idSigno switch
        {
            "umbral-cestas" => bancoSonido != null ? bancoSonido.tirarGaviota : sfxColgar,
            "frito" => bancoSonido != null ? bancoSonido.sartenSuena : sfxColgar,
            "hielo" => bancoSonido != null ? bancoSonido.frio : sfxColgar,
            "vivo" => bancoSonido != null ? bancoSonido.sorpresaChapoteo : sfxColgar,
            "seco" => bancoSonido != null ? bancoSonido.tirarToldo : sfxColgar,
            "toldos" => bancoSonido != null ? bancoSonido.tirarToldo : sfxColgar,
            _ => sfxColgar,
        };

        void RecopilarOficiosParaAyuda()
        {
            oficiosPorIdAyuda.Clear();
            OficioDePuesto[] encontrados = transform.parent
                ? transform.parent.GetComponentsInChildren<OficioDePuesto>(true)
                : FindObjectsByType<OficioDePuesto>(FindObjectsSortMode.None);
            for (int i = 0; i < encontrados.Length; i++)
            {
                OficioDePuesto o = encontrados[i];
                if (o && !string.IsNullOrEmpty(o.IdSigno))
                    oficiosPorIdAyuda[o.IdSigno] = o;
            }
        }

        void ReconstruirAtajosOfertaAyuda()
        {
            versionControlesAyuda++;
            ofertaCacheValida = false;
            LiberarAtajosOfertaAyuda();
            OpcionesDelJuego.AsegurarInicializado();
            MapaDeControles mapa = OpcionesDelJuego.Controles;

            rutaAceptarTeclado = ElegirRutaLibre(mapa, DispositivoControl.Teclado, CandidatosAceptarTeclado, null);
            rutaRechazarTeclado = ElegirRutaLibre(mapa, DispositivoControl.Teclado, CandidatosRechazarTeclado, rutaAceptarTeclado);
            rutaAceptarMando = ElegirRutaLibre(mapa, DispositivoControl.Mando, CandidatosAceptarMando, null);
            rutaRechazarMando = ElegirRutaLibre(mapa, DispositivoControl.Mando, CandidatosRechazarMando, rutaAceptarMando);

            accionAceptarOferta = new InputAction("AceptarAyudaMercado", InputActionType.Button);
            accionAceptarOferta.AddBinding(rutaAceptarTeclado);
            if (string.Equals(rutaAceptarTeclado, "<Keyboard>/enter", StringComparison.OrdinalIgnoreCase))
                accionAceptarOferta.AddBinding("<Keyboard>/numpadEnter");
            accionAceptarOferta.AddBinding(rutaAceptarMando);
            accionAceptarOferta.Enable();

            accionRechazarOferta = new InputAction("RechazarAyudaMercado", InputActionType.Button);
            accionRechazarOferta.AddBinding(rutaRechazarTeclado);
            accionRechazarOferta.AddBinding(rutaRechazarMando);
            accionRechazarOferta.Enable();
        }

        void LiberarAtajosOfertaAyuda()
        {
            if (accionAceptarOferta != null)
            {
                accionAceptarOferta.Disable();
                accionAceptarOferta.Dispose();
                accionAceptarOferta = null;
            }
            if (accionRechazarOferta != null)
            {
                accionRechazarOferta.Disable();
                accionRechazarOferta.Dispose();
                accionRechazarOferta = null;
            }
        }

        static string ElegirRutaLibre(MapaDeControles mapa, DispositivoControl disp, string[] candidatos, string evitar)
        {
            AccionControl[] usadasEnRecorrido =
            {
                AccionControl.MoverArriba, AccionControl.MoverAbajo,
                AccionControl.MoverIzquierda, AccionControl.MoverDerecha,
                AccionControl.Encuadrar, AccionControl.Saltar,
                AccionControl.HacerseMancha, AccionControl.Pausa,
                AccionControl.SoltarDibujo,
                AccionControl.CamaraIzquierda, AccionControl.CamaraDerecha,
                AccionControl.CamaraArriba, AccionControl.CamaraAbajo,
            };

            for (int i = 0; i < candidatos.Length; i++)
            {
                string cand = candidatos[i];
                if (!string.IsNullOrEmpty(evitar) && string.Equals(cand, evitar, StringComparison.OrdinalIgnoreCase))
                    continue;
                bool ocupada = false;
                for (int j = 0; j < usadasEnRecorrido.Length; j++)
                {
                    if (string.Equals(mapa.ObtenerRuta(usadasEnRecorrido[j], disp), cand, StringComparison.OrdinalIgnoreCase))
                    {
                        ocupada = true;
                        break;
                    }
                }
                if (!ocupada) return cand;
            }
            return candidatos[0];
        }

        static bool DetectarMandoParaAyuda(bool anterior)
        {
            Gamepad pad = Gamepad.current;
            Keyboard kb = Keyboard.current;
            Mouse raton = Mouse.current;
            if (pad != null && kb == null && raton == null) return true;
            if (pad != null && (pad.buttonNorth.isPressed || pad.buttonEast.isPressed ||
                                pad.buttonWest.isPressed || pad.rightShoulder.isPressed))
                return true;
            return EtiquetasDeGuia.DetectarMando(anterior);
        }
    }
}
