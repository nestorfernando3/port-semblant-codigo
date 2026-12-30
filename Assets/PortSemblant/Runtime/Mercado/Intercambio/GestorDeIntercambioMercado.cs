using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Mercado.Intercambio
{
    /// <summary>
    /// Orquesta los intercambios visibles entre comprador y vendedor al rehacerse cada puesto del Mercado:
    /// - Sin nubes ni textos, duración de 4,8 a 5,6 s, cada puesto con su trato propio y el de secado distinto según uso.
    /// - Nunca detiene ni retrasa la compra ni altera TiempoPrimeraContenta.
    /// - Solo un trato activo a la vez; se corta limpio si la figura se aleja o la Silueta llega.
    /// - Con movimiento reducido: dos composiciones fijas separadas por fundido al papel.
    /// - Se ejecuta después de ComportamientoPersonaje (5), ComportamientoMundo2..4 (6) y CompradorDelMercado (20).
    /// </summary>
    [DefaultExecutionOrder(30)]
    public sealed class GestorDeIntercambioMercado : MonoBehaviour
    {
        public const float DistanciaInicioFigura = 11.5f;
        public const float DistanciaCorteFigura = 9.2f;
        public const float RadioCorteSilueta = 4.2f;

        [Header("Prefabs de mercancía y pago")]
        [SerializeField] GameObject prefabPaquetePapel;
        [SerializeField] GameObject prefabCucuruchoFrito;
        [SerializeField] GameObject prefabBloqueHielo;
        [SerializeField] GameObject prefabBaldeVivo;
        [SerializeField] GameObject prefabAtadoSeco;
        [SerializeField] GameObject prefabPescaFresca;
        [SerializeField] GameObject prefabRolloLona;
        [SerializeField] GameObject prefabRomana;
        [SerializeField] GameObject prefabMoneda;
        [SerializeField] GameObject prefabHuevo;

        [Header("Sonidos breves de trato")]
        [SerializeField] AudioClip sfxPapel;
        [SerializeField] AudioClip sfxMoneda;
        [SerializeField] AudioClip sfxHuevo;
        [SerializeField] AudioClip sfxApreton;
        [SerializeField] AudioClip sfxHieloPeso;
        [SerializeField] AudioClip sfxFreir;
        [SerializeField] AudioClip sfxRomana;
        [SerializeField] AudioClip sfxRegateo;
        [SerializeField] AudioClip sfxReparto;
        [SerializeField] AudioClip sfxLona;

        GestorDeMundo gestor;
        JuegoDelMercado mercado;
        AudioSource fuenteSfx;
        bool enlazado;

        readonly List<SignoEnEscena> signosSuscritos = new(6);
        readonly Dictionary<string, (CompradorDelMercado comprador, float tiempo)> ultimoCompradorPorPuesto = new(StringComparer.Ordinal);
        readonly HashSet<string> tratosVistos = new(StringComparer.Ordinal);

        // Objetos instanciados en escena para el trato activo (sin crear ni destruir cada fotograma).
        Transform contenedorProps;
        readonly Dictionary<TipoTratoMercado, GameObject> instanciasMercancia = new();
        GameObject instanciaRomana;
        GameObject instanciaMoneda;
        GameObject instanciaHuevo;

        // Estado del trato en curso.
        bool tratoActivo;
        DefinicionTratoMercado defActiva;
        SignoEnEscena signoActivo;
        HabitanteEnEscena vendedorActivo;
        EsqueletoPersonaje esqVendedor;
        CompradorDelMercado compradorActivo;
        EsqueletoPersonaje esqComprador;
        GameObject propMercanciaActual;
        GameObject propPagoActual;

        Vector3 posInicialVendedor;
        Quaternion rotInicialVendedor;
        Vector3 posInicialComprador;
        Quaternion rotInicialComprador;
        Vector3 posDestinoVendedor;
        Quaternion rotDestinoVendedor;
        Vector3 posDestinoComprador;
        Quaternion rotDestinoComprador;

        float tiempoTrato;
        FaseTratoMercado faseActual = FaseTratoMercado.Inactivo;
        bool sfxPrepararDisparado;
        bool sfxPagoDisparado;

        // Movimiento reducido: dos composiciones fijas y fundido al papel.
        bool enModoReducirMovimiento;
        int composicionReducidaActual;
        bool fundidoLanzado;
        bool transicionFundidoAplicada;
        float opacidadFundidoAlCambiarComposicion;

        // Telemetría medida en cada fotograma real sobre huesos y objetos reales.
        bool enContactoTraspasoEsteFotograma;
        bool enContactoPagoEsteFotograma;
        float distManoVendedorMercanciaActual = -1f;
        float distManoCompradorMercanciaActual = -1f;
        float maxDistManoVendedorMercancia;
        float maxDistManoCompradorMercancia;
        int muestrasContactoMercanciaAmbasManos;
        float distManoVendedorPagoActual = -1f;
        float distManoCompradorPagoActual = -1f;
        float maxDistManoVendedorPago;
        float maxDistManoCompradorPago;
        int muestrasContactoPagoAmbasManos;

        /// <summary>Permite desactivar tratos en pruebas de comparación de tiempo de compra con y sin trato.</summary>
        public bool IntercambiosHabilitados { get; set; } = true;

        public bool TratoEnCurso => tratoActivo;
        public DefinicionTratoMercado DefinicionActiva => defActiva;
        public TipoTratoMercado? TipoActivo => tratoActivo ? defActiva.Tipo : (TipoTratoMercado?)null;
        public string IdSignoActivo => tratoActivo ? defActiva.IdSigno : null;
        public string IdPersonaActiva => tratoActivo ? defActiva.IdPersona : null;
        public FaseTratoMercado FaseActual => faseActual;
        public float TiempoEnTrato => tiempoTrato;
        public float DuracionTratoActual => tratoActivo ? defActiva.DuracionTotal : 0f;
        public int TotalTratosIniciados { get; private set; }
        public int TotalTratosCompletados { get; private set; }
        public int TotalTratosInterrumpidos { get; private set; }
        public MotivoCorteIntercambio UltimoMotivoCorte { get; private set; }

        public bool EnContactoTraspasoEsteFotograma => enContactoTraspasoEsteFotograma;
        public bool EnContactoPagoEsteFotograma => enContactoPagoEsteFotograma;
        public float DistManoVendedorMercanciaActual => distManoVendedorMercanciaActual;
        public float DistManoCompradorMercanciaActual => distManoCompradorMercanciaActual;
        public float MaxDistManoVendedorMercancia => maxDistManoVendedorMercancia;
        public float MaxDistManoCompradorMercancia => maxDistManoCompradorMercancia;
        public int MuestrasContactoMercanciaAmbasManos => muestrasContactoMercanciaAmbasManos;
        public float DistManoVendedorPagoActual => distManoVendedorPagoActual;
        public float DistManoCompradorPagoActual => distManoCompradorPagoActual;
        public float MaxDistManoVendedorPago => maxDistManoVendedorPago;
        public float MaxDistManoCompradorPago => maxDistManoCompradorPago;
        public int MuestrasContactoPagoAmbasManos => muestrasContactoPagoAmbasManos;

        public bool EnModoReducirMovimiento => enModoReducirMovimiento;
        public int ComposicionReducidaActual => composicionReducidaActual;
        public bool TransicionFundidoAplicada => transicionFundidoAplicada;
        public float OpacidadFundidoAlCambiarComposicion => opacidadFundidoAlCambiarComposicion;

        public Transform TransformMercanciaActiva => propMercanciaActual ? propMercanciaActual.transform : null;
        public Transform TransformPagoActivo => propPagoActual ? propPagoActual.transform : null;
        public Transform TransformVendedorActivo => vendedorActivo ? vendedorActivo.transform : null;
        public Transform TransformCompradorActivo => compradorActivo ? compradorActivo.transform : null;

        public void PrepararEnEditor(
            GameObject pPaquete, GameObject pCucurucho, GameObject pHielo, GameObject pBalde,
            GameObject pAtadoSeco, GameObject pPescaFresca, GameObject pRolloLona,
            GameObject pRomana, GameObject pMoneda, GameObject pHuevo,
            AudioClip cPapel, AudioClip cMoneda, AudioClip cHuevo, AudioClip cApreton,
            AudioClip cHieloPeso, AudioClip cFreir, AudioClip cRomana,
            AudioClip cRegateo, AudioClip cReparto, AudioClip cLona)
        {
            prefabPaquetePapel = pPaquete;
            prefabCucuruchoFrito = pCucurucho;
            prefabBloqueHielo = pHielo;
            prefabBaldeVivo = pBalde;
            prefabAtadoSeco = pAtadoSeco;
            prefabPescaFresca = pPescaFresca;
            prefabRolloLona = pRolloLona;
            prefabRomana = pRomana;
            prefabMoneda = pMoneda;
            prefabHuevo = pHuevo;

            sfxPapel = cPapel;
            sfxMoneda = cMoneda;
            sfxHuevo = cHuevo;
            sfxApreton = cApreton;
            sfxHieloPeso = cHieloPeso;
            sfxFreir = cFreir;
            sfxRomana = cRomana;
            sfxRegateo = cRegateo;
            sfxReparto = cReparto;
            sfxLona = cLona;
        }

        void OnEnable()
        {
            CompradorDelMercado.AlEntrarEnContenta += AlEntrarCompradorContento;
        }

        void OnDisable()
        {
            CompradorDelMercado.AlEntrarEnContenta -= AlEntrarCompradorContento;
            DesuscribirSignos();
            if (tratoActivo)
                CortarIntercambioLimpio(MotivoCorteIntercambio.CambioDeMundo);
        }

        void OnDestroy()
        {
            CompradorDelMercado.AlEntrarEnContenta -= AlEntrarCompradorContento;
            DesuscribirSignos();
            if (tratoActivo)
                CortarIntercambioLimpio(MotivoCorteIntercambio.CambioDeMundo);
        }

        void Start() => IntentarEnlazar();

        void Update()
        {
            if (!enlazado && !IntentarEnlazar()) return;

            if (!EsMundo1Activo())
            {
                if (tratoActivo)
                    CortarIntercambioLimpio(MotivoCorteIntercambio.CambioDeMundo);
                return;
            }

            if (!tratoActivo) return;

            // Comprueba condiciones de interrupción limpia sin retrasar ni bloquear el juego.
            if (!signoActivo || !vendedorActivo || !compradorActivo)
            {
                CortarIntercambioLimpio(MotivoCorteIntercambio.ParticipanteNulo);
                return;
            }

            if (gestor && gestor.EnTransicionDeMundo)
            {
                CortarIntercambioLimpio(MotivoCorteIntercambio.CambioDeMundo);
                return;
            }

            Vector3 centroTrato = (posDestinoVendedor + posDestinoComprador) * 0.5f;
            if (gestor && gestor.Figura)
            {
                float dFig = DistanciaXZ(gestor.Figura.transform.position, centroTrato);
                if (dFig > DistanciaCorteFigura)
                {
                    CortarIntercambioLimpio(MotivoCorteIntercambio.FiguraSeFue);
                    return;
                }
            }

            if (mercado && mercado.Silueta && mercado.Silueta.Activa)
            {
                bool amenazaEste = mercado.Silueta.AmenazaA(defActiva.IdSigno);
                float dSil = Mathf.Min(
                    DistanciaXZ(mercado.Silueta.Posicion, centroTrato),
                    DistanciaXZ(mercado.Silueta.transform.position, centroTrato));
                if (amenazaEste || dSil <= RadioCorteSilueta)
                {
                    CortarIntercambioLimpio(MotivoCorteIntercambio.SiluetaLlego);
                    return;
                }
            }

            if (EstaPausadoPorMenu()) return;

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            AvanzarRelojTrato(dt);

            if (tratoActivo && mercado && mercado.Globos &&
                ((compradorActivo && mercado.Globos.TieneGloboPara(compradorActivo.transform)) ||
                 (vendedorActivo && mercado.Globos.TieneGloboPara(vendedorActivo.transform))))
            {
                mercado.Globos.LimpiarTodo();
            }
        }

        void LateUpdate()
        {
            if (!tratoActivo) return;
            if (!signoActivo || !vendedorActivo || !compradorActivo)
            {
                CortarIntercambioLimpio(MotivoCorteIntercambio.ParticipanteNulo);
                return;
            }
            if (mercado && mercado.Globos &&
                (mercado.Globos.TieneGloboPara(compradorActivo.transform) || mercado.Globos.TieneGloboPara(vendedorActivo.transform)))
            {
                mercado.Globos.LimpiarTodo();
            }
            AplicarCoreografiaEIk();
        }

        bool IntentarEnlazar()
        {
            gestor = FindAnyObjectByType<GestorDeMundo>();
            mercado = FindAnyObjectByType<JuegoDelMercado>();
            if (!gestor || !gestor.Listo || !mercado || !mercado.Listo) return false;

            fuenteSfx = GetComponent<AudioSource>();
            if (!fuenteSfx) fuenteSfx = gameObject.AddComponent<AudioSource>();
            fuenteSfx.playOnAwake = false;
            fuenteSfx.spatialBlend = 0.65f;
            fuenteSfx.minDistance = 2.0f;
            fuenteSfx.maxDistance = 16.0f;

            mercado.Intercambio = this;
            AsegurarPropsInstanciados();
            SuscribirSignos();
            enlazado = true;
            return true;
        }

        void SuscribirSignos()
        {
            DesuscribirSignos();
            string[] ids = { "umbral-cestas", "frito", "hielo", "vivo", "seco", "toldos" };
            for (int i = 0; i < ids.Length; i++)
            {
                SignoEnEscena s = gestor.BuscarSignoEnEscena(ids[i]);
                if (!s) continue;
                s.AlAplicarRehecho += AlAplicarRehechoDeSigno;
                s.AlRetirarRehecho += AlRetirarRehechoDeSigno;
                signosSuscritos.Add(s);
            }
        }

        void DesuscribirSignos()
        {
            for (int i = 0; i < signosSuscritos.Count; i++)
            {
                SignoEnEscena s = signosSuscritos[i];
                if (!s) continue;
                s.AlAplicarRehecho -= AlAplicarRehechoDeSigno;
                s.AlRetirarRehecho -= AlRetirarRehechoDeSigno;
            }
            signosSuscritos.Clear();
        }

        void AlEntrarCompradorContento(CompradorDelMercado comprador, PuestoMercadoJuego puesto)
        {
            if (!comprador || puesto == null || string.IsNullOrEmpty(puesto.IdSigno)) return;
            ultimoCompradorPorPuesto[puesto.IdSigno] = (comprador, Time.time);
        }

        void AlAplicarRehechoDeSigno(SignoEnEscena signo, string idPersona, bool inmediato)
        {
            if (!signo || !signo.Datos) return;
            string idSigno = signo.Datos.idSigno;
            if (!CatalogoTratosMercado.Buscar(idSigno, idPersona, out DefinicionTratoMercado def)) return;

            if (inmediato)
            {
                // Al cargar una partida guardada no se dispara un trato de golpe.
                tratosVistos.Add(def.ClaveUnica);
                return;
            }

            if (!IntercambiosHabilitados) return;
            if (tratoActivo) return; // Solo hay un trato en marcha a la vez.
            if (tratosVistos.Contains(def.ClaveUnica)) return;

            CompradorDelMercado comprador = ResolverCompradorPara(idSigno, signo.transform.TransformPoint(def.PosCompradorLocal));
            if (!comprador) return;

            // Si la figura ya se fue lejos o la Silueta está encima, no arranca.
            Vector3 centro = signo.transform.TransformPoint((def.PosVendedorLocal + def.PosCompradorLocal) * 0.5f);
            if (gestor && gestor.Figura && DistanciaXZ(gestor.Figura.transform.position, centro) > DistanciaInicioFigura)
                return;
            if (mercado && mercado.Silueta && mercado.Silueta.Activa &&
                (mercado.Silueta.AmenazaA(idSigno) ||
                 Mathf.Min(DistanciaXZ(mercado.Silueta.Posicion, centro), DistanciaXZ(mercado.Silueta.transform.position, centro)) <= RadioCorteSilueta))
                return;

            IniciarTratoInterno(signo, def, comprador);
        }

        void AlRetirarRehechoDeSigno(SignoEnEscena signo)
        {
            if (!signo || !signo.Datos) return;
            string prefijo = signo.Datos.idSigno + "|";
            tratosVistos.RemoveWhere(k => k.StartsWith(prefijo, StringComparison.Ordinal));
            if (tratoActivo && signoActivo == signo)
                CortarIntercambioLimpio(MotivoCorteIntercambio.SignoRetirado);
        }

        /// <summary>
        /// Inicia de forma determinista un trato concreto (útil para pruebas de contacto, capturas y verificación).
        /// </summary>
        public bool IniciarTratoExplicito(string idSigno, string idPersona = null, CompradorDelMercado compradorForzado = null)
        {
            if (!enlazado && !IntentarEnlazar()) return false;
            SignoEnEscena signo = gestor.BuscarSignoEnEscena(idSigno);
            if (!signo) return false;
            string persona = string.IsNullOrEmpty(idPersona) ? signo.PersonaElegida : idPersona;
            if (!CatalogoTratosMercado.Buscar(idSigno, persona, out DefinicionTratoMercado def)) return false;

            if (tratoActivo)
                CortarIntercambioLimpio(MotivoCorteIntercambio.OtroTrato);

            CompradorDelMercado comprador = compradorForzado
                ? compradorForzado
                : ResolverCompradorPara(idSigno, signo.transform.TransformPoint(def.PosCompradorLocal), permitirCualquiera: true);
            if (!comprador) return false;

            return IniciarTratoInterno(signo, def, comprador);
        }

        /// <summary>Fija un instante exacto del trato activo (para capturas reproducibles sin adivinar fotogramas).</summary>
        public void FijarTiempoParaCaptura(float nuevoTiempo)
        {
            if (!tratoActivo) return;
            tiempoTrato = Mathf.Clamp(nuevoTiempo, 0f, defActiva.DuracionTotal - 0.01f);
            faseActual = CatalogoTratosMercado.EvaluarFase(defActiva, tiempoTrato);
            if (enModoReducirMovimiento)
                composicionReducidaActual = CatalogoTratosMercado.ComposicionReducida(defActiva, tiempoTrato);
            AplicarCoreografiaEIk();
        }

        /// <summary>Limpia el historial de tratos ya vistos (usado al reiniciar pruebas en la misma escena).</summary>
        public void ReiniciarHistorialDeTratos()
        {
            if (tratoActivo) CortarIntercambioLimpio(MotivoCorteIntercambio.SignoRetirado);
            tratosVistos.Clear();
            ultimoCompradorPorPuesto.Clear();
        }

        public void CortarIntercambioLimpio(MotivoCorteIntercambio motivo)
        {
            if (!tratoActivo) return;

            UltimoMotivoCorte = motivo;
            TotalTratosInterrumpidos++;
            FinalizarYRestaurar(completado: false);
        }

        bool IniciarTratoInterno(SignoEnEscena signo, DefinicionTratoMercado def, CompradorDelMercado comprador)
        {
            VarianteVisualDeUso variante = signo.BuscarVariante(def.IdPersona);
            HabitanteEnEscena vendedor = variante != null ? variante.habitante : signo.GetComponentInChildren<HabitanteEnEscena>(true);
            if (!vendedor || !comprador) return false;

            AsegurarPropsInstanciados();
            OcultarTodosLosProps();

            tratosVistos.Add(def.ClaveUnica);
            tratoActivo = true;
            defActiva = def;
            signoActivo = signo;
            vendedorActivo = vendedor;
            compradorActivo = comprador;

            esqVendedor = IkManosIntercambio.ObtenerEsqueletoOriginal(vendedor.transform);
            esqComprador = comprador.EsqueletoPropio ?? IkManosIntercambio.ObtenerEsqueletoOriginal(comprador.transform);

            posInicialVendedor = vendedor.transform.position;
            rotInicialVendedor = vendedor.transform.rotation;
            posInicialComprador = comprador.transform.position;
            rotInicialComprador = comprador.transform.rotation;

            posDestinoVendedor = signo.transform.TransformPoint(def.PosVendedorLocal);
            posDestinoVendedor.y = 0f;
            posDestinoComprador = signo.transform.TransformPoint(def.PosCompradorLocal);
            posDestinoComprador.y = 0f;

            Vector3 dirVC = posDestinoComprador - posDestinoVendedor;
            dirVC.y = 0f;
            if (dirVC.sqrMagnitude < 0.001f) dirVC = signo.transform.forward;
            dirVC.Normalize();
            rotDestinoVendedor = Quaternion.LookRotation(dirVC, Vector3.up);
            rotDestinoComprador = Quaternion.LookRotation(-dirVC, Vector3.up);

            // Sin nubes ni textos durante el intercambio.
            comprador.FijarEnIntercambio(true);
            if (mercado && mercado.Globos &&
                (mercado.Globos.TieneGloboPara(comprador.transform) || mercado.Globos.TieneGloboPara(vendedor.transform)))
                mercado.Globos.LimpiarTodo();

            // Guarda y limpia el prop de mercancía y pago para este puesto.
            instanciasMercancia.TryGetValue(def.Tipo, out propMercanciaActual);
            propPagoActual = def.TipoPago switch
            {
                TipoPagoTrato.Moneda => instanciaMoneda,
                TipoPagoTrato.Huevo => instanciaHuevo,
                _ => null,
            };

            tiempoTrato = 0f;
            faseActual = FaseTratoMercado.Senalar;
            sfxPrepararDisparado = false;
            sfxPagoDisparado = false;

            enModoReducirMovimiento = OpcionesDelJuego.ReducirMovimiento;
            composicionReducidaActual = 1;
            fundidoLanzado = false;
            transicionFundidoAplicada = false;
            opacidadFundidoAlCambiarComposicion = 0f;

            ReiniciarMedicionesDeContacto();
            TotalTratosIniciados++;

            AplicarCoreografiaEIk();
            return true;
        }

        void AvanzarRelojTrato(float dt)
        {
            tiempoTrato += dt;

            if (enModoReducirMovimiento)
            {
                // Espera a que el fundido al papel alcance el pico antes de avanzar la segunda mitad.
                if (fundidoLanzado && !transicionFundidoAplicada)
                {
                    tiempoTrato = defActiva.DuracionTotal * 0.5f;
                    return;
                }

                int deseada = CatalogoTratosMercado.ComposicionReducida(defActiva, tiempoTrato);
                if (deseada == 2 && !fundidoLanzado)
                {
                    fundidoLanzado = true;
                    tiempoTrato = defActiva.DuracionTotal * 0.5f;
                    FundidoDePapel fundido = FundidoDePapel.Asegurar(transform);
                    fundido.PulsoTransicion(0.14f, () =>
                    {
                        if (!tratoActivo) return;
                        opacidadFundidoAlCambiarComposicion = fundido.Opacidad;
                        composicionReducidaActual = 2;
                        transicionFundidoAplicada = true;
                        DispararSonidoPago();
                    });
                    return;
                }
                if (!sfxPrepararDisparado && tiempoTrato >= 0.15f)
                {
                    sfxPrepararDisparado = true;
                    DispararSonidoPreparar();
                }
            }
            else
            {
                faseActual = CatalogoTratosMercado.EvaluarFase(defActiva, tiempoTrato);
                if (!sfxPrepararDisparado && faseActual >= FaseTratoMercado.PrepararOPesar)
                {
                    sfxPrepararDisparado = true;
                    DispararSonidoPreparar();
                }
                if (!sfxPagoDisparado && faseActual >= FaseTratoMercado.DarACambio)
                {
                    sfxPagoDisparado = true;
                    DispararSonidoPago();
                }
            }

            if (tiempoTrato >= defActiva.DuracionTotal)
            {
                TotalTratosCompletados++;
                FinalizarYRestaurar(completado: true);
            }
        }

        void FinalizarYRestaurar(bool completado)
        {
            if (esqVendedor != null) IkManosIntercambio.FijarEscalaObjetosPropios(esqVendedor, 1f, 1f);
            if (esqComprador != null) IkManosIntercambio.FijarEscalaObjetosPropios(esqComprador, 1f, 1f);

            if (vendedorActivo)
            {
                if (enModoReducirMovimiento)
                    vendedorActivo.AplicarEstado(vendedorActivo.EnGestoPropio, inmediato: true);
                ComportamientoPersonaje comp = vendedorActivo.GetComponentInChildren<ComportamientoPersonaje>(true);
                if (comp) comp.Avanzar(0f);
            }

            if (compradorActivo)
                compradorActivo.FijarEnIntercambio(false);

            if (fuenteSfx && !completado)
                fuenteSfx.Stop();

            OcultarTodosLosProps();

            tratoActivo = false;
            faseActual = FaseTratoMercado.Inactivo;
            enContactoTraspasoEsteFotograma = false;
            enContactoPagoEsteFotograma = false;
            signoActivo = null;
            vendedorActivo = null;
            compradorActivo = null;
            esqVendedor = null;
            esqComprador = null;
            propMercanciaActual = null;
            propPagoActual = null;
        }

        void AplicarCoreografiaEIk()
        {
            // 1. Posiciona suavemente a vendedor y comprador frente a frente sin teletransporte brusco.
            float mezPos = enModoReducirMovimiento ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempoTrato / 0.45f));
            vendedorActivo.transform.SetPositionAndRotation(
                Vector3.Lerp(posInicialVendedor, posDestinoVendedor, mezPos),
                Quaternion.Slerp(rotInicialVendedor, rotDestinoVendedor, mezPos));
            compradorActivo.transform.SetPositionAndRotation(
                Vector3.Lerp(posInicialComprador, posDestinoComprador, mezPos),
                Quaternion.Slerp(rotInicialComprador, rotDestinoComprador, mezPos));

            // 2. Evalúa poses de cuerpo entero (peso, pausas, cabeza, inclinación) y las aplica a ambos esqueletos.
            float uFase = CalcularProgresoFase(defActiva, faseActual, tiempoTrato);
            PoseArticulada poseV = PosesIntercambioMercado.EvaluarVendedor(defActiva, faseActual, uFase, enModoReducirMovimiento, composicionReducidaActual);
            PoseArticulada poseC = PosesIntercambioMercado.EvaluarComprador(defActiva, faseActual, uFase, enModoReducirMovimiento, composicionReducidaActual);

            esqVendedor?.Aplicar(poseV, Vector3.zero, Vector3.zero, 0f, 0f);
            esqComprador?.Aplicar(poseC, Vector3.zero, Vector3.zero, 0f, 0f);

            // Endereza los brazos antes del IK para neutralizar cualquier pose cooptada guardada en escena.
            IkManosIntercambio.LimpiarArticulacionesBrazos(esqVendedor, vendedorActivo.transform);
            IkManosIntercambio.LimpiarArticulacionesBrazos(esqComprador, compradorActivo.transform);

            // Oculta herramientas/paraguas/cargas propias durante el trato para que manos y mercancía se lean limpias.
            IkManosIntercambio.FijarEscalaObjetosPropios(esqVendedor, 0.001f, 0.001f);
            IkManosIntercambio.FijarEscalaObjetosPropios(esqComprador, 0.001f, 0.001f);

            // 3. Convierte puntos clave del puesto al mundo.
            Transform tSigno = signoActivo.transform;
            Vector3 pSenalar = tSigno.TransformPoint(defActiva.PuntoSenalarLocal);
            Vector3 pRecoger = tSigno.TransformPoint(defActiva.PuntoRecogerLocal);
            Vector3 pPreparar = tSigno.TransformPoint(defActiva.PuntoPrepararLocal);
            Vector3 pTraspaso = tSigno.TransformPoint(defActiva.PuntoTraspasoLocal);
            Vector3 pPago = tSigno.TransformPoint(defActiva.PuntoPagoLocal);

            // Polos naturales de codo siempre relativos al hombro real (abajo-afuera-atrás, nunca sobre la cabeza).
            Vector3 poloVD = IkManosIntercambio.CalcularPoloNatural(esqVendedor, vendedorActivo.transform, derecha: true);
            Vector3 poloVI = IkManosIntercambio.CalcularPoloNatural(esqVendedor, vendedorActivo.transform, derecha: false);
            Vector3 poloCD = IkManosIntercambio.CalcularPoloNatural(esqComprador, compradorActivo.transform, derecha: true);
            Vector3 poloCI = IkManosIntercambio.CalcularPoloNatural(esqComprador, compradorActivo.transform, derecha: false);

            // Puntos de descanso natural junto a la cintura/pecho de cada persona (y aplica reposo a los 4 brazos antes del gesto activo).
            Vector3 reposoVD = vendedorActivo.transform.position + vendedorActivo.transform.right * 0.24f + vendedorActivo.transform.forward * 0.22f + Vector3.up * 1.04f;
            Vector3 reposoVI = vendedorActivo.transform.position - vendedorActivo.transform.right * 0.24f + vendedorActivo.transform.forward * 0.22f + Vector3.up * 1.04f;
            Vector3 reposoCD = compradorActivo.transform.position + compradorActivo.transform.right * 0.24f + compradorActivo.transform.forward * 0.22f + Vector3.up * 1.04f;
            Vector3 reposoCI = compradorActivo.transform.position - compradorActivo.transform.right * 0.24f + compradorActivo.transform.forward * 0.22f + Vector3.up * 1.04f;

            IkManosIntercambio.ResolverBrazo(esqVendedor, true, IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, true, reposoVD), poloVD, 1f);
            IkManosIntercambio.ResolverBrazo(esqVendedor, false, IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, false, reposoVI), poloVI, 1f);
            IkManosIntercambio.ResolverBrazo(esqComprador, true, IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, true, reposoCD), poloCD, 1f);
            IkManosIntercambio.ResolverBrazo(esqComprador, false, IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, false, reposoCI), poloCI, 1f);

            // Puntos de sujeción junto al pecho al recibir o guardar mercancía/pago.
            Vector3 pechoCompradorIzq = compradorActivo.transform.position - compradorActivo.transform.right * 0.18f + compradorActivo.transform.forward * 0.30f + Vector3.up * 1.14f;
            Vector3 pechoCompradorDer = compradorActivo.transform.position + compradorActivo.transform.right * 0.18f + compradorActivo.transform.forward * 0.28f + Vector3.up * 1.12f;
            Vector3 pechoVendedorIzq = vendedorActivo.transform.position - vendedorActivo.transform.right * 0.18f + vendedorActivo.transform.forward * 0.26f + Vector3.up * 1.14f;
            Vector3 pechoVendedorDer = vendedorActivo.transform.position + vendedorActivo.transform.right * 0.18f + vendedorActivo.transform.forward * 0.28f + Vector3.up * 1.12f;

            enContactoTraspasoEsteFotograma = false;
            enContactoPagoEsteFotograma = false;
            distManoVendedorMercanciaActual = -1f;
            distManoCompradorMercanciaActual = -1f;
            distManoVendedorPagoActual = -1f;
            distManoCompradorPagoActual = -1f;

            if (instanciaRomana) instanciaRomana.SetActive(false);
            if (propPagoActual) propPagoActual.SetActive(false);

            // 4. Modo reducido: dos cuadros fijos claros con contacto real medido en ambos.
            if (enModoReducirMovimiento)
            {
                AplicarComposicionReducida(
                    pTraspaso, pPago,
                    pechoCompradorIzq, pechoVendedorDer,
                    poloVD, poloVI, poloCD, poloCI);
                return;
            }

            // 5. Coreografía continua (5 tiempos claros).
            switch (faseActual)
            {
                case FaseTratoMercado.Senalar:
                {
                    if (propMercanciaActual) propMercanciaActual.SetActive(false);
                    float wSen = Mathf.Sin(uFase * Mathf.PI);
                    Vector3 destSen = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, derecha: true, pSenalar);
                    IkManosIntercambio.ResolverBrazo(esqComprador, derecha: true, destSen, poloCD, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(uFase * 1.8f)));
                    Vector3 esperaV = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, derecha: true, Vector3.Lerp(pechoVendedorDer, pRecoger, 0.28f * wSen));
                    IkManosIntercambio.ResolverBrazo(esqVendedor, derecha: true, esperaV, poloVD, 0.75f);
                    break;
                }

                case FaseTratoMercado.Elegir:
                {
                    float uAgarre = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(uFase / 0.45f));
                    float uTrae = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((uFase - 0.45f) / 0.55f));
                    Vector3 posObj = Vector3.Lerp(pRecoger, pPreparar, uTrae);
                    Vector3 metaVD = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, derecha: true, posObj);
                    IkManosIntercambio.ResolverBrazo(esqVendedor, derecha: true, metaVD, poloVD, Mathf.Lerp(0.55f, 1f, uAgarre));

                    if (propMercanciaActual)
                    {
                        bool vis = uFase >= 0.30f;
                        propMercanciaActual.SetActive(vis);
                        if (vis)
                        {
                            Vector3 manoVD = IkManosIntercambio.PosicionManoMundo(esqVendedor, true, metaVD);
                            ColocarMercancia(propMercanciaActual.transform, manoVD, vendedorActivo.transform.rotation);
                        }
                    }

                    // El comprador baja suavemente el brazo tras señalar.
                    Vector3 bajaC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, true, Vector3.Lerp(pSenalar, pechoCompradorDer, uFase));
                    IkManosIntercambio.ResolverBrazo(esqComprador, true, bajaC, poloCD, 1f - uFase * 0.6f);
                    break;
                }

                case FaseTratoMercado.PrepararOPesar:
                {
                    AplicarFasePreparar(
                        uFase, pPreparar, pTraspaso, pPago,
                        pechoCompradorDer, pechoVendedorIzq,
                        poloVD, poloVI, poloCD, poloCI);
                    break;
                }

                case FaseTratoMercado.PasarMercancia:
                {
                    // Punto común garantizado dentro del alcance de ambas personas, con ligero descenso por peso real.
                    float descensoPeso = Mathf.Sin(uFase * Mathf.PI) * defActiva.PesoMercancia;
                    Vector3 puntoComun = IkManosIntercambio.AcotarEnAlcanceComun(
                        esqVendedor, true, esqComprador, false,
                        pTraspaso + Vector3.down * descensoPeso);

                    Vector3 objPos;
                    if (uFase < 0.25f)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, uFase / 0.25f);
                        objPos = Vector3.Lerp(pPreparar, puntoComun, k);
                        Vector3 mV = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, true, objPos);
                        Vector3 mC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, false, Vector3.Lerp(pechoCompradorIzq, puntoComun, k));
                        IkManosIntercambio.ResolverBrazo(esqVendedor, true, mV, poloVD, 1f);
                        IkManosIntercambio.ResolverBrazo(esqComprador, false, mC, poloCI, k);
                        objPos = IkManosIntercambio.PosicionManoMundo(esqVendedor, true, mV);
                    }
                    else if (uFase <= 0.72f)
                    {
                        // CONTACTO SIMULTÁNEO DE AMBAS MANOS abrazando ambos costados de la mercancía real (< 4 cm cada mano).
                        Vector3 ejeEntrega = compradorActivo.transform.position - vendedorActivo.transform.position;
                        ejeEntrega.y = 0f;
                        ejeEntrega = ejeEntrega.sqrMagnitude > 1e-4f ? ejeEntrega.normalized : signoActivo.transform.forward;
                        Vector3 objetivoV = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, true, puntoComun - ejeEntrega * 0.018f);
                        Vector3 objetivoC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, false, puntoComun + ejeEntrega * 0.018f);

                        IkManosIntercambio.ResolverBrazo(esqVendedor, true, objetivoV, poloVD, 1f);
                        IkManosIntercambio.ResolverBrazo(esqComprador, false, objetivoC, poloCI, 1f);

                        Vector3 manoV = IkManosIntercambio.PosicionManoMundo(esqVendedor, true, objetivoV);
                        Vector3 manoC = IkManosIntercambio.PosicionManoMundo(esqComprador, false, objetivoC);
                        objPos = (manoV + manoC) * 0.5f;

                        if (propMercanciaActual)
                        {
                            propMercanciaActual.SetActive(true);
                            ColocarMercancia(propMercanciaActual.transform, objPos, Quaternion.Slerp(vendedorActivo.transform.rotation, compradorActivo.transform.rotation, 0.5f));
                            RegistrarMedicionMercancia(manoV, manoC, propMercanciaActual.transform.position);
                        }
                        break;
                    }
                    else
                    {
                        float k = Mathf.SmoothStep(0f, 1f, (uFase - 0.72f) / 0.28f);
                        Vector3 destinoC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, false, pechoCompradorIzq);
                        Vector3 metaC = Vector3.Lerp(puntoComun, destinoC, k);
                        Vector3 metaV = Vector3.Lerp(puntoComun, pechoVendedorDer, k * 0.85f);
                        IkManosIntercambio.ResolverBrazo(esqComprador, false, metaC, poloCI, 1f);
                        IkManosIntercambio.ResolverBrazo(esqVendedor, true, metaV, poloVD, 1f - k * 0.45f);
                        objPos = IkManosIntercambio.PosicionManoMundo(esqComprador, false, metaC);
                    }

                    if (propMercanciaActual)
                    {
                        propMercanciaActual.SetActive(true);
                        ColocarMercancia(propMercanciaActual.transform, objPos, compradorActivo.transform.rotation);
                    }
                    break;
                }

                case FaseTratoMercado.DarACambio:
                {
                    // El comprador sostiene la mercancía recibida con su mano izquierda mientras paga/estrecha con la derecha.
                    Vector3 metaHoldC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, false, pechoCompradorIzq);
                    IkManosIntercambio.ResolverBrazo(esqComprador, false, metaHoldC, poloCI, 1f);
                    if (propMercanciaActual)
                    {
                        propMercanciaActual.SetActive(true);
                        ColocarMercancia(propMercanciaActual.transform, IkManosIntercambio.PosicionManoMundo(esqComprador, false, metaHoldC), compradorActivo.transform.rotation);
                    }

                    AplicarFasePago(uFase, pPago, pechoCompradorDer, pechoVendedorIzq, pechoVendedorDer, poloVD, poloVI, poloCD);
                    break;
                }

                case FaseTratoMercado.Despedida:
                {
                    // Comprador lleva ya la mercancía pegada a sí; vendedor recoge la moneda/huevo hacia su delantal.
                    Vector3 metaHoldC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, false, pechoCompradorIzq);
                    IkManosIntercambio.ResolverBrazo(esqComprador, false, metaHoldC, poloCI, 1f - uFase * 0.4f);
                    if (propMercanciaActual)
                    {
                        propMercanciaActual.SetActive(true);
                        ColocarMercancia(propMercanciaActual.transform, IkManosIntercambio.PosicionManoMundo(esqComprador, false, metaHoldC), compradorActivo.transform.rotation);
                    }
                    if (propPagoActual && defActiva.TipoPago != TipoPagoTrato.PromesaMano)
                    {
                        Vector3 metaRecV = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, false, pechoVendedorIzq);
                        IkManosIntercambio.ResolverBrazo(esqVendedor, false, metaRecV, poloVI, 1f - uFase * 0.6f);
                        propPagoActual.SetActive(uFase < 0.72f);
                        if (propPagoActual.activeSelf)
                            propPagoActual.transform.SetPositionAndRotation(
                                IkManosIntercambio.PosicionManoMundo(esqVendedor, false, metaRecV),
                                vendedorActivo.transform.rotation);
                    }
                    break;
                }
            }
        }

        void AplicarFasePreparar(
            float uFase,
            Vector3 pPreparar, Vector3 pTraspaso, Vector3 pPago,
            Vector3 pechoCompradorDer, Vector3 pechoVendedorIzq,
            Vector3 poloVD, Vector3 poloVI, Vector3 poloCD, Vector3 poloCI)
        {
            if (defActiva.UsaRomana)
            {
                // Lo trae vivo: pesa el balde pequeño colgado de la romana de mano con rebote físico.
                float rebote = Mathf.Sin(uFase * Mathf.PI * 3f) * Mathf.Exp(-uFase * 1.4f) * 0.045f;
                Vector3 manoRomana = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, false, pPreparar + Vector3.up * (0.20f + rebote));
                IkManosIntercambio.ResolverBrazo(esqVendedor, false, manoRomana, poloVI, 1f);
                Vector3 anilla = IkManosIntercambio.PosicionManoMundo(esqVendedor, false, manoRomana);

                if (instanciaRomana)
                {
                    instanciaRomana.SetActive(true);
                    instanciaRomana.transform.SetPositionAndRotation(anilla, vendedorActivo.transform.rotation * Quaternion.Euler(0f, 0f, rebote * 110f));
                }

                Vector3 gancho = anilla + vendedorActivo.transform.rotation * new Vector3(-0.04f, -0.17f, 0f);
                Vector3 metaVD = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, true, gancho);
                IkManosIntercambio.ResolverBrazo(esqVendedor, true, metaVD, poloVD, 0.85f);

                if (propMercanciaActual)
                {
                    propMercanciaActual.SetActive(true);
                    ColocarMercancia(propMercanciaActual.transform, gancho, vendedorActivo.transform.rotation);
                }
                return;
            }

            if (defActiva.EsRegateo)
            {
                // Quien seca REGATEA: vendedor alza el atado; comprador enseña oferta con la mano y luego la sube.
                float alza = Mathf.Sin(uFase * Mathf.PI) * 0.14f;
                Vector3 posAtado = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, true, pPreparar + Vector3.up * alza);
                IkManosIntercambio.ResolverBrazo(esqVendedor, true, posAtado, poloVD, 1f);

                // Mano izquierda del vendedor niega con gesto claro en la primera mitad y luego ata en la segunda.
                Vector3 gestoV = uFase < 0.50f
                    ? pPreparar + vendedorActivo.transform.right * (-0.22f + Mathf.Sin(uFase * Mathf.PI * 6f) * 0.07f) + Vector3.up * 0.08f
                    : posAtado;
                IkManosIntercambio.ResolverBrazo(esqVendedor, false, IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, false, gestoV), poloVI, 0.95f);

                // Comprador enseña moneda en oferta (subiendo la mano al mejorar la propuesta).
                float subidaOferta = uFase < 0.50f ? 0f : 0.09f * Mathf.SmoothStep(0f, 1f, (uFase - 0.50f) / 0.25f);
                Vector3 ofertaC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, true, Vector3.Lerp(pechoCompradorDer, pPago, 0.72f) + Vector3.up * subidaOferta);
                IkManosIntercambio.ResolverBrazo(esqComprador, true, ofertaC, poloCD, 0.95f);
                if (propPagoActual)
                {
                    propPagoActual.SetActive(true);
                    propPagoActual.transform.SetPositionAndRotation(IkManosIntercambio.PosicionManoMundo(esqComprador, true, ofertaC), compradorActivo.transform.rotation);
                }

                if (propMercanciaActual)
                {
                    propMercanciaActual.SetActive(true);
                    ColocarMercancia(propMercanciaActual.transform, IkManosIntercambio.PosicionManoMundo(esqVendedor, true, posAtado), vendedorActivo.transform.rotation);
                }
                return;
            }

            if (defActiva.EsReparto)
            {
                // Quien pesca REPARTE: separa dos porciones abriendo las manos sobre la red y ofrece una al comprador.
                float apertura = Mathf.Sin(uFase * Mathf.PI) * 0.24f;
                Vector3 dRep = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, true, pPreparar + vendedorActivo.transform.right * (0.06f + apertura * 0.45f));
                Vector3 iRep = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, false, pPreparar - vendedorActivo.transform.right * (0.12f + apertura));
                IkManosIntercambio.ResolverBrazo(esqVendedor, true, dRep, poloVD, 1f);
                IkManosIntercambio.ResolverBrazo(esqVendedor, false, iRep, poloVI, 0.92f);

                // El comprador se lleva una mano abierta al pecho con gesto de recibo agradecido.
                Vector3 gestoC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, true, pechoCompradorDer + compradorActivo.transform.forward * 0.08f);
                IkManosIntercambio.ResolverBrazo(esqComprador, true, gestoC, poloCD, 0.75f);

                if (propMercanciaActual)
                {
                    propMercanciaActual.SetActive(true);
                    ColocarMercancia(propMercanciaActual.transform, IkManosIntercambio.PosicionManoMundo(esqVendedor, true, dRep), vendedorActivo.transform.rotation);
                }
                return;
            }

            // Envolver o sopesar estándar (cestas, frito, hielo, toldos): ambas manos del vendedor manipulan la pieza.
            float pesoDip = Mathf.Sin(uFase * Mathf.PI * 2f) * defActiva.PesoMercancia * 0.7f;
            float envuelta = Mathf.Sin(uFase * Mathf.PI * 4f) * 0.045f;
            Vector3 centroPrep = pPreparar + Vector3.down * Mathf.Abs(pesoDip);
            Vector3 mD = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, true, centroPrep + vendedorActivo.transform.right * (0.07f + envuelta * 0.4f));
            Vector3 mI = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, false, centroPrep - vendedorActivo.transform.right * (0.07f - envuelta * 0.4f));
            IkManosIntercambio.ResolverBrazo(esqVendedor, true, mD, poloVD, 1f);
            IkManosIntercambio.ResolverBrazo(esqVendedor, false, mI, poloVI, 1f);

            if (propMercanciaActual)
            {
                propMercanciaActual.SetActive(true);
                Vector3 posCentro = (IkManosIntercambio.PosicionManoMundo(esqVendedor, true, mD)
                                     + IkManosIntercambio.PosicionManoMundo(esqVendedor, false, mI)) * 0.5f;
                ColocarMercancia(propMercanciaActual.transform, posCentro, vendedorActivo.transform.rotation);
            }
        }

        void AplicarFasePago(
            float uFase,
            Vector3 pPago,
            Vector3 pechoCompradorDer, Vector3 pechoVendedorIzq, Vector3 pechoVendedorDer,
            Vector3 poloVD, Vector3 poloVI, Vector3 poloCD)
        {
            bool esPromesa = defActiva.TipoPago == TipoPagoTrato.PromesaMano;
            bool manoVendedorDerecha = esPromesa; // Promesa: mano D con mano D; Moneda/Huevo: mano I vendedor con mano D comprador.
            Vector3 poloV = manoVendedorDerecha ? poloVD : poloVI;
            Vector3 reposoV = manoVendedorDerecha ? pechoVendedorDer : pechoVendedorIzq;

            float sacudidaPromesa = esPromesa && uFase >= 0.22f && uFase <= 0.78f
                ? Mathf.Sin(((uFase - 0.22f) / 0.56f) * Mathf.PI * 2f) * 0.055f
                : 0f;

            Vector3 puntoComun = IkManosIntercambio.AcotarEnAlcanceComun(
                esqVendedor, manoVendedorDerecha, esqComprador, true,
                pPago + Vector3.up * sacudidaPromesa);

            if (uFase < 0.22f)
            {
                float k = Mathf.SmoothStep(0f, 1f, uFase / 0.22f);
                Vector3 mC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, true, Vector3.Lerp(pechoCompradorDer, puntoComun, k));
                Vector3 mV = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, manoVendedorDerecha, Vector3.Lerp(reposoV, puntoComun, k));
                IkManosIntercambio.ResolverBrazo(esqComprador, true, mC, poloCD, k);
                IkManosIntercambio.ResolverBrazo(esqVendedor, manoVendedorDerecha, mV, poloV, k);
                if (propPagoActual)
                {
                    propPagoActual.SetActive(true);
                    propPagoActual.transform.SetPositionAndRotation(IkManosIntercambio.PosicionManoMundo(esqComprador, true, mC), compradorActivo.transform.rotation);
                }
            }
            else if (uFase <= 0.78f)
            {
                // CONTACTO SIMULTÁNEO DE AMBAS MANOS en la moneda, el huevo o el apretón de promesa.
                IkManosIntercambio.ResolverBrazo(esqComprador, true, puntoComun, poloCD, 1f);
                IkManosIntercambio.ResolverBrazo(esqVendedor, manoVendedorDerecha, puntoComun, poloV, 1f);

                Vector3 manoV = IkManosIntercambio.PosicionManoMundo(esqVendedor, manoVendedorDerecha, puntoComun);
                Vector3 manoC = IkManosIntercambio.PosicionManoMundo(esqComprador, true, puntoComun);
                Vector3 centro = (manoV + manoC) * 0.5f;

                if (propPagoActual)
                {
                    propPagoActual.SetActive(true);
                    propPagoActual.transform.SetPositionAndRotation(centro, Quaternion.Slerp(compradorActivo.transform.rotation, vendedorActivo.transform.rotation, 0.5f));
                }

                RegistrarMedicionPago(manoV, manoC, propPagoActual ? propPagoActual.transform.position : centro);
            }
            else
            {
                float k = Mathf.SmoothStep(0f, 1f, (uFase - 0.78f) / 0.22f);
                Vector3 mC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, true, Vector3.Lerp(puntoComun, pechoCompradorDer, k));
                Vector3 mV = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, manoVendedorDerecha, Vector3.Lerp(puntoComun, reposoV, k));
                IkManosIntercambio.ResolverBrazo(esqComprador, true, mC, poloCD, 1f - k * 0.45f);
                IkManosIntercambio.ResolverBrazo(esqVendedor, manoVendedorDerecha, mV, poloV, 1f);
                if (propPagoActual)
                {
                    propPagoActual.SetActive(true);
                    propPagoActual.transform.SetPositionAndRotation(IkManosIntercambio.PosicionManoMundo(esqVendedor, manoVendedorDerecha, mV), vendedorActivo.transform.rotation);
                }
            }
        }

        void AplicarComposicionReducida(
            Vector3 pTraspaso, Vector3 pPago,
            Vector3 pechoCompradorIzq, Vector3 pechoVendedorDer,
            Vector3 poloVD, Vector3 poloVI, Vector3 poloCD, Vector3 poloCI)
        {
            if (composicionReducidaActual == 1)
            {
                // Composición fija 1: entrega de mercancía con ambas manos abrazando el objeto real (< 4 cm cada mano).
                Vector3 punto = IkManosIntercambio.AcotarEnAlcanceComun(esqVendedor, true, esqComprador, false, pTraspaso);
                Vector3 ejeEntrega = compradorActivo.transform.position - vendedorActivo.transform.position;
                ejeEntrega.y = 0f;
                ejeEntrega = ejeEntrega.sqrMagnitude > 1e-4f ? ejeEntrega.normalized : signoActivo.transform.forward;
                Vector3 objV = IkManosIntercambio.AcotarEnAlcancePropio(esqVendedor, true, punto - ejeEntrega * 0.018f);
                Vector3 objC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, false, punto + ejeEntrega * 0.018f);

                IkManosIntercambio.ResolverBrazo(esqVendedor, true, objV, poloVD, 1f);
                IkManosIntercambio.ResolverBrazo(esqComprador, false, objC, poloCI, 1f);

                Vector3 manoV = IkManosIntercambio.PosicionManoMundo(esqVendedor, true, objV);
                Vector3 manoC = IkManosIntercambio.PosicionManoMundo(esqComprador, false, objC);
                Vector3 centro = (manoV + manoC) * 0.5f;

                if (propMercanciaActual)
                {
                    propMercanciaActual.SetActive(true);
                    ColocarMercancia(propMercanciaActual.transform, centro, Quaternion.Slerp(vendedorActivo.transform.rotation, compradorActivo.transform.rotation, 0.5f));
                    RegistrarMedicionMercancia(manoV, manoC, propMercanciaActual.transform.position);
                }
            }
            else
            {
                // Composición fija 2: mercancía ya recibida por quien compra + entrega a cambio (moneda/huevo/promesa).
                Vector3 metaHoldC = IkManosIntercambio.AcotarEnAlcancePropio(esqComprador, false, pechoCompradorIzq);
                IkManosIntercambio.ResolverBrazo(esqComprador, false, metaHoldC, poloCI, 1f);
                if (propMercanciaActual)
                {
                    propMercanciaActual.SetActive(true);
                    ColocarMercancia(propMercanciaActual.transform, IkManosIntercambio.PosicionManoMundo(esqComprador, false, metaHoldC), compradorActivo.transform.rotation);
                }

                bool esPromesa = defActiva.TipoPago == TipoPagoTrato.PromesaMano;
                bool manoVD = esPromesa;
                Vector3 poloV = manoVD ? poloVD : poloVI;
                Vector3 punto = IkManosIntercambio.AcotarEnAlcanceComun(esqVendedor, manoVD, esqComprador, true, pPago);
                IkManosIntercambio.ResolverBrazo(esqVendedor, manoVD, punto, poloV, 1f);
                IkManosIntercambio.ResolverBrazo(esqComprador, true, punto, poloCD, 1f);

                Vector3 manoV = IkManosIntercambio.PosicionManoMundo(esqVendedor, manoVD, punto);
                Vector3 manoC = IkManosIntercambio.PosicionManoMundo(esqComprador, true, punto);
                Vector3 centro = (manoV + manoC) * 0.5f;

                if (propPagoActual)
                {
                    propPagoActual.SetActive(true);
                    propPagoActual.transform.SetPositionAndRotation(centro, Quaternion.Slerp(compradorActivo.transform.rotation, vendedorActivo.transform.rotation, 0.5f));
                }
                RegistrarMedicionPago(manoV, manoC, propPagoActual ? propPagoActual.transform.position : centro);
            }
        }

        void ColocarMercancia(Transform prop, Vector3 posicionMano, Quaternion rotacion)
        {
            // Los objetos colgantes (balde, atado seco, pesca fresca) cuelgan a plomo desde su asa/lazo en la mano.
            if (defActiva.Tipo is TipoTratoMercado.Vivo or TipoTratoMercado.SecoRegatea or TipoTratoMercado.SecoReparte)
            {
                Vector3 fwd = rotacion * Vector3.forward;
                fwd.y = 0f;
                Quaternion vertical = fwd.sqrMagnitude > 0.001f ? Quaternion.LookRotation(fwd.normalized, Vector3.up) : Quaternion.identity;
                prop.SetPositionAndRotation(posicionMano, vertical);
            }
            else
            {
                prop.SetPositionAndRotation(posicionMano, rotacion);
            }
        }

        void RegistrarMedicionMercancia(Vector3 manoV, Vector3 manoC, Vector3 posObjeto)
        {
            float dV = Vector3.Distance(manoV, posObjeto);
            float dC = Vector3.Distance(manoC, posObjeto);
            enContactoTraspasoEsteFotograma = true;
            distManoVendedorMercanciaActual = dV;
            distManoCompradorMercanciaActual = dC;
            if (dV > maxDistManoVendedorMercancia) maxDistManoVendedorMercancia = dV;
            if (dC > maxDistManoCompradorMercancia) maxDistManoCompradorMercancia = dC;
            muestrasContactoMercanciaAmbasManos++;
        }

        void RegistrarMedicionPago(Vector3 manoV, Vector3 manoC, Vector3 posObjetivo)
        {
            float dV = Vector3.Distance(manoV, posObjetivo);
            float dC = Vector3.Distance(manoC, posObjetivo);
            enContactoPagoEsteFotograma = true;
            distManoVendedorPagoActual = dV;
            distManoCompradorPagoActual = dC;
            if (dV > maxDistManoVendedorPago) maxDistManoVendedorPago = dV;
            if (dC > maxDistManoCompradorPago) maxDistManoCompradorPago = dC;
            muestrasContactoPagoAmbasManos++;
        }

        void ReiniciarMedicionesDeContacto()
        {
            enContactoTraspasoEsteFotograma = false;
            enContactoPagoEsteFotograma = false;
            distManoVendedorMercanciaActual = -1f;
            distManoCompradorMercanciaActual = -1f;
            maxDistManoVendedorMercancia = 0f;
            maxDistManoCompradorMercancia = 0f;
            muestrasContactoMercanciaAmbasManos = 0;
            distManoVendedorPagoActual = -1f;
            distManoCompradorPagoActual = -1f;
            maxDistManoVendedorPago = 0f;
            maxDistManoCompradorPago = 0f;
            muestrasContactoPagoAmbasManos = 0;
        }

        void DispararSonidoPreparar()
        {
            AudioClip clip = defActiva.Tipo switch
            {
                TipoTratoMercado.CestasMar => sfxPapel,
                TipoTratoMercado.Frito => sfxFreir,
                TipoTratoMercado.Hielo => sfxHieloPeso,
                TipoTratoMercado.Vivo => sfxRomana,
                TipoTratoMercado.SecoRegatea => sfxRegateo,
                TipoTratoMercado.SecoReparte => sfxReparto,
                TipoTratoMercado.Toldos => sfxLona,
                _ => sfxPapel,
            };
            ReproducirSfxEnPuesto(clip, 0.72f);
        }

        void DispararSonidoPago()
        {
            AudioClip clip = defActiva.TipoPago switch
            {
                TipoPagoTrato.Moneda => sfxMoneda,
                TipoPagoTrato.Huevo => sfxHuevo,
                TipoPagoTrato.PromesaMano => sfxApreton,
                _ => sfxMoneda,
            };
            ReproducirSfxEnPuesto(clip, 0.76f);
        }

        void ReproducirSfxEnPuesto(AudioClip clip, float volumenBase)
        {
            if (!fuenteSfx || !clip) return;
            float vol = Mathf.Clamp01(volumenBase * MezcladorDeVolumen.Voces);
            if (vol <= 0.001f) return;
            if (signoActivo)
                fuenteSfx.transform.position = (posDestinoVendedor + posDestinoComprador) * 0.5f + Vector3.up * 1.2f;
            fuenteSfx.PlayOneShot(clip, vol);
        }

        void AsegurarPropsInstanciados()
        {
            if (contenedorProps) return;
            contenedorProps = new GameObject("PropsIntercambio").transform;
            contenedorProps.SetParent(transform, false);

            GameObject Inst(GameObject pref, string nombre, float escala = 1.15f)
            {
                if (!pref) return null;
                GameObject go = Instantiate(pref, contenedorProps);
                go.name = nombre;
                go.transform.localScale = Vector3.one * escala;
                foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
                    Destroy(col);
                OrigenEstable.Fijar(go);
                go.SetActive(false);
                return go;
            }

            instanciasMercancia[TipoTratoMercado.CestasMar] = Inst(prefabPaquetePapel, "Prop_PaquetePapel", 1.32f);
            instanciasMercancia[TipoTratoMercado.Frito] = Inst(prefabCucuruchoFrito, "Prop_CucuruchoFrito", 1.24f);
            instanciasMercancia[TipoTratoMercado.Hielo] = Inst(prefabBloqueHielo, "Prop_BloqueHielo", 1.28f);
            instanciasMercancia[TipoTratoMercado.Vivo] = Inst(prefabBaldeVivo, "Prop_BaldeVivo", 1.15f);
            instanciasMercancia[TipoTratoMercado.SecoRegatea] = Inst(prefabAtadoSeco, "Prop_AtadoSeco", 1.24f);
            instanciasMercancia[TipoTratoMercado.SecoReparte] = Inst(prefabPescaFresca, "Prop_PescaFresca", 1.22f);
            instanciasMercancia[TipoTratoMercado.Toldos] = Inst(prefabRolloLona, "Prop_RolloLona", 1.28f);
            instanciaRomana = Inst(prefabRomana, "Prop_Romana", 1.28f);
            instanciaMoneda = Inst(prefabMoneda, "Prop_Moneda", 1.95f);
            instanciaHuevo = Inst(prefabHuevo, "Prop_Huevo", 1.48f);
        }

        void OcultarTodosLosProps()
        {
            foreach (GameObject g in instanciasMercancia.Values)
                if (g) g.SetActive(false);
            if (instanciaRomana) instanciaRomana.SetActive(false);
            if (instanciaMoneda) instanciaMoneda.SetActive(false);
            if (instanciaHuevo) instanciaHuevo.SetActive(false);
        }

        CompradorDelMercado ResolverCompradorPara(string idSigno, Vector3 posObjetivo, bool permitirCualquiera = false)
        {
            if (ultimoCompradorPorPuesto.TryGetValue(idSigno, out var reg) &&
                reg.comprador && reg.comprador.gameObject.activeInHierarchy &&
                Time.time - reg.tiempo < 3.0f)
            {
                return reg.comprador;
            }

            if (!mercado || mercado.Compradores == null) return null;
            CompradorDelMercado mejor = null;
            float menorDist = permitirCualquiera ? float.PositiveInfinity : 6.0f;
            for (int i = 0; i < mercado.Compradores.Count; i++)
            {
                CompradorDelMercado c = mercado.Compradores[i];
                if (!c || !c.gameObject.activeInHierarchy || c.EnIntercambio) continue;
                float d = DistanciaXZ(c.transform.position, posObjetivo);
                if (d < menorDist)
                {
                    menorDist = d;
                    mejor = c;
                }
            }
            return mejor;
        }

        bool EsMundo1Activo() =>
            gestor && gestor.MundoActivo && gestor.MundoActivo.idMundo == "mundo-1";

        bool EstaPausadoPorMenu() =>
            gestor && gestor.Menu && (gestor.Menu.Abierto || gestor.Menu.EnSecuenciaFinal);

        static float CalcularProgresoFase(in DefinicionTratoMercado def, FaseTratoMercado fase, float t)
        {
            float ini = 0f, fin = def.DuracionTotal;
            switch (fase)
            {
                case FaseTratoMercado.Senalar: ini = 0f; fin = def.TFinSenalar; break;
                case FaseTratoMercado.Elegir: ini = def.TFinSenalar; fin = def.TFinElegir; break;
                case FaseTratoMercado.PrepararOPesar: ini = def.TFinElegir; fin = def.TFinPreparar; break;
                case FaseTratoMercado.PasarMercancia: ini = def.TFinPreparar; fin = def.TFinTraspaso; break;
                case FaseTratoMercado.DarACambio: ini = def.TFinTraspaso; fin = def.TFinPago; break;
                case FaseTratoMercado.Despedida: ini = def.TFinPago; fin = def.DuracionTotal; break;
            }
            float largo = Mathf.Max(0.01f, fin - ini);
            return Mathf.Clamp01((t - ini) / largo);
        }

        static float DistanciaXZ(Vector3 a, Vector3 b) =>
            Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
