using System;
using System.Collections.Generic;
using PortSemblant.Comun;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;
using ControladorSilueta = PortSemblant.Silueta.ControladorSilueta;
using OrientacionVisualSilueta = PortSemblant.Silueta.OrientacionVisualSilueta;
using SiluetaTipoGesto = PortSemblant.Silueta.TipoGestoEco;

namespace PortSemblant.Mundos
{
    /// <summary>
    /// Juego en calle del Barrio Viejo (Mundo 5 · Dudar · «La que me copia»):
    /// hereda de <see cref="JuegoDeBarrioBase"/> (<c>PortSemblant.Comun</c>) e integra el cuerpo oficial
    /// <see cref="ControladorSilueta"/> (<c>PortSemblant.Silueta</c>) en modo <c>EcoBarrioViejo</c>.
    /// Se juega caminando con la línea de tinta y un botón, sin detener el mundo, conservando íntegras
    /// las dos noches de <see cref="EscenaDeCasaBarrioViejo"/>, <c>Grisalla_Empaste</c> y <see cref="GestoHiloSueltoBarrioViejo"/>.
    /// </summary>
    [DefaultExecutionOrder(6)]
    public sealed class JuegoDelBarrioViejo : JuegoDeBarrioBase
    {
        const float RadioZonaPatio = 11.0f;
        const float RadioZonaCarnaval = 11.5f;
        const float RadioZonaTaller = 11.0f;
        const float RadioZonaCasa = 12.0f;

        const float RadioPlacaPatio = 1.75f;
        const float RadioAccionPlacaPatio = 2.85f;
        const float RadioEcoEnPlacaA = 2.15f;
        const float MargenSostenEcoNormal = 0.95f;
        const float MargenSostenEcoReducido = 1.55f;

        const float RadioCorregirCartelCarnaval = 3.80f;
        const float RadioCorregirCartelTaller = 3.60f;
        const float RadioPoseTaller = 1.65f;
        const float RadioSoltarEnCasa = 5.40f;
        const float RadioAtarEnCasa = 4.20f;
        const float ZetaMinAtarEnCasa = 122.45f;

        const float DuracionMantenerParaSoltar = 0.36f;
        const float UmbralSilencioRumor = 14.0f;
        const float RadioHitoCallejero = 5.20f;

        static readonly Vector3[] HitosCallejeros =
        {
            new(0.0f, 0.0f, 24.0f),    // Pie de la rampa del mirador
            new(0.0f, 0.0f, 37.5f),    // Arco de entrada al barrio
            new(-2.5f, 0.0f, 57.0f),   // Curva entre Umbral y Carnaval
            new(-1.5f, 0.0f, 88.2f),   // Arco hacia el Taller de la Postal
            new(-5.5f, 0.0f, 106.0f),  // Curva hacia la Casa de la Postal
            new(-4.0f, 0.0f, 134.2f),  // Arco hacia el mirador del mar
        };

        [Header("Escenografía y sonido")]
        [SerializeField] EscenografiaJuegoBarrioViejo escenografia;
        [SerializeField] AudioClip clipSoltar;
        [SerializeField] AudioClip clipCopiaPapel;
        [SerializeField] AudioClip clipPulsoTambor;
        [SerializeField] AudioClip clipEcoChoque;
        [SerializeField] AudioClip clipPatioAbre;
        [SerializeField] AudioClip clipRespuestaAutonoma;

        AudioSource fuenteSfx;
        GestoHiloSueltoBarrioViejo gestoHiloSuelto;
        ControladorSilueta siluetaOficial;

        LogicaJuegoBarrioViejo logica;
        GrabadorDeEcoBarrio grabadorEco;

        float tiempoJuegoBarrio;
        float tiempoSostenidoActual;
        bool yaSoltoEnSostenido;

        // Estado vivo del eco y de las zonas.
        Vector3 posicionEcoActual;
        float giroEcoActual;
        bool ecoActivo;
        float relojMargenSostenA;
        float relojRetornoPatioCooldown;

        // Reloj de compás del Carnaval (4 tiempos).
        bool enCompasCarnaval;
        int pulsoActualCarnaval;
        float relojPulsoCarnaval;

        ZonaJuegoBarrio zonaActual = ZonaJuegoBarrio.Calle;
        ZonaJuegoBarrio zonaAnterior = ZonaJuegoBarrio.Calle;
        int ultimoHitoCallejero = -1;
        int ultimoVecesGestoHilo;
        EstadoGestoHilo ultimoEstadoGestoHilo = EstadoGestoHilo.Reposo;
        Vector3 ultimaPosRespuestaCalle;
        float relojCooldownRespuestaCalle;
        int respuestasCallejerasEmitidas;
        string ultimaClaveAhora = string.Empty;
        int ultimoHechos = -1;
        bool ultimoTerminado;
        bool rehaciendoDesdeEste;
        readonly HashSet<AudioClip> clipsRetenidos = new();

        public event Action<ResultadoAccionBarrio> AlOcurrirEvento;

        // ---- JuegoDeBarrioBase / IObjetivoDeBarrio ----
        public override string IdMundo => LogicaJuegoBarrioViejo.IdMundo;
        public override int OrdenMundo => 5;
        public override AccionDeLinea AccionPrincipal => AccionDeLinea.Soltar;
        public override bool BloquearEncuadreManual => true;
        public override string ClaveObjetivo => EscenografiaJuegoBarrioViejo.ResolverClaveOTexto(LogicaJuegoBarrioViejo.ClaveObjetivoBarrio);
        public override string ClaveAhora => EscenografiaJuegoBarrioViejo.ResolverClaveOTexto(ultimaClaveAhora);
        public override int Hechos => logica != null ? logica.Hechos : 0;
        public override int Total => LogicaJuegoBarrioViejo.TotalHitosBarrio;
        public override bool Terminado => logica != null && logica.Terminado;
        public override bool Listo => base.Listo && logica != null;

        // ---- Inspección para pruebas y pilotos perceptivos ----
        public LogicaJuegoBarrioViejo Logica => logica;
        public GrabadorDeEcoBarrio GrabadorEco => grabadorEco;
        public ControladorSilueta SiluetaOficial => siluetaOficial;
        public EscenografiaJuegoBarrioViejo Escenografia => escenografia;
        public ZonaJuegoBarrio ZonaActualFigura => zonaActual;
        public Vector3 PosicionEcoMundo => posicionEcoActual;
        public bool EcoActivo => ecoActivo;
        public int PulsoActualCarnaval => pulsoActualCarnaval;
        public bool EnCompasCarnaval => enCompasCarnaval;
        public int RespuestasCallejerasEmitidas => respuestasCallejerasEmitidas;

        public void PrepararEnEditor(
            EscenografiaJuegoBarrioViejo escenaVisual,
            AudioClip soltar,
            AudioClip papel,
            AudioClip tambor,
            AudioClip choque,
            AudioClip patioAbre,
            AudioClip respuesta)
        {
            escenografia = escenaVisual;
            clipSoltar = soltar;
            clipCopiaPapel = papel;
            clipPulsoTambor = tambor;
            clipEcoChoque = choque;
            clipPatioAbre = patioAbre;
            clipRespuestaAutonoma = respuesta;
        }

