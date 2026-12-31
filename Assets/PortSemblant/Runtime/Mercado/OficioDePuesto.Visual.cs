using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;

namespace PortSemblant.Mercado
{
    public enum TipoOficioVisual
    {
        Ninguno = 0,
        Seco = 1,
        Vivo = 2,
        Frito = 3,
        Hielo = 4,
        Umbral = 5,
    }

    /// <summary>
    /// Parte visual, animada y sonora de <see cref="OficioDePuesto"/>:
    /// - Movimiento continuo del oficio (vaivén de cuerdas y peces al sol, chapoteo irregular,
    ///   humo oscuro ascendente del freidor y vapor frío descendente que se arrastra por el suelo).
    /// - Sonido localizado en 3D en <see cref="OficioDePuesto.PuntoPista"/>.
    /// - <see cref="MostrarPista"/>: realce temporal por movimiento, pulso pictórico y sonido sin luz por píxel.
    /// - <see cref="MostrarRevelado"/>: despegue del afiche desde la esquina superior derecha hasta caer,
    ///   revelando debajo el letrero pintado a mano en los tres idiomas (versión inmediata en carga
    ///   y dos poses fijas con fundido en movimiento reducido).
    /// </summary>
    public sealed partial class OficioDePuesto
    {
        // Al final del ciclo, Sin(u * PI) puede dar un negativo mínimo y Pow lo convierte en NaN.
        public static float Envolvente(float u) => Mathf.Max(0f, Mathf.Sin(u * Mathf.PI));

        const float DuracionDespegueEsquina = 0.62f;
        const float DuracionCaidaAfiche = 0.92f;
        const float DuracionRetiroAfiche = 0.30f;
        const float DuracionTotalDespegue = DuracionDespegueEsquina + DuracionCaidaAfiche + DuracionRetiroAfiche;
        const float DuracionPose1Reducida = 0.38f;
        const float DuracionFundidoReducido = 0.24f;

        static readonly int IdResalteTinta = Shader.PropertyToID("_ResalteTinta");
        static readonly int IdTinteDirecto = Shader.PropertyToID("_TinteDirecto");
        static readonly int IdDesvanecer = Shader.PropertyToID("_Desvanecer");
        static readonly int IdCede = Shader.PropertyToID("_Cede");

        [Header("Oficio visual y sonoro (Encargo 63)")]
        [SerializeField] TipoOficioVisual tipoOficio = TipoOficioVisual.Ninguno;
        [SerializeField] Transform raizOficio;
        [SerializeField] Transform raizReverso;
        [SerializeField] MeshFilter filtroAfiche;
        [SerializeField] MeshRenderer rendererAfiche;
        [SerializeField] Vector2 tamanoAfiche = new(3.2f, 0.8f);
        [SerializeField] GameObject letreroManualPrincipal;
        [SerializeField] GameObject letreroManualAlterno;
        [SerializeField] Renderer[] renderersRehechoSolapados = Array.Empty<Renderer>();
        [SerializeField] Transform[] movilesColgantes = Array.Empty<Transform>();
        [SerializeField] Transform[] particulasFlujo = Array.Empty<Transform>();
        [SerializeField] Vector3[] origenesFlujo = Array.Empty<Vector3>();
        [SerializeField] Vector3[] desplazamientosFlujo = Array.Empty<Vector3>();
        [SerializeField] Vector3[] escalasBaseFlujo = Array.Empty<Vector3>();
        [SerializeField] Transform[] secundariosAnimados = Array.Empty<Transform>();
        [SerializeField] Renderer[] renderersPista = Array.Empty<Renderer>();
        [SerializeField] Renderer[] renderersFormaPrincipal = Array.Empty<Renderer>();
        [SerializeField] Transform huecoVendedor;
        [SerializeField] Color colorPista = new(0.95f, 0.72f, 0.26f, 1f);
        [SerializeField] AudioSource fuenteOficio;
        [SerializeField] AudioClip[] clipsOficio = Array.Empty<AudioClip>();
        [SerializeField] AudioClip clipDespegar;
        [SerializeField] float intervaloSonidoMin = 2.0f;
        [SerializeField] float intervaloSonidoMax = 4.2f;
        [SerializeField] float volumenAmbiente = 0.34f;
        [SerializeField] int semillaOficio = 6301;

        SignoEnEscena signoEnlazado;
        MaterialPropertyBlock bloquePista;
        MaterialPropertyBlock bloqueManual;
        MaterialPropertyBlock bloqueAfiche;
        VestigiosDeOficio vestigios;
        List<Renderer> renderersRehechoExtras;
        bool extrasRehechoRecogidos;
        bool destruido;

        // Estado base de piezas animadas para nunca derivar ni corromper la escena.
        Quaternion[] rotBaseColgantes;
        Vector3[] posBaseSecundarios;
        Vector3[] escBaseSecundarios;
        bool basesCapturadas;

        // Malla de trabajo del afiche para el despegue desde esquina.
        Mesh mallaAficheOriginal;
        Mesh mallaAficheTrabajo;
        Vector3[] vertsAficheBase;
        Vector3[] vertsAficheTrabajo;
        Vector3 posAficheBase;
        Quaternion rotAficheBase;
        Vector3 escAficheBase;
        bool aficheBaseCapturado;

        // Estado vivo de pista, despegue y audio.
        float relojAmbiente;
        float relojPista;
        float duracionPistaActual;
        bool animandoDespegue;
        bool despegueEnReducido;
        float relojDespegue;
        float progresoDespegue;
        int poseReducida;
        float cuentaAtrasSonido;
        int indiceClipActual;
        int cuentaSonidosOficio;
        string idPersonaRevelada;
        System.Random azar;
        bool enlazadoASigno;

        public TipoOficioVisual TipoOficio => tipoOficio;
        public Transform RaizOficio => raizOficio;
        public Transform RaizReverso => raizReverso;
        public Renderer RendererAfiche => rendererAfiche;
        public AudioSource FuenteSonidoOficio => fuenteOficio;
        public IReadOnlyList<AudioClip> ClipsOficio => clipsOficio;
        public bool TieneReversoAcabado =>
            raizReverso != null &&
            raizReverso.Find("PapelTensadoReverso") != null &&
            raizReverso.GetComponentsInChildren<Renderer>(true).Length >= 3;
        public bool AficheVisible => rendererAfiche && rendererAfiche.enabled && rendererAfiche.gameObject.activeInHierarchy;
        public bool LetreroManualVisible =>
            (letreroManualPrincipal && letreroManualPrincipal.activeInHierarchy) ||
            (letreroManualAlterno && letreroManualAlterno.activeInHierarchy);
        public bool PistaActiva => relojPista > 0f;
        public float TiempoRestantePista => relojPista;
        public bool EnDespegue => animandoDespegue;
        public float ProgresoDespegue => progresoDespegue;
        public int PoseReducidaActual => poseReducida;
        public int CuentaSonidosOficio => cuentaSonidosOficio;
        public IReadOnlyList<Renderer> RenderersFormaPrincipal => renderersFormaPrincipal;
        public Transform HuecoVendedor => huecoVendedor;
        public VestigiosDeOficio Vestigios
        {
            get
            {
                AsegurarVestigios();
                return vestigios;
            }
        }
        public int LetrerosVisibles => ContarLetrerosVisibles();

