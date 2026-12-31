using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Mercado;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Azoteas
{
    /// <summary>
    /// Pasarela de hierro colado bajo la cubierta del Mercado de Hierro:
    /// - Detecta si la figura está arriba y aplica alcance físico 3D honesto a los tirables del Mercado
    ///   (sin crear alcances especiales: los toldos al alcance normal del hilo se sacuden y el dibujo baja
    ///   planeando a la calle; las lonas, cajas, sartenes o toldos lejanos quedan fuera de alcance).
    /// - Anima a la persona que ya conserva el color arriba con gesto tranquilo apoyado en la barandilla
    ///   (contacto real de manos por debajo de 4 cm) y dos frases cortas (<c>mercado.pasarela.0</c> y <c>.1</c>)
    ///   usando <see cref="GloboDeConversacionMercado"/> y <see cref="MurmulloDeVoz"/>.
    /// - Completamente opcional: cero avances, cero salidas, cero plazas de <see cref="ZonaDeColor"/> y cero luces extra.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class PasarelaMercado : MonoBehaviour
    {
        public const string ClaveFrase0 = "mercado.pasarela.0";
        public const string ClaveFrase1 = "mercado.pasarela.1";
        public const float RadioConversacion = 5.4f;
        public const float SegundosDescansoCharla = 20.0f;
        const float DesfasePalma = 0.018f;

        [SerializeField] string idPasarela = "pasarela-mercado";
        [SerializeField] CaminoDeTinta caminoSur;
        [SerializeField] CaminoDeTinta caminoNorte;
        [SerializeField] Transform llegadaAbajoSur;
        [SerializeField] Transform llegadaArribaSur;
        [SerializeField] Transform llegadaAbajoNorte;
        [SerializeField] Transform llegadaArribaNorte;
        [SerializeField] float alturaSuelo = 4.55f;
        [SerializeField] Vector3 centroInteriorLocal = new(-4.04f, 5.95f, 28.0f);
        [SerializeField] Vector3 tamanoInteriorLocal = new(2.10f, 3.20f, 24.4f);
        [SerializeField] Transform personaArriba;
        [SerializeField] Transform contactoManoIzq;
        [SerializeField] Transform contactoManoDer;
        [SerializeField] Transform panoBarandilla;
        [SerializeField] Transform[] puntosObservacion = Array.Empty<Transform>();

        GestorDeMundo gestor;
        JuegoDelMercado mercado;
        CoordinadorAzoteasMercado coordAzoteas;
        CamaraCompuesta camaraCompuesta;
        Camera camaraEscena;
        FiguraEterea figura;
        MovimientoFigura movimiento;

        GloboDeConversacionMercado globo;
        MurmulloDeVoz murmullo;
        Transform anclaGlobo;

        EsqueletoPersonaje esqueleto;
        Transform brazoI, anteI, manoI, brazoD, anteD, manoD, cabezaPersona;
        Quaternion rotBasePano;
        bool esqueletoListo;

        // Restauración exacta de HabilitadaParaTirar al bajar de la pasarela o desactivar.
        readonly Dictionary<CosaTirable, bool> tirablesPausados = new();
        readonly List<CosaTirable> bufferRestaurar = new(32);
        bool conectadoAGestor;

        float tiempo;
        float pesoAtencion;
        bool figuraEnPasarela;
        bool forzadoParaCaptura;
        string claveCaptura = string.Empty;
        Transform miradaCaptura;

        // Máquina sencilla para las dos frases cortas.
        EstadoCharlaAzotea estadoCharla = EstadoCharlaAzotea.Inactiva;
        int indiceFrase;
        float tiempoRestanteFrase;
        float tiempoDescanso;
        float relojHabla;
        int vecesCompletada;

        static readonly string[] ClavesFrases = { ClaveFrase0, ClaveFrase1 };

        public string IdPasarela => idPasarela;
        public CaminoDeTinta CaminoSur => caminoSur;
        public CaminoDeTinta CaminoNorte => caminoNorte;
        public Transform LlegadaAbajoSur => llegadaAbajoSur;
        public Transform LlegadaArribaSur => llegadaArribaSur;
        public Transform LlegadaAbajoNorte => llegadaAbajoNorte;
        public Transform LlegadaArribaNorte => llegadaArribaNorte;
        public float AlturaSuelo => alturaSuelo;
        public Transform PersonaArriba => personaArriba;
        public IReadOnlyList<Transform> PuntosObservacion => puntosObservacion;
        public GloboDeConversacionMercado Globo => globo;
        public bool FiguraEnPasarela => figuraEnPasarela;
        public bool FiguraEnPasarelaEnPie => figuraEnPasarela && (!movimiento || !movimiento.EstaEnMancha);
        public EstadoCharlaAzotea EstadoCharla => estadoCharla;
        public bool Hablando => forzadoParaCaptura
            ? !string.IsNullOrEmpty(claveCaptura)
            : estadoCharla == EstadoCharlaAzotea.Hablando;
        public int VecesCharlaCompletada => vecesCompletada;

        public string ClaveFraseActual
        {
            get
            {
                if (forzadoParaCaptura) return claveCaptura;
                if (estadoCharla != EstadoCharlaAzotea.Hablando) return string.Empty;
                return ClavesFrases[Mathf.Clamp(indiceFrase, 0, ClavesFrases.Length - 1)];
            }
        }

        public bool EstaBloqueado
        {
            get
            {
                if (!gestor || !gestor.Listo) return true;
                if (gestor.MundoActivo == null || gestor.MundoActivo.idMundo != "mundo-1") return true;
                if (gestor.EnTransicionDeMundo) return true;
                if (gestor.Menu && (gestor.Menu.Abierto || gestor.Menu.EnSecuenciaFinal)) return true;
                if (gestor.Vinetas && gestor.Vinetas.Activa) return true;
                if (gestor.CierreDeBarrio && gestor.CierreDeBarrio.Visible) return true;
                if (camaraCompuesta && (camaraCompuesta.EstaEncuadrando || camaraCompuesta.EnPlanoBreve)) return true;
                return false;
            }
        }

        public void ConfigurarEnEditor(
            string id,
            CaminoDeTinta sur,
            CaminoDeTinta norte,
            Transform abajoSur,
            Transform arribaSur,
            Transform abajoNorte,
            Transform arribaNorte,
            float ySuelo,
            Vector3 centroInt,
            Vector3 tamanoInt,
            Transform persona,
            Transform manoIzq,
            Transform manoDer,
            Transform pano,
            Transform[] puntosVista)
        {
            idPasarela = string.IsNullOrEmpty(id) ? "pasarela-mercado" : id;
            caminoSur = sur;
            caminoNorte = norte;
            llegadaAbajoSur = abajoSur;
            llegadaArribaSur = arribaSur;
            llegadaAbajoNorte = abajoNorte;
            llegadaArribaNorte = arribaNorte;
            alturaSuelo = ySuelo;
            centroInteriorLocal = centroInt;
            tamanoInteriorLocal = tamanoInt;
            personaArriba = persona;
            contactoManoIzq = manoIzq;
            contactoManoDer = manoDer;
            panoBarandilla = pano;
            puntosObservacion = puntosVista ?? Array.Empty<Transform>();
        }

        /// <summary>Fija pose y frase deterministas únicamente para capturas y revisiones visuales.</summary>
        public void FijarParaCaptura(string claveTexto, float tiempoFijo = 0.85f, float atencionFija = 0.55f, Transform mirada = null)
        {
            AsegurarEsqueleto();
            AsegurarGlobo();
            forzadoParaCaptura = true;
            claveCaptura = claveTexto ?? string.Empty;
            tiempo = tiempoFijo;
            pesoAtencion = Mathf.Clamp01(atencionFija);
            miradaCaptura = mirada;
            if (murmullo) murmullo.FijarHablando(false);
            EvaluarPosePersona(reducir: false);
            ActualizarPano(tiempoFijo, reducir: true);
            SincronizarAnclaGlobo();
        }

        public void SoltarCaptura()
        {
            forzadoParaCaptura = false;
            claveCaptura = string.Empty;
            miradaCaptura = null;
            if (murmullo) murmullo.FijarHablando(false);
            if (globo) globo.Ocultar();
        }

        /// <summary>Mide en espacio mundo la distancia máxima de ambas manos a sus puntos reales de apoyo.</summary>
        public float MedirDistanciaMaximaContacto(out string detalle)
        {
            AsegurarEsqueleto();
            float maxDist = 0f;
            string peor = "ninguno";

            void Comprobar(string etiqueta, Transform mano, Transform contacto)
            {
                if (!mano || !contacto) return;
                float d = Vector3.Distance(mano.position, contacto.position);
                if (d > maxDist)
                {
                    maxDist = d;
                    peor = $"{etiqueta}={d * 100f:F2} cm";
                }
            }

            Comprobar("Mano.I", manoI, contactoManoIzq);
            Comprobar("Mano.D", manoD, contactoManoDer);
            detalle = $"pasarela: max {maxDist * 100f:F2} cm ({peor})";
            return maxDist;
        }

        /// <summary>
        /// Comprueba con el mismo haz real de <see cref="VistazoDesdeAzotea"/> (colliders + cubiertas inclinadas)
        /// si la cara superior de <paramref name="toldo"/> se ve limpiamente desde la pasarela.
        /// </summary>
        public bool SeVeToldoDesdePasarela(CosaTirable toldo, out float mejorDistancia, out string bloqueador)
        {
            mejorDistancia = float.MaxValue;
            bloqueador = "sin vistazo";
            if (!toldo) return false;

            if (!coordAzoteas) coordAzoteas = FindAnyObjectByType<CoordinadorAzoteasMercado>();
            VistazoDesdeAzotea vistazo = coordAzoteas ? coordAzoteas.Vistazo : FindAnyObjectByType<VistazoDesdeAzotea>();
            if (!vistazo) return false;

            Vector3[] pts = ObtenerPuntosVistaMundo();
            Vector3 destino = toldo.transform.position + Vector3.up * 3.42f;
            return vistazo.TieneLineaDeVisionRealDesdePuntos(
                pts, transform, destino, toldo.transform, out mejorDistancia, out bloqueador);
        }

        /// <summary>
        /// Evalúa si <paramref name="toldo"/> queda al alcance normal de su propio <see cref="CosaTirable.Alcance"/>
        /// desde algún punto caminable de la pasarela (sin ningún alcance especial).
        /// </summary>
        public bool ToldoAlAlcanceNormalDesdePasarela(
            CosaTirable toldo,
            out Vector3 mejorPuntoFigura,
            out float distHorizontalAncla,
            out float dist3DLona)
        {
            mejorPuntoFigura = transform.TransformPoint(new Vector3(centroInteriorLocal.x, alturaSuelo, centroInteriorLocal.z));
            distHorizontalAncla = float.PositiveInfinity;
            dist3DLona = float.PositiveInfinity;
            if (!toldo) return false;

            float xMin = centroInteriorLocal.x - 0.36f;
            float xMax = centroInteriorLocal.x + 0.36f;
            float zMin = centroInteriorLocal.z - tamanoInteriorLocal.z * 0.5f + 0.65f;
            float zMax = centroInteriorLocal.z + tamanoInteriorLocal.z * 0.5f - 0.65f;

            bool alcanza = false;
            float mejorPuntaje = float.PositiveInfinity;
            const int pasosZ = 48;
            float[] xs = { xMin, centroInteriorLocal.x, xMax };

            for (int iz = 0; iz <= pasosZ; iz++)
            {
                float z = Mathf.Lerp(zMin, zMax, iz / (float)pasosZ);
                for (int ix = 0; ix < xs.Length; ix++)
                {
                    Vector3 posFig = transform.TransformPoint(new Vector3(xs[ix], alturaSuelo, z));
                    Vector3 posMano = posFig + Vector3.up * 1.10f;
                    float dxz = Vector2.Distance(
                        new Vector2(posFig.x, posFig.z),
                        new Vector2(toldo.PuntoAnclaMundo.x, toldo.PuntoAnclaMundo.z));
                    float d3 = Distancia3DAlToldo(toldo, posMano);

                    float puntaje = Mathf.Max(dxz, d3);
                    if (puntaje < mejorPuntaje)
                    {
                        mejorPuntaje = puntaje;
                        mejorPuntoFigura = posFig;
                        distHorizontalAncla = dxz;
                        dist3DLona = d3;
                    }

                    if (dxz <= toldo.Alcance && d3 <= toldo.Alcance)
                        alcanza = true;
                }
            }

            return alcanza;
        }

        void Awake()
        {
            AsegurarEsqueleto();
            if (panoBarandilla) rotBasePano = panoBarandilla.localRotation;
            ActualizarPano(0f, reducir: true);
        }

        void OnEnable()
        {
            AsegurarEsqueleto();
            EvaluarPosePersona(OpcionesDelJuego.ReducirMovimiento);
        }

        void OnDisable()
        {
            DesconectarDeGestor();
            RestaurarTodosLosTirables();
            if (murmullo) murmullo.FijarHablando(false);
            if (globo) globo.Ocultar();
        }

        void OnDestroy()
        {
            DesconectarDeGestor();
            RestaurarTodosLosTirables();
        }

        bool panoReducidoAplicado;
        bool poseReducidaAplicada;
        bool poseInicialAplicada;
        float ultimoPesoAtencionAplicado = -1f;
        float siguienteBusquedaAzoteas;
        const float DistanciaDormirPasarelaCuad = 45f * 45f;

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (!reducir && !forzadoParaCaptura) tiempo += dt;

            if (reducir)
            {
                if (!panoReducidoAplicado)
                {
                    ActualizarPano(0f, true);
                    panoReducidoAplicado = true;
                }
            }
            else
            {
                panoReducidoAplicado = false;
                ActualizarPano(tiempo, false);
            }

            if (!IntentarConectar())
            {
                RestaurarTodosLosTirables();
                return;
            }

            bool enMercado = gestor.MundoActivo != null && gestor.MundoActivo.idMundo == "mundo-1";
            if (!enMercado)
            {
                figuraEnPasarela = false;
                RestaurarTodosLosTirables();
                if (murmullo) murmullo.FijarHablando(false);
                if (globo) globo.Ocultar();
                return;
            }

            ActualizarPresenciaFigura();
            FiltrarTirablesPorAltura3D();

            bool bloqueado = EstaBloqueado;
            bool otroGlobo = (mercado.Hallazgos && mercado.Hallazgos.MuestraActiva)
                          || (coordAzoteas && coordAzoteas.Globo && coordAzoteas.Globo.Visible);

            bool cercaPersona = FiguraEnPasarelaEnPie
                             && personaArriba
                             && Vector2.Distance(
                                    new Vector2(figura.transform.position.x, figura.transform.position.z),
                                    new Vector2(personaArriba.position.x, personaArriba.position.z)) <= RadioConversacion;

            if (!forzadoParaCaptura)
            {
                float destinoAtencion = cercaPersona ? 1f : 0f;
                float vel = reducir ? 3.5f : 1.5f;
                pesoAtencion = Mathf.MoveTowards(pesoAtencion, destinoAtencion, dt * vel);
                AvanzarCharla(dt, cercaPersona, bloqueado, otroGlobo);
            }

            if (!bloqueado && !otroGlobo && Hablando &&
                mercado.Conversaciones != null && mercado.Conversaciones.Globo && mercado.Conversaciones.Globo.Visible)
            {
                // En la pasarela a 4,55 m manda la voz de quien está arriba sobre un recoveco de la calle.
                mercado.Conversaciones.Globo.Ocultar();
            }

            ActualizarGlobo(bloqueado || otroGlobo);
        }

        void LateUpdate()
        {
            if (forzadoParaCaptura) return;
            AsegurarEsqueleto();

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (reducir)
            {
                if (!poseReducidaAplicada || Mathf.Abs(pesoAtencion - ultimoPesoAtencionAplicado) >= 0.0001f)
                {
                    EvaluarPosePersona(true);
                    poseReducidaAplicada = true;
                    ultimoPesoAtencionAplicado = pesoAtencion;
                    if (Hablando) SincronizarAnclaGlobo();
                }
                else if (Hablando)
                {
                    SincronizarAnclaGlobo();
                }
                return;
            }

            poseReducidaAplicada = false;
            if (poseInicialAplicada && !figuraEnPasarela && pesoAtencion <= 0.001f && !Hablando &&
                camaraEscena && (camaraEscena.transform.position - transform.position).sqrMagnitude > DistanciaDormirPasarelaCuad)
                return;

            EvaluarPosePersona(false);
            poseInicialAplicada = true;
            if (Hablando) SincronizarAnclaGlobo();
        }

        void ActualizarPresenciaFigura()
        {
            if (!figura)
            {
                figuraEnPasarela = false;
                return;
            }

            Vector3 loc = transform.InverseTransformPoint(figura.transform.position) - centroInteriorLocal;
            Vector3 mitad = tamanoInteriorLocal * 0.5f;
            figuraEnPasarela = Mathf.Abs(loc.x) <= mitad.x
                            && Mathf.Abs(loc.y) <= mitad.y
                            && Mathf.Abs(loc.z) <= mitad.z
                            && figura.transform.position.y >= alturaSuelo - 0.35f;
        }

        /// <summary>
        /// Mientras la figura esté sobre la pasarela, solo quedan habilitados los objetos realmente al alcance
        /// físico 3D de su hilo normal (<see cref="CosaTirable.Alcance"/> sin alterar): los toldos cercanos
        /// (<c>toldo_1</c> y <c>toldo_4</c>) sí responden; las lonas, cajas, baldes y sartenes del suelo no.
        /// Al bajar restaura exactamente cada estado original.
        /// </summary>
        void FiltrarTirablesPorAltura3D()
        {
            if (!figuraEnPasarela || !mercado || !mercado.Listo || !figura)
            {
                RestaurarTodosLosTirables();
                return;
            }

            Vector3 posMano = figura.transform.position + Vector3.up * 1.10f;
            IReadOnlyList<CosaTirable> lista = mercado.Tirables.Tirables;

            for (int i = 0; i < lista.Count; i++)
            {
                CosaTirable t = lista[i];
                if (!t) continue;

                bool pausadoPorMi = tirablesPausados.ContainsKey(t);
                if (!pausadoPorMi && !t.HabilitadaParaTirar)
                    continue;

                bool alAlcance3D = EstaAlAlcanceFisicoDesdePasarela(t, posMano);
                if (!alAlcance3D)
                {
                    if (!pausadoPorMi)
                        tirablesPausados[t] = t.HabilitadaParaTirar;
                    t.HabilitadaParaTirar = false;
                }
                else if (pausadoPorMi)
                {
                    t.HabilitadaParaTirar = tirablesPausados[t];
                    tirablesPausados.Remove(t);
                }
            }
        }

        void RestaurarTodosLosTirables()
        {
            if (tirablesPausados.Count == 0) return;
            bufferRestaurar.Clear();
            foreach (var kv in tirablesPausados)
            {
                if (kv.Key) kv.Key.HabilitadaParaTirar = kv.Value;
                bufferRestaurar.Add(kv.Key);
            }
            tirablesPausados.Clear();
            bufferRestaurar.Clear();
        }

        static bool EstaAlAlcanceFisicoDesdePasarela(CosaTirable t, Vector3 posMano)
        {
            if (!t) return false;
            if (t.Familia == FamiliaTirable.Toldo)
                return Distancia3DAlToldo(t, posMano) <= t.Alcance;
            return Vector3.Distance(posMano, t.PuntoAnclaMundo) <= t.Alcance;
        }

        public static float Distancia3DAlToldo(CosaTirable toldo, Vector3 puntoMundo)
        {
            if (!toldo) return float.PositiveInfinity;
            Transform lona = toldo.PiezaAnimada ? toldo.PiezaAnimada : toldo.transform;
            // La lona del toldo mide 3,24 x 2,48 m en torno a LonaToldo (y local ~ 0,08 m arriba).
            Vector3 loc = lona.InverseTransformPoint(puntoMundo);
            Vector3 cercanoLocal = new(
                Mathf.Clamp(loc.x, -1.62f, 1.62f),
                Mathf.Clamp(loc.y, -0.10f, 0.12f),
                Mathf.Clamp(loc.z, -1.24f, 1.24f));
            Vector3 cercanoMundo = lona.TransformPoint(cercanoLocal);
            return Vector3.Distance(puntoMundo, cercanoMundo);
        }

        void AvanzarCharla(float dt, bool cercaPersona, bool bloqueado, bool otroGlobo)
        {
            if (bloqueado)
            {
                if (murmullo) murmullo.FijarHablando(false);
                return;
            }

            if (estadoCharla == EstadoCharlaAzotea.Descansando)
            {
                if (murmullo) murmullo.FijarHablando(false);
                tiempoDescanso -= dt;
                if (tiempoDescanso <= 0f)
                {
                    tiempoDescanso = 0f;
                    estadoCharla = EstadoCharlaAzotea.Inactiva;
                }
                return;
            }

            if (!cercaPersona || otroGlobo)
            {
                if (estadoCharla == EstadoCharlaAzotea.Hablando)
                    estadoCharla = EstadoCharlaAzotea.Pausada;
                if (murmullo) murmullo.FijarHablando(false);
                return;
            }

            if (estadoCharla == EstadoCharlaAzotea.Pausada)
            {
                estadoCharla = EstadoCharlaAzotea.Hablando;
                tiempoRestanteFrase = Mathf.Max(tiempoRestanteFrase, 1.0f);
                if (murmullo) murmullo.FijarHablando(true);
                return;
            }

            if (estadoCharla == EstadoCharlaAzotea.Inactiva)
            {
                indiceFrase = 0;
                tiempoRestanteFrase = CalcularDuracionFrase(ClavesFrases[0]);
                estadoCharla = EstadoCharlaAzotea.Hablando;
                if (murmullo) murmullo.FijarHablando(true);
                return;
            }

            relojHabla += dt;
            if (murmullo) murmullo.FijarHablando(true);
            tiempoRestanteFrase -= dt;
            if (tiempoRestanteFrase > 0f) return;

            indiceFrase++;
            if (indiceFrase < ClavesFrases.Length)
            {
                tiempoRestanteFrase = CalcularDuracionFrase(ClavesFrases[indiceFrase]);
                return;
            }

            vecesCompletada++;
            indiceFrase = 0;
            tiempoRestanteFrase = 0f;
            estadoCharla = EstadoCharlaAzotea.Descansando;
            tiempoDescanso = SegundosDescansoCharla;
            if (murmullo) murmullo.FijarHablando(false);
        }

        void ActualizarGlobo(bool ocultar)
        {
            if (ocultar || !Hablando || string.IsNullOrEmpty(ClaveFraseActual))
            {
                if (globo) globo.Ocultar();
                return;
            }

            AsegurarGlobo();
            if (!globo || !anclaGlobo) return;

            SincronizarAnclaGlobo();
            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            RectTransform rectTarjeta = gestor && gestor.TarjetaObjetivo && gestor.TarjetaObjetivo.Visible
                ? gestor.TarjetaObjetivo.RectTarjeta
                : null;

            globo.Mostrar(ClaveFraseActual, anclaGlobo, Vector3.up * 2.06f, esHablanteB: false);
            globo.Actualizar(cam, figura ? figura.transform : null, ocultarPorInterfazOJuego: false, tarjeta: rectTarjeta);
        }

        void AsegurarGlobo()
        {
            if (!globo)
            {
                var goGlobo = new GameObject("GloboPasarelaMercado");
                goGlobo.transform.SetParent(transform, false);
                globo = goGlobo.AddComponent<GloboDeConversacionMercado>();
                globo.Configurar();
            }

            if (!anclaGlobo)
            {
                var goAncla = new GameObject("AnclaGloboPasarela");
                goAncla.transform.SetParent(transform, false);
                anclaGlobo = goAncla.transform;
            }

            if (personaArriba && !murmullo)
            {
                Transform ex = personaArriba.Find("MurmulloPasarela");
                if (ex && ex.TryGetComponent(out MurmulloDeVoz m))
                {
                    murmullo = m;
                }
                else
                {
                    var goM = new GameObject("MurmulloPasarela");
                    goM.transform.SetParent(personaArriba, false);
                    goM.transform.localPosition = new Vector3(0f, 1.48f, 0.10f);
                    murmullo = goM.AddComponent<MurmulloDeVoz>();
                    murmullo.Configurar(6601);
                }
            }
        }

        void SincronizarAnclaGlobo()
        {
            if (!anclaGlobo) return;
            if (cabezaPersona)
                anclaGlobo.position = new Vector3(cabezaPersona.position.x, cabezaPersona.position.y - 1.56f, cabezaPersona.position.z);
            else if (personaArriba)
                anclaGlobo.position = personaArriba.position;
        }

        void AsegurarEsqueleto()
        {
            if (esqueletoListo) return;
            esqueletoListo = true;
            if (!personaArriba) return;

            foreach (HabitanteEnEscena h in personaArriba.GetComponentsInChildren<HabitanteEnEscena>(true))
                h.enabled = false;
            foreach (MonoBehaviour mb in personaArriba.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb is IComportamientoHabitante) mb.enabled = false;
            foreach (Collider c in personaArriba.GetComponentsInChildren<Collider>(true))
                c.enabled = false;

            esqueleto = new EsqueletoPersonaje(personaArriba);
            Transform objD = esqueleto.ObtenerTransform("Objeto.D");
            if (objD) objD.localScale = Vector3.zero;
            Transform objI = esqueleto.ObtenerTransform("Objeto.I");
            if (objI) objI.localScale = Vector3.zero;
            OrigenEstable.Fijar(personaArriba.gameObject);

            brazoI = esqueleto.ObtenerTransform("Brazo.I");
            anteI = esqueleto.ObtenerTransform("Antebrazo.I");
            manoI = esqueleto.ObtenerTransform("Mano.I");
            brazoD = esqueleto.ObtenerTransform("Brazo.D");
            anteD = esqueleto.ObtenerTransform("Antebrazo.D");
            manoD = esqueleto.ObtenerTransform("Mano.D");
            cabezaPersona = esqueleto.Cabeza ? esqueleto.Cabeza : esqueleto.ObtenerTransform("Cabeza");
        }

        void EvaluarPosePersona(bool reducir)
        {
            if (esqueleto == null || !personaArriba) return;

            float t = reducir ? 0.85f : tiempo;
            float respiro = reducir ? 0f : Mathf.Sin(t * 1.15f) * 1.6f;
            float ojeada = reducir ? 0f : Mathf.Sin(t * 0.42f + 0.9f) * 10f * (1f - pesoAtencion * 0.75f);
            float pulsoHabla = (!reducir && Hablando) ? Mathf.Sin(relojHabla * 4.8f) * 2.2f : 0f;

            // Pose tranquila apoyada sobre la barandilla este mirando hacia abajo a los toldos de la nave.
            var pose = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.02f, 0.03f),
                Cadera = new Vector3(3f, -3f, 0f),
                Columna = new Vector3(7f + respiro * 0.4f, 2f, -1.0f),
                Pecho = new Vector3(7f + respiro * 0.5f, 3f, 1.0f),
                Cuello = new Vector3(4f - pesoAtencion * 4f, ojeada * 0.35f, 0f),
                Cabeza = new Vector3(11f - pesoAtencion * 8f + pulsoHabla, ojeada * 0.65f, -2f),
                MusloD = new Vector3(-7f, 6f, 4f),
                PiernaD = new Vector3(10f, 0f, 0f),
                MusloI = new Vector3(-11f, -6f, -4f),
                PiernaI = new Vector3(15f, 0f, 0f),
            };

            Vector3 mPecho = Vector3.zero;
            Vector3 mCabeza = Vector3.zero;
            Transform objetivo = forzadoParaCaptura ? miradaCaptura : (figura ? figura.transform : null);
            float peso = Mathf.SmoothStep(0f, 1f, pesoAtencion);
            if (peso > 0.01f && objetivo)
            {
                Vector3 cabezaRef = personaArriba.position + Vector3.up * 1.40f;
                Vector3 delta = (objetivo.position + Vector3.up * 1.50f) - cabezaRef;
                if (delta.sqrMagnitude > 0.08f)
                {
                    Vector3 loc = personaArriba.InverseTransformDirection(delta.normalized);
                    float yaw = Mathf.Clamp(Mathf.Atan2(loc.x, loc.z) * Mathf.Rad2Deg, -62f, 62f);
                    float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(loc.y, -0.65f, 0.65f)) * Mathf.Rad2Deg, -18f, 18f);
                    mPecho = new Vector3(pitch * 0.18f, yaw * 0.28f, 0f) * peso;
                    mCabeza = new Vector3(pitch * 0.82f, yaw * 0.72f, 0f) * peso;
                }
            }

            esqueleto.Aplicar(pose, mPecho, mCabeza, 0f, 0f);
            ResolverMano(personaArriba, brazoI, anteI, manoI, contactoManoIzq, izq: true);
            ResolverMano(personaArriba, brazoD, anteD, manoD, contactoManoDer, izq: false);
        }

        static void ResolverMano(
            Transform raizPersona,
            Transform brazo,
            Transform antebrazo,
            Transform mano,
            Transform contacto,
            bool izq)
        {
            if (!raizPersona || !brazo || !antebrazo || !mano || !contacto) return;
            float lado = izq ? -1f : 1f;
            Vector3 poloMundo = brazo.position + raizPersona.TransformDirection(new Vector3(lado * 0.48f, -0.18f, -0.24f));
            Vector3 dir = contacto.position - brazo.position;
            Vector3 objetivo = dir.sqrMagnitude > 0.01f
                ? contacto.position - dir.normalized * DesfasePalma
                : contacto.position;
            SolucionadorBrazoIK.Resolver(brazo, antebrazo, mano, objetivo, poloMundo, 1f);
            // Acompaña la muñeca hacia abajo para apoyar la palma relajada sobre el pasamanos y el paño.
            mano.rotation = Quaternion.AngleAxis(28f, raizPersona.right) * mano.rotation;
        }

        void ActualizarPano(float t, bool reducir)
        {
            if (!panoBarandilla) return;
            float ang = reducir ? 0f : Mathf.Sin(t * 1.35f + 0.5f) * 3.8f;
            panoBarandilla.localRotation = rotBasePano * Quaternion.Euler(0f, 0f, ang);
        }

        Vector3[] ObtenerPuntosVistaMundo()
        {
            if (puntosObservacion != null && puntosObservacion.Length > 0)
            {
                var lista = new List<Vector3>(puntosObservacion.Length);
                for (int i = 0; i < puntosObservacion.Length; i++)
                    if (puntosObservacion[i]) lista.Add(puntosObservacion[i].position);
                if (lista.Count > 0) return lista.ToArray();
            }

            var respaldo = new Vector3[9];
            for (int i = 0; i < respaldo.Length; i++)
            {
                float z = Mathf.Lerp(17.0f, 39.0f, i / (float)(respaldo.Length - 1));
                respaldo[i] = transform.TransformPoint(new Vector3(centroInteriorLocal.x + 0.25f, alturaSuelo + 1.62f, z));
            }
            return respaldo;
        }

        bool IntentarConectar()
        {
            if (!gestor) gestor = FindAnyObjectByType<GestorDeMundo>();
            if (!mercado) mercado = FindAnyObjectByType<JuegoDelMercado>();
            if (!gestor || !gestor.Listo || !mercado || !mercado.Listo) return false;
            if (!coordAzoteas && Time.unscaledTime >= siguienteBusquedaAzoteas)
            {
                siguienteBusquedaAzoteas = Time.unscaledTime + 0.5f;
                coordAzoteas = FindAnyObjectByType<CoordinadorAzoteasMercado>();
            }
            if (!camaraCompuesta) camaraCompuesta = gestor.Camara ? gestor.Camara : FindAnyObjectByType<CamaraCompuesta>();
            if (!camaraEscena) camaraEscena = camaraCompuesta ? camaraCompuesta.GetComponent<Camera>() : Camera.main;
            if (!figura) figura = gestor.Figura ? gestor.Figura : FindAnyObjectByType<FiguraEterea>();
            if (!movimiento) movimiento = gestor.Movimiento ? gestor.Movimiento : (figura ? figura.GetComponent<MovimientoFigura>() : null);
            if (!conectadoAGestor)
            {
                conectadoAGestor = true;
                gestor.AlRestaurarEstado -= AlRestaurarEstado;
                gestor.AlRestaurarEstado += AlRestaurarEstado;
            }
            return true;
        }

        void DesconectarDeGestor()
        {
            if (conectadoAGestor && gestor)
                gestor.AlRestaurarEstado -= AlRestaurarEstado;
            conectadoAGestor = false;
        }

        void AlRestaurarEstado()
        {
            RestaurarTodosLosTirables();
            if (mercado && mercado.Listo && mercado.Busquedas != null)
                mercado.Busquedas.SincronizarDisponibilidadPorProgreso(mercado.EstadoProgreso);

            estadoCharla = EstadoCharlaAzotea.Inactiva;
            indiceFrase = 0;
            tiempoRestanteFrase = 0f;
            tiempoDescanso = 0f;
            if (murmullo) murmullo.FijarHablando(false);
            if (globo) globo.Ocultar();

            if (gestor && gestor.MundoActivo != null && gestor.MundoActivo.idMundo == "mundo-1")
                ActualizarPresenciaFigura();
            else
                figuraEnPasarela = false;
        }

        static float CalcularDuracionFrase(string clave)
        {
            string texto = TextosDelJuego.Obtener(clave);
            return DatosConversacionesMercado.CalcularDuracionFrase(texto);
        }
    }
}