        // ---- Ciclo de vida JuegoDeBarrioBase ----

        protected override void AlActivar(ContextoDeBarrio contexto)
        {
            RetenerSonidos();

            fuenteSfx = GetComponent<AudioSource>();
            if (!fuenteSfx) fuenteSfx = gameObject.AddComponent<AudioSource>();
            fuenteSfx.playOnAwake = false;
            fuenteSfx.spatialBlend = 0f;

            gestoHiloSuelto = FindAnyObjectByType<GestoHiloSueltoBarrioViejo>();
            if (!escenografia)
                escenografia = GetComponent<EscenografiaJuegoBarrioViejo>() ?? gameObject.AddComponent<EscenografiaJuegoBarrioViejo>();

            int sem = ConfiguracionSemillaBarrio.NormalizarSemilla(SemillaActiva);
            SemillaActiva = sem;
            logica = new LogicaJuegoBarrioViejo(sem);
            grabadorEco = new GrabadorDeEcoBarrio(logica.Config.retrasoEcoSegundos);

            Vector3 posIni = contexto?.Figura ? contexto.Figura.transform.position : new Vector3(0f, 2.05f, 6.0f);
            float giroIni = contexto?.Figura ? contexto.Figura.transform.eulerAngles.y : 0f;
            grabadorEco.Reiniciar(posIni, giroIni, 0f);
            posicionEcoActual = posIni;
            giroEcoActual = giroIni;
            ecoActivo = false;
            tiempoJuegoBarrio = 0f;
            ReiniciarSeguimientoCalle(posIni);

            escenografia.Inicializar(logica.Config, transform.parent);
            InicializarSiluetaOficial();

            if (contexto?.Gestor)
            {
                contexto.Gestor.AlSignoRehecho -= AlSignoRehechoExterno;
                contexto.Gestor.AlSignoRehecho += AlSignoRehechoExterno;
            }

            SincronizarConSignosDeEscena();
            ActualizarObjetivoSiCambio();
        }

        protected override void OnDisable()
        {
            // Protege al recargar Base antes de descargar BarrioViejo (evita MissingReferenceException en Contexto.Hilo destruido).
            if (Activo && Contexto != null && (!Contexto.Hilo || !Contexto.Gestor))
            {
                AlDesactivar();
                return;
            }
            base.OnDisable();
        }

        protected override void AlDesactivar()
        {
            if (Contexto?.Gestor)
            {
                Contexto.Gestor.AlSignoRehecho -= AlSignoRehechoExterno;
                if (Contexto.Gestor.AvisoSimulacro)
                    Contexto.Gestor.AvisoSimulacro.Valor = 0f;
            }
            DesconectarEventosSilueta();
            if (siluetaOficial && siluetaOficial.Activa) siluetaOficial.Desactivar();
            escenografia?.OcultarTodo();
            LiberarSonidos();
        }

        protected override void AlReiniciarConSemilla(int semilla)
        {
            int sem = ConfiguracionSemillaBarrio.NormalizarSemilla(semilla);
            SemillaActiva = sem;
            logica ??= new LogicaJuegoBarrioViejo(sem);
            logica.Reiniciar(sem);

            grabadorEco ??= new GrabadorDeEcoBarrio(logica.Config.retrasoEcoSegundos);
            grabadorEco.ConfigurarRetraso(logica.Config.retrasoEcoSegundos);
            Vector3 posIni = Contexto?.Figura ? Contexto.Figura.transform.position : new Vector3(0f, 2.05f, 6.0f);
            float giroIni = Contexto?.Figura ? Contexto.Figura.transform.eulerAngles.y : 0f;
            grabadorEco.Reiniciar(posIni, giroIni, tiempoJuegoBarrio);
            posicionEcoActual = posIni;
            giroEcoActual = giroIni;
            ecoActivo = false;
            relojMargenSostenA = 0f;
            enCompasCarnaval = false;
            pulsoActualCarnaval = 0;
            relojPulsoCarnaval = 0f;
            ReiniciarSeguimientoCalle(posIni);

            if (siluetaOficial)
            {
                siluetaOficial.Desactivar();
                ConfigurarEcoSilueta();
            }

            escenografia?.AplicarConfiguracionSemilla(logica.Config);
            escenografia?.LimpiarCoreografias();
            SincronizarConSignosDeEscena();
            ActualizarObjetivoSiCambio();
        }

        public override string SerializarEstadoBarrio() =>
            logica != null ? logica.ExportarEstado().AJson() : string.Empty;

        public override void RestaurarEstadoBarrio(string estadoJson, DatosDeProgreso progreso)
        {
            EstadoBarrioViejoGuardado est = EstadoBarrioViejoGuardado.DesdeJson(estadoJson);
            if (est != null && est.semilla != 0)
                SemillaActiva = est.semilla;

            logica ??= new LogicaJuegoBarrioViejo(SemillaActiva);
            SincronizarConSignosDeEscena(est);
            ActualizarObjetivoSiCambio();
        }

        public override bool IntentarEjecutarAccionDeLinea(SolicitudAccionDeLinea solicitud)
        {
            if (!Activo || logica == null || Contexto?.Figura == null) return false;
            if (gestoHiloSuelto && gestoHiloSuelto.Disponible) return false;

            // Botón secundario (Q / DPad abajo) o Cancelar (clic derecho) -> soltar la línea directo.
            if (solicitud.PulsoSecundario || solicitud.PulsoCancelar)
            {
                yaSoltoEnSostenido = true;
                return PulsarSoltarLinea();
            }

            // En modo alternar un toque ejecuta la acción contextual sin tener que mantener.
            if (OpcionesDelJuego.AlternarTrazado)
            {
                if (solicitud.Pulso) return PulsarAccion();
                return false;
            }

            if (solicitud.Pulso)
            {
                tiempoSostenidoActual = 0f;
                yaSoltoEnSostenido = false;
                // En el Carnaval con compás vivo, marca el pulso al instante sin latencia al soltar.
                if (zonaActual == ZonaJuegoBarrio.Carnaval && enCompasCarnaval && !logica.Estado.carnavalResuelto)
                {
                    yaSoltoEnSostenido = true;
                    return PulsarAccion();
                }
                return true;
            }

            if (solicitud.SostenidaActiva && !yaSoltoEnSostenido && tiempoSostenidoActual >= DuracionMantenerParaSoltar && PermiteMantenerParaSoltar())
            {
                yaSoltoEnSostenido = true;
                return PulsarSoltarLinea();
            }

            if (solicitud.Solto)
            {
                bool ejecutar = !yaSoltoEnSostenido;
                tiempoSostenidoActual = 0f;
                yaSoltoEnSostenido = false;
                if (ejecutar) return PulsarAccion();
            }

            return false;
        }