        public void ConfigurarVisualesEnEditor(
            TipoOficioVisual tipo,
            Transform oficioRaiz,
            Transform reversoRaiz,
            MeshFilter aficheFiltro,
            MeshRenderer aficheRenderer,
            Vector2 tamAfiche,
            GameObject manualPrincipal,
            GameObject manualAlterno,
            Renderer[] solapadosRehecho,
            Transform[] colgantes,
            Transform[] flujo,
            Vector3[] origFlujo,
            Vector3[] despFlujo,
            Vector3[] escFlujo,
            Transform[] secundarios,
            Renderer[] rendsPista,
            Renderer[] rendsFormaPrincipal,
            Transform huecoVend,
            Color tintPista,
            AudioSource fuente,
            AudioClip[] clips,
            AudioClip despegarClip,
            float intMin,
            float intMax,
            float volAmb,
            int semilla)
        {
            tipoOficio = tipo;
            raizOficio = oficioRaiz;
            raizReverso = reversoRaiz;
            filtroAfiche = aficheFiltro;
            rendererAfiche = aficheRenderer;
            tamanoAfiche = tamAfiche;
            letreroManualPrincipal = manualPrincipal;
            letreroManualAlterno = manualAlterno;
            renderersRehechoSolapados = solapadosRehecho ?? Array.Empty<Renderer>();
            movilesColgantes = colgantes ?? Array.Empty<Transform>();
            particulasFlujo = flujo ?? Array.Empty<Transform>();
            origenesFlujo = origFlujo ?? Array.Empty<Vector3>();
            desplazamientosFlujo = despFlujo ?? Array.Empty<Vector3>();
            escalasBaseFlujo = escFlujo ?? Array.Empty<Vector3>();
            secundariosAnimados = secundarios ?? Array.Empty<Transform>();
            renderersPista = rendsPista ?? Array.Empty<Renderer>();
            renderersFormaPrincipal = rendsFormaPrincipal ?? Array.Empty<Renderer>();
            huecoVendedor = huecoVend;
            colorPista = tintPista;
            fuenteOficio = fuente;
            clipsOficio = clips ?? Array.Empty<AudioClip>();
            clipDespegar = despegarClip;
            intervaloSonidoMin = Mathf.Max(0.4f, intMin);
            intervaloSonidoMax = Mathf.Max(intervaloSonidoMin + 0.2f, intMax);
            volumenAmbiente = Mathf.Clamp01(volAmb);
            semillaOficio = semilla;
            basesCapturadas = false;
            aficheBaseCapturado = false;
            extrasRehechoRecogidos = false;
            renderersRehechoExtras?.Clear();
        }

        /// <summary>
        /// Prepara el estado visual y los vestigios sin depender de Awake (útil en modo edición y pruebas).
        /// </summary>
        public void PrepararVisuales()
        {
            AsegurarInicializacion();
            EnlazarSigno(true);
            if (Revelado || (signoEnlazado && signoEnlazado.EstaRehecho))
            {
                if (signoEnlazado && !string.IsNullOrEmpty(signoEnlazado.PersonaElegida))
                    idPersonaRevelada = signoEnlazado.PersonaElegida;
                FijarRevelado(true, inmediato: true);
            }
            else
            {
                AplicarEstadoInicialSinRevelar();
            }
        }

        void Awake()
        {
            AsegurarInicializacion();
            if (signoEnlazado && signoEnlazado.EstaRehecho)
            {
                idPersonaRevelada = signoEnlazado.PersonaElegida;
                FijarRevelado(true, inmediato: true);
            }
            else
            {
                AplicarEstadoInicialSinRevelar();
            }
        }

        void OnEnable()
        {
            AsegurarInicializacion();
            EnlazarSigno(true);
            MezcladorDeVolumen.AlCambiarVolumenes += ActualizarVolumenFuente;

            if (signoEnlazado && signoEnlazado.EstaRehecho)
            {
                idPersonaRevelada = signoEnlazado.PersonaElegida;
                FijarRevelado(true, inmediato: true);
            }
        }

        void OnDisable()
        {
            EnlazarSigno(false);
            MezcladorDeVolumen.AlCambiarVolumenes -= ActualizarVolumenFuente;
            if (relojPista > 0f)
            {
                relojPista = 0f;
                AplicarRealcePista(0f);
            }
            if (fuenteOficio && fuenteOficio.isPlaying) fuenteOficio.Stop();
        }

        void OnDestroy()
        {
            destruido = true;
            EnlazarSigno(false);
            if (vestigios)
            {
                GameObject goVest = vestigios.gameObject;
                vestigios.LiberarRecursos();
                vestigios = null;
                if (goVest)
                {
                    if (Application.isPlaying) Destroy(goVest);
                    else DestroyImmediate(goVest);
                }
            }
            if (mallaAficheTrabajo)
            {
                if (filtroAfiche && filtroAfiche.sharedMesh == mallaAficheTrabajo && mallaAficheOriginal)
                    filtroAfiche.sharedMesh = mallaAficheOriginal;
                if (Application.isPlaying) Destroy(mallaAficheTrabajo);
                else DestroyImmediate(mallaAficheTrabajo);
                mallaAficheTrabajo = null;
            }
        }

