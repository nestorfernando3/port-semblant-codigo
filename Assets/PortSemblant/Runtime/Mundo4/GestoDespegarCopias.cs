using System;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PortSemblant.Juego
{
    [Serializable]
    public sealed class HojaDespegableOficina
    {
        public string etiqueta;
        public Transform transformHoja;
        public Renderer renderer;
        public Collider colisionador;
        public int grupoTiron; // 1 = primer tirón, 2 = segundo tirón, 3 = tercer tirón (la copia grande)
        public bool esCopiaGrande;
        public Vector3 posParedLocal;
        public Quaternion rotParedLocal;
        public Vector3 posCaidaLocal;
        public Quaternion rotCaidaLocal;
        public Vector4 doblezInicial;

        [NonSerialized] public bool despegada;
        [NonSerialized] public float progresoCaida; // 0 en pared, 1 en el suelo
        [NonSerialized] public float progresoFundido = 1f;
    }

    /// <summary>
    /// Gesto opcional y no persistente de la oficina vacía de Ciudad Alta:
    /// tirar con la línea (<c>E</c>, clic o botón Sur del mando) de las copias pegadas al cristal
    /// las despega en tres tirones hasta hacer caer la grande central y revelar entera la ciudad tendida
    /// tras el ventanal. No se guarda: al volver a Ciudad Alta la pared vuelve a estar cubierta.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class GestoDespegarCopias : MonoBehaviour
    {
        public const int TironesTotales = 3;

        [SerializeField] CuadroDelJugadorEnVenta visorCuadro;
        [SerializeField] Transform centroPared;
        [SerializeField] HojaDespegableOficina[] hojas = Array.Empty<HojaDespegableOficina>();
        [SerializeField] float radioAlcance = 6.2f;
        [SerializeField] float duracionCaida = 0.78f;
        [SerializeField] float duracionTironHilo = 0.40f;
        [SerializeField] AudioClip[] clipsDespegar = Array.Empty<AudioClip>();

        InputAction accionTirar;
        InputAction accionClic;
        AudioSource fuente;

        CamaraCompuesta camaraCache;
        FiguraEterea figuraCache;
        MovimientoFigura movimientoCache;
        HiloDeTinta hiloCache;
        MenuDePartida menuCache;
        GestorDeMundo gestorCache;
        bool gestorConectado;

        int tironesRealizados;
        int ordenGrupoPrimero = 1;
        int ordenGrupoSegundo = 2;
        float tiempoAnclaHilo;
        Vector3 puntoAnclaActual;
        bool atrayendoHilo;
        bool anclandoHilo;

        public int TironesRealizados => tironesRealizados;
        public bool ParedDespejada => tironesRealizados >= TironesTotales;
        public bool CopiaGrandeCaida => ComprobarCopiaGrandeCaida();
        public bool Disponible => ComprobarDisponible();
        public Vector3 PuntoAnclaActual => puntoAnclaActual;
        public int CopiasEnPared => ContarEnPared();
        public int CopiasCaidas => (hojas != null ? hojas.Length : 0) - ContarEnPared();
        public System.Collections.Generic.IReadOnlyList<HojaDespegableOficina> Hojas => hojas;
        public Transform CentroPared => centroPared;

        public void Preparar(
            CuadroDelJugadorEnVenta visor,
            Transform paredCentro,
            HojaDespegableOficina[] listaHojas,
            AudioClip[] clips)
        {
            visorCuadro = visor;
            centroPared = paredCentro;
            hojas = listaHojas ?? Array.Empty<HojaDespegableOficina>();
            clipsDespegar = clips ?? Array.Empty<AudioClip>();
        }

        void Awake()
        {
            RestaurarEstadoInicial();
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAcciones;
            ReconstruirAcciones();
            accionTirar?.Enable();
            accionClic?.Enable();
            if (clipsDespegar != null)
                for (int i = 0; i < clipsDespegar.Length; i++)
                    if (clipsDespegar[i]) MemoriaSonido.Retener(clipsDespegar[i]);
            if (Application.isPlaying)
                ConectarGestor();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            accionTirar?.Disable();
            accionClic?.Disable();
            DesconectarGestor();
            SoltarHiloSiPropio();
            if (clipsDespegar != null)
                for (int i = 0; i < clipsDespegar.Length; i++)
                    if (clipsDespegar[i]) MemoriaSonido.Liberar(clipsDespegar[i]);
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            DesconectarGestor();
            accionTirar?.Dispose();
            accionClic?.Dispose();
        }

        void ConectarGestor()
        {
            if (gestorConectado && gestorCache) return;
            gestorCache = FindAnyObjectByType<GestorDeMundo>();
            if (!gestorCache) return;
            gestorCache.AlRestaurarEstado -= RestaurarEstadoInicial;
            gestorCache.AlRestaurarEstado += RestaurarEstadoInicial;
            gestorConectado = true;
        }

        void DesconectarGestor()
        {
            if (gestorCache) gestorCache.AlRestaurarEstado -= RestaurarEstadoInicial;
            gestorConectado = false;
        }

        void ReconstruirAcciones()
        {
            bool activar = isActiveAndEnabled || (accionTirar != null && accionTirar.enabled);
            accionTirar?.Disable();
            accionTirar?.Dispose();
            accionClic?.Disable();
            accionClic?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string tec = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado);
            string man = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Mando);

            accionTirar = new InputAction("DespegarCopiasOficina", InputActionType.Button);
            accionTirar.AddBinding(string.IsNullOrEmpty(tec) ? "<Keyboard>/e" : tec);
            accionTirar.AddBinding(string.IsNullOrEmpty(man) ? "<Gamepad>/buttonSouth" : man);

            accionClic = new InputAction("ClicDespegarCopiasOficina", InputActionType.Button);
            accionClic.AddBinding("<Mouse>/leftButton");

            if (activar)
            {
                accionTirar.Enable();
                accionClic.Enable();
            }
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            if (!gestorConectado) ConectarGestor();
            if (ParedDespejada && !atrayendoHilo && !anclandoHilo && tiempoAnclaHilo <= 0f && !HayAnimacionCaidaActiva())
                return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);

            bool disp = ComprobarDisponible();
            if (disp)
            {
                bool pulsoTirar = accionTirar != null && accionTirar.WasPressedThisFrame();
                bool punteroSobreUi = Cursor.lockState != CursorLockMode.Locked &&
                    EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                int grupoPreferido = 0;
                bool pulsoClic = !punteroSobreUi && accionClic != null && accionClic.WasPressedThisFrame() &&
                    ClicValidoSobreCopias(out grupoPreferido);
                int grupoElegido = pulsoClic ? grupoPreferido : 0;

                if (pulsoTirar || pulsoClic)
                    EjecutarTiron(inmediato: false, grupoPreferido: grupoElegido);
            }

            ActualizarAnimaciones(dt);
            ActualizarHilo(disp, dt);
        }

        /// <summary>Ejecuta un tirón del gesto (1, 2 y 3 hasta hacer caer la copia grande central).</summary>
        public bool EjecutarTiron(bool inmediato = false, int grupoPreferido = 0)
        {
            if (tironesRealizados >= TironesTotales || hojas == null || hojas.Length == 0)
                return false;

            if (tironesRealizados == 0)
            {
                int elegida = ResolverGrupoInicial(grupoPreferido);
                ordenGrupoPrimero = elegida;
                ordenGrupoSegundo = elegida == 1 ? 2 : 1;
            }

            tironesRealizados++;
            int grupoADespegar = tironesRealizados switch
            {
                1 => ordenGrupoPrimero,
                2 => ordenGrupoSegundo,
                _ => 3,
            };

            Vector3 sumaPos = Vector3.zero;
            int conteoPos = 0;
            bool reducido = OpcionesDelJuego.ReducirMovimiento;

            for (int i = 0; i < hojas.Length; i++)
            {
                HojaDespegableOficina h = hojas[i];
                if (h == null || h.despegada) continue;
                bool despegarEsta = h.grupoTiron == grupoADespegar || tironesRealizados >= TironesTotales;
                if (!despegarEsta) continue;

                h.despegada = true;
                if (h.colisionador) h.colisionador.enabled = false;

                if (h.transformHoja)
                {
                    sumaPos += h.transformHoja.position;
                    conteoPos++;
                }

                if (inmediato)
                {
                    h.progresoCaida = 1f;
                    h.progresoFundido = 1f;
                }
                else if (reducido)
                {
                    h.progresoCaida = 1f;
                    h.progresoFundido = 0f;
                }
                else
                {
                    h.progresoCaida = 0f;
                    h.progresoFundido = 1f;
                }
                AplicarTransformYShader(h);
            }

            // Al completar el segundo tirón, las esquinas de la copia grande se sueltan como señal visual.
            if (tironesRealizados == 2)
            {
                for (int i = 0; i < hojas.Length; i++)
                {
                    HojaDespegableOficina h = hojas[i];
                    if (h != null && !h.despegada && h.esCopiaGrande)
                        AplicarTransformYShader(h);
                }
            }

            if (conteoPos > 0)
            {
                puntoAnclaActual = sumaPos / conteoPos;
                tiempoAnclaHilo = inmediato || reducido ? 0f : duracionTironHilo;
            }

            if (!inmediato)
                ReproducirSonidoDespegar();

            return true;
        }

        /// <summary>Fija instantáneamente 0, 1, 2 o 3 tirones para capturas reproducibles.</summary>
        public void FijarTironesParaCaptura(int cantidad)
        {
            RestaurarEstadoInicial();
            int meta = Mathf.Clamp(cantidad, 0, TironesTotales);
            for (int i = 0; i < meta; i++)
                EjecutarTiron(inmediato: true, grupoPreferido: 1);
        }

        public void ReiniciarPared() => RestaurarEstadoInicial();

        void RestaurarEstadoInicial()
        {
            tironesRealizados = 0;
            ordenGrupoPrimero = 1;
            ordenGrupoSegundo = 2;
            tiempoAnclaHilo = 0f;
            if (hojas == null) return;

            for (int i = 0; i < hojas.Length; i++)
            {
                HojaDespegableOficina h = hojas[i];
                if (h == null) continue;
                h.despegada = false;
                h.progresoCaida = 0f;
                h.progresoFundido = 1f;
                if (h.colisionador) h.colisionador.enabled = true;
                AplicarTransformYShader(h);
            }
        }

        void ActualizarAnimaciones(float dt)
        {
            if (hojas == null) return;
            bool reducido = OpcionesDelJuego.ReducirMovimiento;

            for (int i = 0; i < hojas.Length; i++)
            {
                HojaDespegableOficina h = hojas[i];
                if (h == null || !h.despegada) continue;

                bool cambio = false;
                if (reducido)
                {
                    if (h.progresoCaida < 1f) { h.progresoCaida = 1f; cambio = true; }
                    if (h.progresoFundido < 1f)
                    {
                        h.progresoFundido = Mathf.MoveTowards(h.progresoFundido, 1f, dt / 0.55f);
                        cambio = true;
                    }
                }
                else if (h.progresoCaida < 1f)
                {
                    float dur = h.esCopiaGrande ? duracionCaida * 1.25f : duracionCaida;
                    h.progresoCaida = Mathf.MoveTowards(h.progresoCaida, 1f, dt / Mathf.Max(0.1f, dur));
                    h.progresoFundido = 1f;
                    cambio = true;
                }

                if (cambio)
                    AplicarTransformYShader(h);
            }
        }

        bool HayAnimacionCaidaActiva()
        {
            if (hojas == null) return false;
            for (int i = 0; i < hojas.Length; i++)
            {
                HojaDespegableOficina h = hojas[i];
                if (h != null && h.despegada && (h.progresoCaida < 1f || h.progresoFundido < 1f))
                    return true;
            }
            return false;
        }

        void AplicarTransformYShader(HojaDespegableOficina h)
        {
            if (h == null || !h.transformHoja) return;

            if (!h.despegada)
            {
                h.transformHoja.localPosition = h.posParedLocal;
                h.transformHoja.localRotation = h.rotParedLocal;
                Vector4 dob = h.doblezInicial;
                if (h.esCopiaGrande && tironesRealizados == 2)
                    dob = new Vector4(0.68f, 0.62f, 0.36f, 1f);
                AplicarDoblezYOpacidad(h.renderer, dob, 1f);
                return;
            }

            float u = Mathf.Clamp01(h.progresoCaida);
            float s = Mathf.SmoothStep(0f, 1f, u);
            Vector3 pos = Vector3.Lerp(h.posParedLocal, h.posCaidaLocal, s);
            // Al despegarse se separa hacia delante del cristal y planea antes de posarse en el suelo.
            float arcoZ = Mathf.Sin(u * Mathf.PI) * (h.esCopiaGrande ? -0.95f : -0.62f);
            float vaivenX = Mathf.Sin(u * Mathf.PI * 1.6f) * (h.esCopiaGrande ? 0.16f : 0.24f);
            pos.z += arcoZ;
            pos.x += vaivenX;

            h.transformHoja.localPosition = pos;
            h.transformHoja.localRotation = Quaternion.Slerp(h.rotParedLocal, h.rotCaidaLocal, s);

            float curl = Mathf.Lerp(0.88f, 0.14f, s);
            Vector4 dobCaida = new(curl, 0.56f, h.esCopiaGrande ? 0.28f : 0.22f, h.doblezInicial.w >= 0f ? 1f : -1f);
            AplicarDoblezYOpacidad(h.renderer, dobCaida, h.progresoFundido);
        }

        void AplicarDoblezYOpacidad(Renderer r, Vector4 doblez, float opacidad)
        {
            if (!r) return;
            if (!visorCuadro) visorCuadro = FindAnyObjectByType<CuadroDelJugadorEnVenta>();
            if (visorCuadro)
                visorCuadro.FijarDoblezYOpacidad(r, doblez, opacidad);
        }

        void ActualizarHilo(bool disponible, float dt)
        {
            HiloDeTinta hilo = ObtenerHilo();
            if (!hilo) return;

            if (tiempoAnclaHilo > 0f)
            {
                tiempoAnclaHilo = Mathf.Max(0f, tiempoAnclaHilo - dt);
                hilo.AnclaExterna = puntoAnclaActual;
                hilo.AtraccionPunta = null;
                anclandoHilo = true;
                atrayendoHilo = false;
                return;
            }

            if (anclandoHilo)
            {
                hilo.AnclaExterna = null;
                anclandoHilo = false;
            }

            if (disponible && BuscarHojaMasCercana(out HojaDespegableOficina cercana))
            {
                Vector3 esquina = cercana.transformHoja.TransformPoint(new Vector3(0.32f, 0.26f, -0.04f));
                hilo.AtraccionPunta = esquina;
                atrayendoHilo = true;
            }
            else if (atrayendoHilo)
            {
                hilo.AtraccionPunta = null;
                atrayendoHilo = false;
            }
        }

        void SoltarHiloSiPropio()
        {
            HiloDeTinta hilo = ObtenerHilo();
            if (!hilo) return;
            if (anclandoHilo) { hilo.AnclaExterna = null; anclandoHilo = false; }
            if (atrayendoHilo) { hilo.AtraccionPunta = null; atrayendoHilo = false; }
        }

        bool ComprobarDisponible()
        {
            if (tironesRealizados >= TironesTotales || hojas == null || hojas.Length == 0) return false;
            MenuDePartida menu = ObtenerMenu();
            if (menu && (menu.Abierto || menu.EnSecuenciaFinal || menu.CerroEnEsteFotograma)) return false;

            GestorDeMundo gestor = ObtenerGestor();
            if (gestor)
            {
                if (gestor.EnTransicionDeMundo) return false;
                if (gestor.Vinetas && gestor.Vinetas.Activa) return false;
                if (gestor.CierreDeBarrio && gestor.CierreDeBarrio.Visible) return false;
                if (gestor.SueloSeguro && gestor.SueloSeguro.EstaRescatando) return false;
            }

            CamaraCompuesta cam = ObtenerCamara();
            if (cam && (cam.BloquearInteraccionExterna || cam.EstaEncuadrando || cam.EnPlanoBreve ||
                cam.SaltoPlanoBreveEnEsteFotograma || cam.SignoCercano != null))
                return false;

            MovimientoFigura mov = ObtenerMovimiento();
            if (mov && (mov.Bloqueado || mov.EstaEnElAire || mov.EstaEnMancha || mov.SuprimirMovimientoPorRescate))
                return false;

            FiguraEterea fig = ObtenerFigura();
            if (!fig) return false;

            Vector3 refPos = centroPared ? centroPared.position : transform.position;
            Vector3 d = fig.transform.position - refPos;
            if (Mathf.Abs(d.y) > 2.8f) return false;
            d.y = 0f;
            if (d.sqrMagnitude <= radioAlcance * radioAlcance) return true;

            return BuscarHojaMasCercana(out HojaDespegableOficina cercana) && cercana != null;
        }

        bool BuscarHojaMasCercana(out HojaDespegableOficina mejor)
        {
            mejor = null;
            FiguraEterea fig = ObtenerFigura();
            if (!fig || hojas == null) return false;

            Vector3 posFig = fig.transform.position;
            float mejorDistSq = 5.4f * 5.4f;
            for (int i = 0; i < hojas.Length; i++)
            {
                HojaDespegableOficina h = hojas[i];
                if (h == null || h.despegada || !h.transformHoja) continue;
                Vector3 d = h.transformHoja.position - posFig;
                d.y *= 0.35f;
                float sq = d.sqrMagnitude;
                if (sq < mejorDistSq)
                {
                    mejorDistSq = sq;
                    mejor = h;
                }
            }
            return mejor != null;
        }

        int ResolverGrupoInicial(int preferencia)
        {
            if (preferencia == 1 || preferencia == 2) return preferencia;
            FiguraEterea fig = ObtenerFigura();
            if (fig && centroPared)
            {
                // Si la figura está a la derecha (entrando desde la escalinata), despega primero el lado derecho (grupo 1).
                return fig.transform.position.x >= centroPared.position.x ? 1 : 2;
            }
            return 1;
        }

        bool ClicValidoSobreCopias(out int grupoPreferido)
        {
            grupoPreferido = 0;
            Camera cam = Camera.main;
            if (!cam) return true;

            Ray rayo = Cursor.lockState == CursorLockMode.Locked
                ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                : cam.ScreenPointToRay(Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));

            if (Physics.Raycast(rayo, out RaycastHit hit, 14f, ~0, QueryTriggerInteraction.Collide))
            {
                for (int i = 0; i < hojas.Length; i++)
                {
                    HojaDespegableOficina h = hojas[i];
                    if (h != null && !h.despegada && h.colisionador == hit.collider)
                    {
                        grupoPreferido = h.grupoTiron;
                        return true;
                    }
                }
            }

            // En cámara libre o clic sin apuntar al milímetro, permite tirar si está delante del ventanal.
            return true;
        }

        void ReproducirSonidoDespegar()
        {
            if (!Application.isPlaying || clipsDespegar == null || clipsDespegar.Length == 0) return;
            AudioClip clip = clipsDespegar[(tironesRealizados - 1) % clipsDespegar.Length];
            if (!clip) return;
            if (!fuente)
            {
                fuente = gameObject.AddComponent<AudioSource>();
                fuente.playOnAwake = false;
                fuente.loop = false;
                fuente.spatialBlend = 0.65f;
                fuente.minDistance = 2f;
                fuente.maxDistance = 14f;
            }
            MemoriaSonido.AsegurarCargado(clip);
            fuente.PlayOneShot(clip, 0.48f * MezcladorDeVolumen.Voces);
        }

        bool ComprobarCopiaGrandeCaida()
        {
            if (hojas == null) return false;
            for (int i = 0; i < hojas.Length; i++)
                if (hojas[i] != null && hojas[i].esCopiaGrande)
                    return hojas[i].despegada;
            return false;
        }

        int ContarEnPared()
        {
            if (hojas == null) return 0;
            int n = 0;
            for (int i = 0; i < hojas.Length; i++)
                if (hojas[i] != null && !hojas[i].despegada)
                    n++;
            return n;
        }

        CamaraCompuesta ObtenerCamara() => camaraCache ? camaraCache : camaraCache = FindAnyObjectByType<CamaraCompuesta>();
        FiguraEterea ObtenerFigura() => figuraCache ? figuraCache : figuraCache = FindAnyObjectByType<FiguraEterea>();
        MovimientoFigura ObtenerMovimiento() => movimientoCache ? movimientoCache : movimientoCache = FindAnyObjectByType<MovimientoFigura>();
        GestorDeMundo ObtenerGestor() => gestorCache ? gestorCache : gestorCache = FindAnyObjectByType<GestorDeMundo>();
        MenuDePartida ObtenerMenu() => menuCache ? menuCache : menuCache = FindAnyObjectByType<MenuDePartida>();
        HiloDeTinta ObtenerHilo()
        {
            if (hiloCache) return hiloCache;
            FiguraEterea f = ObtenerFigura();
            return hiloCache = f ? f.GetComponentInChildren<HiloDeTinta>(true) : null;
        }
    }
}
