using System;
using PortSemblant.Comun;
using PortSemblant.Continuidad;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Semiotica
{
    /// <summary>
    /// Fase del paso autónomo de la cesta entre las dos manos reales del primer tramo del muelle.
    /// </summary>
    public enum FaseRelevoDeCesta
    {
        Inactivo = 0,
        EnManoOrigen = 1,
        EnPasoHaciaDestino = 2,
        EnManoDestino = 3,
        EnRetornoHaciaOrigen = 4,
    }

    /// <summary>
    /// Componente único que gobierna la <see cref="CestaRemendada"/> en cada instante del relevo.
    /// Garantiza que nunca compiten dos controladores sobre la cesta ni sobre los huesos.
    /// </summary>
    public enum PropietarioCestaRelevo
    {
        Ninguno = 0,
        PresentadorOrigen = 1,
        Relevo = 2,
        PresentadorDestino = 3,
    }

    /// <summary>
    /// Relevo autónomo de la <see cref="CestaRemendada"/> existente entre dos anclas reales de mano en el
    /// Muelle (P1) y en el primer tramo del Regreso (P5, signo <c>mundo-1/seco</c>).
    /// <para>
    /// Delega la lectura y derivación del uso a <see cref="LecturaDeSecado"/> y las posturas con carga
    /// a <see cref="PresentadorCestaSemantica"/> y <see cref="CargaVisualCesta"/>.
    /// Durante el relevo con presentadores conectados, da una pose de espera viva y un paso real hacia el objeto
    /// a la persona que espera antes de recibirlo, sin competir jamás con el presentador activo ni con
    /// <see cref="GestoDelNudo"/> y sin alterar <see cref="CestaRemendada.Estado"/> ni crear mallas propias.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(OrdenDeEjecucion)]
    public sealed class RelevoDeCesta : MonoBehaviour
    {
        public const int OrdenDeEjecucion = 50;
        public const float DuracionComposicionReducida = 2.4f;

        // Tiempos de ciclo en movimiento normal: secado es ágil y alto; desembarco es más lento y pesado;
        // el relevo cotidiano neutro del muelle mantiene un pulso intermedio y sereno.
        const float SecaOrigen = 1.25f;
        const float SecaPaso = 1.35f;
        const float SecaDestino = 1.45f;
        const float SecaRetorno = 1.15f;

        const float PescaOrigen = 1.35f;
        const float PescaPaso = 1.70f;
        const float PescaDestino = 1.55f;
        const float PescaRetorno = 1.30f;

        const float NeutroOrigen = 1.30f;
        const float NeutroPaso = 1.45f;
        const float NeutroDestino = 1.40f;
        const float NeutroRetorno = 1.25f;

        const float SeparacionMinimaEntrePersonas = 1.24f;

        [SerializeField] string idPersona = string.Empty;
        [SerializeField] Transform manoOrigen;
        [SerializeField] Transform manoDestino;
        [SerializeField] CestaRemendada cesta;
        [SerializeField] PresentadorCestaSemantica presentadorOrigen;
        [SerializeField] PresentadorCestaSemantica presentadorDestino;
        [SerializeField] Transform referenciaSuelo;
        [SerializeField] bool ocultarCestaSinSigno = true;
        [SerializeField] bool permitirRelevoNeutroCotidiano;
        [SerializeField] GestoSemanticoCesta gestoEnManos = GestoSemanticoCesta.Cargar;
        [SerializeField] int ladoCestaOrigen = -1;
        [SerializeField] int ladoCestaDestino = 1;
        [SerializeField, Range(0f, 0.65f)] float distanciaPasoAcercamiento = 0.38f;

        UsoDeSecado usoActivo = UsoDeSecado.Ninguno;
        FaseRelevoDeCesta faseActual = FaseRelevoDeCesta.Inactivo;
        PropietarioCestaRelevo propietarioActual = PropietarioCestaRelevo.Ninguno;

        float relojCiclo;
        float relojReducido;
        float relojEspera;
        float progresoPaso;
        int composicionReducidaActual = -1;
        int composicionReducidaFija = -1;
        bool fijadoParaCaptura;
        float progresoCaptura01;
        bool enModoReducido;
        bool cedidoAGestoDelNudo;
        int ciclosCompletados;
        int cambiosDeUso;
        double ultimoCosteMs;

        // Estado observable de espera viva y acercamiento real hacia el objeto antes de recibirlo.
        Transform actorOrigen;
        Transform actorDestino;
        bool basesActoresGuardadas;
        Vector3 posBaseOrigenLocal;
        Quaternion rotBaseOrigenLocal = Quaternion.identity;
        Vector3 posBaseDestinoLocal;
        Quaternion rotBaseDestinoLocal = Quaternion.identity;

        bool enEsperaVivaOrigen;
        bool enEsperaVivaDestino;
        float avanceAcercamientoOrigen;
        float avanceAcercamientoDestino;
        float intensidadPasoOrigen;
        float intensidadPasoDestino;
        float aperturaRecepcionOrigen;
        float aperturaRecepcionDestino;

        // Estado de pausa propagado a los presentadores para congelar y reanudar sin pisar su estado previo.
        bool pausaPropagadaAPresentadores;
        bool pausaPreviaOrigen;
        bool pausaPreviaDestino;

        // Caché perezosa para respetar MenuDePartida sin acoplarse a GestorDeMundo.
        MenuDePartida menuCacheado;
        bool menuBuscado;
        float relojComprobarGesto;

        /// <summary>Pausa explícita del relevo (congela reloj, fase, trayectoria, acercamiento y presentador activo).</summary>
        public bool Pausado { get; set; }

        /// <summary>Condición opcional de pausa externa.</summary>
        public Func<bool> CondicionPausa { get; set; }

        /// <summary>Si es cierto, también congela el relevo cuando <see cref="MenuDePartida"/> está abierto.</summary>
        public bool RespetarMenuDePartida { get; set; } = true;

        /// <summary>
        /// Cuando es cierto (Muelle P1), la ausencia de decisión guardada ejecuta un relevo cotidiano neutro
        /// con la cesta vacía y sin anticipar ninguno de los dos usos. En Regreso (P5) permanece falso.
        /// </summary>
        public bool PermitirRelevoNeutroCotidiano
        {
            get => permitirRelevoNeutroCotidiano;
            set
            {
                if (permitirRelevoNeutroCotidiano == value) return;
                permitirRelevoNeutroCotidiano = value;
                AplicarUsoInterno(usoActivo, reiniciarCiclo: false, forzarReaplicar: true);
            }
        }

        /// <summary>Distancia máxima (en metros) que avanza la segunda persona hacia el objeto antes de recibirlo.</summary>
        public float DistanciaPasoAcercamiento
        {
            get => distanciaPasoAcercamiento;
            set => distanciaPasoAcercamiento = Mathf.Clamp(value, 0f, 0.65f);
        }

        public string IdPersonaAplicado => idPersona;
        public UsoDeSecado UsoActivo => usoActivo;
        public CargaSemanticaCesta CargaActiva => ReglasSemanticaCesta.DesdeUsoDeSecado(usoActivo);
        public bool TieneReferenciasValidas => cesta != null && manoOrigen != null && manoDestino != null;
        public bool EsRelevoNeutroCotidiano => permitirRelevoNeutroCotidiano && usoActivo == UsoDeSecado.Ninguno && TieneReferenciasValidas;
        public bool Activo => (usoActivo != UsoDeSecado.Ninguno || permitirRelevoNeutroCotidiano) && TieneReferenciasValidas;
        public FaseRelevoDeCesta FaseActual => faseActual;
        public PropietarioCestaRelevo PropietarioActual => propietarioActual;
        public float DuracionCicloActual => DuracionTotal(usoActivo, permitirRelevoNeutroCotidiano);
        public float ProgresoCiclo => DuracionCicloActual > 0.001f ? Mathf.Clamp01(relojCiclo / DuracionCicloActual) : 0f;
        public float ProgresoPaso => progresoPaso;
        public bool EnModoReducido => enModoReducido;
        public int ComposicionReducidaActual => composicionReducidaActual;
        public bool CedidoAGestoDelNudo => cedidoAGestoDelNudo;
        public int CiclosCompletados => ciclosCompletados;
        public int CambiosDeUso => cambiosDeUso;
        public double UltimoCosteMs => ultimoCosteMs;
        public Transform ManoOrigen => manoOrigen;
        public Transform ManoDestino => manoDestino;
        public CestaRemendada Cesta => cesta;
        public PresentadorCestaSemantica PresentadorOrigen => presentadorOrigen;
        public PresentadorCestaSemantica PresentadorDestino => presentadorDestino;
        public PresentadorCestaSemantica PresentadorActivo => propietarioActual switch
        {
            PropietarioCestaRelevo.PresentadorOrigen => presentadorOrigen,
            PropietarioCestaRelevo.PresentadorDestino => presentadorDestino,
            _ => null,
        };
        public CargaVisualCesta VisualCarga => cesta ? cesta.GetComponent<CargaVisualCesta>() : null;
        public Transform ReferenciaSuelo => referenciaSuelo;
        public bool OcultarCestaSinSigno => ocultarCestaSinSigno;
        public GestoSemanticoCesta GestoEnManos => gestoEnManos;
        public bool EnEsperaVivaOrigen => enEsperaVivaOrigen;
        public bool EnEsperaVivaDestino => enEsperaVivaDestino;
        public float AvanceAcercamientoOrigen => avanceAcercamientoOrigen;
        public float AvanceAcercamientoDestino => avanceAcercamientoDestino;
        public Transform ActorOrigen => actorOrigen;
        public Transform ActorDestino => actorDestino;
        public Vector3 PosicionBaseOrigenMundo => ResolverPosicionMundoDesdeBase(actorOrigen, posBaseOrigenLocal);
        public Vector3 PosicionBaseDestinoMundo => ResolverPosicionMundoDesdeBase(actorDestino, posBaseDestinoLocal);
        public float DistanciaDesplazamientoDestino =>
            actorDestino && basesActoresGuardadas ? Vector3.Distance(actorDestino.position, PosicionBaseDestinoMundo) : 0f;
        public float DistanciaDesplazamientoOrigen =>
            actorOrigen && basesActoresGuardadas ? Vector3.Distance(actorOrigen.position, PosicionBaseOrigenMundo) : 0f;

        public bool EstaPausado =>
            Pausado
            || Time.timeScale <= 0.0001f
            || (CondicionPausa != null && CondicionPausa())
            || (RespetarMenuDePartida && MenuAbiertoEnEscena());

        /// <summary>Distancia real en mundo entre el punto de agarre de la cesta y <see cref="ManoOrigen"/>.</summary>
        public float DistanciaAgarreAManoOrigen =>
            TieneReferenciasValidas ? Vector3.Distance(ObtenerAgarreMundoActual(), manoOrigen.position) : float.PositiveInfinity;

        /// <summary>Distancia real en mundo entre el punto de agarre de la cesta y <see cref="ManoDestino"/>.</summary>
        public float DistanciaAgarreAManoDestino =>
            TieneReferenciasValidas ? Vector3.Distance(ObtenerAgarreMundoActual(), manoDestino.position) : float.PositiveInfinity;

        /// <summary>
        /// Enlaza anclas reales de mano, la <see cref="CestaRemendada"/> existente, los presentadores opcionales
        /// y el <paramref name="idPersonaElegida"/> consultado por integración en <c>mundo-1/seco</c>.
        /// </summary>
        public bool Configurar(
            string idPersonaElegida,
            Transform anclaManoOrigen,
            Transform anclaManoDestino,
            CestaRemendada instanciaCesta,
            PresentadorCestaSemantica presOrigen = null,
            PresentadorCestaSemantica presDestino = null,
            bool ocultarSinSigno = true,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            int ladoOrigen = -1,
            int ladoDestino = 1)
        {
            return Configurar(
                LecturaDeSecado.DesdePersona(idPersonaElegida),
                anclaManoOrigen,
                anclaManoDestino,
                instanciaCesta,
                presOrigen,
                presDestino,
                ocultarSinSigno,
                gesto,
                ladoOrigen,
                ladoDestino);
        }

        /// <summary>
        /// Enlaza el relevo a partir de un <see cref="UsoDeSecado"/> ya resuelto por <see cref="LecturaDeSecado"/>.
        /// </summary>
        public bool Configurar(
            UsoDeSecado uso,
            Transform anclaManoOrigen,
            Transform anclaManoDestino,
            CestaRemendada instanciaCesta,
            PresentadorCestaSemantica presOrigen = null,
            PresentadorCestaSemantica presDestino = null,
            bool ocultarSinSigno = true,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            int ladoOrigen = -1,
            int ladoDestino = 1)
        {
            bool cambiaronPresentadores = presentadorOrigen != presOrigen || presentadorDestino != presDestino;
            if (cambiaronPresentadores)
            {
                RestaurarTransformActoresABase();
                LiberarControlDePresentadores();
                basesActoresGuardadas = false;
            }

            manoOrigen = anclaManoOrigen;
            manoDestino = anclaManoDestino;
            cesta = instanciaCesta;
            presentadorOrigen = presOrigen;
            presentadorDestino = presDestino;
            ocultarCestaSinSigno = ocultarSinSigno;
            gestoEnManos = gesto == GestoSemanticoCesta.Ninguno ? GestoSemanticoCesta.Cargar : gesto;
            ladoCestaOrigen = ladoOrigen >= 0 ? 1 : -1;
            ladoCestaDestino = ladoDestino >= 0 ? 1 : -1;

            CapturarBasesDeActoresSiFaltan();

            if (cesta)
                OrigenEstable.Fijar(cesta.gameObject);

            return AplicarUsoInterno(uso, reiniciarCiclo: false, forzarReaplicar: true);
        }

        /// <summary>
        /// Reenlaza el uso mediante <see cref="LecturaDeSecado.DesdePersona"/>.
        /// Repetir el mismo uso sin <paramref name="reiniciarCiclo"/> es inocuo y conserva el avance actual.
        /// </summary>
        public bool AplicarUso(string idPersonaElegida, bool reiniciarCiclo = false) =>
            AplicarUsoInterno(LecturaDeSecado.DesdePersona(idPersonaElegida), reiniciarCiclo, forzarReaplicar: false);

        /// <summary>
        /// Reenlaza el uso a partir de <see cref="UsoDeSecado"/>. Repetir el mismo uso es inocuo.
        /// </summary>
        public bool AplicarUso(UsoDeSecado nuevoUso, bool reiniciarCiclo = false) =>
            AplicarUsoInterno(nuevoUso, reiniciarCiclo, forzarReaplicar: false);

        /// <summary>
        /// Consulta la partida en modo solo lectura mediante <see cref="LecturaDeSecado.DesdePartida"/> y aplica el uso.
        /// </summary>
        public bool AplicarDesdePartida(DatosDeProgreso partida, bool reiniciarCiclo = false) =>
            AplicarUsoInterno(LecturaDeSecado.DesdePartida(partida), reiniciarCiclo, forzarReaplicar: false);

        /// <summary>
        /// Restaura de forma idempotente el estado del relevo tras cargar partida o volver al muelle,
        /// sin duplicar objetos, sin alterar <see cref="CestaRemendada.Estado"/> y sin atribuir nada si falta el signo.
        /// </summary>
        public bool RestaurarAlCargar(
            string idPersonaElegida,
            Transform anclaManoOrigen = null,
            Transform anclaManoDestino = null,
            CestaRemendada instanciaCesta = null,
            PresentadorCestaSemantica presOrigen = null,
            PresentadorCestaSemantica presDestino = null)
        {
            return RestaurarAlCargar(
                LecturaDeSecado.DesdePersona(idPersonaElegida),
                anclaManoOrigen,
                anclaManoDestino,
                instanciaCesta,
                presOrigen,
                presDestino);
        }

        /// <summary>Variante tipada de <see cref="RestaurarAlCargar(string, Transform, Transform, CestaRemendada, PresentadorCestaSemantica, PresentadorCestaSemantica)"/>.</summary>
        public bool RestaurarAlCargar(
            UsoDeSecado uso,
            Transform anclaManoOrigen = null,
            Transform anclaManoDestino = null,
            CestaRemendada instanciaCesta = null,
            PresentadorCestaSemantica presOrigen = null,
            PresentadorCestaSemantica presDestino = null)
        {
            if (anclaManoOrigen) manoOrigen = anclaManoOrigen;
            if (anclaManoDestino) manoDestino = anclaManoDestino;
            if (instanciaCesta)
            {
                cesta = instanciaCesta;
                OrigenEstable.Fijar(cesta.gameObject);
            }
            if (presOrigen && presOrigen != presentadorOrigen)
            {
                RestaurarTransformActoresABase();
                if (presentadorOrigen) presentadorOrigen.CederControlTemporal(this, activo: false, inmediato: true);
                presentadorOrigen = presOrigen;
                basesActoresGuardadas = false;
            }
            if (presDestino && presDestino != presentadorDestino)
            {
                RestaurarTransformActoresABase();
                if (presentadorDestino) presentadorDestino.CederControlTemporal(this, activo: false, inmediato: true);
                presentadorDestino = presDestino;
                basesActoresGuardadas = false;
            }

            CapturarBasesDeActoresSiFaltan();

            if (uso != usoActivo)
            {
                relojCiclo = 0f;
                relojReducido = 0f;
                composicionReducidaActual = (uso == UsoDeSecado.Ninguno && !permitirRelevoNeutroCotidiano) ? -1 : 0;
            }

            return AplicarUsoInterno(uso, reiniciarCiclo: false, forzarReaplicar: true);
        }

        /// <summary>Restaura el relevo directamente desde <see cref="LecturaDeSecado.DesdePartida"/> en modo solo lectura.</summary>
        public bool RestaurarDesdePartida(
            DatosDeProgreso partida,
            Transform anclaManoOrigen = null,
            Transform anclaManoDestino = null,
            CestaRemendada instanciaCesta = null,
            PresentadorCestaSemantica presOrigen = null,
            PresentadorCestaSemantica presDestino = null) =>
            RestaurarAlCargar(
                LecturaDeSecado.DesdePartida(partida),
                anclaManoOrigen,
                anclaManoDestino,
                instanciaCesta,
                presOrigen,
                presDestino);

        /// <summary>Deja el relevo en estado neutro cuando falta el signo <c>mundo-1/seco</c>.</summary>
        public void LimpiarSinSigno() => AplicarUsoInterno(UsoDeSecado.Ninguno, reiniciarCiclo: false, forzarReaplicar: true);

        /// <summary>Fija una referencia opcional para la cota del suelo donde apoya el cerco húmedo.</summary>
        public void FijarReferenciaSuelo(Transform suelo)
        {
            referenciaSuelo = suelo;
            if (Activo && propietarioActual == PropietarioCestaRelevo.Relevo)
                ActualizarCercoSiAplica();
        }

        /// <summary>Fija la composición reducida activa (0 = mano origen, 1 = mano destino) para inspección o capturas.</summary>
        public void FijarComposicionReducida(int indice)
        {
            composicionReducidaFija = Mathf.Clamp(indice, 0, 1);
            relojReducido = 0f;
            if (Activo)
            {
                composicionReducidaActual = composicionReducidaFija;
                AplicarEstadoActual();
            }
        }

        /// <summary>Libera la composición reducida fijada para que vuelva a alternar de forma autónoma.</summary>
        public void LiberarComposicionReducidaFija() => composicionReducidaFija = -1;

        /// <summary>Congela el relevo en un instante concreto del ciclo (0..1) para pruebas o capturas limpias.</summary>
        public void FijarInstanteParaCaptura(float progresoNormalizado)
        {
            fijadoParaCaptura = true;
            progresoCaptura01 = Mathf.Repeat(progresoNormalizado, 1f);
            relojCiclo = progresoCaptura01 * DuracionCicloActual;
            AplicarEstadoActual();
        }

        /// <summary>Libera el instante fijo de captura.</summary>
        public void LiberarCaptura() => fijadoParaCaptura = false;

        /// <summary>Pausa o reanuda explícitamente el relevo y su presentador activo.</summary>
        public void FijarPausa(bool pausado)
        {
            Pausado = pausado;
            SincronizarPausaEnPresentadores(EstaPausado);
        }

        void Awake()
        {
            CapturarBasesDeActoresSiFaltan();
            if (TieneReferenciasValidas || !string.IsNullOrWhiteSpace(idPersona))
                AplicarUsoInterno(LecturaDeSecado.DesdePersona(idPersona), reiniciarCiclo: false, forzarReaplicar: true);
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            OpcionesDelJuego.AlCambiar += AlCambiarOpciones;
            if (Activo)
                AplicarEstadoActual();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            SincronizarPausaEnPresentadores(false);
            RestaurarTransformActoresABase();
            LiberarControlDePresentadores();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            SincronizarPausaEnPresentadores(false);
            RestaurarTransformActoresABase();
            LiberarControlDePresentadores();
        }

        void LateUpdate()
        {
            if (!Application.isPlaying && !fijadoParaCaptura) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Avanzar(Mathf.Min(Time.deltaTime, 0.1f));
            ultimoCosteMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        }

        /// <summary>
        /// Avanza un paso determinista de trayectoria, espera viva y acercamiento respetando pausa,
        /// movimiento reducido y cesión de control. Nunca modifica <see cref="CestaRemendada.Estado"/>;
        /// sin presentadores conectados jamás altera ningún hueso.
        /// </summary>
        public void Avanzar(float dt)
        {
            if (!Activo)
            {
                faseActual = FaseRelevoDeCesta.Inactivo;
                propietarioActual = PropietarioCestaRelevo.Ninguno;
                composicionReducidaActual = -1;
                progresoPaso = 0f;
                enEsperaVivaOrigen = false;
                enEsperaVivaDestino = false;
                avanceAcercamientoOrigen = 0f;
                avanceAcercamientoDestino = 0f;
                SincronizarPausaEnPresentadores(false);
                return;
            }

            enModoReducido = OpcionesDelJuego.ReducirMovimiento;

            if (fijadoParaCaptura)
            {
                SincronizarPausaEnPresentadores(false);
                relojCiclo = progresoCaptura01 * DuracionCicloActual;
                AplicarEstadoActual();
                return;
            }

            bool pausado = EstaPausado;
            SincronizarPausaEnPresentadores(pausado);
            if (pausado)
            {
                // Sostiene la pose congelada en espera viva para que ComportamientoPersonaje (orden 5) no la sobreescriba.
                SostenerPosturaEnPausaSiCorresponde();
                return;
            }

            // Si no hay presentador gestionando el paso y un GestoDelNudo externo reclama la misma cesta, cede sin competir.
            if (propietarioActual == PropietarioCestaRelevo.Relevo && ComprobarCesionAGestoDelNudo(dt))
                return;

            float paso = Mathf.Max(0f, dt);

            if (enModoReducido)
            {
                if (composicionReducidaFija >= 0)
                {
                    composicionReducidaActual = composicionReducidaFija;
                }
                else
                {
                    if (composicionReducidaActual < 0)
                        composicionReducidaActual = 0;

                    relojReducido += paso;
                    if (relojReducido >= DuracionComposicionReducida)
                    {
                        relojReducido -= DuracionComposicionReducida;
                        if (composicionReducidaActual == 0)
                        {
                            composicionReducidaActual = 1;
                        }
                        else
                        {
                            composicionReducidaActual = 0;
                            ciclosCompletados++;
                        }
                    }
                }

                AplicarEstadoActual();
                return;
            }

            relojEspera += paso;

            float duracion = DuracionCicloActual;
            if (duracion > 0.001f)
            {
                relojCiclo += paso;
                while (relojCiclo >= duracion)
                {
                    relojCiclo -= duracion;
                    ciclosCompletados++;
                }
            }

            AplicarEstadoActual();
        }

        bool AplicarUsoInterno(UsoDeSecado nuevoUso, bool reiniciarCiclo, bool forzarReaplicar)
        {
            string idNormalizado = nuevoUso switch
            {
                UsoDeSecado.QuienSeca => LecturaDeSecado.IdPersonaQuienSeca,
                UsoDeSecado.QuienPesca => LecturaDeSecado.IdPersonaQuienPesca,
                _ => string.Empty,
            };

            bool cambioReal = nuevoUso != usoActivo;
            usoActivo = nuevoUso;
            idPersona = idNormalizado;

            if (cambioReal)
                cambiosDeUso++;

            if (usoActivo == UsoDeSecado.Ninguno && !permitirRelevoNeutroCotidiano)
            {
                AplicarEstadoNeutroSinSigno();
                return false;
            }

            if (!TieneReferenciasValidas)
            {
                faseActual = FaseRelevoDeCesta.Inactivo;
                propietarioActual = PropietarioCestaRelevo.Ninguno;
                composicionReducidaActual = -1;
                progresoPaso = 0f;
                return false;
            }

            if (cambioReal || reiniciarCiclo)
            {
                relojCiclo = 0f;
                relojReducido = 0f;
                progresoPaso = 0f;
                composicionReducidaActual = composicionReducidaFija >= 0 ? composicionReducidaFija : 0;
            }
            else if (composicionReducidaActual < 0)
            {
                composicionReducidaActual = composicionReducidaFija >= 0 ? composicionReducidaFija : 0;
            }

            if (cambioReal || forzarReaplicar)
            {
                if (EsRelevoNeutroCotidiano)
                    PrepararModoNeutroCotidiano();
                else
                    SincronizarContenidoEnPresentadoresYCarga();
            }

            enModoReducido = OpcionesDelJuego.ReducirMovimiento;
            AplicarEstadoActual();
            return true;
        }

        void AplicarEstadoNeutroSinSigno()
        {
            faseActual = FaseRelevoDeCesta.Inactivo;
            propietarioActual = PropietarioCestaRelevo.Ninguno;
            composicionReducidaActual = -1;
            progresoPaso = 0f;
            relojCiclo = 0f;
            relojReducido = 0f;
            cedidoAGestoDelNudo = false;
            enEsperaVivaOrigen = false;
            enEsperaVivaDestino = false;
            avanceAcercamientoOrigen = 0f;
            avanceAcercamientoDestino = 0f;
            intensidadPasoOrigen = 0f;
            intensidadPasoDestino = 0f;
            aperturaRecepcionOrigen = 0f;
            aperturaRecepcionDestino = 0f;

            SincronizarPausaEnPresentadores(false);
            RestaurarTransformActoresABase();

            if (presentadorOrigen)
            {
                presentadorOrigen.CederControlTemporal(this, activo: false, inmediato: true);
                presentadorOrigen.RestaurarPresentacionPrevia(inmediato: true);
            }
            if (presentadorDestino)
            {
                presentadorDestino.CederControlTemporal(this, activo: false, inmediato: true);
                presentadorDestino.RestaurarPresentacionPrevia(inmediato: true);
            }

            if (!cesta) return;

            CargaVisualCesta visualExistente = cesta.GetComponent<CargaVisualCesta>();
            if (visualExistente)
                visualExistente.AplicarCarga(CargaSemanticaCesta.Ninguna, mostrarCerco: false);

            if (!ComprobarCesionAGestoDelNudo(0f, forzar: true))
            {
                cesta.AplicarTiron(0f);
                if (ocultarCestaSinSigno && cesta.gameObject.activeSelf)
                    cesta.gameObject.SetActive(false);
            }
        }

        void PrepararModoNeutroCotidiano()
        {
            if (presentadorOrigen)
            {
                presentadorOrigen.CederControlTemporal(this, activo: false, inmediato: true);
                presentadorOrigen.RestaurarPresentacionPrevia(inmediato: true);
            }
            if (presentadorDestino)
            {
                presentadorDestino.CederControlTemporal(this, activo: false, inmediato: true);
                presentadorDestino.RestaurarPresentacionPrevia(inmediato: true);
            }

            if (!cesta) return;
            if (!cesta.gameObject.activeSelf)
                cesta.gameObject.SetActive(true);
            cesta.AplicarTiron(0f);

            CargaVisualCesta visualExistente = cesta.GetComponent<CargaVisualCesta>();
            if (visualExistente)
                visualExistente.AplicarCarga(CargaSemanticaCesta.Ninguna, mostrarCerco: false);
        }

        void SincronizarContenidoEnPresentadoresYCarga()
        {
            if (!cesta) return;
            if (!cesta.gameObject.activeSelf)
                cesta.gameObject.SetActive(true);

            // Cede ambos primero para confirmar sin que compitan por el Transform de la cesta.
            if (presentadorOrigen)
                presentadorOrigen.CederControlTemporal(this, activo: true, conservarContenidoVisible: true);
            if (presentadorDestino)
                presentadorDestino.CederControlTemporal(this, activo: true, conservarContenidoVisible: true);

            Transform objParaOrigen = presentadorDestino ? presentadorDestino.RaizEsqueleto : manoDestino;
            Transform objParaDestino = presentadorOrigen ? presentadorOrigen.RaizEsqueleto : manoOrigen;

            if (presentadorOrigen)
                presentadorOrigen.Confirmar(usoActivo, gestoEnManos, objParaOrigen, inmediato: true, ladoCesta: ladoCestaOrigen);
            if (presentadorDestino)
                presentadorDestino.Confirmar(usoActivo, gestoEnManos, objParaDestino, inmediato: true, ladoCesta: ladoCestaDestino);

            // Si no hay presentadores conectados, aplica directamente CargaVisualCesta.
            if (!presentadorOrigen && !presentadorDestino)
            {
                CargaSemanticaCesta carga = ReglasSemanticaCesta.DesdeUsoDeSecado(usoActivo);
                CargaVisualCesta visual = CargaVisualCesta.AsegurarEn(cesta);
                visual.AplicarCarga(carga, mostrarCerco: carga == CargaSemanticaCesta.CestaMojadaDesembarco);
            }
        }

        void AplicarEstadoActual()
        {
            if (!Activo) return;

            enModoReducido = OpcionesDelJuego.ReducirMovimiento;

            float tPaso;
            float alturaArco;
            float inclinacionExtra;

            if (enModoReducido)
            {
                int comp = composicionReducidaFija >= 0
                    ? composicionReducidaFija
                    : Mathf.Clamp(composicionReducidaActual, 0, 1);
                composicionReducidaActual = comp;
                tPaso = comp == 0 ? 0f : 1f;
                faseActual = comp == 0 ? FaseRelevoDeCesta.EnManoOrigen : FaseRelevoDeCesta.EnManoDestino;
                progresoPaso = tPaso;
                alturaArco = 0f;
                inclinacionExtra = 0f;

                // Composiciones fijas y claras: en 0 la persona destino ya inició su acercamiento hacia el objeto;
                // en 1 la persona destino está en el punto de recepción sosteniendo la cesta mientras origen espera viva.
                avanceAcercamientoOrigen = 0f;
                avanceAcercamientoDestino = comp == 0 ? 0.52f : 1f;
                intensidadPasoOrigen = 0f;
                intensidadPasoDestino = 0f;
                aperturaRecepcionOrigen = comp == 1 ? 0.30f : 0f;
                aperturaRecepcionDestino = comp == 0 ? 0.62f : 0f;
            }
            else
            {
                EvaluarCicloNormal(
                    out faseActual,
                    out tPaso,
                    out alturaArco,
                    out inclinacionExtra,
                    out avanceAcercamientoOrigen,
                    out avanceAcercamientoDestino,
                    out intensidadPasoOrigen,
                    out intensidadPasoDestino,
                    out aperturaRecepcionOrigen,
                    out aperturaRecepcionDestino);
                progresoPaso = tPaso;
                composicionReducidaActual = tPaso >= 0.5f ? 1 : 0;
            }

            // 1. Actualiza el paso real hacia el objeto ANTES de reactivar al presentador receptor para cero desfase.
            AplicarAcercamientoActores();

            // 2. Asigna propietario único de la cesta para esta fase.
            PropietarioCestaRelevo nuevoPropietario = ResolverPropietarioParaFase(faseActual);
            AplicarPropietarioUnico(nuevoPropietario);

            // 3. Aplica pose de espera viva y acercamiento a cualquier persona cuyo presentador NO gobierne este fotograma.
            AplicarPosturasDeEsperaYAcercamiento(enModoReducido ? 0f : relojEspera);

            // 4. Solo RelevoDeCesta mueve la cesta cuando es su propietario exclusivo; los presentadores son dueños en las manos.
            if (propietarioActual != PropietarioCestaRelevo.Relevo)
            {
                cedidoAGestoDelNudo = false;
                return;
            }

            if (ComprobarCesionAGestoDelNudo(0f, forzar: true))
                return;

            PosicionarCestaEnTrayectoria(tPaso, alturaArco, inclinacionExtra);
        }

        PropietarioCestaRelevo ResolverPropietarioParaFase(FaseRelevoDeCesta fase)
        {
            if (EsRelevoNeutroCotidiano)
                return PropietarioCestaRelevo.Relevo;
            if (fase == FaseRelevoDeCesta.EnManoOrigen && presentadorOrigen)
                return PropietarioCestaRelevo.PresentadorOrigen;
            if (fase == FaseRelevoDeCesta.EnManoDestino && presentadorDestino)
                return PropietarioCestaRelevo.PresentadorDestino;
            return PropietarioCestaRelevo.Relevo;
        }

        void AplicarPropietarioUnico(PropietarioCestaRelevo nuevoPropietario)
        {
            propietarioActual = nuevoPropietario;

            if (EsRelevoNeutroCotidiano)
            {
                if (presentadorOrigen && presentadorOrigen.ControlCedidoTemporalmente)
                    presentadorOrigen.CederControlTemporal(this, activo: false, inmediato: true);
                if (presentadorDestino && presentadorDestino.ControlCedidoTemporalmente)
                    presentadorDestino.CederControlTemporal(this, activo: false, inmediato: true);
                return;
            }

            switch (nuevoPropietario)
            {
                case PropietarioCestaRelevo.PresentadorOrigen:
                    if (presentadorDestino)
                        presentadorDestino.CederControlTemporal(this, activo: true, conservarContenidoVisible: true);
                    if (presentadorOrigen)
                        presentadorOrigen.CederControlTemporal(this, activo: false, inmediato: true);
                    break;

                case PropietarioCestaRelevo.PresentadorDestino:
                    if (presentadorOrigen)
                        presentadorOrigen.CederControlTemporal(this, activo: true, conservarContenidoVisible: true);
                    if (presentadorDestino)
                        presentadorDestino.CederControlTemporal(this, activo: false, inmediato: true);
                    break;

                case PropietarioCestaRelevo.Relevo:
                    if (presentadorOrigen)
                        presentadorOrigen.CederControlTemporal(this, activo: true, conservarContenidoVisible: true);
                    if (presentadorDestino)
                        presentadorDestino.CederControlTemporal(this, activo: true, conservarContenidoVisible: true);
                    break;

                default:
                    LiberarControlDePresentadores();
                    break;
            }
        }

        // ---- Espera viva, paso hacia el objeto y retención neutra cotidiana ----

        bool TieneControlDeActores => presentadorOrigen != null || presentadorDestino != null;

        void CapturarBasesDeActoresSiFaltan()
        {
            actorOrigen = ResolverTransformActor(presentadorOrigen);
            actorDestino = ResolverTransformActor(presentadorDestino);

            if (!actorOrigen && !actorDestino)
            {
                basesActoresGuardadas = false;
                return;
            }

            if (basesActoresGuardadas) return;
            basesActoresGuardadas = true;

            if (actorOrigen)
            {
                posBaseOrigenLocal = actorOrigen.localPosition;
                rotBaseOrigenLocal = actorOrigen.localRotation;
            }
            if (actorDestino)
            {
                posBaseDestinoLocal = actorDestino.localPosition;
                rotBaseDestinoLocal = actorDestino.localRotation;
            }
        }

        static Transform ResolverTransformActor(PresentadorCestaSemantica pres)
        {
            if (!pres) return null;
            Transform cuerpo = pres.RaizEsqueleto;
            if (!cuerpo) return null;
            if (cuerpo.parent && cuerpo.parent.GetComponent<HabitanteEnEscena>())
                return cuerpo.parent;
            return cuerpo;
        }

        Vector3 ResolverPosicionMundoDesdeBase(Transform actor, Vector3 posBaseLocal)
        {
            if (!actor) return Vector3.zero;
            return actor.parent ? actor.parent.TransformPoint(posBaseLocal) : posBaseLocal;
        }

        Quaternion ResolverRotacionMundoDesdeBase(Transform actor, Quaternion rotBaseLocal)
        {
            if (!actor) return Quaternion.identity;
            return actor.parent ? actor.parent.rotation * rotBaseLocal : rotBaseLocal;
        }

        void RestaurarTransformActoresABase()
        {
            if (!basesActoresGuardadas) return;
            if (actorOrigen)
                actorOrigen.SetLocalPositionAndRotation(posBaseOrigenLocal, rotBaseOrigenLocal);
            if (actorDestino)
                actorDestino.SetLocalPositionAndRotation(posBaseDestinoLocal, rotBaseDestinoLocal);
        }

        void AplicarAcercamientoActores()
        {
            if (!TieneControlDeActores || !basesActoresGuardadas) return;
            if (!actorOrigen || !actorDestino) return;

            Vector3 baseOrigW = ResolverPosicionMundoDesdeBase(actorOrigen, posBaseOrigenLocal);
            Vector3 baseDestW = ResolverPosicionMundoDesdeBase(actorDestino, posBaseDestinoLocal);
            Quaternion rotBaseOrigW = ResolverRotacionMundoDesdeBase(actorOrigen, rotBaseOrigenLocal);
            Quaternion rotBaseDestW = ResolverRotacionMundoDesdeBase(actorDestino, rotBaseDestinoLocal);

            Vector3 entre = baseDestW - baseOrigW;
            entre.y = 0f;
            float distBase = entre.magnitude;
            if (distBase < 0.25f) return;

            Vector3 dirOrigADest = entre / distBase;
            float margenDisponible = Mathf.Max(0f, distBase - SeparacionMinimaEntrePersonas);
            float pasoDestinoMax = Mathf.Min(distanciaPasoAcercamiento, margenDisponible);
            float pasoOrigenMax = Mathf.Min(distanciaPasoAcercamiento * 0.45f, Mathf.Max(0f, margenDisponible - pasoDestinoMax * 0.5f));

            Vector3 posOrigW = baseOrigW + dirOrigADest * (pasoOrigenMax * Mathf.Clamp01(avanceAcercamientoOrigen));
            Vector3 posDestW = baseDestW - dirOrigADest * (pasoDestinoMax * Mathf.Clamp01(avanceAcercamientoDestino));

            // Al acercarse a recibir, gira suavemente hacia el objeto sin cerrar del todo el tres cuartos hacia la cámara.
            Quaternion haciaDest = Quaternion.LookRotation(dirOrigADest, Vector3.up);
            Quaternion haciaOrig = Quaternion.LookRotation(-dirOrigADest, Vector3.up);

            Quaternion rotOrigW = Quaternion.Slerp(rotBaseOrigW, haciaDest, Mathf.Clamp01(avanceAcercamientoOrigen) * 0.22f);
            Quaternion rotDestW = Quaternion.Slerp(rotBaseDestW, haciaOrig, Mathf.Clamp01(avanceAcercamientoDestino) * 0.30f);

            actorOrigen.SetPositionAndRotation(posOrigW, rotOrigW);
            actorDestino.SetPositionAndRotation(posDestW, rotDestW);
        }

        void SostenerPosturaEnPausaSiCorresponde()
        {
            if (!TieneControlDeActores || !Activo) return;
            AplicarPosturasDeEsperaYAcercamiento(enModoReducido ? 0f : relojEspera);
        }

        void AplicarPosturasDeEsperaYAcercamiento(float tiempoEspera)
        {
            enEsperaVivaOrigen = false;
            enEsperaVivaDestino = false;

            if (!TieneControlDeActores) return;

            bool origenGobernadoPorPresentador = propietarioActual == PropietarioCestaRelevo.PresentadorOrigen;
            bool destinoGobernadoPorPresentador = propietarioActual == PropietarioCestaRelevo.PresentadorDestino;

            Vector3 focoParaOrigen = cesta && cesta.gameObject.activeInHierarchy
                ? cesta.transform.position + Vector3.up * 0.35f
                : (manoDestino ? manoDestino.position : (actorDestino ? actorDestino.position + Vector3.up * 1.1f : Vector3.zero));
            Vector3 focoParaDestino = cesta && cesta.gameObject.activeInHierarchy
                ? cesta.transform.position + Vector3.up * 0.35f
                : (manoOrigen ? manoOrigen.position : (actorOrigen ? actorOrigen.position + Vector3.up * 1.1f : Vector3.zero));

            if (EsRelevoNeutroCotidiano)
            {
                if (faseActual == FaseRelevoDeCesta.EnManoOrigen)
                {
                    if (presentadorOrigen)
                        AplicarPoseSostenerNeutro(presentadorOrigen, ladoCestaOrigen, focoParaOrigen, tiempoEspera, fasePaso: 0f);
                    if (presentadorDestino)
                    {
                        AplicarPoseEsperaViva(
                            presentadorDestino, ladoCestaDestino, focoParaDestino, tiempoEspera + 1.15f,
                            avanceAcercamientoDestino, intensidadPasoDestino, aperturaRecepcionDestino);
                        enEsperaVivaDestino = true;
                    }
                    return;
                }

                if (faseActual == FaseRelevoDeCesta.EnManoDestino)
                {
                    if (presentadorDestino)
                        AplicarPoseSostenerNeutro(presentadorDestino, ladoCestaDestino, focoParaDestino, tiempoEspera + 0.6f, fasePaso: 0f);
                    if (presentadorOrigen)
                    {
                        AplicarPoseEsperaViva(
                            presentadorOrigen, ladoCestaOrigen, focoParaOrigen, tiempoEspera + 0.35f,
                            avanceAcercamientoOrigen, intensidadPasoOrigen, aperturaRecepcionOrigen);
                        enEsperaVivaOrigen = true;
                    }
                    return;
                }
            }

            if (!origenGobernadoPorPresentador && presentadorOrigen)
            {
                float aperturaOrig = faseActual == FaseRelevoDeCesta.EnPasoHaciaDestino
                    ? Mathf.Lerp(0.75f, 0.25f, progresoPaso)
                    : (faseActual == FaseRelevoDeCesta.EnRetornoHaciaOrigen
                        ? Mathf.Lerp(0.35f, 0.85f, 1f - progresoPaso)
                        : aperturaRecepcionOrigen);

                AplicarPoseEsperaViva(
                    presentadorOrigen, ladoCestaOrigen, focoParaOrigen, tiempoEspera + 0.35f,
                    avanceAcercamientoOrigen, intensidadPasoOrigen, aperturaOrig);
                enEsperaVivaOrigen = true;
            }

            if (!destinoGobernadoPorPresentador && presentadorDestino)
            {
                float aperturaDest = faseActual == FaseRelevoDeCesta.EnPasoHaciaDestino
                    ? Mathf.Lerp(0.55f, 0.92f, progresoPaso)
                    : (faseActual == FaseRelevoDeCesta.EnRetornoHaciaOrigen
                        ? Mathf.Lerp(0.70f, 0.15f, 1f - progresoPaso)
                        : aperturaRecepcionDestino);

                AplicarPoseEsperaViva(
                    presentadorDestino, ladoCestaDestino, focoParaDestino, tiempoEspera + 1.15f,
                    avanceAcercamientoDestino, intensidadPasoDestino, aperturaDest);
                enEsperaVivaDestino = true;
            }
        }

        void AplicarPoseEsperaViva(
            PresentadorCestaSemantica pres,
            int ladoInterior,
            Vector3 focoMundo,
            float tiempo,
            float avanceAcercamiento,
            float intensidadPaso,
            float aperturaRecepcion)
        {
            EsqueletoPersonaje esq = pres.Esqueleto;
            Transform raiz = pres.RaizEsqueleto;
            if (esq == null || !raiz) return;

            OcultarUtilesPropiosEnManos(esq);

            bool reducir = enModoReducido;
            float respiro = reducir ? 0f : Mathf.Sin(tiempo * 1.55f);
            float vaiven = reducir ? 0f : Mathf.Sin(tiempo * 0.95f + 0.8f);
            float cicloPaso = reducir ? 0f : Mathf.Sin(tiempo * 5.6f);
            float doblePaso = reducir ? 0f : Mathf.Abs(Mathf.Sin(tiempo * 5.6f));

            float signoInterior = ladoInterior >= 0 ? 1f : -1f; // +1 = brazo derecho interior; -1 = brazo izquierdo interior.
            float uRecep = Mathf.Clamp01(aperturaRecepcion);
            float uPaso = Mathf.Clamp01(intensidadPaso);
            float uAcerc = Mathf.Clamp01(avanceAcercamiento);

            // Mirada atenta hacia la cesta y la otra persona.
            Vector3 localFoco = raiz.InverseTransformPoint(focoMundo);
            float yawFoco = Mathf.Clamp(Mathf.Atan2(localFoco.x, Mathf.Max(0.15f, localFoco.z)) * Mathf.Rad2Deg, -54f, 54f);
            float pitchFoco = Mathf.Clamp(-(localFoco.y - 1.25f) * 18f, -12f, 14f);

            // Brazos relajados y vivos (en pose A de reposo: Brazo.D -Z cae hacia el torso; Brazo.I +Z cae hacia el torso).
            // Nunca brazos rígidos horizontales: codos doblados de forma orgánica (~115°-132°) y manos abiertas al recibir.
            float hombroIntZ = signoInterior > 0f ? -5f - uRecep * 3f : 5f + uRecep * 3f;
            float hombroExtZ = signoInterior > 0f ? 6f : -6f;

            // Brazo interior: espera doblado con soltura cerca del costado y se adelanta al acercarse al objeto.
            Vector3 brazoInt = new(
                -18f - uRecep * 30f - uAcerc * 8f + respiro * 2.2f,
                signoInterior * (-6f + uRecep * 10f),
                signoInterior * (-22f + uRecep * 10f + vaiven * 2f));
            Vector3 antebrazoInt = new(
                -58f + uRecep * 14f + respiro * 3f,
                signoInterior * (14f - uRecep * 6f),
                signoInterior * (-12f + uRecep * 6f));
            Vector3 manoInt = new(
                -6f + uRecep * 14f,
                signoInterior * (8f - uRecep * 12f),
                signoInterior * (-6f));

            // Brazo exterior: cae con peso natural y ligera flexión de codo, acompañando el paso.
            float balanceoPaso = cicloPaso * 14f * uPaso;
            Vector3 brazoExt = new(
                -11f - uRecep * 10f + balanceoPaso + vaiven * 2.4f,
                -signoInterior * 4f,
                -signoInterior * (-25f + respiro * 1.5f));
            Vector3 antebrazoExt = new(
                -48f - uRecep * 10f - Mathf.Max(0f, -balanceoPaso) * 0.4f + respiro * 2.5f,
                -signoInterior * 12f,
                -signoInterior * (-10f));
            Vector3 manoExt = new(
                4f + respiro * 3f,
                -signoInterior * 6f,
                -signoInterior * (-5f));

            // Piernas: postura relajada en contraposto al esperar; zancada clara al acercarse hacia el objeto.
            float zancadaD = uPaso > 0.02f ? -20f * cicloPaso * uPaso : (-9f - uAcerc * 6f);
            float zancadaI = uPaso > 0.02f ? 20f * cicloPaso * uPaso : (-4f + uAcerc * 3f);
            float rodillaD = uPaso > 0.02f ? 10f + 26f * Mathf.Clamp01(-cicloPaso) * uPaso : (14f + uAcerc * 6f);
            float rodillaI = uPaso > 0.02f ? 10f + 26f * Mathf.Clamp01(cicloPaso) * uPaso : (8f + uAcerc * 4f);

            var pose = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(
                    signoInterior * 0.014f + vaiven * 0.008f,
                    -0.032f - uRecep * 0.014f + doblePaso * 0.020f * uPaso,
                    0.018f + uAcerc * 0.024f + uRecep * 0.018f),
                Cadera = new Vector3(3f + uRecep * 3f, -signoInterior * 4f + cicloPaso * 5f * uPaso, signoInterior * 2f),
                Columna = new Vector3(5f + uRecep * 5f + uAcerc * 3f + respiro * 0.9f, yawFoco * 0.16f - cicloPaso * 4f * uPaso, signoInterior * -1.5f),
                Pecho = new Vector3(4f + uRecep * 4f + respiro * 1.1f, yawFoco * 0.24f - cicloPaso * 3f * uPaso, signoInterior * -1.5f),
                Cuello = new Vector3(-2f + pitchFoco * 0.35f, yawFoco * 0.22f, -signoInterior * 2f),
                Cabeza = new Vector3(2f + pitchFoco * 0.65f + respiro * 1.4f, yawFoco * 0.38f, -signoInterior * 3f + vaiven * 1.8f),

                HombroD = signoInterior > 0f ? new Vector3(3f + uRecep * 4f, -6f, hombroIntZ) : new Vector3(2f, -3f, hombroExtZ),
                BrazoD = signoInterior > 0f ? brazoInt : brazoExt,
                AntebrazoD = signoInterior > 0f ? antebrazoInt : antebrazoExt,
                ManoD = signoInterior > 0f ? manoInt : manoExt,

                HombroI = signoInterior < 0f ? new Vector3(3f + uRecep * 4f, 6f, hombroIntZ) : new Vector3(2f, 3f, hombroExtZ),
                BrazoI = signoInterior < 0f ? brazoInt : brazoExt,
                AntebrazoI = signoInterior < 0f ? antebrazoInt : antebrazoExt,
                ManoI = signoInterior < 0f ? manoInt : manoExt,

                MusloD = new Vector3(zancadaD, 7f, 5f),
                PiernaD = new Vector3(rodillaD, 0f, 0f),
                PieD = new Vector3(-rodillaD * 0.35f, 6f, 0f),

                MusloI = new Vector3(zancadaI, -7f, -5f),
                PiernaI = new Vector3(rodillaI, 0f, 0f),
                PieI = new Vector3(-rodillaI * 0.35f, -6f, 0f),
            };

            esq.Aplicar(pose, Vector3.zero, Vector3.zero, 0f, 0f);
        }

        void AplicarPoseSostenerNeutro(
            PresentadorCestaSemantica pres,
            int ladoInterior,
            Vector3 focoMundo,
            float tiempo,
            float fasePaso)
        {
            EsqueletoPersonaje esq = pres.Esqueleto;
            Transform raiz = pres.RaizEsqueleto;
            if (esq == null || !raiz) return;

            OcultarUtilesPropiosEnManos(esq);

            bool reducir = enModoReducido;
            float respiro = reducir ? 0f : Mathf.Sin(tiempo * 1.45f);
            float vaiven = reducir ? 0f : Mathf.Sin(tiempo * 0.90f + 0.4f);
            float signoInterior = ladoInterior >= 0 ? 1f : -1f;

            Vector3 localFoco = raiz.InverseTransformPoint(focoMundo);
            float yawFoco = Mathf.Clamp(Mathf.Atan2(localFoco.x, Mathf.Max(0.15f, localFoco.z)) * Mathf.Rad2Deg, -45f, 45f);

            // Porte sereno y neutro en el muelle: ni erguido en alto (seco) ni vencido en contrapeso (pesca).
            Vector3 brazoSost = new(
                -22f + respiro * 1.8f,
                signoInterior * -4f,
                signoInterior * (-18f));
            Vector3 antSost = new(
                -34f + respiro * 2.0f,
                signoInterior * 8f,
                signoInterior * -8f);
            Vector3 manoSost = new(-10f, signoInterior * 6f, signoInterior * -4f);

            Vector3 brazoLibre = new(
                -10f + vaiven * 2.0f,
                -signoInterior * 4f,
                -signoInterior * (-24f));
            Vector3 antLibre = new(
                -34f + respiro * 2.2f,
                -signoInterior * 10f,
                -signoInterior * -8f);
            Vector3 manoLibre = new(4f, -signoInterior * 4f, -signoInterior * -4f);

            var pose = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.030f + respiro * 0.004f, 0.014f),
                Cadera = new Vector3(2f, signoInterior * 2f, 0f),
                Columna = new Vector3(4f + respiro * 0.8f, yawFoco * 0.14f, 0f),
                Pecho = new Vector3(3f + respiro * 0.9f, yawFoco * 0.22f, 0f),
                Cuello = new Vector3(0f, yawFoco * 0.20f, 0f),
                Cabeza = new Vector3(4f + respiro * 1.2f, yawFoco * 0.34f, vaiven * 1.5f),

                HombroD = signoInterior > 0f ? new Vector3(3f, -4f, -6f) : new Vector3(2f, -3f, -5f),
                BrazoD = signoInterior > 0f ? brazoSost : brazoLibre,
                AntebrazoD = signoInterior > 0f ? antSost : antLibre,
                ManoD = signoInterior > 0f ? manoSost : manoLibre,

                HombroI = signoInterior < 0f ? new Vector3(3f, 4f, 6f) : new Vector3(2f, 3f, 5f),
                BrazoI = signoInterior < 0f ? brazoSost : brazoLibre,
                AntebrazoI = signoInterior < 0f ? antSost : antLibre,
                ManoI = signoInterior < 0f ? manoSost : manoLibre,

                MusloD = new Vector3(-7f, 6f, 4f),
                PiernaD = new Vector3(11f, 0f, 0f),
                PieD = new Vector3(-4f, 6f, 0f),

                MusloI = new Vector3(-5f, -6f, -4f),
                PiernaI = new Vector3(8f, 0f, 0f),
                PieI = new Vector3(-3f, -6f, 0f),
            };

            esq.Aplicar(pose, Vector3.zero, Vector3.zero, 0f, 0f);
        }

        static void OcultarUtilesPropiosEnManos(EsqueletoPersonaje esq)
        {
            Transform objD = esq.ObtenerTransform("Objeto.D");
            Transform objI = esq.ObtenerTransform("Objeto.I");
            if (objD) objD.localScale = Vector3.one * 0.001f;
            if (objI) objI.localScale = Vector3.one * 0.001f;
        }

        void PosicionarCestaEnTrayectoria(float tPaso, float alturaArco, float inclinacionExtra)
        {
            if (!cesta || !manoOrigen || !manoDestino) return;

            Vector3 posOrigen = manoOrigen.position;
            Vector3 posDestino = manoDestino.position;

            Vector3 ejePlano = posDestino - posOrigen;
            ejePlano.y = 0f;
            Vector3 dirPaso = ejePlano.sqrMagnitude > 1e-5f
                ? ejePlano.normalized
                : (transform.forward.sqrMagnitude > 1e-5f ? transform.forward.normalized : Vector3.right);
            Vector3 lateral = Vector3.Cross(Vector3.up, dirPaso).normalized;
            if (lateral.sqrMagnitude < 1e-5f) lateral = Vector3.forward;

            Quaternion baseRelevo = Quaternion.LookRotation(lateral, Vector3.up);
            Quaternion rotCesta;

            if (EsRelevoNeutroCotidiano)
            {
                // Relevo cotidiano neutro en el muelle: cesta serena a altura media, sin sesgo hacia secado ni pesca.
                float pitch = 4f + inclinacionExtra * 3f;
                float roll = (tPaso - 0.5f) * 4f;
                rotCesta = baseRelevo * Quaternion.Euler(pitch, 28f, roll);
            }
            else if (usoActivo == UsoDeSecado.QuienSeca)
            {
                // Secado: trayectoria alta y erguida sosteniendo el atado firme.
                float pitch = -4f - inclinacionExtra * 5f;
                float roll = 3f + (tPaso - 0.5f) * 5f;
                rotCesta = baseRelevo * Quaternion.Euler(pitch, 0f, roll);
            }
            else
            {
                // Desembarco: trayectoria baja y vencida, colgada de la cima del asa.
                float pitch = 18f + inclinacionExtra * 7f;
                float roll = -10f - (tPaso - 0.5f) * 5f;
                rotCesta = baseRelevo * Quaternion.Euler(pitch, 84f, roll);
            }

            Vector3 agarreMundoActual = ObtenerAgarreMundoActual();
            Vector3 puntoAgarreLocal = cesta.transform.InverseTransformPoint(agarreMundoActual);

            Vector3 posAgarreDeseada = Vector3.Lerp(posOrigen, posDestino, tPaso) + Vector3.up * alturaArco;
            Vector3 agarreEscalado = Vector3.Scale(puntoAgarreLocal, cesta.transform.lossyScale);
            Vector3 posCesta = posAgarreDeseada - (rotCesta * agarreEscalado);

            cesta.transform.SetPositionAndRotation(posCesta, rotCesta);
            ActualizarCercoSiAplica();
        }

        void ActualizarCercoSiAplica()
        {
            if (usoActivo != UsoDeSecado.QuienPesca || !cesta) return;
            CargaVisualCesta visual = cesta.GetComponent<CargaVisualCesta>();
            if (visual)
                visual.ActualizarCercoEnSuelo(ResolverAlturaSuelo());
        }

        void EvaluarCicloNormal(
            out FaseRelevoDeCesta fase,
            out float tPaso,
            out float alturaArco,
            out float inclinacionExtra,
            out float acercOrig,
            out float acercDest,
            out float pasoOrig,
            out float pasoDest,
            out float recepOrig,
            out float recepDest)
        {
            bool esNeutro = EsRelevoNeutroCotidiano;
            bool esSeca = !esNeutro && usoActivo == UsoDeSecado.QuienSeca;

            float dOrigen = esNeutro ? NeutroOrigen : (esSeca ? SecaOrigen : PescaOrigen);
            float dPaso = esNeutro ? NeutroPaso : (esSeca ? SecaPaso : PescaPaso);
            float dDestino = esNeutro ? NeutroDestino : (esSeca ? SecaDestino : PescaDestino);
            float dRetorno = esNeutro ? NeutroRetorno : (esSeca ? SecaRetorno : PescaRetorno);

            float t = Mathf.Clamp(relojCiclo, 0f, dOrigen + dPaso + dDestino + dRetorno);

            if (t < dOrigen)
            {
                float u = dOrigen > 0.001f ? t / dOrigen : 1f;
                fase = FaseRelevoDeCesta.EnManoOrigen;
                tPaso = 0f;
                alturaArco = 0f;
                inclinacionExtra = 0f;
                acercOrig = 0f;
                pasoOrig = 0f;
                recepOrig = 0f;

                // En el último tramo de espera, la segunda persona camina hacia el objeto ANTES de recibirlo.
                float uCamino = Mathf.InverseLerp(0.42f, 1.0f, u);
                acercDest = Mathf.SmoothStep(0f, 0.85f, uCamino);
                pasoDest = Mathf.Sin(uCamino * Mathf.PI);
                recepDest = Mathf.SmoothStep(0.18f, 0.68f, uCamino);
                return;
            }

            t -= dOrigen;
            if (t < dPaso)
            {
                float u = dPaso > 0.001f ? t / dPaso : 1f;
                float s = Mathf.SmoothStep(0f, 1f, u);
                float arco = Mathf.Sin(s * Mathf.PI);
                fase = FaseRelevoDeCesta.EnPasoHaciaDestino;
                tPaso = s;
                alturaArco = (esNeutro ? 0.04f : (esSeca ? 0.24f : -0.14f)) * arco;
                inclinacionExtra = arco;

                acercOrig = 0f;
                pasoOrig = 0f;
                recepOrig = Mathf.Lerp(0.75f, 0.20f, s);

                // Completa el paso y se planta firme antes de cerrar la mano sobre la cesta.
                float uLlegada = Mathf.InverseLerp(0f, 0.45f, u);
                acercDest = Mathf.SmoothStep(0.85f, 1f, uLlegada);
                pasoDest = Mathf.Sin(uLlegada * Mathf.PI) * 0.65f;
                recepDest = Mathf.Lerp(0.68f, 0.95f, s);
                return;
            }

            t -= dPaso;
            if (t < dDestino)
            {
                float u = dDestino > 0.001f ? t / dDestino : 1f;
                fase = FaseRelevoDeCesta.EnManoDestino;
                tPaso = 1f;
                alturaArco = 0f;
                inclinacionExtra = (!esNeutro && !esSeca) ? 0.25f * Mathf.Sin(u * Mathf.PI) : 0f;

                // Mientras destino sostiene la cesta, origen espera con brazos relajados y adelanta un paso antes del retorno.
                float uCaminoOrig = Mathf.InverseLerp(0.55f, 1.0f, u);
                acercOrig = Mathf.SmoothStep(0f, 0.72f, uCaminoOrig);
                pasoOrig = Mathf.Sin(uCaminoOrig * Mathf.PI) * 0.75f;
                recepOrig = Mathf.SmoothStep(0.15f, 0.62f, uCaminoOrig);

                acercDest = 1f;
                pasoDest = 0f;
                recepDest = 0f;
                return;
            }

            t -= dDestino;
            {
                float u = dRetorno > 0.001f ? Mathf.Clamp01(t / dRetorno) : 1f;
                float s = Mathf.SmoothStep(0f, 1f, u);
                float arco = Mathf.Sin(s * Mathf.PI);
                fase = FaseRelevoDeCesta.EnRetornoHaciaOrigen;
                tPaso = 1f - s;
                alturaArco = (esNeutro ? 0.03f : (esSeca ? 0.12f : -0.08f)) * arco;
                inclinacionExtra = 0.4f * arco;

                // Origen vuelve a su base al recibir; destino retrocede caminando a su sitio base.
                float uVueltaOrig = Mathf.InverseLerp(0.20f, 0.92f, u);
                acercOrig = Mathf.SmoothStep(0.72f, 0f, uVueltaOrig);
                pasoOrig = Mathf.Sin(uVueltaOrig * Mathf.PI) * 0.65f;
                recepOrig = Mathf.Lerp(0.62f, 0.90f, s);

                float uVueltaDest = Mathf.InverseLerp(0.15f, 0.95f, u);
                acercDest = Mathf.SmoothStep(1f, 0f, uVueltaDest);
                pasoDest = Mathf.Sin(uVueltaDest * Mathf.PI) * 0.85f;
                recepDest = Mathf.Lerp(0.65f, 0.15f, s);
            }
        }

        Vector3 ObtenerAgarreMundoActual()
        {
            if (!cesta) return Vector3.zero;
            if (usoActivo == UsoDeSecado.QuienPesca)
            {
                CargaVisualCesta visual = cesta.GetComponent<CargaVisualCesta>();
                return visual ? visual.PuntoAsaAltaMundo : cesta.PuntoNudoMundo;
            }
            return cesta.PuntoAsaMundo;
        }

        float ResolverAlturaSuelo()
        {
            if (referenciaSuelo)
                return referenciaSuelo.position.y;
            if (presentadorOrigen)
                return presentadorOrigen.RaizEsqueleto.position.y;
            if (presentadorDestino)
                return presentadorDestino.RaizEsqueleto.position.y;

            float minManoY = Mathf.Min(
                manoOrigen ? manoOrigen.position.y : transform.position.y,
                manoDestino ? manoDestino.position.y : transform.position.y);

            return transform.position.y <= minManoY - 0.35f ? transform.position.y : minManoY - 0.95f;
        }

        static float DuracionTotal(UsoDeSecado uso, bool permitirNeutro) => uso switch
        {
            UsoDeSecado.QuienSeca => SecaOrigen + SecaPaso + SecaDestino + SecaRetorno,
            UsoDeSecado.QuienPesca => PescaOrigen + PescaPaso + PescaDestino + PescaRetorno,
            _ => permitirNeutro ? (NeutroOrigen + NeutroPaso + NeutroDestino + NeutroRetorno) : 0f,
        };

        void SincronizarPausaEnPresentadores(bool pausar)
        {
            if (pausar == pausaPropagadaAPresentadores) return;
            if (pausar)
            {
                pausaPropagadaAPresentadores = true;
                if (presentadorOrigen)
                {
                    pausaPreviaOrigen = presentadorOrigen.Pausado;
                    presentadorOrigen.Pausado = true;
                }
                if (presentadorDestino)
                {
                    pausaPreviaDestino = presentadorDestino.Pausado;
                    presentadorDestino.Pausado = true;
                }
            }
            else
            {
                pausaPropagadaAPresentadores = false;
                if (presentadorOrigen)
                    presentadorOrigen.Pausado = pausaPreviaOrigen;
                if (presentadorDestino)
                    presentadorDestino.Pausado = pausaPreviaDestino;
            }
        }

        void LiberarControlDePresentadores()
        {
            if (presentadorOrigen)
                presentadorOrigen.CederControlTemporal(this, activo: false, inmediato: true);
            if (presentadorDestino)
                presentadorDestino.CederControlTemporal(this, activo: false, inmediato: true);
        }

        void AlCambiarOpciones()
        {
            enModoReducido = OpcionesDelJuego.ReducirMovimiento;
            if (Activo && !EstaPausado)
                AplicarEstadoActual();
        }

        bool MenuAbiertoEnEscena()
        {
            if (!menuBuscado || !menuCacheado)
            {
                menuBuscado = true;
                menuCacheado = FindAnyObjectByType<MenuDePartida>();
            }
            return menuCacheado && menuCacheado.Abierto;
        }

        /// <summary>
        /// Evita cualquier competencia si un <see cref="GestoDelNudo"/> independiente y activo gobierna la misma cesta.
        /// Nunca modifica <see cref="GestoDelNudo"/> ni sus huesos.
        /// </summary>
        bool ComprobarCesionAGestoDelNudo(float dt, bool forzar = false)
        {
            if (!cesta)
            {
                cedidoAGestoDelNudo = false;
                return false;
            }

            if (!forzar && relojComprobarGesto > 0f)
            {
                relojComprobarGesto -= Mathf.Max(0f, dt);
                return cedidoAGestoDelNudo;
            }

            relojComprobarGesto = 0.15f;
            cedidoAGestoDelNudo = ExisteGestoDelNudoActivoSobreMismaCesta();
            return cedidoAGestoDelNudo;
        }

        bool ExisteGestoDelNudoActivoSobreMismaCesta()
        {
            if (!cesta) return false;
            if (ComprobarJerarquiaGesto(cesta.transform)) return true;
            if (manoOrigen && ComprobarJerarquiaGesto(manoOrigen.root)) return true;
            if (manoDestino && ComprobarJerarquiaGesto(manoDestino.root)) return true;
            return false;
        }

        bool ComprobarJerarquiaGesto(Transform raiz)
        {
            if (!raiz) return false;
            GestoDelNudo[] gestos = raiz.GetComponentsInChildren<GestoDelNudo>(false);
            for (int i = 0; i < gestos.Length; i++)
            {
                GestoDelNudo g = gestos[i];
                if (g && g.isActiveAndEnabled && g.Cesta == cesta)
                    return true;
            }
            return false;
        }
    }
}
