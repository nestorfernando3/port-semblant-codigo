using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Mercado;
using PortSemblant.Personajes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant
{
    public enum MotivoDeRescate
    {
        Ninguno = 0,
        Agua = 1,
        Vacio = 2,
        AtascoEnAgua = 3,
        Manual = 4,
    }

    /// <summary>
    /// Red general de suelo seguro y rescate para todos los mundos, el Muelle y el Regreso.
    /// Registra el último punto firme (y un historial breve de respaldo) comprobando apoyo,
    /// pendiente casi plana, margen alrededor con varios rayos, ausencia de agua y holgura libre.
    /// Si la figura cae al agua o al vacío (o se pide desde la pausa), se deshace en tinta dejando
    /// una mancha en el agua y vuelve a dibujarse en el último suelo firme sin latigazo de cámara.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class SueloSeguro : MonoBehaviour
    {
        public const float DuracionRescateNormal = 1.12f;
        public const float DuracionDisolucion = 0.22f;
        public const float DuracionRescateReducido = 0.86f;

        const int MaximoHistorial = 8;
        const float RadioMargenSuelo = 0.62f;
        const int CantidadRayosMargen = 8;
        const float MinNormalSuelo = 0.90f;
        const float DesnivelMaximoMargen = 0.28f;
        const float MargenSuperficieAgua = 0.14f;
        const float ProfundidadSumersionSinColision = 0.24f;
        const float ProfundidadEsperaAgua = 3.20f;
        const float AlturaCaidaBajoSuelo = 1.15f;
        const float AlturaCaidaAireSinSuelo = 2.20f;
        const float SegundosAtascoEnAgua = 2.0f;
        const float DistanciaMinimaHistorial = 0.95f;
        const float IntervaloMuestreo = 0.12f;
        const float DuracionManchaAgua = 3.6f;

        static readonly int IdDibujo = Shader.PropertyToID("_Dibujo");
        static readonly float[] RadiosBusquedaCercana = { 0.6f, 1.2f, 1.8f, 2.5f, 3.5f, 5.0f, 7.0f, 10.0f, 14.0f };

        struct ZonaAgua
        {
            public Bounds Limites;
            public float SuperficieY;
            public GameObject Objeto;
            public Collider Colisionador;
        }

        enum FaseRescate
        {
            Inactivo = 0,
            Disolviendo = 1,
            Redibujando = 2,
            FundidoIda = 3,
            FundidoVuelta = 4,
        }

        GestorDeMundo gestor;
        FiguraEterea figura;
        MovimientoFigura movimiento;
        CharacterController controlador;
        CamaraCompuesta camara;
        FundidoDePapel fundido;

        readonly List<ZonaAgua> zonasDeAgua = new(8);
        readonly Dictionary<int, bool> cacheSueloApto = new(64);
        readonly List<Vector3> historial = new(MaximoHistorial);
        readonly RaycastHit[] bufferRayos = new RaycastHit[24];
        readonly Collider[] bufferSolapes = new Collider[24];
        readonly List<Renderer> renderersFigura = new(8);
        readonly List<LineRenderer> cintasFigura = new(6);
        LineRenderer lineaHiloFigura;
        readonly List<Encuadre> bufferEncuadres = new(16);

        MaterialPropertyBlock bloqueDibujo;

        Vector3 entradaMundoActual;
        Vector3 ultimoFirme;
        bool tieneUltimoFirme;
        Vector3 ultimaPosMuestreoFirme;
        bool tienePosMuestreoFirme;
        float yMinimoJugable;
        float relojMuestreo;

        // Estado de detección de caída y atasco en agua.
        float tiempoEnAireSinSuelo;
        float tiempoAtascoEnAgua;
        Vector3 posInicioAtascoAgua;
        bool midiendoAtascoAgua;
        float enfriamientoPostRescate;

        // Estado del rescate en curso.
        FaseRescate fase = FaseRescate.Inactivo;
        MotivoDeRescate motivoActual = MotivoDeRescate.Ninguno;
        MotivoDeRescate ultimoMotivoCompletado = MotivoDeRescate.Ninguno;
        float relojRescate;
        float relojFase;
        float duracionUltimoRescate;
        int rescatesCompletados;
        Vector3 origenRescate;
        Vector3 origenAnclaCamara;
        Vector3 destinoRescate;
        Quaternion rotacionDestinoRescate;
        Transform anclaCamara;
        Transform objetivoCamaraPrevio;
        bool sustituyoObjetivoCamara;
        bool yaTeletransporto;

        // Mancha de tinta sobre la superficie del agua (o del suelo en rescate manual).
        GameObject objetoMancha;
        Mesh mallaMancha;
        MeshRenderer rendererMancha;
        Vector3[] vertsMancha;
        List<Vector4> datosMancha;
        Color[] coloresMancha;
        Vector3 centroMancha;
        float edadMancha;
        bool manchaActiva;
        float radioFinalMancha = 1.45f;

        public event Action<MotivoDeRescate, Vector3, Vector3> AlIniciarRescate;
        public event Action<MotivoDeRescate, Vector3, float> AlCompletarRescate;

        public bool EstaRescatando => fase != FaseRescate.Inactivo;
        public MotivoDeRescate MotivoActual => motivoActual;
        public MotivoDeRescate UltimoMotivoCompletado => ultimoMotivoCompletado;
        public int RescatesCompletados => rescatesCompletados;
        public float DuracionUltimoRescate => duracionUltimoRescate;
        public bool TieneSueloSeguro => tieneUltimoFirme || historial.Count > 0;
        public Vector3 UltimoPuntoSeguro => tieneUltimoFirme ? ultimoFirme : (historial.Count > 0 ? historial[historial.Count - 1] : entradaMundoActual);
        public int CantidadEnHistorial => historial.Count;
        public bool ManchaEnAguaVisible => manchaActiva && objetoMancha && objetoMancha.activeSelf;
        public Vector3 PosicionManchaEnAgua => centroMancha;

        public void Preparar(
            GestorDeMundo g, FiguraEterea fig, MovimientoFigura mov,
            CamaraCompuesta cam, FundidoDePapel fun)
        {
            gestor = g;
            figura = fig ? fig : GetComponent<FiguraEterea>();
            movimiento = mov ? mov : GetComponent<MovimientoFigura>();
            controlador = GetComponent<CharacterController>();
            camara = cam;
            fundido = fun;

            RecogerRenderersDeFigura();
            ActualizarZonasDeAgua();
            if (g && g.MundoActivo)
                NotificarCambioDeMundo(g.MundoActivo.posicionEntrada);
            else
                entradaMundoActual = transform.position;
        }

        void Awake()
        {
            figura = GetComponent<FiguraEterea>();
            movimiento = GetComponent<MovimientoFigura>();
            controlador = GetComponent<CharacterController>();
            bloqueDibujo = new MaterialPropertyBlock();
            RecogerRenderersDeFigura();
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += AlCambiarEscenas;
            SceneManager.sceneUnloaded += AlDescargarEscena;
            ActualizarZonasDeAgua();
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= AlCambiarEscenas;
            SceneManager.sceneUnloaded -= AlDescargarEscena;
            CancelarRescate(limpiarHistorial: false);
        }

        void OnDestroy()
        {
            CancelarRescate(limpiarHistorial: true);
            if (anclaCamara) Destroy(anclaCamara.gameObject);
            if (objetoMancha) Destroy(objetoMancha);
            if (mallaMancha) Destroy(mallaMancha);
        }

        void AlCambiarEscenas(Scene _, LoadSceneMode __) => ActualizarZonasDeAgua();
        void AlDescargarEscena(Scene _) => ActualizarZonasDeAgua();

        public void NotificarCambioDeMundo(Vector3 entradaMundo)
        {
            CancelarRescate(limpiarHistorial: true);
            entradaMundoActual = entradaMundo;
            yMinimoJugable = Mathf.Min(0f, entradaMundo.y);
            ActualizarZonasDeAgua();
        }

        public void NotificarRecolocacion(Vector3 nuevaPosicion)
        {
            tiempoEnAireSinSuelo = 0f;
            tiempoAtascoEnAgua = 0f;
            midiendoAtascoAgua = false;
            enfriamientoPostRescate = 0.20f;
            tienePosMuestreoFirme = false;
            if (EsPuntoFirme(nuevaPosicion, out Vector3 firme))
                RegistrarPuntoFirme(firme, forzarHistorial: true);
        }

        /// <summary>Recarga las zonas de agua de todas las escenas activas.</summary>
        public void ActualizarZonasDeAgua()
        {
            zonasDeAgua.Clear();
            cacheSueloApto.Clear();
            tienePosMuestreoFirme = false;
            Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!EsObjetoDeAgua(r.gameObject, r)) continue;

                Bounds b = r.bounds;
                if (b.size.x < 3f || b.size.z < 3f) continue;
                zonasDeAgua.Add(new ZonaAgua
                {
                    Limites = b,
                    SuperficieY = b.max.y,
                    Objeto = r.gameObject,
                    Colisionador = r.GetComponent<Collider>(),
                });
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0f) return;

            if (manchaActiva)
                ActualizarManchaDeAgua(dt);

            if (MedirAplicacion.EstaActivo) return;
            if (gestor && (!gestor.Listo || gestor.EnTransicionDeMundo)) return;

            bool pausadoPorMarco = EstaPausadoPorMarco();
            if (pausadoPorMarco) return;

            if (EstaRescatando)
            {
                AvanzarRescate(dt);
                return;
            }

            if (camara && camara.EstaEncuadrando) return;

            // Hecha mancha recorre la pared sin suelo debajo: no es una caída.
            if (movimiento && movimiento.EstaEnMancha)
            {
                tiempoEnAireSinSuelo = 0f;
                midiendoAtascoAgua = false;
                return;
            }

            if (enfriamientoPostRescate > 0f)
                enfriamientoPostRescate = Mathf.Max(0f, enfriamientoPostRescate - dt);

            relojMuestreo += dt;
            Vector3 pos = transform.position;

            // 1. Muestreo periódico de suelo seguro.
            if (relojMuestreo >= IntervaloMuestreo || !tieneUltimoFirme)
            {
                relojMuestreo = 0f;
                bool quietaSobreFirme = tieneUltimoFirme
                    && tienePosMuestreoFirme
                    && controlador && controlador.isGrounded
                    && (pos - ultimaPosMuestreoFirme).sqrMagnitude < 0.0004f
                    && !EstaEnAguaConDetalle(pos, out _, out _);
                if (!quietaSobreFirme)
                {
                    if (EstaApoyadaCercaDeSuelo(pos) && EsPuntoFirme(pos, out Vector3 firme))
                    {
                        RegistrarPuntoFirme(firme, forzarHistorial: false);
                        ultimaPosMuestreoFirme = pos;
                        tienePosMuestreoFirme = true;
                    }
                    else
                    {
                        tienePosMuestreoFirme = false;
                    }
                }
            }

            if (enfriamientoPostRescate > 0f) return;

            // 2. Comprobación de rescate automático: agua, vacío o atasco intentando moverse en zona de agua.
            MotivoDeRescate motivo = EvaluarNecesidadDeRescate(pos, dt, out float ySuperficieAgua);
            if (motivo != MotivoDeRescate.Ninguno)
                IniciarRescate(motivo, ySuperficieAgua);
        }

        void LateUpdate()
        {
            if (EstaRescatando && fase == FaseRescate.Disolviendo)
            {
                float u = Mathf.Clamp01(relojFase / DuracionDisolucion);
                float dibujo = Mathf.SmoothStep(1f, 0f, u);
                AplicarOverrideDibujo(dibujo);
            }
        }

        /// <summary>Dispara manualmente el rescate a suelo firme (botón de pausa «Volver a suelo firme»).</summary>
        public bool IniciarRescateManual()
        {
            if (gestor && gestor.EnTransicionDeMundo) return false;
            if (gestor && gestor.Menu && gestor.Menu.EnSecuenciaFinal) return false;

            if (EstaRescatando)
                return true;

            movimiento?.AsegurarEnSueloFirme(alOrigen: true);

            if (camara && camara.EstaEncuadrando)
                camara.SalirDeSigno(inmediato: true);

            float yMancha = EstaEnAgua(transform.position, out float yAgua)
                ? yAgua
                : (TryRayoSueloFirme(transform.position, out RaycastHit h) ? h.point.y : transform.position.y);
            IniciarRescate(MotivoDeRescate.Manual, yMancha);
            return true;
        }

        /// <summary>Cancela cualquier rescate en curso y restaura cámara, control y dibujo de la figura.</summary>
        public void CancelarRescate(bool limpiarHistorial)
        {
            if (EstaRescatando)
            {
                bool eraFundido = fase == FaseRescate.FundidoIda || fase == FaseRescate.FundidoVuelta;
                fase = FaseRescate.Inactivo;
                motivoActual = MotivoDeRescate.Ninguno;
                RestaurarCamaraTrasRescate();
                if (eraFundido && fundido) fundido.FijarInmediato(0f);
                if (movimiento)
                {
                    movimiento.SuprimirMovimientoPorRescate = false;
                    movimiento.ReiniciarVelocidadVertical();
                }
                if (figura) figura.CompletarDibujoDeAparicion();
                MostrarCintas(true);
            }

            if (limpiarHistorial)
            {
                historial.Clear();
                tieneUltimoFirme = false;
                tienePosMuestreoFirme = false;
                tiempoEnAireSinSuelo = 0f;
                tiempoAtascoEnAgua = 0f;
                midiendoAtascoAgua = false;
                enfriamientoPostRescate = 0f;
                OcultarManchaDeAgua();
            }
        }

        /// <summary>
        /// Devuelve una posición garantizada sobre suelo firme para guardar en disco.
        /// Nunca devuelve una posición en el aire, en el agua ni durante un rescate.
        /// </summary>
        public Vector3 ObtenerPosicionSeguraParaGuardar(Vector3 respaldoEntrada)
        {
            if (movimiento && movimiento.EstaEnMancha)
                return movimiento.PosicionSeguraParaGuardar;

            if (!EstaRescatando && EstaApoyadaCercaDeSuelo(transform.position) && EsPuntoFirme(transform.position, out Vector3 firmeActual))
                return firmeActual;

            if (TryElegirSueloFirmeDelHistorial(out Vector3 firmeHistorial, permitirCercano: true))
                return firmeHistorial;

            return ResolverPosicionSeguraAlCargar(transform.position, respaldoEntrada, out _);
        }

        /// <summary>
        /// Valida una posición cargada de disco. Si está en agua, dentro de un sólido o sin suelo,
        /// busca el suelo firme más cercano y alcanzable del mismo mundo, o la entrada del mundo.
        /// </summary>
        public Vector3 ResolverPosicionSeguraAlCargar(Vector3 posicionGuardada, Vector3 entradaMundo, out bool fueCorregida)
        {
            entradaMundoActual = entradaMundo;
            yMinimoJugable = Mathf.Min(0f, entradaMundo.y);
            Physics.SyncTransforms();
            ActualizarZonasDeAgua();

            if (EsPuntoFirme(posicionGuardada, out Vector3 firmeExacta) && EsAlcanzableEnMundoActual(firmeExacta))
            {
                fueCorregida = false;
                RegistrarPuntoFirme(firmeExacta, forzarHistorial: true);
                return firmeExacta;
            }

            fueCorregida = true;
            if (TryBuscarSueloFirmeMasCercano(posicionGuardada, entradaMundo, out Vector3 cercana))
            {
                RegistrarPuntoFirme(cercana, forzarHistorial: true);
                return cercana;
            }

            Vector3 entradaSegura = EsPuntoFirme(entradaMundo, out Vector3 firmeEntrada) ? firmeEntrada : entradaMundo;
            RegistrarPuntoFirme(entradaSegura, forzarHistorial: true);
            return entradaSegura;
        }

        /// <summary>Comprueba si un punto es firme: apoyado, casi plano, con margen de varios rayos, fuera del agua y sin solape.</summary>
        public bool EsPuntoFirme(Vector3 punto, out Vector3 puntoAjustado)
        {
            puntoAjustado = punto;
            if (EstaEnAgua(punto, out _)) return false;

            if (!TryRayoSueloFirme(punto, out RaycastHit centro)) return false;
            if (centro.normal.y < MinNormalSuelo) return false;

            Vector3 baseFirme = new(punto.x, centro.point.y + 0.05f, punto.z);
            if (EstaEnAgua(baseFirme, out _) || EstaEnZonaDeAguaPocaProfundidad(baseFirme, out _)) return false;

            // Comprueba margen alrededor con 6 rayos repartidos en círculo para no guardar bordes al vacío.
            for (int i = 0; i < CantidadRayosMargen; i++)
            {
                float ang = i * (Mathf.PI * 2f / CantidadRayosMargen);
                Vector3 muestra = new(
                    punto.x + Mathf.Cos(ang) * RadioMargenSuelo,
                    centro.point.y + 0.05f,
                    punto.z + Mathf.Sin(ang) * RadioMargenSuelo);

                if (!TryRayoSueloFirme(muestra, out RaycastHit borde)) return false;
                if (borde.normal.y < MinNormalSuelo) return false;
                if (Mathf.Abs(borde.point.y - centro.point.y) > DesnivelMaximoMargen) return false;
                if (EstaEnAgua(new Vector3(muestra.x, borde.point.y + 0.05f, muestra.z), out _)) return false;
            }

            // Comprueba que la cápsula de la figura no se superponga con muros, límites ni mobiliario.
            if (TieneSolapeConObstaculo(baseFirme, centro.collider)) return false;

            puntoAjustado = baseFirme;
            return true;
        }

        /// <summary>Indica si un punto está tocando o sumergido en una zona de agua real.</summary>
        public bool EstaEnAgua(Vector3 punto, out float superficieAgua) =>
            EstaEnAguaConDetalle(punto, out superficieAgua, out _);

        bool EstaEnAguaConDetalle(Vector3 punto, out float superficieAgua, out bool aguaConColisionador)
        {
            superficieAgua = float.NegativeInfinity;
            aguaConColisionador = false;
            bool enAgua = false;

            for (int i = 0; i < zonasDeAgua.Count; i++)
            {
                ZonaAgua z = zonasDeAgua[i];
                if (!z.Objeto || !z.Objeto.activeInHierarchy) continue;
                if (punto.x < z.Limites.min.x || punto.x > z.Limites.max.x ||
                    punto.z < z.Limites.min.z || punto.z > z.Limites.max.z)
                    continue;

                if (punto.y <= z.SuperficieY + MargenSuperficieAgua)
                {
                    if (!enAgua || z.SuperficieY > superficieAgua)
                    {
                        superficieAgua = z.SuperficieY;
                        aguaConColisionador = z.Colisionador != null && z.Colisionador.enabled && !z.Colisionador.isTrigger;
                    }
                    enAgua = true;
                }
            }
            return enAgua;
        }

        bool HayAguaCercanaDebajo(Vector3 punto)
        {
            for (int i = 0; i < zonasDeAgua.Count; i++)
            {
                ZonaAgua z = zonasDeAgua[i];
                if (!z.Objeto || !z.Objeto.activeInHierarchy) continue;
                if (punto.x < z.Limites.min.x || punto.x > z.Limites.max.x ||
                    punto.z < z.Limites.min.z || punto.z > z.Limites.max.z)
                    continue;

                if (z.SuperficieY <= punto.y + MargenSuperficieAgua &&
                    z.SuperficieY >= yMinimoJugable - ProfundidadEsperaAgua)
                {
                    return true;
                }
            }
            return false;
        }

        bool EstaEnZonaDeAguaPocaProfundidad(Vector3 punto, out float superficieAgua)
        {
            superficieAgua = float.NegativeInfinity;
            bool cerca = false;
            for (int i = 0; i < zonasDeAgua.Count; i++)
            {
                ZonaAgua z = zonasDeAgua[i];
                if (!z.Objeto || !z.Objeto.activeInHierarchy) continue;
                if (punto.x < z.Limites.min.x || punto.x > z.Limites.max.x ||
                    punto.z < z.Limites.min.z || punto.z > z.Limites.max.z)
                    continue;

                // Solo considera zona de agua si la figura está cerca o por debajo de la lámina (no caminando en tablones altos).
                if (punto.y <= z.SuperficieY + 0.42f)
                {
                    if (!cerca || z.SuperficieY > superficieAgua)
                        superficieAgua = z.SuperficieY;
                    cerca = true;
                }
            }
            return cerca;
        }

        // ---- Evaluación de disparo ----

        MotivoDeRescate EvaluarNecesidadDeRescate(Vector3 pos, float dt, out float ySuperficie)
        {
            ySuperficie = pos.y;

            // 1. Caída directa al agua.
            if (EstaEnAguaConDetalle(pos, out float yAgua, out bool aguaConColisionador))
            {
                // Si está en una pasarela firme por encima de la lámina de agua no dispara rescate.
                bool sobreSueloFirmeAlto = TryRayoSueloFirme(pos, out RaycastHit hSuelo) && hSuelo.point.y > yAgua + 0.16f;
                if (!sobreSueloFirmeAlto)
                {
                    // Si el agua no tiene colisionador, deja hundirse unos centímetros antes de deshacerse en tinta.
                    bool yaSumergida = aguaConColisionador ||
                                       pos.y <= yAgua - ProfundidadSumersionSinColision ||
                                       (controlador && controlador.isGrounded);
                    if (yaSumergida)
                    {
                        ySuperficie = yAgua;
                        return MotivoDeRescate.Agua;
                    }
                    return MotivoDeRescate.Ninguno;
                }
            }

            // 2. Caída por debajo del suelo jugable o caída libre prolongada sin suelo debajo.
            bool enSueloControlador = controlador && controlador.isGrounded;
            bool bajoMinimo = pos.y < yMinimoJugable - AlturaCaidaBajoSuelo;
            bool necesitaRayoDebajo = bajoMinimo || !enSueloControlador;
            if (necesitaRayoDebajo)
            {
                bool tieneSueloDebajo = TryRayoSueloFirmeConDistancia(pos, 2.6f, out RaycastHit hBajo);
                bool esperandoAgua = HayAguaCercanaDebajo(pos);
                if (!esperandoAgua && bajoMinimo &&
                    (!tieneSueloDebajo || hBajo.point.y < yMinimoJugable - AlturaCaidaBajoSuelo))
                {
                    ySuperficie = pos.y;
                    return MotivoDeRescate.Vacio;
                }

                bool enAire = controlador ? !enSueloControlador : !tieneSueloDebajo;
                if (!esperandoAgua && enAire && !tieneSueloDebajo)
                {
                    tiempoEnAireSinSuelo += dt;
                    float refY = tieneUltimoFirme ? ultimoFirme.y : entradaMundoActual.y;
                    if (pos.y < refY - AlturaCaidaAireSinSuelo || tiempoEnAireSinSuelo >= 0.72f)
                    {
                        ySuperficie = pos.y;
                        return MotivoDeRescate.Vacio;
                    }
                }
                else if (!esperandoAgua)
                {
                    tiempoEnAireSinSuelo = 0f;
                }
            }
            else if (tiempoEnAireSinSuelo > 0f && !HayAguaCercanaDebajo(pos))
            {
                tiempoEnAireSinSuelo = 0f;
            }

            // 3. Intentar moverse sin avanzar dentro de una zona de agua (nunca en tierra firme contra una pared).
            bool intentandoMover = movimiento && movimiento.EntradaActual.sqrMagnitude > 0.12f;
            if (intentandoMover && EstaEnZonaDeAguaPocaProfundidad(pos, out float yZonaAgua))
            {
                if (!midiendoAtascoAgua)
                {
                    midiendoAtascoAgua = true;
                    posInicioAtascoAgua = pos;
                    tiempoAtascoEnAgua = 0f;
                }
                else
                {
                    Vector2 deltaHoriz = new(pos.x - posInicioAtascoAgua.x, pos.z - posInicioAtascoAgua.z);
                    if (deltaHoriz.magnitude >= 0.30f)
                    {
                        posInicioAtascoAgua = pos;
                        tiempoAtascoEnAgua = 0f;
                    }
                    else
                    {
                        tiempoAtascoEnAgua += dt;
                        if (tiempoAtascoEnAgua >= SegundosAtascoEnAgua)
                        {
                            ySuperficie = yZonaAgua;
                            return MotivoDeRescate.AtascoEnAgua;
                        }
                    }
                }
            }
            else
            {
                midiendoAtascoAgua = false;
                tiempoAtascoEnAgua = 0f;
            }

            return MotivoDeRescate.Ninguno;
        }

        // ---- Secuencia natural de rescate ----

        void IniciarRescate(MotivoDeRescate motivo, float ySuperficieMancha)
        {
            motivoActual = motivo;
            origenRescate = transform.position;
            relojRescate = 0f;
            relojFase = 0f;
            yaTeletransporto = false;
            tiempoEnAireSinSuelo = 0f;
            tiempoAtascoEnAgua = 0f;
            midiendoAtascoAgua = false;

            destinoRescate = ElegirDestinoDeRescate(motivo);
            Vector3 haciaSuelo = destinoRescate - origenRescate;
            haciaSuelo.y = 0f;
            rotacionDestinoRescate = haciaSuelo.sqrMagnitude > 0.04f
                ? Quaternion.LookRotation(haciaSuelo.normalized, Vector3.up)
                : transform.rotation;

            if (movimiento)
            {
                movimiento.SuprimirMovimientoPorRescate = true;
                movimiento.ReiniciarVelocidadVertical();
            }

            bool enAgua = motivo == MotivoDeRescate.Agua || motivo == MotivoDeRescate.AtascoEnAgua ||
                          EstaEnAgua(origenRescate, out _);
            bool tieneSuperficieMancha = enAgua;
            float yMancha = ySuperficieMancha;
            if (!enAgua && TryRayoSueloFirme(origenRescate, out RaycastHit hMancha))
            {
                yMancha = hMancha.point.y;
                tieneSuperficieMancha = true;
            }
            if (tieneSuperficieMancha)
            {
                Vector3 centro = new(origenRescate.x, yMancha + 0.03f, origenRescate.z);
                if (enAgua)
                {
                    Vector3 desdeSuelo = origenRescate - destinoRescate;
                    desdeSuelo.y = 0f;
                    if (desdeSuelo.sqrMagnitude > 0.04f)
                        centro += desdeSuelo.normalized * 0.45f;
                }
                ActivarManchaEnAgua(centro, enAgua);
            }
            else
                OcultarManchaDeAgua();

            AlIniciarRescate?.Invoke(motivo, origenRescate, destinoRescate);

            if (OpcionesDelJuego.ReducirMovimiento)
            {
                fase = FaseRescate.FundidoIda;
                if (!fundido) fundido = FundidoDePapel.Asegurar(gestor ? gestor.transform : null);
                return;
            }

            // Modo normal: deshacerse en tinta con unas gotas y deslizar la cámara sin latigazo.
            fase = FaseRescate.Disolviendo;
            PrepararAnclaCamara();
            if (figura && figura.CuerpoDeTinta)
            {
                Vector3 centroSalpicadura = new(origenRescate.x, Mathf.Max(origenRescate.y + 0.45f, yMancha + 0.25f), origenRescate.z);
                figura.CuerpoDeTinta.SalpicarGesto(centroSalpicadura, Vector3.up, 2.5f, 5);
            }
        }

        void AvanzarRescate(float dt)
        {
            relojRescate += dt;
            relojFase += dt;

            if (fase == FaseRescate.FundidoIda || fase == FaseRescate.FundidoVuelta)
            {
                AvanzarRescateReducido(dt);
                return;
            }

            float uCam = Mathf.Clamp01(relojRescate / (DuracionRescateNormal * 0.88f));
            if (anclaCamara)
                anclaCamara.position = Vector3.Lerp(origenAnclaCamara, destinoRescate, Mathf.SmoothStep(0f, 1f, uCam));

            if (fase == FaseRescate.Disolviendo)
            {
                float u = Mathf.Clamp01(relojFase / DuracionDisolucion);
                // Detiene cualquier caída adicional y hunde suavemente los últimos centímetros en la tinta.
                Vector3 posDis = origenRescate + Vector3.down * (0.24f * u);
                ColocarTransformDirecto(posDis, transform.rotation);
                if (u >= 0.72f) MostrarCintas(false);

                if (relojFase >= DuracionDisolucion)
                {
                    TeletransportarADestinoYRedibujar(inmediato: false);
                    fase = FaseRescate.Redibujando;
                    relojFase = 0f;
                }
                return;
            }

            if (fase == FaseRescate.Redibujando)
            {
                if (relojRescate >= DuracionRescateNormal)
                    CompletarRescate();
            }
        }

        void AvanzarRescateReducido(float dt)
        {
            const float durIda = 0.38f;
            const float durVuelta = 0.48f;

            if (fase == FaseRescate.FundidoIda)
            {
                float u = Mathf.Clamp01(relojFase / durIda);
                if (fundido) fundido.FijarInmediato(Mathf.SmoothStep(0f, 0.94f, u));
                if (relojFase >= durIda)
                {
                    TeletransportarADestinoYRedibujar(inmediato: true);
                    if (camara) camara.Actualizar(0f, inmediato: true);
                    fase = FaseRescate.FundidoVuelta;
                    relojFase = 0f;
                }
                return;
            }

            float v = Mathf.Clamp01(relojFase / durVuelta);
            if (fundido) fundido.FijarInmediato(Mathf.SmoothStep(0.94f, 0f, v));
            if (relojFase >= durVuelta)
            {
                if (fundido) fundido.FijarInmediato(0f);
                CompletarRescate();
            }
        }

        void TeletransportarADestinoYRedibujar(bool inmediato)
        {
            if (yaTeletransporto) return;
            yaTeletransporto = true;

            ColocarTransformDirecto(destinoRescate, rotacionDestinoRescate);
            if (movimiento) movimiento.ReiniciarVelocidadVertical();

            if (figura)
            {
                if (figura.CuerpoDeTinta) figura.CuerpoDeTinta.Recolocar(limpiarMarcas: false);
                HiloDeTinta hilo = figura.GetComponentInChildren<HiloDeTinta>();
                if (hilo)
                {
                    hilo.Reiniciar();
                    hilo.Simular(18);
                }

                MostrarCintas(true);
                figura.IniciarDibujoDeAparicion();
                if (inmediato) figura.CompletarDibujoDeAparicion();
            }

            if (gestor && gestor.HoraDelDia)
                gestor.HoraDelDia.AplicarParaZ(destinoRescate.z);
        }

        void CompletarRescate()
        {
            MotivoDeRescate motivoHecho = motivoActual;
            duracionUltimoRescate = relojRescate;
            ultimoMotivoCompletado = motivoHecho;
            rescatesCompletados++;
            fase = FaseRescate.Inactivo;
            motivoActual = MotivoDeRescate.Ninguno;
            enfriamientoPostRescate = 0.35f;

            RestaurarCamaraTrasRescate();
            if (movimiento)
            {
                movimiento.SuprimirMovimientoPorRescate = false;
                movimiento.ReiniciarVelocidadVertical();
            }
            MostrarCintas(true);

            RegistrarPuntoFirme(destinoRescate, forzarHistorial: false);
            AlCompletarRescate?.Invoke(motivoHecho, destinoRescate, duracionUltimoRescate);
        }

        void PrepararAnclaCamara()
        {
            if (!camara) camara = FindAnyObjectByType<CamaraCompuesta>();
            if (!camara) return;

            if (!anclaCamara)
            {
                var go = new GameObject("AnclaCamaraRescate");
                anclaCamara = go.transform;
            }
            // Parte desde la posición real de caída y remonta suavemente hacia el suelo seguro sin salto inicial.
            origenAnclaCamara = origenRescate;
            anclaCamara.SetPositionAndRotation(origenAnclaCamara, transform.rotation);
            objetivoCamaraPrevio = camara.Objetivo;
            camara.Objetivo = anclaCamara;
            sustituyoObjetivoCamara = true;
        }

        void RestaurarCamaraTrasRescate()
        {
            if (sustituyoObjetivoCamara && camara)
                camara.Objetivo = objetivoCamaraPrevio ? objetivoCamaraPrevio : transform;
            sustituyoObjetivoCamara = false;
            objetivoCamaraPrevio = null;
        }

        Vector3 ElegirDestinoDeRescate(MotivoDeRescate motivo)
        {
            bool evitarMismoPunto = motivo == MotivoDeRescate.Manual && EsPuntoFirme(transform.position, out _);
            if (TryElegirSueloFirmeDelHistorial(out Vector3 delHistorial, permitirCercano: !evitarMismoPunto))
            {
                // Si cayó al agua o al vacío y el último punto estaba muy pegado al borde, retrocede un paso a uno más holgado.
                if (motivo is MotivoDeRescate.Agua or MotivoDeRescate.Vacio or MotivoDeRescate.AtascoEnAgua &&
                    DistanciaXZ(delHistorial, origenRescate) < 1.05f)
                {
                    for (int i = historial.Count - 1; i >= 0; i--)
                    {
                        float d = DistanciaXZ(historial[i], origenRescate);
                        if (d >= 1.05f && d <= 3.6f && EsPuntoFirme(historial[i], out Vector3 masHolgado))
                            return masHolgado;
                    }
                }
                return delHistorial;
            }

            if (TryBuscarSueloFirmeMasCercano(transform.position, entradaMundoActual, out Vector3 cercano))
                return cercano;

            if (EsPuntoFirme(entradaMundoActual, out Vector3 firmeEntrada))
                return firmeEntrada;

            return entradaMundoActual;
        }

        bool TryElegirSueloFirmeDelHistorial(out Vector3 punto, bool permitirCercano)
        {
            punto = Vector3.zero;
            if (tieneUltimoFirme &&
                (permitirCercano || DistanciaXZ(ultimoFirme, transform.position) >= 0.45f) &&
                EsPuntoFirme(ultimoFirme, out Vector3 firmeReciente))
            {
                punto = firmeReciente;
                return true;
            }

            for (int i = historial.Count - 1; i >= 0; i--)
            {
                Vector3 cand = historial[i];
                if (!permitirCercano && DistanciaXZ(cand, transform.position) < 0.45f) continue;
                if (EsPuntoFirme(cand, out Vector3 firme))
                {
                    punto = firme;
                    return true;
                }
            }

            if (!permitirCercano && tieneUltimoFirme && EsPuntoFirme(ultimoFirme, out Vector3 mismo))
            {
                punto = mismo;
                return true;
            }
            return false;
        }

        void RegistrarPuntoFirme(Vector3 firme, bool forzarHistorial)
        {
            ultimoFirme = firme;
            tieneUltimoFirme = true;
            if (firme.y < yMinimoJugable) yMinimoJugable = firme.y;

            if (forzarHistorial || historial.Count == 0 || DistanciaXZ(historial[historial.Count - 1], firme) >= DistanciaMinimaHistorial)
            {
                if (historial.Count >= MaximoHistorial)
                    historial.RemoveAt(0);
                historial.Add(firme);
            }
        }

        // ---- Búsqueda del suelo firme más cercano y alcanzable ----

        bool TryBuscarSueloFirmeMasCercano(Vector3 origen, Vector3 entradaMundo, out Vector3 mejor)
        {
            mejor = entradaMundo;
            float mejorDistSq = float.PositiveInfinity;
            bool hallado = false;

            float[] alturasPrueba =
            {
                Mathf.Max(origen.y + 3.0f, entradaMundo.y + 3.0f),
                Mathf.Max(origen.y + 12.0f, entradaMundo.y + 12.0f),
            };

            // Primero comprueba exactamente en vertical sobre el punto (por si quedó bajo tablones).
            EvaluarColumnaCandidata(origen.x, origen.z, origen, alturasPrueba, ref mejor, ref mejorDistSq, ref hallado);

            for (int r = 0; r < RadiosBusquedaCercana.Length; r++)
            {
                float radio = RadiosBusquedaCercana[r];
                if (hallado && radio * radio > mejorDistSq + 1.5f) break;

                const int sectores = 16;
                for (int s = 0; s < sectores; s++)
                {
                    float ang = s * (Mathf.PI * 2f / sectores);
                    float cx = origen.x + Mathf.Cos(ang) * radio;
                    float cz = origen.z + Mathf.Sin(ang) * radio;
                    EvaluarColumnaCandidata(cx, cz, origen, alturasPrueba, ref mejor, ref mejorDistSq, ref hallado);
                }
            }

            return hallado;
        }

        void EvaluarColumnaCandidata(
            float cx, float cz, Vector3 origen, float[] alturasPrueba,
            ref Vector3 mejor, ref float mejorDistSq, ref bool hallado)
        {
            for (int a = 0; a < alturasPrueba.Length; a++)
            {
                int n = Physics.RaycastNonAlloc(
                    new Vector3(cx, alturasPrueba[a], cz),
                    Vector3.down,
                    bufferRayos,
                    22f,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                for (int i = 0; i < n; i++)
                {
                    RaycastHit h = bufferRayos[i];
                    if (!EsColisionadorDeSueloApto(h.collider)) continue;
                    if (h.normal.y < MinNormalSuelo) continue;

                    Vector3 cand = new(cx, h.point.y + 0.05f, cz);
                    float dx = cand.x - origen.x;
                    float dz = cand.z - origen.z;
                    float dy = (cand.y - origen.y) * 0.45f;
                    float distSq = dx * dx + dz * dz + dy * dy;
                    if (distSq >= mejorDistSq) continue;

                    if (!EsPuntoFirme(cand, out Vector3 firme)) continue;
                    if (!EsAlcanzableEnMundoActual(firme)) continue;

                    mejor = firme;
                    mejorDistSq = distSq;
                    hallado = true;
                }
            }
        }

        /// <summary>
        /// Verifica que el punto esté en el lado jugable del mundo (sin muros de límite ni puertas cerradas
        /// separándolo de la entrada o de algún encuadre accesible del mismo mundo).
        /// </summary>
        bool EsAlcanzableEnMundoActual(Vector3 punto)
        {
            if (TieneLineaSinLimites(punto, entradaMundoActual))
                return true;

            Encuadre.Recoger(bufferEncuadres);
            for (int i = 0; i < bufferEncuadres.Count; i++)
            {
                Encuadre e = bufferEncuadres[i];
                if (!e) continue;
                Vector3 ancla = e.AnclaMundo;
                if (Mathf.Abs(ancla.y - punto.y) > 2.2f) continue;
                if (EstaDetrasDeBloqueoCerrado(ancla)) continue;
                if (TieneLineaSinLimites(punto, ancla))
                    return true;
            }
            return false;
        }

        bool EstaDetrasDeBloqueoCerrado(Vector3 ancla)
        {
            Vector3 a = entradaMundoActual + Vector3.up * 1.1f;
            Vector3 b = ancla + Vector3.up * 1.1f;
            Vector3 diff = b - a;
            float dist = diff.magnitude;
            if (dist < 0.05f) return false;

            int n = Physics.RaycastNonAlloc(a, diff / dist, bufferRayos, dist, 1 << OclusionCamara.CapaIgnorarRayos, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider col = bufferRayos[i].collider;
                if (!col || !col.enabled || col.isTrigger) continue;
                if (col.name.IndexOf("Bloqueo", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        bool TieneLineaSinLimites(Vector3 desde, Vector3 hasta)
        {
            Vector3 a = desde + Vector3.up * 1.0f;
            Vector3 b = hasta + Vector3.up * 1.0f;
            Vector3 diff = b - a;
            float dist = diff.magnitude;
            if (dist < 0.05f) return true;

            int n = Physics.RaycastNonAlloc(a, diff / dist, bufferRayos, dist, 1 << OclusionCamara.CapaIgnorarRayos, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider col = bufferRayos[i].collider;
                if (!col || !col.enabled || col.isTrigger) continue;
                if (EsLimiteOBloqueo(col)) return false;
            }
            return true;
        }

        // ---- Física de suelo y solape ----

        bool EstaApoyadaCercaDeSuelo(Vector3 pos)
        {
            if (controlador && controlador.isGrounded) return true;
            return TryRayoSueloFirme(pos, out RaycastHit h) && Mathf.Abs(pos.y - h.point.y) <= 0.24f;
        }

        bool TryRayoSueloFirme(Vector3 punto, out RaycastHit mejor) =>
            TryRayoSueloFirmeConDistancia(punto, 1.35f, out mejor);

        bool TryRayoSueloFirmeConDistancia(Vector3 punto, float distanciaMax, out RaycastHit mejor)
        {
            mejor = default;
            int n = Physics.RaycastNonAlloc(
                punto + Vector3.up * 0.65f,
                Vector3.down,
                bufferRayos,
                distanciaMax,
                ~0,
                QueryTriggerInteraction.Ignore);

            float menorDist = float.MaxValue;
            bool encontrado = false;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = bufferRayos[i];
                if (!h.collider || h.collider.isTrigger) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (!EsColisionadorDeSueloApto(h.collider)) continue;
                if (h.normal.y < 0.55f) continue;
                if (h.distance < menorDist)
                {
                    menorDist = h.distance;
                    mejor = h;
                    encontrado = true;
                }
            }
            return encontrado;
        }

        bool TieneSolapeConObstaculo(Vector3 baseFirme, Collider sueloIgnorado)
        {
            float radio = controlador ? controlador.radius : 0.28f;
            float alto = controlador ? controlador.height : 1.8f;
            Vector3 p0 = new(baseFirme.x, baseFirme.y + radio + 0.14f, baseFirme.z);
            Vector3 p1 = new(baseFirme.x, baseFirme.y + alto - radio, baseFirme.z);

            int n = Physics.OverlapCapsuleNonAlloc(p0, p1, radio * 0.94f, bufferSolapes, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = bufferSolapes[i];
                if (!c || !c.enabled || c.isTrigger) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (c == sueloIgnorado) continue;
                return true;
            }
            return false;
        }

        bool EsColisionadorDeSueloApto(Collider col)
        {
            if (!col || !col.enabled || col.isTrigger) return false;
            int id = col.GetInstanceID();
            if (cacheSueloApto.TryGetValue(id, out bool aptoCache))
                return aptoCache;

            bool apto = EvaluarColisionadorDeSueloApto(col);
            cacheSueloApto[id] = apto;
            return apto;
        }

        bool EvaluarColisionadorDeSueloApto(Collider col)
        {
            if (col.transform.IsChildOf(transform)) return false;
            if (EsColisionadorDeAgua(col)) return false;
            if (EsLimiteOBloqueo(col)) return false;

            string nombre = col.name;
            if (nombre.StartsWith("Terreno", StringComparison.OrdinalIgnoreCase)) return false;
            if (EsObstaculoNoCaminable(col)) return false;

            Bounds b = col.bounds;
            if (b.size.x < 1.5f || b.size.z < 1.5f) return false;

            if (col.GetComponentInParent<HabitanteEnEscena>() != null) return false;
            if (col.GetComponentInParent<FiguranteConversacion>() != null) return false;
            if (col.GetComponentInParent<CompradorDelMercado>() != null) return false;
            if (col.GetComponentInParent<SiluetaDelMercado>() != null) return false;
            if (col.GetComponentInParent<RecorridoTranseunte>() != null) return false;
            if (col.GetComponentInParent<CosaTirable>() != null) return false;

            return true;
        }

        static bool EsObstaculoNoCaminable(Collider col)
        {
            string n = col.name;
            if (TienePrefijoNoCaminable(n)) return true;
            Transform padre = col.transform.parent;
            if (padre && string.Equals(n, "Cuerpo", StringComparison.OrdinalIgnoreCase) && TienePrefijoNoCaminable(padre.name))
                return true;
            return false;
        }

        static bool TienePrefijoNoCaminable(string n) =>
            n.StartsWith("Muro", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Murete", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Pared", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Techo", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Cubierta", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Toldo", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Fachada", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Caja", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Cajon", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Cajón", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Barril", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Mesa", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Mostrador", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Banco", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Puesto", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Quiosco", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Arco", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Pilar", StringComparison.OrdinalIgnoreCase) ||
            n.StartsWith("Columna", StringComparison.OrdinalIgnoreCase);

        bool EsColisionadorDeAgua(Collider col)
        {
            for (int i = 0; i < zonasDeAgua.Count; i++)
                if (zonasDeAgua[i].Colisionador == col || zonasDeAgua[i].Objeto == col.gameObject)
                    return true;
            Renderer r = col.GetComponent<Renderer>();
            return EsObjetoDeAgua(col.gameObject, r);
        }

        static bool EsObjetoDeAgua(GameObject go, Renderer r)
        {
            if (!go) return false;
            if (r && r.sharedMaterial)
            {
                string matName = r.sharedMaterial.name;
                if (matName.IndexOf("Gris_Mar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    matName.IndexOf("Mar_Balcon", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                if (r.sharedMaterial.shader &&
                    r.sharedMaterial.shader.name.IndexOf("MarBalcon", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            string n = go.name;
            if (string.Equals(n, "Mar", StringComparison.OrdinalIgnoreCase) ||
                n.StartsWith("Mar ", StringComparison.OrdinalIgnoreCase) ||
                n.StartsWith("Mar_", StringComparison.OrdinalIgnoreCase) ||
                n.StartsWith("MarOrilla", StringComparison.OrdinalIgnoreCase) ||
                n.StartsWith("MarHorizonte", StringComparison.OrdinalIgnoreCase) ||
                n.StartsWith("AguaRescate", StringComparison.OrdinalIgnoreCase) ||
                n.StartsWith("Rio", StringComparison.OrdinalIgnoreCase) ||
                n.StartsWith("Río", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return false;
        }

        static bool EsLimiteOBloqueo(Collider col)
        {
            if (!col) return false;
            string n = col.name;
            return n.StartsWith("Límite", StringComparison.OrdinalIgnoreCase) ||
                   n.StartsWith("Limite", StringComparison.OrdinalIgnoreCase) ||
                   n.StartsWith("Bloqueo", StringComparison.OrdinalIgnoreCase) ||
                   n.StartsWith("Cierre", StringComparison.OrdinalIgnoreCase) ||
                   n.StartsWith("Embudo", StringComparison.OrdinalIgnoreCase);
        }

        // ---- Visual de tinta: disolución de figura y mancha en el agua ----

        void RecogerRenderersDeFigura()
        {
            renderersFigura.Clear();
            cintasFigura.Clear();
            lineaHiloFigura = null;
            if (!figura) return;

            foreach (Renderer r in figura.GetComponentsInChildren<Renderer>(true))
            {
                if (!r) continue;
                if (r.GetComponent<MarcasDeTinta>()) continue;
                if (r.GetComponent<HiloDeTinta>())
                {
                    if (r is LineRenderer hiloLr) lineaHiloFigura = hiloLr;
                    continue;
                }
                if (r is LineRenderer lr)
                {
                    if (lr.name.StartsWith("Cinta_", StringComparison.Ordinal))
                        cintasFigura.Add(lr);
                    continue;
                }
                renderersFigura.Add(r);
            }
        }

        void AplicarOverrideDibujo(float progreso)
        {
            bloqueDibujo ??= new MaterialPropertyBlock();
            if (renderersFigura.Count == 0) RecogerRenderersDeFigura();
            for (int i = 0; i < renderersFigura.Count; i++)
            {
                Renderer r = renderersFigura[i];
                if (!r) continue;
                r.GetPropertyBlock(bloqueDibujo);
                bloqueDibujo.SetFloat(IdDibujo, progreso);
                r.SetPropertyBlock(bloqueDibujo);
            }
            if (figura && figura.CuerpoDeTinta)
                figura.CuerpoDeTinta.FijarProgresoDibujo(progreso);
        }

        void MostrarCintas(bool visibles)
        {
            if (cintasFigura.Count == 0) RecogerRenderersDeFigura();
            for (int i = 0; i < cintasFigura.Count; i++)
                if (cintasFigura[i]) cintasFigura[i].enabled = visibles;
            if (lineaHiloFigura) lineaHiloFigura.enabled = visibles;
        }

        void ActivarManchaEnAgua(Vector3 centro, bool enAgua)
        {
            AsegurarObjetoMancha();
            if (!objetoMancha) return;

            centroMancha = centro;
            edadMancha = 0f;
            manchaActiva = true;
            radioFinalMancha = enAgua ? 1.95f : 0.95f;
            objetoMancha.transform.position = centroMancha;
            objetoMancha.SetActive(true);
            ActualizarGeometriaMancha(0.05f);
        }

        void ActualizarManchaDeAgua(float dt)
        {
            edadMancha += dt;
            if (edadMancha >= DuracionManchaAgua)
            {
                OcultarManchaDeAgua();
                return;
            }
            ActualizarGeometriaMancha(edadMancha / DuracionManchaAgua);
        }

        void OcultarManchaDeAgua()
        {
            manchaActiva = false;
            if (objetoMancha) objetoMancha.SetActive(false);
        }

        void AsegurarObjetoMancha()
        {
            if (objetoMancha) return;

            Material matMarcas = null;
            if (figura && figura.CuerpoDeTinta && figura.CuerpoDeTinta.Marcas)
            {
                MeshRenderer mrMarcas = figura.CuerpoDeTinta.Marcas.GetComponent<MeshRenderer>();
                if (mrMarcas) matMarcas = mrMarcas.sharedMaterial;
            }
            if (!matMarcas) return;

            objetoMancha = new GameObject("ManchaDeRescateEnAgua");
            objetoMancha.hideFlags = HideFlags.DontSave;

            // Tres capas superpuestas (halo amplio, cuerpo medio y núcleo sumi) para leerse en color, gris y a 320 px.
            vertsMancha = new Vector3[12];
            var uvs = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f),
            };
            var tris = new[]
            {
                0, 2, 1, 1, 2, 3,
                4, 6, 5, 5, 6, 7,
                8, 10, 9, 9, 10, 11,
            };
            datosMancha = new List<Vector4>(12);
            coloresMancha = new Color[12];
            for (int i = 0; i < 12; i++)
            {
                datosMancha.Add(Vector4.zero);
                coloresMancha[i] = Color.clear;
            }

            mallaMancha = new Mesh
            {
                name = "MallaManchaRescate",
                hideFlags = HideFlags.HideAndDontSave,
                vertices = vertsMancha,
                uv = uvs,
                triangles = tris,
                colors = coloresMancha,
            };
            mallaMancha.MarkDynamic();
            mallaMancha.SetUVs(1, datosMancha);
            mallaMancha.bounds = new Bounds(Vector3.zero, new Vector3(4f, 0.4f, 4f));

            objetoMancha.AddComponent<MeshFilter>().sharedMesh = mallaMancha;
            rendererMancha = objetoMancha.AddComponent<MeshRenderer>();
            rendererMancha.sharedMaterial = matMarcas;
            rendererMancha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendererMancha.receiveShadows = false;
            objetoMancha.SetActive(false);
        }

        void ActualizarGeometriaMancha(float edadNorm)
        {
            if (!mallaMancha) return;

            float expansion = Mathf.SmoothStep(0.32f, 1.0f, Mathf.Clamp01(edadNorm * 4.5f));
            float rExt = radioFinalMancha * expansion;
            float rMed = radioFinalMancha * 0.72f * Mathf.SmoothStep(0.38f, 1.0f, Mathf.Clamp01(edadNorm * 4.0f));
            float rInt = radioFinalMancha * 0.44f * Mathf.SmoothStep(0.45f, 1.0f, Mathf.Clamp01(edadNorm * 3.5f));

            // Capa exterior (halo de tinta que se abre sobre el agua)
            vertsMancha[0] = new Vector3(-rExt, 0f, -rExt);
            vertsMancha[1] = new Vector3(rExt, 0f, -rExt);
            vertsMancha[2] = new Vector3(-rExt, 0f, rExt);
            vertsMancha[3] = new Vector3(rExt, 0f, rExt);

            // Capa intermedia rotada para dar volumen de pincelada húmeda
            float c1 = Mathf.Cos(0.55f) * rMed;
            float s1 = Mathf.Sin(0.55f) * rMed;
            vertsMancha[4] = new Vector3(-c1 + s1, 0.006f, -s1 - c1);
            vertsMancha[5] = new Vector3(c1 + s1, 0.006f, s1 - c1);
            vertsMancha[6] = new Vector3(-c1 - s1, 0.006f, -s1 + c1);
            vertsMancha[7] = new Vector3(c1 - s1, 0.006f, s1 + c1);

            // Núcleo denso de tinta sumi
            float c2 = Mathf.Cos(1.18f) * rInt;
            float s2 = Mathf.Sin(1.18f) * rInt;
            vertsMancha[8] = new Vector3(-c2 + s2, 0.012f, -s2 - c2);
            vertsMancha[9] = new Vector3(c2 + s2, 0.012f, s2 - c2);
            vertsMancha[10] = new Vector3(-c2 - s2, 0.012f, -s2 + c2);
            vertsMancha[11] = new Vector3(c2 - s2, 0.012f, s2 + c2);

            float edadShader = Mathf.Clamp01(edadNorm);
            // Núcleo de tinta sumi oscura (alto contraste también en escala de grises y a 320 px)
            // con un matiz leve del pigmento de la figura solo en el borde exterior.
            Color tinte = figura && figura.TieneMancha ? figura.PigmentoMancha.linear : Color.clear;
            float fuerzaHalo = figura && figura.TieneMancha ? 0.14f : 0f;
            var colExt = new Color(tinte.r, tinte.g, tinte.b, fuerzaHalo);
            var colSumi = new Color(0f, 0f, 0f, 0f);

            var dExt = new Vector4(0.5f, 1.0f, edadShader, 7.31f);
            var dMed = new Vector4(0.5f, 1.0f, Mathf.Clamp01(edadShader * 0.90f), 19.47f);
            var dInt = new Vector4(0.5f, 1.0f, Mathf.Clamp01(edadShader * 0.80f), 31.13f);
            for (int i = 0; i < 4; i++)
            {
                datosMancha[i] = dExt;
                coloresMancha[i] = colExt;
                datosMancha[4 + i] = dMed;
                coloresMancha[4 + i] = colSumi;
                datosMancha[8 + i] = dInt;
                coloresMancha[8 + i] = colSumi;
            }

            mallaMancha.SetVertices(vertsMancha);
            mallaMancha.SetColors(coloresMancha);
            mallaMancha.SetUVs(1, datosMancha);
        }

        // ---- Utilidades ----

        bool EstaPausadoPorMarco()
        {
            if (gestor && gestor.Menu && (gestor.Menu.Abierto || gestor.Menu.EnSecuenciaFinal)) return true;
            if (gestor && gestor.Vinetas && gestor.Vinetas.Activa) return true;
            if (gestor && gestor.CierreDeBarrio && gestor.CierreDeBarrio.Visible) return true;
            return false;
        }

        void ColocarTransformDirecto(Vector3 pos, Quaternion rot)
        {
            bool ccActivo = controlador && controlador.enabled;
            if (ccActivo) controlador.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            if (ccActivo) controlador.enabled = true;
            Physics.SyncTransforms();
        }

        static float DistanciaXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
