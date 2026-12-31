using System;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Silueta
{
    /// <summary>
    /// Componente único y reutilizable de la Silueta para los barrios 2 a 5.
    /// Gestiona el cuerpo impreso plano con círculo cerrado, activa uno de los cuatro comportamientos
    /// (Almacenes, El Pasaje, Ciudad Alta o Barrio Viejo), rechaza su activación en el Mercado (mundo 1),
    /// respeta reducción de movimiento y contraste alto, y emite eventos sonoros por barrio.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ControladorSilueta : MonoBehaviour, ISiluetaDeBarrio
    {
        public const string RutaPrefab = "Assets/PortSemblant/Silueta/Silueta.prefab";

        [SerializeField] CuerpoImpresoSilueta cuerpo;
        [SerializeField] VisualesModoSilueta visualesModo;
        [SerializeField] ModoSilueta modoActual = ModoSilueta.Inactiva;
        [SerializeField] OrientacionVisualSilueta orientacionVisual = OrientacionVisualSilueta.DePerfil;
        [SerializeField] bool avanceAutomaticoEnUpdate = true;
        [SerializeField] bool mostrarVisualesDeModo = true;

        readonly ComportamientoSiluetaAlmacenes almacenes = new();
        readonly ComportamientoSiluetaPasaje pasaje = new();
        readonly ComportamientoSiluetaCiudadAlta ciudadAlta = new();
        readonly ComportamientoSiluetaBarrioViejo barrioViejo = new();

        IComportamientoSilueta comportamientoActivo;
        EstadoActividadSilueta estadoPrevio = EstadoActividadSilueta.EnCartel;
        Transform objetivoSeguidoEco;
        float distanciaPasoSonido;
        Vector3 ultimaPosicionPaso;
        Action<EventoSonidoSilueta> delegadoEmitirSonido;
        bool componentesAsegurados;
        bool visualesPreparados;
        Vector3 ultimaPosAplicada;
        Quaternion ultimaRotAplicada = Quaternion.identity;
        bool transformAplicada;

        public ModoSilueta ModoActual => modoActual;
        public EstadoActividadSilueta Estado => comportamientoActivo != null ? comportamientoActivo.Estado : EstadoActividadSilueta.EnCartel;
        public bool Activa => modoActual != ModoSilueta.Inactiva && Estado != EstadoActividadSilueta.EnCartel;
        public bool CirculoCerrado => cuerpo ? cuerpo.CirculoCerrado : true;
        public float AperturaCirculo => cuerpo ? cuerpo.AperturaCirculo : ReglasSilueta.AperturaCirculoSiempreCerrado;
        public bool MovimientoReducido => OpcionesDelJuego.ReducirMovimiento;
        public bool ContrasteAlto => OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
        public Vector3 Posicion => comportamientoActivo != null ? comportamientoActivo.Posicion : transform.position;
        public Vector3 DireccionPerfil => comportamientoActivo != null ? comportamientoActivo.Direccion : transform.forward;

        public OrientacionVisualSilueta OrientacionVisual
        {
            get => orientacionVisual;
            set
            {
                orientacionVisual = value;
                if (cuerpo) cuerpo.FijarOrientacion(orientacionVisual);
            }
        }

        public bool AvanceAutomaticoEnUpdate
        {
            get => avanceAutomaticoEnUpdate;
            set => avanceAutomaticoEnUpdate = value;
        }

        public bool MostrarVisualesDeModo
        {
            get => mostrarVisualesDeModo;
            set
            {
                mostrarVisualesDeModo = value;
                if (visualesModo) visualesModo.Visibles = value;
            }
        }

        public CuerpoImpresoSilueta Cuerpo => cuerpo;
        public VisualesModoSilueta VisualesModo => visualesModo;
        public ComportamientoSiluetaAlmacenes Almacenes => almacenes;
        public ComportamientoSiluetaPasaje Pasaje => pasaje;
        public ComportamientoSiluetaCiudadAlta CiudadAlta => ciudadAlta;
        public ComportamientoSiluetaBarrioViejo BarrioViejo => barrioViejo;

        public event Action<EventoSonidoSilueta> AlEmitirEventoSonido;
        public event Action<EstadoActividadSilueta, EstadoActividadSilueta> AlCambiarEstado;

        /// <summary>Crea e inicializa una instancia lista para usar en cualquier barrio 2 a 5 o prueba.</summary>
        public static ControladorSilueta CrearEnEscena(Transform padre = null, string nombre = "Silueta")
        {
            var go = new GameObject(nombre);
            if (padre) go.transform.SetParent(padre, false);
            var ctrl = go.AddComponent<ControladorSilueta>();
            ctrl.AsegurarComponentes();
            return ctrl;
        }

        public void ConfigurarComponentesEnEditor(CuerpoImpresoSilueta nuevoCuerpo, VisualesModoSilueta nuevosVisuales = null)
        {
            cuerpo = nuevoCuerpo;
            visualesModo = nuevosVisuales;
        }

        /// <summary>Asigna el Transform de la figura para que el modo Barrio Viejo grabe sus pasos automáticamente.</summary>
        public void FijarObjetivoEco(Transform jugador)
        {
            objetivoSeguidoEco = jugador;
        }

        public bool ActivarParaMundo(int ordenMundo, Vector3 posicionInicial, Vector3 direccionInicial)
        {
            if (!ReglasSilueta.PermitidaEnMundo(ordenMundo))
            {
                Desactivar();
                return false;
            }
            return ActivarModo(ReglasSilueta.ModoParaMundo(ordenMundo), posicionInicial, direccionInicial);
        }

        public bool ActivarModo(ModoSilueta modo, Vector3 posicionInicial, Vector3 direccionInicial)
        {
            if (modo == ModoSilueta.Inactiva || !ReglasSilueta.PermitidaEnMundo(ReglasSilueta.OrdenDeMundo(modo)))
            {
                Desactivar();
                return false;
            }

            AsegurarComponentes();
            modoActual = modo;
            comportamientoActivo = ResolverComportamiento(modo);
            comportamientoActivo.Reiniciar(posicionInicial, direccionInicial);

            Vector3 dirPlana = comportamientoActivo.Direccion;
            transform.position = comportamientoActivo.Posicion;
            ultimaPosAplicada = comportamientoActivo.Posicion;
            if (dirPlana.sqrMagnitude > 0.0001f)
            {
                Quaternion rot = Quaternion.LookRotation(dirPlana, Vector3.up);
                transform.rotation = rot;
                ultimaRotAplicada = rot;
            }
            else
            {
                ultimaRotAplicada = transform.rotation;
            }
            transformAplicada = true;

            ultimaPosicionPaso = comportamientoActivo.Posicion;
            distanciaPasoSonido = 0f;

            cuerpo.FijarVisible(true);
            cuerpo.FijarOrientacion(orientacionVisual);
            cuerpo.AplicarAccesorioPorModo(modoActual);
            RefrescarAccesibilidad();

            if (visualesModo)
            {
                if (!visualesPreparados)
                {
                    visualesModo.Preparar(cuerpo);
                    visualesPreparados = true;
                }
                visualesModo.Visibles = mostrarVisualesDeModo;
            }

            EventosSilueta.RegistrarActiva(this);
            EventosSilueta.NotificarActivacion(this, modoActual);

            NotificarCambioEstadoSiCorresponde();
            EmitirSonido(new EventoSonidoSilueta(
                modoActual,
                TipoEventoSonidoSilueta.Despegar,
                comportamientoActivo.Posicion,
                intensidad: 1f,
                etiqueta: "despegar",
                movimientoReducido: MovimientoReducido));

            SincronizarVisualesDeModo();
            return true;
        }

        public void Retirar()
        {
            if (modoActual == ModoSilueta.Inactiva || comportamientoActivo == null) return;
            EmitirSonido(new EventoSonidoSilueta(
                modoActual,
                TipoEventoSonidoSilueta.Retirada,
                Posicion,
                intensidad: 0.8f,
                etiqueta: "retirada",
                movimientoReducido: MovimientoReducido));
            comportamientoActivo.SolicitarRetirada();
            NotificarCambioEstadoSiCorresponde();
        }

        public void Desactivar()
        {
            ModoSilueta anterior = modoActual;
            modoActual = ModoSilueta.Inactiva;
            comportamientoActivo = null;
            if (cuerpo)
            {
                cuerpo.AplicarAccesorioPorModo(ModoSilueta.Inactiva);
                cuerpo.FijarVisible(false);
            }
            if (visualesModo) visualesModo.OcultarTodo();

            EventosSilueta.QuitarActiva(this);
            if (anterior != ModoSilueta.Inactiva)
                EventosSilueta.NotificarDesactivacion(this, anterior);

            NotificarCambioEstadoSiCorresponde();
        }

        public void Avanzar(float dt)
        {
            dt = Mathf.Max(0f, dt);
            if (modoActual == ModoSilueta.Inactiva || comportamientoActivo == null) return;

            if (!componentesAsegurados || !cuerpo || !visualesModo) AsegurarComponentes();

            if (modoActual == ModoSilueta.EcoBarrioViejo && objetivoSeguidoEco)
                barrioViejo.RegistrarEstadoJugador(objetivoSeguidoEco.position, objetivoSeguidoEco.forward);

            bool reducir = MovimientoReducido;
            delegadoEmitirSonido ??= EmitirSonido;
            comportamientoActivo.Avanzar(dt, reducir, delegadoEmitirSonido);

            Vector3 pos = comportamientoActivo.Posicion;
            Vector3 dir = comportamientoActivo.Direccion;
            if (!transformAplicada || (pos - ultimaPosAplicada).sqrMagnitude > 1e-10f)
            {
                transform.position = pos;
                ultimaPosAplicada = pos;
            }
            if (dir.sqrMagnitude > 0.0001f)
            {
                Quaternion rotObjetivo = Quaternion.LookRotation(dir, Vector3.up);
                Quaternion nuevaRot = reducir
                    ? rotObjetivo
                    : Quaternion.Slerp(transform.rotation, rotObjetivo, 1f - Mathf.Exp(-10f * Mathf.Max(dt, 0.001f)));
                if (!transformAplicada || Quaternion.Angle(nuevaRot, ultimaRotAplicada) > 0.005f)
                {
                    transform.rotation = nuevaRot;
                    ultimaRotAplicada = nuevaRot;
                }
            }
            transformAplicada = true;

            EmitirPasoSiAvanzo(pos, reducir);

            cuerpo.ActualizarAnimacion(dt, comportamientoActivo.Estado, comportamientoActivo.VelocidadActual, comportamientoActivo.ProgresoAccion, reducir);
            SincronizarVisualesDeModo();
            NotificarCambioEstadoSiCorresponde();

            if (comportamientoActivo.Estado == EstadoActividadSilueta.EnCartel)
                Desactivar();
        }

        public void RefrescarAccesibilidad()
        {
            if (!cuerpo) return;
            cuerpo.AplicarAccesibilidad(MovimientoReducido, ContrasteAlto);
            SincronizarVisualesDeModo();
        }

        void Awake()
        {
            AsegurarComponentes();
            if (modoActual == ModoSilueta.Inactiva && cuerpo)
                cuerpo.FijarVisible(false);
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiar += RefrescarAccesibilidad;
            RefrescarAccesibilidad();
            if (Activa) EventosSilueta.RegistrarActiva(this);
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= RefrescarAccesibilidad;
            EventosSilueta.QuitarActiva(this);
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiar -= RefrescarAccesibilidad;
            EventosSilueta.QuitarActiva(this);
        }

        void Update()
        {
            if (!avanceAutomaticoEnUpdate || !Application.isPlaying) return;
            if (modoActual == ModoSilueta.Inactiva) return;
            Avanzar(Time.deltaTime);
        }

        void AsegurarComponentes()
        {
            if (componentesAsegurados && cuerpo && visualesModo) return;
            if (!cuerpo) cuerpo = GetComponent<CuerpoImpresoSilueta>();
            if (!cuerpo) cuerpo = gameObject.AddComponent<CuerpoImpresoSilueta>();
            cuerpo.AsegurarConstruido();

            if (!visualesModo) visualesModo = GetComponent<VisualesModoSilueta>();
            if (!visualesModo) visualesModo = gameObject.AddComponent<VisualesModoSilueta>();
            componentesAsegurados = true;
        }

        IComportamientoSilueta ResolverComportamiento(ModoSilueta modo) => modo switch
        {
            ModoSilueta.HuellasAlmacenes => almacenes,
            ModoSilueta.RecortePasaje => pasaje,
            ModoSilueta.FirmasCiudadAlta => ciudadAlta,
            ModoSilueta.EcoBarrioViejo => barrioViejo,
            _ => null,
        };

        void EmitirPasoSiAvanzo(Vector3 posActual, bool reducir)
        {
            if (modoActual == ModoSilueta.EcoBarrioViejo) return; // En Barrio Viejo emite EcoPaso directamente.
            Vector3 d = posActual - ultimaPosicionPaso;
            d.y = 0f;
            float dist = d.magnitude;
            ultimaPosicionPaso = posActual;
            distanciaPasoSonido += dist;
            if (distanciaPasoSonido >= 0.90f)
            {
                distanciaPasoSonido -= 0.90f;
                EmitirSonido(new EventoSonidoSilueta(
                    modoActual,
                    TipoEventoSonidoSilueta.Paso,
                    posActual,
                    intensidad: 0.7f,
                    etiqueta: "paso",
                    movimientoReducido: reducir));
            }
        }

        void SincronizarVisualesDeModo()
        {
            if (!visualesModo || !mostrarVisualesDeModo) return;
            if (!visualesPreparados)
            {
                visualesModo.Preparar(cuerpo);
                visualesPreparados = true;
            }

            bool alto = ContrasteAlto;
            switch (modoActual)
            {
                case ModoSilueta.HuellasAlmacenes:
                    visualesModo.SincronizarAlmacenes(almacenes.HuellasActivas, alto);
                    break;
                case ModoSilueta.RecortePasaje:
                    visualesModo.SincronizarPasaje(pasaje.EstadoRecorte, alto);
                    break;
                case ModoSilueta.FirmasCiudadAlta:
                    visualesModo.SincronizarCiudadAlta(ciudadAlta.FirmasActivas, alto);
                    break;
                case ModoSilueta.EcoBarrioViejo:
                    visualesModo.SincronizarBarrioViejo(
                        barrioViejo.Posicion,
                        barrioViejo.Direccion,
                        barrioViejo.TieneEcoDisponible,
                        barrioViejo.EnHuecoSinCopiar,
                        barrioViejo.ChocoConSuCopia,
                        alto);
                    break;
                default:
                    visualesModo.OcultarTodo();
                    break;
            }
        }

        void EmitirSonido(EventoSonidoSilueta evento)
        {
            AlEmitirEventoSonido?.Invoke(evento);
            EventosSilueta.NotificarSonido(evento);
        }

        void NotificarCambioEstadoSiCorresponde()
        {
            EstadoActividadSilueta actual = Estado;
            if (actual == estadoPrevio) return;
            EstadoActividadSilueta previo = estadoPrevio;
            estadoPrevio = actual;
            AlCambiarEstado?.Invoke(previo, actual);
        }
    }
}