        void AsegurarInicializacion()
        {
            if (bloquePista == null) bloquePista = new MaterialPropertyBlock();
            if (bloqueManual == null) bloqueManual = new MaterialPropertyBlock();
            if (bloqueAfiche == null) bloqueAfiche = new MaterialPropertyBlock();
            if (azar == null) azar = new System.Random(semillaOficio != 0 ? semillaOficio : 6301);
            if (!signoEnlazado) signoEnlazado = GetComponent<SignoEnEscena>();

            if (!basesCapturadas)
            {
                basesCapturadas = true;
                rotBaseColgantes = new Quaternion[movilesColgantes != null ? movilesColgantes.Length : 0];
                for (int i = 0; i < rotBaseColgantes.Length; i++)
                    rotBaseColgantes[i] = movilesColgantes[i] ? movilesColgantes[i].localRotation : Quaternion.identity;

                int nSec = secundariosAnimados != null ? secundariosAnimados.Length : 0;
                posBaseSecundarios = new Vector3[nSec];
                escBaseSecundarios = new Vector3[nSec];
                esLlamaSecundario = new bool[nSec];
                for (int i = 0; i < nSec; i++)
                {
                    if (!secundariosAnimados[i]) continue;
                    posBaseSecundarios[i] = secundariosAnimados[i].localPosition;
                    escBaseSecundarios[i] = secundariosAnimados[i].localScale;
                    esLlamaSecundario[i] = secundariosAnimados[i].name.StartsWith("Llamas", StringComparison.Ordinal);
                }
            }

            if (!aficheBaseCapturado)
                CapturarBaseAfiche();

            RecogerExtrasRehechoDeSigno();

            if (fuenteOficio)
                ConfigurarFuenteLocalizada(fuenteOficio);

            if (cuentaAtrasSonido <= 0f)
                cuentaAtrasSonido = 0.55f + (float)azar.NextDouble() * Mathf.Max(0.4f, intervaloSonidoMin);
        }

        void EnlazarSigno(bool suscribir)
        {
            if (!signoEnlazado) signoEnlazado = GetComponent<SignoEnEscena>();
            if (!signoEnlazado) return;
            RecogerExtrasRehechoDeSigno();
            if (suscribir && !enlazadoASigno)
            {
                signoEnlazado.AlAplicarRehecho += AlRehacerSigno;
                signoEnlazado.AlRetirarRehecho += AlRetirarSigno;
                enlazadoASigno = true;
            }
            else if (!suscribir && enlazadoASigno)
            {
                signoEnlazado.AlAplicarRehecho -= AlRehacerSigno;
                signoEnlazado.AlRetirarRehecho -= AlRetirarSigno;
                enlazadoASigno = false;
            }
        }

        void AlRehacerSigno(SignoEnEscena signo, string idPersona, bool inmediato)
        {
            idPersonaRevelada = idPersona;
            RecogerExtrasRehechoDeSigno();
            if (Revelado)
            {
                ActualizarVarianteLetreroManual();
                OcultarDuplicadosRehecho(true);
                OcultarVestigios();
                if (inmediato)
                {
                    MostrarRevelado(true, inmediato: true);
                }
                else if (animandoDespegue && rendererAfiche)
                {
                    rendererAfiche.GetPropertyBlock(bloqueAfiche);
                    bloqueAfiche.SetFloat(IdCede, 0f);
                    rendererAfiche.SetPropertyBlock(bloqueAfiche);
                }
                else
                {
                    AplicarDesvanecerManual(0f);
                    RetirarAficheCompletamente();
                }
                return;
            }
            FijarRevelado(true, inmediato);
        }

        void AlRetirarSigno(SignoEnEscena _)
        {
            idPersonaRevelada = null;
            FijarRevelado(false, inmediato: true);
        }

        void AplicarEstadoInicialSinRevelar()
        {
            if (letreroManualPrincipal) letreroManualPrincipal.SetActive(false);
            if (letreroManualAlterno) letreroManualAlterno.SetActive(false);
            OcultarDuplicadosRehecho(TieneLetreroManual());
            poseReducida = 0;
            progresoDespegue = 0f;
            animandoDespegue = false;
            RestaurarAficheIntacto();
        }

        partial void MostrarPista(float segundos)
        {
            AsegurarInicializacion();
            duracionPistaActual = segundos > 0.1f ? segundos : 3.2f;
            relojPista = duracionPistaActual;
            AplicarRealcePista(1f);
            ReproducirSonidoOficio(esPista: true);
        }

        partial void MostrarRevelado(bool revelado, bool inmediato)
        {
            AsegurarInicializacion();

            if (!revelado)
            {
                animandoDespegue = false;
                relojDespegue = 0f;
                progresoDespegue = 0f;
                poseReducida = 0;
                if (letreroManualPrincipal) letreroManualPrincipal.SetActive(false);
                if (letreroManualAlterno) letreroManualAlterno.SetActive(false);
                OcultarDuplicadosRehecho(TieneLetreroManual());
                RestaurarAficheIntacto();
                return;
            }

            if (signoEnlazado && !string.IsNullOrEmpty(signoEnlazado.PersonaElegida))
                idPersonaRevelada = signoEnlazado.PersonaElegida;

            ActualizarVarianteLetreroManual();
            OcultarDuplicadosRehecho(true);
            OcultarVestigios();

            if (inmediato)
            {
                animandoDespegue = false;
                relojDespegue = DuracionTotalDespegue;
                progresoDespegue = 1f;
                poseReducida = 2;
                AplicarDesvanecerManual(0f);
                RetirarAficheCompletamente();
                return;
            }

            // Arranca animación de despegue (o dos poses fijas + fundido con movimiento reducido).
            animandoDespegue = true;
            relojDespegue = 0f;
            progresoDespegue = 0f;
            despegueEnReducido = OpcionesDelJuego.ReducirMovimiento;

            if (despegueEnReducido)
            {
                poseReducida = 1;
                PrepararMallaTrabajoAfiche();
                DeformarAficheEsquina(0.42f);
                AplicarDesvanecerManual(0.35f);
            }
            else
            {
                poseReducida = 0;
                PrepararMallaTrabajoAfiche();
                DeformarAficheEsquina(0.05f);
                AplicarDesvanecerManual(0f);
            }

            ReproducirDespegue();
        }

        bool[] esLlamaSecundario;
        bool animacionReducidaAplicada;
        float ultimoProgresoDeformacionAfiche = -1f;
        float ultimoRealcePistaAplicado = -1f;
        Renderer rendererManualCache;
        GameObject objetoManualCache;
        float ultimoDesvanecerManual = -1f;
        static Camera camaraOficioCache;
        static int fotogramaCamaraOficio = -1;
        const float DistanciaDormirOficioCuad = 45f * 45f;

