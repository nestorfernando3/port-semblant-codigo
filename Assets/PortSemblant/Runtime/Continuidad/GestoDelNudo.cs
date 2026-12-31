using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using PortSemblant.Mercado;
using PortSemblant.Personajes;
using PortSemblant.Sonido;
using UnityEngine;

namespace PortSemblant.Continuidad
{
    /// <summary>
    /// Componente independiente que corre después de la postura propia de los cinco mundos
    /// (<see cref="ComportamientoPersonaje"/> y <c>ComportamientoMundo2..5</c>, orden 5..6,
    /// así como coreografías de Postal y Mercado, orden 8..22):
    /// apoya la cesta remendada en la cadera (izquierda o derecha), pasa el pulgar real por el nudo,
    /// da uno o dos tirones cortos según el peso y el uso (al coger la cesta, al cambiarla de lado,
    /// por peso de carga o tras caminar un trecho — nunca por reloj), devuelve la postura exacta sin
    /// saltos y se suspende limpiamente mientras las manos realicen otra acción.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class GestoDelNudo : MonoBehaviour
    {
        public const int OrdenDeEjecucion = 40;
        public const float DuracionUnTiron = 1.92f;
        public const float DuracionDosTirones = 2.50f;
        public const float DuracionGesto = DuracionDosTirones;

        // Tramos temporales del gesto.
        const float FinApoyoCadera = 0.52f;
        const float InicioContactoPulgar = 0.55f;
        const float InicioTiron1 = 1.04f;
        const float FinTiron1 = 1.34f;
        const float FinContactoUnTiron = 1.38f;
        const float InicioTiron2 = 1.50f;
        const float FinTiron2 = 1.82f;
        const float FinContactoDosTirones = 1.86f;

        // Modo movimiento reducido: dos composiciones fijas (reposo y pulgar en el nudo) con fundido suave.
        const float FundidoReducidoEntrada = 0.35f;
        const float FundidoReducidoSalidaMargen = 0.35f;

        // Duración de la cesión suave si las manos pasan a otra acción en mitad del gesto.
        const float DuracionCesionSuspension = 0.56f;
        // Duración del paso de la cesta de un costado al otro al cambiarla de lado.
        const float DuracionPasoDeLado = 0.48f;
        // Enfriamiento breve tras terminar un gesto antes de aceptar otro disparo por trecho caminado.
        const float EnfriamientoTrecho = 2.6f;

        [SerializeField] Transform raizEsqueleto;
        [SerializeField] CestaRemendada cesta;
        [SerializeField] int semillaVariacion = 5401;
        [SerializeField] int ladoInicial = -1;
        [SerializeField, Range(0f, 1f)] float volumenSonido = 0.52f;
        [SerializeField] bool despejarObjetosEnManos = true;

        EsqueletoPersonaje esqueleto;
        AudioSource fuenteAudio;
        System.Random azar;

        // Comportamientos hermanos detectados sin modificar ninguno de los cinco Comportamiento*.
        bool comportamientosBuscados;
        ComportamientoPersonaje compMundo1;
        ComportamientoMundo2 compMundo2;
        ComportamientoMundo3 compMundo3;
        ComportamientoMundo4 compMundo4;
        ComportamientoMundo5 compMundo5;
        FiguranteConversacion figuranteMercado;
        CompradorDelMercado compradorMercado;

        // Suspensión explícita o automática mientras las manos hagan otra acción.
        bool suspensionManual;
        readonly HashSet<object> fuentesSuspension = new();
        bool suspendidoPorOtraAccion;
        string motivoSuspensionActual = string.Empty;
        bool cediendoPorSuspension;
        float tiempoCesion;
        readonly Dictionary<Transform, Quaternion> rotInterrupcion = new();
        Vector3 posCaderaInterrupcion;
        Vector3 posCestaInterrupcion;
        Quaternion rotCestaInterrupcion = Quaternion.identity;

        // Última pose realmente aplicada por GestoDelNudo (permite ceder sin salto aunque Comportamiento*
        // ya haya sobreescrito los huesos antes de nuestro LateUpdate en el fotograma de la interrupción).
        bool tieneUltimoAplicado;
        readonly Dictionary<Transform, Quaternion> rotUltimoAplicado = new();
        Vector3 posCaderaUltimoAplicado;
        Vector3 posCestaUltimoAplicado;
        Quaternion rotCestaUltimoAplicado = Quaternion.identity;

        // Referencias de huesos en caché (evitan búsquedas por diccionario en cada fotograma).
        Transform hCadera, hColumna, hPecho, hCuello, hCabeza;
        Transform hHombroD, hBrazoD, hAntebrazoD, hManoD, hObjetoD;
        Transform hHombroI, hBrazoI, hAntebrazoI, hManoI, hObjetoI;

        // Métricas reales bilaterales medidas una vez sobre la malla del esqueleto.
        bool metricasCalculadas;
        Vector3 offsetLocalPulgarD, ejePulgarLocalD, ejeDedosLocalD, offsetLocalPalmaD;
        Vector3 offsetLocalPulgarI, ejePulgarLocalI, ejeDedosLocalI, offsetLocalPalmaI;
        float sepMunecaPulgarD, sepMunecaPulgarI;
        float largoBrazoD = 0.54f, largoBrazoI = 0.54f;
        float alturaCaderaLocal = 0.80f;
        float radioCaderaIzq = 0.21f, radioCaderaDer = 0.21f;

        // Lado actual de la cesta (-1 = cadera izquierda con pulgar derecho; +1 = cadera derecha con pulgar izquierdo).
        float signoLadoCesta = -1f;
        float ladoVisual = -1f;
        float ladoInicioTransicion = -1f;
        float relojTransicionLado = DuracionPasoDeLado;

        // Estado de uso, peso y distancia caminada (sustituye al reloj mecánico).
        bool enGesto;
        float tiempoEnGesto;
        float duracionGestoActual = DuracionDosTirones;
        int tironesEnGestoActual = 2;
        MotivoGestoNudo ultimoMotivo = MotivoGestoNudo.Ninguno;
        bool tiron1Registrado;
        bool tiron2Registrado;
        bool sonidoLanzadoEnGesto;
        int ultimoClipDobleUsado = -1;
        int ultimoClipUnicoUsado = -1;
        bool fijadoParaCaptura;
        float tiempoFijadoCaptura;

        bool tienePosPrevia;
        Vector3 posPreviaMundo;
        float trechoRecorrido;
        float desgasteNudo;
        float umbralDesgasteActual = 6.5f;
        float enfriamientoRestante;
        bool suscritoACesta;

        // Instantánea para congelar la composición fija 1 en movimiento reducido.
        bool compReducidaCongelada;
        readonly Dictionary<Transform, Quaternion> rotFijaReducida = new();
        Vector3 posCaderaFijaReducida;
        Vector3 posCestaFijaReducida;
        Quaternion rotCestaFijaReducida;

        // Continuidad de pronación del antebrazo del pulgar durante el gesto (evita cruce de ±180° en Slerp).
        bool tieneTwistPrevio;
        float ultimoTwist;

        // Pose exacta capturada en meseta de contacto para soltar en geodésica limpia sin perseguir la cesta al bajar.
        bool tienePoseSalidaSostenedor;
        Quaternion salidaBrazoS, salidaAntS, salidaManoS;
        bool tienePoseSalidaPulgar;
        Quaternion salidaBrazoP, salidaAntP, salidaManoP;

        // Estado observable y medido en tiempo real.
        float pesoGestoActual;
        float tensionTironActual;
        bool enModoReducido;
        int composicionReducidaActual;
        float distanciaPulgarANudoActual = float.PositiveInfinity;
        float minDistanciaPulgarANudo = float.PositiveInfinity;
        float maxDistanciaContactoEnGesto;
        int muestrasContactoEnGesto;
        int gestosCompletados;
        int tironesRealizados;
        int sonidosReproducidos;
        int ultimoNumeroTironesSonido;
        double ultimoCosteMs;
        readonly List<MotivoGestoNudo> motivosRegistrados = new();
        readonly List<int> tironesRegistrados = new();
        readonly List<float> duracionesRegistradas = new();
        readonly List<AudioClip> clipsRetenidos = new();

        /// <summary>Predicado opcional para suspender el gesto ante acciones de manos propias de un barrio.</summary>
        public Func<bool> CondicionManosOcupadas { get; set; }

        public CestaRemendada Cesta => cesta;
        public EsqueletoPersonaje Esqueleto => AsegurarEsqueleto();
        public Transform RaizEsqueleto => raizEsqueleto ? raizEsqueleto : transform;
        public bool EnGesto => enGesto;
        public float TiempoEnGesto => tiempoEnGesto;
        public float DuracionGestoActual => duracionGestoActual;
        public int TironesEnGestoActual => tironesEnGestoActual;
        public MotivoGestoNudo UltimoMotivo => ultimoMotivo;
        public int LadoCesta => signoLadoCesta < 0f ? -1 : 1;
        public bool SuspendidoPorOtraAccion => suspendidoPorOtraAccion;
        public bool CediendoPorSuspension => cediendoPorSuspension;
        public string MotivoSuspensionActual => motivoSuspensionActual;
        public float TrechoAcumuladoMetros => trechoRecorrido;
        public float DesgasteNudoActual => desgasteNudo;
        public float UmbralDesgasteActual => umbralDesgasteActual;
        public float PesoGestoActual => pesoGestoActual;
        public float TensionTironActual => tensionTironActual;
        public bool EnModoReducido => enModoReducido;
        public int ComposicionReducidaActual => composicionReducidaActual;
        public float SeparacionMunecaAPulgar => signoLadoCesta < 0f ? sepMunecaPulgarD : sepMunecaPulgarI;
        public float DistanciaPulgarANudoActual => distanciaPulgarANudoActual;
        public float MinDistanciaPulgarANudo => minDistanciaPulgarANudo;
        public float MaxDistanciaContactoEnGesto => maxDistanciaContactoEnGesto;
        public int MuestrasContactoEnGesto => muestrasContactoEnGesto;
        public int GestosCompletados => gestosCompletados;
        public int TironesRealizados => tironesRealizados;
        public int SonidosReproducidos => sonidosReproducidos;
        public int UltimoNumeroTironesSonido => ultimoNumeroTironesSonido;
        public double UltimoCosteMs => ultimoCosteMs;
        public IReadOnlyList<MotivoGestoNudo> MotivosRegistrados => motivosRegistrados;
        public IReadOnlyList<int> TironesRegistrados => tironesRegistrados;
        public IReadOnlyList<float> DuracionesRegistradas => duracionesRegistradas;

        /// <summary>Posición real en mundo de la punta del pulgar activo (derecho en cadera izq., izquierdo en cadera der.).</summary>
        public Vector3 PosicionPulgarMundo
        {
            get
            {
                AsegurarEsqueleto();
                if (signoLadoCesta < 0f)
                    return hManoD ? hManoD.TransformPoint(offsetLocalPulgarD) : RaizEsqueleto.position;
                return hManoI ? hManoI.TransformPoint(offsetLocalPulgarI) : RaizEsqueleto.position;
            }
        }

        /// <summary>Hueso de la mano cuyo pulgar aprieta actualmente el nudo.</summary>
        public Transform ManoActivaDelPulgar
        {
            get
            {
                AsegurarEsqueleto();
                return signoLadoCesta < 0f ? hManoD : hManoI;
            }
        }

        /// <summary>
        /// API principal del paquete: enlaza el gesto a cualquier esqueleto de los cinco mundos y a su cesta.
        /// </summary>
        public void Preparar(EsqueletoPersonaje esqueletoHabitante, CestaRemendada cestaRemendada)
        {
            if (esqueletoHabitante == null) throw new ArgumentNullException(nameof(esqueletoHabitante));
            if (!cestaRemendada) throw new ArgumentNullException(nameof(cestaRemendada));

            DesuscribirCesta();
            esqueleto = esqueletoHabitante;
            cesta = cestaRemendada;
            raizEsqueleto = ResolverRaizDesdeEsqueleto(esqueletoHabitante) ?? transform;
            comportamientosBuscados = false;
            metricasCalculadas = false;

            EnlazarHuesos();
            EnlazarComportamientos();
            CalcularMetricasEsqueleto();
            InicializarEstadoUso(semillaVariacion);
            SuscribirCesta();
            RetenerSonidos();

            if (cesta.transform.parent != raizEsqueleto)
                cesta.transform.SetParent(raizEsqueleto, false);

            tienePosPrevia = true;
            posPreviaMundo = raizEsqueleto.position;
            AplicarEstadoActual(registrarMedidas: false, dt: 0f);
        }

        /// <summary>
        /// Variante estática cómoda para integrar en un constructor de barrio en una sola línea.
        /// </summary>
        public static GestoDelNudo PrepararEn(EsqueletoPersonaje esqueletoHabitante, CestaRemendada cestaRemendada)
        {
            if (esqueletoHabitante == null) throw new ArgumentNullException(nameof(esqueletoHabitante));
            Transform raiz = ResolverRaizDesdeEsqueleto(esqueletoHabitante);
            if (!raiz)
                throw new InvalidOperationException("No se pudo resolver la raíz del esqueleto para montar GestoDelNudo.");

            var gesto = raiz.GetComponent<GestoDelNudo>() ?? raiz.gameObject.AddComponent<GestoDelNudo>();
            gesto.Preparar(esqueletoHabitante, cestaRemendada);
            return gesto;
        }

        /// <summary>
        /// Enlaza referencias serializadas desde el constructor de escena sin aplicar poses sobre el esqueleto,
        /// preservando intacta la pose de reposo del prefab al guardar la escena.
        /// </summary>
        public void ConfigurarReferenciasEscena(Transform raizPersonaje, CestaRemendada cestaRemendada, int nuevaSemilla = 5401, int lado = -1)
        {
            raizEsqueleto = raizPersonaje ? raizPersonaje : transform;
            cesta = cestaRemendada;
            semillaVariacion = nuevaSemilla;
            ladoInicial = lado >= 0 ? 1 : -1;
            signoLadoCesta = ladoInicial;
            ladoVisual = ladoInicial;
            relojTransicionLado = DuracionPasoDeLado;
            if (cesta)
            {
                bool izq = ladoInicial < 0;
                cesta.transform.localPosition = new Vector3(ladoInicial * 0.34f, 0.48f, 0.05f);
                cesta.transform.localRotation = izq
                    ? Quaternion.Euler(2f, 2f, 3f)
                    : Quaternion.Euler(2f, 84f, -2f);
            }
        }

        /// <summary>Fija la semilla que varía de forma orgánica el desgaste por trecho y la elección entre 1 o 2 tirones.</summary>
        public void FijarSemilla(int nuevaSemilla)
        {
            semillaVariacion = nuevaSemilla;
            InicializarEstadoUso(semillaVariacion);
        }

        /// <summary>
        /// Suspende o reanuda explícitamente el gesto cuando otro sistema necesita las manos del personaje.
        /// Si estaba a mitad del gesto, cede el control sin saltos en ~0,42 s.
        /// </summary>
        public void SuspenderPorAccionDeManos(bool activa) => suspensionManual = activa;

        /// <summary>
        /// Registra o libera una fuente concreta de acción de manos (permite múltiples sistemas sin pisarse).
        /// </summary>
        public void MarcarAccionDeManos(object fuente, bool activa)
        {
            if (fuente == null) return;
            if (activa) fuentesSuspension.Add(fuente);
            else fuentesSuspension.Remove(fuente);
        }

        /// <summary>
        /// Notifica que el personaje coge o acomoda la cesta (dispara 1 tirón si está ligera o 2 si pesa).
        /// Devuelve cierto si el gesto arranca (falso si las manos están ocupadas en otra acción).
        /// </summary>
        public bool NotificarCogerCesta(int tironesForzados = 0)
        {
            return IntentarIniciarPorUso(MotivoGestoNudo.AlCogerCesta, tironesForzados);
        }

        /// <summary>
        /// Cambia la cesta de cadera (izquierda a derecha o viceversa) y ajusta el nudo con el pulgar opuesto.
        /// Devuelve cierto si el gesto arranca (falso si las manos están ocupadas en otra acción).
        /// </summary>
        public bool NotificarCambioDeLado(int tironesForzados = 0)
        {
            if (!cesta) return false;
            AsegurarEsqueleto();
            if (EvaluarManosOcupadas(out _)) return false;

            ladoInicioTransicion = ladoVisual;
            signoLadoCesta = -signoLadoCesta;
            relojTransicionLado = 0f;
            return IntentarIniciarPorUso(MotivoGestoNudo.AlCambiarDeLado, tironesForzados);
        }

        /// <summary>
        /// Registra metros caminados cuando el desplazamiento se controla desde fuera o en el visor.
        /// Si el peso acumulado afloja el nudo, dispara el gesto (1 o 2 tirones según peso).
        /// </summary>
        public bool NotificarTrechoCaminado(float metros)
        {
            if (!cesta || metros <= 0f) return false;
            AsegurarEsqueleto();
            trechoRecorrido += metros;
            desgasteNudo += metros * cesta.PesoRelativo;
            if (!enGesto && !cediendoPorSuspension && enfriamientoRestante <= 0f && desgasteNudo >= umbralDesgasteActual)
            {
                if (IntentarIniciarPorUso(MotivoGestoNudo.TrasCaminarUnTrecho, tironesForzados: 0))
                {
                    trechoRecorrido = 0f;
                    desgasteNudo = 0f;
                    umbralDesgasteActual = SortearUmbralDesgaste();
                    return true;
                }
            }
            return false;
        }

        /// <summary>Lanza el gesto de inmediato (usado por visor y pruebas deterministas; respeta suspensión).</summary>
        public bool IniciarGestoAhora(int tironesForzados = 0, MotivoGestoNudo motivo = MotivoGestoNudo.AlCogerCesta)
        {
            fijadoParaCaptura = false;
            return IntentarIniciarPorUso(motivo, tironesForzados);
        }

        /// <summary>
        /// Fija un instante concreto del gesto (0..duración) para capturas limpias en editor o juego.
        /// </summary>
        public void FijarInstanteParaCaptura(float segundos, bool mantenerFijo = true, int tirones = 2, int lado = -1)
        {
            AsegurarEsqueleto();
            if (!cesta) return;
            signoLadoCesta = lado >= 0 ? 1f : -1f;
            ladoVisual = signoLadoCesta;
            relojTransicionLado = DuracionPasoDeLado;
            tironesEnGestoActual = tirones == 1 ? 1 : 2;
            duracionGestoActual = tironesEnGestoActual == 1 ? DuracionUnTiron : DuracionDosTirones;
            fijadoParaCaptura = mantenerFijo;
            tiempoFijadoCaptura = Mathf.Clamp(segundos, 0f, duracionGestoActual);
            enGesto = tiempoFijadoCaptura > 0.001f && tiempoFijadoCaptura < duracionGestoActual - 0.001f;
            tiempoEnGesto = tiempoFijadoCaptura;
            tieneTwistPrevio = false;
            tienePoseSalidaSostenedor = false;
            tienePoseSalidaPulgar = false;
            cediendoPorSuspension = false;
            suspendidoPorOtraAccion = false;
            AplicarEstadoActual(registrarMedidas: false, dt: 0f);
        }

        /// <summary>Libera el instante fijo de captura.</summary>
        public void LiberarCaptura() => fijadoParaCaptura = false;

        /// <summary>Reinicia contadores de contacto, uso y desplazamiento sin alterar la cesta ni el esqueleto.</summary>
        public void ReiniciarMedidas()
        {
            minDistanciaPulgarANudo = float.PositiveInfinity;
            maxDistanciaContactoEnGesto = 0f;
            muestrasContactoEnGesto = 0;
            gestosCompletados = 0;
            tironesRealizados = 0;
            sonidosReproducidos = 0;
            ultimoNumeroTironesSonido = 0;
            trechoRecorrido = 0f;
            desgasteNudo = 0f;
            enfriamientoRestante = 0f;
            motivosRegistrados.Clear();
            tironesRegistrados.Clear();
            duracionesRegistradas.Clear();
        }

        void Awake()
        {
            if (!raizEsqueleto) raizEsqueleto = transform;
            if (cesta)
            {
                AsegurarEsqueleto();
                InicializarEstadoUso(semillaVariacion);
                SuscribirCesta();
            }
        }

        void OnEnable()
        {
            SuscribirCesta();
            RetenerSonidos();
            if (cesta)
            {
                AsegurarEsqueleto();
                tienePosPrevia = true;
                posPreviaMundo = RaizEsqueleto.position;
                AplicarEstadoActual(registrarMedidas: false, dt: 0f);
            }
        }

        void OnDisable()
        {
            DesuscribirCesta();
            LiberarSonidos();
        }

        void LateUpdate()
        {
            if (!cesta) return;
            if (!Application.isPlaying && !fijadoParaCaptura) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Avanzar(Mathf.Min(Time.deltaTime, 0.1f));
            ultimoCosteMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        }

        /// <summary>
        /// Avanza el estado físico (peso, trecho caminado, suspensión de manos) y aplica el gesto sobre la pose
        /// ya evaluada por el comportamiento del mundo. Nunca dispara por reloj.
        /// </summary>
        public void Avanzar(float dt)
        {
            if (!cesta) return;
            AsegurarEsqueleto();

            if (fijadoParaCaptura)
            {
                enGesto = tiempoFijadoCaptura > 0.001f && tiempoFijadoCaptura < duracionGestoActual - 0.001f;
                tiempoEnGesto = tiempoFijadoCaptura;
                AplicarEstadoActual(registrarMedidas: false, dt: 0f);
                return;
            }

            if (azar == null) InicializarEstadoUso(semillaVariacion);

            float paso = Mathf.Max(0f, dt);
            if (enfriamientoRestante > 0f)
                enfriamientoRestante = Mathf.Max(0f, enfriamientoRestante - paso);

            // Actualiza suavemente el paso visual de cadera izquierda a derecha.
            if (relojTransicionLado < DuracionPasoDeLado)
            {
                relojTransicionLado = Mathf.Min(DuracionPasoDeLado, relojTransicionLado + paso);
                float uLado = Mathf.SmoothStep(0f, 1f, relojTransicionLado / DuracionPasoDeLado);
                ladoVisual = Mathf.Lerp(ladoInicioTransicion, signoLadoCesta, uLado);
            }
            else
            {
                ladoVisual = signoLadoCesta;
            }

            // 1. Comprueba si las manos están ocupadas en otra acción (pose cooptada, despertar, coreografía o uso externo).
            bool manosOcupadas = EvaluarManosOcupadas(out string motivoSusp);
            suspendidoPorOtraAccion = manosOcupadas;
            motivoSuspensionActual = manosOcupadas ? motivoSusp : string.Empty;

            if (manosOcupadas)
            {
                if (enGesto)
                    IniciarCesionPorSuspension();
            }

            // 2. Registra el desplazamiento real en XZ (solo al caminar; descarta teletransportes > 1,5 m/f).
            RegistrarDesplazamientoReal();

            if (cediendoPorSuspension)
            {
                tiempoCesion += paso;
                if (tiempoCesion >= DuracionCesionSuspension)
                {
                    cediendoPorSuspension = false;
                    pesoGestoActual = 0f;
                    tensionTironActual = 0f;
                    rotInterrupcion.Clear();
                }
            }
            else if (!manosOcupadas)
            {
                if (!enGesto)
                {
                    // Disparo por trecho caminado y peso real de la cesta (nunca por reloj en reposo).
                    if (enfriamientoRestante <= 0f && desgasteNudo >= umbralDesgasteActual)
                    {
                        if (IntentarIniciarPorUso(MotivoGestoNudo.TrasCaminarUnTrecho, tironesForzados: 0))
                        {
                            trechoRecorrido = 0f;
                            desgasteNudo = 0f;
                            umbralDesgasteActual = SortearUmbralDesgaste();
                        }
                    }
                }
                else
                {
                    AvanzarGestoActivo(paso);
                }
            }

            AplicarEstadoActual(registrarMedidas: enGesto && !cediendoPorSuspension, dt: paso);
        }

        void AvanzarGestoActivo(float paso)
        {
            tiempoEnGesto += paso;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (!reducir)
            {
                if (!sonidoLanzadoEnGesto && tiempoEnGesto >= FinApoyoCadera)
                {
                    sonidoLanzadoEnGesto = true;
                    ReproducirSonidoNudo(tironesEnGestoActual);
                }
                if (!tiron1Registrado && tiempoEnGesto >= (InicioTiron1 + FinTiron1) * 0.5f)
                {
                    tiron1Registrado = true;
                    tironesRealizados++;
                }
                if (tironesEnGestoActual >= 2 && !tiron2Registrado && tiempoEnGesto >= (InicioTiron2 + FinTiron2) * 0.5f)
                {
                    tiron2Registrado = true;
                    tironesRealizados++;
                }
            }
            else if (!sonidoLanzadoEnGesto && tiempoEnGesto >= FundidoReducidoEntrada)
            {
                sonidoLanzadoEnGesto = true;
                ReproducirSonidoNudo(1);
            }

            if (tiempoEnGesto >= duracionGestoActual)
            {
                duracionesRegistradas.Add(duracionGestoActual);
                gestosCompletados++;
                enGesto = false;
                tiempoEnGesto = 0f;
                tensionTironActual = 0f;
                pesoGestoActual = 0f;
                composicionReducidaActual = 0;
                tieneTwistPrevio = false;
                tienePoseSalidaSostenedor = false;
                tienePoseSalidaPulgar = false;
                enfriamientoRestante = EnfriamientoTrecho;
            }
        }

        bool IntentarIniciarPorUso(MotivoGestoNudo motivo, int tironesForzados)
        {
            if (!cesta) return false;
            AsegurarEsqueleto();

            bool manosOcupadas = EvaluarManosOcupadas(out string motivoSusp);
            suspendidoPorOtraAccion = manosOcupadas;
            motivoSuspensionActual = manosOcupadas ? motivoSusp : string.Empty;
            if (manosOcupadas) return false;

            int tirones = DecidirCantidadTirones(motivo, tironesForzados);
            tironesEnGestoActual = tirones;
            duracionGestoActual = tirones == 1 ? DuracionUnTiron : DuracionDosTirones;
            ultimoMotivo = motivo;
            motivosRegistrados.Add(motivo);
            tironesRegistrados.Add(tirones);

            enGesto = true;
            cediendoPorSuspension = false;
            tiempoEnGesto = 0f;
            tiron1Registrado = false;
            tiron2Registrado = false;
            sonidoLanzadoEnGesto = false;
            compReducidaCongelada = false;
            tieneTwistPrevio = false;
            tienePoseSalidaSostenedor = false;
            tienePoseSalidaPulgar = false;
            tieneUltimoAplicado = false;
            rotFijaReducida.Clear();
            return true;
        }

        int DecidirCantidadTirones(MotivoGestoNudo motivo, int tironesForzados)
        {
            if (tironesForzados == 1 || tironesForzados == 2)
                return tironesForzados;

            azar ??= new System.Random(semillaVariacion);
            EstadoCestaRemendada est = cesta ? cesta.Estado : EstadoCestaRemendada.Vacia;

            switch (est)
            {
                case EstadoCestaRemendada.Vacia:
                    // Ligera: el nudo apenas cede; un tirón breve basta salvo tras un tramo muy largo.
                    if (motivo == MotivoGestoNudo.TrasCaminarUnTrecho && desgasteNudo > 7.6f)
                        return 2;
                    return 1;

                case EstadoCestaRemendada.ConCarga:
                    // Cargada: el peso tira del asa rota y exige dos tirones cortos para ceñirla.
                    return 2;

                case EstadoCestaRemendada.ConRemiendoExtra:
                    // Remiendo nuevo más tirante: dos tirones tras caminar o cargar; 1 o 2 al coger/cambiar de lado.
                    if (motivo == MotivoGestoNudo.TrasCaminarUnTrecho || motivo == MotivoGestoNudo.PorPesoDeCarga)
                        return 2;
                    return azar.NextDouble() < 0.55 ? 1 : 2;

                default:
                    return 2;
            }
        }

        void IniciarCesionPorSuspension()
        {
            rotInterrupcion.Clear();
            if (tieneUltimoAplicado && rotUltimoAplicado.Count > 0)
            {
                foreach (KeyValuePair<Transform, Quaternion> kv in rotUltimoAplicado)
                    rotInterrupcion[kv.Key] = kv.Value;
                posCaderaInterrupcion = posCaderaUltimoAplicado;
                posCestaInterrupcion = posCestaUltimoAplicado;
                rotCestaInterrupcion = rotCestaUltimoAplicado;
            }
            else
            {
                foreach (Transform t in TodosLosHuesosTocados())
                    if (t) rotInterrupcion[t] = t.localRotation;
                if (hCadera) posCaderaInterrupcion = hCadera.localPosition;
                posCestaInterrupcion = cesta.transform.localPosition;
                rotCestaInterrupcion = cesta.transform.localRotation;
            }

            enGesto = false;
            tiempoEnGesto = 0f;
            cediendoPorSuspension = true;
            tiempoCesion = 0f;
            compReducidaCongelada = false;
            tieneTwistPrevio = false;
            tienePoseSalidaSostenedor = false;
            tienePoseSalidaPulgar = false;
            tieneUltimoAplicado = false;
        }

        void RegistrarDesplazamientoReal()
        {
            Vector3 actual = RaizEsqueleto.position;
            if (!tienePosPrevia)
            {
                tienePosPrevia = true;
                posPreviaMundo = actual;
                return;
            }

            Vector2 delta = new Vector2(actual.x - posPreviaMundo.x, actual.z - posPreviaMundo.z);
            posPreviaMundo = actual;
            float dist = delta.magnitude;
            if (dist > 0.0005f && dist < 1.5f)
            {
                trechoRecorrido += dist;
                desgasteNudo += dist * (cesta ? cesta.PesoRelativo : 1f);
            }
        }

        void AlCambiarEstadoDeCesta(EstadoCestaRemendada anterior, EstadoCestaRemendada nuevo)
        {
            if (!Application.isPlaying || fijadoParaCaptura) return;
            float pesoAnt = PesoDeEstado(anterior);
            float pesoNuevo = PesoDeEstado(nuevo);
            if (pesoNuevo > pesoAnt + 0.1f && !enGesto && !cediendoPorSuspension)
                IntentarIniciarPorUso(MotivoGestoNudo.PorPesoDeCarga, tironesForzados: 0);
        }

        static float PesoDeEstado(EstadoCestaRemendada est) => est switch
        {
            EstadoCestaRemendada.Vacia => 0.55f,
            EstadoCestaRemendada.ConCarga => 1.35f,
            EstadoCestaRemendada.ConRemiendoExtra => 1.15f,
            _ => 0.85f,
        };

        bool EvaluarManosOcupadas(out string motivo)
        {
            if (suspensionManual)
            {
                motivo = "suspension-manual";
                return true;
            }
            if (fuentesSuspension.Count > 0)
            {
                motivo = "accion-externa";
                return true;
            }
            if (CondicionManosOcupadas != null && CondicionManosOcupadas())
            {
                motivo = "condicion-externa";
                return true;
            }

            EnlazarComportamientos();
            if (compMundo1 && compMundo1.Libertad < 0.99f)
            {
                motivo = "pose-cooptada-o-despertar";
                return true;
            }
            if (compMundo2 && compMundo2.Libertad < 0.99f)
            {
                motivo = "pose-cooptada-o-despertar";
                return true;
            }
            if (compMundo3)
            {
                if (compMundo3.CoreografiaActiva)
                {
                    motivo = "coreografia-mundo3";
                    return true;
                }
                if (compMundo3.Libertad < 0.99f)
                {
                    motivo = "pose-cooptada-o-despertar";
                    return true;
                }
            }
            if (compMundo4 && compMundo4.Libertad < 0.99f)
            {
                motivo = "pose-cooptada-o-despertar";
                return true;
            }
            if (compMundo5 && compMundo5.Libertad < 0.99f)
            {
                motivo = "pose-cooptada-o-despertar";
                return true;
            }
            if (figuranteMercado && (figuranteMercado.Hablando || figuranteMercado.Postura == PosturaFigurante.Pintando))
            {
                motivo = "figurante-mercado";
                return true;
            }
            if (compradorMercado)
            {
                EstadoComprador estC = compradorMercado.Estado;
                if (estC == EstadoComprador.ObservandoPuesto
                    || estC == EstadoComprador.ReaccionandoContenta
                    || estC == EstadoComprador.ReaccionandoDefraudada
                    || compradorMercado.EnParadaDePista)
                {
                    motivo = "comprador-mercado";
                    return true;
                }
            }

            motivo = string.Empty;
            return false;
        }

        void AplicarEstadoActual(bool registrarMedidas, float dt)
        {
            if (!cesta) return;
            AsegurarEsqueleto();
            Transform raiz = RaizEsqueleto;

            // Cesión suave tras interrupción por otra acción de manos: vuelve sin saltos a la pose viva.
            if (cediendoPorSuspension)
            {
                float uCesion = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempoCesion / DuracionCesionSuspension));
                pesoGestoActual = uCesion;
                tensionTironActual = 0f;

                if (hCadera)
                    hCadera.localPosition = Vector3.Lerp(hCadera.localPosition, posCaderaInterrupcion, uCesion);
                foreach (KeyValuePair<Transform, Quaternion> kv in rotInterrupcion)
                    if (kv.Key) kv.Key.localRotation = Quaternion.Slerp(kv.Key.localRotation, kv.Value, uCesion);

                cesta.AplicarTiron(0f);
                PosicionarCesta(raiz, 0f, 0f);
                cesta.transform.localPosition = Vector3.Lerp(cesta.transform.localPosition, posCestaInterrupcion, uCesion);
                cesta.transform.localRotation = Quaternion.Slerp(cesta.transform.localRotation, rotCestaInterrupcion, uCesion);
                distanciaPulgarANudoActual = Vector3.Distance(PosicionPulgarMundo, cesta.PuntoNudoMundo);
                return;
            }

