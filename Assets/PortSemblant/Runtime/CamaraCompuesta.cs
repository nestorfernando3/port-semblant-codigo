using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant
{
    /// <summary>
    /// Cámara compuesta de Port-Semblant con cámara con margen como base y paso de encuadrar un signo.
    /// Toda composición procede de componentes Encuadre y SignoEncuadrable.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CamaraCompuesta : MonoBehaviour
    {
        [SerializeField] Transform objetivo;
        [SerializeField] MovimientoFigura movimiento;
        [SerializeField] ModoCamara modo = ModoCamara.ConMargen;

        [Header("Seguimiento y encuadre")]
        [SerializeField] float alturaFocoFigura = 1.15f;
        [SerializeField] float suavizadoGuiado = 0.35f;
        [SerializeField] float distanciaGuiadoMinima = 6.8f;
        [SerializeField] float distanciaGuiadoMaxima = 8.8f;
        [SerializeField] float alturaGuiadoMinima = 2.1f;
        [SerializeField] float alturaGuiadoMaxima = 3.1f;
        [SerializeField, Range(0f, 1f)] float pesoMiradaFigura = 0.52f;
        [SerializeField] float suavizadoSigno = 0.28f;
        [SerializeField] float esperaSalidaCaminando = 0.18f;

        [Header("Margen de giro")]
        [SerializeField] float sensibilidadRaton = 0.08f;
        [SerializeField] float suavizadoGiro = 10f;
        [SerializeField] float esperaRetorno = 0.35f;
        [SerializeField] float velocidadRetorno = 4.5f;

        [Header("Oclusión")]
        public const float DistanciaMinimaSegura = 2.0f;
        [SerializeField] float radioCamara = 0.25f;
        [SerializeField] float margenObstaculo = 0.15f;
        [SerializeField] float distanciaMinima = DistanciaMinimaSegura;

        public float DistanciaMinimaEfectiva => Mathf.Max(DistanciaMinimaSegura, distanciaMinima);

        readonly List<Encuadre> encuadres = new();
        readonly List<SignoEncuadrable> signos = new();
        readonly HashSet<object> solicitudesCursorLibre = new();
        int versionEncuadresCache = -1;
        int frameUltimoSignoCercano = -1;
        int versionSignosCache = -1;
        Vector3 ultimaPosObjetivoSigno;
        Transform ultimoObjetivoSigno;

        Camera cam;
        Encuadre encuadreActual;
        SignoEncuadrable signoActual;
        SignoEncuadrable signoCercano;
        SignoEncuadrable signoCelebrando;
        float tiempoRestanteCelebracion;
        float duracionCelebracion;
        float distanciaLiberarCelebracion;
        Vector3 origenCelebracion;
        float tiempoRetornoSuave;

        // Seguimiento cercano exclusivo del juego del Mercado y planos breves saltables (Silueta / puerta).
        bool seguimientoCercanoActivo;
        bool paseoLibre;
        bool orientarAlEntrar;
        Vector3 ultimaPosicionPaseo;
        float distanciaSeguimientoCercano = 6.8f;
        float alturaSeguimientoCercano = 3.05f;
        float fovSeguimientoCercano = 46f;
        Vector3? puntoDeAtencionExtra;
        float pesoAtencionExtra;
        float desplazamientoLateralActual;

        bool seguimientoManchaActivo;
        Vector3 normalMancha = Vector3.forward;
        Vector3 direccionAvanceMancha;
        Vector3 avanceManchaSuave;
        float pesoManchaCamara;

        bool enPlanoBreve;
        bool planoBreveSaltable;
        Vector3 planoBrevePos;
        Vector3 planoBreveMirada;
        float planoBreveFov;
        float planoBreveRestante;
        int fotogramaInicioPlanoBreve = -1;

        Vector2 objetivoMargen, giroMargen;

        // Cámara libre del seguimiento cercano: giro alrededor de la figura (x) y elevación de la mirada (y), en grados.
        public const float MiradaArribaMaxima = 29f;
        public const float MiradaAbajoMaxima = 32f;
        const float ElevacionReposo = 16f;
        const float ElevacionMinima = 3f;
        const float GradosPorPixel = 0.12f;
        static readonly Vector2 GradosPorSegundoPalanca = new(165f, 95f);
        Vector2 objetivoLibre, giroLibre;
        float acercamiento = 1f;
        float giroLibreAplicado;
        Vector3 posicionSinMuros;
        float fraccionLibre = 1f;
        bool vieneDePaseo;
        Vector3 posicionAlSoltarSeguimiento;
        bool cursorCapturado;
        float tiempoSinGiro;
        Vector3 velPosicion;
        float velFov;
        bool inicializada;
        float tiempoIntencionCaminar;
        bool esperandoSoltarMovimiento;
        int ultimoFotogramaSalirDeSigno = -1;
        int ultimoFotogramaSaltoPlanoBreve = -1;
        int ignorarEntradaHastaFotograma = -1;

        InputAction accionInteractuar, accionSalir, accionRaton, accionPalanca, accionGiroTeclado, accionRueda;

        public event Action<SignoEncuadrable> AlEntrarEnSigno;
        public event Action<SignoEncuadrable> AlSalirDeSigno;
        public Func<bool> AlIntentarSalirCaminando;
        public Func<bool> AlIntentarCancelarSigno;
        public bool BloquearInteraccionExterna { get; set; }
        /// <summary>Desactiva solo la entrada manual al encuadre quieto (E, clic, botón sur) sin retirar la API.</summary>
        public bool EntradaManualEncuadreDesactivada { get; set; }

        /// <summary>Activa seguimiento cercano elevado (6 a 8 m) con transición suave, usado solo en el Mercado.</summary>
        public bool SeguimientoCercanoActivo
        {
            get => seguimientoCercanoActivo;
            set
            {
                if (seguimientoCercanoActivo == value) return;
                bool antes = UsaSeguimientoCercano;
                float giroPrevio = GiroBaseMovimiento;
                seguimientoCercanoActivo = value;
                if (!value)
                {
                    puntoDeAtencionExtra = null;
                    pesoAtencionExtra = 0f;
                }
                if (antes != UsaSeguimientoCercano) AlternarCamaraLibre(giroPrevio);
            }
        }

        /// <summary>
        /// Cámara libre durante todo el recorrido. Los planos compuestos quedan para el título, la secuencia final,
        /// los planos breves y el encuadre de los signos. Solo actúa en el modo ConMargen.
        /// </summary>
        public bool PaseoLibre
        {
            get => paseoLibre;
            set
            {
                if (paseoLibre == value) return;
                bool antes = UsaSeguimientoCercano;
                float giroPrevio = GiroBaseMovimiento;
                paseoLibre = value;
                if (antes != UsaSeguimientoCercano) AlternarCamaraLibre(giroPrevio);
            }
        }

        /// <summary>Si es falso, el gestor deja los planos compuestos durante el recorrido (pruebas y capturas comparadas).</summary>
        public bool PaseoLibrePermitido { get; set; } = true;

        void AlternarCamaraLibre(float giroPrevio)
        {
            tiempoRetornoSuave = 0.55f;
            velPosicion = Vector3.zero;
            velFov = 0f;
            // Al volver de la pausa se conserva hacia dónde se miraba; al volver de otro lugar se empieza de frente.
            Vector3 posFigura = objetivo ? objetivo.position : Vector3.zero;
            if (!UsaSeguimientoCercano)
            {
                posicionAlSoltarSeguimiento = posFigura;
                ReiniciarGiro();
            }
            else if (Vector3.Distance(posFigura, posicionAlSoltarSeguimiento) > 1.5f)
                orientarAlEntrar = true;
            if (movimiento && !EstaEncuadrando) movimiento.NotificarCorte(giroPrevio);
        }

        public float DistanciaSeguimientoCercano
        {
            get => distanciaSeguimientoCercano;
            set => distanciaSeguimientoCercano = Mathf.Clamp(value, 5.5f, 8.5f);
        }

        public float AlturaSeguimientoCercano
        {
            get => alturaSeguimientoCercano;
            set => alturaSeguimientoCercano = Mathf.Clamp(value, 2.2f, 4.2f);
        }

        public float FovSeguimientoCercano
        {
            get => fovSeguimientoCercano;
            set => fovSeguimientoCercano = Mathf.Clamp(value, 36f, 56f);
        }

        /// <summary>Punto secundario (letrero y persona cercana) para abrir la vista sin perder a la figura.</summary>
        public Vector3? PuntoDeAtencionExtra { get => puntoDeAtencionExtra; set => puntoDeAtencionExtra = value; }

        /// <summary>Acompaña a la mancha en pared sin atravesar edificios y mostrando hacia dónde avanza, manteniendo el giro libre.</summary>
        public void FijarSeguimientoMancha(bool activa, Vector3 normalPared, Vector3 direccionAvance)
        {
            seguimientoManchaActivo = activa;
            if (normalPared.sqrMagnitude > 0.001f) normalMancha = normalPared.normalized;
            direccionAvanceMancha = activa && direccionAvance.sqrMagnitude > 0.001f ? direccionAvance.normalized : Vector3.zero;
        }

        public bool EnPlanoBreve => enPlanoBreve;
        public bool PlanoBreveSaltable => enPlanoBreve && planoBreveSaltable;

        public void MostrarPlanoBreve(Vector3 posCam, Vector3 mirada, float fov, float duracion, bool saltable = true)
        {
            enPlanoBreve = true;
            planoBreveSaltable = saltable;
            planoBrevePos = posCam;
            planoBreveMirada = mirada;
            planoBreveFov = Mathf.Clamp(fov, 30f, 58f);
            planoBreveRestante = Mathf.Max(0.25f, duracion);
            fotogramaInicioPlanoBreve = Time.frameCount;
            velPosicion = Vector3.zero;
            velFov = 0f;
            if (OpcionesDelJuego.ReducirMovimiento)
            {
                FundidoDePapel.Instancia?.PulsoTransicion(0.12f, () =>
                {
                    if (!this) return;
                    if (!cam) cam = GetComponent<Camera>();
                    transform.SetPositionAndRotation(planoBrevePos, Quaternion.LookRotation((planoBreveMirada - planoBrevePos).normalized, Vector3.up));
                    if (cam) cam.fieldOfView = planoBreveFov;
                });
            }
        }

        public void SaltarPlanoBreve()
        {
            if (!enPlanoBreve) return;
            enPlanoBreve = false;
            planoBreveRestante = 0f;
            tiempoRetornoSuave = 0.45f;
            velPosicion = Vector3.zero;
            velFov = 0f;
        }
        /// <summary>Evita que la misma tecla que cierra un menú salga de un signo en el mismo fotograma.</summary>
        public void IgnorarEntradaEnEsteFotograma() => ignorarEntradaHastaFotograma = Time.frameCount;
        /// <summary>Verdadero en el mismo fotograma en que Esc/B salió o canceló dentro de un signo, para no abrir pausa a la vez.</summary>
        public bool SalioDeSignoEnEsteFotograma => ultimoFotogramaSalirDeSigno == Time.frameCount;
        public bool SaltoPlanoBreveEnEsteFotograma => ultimoFotogramaSaltoPlanoBreve == Time.frameCount;

        public Transform Objetivo { get => objetivo; set => objetivo = value; }
        public Encuadre EncuadreActual => encuadreActual;
        public SignoEncuadrable SignoActual => signoActual;
        public SignoEncuadrable SignoCercano => signoCercano;
        public SignoEncuadrable SignoCelebrando => signoCelebrando;
        public bool EstaEncuadrando => signoActual != null;
        public bool EstaCelebrando => signoCelebrando != null;
        public Vector2 GiroActual => UsaSeguimientoCercano ? giroLibre : giroMargen;

        /// <summary>Verdadero si alguna oferta o capa interactiva sobre el mundo pidió liberar el puntero.</summary>
        public bool CursorLibreSolicitado => solicitudesCursorLibre.Count > 0;

        public void SolicitarCursorLibre(object dueno) => SolicitarCursorLibre(dueno, true);

        public void SolicitarCursorLibre(object dueno, bool libre)
        {
            if (dueno == null) return;
            if (libre) solicitudesCursorLibre.Add(dueno);
            else solicitudesCursorLibre.Remove(dueno);
        }

        public void SoltarCursorLibre(object dueno) => SolicitarCursorLibre(dueno, false);

        /// <summary>La cámara libre se lleva el cursor para poder girar sin topar con el borde de la pantalla.</summary>
        public bool DebeCapturarCursor => UsaSeguimientoCercano && !EstaEncuadrando && !BloquearInteraccionExterna && !CursorLibreSolicitado && isActiveAndEnabled;

        public float Acercamiento => acercamiento;

        /// <summary>La vista la gira quien juega: adelante es siempre hacia donde mira, por rápido que gire.</summary>
        public bool LaGiraQuienJuega => UsaSeguimientoCercano && !EstaEncuadrando && !EstaCelebrando && !enPlanoBreve;

        /// <summary>Indica si la cámara libre alrededor de la figura gobierna actualmente la vista.</summary>
        bool UsaSeguimientoCercano => (seguimientoCercanoActivo && modo != ModoCamara.Fijo) || (paseoLibre && modo == ModoCamara.ConMargen);

        /// <summary>Giro horizontal de referencia para el movimiento: en Fijo y ConMargen usa el encuadre base.</summary>
        public float GiroBaseMovimiento
        {
            get
            {
                if (!EstaEncuadrando && !EstaCelebrando && !UsaSeguimientoCercano && !enPlanoBreve && modo != ModoCamara.Guiado && encuadreActual)
                    return encuadreActual.RotacionBase.eulerAngles.y;
                return transform.eulerAngles.y;
            }
        }

        public ModoCamara Modo
        {
            get => modo;
            set
            {
                if (modo == value) return;
                float giroPrevio = GiroBaseMovimiento;
                modo = value;
                ReiniciarGiro();
                velPosicion = Vector3.zero;
                velFov = 0f;
                if (movimiento && !EstaEncuadrando) movimiento.NotificarCorte(giroPrevio);
            }
        }

        public void Preparar(Transform obj, MovimientoFigura mov, ModoCamara modoInicial = ModoCamara.ConMargen)
        {
            objetivo = obj;
            movimiento = mov;
            modo = modoInicial;
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (!movimiento && objetivo) movimiento = objetivo.GetComponent<MovimientoFigura>();

            ReconstruirAccionesReasignables();

            accionRaton = new InputAction("GiroRaton", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
            accionRueda = new InputAction("AcercarCamara", InputActionType.Value, "<Mouse>/scroll/y", expectedControlType: "Axis");
            accionPalanca = new InputAction("GiroPalanca", InputActionType.Value, "<Gamepad>/rightStick", expectedControlType: "Vector2");
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccionesReasignables;
            ReconstruirAccionesReasignables();
            accionInteractuar?.Enable(); accionSalir?.Enable();
            accionRaton?.Enable(); accionPalanca?.Enable(); accionGiroTeclado?.Enable(); accionRueda?.Enable();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesReasignables;
            accionInteractuar?.Disable(); accionSalir?.Disable();
            accionRaton?.Disable(); accionPalanca?.Disable(); accionGiroTeclado?.Disable(); accionRueda?.Disable();
            ActualizarCursor(false);
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesReasignables;
            accionInteractuar?.Dispose(); accionSalir?.Dispose();
            accionRaton?.Dispose(); accionPalanca?.Dispose(); accionGiroTeclado?.Dispose(); accionRueda?.Dispose();
        }

        void ReconstruirAccionesReasignables()
        {
            bool activar = isActiveAndEnabled || (accionInteractuar != null && accionInteractuar.enabled);
            accionInteractuar?.Disable(); accionInteractuar?.Dispose();
            accionSalir?.Disable(); accionSalir?.Dispose();
            accionGiroTeclado?.Disable(); accionGiroTeclado?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string encTec = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado);
            string encMan = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Mando);
            string salTec = mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Teclado);
            string salMan = mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Mando);
            string camIzq = mapa.ObtenerRuta(AccionControl.CamaraIzquierda, DispositivoControl.Teclado);
            string camDer = mapa.ObtenerRuta(AccionControl.CamaraDerecha, DispositivoControl.Teclado);
            string camArr = mapa.ObtenerRuta(AccionControl.CamaraArriba, DispositivoControl.Teclado);
            string camAba = mapa.ObtenerRuta(AccionControl.CamaraAbajo, DispositivoControl.Teclado);

            accionInteractuar = new InputAction("EncuadrarSigno", InputActionType.Button);
            accionInteractuar.AddBinding(string.IsNullOrEmpty(encTec) ? "<Keyboard>/e" : encTec);
            accionInteractuar.AddBinding(string.IsNullOrEmpty(encMan) ? "<Gamepad>/buttonSouth" : encMan);

            accionSalir = new InputAction("SalirEncuadre", InputActionType.Button);
            accionSalir.AddBinding(string.IsNullOrEmpty(salTec) ? "<Keyboard>/escape" : salTec);
            accionSalir.AddBinding(string.IsNullOrEmpty(salMan) ? "<Gamepad>/buttonEast" : salMan);

            accionGiroTeclado = new InputAction("GiroTeclado", InputActionType.Value, expectedControlType: "Vector2");
            accionGiroTeclado.AddCompositeBinding("2DVector")
                .With("Up", string.IsNullOrEmpty(camArr) ? "<Keyboard>/i" : camArr)
                .With("Down", string.IsNullOrEmpty(camAba) ? "<Keyboard>/k" : camAba)
                .With("Left", string.IsNullOrEmpty(camIzq) ? "<Keyboard>/j" : camIzq)
                .With("Right", string.IsNullOrEmpty(camDer) ? "<Keyboard>/l" : camDer);

            if (activar)
            {
                accionInteractuar.Enable();
                accionSalir.Enable();
                accionGiroTeclado.Enable();
            }
        }

        void Update()
        {
            ActualizarSignoCercano();

            if (Time.frameCount <= ignorarEntradaHastaFotograma) return;

            if (!BloquearInteraccionExterna && enPlanoBreve && planoBreveSaltable && Time.frameCount > fotogramaInicioPlanoBreve &&
                (accionInteractuar.WasPressedThisFrame() || accionSalir.WasPressedThisFrame()))
            {
                ultimoFotogramaSaltoPlanoBreve = Time.frameCount;
                SaltarPlanoBreve();
                return;
            }

            if (!BloquearInteraccionExterna && !EntradaManualEncuadreDesactivada && !EstaEncuadrando && accionInteractuar.WasPressedThisFrame() && signoCercano)
            {
                IntentarEncuadrarSigno(signoCercano);
            }
            else if (!BloquearInteraccionExterna && EstaEncuadrando && accionSalir.WasPressedThisFrame())
            {
                ultimoFotogramaSalirDeSigno = Time.frameCount;
                if (AlIntentarCancelarSigno == null || AlIntentarCancelarSigno())
                    SalirDeSigno();
            }
        }

        void LateUpdate()
        {
            ActualizarSignoCercano();

            if (!BloquearInteraccionExterna && EstaEncuadrando && movimiento)
                ProcesarSalidaCaminando(movimiento.EntradaActual, Time.deltaTime);

            ActualizarCursor(DebeCapturarCursor);
            if (DebeCapturarCursor && !enPlanoBreve) AplicarAcercamiento(accionRueda.ReadValue<float>());
            if (!EstaEncuadrando && !enPlanoBreve && !BloquearInteraccionExterna && (modo == ModoCamara.ConMargen || UsaSeguimientoCercano))
            {
                Vector2 raton = CursorLibreSolicitado ? Vector2.zero : accionRaton.ReadValue<Vector2>();
                Vector2 palanca = accionPalanca.ReadValue<Vector2>();
                Vector2 giroTec = accionGiroTeclado != null ? accionGiroTeclado.ReadValue<Vector2>() : Vector2.zero;
                AplicarGiro(raton, palanca.sqrMagnitude > 0.01f ? palanca : giroTec, Time.deltaTime);
            }

            Actualizar(Time.deltaTime, inmediato: !inicializada);
        }

        /// <summary>Inicia el encuadre del signo cercano o del indicado. Detiene a la figura mientras dura.</summary>
        public bool IntentarEncuadrarSigno(SignoEncuadrable signo = null, bool inmediato = false)
        {
            if (!inmediato && movimiento && (movimiento.EstaEnElAire || movimiento.EstaEnMancha || movimiento.SuprimirMovimientoPorRescate))
                return false;
            if (!signo)
            {
                ActualizarSignoCercano();
                signo = signoCercano;
            }
            if (!signo) return false;

            signoActual = signo;
            signoCelebrando = null;
            tiempoRestanteCelebracion = 0f;
            tiempoRetornoSuave = 0f;
            ReiniciarGiro();
            velPosicion = Vector3.zero;
            velFov = 0f;
            tiempoIntencionCaminar = 0f;
            esperandoSoltarMovimiento = movimiento && movimiento.EntradaActual.sqrMagnitude > 0.12f;
            if (movimiento) movimiento.Bloqueado = true;

            if (inmediato) Actualizar(0f, inmediato: true);
            else if (OpcionesDelJuego.ReducirMovimiento)
            {
                FundidoDePapel.Instancia?.PulsoTransicion(0.14f, () => { if (this) Actualizar(0f, inmediato: true); });
            }
            AlEntrarEnSigno?.Invoke(signoActual);
            return true;
        }

        /// <summary>Abandona el encuadre del signo y devuelve el movimiento a la figura.</summary>
        public void SalirDeSigno(bool inmediato = false)
        {
            if (inmediato)
            {
                signoCelebrando = null;
                tiempoRestanteCelebracion = 0f;
                tiempoRetornoSuave = 0f;
            }
            if (!signoActual) return;
            SignoEncuadrable previo = signoActual;
            signoActual = null;
            velPosicion = Vector3.zero;
            velFov = 0f;
            tiempoIntencionCaminar = 0f;
            esperandoSoltarMovimiento = false;
            if (movimiento && !BloquearInteraccionExterna) movimiento.Bloqueado = false;
            if (inmediato) Actualizar(0f, inmediato: true);
            else if (OpcionesDelJuego.ReducirMovimiento)
            {
                FundidoDePapel.Instancia?.PulsoTransicion(0.14f, () => { if (this) Actualizar(0f, inmediato: true); });
            }
            AlSalirDeSigno?.Invoke(previo);
        }

        /// <summary>
        /// Libera a la figura tras rehacer un signo pero mantiene el cuadro sobre el puesto mientras avanza el color
        /// y quien lo usa recupera su gesto; devuelve la cámara con calma al terminar o si la figura se aleja.
        /// </summary>
        public void MantenerCuadroTrasRehacer(SignoEncuadrable signo, float duracion = 5.5f, float distanciaLiberacion = 3.2f)
        {
            if (!signo) return;
            if (OpcionesDelJuego.ReducirMovimiento)
            {
                CancelarCelebracion();
                return;
            }
            signoCelebrando = signo;
            duracionCelebracion = Mathf.Max(0.5f, duracion);
            tiempoRestanteCelebracion = duracionCelebracion;
            distanciaLiberarCelebracion = Mathf.Max(1f, distanciaLiberacion);
            origenCelebracion = objetivo ? objetivo.position : signo.CentroActivacionMundo;
            tiempoRetornoSuave = 0f;
        }

        public void CancelarCelebracion()
        {
            signoCelebrando = null;
            tiempoRestanteCelebracion = 0f;
            tiempoRetornoSuave = 0f;
        }

        /// <summary>Procesa la intención de caminar para salir del encuadre de un signo. Público para pruebas.</summary>
        public bool ProcesarSalidaCaminando(Vector2 entrada, float dt)
        {
            if (!EstaEncuadrando) return false;
            bool activa = entrada.sqrMagnitude > 0.12f;
            if (!activa)
            {
                esperandoSoltarMovimiento = false;
                tiempoIntencionCaminar = 0f;
                return false;
            }

            // Si el jugador aún mantenía una tecla al pulsar E, evita salir en el primer fotograma.
            float umbral = esperandoSoltarMovimiento ? esperaSalidaCaminando * 2f : esperaSalidaCaminando;
            tiempoIntencionCaminar += dt;
            if (tiempoIntencionCaminar >= umbral)
            {
                tiempoIntencionCaminar = 0f;
                esperandoSoltarMovimiento = true;
                if (AlIntentarSalirCaminando != null && !AlIntentarSalirCaminando())
                    return false;
                SalirDeSigno();
                return true;
            }
            return false;
        }

        /// <summary>Aplica el giro limitado del modo ConMargen y su retorno automático a la composición.</summary>
        public void AplicarGiro(Vector2 deltaRaton, Vector2 palanca, float dt)
        {
            if (UsaSeguimientoCercano)
            {
                AplicarGiroLibre(deltaRaton, palanca, dt);
                return;
            }
            if (OpcionesDelJuego.ReducirMovimiento)
            {
                ReiniciarGiro();
                return;
            }
            Vector2 margen = encuadreActual ? encuadreActual.MargenGiro : Vector2.zero;
            if (margen.sqrMagnitude < 0.0001f)
            {
                ReiniciarGiro();
                return;
            }

            if (palanca.sqrMagnitude > 0.01f)
            {
                Vector2 acotada = Vector2.ClampMagnitude(palanca, 1f);
                objetivoMargen = new Vector2(acotada.x * margen.x, acotada.y * margen.y);
                tiempoSinGiro = 0f;
            }
            else if (deltaRaton.sqrMagnitude > 0.0001f)
            {
                objetivoMargen.x = Mathf.Clamp(objetivoMargen.x + deltaRaton.x * sensibilidadRaton, -margen.x, margen.x);
                objetivoMargen.y = Mathf.Clamp(objetivoMargen.y + deltaRaton.y * sensibilidadRaton, -margen.y, margen.y);
                tiempoSinGiro = 0f;
            }
            else
            {
                tiempoSinGiro += dt;
                if (tiempoSinGiro >= esperaRetorno)
                {
                    float factor = 1f - Mathf.Exp(-velocidadRetorno * dt);
                    objetivoMargen = Vector2.Lerp(objetivoMargen, Vector2.zero, factor);
                    if (objetivoMargen.sqrMagnitude < 0.0004f) objetivoMargen = Vector2.zero;
                }
            }

            objetivoMargen.x = Mathf.Clamp(objetivoMargen.x, -margen.x, margen.x);
            objetivoMargen.y = Mathf.Clamp(objetivoMargen.y, -margen.y, margen.y);

            float t = dt > 0f ? 1f - Mathf.Exp(-suavizadoGiro * dt) : 1f;
            giroMargen = Vector2.Lerp(giroMargen, objetivoMargen, t);
            giroMargen.x = Mathf.Clamp(giroMargen.x, -margen.x, margen.x);
            giroMargen.y = Mathf.Clamp(giroMargen.y, -margen.y, margen.y);
        }

        /// <summary>Vuelta completa alrededor de la figura, sin retorno. El giro lo hace quien juega, así que no se quita al reducir movimiento.</summary>
        void AplicarGiroLibre(Vector2 deltaRaton, Vector2 palanca, float dt)
        {
            float s = OpcionesDelJuego.SensibilidadCamara;
            Vector2 delta = deltaRaton * (GradosPorPixel * s);
            if (palanca.sqrMagnitude > 0.02f)
            {
                Vector2 acotada = Vector2.ClampMagnitude(palanca, 1f);
                // Respuesta cuadrática: precisa cerca del centro y rápida al fondo.
                delta += Vector2.Scale(acotada * acotada.magnitude, GradosPorSegundoPalanca) * (s * Mathf.Max(0f, dt));
            }
            if (OpcionesDelJuego.InvertirCamara) delta.y = -delta.y;

            objetivoLibre.x += delta.x;
            objetivoLibre.y = Mathf.Clamp(objetivoLibre.y + delta.y, -MiradaAbajoMaxima, MiradaArribaMaxima);
            float t = dt > 0f && !OpcionesDelJuego.ReducirMovimiento ? 1f - Mathf.Exp(-22f * dt) : 1f;
            giroLibre = Vector2.Lerp(giroLibre, objetivoLibre, t);
        }

        /// <summary>Acerca o aleja la cámara libre con la rueda.</summary>
        public void AplicarAcercamiento(float pasos)
        {
            if (UsaSeguimientoCercano && Mathf.Abs(pasos) > 0.001f)
                acercamiento = Mathf.Clamp(acercamiento - Mathf.Clamp(pasos, -1f, 1f) * 0.06f, 0.68f, 1.15f);
        }

        void ReiniciarGiroLibre()
        {
            objetivoLibre = giroLibre = Vector2.zero;
            giroLibreAplicado = 0f;
        }

        void ActualizarCursor(bool capturar)
        {
            capturar &= Application.isFocused;
            if (cursorCapturado == capturar) return;
            cursorCapturado = capturar;
            Cursor.lockState = capturar ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capturar;
        }

        /// <summary>Calcula y aplica la posición, orientación y campo de visión de la cámara.</summary>
        public void Actualizar(float dt, bool inmediato = false)
        {
            if (!cam) cam = GetComponent<Camera>();
            if (!objetivo && !signoActual) return;
            bool venia = vieneDePaseo;
            vieneDePaseo = false;

            if (signoActual)
            {
                ActualizarSigno(signoActual, dt, inmediato, aperturaExtra: 0f);
                inicializada = true;
                return;
            }

            if (enPlanoBreve)
            {
                if (dt > 0f && !BloquearInteraccionExterna) planoBreveRestante -= dt;
                if (planoBreveRestante <= 0f)
                {
                    SaltarPlanoBreve();
                }
                else
                {
                    Quaternion rotBreve = Quaternion.LookRotation((planoBreveMirada - planoBrevePos).normalized, Vector3.up);
                    bool corteLejano = Vector3.Distance(transform.position, planoBrevePos) > 9.5f;
                    if (inmediato || dt <= 0f || OpcionesDelJuego.ReducirMovimiento || corteLejano)
                    {
                        transform.SetPositionAndRotation(planoBrevePos, rotBreve);
                        cam.fieldOfView = planoBreveFov;
                        velPosicion = Vector3.zero;
                        velFov = 0f;
                    }
                    else
                    {
                        transform.position = Vector3.SmoothDamp(transform.position, planoBrevePos, ref velPosicion, 0.24f, Mathf.Infinity, dt);
                        transform.rotation = Quaternion.Slerp(transform.rotation, rotBreve, 1f - Mathf.Exp(-8f * dt));
                        cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, planoBreveFov, ref velFov, 0.24f, Mathf.Infinity, dt);
                    }
                    inicializada = true;
                    return;
                }
            }

            if (signoCelebrando)
            {
                bool lejos = !BloquearInteraccionExterna && objetivo && Vector3.Distance(objetivo.position, origenCelebracion) >= distanciaLiberarCelebracion;
                if (dt > 0f && !BloquearInteraccionExterna) tiempoRestanteCelebracion -= dt;
                if (lejos || tiempoRestanteCelebracion <= 0f)
                {
                    signoCelebrando = null;
                    tiempoRestanteCelebracion = 0f;
                    tiempoRetornoSuave = 1.15f;
                    velPosicion = Vector3.zero;
                    velFov = 0f;
                }
                else
                {
                    float progreso = 1f - Mathf.Clamp01(tiempoRestanteCelebracion / Mathf.Max(0.1f, duracionCelebracion));
                    // Abre ligeramente el cuadro mientras se extiende la acuarela para que todo el puesto respire.
                    ActualizarSigno(signoCelebrando, dt, inmediato, aperturaExtra: Mathf.SmoothStep(0f, 3.5f, progreso));
                    inicializada = true;
                    return;
                }
            }

            if (Application.isPlaying)
            {
                int vEnc = Encuadre.VersionActivos;
                if (vEnc != versionEncuadresCache || (encuadres.Count == 0 && Encuadre.Activos.Count > 0))
                {
                    Encuadre.Recoger(encuadres);
                    versionEncuadresCache = vEnc;
                }
            }
            else
            {
                Encuadre.Recoger(encuadres);
            }
            if (encuadres.Count == 0) return;

            if (UsaSeguimientoCercano)
            {
                vieneDePaseo = venia;
                ActualizarSeguimientoCercano(dt, inmediato);
            }
            else if (modo == ModoCamara.Guiado)
                ActualizarGuiado(dt, inmediato);
            else
                ActualizarPorEncuadre(dt, inmediato);

            inicializada = true;
        }

        void ActualizarSigno(SignoEncuadrable signo, float dt, bool inmediato, float aperturaExtra)
        {
            signo.CalcularCuadro(
                cam.aspect, out Vector3 destinoPos, out Quaternion destinoRot, out float destinoFov,
                OclusionCamara.MascaraPorDefecto, objetivo);
            destinoFov = Mathf.Clamp(destinoFov + aperturaExtra, 24f, 64f);

            if (inmediato || dt <= 0f)
            {
                transform.SetPositionAndRotation(destinoPos, destinoRot);
                cam.fieldOfView = destinoFov;
                velPosicion = Vector3.zero;
                velFov = 0f;
                return;
            }

            transform.position = Vector3.SmoothDamp(transform.position, destinoPos, ref velPosicion, suavizadoSigno, Mathf.Infinity, dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, destinoRot, 1f - Mathf.Exp(-9f * dt));
            cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, destinoFov, ref velFov, suavizadoSigno, Mathf.Infinity, dt);
        }

        void ActualizarPorEncuadre(float dt, bool inmediato)
        {
            Vector3 foco = FocoFigura();
            Encuadre siguiente = ElegirEncuadre(foco);
            if (!siguiente) return;

            bool huboCorte = encuadreActual && encuadreActual != siguiente;
            if (huboCorte)
            {
                float giroAnterior = encuadreActual.RotacionBase.eulerAngles.y;
                encuadreActual = siguiente;
                ReiniciarGiro();
                if (movimiento) movimiento.NotificarCorte(giroAnterior);
                if (OpcionesDelJuego.ReducirMovimiento && !inmediato && dt > 0f && inicializada)
                    FundidoDePapel.Instancia?.PulsoTransicion(0.12f);
            }
            else if (!encuadreActual)
            {
                encuadreActual = siguiente;
            }

            float minDist = DistanciaMinimaEfectiva;
            Encuadre encuadreVisual = encuadreActual;
            Vector3 deseada = encuadreVisual.PosicionMundo;
            bool obstruida;
            Vector3 segura;
            bool vistaLateral = false;

            if (!OclusionCamara.TryResolverEncuadre(
                    foco, deseada, objetivo, radioCamara, margenObstaculo, minDist,
                    OclusionCamara.MascaraPorDefecto, out segura, out obstruida))
            {
                // Si el encuadre actual no cabe a >= 2 m, prueba primero un encuadre vecino despejado y luego una posición lateral.
                if (IntentarEncuadreVecino(foco, encuadreActual, minDist, out Encuadre vecino, out Vector3 posVecino, out bool obsVecino))
                {
                    encuadreVisual = vecino;
                    deseada = vecino.PosicionMundo;
                    segura = posVecino;
                    obstruida = obsVecino;
                }
                else
                {
                    segura = OclusionCamara.ResolverLateralORespaldo(
                        foco, deseada, objetivo, radioCamara, margenObstaculo, minDist,
                        OclusionCamara.MascaraPorDefecto);
                    obstruida = true;
                    vistaLateral = true;
                }
            }

            Vector3 mirada = encuadreVisual.MiradaMundo;
            if (vistaLateral)
            {
                mirada = foco;
            }
            else if (obstruida)
            {
                float desplazamiento = Vector3.Distance(deseada, segura);
                float peso = Mathf.Clamp01(desplazamiento / 2.5f);
                mirada = Vector3.Lerp(mirada, foco, peso);
            }

            Quaternion rotBase = Quaternion.LookRotation((mirada - segura).normalized, Vector3.up);
            Quaternion rotFinal = rotBase;
            if (modo == ModoCamara.ConMargen && giroMargen.sqrMagnitude > 0.000001f)
            {
                Vector3 euler = rotBase.eulerAngles;
                float cabeceo = NormalizarAngulo(euler.x);
                rotFinal = Quaternion.Euler(Mathf.Clamp(cabeceo - giroMargen.y, -80f, 80f), euler.y + giroMargen.x, 0f);
            }

            // En Fijo y ConMargen se corta limpio al entrar en un nuevo cuadro, salvo al volver con calma de celebrar un signo.
            if (tiempoRetornoSuave > 0f && !inmediato && dt > 0f)
            {
                tiempoRetornoSuave = Mathf.Max(0f, tiempoRetornoSuave - dt);
                transform.position = Vector3.SmoothDamp(transform.position, segura, ref velPosicion, 0.36f, Mathf.Infinity, dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotFinal, 1f - Mathf.Exp(-5.5f * dt));
                cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, encuadreVisual.CampoDeVision, ref velFov, 0.36f, Mathf.Infinity, dt);
                return;
            }

            if (inmediato || huboCorte || dt <= 0f || !inicializada)
            {
                transform.SetPositionAndRotation(segura, rotFinal);
                cam.fieldOfView = encuadreVisual.CampoDeVision;
                velPosicion = Vector3.zero;
                return;
            }

            Vector3 siguientePos = obstruida
                ? segura
                : Vector3.SmoothDamp(transform.position, segura, ref velPosicion, 0.25f, Mathf.Infinity, dt);
            if (!OclusionCamara.TryResolverEncuadre(
                    foco, siguientePos, objetivo, radioCamara, margenObstaculo, minDist,
                    OclusionCamara.MascaraPorDefecto, out Vector3 pasoSeguro, out bool obstruidaPaso))
            {
                pasoSeguro = segura;
                obstruidaPaso = true;
            }
            if (obstruidaPaso) velPosicion = Vector3.zero;
            transform.SetPositionAndRotation(pasoSeguro, rotFinal);
            cam.fieldOfView = encuadreVisual.CampoDeVision;
        }

        void ActualizarSeguimientoCercano(float dt, bool inmediato)
        {
            Vector3 posFigura = objetivo.position;
            Vector3 foco = FocoFigura();
            encuadreActual = ElegirEncuadre(foco);

            // Al llegar a otro lugar (salto de barrio o partida recuperada) se empieza mirando hacia donde miraba el plano compuesto.
            if (orientarAlEntrar || Vector3.Distance(posFigura, ultimaPosicionPaseo) > 6f)
            {
                ReiniciarGiroLibre();
                if (!seguimientoCercanoActivo && encuadreActual)
                    objetivoLibre.x = giroLibre.x = giroLibreAplicado = NormalizarAngulo(encuadreActual.RotacionBase.eulerAngles.y);
                orientarAlEntrar = false;
            }
            ultimaPosicionPaseo = posFigura;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            // Desplaza suavemente la cámara hacia el pasillo central cuando la figura se acerca a un puesto lateral,
            // de modo que el letrero, la figura y las columnas queden despejados en todo momento.
            // Solo en la nave del mercado y mirando hacia el fondo: al girar, el desvío deja de tener sentido.
            float deFrente = !seguimientoCercanoActivo ? 0f : Mathf.Clamp01(Mathf.Cos(giroLibre.x * Mathf.Deg2Rad));
            float lateralObjetivo = Mathf.Clamp(-posFigura.x * 0.42f, -2.5f, 2.5f) * deFrente * deFrente;
            float tasaLat = (inmediato || dt <= 0f) ? 1f : 1f - Mathf.Exp(-(reducir ? 5f : 3.2f) * dt);
            desplazamientoLateralActual = Mathf.Lerp(desplazamientoLateralActual, lateralObjetivo, tasaLat);

            pesoAtencionExtra = Mathf.MoveTowards(pesoAtencionExtra, puntoDeAtencionExtra.HasValue ? 1f : 0f,
                (inmediato || dt <= 0f) ? 1f : dt * 2.4f);

            float tasaMancha = (inmediato || dt <= 0f) ? 1f : 1f - Mathf.Exp(-(reducir ? 9f : 5.5f) * dt);
            pesoManchaCamara = Mathf.Lerp(pesoManchaCamara, seguimientoManchaActivo ? 1f : 0f, tasaMancha);
            avanceManchaSuave = Vector3.Lerp(avanceManchaSuave, direccionAvanceMancha, tasaMancha);
            foco = FocoFigura();

            float dist = Mathf.Lerp(distanciaSeguimientoCercano, Mathf.Min(7.6f, distanciaSeguimientoCercano + 0.55f), pesoAtencionExtra) * acercamiento;

            // Mirar arriba baja la cámara hasta casi el suelo y, a partir de ahí, levanta la vista hacia toldos y vigas.
            float elevacion = Mathf.Max(ElevacionMinima, ElevacionReposo - giroLibre.y);
            float vistaArriba = Mathf.Max(0f, giroLibre.y - (ElevacionReposo - ElevacionMinima));
            float radElevacion = elevacion * Mathf.Deg2Rad;
            float alturaReposo = alturaSeguimientoCercano - alturaFocoFigura;
            float altura = alturaFocoFigura + alturaReposo * acercamiento + dist * (Mathf.Sin(radElevacion) - Mathf.Sin(ElevacionReposo * Mathf.Deg2Rad));
            float encoger = Mathf.Cos(radElevacion) / Mathf.Cos(ElevacionReposo * Mathf.Deg2Rad);

            // Base orientada hacia el mercado (+Z), con desplazamiento lateral hacia el pasillo y giro libre de ratón/mando.
            Vector3 offsetBase = new(desplazamientoLateralActual, 0f, -Mathf.Sqrt(Mathf.Max(4f, dist * dist - desplazamientoLateralActual * desplazamientoLateralActual)));
            Vector3 offsetRotado = Quaternion.Euler(0f, giroLibre.x, 0f) * offsetBase * encoger;
            Vector3 deseada = new(posFigura.x + offsetRotado.x, posFigura.y + Mathf.Max(0.45f, altura), posFigura.z + offsetRotado.z);

            // Al subir como mancha por una fachada, mantiene la cámara por fuera del edificio sin limitar el giro libre.
            if (pesoManchaCamara > 0.01f)
            {
                float fueraDePared = Vector3.Dot(deseada - foco, normalMancha);
                const float margenExterior = 1.65f;
                if (fueraDePared < margenExterior)
                    deseada += normalMancha * ((margenExterior - fueraDePared) * pesoManchaCamara);
            }

            // El giro se aplica de golpe alrededor de la figura; solo el seguimiento de la marcha va suavizado.
            float giroNuevo = giroLibre.x - giroLibreAplicado;
            giroLibreAplicado = giroLibre.x;
            if (!inmediato && inicializada && tiempoRetornoSuave <= 0f && Mathf.Abs(giroNuevo) > 0.0001f)
            {
                Quaternion vuelta = Quaternion.Euler(0f, giroNuevo, 0f);
                transform.SetPositionAndRotation(foco + vuelta * (transform.position - foco), vuelta * transform.rotation);
                posicionSinMuros = foco + vuelta * (posicionSinMuros - foco);
                velPosicion = vuelta * velPosicion;
            }

            // Solo los muros y volúmenes grandes acercan la cámara, y siempre sobre el mismo eje para que el giro no dé saltos.
            // De columnas, postes y toldos se encarga DespejarVista.
            bool entraAhora = inmediato || dt <= 0f || !inicializada || !vieneDePaseo;
            if (entraAhora) posicionSinMuros = inicializada && !inmediato ? transform.position : deseada;
            vieneDePaseo = true;
            float distDeseada = Vector3.Distance(foco, deseada);
            float distLibreDeseada = OclusionCamara.DistanciaLibre(foco, deseada, objetivo, radioCamara);
            float libre = distLibreDeseada / Mathf.Max(0.01f, distDeseada);
            fraccionLibre = libre < fraccionLibre || entraAhora ? libre : Mathf.MoveTowards(fraccionLibre, libre, dt * 1.6f);
            Vector3 segura = foco + (deseada - foco) * fraccionLibre;

            Vector3 mirada = foco + Vector3.up * 0.12f;
            if (puntoDeAtencionExtra.HasValue && pesoAtencionExtra > 0.001f)
            {
                Vector3 extra = puntoDeAtencionExtra.Value;
                mirada = Vector3.Lerp(mirada, extra, 0.34f * pesoAtencionExtra);
            }
            if (vistaArriba > 0.01f)
                mirada.y += Vector3.Distance(mirada, segura) * Mathf.Tan(vistaArriba * Mathf.Deg2Rad);

            Quaternion rotDestino = Quaternion.LookRotation((mirada - segura).normalized, Vector3.up);
            float fovDestino = fovSeguimientoCercano;

            // Al llegar desde un plano lejano (llegada en la explanada o plano breve de otro extremo),
            // realiza un corte limpio en lugar de arrastrar la cámara 25 m por la nave y empequeñecer la figura.
            bool corteDesdeLejos = Vector3.Distance(transform.position, segura) > 9.5f;
            if (inmediato || dt <= 0f || !inicializada || corteDesdeLejos)
            {
                if (corteDesdeLejos && !inmediato && inicializada && reducir)
                    FundidoDePapel.Instancia?.PulsoTransicion(0.12f);
                transform.SetPositionAndRotation(segura, rotDestino);
                cam.fieldOfView = fovDestino;
                velPosicion = Vector3.zero;
                velFov = 0f;
                posicionSinMuros = deseada;
                tiempoRetornoSuave = 0f;
                return;
            }

            float suavPos = tiempoRetornoSuave > 0f ? 0.34f : (reducir ? 0.18f : 0.22f);
            if (tiempoRetornoSuave > 0f) tiempoRetornoSuave = Mathf.Max(0f, tiempoRetornoSuave - dt);

            posicionSinMuros = Vector3.SmoothDamp(posicionSinMuros, deseada, ref velPosicion, suavPos, Mathf.Infinity, dt);
            Vector3 brazo = posicionSinMuros - foco;
            float distLibrePaso = (posicionSinMuros - deseada).sqrMagnitude < 1e-6f
                ? distLibreDeseada
                : OclusionCamara.DistanciaLibre(foco, posicionSinMuros, objetivo, radioCamara);
            float largoLibre = Mathf.Min(brazo.magnitude * fraccionLibre, distLibrePaso);
            Vector3 posFinal = foco + brazo.normalized * largoLibre;
            if (pesoManchaCamara > 0.05f)
            {
                float distPared = Vector3.Dot(posFinal - objetivo.position, normalMancha);
                float minExterior = 0.52f * pesoManchaCamara;
                if (distPared < minExterior)
                    posFinal += normalMancha * (minExterior - distPared);
            }
            transform.position = posFinal;

            Quaternion rotSuave = Quaternion.LookRotation((mirada - transform.position).normalized, Vector3.up);
            float kRot = reducir ? 10f : 8.5f;
            transform.rotation = Quaternion.Slerp(transform.rotation, rotSuave, 1f - Mathf.Exp(-kRot * dt));
            cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, fovDestino, ref velFov, suavPos, Mathf.Infinity, dt);
        }

        void ActualizarGuiado(float dt, bool inmediato)
        {
            encuadres.Sort((a, b) => a.Orden.CompareTo(b.Orden));
            Vector3 posFigura = objetivo.position;
            Vector3 foco = FocoFigura();

            EvaluarRecorrido(posFigura, out Vector3 desplazamiento, out Vector3 miradaRelativa, out float fovDestino, out Encuadre cercano);
            encuadreActual = cercano;

            // El modo guiado acompasa el avance de la figura conservando el ángulo, la altura y el lente de cada encuadre.
            float minDist = DistanciaMinimaEfectiva;
            Vector3 deseada = posFigura + desplazamiento;
            bool vistaLateral = !OclusionCamara.TryResolverEncuadre(
                foco, deseada, objetivo, radioCamara, margenObstaculo, minDist,
                OclusionCamara.MascaraPorDefecto, out Vector3 segura, out bool obstruida);
            if (vistaLateral)
            {
                segura = OclusionCamara.ResolverLateralORespaldo(
                    foco, deseada, objetivo, radioCamara, margenObstaculo, minDist,
                    OclusionCamara.MascaraPorDefecto);
                obstruida = true;
            }

            Vector3 miradaBase = posFigura + miradaRelativa;
            Vector3 miraFigura = foco + Vector3.up * 0.35f;
            Vector3 mirada = vistaLateral ? foco : Vector3.Lerp(miradaBase, miraFigura, obstruida ? 0.9f : pesoMiradaFigura);
            Quaternion rotDestino = Quaternion.LookRotation((mirada - segura).normalized, Vector3.up);

            if (inmediato || dt <= 0f || !inicializada)
            {
                transform.SetPositionAndRotation(segura, rotDestino);
                cam.fieldOfView = fovDestino;
                velPosicion = Vector3.zero;
                velFov = 0f;
                return;
            }

            Vector3 siguientePos = obstruida
                ? segura
                : Vector3.SmoothDamp(transform.position, segura, ref velPosicion, suavizadoGuiado, Mathf.Infinity, dt);
            bool vistaLateralPaso = !OclusionCamara.TryResolverEncuadre(
                foco, siguientePos, objetivo, radioCamara, margenObstaculo, minDist,
                OclusionCamara.MascaraPorDefecto, out Vector3 pasoSeguro, out bool obstruidaPaso);
            if (vistaLateralPaso)
            {
                pasoSeguro = OclusionCamara.ResolverLateralORespaldo(
                    foco, siguientePos, objetivo, radioCamara, margenObstaculo, minDist,
                    OclusionCamara.MascaraPorDefecto);
                obstruidaPaso = true;
            }
            if (obstruida || obstruidaPaso) velPosicion = Vector3.zero;
            transform.position = pasoSeguro;
            Vector3 miradaActual = (vistaLateral || vistaLateralPaso)
                ? foco
                : Vector3.Lerp(miradaBase, miraFigura, obstruida || obstruidaPaso ? 0.9f : pesoMiradaFigura);
            Quaternion rotSuave = Quaternion.LookRotation((miradaActual - transform.position).normalized, Vector3.up);
            transform.rotation = obstruida || obstruidaPaso
                ? rotSuave
                : Quaternion.Slerp(transform.rotation, rotSuave, 1f - Mathf.Exp(-7f * dt));
            cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, fovDestino, ref velFov, suavizadoGuiado, Mathf.Infinity, dt);
        }

        void EvaluarRecorrido(
            Vector3 posicion, out Vector3 desplazamiento, out Vector3 miradaRelativa,
            out float fov, out Encuadre cercano)
        {
            if (encuadres.Count == 1)
            {
                cercano = encuadres[0];
                desplazamiento = DesplazamientoGuiado(cercano);
                miradaRelativa = cercano.MiradaMundo - cercano.AnclaMundo;
                fov = cercano.CampoDeVision;
                return;
            }

            int mejor = 0;
            float mejorT = 0f;
            float menorDistSq = float.PositiveInfinity;

            for (int i = 0; i < encuadres.Count - 1; i++)
            {
                Vector3 a = encuadres[i].AnclaMundo;
                Vector3 b = encuadres[i + 1].AnclaMundo;
                Vector3 seg = b - a;
                float largoSq = seg.sqrMagnitude;
                float t = largoSq > 0.0001f ? Mathf.Clamp01(Vector3.Dot(posicion - a, seg) / largoSq) : 0f;
                Vector3 p = a + seg * t;
                float distSq = (posicion - p).sqrMagnitude;
                if (distSq < menorDistSq)
                {
                    menorDistSq = distSq;
                    mejor = i;
                    mejorT = t;
                }
            }

            Encuadre e0 = encuadres[mejor];
            Encuadre e1 = encuadres[mejor + 1];
            desplazamiento = Vector3.Lerp(DesplazamientoGuiado(e0), DesplazamientoGuiado(e1), mejorT);
            miradaRelativa = Vector3.Lerp(e0.MiradaMundo - e0.AnclaMundo, e1.MiradaMundo - e1.AnclaMundo, mejorT);
            fov = Mathf.Lerp(e0.CampoDeVision, e1.CampoDeVision, mejorT);
            cercano = mejorT < 0.5f ? e0 : e1;
        }

        Vector3 DesplazamientoGuiado(Encuadre e)
        {
            Vector3 rel = e.PosicionMundo - e.AnclaMundo;
            Vector3 plano = new(rel.x, 0f, rel.z);
            float dist = Mathf.Clamp(plano.magnitude * 0.55f, distanciaGuiadoMinima, distanciaGuiadoMaxima);
            Vector3 dirPlano = plano.sqrMagnitude > 0.001f ? plano.normalized : Vector3.back;
            float altura = Mathf.Clamp(rel.y * 0.85f, alturaGuiadoMinima, alturaGuiadoMaxima);
            return dirPlano * dist + Vector3.up * altura;
        }

        Encuadre ElegirEncuadre(Vector3 punto)
        {
            // Histéresis: mantiene el encuadre activo mientras la figura siga dentro de su volumen,
            // salvo que entre en otro de prioridad estrictamente mayor.
            if (encuadreActual && encuadres.Contains(encuadreActual) && encuadreActual.Contiene(punto))
            {
                Encuadre superior = encuadreActual;
                for (int i = 0; i < encuadres.Count; i++)
                {
                    Encuadre e = encuadres[i];
                    if (e.Prioridad > superior.Prioridad && e.Contiene(punto)) superior = e;
                }
                return superior;
            }

            Encuadre dentro = null;
            for (int i = 0; i < encuadres.Count; i++)
            {
                Encuadre e = encuadres[i];
                if (!e.Contiene(punto)) continue;
                if (!dentro || e.Prioridad > dentro.Prioridad || (e.Prioridad == dentro.Prioridad && e.Orden > dentro.Orden))
                    dentro = e;
            }
            if (dentro) return dentro;

            // Respaldo si la figura roza el borde exterior: el volumen más cercano.
            Encuadre masCercano = encuadres[0];
            float menor = masCercano.DistanciaAlVolumen(punto);
            for (int i = 1; i < encuadres.Count; i++)
            {
                float d = encuadres[i].DistanciaAlVolumen(punto);
                if (d < menor) { menor = d; masCercano = encuadres[i]; }
            }
            return masCercano;
        }

        void ActualizarSignoCercano()
        {
            if (!objetivo)
            {
                signoCercano = null;
                return;
            }

            Vector3 pos = objetivo.position;
            int vSignos = SignoEncuadrable.VersionActivos;
            if (Application.isPlaying
                && frameUltimoSignoCercano == Time.frameCount
                && versionSignosCache == vSignos
                && ReferenceEquals(ultimoObjetivoSigno, objetivo)
                && (pos - ultimaPosObjetivoSigno).sqrMagnitude < 1e-8f
                && (!signoCercano || !signoCercano.EncuadreDesactivado))
            {
                return;
            }

            frameUltimoSignoCercano = Time.frameCount;
            versionSignosCache = vSignos;
            ultimoObjetivoSigno = objetivo;
            ultimaPosObjetivoSigno = pos;
            signoCercano = null;

            IReadOnlyList<SignoEncuadrable> lista = SignoEncuadrable.Activos;
            if (lista.Count == 0 && !Application.isPlaying)
            {
                SignoEncuadrable.Recoger(signos);
                lista = signos;
            }
            float menorSq = float.PositiveInfinity;
            for (int i = 0; i < lista.Count; i++)
            {
                SignoEncuadrable s = lista[i];
                if (!s || !s.TryDistanciaHorizontalCuadradaSiAlAlcance(pos, out float dSq)) continue;
                if (dSq < menorSq) { menorSq = dSq; signoCercano = s; }
            }
        }

        bool IntentarEncuadreVecino(
            Vector3 foco, Encuadre origen, float minDist,
            out Encuadre vecino, out Vector3 segura, out bool obstruida)
        {
            vecino = null;
            segura = Vector3.zero;
            obstruida = false;
            if (!origen || encuadres.Count <= 1) return false;

            float mejorCosto = float.PositiveInfinity;
            for (int i = 0; i < encuadres.Count; i++)
            {
                Encuadre candidato = encuadres[i];
                if (!candidato || candidato == origen) continue;
                int saltoOrden = Mathf.Abs(candidato.Orden - origen.Orden);
                if (saltoOrden > 2) continue;

                float distCam = Vector3.Distance(candidato.PosicionMundo, foco);
                if (distCam < minDist || distCam > 42f) continue;

                if (!OclusionCamara.TryResolverEncuadre(
                        foco, candidato.PosicionMundo, objetivo, radioCamara, margenObstaculo, minDist,
                        OclusionCamara.MascaraPorDefecto, out Vector3 posCand, out bool obsCand))
                    continue;

                float costo = (obsCand ? 100f : 0f) + saltoOrden * 15f + distCam;
                if (costo < mejorCosto)
                {
                    mejorCosto = costo;
                    vecino = candidato;
                    segura = posCand;
                    obstruida = obsCand;
                }
            }
            return vecino != null;
        }

        Vector3 FocoFigura()
        {
            Vector3 baseFoco = objetivo.position + Vector3.up * Mathf.Lerp(alturaFocoFigura, 0.28f, pesoManchaCamara);
            if (pesoManchaCamara > 0.005f)
            {
                Vector3 avanceExterior = avanceManchaSuave - normalMancha * Mathf.Min(0f, Vector3.Dot(avanceManchaSuave, normalMancha));
                baseFoco += (normalMancha * 0.28f + avanceExterior * 0.92f) * pesoManchaCamara;
            }
            return baseFoco;
        }

        void ReiniciarGiro()
        {
            objetivoMargen = Vector2.zero;
            giroMargen = Vector2.zero;
            tiempoSinGiro = 0f;
        }

        static float NormalizarAngulo(float angulo) => angulo > 180f ? angulo - 360f : angulo;
    }
}