        bool escenografiaMostrada;
        bool ecoSiluetaConfigurado;
        bool ultimoReducirEcoSilueta;
        float ultimoRetrasoEcoSilueta = -1f;

        protected override void AlActualizar(float dt, bool bloqueado)
        {
            if (logica == null || Contexto?.Figura == null) return;
            if (!escenografiaMostrada)
            {
                escenografia?.MostrarTodo();
                escenografiaMostrada = true;
            }

            if (!bloqueado)
            {
                tiempoJuegoBarrio += dt;
                if (Contexto.ControlLinea != null && Contexto.ControlLinea.SostenidaActiva)
                    tiempoSostenidoActual += dt;

                if (relojRetornoPatioCooldown > 0f)
                    relojRetornoPatioCooldown = Mathf.Max(0f, relojRetornoPatioCooldown - dt);

                Vector3 posFig = Contexto.Figura.transform.position;
                zonaActual = DetectarZona(posFig);

                ActualizarEcoYSilueta(dt, posFig);
                ActualizarRespuestasVivasDeCalle(dt, posFig);
                ActualizarDeteccionDePatioYCasa(dt, posFig);
                ActualizarCompasCarnaval(dt);
                ActualizarAvisoContextual(posFig);
                ActualizarAvisoSimulacro(posFig);
                ActualizarObjetivoSiCambio();
                escenografia?.ActualizarVisuales(logica, pulsoActualCarnaval, enCompasCarnaval, dt);
            }
            else
            {
                tiempoSostenidoActual = 0f;
                yaSoltoEnSostenido = false;
                OcultarAvisoAccion();
            }
        }

        static string ClaveHuellaPatio(int v) => v switch
        {
            0 => "m5-patio-0", 1 => "m5-patio-1", 2 => "m5-patio-2", 3 => "m5-patio-3",
            _ => "m5-patio-x",
        };
        static string ClaveHuellaCarnaval(int r) => r switch
        {
            0 => "m5-carnaval-0", 1 => "m5-carnaval-1", 2 => "m5-carnaval-2", 3 => "m5-carnaval-3",
            _ => "m5-carnaval-x",
        };
        static string ClaveHuellaTaller(int idx) => idx switch
        {
            0 => "m5-taller-0", 1 => "m5-taller-1", 2 => "m5-taller-2", 3 => "m5-taller-3",
            _ => "m5-taller-x",
        };

        protected override ContextoDeAyudaDeBarrio ResolverContextoDeAyuda()
        {
            if (logica == null || Terminado || !escenografia) return default;

            if (!logica.Estado.umbralResuelto)
            {
                return new ContextoDeAyudaDeBarrio
                {
                    Huella = ClaveHuellaPatio(logica.Config.variantePatio),
                    ClaveComentario = logica.Config.claveRumorPatio,
                    ClaveIndicacion = "barrio.ahora.patio_eco",
                    DestinoTransform = logica.PlacaAMarcadaPorFigura ? escenografia.TransformPlacaB : escenografia.TransformPlacaA,
                    DestinoMundo = logica.PlacaAMarcadaPorFigura ? escenografia.PosicionPlacaB : escenografia.PosicionPlacaA,
                    TieneDestino = true,
                    AnclaComentario = escenografia.AnclaVecinaFachada,
                };
            }

            if (!logica.Estado.carnavalResuelto)
            {
                return new ContextoDeAyudaDeBarrio
                {
                    Huella = ClaveHuellaCarnaval(logica.Estado.rondasCarnavalCompletadas),
                    ClaveComentario = logica.Config.claveRumorCarnaval,
                    ClaveIndicacion = logica.Estado.folletoCarnavalDespejado ? "barrio.ahora.carnaval_ritmo" : "barrio.ahora.carnaval_folleto",
                    DestinoTransform = escenografia.AnclaCarnaval,
                    DestinoMundo = EscenografiaJuegoBarrioViejo.CentroPistaCarnaval,
                    TieneDestino = true,
                    AnclaComentario = escenografia.AnclaCarnaval,
                };
            }

            if (!logica.Estado.tallerResuelto)
            {
                return new ContextoDeAyudaDeBarrio
                {
                    Huella = ClaveHuellaTaller(logica.Config.indicePoseTaller),
                    ClaveComentario = logica.Config.claveRumorTaller,
                    ClaveIndicacion = logica.Estado.poseTallerChocada ? "barrio.ahora.taller_soltar" : "barrio.ahora.taller_pose",
                    DestinoTransform = escenografia.TransformMarcoPoseTaller,
                    DestinoMundo = escenografia.PosicionPoseTaller,
                    TieneDestino = true,
                    AnclaComentario = escenografia.AnclaVendedoraTaller,
                };
            }

            return new ContextoDeAyudaDeBarrio
            {
                Huella = "m5-casa",
                ClaveComentario = "barrio.ahora.casa_soltar",
                ClaveIndicacion = logica.LineaSueltaEsperandoEnCasa ? "barrio.ahora.casa_apartarse" : "barrio.ahora.casa_soltar",
                DestinoTransform = escenografia.TransformCopiaCasa,
                DestinoMundo = EscenografiaJuegoBarrioViejo.CentroPortalCasa,
                TieneDestino = true,
                AnclaComentario = escenografia.TransformCopiaCasa,
            };
        }

        // ---- Acciones de calle ----

