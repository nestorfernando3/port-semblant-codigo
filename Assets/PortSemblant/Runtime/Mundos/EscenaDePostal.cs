using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PortSemblant.Mundos
{
    public enum EstadoEscenaPostal
    {
        Inactiva,
        EnCurso,
        FinalFijo,
    }

    public enum UsoPostal
    {
        Ninguno,
        Vendedora,
        Taller,
    }

    public readonly struct EventoDeEscenaPostal
    {
        public readonly string Nombre;
        public readonly float TiempoEscena;
        public readonly float TiempoJuego;
        public readonly bool EsSonido;
        public readonly bool EsColor;

        public EventoDeEscenaPostal(string nombre, float tiempoEscena, float tiempoJuego, bool esSonido, bool esColor)
        {
            Nombre = nombre;
            TiempoEscena = tiempoEscena;
            TiempoJuego = tiempoJuego;
            EsSonido = esSonido;
            EsColor = esColor;
        }
    }

    /// <summary>
    /// Coreografía visual y sonora de la postal de la vendedora en El Pasaje (Mundo 3),
    /// más reconstrucción inmediata de la composición fija final al cargar, volver o entrar al Regreso.
    /// No altera las reglas de guardado ni el encuadre interactivo previo a soltar.
    /// </summary>
    [DefaultExecutionOrder(8)]
    public sealed class EscenaDePostal : MonoBehaviour
    {
        public const string IdVendedora = "la-vendedora";
        public const string IdTaller = "taller-telon";
        public const float DuracionEscenaVendedora = 5.5f;
        public const float DuracionEscenaTaller = 5.0f;
        public const float DuracionEscena = DuracionEscenaVendedora;

        [Header("Vínculo de escena")]
        [SerializeField] SignoEnEscena signo;
        [SerializeField] bool compactoRegreso;

        [Header("Habitantes")]
        [SerializeField] HabitanteEnEscena vendedora;
        [SerializeField] HabitanteEnEscena taller;
        [SerializeField] HabitanteEnEscena fotografo;

        [Header("Objetos de la composición")]
        [SerializeField] Transform letreroPostal;
        [SerializeField] Transform caballetePostal;
        [SerializeField] Transform parteTelon;
        [SerializeField] Transform parteCarga;
        [SerializeField] Transform planoPostal;
        [SerializeField] Transform marcoAmpliable;
        [SerializeField] Transform originalRecorte;
        [SerializeField] Transform cestaMovible;
        [SerializeField] Transform cajonCesta;
        [SerializeField] Transform puntoAgarreAsa;
        [SerializeField] Transform puntoAgarreAsaI;
        [SerializeField] Transform alaMarcoIzquierda;
        [SerializeField] Transform puntoAgarreMontante;
        [SerializeField] Transform esquinaTelonPlegable;
        [SerializeField] Transform pivotePliegueTelon;
        [SerializeField] Transform puntoAgarreEsquina;
        [SerializeField] Transform puntoApoyoPliegue;
        [SerializeField] Transform puntoSujecionMarco;
        [SerializeField] Transform puntoExtremoRubrica;
        [SerializeField] Transform pinzaEsquina;
        [SerializeField] Transform[] segmentosTrazo1 = Array.Empty<Transform>();
        [SerializeField] Transform[] segmentosTrazo2 = Array.Empty<Transform>();
        [SerializeField] Transform parteFotografo;
        [SerializeField] Transform camaraInclinada;
        [SerializeField] Transform cabezaCamaraInclinable;
        [SerializeField] Transform puntoApoyoCamara;
        [SerializeField] Transform cubiertaLenteCamara;

        [Header("Zonas de color")]
        [SerializeField] ZonaDeColor zonaVendedora;
        [SerializeField] ZonaDeColor zonaTaller;

        [Header("Sonidos de acción")]
        [SerializeField] AudioClip clipObturador1;
        [SerializeField] AudioClip clipObturador2;
        [SerializeField] AudioClip clipMimbreRoce;
        [SerializeField] AudioClip clipCestaApoyo;
        [SerializeField] AudioClip clipMarcoAbrir;
        [SerializeField] AudioClip clipTelonTensar;
        [SerializeField] AudioClip clipPincelada1;
        [SerializeField] AudioClip clipPincelada2;
        [SerializeField] AudioClip clipEsquinaSujetar;

        // Poses base iniciales (capturadas al arrancar para cancelar y releer sin deriva).
        bool estadoBaseGuardado;
        Vector3 posBaseVendedora, posBaseTaller, posBaseFotografo;
        Quaternion rotBaseVendedora, rotBaseTaller, rotBaseFotografo;
        Vector3 posBaseCesta, posBaseRecorte, escalaBaseRecorte;
        Quaternion rotBaseCesta, rotBaseRecorte;
        Vector3 posBaseLetrero, posBaseCaballete, escalaBaseCaballete;
        Vector3 posBaseParteTelon, escalaBaseParteTelon;
        Vector3 posBasePlano, escalaBasePlano;
        Vector3 posBaseParteFotografo;
        Quaternion rotBaseParteFotografo;
        Vector3 posBaseZonaVendedora, posBaseZonaTaller;
        float alcanceBaseZonaVendedora = 6.2f;
        float alcanceBaseZonaTaller = 6.2f;

        // Estado de reproducción en curso.
        EstadoEscenaPostal estado = EstadoEscenaPostal.Inactiva;
        UsoPostal usoActivo = UsoPostal.Ninguno;
        float tiempoActual;
        float duracionUltimaAccion;
        int vecesReproducida;
        bool enModoReducirMovimiento;
        int composicionReducidaActual;
        bool transicionFundidoAplicada;
        float opacidadFundidoAlCambiarComposicion;
        bool palmaLevantada;
        bool palmaConfirmadaPorHuesos;
        float separacionPalmaCabeza;
        float avancePalmaHaciaFotografo;
        float alineacionPalmaConFotografo;
        bool colorEnManoIniciado;
        bool colorEnCalleIniciado;

        // Precalentado invisible de la variante _SOLOCONCOLOR_ON para evitar el destello de 1 fotograma en Metal/URP.
        GameObject muralPrecalentando;
        int fotogramasPrecalentadoMural;

        // Hitos disparados (garantiza un único disparo real por reproducción).
        bool hitoObturador1, hitoMimbre, hitoApoyoCesta, hitoMarcoAbrir, hitoColorMano, hitoPalma, hitoObturador2, hitoColorCalle;
        bool hitoTelonTensar, hitoPincelada1, hitoColorPincel, hitoPincelada2, hitoSujetar;
        bool hitoFundidoReducido;
        bool esperandoPicoFundido;
        int idSecuencia;
        float tiempoEsperandoPicoFundido;
        public bool EsperandoPicoFundido => esperandoPicoFundido;

        // Medición real de contacto mano-objeto, cerdas-trazo y dedos izquierdos sobre el doblez.
        float distanciaContactoActual = -1f;
        float maxDistanciaContactoRegistrada;
        int muestrasDeContacto;
        bool enContactoEsteFotograma;
        float distanciaCerdasActual = -1f;
        float maxDistanciaCerdasRegistrada;
        int muestrasContactoCerdasTrazo1;
        int muestrasContactoCerdasTrazo2;
        float separacionMunecaACerdas;
        float distanciaManoIzqPliegueActual = -1f;
        float maxDistanciaManoIzqPliegueRegistrada;
        int muestrasContactoManoPliegue;
        float separacionMunecaADedosI;

        // Cámara acercada y abandono sin bloqueo.
        GestorDeMundo gestorCache;
        CamaraCompuesta camaraCache;
        MovimientoFigura movimientoCache;
        SonidoSimulacro simulacroCache;
        ComportamientoMundo3 compVendedoraCache;
        ComportamientoMundo3 compTallerCache;
        ComportamientoMundo3 compFotografoCache;
        InputAction accionSalirCamara;
        bool finalFijoAplicado;
        int evaluacionesFinalFijo;
        AudioSource fuenteEfectos;
        bool camaraAcercadaActiva;
        bool esperandoSoltarMovimiento;
        bool observoCelebracion;
        int fotogramaInicioCamara = -1;
        Vector3 origenFiguraAlIniciar;

        readonly List<EventoDeEscenaPostal> eventosRegistrados = new();
        readonly HashSet<AudioClip> clipsRetenidos = new();
        readonly Dictionary<Renderer, (float valor, Color colorPropio)> valoresOriginalesRegreso = new();

        public EstadoEscenaPostal Estado => estado;
        public UsoPostal UsoActivo => usoActivo;
        public float TiempoActual => tiempoActual;
        public float DuracionActual => DuracionDeUso(usoActivo);
        public float DuracionUltimaAccion => duracionUltimaAccion;
        public int VecesReproducida => vecesReproducida;
        public bool EnModoReducirMovimiento => enModoReducirMovimiento;
        public int ComposicionReducidaActual => composicionReducidaActual;
        public bool TransicionFundidoAplicada => transicionFundidoAplicada;
        public float OpacidadFundidoAlCambiarComposicion => opacidadFundidoAlCambiarComposicion;
        public bool PalmaLevantada => palmaLevantada;
        public bool PalmaConfirmadaPorHuesos => palmaConfirmadaPorHuesos;
        public float SeparacionPalmaCabeza => separacionPalmaCabeza;
        public float AvancePalmaHaciaFotografo => avancePalmaHaciaFotografo;
        public float AlineacionPalmaConFotografo => alineacionPalmaConFotografo;
        public bool ColorEnManoIniciado => colorEnManoIniciado;
        public bool ColorEnCalleIniciado => colorEnCalleIniciado;
        public bool CamaraAcercadaActiva => camaraAcercadaActiva;
        public bool EnContactoActivo => enContactoEsteFotograma;
        public float DistanciaContactoActual => distanciaContactoActual;
        public float DistanciaCerdasActual => distanciaCerdasActual;
        public float MaxDistanciaCerdasRegistrada => maxDistanciaCerdasRegistrada;
        public int MuestrasContactoCerdasTrazo1 => muestrasContactoCerdasTrazo1;
        public int MuestrasContactoCerdasTrazo2 => muestrasContactoCerdasTrazo2;
        public int MuestrasContactoCerdas => muestrasContactoCerdasTrazo1 + muestrasContactoCerdasTrazo2;
        public float SeparacionMunecaACerdas => separacionMunecaACerdas;
        public float DistanciaManoIzqPliegueActual => distanciaManoIzqPliegueActual;
        public float MaxDistanciaManoIzqPliegueRegistrada => maxDistanciaManoIzqPliegueRegistrada;
        public int MuestrasContactoManoPliegue => muestrasContactoManoPliegue;
        public float SeparacionMunecaADedosI => separacionMunecaADedosI;
        public float MaxDistanciaContactoRegistrada => maxDistanciaContactoRegistrada;
        public int MuestrasDeContacto => muestrasDeContacto;
        public int EvaluacionesFinalFijoEnLateUpdate => evaluacionesFinalFijo;
        public IReadOnlyList<EventoDeEscenaPostal> EventosRegistrados => eventosRegistrados;

        public bool TodosLosClipsSonValidos =>
            ClipValido(clipObturador1) && ClipValido(clipObturador2)
            && ClipValido(clipMimbreRoce) && ClipValido(clipCestaApoyo)
            && ClipValido(clipMarcoAbrir) && ClipValido(clipTelonTensar)
            && ClipValido(clipPincelada1) && ClipValido(clipPincelada2)
            && ClipValido(clipEsquinaSujetar);

        static bool ClipValido(AudioClip c) => c && c.length > 0.01f;

        public SignoEnEscena Signo => signo;
        public Transform CestaMovible => cestaMovible;
        public Transform CajonCesta => cajonCesta;
        public Transform AlaMarcoIzquierda => alaMarcoIzquierda;
        public Transform EsquinaTelonPlegable => esquinaTelonPlegable;
        public Transform PuntoAgarreAsa => puntoAgarreAsa;
        public Transform PuntoAgarreMontante => puntoAgarreMontante;
        public Transform PuntoAgarreEsquina => puntoAgarreEsquina;
        public Transform PuntoApoyoPliegue => puntoApoyoPliegue;
        public Transform PuntoSujecionMarco => puntoSujecionMarco;
        public Transform PinzaEsquina => pinzaEsquina;
        public Transform OriginalRecorte => originalRecorte;
        public Transform CubiertaLenteCamara => cubiertaLenteCamara;
        public Transform CabezaCamaraInclinable => cabezaCamaraInclinable;
        public Transform ParteFotografo => parteFotografo;
        public HabitanteEnEscena Vendedora => vendedora;
        public HabitanteEnEscena Taller => taller;
        public HabitanteEnEscena Fotografo => fotografo;

        /// <summary>Inclinación real hacia el suelo (en grados, positiva hacia abajo) del eje óptico de la cámara.</summary>
        public float InclinacionCamaraGrados
        {
            get
            {
                Transform eje = camaraInclinada && camaraInclinada.gameObject.activeInHierarchy && cabezaCamaraInclinable
                    ? cabezaCamaraInclinable
                    : parteFotografo;
                if (!eje) return 0f;
                return Mathf.Asin(Mathf.Clamp(-eje.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            }
        }

        public static float DuracionDeUso(UsoPostal uso) =>
            uso == UsoPostal.Taller ? DuracionEscenaTaller : DuracionEscenaVendedora;

        public void Preparar(
            SignoEnEscena signoEscena,
            bool esCompactoRegreso,
            HabitanteEnEscena habVendedora,
            HabitanteEnEscena habTaller,
            HabitanteEnEscena habFotografo,
            Transform plano,
            Transform marco,
            Transform recorte,
            Transform cesta,
            Transform agarreAsa,
            Transform alaIzq,
            Transform agarreMontante,
            Transform esquinaTelon,
            Transform pivotePliegue,
            Transform agarreEsquina,
            Transform apoyoPliegue,
            Transform sujecionMarco,
            Transform pinza,
            Transform[] trazo1,
            Transform[] trazo2,
            Transform cubiertaCam,
            ZonaDeColor zonaVend,
            ZonaDeColor zonaTall,
            Transform letrero = null,
            Transform caballete = null,
            Transform telon = null,
            Transform carga = null,
            Transform cajon = null,
            Transform agarreAsaIzq = null,
            Transform extremoRubrica = null,
            Transform camBase = null,
            Transform camInclinada = null,
            Transform cabezaCam = null,
            Transform apoyoCam = null)
        {
            signo = signoEscena;
            compactoRegreso = esCompactoRegreso;
            vendedora = habVendedora;
            taller = habTaller;
            fotografo = habFotografo;
            letreroPostal = letrero;
            caballetePostal = caballete;
            parteTelon = telon;
            parteCarga = carga;
            planoPostal = plano;
            marcoAmpliable = marco;
            originalRecorte = recorte;
            cestaMovible = cesta;
            cajonCesta = cajon;
            puntoAgarreAsa = agarreAsa;
            puntoAgarreAsaI = agarreAsaIzq;
            alaMarcoIzquierda = alaIzq;
            puntoAgarreMontante = agarreMontante;
            esquinaTelonPlegable = esquinaTelon;
            pivotePliegueTelon = pivotePliegue;
            puntoAgarreEsquina = agarreEsquina;
            puntoApoyoPliegue = apoyoPliegue;
            puntoSujecionMarco = sujecionMarco;
            puntoExtremoRubrica = extremoRubrica;
            pinzaEsquina = pinza;
            segmentosTrazo1 = trazo1 ?? Array.Empty<Transform>();
            segmentosTrazo2 = trazo2 ?? Array.Empty<Transform>();
            parteFotografo = camBase;
            camaraInclinada = camInclinada;
            cabezaCamaraInclinable = cabezaCam;
            puntoApoyoCamara = apoyoCam;
            cubiertaLenteCamara = cubiertaCam;
            zonaVendedora = zonaVend;
            zonaTaller = zonaTall;
        }

        public void PrepararSonidos(
            AudioClip obt1, AudioClip obt2, AudioClip mimbre, AudioClip apoyoCesta,
            AudioClip marcoAbrir, AudioClip telonTensar, AudioClip pincel1, AudioClip pincel2, AudioClip sujetar)
        {
            clipObturador1 = obt1;
            clipObturador2 = obt2;
            clipMimbreRoce = mimbre;
            clipCestaApoyo = apoyoCesta;
            clipMarcoAbrir = marcoAbrir;
            clipTelonTensar = telonTensar;
            clipPincelada1 = pincel1;
            clipPincelada2 = pincel2;
            clipEsquinaSujetar = sujetar;
        }

        void Awake()
        {
            GuardarEstadoBase();
            AsegurarFuenteEfectos();
            AplicarVisualEstadoInicial();
        }

        void OnEnable()
        {
            GuardarEstadoBase();
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionSalirCamara;
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccionSalirCamara;
            ReconstruirAccionSalirCamara();
            if (signo)
            {
                signo.AlAplicarRehecho -= AlSignoAplicarRehecho;
                signo.AlAplicarRehecho += AlSignoAplicarRehecho;
                signo.AlRetirarRehecho -= AlSignoRetirarRehecho;
                signo.AlRetirarRehecho += AlSignoRetirarRehecho;
            }
            RetenerSonidos();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionSalirCamara;
            LiberarAccionSalirCamara();
            if (signo)
            {
                signo.AlAplicarRehecho -= AlSignoAplicarRehecho;
                signo.AlRetirarRehecho -= AlSignoRetirarRehecho;
            }
            if (camaraAcercadaActiva)
            {
                CamaraCompuesta cam = ObtenerCamara();
                if (cam && cam.EnPlanoBreve) cam.SaltarPlanoBreve();
            }
            AbandonarCamara(sinRestaurarPlano: true);
            RestaurarContrasteRegreso();
            LiberarSonidos();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionSalirCamara;
            LiberarAccionSalirCamara();
        }

        void ReconstruirAccionSalirCamara()
        {
            bool activar = isActiveAndEnabled;
            LiberarAccionSalirCamara();
            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string tec = mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Teclado);
            string man = mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Mando);
            accionSalirCamara = new InputAction("SalirCamaraPostal", InputActionType.Button);
            accionSalirCamara.AddBinding(string.IsNullOrEmpty(tec) ? "<Keyboard>/escape" : tec);
            accionSalirCamara.AddBinding(string.IsNullOrEmpty(man) ? "<Gamepad>/buttonEast" : man);
            if (activar) accionSalirCamara.Enable();
        }

        void LiberarAccionSalirCamara()
        {
            if (accionSalirCamara == null) return;
            accionSalirCamara.Disable();
            accionSalirCamara.Dispose();
            accionSalirCamara = null;
        }

        ComportamientoMundo3 ObtenerCompVendedora() =>
            compVendedoraCache ? compVendedoraCache : (vendedora ? compVendedoraCache = vendedora.GetComponentInChildren<ComportamientoMundo3>(true) : null);

        ComportamientoMundo3 ObtenerCompTaller() =>
            compTallerCache ? compTallerCache : (taller ? compTallerCache = taller.GetComponentInChildren<ComportamientoMundo3>(true) : null);

        ComportamientoMundo3 ObtenerCompFotografo() =>
            compFotografoCache ? compFotografoCache : (fotografo ? compFotografoCache = fotografo.GetComponentInChildren<ComportamientoMundo3>(true) : null);

        void Update()
        {
            if (!Application.isPlaying) return;
            if (!camaraAcercadaActiva && estado != EstadoEscenaPostal.EnCurso) return;
            if (EstaPausadaPorMenu()) return;

            if (camaraAcercadaActiva)
                ComprobarAbandonoCamara();

            if (estado != EstadoEscenaPostal.EnCurso) return;

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            AvanzarSecuencia(dt);
        }

        void LateUpdate()
        {
            if (estado == EstadoEscenaPostal.Inactiva)
            {
                finalFijoAplicado = false;
                return;
            }

            float dur = DuracionDeUso(usoActivo);
            if (estado == EstadoEscenaPostal.EnCurso)
            {
                finalFijoAplicado = false;
                if (!colorEnManoIniciado) SilenciarSimulacroSiExiste();
                if (enModoReducirMovimiento)
                    AplicarPoseYContacto(composicionReducidaActual == 0 ? 0f : dur, registrarContacto: composicionReducidaActual == 1);
                else
                    AplicarPoseYContacto(tiempoActual, registrarContacto: true);
            }
            else if (estado == EstadoEscenaPostal.FinalFijo && !finalFijoAplicado)
            {
                finalFijoAplicado = true;
                evaluacionesFinalFijo++;
                AplicarPoseYContacto(dur, registrarContacto: false);
            }
        }

        /// <summary>
        /// Calcula la cámara acercada al soltar: recorta el piso superior y el exceso de suelo
        /// para que marco nuevo o telón, cesta, personas y cámara ocupen cerca del 80 % del ancho en 16:9.
        /// </summary>
        public void ObtenerEncuadreAcercado(out Vector3 posMundo, out Vector3 miradaMundo, out float fov)
        {
            Vector3 posLocal = compactoRegreso
                ? new Vector3(-0.30f, 1.56f, 8.15f)
                : new Vector3(-0.38f, 1.62f, 8.45f);
            Vector3 miraLocal = compactoRegreso
                ? new Vector3(-0.30f, 1.38f, 0.55f)
                : new Vector3(-0.38f, 1.42f, 0.55f);
            posMundo = transform.TransformPoint(posLocal);
            miradaMundo = transform.TransformPoint(miraLocal);
            fov = 33f;
        }

        /// <summary>
        /// Posiciona y orienta de inmediato la escena en un instante exacto para capturas puntuales.
        /// </summary>
        public void AplicarEstadoEnTiempoParaCaptura(string idPersona, float segundos, bool activarColorSiCorresponde = false)
        {
            GuardarEstadoBase();
            UsoPostal uso = ResolverUso(idPersona);
            if (uso == UsoPostal.Ninguno) return;

            float dur = DuracionDeUso(uso);
            CancelarSecuenciaEnCurso(restaurarBase: true);
            usoActivo = uso;
            tiempoActual = Mathf.Clamp(segundos, 0f, dur);
            estado = tiempoActual >= dur ? EstadoEscenaPostal.FinalFijo : EstadoEscenaPostal.EnCurso;
            enModoReducirMovimiento = false;
            PausarHabitantesBase(true);

            AplicarGeometriaEnTiempo(usoActivo, tiempoActual);
            if (activarColorSiCorresponde)
                SincronizarColorParaCaptura(usoActivo, tiempoActual);
            AplicarPoseYContacto(tiempoActual, registrarContacto: true);
            if (compactoRegreso) AplicarContrasteRegreso();
        }

        /// <summary>
        /// Reconstruye la composición fija final directamente desde <c>idPersona</c> sin reproducir la animación
        /// ni guardar tiempos intermedios (usado al cargar partida, volver al mundo o entrar al Regreso).
        /// </summary>
        public void AplicarComposicionFinalInmediata(string idPersona)
        {
            GuardarEstadoBase();
            UsoPostal uso = ResolverUso(idPersona);
            if (uso == UsoPostal.Ninguno)
            {
                RestaurarEstadoInicial();
                return;
            }

            float dur = DuracionDeUso(uso);
            CancelarSecuenciaEnCurso(restaurarBase: true);
            usoActivo = uso;
            tiempoActual = dur;
            estado = EstadoEscenaPostal.FinalFijo;
            finalFijoAplicado = true;
            evaluacionesFinalFijo = 1;
            enModoReducirMovimiento = false;
            composicionReducidaActual = 1;
            palmaLevantada = uso == UsoPostal.Vendedora;
            colorEnManoIniciado = true;
            colorEnCalleIniciado = true;

            PausarHabitantesBase(true);
            RestaurarOrigenesDeZonas();
            AplicarGeometriaEnTiempo(usoActivo, dur);
            AplicarPoseYContacto(dur, registrarContacto: false);
            if (compactoRegreso) AplicarContrasteRegreso();
        }

        /// <summary>Devuelve todos los objetos, personajes y zonas al estado previo a soltar.</summary>
        public void RestaurarEstadoInicial()
        {
            GuardarEstadoBase();
            CancelarSecuenciaEnCurso(restaurarBase: true);
            RestaurarContrasteRegreso();
            estado = EstadoEscenaPostal.Inactiva;
            usoActivo = UsoPostal.Ninguno;
            tiempoActual = 0f;
            palmaLevantada = false;
            colorEnManoIniciado = false;
            colorEnCalleIniciado = false;
            enModoReducirMovimiento = false;
            composicionReducidaActual = 0;
            transicionFundidoAplicada = false;
            opacidadFundidoAlCambiarComposicion = 0f;
            palmaConfirmadaPorHuesos = false;
            separacionPalmaCabeza = 0f;
            avancePalmaHaciaFotografo = 0f;
            alineacionPalmaConFotografo = 0f;
            distanciaContactoActual = -1f;
            distanciaCerdasActual = -1f;
            maxDistanciaCerdasRegistrada = 0f;
            muestrasContactoCerdasTrazo1 = 0;
            muestrasContactoCerdasTrazo2 = 0;
            separacionMunecaACerdas = 0f;
            distanciaManoIzqPliegueActual = -1f;
            maxDistanciaManoIzqPliegueRegistrada = 0f;
            muestrasContactoManoPliegue = 0;
            separacionMunecaADedosI = 0f;
            maxDistanciaContactoRegistrada = 0f;
            muestrasDeContacto = 0;
            enContactoEsteFotograma = false;
            eventosRegistrados.Clear();
        }

        /// <summary>Abandona el encuadre acercado sin bloquear al jugador y permite seguir caminando.</summary>
        public void AbandonarCamara(bool sinRestaurarPlano = false, bool actualizarInmediato = false)
        {
            if (!camaraAcercadaActiva) return;
            camaraAcercadaActiva = false;
            observoCelebracion = false;

            CamaraCompuesta cam = ObtenerCamara();
            if (!sinRestaurarPlano && cam)
            {
                if (cam.EnPlanoBreve) cam.SaltarPlanoBreve();
                if (cam.EstaCelebrando) cam.CancelarCelebracion();
                if (actualizarInmediato) cam.Actualizar(0f, inmediato: true);
            }

            MovimientoFigura mov = ObtenerMovimiento();
            if (mov && !EstaPausadaPorMenu() && (!cam || !cam.EstaEncuadrando))
                mov.Bloqueado = false;
        }

        void AlSignoAplicarRehecho(SignoEnEscena origen, string idPersona, bool inmediato)
        {
            if (origen != signo) return;
            if (inmediato)
            {
                AplicarComposicionFinalInmediata(idPersona);
                return;
            }
            IniciarSecuencia(idPersona);
        }

        void AlSignoRetirarRehecho(SignoEnEscena origen)
        {
            if (origen != signo) return;
            RestaurarEstadoInicial();
        }

        void IniciarSecuencia(string idPersona)
        {
            GuardarEstadoBase();
            UsoPostal uso = ResolverUso(idPersona);
            if (uso == UsoPostal.Ninguno) return;

            CancelarSecuenciaEnCurso(restaurarBase: true);
            usoActivo = uso;
            estado = EstadoEscenaPostal.EnCurso;
            finalFijoAplicado = false;
            evaluacionesFinalFijo = 0;
            tiempoActual = 0f;
            duracionUltimaAccion = 0f;
            vecesReproducida++;
            enModoReducirMovimiento = OpcionesDelJuego.ReducirMovimiento;
            composicionReducidaActual = 0;
            transicionFundidoAplicada = false;
            opacidadFundidoAlCambiarComposicion = 0f;
            palmaLevantada = false;
            palmaConfirmadaPorHuesos = false;
            separacionPalmaCabeza = 0f;
            avancePalmaHaciaFotografo = 0f;
            alineacionPalmaConFotografo = 0f;
            colorEnManoIniciado = false;
            colorEnCalleIniciado = false;
            distanciaContactoActual = -1f;
            distanciaCerdasActual = -1f;
            maxDistanciaCerdasRegistrada = 0f;
            muestrasContactoCerdasTrazo1 = 0;
            muestrasContactoCerdasTrazo2 = 0;
            separacionMunecaACerdas = 0f;
            distanciaManoIzqPliegueActual = -1f;
            maxDistanciaManoIzqPliegueRegistrada = 0f;
            muestrasContactoManoPliegue = 0;
            separacionMunecaADedosI = 0f;
            maxDistanciaContactoRegistrada = 0f;
            muestrasDeContacto = 0;
            enContactoEsteFotograma = false;
            eventosRegistrados.Clear();
            ReiniciarHitos();

            PausarHabitantesBase(true);
            RestaurarOrigenesDeZonas();
            SilenciarSimulacroSiExiste();
            IniciarPrecalentadoMural(usoActivo);

            AplicarGeometriaEnTiempo(usoActivo, 0f);
            AplicarPoseYContacto(0f, registrarContacto: false);
            ActivarCamaraAcercada();

            DispararHitosHasta(0f);
        }

        void AvanzarSecuencia(float dt)
        {
            float dur = DuracionDeUso(usoActivo);
            tiempoActual = Mathf.Min(tiempoActual + dt, dur);
            ActualizarPrecalentadoMural(tiempoActual);

            if (enModoReducirMovimiento)
            {
                if (!hitoFundidoReducido && tiempoActual >= dur * 0.5f)
                {
                    hitoFundidoReducido = true;
                    AplicarTransicionReducidaAlFinal();
                }
                if (esperandoPicoFundido)
                {
                    // Usa el mismo reloj sin escala que FundidoDePapel para no agotar la espera antes del pico bajo captureFramerate.
                    tiempoEsperandoPicoFundido += Time.unscaledDeltaTime;
                    if (tiempoEsperandoPicoFundido >= 1.0f)
                    {
                        esperandoPicoFundido = false;
                        DetenerPrecalentadoMural();
                        composicionReducidaActual = 1;
                        AplicarGeometriaEnTiempo(usoActivo, dur);
                        AplicarPoseYContacto(dur, registrarContacto: true);
                    }
                    else if (tiempoActual > dur - 0.15f)
                    {
                        tiempoActual = dur - 0.15f;
                    }
                }
            }
            else
            {
                AplicarGeometriaEnTiempo(usoActivo, tiempoActual);
                ActualizarColorProgresivoLocal(usoActivo, tiempoActual);
            }

            DispararHitosHasta(tiempoActual);

            if (tiempoActual >= dur && !esperandoPicoFundido)
            {
                DetenerPrecalentadoMural();
                duracionUltimaAccion = tiempoActual;
                estado = EstadoEscenaPostal.FinalFijo;
                finalFijoAplicado = false;
                composicionReducidaActual = 1;
                AplicarGeometriaEnTiempo(usoActivo, dur);
                if (!colorEnCalleIniciado)
                    ExpandirColorACalle(usoActivo);
                RegistrarEvento("final_fijo", esSonido: false, esColor: false);
            }
        }

        void AplicarTransicionReducidaAlFinal()
        {
            float dur = DuracionDeUso(usoActivo);
            int miSecuencia = idSecuencia;
            FundidoDePapel fundido = FundidoDePapel.Instancia;
            if (!fundido) fundido = FundidoDePapel.Asegurar();

            void CambiarAComposicionFinal()
            {
                if (!this || miSecuencia != idSecuencia) return;
                esperandoPicoFundido = false;
                if (estado == EstadoEscenaPostal.Inactiva) return;
                DetenerPrecalentadoMural();
                float opActual = fundido ? fundido.Opacidad : 0f;
                opacidadFundidoAlCambiarComposicion = opActual;
                if (opActual >= 0.80f)
                {
                    transicionFundidoAplicada = true;
                    RegistrarEvento("fundido_papel_reducido", esSonido: false, esColor: false);
                }
                composicionReducidaActual = 1;
                AplicarGeometriaEnTiempo(usoActivo, dur);
                AplicarPoseYContacto(dur, registrarContacto: true);
            }

            if (fundido && fundido.isActiveAndEnabled)
            {
                esperandoPicoFundido = true;
                tiempoEsperandoPicoFundido = 0f;
                fundido.PulsoTransicion(0.14f, CambiarAComposicionFinal);
            }
            else
            {
                CambiarAComposicionFinal();
            }
        }

        void IniciarPrecalentadoMural(UsoPostal uso)
        {
            DetenerPrecalentadoMural();
            if (!signo) return;
            string id = uso == UsoPostal.Taller ? IdTaller : IdVendedora;
            GameObject visual = signo.BuscarVariante(id)?.visualRehecho;
            if (!visual || visual.activeSelf) return;

            // Activa brevemente el mural escalado a 0,001 y oculto dentro del tablero opaco MarcoAmpliablePostal
            // para compilar en GPU la variante _SOLOCONCOLOR_ON antes de que nazca el color (evita 1 fotograma sin recorte).
            muralPrecalentando = visual;
            fotogramasPrecalentadoMural = 0;
            visual.transform.localPosition = new Vector3(0f, 0f, -0.046f);
            visual.transform.localScale = Vector3.one * 0.001f;
            visual.SetActive(true);
        }

        void ActualizarPrecalentadoMural(float t)
        {
            if (!muralPrecalentando) return;
            fotogramasPrecalentadoMural++;
            if (fotogramasPrecalentadoMural >= 3 || t >= 2.20f)
                DetenerPrecalentadoMural();
        }

        void DetenerPrecalentadoMural()
        {
            if (!muralPrecalentando) return;
            muralPrecalentando.SetActive(false);
            muralPrecalentando.transform.localPosition = Vector3.zero;
            muralPrecalentando.transform.localScale = Vector3.one;
            muralPrecalentando = null;
            fotogramasPrecalentadoMural = 0;
        }

        void DispararHitosHasta(float t)
        {
            if (usoActivo == UsoPostal.Vendedora)
            {
                if (!hitoObturador1 && t >= 0f)
                {
                    hitoObturador1 = true;
                    ReproducirSonido("obturador_1", clipObturador1, 0.72f);
                }
                if (!hitoMimbre && t >= 1.00f)
                {
                    hitoMimbre = true;
                    ReproducirSonido("mimbre_roce", clipMimbreRoce, 0.78f);
                }
                if (!hitoApoyoCesta && t >= 2.72f)
                {
                    hitoApoyoCesta = true;
                    ReproducirSonido("cesta_apoyo", clipCestaApoyo, 0.82f);
                }
                if (!hitoMarcoAbrir && t >= 2.95f)
                {
                    hitoMarcoAbrir = true;
                    ReproducirSonido("marco_abrir", clipMarcoAbrir, 0.76f);
                }
                if (!hitoColorMano && t >= 3.00f)
                {
                    hitoColorMano = true;
                    IniciarColorEnContacto(UsoPostal.Vendedora);
                }
                // La palma se comprueba y registra por posición y orientación real de los huesos en AplicarPersonasVendedora.
                if (!hitoObturador2 && t >= 4.92f && hitoPalma)
                {
                    hitoObturador2 = true;
                    ReproducirSonido("obturador_2", clipObturador2, 0.80f);
                }
                if (!hitoColorCalle && t >= 4.96f && hitoObturador2)
                {
                    hitoColorCalle = true;
                    ExpandirColorACalle(UsoPostal.Vendedora);
                }
            }
            else if (usoActivo == UsoPostal.Taller)
            {
                if (!hitoObturador1 && t >= 0f)
                {
                    hitoObturador1 = true;
                    ReproducirSonido("obturador_1", clipObturador1, 0.72f);
                }
                if (!hitoTelonTensar && t >= 1.10f)
                {
                    hitoTelonTensar = true;
                    ReproducirSonido("telon_tensar", clipTelonTensar, 0.80f);
                }
                if (!hitoPincelada1 && t >= 2.55f)
                {
                    hitoPincelada1 = true;
                    ReproducirSonido("pincelada_1", clipPincelada1, 0.82f);
                }
                if (!hitoColorPincel && t >= 2.58f)
                {
                    hitoColorPincel = true;
                    IniciarColorEnContacto(UsoPostal.Taller);
                }
                if (!hitoPincelada2 && t >= 3.30f)
                {
                    hitoPincelada2 = true;
                    ReproducirSonido("pincelada_2", clipPincelada2, 0.80f);
                }
                if (!hitoSujetar && t >= 4.25f)
                {
                    hitoSujetar = true;
                    ReproducirSonido("esquina_sujetar", clipEsquinaSujetar, 0.78f);
                    ExpandirColorACalle(UsoPostal.Taller);
                }
            }
        }

        void IniciarColorEnContacto(UsoPostal uso)
        {
            DetenerPrecalentadoMural();
            colorEnManoIniciado = true;
            if (uso == UsoPostal.Vendedora && zonaVendedora)
            {
                if (puntoAgarreMontante)
                    zonaVendedora.transform.position = puntoAgarreMontante.position;
                zonaVendedora.Preparar(
                    signo?.BuscarVariante(IdVendedora)?.visualRehecho,
                    zonaVendedora.Impresos,
                    zonaVendedora.Paleta,
                    3.80f,
                    TecnicaDeColor.Acrilico);
                zonaVendedora.Fijar(0.55f);
                RegistrarEvento("color_mano", esSonido: false, esColor: true);
            }
            else if (uso == UsoPostal.Taller && zonaTaller)
            {
                Vector3 origenPincel = segmentosTrazo1 is { Length: > 0 } && segmentosTrazo1[0]
                    ? segmentosTrazo1[0].position
                    : (puntoApoyoPliegue ? puntoApoyoPliegue.position : transform.TransformPoint(posBaseZonaTaller));
                zonaTaller.transform.position = origenPincel;
                zonaTaller.Preparar(
                    signo?.BuscarVariante(IdTaller)?.visualRehecho,
                    zonaTaller.Impresos,
                    zonaTaller.Paleta,
                    2.85f,
                    TecnicaDeColor.Acrilico);
                zonaTaller.Fijar(0.35f);
                RegistrarEvento("color_pincel", esSonido: false, esColor: true);
            }
            else if (signo)
            {
                signo.IniciarColorVisualRetrasado(inmediato: false);
                RegistrarEvento(uso == UsoPostal.Vendedora ? "color_mano" : "color_pincel", esSonido: false, esColor: true);
            }
        }

        void ActualizarColorProgresivoLocal(UsoPostal uso, float t)
        {
            if (!colorEnManoIniciado || colorEnCalleIniciado) return;

            if (uso == UsoPostal.Vendedora && zonaVendedora)
            {
                if (puntoAgarreMontante)
                    zonaVendedora.transform.position = puntoAgarreMontante.position;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.00f, 4.65f, t));
                zonaVendedora.Fijar(Mathf.Lerp(0.55f, 6.20f, u));
            }
            else if (uso == UsoPostal.Taller && zonaTaller)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.58f, 4.15f, t));
                zonaTaller.Fijar(Mathf.Lerp(0.65f, 5.20f, u));
            }
        }

        void ExpandirColorACalle(UsoPostal uso)
        {
            if (colorEnCalleIniciado) return;
            DetenerPrecalentadoMural();
            colorEnCalleIniciado = true;

            if (uso == UsoPostal.Vendedora && zonaVendedora)
            {
                zonaVendedora.transform.localPosition = posBaseZonaVendedora;
                zonaVendedora.Preparar(
                    signo?.BuscarVariante(IdVendedora)?.visualRehecho,
                    zonaVendedora.Impresos,
                    zonaVendedora.Paleta,
                    alcanceBaseZonaVendedora,
                    TecnicaDeColor.Acrilico);
                if (enModoReducirMovimiento) zonaVendedora.Fijar(zonaVendedora.Total);
                else zonaVendedora.Fijar(Mathf.Max(zonaVendedora.Tiempo, 3.6f));
            }
            else if (uso == UsoPostal.Taller && zonaTaller)
            {
                zonaTaller.transform.localPosition = posBaseZonaTaller;
                zonaTaller.Preparar(
                    signo?.BuscarVariante(IdTaller)?.visualRehecho,
                    zonaTaller.Impresos,
                    zonaTaller.Paleta,
                    alcanceBaseZonaTaller,
                    TecnicaDeColor.Acrilico);
                if (enModoReducirMovimiento) zonaTaller.Fijar(zonaTaller.Total);
                else zonaTaller.Fijar(Mathf.Max(zonaTaller.Tiempo, 2.2f));
            }
            else if (signo)
            {
                signo.IniciarColorVisualRetrasado(inmediato: enModoReducirMovimiento);
            }

            RegistrarEvento("color_calle", esSonido: false, esColor: true);
        }

        void SincronizarColorParaCaptura(UsoPostal uso, float t)
        {
            ZonaDeColor activa = uso == UsoPostal.Vendedora ? zonaVendedora : zonaTaller;
            ZonaDeColor otra = uso == UsoPostal.Vendedora ? zonaTaller : zonaVendedora;
            if (otra) otra.Retirar();
            if (!activa) return;

            float dur = DuracionDeUso(uso);
            if (uso == UsoPostal.Vendedora)
            {
                if (t < 3.00f)
                {
                    activa.Retirar();
                }
                else if (t < 4.96f)
                {
                    if (puntoAgarreMontante) activa.transform.position = puntoAgarreMontante.position;
                    activa.Preparar(signo?.BuscarVariante(IdVendedora)?.visualRehecho, activa.Impresos, activa.Paleta, 3.80f, TecnicaDeColor.Acrilico);
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.00f, 4.65f, t));
                    activa.Fijar(Mathf.Lerp(0.55f, 6.20f, u));
                }
                else
                {
                    activa.transform.localPosition = posBaseZonaVendedora;
                    activa.Preparar(signo?.BuscarVariante(IdVendedora)?.visualRehecho, activa.Impresos, activa.Paleta, alcanceBaseZonaVendedora, TecnicaDeColor.Acrilico);
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.96f, dur, t));
                    activa.Fijar(Mathf.Lerp(3.2f, activa.Total, u));
                }
            }
            else
            {
                if (t < 2.58f)
                {
                    activa.Retirar();
                }
                else if (t < 4.25f)
                {
                    Vector3 orig = segmentosTrazo1 is { Length: > 0 } && segmentosTrazo1[0]
                        ? segmentosTrazo1[0].position
                        : transform.TransformPoint(posBaseZonaTaller);
                    activa.transform.position = orig;
                    activa.Preparar(signo?.BuscarVariante(IdTaller)?.visualRehecho, activa.Impresos, activa.Paleta, 2.85f, TecnicaDeColor.Acrilico);
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.58f, 4.15f, t));
                    activa.Fijar(Mathf.Lerp(0.35f, 3.95f, u));
                }
                else
                {
                    activa.transform.localPosition = posBaseZonaTaller;
                    activa.Preparar(signo?.BuscarVariante(IdTaller)?.visualRehecho, activa.Impresos, activa.Paleta, alcanceBaseZonaTaller, TecnicaDeColor.Acrilico);
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.25f, dur, t));
                    activa.Fijar(Mathf.Lerp(3.2f, activa.Total, u));
                }
            }
        }

        // ---- Geometría física de ambos usos ----

        void AplicarGeometriaEnTiempo(UsoPostal uso, float t)
        {
            OcultarTrozosIntermediosDelPlano();

            if (uso == UsoPostal.Vendedora)
            {
                if (esquinaTelonPlegable) esquinaTelonPlegable.gameObject.SetActive(false);
                if (cubiertaLenteCamara) cubiertaLenteCamara.gameObject.SetActive(false);
                if (camaraInclinada) camaraInclinada.gameObject.SetActive(false);
                ActivarRenderersDe(parteFotografo, true);

                // Cajón soporte visible dentro del hueco del nuevo marco desde el arranque del uso 1.
                if (cajonCesta) cajonCesta.gameObject.SetActive(true);
                if (parteCarga) parteCarga.gameObject.SetActive(false);

                // 1,00 a 2,05 s: arrastre de la cesta por el suelo; 2,05 a 2,75 s: subida al cajón con dos manos.
                Vector3 posPieCajon = new(1.42f, 0f, 0.72f);
                Vector3 posSobreCajon = cajonCesta
                    ? new Vector3(cajonCesta.localPosition.x, 0.38f, cajonCesta.localPosition.z)
                    : new Vector3(0.86f, 0.38f, 0.68f);

                if (cestaMovible)
                {
                    // Al tomar el asa (0,90 a 2,70 s) la cesta gira hacia -76° para ofrecer cada empuñadura frente a su hombro
                    // (sin cruzar los brazos) y al posarla sobre el cajón (2,70 a 2,85 s) queda orientada de frente (-8°) dentro del marco.
                    Quaternion rotCarga = Quaternion.Euler(0f, -76f, 0f);
                    Quaternion rotFinal = Quaternion.Euler(0f, -8f, 0f);
                    if (t < 2.05f)
                    {
                        float uArr = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.00f, 2.05f, t));
                        float uGiro = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 1.04f, t));
                        Vector3 p = Vector3.Lerp(posBaseCesta, posPieCajon, uArr);
                        p.y += Mathf.Sin(uArr * Mathf.PI) * 0.035f;
                        cestaMovible.localPosition = p;
                        cestaMovible.localRotation = Quaternion.Slerp(rotBaseCesta, rotCarga, uGiro);
                    }
                    else
                    {
                        float uAlz = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.05f, 2.72f, t));
                        float uAsentar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.70f, 2.86f, t));
                        Vector3 p = Vector3.Lerp(posPieCajon, posSobreCajon, uAlz);
                        p.y += Mathf.Sin(uAlz * Mathf.PI) * 0.24f;
                        cestaMovible.localPosition = p;
                        cestaMovible.localRotation = Quaternion.Slerp(rotCarga, rotFinal, uAsentar);
                    }
                }

                // 2,85 a 4,35 s: el telón deja sitio desplazándose y encogiéndose a la derecha (-X),
                // mientras el marco grande vacío de madera clara (1,9 x 2,3 m) se abre hacia la izquierda (+X).
                float uMarco = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.85f, 4.35f, t));
                float despDer = compactoRegreso ? -1.04f : -1.16f;
                if (letreroPostal)
                    letreroPostal.localPosition = posBaseLetrero + new Vector3(despDer * uMarco, 0f, 0f);
                if (planoPostal)
                {
                    planoPostal.localPosition = posBasePlano;
                    planoPostal.localScale = new Vector3(
                        Mathf.Lerp(escalaBasePlano.x, escalaBasePlano.x * 0.60f, uMarco),
                        escalaBasePlano.y,
                        escalaBasePlano.z);
                }
                if (caballetePostal)
                {
                    caballetePostal.localPosition = posBaseCaballete + new Vector3(despDer * uMarco, 0f, 0f);
                    caballetePostal.localScale = new Vector3(
                        Mathf.Lerp(escalaBaseCaballete.x, escalaBaseCaballete.x * 0.68f, uMarco),
                        escalaBaseCaballete.y,
                        escalaBaseCaballete.z);
                }
                if (parteTelon)
                {
                    parteTelon.localPosition = posBaseParteTelon + new Vector3(despDer * uMarco, 0f, 0f);
                    parteTelon.localScale = new Vector3(
                        Mathf.Lerp(escalaBaseParteTelon.x, escalaBaseParteTelon.x * 0.68f, uMarco),
                        escalaBaseParteTelon.y,
                        escalaBaseParteTelon.z);
                }

                if (alaMarcoIzquierda)
                {
                    alaMarcoIzquierda.gameObject.SetActive(uMarco > 0.005f);
                    alaMarcoIzquierda.localRotation = Quaternion.Euler(0f, Mathf.Lerp(62f, -6f, uMarco), 0f);
                    alaMarcoIzquierda.localScale = new Vector3(Mathf.Lerp(0.30f, 1f, uMarco), 1f, 1f);
                }

                // Postal impresa pequeña, ladeada y fuera del marco nuevo (en el telón desplazado a la derecha).
                if (originalRecorte)
                {
                    Vector3 destRecorte = new(-0.92f, -0.22f, 0.006f);
                    originalRecorte.localPosition = Vector3.Lerp(posBaseRecorte, destRecorte, uMarco);
                    originalRecorte.localRotation = Quaternion.Slerp(rotBaseRecorte, Quaternion.Euler(0f, 0f, -10f), uMarco);
                    originalRecorte.localScale = Vector3.Lerp(escalaBaseRecorte, new Vector3(0.42f, 0.28f, 0.28f), uMarco);
                }

                // 3,00 a 4,55 s: la cámara sobre trípode gira y apunta directamente al marco nuevo y a la vendedora.
                float uCam = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.00f, 4.55f, t));
                if (parteFotografo)
                {
                    Vector3 posCamApuntando = compactoRegreso
                        ? new Vector3(-2.35f, 0f, 0.94f)
                        : new Vector3(-2.38f, 0f, 0.96f);
                    Quaternion rotCamApuntando = Quaternion.Euler(0f, 94f, 0f);
                    parteFotografo.localPosition = Vector3.Lerp(posBaseParteFotografo, posCamApuntando, uCam);
                    parteFotografo.localRotation = Quaternion.Slerp(rotBaseParteFotografo, rotCamApuntando, uCam);
                }
            }
            else if (uso == UsoPostal.Taller)
            {
                // En uso del taller: telón en su sitio, cesta fuera del cuadro, cajón y marco nuevo ocultos.
                RestaurarTelonYCaballeteBase();
                if (cajonCesta) cajonCesta.gameObject.SetActive(false);
                if (parteCarga) parteCarga.gameObject.SetActive(true);
                if (cestaMovible)
                {
                    cestaMovible.localPosition = posBaseCesta;
                    cestaMovible.localRotation = rotBaseCesta;
                }
                if (alaMarcoIzquierda) alaMarcoIzquierda.gameObject.SetActive(false);

                // Postal impresa subordinada pequeña a la derecha del lienzo.
                if (originalRecorte)
                {
                    float uPliegueRec = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.10f, 2.45f, t));
                    originalRecorte.localPosition = Vector3.Lerp(posBaseRecorte, new Vector3(-0.78f, -0.22f, 0.006f), uPliegueRec);
                    originalRecorte.localRotation = Quaternion.Slerp(rotBaseRecorte, Quaternion.Euler(0f, 0f, -11f), uPliegueRec);
                    originalRecorte.localScale = Vector3.Lerp(escalaBaseRecorte, Vector3.one * 0.28f, uPliegueRec);
                }

                // 1,10 a 2,45 s: la esquina curva de tela se dobla hacia delante mostrando el reverso claro y su caída.
                float uPliegue = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.10f, 2.45f, t));
                if (esquinaTelonPlegable)
                {
                    esquinaTelonPlegable.gameObject.SetActive(uPliegue > 0.005f);
                    if (pivotePliegueTelon)
                    {
                        pivotePliegueTelon.localRotation = Quaternion.Euler(0f, Mathf.Lerp(46f, 0f, uPliegue), 0f);
                        float esc = Mathf.Lerp(0.45f, 1f, uPliegue);
                        pivotePliegueTelon.localScale = new Vector3(esc, esc, 1f);
                    }
                }

                // 2,55 a 3,25 s: entrada, bucle y cuerpo de la rúbrica; 3,30 a 3,95 s: remate diagonal continuo.
                ActualizarSegmentosTrazo(segmentosTrazo1, Mathf.InverseLerp(2.55f, 3.25f, t));
                ActualizarSegmentosTrazo(segmentosTrazo2, Mathf.InverseLerp(3.30f, 3.95f, t));

                // 4,10 a 4,45 s: pinza de madera sujeta la esquina firmada al borde.
                if (pinzaEsquina)
                {
                    float uPinza = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.10f, 4.45f, t));
                    pinzaEsquina.gameObject.SetActive(uPinza > 0.05f);
                    pinzaEsquina.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, uPinza);
                }

                // 3,75 a 4,75 s: la cámara gira a perfil y se inclina de verdad hacia el suelo (54°).
                float uBaja = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.75f, 4.75f, t));
                if (camaraInclinada && cabezaCamaraInclinable)
                {
                    bool usarInclinable = uBaja > 0.02f;
                    ActivarRenderersDe(parteFotografo, !usarInclinable);
                    camaraInclinada.gameObject.SetActive(usarInclinable);
                    if (usarInclinable)
                    {
                        Vector3 posCam = compactoRegreso
                            ? new Vector3(-2.45f, 0f, 0.72f)
                            : new Vector3(-2.62f, 0f, 0.36f);
                        camaraInclinada.localPosition = Vector3.Lerp(posBaseParteFotografo, posCam, uBaja);
                        camaraInclinada.localRotation = Quaternion.Slerp(rotBaseParteFotografo, Quaternion.Euler(0f, 62f, 0f), uBaja);
                        cabezaCamaraInclinable.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 54f, uBaja), 0f, 0f);
                    }
                }
                else if (parteFotografo)
                {
                    parteFotografo.localPosition = posBaseParteFotografo;
                    parteFotografo.localRotation = rotBaseParteFotografo;
                }

                if (cubiertaLenteCamara)
                    cubiertaLenteCamara.gameObject.SetActive(uBaja > 0.25f && (!camaraInclinada || !camaraInclinada.gameObject.activeSelf));
            }
        }

        // ---- Coreografía de personas e IK de contacto ----

        void AplicarPoseYContacto(float t, bool registrarContacto)
        {
            enContactoEsteFotograma = false;
            float distanciaFrame = -1f;
            float distanciaCerdasFrame = -1f;
            float distanciaPliegueFrame = -1f;

            if (usoActivo == UsoPostal.Vendedora)
                AplicarPersonasVendedora(t, ref enContactoEsteFotograma, ref distanciaFrame);
            else if (usoActivo == UsoPostal.Taller)
                AplicarPersonasTaller(t, registrarContacto, ref enContactoEsteFotograma, ref distanciaFrame, ref distanciaCerdasFrame, ref distanciaPliegueFrame);

            if (distanciaCerdasFrame >= 0f)
                distanciaCerdasActual = distanciaCerdasFrame;
            if (distanciaPliegueFrame >= 0f)
                distanciaManoIzqPliegueActual = distanciaPliegueFrame;

            if (enContactoEsteFotograma && distanciaFrame >= 0f)
            {
                distanciaContactoActual = distanciaFrame;
                if (registrarContacto)
                {
                    muestrasDeContacto++;
                    if (distanciaFrame > maxDistanciaContactoRegistrada)
                        maxDistanciaContactoRegistrada = distanciaFrame;
                }
            }
        }

        void AplicarPersonasVendedora(float t, ref bool enContacto, ref float distContacto)
        {
            Vector3 posCestaActual = cestaMovible ? cestaMovible.localPosition : new Vector3(0.88f, 0.44f, 0.68f);

            // 1. La vendedora:
            //    0-0,85 s rompe pose y mira la cesta;
            //    0,85-2,75 s toma la cesta con las dos manos, la arrastra y la sube al cajón;
            //    2,75-4,35 s entra dentro del marco nuevo y abre el montante izquierdo con la mano derecha;
            //    4,35-5,50 s queda de tres cuartos dentro del marco, mano derecha en el montante y brazo izquierdo
            //    extendido con palma abierta hacia quien fotografía, separado de cabeza y torso.
            if (vendedora)
            {
                Vector3 posInicio = posBaseVendedora;
                Vector3 posDetrasCesta = new(posCestaActual.x + 0.32f, 0f, posCestaActual.z + 0.02f);

                Vector3 posLoc;
                float yawLoc;
                PoseArticulada pose;
                Vector3? miradaMundo = null;
                Vector3? ikD = null, ikI = null, poloD = null, poloI = null;
                float pesoIkD = 0f, pesoIkI = 0f;

                if (t < 0.85f)
                {
                    float u = Mathf.SmoothStep(0f, 1f, t / 0.85f);
                    posLoc = Vector3.Lerp(posInicio, new Vector3(posBaseCesta.x + 0.32f, 0f, posBaseCesta.z + 0.08f), u * 0.85f);
                    yawLoc = Mathf.LerpAngle(rotBaseVendedora.eulerAngles.y, -86f, u);
                    pose = GestosMundo3.EvaluarVendedoraAlerta(Mathf.Sin(u * Mathf.PI));
                    if (cestaMovible) miradaMundo = cestaMovible.position + Vector3.up * 0.55f;
                }
                else if (t < 2.80f)
                {
                    float uLlegar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 1.04f, t));
                    float uArrastre = Mathf.InverseLerp(1.00f, 2.05f, t);
                    float uAlzar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.05f, 2.72f, t));
                    posLoc = t < 1.04f
                        ? Vector3.Lerp(new Vector3(posBaseCesta.x + 0.32f, 0f, posBaseCesta.z + 0.08f), posDetrasCesta, uLlegar)
                        : posDetrasCesta;
                    yawLoc = -88f;
                    pose = GestosMundo3.EvaluarVendedoraAgachada(uArrastre, uAlzar);
                    if (cestaMovible) miradaMundo = cestaMovible.position + Vector3.up * 0.50f;

                    float uAgarre = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.90f, 1.04f, t));
                    float uSoltar = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.68f, 2.80f, t));
                    float pesoManos = Mathf.Min(uAgarre, uSoltar);
                    if (puntoAgarreAsa)
                    {
                        pesoIkD = pesoManos;
                        ikD = puntoAgarreAsa.position;
                        poloD = transform.TransformPoint(posLoc + new Vector3(0.18f, 1.02f, 0.36f));
                    }
                    Transform agarreIzq = puntoAgarreAsaI ? puntoAgarreAsaI : puntoAgarreAsa;
                    if (agarreIzq)
                    {
                        pesoIkI = pesoManos;
                        ikI = agarreIzq.position;
                        poloI = transform.TransformPoint(posLoc + new Vector3(0.18f, 1.02f, -0.32f));
                    }
                }
                else
                {
                    float uMarco = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.85f, 4.35f, t));
                    float uPasoMarco = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.80f, 3.00f, t));
                    float uPalma = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.35f, 4.72f, t));

                    // Acompaña el montante izquierdo mientras abre el marco y queda de cuerpo entero dentro del rectángulo
                    // (1,9 x 2,3 m), de tres cuartos hacia la cámara de fotos (-X) y sin tapar la cesta.
                    Vector3 montanteLocal = puntoAgarreMontante
                        ? transform.InverseTransformPoint(puntoAgarreMontante.position)
                        : new Vector3(2.12f, 1.32f, 1.06f);
                    float sepX = Mathf.Lerp(-0.10f, 0.50f, uMarco);
                    float zMin = Mathf.Lerp(0.42f, 0.62f, uMarco);
                    float zMax = Mathf.Lerp(0.76f, 0.84f, uMarco);
                    Vector3 posAcompana = new(
                        Mathf.Clamp(montanteLocal.x - sepX, 0.82f, 1.72f),
                        0f,
                        Mathf.Clamp(montanteLocal.z + Mathf.Lerp(0.18f, -0.28f, uMarco), zMin, zMax));
                    posLoc = t < 3.00f ? Vector3.Lerp(posDetrasCesta, posAcompana, uPasoMarco) : posAcompana;
                    // Tres cuartos abierto hacia quien fotografía (-X) y hacia la cámara del jugador (+Z).
                    yawLoc = Mathf.LerpAngle(-88f, -54f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.80f, 3.60f, t)));
                    pose = GestosMundo3.EvaluarVendedoraSosteniendoMarco(uPalma);

                    Vector3 destinoFoto = fotografo
                        ? fotografo.transform.position + Vector3.up * 1.54f
                        : (parteFotografo ? parteFotografo.position + Vector3.up * 1.50f : transform.TransformPoint(new Vector3(-2.6f, 1.50f, 0.90f)));
                    miradaMundo = t >= 4.20f ? destinoFoto : (puntoAgarreMontante ? puntoAgarreMontante.position : destinoFoto);

                    // Mano derecha (lado izquierdo en pantalla, +X) agarra limpiamente el canto interior del montante.
                    if (puntoAgarreMontante)
                    {
                        pesoIkD = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.85f, 3.00f, t));
                        ikD = puntoAgarreMontante.position;
                        poloD = transform.TransformPoint(posLoc + new Vector3(0.28f, 1.12f, 0.14f));
                    }

                    // Brazo izquierdo (lado derecho en pantalla, -X) bien extendido hacia quien fotografía,
                    // alto sobre la cesta y claramente separado de cabeza y torso en silueta.
                    if (uPalma > 0.01f)
                    {
                        pesoIkI = uPalma;
                        ikI = transform.TransformPoint(posLoc + new Vector3(-0.68f, 1.50f, 0.22f));
                        poloI = transform.TransformPoint(posLoc + new Vector3(-0.34f, 1.24f, 0.04f));
                    }
                }

                vendedora.transform.localPosition = posLoc;
                vendedora.transform.localRotation = Quaternion.Euler(0f, yawLoc, 0f);

                ComportamientoMundo3 compV = ObtenerCompVendedora();
                if (compV)
                {
                    compV.FijarCoreografia(
                        pose, 1f, miradaMundo,
                        ikManoD: ikD, pesoIkD: pesoIkD, poloD: poloD,
                        ikManoI: ikI, pesoIkI: pesoIkI, poloI: poloI,
                        escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true);
                    compV.AplicarPoseAhora();

                    if (t >= 1.05f && t <= 2.70f && puntoAgarreAsa && pesoIkD >= 0.99f)
                    {
                        enContacto = true;
                        float dD = Vector3.Distance(compV.PosicionManoDMundo, puntoAgarreAsa.position);
                        float dI = puntoAgarreAsaI && pesoIkI >= 0.99f
                            ? Vector3.Distance(compV.PosicionManoIMundo, puntoAgarreAsaI.position)
                            : dD;
                        distContacto = Mathf.Max(dD, dI);
                    }
                    else if (t >= 3.00f && puntoAgarreMontante && pesoIkD >= 0.99f)
                    {
                        enContacto = true;
                        distContacto = Vector3.Distance(compV.PosicionManoDMundo, puntoAgarreMontante.position);
                    }

                    ComprobarYRegistrarPalmaPorHuesos(compV, t);
                }
            }

            // 2. Taller del telón: apartado completamente fuera del marco nuevo y fuera de los bordes de encuadre.
            if (taller)
            {
                float uRet = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 1.30f, t));
                Vector3 posDescansoTaller = compactoRegreso
                    ? new Vector3(-5.25f, 0f, -2.10f)
                    : new Vector3(6.60f, 0f, -2.10f);
                Quaternion rotDescansoTaller = compactoRegreso
                    ? Quaternion.Euler(0f, 24f, 0f)
                    : Quaternion.Euler(0f, -34f, 0f);
                taller.transform.localPosition = Vector3.Lerp(posBaseTaller, posDescansoTaller, uRet);
                taller.transform.localRotation = Quaternion.Slerp(rotBaseTaller, rotDescansoTaller, uRet);
                ComportamientoMundo3 compT = ObtenerCompTaller();
                if (compT)
                {
                    compT.FijarCoreografia(
                        GestosMundo3.EvaluarTallerDescanso(), 1f,
                        vendedora ? vendedora.transform.position + Vector3.up * 1.55f : (Vector3?)null,
                        escObjD: 1f, escObjI: 1f, sinGravedadObjetos: true);
                    compT.AplicarPoseAhora();
                }
            }

            // 3. Quien fotografía: gira con la cámara hacia el marco nuevo y se inclina sobre el visor con cabeza despejada,
            //    accionando el obturador al levantarse la palma de la vendedora (4,92 s).
            if (fotografo)
            {
                float uCam = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.00f, 4.55f, t));
                float uIncl = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.20f, 4.88f, t));
                float pulso = Mathf.Exp(-Mathf.Pow((t - 4.92f) / 0.14f, 2f));

                Vector3 posFotIni = new(-3.16f, 0f, 0.35f);
                Vector3 posFotNuevo = compactoRegreso
                    ? new Vector3(-3.26f, 0f, 1.00f)
                    : new Vector3(-3.28f, 0f, 1.02f);
                fotografo.transform.localPosition = Vector3.Lerp(posFotIni, posFotNuevo, uCam);
                fotografo.transform.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 54f, 0f), Quaternion.Euler(0f, 88f, 0f), uCam);

                Vector3? ikCamI = null, ikCamD = null;
                float pesoCam = uCam;
                if (parteFotografo && pesoCam > 0.05f)
                {
                    // Mano izquierda en la caja trasera de la cámara, mano derecha en la perilla/obturador.
                    ikCamI = parteFotografo.TransformPoint(new Vector3(-0.20f, 1.46f, -0.26f));
                    ikCamD = parteFotografo.TransformPoint(new Vector3(0.20f, 1.34f, -0.02f));
                }

                ComportamientoMundo3 compF = ObtenerCompFotografo();
                if (compF)
                {
                    compF.FijarCoreografia(
                        GestosMundo3.EvaluarFotografoPreparado(pulso, uIncl), 1f,
                        vendedora ? vendedora.transform.position + Vector3.up * 1.55f : (Vector3?)null,
                        ikManoD: ikCamD, pesoIkD: pesoCam, poloD: transform.TransformPoint(fotografo.transform.localPosition + new Vector3(0.10f, 1.15f, -0.45f)),
                        ikManoI: ikCamI, pesoIkI: pesoCam, poloI: transform.TransformPoint(fotografo.transform.localPosition + new Vector3(0.10f, 1.25f, 0.45f)),
                        escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true);
                    compF.AplicarPoseAhora();
                }
            }
        }

        void ComprobarYRegistrarPalmaPorHuesos(ComportamientoMundo3 compV, float t)
        {
            if (!compV || !vendedora) return;
            Vector3 posManoI = compV.PosicionManoIMundo;
            Transform anteI = compV.Esqueleto.ObtenerTransform("Antebrazo.I");
            Vector3 posCodoI = anteI ? anteI.position : posManoI;
            Vector3 posCabeza = compV.PosicionCabezaMundo;

            Vector3 relLocal = transform.InverseTransformPoint(posManoI) - transform.InverseTransformPoint(posCabeza);
            float sepXZ = new Vector2(relLocal.x, relLocal.z).magnitude;
            float haciaFoto = -relLocal.x;

            Vector3 dirHaciaFoto = fotografo
                ? (fotografo.transform.position - vendedora.transform.position)
                : (parteFotografo ? (parteFotografo.position - vendedora.transform.position) : transform.TransformDirection(Vector3.left));
            dirHaciaFoto.y = 0f;
            if (dirHaciaFoto.sqrMagnitude > 1e-4f) dirHaciaFoto.Normalize();

            Vector3 dirAntebrazo = posManoI - posCodoI;
            dirAntebrazo.y = 0f;
            float alineacion = dirAntebrazo.sqrMagnitude > 1e-4f
                ? Vector3.Dot(dirAntebrazo.normalized, dirHaciaFoto)
                : 0f;

            bool alturaCorrecta = posManoI.y >= posCabeza.y - 0.36f && posManoI.y <= posCabeza.y + 0.30f;

            separacionPalmaCabeza = sepXZ;
            avancePalmaHaciaFotografo = haciaFoto;
            alineacionPalmaConFotografo = alineacion;

            bool geometriaValida = t >= 4.45f && sepXZ >= 0.42f && haciaFoto >= 0.34f && alineacion >= 0.55f && alturaCorrecta;
            palmaConfirmadaPorHuesos = geometriaValida;

            if (!hitoPalma && estado == EstadoEscenaPostal.EnCurso && geometriaValida)
            {
                hitoPalma = true;
                palmaLevantada = true;
                RegistrarEvento("palma_levantada", esSonido: false, esColor: false);
            }
        }

        void AplicarPersonasTaller(float t, bool registrarContacto, ref bool enContacto, ref float distContacto, ref float distCerdas, ref float distPliegue)
        {
            // 1. La vendedora abandona la pose y queda apartada fuera del telón sin quedar cortada por el borde.
            if (vendedora)
            {
                float uDesc = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 1.00f, t));
                Vector3 posDescVend = compactoRegreso
                    ? new Vector3(4.65f, 0f, 1.35f)
                    : new Vector3(4.85f, 0f, 1.30f);
                vendedora.transform.localPosition = Vector3.Lerp(posBaseVendedora, posDescVend, uDesc);
                vendedora.transform.localRotation = Quaternion.Slerp(rotBaseVendedora, Quaternion.Euler(0f, -44f, 0f), uDesc);
                ComportamientoMundo3 compV = ObtenerCompVendedora();
                if (compV)
                {
                    compV.FijarCoreografia(
                        GestosMundo3.EvaluarVendedoraDescanso(), 1f,
                        taller ? taller.transform.position + Vector3.up * 1.65f : (Vector3?)null,
                        escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true);
                    compV.AplicarPoseAhora();
                }
            }

            // 2. Quien pintó el telón:
            //    0-1 s se vuelve hacia la tela;
            //    1-2,5 s pliega la esquina curva hacia delante;
            //    2,5-4 s apoya los dedos izquierdos sobre el doblez curvo de la tela y traza con las cerdas del pincel la rúbrica;
            //    4-5 s queda de tres cuartos abierto a cámara, dedos izquierdos apoyados sobre el doblez de la tela
            //    y mano derecha con el pincel levantado junto al final de la rúbrica.
            if (taller)
            {
                Vector3 agarreLocal = puntoAgarreEsquina
                    ? transform.InverseTransformPoint(puntoAgarreEsquina.position)
                    : new Vector3(1.88f, 1.72f, 0.88f);
                Vector3 posEnPliegue = new(agarreLocal.x + 0.30f, 0f, agarreLocal.z + 0.28f);

                Vector3 posFirmando = new(1.96f, 0f, 1.08f);
                Vector3 posFinalTresCuartos = new(1.96f, 0f, 1.08f);

                float uAcercar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 1.00f, t));
                float uFirmar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.35f, 2.55f, t));
                float uFinal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.95f, 4.25f, t));

                Vector3 posLoc = t < 2.35f
                    ? Vector3.Lerp(posBaseTaller, posEnPliegue, uAcercar)
                    : (t < 3.95f ? Vector3.Lerp(posEnPliegue, posFirmando, uFirmar) : Vector3.Lerp(posFirmando, posFinalTresCuartos, uFinal));
                // Orientación de tres cuartos abierta a cámara (-62°) para que cabeza quede despejada y ambas manos se recorten sobre el reverso claro.
                float yawLoc = Mathf.LerpAngle(rotBaseTaller.eulerAngles.y, -62f, uAcercar);

                taller.transform.localPosition = posLoc;
                taller.transform.localRotation = Quaternion.Euler(0f, yawLoc, 0f);

                Vector3? ikI = null, ikD = null, poloI = null, poloD = null;
                float pesoIkI = 0f, pesoIkD = 0f;
                bool usarPuntaPincel = false;
                bool usarPuntaDedosI = false;
                Vector3? apuntePincelMundo = null;
                Vector3? apunteDedosIMundo = null;
                Vector3? miradaMundo = null;

                if (t >= 1.00f && t < 2.50f && puntoAgarreEsquina)
                {
                    pesoIkI = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.00f, 1.15f, t));
                    ikI = puntoAgarreEsquina.position;
                    poloI = transform.TransformPoint(posLoc + new Vector3(-0.08f, 1.32f, -0.35f));
                    miradaMundo = puntoAgarreEsquina.position;
                }
                else if (t >= 2.50f && t < 4.00f)
                {
                    if (puntoApoyoPliegue)
                    {
                        pesoIkI = 1f;
                        ikI = puntoApoyoPliegue.position;
                        usarPuntaDedosI = true;
                        apunteDedosIMundo = transform.TransformDirection(new Vector3(-0.55f, 0.68f, -0.48f));
                        poloI = transform.TransformPoint(posLoc + new Vector3(-0.18f, 1.48f, -0.18f));
                    }

                    Vector3? puntoPincel = t < 3.28f
                        ? MuestrearCurvaTrazo(segmentosTrazo1, Mathf.Clamp01(Mathf.InverseLerp(2.55f, 3.25f, t)))
                        : MuestrearCurvaTrazo(segmentosTrazo2, Mathf.Clamp01(Mathf.InverseLerp(3.30f, 3.95f, t)));

                    if (puntoPincel.HasValue)
                    {
                        pesoIkD = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.45f, 2.55f, t));
                        ikD = puntoPincel.Value;
                        usarPuntaPincel = true;
                        apuntePincelMundo = transform.TransformDirection(new Vector3(-0.88f, 0.28f, -0.38f));
                        poloD = transform.TransformPoint(posLoc + new Vector3(0.08f, 1.24f, 0.42f));
                        miradaMundo = puntoPincel.Value;
                    }
                }
                else if (t >= 4.00f)
                {
                    // Dedos izquierdos apoyados sobre el doblez curvo de la tela; mano derecha levantada con el pincel
                    // junto al final de la rúbrica, ambas recortadas con claridad sobre el reverso crema.
                    if (puntoSujecionMarco)
                    {
                        pesoIkI = 1f;
                        ikI = puntoSujecionMarco.position;
                        usarPuntaDedosI = true;
                        apunteDedosIMundo = transform.TransformDirection(new Vector3(-0.55f, 0.68f, -0.48f));
                        poloI = transform.TransformPoint(posLoc + new Vector3(-0.18f, 1.48f, -0.18f));
                    }
                    Vector3? puntaFinal = puntoExtremoRubrica
                        ? puntoExtremoRubrica.position + transform.TransformDirection(new Vector3(0.10f, 0.06f, 0.06f))
                        : MuestrearCurvaTrazo(segmentosTrazo2, 1f);
                    if (puntaFinal.HasValue)
                    {
                        pesoIkD = 1f;
                        ikD = puntaFinal.Value;
                        usarPuntaPincel = true;
                        apuntePincelMundo = transform.TransformDirection(new Vector3(-0.72f, 0.48f, -0.50f));
                        poloD = transform.TransformPoint(posLoc + new Vector3(0.08f, 1.18f, 0.48f));
                        miradaMundo = puntaFinal.Value;
                    }
                }
                else if (puntoAgarreEsquina)
                {
                    miradaMundo = puntoAgarreEsquina.position;
                }

                ComportamientoMundo3 compT = ObtenerCompTaller();
                if (compT)
                {
                    float inclin = t >= 1.0f ? 1f : Mathf.SmoothStep(0f, 1f, t);
                    compT.FijarCoreografia(
                        GestosMundo3.EvaluarTallerEnTelon(inclin, t >= 4.00f), 1f, miradaMundo,
                        ikManoD: ikD, pesoIkD: pesoIkD, poloD: poloD,
                        ikManoI: ikI, pesoIkI: pesoIkI, poloI: poloI,
                        escObjD: 0.72f, escObjI: 0.001f, sinGravedadObjetos: true,
                        ikConPuntaObjetoD: usarPuntaPincel,
                        apunteObjetoDMundo: apuntePincelMundo,
                        ikConPuntaManoI: usarPuntaDedosI,
                        apunteManoIMundo: apunteDedosIMundo);
                    compT.AplicarPoseAhora();

                    float sepCerdas = Vector3.Distance(compT.PosicionManoDMundo, compT.PosicionPuntaObjetoDMundo);
                    if (sepCerdas > separacionMunecaACerdas) separacionMunecaACerdas = sepCerdas;
                    float sepDedos = Vector3.Distance(compT.PosicionManoIMundo, compT.PosicionPuntaDedosIMundo);
                    if (sepDedos > separacionMunecaADedosI) separacionMunecaADedosI = sepDedos;

                    if (t >= 1.15f && t <= 2.45f && puntoAgarreEsquina && pesoIkI >= 0.99f)
                    {
                        enContacto = true;
                        distContacto = Vector3.Distance(compT.PosicionManoIMundo, puntoAgarreEsquina.position);
                    }
                    else if (t >= 2.55f && t <= 3.95f && puntoApoyoPliegue && ikD.HasValue && pesoIkI >= 0.99f && pesoIkD >= 0.99f)
                    {
                        enContacto = true;
                        float dDedosPliegue = Vector3.Distance(compT.PosicionPuntaDedosIMundo, puntoApoyoPliegue.position);
                        float dCerdas = Vector3.Distance(compT.PosicionPuntaObjetoDMundo, ikD.Value);
                        distPliegue = dDedosPliegue;
                        distCerdas = dCerdas;
                        distContacto = Mathf.Max(dDedosPliegue, dCerdas);

                        if (registrarContacto)
                        {
                            if (t <= 3.25f) muestrasContactoCerdasTrazo1++;
                            else if (t >= 3.30f) muestrasContactoCerdasTrazo2++;
                            if (dCerdas > maxDistanciaCerdasRegistrada) maxDistanciaCerdasRegistrada = dCerdas;

                            muestrasContactoManoPliegue++;
                            if (dDedosPliegue > maxDistanciaManoIzqPliegueRegistrada) maxDistanciaManoIzqPliegueRegistrada = dDedosPliegue;
                        }
                    }
                    else if (t >= 4.00f && puntoSujecionMarco && pesoIkI >= 0.99f)
                    {
                        enContacto = true;
                        float dDedosPliegue = Vector3.Distance(compT.PosicionPuntaDedosIMundo, puntoSujecionMarco.position);
                        distPliegue = dDedosPliegue;
                        distContacto = dDedosPliegue;

                        if (registrarContacto)
                        {
                            muestrasContactoManoPliegue++;
                            if (dDedosPliegue > maxDistanciaManoIzqPliegueRegistrada) maxDistanciaManoIzqPliegueRegistrada = dDedosPliegue;
                        }
                    }
                }
            }

            // 3. Quien fotografía inclina la cámara hacia el suelo y apoya una mano sobre ella con cabeza y brazo despejados.
            if (fotografo)
            {
                float uBaja = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.75f, 4.75f, t));
                Vector3 posInicioFot = new(-3.16f, 0f, 0.38f);
                Vector3 posApoyoFot = compactoRegreso
                    ? new Vector3(-3.08f, 0f, 0.86f)
                    : new Vector3(-3.26f, 0f, 0.48f);
                fotografo.transform.localPosition = Vector3.Lerp(posInicioFot, posApoyoFot, uBaja);
                fotografo.transform.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 54f, 0f), Quaternion.Euler(0f, 64f, 0f), uBaja);

                Vector3? ikApoyoI = null;
                float pesoApoyoI = 0f;
                if (uBaja > 0.10f && puntoApoyoCamara && camaraInclinada && camaraInclinada.gameObject.activeInHierarchy)
                {
                    pesoApoyoI = uBaja;
                    ikApoyoI = puntoApoyoCamara.position;
                }

                ComportamientoMundo3 compF = ObtenerCompFotografo();
                if (compF)
                {
                    PoseArticulada pFoto = PoseArticulada.MezclarPorCadena(
                        GestosMundo3.EvaluarFotografoPreparado(0f),
                        GestosMundo3.EvaluarFotografoBajaCamara(),
                        uBaja, uBaja, uBaja);
                    Vector3? miraFot = uBaja > 0.45f && puntoApoyoCamara
                        ? puntoApoyoCamara.position + Vector3.down * 0.45f
                        : (taller ? taller.transform.position + Vector3.up * 1.55f : (Vector3?)null);
                    compF.FijarCoreografia(
                        pFoto, 1f, miraFot,
                        ikManoI: ikApoyoI, pesoIkI: pesoApoyoI,
                        poloI: transform.TransformPoint(fotografo.transform.localPosition + new Vector3(-0.14f, 1.24f, 0.36f)),
                        escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true);
                    compF.AplicarPoseAhora();
                }
            }
        }

        // ---- Cámara acercada y abandono inmediato con teclado, ratón y mando ----

        void ActivarCamaraAcercada()
        {
            CamaraCompuesta cam = ObtenerCamara();
            if (!cam) return;

            ObtenerEncuadreAcercado(out Vector3 pos, out Vector3 mira, out float fov);
            cam.MostrarPlanoBreve(pos, mira, fov, DuracionDeUso(usoActivo) + 0.85f, saltable: true);

            camaraAcercadaActiva = true;
            observoCelebracion = cam.EstaCelebrando;
            fotogramaInicioCamara = Time.frameCount;
            MovimientoFigura mov = ObtenerMovimiento();
            origenFiguraAlIniciar = mov ? mov.transform.position : Vector3.zero;
            Gamepad man = Gamepad.current;
            bool manMov = man != null && man.leftStick.ReadValue().sqrMagnitude > 0.20f;
            esperandoSoltarMovimiento = manMov || (mov && mov.EntradaActual.sqrMagnitude > 0.12f);
        }

        void ComprobarAbandonoCamara()
        {
            if (EstaPausadaPorMenu()) return;
            CamaraCompuesta cam = ObtenerCamara();
            if (!cam)
            {
                camaraAcercadaActiva = false;
                return;
            }

            if (cam.EstaCelebrando) observoCelebracion = true;

            bool canceladaExternamente = observoCelebracion && !cam.EstaCelebrando;
            if (!cam.EnPlanoBreve || cam.EstaEncuadrando || canceladaExternamente)
            {
                AbandonarCamara(actualizarInmediato: canceladaExternamente && !cam.EstaEncuadrando);
                return;
            }

            MovimientoFigura mov = ObtenerMovimiento();
            if (mov && Vector3.Distance(mov.transform.position, origenFiguraAlIniciar) > 1.4f)
            {
                AbandonarCamara(actualizarInmediato: true);
                return;
            }

            if (Time.frameCount <= fotogramaInicioCamara + 1) return;

            if (accionSalirCamara != null && accionSalirCamara.WasPressedThisFrame())
            {
                AbandonarCamara();
                return;
            }

            Gamepad man = Gamepad.current;
            bool movEntrada = (mov && mov.EntradaActual.sqrMagnitude > 0.12f)
                              || (man != null && man.leftStick.ReadValue().sqrMagnitude > 0.20f);
            if (!movEntrada)
            {
                esperandoSoltarMovimiento = false;
            }
            else if (!esperandoSoltarMovimiento)
            {
                AbandonarCamara();
                return;
            }

            Mouse rat = Mouse.current;
            bool punteroEnUi = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            if (rat != null && !punteroEnUi && (rat.rightButton.wasPressedThisFrame || rat.leftButton.wasPressedThisFrame))
            {
                AbandonarCamara();
                return;
            }

            if (man != null && man.rightStick.ReadValue().sqrMagnitude > 0.25f)
            {
                AbandonarCamara();
                return;
            }
        }

        // ---- Contraste local en Regreso (el sol previo al amanecer cae en contraluz sobre el Tramo 3) ----

        static readonly int IdValorShader = Shader.PropertyToID("_Valor");
        static readonly int IdColorPropioShader = Shader.PropertyToID("_ColorPropio");

        void AplicarContrasteRegreso()
        {
            // Compensa el contraluz previo al amanecer (pigSombra = 0,36x) sobre manos, rostros y objetos clave
            // conservando las pinceladas, la trama del mimbre y las tintas oscuras sin quemar a blanco plano.
            ElevarContrasteLocalDe(vendedora ? vendedora.transform : null, 0.28f, new Color(1.30f, 1.24f, 1.16f, 0.22f), saltarFondoMarco: false, escalaColorPropio: 1.14f, maxAlfaPropio: 0.45f);
            ElevarContrasteLocalDe(taller ? taller.transform : null, 0.28f, new Color(1.34f, 1.28f, 1.18f, 0.22f), saltarFondoMarco: false, escalaColorPropio: 1.14f, maxAlfaPropio: 0.45f);
            ElevarContrasteLocalDe(fotografo ? fotografo.transform : null, 0.28f, new Color(1.30f, 1.24f, 1.16f, 0.22f), saltarFondoMarco: false, escalaColorPropio: 1.14f, maxAlfaPropio: 0.45f);
            ElevarContrasteLocalDe(cestaMovible, 0.08f, new Color(1.12f, 1.05f, 0.92f, 0.26f), saltarFondoMarco: false, escalaColorPropio: 1.10f, maxAlfaPropio: 0.86f);
            ElevarContrasteLocalDe(alaMarcoIzquierda, 0.08f, new Color(1.16f, 1.08f, 0.92f, 0.34f), saltarFondoMarco: true, escalaColorPropio: 1.18f, maxAlfaPropio: 0.86f);
            ElevarContrasteLocalDe(esquinaTelonPlegable, 0.06f, new Color(1.14f, 1.10f, 1.02f, 0.28f), saltarFondoMarco: false, escalaColorPropio: 1.06f, maxAlfaPropio: 0.82f, saltarPinza: true);
            ElevarContrasteLocalDe(pinzaEsquina, 0.16f, new Color(1.18f, 1.08f, 0.90f, 0.26f), saltarFondoMarco: false, escalaColorPropio: 1.12f, maxAlfaPropio: 0.55f);
            ElevarContrasteLocalDe(camaraInclinada, 0.20f, new Color(1.26f, 1.18f, 1.02f, 0.32f), saltarFondoMarco: false, escalaColorPropio: 1.12f, maxAlfaPropio: 0.55f);
            ElevarContrasteLocalDe(parteFotografo, 0.18f, new Color(1.24f, 1.16f, 1.04f, 0.30f), saltarFondoMarco: false, escalaColorPropio: 1.12f, maxAlfaPropio: 0.55f);
        }

        void ElevarContrasteLocalDe(
            Transform raiz, float incrementoValor, Color rellenoContraluz, bool saltarFondoMarco,
            float escalaColorPropio = 1.12f, float maxAlfaPropio = 0.86f, bool saltarPinza = false)
        {
            if (!raiz) return;
            var mpb = new MaterialPropertyBlock();
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (!r || !r.sharedMaterial || !r.sharedMaterial.HasProperty(IdValorShader)) continue;
                if (saltarFondoMarco && (r.name.IndexOf("FondoLiso", StringComparison.OrdinalIgnoreCase) >= 0
                                         || r.name.IndexOf("ZocaloFondo", StringComparison.OrdinalIgnoreCase) >= 0))
                    continue;
                if (saltarPinza && r.name.IndexOf("Pinza", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (r.name.IndexOf("SombraBlanda", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                float valBase = r.sharedMaterial.GetFloat(IdValorShader);
                // Conserva los negros de tinta/pelo/firma (< 0,20) para no perder nitidez de silueta ni rúbrica.
                if (valBase < 0.20f) continue;

                Color colorBase = r.sharedMaterial.HasProperty(IdColorPropioShader)
                    ? r.sharedMaterial.GetColor(IdColorPropioShader)
                    : new Color(1f, 1f, 1f, 0f);
                if (!valoresOriginalesRegreso.ContainsKey(r))
                    valoresOriginalesRegreso[r] = (valBase, colorBase);

                r.GetPropertyBlock(mpb);
                mpb.SetFloat(IdValorShader, Mathf.Clamp01(valBase + incrementoValor));
                if (r.sharedMaterial.HasProperty(IdColorPropioShader))
                {
                    // Escala el color propio de cada pieza sin igualarlas a un tope blanco: mantiene la diferencia
                    // entre bandas de mimbre, paño claro, madera y pinceladas de acrílico en el reverso.
                    Color mezclado = colorBase.a > 0.10f
                        ? new Color(
                            Mathf.Min(colorBase.r * escalaColorPropio, 1.42f),
                            Mathf.Min(colorBase.g * escalaColorPropio, 1.38f),
                            Mathf.Min(colorBase.b * escalaColorPropio, 1.30f),
                            Mathf.Min(colorBase.a, maxAlfaPropio))
                        : rellenoContraluz;
                    mpb.SetColor(IdColorPropioShader, mezclado);
                }
                r.SetPropertyBlock(mpb);
            }
        }

        void RestaurarContrasteRegreso()
        {
            if (valoresOriginalesRegreso.Count == 0) return;
            var mpb = new MaterialPropertyBlock();
            foreach (var par in valoresOriginalesRegreso)
            {
                if (!par.Key) continue;
                par.Key.GetPropertyBlock(mpb);
                mpb.SetFloat(IdValorShader, par.Value.valor);
                if (par.Key.sharedMaterial && par.Key.sharedMaterial.HasProperty(IdColorPropioShader))
                    mpb.SetColor(IdColorPropioShader, par.Value.colorPropio);
                par.Key.SetPropertyBlock(mpb);
            }
            valoresOriginalesRegreso.Clear();
        }

        // ---- Utilidades internas ----

        void CancelarSecuenciaEnCurso(bool restaurarBase)
        {
            idSecuencia++;
            DetenerPrecalentadoMural();
            AbandonarCamara();
            ReiniciarHitos();
            if (fuenteEfectos && fuenteEfectos.isPlaying) fuenteEfectos.Stop();
            if (restaurarBase)
            {
                RestaurarOrigenesDeZonas();
                AplicarVisualEstadoInicial();
                PausarHabitantesBase(false);
                LimpiarCoreografias();
            }
        }

        void ReiniciarHitos()
        {
            hitoObturador1 = hitoMimbre = hitoApoyoCesta = hitoMarcoAbrir = hitoColorMano = hitoPalma = hitoObturador2 = hitoColorCalle = false;
            hitoTelonTensar = hitoPincelada1 = hitoColorPincel = hitoPincelada2 = hitoSujetar = false;
            hitoFundidoReducido = false;
            esperandoPicoFundido = false;
            tiempoEsperandoPicoFundido = 0f;
        }

        void GuardarEstadoBase()
        {
            if (estadoBaseGuardado) return;
            estadoBaseGuardado = true;
            if (vendedora) { posBaseVendedora = vendedora.transform.localPosition; rotBaseVendedora = vendedora.transform.localRotation; }
            if (taller) { posBaseTaller = taller.transform.localPosition; rotBaseTaller = taller.transform.localRotation; }
            if (fotografo) { posBaseFotografo = fotografo.transform.localPosition; rotBaseFotografo = fotografo.transform.localRotation; }
            if (cestaMovible) { posBaseCesta = cestaMovible.localPosition; rotBaseCesta = cestaMovible.localRotation; }
            if (letreroPostal) posBaseLetrero = letreroPostal.localPosition;
            if (planoPostal) { posBasePlano = planoPostal.localPosition; escalaBasePlano = planoPostal.localScale; }
            if (caballetePostal) { posBaseCaballete = caballetePostal.localPosition; escalaBaseCaballete = caballetePostal.localScale; }
            if (parteTelon) { posBaseParteTelon = parteTelon.localPosition; escalaBaseParteTelon = parteTelon.localScale; }
            if (parteFotografo) { posBaseParteFotografo = parteFotografo.localPosition; rotBaseParteFotografo = parteFotografo.localRotation; }
            if (originalRecorte)
            {
                posBaseRecorte = originalRecorte.localPosition;
                rotBaseRecorte = originalRecorte.localRotation;
                escalaBaseRecorte = originalRecorte.localScale;
            }
            if (zonaVendedora)
            {
                posBaseZonaVendedora = zonaVendedora.transform.localPosition;
                alcanceBaseZonaVendedora = zonaVendedora.Alcance;
            }
            if (zonaTaller)
            {
                posBaseZonaTaller = zonaTaller.transform.localPosition;
                alcanceBaseZonaTaller = zonaTaller.Alcance;
            }
        }

        void RestaurarTelonYCaballeteBase()
        {
            if (letreroPostal) letreroPostal.localPosition = posBaseLetrero;
            if (planoPostal) { planoPostal.localPosition = posBasePlano; planoPostal.localScale = escalaBasePlano; }
            if (caballetePostal) { caballetePostal.localPosition = posBaseCaballete; caballetePostal.localScale = escalaBaseCaballete; }
            if (parteTelon) { parteTelon.localPosition = posBaseParteTelon; parteTelon.localScale = escalaBaseParteTelon; }
        }

        void RestaurarOrigenesDeZonas()
        {
            if (zonaVendedora)
            {
                zonaVendedora.transform.localPosition = posBaseZonaVendedora;
                if (signo)
                {
                    VarianteVisualDeUso v = signo.BuscarVariante(IdVendedora);
                    if (v != null)
                        zonaVendedora.Preparar(v.visualRehecho, zonaVendedora.Impresos, zonaVendedora.Paleta, alcanceBaseZonaVendedora, TecnicaDeColor.Acrilico);
                }
            }
            if (zonaTaller)
            {
                zonaTaller.transform.localPosition = posBaseZonaTaller;
                if (signo)
                {
                    VarianteVisualDeUso v = signo.BuscarVariante(IdTaller);
                    if (v != null)
                        zonaTaller.Preparar(v.visualRehecho, zonaTaller.Impresos, zonaTaller.Paleta, alcanceBaseZonaTaller, TecnicaDeColor.Acrilico);
                }
            }
        }

        void AplicarVisualEstadoInicial()
        {
            if (!estadoBaseGuardado) return;
            RestaurarTelonYCaballeteBase();
            if (vendedora) vendedora.transform.SetLocalPositionAndRotation(posBaseVendedora, rotBaseVendedora);
            if (taller) taller.transform.SetLocalPositionAndRotation(posBaseTaller, rotBaseTaller);
            if (fotografo) fotografo.transform.SetLocalPositionAndRotation(posBaseFotografo, rotBaseFotografo);
            if (cestaMovible) cestaMovible.SetLocalPositionAndRotation(posBaseCesta, rotBaseCesta);
            if (parteFotografo)
            {
                parteFotografo.SetLocalPositionAndRotation(posBaseParteFotografo, rotBaseParteFotografo);
                ActivarRenderersDe(parteFotografo, true);
            }
            if (parteCarga) parteCarga.gameObject.SetActive(true);
            if (cajonCesta) cajonCesta.gameObject.SetActive(false);
            if (camaraInclinada) camaraInclinada.gameObject.SetActive(false);
            if (cabezaCamaraInclinable) cabezaCamaraInclinable.localRotation = Quaternion.identity;
            if (originalRecorte)
            {
                originalRecorte.SetLocalPositionAndRotation(posBaseRecorte, rotBaseRecorte);
                originalRecorte.localScale = escalaBaseRecorte;
            }
            if (alaMarcoIzquierda) alaMarcoIzquierda.gameObject.SetActive(false);
            if (esquinaTelonPlegable) esquinaTelonPlegable.gameObject.SetActive(false);
            if (pinzaEsquina) pinzaEsquina.gameObject.SetActive(false);
            if (cubiertaLenteCamara) cubiertaLenteCamara.gameObject.SetActive(false);
            ActualizarSegmentosTrazo(segmentosTrazo1, 0f);
            ActualizarSegmentosTrazo(segmentosTrazo2, 0f);
        }

        Renderer[] renderersParteFotografoCache;
        Transform parteFotografoCacheRef;
        bool? estadoRenderersFotografoCache;
        static readonly string[] NombresTrozosIntermedios = { "TrozoPintadoFotografo", "TrozoPintadoTelon", "TrozoPintadoCarga" };
        Transform[] trozosIntermediosCache;
        Transform planoPostalCacheRef;
        bool simulacroBuscado;

        void ActivarRenderersDe(Transform raiz, bool activo)
        {
            if (!raiz) return;
            if (raiz == parteFotografo)
            {
                if (parteFotografoCacheRef != raiz || renderersParteFotografoCache == null)
                {
                    parteFotografoCacheRef = raiz;
                    renderersParteFotografoCache = raiz.GetComponentsInChildren<Renderer>(true);
                    estadoRenderersFotografoCache = null;
                }
                if (estadoRenderersFotografoCache.HasValue && estadoRenderersFotografoCache.Value == activo)
                    return;
                estadoRenderersFotografoCache = activo;
                for (int i = 0; i < renderersParteFotografoCache.Length; i++)
                    if (renderersParteFotografoCache[i]) renderersParteFotografoCache[i].enabled = activo;
                return;
            }
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
                if (r) r.enabled = activo;
        }

        void PausarHabitantesBase(bool pausar)
        {
            if (vendedora) vendedora.enabled = !pausar;
            if (taller) taller.enabled = !pausar;
            if (fotografo) fotografo.enabled = !pausar;
        }

        void LimpiarCoreografias()
        {
            LimpiarCoreografiaDe(vendedora);
            LimpiarCoreografiaDe(taller);
            LimpiarCoreografiaDe(fotografo);
        }

        static void LimpiarCoreografiaDe(HabitanteEnEscena hab)
        {
            if (!hab) return;
            ComportamientoMundo3 comp = hab.GetComponentInChildren<ComportamientoMundo3>(true);
            if (comp)
            {
                comp.LimpiarCoreografia();
                comp.AplicarPoseAhora();
            }
        }

        void OcultarTrozosIntermediosDelPlano()
        {
            if (!planoPostal) return;
            if (planoPostalCacheRef != planoPostal || trozosIntermediosCache == null)
            {
                planoPostalCacheRef = planoPostal;
                trozosIntermediosCache = new Transform[NombresTrozosIntermedios.Length];
                for (int i = 0; i < NombresTrozosIntermedios.Length; i++)
                    trozosIntermediosCache[i] = planoPostal.Find(NombresTrozosIntermedios[i]);
            }
            for (int i = 0; i < trozosIntermediosCache.Length; i++)
            {
                Transform tr = trozosIntermediosCache[i];
                if (tr && tr.gameObject.activeSelf) tr.gameObject.SetActive(false);
            }
        }

        static void ActualizarSegmentosTrazo(Transform[] segmentos, float progreso)
        {
            if (segmentos == null || segmentos.Length == 0) return;
            int visibles = progreso <= 0.001f ? 0 : Mathf.Clamp(Mathf.CeilToInt(progreso * segmentos.Length), 0, segmentos.Length);
            for (int i = 0; i < segmentos.Length; i++)
                if (segmentos[i]) segmentos[i].gameObject.SetActive(i < visibles);
        }

        static Vector3? MuestrearCurvaTrazo(Transform[] segmentos, float u)
        {
            if (segmentos == null || segmentos.Length == 0) return null;
            if (segmentos.Length == 1) return segmentos[0] ? segmentos[0].position : (Vector3?)null;
            float idxF = Mathf.Clamp01(u) * (segmentos.Length - 1);
            int i0 = Mathf.FloorToInt(idxF);
            int i1 = Mathf.Min(i0 + 1, segmentos.Length - 1);
            if (!segmentos[i0] || !segmentos[i1]) return null;
            return Vector3.Lerp(segmentos[i0].position, segmentos[i1].position, idxF - i0);
        }

        static UsoPostal ResolverUso(string idPersona)
        {
            if (string.IsNullOrWhiteSpace(idPersona)) return UsoPostal.Ninguno;
            if (idPersona.Contains("vendedora", StringComparison.OrdinalIgnoreCase)) return UsoPostal.Vendedora;
            if (idPersona.Contains("taller", StringComparison.OrdinalIgnoreCase)) return UsoPostal.Taller;
            return UsoPostal.Ninguno;
        }

        void SilenciarSimulacroSiExiste()
        {
            if (!simulacroBuscado)
            {
                simulacroBuscado = true;
                simulacroCache = GetComponentInChildren<SonidoSimulacro>(true);
            }
            if (simulacroCache && simulacroCache.EstaSonando) simulacroCache.Detener();
        }

        void AsegurarFuenteEfectos()
        {
            if (fuenteEfectos) return;
            Transform nodo = transform.Find("Sonido · EscenaPostal");
            GameObject go = nodo ? nodo.gameObject : new GameObject("Sonido · EscenaPostal");
            if (!nodo)
            {
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0.4f, 1.5f, 0.8f);
            }
            fuenteEfectos = go.GetComponent<AudioSource>();
            if (!fuenteEfectos) fuenteEfectos = go.AddComponent<AudioSource>();
            fuenteEfectos.playOnAwake = false;
            fuenteEfectos.loop = false;
            fuenteEfectos.dopplerLevel = 0f;
            fuenteEfectos.spatialBlend = 0.65f;
            fuenteEfectos.minDistance = 2.5f;
            fuenteEfectos.maxDistance = 16f;
        }

        void ReproducirSonido(string nombreEvento, AudioClip clip, float volumen)
        {
            if (!clip || clip.length <= 0.01f || !Application.isPlaying) return;
            AsegurarFuenteEfectos();
            MemoriaSonido.AsegurarCargado(clip);
            fuenteEfectos.PlayOneShot(clip, Mathf.Clamp01(volumen) * MezcladorDeVolumen.Voces);
            RegistrarEvento(nombreEvento, esSonido: true, esColor: false);
        }

        void RegistrarEvento(string nombre, bool esSonido, bool esColor)
        {
            eventosRegistrados.Add(new EventoDeEscenaPostal(nombre, tiempoActual, Time.time, esSonido, esColor));
        }

        void RetenerSonidos()
        {
            AudioClip[] todos =
            {
                clipObturador1, clipObturador2, clipMimbreRoce, clipCestaApoyo,
                clipMarcoAbrir, clipTelonTensar, clipPincelada1, clipPincelada2, clipEsquinaSujetar,
            };
            for (int i = 0; i < todos.Length; i++)
            {
                if (!todos[i] || !clipsRetenidos.Add(todos[i])) continue;
                MemoriaSonido.Retener(todos[i]);
            }
        }

        void LiberarSonidos()
        {
            foreach (AudioClip c in clipsRetenidos)
                MemoriaSonido.Liberar(c);
            clipsRetenidos.Clear();
        }

        GestorDeMundo ObtenerGestor() => gestorCache ? gestorCache : gestorCache = FindAnyObjectByType<GestorDeMundo>();
        bool EstaPausadaPorMenu()
        {
            GestorDeMundo g = ObtenerGestor();
            return g && g.Menu && (g.Menu.Abierto || g.Menu.EnSecuenciaFinal);
        }
        CamaraCompuesta ObtenerCamara() => camaraCache ? camaraCache : camaraCache = FindAnyObjectByType<CamaraCompuesta>();
        MovimientoFigura ObtenerMovimiento() => movimientoCache ? movimientoCache : movimientoCache = FindAnyObjectByType<MovimientoFigura>();
    }
}
