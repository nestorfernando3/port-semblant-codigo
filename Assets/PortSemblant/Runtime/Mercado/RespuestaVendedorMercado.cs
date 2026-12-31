using System.Collections.Generic;
using PortSemblant.Azoteas;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Mercado
{
    public enum EstadoRespuestaVendedor
    {
        Reposo = 0,
        NegandoYSenalando = 1,
        Volviendo = 2,
        Celebrando = 3,
    }

    public enum PoseReducidaVendedor
    {
        Ninguna = 0,
        Negar = 1,
        Senalar = 2,
        Celebrar = 3,
    }

    /// <summary>
    /// Superpone la respuesta humana y legible de quien atiende un puesto sobre su <see cref="ComportamientoPersonaje"/>
    /// sin modificar este último ni mover la cámara:
    /// - Se asoma dando un paso hasta un hueco despejado del mostrador (probando primero el otro lado si la figura lo tapa)
    ///   y vuelve después a su sitio.
    /// - Se aclara en valor de papel de grisalla (<c>_Valor</c> + contorno de tinta) sin luces nuevas ni color.
    /// - Niega con cabeza y mano libre recortada sobre el fondo y luego señala <c>PuntoPista</c> con ojo y brazo.
    /// - En movimiento reducido adopta dos composiciones fijas (negar y señalar) sin oscilación.
    /// </summary>
    [DefaultExecutionOrder(15)]
    public sealed class RespuestaVendedorMercado : MonoBehaviour
    {
        const float DuracionPasoSalida = 0.30f;
        const float DuracionPasoVuelta = 0.58f;
        const float DuracionEntrada = 0.14f;
        const float DuracionCelebracion = 2.60f;
        const float DuracionDescolgar = 0.34f;

        static readonly int IdValor = Shader.PropertyToID("_Valor");
        static readonly int IdResalteTinta = Shader.PropertyToID("_ResalteTinta");
        static readonly int IdTinteDirecto = Shader.PropertyToID("_TinteDirecto");

        struct GrupoMaterialesRenderer
        {
            public Renderer Renderer;
            public Material[] Originales;
            public Material[] Instancias;
            public float[] ValoresOriginales;
            public float[] ValoresPapel;
            public bool[] EsGrisalla;
            public bool UsandoInstancias;
        }

        // Candidatos en espacio local del puesto (por delante del mostrador en pasillo despejado).
        static readonly Vector3[] CandidatosLocalesMostrador =
        {
            new(1.35f, 0f, 1.96f),   // 0: lado propio frente
            new(-1.35f, 0f, 1.96f),  // 1: otro lado del mostrador frente
        };

        readonly List<GrupoMaterialesRenderer> gruposClaridad = new(8);
        readonly List<Transform> habitantesCercanos = new(8);
        readonly Collider[] bufferSolape = new Collider[12];
        readonly RaycastHit[] bufferSphereCast = new RaycastHit[16];
        readonly Vector3[] bufferCandidatos = new Vector3[9];
        readonly Vector3[] bufferMuestras = new Vector3[11];
        readonly bool[] candidatoEvaluado = new bool[9];
        readonly Vector3[] candMundoCache = new Vector3[9];
        readonly bool[] candTapadoCache = new bool[9];
        readonly bool[] candBloqueadoCache = new bool[9];
        readonly float[] candVisCache = new float[9];
        readonly bool[] candManoVisCache = new bool[9];
        readonly float[] candAlturaCache = new float[9];
        readonly float[] candPuntajeCache = new float[9];
        readonly Dictionary<Collider, bool> cacheObstaculoApartado = new();
        static readonly List<Renderer> BufferRenderersStatic = new(8);
        bool habitantesCercanosCacheados;
        Transform raizPuestoCacheada;
        Transform huecoVendedorCacheado;
        bool huecoVendedorBuscado;

        ComportamientoPersonaje comportamiento;
        EsqueletoPersonaje esqueleto;
        Transform pecho;
        Transform cuello;
        Transform cabeza;
        Transform hombroI;
        Transform brazoI;
        Transform antebrazoI;
        Transform manoI;
        Transform brazoD;
        Transform antebrazoD;
        Transform manoD;
        MurmulloDeVoz murmullo;
        bool usaBrazoDerechoAlSenalar;

        EstadoRespuestaVendedor estado = EstadoRespuestaVendedor.Reposo;
        PoseReducidaVendedor poseReducidaActual = PoseReducidaVendedor.Ninguna;

        Transform raizPuesto;
        Transform objetivoFigura;
        Transform puntoPista;
        Vector3 puntoPistaRespaldo;
        Vector3 puntoLetrero;
        bool mostraraDescolgar;

        Vector3 posAsomadoLocal;
        Quaternion rotAsomadoLocal = Quaternion.identity;
        Vector3 posInicioVueltaLocal;
        Quaternion rotInicioVueltaLocal = Quaternion.identity;
        bool usoOtroLadoDelMostrador;
        bool usoHuecoVendedor;

        float tiempoEnEstado;
        float duracionNegacionTotal = LogicaRespuestaMercado.DuracionRespuestaVendedor;
        float pesoGlobal;
        float pesoSenal;
        float claridadActual;
        float anguloCabezaAplicado;
        float anguloAlineacionPunta = 180f;
        float dotMiradaPista;
        Vector3 direccionManoIzquierda;
        bool pausado;
        bool inicializado;
        int semillaVoz = 71;

        public EstadoRespuestaVendedor Estado => estado;
        public PoseReducidaVendedor PoseReducidaActual => poseReducidaActual;
        public bool EstaRespondiendo => estado == EstadoRespuestaVendedor.NegandoYSenalando;
        public bool EstaVolviendo => estado == EstadoRespuestaVendedor.Volviendo;
        public bool EstaAsomado => estado == EstadoRespuestaVendedor.NegandoYSenalando && transform.localPosition.sqrMagnitude > 0.04f;
        public bool UsoOtroLadoDelMostrador => usoOtroLadoDelMostrador;
        public bool UsoHuecoVendedor => usoHuecoVendedor;
        public bool EstaNegando => estado == EstadoRespuestaVendedor.NegandoYSenalando &&
            (OpcionesDelJuego.ReducirMovimiento
                ? poseReducidaActual == PoseReducidaVendedor.Negar
                : tiempoEnEstado < LogicaRespuestaMercado.DuracionFaseNegar);
        public bool EstaSenalando => estado == EstadoRespuestaVendedor.NegandoYSenalando &&
            (OpcionesDelJuego.ReducirMovimiento
                ? poseReducidaActual == PoseReducidaVendedor.Senalar
                : tiempoEnEstado >= LogicaRespuestaMercado.DuracionFaseNegar && tiempoEnEstado < duracionNegacionTotal);
        public bool EstaCelebrando => estado == EstadoRespuestaVendedor.Celebrando;
        public float TiempoEnRespuesta => tiempoEnEstado;
        public float PesoActual => pesoGlobal;
        public float ClaridadActual => claridadActual;
        public float AnguloCabezaAplicado => anguloCabezaAplicado;
        public float AnguloAlineacionPunta => anguloAlineacionPunta;
        public float DotMiradaPista => dotMiradaPista;
        public Vector3 DireccionManoIzquierda => direccionManoIzquierda;
        public Transform PuntoPistaActual => puntoPista;
        public Transform CabezaTransform => cabeza ? cabeza : transform;
        public Transform PechoTransform => pecho ? pecho : transform;
        public Transform BrazoIzquierdoTransform => brazoI;
        public Transform AntebrazoIzquierdoTransform => antebrazoI;
        public Transform ManoIzquierdaTransform => manoI;
        public bool UsaBrazoDerechoAlSenalar => usaBrazoDerechoAlSenalar;
        public Transform ManoSenalandoTransform => usaBrazoDerechoAlSenalar && manoD ? manoD : manoI;
        public Transform AntebrazoSenalandoTransform => usaBrazoDerechoAlSenalar && antebrazoD ? antebrazoD : antebrazoI;

        public bool Pausado
        {
            get => pausado;
            set
            {
                if (pausado == value) return;
                pausado = value;
                if (murmullo)
                    murmullo.FijarHablando(!pausado && estado == EstadoRespuestaVendedor.NegandoYSenalando && tiempoEnEstado < duracionNegacionTotal);
            }
        }

        public void Configurar(int semilla)
        {
            semillaVoz = semilla == 0 ? 71 : semilla;
            AsegurarInicializado();
        }

        void Awake()
        {
            AsegurarInicializado();
            if (estado == EstadoRespuestaVendedor.Reposo)
                enabled = false;
        }

        void AsegurarInicializado()
        {
            if (inicializado) return;
            inicializado = true;

            comportamiento = GetComponent<ComportamientoPersonaje>();
            esqueleto = comportamiento != null ? comportamiento.Esqueleto : new EsqueletoPersonaje(transform);
            pecho = esqueleto.Pecho;
            cuello = esqueleto.ObtenerTransform("Cuello");
            cabeza = esqueleto.Cabeza;
            hombroI = esqueleto.ObtenerTransform("Hombro.I");
            brazoI = esqueleto.ObtenerTransform("Brazo.I");
            antebrazoI = esqueleto.ObtenerTransform("Antebrazo.I");
            manoI = esqueleto.ManoI;
            brazoD = esqueleto.ObtenerTransform("Brazo.D");
            antebrazoD = esqueleto.ObtenerTransform("Antebrazo.D");
            manoD = esqueleto.ManoD;

            RecogerSubmallasGrisalla();

            murmullo = GetComponentInChildren<MurmulloDeVoz>(true);
            if (!murmullo)
            {
                var boca = new GameObject("MurmulloVendedor");
                boca.transform.SetParent(transform, false);
                boca.transform.localPosition = new Vector3(0f, 1.56f, 0.14f);
                murmullo = boca.AddComponent<MurmulloDeVoz>();
                murmullo.Configurar(semillaVoz);
            }
        }

        void RecogerSubmallasGrisalla()
        {
            LiberarInstanciasMateriales();
            gruposClaridad.Clear();

            Renderer[] rends = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                if (!r) continue;
                Material[] shared = r.sharedMaterials;
                if (shared == null || shared.Length == 0) continue;

                bool tieneGrisalla = false;
                for (int m = 0; m < shared.Length; m++)
                    if (shared[m] && shared[m].HasProperty(IdValor)) { tieneGrisalla = true; break; }
                if (!tieneGrisalla) continue;

                var originales = new Material[shared.Length];
                var instancias = new Material[shared.Length];
                var vOrigs = new float[shared.Length];
                var vPapeles = new float[shared.Length];
                var esGris = new bool[shared.Length];

                for (int m = 0; m < shared.Length; m++)
                {
                    Material mat = shared[m];
                    originales[m] = mat;
                    if (mat && mat.HasProperty(IdValor))
                    {
                        float vOrig = mat.GetFloat(IdValor);
                        vOrigs[m] = vOrig;
                        // Aclara a valor de papel de grisalla (0,92..1,00) conservando jerarquía tonal sin color ni luces nuevas.
                        vPapeles[m] = Mathf.Lerp(0.92f, 1.00f, Mathf.Clamp01(vOrig));
                        esGris[m] = true;
                        instancias[m] = new Material(mat) { name = mat.name + "_PapelRespuesta", hideFlags = HideFlags.HideAndDontSave };
                    }
                    else
                    {
                        instancias[m] = mat;
                    }
                }

                gruposClaridad.Add(new GrupoMaterialesRenderer
                {
                    Renderer = r,
                    Originales = originales,
                    Instancias = instancias,
                    ValoresOriginales = vOrigs,
                    ValoresPapel = vPapeles,
                    EsGrisalla = esGris,
                    UsandoInstancias = false,
                });
            }
        }

        void LiberarInstanciasMateriales()
        {
            for (int i = 0; i < gruposClaridad.Count; i++)
            {
                GrupoMaterialesRenderer g = gruposClaridad[i];
                if (g.UsandoInstancias && g.Renderer && g.Originales != null)
                    g.Renderer.sharedMaterials = g.Originales;
                if (g.Instancias != null)
                {
                    for (int m = 0; m < g.Instancias.Length; m++)
                        if (g.EsGrisalla != null && m < g.EsGrisalla.Length && g.EsGrisalla[m] && g.Instancias[m])
                            Destroy(g.Instancias[m]);
                }
            }
        }

        void OnDestroy() => LiberarInstanciasMateriales();

        public void IniciarNegacionYSenal(
            Transform puestoRaiz,
            Transform figura,
            Camera camara,
            Transform objetivoPista,
            Vector3 posicionPistaRespaldo,
            Vector3 posicionLetrero,
            float duracion,
            bool descuelgaAlFinal)
        {
            AsegurarInicializado();
            raizPuesto = puestoRaiz;
            objetivoFigura = figura;
            puntoPista = objetivoPista;
            puntoPistaRespaldo = posicionPistaRespaldo;
            puntoLetrero = posicionLetrero;
            duracionNegacionTotal = Mathf.Max(1.6f, duracion);
            mostraraDescolgar = descuelgaAlFinal;

            ElegirPosicionAsomado(camara);

            estado = EstadoRespuestaVendedor.NegandoYSenalando;
            tiempoEnEstado = 0f;
            pesoGlobal = OpcionesDelJuego.ReducirMovimiento ? 1f : 0.35f;
            pesoSenal = 0f;
            poseReducidaActual = PoseReducidaVendedor.Negar;

            if (OpcionesDelJuego.ReducirMovimiento)
            {
                transform.localPosition = posAsomadoLocal;
                transform.localRotation = rotAsomadoLocal;
                AplicarClaridadDePapel(1f);
            }
            else
            {
                AplicarClaridadDePapel(0.45f);
            }

            if (murmullo && !pausado)
                murmullo.FijarHablando(true);
            enabled = true;
        }

        public void ActualizarBanderaDescolgar(bool descuelgaAlFinal) => mostraraDescolgar = descuelgaAlFinal;

        public void IniciarCelebracion(Transform figura)
        {
            AsegurarInicializado();
            RestaurarPosicionYClaridadInmediato();
            objetivoFigura = figura;
            estado = EstadoRespuestaVendedor.Celebrando;
            tiempoEnEstado = 0f;
            pesoGlobal = OpcionesDelJuego.ReducirMovimiento ? 1f : 0.35f;
            pesoSenal = 0f;
            poseReducidaActual = PoseReducidaVendedor.Celebrar;
            if (murmullo) murmullo.FijarHablando(false);
            enabled = true;
        }

        public void DetenerInmediato()
        {
            estado = EstadoRespuestaVendedor.Reposo;
            poseReducidaActual = PoseReducidaVendedor.Ninguna;
            tiempoEnEstado = 0f;
            pesoGlobal = 0f;
            pesoSenal = 0f;
            anguloCabezaAplicado = 0f;
            anguloAlineacionPunta = 180f;
            dotMiradaPista = 0f;
            RestaurarPosicionYClaridadInmediato();
            if (murmullo) murmullo.FijarHablando(false);
            enabled = false;
        }

        void RestaurarPosicionYClaridadInmediato()
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            AplicarClaridadDePapel(0f);
        }

        void OnDisable()
        {
            AplicarClaridadDePapel(0f);
            if (murmullo) murmullo.FijarHablando(false);
        }

        void ElegirPosicionAsomado(Camera camara)
        {
            usoOtroLadoDelMostrador = false;
            usoHuecoVendedor = false;
            Transform padre = transform.parent;
            if (!raizPuesto || !padre)
            {
                posAsomadoLocal = Vector3.zero;
                rotAsomadoLocal = Quaternion.identity;
                return;
            }

            Vector3 posPista = ObtenerPosicionPistaMundo();
            Vector3 posFig = objetivoFigura ? objetivoFigura.position : raizPuesto.TransformPoint(new Vector3(0f, 0f, 3.65f));
            Camera cam = camara ? camara : Camera.main;

            RecogerHabitantesCercanos();
            cacheObstaculoApartado.Clear();

            Rect rectFigVp = default;
            bool tieneRectFig = cam && ProyectarCapsulaEnViewport(cam, posFig, 1.80f, 0.30f, out rectFigVp);

            // El encargo 63 deja un Transform «HuecoVendedor» con el sitio despejado: úsalo si existe y, si no, búscalo tú.
            Transform hueco = ObtenerHuecoVendedorCacheado(raizPuesto);
            Vector3 primarioLocal = hueco
                ? raizPuesto.InverseTransformPoint(hueco.position)
                : CandidatosLocalesMostrador[0];
            primarioLocal.y = 0f;

            float signoLadoPropio = primarioLocal.x < -0.15f ? -1f : 1f;
            float xOpuesto = Mathf.Abs(primarioLocal.x) >= 0.45f ? -primarioLocal.x : -1.35f * signoLadoPropio;
            float zOpuesto = Mathf.Max(1.85f, primarioLocal.z);

            bufferCandidatos[0] = primarioLocal;                                       // 0: HuecoVendedor o lado propio del mostrador
            bufferCandidatos[1] = new Vector3(xOpuesto, 0f, zOpuesto);                 // 1: otro lado del mostrador frente
            bufferCandidatos[2] = new Vector3(-0.55f * signoLadoPropio, 0f, 2.08f);    // 2: otro lado centro-frente
            bufferCandidatos[3] = new Vector3(0.55f * signoLadoPropio, 0f, 2.08f);     // 3: lado propio centro-frente
            bufferCandidatos[4] = new Vector3(-0.95f * signoLadoPropio, 0f, 2.24f);    // 4: otro lado pasillo despejado
            bufferCandidatos[5] = new Vector3(0.95f * signoLadoPropio, 0f, 2.24f);     // 5: lado propio pasillo despejado
            bufferCandidatos[6] = new Vector3(-1.45f * signoLadoPropio, 0f, 2.28f);    // 6: otro lado esquina pasillo
            bufferCandidatos[7] = new Vector3(1.45f * signoLadoPropio, 0f, 2.28f);     // 7: lado propio esquina pasillo
            bufferCandidatos[8] = new Vector3(0.0f, 0f, 2.16f);                        // 8: frente central
            System.Array.Clear(candidatoEvaluado, 0, candidatoEvaluado.Length);

            AsegurarCandidatoEvaluado(0, padre.position.y, posFig, posPista, cam, tieneRectFig, rectFigVp);
            bool primarioTapadoPorFigura = candTapadoCache[0];

            // 1. Si existe HuecoVendedor y está despejado y visible (sin que la figura ni otro habitante lo tapen), úsalo.
            if (hueco && !candBloqueadoCache[0] && !primarioTapadoPorFigura &&
                (!cam || (candVisCache[0] >= 0.72f && candManoVisCache[0] && candAlturaCache[0] >= 0.12f)))
            {
                usoHuecoVendedor = true;
                usoOtroLadoDelMostrador = false;
                FijarAsomadoElegido(padre, candMundoCache[0], posFig, cam);
                return;
            }

            // 2. Si la figura tapa el lado propio, prueba primero los huecos despejados del otro lado del mostrador.
            if (primarioTapadoPorFigura)
            {
                int mejorOp = -1;
                float mejorOpPuntaje = float.NegativeInfinity;
                for (int i = 1; i < bufferCandidatos.Length; i++)
                {
                    if (bufferCandidatos[i].x * signoLadoPropio >= -0.15f) continue;
                    AsegurarCandidatoEvaluado(i, padre.position.y, posFig, posPista, cam, tieneRectFig, rectFigVp);
                    if (candBloqueadoCache[i] || candTapadoCache[i]) continue;
                    if (cam && (candVisCache[i] < 0.65f || candAlturaCache[i] < 0.12f)) continue;
                    if (candPuntajeCache[i] > mejorOpPuntaje)
                    {
                        mejorOpPuntaje = candPuntajeCache[i];
                        mejorOp = i;
                    }
                    // Si un candidato del otro lado es completamente visible y limpio, evita evaluar el resto.
                    if (candVisCache[i] >= 0.99f && candPuntajeCache[i] >= 360f)
                        break;
                }
                if (mejorOp >= 0)
                {
                    usoOtroLadoDelMostrador = true;
                    FijarAsomadoElegido(padre, candMundoCache[mejorOp], posFig, cam);
                    return;
                }
            }

            // 3. Evaluación general reutilizando candidatos ya calculados sin reevaluar ninguno.
            int mejorIndice = 0;
            Vector3 mejorPosMundo = candMundoCache[0];
            float mejorPuntaje = float.NegativeInfinity;

            for (int i = 0; i < bufferCandidatos.Length; i++)
            {
                AsegurarCandidatoEvaluado(i, padre.position.y, posFig, posPista, cam, tieneRectFig, rectFigVp);
                float puntaje = candPuntajeCache[i];
                bool bloqueado = candBloqueadoCache[i];
                bool tapadoPorFig = candTapadoCache[i];

                if (bloqueado && i > 0) puntaje -= 140f;
                bool esOtroLado = bufferCandidatos[i].x * signoLadoPropio < -0.15f;

                if (primarioTapadoPorFigura && esOtroLado && !tapadoPorFig)
                    puntaje += 70f;
                else if (i == 0 && !primarioTapadoPorFigura && !bloqueado)
                    puntaje += hueco ? 28f : 10f;
                else if (i == 1 && !bloqueado)
                    puntaje += 4f;

                if (puntaje > mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejorIndice = i;
                    mejorPosMundo = candMundoCache[i];
                }
            }

            usoHuecoVendedor = hueco != null && mejorIndice == 0;
            usoOtroLadoDelMostrador = bufferCandidatos[mejorIndice].x * signoLadoPropio < -0.15f;
            FijarAsomadoElegido(padre, mejorPosMundo, posFig, cam);
        }

        void AsegurarCandidatoEvaluado(
            int idx,
            float alturaBaseY,
            Vector3 posFig,
            Vector3 posPista,
            Camera cam,
            bool tieneRectFig,
            Rect rectFigVp)
        {
            if (candidatoEvaluado[idx]) return;
            candidatoEvaluado[idx] = true;
            candTapadoCache[idx] = EvaluarCandidatoAsomado(
                bufferCandidatos[idx], alturaBaseY, posFig, posPista, cam, tieneRectFig, rectFigVp,
                out candMundoCache[idx], out candBloqueadoCache[idx], out candVisCache[idx], out candManoVisCache[idx], out candAlturaCache[idx], out candPuntajeCache[idx]);
        }

        Transform ObtenerHuecoVendedorCacheado(Transform raiz)
        {
            if (raiz == raizPuestoCacheada && huecoVendedorBuscado)
                return huecoVendedorCacheado;
            raizPuestoCacheada = raiz;
            huecoVendedorBuscado = true;
            huecoVendedorCacheado = BuscarHuecoVendedor(raiz);
            habitantesCercanosCacheados = false;
            return huecoVendedorCacheado;
        }

        void RecogerHabitantesCercanos()
        {
            if (!raizPuesto)
            {
                habitantesCercanos.Clear();
                habitantesCercanosCacheados = false;
                return;
            }
            if (habitantesCercanosCacheados && raizPuesto == raizPuestoCacheada)
            {
                bool todosValidos = true;
                for (int i = 0; i < habitantesCercanos.Count; i++)
                    if (!habitantesCercanos[i]) { todosValidos = false; break; }
                if (todosValidos) return;
            }

            habitantesCercanos.Clear();
            HabitanteEnEscena[] todos = Object.FindObjectsByType<HabitanteEnEscena>(FindObjectsSortMode.None);
            Vector3 centro = raizPuesto.position;
            for (int i = 0; i < todos.Length; i++)
            {
                HabitanteEnEscena h = todos[i];
                if (!h || !h.gameObject.activeInHierarchy) continue;
                Transform t = h.transform;
                if (t == transform || t == transform.parent || transform.IsChildOf(t) || t.IsChildOf(transform)) continue;
                if (Vector3.Distance(t.position, centro) <= 7.5f)
                    habitantesCercanos.Add(t);
            }
            raizPuestoCacheada = raizPuesto;
            habitantesCercanosCacheados = true;
        }

        bool EvaluarCandidatoAsomado(
            Vector3 candLocal,
            float alturaBaseY,
            Vector3 posFig,
            Vector3 posPista,
            Camera cam,
            bool tieneRectFig,
            Rect rectFigVp,
            out Vector3 candMundo,
            out bool bloqueadoFisico,
            out float visibilidad,
            out bool manoSenalVisible,
            out float alturaVisible,
            out float puntaje)
        {
            candMundo = raizPuesto.TransformPoint(candLocal);
            candMundo.y = alturaBaseY;

            float distFigXZ = Vector2.Distance(new Vector2(candMundo.x, candMundo.z), new Vector2(posFig.x, posFig.z));
            bool demasiadoCercaDeFig = distFigXZ < 1.28f;

            bloqueadoFisico = EstaBloqueadoFisicamente(candMundo);
            visibilidad = 1f;
            manoSenalVisible = true;
            alturaVisible = 0.20f;
            puntaje = bloqueadoFisico ? -260f : 0f;

            bool tapadoEnPantallaPorFig = false;
            if (demasiadoCercaDeFig)
                puntaje -= 260f;

            // Evita quedar encima o detrás de otro habitante del puesto (p. ej. Quien pesca en seco).
            for (int h = 0; h < habitantesCercanos.Count; h++)
            {
                Transform otro = habitantesCercanos[h];
                if (!otro) continue;
                float distOtroXZ = Vector2.Distance(new Vector2(candMundo.x, candMundo.z), new Vector2(otro.position.x, otro.position.z));
                if (distOtroXZ < 1.22f)
                {
                    bloqueadoFisico = true;
                    puntaje -= 260f;
                }
            }

            if (cam)
            {
                Vector3 vpCab = cam.WorldToViewportPoint(candMundo + Vector3.up * 1.62f);
                Vector3 vpPies = cam.WorldToViewportPoint(candMundo + Vector3.up * 0.08f);
                Vector3 vpTorso = cam.WorldToViewportPoint(candMundo + Vector3.up * 1.15f);

                bool dentroCuadro = vpCab.z > 1.4f && vpTorso.z > 1.4f &&
                                    vpCab.x >= 0.08f && vpCab.x <= 0.92f &&
                                    vpCab.y >= 0.14f && vpCab.y <= 0.88f;
                if (!dentroCuadro)
                    puntaje -= 180f;

                alturaVisible = Mathf.Clamp01(vpCab.y) - Mathf.Clamp01(vpPies.y);
                puntaje += Mathf.Min(alturaVisible, 0.34f) * 140f;
                if (alturaVisible < 0.13f) puntaje -= 120f;

                visibilidad = EvaluarVisibilidadPorRayos(cam, candMundo, posPista, out manoSenalVisible);
                puntaje += visibilidad * 260f;
                if (visibilidad < 0.72f) puntaje -= 180f;
                if (!manoSenalVisible) puntaje -= 140f;

                bool tieneRectCand = ProyectarCapsulaEnViewport(cam, candMundo, 1.76f, 0.28f, out Rect rectCandVp);
                if (tieneRectFig && tieneRectCand)
                {
                    float solape = AreaSolape(rectCandVp, ExpandirRect(rectFigVp, 0.025f));
                    float fracTapada = solape / Mathf.Max(0.0001f, rectCandVp.width * rectCandVp.height);
                    if (fracTapada > 0.08f)
                    {
                        tapadoEnPantallaPorFig = true;
                        puntaje -= 260f * fracTapada + 80f;
                    }
                }

                // Comprueba oclusión en pantalla por otros habitantes más cercanos a la cámara (sin depender de colliders).
                if (tieneRectCand)
                {
                    for (int h = 0; h < habitantesCercanos.Count; h++)
                    {
                        Transform otro = habitantesCercanos[h];
                        if (!otro) continue;
                        Vector3 vpOtro = cam.WorldToViewportPoint(otro.position + Vector3.up * 1.0f);
                        if (vpOtro.z <= 0.2f || vpOtro.z >= vpTorso.z - 0.10f) continue;
                        if (ProyectarCapsulaEnViewport(cam, otro.position, 1.76f, 0.32f, out Rect rectOtroVp))
                        {
                            float solapeOtro = AreaSolape(rectCandVp, ExpandirRect(rectOtroVp, 0.02f));
                            float fracOtro = solapeOtro / Mathf.Max(0.0001f, rectCandVp.width * rectCandVp.height);
                            if (fracOtro > 0.08f)
                            {
                                bloqueadoFisico = true;
                                puntaje -= 300f * fracOtro + 120f;
                            }
                        }
                    }
                }

                // Premia que el brazo señalando al oficio sea perpendicular al rayo de cámara (nunca escorzado hacia el fondo).
                Vector3 hombroEst = candMundo + Vector3.up * 1.40f;
                Vector3 dirArm = posPista - hombroEst;
                Vector3 dirCam = hombroEst - cam.transform.position;
                if (dirArm.sqrMagnitude > 0.04f && dirCam.sqrMagnitude > 0.04f)
                {
                    float escorzo = Mathf.Abs(Vector3.Dot(dirArm.normalized, dirCam.normalized));
                    puntaje += (1f - escorzo) * 145f;
                    if (escorzo > 0.78f) puntaje -= 120f;
                }

                // Premia que el brazo hacia el oficio se recorte horizontalmente en pantalla (no hacia cámara).
                Vector3 vpPista = cam.WorldToViewportPoint(posPista);
                if (vpPista.z > 0.5f)
                {
                    float sepX = Mathf.Abs(vpCab.x - vpPista.x);
                    puntaje += Mathf.Clamp(sepX, 0f, 0.28f) * 85f;
                }

                puntaje -= Mathf.Abs(vpCab.x - 0.5f) * 18f;
            }

            return demasiadoCercaDeFig || tapadoEnPantallaPorFig;
        }

        void FijarAsomadoElegido(Transform padre, Vector3 posMundo, Vector3 posFig, Camera cam)
        {
            posAsomadoLocal = padre.InverseTransformPoint(posMundo);
            posAsomadoLocal.y = 0f;

            // Orienta el cuerpo bien abierto 3/4 hacia la figura y la cámara para que torso, rostro y brazo se recorten claros.
            Vector3 haciaFig = posFig - posMundo;
            haciaFig.y = 0f;
            if (haciaFig.sqrMagnitude < 0.01f) haciaFig = raizPuesto.forward;
            haciaFig.Normalize();

            Vector3 dirFrente = haciaFig;
            if (cam)
            {
                Vector3 haciaCam = cam.transform.position - posMundo;
                haciaCam.y = 0f;
                if (haciaCam.sqrMagnitude > 0.04f)
                    dirFrente = Vector3.Slerp(haciaFig, haciaCam.normalized, 0.50f).normalized;
            }

            Quaternion rotMundo = Quaternion.LookRotation(dirFrente, Vector3.up);
            rotAsomadoLocal = Quaternion.Inverse(padre.rotation) * rotMundo;
        }

        static Transform BuscarHuecoVendedor(Transform raiz)
        {
            if (!raiz) return null;
            Transform directo = raiz.Find("HuecoVendedor");
            if (directo) return directo;
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t && string.Equals(t.name, "HuecoVendedor", System.StringComparison.Ordinal))
                    return t;
            return null;
        }

        bool EstaBloqueadoFisicamente(Vector3 posMundo)
        {
            int hits = Physics.OverlapCapsuleNonAlloc(
                posMundo + Vector3.up * 0.35f,
                posMundo + Vector3.up * 1.55f,
                0.28f,
                bufferSolape,
                OclusionCamara.MascaraPorDefecto,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits; i++)
            {
                Collider col = bufferSolape[i];
                if (!col) continue;
                if (col.transform.IsChildOf(transform)) continue;
                if (transform.parent && col.transform.IsChildOf(transform.parent)) continue;
                return true;
            }
            return false;
        }

        float EvaluarVisibilidadPorRayos(Camera cam, Vector3 piesMundo, Vector3 posPista, out bool manoSenalVisible)
        {
            Vector3 camPos = cam.transform.position;
            Vector3 dirPista = posPista - (piesMundo + Vector3.up * 1.35f);
            dirPista.y = 0f;
            if (dirPista.sqrMagnitude > 0.001f) dirPista.Normalize();
            else dirPista = cam.transform.right;

            Vector3 derCam = cam.transform.right;
            bufferMuestras[0] = piesMundo + Vector3.up * 1.62f;                                  // cabeza centro
            bufferMuestras[1] = piesMundo + Vector3.up * 1.56f + derCam * 0.10f;                 // cabeza lado
            bufferMuestras[2] = piesMundo + Vector3.up * 1.56f - derCam * 0.10f;                 // cabeza otro lado
            bufferMuestras[3] = piesMundo + Vector3.up * 1.24f;                                  // pecho centro
            bufferMuestras[4] = piesMundo + Vector3.up * 1.24f + derCam * 0.16f;                 // hombro D
            bufferMuestras[5] = piesMundo + Vector3.up * 1.24f - derCam * 0.16f;                 // hombro I
            bufferMuestras[6] = piesMundo + Vector3.up * 0.98f;                                  // cintura
            bufferMuestras[7] = piesMundo + Vector3.up * 0.72f;                                  // cadera (detecta pilas de cajas bajas)
            bufferMuestras[8] = piesMundo + Vector3.up * 0.46f;                                  // rodillas
            bufferMuestras[9] = piesMundo + Vector3.up * 1.36f + dirPista * 0.54f;               // mano señalando
            bufferMuestras[10] = piesMundo + Vector3.up * 1.56f - derCam * 0.30f;                // mano negando alta

            int visibles = 0;
            manoSenalVisible = true;
            for (int i = 0; i < bufferMuestras.Length; i++)
            {
                bool bloqueado = EstaRayoBloqueado(camPos, bufferMuestras[i]);
                if (!bloqueado)
                    visibles++;
                else if (i == 9)
                    manoSenalVisible = false;
            }
            return (float)visibles / bufferMuestras.Length;
        }

        bool EstaRayoBloqueado(Vector3 origen, Vector3 destino)
        {
            Vector3 delta = destino - origen;
            float dist = delta.magnitude;
            if (dist < 0.20f) return false;
            Vector3 dir = delta / dist;
            float maxDist = dist - 0.16f;

            // Comprueba tanto el rayo fino como un margen lateral de 14 cm sin alocar arrays por rayo.
            int numHits = Physics.SphereCastNonAlloc(origen, 0.14f, dir, bufferSphereCast, maxDist, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < numHits; i++)
            {
                Collider col = bufferSphereCast[i].collider;
                if (!col) continue;
                if (col.transform.IsChildOf(transform)) continue;
                if (transform.parent && col.transform.IsChildOf(transform.parent)) continue;
                if (bufferSphereCast[i].distance < 0.15f) continue;
                if (EsObstaculoApartadoCacheado(col)) continue;
                return true;
            }
            return TapadoPorCaminoDeTinta(origen, destino);
        }

        bool EsObstaculoApartadoCacheado(Collider col)
        {
            if (!col) return true;
            if (cacheObstaculoApartado.TryGetValue(col, out bool apartado))
                return apartado;
            apartado = EsObstaculoVisualmenteApartado(col);
            cacheObstaculoApartado[col] = apartado;
            return apartado;
        }

        /// <summary>Las vetas de los caminos de tinta no tienen colisionador, pero tapan igual que la columna que recorren.</summary>
        internal static bool TapadoPorCaminoDeTinta(Vector3 origen, Vector3 destino)
        {
            Vector2 a = new(origen.x, origen.z);
            Vector2 ab = new Vector2(destino.x, destino.z) - a;
            float largo2 = ab.sqrMagnitude;
            if (largo2 < 0.01f) return false;
            IReadOnlyList<CaminoDeTinta> caminos = CaminoDeTinta.Activos;
            for (int c = 0; c < caminos.Count; c++)
            {
                CaminoDeTinta camino = caminos[c];
                if (!camino || camino.Puntos == null) continue;
                float radio = camino.Ancho * 0.56f + 0.08f;
                for (int i = 1; i < camino.Puntos.Count; i++)
                {
                    if (!camino.Puntos[i - 1] || !camino.Puntos[i]) continue;
                    Vector3 p = camino.Puntos[i - 1].position;
                    Vector3 q = camino.Puntos[i].position;
                    if (Mathf.Abs(q.y - p.y) < 0.6f) continue; // solo los tramos que suben
                    float t = Vector2.Dot(new Vector2(p.x, p.z) - a, ab) / largo2;
                    if (t <= 0.02f || t >= 0.98f) continue;
                    if ((a + ab * t - new Vector2(p.x, p.z)).magnitude > radio) continue;
                    float y = Mathf.Lerp(origen.y, destino.y, t);
                    if (y >= Mathf.Min(p.y, q.y) && y <= Mathf.Max(p.y, q.y)) return true;
                }
            }
            return false;
        }

        public static bool EsObstaculoVisualmenteApartado(Collider col)
        {
            if (!col) return true;
            BufferRenderersStatic.Clear();
            col.GetComponentsInChildren(true, BufferRenderersStatic);
            if (BufferRenderersStatic.Count == 0 && col.transform.parent)
                col.transform.parent.GetComponentsInChildren(true, BufferRenderersStatic);
            if (BufferRenderersStatic.Count == 0) return false;
            for (int i = 0; i < BufferRenderersStatic.Count; i++)
            {
                Renderer r = BufferRenderersStatic[i];
                if (r && r.enabled && r.gameObject.activeInHierarchy &&
                    r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)
                    return false;
            }
            return true;
        }

        void LateUpdate()
        {
            AsegurarInicializado();
            if (estado == EstadoRespuestaVendedor.Reposo || esqueleto == null)
            {
                anguloCabezaAplicado = 0f;
                return;
            }

            float dt = pausado ? 0f : Mathf.Min(Time.deltaTime, 0.1f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (!pausado)
                tiempoEnEstado += dt;

            if (estado == EstadoRespuestaVendedor.NegandoYSenalando)
            {
                if (tiempoEnEstado >= duracionNegacionTotal)
                {
                    if (reducir)
                    {
                        DetenerInmediato();
                    }
                    else
                    {
                        estado = EstadoRespuestaVendedor.Volviendo;
                        tiempoEnEstado = 0f;
                        posInicioVueltaLocal = transform.localPosition;
                        rotInicioVueltaLocal = transform.localRotation;
                        if (murmullo) murmullo.FijarHablando(false);
                    }
                    return;
                }

                if (murmullo)
                    murmullo.FijarHablando(!pausado && tiempoEnEstado < duracionNegacionTotal - 0.15f);

                if (reducir)
                    AplicarNegacionYSenalReducida();
                else
                    AplicarNegacionYSenalViva(dt);
            }
            else if (estado == EstadoRespuestaVendedor.Volviendo)
            {
                float u = Mathf.Clamp01(tiempoEnEstado / DuracionPasoVuelta);
                float suave = Mathf.SmoothStep(0f, 1f, u);
                transform.localPosition = Vector3.Lerp(posInicioVueltaLocal, Vector3.zero, suave);
                transform.localRotation = Quaternion.Slerp(rotInicioVueltaLocal, Quaternion.identity, suave);
                AplicarClaridadDePapel(1f - suave);

                if (u >= 1f)
                    DetenerInmediato();
            }
            else if (estado == EstadoRespuestaVendedor.Celebrando)
            {
                if (tiempoEnEstado >= DuracionCelebracion)
                {
                    DetenerInmediato();
                    return;
                }

                if (reducir)
                    AplicarCelebracionReducida();
                else
                    AplicarCelebracionViva();
            }
        }

        void AplicarNegacionYSenalViva(float dt)
        {
            float paso = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempoEnEstado / DuracionPasoSalida));
            float entrada = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempoEnEstado / DuracionEntrada));
            pesoGlobal = entrada;

            float tNegar = LogicaRespuestaMercado.DuracionFaseNegar;
            float tDescolgar = mostraraDescolgar ? Mathf.Max(tNegar + 0.9f, duracionNegacionTotal - DuracionDescolgar) : duracionNegacionTotal + 1f;

            float objSenal = tiempoEnEstado >= tNegar ? 1f : 0f;
            pesoSenal = Mathf.MoveTowards(pesoSenal, objSenal, (dt > 0f ? dt : 0.016f) * 5.2f);
            float factorDescolgar = tiempoEnEstado >= tDescolgar
                ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((tiempoEnEstado - tDescolgar) / DuracionDescolgar))
                : 0f;

            // Desplaza el cuerpo al hueco despejado del mostrador manteniendo el pecho abierto 3/4 hacia cámara/figura.
            Vector3 posPaso = Vector3.Lerp(Vector3.zero, posAsomadoLocal, paso);
            posPaso.y = Mathf.Sin(paso * Mathf.PI) * 0.045f;
            transform.localPosition = posPaso;

            Vector3 posPista = ObtenerPosicionPistaMundo();
            transform.localRotation = Quaternion.Slerp(Quaternion.identity, rotAsomadoLocal, paso);

            // Aclara en valor de papel (sin luces nuevas ni color) para destacar claramente sobre el fondo del puesto.
            AplicarClaridadDePapel(Mathf.Lerp(0.45f, 1f, paso));

            Vector3 posMiradaFigura = ObtenerPosicionFiguraMundo();
            // Fase 1 mira a la figura; fase 2 mira directamente al oficio señalado (ojo y brazo llegan al mismo sitio).
            Vector3 destinoMirada = Vector3.Lerp(posMiradaFigura, posPista, pesoSenal * 0.94f);
            CalcularYawPitchMirada(destinoMirada, out float yawMirada, out float pitchMirada);

            float envNegar = (1f - pesoSenal) * Mathf.Sin(Mathf.Clamp01(tiempoEnEstado / tNegar) * Mathf.PI);
            float sacudidaYaw = Mathf.Sin(tiempoEnEstado * 13.5f) * 36f * envNegar;
            float cabeceoRoll = Mathf.Sin(tiempoEnEstado * 6.75f) * 12f * envNegar;

            AplicarGiroTorsoYCabeza(
                pitchTorso: Mathf.Lerp(-3f, 8f, pesoSenal) * pesoGlobal,
                yawTorso: Mathf.Clamp(yawMirada * 0.30f, -24f, 24f) * pesoGlobal,
                pitchCabeza: pitchMirada * 0.85f * pesoGlobal,
                yawCabeza: (yawMirada * 0.70f + sacudidaYaw) * pesoGlobal,
                rollCabeza: cabeceoRoll * pesoGlobal);

            anguloCabezaAplicado = (yawMirada * 0.70f + sacudidaYaw) * pesoGlobal;

            if (brazoI && antebrazoI && manoI)
            {
                Vector3 hombroPosI = brazoI.position;
                Vector3 frente = transform.forward;
                Vector3 derecha = transform.right;

                Vector3 dirPistaDesdeCuerpo = (posPista - (pecho ? pecho.position : hombroPosI)).normalized;
                usaBrazoDerechoAlSenalar = brazoD && antebrazoD && manoD &&
                    Vector3.Dot(dirPistaDesdeCuerpo, derecha) > 0.12f;

                // Fase 1: mano izquierda siempre libre, alta y separada fuera de la silueta del torso negando de lado a lado.
                float barridoMano = Mathf.Sin(tiempoEnEstado * 12.2f) * 0.22f * (1f - pesoSenal);
                Vector3 objNegar = hombroPosI + frente * 0.24f - derecha * (0.36f - barridoMano) + Vector3.up * 0.34f;
                float pulsoSenal = Mathf.Sin(Mathf.Max(0f, tiempoEnEstado - tNegar) * 7.5f) * 0.03f * pesoSenal * (1f - factorDescolgar);

                if (usaBrazoDerechoAlSenalar)
                {
                    // Cuando el oficio queda a la derecha del vendedor, baja el brazo izquierdo y señala con el brazo derecho
                    // completamente extendido hacia el oficio (nunca cruza el pecho ni da la espalda a la cámara).
                    Vector3 objReposoI = hombroPosI + frente * 0.14f - derecha * 0.18f - Vector3.up * 0.38f;
                    Vector3 objI = Vector3.Lerp(objNegar, objReposoI, pesoSenal);
                    Vector3 poloI = hombroPosI - derecha * 0.42f + frente * 0.04f - Vector3.up * 0.18f;
                    SolucionadorBrazoIK.Resolver(brazoI, antebrazoI, manoI, objI, poloI, pesoGlobal * Mathf.Lerp(1f, 0.55f, pesoSenal));

                    if (pesoSenal > 0.01f)
                    {
                        Vector3 hombroPosD = brazoD.position;
                        Vector3 dirPistaD = (posPista - hombroPosD).normalized;
                        Vector3 objSenalarD = hombroPosD + dirPistaD * (0.82f + pulsoSenal);
                        if (factorDescolgar > 0.01f)
                        {
                            Vector3 dirLetrero = (puntoLetrero - hombroPosD).normalized;
                            objSenalarD = Vector3.Lerp(objSenalarD, hombroPosD + dirLetrero * 0.56f, factorDescolgar);
                        }
                        Vector3 poloD = hombroPosD + derecha * 0.42f + frente * 0.22f + Vector3.up * 0.08f;
                        SolucionadorBrazoIK.Resolver(brazoD, antebrazoD, manoD, objSenalarD, poloD, pesoGlobal * pesoSenal);
                    }
                }
                else
                {
                    // El oficio queda a la izquierda: el brazo izquierdo pasa de negar alto a extenderse recto hacia PuntoPista.
                    Vector3 dirPistaI = (posPista - hombroPosI).normalized;
                    Vector3 objSenalarI = hombroPosI + dirPistaI * (0.82f + pulsoSenal);
                    Vector3 objetivoMano = Vector3.Lerp(objNegar, objSenalarI, pesoSenal);
                    if (factorDescolgar > 0.01f)
                    {
                        Vector3 dirLetrero = (puntoLetrero - hombroPosI).normalized;
                        objetivoMano = Vector3.Lerp(objetivoMano, hombroPosI + dirLetrero * 0.56f, factorDescolgar);
                    }
                    Vector3 poloI = hombroPosI - derecha * 0.42f + frente * Mathf.Lerp(0.04f, 0.22f, pesoSenal) + Vector3.up * Mathf.Lerp(-0.14f, 0.08f, pesoSenal);
                    SolucionadorBrazoIK.Resolver(brazoI, antebrazoI, manoI, objetivoMano, poloI, pesoGlobal);
                }

                ActualizarMedicionManoYMirada(posPista);
            }
        }

        void AplicarNegacionYSenalReducida()
        {
            bool enSenalar = tiempoEnEstado >= LogicaRespuestaMercado.DuracionFaseReducidaNegar;
            poseReducidaActual = enSenalar ? PoseReducidaVendedor.Senalar : PoseReducidaVendedor.Negar;
            pesoGlobal = 1f;
            pesoSenal = enSenalar ? 1f : 0f;

            transform.localPosition = posAsomadoLocal;
            transform.localRotation = rotAsomadoLocal;
            Vector3 posPista = ObtenerPosicionPistaMundo();
            AplicarClaridadDePapel(1f);

            Vector3 posFig = ObtenerPosicionFiguraMundo();
            Vector3 dirPistaDesdeCuerpo = (posPista - (pecho ? pecho.position : (transform.position + Vector3.up * 1.3f))).normalized;
            usaBrazoDerechoAlSenalar = brazoD && antebrazoD && manoD &&
                Vector3.Dot(dirPistaDesdeCuerpo, transform.right) > 0.12f;

            if (!enSenalar)
            {
                CalcularYawPitchMirada(posFig, out float yawFig, out float pitchFig);
                float yawFijo = Mathf.Clamp(yawFig * 0.65f - 28f, -64f, 64f);
                AplicarGiroTorsoYCabeza(
                    pitchTorso: -3f,
                    yawTorso: Mathf.Clamp(yawFig * 0.28f, -22f, 22f),
                    pitchCabeza: pitchFig * 0.72f,
                    yawCabeza: yawFijo,
                    rollCabeza: -12f);
                anguloCabezaAplicado = yawFijo;

                if (brazoI && antebrazoI && manoI)
                {
                    Vector3 hombroPos = brazoI.position;
                    Vector3 objAlto = hombroPos + transform.forward * 0.24f - transform.right * 0.38f + Vector3.up * 0.34f;
                    Vector3 polo = hombroPos - transform.right * 0.42f + transform.forward * 0.04f - Vector3.up * 0.14f;
                    SolucionadorBrazoIK.Resolver(brazoI, antebrazoI, manoI, objAlto, polo, 1f);
                    ActualizarMedicionManoYMirada(posPista);
                }
            }
            else
            {
                CalcularYawPitchMirada(posPista, out float yawP, out float pitchP);
                AplicarGiroTorsoYCabeza(
                    pitchTorso: 8f,
                    yawTorso: Mathf.Clamp(yawP * 0.30f, -24f, 24f),
                    pitchCabeza: pitchP * 0.85f,
                    yawCabeza: yawP * 0.70f,
                    rollCabeza: 0f);
                anguloCabezaAplicado = yawP * 0.70f;

                if (usaBrazoDerechoAlSenalar)
                {
                    if (brazoI && antebrazoI && manoI)
                    {
                        Vector3 hI = brazoI.position;
                        Vector3 objRep = hI + transform.forward * 0.14f - transform.right * 0.18f - Vector3.up * 0.38f;
                        Vector3 poloI = hI - transform.right * 0.42f - Vector3.up * 0.18f;
                        SolucionadorBrazoIK.Resolver(brazoI, antebrazoI, manoI, objRep, poloI, 0.55f);
                    }
                    Vector3 hD = brazoD.position;
                    Vector3 dirD = (posPista - hD).normalized;
                    Vector3 objD = hD + dirD * 0.82f;
                    Vector3 poloD = hD + transform.right * 0.42f + transform.forward * 0.22f + Vector3.up * 0.08f;
                    SolucionadorBrazoIK.Resolver(brazoD, antebrazoD, manoD, objD, poloD, 1f);
                    ActualizarMedicionManoYMirada(posPista);
                }
                else if (brazoI && antebrazoI && manoI)
                {
                    Vector3 hombroPos = brazoI.position;
                    Vector3 dir = (posPista - hombroPos).normalized;
                    Vector3 obj = hombroPos + dir * 0.82f;
                    Vector3 polo = hombroPos - transform.right * 0.42f + transform.forward * 0.22f + Vector3.up * 0.08f;
                    SolucionadorBrazoIK.Resolver(brazoI, antebrazoI, manoI, obj, polo, 1f);
                    ActualizarMedicionManoYMirada(posPista);
                }
            }
        }

        void AplicarCelebracionViva()
        {
            float entrada = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempoEnEstado / 0.25f));
            float salida = tiempoEnEstado > DuracionCelebracion - 0.55f
                ? 1f - Mathf.SmoothStep(0f, 1f, (tiempoEnEstado - (DuracionCelebracion - 0.55f)) / 0.55f)
                : 1f;
            pesoGlobal = Mathf.Clamp01(entrada * salida);

            Vector3 posFig = ObtenerPosicionFiguraMundo();
            CalcularYawPitchMirada(posFig, out float yaw, out float pitch);
            float asiento = Mathf.Sin(tiempoEnEstado * 6.5f) * 12f * pesoGlobal;

            AplicarGiroTorsoYCabeza(
                pitchTorso: -3f * pesoGlobal,
                yawTorso: yaw * 0.28f * pesoGlobal,
                pitchCabeza: (pitch * 0.6f + asiento) * pesoGlobal,
                yawCabeza: yaw * 0.58f * pesoGlobal,
                rollCabeza: 0f);

            anguloCabezaAplicado = asiento;

            if (brazoI && antebrazoI && manoI)
            {
                Vector3 hombroPos = brazoI.position;
                float alzar = Mathf.Sin(Mathf.Clamp01(tiempoEnEstado / 1.4f) * Mathf.PI) * 0.16f;
                Vector3 obj = hombroPos + transform.forward * 0.42f - transform.right * 0.24f + Vector3.up * (0.06f + alzar);
                Vector3 polo = hombroPos - transform.right * 0.40f - Vector3.up * 0.36f - transform.forward * 0.14f;
                SolucionadorBrazoIK.Resolver(brazoI, antebrazoI, manoI, obj, polo, pesoGlobal * 0.85f);
                ActualizarMedicionManoYMirada(posFig);
            }
        }

        void AplicarCelebracionReducida()
        {
            poseReducidaActual = PoseReducidaVendedor.Celebrar;
            pesoGlobal = 1f;
            Vector3 posFig = ObtenerPosicionFiguraMundo();
            CalcularYawPitchMirada(posFig, out float yaw, out float pitch);
            AplicarGiroTorsoYCabeza(
                pitchTorso: -2f,
                yawTorso: yaw * 0.28f,
                pitchCabeza: pitch * 0.55f + 6f,
                yawCabeza: yaw * 0.55f,
                rollCabeza: 0f);
            anguloCabezaAplicado = 6f;

            if (brazoI && antebrazoI && manoI)
            {
                Vector3 hombroPos = brazoI.position;
                Vector3 obj = hombroPos + transform.forward * 0.42f - transform.right * 0.24f + Vector3.up * 0.10f;
                Vector3 polo = hombroPos - transform.right * 0.40f - Vector3.up * 0.36f - transform.forward * 0.14f;
                SolucionadorBrazoIK.Resolver(brazoI, antebrazoI, manoI, obj, polo, 0.85f);
                ActualizarMedicionManoYMirada(posFig);
            }
        }

        bool claridadInicializada;

        void AplicarClaridadDePapel(float peso)
        {
            float nueva = Mathf.Clamp01(peso);
            if (claridadInicializada && Mathf.Abs(nueva - claridadActual) < 0.002f)
                return;
            claridadInicializada = true;
            claridadActual = nueva;
            bool activar = claridadActual > 0.005f;

            for (int i = 0; i < gruposClaridad.Count; i++)
            {
                GrupoMaterialesRenderer g = gruposClaridad[i];
                if (!g.Renderer) continue;

                if (!activar)
                {
                    if (g.UsandoInstancias)
                    {
                        g.Renderer.sharedMaterials = g.Originales;
                        g.UsandoInstancias = false;
                        gruposClaridad[i] = g;
                    }
                    continue;
                }

                for (int m = 0; m < g.Instancias.Length; m++)
                {
                    if (!g.EsGrisalla[m] || !g.Instancias[m]) continue;
                    float vOrig = g.ValoresOriginales[m];
                    float v = Mathf.Lerp(vOrig, g.ValoresPapel[m], claridadActual);
                    g.Instancias[m].SetFloat(IdValor, v);
                    if (g.Instancias[m].HasProperty(IdResalteTinta))
                        g.Instancias[m].SetFloat(IdResalteTinta, 0.75f * claridadActual);
                    // Levanta a valor de papel de grisalla (RGB neutro = sin color, sin luces) conservando el grano de pincel y la jerarquía tonal.
                    if (g.Instancias[m].HasProperty(IdTinteDirecto))
                    {
                        float tonoNeutro = Mathf.Lerp(0.78f, 0.98f, Mathf.Clamp01(vOrig));
                        float fuerzaPapel = vOrig <= 0.08f ? 0.14f : 0.86f;
                        g.Instancias[m].SetVector(IdTinteDirecto, new Vector4(tonoNeutro, tonoNeutro, tonoNeutro, fuerzaPapel * claridadActual));
                    }
                }

                if (!g.UsandoInstancias)
                {
                    g.Renderer.sharedMaterials = g.Instancias;
                    g.UsandoInstancias = true;
                    gruposClaridad[i] = g;
                }
            }
        }

        void AplicarGiroTorsoYCabeza(float pitchTorso, float yawTorso, float pitchCabeza, float yawCabeza, float rollCabeza)
        {
            AplicarDeltaEnRaiz(pecho, new Vector3(pitchTorso, yawTorso, 0f));
            AplicarDeltaEnRaiz(cuello, new Vector3(pitchCabeza * 0.32f, yawCabeza * 0.32f, rollCabeza * 0.30f));
            AplicarDeltaEnRaiz(cabeza, new Vector3(pitchCabeza * 0.68f, yawCabeza * 0.68f, rollCabeza * 0.70f));
        }

        void AplicarDeltaEnRaiz(Transform hueso, Vector3 eulerEnRaiz)
        {
            if (!hueso || eulerEnRaiz.sqrMagnitude < 1e-5f) return;
            Quaternion rotMundo = transform.rotation * Quaternion.Euler(eulerEnRaiz) * Quaternion.Inverse(transform.rotation);
            hueso.rotation = rotMundo * hueso.rotation;
        }

        void CalcularYawPitchMirada(Vector3 destinoMundo, out float yaw, out float pitch)
        {
            Vector3 origen = cabeza ? cabeza.position : (transform.position + Vector3.up * 1.56f);
            Vector3 delta = destinoMundo - origen;
            if (delta.sqrMagnitude < 0.04f)
            {
                yaw = 0f;
                pitch = 0f;
                return;
            }
            Vector3 loc = transform.InverseTransformDirection(delta.normalized);
            yaw = Mathf.Clamp(Mathf.Atan2(loc.x, Mathf.Max(0.12f, loc.z)) * Mathf.Rad2Deg, -64f, 64f);
            pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(loc.y, -0.7f, 0.7f)) * Mathf.Rad2Deg, -24f, 24f);
        }

        void ActualizarMedicionManoYMirada(Vector3 objetivo)
        {
            bool usarDer = EstaSenalando && usaBrazoDerechoAlSenalar && brazoD && antebrazoD && manoD;
            Transform brazoAct = usarDer ? brazoD : brazoI;
            Transform anteAct = usarDer ? antebrazoD : antebrazoI;
            Transform manoAct = usarDer ? manoD : manoI;

            if (anteAct && manoAct)
            {
                Vector3 ejeBrazo = manoAct.position - anteAct.position;
                Vector3 haciaObj = objetivo - (brazoAct ? brazoAct.position : anteAct.position);
                if (ejeBrazo.sqrMagnitude > 1e-5f)
                {
                    direccionManoIzquierda = ejeBrazo.normalized;
                    if (haciaObj.sqrMagnitude > 1e-5f)
                        anguloAlineacionPunta = Vector3.Angle(direccionManoIzquierda, haciaObj.normalized);
                }
            }

            if (cabeza)
            {
                Vector3 haciaObj = objetivo - cabeza.position;
                if (haciaObj.sqrMagnitude > 0.01f)
                {
                    // Estima el vector frontal del rostro tras los giros aplicados sobre la raíz del vendedor.
                    Vector3 miradaAprox = transform.forward;
                    miradaAprox.y = 0f;
                    Vector3 objXZ = haciaObj;
                    objXZ.y = 0f;
                    if (miradaAprox.sqrMagnitude > 0.001f && objXZ.sqrMagnitude > 0.001f)
                        dotMiradaPista = Vector3.Dot(miradaAprox.normalized, objXZ.normalized);
                }
            }
        }

        readonly Vector3[] bufferPuntosProyeccion = new Vector3[7];

        /// <summary>Proyecta el rectángulo de pantalla del cuerpo y brazo de quien vende (para evitar que el globo lo tape).</summary>
        public bool IntentarProyectarRectEnLienzo(Camera cam, Vector2 tamLienzo, out Rect rect)
        {
            rect = default;
            if (!cam) return false;
            Vector3 pies = transform.position;
            Vector3 cab = cabeza ? cabeza.position + Vector3.up * 0.16f : (pies + Vector3.up * 1.78f);
            Vector3 der = cam.transform.right * 0.30f;

            Vector3[] pts = bufferPuntosProyeccion;
            pts[0] = pies - der;
            pts[1] = pies + der;
            pts[2] = cab - der;
            pts[3] = cab + der;
            pts[4] = manoI ? manoI.position : (pies + Vector3.up * 1.25f);
            pts[5] = manoD ? manoD.position : (pies + Vector3.up * 1.25f);
            pts[6] = pecho ? pecho.position : (pies + Vector3.up * 1.20f);

            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            bool ok = false;
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 vp = cam.WorldToViewportPoint(pts[i]);
                if (vp.z <= 0.1f) continue;
                ok = true;
                float lx = (vp.x - 0.5f) * tamLienzo.x;
                float ly = (vp.y - 0.5f) * tamLienzo.y;
                if (lx < minX) minX = lx;
                if (lx > maxX) maxX = lx;
                if (ly < minY) minY = ly;
                if (ly > maxY) maxY = ly;
            }
            if (!ok) return false;
            rect = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        static bool ProyectarCapsulaEnViewport(Camera cam, Vector3 pies, float altura, float radio, out Rect rectVp)
        {
            rectVp = default;
            Vector3 der = cam.transform.right * radio;
            Vector3[] pts = { pies - der, pies + der, pies + Vector3.up * altura - der, pies + Vector3.up * altura + der };
            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            bool ok = false;
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 vp = cam.WorldToViewportPoint(pts[i]);
                if (vp.z <= 0.1f) continue;
                ok = true;
                if (vp.x < minX) minX = vp.x;
                if (vp.x > maxX) maxX = vp.x;
                if (vp.y < minY) minY = vp.y;
                if (vp.y > maxY) maxY = vp.y;
            }
            if (!ok) return false;
            rectVp = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        static Rect ExpandirRect(Rect r, float m) => Rect.MinMaxRect(r.xMin - m, r.yMin - m, r.xMax + m, r.yMax + m);

        static float AreaSolape(Rect a, Rect b)
        {
            float x = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            if (x <= 0f) return 0f;
            float y = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return y > 0f ? x * y : 0f;
        }

        Vector3 ObtenerPosicionPistaMundo() => puntoPista ? puntoPista.position : puntoPistaRespaldo;

        Vector3 ObtenerPosicionFiguraMundo() => objetivoFigura
            ? objetivoFigura.position + Vector3.up * 1.48f
            : transform.position + transform.forward * 2.5f + Vector3.up * 1.48f;
    }
}
