using System;
using PortSemblant.Juego;
using PortSemblant.Muelle;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace PortSemblant.Marco
{
    public enum EstadoActoFinal
    {
        Esperando = 0,
        Encuadrado = 1,
        AcercandoOtraFigura = 2,
        FundiendoAlPapel = 3,
        Completado = 4,
    }

    /// <summary>
    /// Imagen final en el extremo del muelle, rimada con la llegada del principio:
    /// la misma pared iluminada ahora con el cartel en blanco a la izquierda, el agua abierta
    /// donde la corriente curva el extremo libre del hilo atado en un arco abierto que solo se intuye
    /// desde el muelle, la protagonista de espaldas en el borde derecho y la figura que llega
    /// apareciendo primero como reflejo pintado sobre el agua y despues como figura de circulo abierto.
    /// </summary>
    [RequireComponent(typeof(SignoEncuadrable))]
    public sealed class ActoFinalMuelle : MonoBehaviour
    {
        public const string IdAnclaMuelle = "ancla-muelle";
        public const string IdExtremoAgua = "extremo-agua";

        const float MomentoInicioReflejo = 0.25f;
        const float MomentoInicioFigura = 3.60f;
        const float MomentoCambioComposicionReducida = 5.20f;

        [SerializeField] SignoEncuadrable encuadrable;
        [SerializeField] Transform cartelEnBlanco;
        [SerializeField] Renderer hojaCartelEnBlanco;
        [SerializeField] PuntoDeElemento puntoMuelle;
        [SerializeField] PuntoDeElemento puntoAgua;
        [SerializeField] Transform otraFigura;
        [SerializeField] FiguraEterea otraFiguraEterea;
        [SerializeField] ReflejoDeAguaMuelle reflejoOtraFigura;
        [SerializeField] float alturaAgua = -0.78f;
        [SerializeField] Vector3 posicionProtagonista = new(0.35f, 0.05f, -59.25f);
        [SerializeField] Vector3 origenOtraFigura = new(-29.5f, -0.78f, -53.8f);
        [SerializeField] Vector3 destinoOtraFigura = new(-11.2f, -0.78f, -59.0f);
        [SerializeField] float duracionAcercamiento = 12.0f;
        [SerializeField] float duracionFundido = 2.0f;
        [SerializeField] AudioClip clipAtarHiloFinal;
        [SerializeField] AudioClip clipReflejoLlega;

        GestorDeMundo gestor;
        CamaraCompuesta camaraCompuesta;
        Camera cam;
        HiloDeTinta hiloFigura;
        TrazadorDeTinta trazador;
        AudioSource fuenteSonido;

        EstadoActoFinal estado = EstadoActoFinal.Esperando;
        bool trazando;
        bool trazoPorToques;
        bool salioDelBolardoDuranteTrazo;
        float instantePulso;
        const float DuracionToque = 0.35f;
        bool modoRaton;
        string enfocadoId = IdAnclaMuelle;
        bool sobreAguaVisible;
        Vector3 puntoAguaVisibleMundo;
        Vector3 puntoLibreMundo;
        Vector2 ultimaPosRaton;
        bool ratonInicializado;
        int ignorarHastaFotograma = -1;
        bool navegacionNeutral = true;
        float enfriamientoSalto;
        bool saltoPendiente;
        readonly RaycastHit[] bufferRayoAgua = new RaycastHit[16];
        MeshFilter[] mallasCartelEnBlanco;

        LineRenderer lineaFinal;
        Material matLineaFinal;
        readonly Vector3[] bufferLinea = new Vector3[ArcoAguaCorriente.TotalSegmentos];
        Vector3 puntaAguaMundo;
        float tiempoSecuencia;
        float progresoFundido;
        bool reflejoRevelado;
        bool cuerpoOtraFiguraVisible;
        bool sonidoReflejoEmitido;
        float instanteAparicionReflejo = -1f;
        float instanteAparicionFigura = -1f;
        int composicionReducidaActual;
        bool pulsoCambioReducidoEmitido;
        Renderer[] renderersOtraFigura;

        InputAction accionTrazar;
        InputAction accionCancelar;
        InputAction accionPosRaton;
        InputAction accionDeltaRaton;
        InputAction accionNavegar;

        public event Action AlAtarLineaFinal;
        public event Action AlCompletarFinal;

        public SignoEncuadrable Encuadrable => encuadrable ? encuadrable : encuadrable = GetComponent<SignoEncuadrable>();
        public EstadoActoFinal Estado => estado;
        public Transform CartelEnBlanco => cartelEnBlanco;
        public Renderer HojaCartelEnBlanco => hojaCartelEnBlanco;
        public PuntoDeElemento PuntoMuelle => puntoMuelle;
        public PuntoDeElemento PuntoAgua => puntoAgua;
        public Transform OtraFigura => otraFigura;
        public FiguraEterea OtraFiguraEterea => otraFiguraEterea;
        public ReflejoDeAguaMuelle ReflejoOtraFigura => reflejoOtraFigura;
        public Vector3 PosicionProtagonistaFinal => posicionProtagonista;
        public float DuracionAcercamiento => duracionAcercamiento;
        public float DuracionFundido => duracionFundido;
        public float TiempoAcercamientoActual => tiempoSecuencia;
        public bool CartelEstaEnBlanco => cartelEnBlanco && cartelEnBlanco.gameObject.activeInHierarchy;
        public bool LineaAtadaYMuelleAbierto => estado >= EstadoActoFinal.AcercandoOtraFigura && lineaFinal && lineaFinal.enabled;
        public float LongitudLineaFinal => puntoMuelle ? Vector3.Distance(puntoMuelle.PosicionAnclaMundo, puntaAguaMundo) : 0f;
        public bool OtraFiguraVisible => otraFigura && otraFigura.gameObject.activeSelf;
        public bool OtraFiguraReflejoVisible => reflejoOtraFigura && reflejoOtraFigura.VisibleEnAgua;
        public bool OtraFiguraCuerpoVisible => cuerpoOtraFiguraVisible;
        public float InstanteAparicionReflejo => instanteAparicionReflejo;
        public float InstanteAparicionFigura => instanteAparicionFigura;
        public int ComposicionReducidaActual => composicionReducidaActual;
        public float ProgresoOtraFigura => duracionAcercamiento > 0.01f
            ? Mathf.Clamp01(tiempoSecuencia / duracionAcercamiento)
            : 1f;
        public string EnfocadoId => enfocadoId;
        public bool Trazando => trazando;
        public bool TrazoPorToques => trazoPorToques;

        /// <summary>Medida geometrica real del arco abierto que la corriente curva sobre los vertices de la linea.</summary>
        public MedidaArcoAgua MedirArcoCorrienteActual()
        {
            if (!lineaFinal || !lineaFinal.enabled || lineaFinal.positionCount < ArcoAguaCorriente.TotalSegmentos)
                return new MedidaArcoAgua(0f, 360f, 0f, 0f, 0f, 0f, 0);
            var reales = new Vector3[lineaFinal.positionCount];
            lineaFinal.GetPositions(reales);
            return ArcoAguaCorriente.MedirArcoEnAgua(reales, ArcoAguaCorriente.IndiceInicioAgua);
        }

        public void PrepararEstructura(
            SignoEncuadrable enc,
            Transform cartel,
            Renderer hojaBlanca,
            PuntoDeElemento pMuelle,
            PuntoDeElemento pAgua,
            Transform otraFig,
            FiguraEterea otraEt,
            Vector3 posProtag,
            Vector3 origenOtra,
            Vector3 destinoOtra,
            ReflejoDeAguaMuelle reflejoLlegada = null,
            float yAgua = -0.78f,
            AudioClip sonidoAtar = null,
            AudioClip sonidoReflejo = null)
        {
            encuadrable = enc;
            cartelEnBlanco = cartel;
            hojaCartelEnBlanco = hojaBlanca;
            puntoMuelle = pMuelle;
            puntoAgua = pAgua;
            otraFigura = otraFig;
            otraFiguraEterea = otraEt;
            reflejoOtraFigura = reflejoLlegada;
            alturaAgua = yAgua;
            posicionProtagonista = posProtag;
            origenOtraFigura = origenOtra;
            destinoOtraFigura = destinoOtra;
            clipAtarHiloFinal = sonidoAtar;
            clipReflejoLlega = sonidoReflejo;
            CachearMallasCartelEnBlanco();
        }

        public void Preparar(GestorDeMundo g)
        {
            gestor = g;
            camaraCompuesta = gestor ? gestor.Camara : FindAnyObjectByType<CamaraCompuesta>();
            cam = camaraCompuesta ? camaraCompuesta.GetComponent<Camera>() : Camera.main;
            hiloFigura = gestor && gestor.Figura ? gestor.Figura.GetComponentInChildren<HiloDeTinta>() : null;
            trazador = GetComponent<TrazadorDeTinta>() ?? gameObject.AddComponent<TrazadorDeTinta>();
            CachearRenderersOtraFigura();
            CachearMallasCartelEnBlanco();

            if (camaraCompuesta)
            {
                camaraCompuesta.AlEntrarEnSigno -= AlEntrarEnSigno;
                camaraCompuesta.AlSalirDeSigno -= AlSalirDeSigno;
                camaraCompuesta.AlEntrarEnSigno += AlEntrarEnSigno;
                camaraCompuesta.AlSalirDeSigno += AlSalirDeSigno;
            }

            Reiniciar();
        }

        public void Reiniciar()
        {
            estado = EstadoActoFinal.Esperando;
            trazando = false;
            trazoPorToques = false;
            salioDelBolardoDuranteTrazo = false;
            sobreAguaVisible = false;
            tiempoSecuencia = 0f;
            progresoFundido = 0f;
            reflejoRevelado = false;
            cuerpoOtraFiguraVisible = false;
            sonidoReflejoEmitido = false;
            instanteAparicionReflejo = -1f;
            instanteAparicionFigura = -1f;
            composicionReducidaActual = 0;
            pulsoCambioReducidoEmitido = false;
            enfocadoId = IdAnclaMuelle;
            puntaAguaMundo = puntoAgua ? puntoAgua.PosicionAnclaMundo : transform.position + Vector3.left * 6f;
            if (lineaFinal) lineaFinal.enabled = false;
            trazador?.OcultarTodo();
            puntoMuelle?.FijarEstado(false);
            puntoAgua?.FijarEstado(false);

            if (otraFigura)
            {
                otraFigura.position = origenOtraFigura;
                otraFigura.gameObject.SetActive(false);
            }
            if (otraFiguraEterea)
            {
                otraFiguraEterea.LimpiarMancha();
                otraFiguraEterea.Definicion = 0.25f;
            }
            EstablecerVisibilidadCuerpoOtraFigura(false, iniciarDibujo: false);

            if (reflejoOtraFigura)
            {
                reflejoOtraFigura.VisibilidadExterna = 0f;
                reflejoOtraFigura.gameObject.SetActive(false);
            }

            if (gestor?.Menu) gestor.Menu.EnSecuenciaFinal = false;
            if (hiloFigura)
            {
                hiloFigura.AnclaExterna = null;
                hiloFigura.LimpiarAccionDeBarrio();
            }
            if (!gestor?.Menu || !gestor.Menu.Abierto)
            {
                if (camaraCompuesta) camaraCompuesta.BloquearInteraccionExterna = false;
                if (gestor?.Movimiento) gestor.Movimiento.Bloqueado = false;
            }
        }

        void Awake()
        {
            CachearRenderersOtraFigura();
            CachearMallasCartelEnBlanco();
            ReconstruirAcciones();
            accionPosRaton = new InputAction("FinalPosRaton", InputActionType.Value, "<Mouse>/position", expectedControlType: "Vector2");
            accionDeltaRaton = new InputAction("FinalDeltaRaton", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
            accionNavegar = new InputAction("FinalNavegar", InputActionType.Value, expectedControlType: "Vector2");
            accionNavegar.AddBinding("<Gamepad>/dpad");
            accionNavegar.AddBinding("<Gamepad>/rightStick");
            accionNavegar.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            accionNavegar.performed += AlRecibirNavegacionFinal;
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAcciones;
            InputSystem.onDeviceChange += AlCambiarDispositivo;
            ReconstruirAcciones();
            accionTrazar?.Enable();
            accionCancelar?.Enable();
            accionPosRaton?.Enable();
            accionDeltaRaton?.Enable();
            accionNavegar?.Enable();
            if (clipAtarHiloFinal) MemoriaSonido.Retener(clipAtarHiloFinal);
            if (clipReflejoLlega) MemoriaSonido.Retener(clipReflejoLlega);
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            InputSystem.onDeviceChange -= AlCambiarDispositivo;
            accionTrazar?.Disable();
            accionCancelar?.Disable();
            accionPosRaton?.Disable();
            accionDeltaRaton?.Disable();
            accionNavegar?.Disable();
            if (clipAtarHiloFinal) MemoriaSonido.Liberar(clipAtarHiloFinal);
            if (clipReflejoLlega) MemoriaSonido.Liberar(clipReflejoLlega);
            if (gestor?.Menu) gestor.Menu.EnSecuenciaFinal = false;
            if (camaraCompuesta && (!gestor?.Menu || !gestor.Menu.Abierto))
                camaraCompuesta.BloquearInteraccionExterna = false;
        }

        public void CancelarTrazoActivo()
        {
            trazando = false;
            trazoPorToques = false;
            salioDelBolardoDuranteTrazo = false;
        }

        void AlCambiarDispositivo(InputDevice dispositivo, InputDeviceChange cambio)
        {
            if (dispositivo is not Gamepad) return;
            if (cambio != InputDeviceChange.Removed && cambio != InputDeviceChange.Disconnected) return;
            if (trazando) CancelarTrazoActivo();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            if (camaraCompuesta)
            {
                camaraCompuesta.AlEntrarEnSigno -= AlEntrarEnSigno;
                camaraCompuesta.AlSalirDeSigno -= AlSalirDeSigno;
            }
            accionTrazar?.Dispose();
            accionCancelar?.Dispose();
            accionPosRaton?.Dispose();
            accionDeltaRaton?.Dispose();
            if (accionNavegar != null) accionNavegar.performed -= AlRecibirNavegacionFinal;
            accionNavegar?.Dispose();
            if (matLineaFinal) Destroy(matLineaFinal);
            if (lineaFinal) Destroy(lineaFinal.gameObject);
        }

        void Update()
        {
            if (estado == EstadoActoFinal.Completado) return;
            if (!cam && camaraCompuesta) cam = camaraCompuesta.GetComponent<Camera>();

            if (estado == EstadoActoFinal.Esperando)
            {
                ActualizarIndicacionCercania();
                return;
            }

            if (estado == EstadoActoFinal.Encuadrado)
            {
                if ((!camaraCompuesta || !camaraCompuesta.BloquearInteraccionExterna) && Time.frameCount > ignorarHastaFotograma)
                {
                    ProcesarNavegacion();
                    ProcesarTrazo();
                }
                ActualizarVisualesEncuadre();
                return;
            }

            AvanzarSecuenciaFinal(Time.deltaTime);
        }

        public bool ObtenerPosicionEnPantalla(string id, out Vector2 pantalla)
        {
            pantalla = Vector2.zero;
            if (!cam) cam = camaraCompuesta ? camaraCompuesta.GetComponent<Camera>() : Camera.main;
            if (!cam) return false;
            PuntoDeElemento p = id == IdAnclaMuelle ? puntoMuelle : id == IdExtremoAgua ? puntoAgua : null;
            if (!p) return false;
            Vector3 sp = cam.WorldToScreenPoint(p.PosicionAnclaMundo);
            if (sp.z <= 0f) return false;
            pantalla = new Vector2(sp.x, sp.y);
            return true;
        }

        public bool EjecutarTrazoFinalPorCodigo()
        {
            if (estado is EstadoActoFinal.AcercandoOtraFigura or EstadoActoFinal.FundiendoAlPapel or EstadoActoFinal.Completado)
                return false;
            ColocarProtagonistaDeEspaldas();
            Vector3 destino = puntoAgua ? puntoAgua.PosicionAnclaMundo : transform.position + Vector3.left * 6f;
            CompletarTrazoFinal(destino);
            return true;
        }

        public void AvanzarSecuenciaFinal(float dt)
        {
            float paso = Mathf.Max(0f, dt);

            if (estado == EstadoActoFinal.AcercandoOtraFigura)
            {
                ActualizarLineaFinal();
                tiempoSecuencia += paso;

                if (OpcionesDelJuego.ReducirMovimiento)
                    ActualizarAcercamientoReducido(paso);
                else
                    ActualizarAcercamientoContinuo(paso);

                if (tiempoSecuencia >= duracionAcercamiento)
                {
                    estado = EstadoActoFinal.FundiendoAlPapel;
                    progresoFundido = 0f;
                }
                return;
            }

            if (estado == EstadoActoFinal.FundiendoAlPapel)
            {
                ActualizarLineaFinal();
                progresoFundido += paso / Mathf.Max(0.1f, duracionFundido);
                float alfa = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progresoFundido));
                FundidoDePapel.Asegurar(gestor ? gestor.transform : null).FijarInmediato(alfa);

                if (progresoFundido >= 1f)
                {
                    estado = EstadoActoFinal.Completado;
                    if (gestor?.Menu) gestor.Menu.EnSecuenciaFinal = false;
                    AlCompletarFinal?.Invoke();
                }
            }
        }

        void ActualizarAcercamientoContinuo(float paso)
        {
            float u = Mathf.Clamp01(tiempoSecuencia / Mathf.Max(0.1f, duracionAcercamiento));
            if (otraFigura)
            {
                otraFigura.position = Vector3.Lerp(origenOtraFigura, destinoOtraFigura, Mathf.SmoothStep(0f, 1f, u));
                OrientarOtraFiguraHaciaMuelle();
            }

            // 1. Aparece primero el reflejo pintado sobre el agua (0,25 s .. 3,6 s).
            if (reflejoOtraFigura)
            {
                if (!reflejoOtraFigura.gameObject.activeSelf)
                    reflejoOtraFigura.gameObject.SetActive(true);

                float visRef = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(MomentoInicioReflejo, 2.35f, tiempoSecuencia));
                reflejoOtraFigura.VisibilidadExterna = visRef;
                reflejoOtraFigura.AvanzarPaso(Mathf.Max(paso, 1f / 60f));

                if (!reflejoRevelado && reflejoOtraFigura.VisibleEnAgua)
                {
                    reflejoRevelado = true;
                    instanteAparicionReflejo = tiempoSecuencia;
                }
                if (!sonidoReflejoEmitido && tiempoSecuencia >= MomentoInicioReflejo)
                {
                    sonidoReflejoEmitido = true;
                    ReproducirSonido(clipReflejoLlega, 0.36f);
                }
            }

            // 2. Despues nace la figura sobre su reflejo (a partir de 3,6 s), sin color ni gesto que decida quien es.
            if (!cuerpoOtraFiguraVisible && tiempoSecuencia >= MomentoInicioFigura)
            {
                bool yaDibujada = (tiempoSecuencia - MomentoInicioFigura) >= FiguraEterea.DuracionDibujoAparicion;
                EstablecerVisibilidadCuerpoOtraFigura(true, iniciarDibujo: !yaDibujada);
                instanteAparicionFigura = tiempoSecuencia;
            }
            if (cuerpoOtraFiguraVisible && otraFiguraEterea)
            {
                float desdeFigura = tiempoSecuencia - MomentoInicioFigura;
                if (desdeFigura >= FiguraEterea.DuracionDibujoAparicion && otraFiguraEterea.ProgresoDibujo < 0.999f)
                    otraFiguraEterea.CompletarDibujoDeAparicion();
                else if (paso > 0.0001f)
                {
                    float restante = Mathf.Min(paso, FiguraEterea.DuracionDibujoAparicion);
                    while (restante > 0.0001f)
                    {
                        float sub = Mathf.Min(restante, 0.05f);
                        otraFiguraEterea.AvanzarPostura(sub);
                        restante -= sub;
                    }
                }
            }
        }

        void ActualizarAcercamientoReducido(float paso)
        {
            // Con movimiento reducido: dos composiciones fijas y un fundido breve al papel entre ambas.
            bool segundaComposicion = tiempoSecuencia >= MomentoCambioComposicionReducida;
            composicionReducidaActual = segundaComposicion ? 2 : 1;

            if (otraFigura)
            {
                // Composicion 1: solo el reflejo quieto mas lejos; Composicion 2: figura y reflejo quietos mas cerca.
                otraFigura.position = segundaComposicion
                    ? Vector3.Lerp(origenOtraFigura, destinoOtraFigura, 0.82f)
                    : Vector3.Lerp(origenOtraFigura, destinoOtraFigura, 0.36f);
                OrientarOtraFiguraHaciaMuelle();
            }

            if (reflejoOtraFigura)
            {
                if (!reflejoOtraFigura.gameObject.activeSelf)
                    reflejoOtraFigura.gameObject.SetActive(true);
                reflejoOtraFigura.VisibilidadExterna = 1f;
                reflejoOtraFigura.SincronizarInmediato(temblorForzado: 0f);
                if (!reflejoRevelado && reflejoOtraFigura.VisibleEnAgua)
                {
                    reflejoRevelado = true;
                    instanteAparicionReflejo = tiempoSecuencia;
                }
            }

            if (!segundaComposicion)
            {
                if (cuerpoOtraFiguraVisible)
                    EstablecerVisibilidadCuerpoOtraFigura(false, iniciarDibujo: false);
            }
            else
            {
                if (!pulsoCambioReducidoEmitido)
                {
                    pulsoCambioReducidoEmitido = true;
                    FundidoDePapel.Asegurar(gestor ? gestor.transform : null).PulsoTransicion(0.18f, null);
                    ReproducirSonido(clipReflejoLlega, 0.30f);
                }
                if (!cuerpoOtraFiguraVisible)
                {
                    EstablecerVisibilidadCuerpoOtraFigura(true, iniciarDibujo: false);
                    if (otraFiguraEterea)
                    {
                        otraFiguraEterea.CompletarDibujoDeAparicion();
                        otraFiguraEterea.FijarPostura(PosturaFigura.Quieta, inmediato: true);
                    }
                    instanteAparicionFigura = tiempoSecuencia;
                }
            }
        }

        void OrientarOtraFiguraHaciaMuelle()
        {
            if (!otraFigura) return;
            Vector3 mirar = puntoMuelle ? puntoMuelle.PosicionAnclaMundo : transform.position;
            Vector3 dir = mirar - otraFigura.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                otraFigura.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        void CachearRenderersOtraFigura()
        {
            if (!otraFigura) { renderersOtraFigura = Array.Empty<Renderer>(); return; }
            renderersOtraFigura = otraFigura.GetComponentsInChildren<Renderer>(true);
        }

        void EstablecerVisibilidadCuerpoOtraFigura(bool visible, bool iniciarDibujo)
        {
            cuerpoOtraFiguraVisible = visible;
            if (renderersOtraFigura == null || renderersOtraFigura.Length == 0)
                CachearRenderersOtraFigura();
            for (int i = 0; i < renderersOtraFigura.Length; i++)
                if (renderersOtraFigura[i]) renderersOtraFigura[i].enabled = visible;

            if (visible && otraFiguraEterea)
            {
                otraFiguraEterea.LimpiarMancha();
                otraFiguraEterea.Definicion = 0.25f;
                if (iniciarDibujo && !OpcionesDelJuego.ReducirMovimiento)
                    otraFiguraEterea.IniciarDibujoDeAparicion();
                else
                    otraFiguraEterea.CompletarDibujoDeAparicion();
            }
        }

        void ColocarProtagonistaDeEspaldas()
        {
            if (!gestor || !gestor.Figura) return;
            Transform fig = gestor.Figura.transform;
            var cc = fig.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            // Mira mar adentro hacia el agua abierta y la figura que llega para quedar de espaldas a la camara.
            Vector3 miraHacia = destinoOtraFigura;
            Vector3 dir = miraHacia - posicionProtagonista;
            dir.y = 0f;
            Quaternion rot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.Euler(0f, 285f, 0f);
            fig.SetPositionAndRotation(posicionProtagonista, rot);
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
            if (hiloFigura)
            {
                hiloFigura.AnclaExterna = null;
                hiloFigura.LimpiarAccionDeBarrio();
                hiloFigura.Reiniciar();
                hiloFigura.Simular(40);
            }
        }

        void ActualizarIndicacionCercania()
        {
            if (!camaraCompuesta || !puntoMuelle) return;
            if (gestor?.Menu && gestor.Menu.Abierto)
            {
                puntoMuelle.FijarEstado(false);
                puntoAgua?.FijarEstado(false);
                return;
            }
            bool cerca = camaraCompuesta.SignoCercano == Encuadrable && !camaraCompuesta.EstaEncuadrando;
            if (cerca)
            {
                float respira = OpcionesDelJuego.ReducirMovimiento
                    ? 0.72f
                    : 0.55f + 0.25f * Mathf.Sin(Time.time * 2.4f);
                puntoMuelle.FijarEstado(true, estado: 0, opacidad: respira);

                bool figuraEnTierraLibre = !gestor?.Movimiento ||
                    (!gestor.Movimiento.Bloqueado && !gestor.Movimiento.EstaEnElAire &&
                     !gestor.Movimiento.EstaEnMancha && !gestor.Movimiento.SuprimirMovimientoPorRescate);
                bool sobreUi = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
                if (!camaraCompuesta.BloquearInteraccionExterna && figuraEnTierraLibre && !sobreUi &&
                    Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && cam)
                {
                    Vector3 vp = cam.WorldToScreenPoint(puntoMuelle.PosicionAnclaMundo);
                    Vector2 raton = Mouse.current.position.ReadValue();
                    if (vp.z > 0f && (camaraCompuesta.DebeCapturarCursor || Vector2.Distance(new Vector2(vp.x, vp.y), raton) <= Screen.height * 0.22f))
                        camaraCompuesta.IntentarEncuadrarSigno(Encuadrable);
                }
            }
            else
            {
                puntoMuelle.FijarEstado(false);
            }
            puntoAgua?.FijarEstado(false);
        }

        void AlEntrarEnSigno(SignoEncuadrable enc)
        {
            if (enc != Encuadrable || estado != EstadoActoFinal.Esperando) return;
            ColocarProtagonistaDeEspaldas();
            estado = EstadoActoFinal.Encuadrado;
            trazando = false;
            trazoPorToques = false;
            salioDelBolardoDuranteTrazo = false;
            sobreAguaVisible = false;
            modoRaton = false;
            ratonInicializado = false;
            enfocadoId = IdAnclaMuelle;
            puntoLibreMundo = puntoMuelle ? puntoMuelle.PosicionAnclaMundo : transform.position;
            ignorarHastaFotograma = Time.frameCount;
            navegacionNeutral = true;
            enfriamientoSalto = 0f;
            saltoPendiente = false;
            ActualizarVisualesEncuadre();
        }

        void AlSalirDeSigno(SignoEncuadrable enc)
        {
            if (enc != Encuadrable || estado != EstadoActoFinal.Encuadrado) return;
            estado = EstadoActoFinal.Esperando;
            trazando = false;
            trazoPorToques = false;
            salioDelBolardoDuranteTrazo = false;
            sobreAguaVisible = false;
            trazador?.OcultarTodo();
            puntoMuelle?.FijarEstado(false);
            puntoAgua?.FijarEstado(false);
            if (hiloFigura) hiloFigura.AnclaExterna = null;
        }

        void AlRecibirNavegacionFinal(InputAction.CallbackContext ctx)
        {
            if (estado != EstadoActoFinal.Encuadrado || Time.frameCount <= ignorarHastaFotograma || !navegacionNeutral) return;
            if (ctx.ReadValue<Vector2>().sqrMagnitude > 0.20f)
                saltoPendiente = true;
        }

        void ProcesarNavegacion()
        {
            if (!cam || !puntoMuelle || !puntoAgua) return;

            Vector2 posRaton = accionPosRaton.ReadValue<Vector2>();
            Vector2 deltaRaton = accionDeltaRaton.ReadValue<Vector2>();
            bool movio = ratonInicializado && (posRaton - ultimaPosRaton).sqrMagnitude > 0.25f;
            ultimaPosRaton = posRaton;
            ratonInicializado = true;

            bool pulsoRaton = Mouse.current != null &&
                              (Mouse.current.leftButton.wasPressedThisFrame ||
                               Mouse.current.leftButton.isPressed ||
                               Mouse.current.leftButton.wasReleasedThisFrame);
            if (deltaRaton.sqrMagnitude > 0.25f || movio || pulsoRaton)
                modoRaton = true;

            Vector2 nav = accionNavegar.ReadValue<Vector2>();
            if (saltoPendiente)
            {
                saltoPendiente = false;
                modoRaton = false;
                enfocadoId = enfocadoId == IdAnclaMuelle ? IdExtremoAgua : IdAnclaMuelle;
                if (nav.sqrMagnitude > 0.20f)
                {
                    enfriamientoSalto = 0.24f;
                    navegacionNeutral = false;
                }
                else
                {
                    navegacionNeutral = true;
                    enfriamientoSalto = 0f;
                }
            }
            else if (nav.sqrMagnitude > 0.20f)
            {
                modoRaton = false;
                enfriamientoSalto -= Time.deltaTime;
                if (navegacionNeutral || enfriamientoSalto <= 0f)
                {
                    enfocadoId = enfocadoId == IdAnclaMuelle ? IdExtremoAgua : IdAnclaMuelle;
                    enfriamientoSalto = 0.24f;
                    navegacionNeutral = false;
                }
            }
            else
            {
                navegacionNeutral = true;
                enfriamientoSalto = 0f;
            }

            sobreAguaVisible = false;
            if (modoRaton)
            {
                Vector3 spMuelle = cam.WorldToScreenPoint(puntoMuelle.PosicionAnclaMundo);
                Vector3 spAgua = cam.WorldToScreenPoint(puntoAgua.PosicionAnclaMundo);
                float radio = Mathf.Max(56f, cam.pixelHeight * 0.11f);
                float dMuelle = spMuelle.z > 0f ? Vector2.Distance(posRaton, new Vector2(spMuelle.x, spMuelle.y)) : float.PositiveInfinity;
                float dAgua = spAgua.z > 0f ? Vector2.Distance(posRaton, new Vector2(spAgua.x, spAgua.y)) : float.PositiveInfinity;

                // Mantiene IdAnclaMuelle mientras el puntero siga más cerca del bolardo que del agua (aunque trazando sea true),
                // de modo que un clic corto active trazoPorToques, soltar o repetir clic sobre el bolardo cancele (H-03),
                // y arrastrar hasta pAgua en resoluciones pequeñas siempre resuelva hacia IdExtremoAgua.
                if (dMuelle <= radio && (!trazando || dMuelle <= dAgua))
                {
                    enfocadoId = IdAnclaMuelle;
                    puntoLibreMundo = puntoMuelle.PosicionAnclaMundo;
                }
                else if (dAgua <= radio * 1.45f)
                {
                    enfocadoId = IdExtremoAgua;
                    puntoLibreMundo = puntoAgua.PosicionAnclaMundo;
                }
                else
                {
                    enfocadoId = null;
                    if (IntentarProyectarEnAguaVisible(posRaton, out Vector3 enAgua))
                    {
                        sobreAguaVisible = true;
                        puntoAguaVisibleMundo = enAgua;
                        puntoLibreMundo = enAgua + Vector3.up * 0.05f;
                    }
                    else
                    {
                        Vector3 centro = Vector3.Lerp(puntoMuelle.PosicionAnclaMundo, puntoAgua.PosicionAnclaMundo, 0.5f);
                        var plano = new Plane(-cam.transform.forward, centro);
                        Ray rayo = cam.ScreenPointToRay(new Vector3(posRaton.x, posRaton.y, 0f));
                        if (plano.Raycast(rayo, out float d))
                            puntoLibreMundo = rayo.GetPoint(d);
                    }
                }
            }
            else
            {
                puntoLibreMundo = enfocadoId == IdExtremoAgua
                    ? puntoAgua.PosicionAnclaMundo
                    : puntoMuelle.PosicionAnclaMundo;
            }

            if (trazando && enfocadoId != IdAnclaMuelle)
                salioDelBolardoDuranteTrazo = true;
        }

        void ProcesarTrazo()
        {
            if (accionCancelar.WasPressedThisFrame() && trazando)
            {
                CancelarTrazoActivo();
                return;
            }

            bool alternar = OpcionesDelJuego.Almacen.ExisteArchivo
                ? OpcionesDelJuego.AlternarTrazado
                : (OpcionesDelJuego.AlternarTrazado || (gestor?.Controlador && gestor.Controlador.AlternarTrazado));
            bool pulso = accionTrazar.WasPressedThisFrame();
            bool solto = accionTrazar.WasReleasedThisFrame();

            if (alternar)
            {
                if (!pulso) return;
                if (!trazando)
                {
                    if (enfocadoId == IdAnclaMuelle)
                    {
                        trazando = true;
                        salioDelBolardoDuranteTrazo = false;
                        if (!modoRaton) enfocadoId = IdExtremoAgua;
                    }
                }
                else
                {
                    bool destinoValido = IntentarResolverDestinoAgua(out Vector3 destinoAgua);
                    CancelarTrazoActivo();
                    if (destinoValido)
                        CompletarTrazoFinal(destinoAgua);
                }
                return;
            }

            if (pulso && trazando && trazoPorToques)
            {
                bool destinoValido = IntentarResolverDestinoAgua(out Vector3 destinoAgua);
                CancelarTrazoActivo();
                if (destinoValido)
                    CompletarTrazoFinal(destinoAgua);
            }
            else if (pulso && enfocadoId == IdAnclaMuelle)
            {
                trazando = true;
                trazoPorToques = solto;
                salioDelBolardoDuranteTrazo = false;
                instantePulso = Time.unscaledTime;
            }
            else if (solto && trazando && !trazoPorToques)
            {
                if (!salioDelBolardoDuranteTrazo && enfocadoId == IdAnclaMuelle && Time.unscaledTime - instantePulso < DuracionToque)
                {
                    trazoPorToques = true;
                }
                else
                {
                    bool destinoValido = IntentarResolverDestinoAgua(out Vector3 destinoAgua);
                    CancelarTrazoActivo();
                    if (destinoValido)
                        CompletarTrazoFinal(destinoAgua);
                }
            }
        }

        bool IntentarResolverDestinoAgua(out Vector3 destinoAgua)
        {
            destinoAgua = default;
            if (enfocadoId == IdExtremoAgua && puntoAgua)
            {
                destinoAgua = puntoAgua.PosicionAnclaMundo;
                return true;
            }
            if (modoRaton && sobreAguaVisible)
            {
                destinoAgua = AcotarDestinoSobreAgua(puntoAguaVisibleMundo);
                return true;
            }
            return false;
        }

        bool IntentarProyectarEnAguaVisible(Vector2 posPantalla, out Vector3 puntoEnAgua)
        {
            puntoEnAgua = default;
            if (!cam || !puntoMuelle || !puntoAgua) return false;
            if (posPantalla.x < 0f || posPantalla.x > cam.pixelWidth ||
                posPantalla.y < 0f || posPantalla.y > cam.pixelHeight)
                return false;

            Ray rayo = cam.ScreenPointToRay(new Vector3(posPantalla.x, posPantalla.y, 0f));
            if (rayo.direction.y >= -0.015f) return false;

            float tAgua = (alturaAgua - rayo.origin.y) / rayo.direction.y;
            if (tAgua < 0.5f || tAgua > 45f) return false;

            int impactos = Physics.RaycastNonAlloc(
                rayo, bufferRayoAgua, Mathf.Max(0.05f, tAgua - 0.05f),
                OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < impactos; i++)
            {
                Collider col = bufferRayoAgua[i].collider;
                if (!col || !col.enabled || col.isTrigger) continue;
                if (string.Equals(col.name, "Mar", StringComparison.Ordinal)) continue;
                return false;
            }

            if (RayoImpactaCartelEnBlanco(rayo, tAgua))
                return false;

            Vector3 candidato = rayo.GetPoint(tAgua);
            Vector3 anclaMuelle = puntoMuelle.PosicionAnclaMundo;
            Vector3 anclaAgua = puntoAgua.PosicionAnclaMundo;
            Vector2 deltaCandXZ = new(candidato.x - anclaMuelle.x, candidato.z - anclaMuelle.z);
            if (deltaCandXZ.magnitude < 1.2f) return false;

            Vector2 dirAguaXZ = new(anclaAgua.x - anclaMuelle.x, anclaAgua.z - anclaMuelle.z);
            if (dirAguaXZ.sqrMagnitude > 0.001f &&
                Vector2.Dot(deltaCandXZ.normalized, dirAguaXZ.normalized) <= 0.15f)
                return false;

            puntoEnAgua = candidato;
            return true;
        }

        void CachearMallasCartelEnBlanco()
        {
            if (!cartelEnBlanco) { mallasCartelEnBlanco = Array.Empty<MeshFilter>(); return; }
            mallasCartelEnBlanco = cartelEnBlanco.GetComponentsInChildren<MeshFilter>(true);
        }

        bool RayoImpactaCartelEnBlanco(Ray rayo, float maxDist)
        {
            if (mallasCartelEnBlanco == null) CachearMallasCartelEnBlanco();
            for (int i = 0; i < mallasCartelEnBlanco.Length; i++)
            {
                MeshFilter mf = mallasCartelEnBlanco[i];
                if (!mf || !mf.sharedMesh || !mf.gameObject.activeInHierarchy) continue;
                Transform tr = mf.transform;
                Vector3 oLoc = tr.InverseTransformPoint(rayo.origin);
                Vector3 dLoc = tr.InverseTransformVector(rayo.direction);
                if (dLoc.sqrMagnitude < 1e-10f) continue;
                var rayoLoc = new Ray(oLoc, dLoc);
                if (mf.sharedMesh.bounds.IntersectRay(rayoLoc, out float tLoc) && tLoc > 0f)
                {
                    Vector3 impactoMundo = tr.TransformPoint(rayoLoc.GetPoint(tLoc));
                    if (Vector3.Dot(impactoMundo - rayo.origin, rayo.direction) < maxDist)
                        return true;
                }
            }
            return false;
        }

        Vector3 AcotarDestinoSobreAgua(Vector3 candidato)
        {
            if (!puntoMuelle || !puntoAgua) return candidato;
            if (Vector3.Distance(candidato, puntoMuelle.PosicionAnclaMundo) < 1.2f)
                return puntoAgua.PosicionAnclaMundo;
            Vector3 baseAgua = puntoAgua.PosicionAnclaMundo;
            Vector3 delta = candidato - baseAgua;
            if (delta.magnitude > 2.4f)
                return baseAgua + delta.normalized * 2.4f;
            return candidato;
        }

        void CompletarTrazoFinal(Vector3 destinoAgua)
        {
            puntaAguaMundo = destinoAgua;
            trazando = false;
            trazoPorToques = false;
            salioDelBolardoDuranteTrazo = false;
            sobreAguaVisible = false;
            estado = EstadoActoFinal.AcercandoOtraFigura;
            tiempoSecuencia = 0f;
            progresoFundido = 0f;
            reflejoRevelado = false;
            cuerpoOtraFiguraVisible = false;
            sonidoReflejoEmitido = false;
            instanteAparicionReflejo = -1f;
            instanteAparicionFigura = -1f;
            composicionReducidaActual = OpcionesDelJuego.ReducirMovimiento ? 1 : 0;
            pulsoCambioReducidoEmitido = false;

            puntoMuelle?.FijarEstado(false);
            puntoAgua?.FijarEstado(false);
            trazador?.OcultarTodo();
            if (hiloFigura)
            {
                hiloFigura.AnclaExterna = null;
                hiloFigura.LimpiarAccionDeBarrio();
                hiloFigura.Reiniciar();
                hiloFigura.Simular(40);
            }

            if (gestor?.Menu) gestor.Menu.EnSecuenciaFinal = true;
            if (gestor?.Movimiento) gestor.Movimiento.Bloqueado = true;
            if (camaraCompuesta) camaraCompuesta.BloquearInteraccionExterna = true;

            AsegurarLineaFinal();
            lineaFinal.enabled = true;
            ActualizarLineaFinal();
            ReproducirSonido(clipAtarHiloFinal, 0.45f);

            if (otraFigura)
            {
                otraFigura.position = OpcionesDelJuego.ReducirMovimiento
                    ? Vector3.Lerp(origenOtraFigura, destinoOtraFigura, 0.36f)
                    : origenOtraFigura;
                OrientarOtraFiguraHaciaMuelle();
                otraFigura.gameObject.SetActive(true);
            }

            // Primero aparece solo el reflejo pintado sobre el agua; el cuerpo nace despues.
            EstablecerVisibilidadCuerpoOtraFigura(false, iniciarDibujo: false);

            if (reflejoOtraFigura)
            {
                reflejoOtraFigura.gameObject.SetActive(true);
                reflejoOtraFigura.VisibilidadExterna = OpcionesDelJuego.ReducirMovimiento ? 1f : 0.08f;
                reflejoOtraFigura.SincronizarInmediato(temblorForzado: 0f);
                if (OpcionesDelJuego.ReducirMovimiento)
                {
                    reflejoRevelado = true;
                    instanteAparicionReflejo = 0f;
                }
            }

            AlAtarLineaFinal?.Invoke();
        }

        void ActualizarVisualesEncuadre()
        {
            if (puntoMuelle)
                puntoMuelle.FijarEstado(true, (enfocadoId == IdAnclaMuelle || trazando) ? 1 : 0, 0.96f);
            if (puntoAgua)
                puntoAgua.FijarEstado(true, enfocadoId == IdExtremoAgua ? 1 : 0, trazando ? 0.94f : 0.72f);

            if (hiloFigura) hiloFigura.AnclaExterna = null;
            if (trazando && puntoMuelle)
            {
                Vector3 ancla = puntoMuelle.PosicionAnclaMundo;
                trazador.ActualizarTrazoVivo(ancla, ancla, puntoLibreMundo, debil: false, pulso: 0f);
            }
            else
            {
                trazador.OcultarTrazoVivo();
            }

            bool destinoResaltado = !string.IsNullOrEmpty(enfocadoId) || (trazando && modoRaton && sobreAguaVisible);
            trazador.MostrarPuntoDeTinta(puntoLibreMundo, destinoResaltado);
        }

        void AsegurarLineaFinal()
        {
            if (lineaFinal) return;
            Shader s = Shader.Find("PortSemblant/LineaDeVinculo");
            var go = new GameObject("LineaFinalMuelleAgua");
            go.hideFlags = HideFlags.DontSave;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(transform, true);
            lineaFinal = go.AddComponent<LineRenderer>();
            lineaFinal.useWorldSpace = true;
            lineaFinal.shadowCastingMode = ShadowCastingMode.Off;
            lineaFinal.receiveShadows = false;
            lineaFinal.numCornerVertices = 4;
            lineaFinal.numCapVertices = 4;
            lineaFinal.textureMode = LineTextureMode.Stretch;
            lineaFinal.widthMultiplier = 0.115f;
            lineaFinal.widthCurve = new AnimationCurve(
                new Keyframe(0f, 1.05f),
                new Keyframe(0.26f, 0.92f),
                new Keyframe(0.75f, 0.72f),
                new Keyframe(1f, 0.24f));
            matLineaFinal = new Material(s) { hideFlags = HideFlags.DontSave };
            matLineaFinal.SetFloat("_Impreso", 0f);
            matLineaFinal.SetFloat("_Opacidad", 0.96f);
            matLineaFinal.SetFloat("_FiloPapel", 1f);
            matLineaFinal.SetFloat("_PruebaZ", (float)CompareFunction.LessEqual);
            lineaFinal.sharedMaterial = matLineaFinal;
        }

        void ActualizarLineaFinal()
        {
            if (!lineaFinal || !puntoMuelle) return;
            lineaFinal.widthMultiplier = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto ? 0.145f : 0.115f;
            Vector3 origen = puntoMuelle.PosicionAnclaMundo;
            ArcoAguaCorriente.EvaluarTrayectoria(
                origen,
                puntaAguaMundo,
                alturaAgua,
                tiempoSecuencia,
                OpcionesDelJuego.ReducirMovimiento,
                bufferLinea);
            lineaFinal.positionCount = bufferLinea.Length;
            lineaFinal.SetPositions(bufferLinea);
        }

        void ReproducirSonido(AudioClip clip, float volumen)
        {
            if (!Application.isPlaying || !clip || clip.length <= 0.01f) return;
            if (!fuenteSonido)
            {
                fuenteSonido = gameObject.AddComponent<AudioSource>();
                fuenteSonido.playOnAwake = false;
                fuenteSonido.loop = false;
                fuenteSonido.spatialBlend = 0.45f;
                fuenteSonido.minDistance = 4f;
                fuenteSonido.maxDistance = 30f;
            }
            MemoriaSonido.AsegurarCargado(clip);
            fuenteSonido.PlayOneShot(clip, volumen * MezcladorDeVolumen.Voces);
        }

        void ReconstruirAcciones()
        {
            bool activar = isActiveAndEnabled || (accionTrazar != null && accionTrazar.enabled);
            accionTrazar?.Disable(); accionTrazar?.Dispose();
            accionCancelar?.Disable(); accionCancelar?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string trTec = mapa.ObtenerRuta(AccionControl.Trazar, DispositivoControl.Teclado);
            string trMan = mapa.ObtenerRuta(AccionControl.Trazar, DispositivoControl.Mando);
            string canTec = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Teclado);
            string canMan = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Mando);

            accionTrazar = new InputAction("FinalTrazar", InputActionType.Button);
            accionTrazar.AddBinding("<Mouse>/leftButton");
            accionTrazar.AddBinding(string.IsNullOrEmpty(trMan) ? "<Gamepad>/buttonSouth" : trMan);
            if (string.Equals(trMan, "<Gamepad>/buttonSouth", StringComparison.OrdinalIgnoreCase))
                accionTrazar.AddBinding("<Gamepad>/rightTrigger");
            accionTrazar.AddBinding(string.IsNullOrEmpty(trTec) ? "<Keyboard>/space" : trTec);
            if (string.Equals(trTec, "<Keyboard>/space", StringComparison.OrdinalIgnoreCase))
                accionTrazar.AddBinding("<Keyboard>/enter");

            accionCancelar = new InputAction("FinalCancelar", InputActionType.Button);
            accionCancelar.AddBinding("<Mouse>/rightButton");
            if (!string.IsNullOrEmpty(canTec)) accionCancelar.AddBinding(canTec);
            if (!string.IsNullOrEmpty(canMan)) accionCancelar.AddBinding(canMan);

            if (activar)
            {
                accionTrazar.Enable();
                accionCancelar.Enable();
            }
        }
    }
}
