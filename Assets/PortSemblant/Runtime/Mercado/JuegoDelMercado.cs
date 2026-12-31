using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Juego específico del Barrio 1 (Mercado de Hierro):
    /// seguimiento cercano de cámara, dibujos sueltos con halo de tinta, hueco guía en letreros,
    /// máximo 4 personas con nube de pensamiento del acto actual, Silueta silenciosa con hueco en el cartel
    /// y línea de puntos en el suelo, e implementación de <see cref="IObjetivoDeBarrio"/>.
    /// </summary>
    public sealed partial class JuegoDelMercado : MonoBehaviour, IObjetivoDeBarrio
    {
        public const int MaximoPersonasConNube = 4;

        const float AlcanceAtrapar = 3.05f;
        const float AlcanceAtraparGaviota = 3.35f;
        const float AlcanceColgar = 3.55f;
        const float AlcanceVistaHueco = 6.8f;
        const float DuracionLatigazo = 0.15f;
        const float UmbralSenalarLugar = EscaleraAyudaMercado.SegundosOfertaLocalizar;
        const float ZInicioSeguimientoCercano = 1.5f;
        const float ZFinSeguimientoPuerta = 43.0f;

        [SerializeField] DatosJuegoMercado datosJuego;
        [SerializeField] GameObject prefabTranseunteParaguas;
        [SerializeField] GameObject prefabTranseunteMochila;
        [SerializeField] GameObject[] prefabsGenteVariada = Array.Empty<GameObject>();
        [SerializeField] Transform cartelVendedora;
        [SerializeField] AudioClip sfxAtrapar;
        [SerializeField] AudioClip sfxColgar;
        [SerializeField] AudioClip sfxArrugar;
        [SerializeField] AudioClip sfxContenta;
        [SerializeField] AudioClip sfxHojas;
        [SerializeField] BancoSonidoMercado bancoSonido = new();

        GestorDeMundo gestor;
        CamaraCompuesta camaraCompuesta;
        Camera camaraEscena;
        FiguraEterea figura;
        HiloDeTinta hiloFigura;
        AudioSource fuenteSfx;
        Transform contenedorHuecos;

        TablaDeDibujosMercado tabla;
        readonly List<PuestoMercadoJuego> puestos = new(8);
        readonly Dictionary<string, PuestoMercadoJuego> puestosPorId = new(StringComparer.Ordinal);
        readonly List<DibujoSueltoMercado> dibujos = new(10);
        readonly Dictionary<string, DibujoSueltoMercado> dibujosPorId = new(StringComparer.Ordinal);
        readonly List<DibujoSueltoMercado> dibujosPez = new(3);
        readonly List<CompradorDelMercado> compradores = new(8);
        readonly List<EstadoPuestoLectura> bufferLecturas = new(8);
        readonly List<ObjetivoSiluetaPuesto> bufferObjetivosSilueta = new(8);

        const float AlcanceVozPuesto = 5.5f;
        const float CooldownVozPuesto = 25.0f;

        SiluetaDelMercado silueta;
        GloboDePapelMercado globos;
        readonly ControladorDeTirablesMercado tirables = new();
        readonly GestorBusquedasMercado busquedas = new();
        readonly GestorConversacionesMercado conversaciones = new();
        readonly SelectorAyudaMercado selectorAyuda = new();
        readonly List<EstadoBusquedaAbierta> bufferEstadosBusquedas = new(5);
        readonly List<PizarraDePuesto> pizarras = new(5);
        readonly Dictionary<string, float> relojVozPuesto = new(StringComparer.Ordinal);
        readonly Dictionary<string, Transform> anclasVendedorPorPuesto = new(StringComparer.Ordinal);
        readonly List<string> bufferClavesVoz = new(8);
        Action<CompradorDelMercado, PuestoMercadoJuego> alEvaluarVisita;
        Action<CompradorDelMercado> alAsignarCiclo;
        GestorHallazgosMercado hallazgos;
        InputAction accionJuego;
        bool inicializado;
        bool siluetaDespierta;
        bool primerCuadroNotificado;
        bool planoPuertaMostrado;
        bool modoSoloTirarSinDibujos;
        const float ZEntradaMercado = 0f;
        int actoActual = 1;
        int ultimaMascaraProgreso = -1;
        int semillaBusquedasActiva;
        string ultimaPersonaSeco;

        DibujoSueltoMercado dibujoLlevado;
        float relojLatigazo;
        Vector3 puntoLatigazo;
        int semillaAzar = 17;

        // Seguimiento de atención al colgar un dibujo (muestra figura + letrero + persona acercándose).
        PuestoMercadoJuego puestoRecienColgado;
        float tiempoAtencionColgado;

        // Estado para IObjetivoDeBarrio y métricas de respuesta del mundo.
        int ultimoHechos = -1;
        string ultimaClaveAhora = string.Empty;
        bool ultimoTerminado;
        Transform ultimoLugarSenalado;
        float tiempoSinAvance;
        float tiempoDesdeUltimaRespuesta;
        float mayorTramoSinRespuesta;
        bool camaraManualDesactivadaPorEste;
        bool seguimientoActivadoPorEste;
        bool anclaHiloPropia;
        bool atraccionHiloPropia;
        bool estuvoEnManchaFrameAnterior;
        bool limpiadoFueraDeMundo1;
        bool algunHuecoVisible;
        bool avisoSimulacroPropioActivo;
        Func<string, string> delegadoAyudaConversacion;

        public event Action AlCambiar;

        public string IdMundo => "mundo-1";
        public string ClaveObjetivo => LogicaActosMercado.ClaveObjetivo;
        public string ClaveAhora => ultimaClaveAhora;
        public int Hechos
        {
            get
            {
                EstadoProgresoMercado est = EstadoProgreso;
                return est.SalidaHeredadaAbierta && !est.UmbralHecho
                    ? Mathf.Clamp(est.PuestosHechos, 0, 4)
                    : est.LetrerosHechos;
            }
        }
        public int Total
        {
            get
            {
                EstadoProgresoMercado est = EstadoProgreso;
                return est.SalidaHeredadaAbierta && !est.UmbralHecho
                    ? 4
                    : LogicaActosMercado.TotalLetreros;
            }
        }
        public bool Terminado => EstadoProgreso.Terminado;
        public Transform LugarSenalado => ultimoLugarSenalado;
        public bool OfertaOIndicacionAyudaVisible => interfazAyuda && interfazAyuda.Visible;

        public bool Listo => inicializado;
        public int ActoActual => actoActual;
        public TablaDeDibujosMercado Tabla => tabla;
        public DibujoSueltoMercado DibujoLlevado => dibujoLlevado;
        public SiluetaDelMercado Silueta => silueta;
        public GloboDePapelMercado Globos => globos;
        public ControladorDeTirablesMercado Tirables => tirables;
        public GestorBusquedasMercado Busquedas => busquedas;
        public GestorConversacionesMercado Conversaciones => conversaciones;
        public SelectorAyudaMercado SelectorAyuda => selectorAyuda;
        public GestorHallazgosMercado Hallazgos => hallazgos;
        public IReadOnlyList<PizarraDePuesto> Pizarras => pizarras;
        public BancoSonidoMercado BancoSonido => bancoSonido;
        public AudioSource FuenteSfx => fuenteSfx;

        public bool ModoSoloTirarSinDibujos
        {
            get => modoSoloTirarSinDibujos;
            set
            {
                modoSoloTirarSinDibujos = value;
                busquedas.FijarModoSoloTirar(value);
                if (value && hiloFigura) hiloFigura.TemblorCercania = 0f;
            }
        }
        public IReadOnlyList<PuestoMercadoJuego> Puestos => puestos;
        public IReadOnlyList<DibujoSueltoMercado> DibujosSueltos => dibujos;
        public IReadOnlyList<CompradorDelMercado> Compradores => compradores;
        public float TiempoDesdeUltimaRespuesta => tiempoDesdeUltimaRespuesta;
        public float MayorTramoSinRespuesta => mayorTramoSinRespuesta;
        public float TiempoSinAvance => tiempoSinAvance;

        public int PersonasConNubeActivas
        {
            get
            {
                int n = 0;
                for (int i = 0; i < compradores.Count; i++)
                    if (compradores[i] && compradores[i].TieneNubeActiva) n++;
                return n;
            }
        }

        bool TieneSalidaHeredadaAbierta =>
            gestor && gestor.EstadoPartida != null && gestor.EstadoPartida.TieneSalidaHeredada("mundo-1");

        public EstadoProgresoMercado EstadoProgreso => new(
            EstaRehecho("umbral-cestas"),
            EstaRehecho("frito"),
            EstaRehecho("hielo"),
            EstaRehecho("vivo"),
            EstaRehecho("seco"),
            siluetaDespierta,
            TieneSalidaHeredadaAbierta);

        public void PrepararEnEditor(
            DatosJuegoMercado datos,
            GameObject prefabParaguas,
            GameObject prefabMochila,
            GameObject[] prefabsExtra,
            Transform cartel,
            AudioClip clipAtrapar,
            AudioClip clipColgar,
            AudioClip clipArrugar,
            AudioClip clipContenta,
            AudioClip clipHojas,
            BancoSonidoMercado banco = null)
        {
            datosJuego = datos;
            prefabTranseunteParaguas = prefabParaguas;
            prefabTranseunteMochila = prefabMochila;
            prefabsGenteVariada = prefabsExtra ?? Array.Empty<GameObject>();
            cartelVendedora = cartel;
            sfxAtrapar = clipAtrapar;
            sfxColgar = clipColgar;
            sfxArrugar = clipArrugar;
            sfxContenta = clipContenta;
            sfxHojas = clipHojas;
            if (banco != null) bancoSonido = banco;
        }

        // Enganches. Cada uno se rellena en su propio archivo parcial; sin relleno no hacen nada.
        partial void IniciarAcciones();
        partial void ActualizarAcciones(float dt, bool bloqueado);
        partial void LiberarAcciones();
        partial void IniciarRespuesta();
        partial void ActualizarRespuesta(float dt, bool bloqueado);
        partial void RespuestaAlColgar(PuestoMercadoJuego puesto, DibujoSueltoMercado dibujo, bool sirve);
        partial void RespuestaAlDistinguir(PuestoMercadoJuego puesto, ReglaAciertoPuesto regla);
        partial void LiberarRespuesta();
        partial void IniciarAyuda();
        partial void ActualizarAyuda(float dt, bool bloqueado);
        partial void AyudaAlAvanzar();
        partial void LiberarAyuda();
        partial void IniciarSemantica();
        partial void ActualizarSemantica(float dt, bool bloqueado);
        partial void LiberarSemantica();

        /// <summary>Un dibujo acaba de colgarse; el último valor dice si es el que ese puesto necesita.</summary>
        public event Action<PuestoMercadoJuego, DibujoSueltoMercado, bool> AlColgarDibujo;

        /// <summary>Un puesto acaba de distinguirse. Se avisa una sola vez por puesto y uso.</summary>
        public event Action<PuestoMercadoJuego> AlDistinguirPuesto;

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccionEntrada;
            ReconstruirAccionEntrada();
            if (inicializado && EsMundo1Activo())
                AplicarBloqueoEncuadreManual(true);
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionEntrada;
            LiberarAccionEntrada();
            RestaurarAlSalir();
        }

        void OnDestroy()
        {
            LiberarSemantica();
            LiberarAcciones();
            LiberarRespuesta();
            LiberarAyuda();
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionEntrada;
            LiberarAccionEntrada();
            if (gestor)
            {
                gestor.AlCambiarDeMundo -= AlCambiarDeMundo;
                gestor.AlRestaurarEstado -= AlRestaurarEstadoDePartida;
                gestor.AlVolverATitulo -= AlVolverATituloDesdeGestor;
            }
            busquedas?.LiberarRecursos();
            for (int i = 0; i < puestos.Count; i++)
                puestos[i]?.DestruirVisuales();
            RestaurarAlSalir();
        }

        void RestaurarAlSalir()
        {
            RestaurarSemanticaAlSalir();
            AplicarBloqueoEncuadreManual(false);
            AplicarSeguimientoCercano(false);
            tirables.LimpiarResalte();
            LimpiarAccionSenaladaEnPausa();
            LimpiarUltimoPuesto();
            busquedas?.Sarten?.LimpiarRastro();
            if (camaraCompuesta)
            {
                camaraCompuesta.SoltarCursorLibre(this);
                camaraCompuesta.PuntoDeAtencionExtra = null;
                if (camaraCompuesta.EnPlanoBreve) camaraCompuesta.SaltarPlanoBreve();
            }
            if (gestor && gestor.Guia)
                gestor.Guia.SolicitarOcultarPorAyudaExterna(this, false);
            if (hiloFigura)
            {
                if (anclaHiloPropia || dibujoLlevado != null)
                {
                    hiloFigura.SoltarAncla(this);
                    anclaHiloPropia = false;
                }
                if (atraccionHiloPropia)
                {
                    hiloFigura.SoltarAtraccionPunta(this);
                    atraccionHiloPropia = false;
                }
                hiloFigura.TemblorCercania = 0f;
            }
            if (gestor && gestor.AvisoSimulacro)
                gestor.AvisoSimulacro.Valor = 0f;
        }

        void Start() => IntentarInicializar();

        void Update()
        {
            if (!inicializado && !IntentarInicializar()) return;

            if (!EsMundo1Activo())
            {
                if (!limpiadoFueraDeMundo1)
                {
                    limpiadoFueraDeMundo1 = true;
                    RestaurarAlSalir();
                    if (globos) globos.LimpiarTodo();
                    conversaciones.SilenciarTodo();
                    if (hallazgos) hallazgos.OcultarMuestraInmediato();
                }
                return;
            }
            limpiadoFueraDeMundo1 = false;

            if (!camaraManualDesactivadaPorEste)
                AplicarBloqueoEncuadreManual(true);

            int mascara = CalcularMascaraProgreso(out string personaSecoActual);
            if (mascara != ultimaMascaraProgreso || !string.Equals(personaSecoActual, ultimaPersonaSeco, StringComparison.Ordinal))
                SincronizarDesdeProgreso();

            bool enManchaAhora = gestor && gestor.Movimiento && gestor.Movimiento.EstaEnMancha;
            if (enManchaAhora && !estuvoEnManchaFrameAnterior)
            {
                // Deja cualquier hoja en suelo firme antes de subir en mancha para no teletransportarla desde la pasarela.
                if (dibujoLlevado != null)
                    SoltarDibujoLlevadoConProteccion(dibujoLlevado);
                SoltarHiloPropioDelMercado();
            }
            estuvoEnManchaFrameAnterior = enManchaAhora;

            bool bloqueadoPorMenuOCuadro = EstaBloqueadoPorMenuOCuadro();
            float dt = Mathf.Min(Time.deltaTime, 0.1f);

            ActualizarSeguimientoDeCamara(dt, bloqueadoPorMenuOCuadro);

            bool enPlanoBreve = camaraCompuesta && (camaraCompuesta.EnPlanoBreve || camaraCompuesta.SaltoPlanoBreveEnEsteFotograma);
            if (!bloqueadoPorMenuOCuadro)
            {
                if (!enPlanoBreve)
                {
                    tiempoSinAvance += dt;
                    tiempoDesdeUltimaRespuesta += dt;
                    if (tiempoDesdeUltimaRespuesta > mayorTramoSinRespuesta)
                        mayorTramoSinRespuesta = tiempoDesdeUltimaRespuesta;

                    RecalcularAccionSenalada(dt);

                    bool ejecutoEntrada = false;
                    bool menuRecienCerrado = gestor && gestor.Menu && gestor.Menu.CerroEnEsteFotograma;
                    if (menuRecienCerrado) { }
                    else if (accionSoltarDibujo != null && accionSoltarDibujo.WasPerformedThisFrame())
                        ejecutoEntrada = PulsarSoltarDibujo();
                    else if (accionJuego != null && accionJuego.WasPerformedThisFrame() && !DebeIgnorarClicSobreInterfaz())
                        ejecutoEntrada = PulsarAccion();

                    if (ejecutoEntrada)
                        RecalcularAccionSenalada(0f, forzarSinHisteresis: true);
                }
                else
                {
                    LimpiarAccionSenaladaEnPausa();
                }

                ActualizarFocoDibujos();
                ActualizarHuecosDeLetreros();
                CosaTirable tirableSenalada = (!enPlanoBreve && accionSenaladaActual.EnAlcance)
                    ? accionSenaladaActual.Tirable
                    : null;
                tirables.ActualizarConEnfocadaExterna(dt, figura ? figura.transform : null, tirableSenalada);
                if (!modoSoloTirarSinDibujos)
                {
                    // La pista verbal por tiempo la lleva la escalera única (JuegoDelMercado.Ayuda.cs) para no duplicar voces.
                    bool sartenHuyendoAntes = busquedas.Sarten != null && busquedas.Sarten.Huyendo && !busquedas.Sarten.Encontrada;
                    busquedas.Actualizar(dt, figura ? figura.transform : null, camaraEscena ? camaraEscena : Camera.main,
                        hiloFigura, EstadoProgreso, dibujoLlevado != null, compradores, null);
                    if (sartenHuyendoAntes && dibujoLlevado != null && busquedas.Sarten != null && busquedas.Sarten.Encontrada)
                        SoltarDibujoLlevadoConProteccion(dibujoLlevado);
                    busquedas.Hielo?.ActualizarFrioFigurantes(dt, conversaciones.Figurantes);
                    busquedas.RecogerEstadosAbiertos(EstadoProgreso, bufferEstadosBusquedas);
                    selectorAyuda.Actualizar(dt, bufferEstadosBusquedas);
                    ActualizarVozDePuestos(dt);
                    ActualizarAyudaGlobal(dt);
                }
                ActualizarDibujos(dt);
                ActualizarHiloDeTinta(dt);
                ActualizarSilueta(dt);
                ActualizarCompradores(dt);
                ActualizarOclusionDeGente(dt);
                ActualizarObjetivo(notificarSiCambia: true);
            }
            else
            {
                LimpiarAccionSenaladaEnPausa();
                bool enTitulo = gestor && gestor.Menu && gestor.Menu.PantallaActual == PantallaMenu.Titulo;
                bool enRescate = gestor && gestor.SueloSeguro && gestor.SueloSeguro.EstaRescatando;
                if (enTitulo || enManchaAhora || enRescate)
                    SoltarHiloPropioDelMercado();
                if (enTitulo)
                {
                    if (hallazgos && hallazgos.MuestraActiva) hallazgos.OcultarMuestraInmediato();
                    if (globos) globos.LimpiarTodo();
                    conversaciones.SilenciarTodo();
                }
            }

            ActualizarAcciones(dt, bloqueadoPorMenuOCuadro || enPlanoBreve);
            ActualizarSemantica(dt, bloqueadoPorMenuOCuadro || enPlanoBreve);
            ActualizarRespuesta(dt, bloqueadoPorMenuOCuadro || enPlanoBreve);
            ActualizarAyuda(dt, bloqueadoPorMenuOCuadro || enPlanoBreve);
            ActualizarUltimoPuesto(dt, bloqueadoPorMenuOCuadro || enPlanoBreve);

            RectTransform rectTarjeta = gestor && gestor.TarjetaObjetivo && gestor.TarjetaObjetivo.Visible
                ? gestor.TarjetaObjetivo.RectTarjeta
                : null;

            if (globos)
                globos.Actualizar(dt, camaraEscena ? camaraEscena : Camera.main, bloqueadoPorMenuOCuadro || enPlanoBreve,
                    rectTarjeta);

            bool juegoHablando = (globos && globos.GlobosActivos > 0) || (hallazgos && hallazgos.MuestraActiva);
            conversaciones.Actualizar(
                dt,
                figura ? figura.transform : null,
                camaraEscena ? camaraEscena : Camera.main,
                bloqueadoPorMenuOCuadro || enPlanoBreve,
                juegoHablando,
                rectTarjeta,
                delegadoAyudaConversacion);
        }

        bool IntentarInicializar()
        {
            gestor = FindAnyObjectByType<GestorDeMundo>();
            if (!gestor || !gestor.Listo) return false;

            camaraCompuesta = gestor.Camara ? gestor.Camara : FindAnyObjectByType<CamaraCompuesta>();
            camaraEscena = camaraCompuesta ? camaraCompuesta.GetComponent<Camera>() : Camera.main;
            figura = gestor.Figura ? gestor.Figura : FindAnyObjectByType<FiguraEterea>();
            hiloFigura = figura ? figura.GetComponentInChildren<HiloDeTinta>() : null;

            fuenteSfx = GetComponent<AudioSource>();
            if (!fuenteSfx) fuenteSfx = gameObject.AddComponent<AudioSource>();
            fuenteSfx.playOnAwake = false;
            fuenteSfx.spatialBlend = 0f;

            contenedorHuecos = new GameObject("HuecosEnLetreros").transform;
            contenedorHuecos.SetParent(transform, false);

            tabla = datosJuego ? datosJuego.ConstruirTabla() : TablaDeDibujosMercado.CrearPorDefecto();

            ConstruirPuestos();
            ConstruirDibujos();
            ConstruirSilueta();
            ConstruirGlobos();
            ConstruirCompradores();
            tirables.RecogerDeEscena(transform.parent);

            var contBusquedas = new GameObject("BusquedasMercado").transform;
            contBusquedas.SetParent(transform, false);
            busquedas.Configurar(tirables, BuscarDibujo, dibujosPez, fuenteSfx, bancoSonido, contBusquedas);
            busquedas.AlAvanzarBusqueda += AlAvanzarBusquedaDelMercado;

            ConfigurarPizarrasConversacionesYHallazgos();

            gestor.AlCambiarDeMundo -= AlCambiarDeMundo;
            gestor.AlCambiarDeMundo += AlCambiarDeMundo;
            gestor.AlRestaurarEstado -= AlRestaurarEstadoDePartida;
            gestor.AlRestaurarEstado += AlRestaurarEstadoDePartida;
            gestor.AlVolverATitulo -= AlVolverATituloDesdeGestor;
            gestor.AlVolverATitulo += AlVolverATituloDesdeGestor;

            SincronizarDesdeProgreso();
            if (EsMundo1Activo())
                AplicarBloqueoEncuadreManual(true);

            inicializado = true;
            delegadoAyudaConversacion ??= ElegirAyudaParaConversacion;
            IniciarAcciones();
            IniciarRespuesta();
            IniciarAyuda();
            IniciarSemantica();
            return true;
        }

        void AlAvanzarBusquedaDelMercado()
        {
            selectorAyuda.RegistrarAvance();
            RegistrarRespuestaDelMundo(conAvance: true);
            ActualizarObjetivo(notificarSiCambia: true);
        }

        void ConfigurarPizarrasConversacionesYHallazgos()
        {
            pizarras.Clear();
            PizarraDePuesto[] encontradas = transform.parent
                ? transform.parent.GetComponentsInChildren<PizarraDePuesto>(true)
                : FindObjectsByType<PizarraDePuesto>(FindObjectsSortMode.None);
            for (int i = 0; i < encontradas.Length; i++)
            {
                PizarraDePuesto pz = encontradas[i];
                if (!pz) continue;
                pz.AlVoltear -= AlVoltearPizarra;
                pz.AlVoltear += AlVoltearPizarra;
                pizarras.Add(pz);
            }

            conversaciones.Configurar(transform.parent, transform);
            conversaciones.AlOirConversacionEntera -= AlOirConversacionEntera;
            conversaciones.AlOirConversacionEntera += AlOirConversacionEntera;

            if (!hallazgos)
            {
                var goH = new GameObject("GestorHallazgosMercado");
                goH.transform.SetParent(transform, false);
                hallazgos = goH.AddComponent<GestorHallazgosMercado>();
                hallazgos.Configurar(transform.parent);
            }

            tirables.AlTirarDeAlgo -= AlTirarComprobarHallazgo;
            tirables.AlTirarDeAlgo += AlTirarComprobarHallazgo;
        }

        void AlVoltearPizarra(PizarraDePuesto pz)
        {
            if (!pz || gestor == null || gestor.EstadoPartida == null) return;
            if (!gestor.EnVisitaDePrueba && gestor.EstadoPartida.RegistrarPizarraVolteada(pz.IdSigno))
                gestor.GuardarProgreso();
            RegistrarRespuestaDelMundo(conAvance: false);
        }

        void AlOirConversacionEntera(ConversacionRecoveco conv)
        {
            if (!conv || gestor == null || gestor.EstadoPartida == null) return;
            if (!gestor.EnVisitaDePrueba && gestor.EstadoPartida.RegistrarCharlaOida(conv.IdCharla))
                gestor.GuardarProgreso();
            RegistrarRespuestaDelMundo(conAvance: false);
        }

        void AlTirarComprobarHallazgo(CosaTirable tirada, bool _)
        {
            if (modoSoloTirarSinDibujos || !hallazgos || gestor == null) return;
            bool enVisitaDePrueba = gestor.EnVisitaDePrueba;
            if (hallazgos.ProcesarTiron(tirada, enVisitaDePrueba ? null : gestor.EstadoPartida))
            {
                if (!enVisitaDePrueba)
                    gestor.GuardarProgreso();
                RegistrarRespuestaDelMundo(conAvance: false);
            }
        }

        string ElegirAyudaParaConversacion(string idGrupo)
        {
            busquedas.RecogerEstadosAbiertos(EstadoProgreso, bufferEstadosBusquedas);
            return selectorAyuda.ElegirClaveParaConversacion(bufferEstadosBusquedas, idGrupo);
        }

        void ActualizarVozDePuestos(float dt)
        {
            if (!figura || !globos || dibujoLlevado != null) return;

            bufferClavesVoz.Clear();
            foreach (string clave in relojVozPuesto.Keys)
                bufferClavesVoz.Add(clave);
            for (int i = 0; i < bufferClavesVoz.Count; i++)
            {
                string clave = bufferClavesVoz[i];
                float resto = relojVozPuesto[clave] - dt;
                if (resto <= 0f) relojVozPuesto.Remove(clave);
                else relojVozPuesto[clave] = resto;
            }

            if (globos.GlobosActivos >= GloboDePapelMercado.MaximoGlobos) return;

            Vector3 posFig = figura.transform.position;
            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p == null || p.EstaRehecho || p.EsUmbral || p.EsCestaVacia) continue;
                if (EstaEnTrato(p)) continue;
                string claveVoz = DatosConversacionesMercado.ClaveVozDePuesto(p.IdSigno);
                if (string.IsNullOrEmpty(claveVoz)) continue;
                if (relojVozPuesto.ContainsKey(p.IdSigno)) continue;
                // Con un solo letrero pendiente, ese puesto tiene algo más útil que decir.
                if (OpcionesDelJuego.AyudaMercado == ModoAyudaMercado.Completa && p.IdSigno == IdUltimoPuestoPendiente) continue;

                float dist = p.DistanciaHorizontal(posFig);
                if (dist > AlcanceVozPuesto) continue;

                Transform ancla = BuscarAnclaVendedorDePuesto(p);
                globos.Mostrar(claveVoz, ancla, Vector3.up * 2.45f, 3.6f);
                relojVozPuesto[p.IdSigno] = CooldownVozPuesto;
                RegistrarRespuestaDelMundo(conAvance: false);
                break;
            }
        }

        Transform BuscarAnclaVendedorDePuesto(PuestoMercadoJuego p)
        {
            if (p == null || !p.Signo) return null;
            if (anclasVendedorPorPuesto.TryGetValue(p.IdSigno, out Transform cache) && cache)
                return cache;
            HabitanteEnEscena hab = p.Signo.GetComponentInChildren<HabitanteEnEscena>(true);
            Transform res = hab ? hab.transform : p.Signo.transform;
            anclasVendedorPorPuesto[p.IdSigno] = res;
            return res;
        }

        void ActualizarAyudaGlobal(float dt)
        {
            // Sustituido por la escalera progresiva única de JuegoDelMercado.Ayuda.cs (30/60/120/180/300 s)
            // para que los rumores por tiempo no compitan ni hablen cuando la ayuda está desactivada.
        }

        Transform BuscarPersonaMasCercanaEnMercado(Vector3 posFig)
        {
            Transform mejor = null;
            float menorDist = float.PositiveInfinity;

            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c || !c.gameObject.activeInHierarchy) continue;
                float d = DistanciaXZ(c.transform.position, posFig);
                if (d < menorDist) { menorDist = d; mejor = c.transform; }
            }

            FiguranteConversacion figCercano = conversaciones.BuscarFiguranteMasCercano(posFig, out float distFig);
            if (figCercano && distFig < menorDist)
            {
                menorDist = distFig;
                mejor = figCercano.transform;
            }

            return mejor;
        }

        void AlCambiarDeMundo(DatosDeMundo nuevoMundo)
        {
            if (nuevoMundo && nuevoMundo.idMundo == "mundo-1")
            {
                AplicarBloqueoEncuadreManual(true);
                SincronizarDesdeProgreso();
            }
            else
            {
                RestaurarAlSalir();
                if (globos) globos.LimpiarTodo();
            }
        }

        bool EsMundo1Activo() =>
            gestor && gestor.MundoActivo && gestor.MundoActivo.idMundo == "mundo-1";

        bool EstaBloqueadoPorMenuOCuadro()
        {
            if (gestor && gestor.EnTransicionDeMundo) return true;
            if (gestor && gestor.Menu && (gestor.Menu.Abierto || gestor.Menu.EnSecuenciaFinal)) return true;
            if (gestor && gestor.Vinetas && gestor.Vinetas.Activa) return true;
            if (gestor && gestor.CierreDeBarrio && gestor.CierreDeBarrio.Visible) return true;
            if (gestor && gestor.Movimiento && gestor.Movimiento.EstaEnMancha) return true;
            if (gestor && gestor.SueloSeguro && gestor.SueloSeguro.EstaRescatando) return true;
            if (camaraCompuesta && camaraCompuesta.EstaEncuadrando) return true;
            return false;
        }

        void AplicarBloqueoEncuadreManual(bool desactivar)
        {
            if (!camaraCompuesta) return;
            if (desactivar)
            {
                camaraCompuesta.EntradaManualEncuadreDesactivada = true;
                camaraManualDesactivadaPorEste = true;
            }
            else if (camaraManualDesactivadaPorEste)
            {
                camaraCompuesta.EntradaManualEncuadreDesactivada = false;
                camaraManualDesactivadaPorEste = false;
            }
        }

        void AplicarSeguimientoCercano(bool activar)
        {
            if (!camaraCompuesta) return;
            if (activar)
            {
                camaraCompuesta.DistanciaSeguimientoCercano = 6.8f;
                camaraCompuesta.AlturaSeguimientoCercano = 3.05f;
                camaraCompuesta.FovSeguimientoCercano = 46f;
                camaraCompuesta.SeguimientoCercanoActivo = true;
                seguimientoActivadoPorEste = true;
            }
            else if (seguimientoActivadoPorEste)
            {
                camaraCompuesta.SeguimientoCercanoActivo = false;
                camaraCompuesta.PuntoDeAtencionExtra = null;
                seguimientoActivadoPorEste = false;
            }
        }

        void ActualizarSeguimientoDeCamara(float dt, bool bloqueado)
        {
            if (!camaraCompuesta || !figura) return;

            // Planos compuestos para la llegada (z < 1,5) y para el tramo final de la puerta abierta (z >= 43 en el pasillo central).
            Vector3 posFig = figura.transform.position;
            bool enPuertaFinal = Terminado && posFig.z >= ZFinSeguimientoPuerta && Mathf.Abs(posFig.x) <= 3.6f;
            bool enJuegoActivo = !bloqueado && posFig.z >= ZInicioSeguimientoCercano && !enPuertaFinal;
            AplicarSeguimientoCercano(enJuegoActivo);

            if (!enJuegoActivo) return;

            // Tras colgar un dibujo, abre la mirada entre la figura, el letrero y la persona más cercana que acude.
            if (puestoRecienColgado != null && tiempoAtencionColgado > 0f)
            {
                tiempoAtencionColgado -= dt;
                bool sigueValido = puestoRecienColgado.DibujoColgado != null || tiempoAtencionColgado > 1.2f;
                if (!sigueValido || DistanciaXZ(figura.transform.position, puestoRecienColgado.PosicionFrente) > 8.5f)
                {
                    puestoRecienColgado = null;
                    tiempoAtencionColgado = 0f;
                    camaraCompuesta.PuntoDeAtencionExtra = null;
                }
                else
                {
                    Vector3 ancla = puestoRecienColgado.PosicionLetreroMundo;
                    CompradorDelMercado cercana = BuscarPersonaMasCercanaAPuesto(puestoRecienColgado);
                    if (cercana)
                        ancla = Vector3.Lerp(ancla, cercana.transform.position + Vector3.up * 1.4f, 0.35f);
                    camaraCompuesta.PuntoDeAtencionExtra = ancla;
                }
            }
            else
            {
                camaraCompuesta.PuntoDeAtencionExtra = null;
            }
        }

        CompradorDelMercado BuscarPersonaMasCercanaAPuesto(PuestoMercadoJuego puesto)
        {
            CompradorDelMercado mejor = null;
            float menor = 14f;
            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c || c.PuestoDestino != puesto) continue;
                float d = DistanciaXZ(c.transform.position, puesto.PosicionFrente);
                if (d < menor) { menor = d; mejor = c; }
            }
            return mejor;
        }

        void ActualizarOclusionDeGente(float dt)
        {
            if (!camaraEscena || !figura) return;
            Vector3 camPos = camaraEscena.transform.position;
            Vector3 figCentro = figura.transform.position + Vector3.up * 1.05f;
            Vector3 ab = figCentro - camPos;
            float largoSq = ab.sqrMagnitude;
            if (largoSq < 0.25f) return;

            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c) continue;
                Vector3 p = c.transform.position + Vector3.up * 1.05f;
                float t = Vector3.Dot(p - camPos, ab) / largoSq;
                float objetivo = 0f;
                if (t > 0.04f && t < 0.94f)
                {
                    Vector3 proj = camPos + ab * t;
                    float dPerp = Vector3.Distance(p, proj);
                    if (dPerp < 1.55f)
                        objetivo = Mathf.Lerp(0.92f, 0.45f, Mathf.Clamp01((dPerp - 0.55f) / 1.0f));
                }
                c.ActualizarDesvanecerOclusion(objetivo, dt);
            }
        }

        void ReconstruirAccionEntrada()
        {
            LiberarAccionEntrada();
            OpcionesDelJuego.AsegurarInicializado();
            string rutaTeclado = OpcionesDelJuego.Controles.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado);
            string rutaMando = OpcionesDelJuego.Controles.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Mando);

            accionJuego = new InputAction("AccionMercado", InputActionType.Button);
            if (!string.IsNullOrWhiteSpace(rutaTeclado)) accionJuego.AddBinding(rutaTeclado);
            if (!string.IsNullOrWhiteSpace(rutaMando)) accionJuego.AddBinding(rutaMando);
            accionJuego.AddBinding("<Mouse>/leftButton");
            accionJuego.performed += AlEjecutarDispositivoAccion;
            accionJuego.Enable();
            ReconstruirAccionSoltar();
        }

        void LiberarAccionEntrada()
        {
            LiberarAccionSoltar();
            if (accionJuego == null) return;
            accionJuego.performed -= AlEjecutarDispositivoAccion;
            accionJuego.Disable();
            accionJuego.Dispose();
            accionJuego = null;
        }

        bool DebeIgnorarClicSobreInterfaz()
        {
            if (accionJuego?.activeControl?.device is not Mouse) return false;
            if (EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return true;
            if (OfertaLocalizarVisible && interfazAyuda && interfazAyuda.RectHoja && Mouse.current != null &&
                RectTransformUtility.RectangleContainsScreenPoint(interfazAyuda.RectHoja, Mouse.current.position.ReadValue(), null))
                return true;
            return false;
        }

        void ConstruirPuestos()
        {
            puestos.Clear();
            puestosPorId.Clear();
            anclasVendedorPorPuesto.Clear();

            string[] ids = { "umbral-cestas", "frito", "hielo", "vivo", "seco", "toldos" };
            for (int i = 0; i < ids.Length; i++)
            {
                SignoEnEscena signo = gestor.BuscarSignoEnEscena(ids[i]);
                if (!signo) continue;
                var p = PuestoMercadoJuego.CrearDesdeSigno(signo, ids[i]);
                puestos.Add(p);
                puestosPorId[p.IdSigno] = p;

                if (ids[i] == "umbral-cestas")
                {
                    var vacia = PuestoMercadoJuego.CrearCestaVacia(signo);
                    puestos.Add(vacia);
                    puestosPorId[vacia.IdSigno] = vacia;
                }
            }
        }

        void ConstruirDibujos()
        {
            dibujos.Clear();
            dibujosPorId.Clear();
            dibujosPez.Clear();

            var contenedor = new GameObject("DibujosSueltosMercado").transform;
            contenedor.SetParent(transform, false);

            var definiciones = datosJuego && datosJuego.dibujos is { Length: > 0 }
                ? datosJuego.dibujos
                : CrearDefinicionesDibujosPorDefecto();

            for (int i = 0; i < definiciones.Length; i++)
            {
                DefinicionDibujoMercado def = definiciones[i];
                if (def == null || string.IsNullOrWhiteSpace(def.idDibujo)) continue;

                // El pez cualquiera sale en 2 o 3 escondites: creamos 3 ejemplares reales (todos ocultos al empezar).
                int copias = def.esAmbiguo ? 3 : 1;
                for (int c = 0; c < copias; c++)
                {
                    var go = new GameObject(c == 0 ? "Dibujo_" + def.idDibujo : $"Dibujo_{def.idDibujo}_{c}");
                    go.transform.SetParent(contenedor, false);
                    var comp = go.AddComponent<DibujoSueltoMercado>();
                    comp.Configurar(def, i * 1.37f + c * 0.61f);
                    comp.OcultarEnEscondite();
                    dibujos.Add(comp);
                    if (c == 0) dibujosPorId[def.idDibujo] = comp;
                    if (def.esAmbiguo) dibujosPez.Add(comp);
                }
            }
        }

        void ConstruirSilueta()
        {
            // Sale despejada por delante y hacia el pasillo del cartel de LA MARCHANDE para no rozar jamás el muro.
            Vector3 posCartel = cartelVendedora
                ? cartelVendedora.position - cartelVendedora.forward * 1.25f - cartelVendedora.right * 1.45f
                : new Vector3(4.35f, 0f, 7.15f);
            posCartel.y = 0f;

            var go = new GameObject("SiluetaDelMercado");
            go.transform.SetParent(transform, false);
            silueta = go.AddComponent<SiluetaDelMercado>();
            silueta.Configurar(posCartel, cartelVendedora);
        }

        void ConstruirGlobos()
        {
            var go = new GameObject("GlobosDelMercado");
            go.transform.SetParent(transform, false);
            globos = go.AddComponent<GloboDePapelMercado>();
            globos.Configurar();
        }

        void ConstruirCompradores()
        {
            compradores.Clear();
            var existentes = FindObjectsByType<RecorridoTranseunte>(FindObjectsSortMode.None);

            Vector3[] iniciosExtra =
            {
                new(-3.1f, 0f, 8.5f),   // 0 extra: acceso cestas
                new(-1.5f, 0f, 10.6f),  // 1 extra: acceso cestas
                new(-1.8f, 0f, 29.2f),  // 2 extra: nave media-norte oeste
                new(1.8f, 0f, 33.2f),   // 3 extra: nave norte este
            };
            float[] estaturasExtra = { 0.98f, 1.04f, 0.94f, 1.02f };
            Vector3[] salidasNave =
            {
                new(-2.0f, 0f, 12.6f),
                new(2.2f, 0f, 12.6f),
                new(-1.8f, 0f, 35.2f),
                new(1.8f, 0f, 35.2f),
            };
            Vector3[] salidasCestas =
            {
                new(-2.4f, 0f, 9.6f),
                new(-0.4f, 0f, 10.8f),
            };

            // 1. Reutiliza los dos transeúntes ya presentes en Mercado.unity (Paraguas y Mochila).
            for (int i = 0; i < existentes.Length && compradores.Count < 6; i++)
            {
                RecorridoTranseunte rec = existentes[i];
                if (!rec) continue;
                int idx = compradores.Count;
                var compPers = rec.GetComponent<ComportamientoPersonaje>();
                bool esParaguas = !compPers || compPers.Rol == RolPersonaje.TranseunteParaguas;
                var c = rec.GetComponent<CompradorDelMercado>() ?? rec.gameObject.AddComponent<CompradorDelMercado>();
                c.Configurar(2.45f + (idx % 2) * 0.14f, esParaguas, salidasNave[idx % salidasNave.Length],
                    estatura: esParaguas ? 1.02f : 0.94f, inicioPaseo: idx);
                c.ParaCestas = false;
                compradores.Add(c);
            }

            // 2. Añade hasta 4 personas variadas usando habitantes de paso ya aprobados de los otros barrios (sin idPersona).
            var contenedorExtra = new GameObject("GenteDelMercado").transform;
            contenedorExtra.SetParent(transform, false);

            int extraIdx = 0;
            while (compradores.Count < 6)
            {
                int idx = compradores.Count;
                GameObject prefab = null;
                bool tieneParaguas = false;

                if (prefabsGenteVariada != null && prefabsGenteVariada.Length > 0)
                    prefab = prefabsGenteVariada[extraIdx % prefabsGenteVariada.Length];

                if (!prefab)
                {
                    tieneParaguas = extraIdx % 2 == 0;
                    prefab = tieneParaguas ? prefabTranseunteParaguas : prefabTranseunteMochila;
                }
                if (!prefab) break;

                Vector3 posInicio = iniciosExtra[extraIdx % iniciosExtra.Length];
                GameObject instancia = Instantiate(prefab, posInicio, Quaternion.identity, contenedorExtra);
                instancia.name = "PersonaMercado_" + idx;

                // Retira cualquier HabitanteEnEscena por seguridad para no arrastrar idPersona alguno.
                if (instancia.TryGetComponent(out HabitanteEnEscena hab))
                    Destroy(hab);

                var compM1 = instancia.GetComponent<ComportamientoPersonaje>();
                if (compM1)
                {
                    tieneParaguas = compM1.Rol == RolPersonaje.TranseunteParaguas;
                    compM1.ForzarEstado(true, inmediato: true);
                }

                bool paraCestas = extraIdx < 2;
                Vector3 salida = paraCestas
                    ? salidasCestas[extraIdx % salidasCestas.Length]
                    : salidasNave[idx % salidasNave.Length];

                var c = instancia.AddComponent<CompradorDelMercado>();
                c.Configurar(2.40f + (idx % 3) * 0.15f, tieneParaguas, salida,
                    estatura: estaturasExtra[extraIdx % estaturasExtra.Length], inicioPaseo: idx + 2);
                c.ParaCestas = paraCestas;
                compradores.Add(c);
                extraIdx++;
            }
        }

        void AlRestaurarEstadoDePartida() => SincronizarDesdeProgreso(forzarReinicioTransitorio: true);

        void AlVolverATituloDesdeGestor()
        {
            if (hallazgos != null) hallazgos.OcultarMuestraInmediato();
            if (globoRespuesta) globoRespuesta.Ocultar();
            if (conversaciones != null) conversaciones.SilenciarTodo();
            ReiniciarAyudaPorPartida();
            if (camaraCompuesta) camaraCompuesta.SoltarCursorLibre(this);
            if (gestor && gestor.Guia) gestor.Guia.SolicitarOcultarPorAyudaExterna(this, false);
        }

        /// <summary>
        /// Sincroniza el acto, las búsquedas (con la semilla de la partida), la Silueta y las personas con nube.
        /// Nunca pone dibujos a la vista al empezar ni vuelve a esconder los que ya descubrió quien juega.
        /// </summary>
        public void SincronizarDesdeProgreso() => SincronizarDesdeProgreso(forzarReinicioTransitorio: false);

        void SincronizarDesdeProgreso(bool forzarReinicioTransitorio)
        {
            int semilla = ResolverSemillaDePartida();
            int mascaraActual = CalcularMascaraProgreso(out _);
            bool progresoRetrocedio = ultimaMascaraProgreso > 0 && (mascaraActual & ~ultimaMascaraProgreso) == 0 && mascaraActual < ultimaMascaraProgreso;
            bool reinicioCompleto = forzarReinicioTransitorio || semillaBusquedasActiva == 0 || semilla != semillaBusquedasActiva || progresoRetrocedio || !inicializado;

            if (reinicioCompleto)
            {
                dibujoLlevado = null;
                relojLatigazo = 0f;
                puestoRecienColgado = null;
                tiempoAtencionColgado = 0f;
                primerCuadroNotificado = gestor != null && gestor.Progreso != null && gestor.Progreso.ExistePrimerCuadro;
                LimpiarEstadoAcciones(incluirProtecciones: true);
                LimpiarUltimoPuesto();
                SincronizarSemanticaAlReiniciar();
                if (camaraCompuesta) camaraCompuesta.PuntoDeAtencionExtra = null;
                SoltarHiloPropioDelMercado();
                if (globos) globos.LimpiarTodo();

                for (int i = 0; i < puestos.Count; i++)
                    puestos[i].LimpiarSinSoltar();
            }

            siluetaDespierta = LogicaActosMercado.DebeEstarSiluetaActivaAlRestaurar(EstadoProgreso);
            actoActual = LogicaActosMercado.CalcularActo(EstadoProgreso);
            planoPuertaMostrado = EstadoProgreso.Terminado;

            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c || !c.ParaCestas) continue;
                Vector3 salida = actoActual >= 2
                    ? (i % 2 == 0 ? new Vector3(-2.0f, 0f, 13.5f) : new Vector3(2.0f, 0f, 13.5f))
                    : (i % 2 == 0 ? new Vector3(-2.4f, 0f, 9.6f) : new Vector3(-0.4f, 0f, 10.8f));
                c.FijarPuntoSalida(salida);
            }

            if (silueta)
            {
                if (siluetaDespierta && !EstadoProgreso.CuatroPuestosHechos)
                    silueta.Despertar(inmediatoEnNave: true);
                else if (!siluetaDespierta || reinicioCompleto || EstadoProgreso.CuatroPuestosHechos)
                    silueta.ReiniciarEnCartel();
            }

            if (gestor && gestor.AvisoSimulacro && (!silueta || !silueta.Activa))
                gestor.AvisoSimulacro.Valor = 0f;

            SincronizarDibujosConProgreso(reiniciarTodosOcultos: reinicioCompleto);

            if (reinicioCompleto)
            {
                semillaBusquedasActiva = semilla;
                busquedas.ReiniciarConSemilla(semilla, tirables, EstadoProgreso);
                selectorAyuda.Reiniciar();
                relojVozPuesto.Clear();
                if (hallazgos) hallazgos.AsignarConSemilla(semilla, tirables.Tirables);
                if (EstadoProgreso.LetrerosHechos == 0)
                    busquedas.RestablecerPrimerTironParaPartidaNueva();
                else
                    busquedas.RegistrarPrimerTiron();
            }
            else
            {
                busquedas.SincronizarDisponibilidadPorProgreso(EstadoProgreso);
            }

            DatosDeProgreso estadoGuardado = gestor ? gestor.EstadoPartida : null;
            conversaciones.SincronizarDesdeProgreso(estadoGuardado, reiniciarEnCurso: reinicioCompleto);
            if (hallazgos) hallazgos.SincronizarDesdeProgreso(estadoGuardado);
            for (int i = 0; i < pizarras.Count; i++)
                if (pizarras[i]) pizarras[i].Restaurar(estadoGuardado != null && estadoGuardado.PizarraEstaVolteada(pizarras[i].IdSigno));

            ReasignarGenteDelActoActual();

            ultimaMascaraProgreso = CalcularMascaraProgreso(out ultimaPersonaSeco);
            tiempoSinAvance = 0f;
            ActualizarObjetivo(notificarSiCambia: true);
        }

        /// <summary>Reinicia todas las búsquedas del Mercado con una semilla explícita (usado por pruebas y partidas nuevas).</summary>
        public void ReiniciarBusquedasConSemilla(int semilla)
        {
            if (semilla == 0) semilla = 4201;
            if (gestor != null && gestor.EstadoPartida != null && !gestor.EnVisitaDePrueba)
                gestor.EstadoPartida.semillaMercado = semilla;
            semillaBusquedasActiva = 0;
            tiempoDesdeUltimaRespuesta = 0f;
            mayorTramoSinRespuesta = 0f;
            tiempoSinAvance = 0f;
            SincronizarDesdeProgreso();
        }

        int ResolverSemillaDePartida()
        {
            if (gestor != null && gestor.EstadoPartida != null)
            {
                if (gestor.EstadoPartida.semillaMercado == 0)
                    gestor.EstadoPartida.semillaMercado = 4201;
                return gestor.EstadoPartida.semillaMercado;
            }
            return 4201;
        }

        void SincronizarDibujosConProgreso(bool reiniciarTodosOcultos)
        {
            for (int i = 0; i < dibujos.Count; i++)
            {
                DibujoSueltoMercado d = dibujos[i];
                if (!d) continue;

                bool yaConsumido = EstaDibujoYaConsumidoPorProgreso(d.IdDibujo);
                if (yaConsumido)
                {
                    d.MarcarConsumido();
                    continue;
                }

                if (reiniciarTodosOcultos)
                    d.OcultarEnEscondite();
            }
        }

        bool EstaDibujoYaConsumidoPorProgreso(string idDibujo)
        {
            if (tabla.EsAmbiguo(idDibujo))
                return EstadoProgreso.CuatroPuestosHechos;

            if (!tabla.BuscarAciertoDeDibujo(idDibujo, out ReglaAciertoPuesto regla))
                return false;

            if (!puestosPorId.TryGetValue(regla.idSigno, out PuestoMercadoJuego puesto))
                return false;

            if (!puesto.EstaRehecho) return false;
            if (puesto.PermiteSegundoUso)
                return string.Equals(puesto.IdPersonaRehecha, regla.idPersona, StringComparison.Ordinal);

            return true;
        }

        /// <summary>
        /// Ejecuta exactamente la acción calculada en <see cref="AccionActual"/> para este fotograma:
        /// distraer a la Silueta, colgar un dibujo en un puesto, atrapar, tirar del objeto señalado,
        /// descolgar o soltar lejos de carteles.
        /// </summary>
        public bool PulsarAccion()
        {
            if (!inicializado || !figura || EstaBloqueadoPorMenuOCuadro()) return false;
            if (accionJuego?.activeControl?.device != null)
                avisoAccion?.NotificarDispositivo(accionJuego.activeControl.device);

            if (fotogramaCalculoAccion != Time.frameCount)
                RecalcularAccionSenalada(0f);

            AccionSenalada accion = accionSenaladaActual;
            Vector3 posFig = figura.transform.position;

            if (!accion.EsValida)
            {
                // Si está ante un cartel amenazado por la Silueta, estira el hilo hacia ella sin descolgar.
                PuestoMercadoJuego amenazado = BuscarPuestoConDibujoRetirable(posFig);
                if (amenazado != null && silueta && silueta.AmenazaA(amenazado.IdSigno))
                {
                    LanzarLatigazo(Vector3.Lerp(posFig, silueta.Posicion, 0.6f) + Vector3.up * 1.15f);
                    RegistrarRespuestaDelMundo(conAvance: false);
                    return true;
                }
                return false;
            }

            if (!accion.EnAlcance)
            {
                // Con un hueco visible pero fuera de alcance, estira la línea sin soltar la hoja.
                if (dibujoLlevado != null && accion.Tipo == TipoAccionMercado.ColgarDibujo && accion.Puesto != null)
                {
                    LanzarLatigazo(Vector3.Lerp(posFig + Vector3.up * 1.15f, accion.Puesto.PosicionLetreroMundo, 0.6f));
                    RegistrarRespuestaDelMundo(conAvance: false);
                    return true;
                }
                return false;
            }

            switch (accion.Tipo)
            {
                case TipoAccionMercado.DistraerSilueta:
                    if (accion.Silueta && accion.Silueta.Distraer())
                    {
                        LanzarLatigazo(accion.Silueta.Posicion + Vector3.up * 1.15f);
                        ReproducirSfx(sfxHojas, 0.85f);
                        RegistrarRespuestaDelMundo(conAvance: false);
                        ActualizarObjetivo(notificarSiCambia: true);
                        return true;
                    }
                    return false;

                case TipoAccionMercado.ColgarDibujo:
                    if (dibujoLlevado && accion.Puesto != null)
                    {
                        ColgarDibujoEnPuesto(dibujoLlevado, accion.Puesto);
                        return true;
                    }
                    return false;

                case TipoAccionMercado.AtraparSartenRodante:
                    if (!modoSoloTirarSinDibujos && busquedas.Sarten != null &&
                        busquedas.Sarten.IntentarAtraparRodantePorBoton(posFig))
                    {
                        if (dibujoLlevado != null)
                            SoltarDibujoLlevadoConProteccion(dibujoLlevado);
                        LanzarLatigazo(busquedas.Sarten.PosicionRodante);
                        RegistrarRespuestaDelMundo(conAvance: true);
                        ActualizarObjetivo(notificarSiCambia: true);
                        return true;
                    }
                    return false;

                case TipoAccionMercado.AtraparDibujo:
                    if (accion.Dibujo && accion.Dibujo.PuedeSerAtrapado)
                    {
                        if (dibujoLlevado && dibujoLlevado != accion.Dibujo)
                            SoltarDibujoLlevadoConProteccion(dibujoLlevado);
                        AtraparDibujo(accion.Dibujo);
                        return true;
                    }
                    return false;

                case TipoAccionMercado.TirarObjeto:
                    if (accion.Tirable &&
                        tirables.EjecutarTirarSobre(accion.Tirable, figura.transform, fuenteSfx, bancoSonido, compradores, out _))
                    {
                        busquedas.RegistrarPrimerTiron();
                        LanzarLatigazo(accion.Tirable.PuntoAnclaMundo);
                        RegistrarRespuestaDelMundo(conAvance: false);
                        ActualizarObjetivo(notificarSiCambia: true);
                        return true;
                    }
                    return false;

                case TipoAccionMercado.DescolgarDibujo:
                    if (accion.Puesto != null && accion.Puesto.DibujoColgado != null)
                    {
                        DibujoSueltoMercado retirado = accion.Puesto.DescolgarParaLlevar();
                        if (retirado)
                        {
                            AlRetirarORehacerPuestoSemantica(accion.Puesto);
                            AtraparDibujo(retirado);
                            RegistrarBloqueoTrasDescolgar(accion.Puesto, retirado);
                            return true;
                        }
                    }
                    return false;

                case TipoAccionMercado.SoltarDibujo:
                    // Delante de un cartel recién descolgado, E no suelta ni cuelga: solo la tecla SoltarDibujo.
                    if (accionSoloConTeclaSoltar || dibujoLlevado == null)
                        return false;
                    SoltarDibujoLlevadoConProteccion(dibujoLlevado);
                    return true;

                default:
                    return false;
            }
        }

        void AtraparDibujo(DibujoSueltoMercado dibujo)
        {
            LimpiarProteccionSiAtrapado(dibujo);
            LimpiarSenueloPezSiCoincide(dibujo);
            LanzarLatigazo(dibujo.PosicionCaptura);
            Vector3 escape = dibujo.PosicionCaptura - figura.transform.position;
            dibujo.AtraparComoCometa(escape);
            dibujoLlevado = dibujo;
            ReproducirSfx(sfxAtrapar, 0.80f);
            RegistrarRespuestaDelMundo(conAvance: false);
            ActualizarObjetivo(notificarSiCambia: true);
        }

        float tiempoUltimoColgado = -10f;

        void ColgarDibujoEnPuesto(DibujoSueltoMercado dibujo, PuestoMercadoJuego puesto)
        {
            tiempoUltimoColgado = Time.time;
            RegistrarBloqueoTrasColgar(puesto);
            LanzarLatigazo(puesto.PosicionLetreroMundo);
            dibujoLlevado = null;
            puesto.Colgar(dibujo, Time.time);
            puesto.OcultarHueco();
            puestoRecienColgado = puesto;
            tiempoAtencionColgado = 4.2f;
            ReproducirSfx(sfxColgar, 0.88f);

            if (!primerCuadroNotificado && puesto.Signo && !puesto.EstaRehecho && (!gestor || !gestor.EnVisitaDePrueba))
            {
                primerCuadroNotificado = true;
                gestor?.NotificarPrimerEncuadreDeSigno(puesto.Signo);
            }

            // En el acto 3, al colgar un dibujo en un puesto del acto, la Silueta se despega en silencio
            // y un plano breve de 2 s (saltable) muestra el cartel con el hueco vacío.
            if (LogicaActosMercado.DebeDespertarSiluetaAlColgar(EstadoProgreso, puesto.IdSigno))
            {
                siluetaDespierta = true;
                actoActual = LogicaActosMercado.CalcularActo(EstadoProgreso);
                if (silueta && silueta.Despertar(inmediatoEnNave: false))
                    MostrarPlanoDespegueSilueta();
            }

            AtraerGenteAlPuestoRecienColgado(puesto, dibujo.IdDibujo);
            bool sirve = tabla.SirveEnPuesto(dibujo.IdDibujo, puesto.IdSigno, out _);
            AlColgarEnPuestoSemantica(puesto, dibujo, sirve);
            RespuestaAlColgar(puesto, dibujo, sirve);
            AlColgarDibujo?.Invoke(puesto, dibujo, sirve);
            RegistrarRespuestaDelMundo(conAvance: false);
            ActualizarObjetivo(notificarSiCambia: true);
        }

        void MostrarPlanoDespegueSilueta()
        {
            if (!camaraCompuesta || !cartelVendedora) return;
            Vector3 normalCartel = -cartelVendedora.forward;
            normalCartel.y = 0f;
            if (normalCartel.sqrMagnitude < 0.001f) normalCartel = Vector3.back;
            normalCartel.Normalize();

            Vector3 posCam = cartelVendedora.position + normalCartel * 5.2f - cartelVendedora.right * 0.72f + Vector3.up * 2.02f;
            Vector3 mirada = cartelVendedora.position + Vector3.up * 1.72f - cartelVendedora.right * 0.45f;
            camaraCompuesta.MostrarPlanoBreve(posCam, mirada, 44f, 2.0f, saltable: true);
        }

        void MostrarPlanoPuertaAbierta()
        {
            if (planoPuertaMostrado || !camaraCompuesta || !gestor || !gestor.SalidaActiva) return;
            planoPuertaMostrado = true;
            Vector3 puerta = gestor.SalidaActiva.transform.position;
            Vector3 posCam = puerta + new Vector3(1.6f, 2.7f, -9.2f);
            Vector3 mirada = puerta + new Vector3(0f, 2.2f, 0f);
            camaraCompuesta.MostrarPlanoBreve(posCam, mirada, 46f, 2.0f, saltable: true);
        }

        void AtraerGenteAlPuestoRecienColgado(PuestoMercadoJuego puesto, string idDibujo)
        {
            if (puesto == null || string.IsNullOrEmpty(idDibujo)) return;

            // Con una hoja equivocada o ambigua responde enseguida quien vende, sin atraer compradores a pisar la enseñanza.
            if (!tabla.SirveEnPuesto(idDibujo, puesto.IdSigno, out ReglaAciertoPuesto acierto))
                return;

            string demandaPrincipal = acierto.idDemandaNecesaria;
            if (string.IsNullOrEmpty(demandaPrincipal)) return;
            tabla.BuscarDemanda(demandaPrincipal, out DefinicionDemandaMercado defDemanda);
            string icono = defDemanda != null ? defDemanda.icono : idDibujo;

            // Respeta siempre el máximo de 4 personas con nube simultáneas.
            // Si ya hay alguien cercano caminando a este puesto con la misma demanda, se cuenta y se le quita cualquier pausa de pista.
            Vector3 centroEspera = CalcularCentroEspera(puesto);
            var yaAtraidas = new HashSet<CompradorDelMercado>();
            int redirigidas = 0;

            for (int i = 0; i < compradores.Count && redirigidas < 2; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c || c.PuestoDestino != puesto || c.Estado != EstadoComprador.CaminandoAPuesto) continue;
                if (!string.Equals(c.IdDemanda, demandaPrincipal, StringComparison.Ordinal)) continue;
                float dEsp = DistanciaXZ(c.transform.position, centroEspera);
                float limiteYaCerca = redirigidas == 0 ? 8.5f : 11.5f;
                if (dEsp <= limiteYaCerca)
                {
                    c.ActivarPrisaHaciaPuesto();
                    yaAtraidas.Add(c);
                    redirigidas++;
                }
            }

            for (int pasada = 0; pasada < 2 && redirigidas < 2; pasada++)
            {
                float limiteCerca = redirigidas == 0 ? 8.5f : 11.5f;
                CompradorDelMercado mejor = null;
                float mejorPuntaje = float.PositiveInfinity;
                for (int i = 0; i < compradores.Count; i++)
                {
                    CompradorDelMercado c = compradores[i];
                    if (!c || !c.gameObject.activeInHierarchy || c.EnIntercambio || yaAtraidas.Contains(c)) continue;
                    if (puesto.EsUmbral && !c.ParaCestas && pasada == 0) continue;

                    // Jamás interrumpe reacciones activas; en pasada 1 solo permite ObservandoPuesto si ya pedía lo mismo.
                    if (c.Estado == EstadoComprador.ReaccionandoContenta ||
                        c.Estado == EstadoComprador.ReaccionandoDefraudada)
                        continue;
                    if (pasada == 0 && c.Estado == EstadoComprador.ObservandoPuesto)
                        continue;

                    // Regla de demanda fija: solo redirige a quien ya pedía esto o aún no mostró una demanda.
                    if (!DecisorDeCompraMercado.PuedeRedirigirseSinCambiarDemanda(c.TieneDemandaMostrada, c.IdDemanda, demandaPrincipal))
                        continue;

                    // No roba a una compradora silenciosa ya despachada hacia otro puesto con hoja colgada pendiente.
                    if (!c.TieneDemandaMostrada && c.Estado == EstadoComprador.CaminandoAPuesto &&
                        !string.IsNullOrEmpty(c.IdDemanda) &&
                        !string.Equals(c.IdDemanda, demandaPrincipal, StringComparison.Ordinal) &&
                        c.PuestoDestino != null && c.PuestoDestino.DibujoColgado != null)
                        continue;

                    float d = DistanciaXZ(c.transform.position, centroEspera);
                    bool visible = EstaALaVista(c.transform.position);
                    float puntaje;
                    if (redirigidas == 0)
                    {
                        if (d <= limiteCerca)
                            puntaje = d;
                        else if (!visible && PuedeReposicionarseFueraDeVista(c))
                            // Quien está lejos y fuera de cuadro puede entrar por el pasillo sin desaparecer a la vista.
                            puntaje = limiteCerca + 0.5f + (c.Estado == EstadoComprador.CaminandoAPuesto ? 0.4f : 0f) + d * 0.02f;
                        else
                            puntaje = d + 12f;
                    }
                    else
                    {
                        puntaje = Mathf.Abs(d - 8.5f);
                        if (d > limiteCerca && visible) puntaje += 10f;
                    }

                    // Prioriza ligeramente a quien ya llevaba esta misma demanda visible.
                    if (c.TieneDemandaMostrada && string.Equals(c.IdDemanda, demandaPrincipal, StringComparison.Ordinal))
                        puntaje -= 1.2f;

                    if (puntaje < mejorPuntaje)
                    {
                        mejorPuntaje = puntaje;
                        mejor = c;
                    }
                }

                if (mejor != null)
                {
                    float distActual = DistanciaXZ(mejor.transform.position, centroEspera);
                    float umbralReposicion = redirigidas == 0 ? 8.5f : 7.8f;
                    bool lejosFueraDeVista = !puesto.EsUmbral &&
                                             distActual > umbralReposicion &&
                                             !EstaALaVista(mejor.transform.position) &&
                                             PuedeReposicionarseFueraDeVista(mejor);
                    if (lejosFueraDeVista &&
                        IntentarPuntoFueraDeVistaCerca(centroEspera, redirigidas == 0 ? 5.6f : 5.8f, redirigidas == 0 ? 7.6f : 7.6f, out Vector3 entradaNave))
                    {
                        mejor.transform.position = entradaNave;
                    }

                    bool conservaNube = mejor.TieneNubeActiva || PersonasConNubeActivas < MaximoPersonasConNube;
                    string demandaDestino = mejor.TieneDemandaMostrada ? mejor.IdDemanda : demandaPrincipal;
                    mejor.RedirigirAPuesto(puesto, demandaDestino, conservaNube ? icono : null, mostrarNube: conservaNube);
                    yaAtraidas.Add(mejor);
                    redirigidas++;
                }
            }
        }

        static bool PuedeReposicionarseFueraDeVista(CompradorDelMercado c) =>
            c.Estado == EstadoComprador.Saliendo ||
            c.Estado == EstadoComprador.PaseandoSinNube ||
            c.Estado == EstadoComprador.CaminandoAPuesto;

        static Vector3 CalcularCentroEspera(PuestoMercadoJuego puesto)
        {
            if (puesto == null) return Vector3.zero;
            if (puesto.PuntosEspera == null || puesto.PuntosEspera.Length == 0) return puesto.PosicionFrente;
            Vector3 suma = Vector3.zero;
            for (int i = 0; i < puesto.PuntosEspera.Length; i++) suma += puesto.PuntosEspera[i];
            return suma / puesto.PuntosEspera.Length;
        }

        /// <summary>Busca en el pasillo de la nave un punto fuera de cámara dentro del rango de distancia al puesto.</summary>
        bool IntentarPuntoFueraDeVistaCerca(Vector3 objetivo, float distMin, float distMax, out Vector3 resultado)
        {
            resultado = Vector3.zero;
            float mejorPuntaje = float.PositiveInfinity;
            float objetivoDist = (distMin + distMax) * 0.5f;
            float[] xs = { -2.2f, -0.8f, 0.8f, 2.2f };

            for (int ix = 0; ix < xs.Length; ix++)
            {
                float x = xs[ix];
                for (float z = 10.5f; z <= 40.5f; z += 1.25f)
                {
                    Vector3 cand = new(x, 0f, z);
                    float d = DistanciaXZ(cand, objetivo);
                    if (d < distMin || d > distMax) continue;
                    if (EstaALaVista(cand)) continue;
                    if (figura && DistanciaXZ(cand, figura.transform.position) < 2.2f) continue;

                    float puntaje = Mathf.Abs(d - objetivoDist);
                    if (puntaje < mejorPuntaje)
                    {
                        mejorPuntaje = puntaje;
                        resultado = cand;
                    }
                }
            }
            return mejorPuntaje < float.PositiveInfinity;
        }

        bool EstaALaVista(Vector3 pies)
        {
            if (!camaraEscena) return false;
            Vector3 v = camaraEscena.WorldToViewportPoint(pies + Vector3.up);
            return v.z > 0f && v.x > -0.08f && v.x < 1.08f && v.y > -0.15f && v.y < 1.15f;
        }

        void EvaluarVisitaDePersona(CompradorDelMercado persona, PuestoMercadoJuego puesto)
        {
            if (!persona || puesto == null) return;

            EstadoPuestoLectura lectura = puesto.CrearLectura();
            ResultadoVisitaPuesto resultado = DecisorDeCompraMercado.EvaluarVisita(
                tabla, persona.IdDemanda, lectura, out ReglaAciertoPuesto reglaAcierto);

            // Con la Silueta encima del letrero, la primera persona se decide y la segunda duda:
            // el color solo llega si alguien le quita las hojas a tiempo.
            if (resultado == ResultadoVisitaPuesto.Contenta && puesto.DibujoColgado != null &&
                puesto.PersonasContentas >= DecisorDeCompraMercado.PersonasParaRehacer - 1 &&
                silueta && silueta.AmenazaA(puesto.IdSigno))
            {
                persona.DudarMirandoA(silueta.Posicion);
                return;
            }

            if (resultado == ResultadoVisitaPuesto.Contenta)
            {
                persona.EntrarEnContenta(puesto.ColorPaleta);
                ReproducirSfx(sfxContenta, 0.72f);
                RegistrarRespuestaDelMundo(conAvance: false);

                if (puesto.DibujoColgado != null && reglaAcierto != null && !RespuestaImpideRehacerDuplicado(puesto, reglaAcierto))
                {
                    int contentas = puesto.RegistrarContenta();
                    if (contentas == 1)
                    {
                        globos?.Mostrar("mercado.voz.aqui_si", persona.transform, Vector3.up * 2.85f, 2.2f);
                    }
                    else if (contentas >= DecisorDeCompraMercado.PersonasParaRehacer)
                    {
                        globos?.Mostrar("mercado.voz.al_fin", persona.transform, Vector3.up * 2.85f, 2.4f);
                        RehacerSignoPorGramatica(puesto, reglaAcierto);
                    }
                }
                return;
            }

            // Defraudada: la nube se tacha y se deshace, niega con la cabeza y dice una frase breve.
            persona.EntrarEnDefraudada();
            ReproducirSfx(sfxArrugar, 0.55f);
            RegistrarRespuestaDelMundo(conAvance: false);

            string claveVoz = ElegirClaveVozDefraudada(resultado, persona.IdDemanda, puesto);
            if (!string.IsNullOrEmpty(claveVoz))
                globos?.Mostrar(claveVoz, persona.transform, Vector3.up * 2.85f, 2.4f);

            // Mientras quien vende está explicando el oficio (o la hoja hace de cebo para la Silueta), nadie la descuelga antes de tiempo.
            if (puesto.DibujoColgado != null && !RespuestaEstaActivaEnPuesto(puesto) && puesto.RegistrarDefraudada(resultado))
            {
                puesto.DescolgarYSoltar();
                ActualizarObjetivo(notificarSiCambia: true);
            }
        }

        string ElegirClaveVozDefraudada(ResultadoVisitaPuesto resultado, string idDemanda, PuestoMercadoJuego puesto)
        {
            if (RespuestaEstaActivaEnPuesto(puesto) &&
                (resultado == ResultadoVisitaPuesto.DefraudadaDibujoAmbiguo ||
                 resultado == ResultadoVisitaPuesto.DefraudadaDibujoEquivocado))
                return null;

            switch (resultado)
            {
                case ResultadoVisitaPuesto.DefraudadaDibujoAmbiguo:
                    return "mercado.voz.pez_no_dice";
                case ResultadoVisitaPuesto.DefraudadaDibujoEquivocado:
                    return "mercado.voz.aqui_no_es";
                case ResultadoVisitaPuesto.DefraudadaSinDibujo:
                    if (puesto.EsUmbral || puesto.EsCestaVacia)
                        return "mercado.voz.cesta_igual";
                    if (tabla.BuscarDemanda(idDemanda, out DefinicionDemandaMercado dm) && !string.IsNullOrEmpty(dm.claveVozIgual))
                        return dm.claveVozIgual;
                    return "mercado.voz.pescado_igual";
                default:
                    return null;
            }
        }

        bool RehacerSignoPorGramatica(PuestoMercadoJuego puesto, ReglaAciertoPuesto regla)
        {
            if (gestor == null || gestor.Gramatica == null || puesto == null || puesto.Signo == null || regla == null) return false;
            if (RespuestaImpideRehacerDuplicado(puesto, regla)) return false;

            rehechosEnCurso.Add(puesto.IdSigno);
            try
            {
                GramaticaDelSigno g = gestor.Gramatica;
                if (!gestor.TryObtenerSignoGramatica(regla.idSigno, out Signo signo)) return false;
                if (!gestor.TryObtenerElemento(regla.idCosa, out ElementoDelCuadro elemCosa) || elemCosa is not Cosa cosa) return false;
                if (!gestor.TryObtenerElemento(regla.idPersona, out ElementoDelCuadro elemPersona) || elemPersona is not Persona persona) return false;

                if (g.SignoEncuadrado != null) g.Abandonar();
                bool empezo = puesto.EstaRehecho ? g.Releer(signo) : g.Encuadrar(signo);
                if (!empezo) return false;

                if (!g.Vincular())
                {
                    g.Abandonar();
                    return false;
                }

                if (puesto.Signo.Datos && puesto.Signo.Datos.vecinosDistinguibles is { Length: > 0 } &&
                    gestor.TryObtenerSignoGramatica(puesto.Signo.Datos.vecinosDistinguibles[0], out Signo vecino))
                {
                    g.Distinguir(vecino, out _);
                }

                g.Trazar(signo, cosa);
                g.Trazar(cosa, persona);
                g.Proponer(regla.idForma, cosa, persona);

                if (!g.Soltar(out ResultadoDeSoltar resultado) || resultado == null || !resultado.Resiste)
                {
                    if (g.SignoEncuadrado != null) g.Abandonar();
                    return false;
                }

                ensayoActual.Confirmar(puesto.IdSigno, regla.idForma, regla.idPersona, PortSemblant.Semiotica.RespuestaAlSoltar.UsoAceptado);
                DibujoSueltoMercado dibujoUsado = puesto.DibujoColgado;
                puesto.ConsumirDibujoAlRehacer();
                if (puesto.PermiteSegundoUso && dibujoUsado)
                {
                    string otroDibujo = dibujoUsado.IdDibujo == "pescado-tendido" ? "pez-salto" : "pescado-tendido";
                    if (dibujosPorId.TryGetValue(otroDibujo, out DibujoSueltoMercado dOtro) &&
                        dOtro.Estado == EstadoDibujoMercado.Consumido)
                    {
                        dOtro.VolverAlOrigen(ocultar: false);
                    }
                }

                gestor.AlRehacerSigno(puesto.Signo, resultado);
                AlRetirarORehacerPuestoSemantica(puesto);
                RespuestaAlDistinguir(puesto, regla);
                AyudaAlAvanzar();
                AlDistinguirPuesto?.Invoke(puesto);

                int actoAnterior = actoActual;
                actoActual = LogicaActosMercado.CalcularActo(EstadoProgreso);
                busquedas.SincronizarDisponibilidadPorProgreso(EstadoProgreso);

                if (actoActual != actoAnterior)
                {
                    if (actoAnterior == 1 && actoActual >= 2)
                    {
                        for (int i = 0; i < compradores.Count; i++)
                        {
                            if (compradores[i] && compradores[i].ParaCestas)
                                compradores[i].FijarPuntoSalida(i % 2 == 0 ? new Vector3(-2.0f, 0f, 13.5f) : new Vector3(2.0f, 0f, 13.5f));
                        }
                    }
                    ReasignarGenteDelActoActual();
                }
                else
                {
                    // Si se completó uno de los puestos abiertos, retira enseguida las nubes obsoletas de ese puesto.
                    for (int i = 0; i < compradores.Count; i++)
                    {
                        CompradorDelMercado c = compradores[i];
                        if (c && c.TieneNubeActiva && !EsDemandaDelActoActual(c.IdDemanda))
                            AsignarNuevoCicloAPersona(c);
                    }
                }

                if (EstadoProgreso.Terminado)
                    MostrarPlanoPuertaAbierta();

                ultimaMascaraProgreso = CalcularMascaraProgreso(out ultimaPersonaSeco);
                RegistrarRespuestaDelMundo(conAvance: true);
                ActualizarObjetivo(notificarSiCambia: true);
                return true;
            }
            finally
            {
                rehechosEnCurso.Remove(puesto.IdSigno);
            }
        }

        void ActualizarSilueta(float dt)
        {
            if (!silueta) return;

            if (!silueta.Activa)
            {
                if (avisoSimulacroPropioActivo && gestor && gestor.AvisoSimulacro &&
                    (!camaraCompuesta || !camaraCompuesta.EstaEncuadrando))
                {
                    gestor.AvisoSimulacro.Valor = 0f;
                    avisoSimulacroPropioActivo = false;
                }
                return;
            }

            bufferObjetivosSilueta.Clear();
            for (int i = 0; i < puestos.Count; i++)
                if (puestos[i].EsPuestoPrincipal)
                    bufferObjetivosSilueta.Add(puestos[i].CrearObjetivoSilueta());

            // Señuelo de pez en suelo sobre la Silueta (23a).
            if (TieneSenueloPezEnSuelo && PosicionSenueloPezActivo.HasValue)
            {
                bufferObjetivosSilueta.Add(new ObjetivoSiluetaPuesto(
                    LogicaSiluetaMercado.IdObjetivoSenueloPez,
                    PosicionSenueloPezActivo.Value,
                    tieneDibujoColgado: true,
                    estaRehecho: false,
                    esPuestoPrincipal: true));
            }

            EventoSilueta ev = silueta.Avanzar(
                dt,
                bufferObjetivosSilueta,
                puestos,
                EstadoProgreso.CuatroPuestosHechos,
                figura ? figura.transform : null,
                out string signoAfectado);

            bool llegoASenueloPez =
                (silueta.SiguiendoSenueloPez && silueta.Estado == EstadoSilueta.PegandoEtiqueta) ||
                (ev == EventoSilueta.EtiquetaPegada && LogicaSiluetaMercado.EsObjetivoSenuelo(signoAfectado));
            if (llegoASenueloPez)
            {
                dibujoPezSenuelo = null;
                silueta.Distraer();
                ReproducirSfx(sfxHojas, 0.72f);
                RegistrarRespuestaDelMundo(conAvance: false);
                ActualizarObjetivo(notificarSiCambia: true);
            }

            // La Silueta nunca habla: al tapar un letrero solo cae el dibujo con su sonido de papel.
            if (ev == EventoSilueta.EtiquetaPegada && !string.IsNullOrEmpty(signoAfectado) &&
                puestosPorId.TryGetValue(signoAfectado, out PuestoMercadoJuego puestoTapado))
            {
                if (!puestoTapado.EstaRehecho && puestoTapado.DibujoColgado != null)
                {
                    puestoTapado.DescolgarYSoltar();
                    ReproducirSfx(sfxArrugar, 0.70f);
                    RegistrarRespuestaDelMundo(conAvance: false);
                    ActualizarObjetivo(notificarSiCambia: true);
                }
            }
            else if (ev == EventoSilueta.VolvioAlCartel)
            {
                siluetaDespierta = false;
                if (gestor && gestor.AvisoSimulacro) gestor.AvisoSimulacro.Valor = 0f;
                avisoSimulacroPropioActivo = false;
            }

            if (gestor && gestor.AvisoSimulacro && (!camaraCompuesta || !camaraCompuesta.EstaEncuadrando))
            {
                if (silueta.Activa && figura)
                {
                    float dist = DistanciaXZ(figura.transform.position, silueta.Posicion);
                    float cercania = Mathf.InverseLerp(14f, 2.6f, dist) * 0.78f;
                    if (silueta.Estado == EstadoSilueta.PegandoEtiqueta)
                        cercania = Mathf.Max(cercania, 0.88f);
                    else if (silueta.Estado == EstadoSilueta.RecogiendoHojas)
                        cercania *= 0.25f;
                    gestor.AvisoSimulacro.Valor = cercania;
                    avisoSimulacroPropioActivo = true;
                }
                else if (avisoSimulacroPropioActivo)
                {
                    gestor.AvisoSimulacro.Valor = 0f;
                    avisoSimulacroPropioActivo = false;
                }
            }
        }

        void ActualizarCompradores(float dt)
        {
            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            Vector3? posSil = silueta && silueta.Activa ? silueta.Posicion : (Vector3?)null;
            Transform figT = figura ? figura.transform : null;

            alEvaluarVisita ??= EvaluarVisitaDePersona;
            alAsignarCiclo ??= AsignarNuevoCicloAPersona;
            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c || !c.gameObject.activeInHierarchy) continue;
                c.Avanzar(dt, cam, figT, compradores, posSil, alEvaluarVisita, alAsignarCiclo);
            }
        }

        /// <summary>
        /// Asigna máximo 4 personas con nube (y solo de lo que se juega en el acto actual).
        /// Las demás pasean por la nave sin nada encima.
        /// </summary>
        void ReasignarGenteDelActoActual()
        {
            int cupoNubes = CupoNubesParaActoActual();
            int asignadas = 0;

            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c) continue;

                // En acto 1, solo las 2 personas junto a las cestas llevan nube; las 4 de la nave pasean sin nube.
                if (actoActual == 1 && !c.ParaCestas)
                {
                    c.PasarAPaseoSinNube();
                    continue;
                }

                if (asignadas < cupoNubes)
                {
                    AsignarNuevoCicloAPersona(c, asignadas);
                    if (c.Estado != EstadoComprador.PaseandoSinNube)
                        asignadas++;
                }
                else
                {
                    c.PasarAPaseoSinNube();
                }
            }
        }

        int CupoNubesParaActoActual()
        {
            if (actoActual == 1) return 2;
            if (actoActual == 5)
            {
                for (int i = 0; i < puestos.Count; i++)
                    if (puestos[i] != null && puestos[i].DibujoColgado != null)
                        return 2;
                return 0;
            }
            return MaximoPersonasConNube;
        }

        void AsignarNuevoCicloAPersona(CompradorDelMercado c) => AsignarNuevoCicloAPersona(c, -1);

        void AsignarNuevoCicloAPersona(CompradorDelMercado c, int indiceFijo)
        {
            if (!c) return;

            // Respeta el tope de 4 nubes activas y el cupo propio del acto actual.
            int cupo = CupoNubesParaActoActual();
            if (cupo == 0 || (actoActual == 1 && !c.ParaCestas))
            {
                if (c.Estado != EstadoComprador.PaseandoSinNube)
                    c.PasarAPaseoSinNube();
                return;
            }

            int otrasConNube = 0;
            for (int i = 0; i < compradores.Count; i++)
                if (compradores[i] && compradores[i] != c && compradores[i].TieneNubeActiva)
                    otrasConNube++;
            if (otrasConNube >= cupo)
            {
                if (c.Estado != EstadoComprador.PaseandoSinNube && c.Estado != EstadoComprador.Saliendo)
                    c.PasarAPaseoSinNube();
                return;
            }

            string demanda = ElegirDemandaDelActoActual(c, indiceFijo);
            if (string.IsNullOrEmpty(demanda))
            {
                c.PasarAPaseoSinNube();
                return;
            }

            tabla.BuscarDemanda(demanda, out DefinicionDemandaMercado defDem);
            string icono = defDem != null ? defDem.icono : "sarten";

            bufferLecturas.Clear();
            for (int i = 0; i < puestos.Count; i++)
                bufferLecturas.Add(puestos[i].CrearLectura());

            DecisionCompra dec = DecisorDeCompraMercado.ElegirPuesto(tabla, demanda, bufferLecturas, SiguienteIndiceAzar);
            if (!string.IsNullOrEmpty(dec.IdSignoElegido) && puestosPorId.TryGetValue(dec.IdSignoElegido, out PuestoMercadoJuego destino))
                c.AsignarDemandaYPuesto(demanda, icono, destino);
            else
                c.PasarAPaseoSinNube();
        }

        string ElegirDemandaDelActoActual(CompradorDelMercado c, int indiceFijo)
        {
            // Prioriza cualquier puesto con un dibujo colgado esperando respuesta ahora mismo.
            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p.DibujoColgado == null) continue;
                if (p.EsUmbral && !c.ParaCestas) continue;
                if (tabla.SirveEnPuesto(p.DibujoColgado.IdDibujo, p.IdSigno, out ReglaAciertoPuesto r))
                    return r.idDemandaNecesaria;
                if (tabla.BuscarDibujo(p.DibujoColgado.IdDibujo, out DefinicionDibujoMercado def) && def.demandasQueAtrae is { Length: > 0 })
                    return ElegirDemandaAdecuadaAlActo(def.demandasQueAtrae);
            }

            if (actoActual == 1)
                return c.ParaCestas ? "cesta-mar" : null;

            // Tras las cestas, los cuatro puestos principales quedan abiertos a la vez en cualquier orden.
            // En ciclos nuevos sin nube favorece mantener dos demandas distintas de pescado activas (sin tocar demandas ya mostradas).
            if (actoActual is 2 or 3 or 4)
            {
                var abiertas = new List<string>(5);
                if (!EstaRehecho("frito")) abiertas.Add("frito");
                if (!EstaRehecho("hielo")) abiertas.Add("hielo");
                if (!EstaRehecho("vivo")) abiertas.Add("vivo");
                if (!EstaRehecho("seco"))
                    abiertas.Add((indiceFijo >= 0 ? indiceFijo : SiguienteIndiceAzar(2)) % 2 == 0 ? "seco-seca" : "seco-pesca");
                if (abiertas.Count == 0) return null;
                int sel = indiceFijo >= 0 ? indiceFijo : SiguienteIndiceAzar(Mathf.Max(1, abiertas.Count));
                RecogerDemandasActivasEnNave(c, bufferDemandasActivasNave);
                return LogicaSemanticaMercado.ElegirDemandaNuevaDistintaParaActo(tabla, abiertas, bufferDemandasActivasNave, sel);
            }

            return null;
        }

        bool EsDemandaDelActoActual(string idDemanda)
        {
            if (string.IsNullOrEmpty(idDemanda)) return false;
            return actoActual switch
            {
                1 => idDemanda == "cesta-mar",
                2 or 3 or 4 => (idDemanda == "frito" && !EstaRehecho("frito")) ||
                               (idDemanda == "hielo" && !EstaRehecho("hielo")) ||
                               (idDemanda == "vivo" && !EstaRehecho("vivo")) ||
                               ((idDemanda is "seco-seca" or "seco-pesca") && !EstaRehecho("seco")),
                5 => idDemanda == "toldos" || idDemanda is "seco-seca" or "seco-pesca",
                _ => false,
            };
        }

        string ElegirDemandaAdecuadaAlActo(string[] candidatas)
        {
            if (candidatas == null || candidatas.Length == 0) return null;
            int elegidas = 0;
            string seleccionada = null;
            for (int i = 0; i < candidatas.Length; i++)
            {
                if (!EsDemandaDelActoActual(candidatas[i])) continue;
                elegidas++;
                if (seleccionada == null || SiguienteIndiceAzar(elegidas) == 0)
                    seleccionada = candidatas[i];
            }
            if (!string.IsNullOrEmpty(seleccionada)) return seleccionada;

            if (actoActual == 1) return "cesta-mar";
            if (!EstaRehecho("frito")) return "frito";
            if (!EstaRehecho("hielo")) return "hielo";
            if (!EstaRehecho("vivo")) return "vivo";
            if (!EstaRehecho("seco")) return "seco-seca";
            return candidatas[0];
        }

        void ActualizarFocoDibujos()
        {
            if (!figura) return;
            Vector3 posFig = figura.transform.position;
            DibujoSueltoMercado senalado = accionSenaladaActual.Tipo == TipoAccionMercado.AtraparDibujo && accionSenaladaActual.EnAlcance
                ? accionSenaladaActual.Dibujo
                : null;

            for (int i = 0; i < dibujos.Count; i++)
            {
                DibujoSueltoMercado d = dibujos[i];
                if (!d || !d.PuedeSerAtrapado) continue;
                if (d == senalado)
                {
                    d.FijarFoco(1f, halo: 1f);
                }
                else if (d != dibujoProtegidoAlSoltar)
                {
                    float dist = DistanciaXZ(posFig, d.PosicionCaptura);
                    if (dist <= 4.8f)
                        d.FijarFoco(0.18f, halo: 0.40f);
                }
            }
        }

        void ActualizarHuecosDeLetreros()
        {
            if (!figura || dibujoLlevado == null)
            {
                if (!algunHuecoVisible) return;
                for (int i = 0; i < puestos.Count; i++)
                    puestos[i]?.OcultarHueco();
                algunHuecoVisible = false;
                return;
            }

            Vector3 posFig = figura.transform.position;
            Texture2D texLlevado = DibujoSueltoMercado.ObtenerTexturaIcono(dibujoLlevado.Definicion.icono);
            bool algunoVisible = false;

            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p == null || p.EsCestaVacia) continue;

                bool bloqueado = p == puestoBloqueadoTrasDescolgar && dibujoLlevado == dibujoRecienDescolgado;
                bool puede = !bloqueado && tabla.PuedeColgarEnPuesto(p.IdSigno, p.EstaRehecho, p.PermiteSegundoUso, p.IdPersonaRehecha, dibujoLlevado.IdDibujo);
                bool huecoLibreOAmbiguo = p.DibujoColgado == null ||
                    (tabla.EsAmbiguo(p.DibujoColgado.IdDibujo) && !tabla.EsAmbiguo(dibujoLlevado.IdDibujo));
                float dist = p.DistanciaHorizontal(posFig);
                if (puede && huecoLibreOAmbiguo && dist <= AlcanceVistaHueco)
                {
                    float fuerza = dist <= AlcanceColgar ? 0.96f : Mathf.Lerp(0.85f, 0.35f, (dist - AlcanceColgar) / (AlcanceVistaHueco - AlcanceColgar));
                    p.ActualizarHueco(true, texLlevado, fuerza, contenedorHuecos);
                    algunoVisible = true;
                }
                else
                {
                    p.OcultarHueco();
                }
            }
            algunHuecoVisible = algunoVisible;
        }

        void ActualizarDibujos(float dt)
        {
            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            Transform figT = figura ? figura.transform : null;
            if (dibujoLlevado)
            {
                Vector3? atraccion = (accionSenaladaActual.Tipo == TipoAccionMercado.ColgarDibujo && accionSenaladaActual.EnAlcance)
                    ? accionSenaladaActual.Punto
                    : (Vector3?)null;
                dibujoLlevado.FijarAtraccionCometa(atraccion);
            }
            for (int i = 0; i < dibujos.Count; i++)
                if (dibujos[i]) dibujos[i].Actualizar(dt, figT, cam);
        }

        void SoltarHiloPropioDelMercado()
        {
            if (!hiloFigura)
            {
                anclaHiloPropia = false;
                atraccionHiloPropia = false;
                return;
            }
            if (anclaHiloPropia)
            {
                hiloFigura.SoltarAncla(this);
                anclaHiloPropia = false;
            }
            if (atraccionHiloPropia)
            {
                hiloFigura.SoltarAtraccionPunta(this);
                atraccionHiloPropia = false;
            }
        }

        void ActualizarHiloDeTinta(float dt)
        {
            if (!hiloFigura) return;

            if (relojLatigazo > 0f)
            {
                relojLatigazo = Mathf.Max(0f, relojLatigazo - dt);
                hiloFigura.SolicitarAncla(this, puntoLatigazo);
                anclaHiloPropia = true;
                if (relojLatigazo <= 0f && !dibujoLlevado)
                {
                    hiloFigura.SoltarAncla(this);
                    anclaHiloPropia = false;
                }
                return;
            }

            if (dibujoLlevado)
            {
                hiloFigura.SolicitarAncla(this, dibujoLlevado.transform.position);
                anclaHiloPropia = true;
                if (atraccionHiloPropia)
                {
                    hiloFigura.SoltarAtraccionPunta(this);
                    atraccionHiloPropia = false;
                }
                return;
            }

            if (anclaHiloPropia)
            {
                hiloFigura.SoltarAncla(this);
                anclaHiloPropia = false;
            }

            // En el Muelle (z < ZEntradaMercado), el Mercado no escribe ni borra el hilo para respetar GestoMojarHiloMuelle.
            if (figura && figura.transform.position.z < ZEntradaMercado)
            {
                if (atraccionHiloPropia)
                {
                    hiloFigura.SoltarAtraccionPunta(this);
                    atraccionHiloPropia = false;
                }
                return;
            }

            bool inclinarHilo = accionSenaladaActual.EsValida &&
                                accionSenaladaActual.EnAlcance &&
                                accionSenaladaActual.Tipo != TipoAccionMercado.SoltarDibujo;
            if (inclinarHilo)
            {
                hiloFigura.SolicitarAtraccionPunta(this, accionSenaladaActual.Punto);
                atraccionHiloPropia = true;
            }
            else if (atraccionHiloPropia)
            {
                hiloFigura.SoltarAtraccionPunta(this);
                atraccionHiloPropia = false;
            }
        }

        void LanzarLatigazo(Vector3 destinoMundo)
        {
            if (OpcionesDelJuego.ReducirMovimiento) return;
            puntoLatigazo = destinoMundo;
            relojLatigazo = DuracionLatigazo;
            if (hiloFigura)
            {
                hiloFigura.SolicitarAncla(this, destinoMundo);
                anclaHiloPropia = true;
            }
        }

        DibujoSueltoMercado BuscarDibujoAtrapableMasCercano(Vector3 posFig, DibujoSueltoMercado ignorar)
        {
            DibujoSueltoMercado mejor = null;
            float mejorPuntaje = float.PositiveInfinity;
            Vector3 frente = figura ? figura.transform.forward : Vector3.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude > 0.001f) frente.Normalize();

            for (int i = 0; i < dibujos.Count; i++)
            {
                DibujoSueltoMercado d = dibujos[i];
                if (!d || d == ignorar || !d.PuedeSerAtrapado) continue;

                float dist = DistanciaXZ(posFig, d.PosicionCaptura);
                float alcance = d.Definicion.modoSuelto == ModoDibujoSuelto.GaviotaPosada ? AlcanceAtraparGaviota : AlcanceAtrapar;
                if (dist > alcance) continue;

                Vector3 hacia = d.PosicionCaptura - posFig;
                hacia.y = 0f;
                float alineacion = hacia.sqrMagnitude > 0.01f ? Vector3.Dot(frente, hacia.normalized) : 1f;
                float puntaje = dist - Mathf.Max(0f, alineacion) * 0.45f;
                if (puntaje < mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejor = d;
                }
            }
            return mejor;
        }

        PuestoMercadoJuego BuscarPuestoColgableMasCercano(Vector3 posFig, string idDibujo, float alcance = AlcanceColgar)
        {
            PuestoMercadoJuego mejor = null;
            float menorDist = float.PositiveInfinity;

            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p == null || p.EsCestaVacia) continue;
                if (!tabla.PuedeColgarEnPuesto(p.IdSigno, p.EstaRehecho, p.PermiteSegundoUso, p.IdPersonaRehecha, idDibujo))
                    continue;

                float dist = p.DistanciaHorizontal(posFig);
                if (dist <= alcance && dist < menorDist)
                {
                    menorDist = dist;
                    mejor = p;
                }
            }
            return mejor;
        }

        PuestoMercadoJuego BuscarPuestoConDibujoRetirable(Vector3 posFig)
        {
            PuestoMercadoJuego mejor = null;
            float menorDist = float.PositiveInfinity;

            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p == null || p.EsCestaVacia || p.DibujoColgado == null) continue;
                float dist = p.DistanciaHorizontal(posFig);
                if (dist <= AlcanceColgar && dist < menorDist)
                {
                    menorDist = dist;
                    mejor = p;
                }
            }
            return mejor;
        }

        void ActualizarObjetivo(bool notificarSiCambia)
        {
            EstadoProgresoMercado est = EstadoProgreso;
            bool hayValidoSinColor = false;
            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p != null && p.DibujoColgado != null && !p.EstaRehecho &&
                    tabla.SirveEnPuesto(p.DibujoColgado.IdDibujo, p.IdSigno, out _))
                {
                    hayValidoSinColor = true;
                    break;
                }
            }

            IBusquedaDelMercado busquedaCercana = figura
                ? busquedas.BusquedaMasCercanaSinResolver(figura.transform.position, est)
                : null;

            bool dibujoEsAmbiguo = dibujoLlevado != null && dibujoLlevado.Definicion != null && dibujoLlevado.Definicion.esAmbiguo;
            bool siluetaAmenazaPuestoReal = silueta != null && silueta.AmenazandoLetrero && !SiluetaSiguiendoSenueloPez;
            string claveAhora = LogicaActosMercado.CalcularClaveAhora(
                est,
                dibujoLlevado != null,
                // En el plano breve la tecla pasa el plano: todavía no se puede tirar de las hojas.
                siluetaAmenazaPuestoReal && !(camaraCompuesta && camaraCompuesta.EnPlanoBreve),
                hayValidoSinColor,
                primerTironPendiente: !busquedas.PrimerTironRealizado,
                claveRumorMasCercano: ElegirClaveDePista(busquedaCercana),
                dibujoEsAmbiguo: dibujoEsAmbiguo);
            if (string.Equals(claveAhora, LogicaActosMercado.ClaveAhoraPezAmbiguo, StringComparison.Ordinal) &&
                string.Equals(TextosDelJuego.Obtener(claveAhora), claveAhora, StringComparison.Ordinal))
                claveAhora = "mercado.ayuda.voz.pez";
            // Desde el muelle todavía no hay nada que tirar: primero hay que entrar al mercado.
            if (dibujoLlevado == null && !est.Terminado && est.PuestosHechos == 0 && actoActual == 1 &&
                figura && figura.transform.position.z < ZEntradaMercado)
                claveAhora = "mercado.ahora.llegar";

            Transform lugar = DebeSenalarLugarDeAyuda() ? CalcularLugarDeAyuda() : null;
            int hechos = est.LetrerosHechos;
            bool terminado = est.Terminado;

            bool cambio = hechos != ultimoHechos ||
                          !string.Equals(claveAhora, ultimaClaveAhora, StringComparison.Ordinal) ||
                          terminado != ultimoTerminado ||
                          lugar != ultimoLugarSenalado;

            ultimoHechos = hechos;
            ultimaClaveAhora = claveAhora;
            ultimoTerminado = terminado;
            ultimoLugarSenalado = lugar;

            if (cambio && notificarSiCambia)
                AlCambiar?.Invoke();
        }

        Transform CalcularLugarDeAyuda() => CalcularLugarDeAyudaContextual();

        void RegistrarRespuestaDelMundo(bool conAvance)
        {
            tiempoDesdeUltimaRespuesta = 0f;
            if (conAvance) tiempoSinAvance = 0f;
        }

        void ReproducirSfx(AudioClip clip, float volumenBase)
        {
            if (!fuenteSfx || !clip) return;
            float vol = Mathf.Clamp01(volumenBase * MezcladorDeVolumen.Voces);
            if (vol > 0.001f) fuenteSfx.PlayOneShot(clip, vol);
        }

        bool EstaRehecho(string idSigno) =>
            puestosPorId.TryGetValue(idSigno, out PuestoMercadoJuego p) && p.EstaRehecho;

        int CalcularMascaraProgreso(out string personaSeco)
        {
            int m = 0;
            if (EstaRehecho("umbral-cestas")) m |= 1;
            if (EstaRehecho("frito")) m |= 2;
            if (EstaRehecho("hielo")) m |= 4;
            if (EstaRehecho("vivo")) m |= 8;
            if (EstaRehecho("seco")) m |= 16;
            if (EstaRehecho("toldos")) m |= 32;
            personaSeco = puestosPorId.TryGetValue("seco", out PuestoMercadoJuego ps) ? ps.IdPersonaRehecha : null;
            return m;
        }

        int SiguienteIndiceAzar(int total)
        {
            if (total <= 1) return 0;
            semillaAzar = unchecked(semillaAzar * 1103515245 + 12345) & 0x7fffffff;
            return semillaAzar % total;
        }

        static float DistanciaXZ(Vector3 a, Vector3 b) =>
            Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        public PuestoMercadoJuego BuscarPuesto(string idSigno) =>
            puestosPorId.TryGetValue(idSigno, out PuestoMercadoJuego p) ? p : null;

        public DibujoSueltoMercado BuscarDibujo(string idDibujo)
        {
            if (string.Equals(idDibujo, "pez", StringComparison.Ordinal))
            {
                for (int i = 0; i < dibujosPez.Count; i++)
                    if (dibujosPez[i] && dibujosPez[i].PuedeSerAtrapado) return dibujosPez[i];
            }
            return dibujosPorId.TryGetValue(idDibujo, out DibujoSueltoMercado d) ? d : null;
        }

        public static DefinicionDibujoMercado[] CrearDefinicionesDibujosPorDefecto() => new[]
        {
            new DefinicionDibujoMercado
            {
                idDibujo = "gaviota", icono = "gaviota", modoSuelto = ModoDibujoSuelto.Quieto, actoAparicion = 1,
                demandasQueAtrae = new[] { "cesta-mar" },
                posicionOrigen = new Vector3(-2.8f, 0.92f, 6.8f),
            },
            new DefinicionDibujoMercado
            {
                idDibujo = "sarten", icono = "sarten", modoSuelto = ModoDibujoSuelto.Quieto, actoAparicion = 2,
                demandasQueAtrae = new[] { "frito" },
                posicionOrigen = new Vector3(-3.6f, 1.02f, 24.6f),
            },
            new DefinicionDibujoMercado
            {
                idDibujo = "bloque", icono = "bloque", modoSuelto = ModoDibujoSuelto.Viento, actoAparicion = 2,
                demandasQueAtrae = new[] { "hielo" },
                posicionOrigen = new Vector3(2.5f, 1.15f, 24.5f),
                rutaViento = new[]
                {
                    new Vector3(2.5f, 1.15f, 24.5f),
                    new Vector3(0.5f, 1.24f, 31.4f),
                    new Vector3(-2.1f, 1.15f, 33.4f),
                    new Vector3(-0.1f, 1.24f, 25.4f),
                },
            },
            new DefinicionDibujoMercado
            {
                idDibujo = "pez", icono = "pez", modoSuelto = ModoDibujoSuelto.Quieto, actoAparicion = 3,
                esAmbiguo = true,
                demandasQueAtrae = new[] { "frito", "vivo", "seco-seca", "seco-pesca" },
                posicionOrigen = new Vector3(0.0f, 1.02f, 22.8f),
            },
            new DefinicionDibujoMercado
            {
                idDibujo = "pescado-en-agua", icono = "pescado-en-agua", modoSuelto = ModoDibujoSuelto.GaviotaPosada, actoAparicion = 3,
                demandasQueAtrae = new[] { "vivo" },
                posicionOrigen = new Vector3(7.1f, 1.02f, 14.6f),
            },
            new DefinicionDibujoMercado
            {
                idDibujo = "pescado-tendido", icono = "pescado-tendido", modoSuelto = ModoDibujoSuelto.Quieto, actoAparicion = 3,
                demandasQueAtrae = new[] { "seco-seca" },
                posicionOrigen = new Vector3(-7.1f, 1.02f, 14.6f),
            },
            new DefinicionDibujoMercado
            {
                idDibujo = "pez-salto", icono = "pez-salto", modoSuelto = ModoDibujoSuelto.Viento, actoAparicion = 3,
                demandasQueAtrae = new[] { "seco-pesca" },
                posicionOrigen = new Vector3(2.5f, 1.18f, 13.4f),
                rutaViento = new[]
                {
                    new Vector3(2.5f, 1.18f, 13.4f),
                    new Vector3(-2.5f, 1.18f, 13.4f),
                    new Vector3(-2.1f, 1.18f, 16.6f),
                    new Vector3(2.1f, 1.18f, 16.6f),
                },
            },
            new DefinicionDibujoMercado
            {
                idDibujo = "franjas", icono = "franjas", modoSuelto = ModoDibujoSuelto.Quieto, actoAparicion = 2,
                esOpcional = true,
                demandasQueAtrae = new[] { "toldos" },
                posicionOrigen = new Vector3(-3.4f, 1.02f, 37.8f),
            },
        };
    }
}
