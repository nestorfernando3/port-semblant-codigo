using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PortSemblant.Mundo2
{
    public enum EstadoEscenaCafe
    {
        Inactiva,
        EnCurso,
        FinalFijo,
    }

    public enum UsoSacoCafe
    {
        Ninguno,
        QuienCultiva,
        QuienCarga,
    }

    public readonly struct EventoDeEscenaCafe
    {
        public readonly string Nombre;
        public readonly float TiempoEscena;
        public readonly float TiempoJuego;
        public readonly bool EsSonido;
        public readonly bool EsColor;

        public EventoDeEscenaCafe(string nombre, float tiempoEscena, float tiempoJuego, bool esSonido, bool esColor)
        {
            Nombre = nombre;
            TiempoEscena = tiempoEscena;
            TiempoJuego = tiempoJuego;
            EsSonido = esSonido;
            EsColor = esColor;
        }
    }

    /// <summary>
    /// Coreografía física, sonora y de composición fija final del signo clave «El saco de café»
    /// (Almacenes del muelle, Mundo 2).
    /// - Uso 0 (<c>quien-cultiva</c>, 5,2 s): abre la costura del saco, mete la mano, huele y deja caer
    ///   los granos entre los dedos sobre la boca abierta.
    /// - Uso 1 (<c>quien-carga</c>, 5,6 s): se agacha, lo echa al hombro entre dos, camina tres pasos con
    ///   las rodillas dobladas (cadera baja medida), para, cambia de hombro y lo deja con golpe y polvo.
    /// También expone <see cref="AplicarComposicionFinalInmediata"/> para carga de partida y Regreso sin animación.
    /// </summary>
    [DefaultExecutionOrder(8)]
    public sealed class EscenaSacoCafe : MonoBehaviour
    {
        public const string IdCultiva = "quien-cultiva";
        public const string IdCarga = "quien-carga";
        public const float DuracionCultiva = 5.2f;
        public const float DuracionCarga = 5.6f;

        [Header("Vínculo de escena")]
        [SerializeField] SignoEnEscena signo;
        [SerializeField] bool compactoRegreso;

        [Header("Habitantes y ayudante")]
        [SerializeField] HabitanteEnEscena quienCultiva;
        [SerializeField] HabitanteEnEscena quienCarga;
        [SerializeField] Transform companeroCarga;

        [Header("Sacos y puntos de contacto")]
        [SerializeField] Transform tarimaCargaInicial;
        [SerializeField] Transform tarimaDescarga;
        [SerializeField] Transform sacoMovible;
        [SerializeField] Transform sacoAbierto;
        [SerializeField] Transform puntoCosturaD;
        [SerializeField] Transform puntoCosturaI;
        [SerializeField] Transform puntoInteriorGranos;
        [SerializeField] Transform puntoBordeSacoI;
        [SerializeField] Transform puntoAgarreCargaD;
        [SerializeField] Transform puntoAgarreCargaI;
        [SerializeField] Transform puntoAgarreAyudanteD;
        [SerializeField] Transform puntoAgarreAyudanteI;
        [SerializeField] Transform puntoApoyoSacoD;
        [SerializeField] Transform puntoApoyoSacoI;
        [SerializeField] Transform chorreoGranos;
        [SerializeField] Transform punadoGranosMano;
        [SerializeField] Transform nubePolvoImpacto;
        [SerializeField] Transform marcasArrastreDescarga;

        [Header("Zonas de color (orden fijo: 0 cultiva, 1 carga)")]
        [SerializeField] ZonaDeColor zonaCultiva;
        [SerializeField] ZonaDeColor zonaCarga;

        [Header("Sonidos de acción (CargaMundo2)")]
        [SerializeField] AudioClip clipCosturaAbrir;
        [SerializeField] AudioClip clipGranosMano;
        [SerializeField] AudioClip clipGranosCaer;
        [SerializeField] AudioClip clipSacoAgarrar;
        [SerializeField] AudioClip clipSacoHombro;
        [SerializeField] AudioClip clipPaso1;
        [SerializeField] AudioClip clipPaso2;
        [SerializeField] AudioClip clipPaso3;
        [SerializeField] AudioClip clipCambiarHombro;
        [SerializeField] AudioClip clipSacoGolpe;
        [SerializeField] AudioClip clipPolvoNube;

        // Estado base para cancelar, restaurar y releer sin deriva.
        bool estadoBaseGuardado;
        Vector3 posBaseCultiva, posBaseCarga, posBaseCompanero;
        Quaternion rotBaseCultiva, rotBaseCarga, rotBaseCompanero;
        Vector3 posBaseSacoMovible, escalaBaseSacoMovible;
        Quaternion rotBaseSacoMovible;
        Vector3 posBaseSacoAbierto;
        Quaternion rotBaseSacoAbierto;
        Vector3 posBaseZonaCultiva, posBaseZonaCarga;
        float alcanceBaseZonaCultiva = 5.6f;
        float alcanceBaseZonaCarga = 5.8f;

        EsqueletoPersonaje esqueletoCompanero;
        Transform[] motasPolvo = Array.Empty<Transform>();
        Vector3[] dirPolvo = Array.Empty<Vector3>();
        Transform[] granosChorreo = Array.Empty<Transform>();
        Vector3[] baseGranosChorreo = Array.Empty<Vector3>();

        EstadoEscenaCafe estado = EstadoEscenaCafe.Inactiva;
        UsoSacoCafe usoActivo = UsoSacoCafe.Ninguno;
        float tiempoActual;
        float duracionUltimaAccion;
        int vecesReproducida;
        bool enModoReducirMovimiento;
        int composicionReducidaActual;
        bool transicionFundidoAplicada;
        float opacidadFundidoAlCambiarComposicion;
        bool esperandoPicoFundido;

        bool colorLocalIniciado;
        bool colorNaveIniciado;
        bool hitoCostura, hitoGranosMano, hitoColorLocal, hitoGranosCaer, hitoColorNave;
        bool hitoAgarrar, hitoHombro, hitoPaso1, hitoPaso2, hitoPaso3, hitoCambiarHombro, hitoGolpe, hitoPolvo;
        bool hitoFundidoReducido;
        bool poseFinalFijada;
        int aplicacionesPoseEnFinalFijo;
        MenuDePartida menuCache;
        ComportamientoMundo2 compCultivaCache;
        ComportamientoMundo2 compCargaCache;
        InputAction accionAbandonarMover;
        InputAction accionAbandonarSalir;

        public int AplicacionesPoseEnFinalFijo => aplicacionesPoseEnFinalFijo;

        // Mediciones reales en juego (sin valores supuestos).
        float distanciaContactoActual = -1f;
        float maxDistanciaContactoRegistrada;
        float tiempoMaxContacto = -1f;
        string detalleMaxContacto = "";
        int muestrasDeContacto;
        bool enContactoEsteFotograma;
        float alturaCaderaDePieCarga = -1f;
        float alturaCaderaMinimaAlCargar = float.PositiveInfinity;
        float alturaCaderaMinimaAlCaminar = float.PositiveInfinity;
        float alturaCaderaActualCarga = -1f;
        float distanciaSacoRecorrida;
        int pasosCargadosContados;
        bool cambioDeHombroRealizado;

        CamaraCompuesta camaraCache;
        MovimientoFigura movimientoCache;
        SonidoSimulacro simulacroCache;
        AudioSource fuenteEfectos;
        bool camaraAcercadaActiva;
        bool esperandoSoltarMovimiento;
        bool observoCelebracion;
        int fotogramaInicioCamara = -1;
        Vector3 origenFiguraAlIniciar;

        readonly List<EventoDeEscenaCafe> eventosRegistrados = new();
        readonly HashSet<AudioClip> clipsRetenidos = new();

        public EstadoEscenaCafe Estado => estado;
        public UsoSacoCafe UsoActivo => usoActivo;
        public float TiempoActual => tiempoActual;
        public float DuracionActual => DuracionDeUso(usoActivo);
        public float DuracionUltimaAccion => duracionUltimaAccion;
        public int VecesReproducida => vecesReproducida;
        public bool EnModoReducirMovimiento => enModoReducirMovimiento;
        public int ComposicionReducidaActual => composicionReducidaActual;
        public bool TransicionFundidoAplicada => transicionFundidoAplicada;
        public float OpacidadFundidoAlCambiarComposicion => opacidadFundidoAlCambiarComposicion;
        public bool EsperandoPicoFundido => esperandoPicoFundido;
        public bool CamaraAcercadaActiva => camaraAcercadaActiva;
        public bool ColorLocalIniciado => colorLocalIniciado;
        public bool ColorNaveIniciado => colorNaveIniciado;

        public bool EnContactoActivo => enContactoEsteFotograma;
        public float DistanciaContactoActual => distanciaContactoActual;
        public float MaxDistanciaContactoRegistrada => maxDistanciaContactoRegistrada;
        public float TiempoMaxContacto => tiempoMaxContacto;
        public string DetalleMaxContacto => detalleMaxContacto;
        public int MuestrasDeContacto => muestrasDeContacto;
        public float AlturaCaderaDePieCarga => alturaCaderaDePieCarga;
        public float AlturaCaderaMinimaAlCargar => float.IsInfinity(alturaCaderaMinimaAlCargar) ? -1f : alturaCaderaMinimaAlCargar;
        public float AlturaCaderaMinimaAlCaminar => float.IsInfinity(alturaCaderaMinimaAlCaminar) ? -1f : alturaCaderaMinimaAlCaminar;
        public float AlturaCaderaActualCarga => alturaCaderaActualCarga;
        public float CaidaCaderaAlCargar =>
            alturaCaderaDePieCarga > 0f && !float.IsInfinity(alturaCaderaMinimaAlCargar)
                ? alturaCaderaDePieCarga - alturaCaderaMinimaAlCargar
                : 0f;
        public float CaidaCaderaAlCaminar =>
            alturaCaderaDePieCarga > 0f && !float.IsInfinity(alturaCaderaMinimaAlCaminar)
                ? alturaCaderaDePieCarga - alturaCaderaMinimaAlCaminar
                : 0f;
        public float DistanciaSacoRecorrida => distanciaSacoRecorrida;
        public int PasosCargadosContados => pasosCargadosContados;
        public bool CambioDeHombroRealizado => cambioDeHombroRealizado;
        public bool CosturaAbiertaVisible => sacoAbierto && sacoAbierto.gameObject.activeInHierarchy;
        public bool ChorreoGranosVisible => chorreoGranos && chorreoGranos.gameObject.activeInHierarchy;
        public bool PolvoImpactoVisible => nubePolvoImpacto && nubePolvoImpacto.gameObject.activeInHierarchy;
        public IReadOnlyList<EventoDeEscenaCafe> EventosRegistrados => eventosRegistrados;

        public SignoEnEscena Signo => signo;
        public HabitanteEnEscena QuienCultiva => quienCultiva;
        public HabitanteEnEscena QuienCarga => quienCarga;
        public Transform CompaneroCarga => companeroCarga;
        public Transform SacoMovible => sacoMovible;
        public Transform SacoAbierto => sacoAbierto;
        public Transform TarimaCargaInicial => tarimaCargaInicial;
        public Transform TarimaDescarga => tarimaDescarga;

        public bool TodosLosClipsSonValidos =>
            ClipValido(clipCosturaAbrir) && ClipValido(clipGranosMano) && ClipValido(clipGranosCaer)
            && ClipValido(clipSacoAgarrar) && ClipValido(clipSacoHombro)
            && ClipValido(clipPaso1) && ClipValido(clipPaso2) && ClipValido(clipPaso3)
            && ClipValido(clipCambiarHombro) && ClipValido(clipSacoGolpe) && ClipValido(clipPolvoNube);

        static bool ClipValido(AudioClip c) => c && c.length > 0.01f;

        public static float DuracionDeUso(UsoSacoCafe uso) =>
            uso == UsoSacoCafe.QuienCarga ? DuracionCarga : DuracionCultiva;

        public void Preparar(
            SignoEnEscena signoEscena,
            bool esCompactoRegreso,
            HabitanteEnEscena habCultiva,
            HabitanteEnEscena habCarga,
            Transform ayudante,
            Transform tarimaIni,
            Transform tarimaFin,
            Transform sacoCerrado,
            Transform sacoAbr,
            Transform pCosturaD,
            Transform pCosturaI,
            Transform pInterior,
            Transform pBordeI,
            Transform pAgarreCargaD,
            Transform pAgarreCargaI,
            Transform pAgarreAyudD,
            Transform pAgarreAyudI,
            Transform pApoyoD,
            Transform pApoyoI,
            Transform chorreo,
            Transform punado,
            Transform polvo,
            Transform arrastre,
            ZonaDeColor zCultiva,
            ZonaDeColor zCarga)
        {
            signo = signoEscena;
            compactoRegreso = esCompactoRegreso;
            quienCultiva = habCultiva;
            quienCarga = habCarga;
            companeroCarga = ayudante;
            tarimaCargaInicial = tarimaIni;
            tarimaDescarga = tarimaFin;
            sacoMovible = sacoCerrado;
            sacoAbierto = sacoAbr;
            puntoCosturaD = pCosturaD;
            puntoCosturaI = pCosturaI;
            puntoInteriorGranos = pInterior;
            puntoBordeSacoI = pBordeI;
            puntoAgarreCargaD = pAgarreCargaD;
            puntoAgarreCargaI = pAgarreCargaI;
            puntoAgarreAyudanteD = pAgarreAyudD;
            puntoAgarreAyudanteI = pAgarreAyudI;
            puntoApoyoSacoD = pApoyoD;
            puntoApoyoSacoI = pApoyoI;
            chorreoGranos = chorreo;
            punadoGranosMano = punado;
            nubePolvoImpacto = polvo;
            marcasArrastreDescarga = arrastre;
            zonaCultiva = zCultiva;
            zonaCarga = zCarga;
        }

        public void PrepararSonidos(
            AudioClip costura, AudioClip granosMano, AudioClip granosCaer,
            AudioClip agarrar, AudioClip hombro,
            AudioClip paso1, AudioClip paso2, AudioClip paso3,
            AudioClip cambiarHombro, AudioClip golpe, AudioClip polvo)
        {
            clipCosturaAbrir = costura;
            clipGranosMano = granosMano;
            clipGranosCaer = granosCaer;
            clipSacoAgarrar = agarrar;
            clipSacoHombro = hombro;
            clipPaso1 = paso1;
            clipPaso2 = paso2;
            clipPaso3 = paso3;
            clipCambiarHombro = cambiarHombro;
            clipSacoGolpe = golpe;
            clipPolvoNube = polvo;
        }

        void Awake()
        {
            GuardarEstadoBase();
            PrepararParticulasInternas();
            AsegurarFuenteEfectos();
            AplicarVisualEstadoInicial();
        }

        void OnEnable()
        {
            GuardarEstadoBase();
            PrepararParticulasInternas();
            if (signo)
            {
                signo.AlAplicarRehecho -= AlSignoAplicarRehecho;
                signo.AlAplicarRehecho += AlSignoAplicarRehecho;
                signo.AlRetirarRehecho -= AlSignoRetirarRehecho;
                signo.AlRetirarRehecho += AlSignoRetirarRehecho;
            }
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesAbandono;
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccionesAbandono;
            ReconstruirAccionesAbandono();
            RetenerSonidos();
        }

        void OnDisable()
        {
            if (signo)
            {
                signo.AlAplicarRehecho -= AlSignoAplicarRehecho;
                signo.AlRetirarRehecho -= AlSignoRetirarRehecho;
            }
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesAbandono;
            DesecharAccionesAbandono();
            AbandonarCamara(sinRestaurarPlano: true);
            LiberarSonidos();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesAbandono;
            DesecharAccionesAbandono();
        }

        bool companeroReposoAplicado;
        bool simulacroBuscado;

        void Update()
        {
            if (!Application.isPlaying) return;
            if (!camaraAcercadaActiva && estado != EstadoEscenaCafe.EnCurso) return;
            if (EstaPausadaPorMenu()) return;

            if (camaraAcercadaActiva)
                ComprobarAbandonoCamara();

            if (estado != EstadoEscenaCafe.EnCurso) return;

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            AvanzarSecuencia(dt);
        }

        void LateUpdate()
        {
            if (estado == EstadoEscenaCafe.Inactiva)
            {
                if (!companeroReposoAplicado)
                {
                    AplicarCompaneroEnReposo();
                    companeroReposoAplicado = true;
                }
                return;
            }
            companeroReposoAplicado = false;

            float dur = DuracionDeUso(usoActivo);
            if (estado == EstadoEscenaCafe.EnCurso)
            {
                if (EstaPausadaPorMenu()) return;
                poseFinalFijada = false;
                DescongelarHabitantesFinal();
                if (!colorLocalIniciado) SilenciarSimulacroSiExiste();
                if (enModoReducirMovimiento)
                    AplicarPoseYContacto(composicionReducidaActual == 0 ? 0f : dur, registrarContacto: composicionReducidaActual == 1);
                else
                    AplicarPoseYContacto(tiempoActual, registrarContacto: true);
            }
            else if (estado == EstadoEscenaCafe.FinalFijo)
            {
                if (poseFinalFijada) return;
                AplicarPoseYContacto(dur, registrarContacto: false);
                CongelarHabitantesFinal();
                poseFinalFijada = true;
                aplicacionesPoseEnFinalFijo++;
            }
        }

        /// <summary>Encuadre acercado para leer claramente manos, saco, peso, polvo y ambos usos.</summary>
        public void ObtenerEncuadreAcercado(out Vector3 posMundo, out Vector3 miradaMundo, out float fov)
        {
            Vector3 posLocal = compactoRegreso
                ? new Vector3(0.45f, 1.82f, 7.65f)
                : new Vector3(0.42f, 1.88f, 7.95f);
            Vector3 miraLocal = compactoRegreso
                ? new Vector3(0.28f, 1.18f, 1.55f)
                : new Vector3(0.26f, 1.20f, 1.55f);
            posMundo = transform.TransformPoint(posLocal);
            miradaMundo = transform.TransformPoint(miraLocal);
            fov = 36f;
        }

        /// <summary>
        /// Reconstruye de inmediato la composición fija final de un uso sin reproducir la animación,
        /// con manos en contacto real, saco en su posición final y posturas completas.
        /// Pensado para cargar partida y para el enganche de <c>TramoDeRegreso.cs</c>.
        /// </summary>
        public void AplicarComposicionFinalInmediata(string idPersona)
        {
            GuardarEstadoBase();
            PrepararParticulasInternas();
            UsoSacoCafe uso = ResolverUso(idPersona);
            if (uso == UsoSacoCafe.Ninguno)
            {
                RestaurarEstadoInicial();
                return;
            }

            float dur = DuracionDeUso(uso);
            CancelarSecuenciaEnCurso(restaurarBase: true);
            usoActivo = uso;
            tiempoActual = dur;
            estado = EstadoEscenaCafe.FinalFijo;
            poseFinalFijada = false;
            aplicacionesPoseEnFinalFijo = 0;
            enModoReducirMovimiento = false;
            composicionReducidaActual = 1;
            colorLocalIniciado = true;
            colorNaveIniciado = true;
            MedirCaderaDePieCarga();

            PausarHabitantesBase(true);
            RestaurarOrigenesDeZonas();
            AplicarGeometriaEnTiempo(usoActivo, dur);
            DescongelarHabitantesFinal();
            AplicarPoseYContacto(dur, registrarContacto: true);
            CongelarHabitantesFinal();
            poseFinalFijada = true;
        }

        /// <summary>Coloca la escena en un instante exacto para capturas deterministas.</summary>
        public void AplicarEstadoEnTiempoParaCaptura(string idPersona, float segundos, bool activarColorSiCorresponde = false)
        {
            GuardarEstadoBase();
            PrepararParticulasInternas();
            UsoSacoCafe uso = ResolverUso(idPersona);
            if (uso == UsoSacoCafe.Ninguno) return;

            float dur = DuracionDeUso(uso);
            CancelarSecuenciaEnCurso(restaurarBase: true);
            usoActivo = uso;
            tiempoActual = Mathf.Clamp(segundos, 0f, dur);
            estado = tiempoActual >= dur ? EstadoEscenaCafe.FinalFijo : EstadoEscenaCafe.EnCurso;
            poseFinalFijada = false;
            enModoReducirMovimiento = false;
            MedirCaderaDePieCarga();
            PausarHabitantesBase(true);

            AplicarGeometriaEnTiempo(usoActivo, tiempoActual);
            if (activarColorSiCorresponde)
                SincronizarColorParaCaptura(usoActivo, tiempoActual);
            DescongelarHabitantesFinal();
            AplicarPoseYContacto(tiempoActual, registrarContacto: true);
            if (estado == EstadoEscenaCafe.FinalFijo)
            {
                CongelarHabitantesFinal();
                poseFinalFijada = true;
            }
        }

        /// <summary>Devuelve todos los sacos, personas, polvo y zonas a su estado previo a soltar.</summary>
        public void RestaurarEstadoInicial()
        {
            GuardarEstadoBase();
            PrepararParticulasInternas();
            CancelarSecuenciaEnCurso(restaurarBase: true);
            estado = EstadoEscenaCafe.Inactiva;
            usoActivo = UsoSacoCafe.Ninguno;
            poseFinalFijada = false;
            aplicacionesPoseEnFinalFijo = 0;
            tiempoActual = 0f;
            colorLocalIniciado = false;
            colorNaveIniciado = false;
            enModoReducirMovimiento = false;
            composicionReducidaActual = 0;
            transicionFundidoAplicada = false;
            opacidadFundidoAlCambiarComposicion = 0f;
            distanciaContactoActual = -1f;
            maxDistanciaContactoRegistrada = 0f;
            tiempoMaxContacto = -1f;
            detalleMaxContacto = "";
            muestrasDeContacto = 0;
            enContactoEsteFotograma = false;
            alturaCaderaDePieCarga = -1f;
            alturaCaderaMinimaAlCargar = float.PositiveInfinity;
            alturaCaderaMinimaAlCaminar = float.PositiveInfinity;
            alturaCaderaActualCarga = -1f;
            distanciaSacoRecorrida = 0f;
            pasosCargadosContados = 0;
            cambioDeHombroRealizado = false;
            eventosRegistrados.Clear();
        }

        /// <summary>Abandona el plano acercado sin bloquear a la figura.</summary>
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
            MenuDePartida menu = ObtenerMenu();
            bool bloqueadoPorMenuOCamara = (menu && menu.Abierto)
                                           || (cam && (cam.EstaEncuadrando || cam.BloquearInteraccionExterna));
            if (mov && !bloqueadoPorMenuOCamara)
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
            PrepararParticulasInternas();
            UsoSacoCafe uso = ResolverUso(idPersona);
            if (uso == UsoSacoCafe.Ninguno) return;

            CancelarSecuenciaEnCurso(restaurarBase: true);
            usoActivo = uso;
            estado = EstadoEscenaCafe.EnCurso;
            poseFinalFijada = false;
            aplicacionesPoseEnFinalFijo = 0;
            tiempoActual = 0f;
            duracionUltimaAccion = 0f;
            vecesReproducida++;
            enModoReducirMovimiento = OpcionesDelJuego.ReducirMovimiento;
            composicionReducidaActual = 0;
            transicionFundidoAplicada = false;
            opacidadFundidoAlCambiarComposicion = 0f;
            colorLocalIniciado = false;
            colorNaveIniciado = false;
            distanciaContactoActual = -1f;
            maxDistanciaContactoRegistrada = 0f;
            tiempoMaxContacto = -1f;
            detalleMaxContacto = "";
            muestrasDeContacto = 0;
            enContactoEsteFotograma = false;
            alturaCaderaMinimaAlCargar = float.PositiveInfinity;
            alturaCaderaMinimaAlCaminar = float.PositiveInfinity;
            alturaCaderaActualCarga = -1f;
            distanciaSacoRecorrida = 0f;
            pasosCargadosContados = 0;
            cambioDeHombroRealizado = false;
            eventosRegistrados.Clear();
            ReiniciarHitos();

            MedirCaderaDePieCarga();
            PausarHabitantesBase(true);
            RestaurarOrigenesDeZonas();
            SilenciarSimulacroSiExiste();

            AplicarGeometriaEnTiempo(usoActivo, 0f);
            AplicarPoseYContacto(0f, registrarContacto: false);
            ActivarCamaraAcercada();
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
                ActualizarColorProgresivo(usoActivo, tiempoActual);
            }

            DispararHitosHasta(tiempoActual);

            if (tiempoActual >= dur && !esperandoPicoFundido)
            {
                duracionUltimaAccion = tiempoActual;
                estado = EstadoEscenaCafe.FinalFijo;
                composicionReducidaActual = 1;
                AplicarGeometriaEnTiempo(usoActivo, dur);
                if (!colorNaveIniciado)
                    ExpandirColorANave(usoActivo);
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
                if (estado == EstadoEscenaCafe.Inactiva) return;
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
                fundido.PulsoTransicion(0.14f, CambiarAComposicionFinal);
            }
            else
            {
                CambiarAComposicionFinal();
            }
        }

        void DispararHitosHasta(float t)
        {
            if (usoActivo == UsoSacoCafe.QuienCultiva)
            {
                if (!hitoCostura && t >= 0.95f)
                {
                    hitoCostura = true;
                    ReproducirSonido("costura_abrir", clipCosturaAbrir, 0.80f);
                }
                if (!hitoGranosMano && t >= 1.95f)
                {
                    hitoGranosMano = true;
                    ReproducirSonido("granos_mano", clipGranosMano, 0.80f);
                }
                if (!hitoColorLocal && t >= 2.15f)
                {
                    hitoColorLocal = true;
                    IniciarColorLocal(UsoSacoCafe.QuienCultiva);
                }
                if (!hitoGranosCaer && t >= 3.85f)
                {
                    hitoGranosCaer = true;
                    ReproducirSonido("granos_caer", clipGranosCaer, 0.84f);
                }
                if (!hitoColorNave && t >= 4.10f)
                {
                    hitoColorNave = true;
                    ExpandirColorANave(UsoSacoCafe.QuienCultiva);
                }
            }
            else if (usoActivo == UsoSacoCafe.QuienCarga)
            {
                if (!hitoAgarrar && t >= 0.45f)
                {
                    hitoAgarrar = true;
                    ReproducirSonido("saco_agarrar", clipSacoAgarrar, 0.78f);
                }
                if (!hitoHombro && t >= 1.55f)
                {
                    hitoHombro = true;
                    ReproducirSonido("saco_al_hombro", clipSacoHombro, 0.86f);
                }
                if (!hitoColorLocal && t >= 1.80f)
                {
                    hitoColorLocal = true;
                    IniciarColorLocal(UsoSacoCafe.QuienCarga);
                }
                if (!hitoPaso1 && t >= 2.10f)
                {
                    hitoPaso1 = true;
                    pasosCargadosContados++;
                    ReproducirSonido("paso_cargado_1", clipPaso1, 0.78f);
                }
                if (!hitoPaso2 && t >= 2.60f)
                {
                    hitoPaso2 = true;
                    pasosCargadosContados++;
                    ReproducirSonido("paso_cargado_2", clipPaso2, 0.80f);
                }
                if (!hitoPaso3 && t >= 3.12f)
                {
                    hitoPaso3 = true;
                    pasosCargadosContados++;
                    ReproducirSonido("paso_cargado_3", clipPaso3, 0.82f);
                }
                if (!hitoCambiarHombro && t >= 3.65f)
                {
                    hitoCambiarHombro = true;
                    cambioDeHombroRealizado = true;
                    ReproducirSonido("cambiar_hombro", clipCambiarHombro, 0.84f);
                }
                if (!hitoGolpe && t >= 5.02f)
                {
                    hitoGolpe = true;
                    ReproducirSonido("saco_golpe", clipSacoGolpe, 0.90f);
                }
                if (!hitoPolvo && t >= 5.08f)
                {
                    hitoPolvo = true;
                    ReproducirSonido("polvo_nube", clipPolvoNube, 0.82f);
                    ExpandirColorANave(UsoSacoCafe.QuienCarga);
                }
            }
        }

        void IniciarColorLocal(UsoSacoCafe uso)
        {
            colorLocalIniciado = true;
            if (uso == UsoSacoCafe.QuienCultiva && zonaCultiva)
            {
                if (sacoAbierto) zonaCultiva.transform.position = sacoAbierto.position + Vector3.up * 0.85f;
                zonaCultiva.Preparar(
                    signo?.BuscarVariante(IdCultiva)?.visualRehecho,
                    zonaCultiva.Impresos,
                    zonaCultiva.Paleta,
                    3.2f,
                    TecnicaDeColor.AcuarelaConTintaCorrida);
                zonaCultiva.Fijar(0.45f);
                RegistrarEvento("color_cultiva_mano", esSonido: false, esColor: true);
            }
            else if (uso == UsoSacoCafe.QuienCarga && zonaCarga)
            {
                if (sacoMovible) zonaCarga.transform.position = sacoMovible.position;
                zonaCarga.Preparar(
                    signo?.BuscarVariante(IdCarga)?.visualRehecho,
                    zonaCarga.Impresos,
                    zonaCarga.Paleta,
                    3.4f,
                    TecnicaDeColor.AcuarelaConTintaCorrida);
                zonaCarga.Fijar(0.45f);
                RegistrarEvento("color_carga_hombro", esSonido: false, esColor: true);
            }
            else if (signo)
            {
                signo.IniciarColorVisualRetrasado(inmediato: false);
                RegistrarEvento("color_local", esSonido: false, esColor: true);
            }
        }

        void ActualizarColorProgresivo(UsoSacoCafe uso, float t)
        {
            if (!colorLocalIniciado || colorNaveIniciado) return;
            if (uso == UsoSacoCafe.QuienCultiva && zonaCultiva)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.15f, 4.05f, t));
                zonaCultiva.Fijar(Mathf.Lerp(0.45f, 4.6f, u));
            }
            else if (uso == UsoSacoCafe.QuienCarga && zonaCarga)
            {
                if (sacoMovible) zonaCarga.transform.position = sacoMovible.position;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.80f, 5.02f, t));
                zonaCarga.Fijar(Mathf.Lerp(0.45f, 4.8f, u));
            }
        }

        void ExpandirColorANave(UsoSacoCafe uso)
        {
            if (colorNaveIniciado) return;
            colorNaveIniciado = true;

            if (uso == UsoSacoCafe.QuienCultiva && zonaCultiva)
            {
                zonaCultiva.transform.localPosition = posBaseZonaCultiva;
                zonaCultiva.Preparar(
                    signo?.BuscarVariante(IdCultiva)?.visualRehecho,
                    zonaCultiva.Impresos,
                    zonaCultiva.Paleta,
                    alcanceBaseZonaCultiva,
                    TecnicaDeColor.AcuarelaConTintaCorrida);
                if (enModoReducirMovimiento) zonaCultiva.Fijar(zonaCultiva.Total);
                else zonaCultiva.Fijar(Mathf.Max(zonaCultiva.Tiempo, 3.6f));
            }
            else if (uso == UsoSacoCafe.QuienCarga && zonaCarga)
            {
                zonaCarga.transform.localPosition = posBaseZonaCarga;
                zonaCarga.Preparar(
                    signo?.BuscarVariante(IdCarga)?.visualRehecho,
                    zonaCarga.Impresos,
                    zonaCarga.Paleta,
                    alcanceBaseZonaCarga,
                    TecnicaDeColor.AcuarelaConTintaCorrida);
                if (enModoReducirMovimiento) zonaCarga.Fijar(zonaCarga.Total);
                else zonaCarga.Fijar(Mathf.Max(zonaCarga.Tiempo, 3.8f));
            }
            else if (signo)
            {
                signo.IniciarColorVisualRetrasado(inmediato: enModoReducirMovimiento);
            }

            RegistrarEvento("color_nave", esSonido: false, esColor: true);
        }

        void SincronizarColorParaCaptura(UsoSacoCafe uso, float t)
        {
            ZonaDeColor activa = uso == UsoSacoCafe.QuienCultiva ? zonaCultiva : zonaCarga;
            ZonaDeColor otra = uso == UsoSacoCafe.QuienCultiva ? zonaCarga : zonaCultiva;
            if (otra) otra.Retirar();
            if (!activa) return;

            float dur = DuracionDeUso(uso);
            float tLocal = uso == UsoSacoCafe.QuienCultiva ? 2.15f : 1.80f;
            float tNave = uso == UsoSacoCafe.QuienCultiva ? 4.10f : 5.02f;
            string id = uso == UsoSacoCafe.QuienCultiva ? IdCultiva : IdCarga;
            Vector3 posBase = uso == UsoSacoCafe.QuienCultiva ? posBaseZonaCultiva : posBaseZonaCarga;
            float alcBase = uso == UsoSacoCafe.QuienCultiva ? alcanceBaseZonaCultiva : alcanceBaseZonaCarga;

            if (t < tLocal)
            {
                activa.Retirar();
            }
            else if (t < tNave)
            {
                activa.transform.position = (uso == UsoSacoCafe.QuienCultiva && sacoAbierto)
                    ? sacoAbierto.position + Vector3.up * 0.85f
                    : (sacoMovible ? sacoMovible.position : transform.TransformPoint(posBase));
                activa.Preparar(signo?.BuscarVariante(id)?.visualRehecho, activa.Impresos, activa.Paleta, 3.3f, TecnicaDeColor.AcuarelaConTintaCorrida);
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(tLocal, tNave, t));
                activa.Fijar(Mathf.Lerp(0.55f, 4.8f, u));
            }
            else
            {
                activa.transform.localPosition = posBase;
                activa.Preparar(signo?.BuscarVariante(id)?.visualRehecho, activa.Impresos, activa.Paleta, alcBase, TecnicaDeColor.AcuarelaConTintaCorrida);
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(tNave, dur, t));
                activa.Fijar(Mathf.Lerp(4.2f, activa.Total, u));
            }
        }

        // ---- Geometría física de sacos, granos y polvo ----

        void AplicarGeometriaEnTiempo(UsoSacoCafe uso, float t)
        {
            if (uso == UsoSacoCafe.QuienCultiva)
            {
                if (nubePolvoImpacto) nubePolvoImpacto.gameObject.SetActive(false);
                if (marcasArrastreDescarga) marcasArrastreDescarga.gameObject.SetActive(false);

                bool abierto = t >= 0.92f;
                if (sacoMovible)
                {
                    sacoMovible.gameObject.SetActive(!abierto);
                    float uIncorpora = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.92f, t));
                    sacoMovible.localPosition = posBaseSacoMovible + new Vector3(0f, 0.14f * uIncorpora, 0f);
                    sacoMovible.localRotation = Quaternion.Slerp(rotBaseSacoMovible, Quaternion.Euler(0f, 0f, -72f), uIncorpora);
                    sacoMovible.localScale = escalaBaseSacoMovible;
                }
                if (sacoAbierto)
                {
                    sacoAbierto.gameObject.SetActive(abierto);
                    sacoAbierto.SetLocalPositionAndRotation(posBaseSacoAbierto, rotBaseSacoAbierto);
                    float uAbre = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.92f, 1.85f, t));
                    sacoAbierto.localScale = new Vector3(
                        Mathf.Lerp(0.82f, 0.94f, uAbre),
                        Mathf.Lerp(0.78f, 0.84f, uAbre),
                        Mathf.Lerp(0.82f, 0.94f, uAbre));
                }

                // Chorreo continuo de granos cayendo entre los dedos sobre la boca abierta del saco.
                bool verChorreo = t >= 3.80f;
                if (chorreoGranos)
                {
                    chorreoGranos.gameObject.SetActive(verChorreo);
                    if (verChorreo)
                        AnimarChorreoGranos(t);
                }

                distanciaSacoRecorrida = 0f;
            }
            else if (uso == UsoSacoCafe.QuienCarga)
            {
                if (sacoAbierto) sacoAbierto.gameObject.SetActive(false);
                if (chorreoGranos) chorreoGranos.gameObject.SetActive(false);
                if (punadoGranosMano) punadoGranosMano.gameObject.SetActive(false);
                if (sacoMovible) sacoMovible.gameObject.SetActive(true);

                // La posición exacta del saco en el hombro se ajusta en AplicarPersonasCarga
                // usando el hueso real de hombro tras aplicar la pose de carga.
                PosicionarSacoCargaEnTiempo(t, null, null);

                // Huellas de pasos/arrastre y nube pintada de polvo al caer el saco.
                if (marcasArrastreDescarga)
                    marcasArrastreDescarga.gameObject.SetActive(t >= 2.25f);

                bool verPolvo = t >= 5.02f;
                if (nubePolvoImpacto)
                {
                    nubePolvoImpacto.gameObject.SetActive(verPolvo);
                    if (verPolvo)
                        AnimarPolvoImpacto(Mathf.Clamp01(Mathf.InverseLerp(5.02f, 5.60f, t)));
                }
            }
        }

        void PosicionarSacoCargaEnTiempo(float t, Vector3? hombroDLocal, Vector3? hombroILocal)
        {
            if (!sacoMovible) return;

            Vector3 posInicio = posBaseSacoMovible;
            Vector3 posDescarga = tarimaDescarga
                ? new Vector3(tarimaDescarga.localPosition.x, tarimaDescarga.localPosition.y + 0.16f, tarimaDescarga.localPosition.z)
                : new Vector3(-0.92f, 0.16f, 2.15f);

            Vector3 posPortador = PosicionPortadorEnTiempo(t);
            float yawPortador = YawPortadorEnTiempo(t);
            Vector3 apoyoDer = hombroDLocal.HasValue
                ? hombroDLocal.Value + new Vector3(0.12f, 0.02f, 0.03f)
                : posPortador + new Vector3(0.08f, 1.24f, 0.22f);
            Vector3 apoyoIzq = hombroILocal.HasValue
                ? hombroILocal.Value + new Vector3(0.12f, 0.02f, -0.03f)
                : posPortador + new Vector3(0.08f, 1.24f, -0.22f);

            if (t < 0.95f)
            {
                sacoMovible.localPosition = posInicio;
                sacoMovible.localRotation = rotBaseSacoMovible;
                sacoMovible.localScale = escalaBaseSacoMovible;
            }
            else if (t < 1.80f)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 1.78f, t));
                Vector3 p = Vector3.Lerp(posInicio, apoyoDer, u);
                p.y += Mathf.Sin(u * Mathf.PI) * 0.07f;
                sacoMovible.localPosition = p;
                sacoMovible.localRotation = Quaternion.Slerp(rotBaseSacoMovible, Quaternion.Euler(4f, yawPortador + 84f, -8f), u);
                sacoMovible.localScale = escalaBaseSacoMovible;
            }
            else if (t < 3.50f)
            {
                float pasos = Mathf.Clamp01(Mathf.InverseLerp(1.80f, 3.30f, t)) * 3f;
                float bote = -Mathf.Abs(Mathf.Cos(pasos * Mathf.PI)) * 0.028f;
                sacoMovible.localPosition = apoyoDer + new Vector3(0f, bote, 0f);
                sacoMovible.localRotation = Quaternion.Euler(6f + Mathf.Sin(pasos * Mathf.PI) * 3f, yawPortador + 84f, -9f);
                sacoMovible.localScale = escalaBaseSacoMovible;
            }
            else if (t < 4.45f)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.55f, 4.30f, t));
                Vector3 p = Vector3.Lerp(apoyoDer, apoyoIzq, u);
                p.y += Mathf.Sin(u * Mathf.PI) * 0.08f;
                sacoMovible.localPosition = p;
                sacoMovible.localRotation = Quaternion.Slerp(
                    Quaternion.Euler(6f, yawPortador + 84f, -9f),
                    Quaternion.Euler(-6f, yawPortador + 96f, 9f),
                    u);
                sacoMovible.localScale = escalaBaseSacoMovible;
            }
            else if (t < 5.02f)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.45f, 5.02f, t));
                Vector3 p = Vector3.Lerp(apoyoIzq, posDescarga, u);
                p.y += Mathf.Sin(u * Mathf.PI) * 0.08f;
                sacoMovible.localPosition = p;
                sacoMovible.localRotation = Quaternion.Slerp(Quaternion.Euler(-6f, yawPortador + 96f, 9f), Quaternion.Euler(0f, -12f, 0f), u);
                sacoMovible.localScale = escalaBaseSacoMovible;
            }
            else
            {
                float uAsienta = Mathf.Clamp01(Mathf.InverseLerp(5.02f, 5.42f, t));
                float rebote = Mathf.Sin(uAsienta * Mathf.PI) * 0.05f;
                sacoMovible.localPosition = posDescarga;
                sacoMovible.localRotation = Quaternion.Euler(0f, -12f, 0f);
                sacoMovible.localScale = new Vector3(
                    escalaBaseSacoMovible.x * (1.07f + rebote),
                    escalaBaseSacoMovible.y * (0.87f - rebote),
                    escalaBaseSacoMovible.z * (1.06f + rebote));
            }

            distanciaSacoRecorrida = Vector3.Distance(posInicio, sacoMovible.localPosition);
        }

        // ---- Coreografía de personas, peso real de cadera e IK (< 4 cm) ----

        void AplicarPoseYContacto(float t, bool registrarContacto)
        {
            enContactoEsteFotograma = false;
            float distanciaFrame = -1f;

            if (usoActivo == UsoSacoCafe.QuienCultiva)
                AplicarPersonasCultiva(t, ref enContactoEsteFotograma, ref distanciaFrame);
            else if (usoActivo == UsoSacoCafe.QuienCarga)
                AplicarPersonasCarga(t, registrarContacto, ref enContactoEsteFotograma, ref distanciaFrame);

            if (enContactoEsteFotograma && distanciaFrame >= 0f)
            {
                distanciaContactoActual = distanciaFrame;
                if (registrarContacto)
                {
                    muestrasDeContacto++;
                    if (distanciaFrame > maxDistanciaContactoRegistrada)
                    {
                        maxDistanciaContactoRegistrada = distanciaFrame;
                        tiempoMaxContacto = t;
                    }
                }
            }
        }

        void AplicarPersonasCultiva(float t, ref bool enContacto, ref float distContacto)
        {
            // 1. Quien lo cultivó: se coloca al costado en perfil limpio (nunca tapada detrás del saco),
            //    abre la costura, mete la mano, huele y deja caer un chorro legible de granos sobre la boca abierta.
            if (quienCultiva)
            {
                float uAcercar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.0f, 0.90f, t));
                Vector3 posTrabajo = new(1.74f, 0f, 1.86f);
                Vector3 posLoc = Vector3.Lerp(posBaseCultiva, posTrabajo, uAcercar);
                float yawLoc = Mathf.LerpAngle(rotBaseCultiva.eulerAngles.y, -84f, uAcercar);
                quienCultiva.transform.localPosition = posLoc;
                quienCultiva.transform.localRotation = Quaternion.Euler(0f, yawLoc, 0f);

                PoseArticulada pose;
                Vector3? mirada = sacoAbierto ? sacoAbierto.position + Vector3.up * 0.78f : (Vector3?)null;
                Vector3? ikD = null, ikI = null, poloD = null, poloI = null;
                float pesoD = 0f, pesoI = 0f;

                if (t < 0.90f)
                {
                    pose = GestosMundo2.EvaluarDePieReposo();
                }
                else if (t < 1.85f)
                {
                    float uAbre = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.90f, 1.85f, t));
                    pose = GestosMundo2.EvaluarCultivaAbrirCostura(uAbre);
                    float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.92f, 1.04f, t));
                    if (puntoCosturaD) { ikD = puntoCosturaD.position; pesoD = w; }
                    if (puntoCosturaI) { ikI = puntoCosturaI.position; pesoI = w; }
                    poloD = transform.TransformPoint(posLoc + new Vector3(0.08f, 1.08f, 0.44f));
                    poloI = transform.TransformPoint(posLoc + new Vector3(0.08f, 1.08f, -0.40f));
                }
                else if (t < 2.75f)
                {
                    float uMete = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.85f, 2.55f, t));
                    pose = GestosMundo2.EvaluarCultivaMeterMano(uMete);
                    if (puntoInteriorGranos) { ikD = puntoInteriorGranos.position; pesoD = 1f; }
                    if (puntoBordeSacoI) { ikI = puntoBordeSacoI.position; pesoI = 1f; }
                    poloD = transform.TransformPoint(posLoc + new Vector3(0.06f, 1.12f, 0.44f));
                    poloI = transform.TransformPoint(posLoc + new Vector3(0.06f, 1.06f, -0.38f));
                }
                else if (t < 3.75f)
                {
                    float uSubir = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.75f, 3.15f, t));
                    float uOler = Mathf.Sin(Mathf.InverseLerp(3.15f, 3.70f, t) * Mathf.PI);
                    pose = GestosMundo2.EvaluarCultivaOler(uOler);
                    Vector3 posOler = transform.TransformPoint(new Vector3(1.52f, 1.34f, 1.94f));
                    Vector3 desdeInterior = puntoInteriorGranos ? puntoInteriorGranos.position : posOler;
                    ikD = Vector3.Lerp(desdeInterior, posOler, uSubir);
                    pesoD = 1f;
                    if (puntoBordeSacoI) { ikI = puntoBordeSacoI.position; pesoI = 1f; }
                    poloD = transform.TransformPoint(posLoc + new Vector3(0.08f, 1.02f, 0.48f));
                    poloI = transform.TransformPoint(posLoc + new Vector3(0.06f, 1.06f, -0.38f));
                    mirada = ikD;
                }
                else
                {
                    float uSoltar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.75f, 4.10f, t));
                    pose = GestosMundo2.EvaluarCultivaDejarCaerGranos(t - 3.75f);
                    Vector3 posOler = transform.TransformPoint(new Vector3(1.52f, 1.34f, 1.94f));
                    Vector3 posSoltar = transform.TransformPoint(new Vector3(1.26f, 1.28f, 1.92f));
                    ikD = Vector3.Lerp(posOler, posSoltar, uSoltar);
                    pesoD = 1f;
                    if (puntoBordeSacoI) { ikI = puntoBordeSacoI.position; pesoI = 1f; }
                    poloD = transform.TransformPoint(posLoc + new Vector3(0.10f, 1.18f, 0.48f));
                    poloI = transform.TransformPoint(posLoc + new Vector3(0.06f, 1.06f, -0.38f));
                    mirada = sacoAbierto ? sacoAbierto.position + Vector3.up * 0.78f : posSoltar;
                }

                ComportamientoMundo2 comp = ObtenerCompCultiva();
                if (comp)
                {
                    comp.FijarCoreografia(
                        pose, 1f, mirada,
                        ikManoD: ikD, pesoIkD: pesoD, poloD: poloD,
                        ikManoI: ikI, pesoIkI: pesoI, poloI: poloI,
                        escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true);
                    comp.AplicarPoseAhora();

                    // Puñado de granos pegado a la mano derecha al subir, oler y dejar caer.
                    if (punadoGranosMano)
                    {
                        bool verPunado = t >= 2.75f;
                        punadoGranosMano.gameObject.SetActive(verPunado);
                        if (verPunado)
                            punadoGranosMano.position = comp.PosicionManoDMundo + Vector3.down * 0.04f;
                    }
                    if (chorreoGranos && t >= 3.80f)
                        chorreoGranos.position = comp.PosicionManoDMundo + Vector3.down * 0.05f;

                    // Medición real de contacto mano-saco (< 4 cm).
                    if (t >= 1.05f && t < 1.85f && puntoCosturaD && puntoCosturaI)
                    {
                        enContacto = true;
                        distContacto = Mathf.Max(
                            Vector3.Distance(comp.PosicionManoDMundo, puntoCosturaD.position),
                            Vector3.Distance(comp.PosicionManoIMundo, puntoCosturaI.position));
                    }
                    else if (t >= 1.85f && t < 2.75f && puntoInteriorGranos && puntoBordeSacoI)
                    {
                        enContacto = true;
                        distContacto = Mathf.Max(
                            Vector3.Distance(comp.PosicionManoDMundo, puntoInteriorGranos.position),
                            Vector3.Distance(comp.PosicionManoIMundo, puntoBordeSacoI.position));
                    }
                    else if (t >= 2.75f && puntoBordeSacoI)
                    {
                        enContacto = true;
                        distContacto = Vector3.Distance(comp.PosicionManoIMundo, puntoBordeSacoI.position);
                    }
                }
            }

            // 2. Quien carga se aparta con calma para dejar limpia la lectura de quien cultiva.
            if (quienCarga)
            {
                float uRet = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 1.10f, t));
                Vector3 posApartado = compactoRegreso ? new Vector3(3.35f, 0f, -0.35f) : new Vector3(3.85f, 0f, 0.85f);
                quienCarga.transform.localPosition = Vector3.Lerp(posBaseCarga, posApartado, uRet);
                quienCarga.transform.localRotation = Quaternion.Slerp(rotBaseCarga, Quaternion.Euler(0f, -68f, 0f), uRet);
                ComportamientoMundo2 compC = ObtenerCompCarga();
                if (compC)
                {
                    compC.FijarCoreografia(
                        GestosMundo2.EvaluarDePieReposo(), 1f,
                        quienCultiva ? quienCultiva.transform.position + Vector3.up * 1.35f : (Vector3?)null,
                        escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true);
                    compC.AplicarPoseAhora();
                }
            }

            AplicarCompaneroEnReposo(apartadoParaCultiva: true);
        }

        void AplicarPersonasCarga(float t, bool registrarContacto, ref bool enContacto, ref float distContacto)
        {
            // 1. Quien cultiva se aparta limpiamente fuera del recorrido de carga.
            if (quienCultiva)
            {
                float uRet = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 1.00f, t));
                Vector3 posApartado = compactoRegreso ? new Vector3(2.95f, 0f, -0.95f) : new Vector3(3.25f, 0f, -1.05f);
                quienCultiva.transform.localPosition = Vector3.Lerp(posBaseCultiva, posApartado, uRet);
                quienCultiva.transform.localRotation = Quaternion.Slerp(rotBaseCultiva, Quaternion.Euler(0f, -42f, 0f), uRet);
                ComportamientoMundo2 compCul = ObtenerCompCultiva();
                if (compCul)
                {
                    compCul.FijarCoreografia(
                        GestosMundo2.EvaluarDePieReposo(), 1f,
                        sacoMovible ? sacoMovible.position : (Vector3?)null,
                        escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true);
                    compCul.AplicarPoseAhora();
                }
            }

            // 2. Quien carga: agacharse, echar al hombro entre dos, 3 pasos doblando rodillas, cambio de hombro y golpe final.
            if (quienCarga)
            {
                Vector3 posLoc = PosicionPortadorEnTiempo(t);
                float yawLoc = YawPortadorEnTiempo(t);
                quienCarga.transform.localPosition = posLoc;
                quienCarga.transform.localRotation = Quaternion.Euler(0f, yawLoc, 0f);

                PoseArticulada pose;
                if (t < 0.95f)
                {
                    float uAgacha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.20f, 0.90f, t));
                    pose = GestosMundo2.EvaluarCargaAgacharse(uAgacha);
                }
                else if (t < 1.80f)
                {
                    float uSube = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 1.78f, t));
                    float uPose = Mathf.Pow(uSube, 0.65f);
                    pose = PoseArticulada.MezclarPorCadena(
                        GestosMundo2.EvaluarCargaAgacharse(1f),
                        GestosMundo2.EvaluarCargaConSacoEnHombro(0f, hombroIzquierdo: false, empujeExtra: 0.5f),
                        uPose, uPose, uPose);
                }
                else if (t < 3.50f)
                {
                    float fasePasos = Mathf.Clamp01(Mathf.InverseLerp(1.80f, 3.30f, t)) * 3f;
                    pose = GestosMundo2.EvaluarCargaConSacoEnHombro(fasePasos, hombroIzquierdo: false);
                }
                else if (t < 4.45f)
                {
                    float uCambio = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.55f, 4.30f, t));
                    pose = GestosMundo2.EvaluarCargaCambiarHombro(uCambio);
                }
                else if (t < 5.02f)
                {
                    float uBaja = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.45f, 5.02f, t));
                    pose = PoseArticulada.MezclarPorCadena(
                        GestosMundo2.EvaluarCargaConSacoEnHombro(0f, hombroIzquierdo: true),
                        GestosMundo2.EvaluarCargaDescansoSobreSaco(),
                        uBaja, uBaja, uBaja);
                }
                else
                {
                    pose = GestosMundo2.EvaluarCargaDescansoSobreSaco();
                }

                ComportamientoMundo2 comp = ObtenerCompCarga();
                if (comp)
                {
                    // Primero aplica la pose base para leer la posición real del hombro y sentar el saco sin hueco.
                    comp.FijarCoreografia(pose, 1f, null, escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true);
                    comp.AplicarPoseAhora();

                    Vector3 hombroDLoc = transform.InverseTransformPoint(comp.PosicionHombroDMundo);
                    Vector3 hombroILoc = transform.InverseTransformPoint(comp.PosicionHombroIMundo);
                    PosicionarSacoCargaEnTiempo(t, hombroDLoc, hombroILoc);

                    // Ahora calcula IK contra los puntos de agarre reales del saco ya asentado.
                    Vector3? ikD = null, ikI = null, poloD = null, poloI = null;
                    float pesoD = 0f, pesoI = 0f;
                    Vector3? mirada = sacoMovible ? sacoMovible.position : (Vector3?)null;

                    Vector3 agarreHombroD = sacoMovible ? sacoMovible.TransformPoint(new Vector3(-0.14f, 0.16f, 0.14f)) : Vector3.zero;
                    Vector3 agarreHombroI = sacoMovible ? sacoMovible.TransformPoint(new Vector3(-0.14f, 0.16f, -0.14f)) : Vector3.zero;
                    Vector3 agarreCambioD = sacoMovible ? sacoMovible.TransformPoint(new Vector3(-0.26f, 0.14f, 0.22f)) : Vector3.zero;
                    Vector3 agarreCambioI = sacoMovible ? sacoMovible.TransformPoint(new Vector3(-0.26f, 0.14f, -0.22f)) : Vector3.zero;

                    if (t < 0.95f)
                    {
                        float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.92f, t));
                        if (puntoAgarreCargaD) { ikD = puntoAgarreCargaD.position; pesoD = w; }
                        if (puntoAgarreCargaI) { ikI = puntoAgarreCargaI.position; pesoI = w; }
                        poloD = transform.TransformPoint(posLoc + new Vector3(0.18f, 0.88f, 0.45f));
                        poloI = transform.TransformPoint(posLoc + new Vector3(0.18f, 0.88f, -0.45f));
                    }
                    else if (t < 1.80f)
                    {
                        float uSube = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 1.78f, t));
                        if (puntoAgarreCargaD && sacoMovible)
                        {
                            ikD = Vector3.Lerp(puntoAgarreCargaD.position, agarreHombroD, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.25f, 1.72f, t)));
                            pesoD = 1f;
                        }
                        if (puntoAgarreCargaI) { ikI = puntoAgarreCargaI.position; pesoI = 1f - uSube * 0.7f; }
                        poloD = transform.TransformPoint(posLoc + new Vector3(-0.12f, 1.18f, 0.48f));
                        poloI = transform.TransformPoint(posLoc + new Vector3(0.12f, 1.14f, -0.46f));
                    }
                    else if (t < 3.50f)
                    {
                        if (sacoMovible) { ikD = agarreHombroD; pesoD = 1f; }
                        poloD = transform.TransformPoint(posLoc + new Vector3(-0.26f, 1.12f, 0.52f));
                        mirada = tarimaDescarga ? tarimaDescarga.position + Vector3.up * 0.5f : mirada;
                    }
                    else if (t < 4.45f)
                    {
                        if (sacoMovible) { ikD = agarreCambioD; pesoD = 1f; ikI = agarreCambioI; pesoI = 1f; }
                        poloD = transform.TransformPoint(posLoc + new Vector3(-0.18f, 1.32f, 0.54f));
                        poloI = transform.TransformPoint(posLoc + new Vector3(-0.18f, 1.32f, -0.54f));
                    }
                    else if (t < 5.02f)
                    {
                        float uBaja = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.45f, 5.02f, t));
                        if (sacoMovible && puntoApoyoSacoD && puntoApoyoSacoI)
                        {
                            ikD = Vector3.Lerp(agarreCambioD, puntoApoyoSacoD.position, uBaja);
                            ikI = Vector3.Lerp(agarreCambioI, puntoApoyoSacoI.position, uBaja);
                            pesoD = 1f;
                            pesoI = 1f;
                        }
                        poloD = transform.TransformPoint(posLoc + new Vector3(0.08f, 1.02f, 0.44f));
                        poloI = transform.TransformPoint(posLoc + new Vector3(0.08f, 1.02f, -0.44f));
                    }
                    else
                    {
                        if (puntoApoyoSacoD) { ikD = puntoApoyoSacoD.position; pesoD = 1f; }
                        if (puntoApoyoSacoI) { ikI = puntoApoyoSacoI.position; pesoI = 1f; }
                        poloD = transform.TransformPoint(posLoc + new Vector3(0.14f, 0.98f, 0.42f));
                        poloI = transform.TransformPoint(posLoc + new Vector3(0.14f, 0.98f, -0.42f));
                        mirada = sacoMovible ? sacoMovible.position + Vector3.up * 0.2f : mirada;
                    }

                    comp.FijarCoreografia(
                        pose, 1f, mirada,
                        ikManoD: ikD, pesoIkD: pesoD, poloD: poloD,
                        ikManoI: ikI, pesoIkI: pesoI, poloI: poloI,
                        escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true);
                    comp.AplicarPoseAhora();

                    // Mide en tiempo real la altura de la cadera del cargador al agacharse y al caminar cargado.
                    alturaCaderaActualCarga = comp.PosicionCaderaMundo.y;
                    if (t >= 0.60f && alturaCaderaActualCarga < alturaCaderaMinimaAlCargar)
                        alturaCaderaMinimaAlCargar = alturaCaderaActualCarga;
                    if (t >= 1.85f && t <= 3.40f && alturaCaderaActualCarga < alturaCaderaMinimaAlCaminar)
                        alturaCaderaMinimaAlCaminar = alturaCaderaActualCarga;

                    // Medición real de contacto (< 4 cm) contra el punto real del saco en cada fase.
                    if (t >= 0.90f && t < 3.50f && ikD.HasValue && pesoD >= 0.99f)
                    {
                        enContacto = true;
                        distContacto = Vector3.Distance(comp.PosicionManoDMundo, ikD.Value);
                        if (registrarContacto && distContacto > maxDistanciaContactoRegistrada)
                            detalleMaxContacto = $"D={distContacto:F4} (hD a ikD={Vector3.Distance(comp.PosicionHombroDMundo, ikD.Value):F3})";
                    }
                    else if (t >= 3.55f && ikD.HasValue && ikI.HasValue && pesoD >= 0.99f && pesoI >= 0.99f)
                    {
                        enContacto = true;
                        float dD = Vector3.Distance(comp.PosicionManoDMundo, ikD.Value);
                        float dI = Vector3.Distance(comp.PosicionManoIMundo, ikI.Value);
                        distContacto = Mathf.Max(dD, dI);
                        if (registrarContacto && distContacto > maxDistanciaContactoRegistrada)
                            detalleMaxContacto = $"D={dD:F4} (hD={Vector3.Distance(comp.PosicionHombroDMundo, ikD.Value):F3}) I={dI:F4} (hI={Vector3.Distance(comp.PosicionHombroIMundo, ikI.Value):F3})";
                    }
                }
            }

            // 3. Compañero de carga: rodea la tarima sin cruzar el saco y ayuda a subirlo al hombro entre dos.
            if (companeroCarga)
            {
                esqueletoCompanero ??= new EsqueletoPersonaje(companeroCarga);
                PoseArticulada poseAy;
                Vector3 posAy;
                float yawAy;
                Vector3? ikAyD = null, ikAyI = null;
                float wAy = 0f;

                if (t < 1.80f)
                {
                    float uLlegar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.0f, 0.65f, t));
                    float uAgacha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.92f, t));
                    float uEmpuja = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 1.65f, t));
                    Vector3 destinoAy = new(0.44f, 0f, 1.90f);
                    Vector3 pasoIntermedio = new(1.18f, 0f, 2.52f);
                    posAy = uLlegar < 0.5f
                        ? Vector3.Lerp(posBaseCompanero, pasoIntermedio, uLlegar * 2f)
                        : Vector3.Lerp(pasoIntermedio, destinoAy, (uLlegar - 0.5f) * 2f);
                    yawAy = Mathf.LerpAngle(rotBaseCompanero.eulerAngles.y, 90f, uLlegar);
                    poseAy = GestosMundo2.EvaluarAyudanteLevantar(uAgacha, uEmpuja);
                    wAy = Mathf.Min(
                        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.65f, 0.92f, t)),
                        1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.62f, 1.78f, t)));
                    if (puntoAgarreAyudanteD) ikAyD = puntoAgarreAyudanteD.position;
                    if (puntoAgarreAyudanteI) ikAyI = puntoAgarreAyudanteI.position;
                }
                else
                {
                    float uDesc = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.80f, 2.55f, t));
                    posAy = Vector3.Lerp(new Vector3(0.44f, 0f, 1.90f), new Vector3(2.24f, 0f, 1.18f), uDesc);
                    yawAy = Mathf.LerpAngle(90f, -46f, uDesc);
                    poseAy = GestosMundo2.EvaluarAyudanteDescanso();
                }

                companeroCarga.SetLocalPositionAndRotation(posAy, Quaternion.Euler(0f, yawAy, 0f));
                esqueletoCompanero.Aplicar(poseAy, Vector3.zero, Vector3.zero, 0f, 0f);
                OcultarObjetosCompanero();

                if (wAy > 0.01f)
                {
                    if (ikAyD.HasValue)
                        ComportamientoMundo2.ResolverIkDosHuesos(
                            esqueletoCompanero.ObtenerTransform("Brazo.D"),
                            esqueletoCompanero.ObtenerTransform("Antebrazo.D"),
                            esqueletoCompanero.ManoD,
                            ikAyD.Value,
                            transform.TransformPoint(posAy + new Vector3(-0.18f, 0.95f, -0.42f)),
                            wAy);
                    if (ikAyI.HasValue)
                        ComportamientoMundo2.ResolverIkDosHuesos(
                            esqueletoCompanero.ObtenerTransform("Brazo.I"),
                            esqueletoCompanero.ObtenerTransform("Antebrazo.I"),
                            esqueletoCompanero.ManoI,
                            ikAyI.Value,
                            transform.TransformPoint(posAy + new Vector3(-0.18f, 0.95f, 0.42f)),
                            wAy);
                }
            }
        }

        Vector3 PosicionPortadorEnTiempo(float t)
        {
            Vector3 posInicioTarima = new(1.66f, 0f, 1.88f);
            Vector3 posFinPasos = new(-0.18f, 0f, 2.12f);
            Vector3 posFinalDescarga = new(-0.20f, 0f, 2.15f);

            if (t < 0.45f)
                return Vector3.Lerp(posBaseCarga, posInicioTarima, Mathf.SmoothStep(0f, 1f, t / 0.45f));
            if (t < 1.80f)
                return posInicioTarima;
            if (t < 3.30f)
            {
                // Avance en tres pasos marcados (cada paso avanza 1/3 del trayecto con breve pausa de apoyo).
                float u = Mathf.InverseLerp(1.80f, 3.30f, t);
                float escalon = (Mathf.Floor(u * 3f) + Mathf.SmoothStep(0f, 1f, Mathf.Repeat(u * 3f, 1f))) / 3f;
                return Vector3.Lerp(posInicioTarima, posFinPasos, Mathf.Clamp01(escalon));
            }
            if (t < 4.20f)
                return posFinPasos;
            float uPlanta = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.20f, 4.65f, t));
            return Vector3.Lerp(posFinPasos, posFinalDescarga, uPlanta);
        }

        float YawPortadorEnTiempo(float t)
        {
            if (t < 0.45f)
                return Mathf.LerpAngle(rotBaseCarga.eulerAngles.y, -90f, Mathf.SmoothStep(0f, 1f, t / 0.45f));
            if (t < 1.80f)
                return -90f;
            if (t < 3.30f)
                return -86f;
            if (t < 4.45f)
                return Mathf.LerpAngle(-86f, -84f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.35f, 4.10f, t)));
            return Mathf.LerpAngle(-84f, -90f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.45f, 5.02f, t)));
        }

        void MedirCaderaDePieCarga()
        {
            if (!quienCarga) return;
            ComportamientoMundo2 comp = ObtenerCompCarga();
            if (!comp) return;
            comp.FijarCoreografia(GestosMundo2.EvaluarDePieReposo(), 1f, null, escObjD: 0.001f, escObjI: 0.001f, sinGravedadObjetos: true);
            comp.AplicarPoseAhora();
            alturaCaderaDePieCarga = comp.PosicionCaderaMundo.y;
            alturaCaderaActualCarga = alturaCaderaDePieCarga;
        }

        void AplicarCompaneroEnReposo(bool apartadoParaCultiva = false)
        {
            if (!companeroCarga) return;
            esqueletoCompanero ??= new EsqueletoPersonaje(companeroCarga);
            if (apartadoParaCultiva)
            {
                Vector3 pos = compactoRegreso ? new Vector3(4.15f, 0f, -1.05f) : new Vector3(4.65f, 0f, -0.95f);
                companeroCarga.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, -42f, 0f));
            }
            else if (estadoBaseGuardado)
            {
                companeroCarga.SetLocalPositionAndRotation(posBaseCompanero, rotBaseCompanero);
            }
            esqueletoCompanero.Aplicar(GestosMundo2.EvaluarAyudanteDescanso(), Vector3.zero, Vector3.zero, 0f, 0f);
            OcultarObjetosCompanero();
        }

        void OcultarObjetosCompanero()
        {
            if (esqueletoCompanero == null) return;
            Transform od = esqueletoCompanero.ObtenerTransform("Objeto.D");
            if (od) od.localScale = Vector3.one * 0.001f;
            Transform oi = esqueletoCompanero.ObtenerTransform("Objeto.I");
            if (oi) oi.localScale = Vector3.one * 0.001f;
        }

        void AnimarChorreoGranos(float t)
        {
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            for (int i = 0; i < granosChorreo.Length; i++)
            {
                if (!granosChorreo[i]) continue;
                Vector3 b = baseGranosChorreo[i];
                if (reducir || estado == EstadoEscenaCafe.FinalFijo)
                {
                    granosChorreo[i].localPosition = b;
                }
                else
                {
                    float caida = Mathf.Repeat((t * 2.2f + i * 0.17f), 1f);
                    granosChorreo[i].localPosition = new Vector3(
                        b.x + Mathf.Sin(caida * 6f + i) * 0.015f,
                        -caida * 0.34f,
                        b.z + Mathf.Cos(caida * 5f + i) * 0.015f);
                }
            }
        }

        void AnimarPolvoImpacto(float u)
        {
            float exp = Mathf.SmoothStep(0f, 1f, u);
            for (int i = 0; i < motasPolvo.Length; i++)
            {
                if (!motasPolvo[i]) continue;
                Vector3 d = dirPolvo[i];
                float radio = Mathf.Lerp(0.28f, 0.98f, exp);
                float altura = Mathf.Lerp(0.18f, 0.56f, exp) + d.y * 0.28f;
                motasPolvo[i].localPosition = new Vector3(d.x * radio, altura, d.z * radio * 0.65f);
                float esc = Mathf.Lerp(0.65f, 1.38f, exp) * (i % 2 == 0 ? 1.05f : 0.84f);
                motasPolvo[i].localScale = new Vector3(esc * 0.88f, esc * 0.56f, 1f);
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
            bool tecMov = accionAbandonarMover != null && accionAbandonarMover.IsPressed();
            Gamepad man = Gamepad.current;
            bool manMov = man != null && man.leftStick.ReadValue().sqrMagnitude > 0.20f;
            esperandoSoltarMovimiento = tecMov || manMov || (mov && mov.EntradaActual.sqrMagnitude > 0.12f);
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

            if (accionAbandonarSalir != null && accionAbandonarSalir.WasPressedThisFrame())
            {
                AbandonarCamara();
                return;
            }

            bool movActivo = (accionAbandonarMover != null && accionAbandonarMover.IsPressed())
                             || (mov && mov.EntradaActual.sqrMagnitude > 0.12f);
            Gamepad man = Gamepad.current;
            bool palancaIzq = man != null && man.leftStick.ReadValue().sqrMagnitude > 0.20f;

            if (!movActivo && !palancaIzq)
                esperandoSoltarMovimiento = false;
            else if (!esperandoSoltarMovimiento)
            {
                AbandonarCamara();
                return;
            }

            Mouse rat = Mouse.current;
            bool sobreInterfaz = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            if (rat != null && !sobreInterfaz && (rat.rightButton.wasPressedThisFrame || rat.leftButton.wasPressedThisFrame))
            {
                AbandonarCamara();
                return;
            }

            if (man != null && man.rightStick.ReadValue().sqrMagnitude > 0.25f)
            {
                AbandonarCamara();
            }
        }

        void ReconstruirAccionesAbandono()
        {
            DesecharAccionesAbandono();
            if (!isActiveAndEnabled) return;

            OpcionesDelJuego.AsegurarInicializado();
            MapaDeControles mapa = OpcionesDelJuego.Controles;

            accionAbandonarMover = new InputAction("AbandonarCafeMover", InputActionType.Button);
            AgregarBindingSeguro(accionAbandonarMover, mapa.ObtenerRuta(AccionControl.MoverArriba, DispositivoControl.Teclado), "<Keyboard>/w");
            AgregarBindingSeguro(accionAbandonarMover, mapa.ObtenerRuta(AccionControl.MoverAbajo, DispositivoControl.Teclado), "<Keyboard>/s");
            AgregarBindingSeguro(accionAbandonarMover, mapa.ObtenerRuta(AccionControl.MoverIzquierda, DispositivoControl.Teclado), "<Keyboard>/a");
            AgregarBindingSeguro(accionAbandonarMover, mapa.ObtenerRuta(AccionControl.MoverDerecha, DispositivoControl.Teclado), "<Keyboard>/d");
            accionAbandonarMover.Enable();

            accionAbandonarSalir = new InputAction("AbandonarCafeSalir", InputActionType.Button);
            AgregarBindingSeguro(accionAbandonarSalir, mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Teclado), "<Keyboard>/escape");
            AgregarBindingSeguro(accionAbandonarSalir, mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Mando), "<Gamepad>/buttonEast");
            AgregarBindingSeguro(accionAbandonarSalir, mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Teclado), string.Empty);
            AgregarBindingSeguro(accionAbandonarSalir, mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Mando), string.Empty);
            accionAbandonarSalir.Enable();
        }

        void DesecharAccionesAbandono()
        {
            accionAbandonarMover?.Disable(); accionAbandonarMover?.Dispose(); accionAbandonarMover = null;
            accionAbandonarSalir?.Disable(); accionAbandonarSalir?.Dispose(); accionAbandonarSalir = null;
        }

        static void AgregarBindingSeguro(InputAction accion, string ruta, string respaldo)
        {
            string r = !string.IsNullOrWhiteSpace(ruta) ? ruta : respaldo;
            if (!string.IsNullOrWhiteSpace(r)) accion.AddBinding(r);
        }

        void CongelarHabitantesFinal()
        {
            ComportamientoMundo2 cCul = ObtenerCompCultiva();
            if (cCul) cCul.FijarCongeladoEnFinal(true);
            ComportamientoMundo2 cCar = ObtenerCompCarga();
            if (cCar) cCar.FijarCongeladoEnFinal(true);
        }

        void DescongelarHabitantesFinal()
        {
            ComportamientoMundo2 cCul = ObtenerCompCultiva();
            if (cCul) cCul.FijarCongeladoEnFinal(false);
            ComportamientoMundo2 cCar = ObtenerCompCarga();
            if (cCar) cCar.FijarCongeladoEnFinal(false);
        }

        ComportamientoMundo2 ObtenerCompCultiva() =>
            compCultivaCache ? compCultivaCache : compCultivaCache = quienCultiva ? quienCultiva.GetComponentInChildren<ComportamientoMundo2>(true) : null;

        ComportamientoMundo2 ObtenerCompCarga() =>
            compCargaCache ? compCargaCache : compCargaCache = quienCarga ? quienCarga.GetComponentInChildren<ComportamientoMundo2>(true) : null;

        MenuDePartida ObtenerMenu() => menuCache ? menuCache : menuCache = FindAnyObjectByType<MenuDePartida>();

        bool EstaPausadaPorMenu()
        {
            MenuDePartida menu = ObtenerMenu();
            if (menu && (menu.Abierto || menu.EnSecuenciaFinal)) return true;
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
            hitoCostura = hitoGranosMano = hitoColorLocal = hitoGranosCaer = hitoColorNave = false;
            hitoAgarrar = hitoHombro = hitoPaso1 = hitoPaso2 = hitoPaso3 = hitoCambiarHombro = hitoGolpe = hitoPolvo = false;
            hitoFundidoReducido = false;
            esperandoPicoFundido = false;
        }

        void GuardarEstadoBase()
        {
            if (estadoBaseGuardado) return;
            estadoBaseGuardado = true;
            if (quienCultiva) { posBaseCultiva = quienCultiva.transform.localPosition; rotBaseCultiva = quienCultiva.transform.localRotation; }
            if (quienCarga) { posBaseCarga = quienCarga.transform.localPosition; rotBaseCarga = quienCarga.transform.localRotation; }
            if (companeroCarga) { posBaseCompanero = companeroCarga.localPosition; rotBaseCompanero = companeroCarga.localRotation; }
            if (sacoMovible)
            {
                posBaseSacoMovible = sacoMovible.localPosition;
                rotBaseSacoMovible = sacoMovible.localRotation;
                escalaBaseSacoMovible = sacoMovible.localScale;
                if (Application.isPlaying)
                    OrigenEstable.Fijar(sacoMovible.gameObject);
            }
            if (sacoAbierto) { posBaseSacoAbierto = sacoAbierto.localPosition; rotBaseSacoAbierto = sacoAbierto.localRotation; }
            if (zonaCultiva) { posBaseZonaCultiva = zonaCultiva.transform.localPosition; alcanceBaseZonaCultiva = zonaCultiva.Alcance; }
            if (zonaCarga) { posBaseZonaCarga = zonaCarga.transform.localPosition; alcanceBaseZonaCarga = zonaCarga.Alcance; }
        }

        void PrepararParticulasInternas()
        {
            if (nubePolvoImpacto && motasPolvo.Length == 0)
            {
                int n = nubePolvoImpacto.childCount;
                motasPolvo = new Transform[n];
                dirPolvo = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    motasPolvo[i] = nubePolvoImpacto.GetChild(i);
                    float ang = (i / (float)Mathf.Max(1, n)) * Mathf.PI * 2f + 0.35f;
                    dirPolvo[i] = new Vector3(Mathf.Cos(ang), (i % 3) * 0.28f, Mathf.Sin(ang));
                }
            }
            if (chorreoGranos && granosChorreo.Length == 0)
            {
                int n = chorreoGranos.childCount;
                granosChorreo = new Transform[n];
                baseGranosChorreo = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    granosChorreo[i] = chorreoGranos.GetChild(i);
                    baseGranosChorreo[i] = granosChorreo[i].localPosition;
                }
            }
        }

        void AplicarVisualEstadoInicial()
        {
            if (!estadoBaseGuardado) return;
            if (quienCultiva) quienCultiva.transform.SetLocalPositionAndRotation(posBaseCultiva, rotBaseCultiva);
            if (quienCarga) quienCarga.transform.SetLocalPositionAndRotation(posBaseCarga, rotBaseCarga);
            if (companeroCarga) companeroCarga.SetLocalPositionAndRotation(posBaseCompanero, rotBaseCompanero);
            if (sacoMovible)
            {
                sacoMovible.gameObject.SetActive(true);
                sacoMovible.SetLocalPositionAndRotation(posBaseSacoMovible, rotBaseSacoMovible);
                sacoMovible.localScale = escalaBaseSacoMovible;
            }
            if (sacoAbierto)
            {
                sacoAbierto.gameObject.SetActive(false);
                sacoAbierto.SetLocalPositionAndRotation(posBaseSacoAbierto, rotBaseSacoAbierto);
            }
            if (chorreoGranos) chorreoGranos.gameObject.SetActive(false);
            if (punadoGranosMano) punadoGranosMano.gameObject.SetActive(false);
            if (nubePolvoImpacto) nubePolvoImpacto.gameObject.SetActive(false);
            if (marcasArrastreDescarga) marcasArrastreDescarga.gameObject.SetActive(false);
        }

        void RestaurarOrigenesDeZonas()
        {
            if (zonaCultiva)
            {
                zonaCultiva.transform.localPosition = posBaseZonaCultiva;
                if (signo)
                {
                    VarianteVisualDeUso v = signo.BuscarVariante(IdCultiva);
                    if (v != null)
                        zonaCultiva.Preparar(v.visualRehecho, zonaCultiva.Impresos, zonaCultiva.Paleta, alcanceBaseZonaCultiva, TecnicaDeColor.AcuarelaConTintaCorrida);
                }
            }
            if (zonaCarga)
            {
                zonaCarga.transform.localPosition = posBaseZonaCarga;
                if (signo)
                {
                    VarianteVisualDeUso v = signo.BuscarVariante(IdCarga);
                    if (v != null)
                        zonaCarga.Preparar(v.visualRehecho, zonaCarga.Impresos, zonaCarga.Paleta, alcanceBaseZonaCarga, TecnicaDeColor.AcuarelaConTintaCorrida);
                }
            }
        }

        void PausarHabitantesBase(bool pausar)
        {
            if (quienCultiva) quienCultiva.enabled = !pausar;
            if (quienCarga) quienCarga.enabled = !pausar;
        }

        void LimpiarCoreografias()
        {
            poseFinalFijada = false;
            LimpiarCoreografiaDe(ObtenerCompCultiva());
            LimpiarCoreografiaDe(ObtenerCompCarga());
        }

        static void LimpiarCoreografiaDe(ComportamientoMundo2 comp)
        {
            if (comp)
            {
                comp.FijarCongeladoEnFinal(false);
                comp.LimpiarCoreografia();
                comp.AplicarPoseAhora();
            }
        }

        static UsoSacoCafe ResolverUso(string idPersona)
        {
            if (string.IsNullOrWhiteSpace(idPersona)) return UsoSacoCafe.Ninguno;
            if (idPersona.Contains("cultiva", StringComparison.OrdinalIgnoreCase)) return UsoSacoCafe.QuienCultiva;
            if (idPersona.Contains("carga", StringComparison.OrdinalIgnoreCase)) return UsoSacoCafe.QuienCarga;
            return UsoSacoCafe.Ninguno;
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
            Transform nodo = transform.Find("Sonido · EscenaCafe");
            GameObject go = nodo ? nodo.gameObject : new GameObject("Sonido · EscenaCafe");
            if (!nodo)
            {
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0.4f, 1.4f, 1.5f);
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
            eventosRegistrados.Add(new EventoDeEscenaCafe(nombre, tiempoActual, Time.time, esSonido, esColor));
        }

        void RetenerSonidos()
        {
            AudioClip[] todos =
            {
                clipCosturaAbrir, clipGranosMano, clipGranosCaer,
                clipSacoAgarrar, clipSacoHombro, clipPaso1, clipPaso2, clipPaso3,
                clipCambiarHombro, clipSacoGolpe, clipPolvoNube,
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
    }
}