        public bool PulsarAccion()
        {
            if (!Activo || Contexto?.Figura == null || logica == null) return false;
            Vector3 posFig = Contexto.Figura.transform.position;
            zonaActual = DetectarZona(posFig);

            switch (zonaActual)
            {
                case ZonaJuegoBarrio.PatioUmbral:
                    if (!logica.Estado.umbralResuelto)
                    {
                        if (DistanciaXZ(posFig, escenografia.PosicionPlacaA) <= RadioAccionPlacaPatio)
                        {
                            Contexto.Hilo?.EjecutarTirar(escenografia.PosicionPlacaA + Vector3.up * 0.25f);
                            grabadorEco.Registrar(tiempoJuegoBarrio, escenografia.PosicionPlacaA, Contexto.Figura.transform.eulerAngles.y, TipoGestoEco.MarcarPlaca, 1);
                            RegistrarGestoEnSilueta(escenografia.PosicionPlacaA, SiluetaTipoGesto.Sostener, "placa-a");
                            ManejarResultado(logica.FiguraMarcaPlacaAPatio());
                            ReproducirSfx(clipPulsoTambor, 0.72f);
                            return true;
                        }
                        if (DistanciaXZ(posFig, escenografia.PosicionPlacaB) <= RadioAccionPlacaPatio)
                        {
                            Contexto.Hilo?.EjecutarTirar(escenografia.PosicionPlacaB + Vector3.up * 0.35f);
                            IntentarAbrirPuertaBPatio();
                            return true;
                        }
                    }
                    return false;

                case ZonaJuegoBarrio.Carnaval:
                    if (logica.Estado.carnavalResuelto) return false;
                    if (!logica.Estado.folletoCarnavalDespejado)
                    {
                        if (DistanciaXZ(posFig, EscenografiaJuegoBarrioViejo.CentroCartelCarnaval) <= RadioCorregirCartelCarnaval)
                        {
                            Contexto.Hilo?.EjecutarTirar(EscenografiaJuegoBarrioViejo.CentroCartelCarnaval);
                            Contexto.NotificarAccionDeLinea(AccionDeLinea.Tirar, EscenografiaJuegoBarrioViejo.CentroCartelCarnaval);
                            grabadorEco.Registrar(tiempoJuegoBarrio, posFig, Contexto.Figura.transform.eulerAngles.y, TipoGestoEco.CorregirCartel, 2);
                            RegistrarGestoEnSilueta(posFig, SiluetaTipoGesto.Colgar, "carnaval-folleto");
                            ManejarResultado(logica.FiguraCorrigeCartel(ZonaJuegoBarrio.Carnaval));
                            return true;
                        }
                        return PulsarSoltarLinea();
                    }
                    if (enCompasCarnaval)
                    {
                        Contexto.Hilo?.EjecutarTirar(EscenografiaJuegoBarrioViejo.CentroPistaCarnaval + Vector3.up * 0.35f, 0.14f);
                        grabadorEco.Registrar(tiempoJuegoBarrio, posFig, Contexto.Figura.transform.eulerAngles.y, TipoGestoEco.GolpeRitmo, pulsoActualCarnaval);
                        RegistrarGestoEnSilueta(posFig, SiluetaTipoGesto.MarcarRitmo, "pulso-" + pulsoActualCarnaval);
                        ManejarResultado(logica.MarcarPulsoCarnaval(pulsoActualCarnaval));
                        ReproducirSfx(clipPulsoTambor, 0.80f);
                        return true;
                    }
                    return false;

                case ZonaJuegoBarrio.TallerPostal:
                    if (logica.Estado.tallerResuelto) return false;
                    if (DistanciaXZ(posFig, EscenografiaJuegoBarrioViejo.CentroCartelTaller) <= RadioCorregirCartelTaller)
                    {
                        Contexto.Hilo?.EjecutarTirar(EscenografiaJuegoBarrioViejo.CentroCartelTaller);
                        Contexto.NotificarAccionDeLinea(AccionDeLinea.Tirar, EscenografiaJuegoBarrioViejo.CentroCartelTaller);
                        grabadorEco.Registrar(tiempoJuegoBarrio, posFig, Contexto.Figura.transform.eulerAngles.y, TipoGestoEco.CorregirCartel, 3);
                        RegistrarGestoEnSilueta(posFig, SiluetaTipoGesto.Colgar, "taller-cartel");
                        ManejarResultado(logica.FiguraCorrigeCartel(ZonaJuegoBarrio.TallerPostal));
                        return true;
                    }
                    return PulsarSoltarLinea();

                case ZonaJuegoBarrio.CasaPostal:
                    if (DistanciaXZ(posFig, EscenografiaJuegoBarrioViejo.CentroCasaPostal) <= RadioAtarEnCasa && posFig.z >= ZetaMinAtarEnCasa)
                    {
                        Contexto.Hilo?.EjecutarTirar(EscenografiaJuegoBarrioViejo.CentroCasaPostal + Vector3.up * 2.8f);
                        ManejarResultado(logica.FiguraCorrigeCartel(ZonaJuegoBarrio.CasaPostal));
                        return true;
                    }
                    if (DistanciaXZ(posFig, EscenografiaJuegoBarrioViejo.CentroPortalCasa) <= RadioSoltarEnCasa)
                        return PulsarSoltarLinea();
                    return false;
            }
            return false;
        }

        public bool PulsarSoltarLinea()
        {
            if (!Activo || Contexto?.Figura == null || logica == null) return false;
            Vector3 posFig = Contexto.Figura.transform.position;
            zonaActual = DetectarZona(posFig);

            Vector3 puntoSuelto = zonaActual == ZonaJuegoBarrio.CasaPostal
                ? EscenografiaJuegoBarrioViejo.CentroPortalCasa + Vector3.up * 1.15f
                : posFig + Contexto.Figura.transform.forward * 1.1f + Vector3.up * 1.0f;

            Contexto.Hilo?.SoltarLinea(puntoSuelto);
            Contexto.NotificarAccionDeLinea(AccionDeLinea.Soltar, puntoSuelto);

            grabadorEco?.Registrar(tiempoJuegoBarrio, posFig, Contexto.Figura.transform.eulerAngles.y, TipoGestoEco.SoltarLinea, (int)zonaActual);
            grabadorEco?.DescartarGestosDeCopia();
            RegistrarGestoEnSilueta(posFig, SiluetaTipoGesto.SoltarLinea, "soltar");

            ResultadoAccionBarrio r = logica.FiguraSueltaLinea(zonaActual, posFig);
            ReproducirSfx(clipSoltar, 0.72f);
            if (r.Evento == TipoEventoBarrio.Ninguno)
            {
                RegistrarRespuestaDelMundo(conAvance: false);
                return true;
            }

            ManejarResultado(r);
            return true;
        }

        bool PermiteMantenerParaSoltar() =>
            (zonaActual == ZonaJuegoBarrio.TallerPostal && !logica.Estado.tallerResuelto)
            || (zonaActual == ZonaJuegoBarrio.Carnaval && !logica.Estado.folletoCarnavalDespejado && !logica.Estado.carnavalResuelto)
            || (zonaActual == ZonaJuegoBarrio.CasaPostal && (logica.CasaDesbloqueada || logica.Estado.casaResuelta));

        // ---- Eco, Silueta oficial, Patio, Carnaval y Casa ----