            // Si está suspendido, no toca ningún hueso ni oculta las herramientas de la otra acción.
            if (suspendidoPorOtraAccion)
            {
                pesoGestoActual = 0f;
                tensionTironActual = 0f;
                composicionReducidaActual = 0;
                if (despejarObjetosEnManos && !(compMundo3 && compMundo3.CoreografiaActiva))
                {
                    if (hObjetoI) hObjetoI.localScale = Vector3.one;
                    if (hObjetoD) hObjetoD.localScale = Vector3.one;
                }
                cesta.AplicarTiron(0f);
                PosicionarCesta(raiz, 0f, 0f);
                distanciaPulgarANudoActual = Vector3.Distance(PosicionPulgarMundo, cesta.PuntoNudoMundo);
                return;
            }

            // Despeja objetos integrados en las manos que estorbarían a la cesta o al pulgar.
            if (despejarObjetosEnManos)
            {
                if (hObjetoI) hObjetoI.localScale = Vector3.one * 0.001f;
                if (hObjetoD) hObjetoD.localScale = Vector3.one * 0.001f;
            }

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            enModoReducido = reducir;

            float finContacto = tironesEnGestoActual == 1 ? FinContactoUnTiron : FinContactoDosTirones;
            float durTotal = duracionGestoActual;
            float salidaReducidaInicio = Mathf.Max(FundidoReducidoEntrada + 0.4f, durTotal - FundidoReducidoSalidaMargen);

