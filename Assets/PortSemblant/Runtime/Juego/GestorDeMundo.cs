using System;
using System.Collections;
using System.Collections.Generic;
using PortSemblant.Comun;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Coordina hasta cinco mundos en cadena, la instancia única de <see cref="GramaticaDelSigno"/> del mundo activo,
    /// la resolución de elementos entre mundos, el progreso automático en disco, la definición y manchas de la figura
    /// y la carga y descarga de escenas aditivas al cruzar salidas o volver a mundos visitados.
    /// </summary>
    public sealed class GestorDeMundo : MonoBehaviour
    {
        public static GestorDeMundo Instancia { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarInstancia() => Instancia = null;

        [SerializeField] DatosDeMundo[] mundos = Array.Empty<DatosDeMundo>();
        [SerializeField] CargadorDeZonas cargador;
        [SerializeField] CamaraCompuesta camara;
        [SerializeField] FiguraEterea figura;
        [SerializeField] MovimientoFigura movimiento;
        [SerializeField] Vector3 posicionInicial = new(0f, 0.05f, -56f);

        readonly Dictionary<string, ElementoDelCuadro> indiceElementos = new(StringComparer.Ordinal);
        readonly Dictionary<string, SignoEnEscena> signosPorId = new(StringComparer.Ordinal);
        readonly List<SalidaDeMundo> salidasDelMundo = new();

        DatosDeMundo mundoActivo;
        int indiceMundoActivo;
        GramaticaDelSigno gramatica;
        SalidaDeMundo salidaActiva;
        ControladorDeGramatica controlador;
        HiloDeTinta hiloFiguraCache;
        bool avisoSimulacroBuscado;
        CapacidadesDeLinea capacidadesLineaCache = CapacidadesDeLinea.Tirar;
        string cacheCapIdMundo;
        int cacheCapVisitados = -1;
        int cacheCapCompletados = -1;
        int cacheCapSignos = -1;
        DatosDeProgreso cacheCapProgreso;
        MenuDePartida menu;
        GuiaInicial guia;
        VinetasDeInicio vinetas;
        TarjetaDeObjetivo tarjetaObjetivo;
        CierreDeBarrio cierreDeBarrio;
        AvisoSimulacro avisoSimulacro;
        AvisoVisualSimulacro avisoVisual;
        FundidoDePapel fundido;
        HoraDelDia horaDelDia;
        ControladorDeRegreso controladorDeRegreso;
        CapturadorPrimerCuadro capturadorPrimerCuadro;
        SueloSeguro sueloSeguro;
        ControlDeLinea controlDeLinea;
        ServicioAyudaDeBarrio ayudaDeBarrio;
        AvisoAccionDeBarrio avisoAccionDeBarrio;
        GloboDePapelComun globosDeBarrio;
        IJuegoDeBarrio juegoDeBarrioActivo;
        ContextoDeBarrio contextoBarrioActivo;
        bool encuadreManualBloqueadoPorBarrio;
        bool enVisitaDePrueba;
        bool enTransicionInterna;
        int transicionesConDescarga;
        bool continuarPendiente;
        bool empezarPendiente;
        bool volviendoATitulo;

        readonly ProgresoDePartida progreso = new();
        DatosDeProgreso estadoPartida = new() { semillaMercado = GenerarSemillaMercado() };
        static int contadorSemillaMercado;

        public static int GenerarSemillaMercado()
        {
#if PILOTO_SEMIOTICA && !UNITY_EDITOR
            // Una partida nueva en cualquiera de las dos aplicaciones conserva la misma disposición.
            return 4711;
#else
            contadorSemillaMercado++;
            int s = unchecked((Environment.TickCount & 0x3fffffff) + contadorSemillaMercado * 7919);
            return s <= 0 ? 4201 + contadorSemillaMercado : s;
#endif
        }

        public event Action<SignoEnEscena, ResultadoDeSoltar> AlSignoRehecho;
        public event Action AlAbrirSalida;
        public event Action AlCompletarMundo;
        public event Action<DatosDeMundo> AlCambiarDeMundo;
        public event Action AlRestaurarEstado;
        public event Action AlVolverATitulo;
        public event Action<AccionDeLinea, Vector3> AlEjecutarAccionDeLinea;
        public event Action<IJuegoDeBarrio> AlCambiarJuegoDeBarrio;

        public bool Listo { get; private set; }
        public bool EnTransicionDeMundo => enTransicionInterna || continuarPendiente || empezarPendiente;
        public DatosDeMundo MundoActivo => mundoActivo;
        public int IndiceMundoActivo => indiceMundoActivo;
        public IReadOnlyList<DatosDeMundo> Mundos => mundos;
        public GramaticaDelSigno Gramatica => gramatica;
        public ControladorDeGramatica Controlador => controlador;
        public MenuDePartida Menu => menu;
        public GuiaInicial Guia => guia;
        public VinetasDeInicio Vinetas => vinetas;
        public TarjetaDeObjetivo TarjetaObjetivo => tarjetaObjetivo;
        public CierreDeBarrio CierreDeBarrio => cierreDeBarrio;
        public bool EnVisitaDePrueba => enVisitaDePrueba;
        public SalidaDeMundo SalidaActiva => salidaActiva;
        public AvisoSimulacro AvisoSimulacro => avisoSimulacro;
        public AvisoVisualSimulacro AvisoVisual => avisoVisual;
        public FundidoDePapel Fundido => fundido;
        public ControladorDeRegreso RegresoActivo => controladorDeRegreso;
        public CapturadorPrimerCuadro CapturadorPrimerCuadro => capturadorPrimerCuadro;
        public HoraDelDia HoraDelDia => horaDelDia;
        public float DebilidadDelVinculo => controlador ? controlador.DebilidadDelVinculo : 0f;
        public ProgresoDePartida Progreso => progreso;
        public DatosDeProgreso EstadoPartida => estadoPartida;
        public CamaraCompuesta Camara => camara;
        public FiguraEterea Figura => figura;
        public MovimientoFigura Movimiento => movimiento;
        public SueloSeguro SueloSeguro => sueloSeguro;
        public IReadOnlyDictionary<string, SignoEnEscena> SignosEnEscena => signosPorId;
        public IJuegoDeBarrio JuegoDeBarrioActivo => juegoDeBarrioActivo;
        public ControlDeLinea ControlDeLinea => controlDeLinea;
        public ServicioAyudaDeBarrio AyudaDeBarrio => ayudaDeBarrio;
        public AvisoAccionDeBarrio AvisoAccionDeBarrio => avisoAccionDeBarrio;
        public GloboDePapelComun GlobosDeBarrio => globosDeBarrio;
        public CapacidadesDeLinea CapacidadesLineaActuales
        {
            get
            {
                string idMundo = mundoActivo ? mundoActivo.idMundo : string.Empty;
                int vis = estadoPartida?.mundosVisitados?.Count ?? 0;
                int comp = estadoPartida?.mundosCompletados?.Count ?? 0;
                int sig = estadoPartida?.signosRehechos?.Count ?? 0;
                if (ReferenceEquals(cacheCapProgreso, estadoPartida)
                    && string.Equals(cacheCapIdMundo, idMundo, StringComparison.Ordinal)
                    && cacheCapVisitados == vis
                    && cacheCapCompletados == comp
                    && cacheCapSignos == sig)
                {
                    return capacidadesLineaCache;
                }
                cacheCapProgreso = estadoPartida;
                cacheCapIdMundo = idMundo;
                cacheCapVisitados = vis;
                cacheCapCompletados = comp;
                cacheCapSignos = sig;
                capacidadesLineaCache = AprendizajeDeLinea.CapacidadesParaMundo(idMundo, estadoPartida);
                return capacidadesLineaCache;
            }
        }

        HiloDeTinta ObtenerHiloFigura()
        {
            if (!hiloFiguraCache && figura)
                hiloFiguraCache = figura.GetComponentInChildren<HiloDeTinta>(true);
            return hiloFiguraCache;
        }

        void Awake()
        {
            Instancia = this;
        }

        public void Preparar(
            DatosDeMundo[] datosMundos, CargadorDeZonas c, CamaraCompuesta cam,
            FiguraEterea fig, MovimientoFigura mov, Vector3 llegada)
        {
            mundos = datosMundos ?? Array.Empty<DatosDeMundo>();
            cargador = c;
            camara = cam;
            figura = fig;
            movimiento = mov;
            posicionInicial = llegada;
        }

        IEnumerator Start()
        {
            OpcionesDelJuego.AsegurarInicializado();
            PantallaDeCarga carga = MenuDePartida.EsEjecucionDePruebasAutomatizadas() || MedirAplicacion.EstaActivo
                ? null
                : PantallaDeCarga.Mostrar(transform);
            if (cargador) yield return new WaitUntil(() => cargador.Listo);

            if (!camara) camara = FindAnyObjectByType<CamaraCompuesta>();
            if (!figura) figura = FindAnyObjectByType<FiguraEterea>();
            if (!movimiento && figura) movimiento = figura.GetComponent<MovimientoFigura>();
            avisoSimulacro = FindAnyObjectByType<AvisoSimulacro>();
            horaDelDia = FindAnyObjectByType<HoraDelDia>();
            fundido = FundidoDePapel.Asegurar(transform);

            if (figura)
            {
                sueloSeguro = figura.GetComponent<SueloSeguro>() ?? figura.gameObject.AddComponent<SueloSeguro>();
                sueloSeguro.Preparar(this, figura, movimiento, camara, fundido);
            }

            InicializarMundo(0);
            if (figura) sueloSeguro?.NotificarRecolocacion(figura.transform.position);

            controlador = GetComponent<ControladorDeGramatica>() ?? gameObject.AddComponent<ControladorDeGramatica>();
            HiloDeTinta hilo = ObtenerHiloFigura();
            controlador.Preparar(this, camara, hilo);
            controlador.AlternarTrazado = OpcionesDelJuego.AlternarTrazado;
            controlador.AlCambiarDebilidad -= AlCambiarDebilidadVinculo;
            controlador.AlCambiarDebilidad += AlCambiarDebilidadVinculo;
            AlCambiarDebilidadVinculo(0f);

            controlDeLinea ??= new ControlDeLinea();
            controlDeLinea.Habilitar();

            globosDeBarrio = GetComponent<GloboDePapelComun>() ?? gameObject.AddComponent<GloboDePapelComun>();
            globosDeBarrio.ConfigurarFigura(figura ? figura.transform : null);
            avisoAccionDeBarrio = GetComponent<AvisoAccionDeBarrio>() ?? gameObject.AddComponent<AvisoAccionDeBarrio>();
            ManchaDeTinta mancha = figura ? figura.GetComponent<ManchaDeTinta>() : null;
            AvisoCaminoDeTinta avisoMancha = mancha ? mancha.Aviso : (figura ? figura.GetComponent<AvisoCaminoDeTinta>() : null);
            avisoAccionDeBarrio.Configurar(avisoMancha, mancha, figura ? figura.transform : null);
            ayudaDeBarrio = GetComponent<ServicioAyudaDeBarrio>() ?? gameObject.AddComponent<ServicioAyudaDeBarrio>();
            ayudaDeBarrio.Preparar(this, hilo, globosDeBarrio);
            SincronizarCapacidadesDeLineaEnHilo();

            avisoVisual = GetComponent<AvisoVisualSimulacro>() ?? gameObject.AddComponent<AvisoVisualSimulacro>();
            avisoVisual.Preparar(this);

            if (!TryGetComponent(out capturadorPrimerCuadro)) capturadorPrimerCuadro = gameObject.AddComponent<CapturadorPrimerCuadro>();
            capturadorPrimerCuadro.Preparar(this);

            (GetComponent<DespejarVista>() ?? gameObject.AddComponent<DespejarVista>()).Preparar(this);

            menu = GetComponent<MenuDePartida>() ?? gameObject.AddComponent<MenuDePartida>();
            menu.Preparar(this);

            vinetas = GetComponent<VinetasDeInicio>() ?? gameObject.AddComponent<VinetasDeInicio>();
            vinetas.Preparar(this);

            cierreDeBarrio = GetComponent<CierreDeBarrio>() ?? gameObject.AddComponent<CierreDeBarrio>();
            cierreDeBarrio.Preparar(this);

            tarjetaObjetivo = GetComponent<TarjetaDeObjetivo>() ?? gameObject.AddComponent<TarjetaDeObjetivo>();
            tarjetaObjetivo.Preparar(this);

            guia = GetComponent<GuiaInicial>() ?? gameObject.AddComponent<GuiaInicial>();
            guia.Preparar(this);
            if (carga) carga.Retirar();

            Listo = true;
            ActivarJuegoDeBarrioEnEscenaSiExiste();
            tarjetaObjetivo.RefrescarAhora();
            if (figura && !MedirAplicacion.EstaActivo && !MenuDePartida.EsEjecucionDePruebasAutomatizadas())
                figura.IniciarDibujoDeAparicion();
        }

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            DesactivarJuegoDeBarrioActivo();
            controlDeLinea?.Dispose();
            if (controlador) controlador.AlCambiarDebilidad -= AlCambiarDebilidadVinculo;
            DesconectarSalidas();
        }

        void AlCambiarDebilidadVinculo(float valor)
        {
            if (!avisoSimulacro && !avisoSimulacroBuscado)
            {
                avisoSimulacroBuscado = true;
                avisoSimulacro = FindAnyObjectByType<AvisoSimulacro>();
            }
            if (avisoSimulacro) avisoSimulacro.Valor = valor;
        }

        void LateUpdate()
        {
            // El título, la secuencia final, las viñetas, el cierre y las transiciones conservan planos compuestos o pausa de cámara.
            if (!Listo || !camara) return;
            bool enSecuenciaBloqueada = EnTransicionDeMundo
                || (vinetas && vinetas.Activa)
                || (cierreDeBarrio && cierreDeBarrio.Visible);
            if (!camara.PaseoLibrePermitido || enSecuenciaBloqueada || (menu && (menu.PantallaActual == PantallaMenu.Titulo || menu.EnSecuenciaFinal)))
                camara.PaseoLibre = false;
            else if (!menu || !menu.Abierto)
                camara.PaseoLibre = true;
        }

        void Update()
        {
            if (!Listo || EnTransicionDeMundo || !figura) return;
            for (int i = 0; i < salidasDelMundo.Count; i++)
            {
                if (salidasDelMundo[i])
                    salidasDelMundo[i].ComprobarCruce(figura.transform);
            }
            ActualizarJuegoDeBarrioActivo();
        }

        public void InicializarMundo(int indiceMundo)
        {
            DesactivarJuegoDeBarrioActivo();
            DesconectarSalidas();
            signosPorId.Clear();
            indiceElementos.Clear();
            salidasDelMundo.Clear();
            salidaActiva = null;
            avisoSimulacroBuscado = false;
            cacheCapVisitados = -1;

            if (mundos == null || mundos.Length == 0) return;
            indiceMundoActivo = Mathf.Clamp(indiceMundo, 0, mundos.Length - 1);
            mundoActivo = mundos[indiceMundoActivo];
            if (!enVisitaDePrueba)
            {
                estadoPartida.mundoActual = mundoActivo.idMundo;
                estadoPartida.RegistrarMundoVisitado(mundoActivo.idMundo);
            }

            if (horaDelDia) horaDelDia.FijarMundo(mundoActivo.luz);

            gramatica = mundoActivo.ConstruirGramatica(out Dictionary<string, ElementoDelCuadro> mapa);
            foreach (var par in mapa) indiceElementos[par.Key] = par.Value;

            foreach (SignoEnEscena s in FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None))
                if (s.Datos && !string.IsNullOrEmpty(s.Datos.idSigno))
                    signosPorId[s.Datos.idSigno] = s;

            foreach (SalidaDeMundo sal in FindObjectsByType<SalidaDeMundo>(FindObjectsSortMode.None))
            {
                if (sal.IdMundo != mundoActivo.idMundo) continue;
                sal.AlCruzarConSalida -= NotificarSalidaCruzada;
                sal.AlCruzarConSalida += NotificarSalidaCruzada;
                salidasDelMundo.Add(sal);
                if (salidaActiva == null || !sal.SiempreAbierta)
                    salidaActiva = sal;
            }

            RestaurarSignosDelMundoActivoDesde(estadoPartida);
            ResolverElementosDeOtrosMundos();
            ActualizarSalida(inmediato: true);
            ActualizarCuadroDelJugadorEnOficina();

            controladorDeRegreso = FindAnyObjectByType<ControladorDeRegreso>();
            if (controladorDeRegreso)
                controladorDeRegreso.InicializarConGestor(this);
            else if (horaDelDia)
                horaDelDia.FraccionFija = null;

            ActualizarPigmentosDeCintas();
            SincronizarCapacidadesDeLineaEnHilo();
            sueloSeguro?.NotificarCambioDeMundo(mundoActivo.posicionEntrada);
            if (Listo) ActivarJuegoDeBarrioEnEscenaSiExiste();
        }

        public void NotificarAccionDeLinea(AccionDeLinea accion, Vector3 puntoMundo)
        {
            if (accion == AccionDeLinea.Ninguna) return;
            AlEjecutarAccionDeLinea?.Invoke(accion, puntoMundo);
        }

        /// <summary>
        /// Registra y activa en caliente un <see cref="IJuegoDeBarrio"/> si aparece después de <see cref="InicializarMundo"/>.
        /// </summary>
        public void RegistrarJuegoDeBarrio(IJuegoDeBarrio juego)
        {
            if (juego == null || !Listo || mundoActivo == null) return;
            if (!string.Equals(juego.IdMundo, mundoActivo.idMundo, StringComparison.Ordinal)) return;
            if (ReferenceEquals(juegoDeBarrioActivo, juego) && juego.Activo) return;
            ActivarJuegoDeBarrio(juego);
        }

        /// <summary>
        /// Rehace un signo del mundo activo pasando íntegramente por <see cref="GramaticaDelSigno"/>
        /// (forma, cosa, uso y reglas específicas de cada verbo, con ambos usos y paletas en el signo clave),
        /// activa el color, comprueba la salida y guarda el progreso.
        /// </summary>
        public bool RehacerSignoDesdeBarrio(
            string idSigno,
            string idForma,
            string idPersona,
            out ResultadoDeSoltar resultado,
            string idCosa = null,
            IReadOnlyList<string> idsPartesUnidas = null,
            IReadOnlyList<string> idsNombresRespaldados = null,
            bool permitirRelectura = true)
        {
            resultado = null;
            if (mundoActivo == null || gramatica == null || string.IsNullOrWhiteSpace(idSigno) || string.IsNullOrWhiteSpace(idPersona))
                return false;

            SignoEnEscena signoEnEscena = BuscarSignoEnEscena(idSigno);
            DatosDeSigno datosSigno = signoEnEscena && signoEnEscena.Datos ? signoEnEscena.Datos : mundoActivo.BuscarSigno(idSigno);
            if (!signoEnEscena || !datosSigno) return false;
            if (!TryObtenerSignoGramatica(idSigno, out Signo signo)) return false;
            if (!TryObtenerElemento(idPersona, out ElementoDelCuadro elemPersona) || elemPersona is not Persona persona) return false;

            UsoDato uso = datosSigno.BuscarUso(idPersona);
            string idCosaResuelta = !string.IsNullOrWhiteSpace(idCosa) ? idCosa : uso?.idCosa;
            Cosa cosa = null;
            if (!string.IsNullOrWhiteSpace(idCosaResuelta) &&
                TryObtenerElemento(idCosaResuelta, out ElementoDelCuadro elemCosa) && elemCosa is Cosa c)
            {
                cosa = c;
            }

            string formaEfectiva = !string.IsNullOrWhiteSpace(idForma)
                ? idForma
                : (datosSigno.formas is { Length: > 0 } && datosSigno.formas[0] != null ? datosSigno.formas[0].id : idSigno);

            if (signoEnEscena.EstaRehecho && !permitirRelectura) return false;

            if (!signoEnEscena.EstaRehecho)
                NotificarPrimerEncuadreDeSigno(signoEnEscena);

            if (gramatica.SignoEncuadrado != null) gramatica.Abandonar();
            bool iniciado = signoEnEscena.EstaRehecho ? gramatica.Releer(signo) : gramatica.Encuadrar(signo);
            if (!iniciado) return false;

            if (!gramatica.Vincular())
            {
                gramatica.Abandonar();
                return false;
            }

            if (datosSigno.PideVerbo(VerboDelSigno.Distinguir) && datosSigno.vecinosDistinguibles is { Length: > 0 })
            {
                for (int i = 0; i < datosSigno.vecinosDistinguibles.Length; i++)
                {
                    if (TryObtenerSignoGramatica(datosSigno.vecinosDistinguibles[i], out Signo vecino) &&
                        gramatica.Distinguir(vecino, out _))
                    {
                        break;
                    }
                }
            }

            if (datosSigno.PideVerbo(VerboDelSigno.Rastrear) && datosSigno.ordenHuellas is { Length: > 0 })
            {
                ElementoDelCuadro previo = signo;
                for (int i = 0; i < datosSigno.ordenHuellas.Length; i++)
                {
                    if (TryObtenerElemento(datosSigno.ordenHuellas[i], out ElementoDelCuadro eh) && eh is Huella h)
                    {
                        gramatica.Trazar(previo, h);
                        previo = h;
                    }
                }
            }

            if (datosSigno.PideVerbo(VerboDelSigno.Desmontar))
            {
                IReadOnlyList<string> listaPartes = idsPartesUnidas is { Count: > 0 }
                    ? idsPartesUnidas
                    : datosSigno.partesOmitidas;
                if (listaPartes != null)
                {
                    for (int i = 0; i < listaPartes.Count; i++)
                    {
                        if (TryObtenerElemento(listaPartes[i], out ElementoDelCuadro ep) && ep is Parte parte)
                            gramatica.Trazar(signo, parte);
                    }
                }
            }

            if (datosSigno.PideVerbo(VerboDelSigno.Disputar))
            {
                IReadOnlyList<string> listaNombres = idsNombresRespaldados is { Count: > 0 }
                    ? idsNombresRespaldados
                    : datosSigno.nombresEnDisputa;
                if (listaNombres != null)
                {
                    for (int i = 0; i < listaNombres.Count; i++)
                    {
                        string idNom = listaNombres[i];
                        if (!TryObtenerElemento(idNom, out ElementoDelCuadro en) || en is not Nombre nombre) continue;
                        gramatica.Trazar(signo, nombre);
                        if (datosSigno.respaldos != null)
                        {
                            for (int r = 0; r < datosSigno.respaldos.Length; r++)
                            {
                                RespaldoDato rd = datosSigno.respaldos[r];
                                if (rd != null && rd.idNombre == idNom &&
                                    TryObtenerElemento(rd.idPersona, out ElementoDelCuadro er) && er is Persona pResp)
                                {
                                    gramatica.Trazar(nombre, pResp);
                                    break;
                                }
                            }
                        }
                    }
                }
            }

            if (cosa != null)
                gramatica.Trazar(signo, cosa);

            if (datosSigno.PideVerbo(VerboDelSigno.Dudar))
            {
                ElementoDelCuadro origenAbierto = (ElementoDelCuadro)cosa ?? signo;
                gramatica.DejarExtremoAbierto(origenAbierto);
                gramatica.Proponer(formaEfectiva, cosa, null);
                gramatica.Soltar(out _);
                float dist = Mathf.Max(datosSigno.distanciaApartarse + 0.25f, 3.25f);
                if (!gramatica.RegistrarApartarse(dist, persona, out resultado) || resultado == null || !resultado.Resiste)
                {
                    if (gramatica.SignoEncuadrado != null) gramatica.Abandonar();
                    resultado = null;
                    return false;
                }
            }
            else
            {
                ElementoDelCuadro desde = (ElementoDelCuadro)cosa ?? signo;
                gramatica.Trazar(desde, persona);
                gramatica.Proponer(formaEfectiva, cosa, persona);
                if (!gramatica.Soltar(out resultado) || resultado == null || !resultado.Resiste)
                {
                    if (gramatica.SignoEncuadrado != null) gramatica.Abandonar();
                    resultado = null;
                    return false;
                }
            }

            AlRehacerSigno(signoEnEscena, resultado);
            return true;
        }

        void SincronizarCapacidadesDeLineaEnHilo()
        {
            cacheCapVisitados = -1;
            HiloDeTinta hilo = ObtenerHiloFigura();
            CapacidadesDeLinea caps = CapacidadesLineaActuales;
            if (hilo) hilo.CapacidadesAprendidas = caps;
            if (contextoBarrioActivo != null) contextoBarrioActivo.CapacidadesLinea = caps;
        }

        void ActivarJuegoDeBarrioEnEscenaSiExiste()
        {
            if (mundoActivo == null) return;
            IJuegoDeBarrio encontrado = BuscarJuegoDeBarrioEnEscena(mundoActivo.idMundo);
            if (encontrado != null)
                ActivarJuegoDeBarrio(encontrado);
        }

        static IJuegoDeBarrio BuscarJuegoDeBarrioEnEscena(string idMundo)
        {
            if (string.IsNullOrWhiteSpace(idMundo)) return null;
            IJuegoDeBarrio registrada = JuegoDeBarrioBase.BuscarInstanciaPorMundo(idMundo);
            if (registrada != null) return registrada;

            MonoBehaviour[] todos = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < todos.Length; i++)
            {
                MonoBehaviour mb = todos[i];
                if (!mb || !mb.isActiveAndEnabled || mb is not IJuegoDeBarrio juego) continue;
                if (string.Equals(juego.IdMundo, idMundo, StringComparison.Ordinal))
                    return juego;
            }
            return null;
        }

        void ActivarJuegoDeBarrio(IJuegoDeBarrio juego)
        {
            DesactivarJuegoDeBarrioActivo();
            if (juego == null || mundoActivo == null) return;

            controlDeLinea ??= new ControlDeLinea();
            controlDeLinea.Habilitar();

            HiloDeTinta hilo = ObtenerHiloFigura();
            Camera camEscena = camara ? camara.GetComponent<Camera>() : Camera.main;
            CapacidadesDeLinea caps = CapacidadesLineaActuales;
            if (hilo) hilo.CapacidadesAprendidas = caps;

            int semilla = ResolverSemillaBarrioActivo(mundoActivo.idMundo);
            contextoBarrioActivo = new ContextoDeBarrio(
                this,
                mundoActivo,
                camara,
                camEscena,
                figura,
                movimiento,
                hilo,
                controlDeLinea,
                ayudaDeBarrio,
                avisoAccionDeBarrio,
                globosDeBarrio,
                caps,
                semilla);

            juegoDeBarrioActivo = juego;
            juegoDeBarrioActivo.RestaurarEstadoBarrio(estadoPartida.ObtenerJsonEstadoBarrio(mundoActivo.idMundo), estadoPartida);
            juegoDeBarrioActivo.ActivarEnMundo(contextoBarrioActivo);
            AplicarBloqueoEncuadreManualPorBarrio(juegoDeBarrioActivo.BloquearEncuadreManual);
            AlCambiarJuegoDeBarrio?.Invoke(juegoDeBarrioActivo);
        }

        int ResolverSemillaBarrioActivo(string idMundo)
        {
            if (enVisitaDePrueba)
            {
                int existente = estadoPartida.ObtenerSemillaBarrio(idMundo);
                return existente > 0 ? existente : GenerarSemillaMercado();
            }
            return estadoPartida.ObtenerOAsegurarSemillaBarrio(idMundo);
        }

        void DesactivarJuegoDeBarrioActivo()
        {
            AplicarBloqueoEncuadreManualPorBarrio(false);
            controlDeLinea?.CancelarAccionSostenida();
            if (juegoDeBarrioActivo != null)
            {
                IJuegoDeBarrio previo = juegoDeBarrioActivo;
                juegoDeBarrioActivo = null;
                contextoBarrioActivo = null;
                if (previo is not MonoBehaviour mb || mb)
                    previo.DesactivarEnMundo();
                AlCambiarJuegoDeBarrio?.Invoke(null);
            }
            if (ayudaDeBarrio) ayudaDeBarrio.OcultarTodo();
            if (avisoAccionDeBarrio) avisoAccionDeBarrio.Ocultar();
            if (globosDeBarrio) globosDeBarrio.Ocultar();
        }

        void AplicarBloqueoEncuadreManualPorBarrio(bool bloquear)
        {
            if (!camara) return;
            if (bloquear)
            {
                camara.EntradaManualEncuadreDesactivada = true;
                encuadreManualBloqueadoPorBarrio = true;
            }
            else if (encuadreManualBloqueadoPorBarrio)
            {
                camara.EntradaManualEncuadreDesactivada = false;
                encuadreManualBloqueadoPorBarrio = false;
            }
        }

        void ActualizarJuegoDeBarrioActivo()
        {
            if (juegoDeBarrioActivo == null) return;
            if (juegoDeBarrioActivo is MonoBehaviour mb && (!mb || !mb.isActiveAndEnabled))
            {
                DesactivarJuegoDeBarrioActivo();
                return;
            }

            AplicarBloqueoEncuadreManualPorBarrio(juegoDeBarrioActivo.BloquearEncuadreManual);

            bool bloqueado = EnTransicionDeMundo
                || (menu && (menu.Abierto || menu.EnSecuenciaFinal || menu.CerroEnEsteFotograma))
                || (vinetas && vinetas.Activa)
                || (cierreDeBarrio && cierreDeBarrio.Visible)
                || (camara && (camara.EstaEncuadrando || camara.EnPlanoBreve || camara.SaltoPlanoBreveEnEsteFotograma))
                || (sueloSeguro && sueloSeguro.EstaRescatando)
                || (movimiento && (movimiento.EstaEnMancha || movimiento.SuprimirMovimientoPorRescate));

            if (controlDeLinea != null)
            {
                SolicitudAccionDeLinea solicitud = controlDeLinea.LeerFotograma(
                    juegoDeBarrioActivo.AccionPrincipal,
                    CapacidadesLineaActuales,
                    bloqueado,
                    camara && camara.DebeCapturarCursor);

                if (!bloqueado && solicitud.TieneEvento)
                    juegoDeBarrioActivo.IntentarEjecutarAccionDeLinea(solicitud);
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            juegoDeBarrioActivo.ActualizarJuegoDeBarrio(dt, bloqueado);
        }

        public bool VolverASueloFirme() => sueloSeguro && sueloSeguro.IniciarRescateManual();

        /// <summary>
        /// Predicado compartido (H-12) para gestos de paseo libre en muelle y barrios:
        /// impide disparar gestos durante menús, transiciones, viñetas, cierres, encuadres,
        /// planos breves, saltos, subida en mancha o rescates (y opcionalmente junto a un signo encuadrable).
        /// </summary>
        public bool PuedeUsarGestoEnPaseoLibre(bool exigirSinSignoCercano = true)
        {
            if (!Listo || EnTransicionDeMundo) return false;
            if (menu && (menu.Abierto || menu.EnSecuenciaFinal || menu.CerroEnEsteFotograma)) return false;
            if (vinetas && vinetas.Activa) return false;
            if (cierreDeBarrio && cierreDeBarrio.Visible) return false;
            if (camara && (camara.BloquearInteraccionExterna || camara.EstaEncuadrando || camara.EnPlanoBreve || camara.SaltoPlanoBreveEnEsteFotograma)) return false;
            if (sueloSeguro && sueloSeguro.EstaRescatando) return false;
            if (movimiento && (movimiento.Bloqueado || movimiento.EstaEnElAire || movimiento.EstaEnMancha || movimiento.SuprimirMovimientoPorRescate)) return false;
            if (exigirSinSignoCercano && camara && camara.SignoCercano != null) return false;
            return true;
        }

        public static bool PunteroSobreInterfaz() =>
            UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

        public bool TryObtenerElemento(string id, out ElementoDelCuadro elemento) =>
            indiceElementos.TryGetValue(id, out elemento);

        public bool TryObtenerSignoGramatica(string id, out Signo signo)
        {
            if (indiceElementos.TryGetValue(id, out ElementoDelCuadro elem) && elem is Signo s)
            {
                signo = s;
                return true;
            }
            signo = null;
            return false;
        }

        public SignoEnEscena BuscarSignoEnEscena(string idSigno) =>
            signosPorId.TryGetValue(idSigno, out SignoEnEscena s) ? s : null;

        public DatosDeMundo BuscarDatosDeMundoPorId(string idMundo)
        {
            if (mundos == null || string.IsNullOrWhiteSpace(idMundo)) return null;
            for (int i = 0; i < mundos.Length; i++)
                if (mundos[i] && string.Equals(mundos[i].idMundo, idMundo, StringComparison.Ordinal))
                    return mundos[i];
            return null;
        }

        /// <summary>
        /// Devuelve el estado guardado real de un signo rehecho en cualquier mundo (memoria, gramática activa o disco),
        /// incluyendo la persona elegida, la forma y la paleta exacta.
        /// </summary>
        public SignoGuardado BuscarSignoGuardadoEnPartida(string idMundo, string idSigno)
        {
            if (string.IsNullOrWhiteSpace(idSigno)) return null;

            if (mundoActivo != null && (string.IsNullOrEmpty(idMundo) || idMundo == mundoActivo.idMundo) &&
                TryObtenerSignoGramatica(idSigno, out Signo vivo) && gramatica != null &&
                gramatica.SignosRehechos.TryGetValue(vivo, out ResultadoDeSoltar res))
            {
                DatosDeSigno ds = mundoActivo.BuscarSigno(idSigno);
                UsoDato uso = ds ? ds.BuscarUso(res.Propuesta.QuienLaUsa?.Id) : null;
                Color[] paletaColores = null;
                if (uso != null && uso.paleta is { Length: >= 4 })
                {
                    paletaColores = new Color[4];
                    for (int c = 0; c < 4; c++) paletaColores[c] = uso.paleta[c];
                }
                return new SignoGuardado
                {
                    idMundo = mundoActivo.idMundo,
                    idSigno = idSigno,
                    forma = res.Propuesta.Forma,
                    idCosa = res.Propuesta.Cosa?.Id,
                    idPersona = res.Propuesta.QuienLaUsa?.Id,
                    paleta = res.Paleta,
                    esSignoClave = ds != null && (ds.esSignoClave || ds.idSigno == mundoActivo.idSignoPigmento),
                    paletaColores = paletaColores,
                    conExtremoAbierto = res.ConExtremoAbierto,
                };
            }

            SignoGuardado enMemoria = estadoPartida?.BuscarSignoRehecho(idMundo, idSigno);
            if (enMemoria != null) return enMemoria;

            if (progreso.IntentarCargar(out DatosDeProgreso enDisco))
                return enDisco.BuscarSignoRehecho(idMundo, idSigno);

            return null;
        }

        public bool EstaSignoRehechoEnPartida(string idMundo, string idSigno) =>
            BuscarSignoGuardadoEnPartida(idMundo, idSigno) != null;

        /// <summary>
        /// Actualiza el aspecto (color, uso y paleta real, o grisalla) de todo elemento que proviene de otro mundo.
        /// Aunque el origen siga sin rehacer, el elemento sirve igual en la gramática.
        /// </summary>
        public void ResolverElementosDeOtrosMundos()
        {
            foreach (SignoEnEscena signo in signosPorId.Values)
            {
                if (!signo) continue;
                for (int i = 0; i < signo.Puntos.Count; i++)
                {
                    PuntoDeElemento p = signo.Puntos[i];
                    if (!p || !p.VieneDeOtroMundo) continue;
                    SignoGuardado guardado = BuscarSignoGuardadoEnPartida(p.IdMundoOrigen, p.IdSignoOrigen);
                    DatosDeMundo datosOrigen = BuscarDatosDeMundoPorId(p.IdMundoOrigen);
                    p.AplicarEstadoOtroMundo(guardado != null, guardado, datosOrigen);
                }
            }
        }

        public void AlRehacerSigno(SignoEnEscena signoEnEscena, ResultadoDeSoltar resultado)
        {
            if (!signoEnEscena || resultado == null || !resultado.Resiste) return;

            var pares = new List<(string, string)>(resultado.Vinculos.Count);
            for (int i = 0; i < resultado.Vinculos.Count; i++)
                pares.Add((resultado.Vinculos[i].Primero.Id, resultado.Vinculos[i].Segundo.Id));

            var partesIds = new List<string>(resultado.PartesUnidas.Count);
            for (int i = 0; i < resultado.PartesUnidas.Count; i++)
                partesIds.Add(resultado.PartesUnidas[i].Id);

            var nombresIds = new List<string>(resultado.NombresRespaldados.Count);
            for (int i = 0; i < resultado.NombresRespaldados.Count; i++)
                nombresIds.Add(resultado.NombresRespaldados[i].Id);

            signoEnEscena.AplicarRehecho(
                resultado.Propuesta.Forma,
                resultado.Propuesta.QuienLaUsa.Id,
                resultado.Paleta,
                pares,
                inmediato: false,
                partesUnidas: partesIds,
                nombresRespaldados: nombresIds);

            // Corta al instante cualquier resto del aviso de vínculo débil al rehacer el signo.
            if (!avisoSimulacro) avisoSimulacro = FindAnyObjectByType<AvisoSimulacro>();
            if (avisoSimulacro) avisoSimulacro.FijarInmediato(0f);

            AplicarEfectoEnFigura(signoEnEscena.Datos, resultado.Propuesta.QuienLaUsa.Id);

            bool estabaAbierta = salidaActiva && salidaActiva.EstaAbierta;
            ActualizarSalida(inmediato: false);
            if (!estabaAbierta && salidaActiva && salidaActiva.EstaAbierta)
                AlAbrirSalida?.Invoke();

            GuardarProgreso();
            ActualizarPigmentosDeCintas();
            ResolverElementosDeOtrosMundos();
            AlSignoRehecho?.Invoke(signoEnEscena, resultado);
        }

        public void NotificarPrimerEncuadreDeSigno(SignoEnEscena signo)
        {
            if (!signo || signo.EstaRehecho) return;
            if (!capturadorPrimerCuadro)
            {
                if (!TryGetComponent(out capturadorPrimerCuadro)) capturadorPrimerCuadro = gameObject.AddComponent<CapturadorPrimerCuadro>();
                capturadorPrimerCuadro.Preparar(this);
            }
            capturadorPrimerCuadro.IntentarCapturar(signo);
        }

        public void GuardarProgreso() => GuardarProgreso(null);

        void GuardarProgreso(Vector3? posicionOverride)
        {
            if (enVisitaDePrueba || mundoActivo == null || gramatica == null) return;

            capturadorPrimerCuadro?.CompletarPendiente();
            SincronizarEstadoEnMemoriaConMundoActivo(posicionOverride);
            progreso.Guardar(estadoPartida);
        }

        IEnumerator ContinuarAlTerminarElViaje(DatosDeProgreso datosGuardados)
        {
            continuarPendiente = true;
            try
            {
                yield return new WaitUntil(() => !enTransicionInterna);
            }
            finally
            {
                continuarPendiente = false;
            }
            AplicarContinuarConDatos(datosGuardados);
        }

        public bool Continuar()
        {
            if (!progreso.IntentarCargar(out DatosDeProgreso datos)) return false;
            if (EnTransicionDeMundo)
            {
                if (!continuarPendiente) StartCoroutine(ContinuarAlTerminarElViaje(datos.Clonar()));
                return true;
            }
            AplicarContinuarConDatos(datos);
            return true;
        }

        void AplicarContinuarConDatos(DatosDeProgreso datos)
        {
            enVisitaDePrueba = false;
            vinetas?.OcultarInmediato();
            cierreDeBarrio?.OcultarInmediato();
            capturadorPrimerCuadro?.CancelarCaptura();
            estadoPartida = datos.Clonar();
            MigrarSalidasHeredadasSiEsNecesario(estadoPartida);
            int indiceDestino = BuscarIndiceMundo(estadoPartida.mundoActual);
            if (indiceDestino < 0) indiceDestino = indiceMundoActivo;

            DatosDeMundo destino = mundos != null && indiceDestino < mundos.Length ? mundos[indiceDestino] : null;
            if (destino != null && destino != mundoActivo && PuedeCargarEscena(destino.nombreEscena))
            {
                StartCoroutine(TransicionarAMundo(indiceDestino, porSalidaCompletada: false, usarPosicionGuardada: true, conservarAnterior: false, guardarAlLlegar: false));
                return;
            }

            AplicarEstadoCargadoEnMundoActual(usarPosicionGuardada: true);
        }

        public IEnumerator ContinuarYEsperar()
        {
            if (EnTransicionDeMundo) yield return new WaitUntil(() => !EnTransicionDeMundo);
            if (!progreso.IntentarCargar(out DatosDeProgreso datos)) yield break;

            enVisitaDePrueba = false;
            vinetas?.OcultarInmediato();
            cierreDeBarrio?.OcultarInmediato();
            capturadorPrimerCuadro?.CancelarCaptura();
            estadoPartida = datos.Clonar();
            MigrarSalidasHeredadasSiEsNecesario(estadoPartida);
            int indiceDestino = BuscarIndiceMundo(estadoPartida.mundoActual);
            if (indiceDestino < 0) indiceDestino = indiceMundoActivo;

            DatosDeMundo destino = mundos != null && indiceDestino < mundos.Length ? mundos[indiceDestino] : null;
            if (destino != null && destino != mundoActivo && PuedeCargarEscena(destino.nombreEscena))
                yield return TransicionarAMundo(indiceDestino, porSalidaCompletada: false, usarPosicionGuardada: true, conservarAnterior: false);
            else
                AplicarEstadoCargadoEnMundoActual(usarPosicionGuardada: true);
        }

        IEnumerator EmpezarAlTerminarElViaje()
        {
            empezarPendiente = true;
            try
            {
                yield return new WaitUntil(() => !enTransicionInterna && !continuarPendiente);
            }
            finally
            {
                empezarPendiente = false;
            }
            EmpezarDeNuevo();
        }

        /// <summary>Borra la partida y vuelve siempre al muelle del primer mundo, se esté donde se esté.</summary>
        public void EmpezarDeNuevo()
        {
            if (EnTransicionDeMundo)
            {
                if (!empezarPendiente) StartCoroutine(EmpezarAlTerminarElViaje());
                return;
            }
            enVisitaDePrueba = false;
            sueloSeguro?.CancelarRescate(limpiarHistorial: true);
            vinetas?.OcultarInmediato();
            cierreDeBarrio?.OcultarInmediato();
            if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
            camara?.SaltarPlanoBreve();
            camara?.CancelarCelebracion();
            controlador?.CancelarEsperaDudar();
            avisoSimulacro?.FijarInmediato(0f);
            capturadorPrimerCuadro?.CancelarCaptura();
            if (progreso.ExisteGuardadoIlegible)
                progreso.ApartarGuardadoIlegible();
            else
                progreso.Borrar();
            DatosDeMundo primero = mundos is { Length: > 0 } ? mundos[0] : null;
            estadoPartida = new DatosDeProgreso
            {
                mundoActual = primero ? primero.idMundo : "mundo-1",
                semillaMercado = GenerarSemillaMercado(),
            };
            RestablecerEstadoEnMemoria();
            ActualizarCuadroDelJugadorEnOficina();
            if (figura)
            {
                figura.Definicion = 0f;
                figura.LimpiarMancha();
                figura.FijarPigmentosDelBarrio(Array.Empty<Color>());
            }

            if (primero && primero != mundoActivo)
            {
                if (PuedeCargarEscena(primero.nombreEscena))
                {
                    StartCoroutine(TransicionarAMundo(0, porSalidaCompletada: false, usarPosicionGuardada: false, llegada: posicionInicial, conservarAnterior: false, guardarAlLlegar: false));
                    return;
                }
                InicializarMundo(0);
            }
            if (primero) estadoPartida.RegistrarMundoVisitado(primero.idMundo);
            ResolverElementosDeOtrosMundos();

            if (figura)
            {
                MoverFiguraA(posicionInicial);
                if (horaDelDia) horaDelDia.AplicarParaZ(figura.transform.position.z);
            }

            ActualizarPigmentosDeCintas();
            SincronizarCapacidadesDeLineaEnHilo();
            if (juegoDeBarrioActivo != null && mundoActivo != null &&
                string.Equals(juegoDeBarrioActivo.IdMundo, mundoActivo.idMundo, StringComparison.Ordinal))
            {
                if (contextoBarrioActivo != null)
                {
                    contextoBarrioActivo.Semilla = ResolverSemillaBarrioActivo(mundoActivo.idMundo);
                    contextoBarrioActivo.CapacidadesLinea = CapacidadesLineaActuales;
                }
                if (ayudaDeBarrio) ayudaDeBarrio.Reiniciar();
                juegoDeBarrioActivo.RestaurarEstadoBarrio(string.Empty, estadoPartida);
                LaminasDeCiudad.AplicarIdiomaActual();
            }
            ActualizarSalida(inmediato: true);
            if (camara) camara.Actualizar(0f, inmediato: true);
            if (figura && !MedirAplicacion.EstaActivo && !MenuDePartida.EsEjecucionDePruebasAutomatizadas())
                figura.IniciarDibujoDeAparicion();
            AlRestaurarEstado?.Invoke();
        }

        public void VolverAlTitulo()
        {
            if (volviendoATitulo) return;
            StartCoroutine(VolverAlTituloYEsperar());
        }

        public IEnumerator VolverAlTituloYEsperar()
        {
            if (volviendoATitulo)
            {
                yield return new WaitUntil(() => !volviendoATitulo);
                yield break;
            }
            volviendoATitulo = true;
            try
            {
                if (EnTransicionDeMundo) yield return new WaitUntil(() => !EnTransicionDeMundo);
                enVisitaDePrueba = false;
                sueloSeguro?.CancelarRescate(limpiarHistorial: true);
                vinetas?.OcultarInmediato();
                cierreDeBarrio?.OcultarInmediato();
                if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
                camara?.SaltarPlanoBreve();
                camara?.CancelarCelebracion();
                controlador?.CancelarEsperaDudar();
                avisoSimulacro?.FijarInmediato(0f);
                if (menu) menu.EnSecuenciaFinal = false;
                if (ayudaDeBarrio) ayudaDeBarrio.OcultarTodo();
                if (avisoAccionDeBarrio) avisoAccionDeBarrio.Ocultar();
                if (globosDeBarrio) globosDeBarrio.Ocultar();
                HiloDeTinta hilo = ObtenerHiloFigura();
                if (hilo) hilo.LimpiarAccionDeBarrio();
                AlVolverATitulo?.Invoke();

                DatosDeMundo primero = mundos is { Length: > 0 } ? mundos[0] : null;
                if (primero && primero != mundoActivo && PuedeCargarEscena(primero.nombreEscena))
                {
                    yield return TransicionarAMundo(0, porSalidaCompletada: false, usarPosicionGuardada: false, llegada: posicionInicial, conservarAnterior: false, guardarAlLlegar: false);
                }
                else
                {
                    if (horaDelDia) horaDelDia.FraccionFija = null;
                    if (figura)
                    {
                        MoverFiguraA(posicionInicial);
                        if (horaDelDia) horaDelDia.AplicarParaZ(posicionInicial.z);
                    }
                    if (camara) camara.Actualizar(0f, inmediato: true);
                }

                if (fundido) fundido.FijarInmediato(0f);
                if (menu) menu.MostrarTitulo();
            }
            finally
            {
                volviendoATitulo = false;
            }
        }

        public void EntrarEnMundoVisitado(string idONombreMundo, bool desdeTitulo = false)
        {
            if (EnTransicionDeMundo) return;
            bool eraVisitaDePrueba = enVisitaDePrueba;
            bool existeEnDisco = progreso.IntentarCargar(out DatosDeProgreso enDisco);
            int indice = BuscarIndiceMundo(idONombreMundo);
            if (indice < 0) return;

            DatosDeMundo objetivo = mundos[indice];
            DatosDeProgreso referencia = (desdeTitulo || eraVisitaDePrueba) ? (existeEnDisco ? enDisco : null) : estadoPartida;
            bool yaVisitado = referencia != null && (
                referencia.EstaMundoVisitado(objetivo.idMundo) ||
                referencia.EstaMundoCompletado(objetivo.idMundo) ||
                string.Equals(referencia.mundoActual, objetivo.idMundo, StringComparison.Ordinal));
            bool esInicioSinGuardado = !existeEnDisco && objetivo.orden == 1;
            bool destinoEsVisitaDePrueba = OpcionesDelJuego.AbrirTodosLosBarrios && !yaVisitado && !esInicioSinGuardado;

            if (objetivo == mundoActivo)
            {
                if (existeEnDisco &&
                    (desdeTitulo || eraVisitaDePrueba || enDisco.signosRehechos.Count >= estadoPartida.signosRehechos.Count))
                {
                    estadoPartida = enDisco.Clonar();
                    MigrarSalidasHeredadasSiEsNecesario(estadoPartida);
                }
                enVisitaDePrueba = destinoEsVisitaDePrueba;
                AplicarEstadoCargadoEnMundoActual(usarPosicionGuardada: false);
                if (!enVisitaDePrueba)
                {
                    estadoPartida.mundoActual = objetivo.idMundo;
                    estadoPartida.RegistrarMundoVisitado(objetivo.idMundo);
                    GuardarProgreso();
                    AlCambiarDeMundo?.Invoke(mundoActivo);
                }
                return;
            }

            bool saleDeVisita = eraVisitaDePrueba && !destinoEsVisitaDePrueba;
            if (!eraVisitaDePrueba && destinoEsVisitaDePrueba)
                enVisitaDePrueba = true;
            if (!saleDeVisita && existeEnDisco &&
                (desdeTitulo || eraVisitaDePrueba || enDisco.signosRehechos.Count >= estadoPartida.signosRehechos.Count))
            {
                estadoPartida = enDisco.Clonar();
                MigrarSalidasHeredadasSiEsNecesario(estadoPartida);
            }

            StartCoroutine(TransicionarAMundo(
                indice,
                porSalidaCompletada: false,
                usarPosicionGuardada: false,
                conservarAnterior: !desdeTitulo && !eraVisitaDePrueba && !destinoEsVisitaDePrueba,
                guardarAlLlegar: !eraVisitaDePrueba && !destinoEsVisitaDePrueba,
                enVisitaAlTerminar: saleDeVisita ? false : (bool?)null,
                recargarDiscoAntesDeInicializar: saleDeVisita));
        }

        public void AbrirCreditosDesdeFinal()
        {
            if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
            if (fundido) fundido.FijarInmediato(0f);
            if (menu)
            {
                menu.EnSecuenciaFinal = false;
                menu.AbrirCreditos();
            }
        }

        public IEnumerator IrAMundo(string idONombreMundo)
        {
            int indice = BuscarIndiceMundo(idONombreMundo);
            if (indice < 0) yield break;
            yield return TransicionarAMundo(indice, porSalidaCompletada: false, usarPosicionGuardada: false);
        }

        public IEnumerator IrAMundo(int indiceMundo)
        {
            if (mundos == null || indiceMundo < 0 || indiceMundo >= mundos.Length) yield break;
            yield return TransicionarAMundo(indiceMundo, porSalidaCompletada: false, usarPosicionGuardada: false);
        }

        /// <summary>
        /// Cambia al mundo indicado dentro de la misma escena (sin descargar ni cargar escenas de disco),
        /// útil en pruebas de la cadena de cinco mundos. Conserva lo rehecho al volver a un mundo visitado.
        /// </summary>
        public bool CambiarMundoEnMemoria(int indiceDestino, bool marcarAnteriorCompletado = false)
        {
            if (mundos == null || indiceDestino < 0 || indiceDestino >= mundos.Length) return false;
            sueloSeguro?.CancelarRescate(limpiarHistorial: false);
            if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
            camara?.SaltarPlanoBreve();
            camara?.CancelarCelebracion();
            controlador?.CancelarEsperaDudar();
            avisoSimulacro?.FijarInmediato(0f);

            if (mundoActivo != null)
            {
                SincronizarEstadoEnMemoriaConMundoActivo();
                if (marcarAnteriorCompletado)
                    RegistrarMundoCompletadoYDefinicion(mundoActivo);
            }

            RestablecerEstadoEnMemoria();
            InicializarMundo(indiceDestino);
            AplicarFiguraDesdeEstado(mundoActivo.posicionEntrada, respetarPosicionGuardada: false);
            GuardarProgreso();
            AlCambiarDeMundo?.Invoke(mundoActivo);
            return true;
        }

        public bool TodosLosUmbralesRehechos()
        {
            if (mundoActivo == null || gramatica == null) return false;
            if (mundoActivo.signos == null) return true;

            for (int i = 0; i < mundoActivo.signos.Length; i++)
            {
                DatosDeSigno ds = mundoActivo.signos[i];
                if (!ds || !ds.esUmbral || string.IsNullOrWhiteSpace(ds.idSigno)) continue;
                if (!TryObtenerSignoGramatica(ds.idSigno, out Signo s) || !gramatica.SignosRehechos.ContainsKey(s))
                    return false;
            }
            return true;
        }

        public bool TodosLosSignosClaveRehechos()
        {
            if (mundoActivo == null || gramatica == null) return false;
            if (mundoActivo.signosClaveRequeridos == null || mundoActivo.signosClaveRequeridos.Length == 0)
                return false;

            for (int i = 0; i < mundoActivo.signosClaveRequeridos.Length; i++)
            {
                string id = mundoActivo.signosClaveRequeridos[i];
                if (!TryObtenerSignoGramatica(id, out Signo s) || !gramatica.SignosRehechos.ContainsKey(s))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// La salida exige el umbral y los signos clave del mundo.
        /// Al volver a un mundo ya terminado o al cargar una partida guardada antes del cambio, permanece abierta.
        /// </summary>
        public bool PuedeAbrirSalida()
        {
            if (mundoActivo == null || gramatica == null) return false;
            if (estadoPartida != null &&
                (estadoPartida.EstaMundoCompletado(mundoActivo.idMundo) ||
                 estadoPartida.TieneSalidaHeredada(mundoActivo.idMundo)))
            {
                return true;
            }
            return TodosLosUmbralesRehechos() && TodosLosSignosClaveRehechos();
        }

        IEnumerator TransicionarAMundo(int indiceDestino, bool porSalidaCompletada, bool usarPosicionGuardada, Vector3? llegada = null,
            bool conservarAnterior = true, bool guardarAlLlegar = true,
            bool? enVisitaAlTerminar = null, bool recargarDiscoAntesDeInicializar = false)
        {
            if (enTransicionInterna || mundos == null || indiceDestino < 0 || indiceDestino >= mundos.Length)
                yield break;

            DatosDeMundo destino = mundos[indiceDestino];
            if (!destino) yield break;

            enTransicionInterna = true;
            try
            {
                sueloSeguro?.CancelarRescate(limpiarHistorial: false);
                capturadorPrimerCuadro?.CompletarPendiente();
                movimiento?.AsegurarEnSueloFirme(alOrigen: true);
                if (movimiento) movimiento.Bloqueado = true;
                if (camara) camara.BloquearInteraccionExterna = true;
                if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
                camara?.SaltarPlanoBreve();
                camara?.CancelarCelebracion();
                controlador?.CancelarEsperaDudar();
                avisoSimulacro?.FijarInmediato(0f);

                bool usarFundido = fundido && OpcionesDelJuego.ReducirMovimiento;
                if (usarFundido) yield return fundido.FundirAPapel(0.22f);

                DatosDeMundo anterior = mundoActivo;
                // Al continuar o empezar de nuevo, el mundo cargado no pertenece a la partida: guardarlo borraría su progreso.
                if (anterior != null && conservarAnterior)
                {
                    SincronizarEstadoEnMemoriaConMundoActivo();
                    if (porSalidaCompletada)
                        RegistrarMundoCompletadoYDefinicion(anterior);
                }

                DesactivarJuegoDeBarrioActivo();

                // Descarga la escena del mundo anterior (y el Muelle al salir del mundo 1 hacia otro).
                bool descargoEscena = false;
                if (anterior != null && anterior != destino && !string.IsNullOrWhiteSpace(anterior.nombreEscena))
                {
                    Scene escenaAnterior = SceneManager.GetSceneByName(anterior.nombreEscena);
                    if (escenaAnterior.isLoaded)
                    {
                        yield return SceneManager.UnloadSceneAsync(escenaAnterior);
                        descargoEscena = true;
                    }

                    if (anterior.orden == 1 && destino.orden != 1)
                    {
                        Scene muelle = SceneManager.GetSceneByName("Muelle");
                        if (muelle.isLoaded)
                        {
                            yield return SceneManager.UnloadSceneAsync(muelle);
                            descargoEscena = true;
                        }
                    }
                }
                // Al volver al mundo 1, recarga también el Muelle si se había descargado.
                if (destino.orden == 1 && PuedeCargarEscena("Muelle") && !SceneManager.GetSceneByName("Muelle").isLoaded)
                    yield return SceneManager.LoadSceneAsync("Muelle", LoadSceneMode.Additive);

                if (!string.IsNullOrWhiteSpace(destino.nombreEscena) && !SceneManager.GetSceneByName(destino.nombreEscena).isLoaded)
                    yield return SceneManager.LoadSceneAsync(destino.nombreEscena, LoadSceneMode.Additive);

                if (recargarDiscoAntesDeInicializar && progreso.IntentarCargar(out DatosDeProgreso enDisco))
                {
                    estadoPartida = enDisco.Clonar();
                    MigrarSalidasHeredadasSiEsNecesario(estadoPartida);
                }

                InicializarMundo(indiceDestino);
                Vector3 entradaBase = llegada ?? destino.posicionEntrada;
                Vector3 entrada = usarPosicionGuardada && estadoPartida.tienePosicionFigura
                    ? estadoPartida.posicionFigura
                    : entradaBase;
                if (usarPosicionGuardada && estadoPartida.tienePosicionFigura && sueloSeguro)
                {
                    entrada = sueloSeguro.ResolverPosicionSeguraAlCargar(entrada, entradaBase, out bool corregida);
                    if (corregida) estadoPartida.posicionFigura = entrada;
                }
                // Al cambiar de escena, 'entrada' ya eligió entre la posición guardada válida y destino.posicionEntrada:
                // siempre recoloca la figura para no dejarla en coordenadas del mundo anterior si la partida carecía de posición.
                if (!controladorDeRegreso)
                    AplicarFiguraDesdeEstado(entrada, respetarPosicionGuardada: false);
                else
                    MoverFiguraA(entrada, Quaternion.Euler(0f, 180f, 0f));

                if (controlador) controlador.AlternarTrazado = ResolverAlternarTrazadoEfectivo();
                if (figura && horaDelDia) horaDelDia.AplicarParaZ(figura.transform.position.z);
                if (camara) camara.Actualizar(0f, inmediato: true);

                if (guardarAlLlegar && !continuarPendiente && !empezarPendiente) GuardarProgreso();
                if (usarFundido) yield return fundido.VolverDelPapel(0.26f);
                if (figura && !MedirAplicacion.EstaActivo && !MenuDePartida.EsEjecucionDePruebasAutomatizadas())
                    figura.IniciarDibujoDeAparicion();
                bool bloqueoActivo = (menu && (menu.Abierto || menu.EnSecuenciaFinal))
                    || (vinetas && vinetas.Activa)
                    || (cierreDeBarrio && cierreDeBarrio.Visible);
                if (!bloqueoActivo)
                {
                    if (movimiento) movimiento.Bloqueado = false;
                    // El cierre de barrio la bloquea antes de viajar; sin esto, el barrio siguiente no deja encuadrar ni girar.
                    if (camara) camara.BloquearInteraccionExterna = false;
                }
                if (descargoEscena)
                {
                    transicionesConDescarga++;
                    if (transicionesConDescarga >= 2)
                    {
                        transicionesConDescarga = 0;
                        Resources.UnloadUnusedAssets();
                    }
                }
            }
            finally
            {
                if (enVisitaAlTerminar.HasValue)
                {
                    enVisitaDePrueba = enVisitaAlTerminar.Value;
                    if (!enVisitaDePrueba && mundoActivo != null && estadoPartida != null)
                        estadoPartida.mundoActual = mundoActivo.idMundo;
                }
                enTransicionInterna = false;
            }
            AlCambiarDeMundo?.Invoke(mundoActivo);
        }

        void AplicarEstadoCargadoEnMundoActual(bool usarPosicionGuardada)
        {
            sueloSeguro?.CancelarRescate(limpiarHistorial: true);
            movimiento?.AsegurarEnSueloFirme(alOrigen: true);
            if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
            camara?.SaltarPlanoBreve();
            camara?.CancelarCelebracion();
            controlador?.CancelarEsperaDudar();
            avisoSimulacro?.FijarInmediato(0f);
            RestablecerEstadoEnMemoria();

            if (controlador) controlador.AlternarTrazado = ResolverAlternarTrazadoEfectivo();

            RestaurarSignosDelMundoActivoDesde(estadoPartida);
            ResolverElementosDeOtrosMundos();

            Vector3 entradaBase = mundoActivo ? mundoActivo.posicionEntrada : posicionInicial;
            Vector3 destinoPos = usarPosicionGuardada && estadoPartida.tienePosicionFigura
                ? estadoPartida.posicionFigura
                : entradaBase;
            if (usarPosicionGuardada && estadoPartida.tienePosicionFigura && sueloSeguro)
            {
                destinoPos = sueloSeguro.ResolverPosicionSeguraAlCargar(destinoPos, entradaBase, out bool corregida);
                if (corregida) estadoPartida.posicionFigura = destinoPos;
            }
            if (controladorDeRegreso)
            {
                controladorDeRegreso.ReaplicarDesdeProgreso(estadoPartida);
                if (controladorDeRegreso.ActoFinal && controladorDeRegreso.ActoFinal.Estado != EstadoActoFinal.Esperando)
                    controladorDeRegreso.ActoFinal.Reiniciar();
                MoverFiguraA(destinoPos, Quaternion.Euler(0f, 180f, 0f));
            }
            else
            {
                AplicarFiguraDesdeEstado(destinoPos, usarPosicionGuardada);
            }

            for (int i = 0; i < salidasDelMundo.Count; i++)
                salidasDelMundo[i]?.ReiniciarCruce();
            ActualizarSalida(inmediato: true);
            ActualizarCuadroDelJugadorEnOficina();
            if (figura && horaDelDia) horaDelDia.AplicarParaZ(figura.transform.position.z);
            if (camara) camara.Actualizar(0f, inmediato: true);
            ActualizarPigmentosDeCintas();
            SincronizarCapacidadesDeLineaEnHilo();
            if (juegoDeBarrioActivo != null && mundoActivo != null &&
                string.Equals(juegoDeBarrioActivo.IdMundo, mundoActivo.idMundo, StringComparison.Ordinal))
            {
                if (contextoBarrioActivo != null)
                {
                    contextoBarrioActivo.Semilla = ResolverSemillaBarrioActivo(mundoActivo.idMundo);
                    contextoBarrioActivo.CapacidadesLinea = CapacidadesLineaActuales;
                }
                if (ayudaDeBarrio) ayudaDeBarrio.Reiniciar();
                juegoDeBarrioActivo.RestaurarEstadoBarrio(estadoPartida.ObtenerJsonEstadoBarrio(mundoActivo.idMundo), estadoPartida);
                LaminasDeCiudad.AplicarIdiomaActual();
            }
            if (figura && !MedirAplicacion.EstaActivo && !MenuDePartida.EsEjecucionDePruebasAutomatizadas())
                figura.IniciarDibujoDeAparicion();
            AlRestaurarEstado?.Invoke();
        }

        void AplicarFiguraDesdeEstado(Vector3 posicionDestino, bool respetarPosicionGuardada)
        {
            if (!figura) return;
            figura.Definicion = Mathf.Clamp01(Mathf.Max(estadoPartida.definicionFigura, estadoPartida.ContarMundosConAvance() * 0.2f));
            figura.LimpiarMancha();

            if (estadoPartida.manchasPorMundo is { Count: > 0 })
            {
                for (int i = 0; i < estadoPartida.manchasPorMundo.Count; i++)
                {
                    ManchaDeMundoGuardada m = estadoPartida.manchasPorMundo[i];
                    if (m != null) figura.FijarManchaDeMundo(m.idMundo, m.ordenMundo, m.pigmento);
                }
            }
            else if (estadoPartida.tienePigmentoFigura)
            {
                figura.FijarMancha(estadoPartida.pigmentoFigura);
            }

            if (!respetarPosicionGuardada || estadoPartida.tienePosicionFigura)
                MoverFiguraA(posicionDestino);
        }

        void RestaurarSignosDelMundoActivoDesde(DatosDeProgreso datos)
        {
            if (datos == null || mundoActivo == null || gramatica == null) return;
            datos.NormalizarListas();

            // NormalizarListas ya deduplica dejando la última entrada válida por (idMundo, idSigno)
            // en su orden cronológico; recorrer hacia adelante conserva el orden de tintado de cintas.
            var restaurados = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < datos.signosRehechos.Count; i++)
            {
                SignoGuardado sg = datos.signosRehechos[i];
                if (sg == null || sg.idMundo != mundoActivo.idMundo) continue;
                if (string.IsNullOrWhiteSpace(sg.idSigno) || restaurados.Contains(sg.idSigno)) continue;
                if (!TryObtenerSignoGramatica(sg.idSigno, out Signo s)) continue;

                Cosa cosa = null;
                if (!string.IsNullOrWhiteSpace(sg.idCosa) && TryObtenerElemento(sg.idCosa, out ElementoDelCuadro ec) && ec is Cosa c)
                    cosa = c;
                if (!TryObtenerElemento(sg.idPersona, out ElementoDelCuadro ep) || ep is not Persona persona) continue;

                var vinculosElem = new List<(ElementoDelCuadro, ElementoDelCuadro)>();
                var vinculosIds = new List<(string, string)>();
                if (sg.vinculos != null)
                {
                    foreach (ParVinculoGuardado v in sg.vinculos)
                    {
                        if (v == null) continue;
                        if (TryObtenerElemento(v.primero, out ElementoDelCuadro a) &&
                            TryObtenerElemento(v.segundo, out ElementoDelCuadro b))
                        {
                            vinculosElem.Add((a, b));
                            vinculosIds.Add((v.primero, v.segundo));
                        }
                    }
                }

                if (!gramatica.RestaurarRehecho(s, sg.forma, cosa, persona, vinculosElem)) continue;
                restaurados.Add(sg.idSigno);
                if (signosPorId.TryGetValue(sg.idSigno, out SignoEnEscena enEscena))
                {
                    enEscena.AplicarRehecho(
                        sg.forma, sg.idPersona, sg.paleta, vinculosIds, inmediato: true,
                        partesUnidas: sg.partesUnidas,
                        nombresRespaldados: sg.nombresRespaldados);
                }
            }
        }

        void SincronizarEstadoEnMemoriaConMundoActivo(Vector3? posicionOverride = null)
        {
            if (mundoActivo == null || gramatica == null) return;
            estadoPartida.NormalizarListas();
            estadoPartida.version = DatosDeProgreso.VersionActual;
            estadoPartida.mundoActual = mundoActivo.idMundo;
            estadoPartida.RegistrarMundoVisitado(mundoActivo.idMundo);
            estadoPartida.definicionFigura = figura ? figura.Definicion : estadoPartida.definicionFigura;
            estadoPartida.tienePigmentoFigura = figura && figura.TieneMancha;
            if (figura && figura.TieneMancha) estadoPartida.pigmentoFigura = figura.PigmentoMancha;
            estadoPartida.alternarTrazado = controlador && controlador.AlternarTrazado;
            estadoPartida.salidaAbierta = salidaActiva && salidaActiva.EstaAbierta;
            if (posicionOverride.HasValue)
            {
                estadoPartida.posicionFigura = posicionOverride.Value;
                estadoPartida.tienePosicionFigura = true;
            }
            else if (figura)
            {
                Vector3 respaldo = mundoActivo ? mundoActivo.posicionEntrada : posicionInicial;
                estadoPartida.posicionFigura = sueloSeguro
                    ? sueloSeguro.ObtenerPosicionSeguraParaGuardar(respaldo)
                    : figura.transform.position;
                estadoPartida.tienePosicionFigura = true;
            }

            // Sustituye solo los signos rehechos del mundo activo, conservando intactos los de otros mundos.
            estadoPartida.signosRehechos.RemoveAll(s => s == null || s.idMundo == mundoActivo.idMundo);
            foreach (var par in gramatica.SignosRehechos)
            {
                ResultadoDeSoltar r = par.Value;
                DatosDeSigno datoSigno = mundoActivo.BuscarSigno(par.Key.Id);
                UsoDato usoDato = datoSigno ? datoSigno.BuscarUso(r.Propuesta.QuienLaUsa?.Id) : null;
                Color[] paletaGuardada = null;
                if (usoDato != null && usoDato.paleta is { Length: >= 4 })
                {
                    paletaGuardada = new Color[4];
                    for (int c = 0; c < 4; c++) paletaGuardada[c] = usoDato.paleta[c];
                }

                var guardado = new SignoGuardado
                {
                    idMundo = mundoActivo.idMundo,
                    idSigno = par.Key.Id,
                    forma = r.Propuesta.Forma,
                    idCosa = r.Propuesta.Cosa?.Id,
                    idPersona = r.Propuesta.QuienLaUsa?.Id,
                    paleta = r.Paleta,
                    esSignoClave = datoSigno != null && (datoSigno.esSignoClave || datoSigno.idSigno == mundoActivo.idSignoPigmento),
                    paletaColores = paletaGuardada,
                    conExtremoAbierto = r.ConExtremoAbierto,
                };
                for (int i = 0; i < r.Vinculos.Count; i++)
                {
                    guardado.vinculos.Add(new ParVinculoGuardado
                    {
                        primero = r.Vinculos[i].Primero.Id,
                        segundo = r.Vinculos[i].Segundo.Id,
                    });
                }
                for (int i = 0; i < r.PartesUnidas.Count; i++)
                    guardado.partesUnidas.Add(r.PartesUnidas[i].Id);
                for (int i = 0; i < r.NombresRespaldados.Count; i++)
                    guardado.nombresRespaldados.Add(r.NombresRespaldados[i].Id);

                estadoPartida.RegistrarSignoRehecho(guardado);
            }

            if (juegoDeBarrioActivo != null &&
                string.Equals(juegoDeBarrioActivo.IdMundo, mundoActivo.idMundo, StringComparison.Ordinal))
            {
                int semillaBarrio = estadoPartida.ObtenerOAsegurarSemillaBarrio(mundoActivo.idMundo);
                string jsonBarrio = juegoDeBarrioActivo.SerializarEstadoBarrio();
                estadoPartida.GuardarEstadoBarrio(mundoActivo.idMundo, semillaBarrio, jsonBarrio);
            }
        }

        void RestablecerEstadoEnMemoria()
        {
            gramatica?.Reiniciar();
            foreach (SignoEnEscena s in signosPorId.Values)
                s.RetirarRehecho();
        }

        void AplicarEfectoEnFigura(DatosDeSigno datosSigno, string idPersona)
        {
            if (!datosSigno || mundoActivo == null) return;
            if (datosSigno.idSigno != mundoActivo.idSignoPigmento && !datosSigno.esSignoClave) return;

            UsoDato uso = datosSigno.BuscarUso(idPersona);
            if (uso != null)
            {
                if (!enVisitaDePrueba)
                    estadoPartida.RegistrarManchaDeMundo(mundoActivo.idMundo, mundoActivo.orden, uso.pigmentoFigura);
                if (figura) figura.FijarManchaDeMundo(mundoActivo.idMundo, mundoActivo.orden, uso.pigmentoFigura);
            }

            if (!enVisitaDePrueba)
                ActualizarDefinicionFigura();
        }

        void RegistrarMundoCompletadoYDefinicion(DatosDeMundo completado)
        {
            if (!completado) return;
            estadoPartida.RegistrarMundoCompletado(completado.idMundo);
            ActualizarDefinicionFigura();
        }

        void ActualizarDefinicionFigura()
        {
            float objetivoDefinicion = Mathf.Clamp01(estadoPartida.ContarMundosConAvance() * 0.2f);
            if (estadoPartida.definicionFigura < objetivoDefinicion)
                estadoPartida.definicionFigura = objetivoDefinicion;
            if (figura && figura.Definicion < estadoPartida.definicionFigura)
                figura.Definicion = estadoPartida.definicionFigura;
        }

        void ActualizarPigmentosDeCintas()
        {
            if (!figura) return;

            var colores = new List<Color>(CuerpoDeTinta.CantidadCintas);
            if (mundoActivo != null && mundoActivo.orden == 6)
            {
                if (controladorDeRegreso) return;
                for (int orden = 1; orden <= CuerpoDeTinta.CantidadCintas; orden++)
                {
                    DatosDeMundo dm = BuscarDatosDeMundoPorOrden(orden);
                    if (PaletasDeRegreso.ResolverSignoClave(estadoPartida, orden, dm, out _, out _, out Color[] paleta, out Color mancha))
                        colores.Add(paleta is { Length: > 0 } ? paleta[0] : mancha);
                }
                figura.FijarPigmentosDelBarrio(colores);
                return;
            }

            if (mundoActivo != null && gramatica != null)
            {
                foreach (var par in gramatica.SignosRehechos)
                {
                    if (colores.Count >= CuerpoDeTinta.CantidadCintas) break;
                    if (TryResolverPigmentoDeSigno(mundoActivo, par.Key.Id, par.Value?.Propuesta?.QuienLaUsa?.Id, out Color c))
                        colores.Add(c);
                }
            }

            figura.FijarPigmentosDelBarrio(colores);
        }

        bool TryResolverPigmentoDeSigno(DatosDeMundo mundo, string idSigno, string idPersona, out Color color)
        {
            color = Color.clear;
            SignoGuardado sg = estadoPartida?.BuscarSignoRehecho(mundo ? mundo.idMundo : null, idSigno);
            if (sg != null && (string.IsNullOrEmpty(idPersona) || sg.idPersona == idPersona) &&
                sg.paletaColores is { Length: > 0 } && (sg.paletaColores[0].r + sg.paletaColores[0].g + sg.paletaColores[0].b > 0.01f))
            {
                color = sg.paletaColores[0];
                return true;
            }

            if (mundo)
            {
                DatosDeSigno ds = mundo.BuscarSigno(idSigno);
                UsoDato uso = ds ? ds.BuscarUso(idPersona) : null;
                if (uso != null && uso.paleta is { Length: > 0 })
                {
                    color = uso.paleta[0];
                    return true;
                }
                if (uso != null)
                {
                    color = uso.pigmentoFigura;
                    return true;
                }
            }
            return false;
        }

        DatosDeMundo BuscarDatosDeMundoPorOrden(int orden)
        {
            if (mundos == null) return null;
            for (int i = 0; i < mundos.Length; i++)
                if (mundos[i] && mundos[i].orden == orden)
                    return mundos[i];
            return null;
        }

        void ActualizarSalida(bool inmediato)
        {
            if (gramatica == null) return;
            bool abrir = PuedeAbrirSalida();
            for (int i = 0; i < salidasDelMundo.Count; i++)
            {
                SalidaDeMundo sal = salidasDelMundo[i];
                if (!sal) continue;
                sal.ActualizarProgreso(
                    id => TryObtenerSignoGramatica(id, out Signo s) && gramatica.SignosRehechos.ContainsKey(s),
                    abrir,
                    inmediato);
            }
        }

        void MigrarSalidasHeredadasSiEsNecesario(DatosDeProgreso datos)
        {
            if (datos == null || datos.version >= DatosDeProgreso.VersionActual || mundos == null) return;
            datos.NormalizarListas();

            int mayorOrden = 0;
            for (int i = 0; i < mundos.Length; i++)
            {
                DatosDeMundo dm = mundos[i];
                if (!dm) continue;
                if (string.Equals(datos.mundoActual, dm.idMundo, StringComparison.Ordinal) ||
                    datos.EstaMundoVisitado(dm.idMundo) ||
                    datos.EstaMundoCompletado(dm.idMundo))
                {
                    if (dm.orden > mayorOrden) mayorOrden = dm.orden;
                }
            }

            for (int i = 0; i < mundos.Length; i++)
            {
                DatosDeMundo dm = mundos[i];
                if (!dm || dm.orden >= 6) continue;

                bool clavesHechas = dm.signosClaveRequeridos != null && dm.signosClaveRequeridos.Length > 0;
                if (clavesHechas)
                {
                    for (int k = 0; k < dm.signosClaveRequeridos.Length; k++)
                    {
                        if (!datos.SignoEstaRehecho(dm.idMundo, dm.signosClaveRequeridos[k]))
                        {
                            clavesHechas = false;
                            break;
                        }
                    }
                }

                bool actualAbierta = datos.salidaAbierta && string.Equals(datos.mundoActual, dm.idMundo, StringComparison.Ordinal);
                bool mundoSuperado = dm.orden > 0 && dm.orden < mayorOrden;

                if (datos.EstaMundoCompletado(dm.idMundo) || clavesHechas || actualAbierta || mundoSuperado)
                    datos.RegistrarSalidaHeredada(dm.idMundo);
            }
        }

        void ActualizarCuadroDelJugadorEnOficina()
        {
            CuadroDelJugadorEnVenta visor = FindAnyObjectByType<CuadroDelJugadorEnVenta>();
            if (!visor && mundoActivo && string.Equals(mundoActivo.idMundo, "mundo-4", StringComparison.Ordinal))
            {
                GameObject cuadroGo = GameObject.Find("PrimerCuadroEnVenta");
                if (cuadroGo)
                {
                    visor = cuadroGo.AddComponent<CuadroDelJugadorEnVenta>();
                    Transform lienzo = cuadroGo.transform.Find("LienzoCuadroVenta");
                    visor.Preparar(lienzo ? lienzo.GetComponent<Renderer>() : null,
                        new Vector3(0f, 0.086f, -0.009f), new Vector2(1.344f, 0.756f));
                }
            }
            if (visor) visor.ActualizarDesde(progreso);
        }

        void MoverFiguraA(Vector3 destino, Quaternion? rotacion = null)
        {
            if (!figura) return;
            var cc = figura.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            figura.transform.SetPositionAndRotation(destino, rotacion ?? Quaternion.identity);
            if (cc) cc.enabled = true;
            movimiento?.ReiniciarVelocidadVertical();
            Physics.SyncTransforms();
            if (figura.CuerpoDeTinta) figura.CuerpoDeTinta.Recolocar(limpiarMarcas: true);
            HiloDeTinta hilo = ObtenerHiloFigura();
            if (hilo)
            {
                hilo.AnclaExterna = null;
                hilo.Reiniciar();
            }
            sueloSeguro?.NotificarRecolocacion(destino);
        }

        void NotificarSalidaCruzada(SalidaDeMundo salida)
        {
            bool eraVisitaDePrueba = enVisitaDePrueba;
            bool esSalidaPrincipal = salida == null || !salida.SiempreAbierta;
            if (esSalidaPrincipal && mundoActivo != null && !eraVisitaDePrueba)
                RegistrarMundoCompletadoYDefinicion(mundoActivo);

            // Guarda justo antes del umbral para que cerrar en mitad del cierre de barrio no dispare viaje al continuar.
            Vector3? posSegura = figura && salida ? salida.PosicionAntesDeCruce(figura.transform.position) : (Vector3?)null;
            if (!eraVisitaDePrueba) GuardarProgreso(posSegura);
            AlCompletarMundo?.Invoke();

            int indiceDestino = ResolverIndiceDestino(salida);
            bool puedeViajar = indiceDestino >= 0 && indiceDestino != indiceMundoActivo &&
                PuedeCargarEscena(mundos[indiceDestino].nombreEscena);

            // Al salir de una visita de prueba (p. ej. cruzar "Regreso: Hacia el Mercado" hacia un mundo real visitado),
            // recalcula enVisitaDePrueba según el destino pero no la baja hasta terminar la transición para no contaminar la partida.
            bool destinoEsVisitaDePrueba = eraVisitaDePrueba;
            if (puedeViajar && eraVisitaDePrueba)
            {
                DatosDeMundo destino = mundos[indiceDestino];
                bool existeEnDisco = progreso.IntentarCargar(out DatosDeProgreso enDisco);
                DatosDeProgreso referencia = existeEnDisco ? enDisco : estadoPartida;
                bool destinoVisitado = referencia != null && (
                    referencia.EstaMundoVisitado(destino.idMundo) ||
                    referencia.EstaMundoCompletado(destino.idMundo) ||
                    string.Equals(referencia.mundoActual, destino.idMundo, StringComparison.Ordinal));
                bool inicioReal = !existeEnDisco && destino.orden == 1;
                destinoEsVisitaDePrueba = OpcionesDelJuego.AbrirTodosLosBarrios && !destinoVisitado && !inicioReal;
            }

            bool mostrarCierre = esSalidaPrincipal && cierreDeBarrio && CierreDeBarrio.DebeMostrarAlSalir() &&
                mundoActivo != null && !string.IsNullOrEmpty(CierreDeBarrio.ClaveFraseDeMundo(mundoActivo.idMundo));

            bool saleDeVisita = puedeViajar && eraVisitaDePrueba && !destinoEsVisitaDePrueba;
            bool conservarAnterior = !eraVisitaDePrueba && !destinoEsVisitaDePrueba;
            bool guardarAlLlegar = !eraVisitaDePrueba && !destinoEsVisitaDePrueba;
            bool? enVisitaAlTerminar = saleDeVisita ? false : (bool?)null;

            if (mostrarCierre)
            {
                List<MiniaturaDeLetrero> miniaturas = CierreDeBarrio.RecogerMiniaturas(this, mundoActivo);
                StartCoroutine(CerrarBarrioYTransicionar(
                    mundoActivo.idMundo, miniaturas, indiceDestino,
                    esSalidaPrincipal && !eraVisitaDePrueba, puedeViajar, conservarAnterior, guardarAlLlegar,
                    enVisitaAlTerminar, recargarDiscoAntesDeInicializar: saleDeVisita));
                return;
            }

            if (puedeViajar)
            {
                StartCoroutine(TransicionarAMundo(
                    indiceDestino,
                    porSalidaCompletada: esSalidaPrincipal && !eraVisitaDePrueba,
                    usarPosicionGuardada: false,
                    conservarAnterior: conservarAnterior,
                    guardarAlLlegar: guardarAlLlegar,
                    enVisitaAlTerminar: enVisitaAlTerminar,
                    recargarDiscoAntesDeInicializar: saleDeVisita));
            }
        }

        IEnumerator CerrarBarrioYTransicionar(
            string idMundoCerrado,
            List<MiniaturaDeLetrero> miniaturas,
            int indiceDestino,
            bool porSalidaCompletada,
            bool puedeViajar,
            bool conservarAnterior,
            bool guardarAlLlegar,
            bool? enVisitaAlTerminar = null,
            bool recargarDiscoAntesDeInicializar = false)
        {
            enTransicionInterna = true;
            if (movimiento) movimiento.Bloqueado = true;
            if (camara) camara.BloquearInteraccionExterna = true;

            try
            {
                yield return cierreDeBarrio.MostrarYEsperar(idMundoCerrado, miniaturas);
            }
            finally
            {
                enTransicionInterna = false;
            }

            if (puedeViajar)
            {
                yield return TransicionarAMundo(
                    indiceDestino,
                    porSalidaCompletada: porSalidaCompletada,
                    usarPosicionGuardada: false,
                    conservarAnterior: conservarAnterior,
                    guardarAlLlegar: guardarAlLlegar,
                    enVisitaAlTerminar: enVisitaAlTerminar,
                    recargarDiscoAntesDeInicializar: recargarDiscoAntesDeInicializar);
            }
            else
            {
                if (camara) camara.BloquearInteraccionExterna = false;
                if (movimiento && (!menu || !menu.Abierto)) movimiento.Bloqueado = false;
            }
        }

        int ResolverIndiceDestino(SalidaDeMundo salida)
        {
            if (mundos == null || mundos.Length == 0) return -1;
            if (salida && !string.IsNullOrWhiteSpace(salida.IdMundoDestino))
            {
                int porSalida = BuscarIndiceMundo(salida.IdMundoDestino);
                if (porSalida >= 0) return porSalida;
            }
            if (mundoActivo && !string.IsNullOrWhiteSpace(mundoActivo.nombreSiguienteMundo))
            {
                // Un destino con nombre que aún no existe deja la salida sin viaje; nunca salta a otro mundo.
                return BuscarIndiceMundo(mundoActivo.nombreSiguienteMundo);
            }
            // Solo cae al siguiente en lista si su orden es consecutivo (evita saltar de Mundo 1 a Regreso si faltan 2..5).
            if (indiceMundoActivo + 1 < mundos.Length && mundoActivo && mundos[indiceMundoActivo + 1] &&
                mundos[indiceMundoActivo + 1].orden == mundoActivo.orden + 1)
            {
                return indiceMundoActivo + 1;
            }
            return -1;
        }

        int BuscarIndiceMundo(string idONombre)
        {
            if (mundos == null || string.IsNullOrWhiteSpace(idONombre)) return -1;
            for (int i = 0; i < mundos.Length; i++)
            {
                if (!mundos[i]) continue;
                if (string.Equals(mundos[i].idMundo, idONombre, StringComparison.Ordinal) ||
                    string.Equals(mundos[i].nombreEscena, idONombre, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        static bool PuedeCargarEscena(string nombreEscena) =>
            !string.IsNullOrWhiteSpace(nombreEscena) && Application.CanStreamedLevelBeLoaded(nombreEscena);

        bool ResolverAlternarTrazadoEfectivo() =>
            OpcionesDelJuego.Almacen.ExisteArchivo
                ? OpcionesDelJuego.AlternarTrazado
                : (estadoPartida.alternarTrazado || OpcionesDelJuego.AlternarTrazado);

        void DesconectarSalidas()
        {
            for (int i = 0; i < salidasDelMundo.Count; i++)
                if (salidasDelMundo[i]) salidasDelMundo[i].AlCruzarConSalida -= NotificarSalidaCruzada;
        }
    }
}