        void ActualizarEcoYSilueta(float dt, Vector3 posFig)
        {
            if (grabadorEco == null) return;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            grabadorEco.AvanzarReloj(dt);
            grabadorEco.Registrar(tiempoJuegoBarrio, posFig, Contexto.Figura.transform.eulerAngles.y);

            if (!ecoActivo && posFig.z >= 26.0f && !logica.Terminado)
            {
                ecoActivo = true;
                ActivarSiluetaOficial(posFig, Contexto.Figura.transform.forward);
                RegistrarRespuestaDelMundo(conAvance: false);
            }
            else if (logica.Terminado)
            {
                ecoActivo = false;
                if (siluetaOficial && siluetaOficial.Activa) siluetaOficial.Retirar();
            }

            if (!ecoActivo) return;

            if (siluetaOficial && siluetaOficial.Activa)
            {
                float retrasoActual = logica.Config.retrasoEcoSegundos;
                if (!ecoSiluetaConfigurado || ultimoReducirEcoSilueta != reducir || Mathf.Abs(ultimoRetrasoEcoSilueta - retrasoActual) > 0.001f)
                {
                    ecoSiluetaConfigurado = true;
                    ultimoReducirEcoSilueta = reducir;
                    ultimoRetrasoEcoSilueta = retrasoActual;
                    ConfigurarEcoSilueta();
                }
                siluetaOficial.BarrioViejo.FijarPuntoCopiaAnterior(ResolverPuntoCopiaActual());
                siluetaOficial.BarrioViejo.RegistrarEstadoJugador(posFig, Contexto.Figura.transform.forward);
                siluetaOficial.Avanzar(dt);

                if (siluetaOficial.BarrioViejo.TieneEcoDisponible)
                {
                    posicionEcoActual = siluetaOficial.Posicion;
                    Vector3 d = siluetaOficial.DireccionPerfil;
                    giroEcoActual = d.sqrMagnitude > 0.001f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : giroEcoActual;
                }
                else if (grabadorEco.EvaluarPosicionEnRetraso(tiempoJuegoBarrio, reducir, out MuestraDeEco ecoInit))
                {
                    posicionEcoActual = ecoInit.Posicion;
                    giroEcoActual = ecoInit.GiroY;
                }
            }
            else if (grabadorEco.EvaluarPosicionEnRetraso(tiempoJuegoBarrio, reducir, out MuestraDeEco eco))
            {
                posicionEcoActual = eco.Posicion;
                giroEcoActual = eco.GiroY;
            }

            while (grabadorEco.ConsumirGestoListo(tiempoJuegoBarrio, reducir, out MuestraDeEco gesto))
            {
                if (gesto.Gesto == TipoGestoEco.CorregirCartel)
                {
                    ReproducirSfx(clipCopiaPapel, 0.76f);
                    RegistrarRespuestaDelMundo(conAvance: false);
                }
            }

            // Respaldo de detección de choque si la Silueta oficial aún estaba llenando su historial.
            if (!logica.Estado.tallerResuelto && !logica.Estado.poseTallerChocada &&
                grabadorEco.ComprobarYRegistrarChoqueConCopia(posicionEcoActual, giroEcoActual, escenografia.PosicionPoseTaller, RadioPoseTaller))
            {
                ReproducirSfx(clipEcoChoque, 0.80f);
                ManejarResultado(logica.EcoOcupaPoseYChoca(ZonaJuegoBarrio.TallerPostal));
            }
            else if (logica.CasaDesbloqueada && !logica.Estado.copiaCasaDespejada && !logica.Estado.casaResuelta &&
                grabadorEco.ComprobarYRegistrarChoqueConCopia(posicionEcoActual, giroEcoActual, escenografia.PosicionCopiaCasa, 1.35f))
            {
                ReproducirSfx(clipEcoChoque, 0.76f);
                ManejarResultado(logica.EcoOcupaPoseYChoca(ZonaJuegoBarrio.CasaPostal));
            }
        }

        void ActualizarDeteccionDePatioYCasa(float dt, Vector3 posFig)
        {
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (!logica.Estado.umbralResuelto && zonaActual == ZonaJuegoBarrio.PatioUmbral)
            {
                if (!logica.PlacaAMarcadaPorFigura && DistanciaXZ(posFig, escenografia.PosicionPlacaA) <= RadioPlacaPatio)
                {
                    grabadorEco.Registrar(tiempoJuegoBarrio, escenografia.PosicionPlacaA, Contexto.Figura.transform.eulerAngles.y, TipoGestoEco.MarcarPlaca, 1);
                    RegistrarGestoEnSilueta(escenografia.PosicionPlacaA, SiluetaTipoGesto.Sostener, "placa-a");
                    ManejarResultado(logica.FiguraMarcaPlacaAPatio());
                    ReproducirSfx(clipPulsoTambor, 0.58f);
                }

                bool ecoAhoraEnA = ecoActivo && DistanciaXZ(posicionEcoActual, escenografia.PosicionPlacaA) <= RadioEcoEnPlacaA;
                if (ecoAhoraEnA)
                    relojMargenSostenA = reducir ? MargenSostenEcoReducido : MargenSostenEcoNormal;
                else if (relojMargenSostenA > 0f)
                    relojMargenSostenA = Mathf.Max(0f, relojMargenSostenA - dt);

                logica.ActualizarEcoEnPlacaA(ecoAhoraEnA || relojMargenSostenA > 0f);

                if (relojRetornoPatioCooldown <= 0f && DistanciaXZ(posFig, escenografia.PosicionPlacaB) <= RadioPlacaPatio)
                    IntentarAbrirPuertaBPatio();
            }

            if (logica.LineaSueltaEsperandoEnCasa)
            {
                ResultadoAccionBarrio rCasa = logica.ActualizarApartarseEnCasa(posFig, EscenografiaJuegoBarrioViejo.CentroCasaPostal);
                if (rCasa.Evento != TipoEventoBarrio.Ninguno)
                {
                    Contexto.Hilo?.RecogerLinea();
                    ManejarResultado(rCasa);
                }
            }
        }

        void IntentarAbrirPuertaBPatio()
        {
            ResultadoAccionBarrio res = logica.FiguraIntentaAbrirPuertaBPatio();
            if (res.Evento == TipoEventoBarrio.PatioDevuelveAlPrincipio)
            {
                relojRetornoPatioCooldown = 1.6f;
                DevolverFiguraAInicioDelPatio();
            }
            ManejarResultado(res);
        }

        void DevolverFiguraAInicioDelPatio()
        {
            if (Contexto?.Figura == null) return;
            if (OpcionesDelJuego.ReducirMovimiento && Contexto.Gestor && Contexto.Gestor.Fundido)
                Contexto.Gestor.Fundido.PulsoTransicion(0.10f, () => MoverFiguraSuave(EscenografiaJuegoBarrioViejo.EntradaRetornoPatio));
            else
                MoverFiguraSuave(EscenografiaJuegoBarrioViejo.EntradaRetornoPatio);
        }

        void MoverFiguraSuave(Vector3 destino)
        {
            if (Contexto?.Figura == null) return;
            var cc = Contexto.Figura.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            Contexto.Figura.transform.position = destino;
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
        }

        void ActualizarCompasCarnaval(float dt)
        {
            bool debeSonar = zonaActual == ZonaJuegoBarrio.Carnaval
                && logica.Estado.folletoCarnavalDespejado
                && !logica.Estado.carnavalResuelto;

            if (!debeSonar)
            {
                enCompasCarnaval = false;
                pulsoActualCarnaval = 0;
                relojPulsoCarnaval = 0f;
                return;
            }

            if (!enCompasCarnaval)
            {
                enCompasCarnaval = true;
                pulsoActualCarnaval = 0;
                relojPulsoCarnaval = 0f;
                ReproducirSfx(clipPulsoTambor, 0.36f);
                RegistrarRespuestaDelMundo(conAvance: false);
                return;
            }

            float durPulso = logica.Config.duracionPulsoSegundos * (OpcionesDelJuego.ReducirMovimiento ? 1.25f : 1.0f);
            relojPulsoCarnaval += dt;
            if (relojPulsoCarnaval < durPulso) return;

            relojPulsoCarnaval -= durPulso;
            pulsoActualCarnaval++;
            if (pulsoActualCarnaval >= ConfiguracionSemillaBarrio.PulsosPorCompas)
            {
                pulsoActualCarnaval = 0;
                ManejarResultado(logica.CerrarCompasCarnaval());
            }
            else
            {
                ReproducirSfx(clipPulsoTambor, 0.32f);
                RegistrarRespuestaDelMundo(conAvance: false);
            }
        }

