using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Muelle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PortSemblant.Semiotica
{
    public enum EstadoGestoCartel
    {
        Cerrado = 0,
        Abriendo = 1,
        Abierto = 2,
        Cerrando = 3,
    }

    /// <summary>
    /// Gesto opcional y reversible del cartel de la figura en el muelle (hacia z = -47):
    /// al tirar de él con la línea, el círculo impreso se abre un instante como el de la figura;
    /// al soltar, vuelve a cerrarse y el hilo de la figura sigue abierto.
    /// No mueve figura ni cámara, no guarda progreso, no bloquea el paso y no añade texto.
    /// Con movimiento reducido usa dos composiciones fijas (cerrado y abierto).
    /// </summary>
    [DefaultExecutionOrder(14)]
    public sealed class GestoCartelPrologo : MonoBehaviour
    {
        public const string NombreObjetoCartel = "Prólogo: Cartel de círculo cerrado";
        public const string NombreContenedorLamina = "CartelImpresoFigura";
        public const float AperturaObjetivoPorDefecto = 0.32f;

        // Geometría exacta de la cabeza en Tools/laminas/laminas.py (cartel_figure: 1024 x 1444 sobre placa 1,95 x 2,75 m).
        const float CentroCabezaYLocal = 0.6086f;
        const float RadioMedioCabeza = 0.1500f;
        const float GrosorAroCabeza = 0.0682f;
        const float RadioExteriorHueco = 0.2000f;
        const float RadioInteriorAro = 0.1120f;
        const float GrosorBordeNegro = 0.0130f;
        const float PlanoOverlayZ = -0.029f;
        const float AnguloCentroHuecoRad = 0.66f; // ~38 grados (cuadrante superior derecho, como el círculo de la figura).

        [SerializeField] float alcance = 3.65f;
        [SerializeField] float margenSalidaAlcance = 0.35f;
        [SerializeField] Vector3 puntoCercaniaLocal = new(1.50f, 0f, -0.75f);
        [SerializeField, Range(0.18f, 0.42f)] float aperturaObjetivo = AperturaObjetivoPorDefecto;
        [SerializeField] float duracionAbrir = 0.20f;
        [SerializeField] float duracionInstanteMinimo = 0.58f;
        [SerializeField] float duracionCerrar = 0.26f;
        [SerializeField] float duracionInstanteReducido = 0.75f;
        [SerializeField] float desplazamientoTiradoZ = -0.028f;

        GestoMojarHiloMuelle gestoAgua;
        Transform contenedorCartel;
        Transform raizOverlay;
        MeshFilter filtroHuecoCrema;
        MeshRenderer rendererHuecoCrema;
        MeshFilter filtroInteriorCrema;
        MeshRenderer rendererInteriorCrema;
        MeshFilter filtroBordeA;
        MeshRenderer rendererBordeA;
        MeshFilter filtroBordeB;
        MeshRenderer rendererBordeB;
        MeshFilter filtroSolapaCarmin;
        MeshRenderer rendererSolapaCarmin;
        MeshFilter filtroSolapaBorde;
        MeshRenderer rendererSolapaBorde;

        Mesh mallaHuecoCrema;
        Mesh mallaInteriorCrema;
        Mesh mallaBordeA;
        Mesh mallaBordeB;
        Mesh mallaSolapaCarmin;
        Mesh mallaSolapaBorde;
        Material matCrema;
        Material matNegro;
        Material matCarmin;

        InputAction accionTirar;
        InputAction accionCancelar;

        FiguraEterea figuraCache;
        MovimientoFigura movimientoCache;
        HiloDeTinta hiloCache;
        CamaraCompuesta camaraCache;
        MenuDePartida menuCache;

        EstadoGestoCartel estado = EstadoGestoCartel.Cerrado;
        float aperturaActual;
        float tiempoEstado;
        float tiempoAbiertoAcumulado;
        bool entradaLiberada;
        bool activadoPorAlternar;
        bool atrayendoHilo;
        bool anclandoHilo;
        bool posturaAplicada;
        int vecesActivado;
        float aperturaMaximaAlcanzada;
        float ultimaAperturaAplicada = -1f;

        public EstadoGestoCartel Estado => estado;
        public bool EnCurso => estado != EstadoGestoCartel.Cerrado;
        public bool DisponibleEnAlcance => ComprobarAlcance();
        public float Alcance => alcance;
        public float AperturaNormalizada => aperturaActual;
        public float AperturaGrados => aperturaActual * 360f;
        public float AperturaObjetivoNormalizada => Mathf.Clamp(aperturaObjetivo, 0.18f, 0.42f);
        public float AperturaMaximaAlcanzada => aperturaMaximaAlcanzada;
        public int VecesActivado => vecesActivado;
        public bool OverlayVisible => rendererHuecoCrema && rendererHuecoCrema.enabled && aperturaActual > 0.001f;

        /// <summary>
        /// En movimiento reducido alterna estrictamente entre composición 1 (cerrado) y composición 2 (abierto), sin estados intermedios.
        /// </summary>
        public int ComposicionReducidaActual => aperturaActual > 0.001f ? 2 : 1;

        public Vector3 PuntoCercaniaMundo => transform.TransformPoint(puntoCercaniaLocal);

        public Vector3 PuntoCentroCabezaMundo => contenedorCartel
            ? contenedorCartel.TransformPoint(new Vector3(0f, CentroCabezaYLocal, PlanoOverlayZ))
            : transform.TransformPoint(new Vector3(0f, 2.05f + CentroCabezaYLocal, -0.01f));

        public Vector3 PuntoTironMundo
        {
            get
            {
                float angBorde = AnguloCentroHuecoRad - AperturaObjetivoNormalizada * Mathf.PI;
                Vector3 local = new(
                    Mathf.Cos(angBorde) * RadioMedioCabeza,
                    CentroCabezaYLocal + Mathf.Sin(angBorde) * RadioMedioCabeza,
                    PlanoOverlayZ + (OpcionesDelJuego.ReducirMovimiento ? -0.015f : desplazamientoTiradoZ * Mathf.Clamp01(aperturaActual / Mathf.Max(0.05f, AperturaObjetivoNormalizada))));
                return contenedorCartel
                    ? contenedorCartel.TransformPoint(local)
                    : transform.TransformPoint(local + new Vector3(0f, 2.05f, 0.02f));
            }
        }

        public float DistanciaFiguraAlCartelXZ
        {
            get
            {
                FiguraEterea fig = ObtenerFigura();
                return fig ? PrioridadGestosMuelle.DistanciaXZ(fig.transform.position, PuntoCercaniaMundo) : float.PositiveInfinity;
            }
        }

        /// <summary>
        /// Instala el gesto en ejecución sobre el cartel del prólogo en Muelle.unity cuando la escena
        /// no ha sido regenerada con el componente serializado. No crea duplicados.
        /// </summary>
        public static GestoCartelPrologo AsegurarEnMuelle(GestoMojarHiloMuelle agua)
        {
            Scene escena = agua ? agua.gameObject.scene : SceneManager.GetSceneByName("Muelle");
            GestoCartelPrologo existente = BuscarEnEscena(escena);
            if (existente)
            {
                existente.VincularGestoAgua(agua);
                return existente;
            }

            Transform raizCartel = BuscarTransformEnEscena(escena, NombreObjetoCartel);
            if (!raizCartel)
            {
                GameObject go = GameObject.Find(NombreObjetoCartel);
                if (go) raizCartel = go.transform;
            }
            if (!raizCartel) return null;

            var comp = raizCartel.GetComponent<GestoCartelPrologo>() ?? raizCartel.gameObject.AddComponent<GestoCartelPrologo>();
            comp.VincularGestoAgua(agua);
            return comp;
        }

        public void VincularGestoAgua(GestoMojarHiloMuelle agua)
        {
            if (agua) gestoAgua = agua;
        }

        /// <summary>Permite avanzar de forma determinista el gesto sin depender del reloj real en pruebas unitarias.</summary>
        public void AvanzarPaso(float dt)
        {
            dt = Mathf.Clamp(dt, 0f, 0.15f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (estado == EstadoGestoCartel.Cerrado)
            {
                ActualizarAtraccionHilo();
                return;
            }

            // Si la figura se aleja, salta, entra en mancha o queda bloqueada, suelta el hilo sin retenerla jamás.
            if (!SigueValidoParaMantener())
            {
                ForzarCierre(inmediato: reducir);
                return;
            }

            HiloDeTinta hilo = ObtenerHilo();
            if (hilo && anclandoHilo)
            {
                Vector3 ancla = PuntoTironMundo;
                hilo.SolicitarAncla(this, ancla);
                hilo.TenderHacia(ancla, Time.time);
            }

            tiempoEstado += dt;
            float objetivo = AperturaObjetivoNormalizada;

            if (reducir)
            {
                // Dos composiciones fijas: mientras tira permanece quieto en composición 2 (objetivo);
                // al soltar (o tras el instante fijo de un toque corto) vuelve de golpe a composición 1 (0).
                aperturaActual = objetivo;
                aperturaMaximaAlcanzada = Mathf.Max(aperturaMaximaAlcanzada, aperturaActual);
                tiempoAbiertoAcumulado += dt;
                AplicarVisualSiCambio(reducir: true);

                if (!activadoPorAlternar && entradaLiberada && tiempoAbiertoAcumulado >= duracionInstanteReducido)
                    CompletarCierreInmediato();
                return;
            }

            if (estado == EstadoGestoCartel.Abriendo)
            {
                float u = Mathf.Clamp01(tiempoEstado / Mathf.Max(0.05f, duracionAbrir));
                aperturaActual = Mathf.SmoothStep(0f, objetivo, u);
                aperturaMaximaAlcanzada = Mathf.Max(aperturaMaximaAlcanzada, aperturaActual);
                AplicarVisualSiCambio(reducir: false);

                if (u >= 1f)
                {
                    estado = EstadoGestoCartel.Abierto;
                    tiempoEstado = 0f;
                    tiempoAbiertoAcumulado = 0f;
                }
                return;
            }

            if (estado == EstadoGestoCartel.Abierto)
            {
                aperturaActual = objetivo;
                aperturaMaximaAlcanzada = Mathf.Max(aperturaMaximaAlcanzada, aperturaActual);
                tiempoAbiertoAcumulado += dt;
                AplicarVisualSiCambio(reducir: false);

                if (!activadoPorAlternar && entradaLiberada && tiempoAbiertoAcumulado >= duracionInstanteMinimo)
                    IniciarCierreSuave();
                return;
            }

            if (estado == EstadoGestoCartel.Cerrando)
            {
                float u = Mathf.Clamp01(tiempoEstado / Mathf.Max(0.05f, duracionCerrar));
                aperturaActual = Mathf.SmoothStep(objetivo, 0f, u);
                AplicarVisualSiCambio(reducir: false);

                if (u >= 1f)
                    CompletarCierreInmediato();
            }
        }

        void Awake()
        {
            ResolverContenedorCartel();
            ConstruirOverlay();
            ReconstruirAcciones();
            AplicarVisual(0f, reducir: true);
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAcciones;
            InputSystem.onDeviceChange += AlCambiarDispositivo;
            ReconstruirAcciones();
            accionTirar?.Enable();
            accionCancelar?.Enable();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            InputSystem.onDeviceChange -= AlCambiarDispositivo;
            accionTirar?.Disable();
            accionCancelar?.Disable();
            CompletarCierreInmediato();
            SoltarAtraccionHilo();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            InputSystem.onDeviceChange -= AlCambiarDispositivo;
            LiberarAcciones();
            DestruirRecursosVisuales();
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            MenuDePartida menu = ObtenerMenu();
            if (menu && menu.Abierto) return;

            bool pulso = LeerPulsoTirar();
            bool cancelo = accionCancelar != null && accionCancelar.WasPressedThisFrame();
            bool mantenido = accionTirar != null && accionTirar.IsPressed();
            bool solto = accionTirar != null && accionTirar.WasReleasedThisFrame();

            if (estado == EstadoGestoCartel.Cerrado)
            {
                if (pulso && IntentarIniciarDesdeEntrada())
                {
                    // Ya iniciado; mantiene estado en este fotograma.
                }
            }
            else if (estado == EstadoGestoCartel.Abriendo || estado == EstadoGestoCartel.Abierto)
            {
                if (cancelo)
                {
                    PrioridadGestosMuelle.RegistrarPulsacionConsumida(DestinoGestoMuelle.CartelPrologo, Time.frameCount);
                    ForzarCierre(inmediato: OpcionesDelJuego.ReducirMovimiento);
                }
                else if (activadoPorAlternar)
                {
                    if (pulso)
                    {
                        PrioridadGestosMuelle.RegistrarPulsacionConsumida(DestinoGestoMuelle.CartelPrologo, Time.frameCount);
                        ForzarCierre(inmediato: OpcionesDelJuego.ReducirMovimiento);
                    }
                }
                else
                {
                    if (solto || !mantenido)
                        entradaLiberada = true;
                }
            }

            AvanzarPaso(Time.deltaTime);
        }

        bool LeerPulsoTirar()
        {
            if (accionTirar == null || !accionTirar.WasPressedThisFrame()) return false;
            bool esRaton = accionTirar.activeControl?.device is Mouse;
            if (esRaton && EventSystem.current && EventSystem.current.IsPointerOverGameObject())
                return false;
            return true;
        }

        bool IntentarIniciarDesdeEntrada()
        {
            if (!ComprobarAlcance()) return false;

            GestoMojarHiloMuelle agua = ObtenerGestoAgua();
            bool aguaDisp = agua && agua.DisponibleEnBorde && !agua.EnCurso;
            float distAgua = agua ? agua.DistanciaFiguraAlAguaXZ : float.PositiveInfinity;
            float distCartel = DistanciaFiguraAlCartelXZ;

            if (!PrioridadGestosMuelle.IntentarConsumirPulsacion(
                DestinoGestoMuelle.CartelPrologo,
                Time.frameCount,
                cartelDisponible: true,
                distanciaCartel: distCartel,
                aguaDisponible: aguaDisp,
                distanciaAgua: distAgua))
            {
                return false;
            }

            IniciarTiron();
            return true;
        }

        void IniciarTiron()
        {
            FiguraEterea fig = ObtenerFigura();
            if (!fig) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            vecesActivado++;
            activadoPorAlternar = OpcionesDelJuego.AlternarTrazado;
            entradaLiberada = false;
            tiempoEstado = 0f;
            tiempoAbiertoAcumulado = 0f;

            if (reducir)
            {
                estado = EstadoGestoCartel.Abierto;
                aperturaActual = AperturaObjetivoNormalizada;
                aperturaMaximaAlcanzada = Mathf.Max(aperturaMaximaAlcanzada, aperturaActual);
            }
            else
            {
                estado = EstadoGestoCartel.Abriendo;
                aperturaActual = 0.02f;
            }

            HiloDeTinta hilo = ObtenerHilo();
            if (hilo)
            {
                SoltarAtraccionHilo();
                Vector3 ancla = PuntoTironMundo;
                hilo.SolicitarAncla(this, ancla);
                hilo.TenderHacia(ancla, Time.time);
                anclandoHilo = true;
            }

            // Solo eleva el brazo para señalar hacia el cartel; nunca mueve ni rota a la figura ni la cámara.
            fig.FijarPostura(PosturaFigura.Senalar, inmediato: reducir);
            posturaAplicada = true;
            AplicarVisual(aperturaActual, reducir);
        }

        void IniciarCierreSuave()
        {
            SoltarHiloYPostura();
            estado = EstadoGestoCartel.Cerrando;
            tiempoEstado = 0f;
        }

        void ForzarCierre(bool inmediato)
        {
            if (inmediato) CompletarCierreInmediato();
            else IniciarCierreSuave();
        }

        void CompletarCierreInmediato()
        {
            SoltarHiloYPostura();
            estado = EstadoGestoCartel.Cerrado;
            aperturaActual = 0f;
            tiempoEstado = 0f;
            tiempoAbiertoAcumulado = 0f;
            entradaLiberada = false;
            activadoPorAlternar = false;
            AplicarVisual(0f, OpcionesDelJuego.ReducirMovimiento);
        }

        bool ComprobarAlcance()
        {
            if (!CumpleGuardasGenerales()) return false;
            GestoMojarHiloMuelle agua = ObtenerGestoAgua();
            if (agua && agua.Estado == EstadoGestoAgua.MojandoPunta) return false;
            return DistanciaFiguraAlCartelXZ <= alcance;
        }

        bool SigueValidoParaMantener()
        {
            if (!CumpleGuardasGenerales()) return false;
            return DistanciaFiguraAlCartelXZ <= alcance + margenSalidaAlcance;
        }

        bool CumpleGuardasGenerales()
        {
            MenuDePartida menu = ObtenerMenu();
            if (menu && menu.Abierto) return false;

            CamaraCompuesta cam = ObtenerCamara();
            if (cam && (cam.EstaEncuadrando || cam.EnPlanoBreve || cam.SignoCercano != null || cam.BloquearInteraccionExterna))
                return false;

            MovimientoFigura mov = ObtenerMovimiento();
            if (mov && (mov.Bloqueado || mov.EstaEnElAire || mov.EstaEnMancha || mov.SuprimirMovimientoPorRescate))
                return false;

            return ObtenerFigura() != null;
        }

        void ActualizarAtraccionHilo()
        {
            HiloDeTinta hilo = ObtenerHilo();
            if (!hilo) return;

            bool dispCartel = ComprobarAlcance();
            if (!dispCartel)
            {
                SoltarAtraccionHilo();
                return;
            }

            GestoMojarHiloMuelle agua = ObtenerGestoAgua();
            bool dispAgua = agua && agua.DisponibleEnBorde;
            float distAgua = agua ? agua.DistanciaFiguraAlAguaXZ : float.PositiveInfinity;

            DestinoGestoMuelle ganador = PrioridadGestosMuelle.Resolver(
                cartelDisponible: true,
                distanciaCartel: DistanciaFiguraAlCartelXZ,
                aguaDisponible: dispAgua,
                distanciaAgua: distAgua);

            if (ganador == DestinoGestoMuelle.CartelPrologo && !(agua && agua.EnCurso))
            {
                hilo.SolicitarAtraccionPunta(this, PuntoCentroCabezaMundo);
                atrayendoHilo = true;
            }
            else
            {
                SoltarAtraccionHilo();
            }
        }

        void SoltarAtraccionHilo()
        {
            if (!atrayendoHilo) return;
            HiloDeTinta hilo = ObtenerHilo();
            if (hilo) hilo.SoltarAtraccionPunta(this);
            atrayendoHilo = false;
        }

        void SoltarHiloYPostura()
        {
            HiloDeTinta hilo = ObtenerHilo();
            if (hilo && anclandoHilo)
            {
                hilo.SoltarAncla(this);
                anclandoHilo = false;
            }
            SoltarAtraccionHilo();

            if (posturaAplicada)
            {
                FiguraEterea fig = ObtenerFigura();
                if (fig) fig.LiberarPostura();
                posturaAplicada = false;
            }
        }

        void AlCambiarDispositivo(InputDevice dispositivo, InputDeviceChange cambio)
        {
            if (dispositivo is not Gamepad) return;
            if (cambio != InputDeviceChange.Removed && cambio != InputDeviceChange.Disconnected) return;
            if (EnCurso) CompletarCierreInmediato();
        }

        void ReconstruirAcciones()
        {
            bool activar = isActiveAndEnabled || (accionTirar != null && accionTirar.enabled);
            LiberarAcciones();

            OpcionesDelJuego.AsegurarInicializado();
            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string tec = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado);
            string man = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Mando);
            string canTec = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Teclado);
            string canMan = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Mando);

            accionTirar = new InputAction("TirarCartelPrologo", InputActionType.Button);
            accionTirar.AddBinding(string.IsNullOrEmpty(tec) ? "<Keyboard>/e" : tec);
            accionTirar.AddBinding(string.IsNullOrEmpty(man) ? "<Gamepad>/buttonSouth" : man);
            accionTirar.AddBinding("<Mouse>/leftButton");

            accionCancelar = new InputAction("CancelarCartelPrologo", InputActionType.Button);
            accionCancelar.AddBinding("<Mouse>/rightButton");
            if (!string.IsNullOrEmpty(canTec)) accionCancelar.AddBinding(canTec);
            if (!string.IsNullOrEmpty(canMan)) accionCancelar.AddBinding(canMan);

            if (activar)
            {
                accionTirar.Enable();
                accionCancelar.Enable();
            }
        }

        void LiberarAcciones()
        {
            if (accionTirar != null)
            {
                accionTirar.Disable();
                accionTirar.Dispose();
                accionTirar = null;
            }
            if (accionCancelar != null)
            {
                accionCancelar.Disable();
                accionCancelar.Dispose();
                accionCancelar = null;
            }
        }

        // ---- Visual impreso (cuatro tintas de PaletaImpresa sobre PortSemblant/Impreso, cero colisionadores) ----

        void ResolverContenedorCartel()
        {
            if (contenedorCartel) return;
            Transform hijo = transform.Find(NombreContenedorLamina);
            contenedorCartel = hijo ? hijo : transform;
        }

        void ConstruirOverlay()
        {
            if (raizOverlay) return;
            ResolverContenedorCartel();

            Shader shaderImpreso = Shader.Find("PortSemblant/Impreso");
            if (!shaderImpreso) return;

            matCrema = CrearMaterialImpreso(shaderImpreso, PaletaImpresa.Crema);
            matNegro = CrearMaterialImpreso(shaderImpreso, PaletaImpresa.Negro);
            matCarmin = CrearMaterialImpreso(shaderImpreso, PaletaImpresa.Carmin);

            var goRaiz = new GameObject("AperturaCirculoCartel");
            goRaiz.layer = OclusionCamara.CapaIgnorarRayos;
            raizOverlay = goRaiz.transform;
            raizOverlay.SetParent(contenedorCartel, false);
            raizOverlay.localPosition = new Vector3(0f, CentroCabezaYLocal, PlanoOverlayZ);
            raizOverlay.localRotation = Quaternion.identity;
            raizOverlay.localScale = Vector3.one;

            (filtroHuecoCrema, rendererHuecoCrema, mallaHuecoCrema) = CrearPiezaOverlay("HuecoCrema", 0f, matCrema);
            (filtroInteriorCrema, rendererInteriorCrema, mallaInteriorCrema) = CrearPiezaOverlay("InteriorCrema", -0.0005f, matCrema);
            (filtroBordeA, rendererBordeA, mallaBordeA) = CrearPiezaOverlay("TopeNegroInferior", -0.0012f, matNegro);
            (filtroBordeB, rendererBordeB, mallaBordeB) = CrearPiezaOverlay("TopeNegroSuperior", -0.0012f, matNegro);
            (filtroSolapaBorde, rendererSolapaBorde, mallaSolapaBorde) = CrearPiezaOverlay("SolapaBorde", -0.0018f, matNegro);
            (filtroSolapaCarmin, rendererSolapaCarmin, mallaSolapaCarmin) = CrearPiezaOverlay("SolapaCarmin", -0.0024f, matCarmin);

            ConstruirDisco(mallaInteriorCrema, RadioInteriorAro, 28);
        }

        (MeshFilter, MeshRenderer, Mesh) CrearPiezaOverlay(string nombre, float offsetZ, Material mat)
        {
            var go = new GameObject(nombre);
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(raizOverlay, false);
            go.transform.localPosition = new Vector3(0f, 0f, offsetZ);
            var malla = new Mesh { name = "Malla_" + nombre };
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.enabled = false;
            return (mf, mr, malla);
        }

        static Material CrearMaterialImpreso(Shader shader, Color color)
        {
            var mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetColor("_Color", color);
            mat.SetFloat("_Cede", 0f);
            return mat;
        }

        void AplicarVisualSiCambio(bool reducir)
        {
            if (Mathf.Abs(aperturaActual - ultimaAperturaAplicada) < 0.0005f) return;
            AplicarVisual(aperturaActual, reducir);
        }

        void AplicarVisual(float apertura, bool reducir)
        {
            ultimaAperturaAplicada = apertura;
            bool visible = apertura > 0.001f && rendererHuecoCrema != null;

            if (!visible)
            {
                FijarVisibilidadOverlay(false);
                return;
            }

            float fraccion = Mathf.Clamp01(apertura / Mathf.Max(0.05f, AperturaObjetivoNormalizada));
            float semiAng = apertura * Mathf.PI;
            float angMin = AnguloCentroHuecoRad - semiAng;
            float angMax = AnguloCentroHuecoRad + semiAng;

            // 1. Hueco crema que abre el aro carmín y sus contornos negros.
            ConstruirSectorAnular(mallaHuecoCrema, 0f, RadioExteriorHueco, angMin, angMax, 20);

            // 2. Interior del círculo en crema de papel (eco del círculo hueco de la figura).
            float escalaInt = reducir ? 1f : Mathf.SmoothStep(0.35f, 1f, fraccion);
            rendererInteriorCrema.transform.localScale = new Vector3(escalaInt, escalaInt, 1f);

            // 3. Remates negros en los dos extremos abiertos del aro carmín.
            float rInTope = RadioMedioCabeza - GrosorAroCabeza * 0.5f - GrosorBordeNegro * 0.45f;
            float rOutTope = RadioMedioCabeza + GrosorAroCabeza * 0.5f + GrosorBordeNegro * 0.45f;
            float medioTope = 0.042f;
            ConstruirSectorAnular(mallaBordeA, rInTope, rOutTope, angMin - medioTope, angMin + 0.006f, 2);
            ConstruirSectorAnular(mallaBordeB, rInTope, rOutTope, angMax - 0.006f, angMax + medioTope, 2);

            // 4. Pequeño borde del extremo del aro ligeramente tensado hacia el hilo sin estrechar el hueco abierto.
            float zSolapa = reducir ? -0.012f : desplazamientoTiradoZ * fraccion;
            float rSolIn = RadioMedioCabeza - GrosorAroCabeza * 0.44f;
            float rSolOut = RadioMedioCabeza + GrosorAroCabeza * 0.44f;
            float angSolIni = angMin - 0.24f;
            float angSolFin = angMin - 0.005f;
            ConstruirLenguetaTirada(mallaSolapaBorde, rSolIn - 0.009f, rSolOut + 0.009f, angSolIni, angSolFin, zSolapa, 6);
            ConstruirLenguetaTirada(mallaSolapaCarmin, rSolIn, rSolOut, angSolIni + 0.010f, angSolFin - 0.012f, zSolapa - 0.0005f, 6);

            FijarVisibilidadOverlay(true);
        }

        void FijarVisibilidadOverlay(bool visible)
        {
            if (rendererHuecoCrema) rendererHuecoCrema.enabled = visible;
            if (rendererInteriorCrema) rendererInteriorCrema.enabled = visible;
            if (rendererBordeA) rendererBordeA.enabled = visible;
            if (rendererBordeB) rendererBordeB.enabled = visible;
            if (rendererSolapaCarmin) rendererSolapaCarmin.enabled = visible;
            if (rendererSolapaBorde) rendererSolapaBorde.enabled = visible;
        }

        static void ConstruirDisco(Mesh malla, float radio, int segmentos)
        {
            if (!malla) return;
            var verts = new Vector3[segmentos + 1];
            var norms = new Vector3[segmentos + 1];
            var uvs = new Vector2[segmentos + 1];
            var tris = new int[segmentos * 3];

            verts[0] = Vector3.zero;
            norms[0] = Vector3.back;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segmentos; i++)
            {
                float a = (float)i / segmentos * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i + 1] = new Vector3(c * radio, s * radio, 0f);
                norms[i + 1] = Vector3.back;
                uvs[i + 1] = new Vector2(0.5f + c * 0.5f, 0.5f + s * 0.5f);

                int next = (i + 1) % segmentos + 1;
                int t = i * 3;
                // Caras mirando a -Z (hacia el embarcadero).
                tris[t] = 0;
                tris[t + 1] = next;
                tris[t + 2] = i + 1;
            }

            malla.Clear();
            malla.vertices = verts;
            malla.normals = norms;
            malla.uv = uvs;
            malla.triangles = tris;
            malla.RecalculateBounds();
        }

        static void ConstruirSectorAnular(Mesh malla, float rIn, float rOut, float angMin, float angMax, int segmentos)
        {
            if (!malla) return;
            segmentos = Mathf.Max(1, segmentos);
            int count = (segmentos + 1) * 2;
            var verts = new Vector3[count];
            var norms = new Vector3[count];
            var uvs = new Vector2[count];
            var tris = new int[segmentos * 6];

            for (int i = 0; i <= segmentos; i++)
            {
                float u = (float)i / segmentos;
                float a = Mathf.Lerp(angMin, angMax, u);
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                int idx = i * 2;
                verts[idx] = new Vector3(c * rIn, s * rIn, 0f);
                verts[idx + 1] = new Vector3(c * rOut, s * rOut, 0f);
                norms[idx] = Vector3.back;
                norms[idx + 1] = Vector3.back;
                uvs[idx] = new Vector2(u, 0f);
                uvs[idx + 1] = new Vector2(u, 1f);
            }

            for (int i = 0; i < segmentos; i++)
            {
                int i0 = i * 2, o0 = i0 + 1;
                int i1 = i0 + 2, o1 = i0 + 3;
                int t = i * 6;
                tris[t] = i0; tris[t + 1] = o1; tris[t + 2] = o0;
                tris[t + 3] = i0; tris[t + 4] = i1; tris[t + 5] = o1;
            }

            malla.Clear();
            malla.vertices = verts;
            malla.normals = norms;
            malla.uv = uvs;
            malla.triangles = tris;
            malla.RecalculateBounds();
        }

        static void ConstruirLenguetaTirada(Mesh malla, float rIn, float rOut, float angIni, float angFin, float zPunta, int segmentos)
        {
            if (!malla) return;
            segmentos = Mathf.Max(1, segmentos);
            int count = (segmentos + 1) * 2;
            var verts = new Vector3[count];
            var norms = new Vector3[count];
            var uvs = new Vector2[count];
            var tris = new int[segmentos * 6];

            for (int i = 0; i <= segmentos; i++)
            {
                float u = (float)i / segmentos;
                float a = Mathf.Lerp(angIni, angFin, u);
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                float z = zPunta * (u * u);
                float rDesp = 0.004f * u;
                int idx = i * 2;
                verts[idx] = new Vector3(c * (rIn + rDesp), s * (rIn + rDesp), z);
                verts[idx + 1] = new Vector3(c * (rOut + rDesp), s * (rOut + rDesp), z);
                norms[idx] = Vector3.back;
                norms[idx + 1] = Vector3.back;
                uvs[idx] = new Vector2(u, 0f);
                uvs[idx + 1] = new Vector2(u, 1f);
            }

            for (int i = 0; i < segmentos; i++)
            {
                int i0 = i * 2, o0 = i0 + 1;
                int i1 = i0 + 2, o1 = i0 + 3;
                int t = i * 6;
                tris[t] = i0; tris[t + 1] = o1; tris[t + 2] = o0;
                tris[t + 3] = i0; tris[t + 4] = i1; tris[t + 5] = o1;
            }

            malla.Clear();
            malla.vertices = verts;
            malla.normals = norms;
            malla.uv = uvs;
            malla.triangles = tris;
            malla.RecalculateBounds();
        }

        void DestruirRecursosVisuales()
        {
            DestruirObjeto(mallaHuecoCrema);
            DestruirObjeto(mallaInteriorCrema);
            DestruirObjeto(mallaBordeA);
            DestruirObjeto(mallaBordeB);
            DestruirObjeto(mallaSolapaCarmin);
            DestruirObjeto(mallaSolapaBorde);
            DestruirObjeto(matCrema);
            DestruirObjeto(matNegro);
            DestruirObjeto(matCarmin);
            if (raizOverlay) DestruirObjeto(raizOverlay.gameObject);
        }

        static void DestruirObjeto(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        static GestoCartelPrologo BuscarEnEscena(Scene escena)
        {
            if (escena.IsValid() && escena.isLoaded)
            {
                GameObject[] raices = escena.GetRootGameObjects();
                for (int i = 0; i < raices.Length; i++)
                {
                    GestoCartelPrologo encontrado = raices[i].GetComponentInChildren<GestoCartelPrologo>(true);
                    if (encontrado) return encontrado;
                }
            }
            return FindAnyObjectByType<GestoCartelPrologo>();
        }

        static Transform BuscarTransformEnEscena(Scene escena, string nombre)
        {
            if (!escena.IsValid() || !escena.isLoaded) return null;
            GameObject[] raices = escena.GetRootGameObjects();
            for (int i = 0; i < raices.Length; i++)
            {
                Transform encontrado = BuscarRecursivo(raices[i].transform, nombre);
                if (encontrado) return encontrado;
            }
            return null;
        }

        static Transform BuscarRecursivo(Transform actual, string nombre)
        {
            if (!actual) return null;
            if (string.Equals(actual.name, nombre, StringComparison.Ordinal)) return actual;
            for (int i = 0; i < actual.childCount; i++)
            {
                Transform res = BuscarRecursivo(actual.GetChild(i), nombre);
                if (res) return res;
            }
            return null;
        }

        GestoMojarHiloMuelle ObtenerGestoAgua() =>
            gestoAgua ? gestoAgua : gestoAgua = FindAnyObjectByType<GestoMojarHiloMuelle>();
        FiguraEterea ObtenerFigura() => figuraCache ? figuraCache : figuraCache = FindAnyObjectByType<FiguraEterea>();
        MovimientoFigura ObtenerMovimiento() => movimientoCache ? movimientoCache : movimientoCache = FindAnyObjectByType<MovimientoFigura>();
        CamaraCompuesta ObtenerCamara() => camaraCache ? camaraCache : camaraCache = FindAnyObjectByType<CamaraCompuesta>();
        MenuDePartida ObtenerMenu() => menuCache ? menuCache : menuCache = FindAnyObjectByType<MenuDePartida>();
        HiloDeTinta ObtenerHilo()
        {
            if (hiloCache) return hiloCache;
            FiguraEterea f = ObtenerFigura();
            return hiloCache = f ? f.GetComponentInChildren<HiloDeTinta>(true) : null;
        }
    }
}