            float pesoCadera;
            float pesoCuerpo;
            float pesoSostenedor;
            float pesoPulgar;
            float tension;
            float faseRecorridoPulgar;
            bool ventanaContacto;

            if (!enGesto)
            {
                pesoCadera = 0f;
                pesoCuerpo = 0f;
                pesoSostenedor = 0f;
                pesoPulgar = 0f;
                tension = 0f;
                faseRecorridoPulgar = 0f;
                ventanaContacto = false;
                composicionReducidaActual = 0;
            }
            else if (reducir)
            {
                float u;
                if (tiempoEnGesto < FundidoReducidoEntrada)
                {
                    u = Mathf.SmoothStep(0f, 1f, tiempoEnGesto / FundidoReducidoEntrada);
                    composicionReducidaActual = u >= 0.5f ? 1 : 0;
                }
                else if (tiempoEnGesto <= salidaReducidaInicio)
                {
                    u = 1f;
                    composicionReducidaActual = 1;
                }
                else
                {
                    float tSal = (tiempoEnGesto - salidaReducidaInicio) / Mathf.Max(durTotal - salidaReducidaInicio, 0.01f);
                    u = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tSal));
                    composicionReducidaActual = u >= 0.5f ? 1 : 0;
                }

                pesoCadera = u;
                pesoCuerpo = u;
                pesoSostenedor = u;
                pesoPulgar = u;
                tension = 0f;
                faseRecorridoPulgar = 0f;
                ventanaContacto = u >= 0.999f;
            }
            else
            {
                composicionReducidaActual = 0;
                float t = tiempoEnGesto;

                float entradaCadera = Suave(t, 0.00f, FinApoyoCadera);
                float salidaCadera = 1f - Suave(t, finContacto, durTotal);
                pesoCadera = Mathf.Min(entradaCadera, salidaCadera);

                float entradaCuerpo = Suave(t, 0.02f, 0.54f);
                float salidaCuerpo = 1f - Suave(t, finContacto, durTotal);
                pesoCuerpo = Mathf.Min(entradaCuerpo, salidaCuerpo);

                float entradaSost = Suave(t, 0.00f, FinApoyoCadera);
                float salidaSost = 1f - Suave(t, finContacto, durTotal);
                pesoSostenedor = Mathf.Min(entradaSost, salidaSost);

                float entradaPulgar = Suave(t, 0.04f, InicioContactoPulgar);
                float salidaPulgar = 1f - Suave(t, finContacto, durTotal);
                pesoPulgar = Mathf.Min(entradaPulgar, salidaPulgar);

                // Paso táctil breve del pulgar sobre el nudo (0,55..1,04 s).
                if (t >= InicioContactoPulgar && t <= InicioTiron1)
                {
                    float p = (t - InicioContactoPulgar) / (InicioTiron1 - InicioContactoPulgar);
                    faseRecorridoPulgar = Mathf.Sin(p * Mathf.PI);
                }
                else
                {
                    faseRecorridoPulgar = 0f;
                }

                // Uno o dos tirones cortos según el peso y el momento.
                float t1 = PulsoTiron(t, InicioTiron1, FinTiron1);
                float t2 = tironesEnGestoActual >= 2 ? PulsoTiron(t, InicioTiron2, FinTiron2) * 1.12f : 0f;
                tension = Mathf.Clamp01(Mathf.Max(t1, t2));
                ventanaContacto = t >= InicioContactoPulgar && t <= finContacto;
            }

            pesoGestoActual = Mathf.Max(pesoCadera, pesoPulgar);
            tensionTironActual = tension;

            // Selección simétrica de cadena sostenedora y cadena del pulgar según el lado actual de la cesta.
            bool cestaEnIzquierda = signoLadoCesta < 0f;
            Transform brazoS = cestaEnIzquierda ? hBrazoI : hBrazoD;
            Transform antS = cestaEnIzquierda ? hAntebrazoI : hAntebrazoD;
            Transform manoS = cestaEnIzquierda ? hManoI : hManoD;
            Vector3 offsetPalmaS = cestaEnIzquierda ? offsetLocalPalmaI : offsetLocalPalmaD;

            Transform brazoP = cestaEnIzquierda ? hBrazoD : hBrazoI;
            Transform antP = cestaEnIzquierda ? hAntebrazoD : hAntebrazoI;
            Transform manoP = cestaEnIzquierda ? hManoD : hManoI;
            Vector3 offsetPulgarP = cestaEnIzquierda ? offsetLocalPulgarD : offsetLocalPulgarI;
            Vector3 ejePulgarP = cestaEnIzquierda ? ejePulgarLocalD : ejePulgarLocalI;
            Vector3 ejeDedosP = cestaEnIzquierda ? ejeDedosLocalD : ejeDedosLocalI;

            bool congelarEnMesetaReducida = enGesto && reducir && pesoCadera >= 0.999f;
            if (!congelarEnMesetaReducida)
            {
                if (!enGesto || !reducir)
                {
                    compReducidaCongelada = false;
                    rotFijaReducida.Clear();
                }

                if (pesoCuerpo > 0.0001f)
                    AplicarPesoYMirada(raiz, pesoCuerpo, tension);

                cesta.AplicarTiron(tension);
                Vector3 nudoEnCaderaMundo = PosicionarCesta(raiz, pesoCadera, tension);

                bool enSalida = enGesto && (reducir ? tiempoEnGesto > salidaReducidaInicio : tiempoEnGesto > finContacto);

                // Brazo sostenedor (mantiene la cesta contra la cadera; al soltar regresa en geodésica limpia).
                if (pesoSostenedor > 0.0001f && brazoS && antS && manoS)
                {
                    if (enSalida && tienePoseSalidaSostenedor)
                    {
                        brazoS.localRotation = Quaternion.Slerp(brazoS.localRotation, salidaBrazoS, pesoSostenedor);
                        antS.localRotation = Quaternion.Slerp(antS.localRotation, salidaAntS, pesoSostenedor);
                        manoS.localRotation = Quaternion.Slerp(manoS.localRotation, salidaManoS, pesoSostenedor);
                    }
                    else
                    {
                        Vector3 objPalma = cestaEnIzquierda ? cesta.PuntoAsaMundo : cesta.PuntoAsaOpuestoMundo;
                        Vector3 poloS = raiz.TransformPoint(new Vector3(signoLadoCesta * 0.54f, alturaCaderaLocal + 0.06f, -0.38f));
                        ResolverIkConOffset(brazoS, antS, manoS, offsetPalmaS, objPalma, poloS, pesoSostenedor,
                            iteraciones: 4, orientarPulgar: false, ejePulgarLoc: Vector3.zero, ejeDedosLoc: Vector3.zero, raiz: raiz);
                        if (pesoSostenedor >= 0.999f)
                        {
                            salidaBrazoS = brazoS.localRotation;
                            salidaAntS = antS.localRotation;
                            salidaManoS = manoS.localRotation;
                            tienePoseSalidaSostenedor = true;
                        }
                    }
                }

                // Brazo del pulgar (lleva la punta real del pulgar al nudo; al soltar regresa en geodésica limpia).
                if (pesoPulgar > 0.0001f && brazoP && antP && manoP)
                {
                    if (enSalida && tienePoseSalidaPulgar)
                    {
                        brazoP.localRotation = Quaternion.Slerp(brazoP.localRotation, salidaBrazoP, pesoPulgar);
                        antP.localRotation = Quaternion.Slerp(antP.localRotation, salidaAntP, pesoPulgar);
                        manoP.localRotation = Quaternion.Slerp(manoP.localRotation, salidaManoP, pesoPulgar);
                    }
                    else
                    {
                        Vector3 nudoMundo = pesoCadera >= 0.999f ? cesta.PuntoNudoMundo : nudoEnCaderaMundo;
                        Vector3 barrido = cesta.transform.TransformDirection(new Vector3(0.005f, 0.010f, -0.005f)) * faseRecorridoPulgar;
                        Vector3 objetivoPulgar = nudoMundo + barrido;
                        Vector3 poloP = raiz.TransformPoint(new Vector3(-signoLadoCesta * 0.48f, alturaCaderaLocal - 0.12f, cestaEnIzquierda ? 0.34f : 0.44f));

                        ResolverIkConOffset(brazoP, antP, manoP, offsetPulgarP, objetivoPulgar, poloP, pesoPulgar,
                            iteraciones: 8, orientarPulgar: true, ejePulgarLoc: ejePulgarP, ejeDedosLoc: ejeDedosP, raiz: raiz);
                        if (pesoPulgar >= 0.999f)
                        {
                            salidaBrazoP = brazoP.localRotation;
                            salidaAntP = antP.localRotation;
                            salidaManoP = manoP.localRotation;
                            tienePoseSalidaPulgar = true;
                        }
                    }
                }
            }
            else if (!compReducidaCongelada)
            {
                AplicarPesoYMirada(raiz, 1f, 0f);
                cesta.AplicarTiron(0f);
                PosicionarCesta(raiz, 1f, 0f);

                if (brazoS && antS && manoS)
                {
                    Vector3 objPalma = cestaEnIzquierda ? cesta.PuntoAsaMundo : cesta.PuntoAsaOpuestoMundo;
                    Vector3 poloS = raiz.TransformPoint(new Vector3(signoLadoCesta * 0.54f, alturaCaderaLocal + 0.06f, -0.38f));
                    ResolverIkConOffset(brazoS, antS, manoS, offsetPalmaS, objPalma, poloS, 1f,
                        iteraciones: 4, orientarPulgar: false, ejePulgarLoc: Vector3.zero, ejeDedosLoc: Vector3.zero, raiz: raiz);
                    salidaBrazoS = brazoS.localRotation;
                    salidaAntS = antS.localRotation;
                    salidaManoS = manoS.localRotation;
                    tienePoseSalidaSostenedor = true;
                }
                if (brazoP && antP && manoP)
                {
                    Vector3 poloP = raiz.TransformPoint(new Vector3(-signoLadoCesta * 0.48f, alturaCaderaLocal - 0.12f, 0.34f));
                    ResolverIkConOffset(brazoP, antP, manoP, offsetPulgarP, cesta.PuntoNudoMundo, poloP, 1f,
                        iteraciones: 8, orientarPulgar: true, ejePulgarLoc: ejePulgarP, ejeDedosLoc: ejeDedosP, raiz: raiz);
                    salidaBrazoP = brazoP.localRotation;
                    salidaAntP = antP.localRotation;
                    salidaManoP = manoP.localRotation;
                    tienePoseSalidaPulgar = true;
                }

                CapturarInstantaneaReducida();
                compReducidaCongelada = true;
            }
            else
            {
                AplicarInstantaneaReducida();
                cesta.AplicarTiron(0f);
            }

            distanciaPulgarANudoActual = Vector3.Distance(PosicionPulgarMundo, cesta.PuntoNudoMundo);
            if (enGesto)
                GuardarUltimoAplicado();
            else
                tieneUltimoAplicado = false;

            if (registrarMedidas && ventanaContacto)
            {
                muestrasContactoEnGesto++;
                if (distanciaPulgarANudoActual < minDistanciaPulgarANudo)
                    minDistanciaPulgarANudo = distanciaPulgarANudoActual;
                if (distanciaPulgarANudoActual > maxDistanciaContactoEnGesto)
                    maxDistanciaContactoEnGesto = distanciaPulgarANudoActual;
            }
        }

        void AplicarPesoYMirada(Transform raiz, float peso, float tension)
        {
            if (hCadera)
            {
                Vector3 despMundo = raiz.TransformDirection(new Vector3(signoLadoCesta * 0.018f * peso, -0.006f * peso, 0.004f * peso));
                Vector3 despPadre = hCadera.parent ? hCadera.parent.InverseTransformDirection(despMundo) : despMundo;
                hCadera.localPosition += despPadre;
                AplicarRotacionEnRaiz(hCadera, raiz, new Vector3(1.2f, signoLadoCesta * 3.5f, -signoLadoCesta * 2.8f) * peso);
            }

            AplicarRotacionEnRaiz(hColumna, raiz, new Vector3(1.8f, signoLadoCesta * 7.5f, signoLadoCesta * 1.8f) * peso);
            AplicarRotacionEnRaiz(hPecho, raiz, new Vector3(2.2f, signoLadoCesta * 9.5f, signoLadoCesta * 1.5f) * peso);

            float gestoTiron = tension * 3.0f;
            AplicarRotacionEnRaiz(hCuello, raiz, new Vector3(3.5f + gestoTiron * 0.35f, signoLadoCesta * 7.0f, signoLadoCesta * 2.0f) * peso);
            AplicarRotacionEnRaiz(hCabeza, raiz, new Vector3(8.5f + gestoTiron, signoLadoCesta * 11.0f, signoLadoCesta * 3.0f) * peso);
        }

        Vector3 PosicionarCesta(Transform raiz, float pesoCadera, float tension)
        {
            bool enIzquierda = signoLadoCesta < 0f;
            float radioCadera = enIzquierda ? radioCaderaIzq : radioCaderaDer;
            float xSuperficieCadera = signoLadoCesta * (radioCadera + 0.036f);
            Vector3 caderaLocalCesta = cesta.PuntoCaderaLocal;

            float xCentroCadera = xSuperficieCadera + signoLadoCesta * (Mathf.Abs(caderaLocalCesta.x) * 0.96f);
            float yCentroCadera = alturaCaderaLocal - caderaLocalCesta.y - 0.070f;
            float zAdelantoTorso = 0f;
            if (hColumna)
                zAdelantoTorso = Mathf.Max(0f, raiz.InverseTransformPoint(hColumna.position).z);
            if (hPecho)
                zAdelantoTorso = Mathf.Max(zAdelantoTorso, raiz.InverseTransformPoint(hPecho.position).z * 0.78f);
            zAdelantoTorso = Mathf.Clamp(zAdelantoTorso, 0f, 0.14f);
            float zCentroCadera = (enIzquierda ? 0.122f : 0.155f) + zAdelantoTorso;

            // Rotación en cadera: en izquierda recorta asa y puntas hacia -X; en derecha gira +86° en Y y -4° en Z
            // para que el nudo y las dos puntas desiguales sobresalgan limpiamente hacia fuera-delante (+X, +Z).
            Quaternion rotReposo = enIzquierda
                ? Quaternion.Euler(2f, 2f, 3f)
                : Quaternion.Euler(2f, 84f, -2f);
            Quaternion rotCadera = enIzquierda
                ? Quaternion.Euler(-3f + tension * 3.0f, 4f - tension * 3.5f, -14f + tension * 4.5f)
                : Quaternion.Euler(-3f + tension * 3.0f, 86f + tension * 3.5f, -4f - tension * 3.5f);

            Transform brazoPulgar = enIzquierda ? hBrazoD : hBrazoI;
            float largoBrazoP = enIzquierda ? largoBrazoD : largoBrazoI;
            float sepPulgar = enIzquierda ? sepMunecaPulgarD : sepMunecaPulgarI;

            if (brazoPulgar)
            {
                Vector3 hombroLocal = raiz.InverseTransformPoint(brazoPulgar.position);
                Vector3 nudoEstimado = new Vector3(xCentroCadera, yCentroCadera, zCentroCadera) + (rotCadera * cesta.PuntoNudoLocal);
                float alcanceMax = Mathf.Max(0.36f, largoBrazoP + sepPulgar * 0.72f) * 0.89f;
                Vector3 delta = nudoEstimado - hombroLocal;
                if (delta.magnitude > alcanceMax)
                {
                    Vector3 recortado = hombroLocal + delta.normalized * alcanceMax;
                    Vector3 corr = recortado - nudoEstimado;
                    xCentroCadera += corr.x * 0.85f;
                    yCentroCadera += corr.y * 0.65f;
                    zCentroCadera += corr.z * 0.85f;
                }
            }

            // En reposo la cesta cuelga algo más baja junto al costado elegido.
            float xReposoBase = (ladoVisual < 0f ? -(radioCaderaIzq + 0.012f + Mathf.Abs(caderaLocalCesta.x) * 0.96f)
                                                 : +(radioCaderaDer + 0.012f + Mathf.Abs(caderaLocalCesta.x) * 0.96f));
            float xReposo = Mathf.Lerp(-Mathf.Abs(xReposoBase), Mathf.Abs(xReposoBase), (ladoVisual + 1f) * 0.5f)
                          + ladoVisual * 0.025f;
            float yReposo = Mathf.Max(0.05f, alturaCaderaLocal - 0.32f);
            float zReposo = 0.040f + zAdelantoTorso * 0.70f + (1f - Mathf.Abs(ladoVisual)) * 0.14f; // rodea por delante al cambiar de cadera

            Transform manoSost = enIzquierda ? hManoI : hManoD;
            if (manoSost && Mathf.Abs(ladoVisual) > 0.95f)
            {
                Vector3 manoLoc = raiz.InverseTransformPoint(manoSost.position);
                float xSeguido = enIzquierda ? Mathf.Min(xReposo, manoLoc.x - 0.015f) : Mathf.Max(xReposo, manoLoc.x + 0.015f);
                float ySeguido = Mathf.Clamp(manoLoc.y - 0.36f, 0.05f, alturaCaderaLocal - 0.18f);
                float zSeguido = Mathf.Clamp(manoLoc.z + 0.02f, -0.04f, 0.14f);
                xReposo = Mathf.Lerp(xReposo, xSeguido, 0.40f);
                yReposo = Mathf.Lerp(yReposo, ySeguido, 0.50f);
                zReposo = Mathf.Lerp(zReposo, zSeguido, 0.50f);
            }

            Vector3 posCaderaFinal = new Vector3(xCentroCadera, yCentroCadera, zCentroCadera)
                                   + new Vector3(signoLadoCesta * 0.010f, 0.008f, 0.010f) * tension;
            Vector3 posLocal = Vector3.Lerp(new Vector3(xReposo, yReposo, zReposo), posCaderaFinal, pesoCadera);
            Quaternion rotLocal = Quaternion.Slerp(rotReposo, rotCadera, pesoCadera);
            cesta.transform.SetPositionAndRotation(raiz.TransformPoint(posLocal), raiz.rotation * rotLocal);

            return raiz.TransformPoint(posCaderaFinal + (rotCadera * cesta.PuntoNudoLocal));
        }

        readonly Transform[] huesosTocadosBuffer = new Transform[13];

        Transform[] TodosLosHuesosTocados()
        {
            huesosTocadosBuffer[0] = hCadera;
            huesosTocadosBuffer[1] = hColumna;
            huesosTocadosBuffer[2] = hPecho;
            huesosTocadosBuffer[3] = hCuello;
            huesosTocadosBuffer[4] = hCabeza;
            huesosTocadosBuffer[5] = hHombroD;
            huesosTocadosBuffer[6] = hBrazoD;
            huesosTocadosBuffer[7] = hAntebrazoD;
            huesosTocadosBuffer[8] = hManoD;
            huesosTocadosBuffer[9] = hHombroI;
            huesosTocadosBuffer[10] = hBrazoI;
            huesosTocadosBuffer[11] = hAntebrazoI;
            huesosTocadosBuffer[12] = hManoI;
            return huesosTocadosBuffer;
        }

        void GuardarUltimoAplicado()
        {
            rotUltimoAplicado.Clear();
            foreach (Transform t in TodosLosHuesosTocados())
                if (t) rotUltimoAplicado[t] = t.localRotation;
            if (hCadera) posCaderaUltimoAplicado = hCadera.localPosition;
            posCestaUltimoAplicado = cesta.transform.localPosition;
            rotCestaUltimoAplicado = cesta.transform.localRotation;
            tieneUltimoAplicado = true;
        }

        void CapturarInstantaneaReducida()
        {
            rotFijaReducida.Clear();
            foreach (Transform t in TodosLosHuesosTocados())
                if (t) rotFijaReducida[t] = t.localRotation;
            if (hCadera) posCaderaFijaReducida = hCadera.localPosition;
            posCestaFijaReducida = cesta.transform.localPosition;
            rotCestaFijaReducida = cesta.transform.localRotation;
        }

        void AplicarInstantaneaReducida()
        {
            if (hCadera) hCadera.localPosition = posCaderaFijaReducida;
            foreach (KeyValuePair<Transform, Quaternion> kv in rotFijaReducida)
                if (kv.Key) kv.Key.localRotation = kv.Value;
            cesta.transform.localPosition = posCestaFijaReducida;
            cesta.transform.localRotation = rotCestaFijaReducida;
        }

        void OrientarManoPulgarHaciaNudo(Transform mano, Vector3 ejePulgarLoc, Vector3 ejeDedosLoc, Transform raiz, Vector3 objetivoPulgarMundo)
        {
            if (!mano || ejePulgarLoc.sqrMagnitude < 1e-5f || ejeDedosLoc.sqrMagnitude < 1e-5f) return;

            Vector3 dedosDeseados = raiz.TransformDirection(new Vector3(signoLadoCesta * 0.55f, -0.78f, 0.28f)).normalized;
            Vector3 pulgarDeseado = raiz.TransformDirection(new Vector3(signoLadoCesta * 0.78f, 0.22f, 0.58f)).normalized;
            Vector3 haciaNudo = objetivoPulgarMundo - mano.position;
            if (haciaNudo.sqrMagnitude > 1e-5f)
                pulgarDeseado = (haciaNudo.normalized * 0.55f + pulgarDeseado * 0.45f).normalized;

            Vector3 locFwd = ejeDedosLoc.normalized;
            Vector3 locUp = ejePulgarLoc - locFwd * Vector3.Dot(ejePulgarLoc, locFwd);
            if (locUp.sqrMagnitude < 1e-4f) return;
            locUp.Normalize();

            Vector3 wUp = pulgarDeseado - dedosDeseados * Vector3.Dot(pulgarDeseado, dedosDeseados);
            if (wUp.sqrMagnitude < 1e-4f) return;
            wUp.Normalize();

            Quaternion baseLocal = Quaternion.LookRotation(locFwd, locUp);
            Quaternion baseMundo = Quaternion.LookRotation(dedosDeseados, wUp);
            mano.rotation = baseMundo * Quaternion.Inverse(baseLocal);
        }

        static void AplicarRotacionEnRaiz(Transform hueso, Transform raiz, Vector3 eulerEnRaiz)
        {
            if (!hueso || eulerEnRaiz.sqrMagnitude < 1e-6f) return;
            Quaternion rotMundoDelta = raiz.rotation * Quaternion.Euler(eulerEnRaiz) * Quaternion.Inverse(raiz.rotation);
            hueso.rotation = rotMundoDelta * hueso.rotation;
        }

        void ResolverIkConOffset(
            Transform brazo,
            Transform antebrazo,
            Transform mano,
            Vector3 offsetLocalEnMano,
            Vector3 objetivoPuntaMundo,
            Vector3 poloMundo,
            float peso,
            int iteraciones,
            bool orientarPulgar,
            Vector3 ejePulgarLoc,
            Vector3 ejeDedosLoc,
            Transform raiz)
        {
            if (!brazo || !antebrazo || !mano || peso <= 0.001f) return;

            Quaternion origBrazoLoc = brazo.localRotation;
            Quaternion origAntLoc = antebrazo.localRotation;
            Quaternion origManoLoc = mano.localRotation;

            Vector3 objetivoMuneca = objetivoPuntaMundo - (mano.TransformPoint(offsetLocalEnMano) - mano.position);
            for (int it = 0; it < iteraciones; it++)
            {
                ResolverIkDosHuesos(brazo, antebrazo, mano, objetivoMuneca, poloMundo, 1f);
                if (orientarPulgar)
                    OrientarManoPulgarHaciaNudo(mano, ejePulgarLoc, ejeDedosLoc, raiz, objetivoPuntaMundo);
                Vector3 puntaActual = mano.TransformPoint(offsetLocalEnMano);
                Vector3 error = objetivoPuntaMundo - puntaActual;
                if (error.sqrMagnitude < 4e-6f) break;
                objetivoMuneca += error * 0.88f;
            }

            if (orientarPulgar)
                DistribuirPronacionAntebrazo(antebrazo, mano, origAntLoc, origManoLoc);

            if (peso < 0.999f)
            {
                Quaternion resBrazoLoc = brazo.localRotation;
                Quaternion resAntLoc = antebrazo.localRotation;
                Quaternion resManoLoc = mano.localRotation;
                brazo.localRotation = Quaternion.Slerp(origBrazoLoc, resBrazoLoc, peso);
                antebrazo.localRotation = Quaternion.Slerp(origAntLoc, resAntLoc, peso);
                mano.localRotation = Quaternion.Slerp(origManoLoc, resManoLoc, peso);
            }
        }

        void DistribuirPronacionAntebrazo(Transform antebrazo, Transform mano, Quaternion origAntLoc, Quaternion origManoLoc)
        {
            Vector3 ejeAntebrazo = mano.localPosition.sqrMagnitude > 1e-6f ? mano.localPosition.normalized : Vector3.down;
            Quaternion qMano = mano.localRotation;
            Vector3 qv = new Vector3(qMano.x, qMano.y, qMano.z);
            Vector3 proj = ejeAntebrazo * Vector3.Dot(qv, ejeAntebrazo);
            Quaternion qTwist = new Quaternion(proj.x, proj.y, proj.z, qMano.w);
            if (Quaternion.Dot(qTwist, qTwist) < 1e-8f) return;

            qTwist.Normalize();
            if (qTwist.w < 0f)
                qTwist = new Quaternion(-qTwist.x, -qTwist.y, -qTwist.z, -qTwist.w);

            float angulo = 2f * Mathf.Acos(Mathf.Clamp(qTwist.w, -1f, 1f)) * Mathf.Rad2Deg;
            float signo = Vector3.Dot(new Vector3(qTwist.x, qTwist.y, qTwist.z), ejeAntebrazo) >= 0f ? 1f : -1f;
            float theta = signo * angulo;

            if (tieneTwistPrevio)
            {
                while (theta - ultimoTwist > 180f) theta -= 360f;
                while (theta - ultimoTwist < -180f) theta += 360f;
            }
            else
            {
                float mejorTheta = theta;
                float mejorPeorAng = float.PositiveInfinity;
                Quaternion antActual = antebrazo.localRotation;
                for (int c = 0; c < 3; c++)
                {
                    float cand = c == 0 ? theta : (c == 1 ? theta - 360f : theta + 360f);
                    if (Mathf.Abs(cand) > 210f) continue;
                    Quaternion qP = Quaternion.AngleAxis(cand * 0.55f, ejeAntebrazo);
                    float angAnt = Quaternion.Angle(origAntLoc, antActual * qP);
                    float angMano = Quaternion.Angle(origManoLoc, Quaternion.Inverse(qP) * qMano);
                    float peor = Mathf.Max(angAnt, angMano);
                    if (peor < mejorPeorAng)
                    {
                        mejorPeorAng = peor;
                        mejorTheta = cand;
                    }
                }
                theta = mejorTheta;
                tieneTwistPrevio = true;
            }
            ultimoTwist = theta;

            Quaternion qPronacion = Quaternion.AngleAxis(theta * 0.55f, ejeAntebrazo);
            antebrazo.localRotation = antebrazo.localRotation * qPronacion;
            mano.localRotation = Quaternion.Inverse(qPronacion) * qMano;
        }

        static void ResolverIkDosHuesos(
            Transform brazo, Transform antebrazo, Transform mano,
            Vector3 objetivoMundo, Vector3 poloMundo, float peso)
        {
            Vector3 a = brazo.position;
            Vector3 b = antebrazo.position;
            Vector3 c = mano.position;
            float l1 = Vector3.Distance(a, b);
            float l2 = Vector3.Distance(b, c);
            if (l1 < 0.01f || l2 < 0.01f) return;

            Vector3 hacia = objetivoMundo - a;
            float dist = hacia.magnitude;
            if (dist < 0.001f) return;

            Vector3 dir = hacia / dist;
            float dMin = Mathf.Abs(l1 - l2) + 0.015f;
            float dMax = (l1 + l2) - 0.003f;
            float d = Mathf.Clamp(dist, dMin, dMax);

            Vector3 pista = poloMundo - a;
            Vector3 plano = pista - dir * Vector3.Dot(pista, dir);
            if (plano.sqrMagnitude < 1e-5f)
            {
                plano = Vector3.Cross(dir, Vector3.up);
                if (plano.sqrMagnitude < 1e-5f) plano = Vector3.Cross(dir, Vector3.right);
            }
            plano.Normalize();

            float cosAlfa = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            float sinAlfa = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAlfa * cosAlfa));
            Vector3 bDeseado = a + (dir * cosAlfa + plano * sinAlfa) * l1;

            Vector3 v1Actual = (b - a).normalized;
            Vector3 v1Deseado = (bDeseado - a).normalized;
            Quaternion rotBrazo = Quaternion.FromToRotation(v1Actual, v1Deseado) * brazo.rotation;
            brazo.rotation = Quaternion.Slerp(brazo.rotation, rotBrazo, peso);

            Vector3 bNuevo = antebrazo.position;
            Vector3 cNuevo = mano.position;
            Vector3 v2Actual = (cNuevo - bNuevo).normalized;
            Vector3 v2Deseado = (objetivoMundo - bNuevo).normalized;
            if (v2Actual.sqrMagnitude > 1e-5f && v2Deseado.sqrMagnitude > 1e-5f)
            {
                Quaternion rotAntebrazo = Quaternion.FromToRotation(v2Actual, v2Deseado) * antebrazo.rotation;
                antebrazo.rotation = Quaternion.Slerp(antebrazo.rotation, rotAntebrazo, peso);
            }
        }

        void ReproducirSonidoNudo(int tirones)
        {
            bool unTiron = tirones == 1 && cesta && cesta.ClipsNudoUnTiron != null && cesta.ClipsNudoUnTiron.Length > 0;
            AudioClip[] clips = unTiron ? cesta.ClipsNudoUnTiron : (cesta ? cesta.ClipsNudo : null);
            if (clips == null || clips.Length == 0) return;

            int validos = 0;
            for (int i = 0; i < clips.Length; i++)
                if (clips[i]) validos++;
            if (validos == 0) return;

            azar ??= new System.Random(semillaVariacion);
            int previo = unTiron ? ultimoClipUnicoUsado : ultimoClipDobleUsado;
            int elegido = ElegirIndiceSinRepetir(clips, validos, previo);
            AudioClip clip = clips[elegido];
            if (!clip) return;

            if (unTiron) ultimoClipUnicoUsado = elegido;
            else ultimoClipDobleUsado = elegido;
            sonidosReproducidos++;
            ultimoNumeroTironesSonido = unTiron ? 1 : 2;

            if (!Application.isPlaying) return;
            AsegurarFuenteAudio();
            MemoriaSonido.AsegurarCargado(clip);
            fuenteAudio.pitch = 0.96f + (float)azar.NextDouble() * 0.08f;
            float vol = volumenSonido * MezcladorDeVolumen.Voces;
            if (vol > 0.001f)
                fuenteAudio.PlayOneShot(clip, vol);
        }

        int ElegirIndiceSinRepetir(AudioClip[] clips, int validos, int previo)
        {
            if (validos == 1)
            {
                for (int i = 0; i < clips.Length; i++)
                    if (clips[i]) return i;
            }
            for (int intento = 0; intento < 12; intento++)
            {
                int idx = azar.Next(clips.Length);
                if (clips[idx] && idx != previo)
                    return idx;
            }
            for (int i = 0; i < clips.Length; i++)
                if (clips[i] && i != previo) return i;
            return 0;
        }

        void AsegurarFuenteAudio()
        {
            if (fuenteAudio) return;
            fuenteAudio = GetComponent<AudioSource>();
            if (!fuenteAudio) fuenteAudio = gameObject.AddComponent<AudioSource>();
            fuenteAudio.playOnAwake = false;
            fuenteAudio.loop = false;
            fuenteAudio.spatialBlend = 0.85f;
            fuenteAudio.rolloffMode = AudioRolloffMode.Linear;
            fuenteAudio.minDistance = 1.6f;
            fuenteAudio.maxDistance = 14.0f;
        }

        void SuscribirCesta()
        {
            if (suscritoACesta || !cesta) return;
            cesta.AlCambiarEstado += AlCambiarEstadoDeCesta;
            suscritoACesta = true;
        }

        void DesuscribirCesta()
        {
            if (!suscritoACesta || !cesta) return;
            cesta.AlCambiarEstado -= AlCambiarEstadoDeCesta;
            suscritoACesta = false;
        }

        void RetenerSonidos()
        {
            LiberarSonidos();
            if (!cesta) return;
            RetenerLista(cesta.ClipsNudo);
            RetenerLista(cesta.ClipsNudoUnTiron);
        }

        void RetenerLista(AudioClip[] lista)
        {
            if (lista == null) return;
            for (int i = 0; i < lista.Length; i++)
            {
                AudioClip c = lista[i];
                if (!c) continue;
                MemoriaSonido.Retener(c);
                clipsRetenidos.Add(c);
            }
        }

        void LiberarSonidos()
        {
            for (int i = 0; i < clipsRetenidos.Count; i++)
                if (clipsRetenidos[i]) MemoriaSonido.Liberar(clipsRetenidos[i]);
            clipsRetenidos.Clear();
        }

        void InicializarEstadoUso(int semilla)
        {
            azar = new System.Random(semilla);
            trechoRecorrido = 0f;
            desgasteNudo = 0f;
            enfriamientoRestante = 0f;
            umbralDesgasteActual = SortearUmbralDesgaste();
        }

        float SortearUmbralDesgaste()
        {
            azar ??= new System.Random(semillaVariacion);
            // Umbral irregular en metros ponderados por peso (~4,1..6,3 m cargada; ~10..15 m vacía).
            double r = 0.5 * (azar.NextDouble() + azar.NextDouble());
            return 5.5f + (float)(r * 3.0);
        }

        EsqueletoPersonaje AsegurarEsqueleto()
        {
            if (esqueleto == null)
            {
                if (!raizEsqueleto) raizEsqueleto = transform;
                esqueleto = ObtenerEsqueletoDeRaiz(raizEsqueleto);
            }
            if (!hCadera) EnlazarHuesos();
            if (!comportamientosBuscados) EnlazarComportamientos();
            if (!metricasCalculadas) CalcularMetricasEsqueleto();
            return esqueleto;
        }

        void EnlazarComportamientos()
        {
            comportamientosBuscados = true;
            Transform raiz = RaizEsqueleto;
            compMundo1 = raiz.GetComponent<ComportamientoPersonaje>();
            compMundo2 = raiz.GetComponent<ComportamientoMundo2>();
            compMundo3 = raiz.GetComponent<ComportamientoMundo3>();
            compMundo4 = raiz.GetComponent<ComportamientoMundo4>();
            compMundo5 = raiz.GetComponent<ComportamientoMundo5>();
            figuranteMercado = raiz.GetComponent<FiguranteConversacion>();
            compradorMercado = raiz.GetComponent<CompradorDelMercado>();
        }

        void EnlazarHuesos()
        {
            if (esqueleto == null) return;
            hCadera = esqueleto.ObtenerTransform("Cadera");
            hColumna = esqueleto.ObtenerTransform("Columna");
            hPecho = esqueleto.ObtenerTransform("Pecho");
            hCuello = esqueleto.ObtenerTransform("Cuello");
            hCabeza = esqueleto.ObtenerTransform("Cabeza");

            hHombroD = esqueleto.ObtenerTransform("Hombro.D");
            hBrazoD = esqueleto.ObtenerTransform("Brazo.D");
            hAntebrazoD = esqueleto.ObtenerTransform("Antebrazo.D");
            hManoD = esqueleto.ObtenerTransform("Mano.D");
            hObjetoD = esqueleto.ObtenerTransform("Objeto.D");

            hHombroI = esqueleto.ObtenerTransform("Hombro.I");
            hBrazoI = esqueleto.ObtenerTransform("Brazo.I");
            hAntebrazoI = esqueleto.ObtenerTransform("Antebrazo.I");
            hManoI = esqueleto.ObtenerTransform("Mano.I");
            hObjetoI = esqueleto.ObtenerTransform("Objeto.I");
        }

        void CalcularMetricasEsqueleto()
        {
            metricasCalculadas = true;
            Transform raiz = RaizEsqueleto;

            signoLadoCesta = ladoInicial >= 0 ? 1f : -1f;
            ladoVisual = signoLadoCesta;
            relojTransicionLado = DuracionPasoDeLado;

            if (hCadera)
                alturaCaderaLocal = Mathf.Clamp(raiz.InverseTransformPoint(hCadera.position).y, 0.55f, 1.25f);

            if (hBrazoD && hAntebrazoD && hManoD)
                largoBrazoD = Vector3.Distance(hBrazoD.position, hAntebrazoD.position)
                            + Vector3.Distance(hAntebrazoD.position, hManoD.position);
            if (hBrazoI && hAntebrazoI && hManoI)
                largoBrazoI = Vector3.Distance(hBrazoI.position, hAntebrazoI.position)
                            + Vector3.Distance(hAntebrazoI.position, hManoI.position);

            offsetLocalPulgarD = new Vector3(0f, 0.11f, 0.05f);
            offsetLocalPulgarI = new Vector3(0f, 0.11f, 0.05f);
            offsetLocalPalmaD = new Vector3(0f, 0.08f, 0f);
            offsetLocalPalmaI = new Vector3(0f, 0.08f, 0f);
            ejePulgarLocalD = offsetLocalPulgarD.normalized;
            ejePulgarLocalI = offsetLocalPulgarI.normalized;
            ejeDedosLocalD = Vector3.up;
            ejeDedosLocalI = Vector3.up;
            sepMunecaPulgarD = offsetLocalPulgarD.magnitude;
            sepMunecaPulgarI = offsetLocalPulgarI.magnitude;
            radioCaderaIzq = 0.21f;
            radioCaderaDer = 0.21f;

            SkinnedMeshRenderer smr = raiz.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!smr || !smr.sharedMesh || !smr.sharedMesh.isReadable || smr.bones == null)
                return;

            Mesh mesh = smr.sharedMesh;
            Vector3[] verts = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            Matrix4x4[] bindposes = mesh.bindposes;
            Transform[] bones = smr.bones;
            if (verts == null || weights == null || weights.Length != verts.Length || bindposes == null)
                return;

            int idxManoD = hManoD ? Array.IndexOf(bones, hManoD) : -1;
            int idxAntD = hAntebrazoD ? Array.IndexOf(bones, hAntebrazoD) : -1;
            int idxManoI = hManoI ? Array.IndexOf(bones, hManoI) : -1;
            int idxAntI = hAntebrazoI ? Array.IndexOf(bones, hAntebrazoI) : -1;
            int idxPieD = esqueleto.ObtenerTransform("Pie.D") is Transform pD && pD ? Array.IndexOf(bones, pD) : -1;
            int idxCadera = hCadera ? Array.IndexOf(bones, hCadera) : -1;
            int idxColumna = hColumna ? Array.IndexOf(bones, hColumna) : -1;
            int idxFaldilla = esqueleto.ObtenerTransform("Faldilla") is Transform fal && fal ? Array.IndexOf(bones, fal) : -1;

            Vector3 upRest = Vector3.up;
            if (idxCadera >= 0 && hCabeza)
            {
                int idxCabeza = Array.IndexOf(bones, hCabeza);
                if (idxCabeza >= 0)
                {
                    Vector3 pCad = bindposes[idxCadera].inverse.MultiplyPoint3x4(Vector3.zero);
                    Vector3 pCab = bindposes[idxCabeza].inverse.MultiplyPoint3x4(Vector3.zero);
                    if ((pCab - pCad).sqrMagnitude > 0.04f)
                        upRest = (pCab - pCad).normalized;
                }
            }

            Vector3 fwdRest = Vector3.forward;
            if (idxPieD >= 0 && idxPieD < bindposes.Length)
            {
                Vector3 tobRest = bindposes[idxPieD].inverse.MultiplyPoint3x4(Vector3.zero);
                Vector3 sumaPunta = Vector3.zero;
                float mejorHoriz = 0f;
                for (int i = 0; i < verts.Length; i++)
                {
                    if (!PerteneceAHueso(weights[i], idxPieD)) continue;
                    Vector3 d = verts[i] - tobRest;
                    d -= upRest * Vector3.Dot(d, upRest);
                    float d2 = d.sqrMagnitude;
                    if (d2 > mejorHoriz)
                    {
                        mejorHoriz = d2;
                        sumaPunta = d;
                    }
                }
                if (mejorHoriz > 0.004f)
                    fwdRest = sumaPunta.normalized;
            }

            // 1. Mide pulgar y palma reales en AMBAS manos (para apretar el nudo en cadera izquierda o derecha).
            MedirManoEnMalla(verts, weights, bindposes, idxManoD, idxAntD, upRest, fwdRest,
                ref offsetLocalPulgarD, ref sepMunecaPulgarD, ref ejePulgarLocalD, ref ejeDedosLocalD, ref offsetLocalPalmaD);
            MedirManoEnMalla(verts, weights, bindposes, idxManoI, idxAntI, upRest, fwdRest,
                ref offsetLocalPulgarI, ref sepMunecaPulgarI, ref ejePulgarLocalI, ref ejeDedosLocalI, ref offsetLocalPalmaI);

            // 2. Mide ambos radios de cadera sobre la malla real (abrigos, ponchos y trajes ceñidos).
            if (idxCadera >= 0 && idxCadera < bindposes.Length)
            {
                Vector3 pCadRest = bindposes[idxCadera].inverse.MultiplyPoint3x4(Vector3.zero);
                float yCadRest = Vector3.Dot(pCadRest, upRest);
                Vector3 latIzqRest = Vector3.Cross(upRest, fwdRest).normalized;
                if (hBrazoI)
                {
                    int idxBrazoI = Array.IndexOf(bones, hBrazoI);
                    if (idxBrazoI >= 0)
                    {
                        Vector3 pBI = bindposes[idxBrazoI].inverse.MultiplyPoint3x4(Vector3.zero) - pCadRest;
                        if (Vector3.Dot(pBI, latIzqRest) < 0f) latIzqRest = -latIzqRest;
                    }
                }

                float maxIzq = 0.15f;
                float maxDer = 0.15f;
                for (int i = 0; i < verts.Length; i++)
                {
                    bool deTorso = PerteneceAHueso(weights[i], idxCadera)
                                || (idxColumna >= 0 && PerteneceAHueso(weights[i], idxColumna))
                                || (idxFaldilla >= 0 && PerteneceAHueso(weights[i], idxFaldilla));
                    if (!deTorso) continue;
                    float yV = Vector3.Dot(verts[i], upRest);
                    if (Mathf.Abs(yV - yCadRest) > 0.14f) continue;
                    float proy = Vector3.Dot(verts[i] - pCadRest, latIzqRest);
                    if (proy > maxIzq && proy < 0.42f) maxIzq = proy;
                    if (-proy > maxDer && -proy < 0.42f) maxDer = -proy;
                }
                radioCaderaIzq = Mathf.Clamp(maxIzq, 0.16f, 0.34f);
                radioCaderaDer = Mathf.Clamp(maxDer, 0.16f, 0.34f);
            }
        }

        static void MedirManoEnMalla(
            Vector3[] verts, BoneWeight[] weights, Matrix4x4[] bindposes,
            int idxMano, int idxAnt, Vector3 upRest, Vector3 fwdRest,
            ref Vector3 offsetPulgar, ref float sepPulgar, ref Vector3 ejePulgar, ref Vector3 ejeDedos, ref Vector3 offsetPalma)
        {
            if (idxMano < 0 || idxMano >= bindposes.Length) return;

            Matrix4x4 bp = bindposes[idxMano];
            Vector3 munecaRest = bp.inverse.MultiplyPoint3x4(Vector3.zero);
            Vector3 dirDedosRest = -upRest;
            if (idxAnt >= 0 && idxAnt < bindposes.Length)
            {
                Vector3 codoRest = bindposes[idxAnt].inverse.MultiplyPoint3x4(Vector3.zero);
                if ((munecaRest - codoRest).sqrMagnitude > 1e-4f)
                    dirDedosRest = (munecaRest - codoRest).normalized;
            }

            var mejoresScore = new float[4] { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
            var mejoresLocal = new Vector3[4];
            int encontrados = 0;

            Vector3 sumaPalma = Vector3.zero;
            int cuentaPalma = 0;

            for (int i = 0; i < verts.Length; i++)
            {
                if (!PerteneceAHueso(weights[i], idxMano)) continue;
                Vector3 pLoc = bp.MultiplyPoint3x4(verts[i]);
                float distLoc = pLoc.magnitude;
                if (distLoc >= 0.045f && distLoc <= 0.135f)
                {
                    sumaPalma += pLoc;
                    cuentaPalma++;
                }

                Vector3 rel = verts[i] - munecaRest;
                float uFrente = Vector3.Dot(rel, fwdRest);
                float uDedos = Vector3.Dot(rel, dirDedosRest);
                if (uDedos < 0.04f) continue;

                float score = uFrente - 0.28f * Mathf.Max(0f, uDedos - 0.145f);
                int idxMenor = 0;
                for (int k = 1; k < 4; k++)
                    if (mejoresScore[k] < mejoresScore[idxMenor]) idxMenor = k;

                if (score > mejoresScore[idxMenor])
                {
                    mejoresScore[idxMenor] = score;
                    mejoresLocal[idxMenor] = pLoc;
                    encontrados = Mathf.Min(4, encontrados + 1);
                }
            }

            if (encontrados > 0)
            {
                Vector3 promedio = Vector3.zero;
                for (int k = 0; k < encontrados; k++) promedio += mejoresLocal[k];
                offsetPulgar = promedio / encontrados;
                sepPulgar = offsetPulgar.magnitude;
                ejePulgar = sepPulgar > 1e-4f ? offsetPulgar.normalized : Vector3.up;
            }

            Vector3 dirDedosLoc = bp.MultiplyVector(dirDedosRest);
            ejeDedos = dirDedosLoc.sqrMagnitude > 1e-4f ? dirDedosLoc.normalized : Vector3.up;

            if (cuentaPalma > 0)
                offsetPalma = sumaPalma / cuentaPalma;
        }

        static bool PerteneceAHueso(in BoneWeight bw, int idx) =>
            idx >= 0 && ((bw.boneIndex0 == idx && bw.weight0 > 0.45f)
                      || (bw.boneIndex1 == idx && bw.weight1 > 0.45f));

        static float Suave(float t, float a, float b) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - a) / Mathf.Max(b - a, 0.001f)));

        static float PulsoTiron(float t, float inicio, float fin)
        {
            if (t <= inicio || t >= fin) return 0f;
            float u = (t - inicio) / (fin - inicio);
            return u < 0.38f
                ? Mathf.SmoothStep(0f, 1f, u / 0.38f)
                : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.38f) / 0.62f);
        }

        static EsqueletoPersonaje ObtenerEsqueletoDeRaiz(Transform raiz)
        {
            if (raiz.GetComponent<ComportamientoPersonaje>() is ComportamientoPersonaje c1 && c1) return c1.Esqueleto;
            if (raiz.GetComponent<ComportamientoMundo2>() is ComportamientoMundo2 c2 && c2) return c2.Esqueleto;
            if (raiz.GetComponent<ComportamientoMundo3>() is ComportamientoMundo3 c3 && c3) return c3.Esqueleto;
            if (raiz.GetComponent<ComportamientoMundo4>() is ComportamientoMundo4 c4 && c4) return c4.Esqueleto;
            if (raiz.GetComponent<ComportamientoMundo5>() is ComportamientoMundo5 c5 && c5) return c5.Esqueleto;
            return new EsqueletoPersonaje(raiz);
        }

        static Transform ResolverRaizDesdeEsqueleto(EsqueletoPersonaje esq)
        {
            Transform referencia = esq.ObtenerTransform("Cadera") ?? esq.Pecho ?? esq.Cabeza;
            if (!referencia) return null;
            Transform actual = referencia;
            while (actual)
            {
                if (actual.GetComponent<IComportamientoHabitante>() != null)
                    return actual;
                if (actual.GetComponentInChildren<SkinnedMeshRenderer>(true) != null && actual.parent == null)
                    return actual;
                actual = actual.parent;
            }
            return referencia.root;
        }
    }
}