        void ManejarResultado(ResultadoAccionBarrio res)
        {
            if (res.Evento == TipoEventoBarrio.Ninguno) return;

            bool esErrorConEscena = res.Evento is
                TipoEventoBarrio.PatioDevuelveAlPrincipio or
                TipoEventoBarrio.SobrecorreccionGeneraCopia or
                TipoEventoBarrio.CarnavalLlenoCopiadoPorSilueta or
                TipoEventoBarrio.CasaAtadaAbsorcion;

            if (esErrorConEscena)
            {
                ReproducirSfx(clipCopiaPapel, 0.80f);
                RegistrarEscenaDeError(res.Evento.ToString());
            }
            else
            {
                if (res.Evento == TipoEventoBarrio.UmbralResuelto)
                    ReproducirSfx(clipPatioAbre, 0.85f);
                else if (res.Evento is TipoEventoBarrio.CarnavalHuecoConAutonomia or TipoEventoBarrio.CarnavalResuelto or TipoEventoBarrio.TallerResuelto)
                    ReproducirSfx(clipRespuestaAutonoma, 0.78f);

                bool huboAvance = !string.IsNullOrEmpty(res.IdSignoRehecho)
                    || res.Evento == TipoEventoBarrio.CarnavalFolletoDespejado
                    || res.Evento == TipoEventoBarrio.SiluetaOcupaPoseYChoca
                    || (res.TieneCompas && res.Compas.CompasVivoAvanza);
                RegistrarRespuestaDelMundo(conAvance: huboAvance);
            }

            escenografia?.MostrarEventoEscena(res, Contexto?.Globos);

            if (!string.IsNullOrEmpty(res.IdSignoRehecho))
                RehacerSignoDeBarrioViejo(res.IdSignoRehecho, res.IdPersonaElegida);
            else if (res.Evento is TipoEventoBarrio.CarnavalFolletoDespejado or TipoEventoBarrio.SiluetaOcupaPoseYChoca or TipoEventoBarrio.CarnavalHuecoConAutonomia)
                Contexto?.GuardarEstado();

            ActualizarObjetivoSiCambio();
            AlOcurrirEvento?.Invoke(res);
        }

        void RehacerSignoDeBarrioViejo(string idSigno, string idPersona)
        {
            if (Contexto == null) return;
            string idForma = idSigno switch
            {
                LogicaJuegoBarrioViejo.IdSignoUmbral => "hilo-abierto",
                LogicaJuegoBarrioViejo.IdSignoCarnaval => "plaza-canto",
                LogicaJuegoBarrioViejo.IdSignoTaller => "marco-ampliado",
                LogicaJuegoBarrioViejo.IdSignoCasa => string.Equals(idPersona, LogicaJuegoBarrioViejo.IdUsoFiesta, StringComparison.Ordinal)
                    ? "plaza-canto"
                    : "casa-abierta",
                _ => null,
            };

            rehaciendoDesdeEste = true;
            try
            {
                RehacerSigno(idSigno, idForma, idPersona, out _, permitirRelectura: true);
            }
            finally
            {
                rehaciendoDesdeEste = false;
            }
        }

        void SincronizarConSignosDeEscena(EstadoBarrioViejoGuardado estadoExplicito = null)
        {
            if (Contexto == null || logica == null) return;
            bool umbral = Contexto.EstaSignoRehecho(LogicaJuegoBarrioViejo.IdSignoUmbral);
            bool carnaval = Contexto.EstaSignoRehecho(LogicaJuegoBarrioViejo.IdSignoCarnaval);
            bool taller = Contexto.EstaSignoRehecho(LogicaJuegoBarrioViejo.IdSignoTaller);
            SignoEnEscena casa = Contexto.Gestor ? Contexto.Gestor.BuscarSignoEnEscena(LogicaJuegoBarrioViejo.IdSignoCasa) : null;
            bool casaRehecha = casa && casa.EstaRehecho;
            string personaCasa = casaRehecha ? casa.PersonaElegida : string.Empty;

            logica.RestaurarDesde(estadoExplicito ?? logica.ExportarEstado(), umbral, carnaval, taller, casaRehecha, personaCasa);
            escenografia?.AplicarConfiguracionSemilla(logica.Config);
            grabadorEco?.ConfigurarRetraso(logica.Config.retrasoEcoSegundos);
            ConfigurarEcoSilueta();
        }

        void AlSignoRehechoExterno(SignoEnEscena signo, ResultadoDeSoltar _)
        {
            if (rehaciendoDesdeEste || !Activo) return;
            SincronizarConSignosDeEscena();
            ActualizarObjetivoSiCambio();
        }

        void ActualizarAvisoContextual(Vector3 posFig)
        {
            if (gestoHiloSuelto && gestoHiloSuelto.Disponible)
            {
                OcultarAvisoAccion();
                return;
            }

            if (zonaActual == ZonaJuegoBarrio.PatioUmbral && !logica.Estado.umbralResuelto)
            {
                if (DistanciaXZ(posFig, escenografia.PosicionPlacaA) <= RadioAccionPlacaPatio)
                {
                    MostrarAvisoAccion(new DatosAvisoAccion("linea.accion.tirar", escenografia.PosicionPlacaA + Vector3.up * 0.4f));
                    return;
                }
            }
            else if (zonaActual == ZonaJuegoBarrio.Carnaval && !logica.Estado.carnavalResuelto)
            {
                if (!logica.Estado.folletoCarnavalDespejado)
                {
                    bool cercaCartel = DistanciaXZ(posFig, EscenografiaJuegoBarrioViejo.CentroCartelCarnaval) <= RadioCorregirCartelCarnaval;
                    MostrarAvisoAccion(new DatosAvisoAccion(
                        cercaCartel ? "linea.accion.tirar" : "linea.accion.soltar",
                        EscenografiaJuegoBarrioViejo.CentroPistaCarnaval + Vector3.up * 0.6f,
                        claveVerboSecundario: "linea.accion.soltar"));
                    return;
                }
                if (enCompasCarnaval)
                {
                    MostrarAvisoAccion(new DatosAvisoAccion("linea.accion.soltar", EscenografiaJuegoBarrioViejo.CentroPistaCarnaval + Vector3.up * 0.5f));
                    return;
                }
            }
            else if (zonaActual == ZonaJuegoBarrio.TallerPostal && !logica.Estado.tallerResuelto)
            {
                MostrarAvisoAccion(new DatosAvisoAccion(
                    "linea.accion.soltar",
                    escenografia.PosicionPoseTaller + Vector3.up * 0.8f,
                    claveVerboSecundario: "linea.accion.soltar"));
                return;
            }
            else if (zonaActual == ZonaJuegoBarrio.CasaPostal && (logica.CasaDesbloqueada || logica.Estado.casaResuelta) &&
                     !logica.LineaSueltaEsperandoEnCasa &&
                     DistanciaXZ(posFig, EscenografiaJuegoBarrioViejo.CentroPortalCasa) <= RadioSoltarEnCasa)
            {
                MostrarAvisoAccion(new DatosAvisoAccion("linea.accion.soltar", EscenografiaJuegoBarrioViejo.CentroPortalCasa + Vector3.up * 1.1f));
                return;
            }

            OcultarAvisoAccion();
        }

