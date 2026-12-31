using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Semiotica;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Muelle
{
    public enum EstadoGestoAgua
    {
        Reposo = 0,
        MojandoPunta = 1,
        AnilloAbriendose = 2,
        VolviendoReflejo = 3,
    }

    /// <summary>
    /// Gesto pequeno, opcional y reversible del muelle: al acercarse al borde junto al agua y pulsar E
    /// (o boton Sur del mando), la figura moja la punta del hilo en el agua. Un anillo abierto de tinta
    /// se expande, deshace el reflejo y vuelve a dejarlo en calma. Nunca se cierra del todo ni se guarda.
    /// </summary>
    [DefaultExecutionOrder(15)]
    public sealed class GestoMojarHiloMuelle : MonoBehaviour
    {
        public const float AperturaMinimaAnillo = 0.16f;

        [SerializeField] ReflejoDeAguaMuelle reflejo;
        [SerializeField] Renderer mallaAnillo;
        [SerializeField] AudioClip[] clipsMojar;
        [SerializeField] float alturaAgua = -0.78f;
        [SerializeField] float bordeIzquierdoX = -1.15f;
        [SerializeField] float zMinBorde = -59.0f;
        [SerializeField] float zMaxBorde = -38.0f;
        [SerializeField] float xContactoAgua = -3.85f;
        [SerializeField, Range(AperturaMinimaAnillo, 0.42f)] float aperturaAnillo = 0.26f;
        [SerializeField] float radioInicialAnillo = 1.65f;
        [SerializeField] float radioMaximoAnillo = 8.6f;
        [SerializeField] float duracionToque = 0.44f;
        [SerializeField] float duracionExpansion = 1.85f;
        [SerializeField] float duracionRetorno = 2.05f;

        static readonly int IdProgreso = Shader.PropertyToID("_Progreso");
        static readonly int IdApertura = Shader.PropertyToID("_Apertura");
        static readonly int IdGiro = Shader.PropertyToID("_Giro");
        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");

        InputAction accionMojar;
        AudioSource fuente;
        MaterialPropertyBlock bloqueAnillo;

        FiguraEterea figuraCache;
        MovimientoFigura movimientoCache;
        HiloDeTinta hiloCache;
        CamaraCompuesta camaraCache;
        MenuDePartida menuCache;
        GestoCartelPrologo gestoCartelCache;

        EstadoGestoAgua estado = EstadoGestoAgua.Reposo;
        float tiempoEstado;
        float progresoAnillo;
        float opacidadAnillo;
        float giroAnilloRad = 0.92f;
        Vector3 puntoContactoMundo;
        bool atrayendoHilo;
        bool anclandoHilo;
        bool posturaAplicada;
        bool congeladoParaCaptura;
        int indiceClip;
        int vecesActivado;
        float distanciaPuntaAguaMedida = float.PositiveInfinity;
        float minimaAperturaRegistradaGrados = 360f;
        AudioClip ultimoClipReproducido;

        public EstadoGestoAgua Estado => estado;
        public bool DisponibleEnBorde => ComprobarEnBorde();
        public bool EnCurso => estado != EstadoGestoAgua.Reposo;
        public float ProgresoAnillo => progresoAnillo;
        public float OpacidadAnillo => opacidadAnillo;
        public float AperturaAnilloNormalizada => Mathf.Max(aperturaAnillo, AperturaMinimaAnillo);
        public float AperturaAnilloGrados => AperturaAnilloNormalizada * 360f;
        public float MinimaAperturaRegistradaGrados => minimaAperturaRegistradaGrados;
        public bool AnilloNuncaSeCierra => AperturaAnilloGrados >= 40f && minimaAperturaRegistradaGrados >= 40f;
        public float DistanciaPuntaAguaMedida => distanciaPuntaAguaMedida;
        public Vector3 PuntoContactoAguaMundo => puntoContactoMundo;
        public int VecesActivado => vecesActivado;
        public AudioClip UltimoClipReproducido => ultimoClipReproducido;
        public ReflejoDeAguaMuelle Reflejo => reflejo;
        public Renderer MallaAnillo => mallaAnillo;
        public float DistanciaFiguraAlAguaXZ => CalcularDistanciaAguaXZ();

        public void Preparar(
            ReflejoDeAguaMuelle refAgua,
            Renderer anillo,
            AudioClip[] clips,
            float yAgua = -0.78f)
        {
            reflejo = refAgua;
            mallaAnillo = anillo;
            clipsMojar = clips;
            alturaAgua = yAgua;
            OcultarAnillo();
        }

        /// <summary>Permite lanzar el gesto desde pruebas o capturas cuando la figura esta en el borde.</summary>
        public bool IntentarActivar()
        {
            if (!ComprobarEnBorde()) return false;
            IniciarGesto();
            return true;
        }

        /// <summary>Fija un instante concreto del anillo y reflejo deshecho para capturas deterministas.</summary>
        public void FijarEstadoParaCaptura(Vector3 puntoAgua, float progreso, float deshacerReflejo, bool hiloEnAgua)
        {
            puntoContactoMundo = new Vector3(puntoAgua.x, alturaAgua + 0.03f, puntoAgua.z);
            progresoAnillo = Mathf.Clamp01(progreso);
            opacidadAnillo = progresoAnillo > 0.01f ? Mathf.Clamp01(0.95f - progresoAnillo * 0.25f) : 0f;
            estado = progresoAnillo > 0.01f ? EstadoGestoAgua.AnilloAbriendose : EstadoGestoAgua.Reposo;
            congeladoParaCaptura = progresoAnillo > 0.01f;
            tiempoEstado = progresoAnillo * duracionExpansion;
            minimaAperturaRegistradaGrados = Mathf.Min(minimaAperturaRegistradaGrados, AperturaAnilloGrados);

            HiloDeTinta hilo = ObtenerHilo();
            FiguraEterea fig = ObtenerFigura();
            if (hiloEnAgua && hilo)
            {
                if (fig) fig.FijarPostura(PosturaFigura.Senalar, inmediato: true);
                hilo.SincronizarOrigen();
                hilo.SolicitarAncla(this, puntoContactoMundo);
                hilo.TenderHacia(puntoContactoMundo, 0f);
                distanciaPuntaAguaMedida = Vector3.Distance(hilo.PuntaMundo, puntoContactoMundo);
                anclandoHilo = true;
            }
            else if (hilo)
            {
                congeladoParaCaptura = false;
                SoltarHiloYPostura();
            }

            ActualizarVisualAnillo();
            if (reflejo)
                reflejo.FijarPerturbacion(Mathf.Clamp01(deshacerReflejo), puntoContactoMundo);
        }

        /// <summary>Avanza el gesto en un paso fijo (util para pruebas deterministas).</summary>
        public void AvanzarPaso(float dt)
        {
            if (congeladoParaCaptura) return;
            dt = Mathf.Clamp(dt, 0f, 0.15f);
            bool enBorde = ComprobarEnBorde();

            if (estado == EstadoGestoAgua.Reposo)
            {
                ActualizarAtraccionBorde(enBorde);
                return;
            }

            // Si el jugador se aleja demasiado mientras mojaba la punta, libera el hilo sin bloquearlo.
            if (estado == EstadoGestoAgua.MojandoPunta && !enBorde)
                SoltarHiloYPostura();

            tiempoEstado += dt;
            minimaAperturaRegistradaGrados = Mathf.Min(minimaAperturaRegistradaGrados, AperturaAnilloGrados);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (estado == EstadoGestoAgua.MojandoPunta)
            {
                HiloDeTinta hilo = ObtenerHilo();
                if (hilo && anclandoHilo)
                {
                    hilo.SolicitarAncla(this, puntoContactoMundo);
                    hilo.TenderHacia(puntoContactoMundo, Time.time);
                    distanciaPuntaAguaMedida = Vector3.Distance(hilo.PuntaMundo, puntoContactoMundo);
                }

                float u = Mathf.Clamp01(tiempoEstado / Mathf.Max(0.05f, duracionToque));
                progresoAnillo = u * 0.14f;
                opacidadAnillo = Mathf.SmoothStep(0f, 0.85f, u);
                ActualizarVisualAnillo();
                if (reflejo) reflejo.FijarPerturbacion(u * 0.24f, puntoContactoMundo);

                if (tiempoEstado >= duracionToque || (reducir && tiempoEstado >= 0.12f))
                {
                    ReproducirSonidoMojar();
                    SoltarHiloYPostura();
                    estado = EstadoGestoAgua.AnilloAbriendose;
                    tiempoEstado = 0f;
                }
                return;
            }

            if (estado == EstadoGestoAgua.AnilloAbriendose)
            {
                float u = Mathf.Clamp01(tiempoEstado / Mathf.Max(0.1f, duracionExpansion));
                // En ReducirMovimiento mantiene un anillo abierto sereno y funde suavemente el reflejo sin sacudidas.
                progresoAnillo = reducir ? 0.56f : Mathf.Lerp(0.14f, 0.92f, Mathf.SmoothStep(0f, 1f, u));
                opacidadAnillo = reducir
                    ? Mathf.SmoothStep(0f, 0.92f, Mathf.Min(1f, u * 2.5f))
                    : Mathf.Lerp(0.95f, 0.55f, u);
                float deshacer = Mathf.SmoothStep(0.24f, 0.94f, u);

                ActualizarVisualAnillo();
                if (reflejo) reflejo.FijarPerturbacion(deshacer, puntoContactoMundo);

                if (tiempoEstado >= duracionExpansion)
                {
                    estado = EstadoGestoAgua.VolviendoReflejo;
                    tiempoEstado = 0f;
                }
                return;
            }

            if (estado == EstadoGestoAgua.VolviendoReflejo)
            {
                float u = Mathf.Clamp01(tiempoEstado / Mathf.Max(0.1f, duracionRetorno));
                progresoAnillo = reducir ? 0.56f : Mathf.Lerp(0.92f, 1.0f, u);
                opacidadAnillo = Mathf.Lerp(reducir ? 0.92f : 0.55f, 0f, Mathf.SmoothStep(0f, 1f, u));
                float deshacer = Mathf.Lerp(0.94f, 0f, Mathf.SmoothStep(0f, 1f, u));

                ActualizarVisualAnillo();
                if (reflejo) reflejo.FijarPerturbacion(deshacer, puntoContactoMundo);

                if (tiempoEstado >= duracionRetorno)
                {
                    estado = EstadoGestoAgua.Reposo;
                    tiempoEstado = 0f;
                    progresoAnillo = 0f;
                    opacidadAnillo = 0f;
                    OcultarAnillo();
                    if (reflejo) reflejo.LimpiarPerturbacion();
                }
            }
        }

        void Awake()
        {
            OcultarAnillo();
            if (Application.isPlaying)
                gestoCartelCache = GestoCartelPrologo.AsegurarEnMuelle(this);
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccion;
            ReconstruirAccion();
            accionMojar?.Enable();
            if (clipsMojar != null)
                for (int i = 0; i < clipsMojar.Length; i++)
                    if (clipsMojar[i]) MemoriaSonido.Retener(clipsMojar[i]);
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccion;
            accionMojar?.Disable();
            SoltarHiloYPostura();
            if (reflejo) reflejo.LimpiarPerturbacion();
            if (clipsMojar != null)
                for (int i = 0; i < clipsMojar.Length; i++)
                    if (clipsMojar[i]) MemoriaSonido.Liberar(clipsMojar[i]);
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccion;
            accionMojar?.Dispose();
        }

        void Update()
        {
            if (!Application.isPlaying) return;

            // Cuando la figura ya entró al Mercado y el gesto está en reposo limpio, duerme sin consultar menú/cámara/hilo.
            if (estado == EstadoGestoAgua.Reposo && !atrayendoHilo && !anclandoHilo && !posturaAplicada && !congeladoParaCaptura)
            {
                FiguraEterea fig = ObtenerFigura();
                if (fig && fig.transform.position.z > zMaxBorde + 2.5f)
                    return;
            }

            MenuDePartida menu = ObtenerMenu();
            if (menu && menu.Abierto) return;

            if (accionMojar != null && accionMojar.WasPressedThisFrame() && ComprobarEnBorde() && PuedeConsumirPulsacionEnAgua())
                IniciarGesto();

            AvanzarPaso(Time.deltaTime);
        }

        void IniciarGesto()
        {
            FiguraEterea fig = ObtenerFigura();
            if (!fig) return;

            float zTocado = Mathf.Clamp(fig.transform.position.z - 0.12f, zMinBorde + 0.5f, zMaxBorde - 0.5f);
            puntoContactoMundo = new Vector3(xContactoAgua, alturaAgua + 0.03f, zTocado);
            giroAnilloRad = 0.72f + (vecesActivado % 4) * 0.65f;
            vecesActivado++;
            congeladoParaCaptura = false;
            estado = EstadoGestoAgua.MojandoPunta;
            tiempoEstado = 0f;
            progresoAnillo = 0f;
            opacidadAnillo = 0.15f;
            minimaAperturaRegistradaGrados = Mathf.Min(minimaAperturaRegistradaGrados, AperturaAnilloGrados);

            HiloDeTinta hilo = ObtenerHilo();
            if (hilo)
            {
                hilo.SoltarAtraccionPunta(this);
                atrayendoHilo = false;
                hilo.SolicitarAncla(this, puntoContactoMundo);
                hilo.TenderHacia(puntoContactoMundo, Time.time);
                distanciaPuntaAguaMedida = Vector3.Distance(hilo.PuntaMundo, puntoContactoMundo);
                anclandoHilo = true;
            }

            fig.FijarPostura(PosturaFigura.Senalar, inmediato: OpcionesDelJuego.ReducirMovimiento);
            posturaAplicada = true;
            ActualizarVisualAnillo();
        }

        bool ComprobarEnBorde()
        {
            MenuDePartida menu = ObtenerMenu();
            if (menu && menu.Abierto) return false;

            CamaraCompuesta cam = ObtenerCamara();
            if (cam && (cam.EstaEncuadrando || cam.EnPlanoBreve || cam.SignoCercano != null || cam.BloquearInteraccionExterna))
                return false;

            MovimientoFigura mov = ObtenerMovimiento();
            if (mov && (mov.Bloqueado || mov.EstaEnElAire || mov.EstaEnMancha || mov.SuprimirMovimientoPorRescate))
                return false;

            FiguraEterea fig = ObtenerFigura();
            if (!fig) return false;
            Vector3 p = fig.transform.position;
            return p.x <= bordeIzquierdoX && p.z >= zMinBorde && p.z <= zMaxBorde;
        }

        void ActualizarAtraccionBorde(bool enBorde)
        {
            HiloDeTinta hilo = ObtenerHilo();
            if (!hilo) return;
            if (enBorde && TienePrioridadSobreCartel())
            {
                FiguraEterea fig = ObtenerFigura();
                float zAgua = fig ? Mathf.Clamp(fig.transform.position.z - 0.12f, zMinBorde + 0.5f, zMaxBorde - 0.5f) : -51f;
                hilo.SolicitarAtraccionPunta(this, new Vector3(xContactoAgua + 0.25f, alturaAgua + 0.10f, zAgua));
                atrayendoHilo = true;
            }
            else if (atrayendoHilo)
            {
                hilo.SoltarAtraccionPunta(this);
                atrayendoHilo = false;
            }
        }

        void SoltarHiloYPostura()
        {
            HiloDeTinta hilo = ObtenerHilo();
            if (hilo)
            {
                if (anclandoHilo)
                {
                    hilo.SoltarAncla(this);
                    anclandoHilo = false;
                }
                if (atrayendoHilo)
                {
                    hilo.SoltarAtraccionPunta(this);
                    atrayendoHilo = false;
                }
            }
            if (posturaAplicada)
            {
                FiguraEterea fig = ObtenerFigura();
                if (fig) fig.LiberarPostura();
                posturaAplicada = false;
            }
        }

        void ActualizarVisualAnillo()
        {
            if (!mallaAnillo) return;
            bool visible = opacidadAnillo > 0.005f;
            if (mallaAnillo.enabled != visible) mallaAnillo.enabled = visible;
            if (!visible) return;

            Transform tAnillo = mallaAnillo.transform;
            tAnillo.position = new Vector3(puntoContactoMundo.x, alturaAgua + 0.055f, puntoContactoMundo.z);
            float diametro = Mathf.Lerp(radioInicialAnillo, radioMaximoAnillo, progresoAnillo);
            tAnillo.localScale = new Vector3(diametro, 1f, diametro);

            bloqueAnillo ??= new MaterialPropertyBlock();
            mallaAnillo.GetPropertyBlock(bloqueAnillo);
            bloqueAnillo.SetFloat(IdProgreso, progresoAnillo);
            bloqueAnillo.SetFloat(IdApertura, AperturaAnilloNormalizada);
            bloqueAnillo.SetFloat(IdGiro, giroAnilloRad);
            bloqueAnillo.SetFloat(IdOpacidad, opacidadAnillo);
            mallaAnillo.SetPropertyBlock(bloqueAnillo);
        }

        void OcultarAnillo()
        {
            if (mallaAnillo) mallaAnillo.enabled = false;
        }

        void ReproducirSonidoMojar()
        {
            if (!Application.isPlaying || clipsMojar == null || clipsMojar.Length == 0) return;
            AudioClip clip = clipsMojar[indiceClip % clipsMojar.Length];
            indiceClip++;
            if (!clip || clip.length <= 0.01f) return;

            if (!fuente)
            {
                fuente = gameObject.AddComponent<AudioSource>();
                fuente.playOnAwake = false;
                fuente.loop = false;
                fuente.spatialBlend = 0.65f;
                fuente.minDistance = 2.5f;
                fuente.maxDistance = 18f;
            }
            MemoriaSonido.AsegurarCargado(clip);
            fuente.transform.position = puntoContactoMundo;
            fuente.PlayOneShot(clip, 0.46f * MezcladorDeVolumen.Voces);
            ultimoClipReproducido = clip;
        }

        void ReconstruirAccion()
        {
            bool activar = isActiveAndEnabled || (accionMojar != null && accionMojar.enabled);
            accionMojar?.Disable();
            accionMojar?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string tec = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado);
            string man = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Mando);

            accionMojar = new InputAction("MojarHiloMuelle", InputActionType.Button);
            accionMojar.AddBinding(string.IsNullOrEmpty(tec) ? "<Keyboard>/e" : tec);
            accionMojar.AddBinding(string.IsNullOrEmpty(man) ? "<Gamepad>/buttonSouth" : man);
            if (activar) accionMojar.Enable();
        }

        FiguraEterea ObtenerFigura() => figuraCache ? figuraCache : figuraCache = FindAnyObjectByType<FiguraEterea>();
        MovimientoFigura ObtenerMovimiento() => movimientoCache ? movimientoCache : movimientoCache = FindAnyObjectByType<MovimientoFigura>();
        CamaraCompuesta ObtenerCamara() => camaraCache ? camaraCache : camaraCache = FindAnyObjectByType<CamaraCompuesta>();
        MenuDePartida ObtenerMenu() => menuCache ? menuCache : menuCache = FindAnyObjectByType<MenuDePartida>();
        GestoCartelPrologo ObtenerGestoCartel() =>
            gestoCartelCache ? gestoCartelCache : gestoCartelCache = GestoCartelPrologo.AsegurarEnMuelle(this);

        float CalcularDistanciaAguaXZ()
        {
            FiguraEterea fig = ObtenerFigura();
            if (!fig) return float.PositiveInfinity;
            Vector3 p = fig.transform.position;
            float zAgua = Mathf.Clamp(p.z - 0.12f, zMinBorde + 0.5f, zMaxBorde - 0.5f);
            return PrioridadGestosMuelle.DistanciaXZ(p, new Vector3(xContactoAgua, 0f, zAgua));
        }

        bool TienePrioridadSobreCartel()
        {
            GestoCartelPrologo cartel = ObtenerGestoCartel();
            if (!cartel) return true;
            if (cartel.EnCurso) return false;
            return PrioridadGestosMuelle.Resolver(
                cartel.DisponibleEnAlcance,
                cartel.DistanciaFiguraAlCartelXZ,
                aguaDisponible: true,
                distanciaAgua: CalcularDistanciaAguaXZ()) == DestinoGestoMuelle.AguaMuelle;
        }

        bool PuedeConsumirPulsacionEnAgua()
        {
            GestoCartelPrologo cartel = ObtenerGestoCartel();
            if (cartel && cartel.EnCurso) return false;
            bool cartelDisp = cartel && cartel.DisponibleEnAlcance;
            float distCartel = cartel ? cartel.DistanciaFiguraAlCartelXZ : float.PositiveInfinity;
            return PrioridadGestosMuelle.IntentarConsumirPulsacion(
                DestinoGestoMuelle.AguaMuelle,
                Time.frameCount,
                cartelDisp,
                distCartel,
                aguaDisponible: true,
                distanciaAgua: CalcularDistanciaAguaXZ());
        }
        HiloDeTinta ObtenerHilo()
        {
            if (hiloCache) return hiloCache;
            FiguraEterea f = ObtenerFigura();
            return hiloCache = f ? f.GetComponentInChildren<HiloDeTinta>(true) : null;
        }
    }
}