        static Camera ObtenerCamaraOficio()
        {
            int frame = Time.frameCount;
            if (fotogramaCamaraOficio != frame || !camaraOficioCache || !camaraOficioCache.isActiveAndEnabled)
            {
                fotogramaCamaraOficio = frame;
                if (!camaraOficioCache || !camaraOficioCache.isActiveAndEnabled)
                    camaraOficioCache = Camera.main;
            }
            return camaraOficioCache;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0f) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (relojPista > 0f)
            {
                relojPista = Mathf.Max(0f, relojPista - dt);
                float u = duracionPistaActual > 0.01f ? Mathf.Clamp01(relojPista / duracionPistaActual) : 0f;
                float pulso = reducir
                    ? Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 4f))
                    : (0.60f + 0.40f * Mathf.Sin(Time.time * 7.5f)) * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 3.5f));
                AplicarRealcePista(pulso);
                if (relojPista <= 0f)
                    AplicarRealcePista(0f);
                animacionReducidaAplicada = false;
            }

            if (animandoDespegue)
                AvanzarDespegue(dt);

            if (relojPista <= 0f && !animandoDespegue)
            {
                Camera cam = ObtenerCamaraOficio();
                if (cam && (cam.transform.position - transform.position).sqrMagnitude > DistanciaDormirOficioCuad)
                    return;
            }

            ActualizarAnimacionOficio(dt, reducir);
            ActualizarSonidoAmbiente(dt);
        }

        void LateUpdate()
        {
            if (!Revelado)
            {
                if (TieneLetreroManual())
                    OcultarDuplicadosRehecho(true);
                return;
            }

            OcultarDuplicadosRehecho(true);
            OcultarVestigios();

            if (!animandoDespegue && rendererAfiche && rendererAfiche.enabled)
                RetirarAficheCompletamente();

            if (letreroManualPrincipal && letreroManualAlterno &&
                letreroManualPrincipal.activeSelf && letreroManualAlterno.activeSelf)
                ActualizarVarianteLetreroManual();
        }

        void AvanzarDespegue(float dt)
        {
            relojDespegue += dt;

            if (despegueEnReducido)
            {
                float totalRed = DuracionPose1Reducida + DuracionFundidoReducido;
                progresoDespegue = Mathf.Clamp01(relojDespegue / totalRed);

                if (relojDespegue < DuracionPose1Reducida)
                {
                    // Pose 1 fija: esquina doblada enseñando el letrero manual debajo.
                    poseReducida = 1;
                    float f = Mathf.Clamp01(relojDespegue / DuracionPose1Reducida);
                    AplicarDesvanecerManual(Mathf.Lerp(0.35f, 0.12f, f));
                    return;
                }

                // Pose 2 fija: afiche retirado y letrero manual completando un fundido breve.
                if (poseReducida < 2)
                {
                    poseReducida = 2;
                    RetirarAficheCompletamente();
                }

                float tFund = Mathf.Clamp01((relojDespegue - DuracionPose1Reducida) / DuracionFundidoReducido);
                AplicarDesvanecerManual(Mathf.Lerp(0.28f, 0f, tFund));

                if (relojDespegue >= totalRed)
                {
                    AplicarDesvanecerManual(0f);
                    progresoDespegue = 1f;
                    animandoDespegue = false;
                }
                return;
            }

            // Animación completa: 1) esquina se despega, 2) se suelta y cae planeando, 3) desaparece limpio.
            progresoDespegue = Mathf.Clamp01(relojDespegue / DuracionTotalDespegue);

            if (relojDespegue < DuracionDespegueEsquina)
            {
                float u = Mathf.Clamp01(relojDespegue / DuracionDespegueEsquina);
                DeformarAficheEsquina(Mathf.SmoothStep(0f, 1f, u));
                return;
            }

            float tCaida = relojDespegue - DuracionDespegueEsquina;
            if (tCaida < DuracionCaidaAfiche)
            {
                float u = Mathf.Clamp01(tCaida / DuracionCaidaAfiche);
                DeformarAficheEsquina(1f);
                if (filtroAfiche)
                {
                    float caidaY = -2.25f * u * u;
                    float avanceZ = 0.24f + 0.58f * Mathf.Sin(u * Mathf.PI * 0.65f);
                    float derivaX = Mathf.Sin(u * Mathf.PI * 2.1f) * 0.26f * u;
                    filtroAfiche.transform.localPosition = posAficheBase + new Vector3(derivaX, caidaY, avanceZ);
                    filtroAfiche.transform.localRotation = rotAficheBase * Quaternion.Euler(
                        28f + 56f * u,
                        Mathf.Sin(u * Mathf.PI * 2.4f) * 18f,
                        -18f - 24f * u);
                }
                return;
            }

            float tRet = tCaida - DuracionCaidaAfiche;
            float uRet = Mathf.Clamp01(tRet / DuracionRetiroAfiche);
            if (filtroAfiche)
            {
                float esc = Mathf.Lerp(1f, 0.05f, uRet);
                filtroAfiche.transform.localScale = escAficheBase * esc;
            }

            if (relojDespegue >= DuracionTotalDespegue)
            {
                RetirarAficheCompletamente();
                progresoDespegue = 1f;
                animandoDespegue = false;
            }
        }

        void ActualizarAnimacionOficio(float dt, bool reducir)
        {
            if (tipoOficio == TipoOficioVisual.Ninguno) return;

            // Con movimiento reducido se mantiene una composición quieta y legible (sin oscilar ni rotar).
            if (reducir)
            {
                if (animacionReducidaAplicada && relojPista <= 0f) return;
                animacionReducidaAplicada = relojPista <= 0f;
            }
            else
            {
                animacionReducidaAplicada = false;
                relojAmbiente += dt * (relojPista > 0f ? 1.75f : 1.0f);
            }

            float t = relojAmbiente;
            float amp = relojPista > 0f ? 1.65f : 1.0f;

            // 1. Piezas colgantes (cuerdas y peces al sol de seco; ganchos de hielo; gaviotas del umbral).
            if (movilesColgantes != null && rotBaseColgantes != null)
            {
                float vel = tipoOficio == TipoOficioVisual.Seco ? 1.15f : (tipoOficio == TipoOficioVisual.Hielo ? 0.85f : 1.35f);
                float grados = tipoOficio == TipoOficioVisual.Seco ? 6.5f : (tipoOficio == TipoOficioVisual.Hielo ? 4.5f : 4.0f);
                for (int i = 0; i < movilesColgantes.Length; i++)
                {
                    Transform tr = movilesColgantes[i];
                    if (!tr) continue;
                    float fase = i * 1.17f + semillaOficio * 0.01f;
                    float angZ = Mathf.Sin(t * vel + fase) * grados * amp;
                    float angX = Mathf.Cos(t * (vel * 0.72f) + fase * 1.3f) * (grados * 0.42f) * amp;
                    tr.localRotation = rotBaseColgantes[i] * Quaternion.Euler(angX, 0f, angZ);
                }
            }

            // 2. Partículas/masas de flujo por oficio (humo oscuro que SUBE en frito, vapor blanco que BAJA y se ARRASTRA en hielo,
            //    salpicaduras que SALTAN en vivo).
            int nFlujo = particulasFlujo != null ? particulasFlujo.Length : 0;
            for (int i = 0; i < nFlujo; i++)
            {
                Transform tr = particulasFlujo[i];
                if (!tr || i >= origenesFlujo.Length || i >= desplazamientosFlujo.Length || i >= escalasBaseFlujo.Length) continue;

                float fase = (float)i / Mathf.Max(1, nFlujo);
                Vector3 basePos = origenesFlujo[i];
                Vector3 desp = desplazamientosFlujo[i];
                Vector3 baseEsc = escalasBaseFlujo[i];

                if (tipoOficio == TipoOficioVisual.Frito)
                {
                    // Columna continua de humo oscuro que SUBE ondulando y se ensancha arriba.
                    float u = (t * 0.28f + fase) % 1f;
                    float rizoX = Mathf.Sin(u * Mathf.PI * 2.0f + i * 1.7f) * 0.12f * u;
                    float rizoZ = Mathf.Cos(u * Mathf.PI * 1.6f + i * 1.1f) * 0.08f * u;
                    tr.localPosition = basePos + desp * u + new Vector3(rizoX, 0f, rizoZ);
                    float env = Envolvente(u);
                    float ancho = Mathf.Lerp(0.76f, 1.24f, u) * Mathf.Lerp(0.68f, 1.08f, Mathf.Pow(env, 0.35f));
                    float alto = Mathf.Lerp(0.82f, 1.12f, Mathf.Pow(env, 0.4f));
                    tr.localScale = new Vector3(baseEsc.x * ancho, baseEsc.y * alto, baseEsc.z * ancho) * (relojPista > 0f ? 1.14f : 1f);
                }
                else if (tipoOficio == TipoOficioVisual.Hielo)
                {
                    // Velo continuo de vapor frío claro que BAJA de forma continua y se ARRASTRA por el suelo.
                    float u = (t * 0.30f + fase) % 1f;
                    float uBaja = Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.35f);
                    float uArrastra = Mathf.Clamp01((u - 0.15f) / 0.85f);
                    float derivaX = Mathf.Sin(u * Mathf.PI * 1.4f + i * 1.9f) * 0.14f * uArrastra;
                    Vector3 pos = basePos + new Vector3(desp.x * uArrastra + derivaX, desp.y * uBaja, desp.z * u);
                    tr.localPosition = pos;
                    float env = Envolvente(u);
                    float ancho = Mathf.Lerp(0.84f, 1.24f, u) * Mathf.Lerp(0.75f, 1.08f, Mathf.Pow(env, 0.35f));
                    float alto = Mathf.Lerp(1.02f, 0.72f, u);
                    tr.localScale = new Vector3(baseEsc.x * ancho, baseEsc.y * alto, baseEsc.z * ancho) * (relojPista > 0f ? 1.14f : 1f);
                }
                else if (tipoOficio == TipoOficioVisual.Vivo)
                {
                    // Arcos líquidos de salpicadura saltando desde la tina y los baldes hacia los charcos.
                    float vel = 0.76f + (i % 3) * 0.17f;
                    float u = (t * vel + fase * 1.37f) % 1f;
                    float arcoY = 4f * u * (1f - u) * desp.y;
                    tr.localPosition = basePos + new Vector3(desp.x * u, arcoY, desp.z * u);
                    float env = Envolvente(u);
                    tr.localScale = baseEsc * Mathf.Lerp(0.35f, 1.22f * amp, Mathf.Pow(env, 0.45f));
                }
            }

            // 3. Elementos secundarios: saltos de peces en vivo, burbujas en aceite de frito, gotas frías en hielo.
            int nSec = secundariosAnimados != null ? secundariosAnimados.Length : 0;
            for (int i = 0; i < nSec; i++)
            {
                Transform tr = secundariosAnimados[i];
                if (!tr || posBaseSecundarios == null || i >= posBaseSecundarios.Length) continue;
                float fase = i * 1.43f;
                if (tipoOficio == TipoOficioVisual.Vivo)
                {
                    // Ondas de charco y coletazos irregulares.
                    float pulso = Mathf.Abs(Mathf.Sin(t * (1.8f + (i % 3) * 0.45f) + fase));
                    tr.localPosition = posBaseSecundarios[i] + Vector3.up * (pulso * 0.14f * amp);
                    float s = 1f + pulso * 0.16f;
                    tr.localScale = new Vector3(escBaseSecundarios[i].x * s, escBaseSecundarios[i].y, escBaseSecundarios[i].z * s);
                }
                else if (tipoOficio == TipoOficioVisual.Hielo)
                {
                    // Goteo vertical desde el bloque/caño hacia el balde.
                    float u = (t * 0.95f + fase) % 1f;
                    tr.localPosition = posBaseSecundarios[i] + Vector3.down * (u * u * 0.56f);
                    tr.localScale = escBaseSecundarios[i] * Mathf.Lerp(0.75f, 1.25f, Mathf.Sin(u * Mathf.PI));
                }
                else if (tipoOficio == TipoOficioVisual.Frito)
                {
                    if (esLlamaSecundario != null && i < esLlamaSecundario.Length && esLlamaSecundario[i])
                    {
                        // Parpadeo vivo de las lenguas de fuego en la boca del fogón (sin luz por píxel).
                        float parp = 1f + Mathf.Sin(t * 9.5f + fase) * 0.14f * amp + Mathf.Cos(t * 15.2f) * 0.06f;
                        tr.localScale = new Vector3(escBaseSecundarios[i].x, escBaseSecundarios[i].y * parp, escBaseSecundarios[i].z);
                    }
                    else
                    {
                        // Chisporroteo fino de aceite sobre la sartén grande.
                        float u = (t * (2.6f + (i % 3) * 0.55f) + fase) % 1f;
                        float salto = 4f * u * (1f - u) * 0.14f * amp;
                        tr.localPosition = posBaseSecundarios[i] + Vector3.up * salto;
                        tr.localScale = escBaseSecundarios[i] * Mathf.Lerp(0.35f, 1.15f, Mathf.Sin(u * Mathf.PI));
                    }
                }
                else if (tipoOficio == TipoOficioVisual.Seco)
                {
                    // Ligero aleteo de bordes de red al sol.
                    float ola = Mathf.Sin(t * 1.4f + fase) * 0.045f * amp;
                    tr.localPosition = posBaseSecundarios[i] + new Vector3(ola, 0f, ola * 0.5f);
                }
            }
        }

        void ActualizarSonidoAmbiente(float dt)
        {
            if (!Application.isPlaying || !fuenteOficio || clipsOficio == null || clipsOficio.Length == 0) return;
            if (Time.timeScale <= 0.001f) return;

            cuentaAtrasSonido -= dt;
            if (cuentaAtrasSonido > 0f) return;

            ReproducirSonidoOficio(esPista: false);
            float rango = Mathf.Max(0.15f, intervaloSonidoMax - intervaloSonidoMin);
            float factor = Revelado ? 0.85f : 1.0f;
            cuentaAtrasSonido = (intervaloSonidoMin + (float)azar.NextDouble() * rango) * factor;
        }

        void ReproducirSonidoOficio(bool esPista)
        {
            if (!Application.isPlaying || !fuenteOficio || clipsOficio == null || clipsOficio.Length == 0) return;
            int idx = indiceClipActual % clipsOficio.Length;
            indiceClipActual++;
            AudioClip clip = clipsOficio[idx];
            if (!clip) return;

            MemoriaSonido.AsegurarCargado(clip);
            fuenteOficio.pitch = esPista ? 1.04f : (0.94f + (float)azar.NextDouble() * 0.12f);
            float vol = (esPista ? Mathf.Min(0.75f, volumenAmbiente * 1.75f) : volumenAmbiente) * MezcladorDeVolumen.Voces;
            if (vol <= 0.0001f) return;
            fuenteOficio.PlayOneShot(clip, vol);
            cuentaSonidosOficio++;
        }

        void ReproducirDespegue()
        {
            if (!Application.isPlaying || !fuenteOficio || !clipDespegar) return;
            MemoriaSonido.AsegurarCargado(clipDespegar);
            fuenteOficio.pitch = 1f;
            float vol = 0.68f * MezcladorDeVolumen.Voces;
            if (vol > 0.0001f)
                fuenteOficio.PlayOneShot(clipDespegar, vol);
        }

        void ActualizarVolumenFuente()
        {
            if (fuenteOficio) fuenteOficio.volume = 1f;
        }

        void AplicarRealcePista(float intensidad)
        {
            intensidad = Mathf.Clamp01(intensidad);
            if (ultimoRealcePistaAplicado >= 0f && Mathf.Abs(intensidad - ultimoRealcePistaAplicado) < 0.002f)
                return;
            ultimoRealcePistaAplicado = intensidad;
            if (renderersPista != null)
            {
                for (int i = 0; i < renderersPista.Length; i++)
                {
                    Renderer r = renderersPista[i];
                    if (!r) continue;
                    r.GetPropertyBlock(bloquePista);
                    bloquePista.SetFloat(IdResalteTinta, intensidad * 0.92f);
                    bloquePista.SetVector(IdTinteDirecto, new Vector4(colorPista.r, colorPista.g, colorPista.b, intensidad * 0.52f));
                    r.SetPropertyBlock(bloquePista);
                }
            }

            if (!vestigios && DebeMostrarVestigios())
                AsegurarVestigios();
            if (vestigios)
                vestigios.AplicarResalteTinta(intensidad > 0f && vestigios.Visibles ? intensidad * 0.92f : 0f);
        }

        void AplicarDesvanecerManual(float cantidad)
        {
            GameObject activo = ObtenerLetreroManualActual();
            if (!activo) return;
            float val = Mathf.Clamp01(cantidad);
            if (objetoManualCache == activo && rendererManualCache && ultimoDesvanecerManual >= 0f &&
                Mathf.Abs(val - ultimoDesvanecerManual) < 0.002f)
                return;
            if (objetoManualCache != activo || !rendererManualCache)
            {
                objetoManualCache = activo;
                rendererManualCache = activo.GetComponent<Renderer>();
            }
            if (!rendererManualCache) return;
            ultimoDesvanecerManual = val;
            rendererManualCache.GetPropertyBlock(bloqueManual);
            bloqueManual.SetFloat(IdDesvanecer, val);
            rendererManualCache.SetPropertyBlock(bloqueManual);
        }

        void ActualizarVarianteLetreroManual()
        {
            bool usarAlterno = letreroManualAlterno != null &&
                               (letreroManualPrincipal == null ||
                                string.Equals(idPersonaRevelada, "quien-pesca", StringComparison.Ordinal));
            if (letreroManualPrincipal)
            {
                letreroManualPrincipal.SetActive(!usarAlterno);
                if (!usarAlterno && letreroManualPrincipal.TryGetComponent(out Renderer rPrin))
                    rPrin.enabled = true;
            }
            if (letreroManualAlterno)
            {
                letreroManualAlterno.SetActive(usarAlterno);
                if (usarAlterno && letreroManualAlterno.TryGetComponent(out Renderer rAlt))
                    rAlt.enabled = true;
            }
        }

        GameObject ObtenerLetreroManualActual()
        {
            if (letreroManualAlterno && letreroManualAlterno.activeSelf) return letreroManualAlterno;
            return letreroManualPrincipal;
        }

        void OcultarDuplicadosRehecho(bool ocultar)
        {
            if (renderersRehechoSolapados != null)
            {
                for (int i = 0; i < renderersRehechoSolapados.Length; i++)
                {
                    Renderer r = renderersRehechoSolapados[i];
                    if (r && r.enabled == ocultar)
                        r.enabled = !ocultar;
                }
            }
            if (ocultar && renderersRehechoExtras != null)
            {
                for (int i = 0; i < renderersRehechoExtras.Count; i++)
                {
                    Renderer r = renderersRehechoExtras[i];
                    if (r && r.enabled)
                        r.enabled = false;
                }
            }
        }

        void PrepararMallaTrabajoAfiche()
        {
            if (!filtroAfiche || !mallaAficheOriginal) return;
            if (!mallaAficheTrabajo)
            {
                mallaAficheTrabajo = Instantiate(mallaAficheOriginal);
                mallaAficheTrabajo.name = mallaAficheOriginal.name + "_Despegue";
                mallaAficheTrabajo.MarkDynamic();
                vertsAficheBase = mallaAficheOriginal.vertices;
                vertsAficheTrabajo = new Vector3[vertsAficheBase.Length];
            }
            filtroAfiche.sharedMesh = mallaAficheTrabajo;
            ultimoProgresoDeformacionAfiche = -1f;
            filtroAfiche.transform.localPosition = posAficheBase;
            filtroAfiche.transform.localRotation = rotAficheBase;
            filtroAfiche.transform.localScale = escAficheBase;
            if (rendererAfiche)
            {
                rendererAfiche.enabled = true;
                rendererAfiche.GetPropertyBlock(bloqueAfiche);
                bloqueAfiche.SetFloat(IdCede, 0f);
                rendererAfiche.SetPropertyBlock(bloqueAfiche);
            }
        }

        /// <summary>
        /// Dobla el afiche empezando por la esquina superior derecha (vista desde el pasillo: x = -0,5, y = +0,5)
        /// hacia delante (+Z) y hacia abajo (-Y), descubriendo progresivamente el letrero pintado debajo.
        /// </summary>
        void DeformarAficheEsquina(float progreso)
        {
            if (!mallaAficheTrabajo || vertsAficheBase == null || vertsAficheTrabajo == null) return;
            float p = Mathf.Clamp01(progreso);
            if (ultimoProgresoDeformacionAfiche >= 0f && Mathf.Abs(p - ultimoProgresoDeformacionAfiche) < 0.0005f)
                return;
            ultimoProgresoDeformacionAfiche = p;
            float w = Mathf.Max(0.2f, tamanoAfiche.x);
            float h = Mathf.Max(0.2f, tamanoAfiche.y);

            // Frente diagonal que barre desde esquina superior derecha (u=1, v=1) hasta esquina inferior izquierda (u=0, v=0).
            float linea = Mathf.Lerp(1.98f, -0.15f, p);

            for (int i = 0; i < vertsAficheBase.Length; i++)
            {
                Vector3 v0 = vertsAficheBase[i];
                // u en [0..1] de izquierda (+0.5) a derecha (-0.5) vista desde +Z; v en [0..1] de abajo a arriba.
                float u = 0.5f - v0.x;
                float v = v0.y + 0.5f;
                float diag = u + v; // 2 en esquina superior derecha, 0 en inferior izquierda.
                float exceso = diag - linea;

                if (exceso <= 0f)
                {
                    vertsAficheTrabajo[i] = v0;
                    continue;
                }

                float k = Mathf.Clamp01(exceso * 1.35f);
                float radio = 0.14f / Mathf.Max(0.2f, h);
                float ang = Mathf.Min(Mathf.PI * 0.92f, k * Mathf.PI * 0.85f);

                // Se enrosca hacia afuera (+Z en unidades locales escaladas por 1, así que convertimos a metros)
                // y tira de la esquina hacia la izquierda (+X local) y hacia abajo (-Y local).
                float despX = Mathf.Sin(ang * 0.55f) * exceso * 0.24f;
                float despY = -Mathf.Sin(ang * 0.72f) * exceso * 0.34f;
                float despZ = (Mathf.Sin(ang) * 0.18f + (1f - Mathf.Cos(ang)) * 0.14f) * (0.45f + 0.55f * p);
                // Ajusta Z porque la escala local del objeto es (w, h, 1).
                vertsAficheTrabajo[i] = new Vector3(v0.x + despX, v0.y + despY, v0.z + despZ + radio * 0.02f * k);
            }

            mallaAficheTrabajo.vertices = vertsAficheTrabajo;
            mallaAficheTrabajo.RecalculateNormals();
            mallaAficheTrabajo.RecalculateBounds();
        }

        void RestaurarAficheIntacto()
        {
            if (filtroAfiche && aficheBaseCapturado)
            {
                if (mallaAficheOriginal) filtroAfiche.sharedMesh = mallaAficheOriginal;
                filtroAfiche.transform.localPosition = posAficheBase;
                filtroAfiche.transform.localRotation = rotAficheBase;
                filtroAfiche.transform.localScale = escAficheBase;
            }
            if (rendererAfiche)
            {
                rendererAfiche.enabled = true;
                rendererAfiche.GetPropertyBlock(bloqueAfiche);
                bloqueAfiche.SetFloat(IdCede, 0f);
                rendererAfiche.SetPropertyBlock(bloqueAfiche);
            }
            SincronizarVisibilidadVestigios();
        }

        void RetirarAficheCompletamente()
        {
            if (filtroAfiche && aficheBaseCapturado)
            {
                if (mallaAficheOriginal) filtroAfiche.sharedMesh = mallaAficheOriginal;
                filtroAfiche.transform.localPosition = posAficheBase;
                filtroAfiche.transform.localRotation = rotAficheBase;
                filtroAfiche.transform.localScale = escAficheBase;
            }
            if (rendererAfiche)
                rendererAfiche.enabled = false;
            OcultarVestigios();
        }

        /// <summary>Coloca el afiche a medio despegar por la esquina para capturas de inspección visual.</summary>
        public void PosarDespegueParaCaptura(float progresoEsquina)
        {
            AsegurarInicializacion();
            ActualizarVarianteLetreroManual();
            OcultarDuplicadosRehecho(true);
            OcultarVestigios();
            PrepararMallaTrabajoAfiche();
            DeformarAficheEsquina(Mathf.Clamp01(progresoEsquina));
        }

        void CapturarBaseAfiche()
        {
            Transform trAf = filtroAfiche ? filtroAfiche.transform : (rendererAfiche ? rendererAfiche.transform : null);
            if (!trAf) return;
            aficheBaseCapturado = true;
            mallaAficheOriginal = filtroAfiche ? filtroAfiche.sharedMesh : null;
            posAficheBase = trAf.localPosition;
            rotAficheBase = trAf.localRotation;
            escAficheBase = trAf.localScale;
        }

        bool TieneLetreroManual() => letreroManualPrincipal != null || letreroManualAlterno != null;

        bool DebeMostrarVestigios()
        {
            if (destruido || tipoOficio == TipoOficioVisual.Ninguno) return false;
            if (Revelado || animandoDespegue) return false;
            if (signoEnlazado && signoEnlazado.EstaRehecho) return false;
            return AficheVisible;
        }

        Vector2 ResolverTamanoAfiche()
        {
            if (tamanoAfiche.x > 0.05f && tamanoAfiche.y > 0.05f)
                return tamanoAfiche;
            return new Vector2(
                Mathf.Max(0.4f, Mathf.Abs(escAficheBase.x)),
                Mathf.Max(0.2f, Mathf.Abs(escAficheBase.y)));
        }

        void AsegurarVestigios()
        {
            if (destruido) return;
            if (tipoOficio == TipoOficioVisual.Ninguno || !rendererAfiche)
            {
                if (vestigios) vestigios.FijarVisibles(false);
                return;
            }

            if (!aficheBaseCapturado)
                CapturarBaseAfiche();

            Transform trAfiche = rendererAfiche.transform;
            Transform padre = trAfiche.parent;

            if (!vestigios)
            {
                Transform existente = padre
                    ? padre.Find(VestigiosDeOficio.NombreObjeto)
                    : transform.Find(VestigiosDeOficio.NombreObjeto);
                if (existente)
                    vestigios = existente.GetComponent<VestigiosDeOficio>();

                if (!vestigios)
                {
                    var go = new GameObject(VestigiosDeOficio.NombreObjeto);
                    go.hideFlags = HideFlags.DontSave;
                    if (padre)
                    {
                        go.transform.SetParent(padre, false);
                        go.transform.localPosition = posAficheBase;
                        go.transform.localRotation = rotAficheBase;
                        go.transform.localScale = Vector3.one;
                    }
                    else
                    {
                        go.transform.SetParent(transform, false);
                        go.transform.SetPositionAndRotation(trAfiche.position, trAfiche.rotation);
                        go.transform.localScale = Vector3.one;
                    }
                    vestigios = go.AddComponent<VestigiosDeOficio>();
                }

                vestigios.Configurar(tipoOficio, ResolverTamanoAfiche());
                vestigios.FijarVisibles(DebeMostrarVestigios());
            }
            else if (vestigios.Tipo != tipoOficio)
            {
                vestigios.Configurar(tipoOficio, ResolverTamanoAfiche());
                vestigios.FijarVisibles(DebeMostrarVestigios());
            }
        }

        void SincronizarVisibilidadVestigios()
        {
            bool mostrar = DebeMostrarVestigios();
            if (mostrar)
            {
                AsegurarVestigios();
                if (vestigios) vestigios.FijarVisibles(true);
            }
            else
            {
                OcultarVestigios();
            }
        }

        void OcultarVestigios()
        {
            if (!vestigios) return;
            if (vestigios.Visibles) vestigios.FijarVisibles(false);
            if (vestigios.ResalteTintaActual > 0f) vestigios.AplicarResalteTinta(0f);
        }

        void RecogerExtrasRehechoDeSigno()
        {
            if (extrasRehechoRecogidos || !signoEnlazado || !TieneLetreroManual()) return;
            IReadOnlyList<VarianteVisualDeUso> variantes = signoEnlazado.Variantes;
            if (variantes == null || variantes.Count == 0) return;

            extrasRehechoRecogidos = true;
            for (int i = 0; i < variantes.Count; i++)
            {
                VarianteVisualDeUso v = variantes[i];
                if (v == null) continue;
                AgregarRenderersDeVisualRehecho(v.visualRehecho);
                if (v.formasOpcionales != null)
                {
                    for (int j = 0; j < v.formasOpcionales.Length; j++)
                        AgregarRenderersDeVisualRehecho(v.formasOpcionales[j]?.visual);
                }
            }
        }

        void AgregarRenderersDeVisualRehecho(GameObject raizVisual)
        {
            if (!raizVisual) return;
            Renderer[] rends = raizVisual.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                if (!r || r == rendererAfiche) continue;
                if (letreroManualPrincipal && r.transform.IsChildOf(letreroManualPrincipal.transform)) continue;
                if (letreroManualAlterno && r.transform.IsChildOf(letreroManualAlterno.transform)) continue;
                if (vestigios && r.transform.IsChildOf(vestigios.transform)) continue;
                if (renderersRehechoSolapados != null && Array.IndexOf(renderersRehechoSolapados, r) >= 0) continue;

                renderersRehechoExtras ??= new List<Renderer>(8);
                if (!renderersRehechoExtras.Contains(r))
                    renderersRehechoExtras.Add(r);
            }
        }

        int ContarLetrerosVisibles()
        {
            int total = 0;
            if (AficheVisible) total++;
            if (EsLetreroObjetoVisible(letreroManualPrincipal)) total++;
            if (EsLetreroObjetoVisible(letreroManualAlterno)) total++;
            if (TieneDuplicadoRehechoVisible()) total++;
            return total;
        }

        static bool EsLetreroObjetoVisible(GameObject go)
        {
            if (!go || !go.activeInHierarchy) return false;
            bool visible = TieneRendererVisibleEnSubarbol(go.transform, out bool encontroAlguno);
            return encontroAlguno ? visible : true;
        }

        static bool TieneRendererVisibleEnSubarbol(Transform raiz, out bool encontroAlguno)
        {
            encontroAlguno = false;
            if (!raiz || !raiz.gameObject.activeInHierarchy) return false;
            if (raiz.TryGetComponent(out Renderer rDirecto))
            {
                encontroAlguno = true;
                if (rDirecto.enabled) return true;
            }
            for (int i = 0; i < raiz.childCount; i++)
            {
                bool visHijo = TieneRendererVisibleEnSubarbol(raiz.GetChild(i), out bool encHijo);
                if (encHijo) encontroAlguno = true;
                if (visHijo) return true;
            }
            return false;
        }

        bool TieneDuplicadoRehechoVisible()
        {
            if (renderersRehechoSolapados != null)
            {
                for (int i = 0; i < renderersRehechoSolapados.Length; i++)
                {
                    Renderer r = renderersRehechoSolapados[i];
                    if (r && r.enabled && r.gameObject.activeInHierarchy)
                        return true;
                }
            }
            if (renderersRehechoExtras != null)
            {
                for (int i = 0; i < renderersRehechoExtras.Count; i++)
                {
                    Renderer r = renderersRehechoExtras[i];
                    if (r && r.enabled && r.gameObject.activeInHierarchy)
                        return true;
                }
            }
            return false;
        }

        static void ConfigurarFuenteLocalizada(AudioSource fuente)
        {
            fuente.playOnAwake = false;
            fuente.loop = false;
            fuente.dopplerLevel = 0f;
            fuente.spatialBlend = 1f;
            fuente.minDistance = 1.6f;
            fuente.maxDistance = 11.5f;
            fuente.rolloffMode = AudioRolloffMode.Custom;
            fuente.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(
                new Keyframe(0f, 1f, 0f, 0f),
                new Keyframe(0.16f, 1f, 0f, -1.2f),
                new Keyframe(0.55f, 0.34f, -1.0f, -0.8f),
                new Keyframe(1f, 0f, -0.35f, 0f)));
        }
    }
}