        void ActualizarAvisoSimulacro(Vector3 posFig)
        {
            if (Contexto?.Gestor == null || !Contexto.Gestor.AvisoSimulacro) return;
            if (!ecoActivo || (Contexto.Camara && Contexto.Camara.EstaEncuadrando))
            {
                Contexto.Gestor.AvisoSimulacro.Valor = 0f;
                return;
            }

            float dist = DistanciaXZ(posFig, posicionEcoActual);
            float cercania = Mathf.InverseLerp(12f, 2.2f, dist) * 0.65f;
            if (siluetaOficial && siluetaOficial.BarrioViejo.ChocoConSuCopia) cercania *= 0.2f;
            Contexto.Gestor.AvisoSimulacro.Valor = cercania;
        }

        void ActualizarObjetivoSiCambio()
        {
            if (logica == null) return;
            int hechos = logica.Hechos;
            bool terminado = logica.Terminado;
            string claveAhora = logica.CalcularClaveAhora(zonaActual, TiempoSinAvance >= UmbralSilencioRumor);

            bool cambio = hechos != ultimoHechos
                || terminado != ultimoTerminado
                || !string.Equals(claveAhora, ultimaClaveAhora, StringComparison.Ordinal);

            ultimoHechos = hechos;
            ultimoTerminado = terminado;
            ultimaClaveAhora = claveAhora;

            if (cambio)
                NotificarCambioObjetivo();
        }

        // ---- Silueta oficial (@silueta) ----

        void InicializarSiluetaOficial()
        {
            if (!siluetaOficial)
                siluetaOficial = GetComponentInChildren<ControladorSilueta>(true)
                    ?? ControladorSilueta.CrearEnEscena(transform, "SiluetaBarrioViejo");

            siluetaOficial.AvanceAutomaticoEnUpdate = false;
            siluetaOficial.OrientacionVisual = OrientacionVisualSilueta.DePerfil;
            siluetaOficial.MostrarVisualesDeModo = true;
            siluetaOficial.Desactivar();

            siluetaOficial.BarrioViejo.AlChocarConCopia -= AlChocarSiluetaOficial;
            siluetaOficial.BarrioViejo.AlChocarConCopia += AlChocarSiluetaOficial;
        }

        void DesconectarEventosSilueta()
        {
            if (siluetaOficial)
                siluetaOficial.BarrioViejo.AlChocarConCopia -= AlChocarSiluetaOficial;
        }

        void ActivarSiluetaOficial(Vector3 posInicial, Vector3 dirInicial)
        {
            if (!siluetaOficial) InicializarSiluetaOficial();
            if (!siluetaOficial) return;
            siluetaOficial.ActivarParaMundo(5, posInicial, dirInicial);
            ConfigurarEcoSilueta();
            siluetaOficial.BarrioViejo.RegistrarEstadoJugador(posInicial, dirInicial);
        }

        void ConfigurarEcoSilueta()
        {
            if (!siluetaOficial || grabadorEco == null) return;
            siluetaOficial.BarrioViejo.ConfigurarEco(
                grabadorEco.RetrasoEfectivo(OpcionesDelJuego.ReducirMovimiento),
                nuevoRadioChoque: 1.35f,
                nuevoUmbralHuecoSegundos: 1.4f,
                nuevaPausaChoqueSegundos: GrabadorDeEcoBarrio.DuracionAturdimientoChoque);
        }

        void RegistrarGestoEnSilueta(Vector3 pos, SiluetaTipoGesto gesto, string etiqueta)
        {
            if (!siluetaOficial || !siluetaOficial.Activa || Contexto?.Figura == null) return;
            siluetaOficial.BarrioViejo.RegistrarGesto(pos, Contexto.Figura.transform.forward, gesto, etiqueta);
        }

        Vector3? ResolverPuntoCopiaActual()
        {
            if (logica == null || !escenografia) return null;
            if (zonaActual == ZonaJuegoBarrio.TallerPostal && !logica.Estado.tallerResuelto && !logica.Estado.poseTallerChocada)
                return escenografia.PosicionPoseTaller;
            if (zonaActual == ZonaJuegoBarrio.CasaPostal && logica.CasaDesbloqueada && !logica.Estado.copiaCasaDespejada && !logica.Estado.casaResuelta)
                return escenografia.PosicionCopiaCasa;
            return null;
        }

        void AlChocarSiluetaOficial(Vector3 posChoque)
        {
            if (logica == null || !escenografia) return;
            if (!logica.Estado.tallerResuelto && !logica.Estado.poseTallerChocada &&
                DistanciaXZ(posChoque, escenografia.PosicionPoseTaller) <= RadioPoseTaller + 0.5f)
            {
                ReproducirSfx(clipEcoChoque, 0.80f);
                ManejarResultado(logica.EcoOcupaPoseYChoca(ZonaJuegoBarrio.TallerPostal));
            }
            else if (logica.CasaDesbloqueada && !logica.Estado.copiaCasaDespejada && !logica.Estado.casaResuelta &&
                DistanciaXZ(posChoque, escenografia.PosicionCopiaCasa) <= 2.0f)
            {
                ReproducirSfx(clipEcoChoque, 0.76f);
                ManejarResultado(logica.EcoOcupaPoseYChoca(ZonaJuegoBarrio.CasaPostal));
            }
        }

        void ReproducirSfx(AudioClip clip, float volumenBase)
        {
            if (!fuenteSfx || !clip) return;
            MemoriaSonido.AsegurarCargado(clip);
            float vol = Mathf.Clamp01(volumenBase * MezcladorDeVolumen.Voces);
            if (vol > 0.001f) fuenteSfx.PlayOneShot(clip, vol);
        }

        void RetenerSonidos()
        {
            Retener(clipSoltar);
            Retener(clipCopiaPapel);
            Retener(clipPulsoTambor);
            Retener(clipEcoChoque);
            Retener(clipPatioAbre);
            Retener(clipRespuestaAutonoma);
        }

        void Retener(AudioClip c)
        {
            if (c && clipsRetenidos.Add(c)) MemoriaSonido.Retener(c);
        }

