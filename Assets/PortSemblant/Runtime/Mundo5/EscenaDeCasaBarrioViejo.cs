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
    public enum EstadoEscenaCasa
    {
        Inactiva,
        EnCurso,
        FinalFijo,
    }

    public enum UsoCasa
    {
        Ninguno,
        Habitantes,
        Fiesta,
    }

    public readonly struct EventoDeEscenaCasa
    {
        public readonly string Nombre;
        public readonly float TiempoEscena;
        public readonly float TiempoJuego;
        public readonly bool EsSonido;
        public readonly bool EsColor;

        public EventoDeEscenaCasa(string nombre, float tiempoEscena, float tiempoJuego, bool esSonido, bool esColor)
        {
            Nombre = nombre;
            TiempoEscena = tiempoEscena;
            TiempoJuego = tiempoJuego;
            EsSonido = esSonido;
            EsColor = esColor;
        }
    }

    /// <summary>
    /// Coreografía visual y sonora de la Casa de la Postal en el Barrio Viejo (Mundo 5):
    /// distingue desde la calle por la puerta abierta y al entrar dentro si la casa es de quienes la habitan
    /// (silla arrimada, tercer plato servido y dibujo de la mesa tapando media postal) o de la fiesta
    /// (mesa apartada contra la pared, puerta sostenida abierta de par en par y vecinos entrando).
    /// El óleo nace donde toca la mano y las composiciones finales se reconstruyen sin repetir al cargar.
    /// </summary>
    [DefaultExecutionOrder(8)]
    public sealed class EscenaDeCasaBarrioViejo : MonoBehaviour
    {
        public const string IdHabitantes = "quienes-habitan";
        public const string IdFiesta = "fiesta-calle";
        public const float DuracionHabitantes = 5.4f;
        public const float DuracionFiesta = 5.4f;

        [Header("Vínculo de escena")]
        [SerializeField] SignoEnEscena signo;
        [SerializeField] bool compactoRegreso;

        [Header("Habitantes del signo (idPersona intactos)")]
        [SerializeField] HabitanteEnEscena quienesHabitan;
        [SerializeField] HabitanteEnEscena fiestaCalle;
        [SerializeField] HabitanteEnEscena vecinoFiesta;

        [Header("Figuras visuales auxiliares (sin HabitanteEnEscena ni idPersona)")]
        [SerializeField] Transform vecinoInteriorDibujo;
        [SerializeField] Transform invitadoFiestaA;
        [SerializeField] Transform invitadoFiestaB;

        [Header("Piezas movibles de la casa")]
        [SerializeField] Transform hojaPuertaCasa;
        [SerializeField] Transform puntoAgarrePuerta;
        [SerializeField] Transform mesaMovible;
        [SerializeField] Transform puntoAgarreMesaDer;
        [SerializeField] Transform puntoAgarreMesaIzq;
        [SerializeField] Transform sillaRemendada;
        [SerializeField] Transform sillaFondo;
        [SerializeField] Transform sillaExtraHabitantes;
        [SerializeField] Transform puntoAgarreSillaD;
        [SerializeField] Transform puntoAgarreSillaI;
        [SerializeField] Transform platoExtraServido;
        [SerializeField] Transform puntoAgarrePlato;
        [SerializeField] Transform postalParedCasa;
        [SerializeField] Transform dibujoMesaPared;
        [SerializeField] Transform puntoAgarreDibujo;
        [SerializeField] Transform guirnaldaInteriorFiesta;
        [SerializeField] Transform farolDejadoEntrada;

        [Header("Zonas de color al óleo")]
        [SerializeField] ZonaDeColor zonaHabitantes;
        [SerializeField] ZonaDeColor zonaFiesta;

        [Header("Sonidos propios de acción")]
        [SerializeField] AudioClip clipSillaLevantar;
        [SerializeField] AudioClip clipSillaArrimar;
        [SerializeField] AudioClip clipPlatoServir;
        [SerializeField] AudioClip clipPapelPegar;
        [SerializeField] AudioClip clipMesaArrastrar;
        [SerializeField] AudioClip clipPuertaAbrir;
        [SerializeField] AudioClip clipPasosFiesta;

        // Estado base guardado al despertar para restaurar y releer en ambos sentidos sin deriva ni duplicados.
        bool estadoBaseGuardado;
        Vector3 posBaseHabitantes, posBaseFiesta, posBaseVecinoFiesta;
        Quaternion rotBaseHabitantes, rotBaseFiesta, rotBaseVecinoFiesta;
        Vector3 posBaseMesa, posBaseSillaRem, posBaseSillaFondo, posBaseSillaExtra, posBasePlato;
        Quaternion rotBasePuerta, rotBaseMesa, rotBaseSillaRem, rotBaseSillaFondo, rotBaseSillaExtra, rotBasePlato;
        Vector3 posBaseDibujo, escalaBaseDibujo;
        Quaternion rotBaseDibujo;
        Vector3 posBaseZonaHab, posBaseZonaFiesta;
        float alcanceBaseZonaHab = 8.4f;
        float alcanceBaseZonaFiesta = 8.6f;

        // Esqueletos cacheados para las figuras visuales auxiliares (sin ComportamientoMundo5 en ellas).
        EsqueletoPersonaje esqVecinoDibujo;
        EsqueletoPersonaje esqInvitadoA;
        EsqueletoPersonaje esqInvitadoB;

        // Estado de reproducción en curso.
        EstadoEscenaCasa estado = EstadoEscenaCasa.Inactiva;
        UsoCasa usoActivo = UsoCasa.Ninguno;
        float tiempoActual;
        float duracionUltimaAccion;
        int vecesReproducida;
        bool enModoReducirMovimiento;
        int composicionReducidaActual;
        bool transicionFundidoAplicada;
        float opacidadFundidoAlCambiarComposicion;
        bool esperandoPicoFundido;
        bool colorEnManoIniciado;
        bool colorEnCalleIniciado;
        Vector3 origenColorManoMundo;
        Vector3 posicionManoAlNacerColorMundo;

        // Hitos disparados (un único disparo real por secuencia).
        bool hitoSillaLevantar, hitoSillaArrimar, hitoColorManoHab, hitoPlatoServir, hitoPapelPegar, hitoColorCalleHab;
        bool hitoMesaArrastrar, hitoColorManoFiesta, hitoPuertaAbrir, hitoColorCalleFiesta, hitoPasosFiesta;
        bool hitoFundidoReducido;

        // Medición real por huesos de contacto mano-objeto (< 4 cm).
        float distanciaContactoActual = -1f;
        float maxDistanciaContactoRegistrada;
        string faseMaxDistanciaContacto = "";
        int muestrasDeContacto;
        bool enContactoEsteFotograma;
        float distanciaContactoFinal = -1f;

        // Cámara desde la calle y abandono sin bloqueo.
        CamaraCompuesta camaraCache;
        MovimientoFigura movimientoCache;
        MenuDePartida menuCache;
        SonidoSimulacro simulacroCache;
        ComportamientoMundo5 compHabitantesCache;
        ComportamientoMundo5 compFiestaCache;
        AudioSource fuenteEfectos;
        InputAction accionMoverAbandono;
        InputAction accionSalirAbandono;
        bool finalFijoAplicado;
        bool camaraAcercadaActiva;
        bool esperandoSoltarMovimiento;
        bool observoCelebracion;
        int fotogramaInicioCamara = -1;
        Vector3 origenFiguraAlIniciar;

        readonly List<EventoDeEscenaCasa> eventosRegistrados = new();
        readonly HashSet<AudioClip> clipsRetenidos = new();

        public EstadoEscenaCasa Estado => estado;
        public UsoCasa UsoActivo => usoActivo;
        public float TiempoActual => tiempoActual;
        public float DuracionActual => DuracionDeUso(usoActivo);
        public float DuracionUltimaAccion => duracionUltimaAccion;
        public int VecesReproducida => vecesReproducida;
        public bool EnModoReducirMovimiento => enModoReducirMovimiento;
        public int ComposicionReducidaActual => composicionReducidaActual;
        public bool TransicionFundidoAplicada => transicionFundidoAplicada;
        public float OpacidadFundidoAlCambiarComposicion => opacidadFundidoAlCambiarComposicion;
        public bool EsperandoPicoFundido => esperandoPicoFundido;
        public bool ColorEnManoIniciado => colorEnManoIniciado;
        public bool ColorEnCalleIniciado => colorEnCalleIniciado;
        public Vector3 OrigenColorManoMundo => origenColorManoMundo;
        public Vector3 PosicionManoAlNacerColorMundo => posicionManoAlNacerColorMundo;
        public bool CamaraAcercadaActiva => camaraAcercadaActiva;
        public bool EnContactoActivo => enContactoEsteFotograma;
        public float DistanciaContactoActual => distanciaContactoActual;
        public float DistanciaContactoFinal => distanciaContactoFinal;
        public float MaxDistanciaContactoRegistrada => maxDistanciaContactoRegistrada;
        public string FaseMaxDistanciaContacto => faseMaxDistanciaContacto;
        public int MuestrasDeContacto => muestrasDeContacto;
        public IReadOnlyList<EventoDeEscenaCasa> EventosRegistrados => eventosRegistrados;

        public SignoEnEscena Signo => signo;
        public HabitanteEnEscena QuienesHabitan => quienesHabitan;
        public HabitanteEnEscena FiestaCalle => fiestaCalle;
        public Transform VecinoInteriorDibujo => vecinoInteriorDibujo;
        public Transform InvitadoFiestaA => invitadoFiestaA;
        public Transform InvitadoFiestaB => invitadoFiestaB;
        public Transform HojaPuertaCasa => hojaPuertaCasa;
        public Transform PuntoAgarrePuerta => puntoAgarrePuerta;
        public Transform MesaMovible => mesaMovible;
        public Transform SillaRemendada => sillaRemendada;
        public Transform SillaFondo => sillaFondo;
        public Transform SillaExtraHabitantes => sillaExtraHabitantes;
        public Transform PlatoExtraServido => platoExtraServido;
        public Transform PostalParedCasa => postalParedCasa;
        public Transform DibujoMesaPared => dibujoMesaPared;
        public Transform GuirnaldaInteriorFiesta => guirnaldaInteriorFiesta;
        public Transform FarolDejadoEntrada => farolDejadoEntrada;
        public ZonaDeColor ZonaHabitantes => zonaHabitantes;
        public ZonaDeColor ZonaFiesta => zonaFiesta;

        /// <summary>Ángulo real de apertura de la hoja de puerta en grados locales Y.</summary>
        public float AnguloPuertaGrados => hojaPuertaCasa ? hojaPuertaCasa.localEulerAngles.y : 0f;

        /// <summary>Desplazamiento real de la mesa desde su posición central inicial, en metros.</summary>
        public float DesplazamientoMesaMetros =>
            mesaMovible && estadoBaseGuardado ? Vector3.Distance(mesaMovible.localPosition, posBaseMesa) : 0f;

        public bool TodosLosClipsSonValidos =>
            ClipValido(clipSillaLevantar) && ClipValido(clipSillaArrimar)
            && ClipValido(clipPlatoServir) && ClipValido(clipPapelPegar)
            && ClipValido(clipMesaArrastrar) && ClipValido(clipPuertaAbrir)
            && ClipValido(clipPasosFiesta);

        static bool ClipValido(AudioClip c) => c && c.length > 0.01f;

        public static float DuracionDeUso(UsoCasa uso) =>
            uso == UsoCasa.Fiesta ? DuracionFiesta : DuracionHabitantes;

        public void Preparar(
            SignoEnEscena signoEscena,
            bool esCompactoRegreso,
            HabitanteEnEscena habQuienes,
            HabitanteEnEscena habFiesta,
            HabitanteEnEscena habVecinoFiesta,
            Transform auxVecinoDibujo,
            Transform auxInvitadoA,
            Transform auxInvitadoB,
            Transform hojaPuerta,
            Transform agarrePuerta,
            Transform mesa,
            Transform agarreMesaDer,
            Transform agarreMesaIzq,
            Transform sillaRem,
            Transform sillaFnd,
            Transform sillaExt,
            Transform agarreSillaD,
            Transform agarreSillaI,
            Transform platoExt,
            Transform agarrePlato,
            Transform postalPared,
            Transform dibujoPared,
            Transform agarreDibujo,
            Transform guirnaldaInt,
            Transform farolEntrada,
            ZonaDeColor zonaHab,
            ZonaDeColor zonaFie)
        {
            signo = signoEscena;
            compactoRegreso = esCompactoRegreso;
            quienesHabitan = habQuienes;
            fiestaCalle = habFiesta;
            vecinoFiesta = habVecinoFiesta;
            vecinoInteriorDibujo = auxVecinoDibujo;
            invitadoFiestaA = auxInvitadoA;
            invitadoFiestaB = auxInvitadoB;
            hojaPuertaCasa = hojaPuerta;
            puntoAgarrePuerta = agarrePuerta;
            mesaMovible = mesa;
            puntoAgarreMesaDer = agarreMesaDer;
            puntoAgarreMesaIzq = agarreMesaIzq;
            sillaRemendada = sillaRem;
            sillaFondo = sillaFnd;
            sillaExtraHabitantes = sillaExt;
            puntoAgarreSillaD = agarreSillaD;
            puntoAgarreSillaI = agarreSillaI;
            platoExtraServido = platoExt;
            puntoAgarrePlato = agarrePlato;
            postalParedCasa = postalPared;
            dibujoMesaPared = dibujoPared;
            puntoAgarreDibujo = agarreDibujo;
            guirnaldaInteriorFiesta = guirnaldaInt;
            farolDejadoEntrada = farolEntrada;
            zonaHabitantes = zonaHab;
            zonaFiesta = zonaFie;
        }

        public void PrepararSonidos(
            AudioClip sillaLevantar, AudioClip sillaArrimar, AudioClip platoServir, AudioClip papelPegar,
            AudioClip mesaArrastrar, AudioClip puertaAbrir, AudioClip pasosFiesta)
        {
            clipSillaLevantar = sillaLevantar;
            clipSillaArrimar = sillaArrimar;
            clipPlatoServir = platoServir;
            clipPapelPegar = papelPegar;
            clipMesaArrastrar = mesaArrastrar;
            clipPuertaAbrir = puertaAbrir;
            clipPasosFiesta = pasosFiesta;
        }

        void Awake()
        {
            GuardarEstadoBase();
            if (vecinoInteriorDibujo) OrigenEstable.Fijar(vecinoInteriorDibujo.gameObject);
            if (invitadoFiestaA) OrigenEstable.Fijar(invitadoFiestaA.gameObject);
            if (invitadoFiestaB) OrigenEstable.Fijar(invitadoFiestaB.gameObject);
            if (mesaMovible) OrigenEstable.Fijar(mesaMovible.gameObject);
            if (sillaExtraHabitantes) OrigenEstable.Fijar(sillaExtraHabitantes.gameObject);
            if (sillaRemendada) OrigenEstable.Fijar(sillaRemendada.gameObject);
            if (sillaFondo) OrigenEstable.Fijar(sillaFondo.gameObject);
            if (hojaPuertaCasa) OrigenEstable.Fijar(hojaPuertaCasa.gameObject);
            if (platoExtraServido) OrigenEstable.Fijar(platoExtraServido.gameObject);
            AsegurarFuenteEfectos();
            AplicarVisualEstadoInicial();
            ReconstruirAccionesAbandono();
        }

        void OnEnable()
        {
            GuardarEstadoBase();
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccionesAbandono;
            ReconstruirAccionesAbandono();
            accionMoverAbandono?.Enable();
            accionSalirAbandono?.Enable();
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
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesAbandono;
            accionMoverAbandono?.Disable();
            accionSalirAbandono?.Disable();
            finalFijoAplicado = false;
            if (signo)
            {
                signo.AlAplicarRehecho -= AlSignoAplicarRehecho;
                signo.AlRetirarRehecho -= AlSignoRetirarRehecho;
            }
            AbandonarCamara(sinRestaurarPlano: true);
            LiberarSonidos();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesAbandono;
            accionMoverAbandono?.Dispose();
            accionSalirAbandono?.Dispose();
        }

        void ReconstruirAccionesAbandono()
        {
            bool activar = isActiveAndEnabled || (accionMoverAbandono != null && accionMoverAbandono.enabled);
            accionMoverAbandono?.Disable();
            accionMoverAbandono?.Dispose();
            accionSalirAbandono?.Disable();
            accionSalirAbandono?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string arriba = mapa.ObtenerRuta(AccionControl.MoverArriba, DispositivoControl.Teclado);
            string abajo = mapa.ObtenerRuta(AccionControl.MoverAbajo, DispositivoControl.Teclado);
            string izq = mapa.ObtenerRuta(AccionControl.MoverIzquierda, DispositivoControl.Teclado);
            string der = mapa.ObtenerRuta(AccionControl.MoverDerecha, DispositivoControl.Teclado);

            accionMoverAbandono = new InputAction("MoverAbandonoCasaM5", InputActionType.Value, expectedControlType: "Vector2");
            accionMoverAbandono.AddCompositeBinding("2DVector")
                .With("Up", string.IsNullOrEmpty(arriba) ? "<Keyboard>/w" : arriba)
                .With("Down", string.IsNullOrEmpty(abajo) ? "<Keyboard>/s" : abajo)
                .With("Left", string.IsNullOrEmpty(izq) ? "<Keyboard>/a" : izq)
                .With("Right", string.IsNullOrEmpty(der) ? "<Keyboard>/d" : der);
            accionMoverAbandono.AddBinding("<Gamepad>/leftStick");

            string salirTec = mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Teclado);
            string salirMan = mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Mando);
            accionSalirAbandono = new InputAction("SalirAbandonoCasaM5", InputActionType.Button);
            accionSalirAbandono.AddBinding(string.IsNullOrEmpty(salirTec) ? "<Keyboard>/escape" : salirTec);
            accionSalirAbandono.AddBinding(string.IsNullOrEmpty(salirMan) ? "<Gamepad>/buttonEast" : salirMan);

            if (activar)
            {
                accionMoverAbandono.Enable();
                accionSalirAbandono.Enable();
            }
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            if (!camaraAcercadaActiva && estado != EstadoEscenaCasa.EnCurso) return;
            if (EstaPausadaPorMenu()) return;

            if (camaraAcercadaActiva)
                ComprobarAbandonoCamara();

            if (estado != EstadoEscenaCasa.EnCurso) return;

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            AvanzarSecuencia(dt);
        }

        void LateUpdate()
        {
            if (estado == EstadoEscenaCasa.Inactiva) return;

            float dur = DuracionDeUso(usoActivo);
            if (estado == EstadoEscenaCasa.EnCurso)
            {
                if (EstaPausadaPorMenu()) return;
                if (!colorEnManoIniciado) SilenciarSimulacroSiExiste();
                if (enModoReducirMovimiento)
                    AplicarPoseYContacto(composicionReducidaActual == 0 ? 0f : dur, registrarContacto: composicionReducidaActual == 1, congelarFinal: false);
                else
                    AplicarPoseYContacto(tiempoActual, registrarContacto: true, congelarFinal: false);
            }
            else if (estado == EstadoEscenaCasa.FinalFijo)
            {
                if (!finalFijoAplicado)
                {
                    AplicarPoseYContacto(dur, registrarContacto: false, congelarFinal: true);
                    finalFijoAplicado = true;
                }
            }
        }

        /// <summary>Encuadre desde la calle mirando a través de la puerta abierta hacia el interior de la casa.</summary>
        public void ObtenerEncuadreDesdeCalle(out Vector3 posMundo, out Vector3 miradaMundo, out float fov)
        {
            Vector3 posLocal = compactoRegreso
                ? new Vector3(0.04f, 1.48f, 5.10f)
                : new Vector3(0.04f, 1.48f, 5.20f);
            Vector3 miraLocal = new(0.05f, 1.22f, -2.55f);
            posMundo = transform.TransformPoint(posLocal);
            miradaMundo = transform.TransformPoint(miraLocal);
            fov = 36f;
        }

        /// <summary>Encuadre desde el interior de la casa abarcando mesa, puerta, objetos usados y muro del fondo.</summary>
        public void ObtenerEncuadreInterior(out Vector3 posMundo, out Vector3 miradaMundo, out float fov)
        {
            Vector3 posLocal = new(2.68f, 1.98f, -0.68f);
            Vector3 miraLocal = new(-0.18f, 1.12f, -2.92f);
            posMundo = transform.TransformPoint(posLocal);
            miradaMundo = transform.TransformPoint(miraLocal);
            fov = 56f;
        }

        /// <summary>Coloca de inmediato la casa en un instante concreto para capturas y verificación geométrica.</summary>
        public void AplicarEstadoEnTiempoParaCaptura(string idPersona, float segundos, bool activarColorSiCorresponde = false)
        {
            GuardarEstadoBase();
            UsoCasa uso = ResolverUso(idPersona);
            if (uso == UsoCasa.Ninguno) return;

            float dur = DuracionDeUso(uso);
            CancelarSecuenciaEnCurso(restaurarBase: true);
            usoActivo = uso;
            tiempoActual = Mathf.Clamp(segundos, 0f, dur);
            estado = tiempoActual >= dur ? EstadoEscenaCasa.FinalFijo : EstadoEscenaCasa.EnCurso;
            enModoReducirMovimiento = false;
            PausarHabitantesBase(true);

            AplicarGeometriaEnTiempo(usoActivo, tiempoActual);
            bool esFinal = estado == EstadoEscenaCasa.FinalFijo;
            AplicarPoseYContacto(tiempoActual, registrarContacto: true, congelarFinal: esFinal);
            finalFijoAplicado = esFinal;
            if (activarColorSiCorresponde)
                SincronizarColorParaCaptura(usoActivo, tiempoActual);
        }

        /// <summary>
        /// Reconstruye la composición fija final directamente desde <c>idPersona</c> sin reproducir la acción
        /// (al cargar partida guardada, volver al barrio o entrar en el tramo 5 del Regreso).
        /// </summary>
        public void AplicarComposicionFinalInmediata(string idPersona)
        {
            GuardarEstadoBase();
            UsoCasa uso = ResolverUso(idPersona);
            if (uso == UsoCasa.Ninguno)
            {
                RestaurarEstadoInicial();
                return;
            }

            float dur = DuracionDeUso(uso);
            CancelarSecuenciaEnCurso(restaurarBase: true);
            usoActivo = uso;
            tiempoActual = dur;
            estado = EstadoEscenaCasa.FinalFijo;
            enModoReducirMovimiento = false;
            composicionReducidaActual = 1;
            colorEnManoIniciado = true;
            colorEnCalleIniciado = true;

            PausarHabitantesBase(true);
            RestaurarOrigenesDeZonas();
            AplicarGeometriaEnTiempo(usoActivo, dur);
            AplicarPoseYContacto(dur, registrarContacto: false, congelarFinal: true);
            finalFijoAplicado = true;
        }

        /// <summary>Devuelve mobiliario, puerta, personas auxiliares y zonas al estado inicial previo a soltar.</summary>
        public void RestaurarEstadoInicial()
        {
            GuardarEstadoBase();
            CancelarSecuenciaEnCurso(restaurarBase: true);
            estado = EstadoEscenaCasa.Inactiva;
            finalFijoAplicado = false;
            usoActivo = UsoCasa.Ninguno;
            tiempoActual = 0f;
            colorEnManoIniciado = false;
            colorEnCalleIniciado = false;
            enModoReducirMovimiento = false;
            composicionReducidaActual = 0;
            transicionFundidoAplicada = false;
            opacidadFundidoAlCambiarComposicion = 0f;
            esperandoPicoFundido = false;
            distanciaContactoActual = -1f;
            distanciaContactoFinal = -1f;
            maxDistanciaContactoRegistrada = 0f;
            faseMaxDistanciaContacto = "";
            muestrasDeContacto = 0;
            enContactoEsteFotograma = false;
            eventosRegistrados.Clear();
        }

        /// <summary>Abandona la cámara acercada de la calle sin bloquear el movimiento de la figura.</summary>
        public void AbandonarCamara(bool sinRestaurarPlano = false, bool actualizarInmediato = false)
        {
            if (!camaraAcercadaActiva) return;
            camaraAcercadaActiva = false;
            observoCelebracion = false;

            CamaraCompuesta cam = ObtenerCamara();
            if (!sinRestaurarPlano && cam)
            {
                cam.IgnorarEntradaEnEsteFotograma();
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
            UsoCasa uso = ResolverUso(idPersona);
            if (uso == UsoCasa.Ninguno) return;

            CancelarSecuenciaEnCurso(restaurarBase: true);
            usoActivo = uso;
            estado = EstadoEscenaCasa.EnCurso;
            finalFijoAplicado = false;
            tiempoActual = 0f;
            duracionUltimaAccion = 0f;
            vecesReproducida++;
            enModoReducirMovimiento = OpcionesDelJuego.ReducirMovimiento;
            composicionReducidaActual = 0;
            transicionFundidoAplicada = false;
            opacidadFundidoAlCambiarComposicion = 0f;
            esperandoPicoFundido = false;
            colorEnManoIniciado = false;
            colorEnCalleIniciado = false;
            distanciaContactoActual = -1f;
            distanciaContactoFinal = -1f;
            maxDistanciaContactoRegistrada = 0f;
            faseMaxDistanciaContacto = "";
            muestrasDeContacto = 0;
            enContactoEsteFotograma = false;
            eventosRegistrados.Clear();
            ReiniciarHitos();

            PausarHabitantesBase(true);
            RestaurarOrigenesDeZonas();
            SilenciarSimulacroSiExiste();

            // Mantiene el nodo visualRehecho activo desde el inicio mientras _SoloConColor lo recorta invisible
            // hasta que nazca el óleo en la mano: conserva compatibilidad con pruebas existentes y precalienta el shader.
            if (signo)
            {
                VarianteVisualDeUso v = signo.BuscarVariante(idPersona);
                if (v?.visualRehecho) v.visualRehecho.SetActive(true);
            }

            AplicarGeometriaEnTiempo(usoActivo, 0f);
            AplicarPoseYContacto(0f, registrarContacto: false, congelarFinal: false);
            ActivarCamaraDesdeCalle();
            DispararHitosHasta(0f);
        }

        void AvanzarSecuencia(float dt)
        {
            float dur = DuracionDeUso(usoActivo);
            tiempoActual = Mathf.Min(tiempoActual + dt, dur);

            if (enModoReducirMovimiento)
            {
                if (!hitoFundidoReducido && tiempoActual >= dur * 0.5f)
                {
                    hitoFundidoReducido = true;
                    AplicarTransicionReducidaAlFinal();
                }
                if (esperandoPicoFundido && tiempoActual > dur - 0.15f)
                    tiempoActual = dur - 0.15f;
            }
            else
            {
                AplicarGeometriaEnTiempo(usoActivo, tiempoActual);
                AplicarPoseYContacto(tiempoActual, registrarContacto: false, congelarFinal: false);
                ActualizarColorProgresivoLocal(usoActivo, tiempoActual);
            }

            DispararHitosHasta(tiempoActual);

            if (tiempoActual >= dur && !esperandoPicoFundido)
            {
                duracionUltimaAccion = tiempoActual;
                estado = EstadoEscenaCasa.FinalFijo;
                composicionReducidaActual = 1;
                AplicarGeometriaEnTiempo(usoActivo, dur);
                AplicarPoseYContacto(dur, registrarContacto: false, congelarFinal: true);
                finalFijoAplicado = true;
                if (!colorEnCalleIniciado)
                    ExpandirColorACalle(usoActivo);
                RegistrarEvento("final_fijo", esSonido: false, esColor: false);
            }
        }

        void AplicarTransicionReducidaAlFinal()
        {
            float dur = DuracionDeUso(usoActivo);
            FundidoDePapel fundido = FundidoDePapel.Instancia;
            if (!fundido) fundido = FundidoDePapel.Asegurar();

            void CambiarAComposicionFinal()
            {
                if (!this) return;
                esperandoPicoFundido = false;
                if (estado == EstadoEscenaCasa.Inactiva) return;
                float opActual = fundido ? fundido.Opacidad : 0f;
                opacidadFundidoAlCambiarComposicion = opActual;
                if (opActual >= 0.80f)
                {
                    transicionFundidoAplicada = true;
                    RegistrarEvento("fundido_papel_reducido", esSonido: false, esColor: false);
                }
                composicionReducidaActual = 1;
                AplicarGeometriaEnTiempo(usoActivo, dur);
                AplicarPoseYContacto(dur, registrarContacto: true, congelarFinal: estado == EstadoEscenaCasa.FinalFijo);
            }

            if (fundido && fundido.isActiveAndEnabled)
            {
                esperandoPicoFundido = true;
                fundido.PulsoTransicion(0.14f, CambiarAComposicionFinal);
            }
            else
            {
                CambiarAComposicionFinal();
            }
        }

        void DispararHitosHasta(float t)
        {
            if (usoActivo == UsoCasa.Habitantes)
            {
                if (!hitoSillaLevantar && t >= 0.95f)
                {
                    hitoSillaLevantar = true;
                    ReproducirSonido("silla_levantar", clipSillaLevantar, 0.78f);
                }
                if (!hitoSillaArrimar && t >= 2.25f)
                {
                    hitoSillaArrimar = true;
                    ReproducirSonido("silla_arrimar", clipSillaArrimar, 0.82f);
                }
                if (!hitoColorManoHab && t >= 2.30f)
                {
                    hitoColorManoHab = true;
                    IniciarColorEnMano(UsoCasa.Habitantes);
                }
                if (!hitoPlatoServir && t >= 3.35f)
                {
                    hitoPlatoServir = true;
                    ReproducirSonido("plato_servir", clipPlatoServir, 0.80f);
                }
                if (!hitoPapelPegar && t >= 3.55f)
                {
                    hitoPapelPegar = true;
                    ReproducirSonido("papel_pegar", clipPapelPegar, 0.76f);
                }
                if (!hitoColorCalleHab && t >= 4.15f)
                {
                    hitoColorCalleHab = true;
                    ExpandirColorACalle(UsoCasa.Habitantes);
                }
            }
            else if (usoActivo == UsoCasa.Fiesta)
            {
                if (!hitoMesaArrastrar && t >= 0.95f)
                {
                    hitoMesaArrastrar = true;
                    ReproducirSonido("mesa_arrastrar", clipMesaArrastrar, 0.84f);
                }
                if (!hitoColorManoFiesta && t >= 1.05f)
                {
                    hitoColorManoFiesta = true;
                    IniciarColorEnMano(UsoCasa.Fiesta);
                }
                if (!hitoPuertaAbrir && t >= 3.15f)
                {
                    hitoPuertaAbrir = true;
                    ReproducirSonido("puerta_abrir", clipPuertaAbrir, 0.82f);
                }
                if (!hitoColorCalleFiesta && t >= 3.30f)
                {
                    hitoColorCalleFiesta = true;
                    ExpandirColorACalle(UsoCasa.Fiesta);
                }
                if (!hitoPasosFiesta && t >= 3.55f)
                {
                    hitoPasosFiesta = true;
                    ReproducirSonido("pasos_fiesta", clipPasosFiesta, 0.78f);
                }
            }
        }

        // ---- Nacimiento del color al óleo en la mano y expansión a la casa y la calle ----

        void IniciarColorEnMano(UsoCasa uso)
        {
            colorEnManoIniciado = true;
            Vector3 posMano = ObtenerPosicionManoActiva(uso);
            posicionManoAlNacerColorMundo = posMano;
            origenColorManoMundo = posMano;

            if (uso == UsoCasa.Habitantes && zonaHabitantes)
            {
                zonaHabitantes.transform.position = posMano;
                zonaHabitantes.Preparar(
                    signo?.BuscarVariante(IdHabitantes)?.visualRehecho,
                    zonaHabitantes.Impresos,
                    zonaHabitantes.Paleta,
                    3.60f,
                    TecnicaDeColor.Oleo);
                zonaHabitantes.Fijar(0.55f);
                RegistrarEvento("color_mano", esSonido: false, esColor: true);
            }
            else if (uso == UsoCasa.Fiesta && zonaFiesta)
            {
                zonaFiesta.transform.position = posMano;
                zonaFiesta.Preparar(
                    signo?.BuscarVariante(IdFiesta)?.visualRehecho,
                    zonaFiesta.Impresos,
                    zonaFiesta.Paleta,
                    3.80f,
                    TecnicaDeColor.Oleo);
                zonaFiesta.Fijar(0.55f);
                RegistrarEvento("color_mano", esSonido: false, esColor: true);
            }
            else if (signo)
            {
                signo.IniciarColorVisualRetrasado(inmediato: false);
                RegistrarEvento("color_mano", esSonido: false, esColor: true);
            }
        }

        void ActualizarColorProgresivoLocal(UsoCasa uso, float t)
        {
            if (!colorEnManoIniciado || colorEnCalleIniciado) return;

            if (uso == UsoCasa.Habitantes && zonaHabitantes)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.30f, 4.10f, t));
                zonaHabitantes.Fijar(Mathf.Lerp(0.55f, 5.40f, u));
            }
            else if (uso == UsoCasa.Fiesta && zonaFiesta)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.05f, 3.25f, t));
                zonaFiesta.Fijar(Mathf.Lerp(0.55f, 5.20f, u));
            }
        }

        void ExpandirColorACalle(UsoCasa uso)
        {
            if (colorEnCalleIniciado) return;
            colorEnCalleIniciado = true;

            if (uso == UsoCasa.Habitantes && zonaHabitantes)
            {
                zonaHabitantes.transform.localPosition = posBaseZonaHab;
                zonaHabitantes.Preparar(
                    signo?.BuscarVariante(IdHabitantes)?.visualRehecho,
                    zonaHabitantes.Impresos,
                    zonaHabitantes.Paleta,
                    alcanceBaseZonaHab,
                    TecnicaDeColor.Oleo);
                if (enModoReducirMovimiento) zonaHabitantes.Fijar(zonaHabitantes.Total);
                else zonaHabitantes.Fijar(Mathf.Max(zonaHabitantes.Tiempo, 3.8f));
            }
            else if (uso == UsoCasa.Fiesta && zonaFiesta)
            {
                zonaFiesta.transform.localPosition = posBaseZonaFiesta;
                zonaFiesta.Preparar(
                    signo?.BuscarVariante(IdFiesta)?.visualRehecho,
                    zonaFiesta.Impresos,
                    zonaFiesta.Paleta,
                    alcanceBaseZonaFiesta,
                    TecnicaDeColor.Oleo);
                if (enModoReducirMovimiento) zonaFiesta.Fijar(zonaFiesta.Total);
                else zonaFiesta.Fijar(Mathf.Max(zonaFiesta.Tiempo, 3.8f));
            }
            else if (signo)
            {
                signo.IniciarColorVisualRetrasado(inmediato: enModoReducirMovimiento);
            }

            RegistrarEvento("color_calle", esSonido: false, esColor: true);
        }

        void SincronizarColorParaCaptura(UsoCasa uso, float t)
        {
            ZonaDeColor activa = uso == UsoCasa.Habitantes ? zonaHabitantes : zonaFiesta;
            ZonaDeColor otra = uso == UsoCasa.Habitantes ? zonaFiesta : zonaHabitantes;
            if (otra) otra.Retirar();
            if (!activa) return;

            float dur = DuracionDeUso(uso);
            if (uso == UsoCasa.Habitantes)
            {
                if (t < 2.30f)
                {
                    activa.Retirar();
                }
                else if (t < 4.15f)
                {
                    Vector3 posM = ObtenerPosicionManoActiva(UsoCasa.Habitantes);
                    activa.transform.position = posM;
                    activa.Preparar(signo?.BuscarVariante(IdHabitantes)?.visualRehecho, activa.Impresos, activa.Paleta, 3.60f, TecnicaDeColor.Oleo);
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.30f, 4.10f, t));
                    activa.Fijar(Mathf.Lerp(0.55f, 5.40f, u));
                }
                else
                {
                    activa.transform.localPosition = posBaseZonaHab;
                    activa.Preparar(signo?.BuscarVariante(IdHabitantes)?.visualRehecho, activa.Impresos, activa.Paleta, alcanceBaseZonaHab, TecnicaDeColor.Oleo);
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.15f, dur, t));
                    activa.Fijar(Mathf.Lerp(3.8f, activa.Total, u));
                }
            }
            else
            {
                if (t < 1.05f)
                {
                    activa.Retirar();
                }
                else if (t < 3.30f)
                {
                    Vector3 posM = ObtenerPosicionManoActiva(UsoCasa.Fiesta);
                    activa.transform.position = posM;
                    activa.Preparar(signo?.BuscarVariante(IdFiesta)?.visualRehecho, activa.Impresos, activa.Paleta, 3.80f, TecnicaDeColor.Oleo);
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.05f, 3.25f, t));
                    activa.Fijar(Mathf.Lerp(0.55f, 5.20f, u));
                }
                else
                {
                    activa.transform.localPosition = posBaseZonaFiesta;
                    activa.Preparar(signo?.BuscarVariante(IdFiesta)?.visualRehecho, activa.Impresos, activa.Paleta, alcanceBaseZonaFiesta, TecnicaDeColor.Oleo);
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.30f, dur, t));
                    activa.Fijar(Mathf.Lerp(3.8f, activa.Total, u));
                }
            }
        }

        Vector3 ObtenerPosicionManoActiva(UsoCasa uso)
        {
            if (uso == UsoCasa.Habitantes && quienesHabitan)
            {
                ComportamientoMundo5 comp = ObtenerCompHabitantes();
                if (comp) return comp.PosicionManoDMundo;
                if (puntoAgarreSillaD) return puntoAgarreSillaD.position;
            }
            else if (uso == UsoCasa.Fiesta && fiestaCalle)
            {
                ComportamientoMundo5 comp = ObtenerCompFiesta();
                if (comp) return comp.PosicionManoDMundo;
                if (puntoAgarreMesaDer) return puntoAgarreMesaDer.position;
            }
            return transform.TransformPoint(new Vector3(0f, 1.0f, -2.5f));
        }

        // ---- Geometría física de mobiliario, puerta, plato, dibujo y guirnalda ----

        static readonly Vector3 PosSillaArrimada = new(-0.36f, 0f, -1.96f);
        static readonly Quaternion RotSillaArrimada = Quaternion.Euler(0f, 168f, 0f);
        static readonly Vector3 PosPlatoServido = new(-0.48f, 0.785f, -2.38f);
        static readonly Vector3 PosMesaApartada = new(1.22f, 0f, -4.74f);
        static readonly Quaternion RotMesaApartada = Quaternion.Euler(0f, 6f, 0f);

        void AplicarGeometriaEnTiempo(UsoCasa uso, float t)
        {
            if (uso == UsoCasa.Habitantes)
            {
                // Mesa en el centro de la habitación; puerta entreabierta acogedora (64°).
                if (hojaPuertaCasa) hojaPuertaCasa.localRotation = Quaternion.Euler(0f, 64f, 0f);
                if (mesaMovible) mesaMovible.SetLocalPositionAndRotation(posBaseMesa, rotBaseMesa);
                if (sillaRemendada) sillaRemendada.SetLocalPositionAndRotation(posBaseSillaRem, rotBaseSillaRem);
                if (sillaFondo) sillaFondo.SetLocalPositionAndRotation(posBaseSillaFondo, rotBaseSillaFondo);
                if (guirnaldaInteriorFiesta) guirnaldaInteriorFiesta.gameObject.SetActive(false);
                if (farolDejadoEntrada) farolDejadoEntrada.gameObject.SetActive(t >= 0.65f);

                // 0,95 a 2,35 s: la tercera silla se levanta suavemente y se arrima frente a la mesa (espera a alguien).
                if (sillaExtraHabitantes)
                {
                    float uSilla = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 2.35f, t));
                    Vector3 p = Vector3.Lerp(posBaseSillaExtra, PosSillaArrimada, uSilla);
                    p.y += Mathf.Sin(uSilla * Mathf.PI) * 0.14f;
                    sillaExtraHabitantes.localPosition = p;
                    sillaExtraHabitantes.localRotation = Quaternion.Slerp(rotBaseSillaExtra, RotSillaArrimada, uSilla);
                }

                // 2,75 a 3,65 s: el tercer plato se sirve delante de la silla recién arrimada.
                if (platoExtraServido)
                {
                    platoExtraServido.gameObject.SetActive(true);
                    float uPlato = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.75f, 3.65f, t));
                    Vector3 p = Vector3.Lerp(posBasePlato, PosPlatoServido, uPlato);
                    p.y += Mathf.Sin(uPlato * Mathf.PI) * 0.15f;
                    platoExtraServido.localPosition = p;
                    platoExtraServido.localRotation = Quaternion.Slerp(rotBasePlato, Quaternion.Euler(0f, -18f, 0f), uPlato);
                }

                // 3,20 a 3,95 s: el dibujo a mano de la mesa desde dentro se pega cubriendo media postal de la fachada.
                if (dibujoMesaPared)
                {
                    float uDib = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.20f, 3.95f, t));
                    bool visible = uDib > 0.02f;
                    dibujoMesaPared.gameObject.SetActive(visible);
                    if (visible)
                    {
                        dibujoMesaPared.localPosition = Vector3.Lerp(posBaseDibujo + new Vector3(0.24f, -0.18f, 0.10f), posBaseDibujo, uDib);
                        dibujoMesaPared.localRotation = Quaternion.Slerp(rotBaseDibujo * Quaternion.Euler(0f, -14f, 6f), rotBaseDibujo, uDib);
                        dibujoMesaPared.localScale = escalaBaseDibujo;
                    }
                }
            }
            else if (uso == UsoCasa.Fiesta)
            {
                // Sin dibujo sobre la postal, sin plato extra, sin farol en banqueta; guirnalda interior al abrir la puerta.
                if (dibujoMesaPared) dibujoMesaPared.gameObject.SetActive(false);
                if (platoExtraServido)
                {
                    platoExtraServido.SetLocalPositionAndRotation(posBasePlato, rotBasePlato);
                    platoExtraServido.gameObject.SetActive(false);
                }
                if (farolDejadoEntrada) farolDejadoEntrada.gameObject.SetActive(false);

                // 0,90 a 2,55 s: la mesa se empuja contra la pared del fondo; las sillas se apartan al muro izquierdo.
                float uEmpuje = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.90f, 2.55f, t));
                if (mesaMovible)
                {
                    mesaMovible.localPosition = Vector3.Lerp(posBaseMesa, PosMesaApartada, uEmpuje);
                    mesaMovible.localRotation = Quaternion.Slerp(rotBaseMesa, RotMesaApartada, uEmpuje);
                }
                if (sillaRemendada)
                {
                    sillaRemendada.localPosition = Vector3.Lerp(posBaseSillaRem, new Vector3(3.10f, 0f, -2.55f), uEmpuje);
                    sillaRemendada.localRotation = Quaternion.Slerp(rotBaseSillaRem, Quaternion.Euler(0f, -92f, 0f), uEmpuje);
                }
                if (sillaFondo)
                {
                    sillaFondo.localPosition = Vector3.Lerp(posBaseSillaFondo, new Vector3(2.58f, 0f, -4.55f), uEmpuje);
                    sillaFondo.localRotation = Quaternion.Slerp(rotBaseSillaFondo, Quaternion.Euler(0f, -82f, 0f), uEmpuje);
                }
                if (sillaExtraHabitantes)
                {
                    sillaExtraHabitantes.localPosition = Vector3.Lerp(posBaseSillaExtra, new Vector3(3.10f, 0f, -1.55f), uEmpuje);
                    sillaExtraHabitantes.localRotation = Quaternion.Slerp(rotBaseSillaExtra, Quaternion.Euler(0f, -98f, 0f), uEmpuje);
                }

                // 3,10 a 3,75 s: la hoja de la puerta se abre de par en par (64° a 96°) y se despliega la guirnalda interior.
                float uPuerta = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.10f, 3.75f, t));
                if (hojaPuertaCasa)
                    hojaPuertaCasa.localRotation = Quaternion.Euler(0f, Mathf.Lerp(64f, 96f, uPuerta), 0f);
                if (guirnaldaInteriorFiesta)
                    guirnaldaInteriorFiesta.gameObject.SetActive(uPuerta > 0.25f);
            }
        }

        // ---- Coreografía de personas e IK de contacto medido ----

        void AplicarPoseYContacto(float t, bool registrarContacto, bool congelarFinal)
        {
            enContactoEsteFotograma = false;
            float distFrame = -1f;
            string faseFrame = "";

            if (usoActivo == UsoCasa.Habitantes)
                AplicarPersonasHabitantes(t, registrarContacto, congelarFinal, ref enContactoEsteFotograma, ref distFrame, ref faseFrame);
            else if (usoActivo == UsoCasa.Fiesta)
                AplicarPersonasFiesta(t, registrarContacto, congelarFinal, ref enContactoEsteFotograma, ref distFrame, ref faseFrame);

            if (enContactoEsteFotograma && distFrame >= 0f)
            {
                distanciaContactoActual = distFrame;
                if (t >= DuracionDeUso(usoActivo) - 0.05f)
                    distanciaContactoFinal = distFrame;
                if (registrarContacto)
                {
                    muestrasDeContacto++;
                    if (distFrame > maxDistanciaContactoRegistrada)
                    {
                        maxDistanciaContactoRegistrada = distFrame;
                        faseMaxDistanciaContacto = faseFrame;
                    }
                }
            }
        }

        void AplicarPersonasHabitantes(float t, bool registrarContacto, bool congelarFinal, ref bool enContacto, ref float distContacto, ref string faseContacto)
        {
            // En Uso 1 los invitados de fiesta quedan fuera / ocultos; el vecino interior ayuda con el dibujo de la mesa.
            if (invitadoFiestaA) invitadoFiestaA.gameObject.SetActive(false);
            if (invitadoFiestaB) invitadoFiestaB.gameObject.SetActive(false);

            // Quien representa la fiesta permanece apartado fuera del encuadre de la puerta.
            if (fiestaCalle)
            {
                fiestaCalle.transform.SetLocalPositionAndRotation(posBaseFiesta, rotBaseFiesta);
                ComportamientoMundo5 compF = ObtenerCompFiesta();
                if (compF)
                {
                    compF.LimpiarCoreografia();
                    compF.ForzarEstado(false, inmediato: true);
                }
            }
            if (vecinoFiesta)
            {
                vecinoFiesta.transform.SetLocalPositionAndRotation(posBaseVecinoFiesta, rotBaseVecinoFiesta);
            }

            // 1. Quienes habitan:
            //    0,00-0,95 s entra por la puerta abierta hasta detrás de la tercera silla;
            //    0,95-2,40 s agarra el respaldo con las dos manos, levanta y arrima la silla frente a la mesa;
            //    2,40-3,85 s rodea hacia el borde derecho de la mesa y sirve el tercer plato con la mano derecha;
            //    3,85-5,40 s queda en tres cuartos junto a la silla vacía con la mano derecha apoyada en el respaldo (espera).
            if (quienesHabitan)
            {
                Vector3 posEnPuerta = new(0.68f, 0f, -0.45f);
                Vector3 posDetrasSillaIni = sillaExtraHabitantes
                    ? transform.InverseTransformPoint(sillaExtraHabitantes.TransformPoint(new Vector3(0f, 0f, -0.50f)))
                    : new Vector3(1.95f, 0f, -1.55f);
                Vector3 posSirviendoIni = new(-0.92f, 0f, -2.68f);
                Vector3 posSirviendoFin = new(-0.76f, 0f, -2.22f);
                Vector3 posFinalEspera = new(-0.84f, 0f, -1.62f);

                Vector3 posLoc;
                float yawLoc;
                PoseArticulada pose;
                Vector3? miradaMundo = null;
                Vector3? ikD = null, ikI = null, poloD = null, poloI = null;
                float pesoIkD = 0f, pesoIkI = 0f;

                if (t < 0.95f)
                {
                    float u = Mathf.SmoothStep(0f, 1f, t / 0.95f);
                    if (u < 0.45f)
                    {
                        float uA = u / 0.45f;
                        posLoc = Vector3.Lerp(posBaseHabitantes, posEnPuerta, uA);
                        yawLoc = Mathf.LerpAngle(rotBaseHabitantes.eulerAngles.y, -135f, uA);
                    }
                    else
                    {
                        float uB = (u - 0.45f) / 0.55f;
                        posLoc = Vector3.Lerp(posEnPuerta, posDetrasSillaIni, uB);
                        yawLoc = Mathf.LerpAngle(-135f, rotBaseSillaExtra.eulerAngles.y, uB);
                    }
                    pose = GestosMundo5.EvaluarPasoCaminando(t * 1.4f, 0.85f);
                    if (sillaExtraHabitantes) miradaMundo = sillaExtraHabitantes.position + Vector3.up * 0.85f;
                }
                else if (t < 2.42f)
                {
                    // Se mantiene justo detrás del respaldo mientras arrima la silla (contacto con ambas manos).
                    if (sillaExtraHabitantes)
                    {
                        posLoc = transform.InverseTransformPoint(sillaExtraHabitantes.TransformPoint(new Vector3(0f, 0f, -0.50f)));
                        posLoc.y = 0f;
                        yawLoc = sillaExtraHabitantes.localEulerAngles.y;
                    }
                    else
                    {
                        posLoc = posDetrasSillaIni;
                        yawLoc = 168f;
                    }
                    float uPaso = Mathf.InverseLerp(0.95f, 2.35f, t);
                    pose = GestosMundo5.EvaluarHabitanteLlevandoSilla(1f, uPaso);
                    if (mesaMovible) miradaMundo = mesaMovible.position + Vector3.up * 0.85f;

                    float pesoAgarre = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 1.08f, t));
                    if (puntoAgarreSillaD)
                    {
                        pesoIkD = pesoAgarre;
                        ikD = puntoAgarreSillaD.position;
                        poloD = quienesHabitan.transform.TransformPoint(new Vector3(0.36f, 1.06f, 0.14f));
                    }
                    if (puntoAgarreSillaI)
                    {
                        pesoIkI = pesoAgarre;
                        ikI = puntoAgarreSillaI.position;
                        poloI = quienesHabitan.transform.TransformPoint(new Vector3(-0.36f, 1.06f, 0.14f));
                    }
                }
                else if (t < 3.85f)
                {
                    float uIr = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.42f, 2.75f, t));
                    float uServir = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.75f, 3.65f, t));
                    Vector3 posDetrasFin = transform.InverseTransformPoint(sillaExtraHabitantes.TransformPoint(new Vector3(0f, 0f, -0.52f)));
                    posDetrasFin.y = 0f;

                    if (t < 2.75f)
                    {
                        posLoc = Vector3.Lerp(posDetrasFin, posSirviendoIni, uIr);
                        yawLoc = Mathf.LerpAngle(168f, 96f, uIr);
                        pose = PoseArticulada.MezclarPorCadena(
                            GestosMundo5.EvaluarPasoCaminando(t * 1.3f, 0.7f),
                            GestosMundo5.EvaluarHabitanteSirviendoPlato(0.8f), uIr, uIr, uIr);
                    }
                    else
                    {
                        posLoc = Vector3.Lerp(posSirviendoIni, posSirviendoFin, uServir);
                        yawLoc = Mathf.LerpAngle(96f, 78f, uServir);
                        pose = GestosMundo5.EvaluarHabitanteSirviendoPlato(1f);
                    }

                    if (puntoAgarrePlato)
                    {
                        miradaMundo = puntoAgarrePlato.position;
                        float pesoPlato = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.68f, 2.82f, t))
                                          * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.68f, 3.85f, t)));
                        pesoIkD = pesoPlato;
                        ikD = puntoAgarrePlato.position;
                        poloD = transform.TransformPoint(posLoc + new Vector3(0.05f, 1.08f, -0.45f));
                    }
                }
                else
                {
                    float uFin = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.85f, 4.35f, t));
                    posLoc = Vector3.Lerp(posSirviendoFin, posFinalEspera, uFin);
                    yawLoc = Mathf.LerpAngle(78f, 152f, uFin);
                    pose = GestosMundo5.EvaluarHabitanteEsperandoEnMesa();
                    miradaMundo = transform.TransformPoint(new Vector3(-0.20f, 1.05f, -2.35f));

                    // Mano izquierda apoyada de forma natural por delante en el respaldo de la tercera silla vacía (esperando).
                    if (puntoAgarreSillaD)
                    {
                        pesoIkI = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.95f, 4.25f, t));
                        ikI = puntoAgarreSillaD.position;
                        poloI = quienesHabitan.transform.TransformPoint(new Vector3(-0.32f, 1.06f, 0.16f));
                    }
                }

                quienesHabitan.transform.localPosition = posLoc;
                quienesHabitan.transform.localRotation = Quaternion.Euler(0f, yawLoc, 0f);

                ComportamientoMundo5 compH = ObtenerCompHabitantes();
                if (compH)
                {
                    // Oculta el farol de mano una vez dejado en la banqueta al entrar (t >= 0,65 s).
                    float escFarol = t >= 0.65f ? 0.001f : 1f;
                    compH.FijarCoreografia(
                        pose, 1f, miradaMundo,
                        ikManoD: ikD, pesoIkD: pesoIkD, poloD: poloD,
                        ikManoI: ikI, pesoIkI: pesoIkI, poloI: poloI,
                        escObjD: 0.001f, escObjI: escFarol, sinGravedadObjetos: true,
                        congelarEnLateUpdate: congelarFinal);
                    compH.AplicarPoseAhora();

                    if (t >= 1.10f && t <= 2.35f && puntoAgarreSillaD && puntoAgarreSillaI && pesoIkD >= 0.99f && pesoIkI >= 0.99f)
                    {
                        enContacto = true;
                        float dD = Vector3.Distance(compH.PosicionManoDMundo, puntoAgarreSillaD.position);
                        float dI = Vector3.Distance(compH.PosicionManoIMundo, puntoAgarreSillaI.position);
                        distContacto = Mathf.Max(dD, dI);
                        if (registrarContacto) faseContacto = $"silla@{t:F2}";
                    }
                    else if (t >= 2.85f && t <= 3.65f && puntoAgarrePlato && pesoIkD >= 0.99f)
                    {
                        enContacto = true;
                        distContacto = Vector3.Distance(compH.PosicionManoDMundo, puntoAgarrePlato.position);
                        if (registrarContacto) faseContacto = $"plato@{t:F2}";
                    }
                    else if (t >= 4.30f && puntoAgarreSillaD && pesoIkI >= 0.99f)
                    {
                        enContacto = true;
                        distContacto = Vector3.Distance(compH.PosicionManoIMundo, puntoAgarreSillaD.position);
                        if (registrarContacto) faseContacto = $"reposo_silla@{t:F2}";
                    }
                }
            }

            // 2. Vecino interior: pega el dibujo a mano de la mesa sobre media postal (3,20-4,05 s) y se aparta para dejarlo ver.
            if (vecinoInteriorDibujo)
            {
                vecinoInteriorDibujo.gameObject.SetActive(true);
                esqVecinoDibujo ??= new EsqueletoPersonaje(vecinoInteriorDibujo);

                Vector3 posPegando = new(1.22f, 0f, -5.00f);
                Vector3 posApartado = new(1.86f, 0f, -4.20f);
                float uApartar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.05f, 4.95f, t));
                Vector3 posV = Vector3.Lerp(posPegando, posApartado, uApartar);
                float yawV = Mathf.LerpAngle(180f, -124f, uApartar);
                vecinoInteriorDibujo.localPosition = posV;
                vecinoInteriorDibujo.localRotation = Quaternion.Euler(0f, yawV, 0f);

                bool pegando = t >= 3.20f && t <= 4.05f;
                PoseArticulada poseV = GestosMundo5.EvaluarVecinoPegandoDibujo(pegando ? 1f : 0.3f, uApartar > 0.5f);
                esqVecinoDibujo.Aplicar(poseV, Vector3.zero, Vector3.zero, 0f, 0f);
                OcultarObjetosDeEsqueleto(esqVecinoDibujo);

                if (pegando && puntoAgarreDibujo)
                {
                    float pesoDib = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.20f, 3.38f, t))
                                    * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.92f, 4.05f, t)));
                    ComportamientoMundo5.ResolverIkDosHuesos(
                        esqVecinoDibujo.ObtenerTransform("Brazo.D"),
                        esqVecinoDibujo.ObtenerTransform("Antebrazo.D"),
                        esqVecinoDibujo.ManoD,
                        puntoAgarreDibujo.position,
                        transform.TransformPoint(posV + new Vector3(-0.35f, 1.24f, -0.10f)),
                        pesoDib);

                    if (pesoDib >= 0.99f && esqVecinoDibujo.ManoD)
                    {
                        float dDib = Vector3.Distance(esqVecinoDibujo.ManoD.position, puntoAgarreDibujo.position);
                        enContacto = true;
                        if (dDib > distContacto)
                        {
                            distContacto = dDib;
                            if (registrarContacto) faseContacto = $"dibujo@{t:F2}";
                        }
                    }
                }
            }
        }

        void AplicarPersonasFiesta(float t, bool registrarContacto, bool congelarFinal, ref bool enContacto, ref float distContacto, ref string faseContacto)
        {
            if (vecinoInteriorDibujo) vecinoInteriorDibujo.gameObject.SetActive(false);

            // Quienes habitan queda apartado en su lado exterior.
            if (quienesHabitan)
            {
                quienesHabitan.transform.SetLocalPositionAndRotation(posBaseHabitantes, rotBaseHabitantes);
                ComportamientoMundo5 compH = ObtenerCompHabitantes();
                if (compH)
                {
                    compH.LimpiarCoreografia();
                    compH.ForzarEstado(false, inmediato: true);
                }
            }

            // 1. Quien representa la fiesta:
            //    0,00-0,90 s entra decidido hasta la mesa central;
            //    0,90-2,55 s empuja la mesa contra el muro del fondo con ambas manos (aquí nace el óleo);
            //    2,55-3,15 s regresa a la jamba derecha de la puerta;
            //    3,15-5,40 s abre de par en par y sostiene la hoja de la puerta con cuerpo y mano izquierda mientras pasa la gente.
            if (fiestaCalle)
            {
                Vector3 posEnPuerta = new(-0.55f, 0f, -0.55f);
                Vector3 posEmpujando = mesaMovible
                    ? transform.InverseTransformPoint(mesaMovible.TransformPoint(new Vector3(0f, 0f, 0.92f)))
                    : new Vector3(0.05f, 0f, -1.83f);
                posEmpujando.y = 0f;
                Vector3 posSosteniendoPuerta = new(-0.86f, 0f, -0.82f);

                Vector3 posLoc;
                float yawLoc;
                PoseArticulada pose;
                Vector3? miradaMundo = null;
                Vector3? ikD = null, ikI = null, poloD = null, poloI = null;
                float pesoIkD = 0f, pesoIkI = 0f;

                if (t < 0.90f)
                {
                    float u = Mathf.SmoothStep(0f, 1f, t / 0.90f);
                    if (u < 0.45f)
                    {
                        float uA = u / 0.45f;
                        posLoc = Vector3.Lerp(posBaseFiesta, posEnPuerta, uA);
                        yawLoc = Mathf.LerpAngle(rotBaseFiesta.eulerAngles.y, 155f, uA);
                    }
                    else
                    {
                        float uB = (u - 0.45f) / 0.55f;
                        posLoc = Vector3.Lerp(posEnPuerta, posEmpujando, uB);
                        yawLoc = Mathf.LerpAngle(155f, 180f, uB);
                    }
                    pose = GestosMundo5.EvaluarPasoCaminando(t * 1.6f, 0.95f);
                    if (mesaMovible) miradaMundo = mesaMovible.position + Vector3.up * 0.78f;
                }
                else if (t < 2.60f)
                {
                    posLoc = posEmpujando;
                    yawLoc = mesaMovible ? mesaMovible.localEulerAngles.y + 180f : 180f;
                    float uEsf = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.90f, 1.05f, t))
                                 * (1f - 0.25f * Mathf.InverseLerp(2.45f, 2.60f, t));
                    pose = GestosMundo5.EvaluarFiestaEmpujandoMesa(uEsf);
                    if (mesaMovible) miradaMundo = mesaMovible.position + Vector3.up * 0.78f;

                    float pesoMesa = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.90f, 1.02f, t))
                                     * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.50f, 2.60f, t)));
                    if (puntoAgarreMesaDer)
                    {
                        pesoIkD = pesoMesa;
                        ikD = puntoAgarreMesaDer.position;
                        poloD = fiestaCalle.transform.TransformPoint(new Vector3(0.40f, 1.02f, 0.16f));
                    }
                    if (puntoAgarreMesaIzq)
                    {
                        pesoIkI = pesoMesa;
                        ikI = puntoAgarreMesaIzq.position;
                        poloI = fiestaCalle.transform.TransformPoint(new Vector3(-0.40f, 1.02f, 0.16f));
                    }
                }
                else if (t < 3.15f)
                {
                    float uVuelta = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.60f, 3.15f, t));
                    Vector3 posFinEmpuje = transform.InverseTransformPoint(mesaMovible.TransformPoint(new Vector3(0f, 0f, 0.92f)));
                    posFinEmpuje.y = 0f;
                    posLoc = Vector3.Lerp(posFinEmpuje, posSosteniendoPuerta, uVuelta);
                    yawLoc = Mathf.LerpAngle(186f, 18f, uVuelta);
                    pose = GestosMundo5.EvaluarPasoCaminando(t * 1.8f, 0.90f);
                    if (puntoAgarrePuerta) miradaMundo = puntoAgarrePuerta.position;
                }
                else
                {
                    float uPuerta = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.15f, 3.75f, t));
                    posLoc = posSosteniendoPuerta;
                    yawLoc = 18f;
                    pose = GestosMundo5.EvaluarFiestaSosteniendoPuerta(uPuerta);
                    miradaMundo = invitadoFiestaB && invitadoFiestaB.gameObject.activeInHierarchy
                        ? invitadoFiestaB.position + Vector3.up * 1.48f
                        : transform.TransformPoint(new Vector3(0.45f, 1.48f, 1.20f));

                    // Mano izquierda aferrada a la hoja de la puerta abierta (< 4 cm); brazo derecho abierto invitando a pasar.
                    if (puntoAgarrePuerta)
                    {
                        pesoIkI = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.15f, 3.30f, t));
                        ikI = puntoAgarrePuerta.position;
                        poloI = transform.TransformPoint(posLoc + new Vector3(-0.22f, 1.06f, 0.24f));
                    }
                }

                fiestaCalle.transform.localPosition = posLoc;
                fiestaCalle.transform.localRotation = Quaternion.Euler(0f, yawLoc, 0f);

                ComportamientoMundo5 compF = ObtenerCompFiesta();
                if (compF)
                {
                    compF.FijarCoreografia(
                        pose, 1f, miradaMundo,
                        ikManoD: ikD, pesoIkD: pesoIkD, poloD: poloD,
                        ikManoI: ikI, pesoIkI: pesoIkI, poloI: poloI,
                        escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true,
                        congelarEnLateUpdate: congelarFinal);
                    compF.AplicarPoseAhora();

                    if (t >= 1.05f && t <= 2.48f && puntoAgarreMesaDer && puntoAgarreMesaIzq && pesoIkD >= 0.99f && pesoIkI >= 0.99f)
                    {
                        enContacto = true;
                        float dD = Vector3.Distance(compF.PosicionManoDMundo, puntoAgarreMesaDer.position);
                        float dI = Vector3.Distance(compF.PosicionManoIMundo, puntoAgarreMesaIzq.position);
                        distContacto = Mathf.Max(dD, dI);
                        if (registrarContacto) faseContacto = $"mesa@{t:F2}";
                    }
                    else if (t >= 3.35f && puntoAgarrePuerta && pesoIkI >= 0.99f)
                    {
                        enContacto = true;
                        distContacto = Vector3.Distance(compF.PosicionManoIMundo, puntoAgarrePuerta.position);
                        if (registrarContacto) faseContacto = $"puerta@{t:F2}";
                    }
                }
            }

            // 2. Otras personas cruzan la puerta abierta hacia la sala despejada (3,25 a 5,40 s).
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (invitadoFiestaA)
            {
                bool mostrarA = t >= 3.15f;
                invitadoFiestaA.gameObject.SetActive(mostrarA);
                if (mostrarA)
                {
                    esqInvitadoA ??= new EsqueletoPersonaje(invitadoFiestaA);
                    float uA = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.20f, 4.75f, t));
                    Vector3 posIniA = new(0.28f, 0f, 2.25f);
                    Vector3 posFinA = new(0.42f, 0f, -2.45f);
                    invitadoFiestaA.localPosition = Vector3.Lerp(posIniA, posFinA, uA);
                    invitadoFiestaA.localRotation = Quaternion.Euler(0f, Mathf.LerpAngle(176f, 22f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.35f, 5.10f, t))), 0f);

                    PoseArticulada pA = uA < 0.85f
                        ? GestosMundo5.EvaluarPasoCaminando(t * 1.65f, 1f)
                        : GestosMundo5.EvaluarInvitadoFiesta(t * 0.8f, dentroSala: true, reducir: reducir);
                    esqInvitadoA.Aplicar(pA, Vector3.zero, Vector3.zero, 0f, 0f);
                    OcultarObjetosDeEsqueleto(esqInvitadoA);
                }
            }

            if (invitadoFiestaB)
            {
                bool mostrarB = t >= 3.55f;
                invitadoFiestaB.gameObject.SetActive(mostrarB);
                if (mostrarB)
                {
                    esqInvitadoB ??= new EsqueletoPersonaje(invitadoFiestaB);
                    float uB = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.60f, 5.10f, t));
                    Vector3 posIniB = new(0.65f, 0f, 3.10f);
                    // Queda justo cruzando el umbral abierto, visible tanto desde la calle como desde dentro.
                    Vector3 posFinB = new(0.32f, 0f, -0.35f);
                    invitadoFiestaB.localPosition = Vector3.Lerp(posIniB, posFinB, uB);
                    invitadoFiestaB.localRotation = Quaternion.Euler(0f, Mathf.LerpAngle(170f, 154f, uB), 0f);

                    PoseArticulada pB = uB < 0.85f
                        ? GestosMundo5.EvaluarPasoCaminando(t * 1.55f + 0.35f, 0.95f)
                        : GestosMundo5.EvaluarInvitadoFiesta(t * 0.7f, dentroSala: false, reducir: reducir);
                    esqInvitadoB.Aplicar(pB, Vector3.zero, Vector3.zero, 0f, 0f);
                    OcultarObjetosDeEsqueleto(esqInvitadoB);
                }
            }

            // El vecino del tambor en la plaza se gira hacia la casa abierta.
            if (vecinoFiesta)
            {
                float uV = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.15f, 4.40f, t));
                vecinoFiesta.transform.localPosition = Vector3.Lerp(posBaseVecinoFiesta, new Vector3(-3.35f, 0f, 1.55f), uV);
                vecinoFiesta.transform.localRotation = Quaternion.Slerp(rotBaseVecinoFiesta, Quaternion.Euler(0f, 48f, 0f), uV);
            }
        }

        // ---- Cámara desde la calle y abandono inmediato con teclado, ratón y mando ----

        void ActivarCamaraDesdeCalle()
        {
            CamaraCompuesta cam = ObtenerCamara();
            if (!cam) return;

            ObtenerEncuadreDesdeCalle(out Vector3 pos, out Vector3 mira, out float fov);
            cam.MostrarPlanoBreve(pos, mira, fov, DuracionDeUso(usoActivo) + 0.85f, saltable: true);

            camaraAcercadaActiva = true;
            observoCelebracion = cam.EstaCelebrando;
            fotogramaInicioCamara = Time.frameCount;
            MovimientoFigura mov = ObtenerMovimiento();
            origenFiguraAlIniciar = mov ? mov.transform.position : Vector3.zero;
            esperandoSoltarMovimiento = LeyendoMovimientoAbandono(mov);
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

            if (accionSalirAbandono != null && accionSalirAbandono.WasPressedThisFrame())
            {
                AbandonarCamara();
                return;
            }

            bool movActivo = LeyendoMovimientoAbandono(mov);
            if (!movActivo)
            {
                esperandoSoltarMovimiento = false;
            }
            else if (!esperandoSoltarMovimiento)
            {
                AbandonarCamara();
                return;
            }

            bool punteroEnUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Mouse rat = Mouse.current;
            if (!punteroEnUi && rat != null && (rat.rightButton.wasPressedThisFrame || rat.leftButton.wasPressedThisFrame
                                || rat.rightButton.isPressed || rat.leftButton.isPressed))
            {
                AbandonarCamara();
                return;
            }

            Gamepad man = Gamepad.current;
            if (man != null && man.rightStick.ReadValue().sqrMagnitude > 0.25f)
            {
                AbandonarCamara();
                return;
            }
        }

        bool LeyendoMovimientoAbandono(MovimientoFigura mov)
        {
            if (mov && mov.EntradaActual.sqrMagnitude > 0.12f) return true;
            if (accionMoverAbandono != null && accionMoverAbandono.ReadValue<Vector2>().sqrMagnitude > 0.12f) return true;
            return false;
        }

        bool EstaPausadaPorMenu()
        {
            MenuDePartida menu = ObtenerMenu();
            if (menu && menu.Abierto) return true;
            CamaraCompuesta cam = ObtenerCamara();
            return cam && cam.BloquearInteraccionExterna;
        }

        // ---- Utilidades internas ----

        void CancelarSecuenciaEnCurso(bool restaurarBase)
        {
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
            hitoSillaLevantar = hitoSillaArrimar = hitoColorManoHab = hitoPlatoServir = hitoPapelPegar = hitoColorCalleHab = false;
            hitoMesaArrastrar = hitoColorManoFiesta = hitoPuertaAbrir = hitoColorCalleFiesta = hitoPasosFiesta = false;
            hitoFundidoReducido = false;
            esperandoPicoFundido = false;
        }

        void GuardarEstadoBase()
        {
            if (estadoBaseGuardado) return;
            estadoBaseGuardado = true;
            if (quienesHabitan) { posBaseHabitantes = quienesHabitan.transform.localPosition; rotBaseHabitantes = quienesHabitan.transform.localRotation; }
            if (fiestaCalle) { posBaseFiesta = fiestaCalle.transform.localPosition; rotBaseFiesta = fiestaCalle.transform.localRotation; }
            if (vecinoFiesta) { posBaseVecinoFiesta = vecinoFiesta.transform.localPosition; rotBaseVecinoFiesta = vecinoFiesta.transform.localRotation; }
            if (hojaPuertaCasa) rotBasePuerta = hojaPuertaCasa.localRotation;
            if (mesaMovible) { posBaseMesa = mesaMovible.localPosition; rotBaseMesa = mesaMovible.localRotation; }
            if (sillaRemendada) { posBaseSillaRem = sillaRemendada.localPosition; rotBaseSillaRem = sillaRemendada.localRotation; }
            if (sillaFondo) { posBaseSillaFondo = sillaFondo.localPosition; rotBaseSillaFondo = sillaFondo.localRotation; }
            if (sillaExtraHabitantes) { posBaseSillaExtra = sillaExtraHabitantes.localPosition; rotBaseSillaExtra = sillaExtraHabitantes.localRotation; }
            if (platoExtraServido) { posBasePlato = platoExtraServido.localPosition; rotBasePlato = platoExtraServido.localRotation; }
            if (dibujoMesaPared)
            {
                posBaseDibujo = dibujoMesaPared.localPosition;
                rotBaseDibujo = dibujoMesaPared.localRotation;
                escalaBaseDibujo = dibujoMesaPared.localScale;
            }
            if (zonaHabitantes) { posBaseZonaHab = zonaHabitantes.transform.localPosition; alcanceBaseZonaHab = zonaHabitantes.Alcance; }
            if (zonaFiesta) { posBaseZonaFiesta = zonaFiesta.transform.localPosition; alcanceBaseZonaFiesta = zonaFiesta.Alcance; }
        }

        void RestaurarOrigenesDeZonas()
        {
            if (zonaHabitantes)
            {
                zonaHabitantes.transform.localPosition = posBaseZonaHab;
                if (signo)
                {
                    VarianteVisualDeUso v = signo.BuscarVariante(IdHabitantes);
                    if (v != null)
                        zonaHabitantes.Preparar(v.visualRehecho, zonaHabitantes.Impresos, zonaHabitantes.Paleta, alcanceBaseZonaHab, TecnicaDeColor.Oleo);
                }
            }
            if (zonaFiesta)
            {
                zonaFiesta.transform.localPosition = posBaseZonaFiesta;
                if (signo)
                {
                    VarianteVisualDeUso v = signo.BuscarVariante(IdFiesta);
                    if (v != null)
                        zonaFiesta.Preparar(v.visualRehecho, zonaFiesta.Impresos, zonaFiesta.Paleta, alcanceBaseZonaFiesta, TecnicaDeColor.Oleo);
                }
            }
        }

        void AplicarVisualEstadoInicial()
        {
            if (!estadoBaseGuardado) return;
            if (quienesHabitan) quienesHabitan.transform.SetLocalPositionAndRotation(posBaseHabitantes, rotBaseHabitantes);
            if (fiestaCalle) fiestaCalle.transform.SetLocalPositionAndRotation(posBaseFiesta, rotBaseFiesta);
            if (vecinoFiesta) vecinoFiesta.transform.SetLocalPositionAndRotation(posBaseVecinoFiesta, rotBaseVecinoFiesta);
            if (hojaPuertaCasa) hojaPuertaCasa.localRotation = rotBasePuerta;
            if (mesaMovible) mesaMovible.SetLocalPositionAndRotation(posBaseMesa, rotBaseMesa);
            if (sillaRemendada) sillaRemendada.SetLocalPositionAndRotation(posBaseSillaRem, rotBaseSillaRem);
            if (sillaFondo) sillaFondo.SetLocalPositionAndRotation(posBaseSillaFondo, rotBaseSillaFondo);
            if (sillaExtraHabitantes) sillaExtraHabitantes.SetLocalPositionAndRotation(posBaseSillaExtra, rotBaseSillaExtra);
            if (platoExtraServido)
            {
                platoExtraServido.SetLocalPositionAndRotation(posBasePlato, rotBasePlato);
                platoExtraServido.gameObject.SetActive(false);
            }
            if (dibujoMesaPared)
            {
                dibujoMesaPared.SetLocalPositionAndRotation(posBaseDibujo, rotBaseDibujo);
                dibujoMesaPared.localScale = escalaBaseDibujo;
                dibujoMesaPared.gameObject.SetActive(false);
            }
            if (guirnaldaInteriorFiesta) guirnaldaInteriorFiesta.gameObject.SetActive(false);
            if (farolDejadoEntrada) farolDejadoEntrada.gameObject.SetActive(false);
            if (vecinoInteriorDibujo) vecinoInteriorDibujo.gameObject.SetActive(false);
            if (invitadoFiestaA) invitadoFiestaA.gameObject.SetActive(false);
            if (invitadoFiestaB) invitadoFiestaB.gameObject.SetActive(false);
        }

        void PausarHabitantesBase(bool pausar)
        {
            if (quienesHabitan) quienesHabitan.enabled = !pausar;
            if (fiestaCalle) fiestaCalle.enabled = !pausar;
            if (vecinoFiesta) vecinoFiesta.enabled = !pausar;
        }

        void LimpiarCoreografias()
        {
            LimpiarCoreografiaDe(ObtenerCompHabitantes());
            LimpiarCoreografiaDe(ObtenerCompFiesta());
        }

        static void LimpiarCoreografiaDe(ComportamientoMundo5 comp)
        {
            if (comp)
            {
                comp.LimpiarCoreografia();
                comp.AplicarPoseAhora();
            }
        }

        ComportamientoMundo5 ObtenerCompHabitantes()
        {
            if (compHabitantesCache) return compHabitantesCache;
            return compHabitantesCache = quienesHabitan ? quienesHabitan.GetComponentInChildren<ComportamientoMundo5>(true) : null;
        }

        ComportamientoMundo5 ObtenerCompFiesta()
        {
            if (compFiestaCache) return compFiestaCache;
            return compFiestaCache = fiestaCalle ? fiestaCalle.GetComponentInChildren<ComportamientoMundo5>(true) : null;
        }

        static void OcultarObjetosDeEsqueleto(EsqueletoPersonaje esq)
        {
            if (esq == null) return;
            Transform od = esq.ObtenerTransform("Objeto.D");
            if (od) od.localScale = Vector3.one * 0.001f;
            Transform oi = esq.ObtenerTransform("Objeto.I");
            if (oi) oi.localScale = Vector3.one * 0.001f;
        }

        static UsoCasa ResolverUso(string idPersona)
        {
            if (string.IsNullOrWhiteSpace(idPersona)) return UsoCasa.Ninguno;
            if (idPersona.Contains("habitan", StringComparison.OrdinalIgnoreCase)) return UsoCasa.Habitantes;
            if (idPersona.Contains("fiesta", StringComparison.OrdinalIgnoreCase)) return UsoCasa.Fiesta;
            return UsoCasa.Ninguno;
        }

        void SilenciarSimulacroSiExiste()
        {
            if (!simulacroCache) simulacroCache = GetComponentInChildren<SonidoSimulacro>(true);
            if (simulacroCache && simulacroCache.EstaSonando) simulacroCache.Detener();
        }

        void AsegurarFuenteEfectos()
        {
            if (fuenteEfectos) return;
            Transform nodo = transform.Find("Sonido · EscenaCasaBarrioViejo");
            GameObject go = nodo ? nodo.gameObject : new GameObject("Sonido · EscenaCasaBarrioViejo");
            if (!nodo)
            {
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 1.4f, -2.0f);
            }
            fuenteEfectos = go.GetComponent<AudioSource>();
            if (!fuenteEfectos) fuenteEfectos = go.AddComponent<AudioSource>();
            fuenteEfectos.playOnAwake = false;
            fuenteEfectos.loop = false;
            fuenteEfectos.dopplerLevel = 0f;
            fuenteEfectos.spatialBlend = 0.65f;
            fuenteEfectos.minDistance = 2.5f;
            fuenteEfectos.maxDistance = 18f;
        }

        void ReproducirSonido(string nombreEvento, AudioClip clip, float volumen)
        {
            if (!ClipValido(clip) || !Application.isPlaying) return;
            AsegurarFuenteEfectos();
            MemoriaSonido.AsegurarCargado(clip);
            fuenteEfectos.PlayOneShot(clip, Mathf.Clamp01(volumen) * MezcladorDeVolumen.Voces);
            RegistrarEvento(nombreEvento, esSonido: true, esColor: false);
        }

        void RegistrarEvento(string nombre, bool esSonido, bool esColor)
        {
            eventosRegistrados.Add(new EventoDeEscenaCasa(nombre, tiempoActual, Time.time, esSonido, esColor));
        }

        void RetenerSonidos()
        {
            AudioClip[] todos =
            {
                clipSillaLevantar, clipSillaArrimar, clipPlatoServir, clipPapelPegar,
                clipMesaArrastrar, clipPuertaAbrir, clipPasosFiesta,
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

        CamaraCompuesta ObtenerCamara() => camaraCache ? camaraCache : camaraCache = FindAnyObjectByType<CamaraCompuesta>();
        MovimientoFigura ObtenerMovimiento() => movimientoCache ? movimientoCache : movimientoCache = FindAnyObjectByType<MovimientoFigura>();
        MenuDePartida ObtenerMenu() => menuCache ? menuCache : menuCache = FindAnyObjectByType<MenuDePartida>();
    }
}