        void LiberarSonidos()
        {
            foreach (AudioClip c in clipsRetenidos) MemoriaSonido.Liberar(c);
            clipsRetenidos.Clear();
        }

        void ReiniciarSeguimientoCalle(Vector3 posInicial)
        {
            zonaActual = DetectarZona(posInicial);
            zonaAnterior = zonaActual;
            ultimoHitoCallejero = -1;
            ultimaPosRespuestaCalle = posInicial;
            relojCooldownRespuestaCalle = 0f;
            respuestasCallejerasEmitidas = 0;
            ultimoVecesGestoHilo = gestoHiloSuelto ? gestoHiloSuelto.VecesRespondido : 0;
            ultimoEstadoGestoHilo = gestoHiloSuelto ? gestoHiloSuelto.Estado : EstadoGestoHilo.Reposo;
        }

        void ActualizarRespuestasVivasDeCalle(float dt, Vector3 posFig)
        {
            if (relojCooldownRespuestaCalle > 0f)
                relojCooldownRespuestaCalle = Mathf.Max(0f, relojCooldownRespuestaCalle - dt);

            // 1. Respuesta real del gesto reversible del hilo suelto en la plaza nocturna.
            if (gestoHiloSuelto)
            {
                int veces = gestoHiloSuelto.VecesRespondido;
                EstadoGestoHilo est = gestoHiloSuelto.Estado;
                if (veces != ultimoVecesGestoHilo || est != ultimoEstadoGestoHilo)
                {
                    bool activoORespondido = veces != ultimoVecesGestoHilo || est != EstadoGestoHilo.Reposo;
                    ultimoVecesGestoHilo = veces;
                    ultimoEstadoGestoHilo = est;
                    if (activoORespondido)
                    {
                        RegistrarRespuestaDelMundo(conAvance: false);
                        ultimaPosRespuestaCalle = posFig;
                        respuestasCallejerasEmitidas++;
                    }
                }
            }

            // 2. Reacción viva al entrar en una plaza o volver a la calle curva.
            if (zonaActual != zonaAnterior)
            {
                zonaAnterior = zonaActual;
                bool plazaSinResolver = (zonaActual == ZonaJuegoBarrio.PatioUmbral && !logica.Estado.umbralResuelto)
                    || (zonaActual == ZonaJuegoBarrio.Carnaval && !logica.Estado.carnavalResuelto)
                    || (zonaActual == ZonaJuegoBarrio.TallerPostal && !logica.Estado.tallerResuelto)
                    || (zonaActual == ZonaJuegoBarrio.CasaPostal && !logica.Estado.casaResuelta);

                if (plazaSinResolver && relojCooldownRespuestaCalle <= 0f)
                {
                    switch (zonaActual)
                    {
                        case ZonaJuegoBarrio.PatioUmbral:
                            EscenografiaJuegoBarrioViejo.MostrarGlobo(Contexto.Globos, logica.Config.claveRumorPatio, escenografia.AnclaVecinaFachada, 2.8f);
                            break;
                        case ZonaJuegoBarrio.Carnaval:
                            EscenografiaJuegoBarrioViejo.MostrarGlobo(Contexto.Globos, logica.Config.claveRumorCarnaval, escenografia.AnclaCarnaval, 2.8f);
                            break;
                        case ZonaJuegoBarrio.TallerPostal:
                            EscenografiaJuegoBarrioViejo.MostrarGlobo(Contexto.Globos, logica.Config.claveRumorTaller, escenografia.AnclaVendedoraTaller, 2.8f);
                            break;
                        case ZonaJuegoBarrio.CasaPostal:
                            ReproducirSfx(clipCopiaPapel, 0.32f);
                            if (ecoActivo) RegistrarGestoEnSilueta(posFig, SiluetaTipoGesto.MarcarRitmo, "llegada-casa");
                            break;
                    }
                }
                else if (ecoActivo)
                {
                    RegistrarGestoEnSilueta(posFig, SiluetaTipoGesto.MarcarRitmo, "cambio-calle");
                    ReproducirSfx(clipCopiaPapel, 0.26f);
                }

                RegistrarRespuestaDelMundo(conAvance: false);
                ultimaPosRespuestaCalle = posFig;
                relojCooldownRespuestaCalle = 3.5f;
                respuestasCallejerasEmitidas++;
                return;
            }

            // 3. Cruce real de arcos y curvas de la calle nocturna (solo al desplazarse a otro hito).
            for (int i = 0; i < HitosCallejeros.Length; i++)
            {
                if (i == ultimoHitoCallejero) continue;
                if (DistanciaXZ(posFig, HitosCallejeros[i]) <= RadioHitoCallejero)
                {
                    ultimoHitoCallejero = i;
                    if (ecoActivo) RegistrarGestoEnSilueta(posFig, SiluetaTipoGesto.MarcarRitmo, "hito-calle");
                    ReproducirSfx(clipCopiaPapel, ecoActivo ? 0.28f : 0.22f);
                    RegistrarRespuestaDelMundo(conAvance: false);
                    ultimaPosRespuestaCalle = posFig;
                    relojCooldownRespuestaCalle = 3.5f;
                    respuestasCallejerasEmitidas++;
                    return;
                }
            }

            // 4. Eco vivo de la Silueta durante tramos largos de caminata (nunca si la figura está quieta).
            if (TiempoDesdeUltimaRespuesta >= 10.5f && relojCooldownRespuestaCalle <= 0f
                && DistanciaXZ(posFig, ultimaPosRespuestaCalle) >= 4.5f)
            {
                if (ecoActivo) RegistrarGestoEnSilueta(posFig, SiluetaTipoGesto.MarcarRitmo, "eco-tramo");
                ReproducirSfx(clipCopiaPapel, 0.26f);
                RegistrarRespuestaDelMundo(conAvance: false);
                ultimaPosRespuestaCalle = posFig;
                relojCooldownRespuestaCalle = 4.5f;
                respuestasCallejerasEmitidas++;
            }
        }

        static ZonaJuegoBarrio DetectarZona(Vector3 pos)
        {
            if (DistanciaXZ(pos, EscenografiaJuegoBarrioViejo.CentroPatioUmbral) <= RadioZonaPatio)
                return ZonaJuegoBarrio.PatioUmbral;
            if (DistanciaXZ(pos, EscenografiaJuegoBarrioViejo.CentroPistaCarnaval) <= RadioZonaCarnaval)
                return ZonaJuegoBarrio.Carnaval;
            if (DistanciaXZ(pos, EscenografiaJuegoBarrioViejo.CentroPlazuelaTaller) <= RadioZonaTaller)
                return ZonaJuegoBarrio.TallerPostal;
            if (DistanciaXZ(pos, EscenografiaJuegoBarrioViejo.CentroPortalCasa) <= RadioZonaCasa)
                return ZonaJuegoBarrio.CasaPostal;
            return ZonaJuegoBarrio.Calle;
        }

        static float DistanciaXZ(Vector3 a, Vector3 b) =>
            Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
