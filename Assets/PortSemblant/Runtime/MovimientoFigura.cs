using System;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant
{
    public enum EstadoSalto
    {
        EnSuelo = 0,
        Preparacion = 1,
        Subiendo = 2,
        Cayendo = 3,
        Aterrizando = 4,
    }

    /// <summary>
    /// Movimiento de la figura relativo a la cámara, con salto corto (preparación, caída, control suave en aire,
    /// margen al dejar el borde y memoria de botón) y coordinación con <see cref="ManchaDeTinta"/>.
    /// Mantiene la dirección estable al cortar de encuadre mientras el jugador conserva su entrada.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class MovimientoFigura : MonoBehaviour
    {
        [SerializeField] float velocidad = 4.4f;
        [SerializeField] float giroPorSegundo = 540f;
        [SerializeField] float gravedad = -18f;
        [SerializeField] float umbralCorte = 12f;
        [SerializeField] float anguloSoltarReferencia = 50f;
        [SerializeField] Transform camara;

        [Header("Salto corto")]
        [SerializeField] float alturaSalto = 0.92f;
        [SerializeField] float gravedadSubida = -20f;
        [SerializeField] float gravedadBajada = -24f;
        [SerializeField] float duracionPreparacion = 0.075f;
        [SerializeField] float duracionAterrizaje = 0.13f;
        [SerializeField] float margenBorde = 0.10f;
        [SerializeField] float memoriaBoton = 0.10f;
        [SerializeField] float aceleracionAire = 9.5f;

        CharacterController controlador;
        CamaraCompuesta camaraCompuesta;
        FiguraEterea figuraEterea;
        ManchaDeTinta mancha;
        InputAction mover, moverFlechas, accionSaltar;

        float velocidadVertical;
        Vector3 velocidadHorizActual;
        float giroReferencia, ultimoGiroCamara;
        bool referenciaInicializada, referenciaAnclada;
        Vector2 entradaAnclada;
        bool bloqueado;
        int ignorarEntradaHastaFotograma = -1;

        EstadoSalto estadoSalto = EstadoSalto.EnSuelo;
        float relojSalto;
        float tiempoSinSuelo;
        float memoriaSalto;
        bool saltoUsadoEnAire;
        float yDespegue;
        Vector3 ultimaPosicionFirme;
        bool tienePosicionFirme;
        readonly RaycastHit[] impactosSuelo = new RaycastHit[8];

        public event Action AlSaltar;

        public Transform Camara
        {
            set
            {
                camara = value;
                camaraCompuesta = camara ? camara.GetComponent<CamaraCompuesta>() : null;
            }
        }

        public bool Bloqueado
        {
            get => bloqueado;
            set
            {
                if (bloqueado && !value)
                {
                    ignorarEntradaHastaFotograma = Time.frameCount;
                    memoriaSalto = 0f;
                }
                bloqueado = value;
            }
        }

        public Vector2 EntradaActual { get; private set; }
        public Vector3 UltimaDireccion { get; private set; }
        public EstadoSalto EstadoDeSalto => estadoSalto;
        public float VelocidadVertical => velocidadVertical;
        public bool EstaEnElAire => estadoSalto is EstadoSalto.Subiendo or EstadoSalto.Cayendo;
        public bool EstaEnMancha => mancha && mancha.EstaActiva;
        public ManchaDeTinta Mancha => mancha;
        public float ProgresoFaseSalto => estadoSalto switch
        {
            EstadoSalto.Preparacion => Mathf.Clamp01(relojSalto / Mathf.Max(0.01f, duracionPreparacion)),
            EstadoSalto.Aterrizando => Mathf.Clamp01(relojSalto / Mathf.Max(0.01f, duracionAterrizaje)),
            EstadoSalto.Subiendo => Mathf.Clamp01(velocidadVertical / Mathf.Max(0.1f, VelocidadDespegue)),
            EstadoSalto.Cayendo => Mathf.Clamp01(-velocidadVertical / Mathf.Max(0.1f, VelocidadDespegue)),
            _ => 0f,
        };

        /// <summary>
        /// Posición segura en suelo firme para el guardado de partida: si está en una pared como mancha,
        /// devuelve siempre el extremo de partida; si está en el aire, el último suelo firme.
        /// </summary>
        public Vector3 PosicionSeguraParaGuardar
        {
            get
            {
                if (mancha && mancha.EstaActiva) return mancha.PosicionFirmeDePartida;
                if (EstaEnElAire && tienePosicionFirme) return ultimaPosicionFirme;
                return transform.position;
            }
        }

        float VelocidadDespegue => Mathf.Sqrt(2f * Mathf.Abs(gravedadSubida) * Mathf.Max(0.2f, alturaSalto));

        public bool SuprimirMovimientoPorRescate { get; set; }
        public void ReiniciarVelocidadVertical()
        {
            ReiniciarEstadoSalto();
            velocidadVertical = 0f;
        }

        void Awake()
        {
            controlador = GetComponent<CharacterController>();
            figuraEterea = GetComponent<FiguraEterea>();
            mancha = GetComponent<ManchaDeTinta>();
            if (!mancha) mancha = gameObject.AddComponent<ManchaDeTinta>();
            if (camara) camaraCompuesta = camara.GetComponent<CamaraCompuesta>();
            ultimaPosicionFirme = transform.position;
            tienePosicionFirme = true;
            ReconstruirAcciones();
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAcciones;
            ReconstruirAcciones();
            mover?.Enable();
            moverFlechas?.Enable();
            accionSaltar?.Enable();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            mover?.Disable();
            moverFlechas?.Disable();
            accionSaltar?.Disable();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            mover?.Dispose();
            moverFlechas?.Dispose();
            accionSaltar?.Dispose();
        }

        void ReconstruirAcciones()
        {
            bool estabaActiva = (mover != null && mover.enabled) || isActiveAndEnabled;
            mover?.Disable(); mover?.Dispose();
            moverFlechas?.Disable(); moverFlechas?.Dispose();
            accionSaltar?.Disable(); accionSaltar?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string arriba = mapa.ObtenerRuta(AccionControl.MoverArriba, DispositivoControl.Teclado);
            string abajo = mapa.ObtenerRuta(AccionControl.MoverAbajo, DispositivoControl.Teclado);
            string izq = mapa.ObtenerRuta(AccionControl.MoverIzquierda, DispositivoControl.Teclado);
            string der = mapa.ObtenerRuta(AccionControl.MoverDerecha, DispositivoControl.Teclado);
            string salTec = mapa.ObtenerRuta(AccionControl.Saltar, DispositivoControl.Teclado);
            string salMan = mapa.ObtenerRuta(AccionControl.Saltar, DispositivoControl.Mando);

            mover = new InputAction("Mover", InputActionType.Value, expectedControlType: "Vector2");
            mover.AddCompositeBinding("2DVector")
                .With("Up", string.IsNullOrEmpty(arriba) ? "<Keyboard>/w" : arriba)
                .With("Down", string.IsNullOrEmpty(abajo) ? "<Keyboard>/s" : abajo)
                .With("Left", string.IsNullOrEmpty(izq) ? "<Keyboard>/a" : izq)
                .With("Right", string.IsNullOrEmpty(der) ? "<Keyboard>/d" : der);
            mover.AddBinding("<Gamepad>/leftStick");

            // Las flechas mueven a la figura al pasear, pero omiten cualquier flecha reasignada a otra acción de recorrido.
            moverFlechas = new InputAction("MoverFlechas", InputActionType.Value, expectedControlType: "Vector2");
            string flechaArriba = FlechaOcupadaEnRecorrido(mapa, "<Keyboard>/upArrow") ? null : "<Keyboard>/upArrow";
            string flechaAbajo = FlechaOcupadaEnRecorrido(mapa, "<Keyboard>/downArrow") ? null : "<Keyboard>/downArrow";
            string flechaIzq = FlechaOcupadaEnRecorrido(mapa, "<Keyboard>/leftArrow") ? null : "<Keyboard>/leftArrow";
            string flechaDer = FlechaOcupadaEnRecorrido(mapa, "<Keyboard>/rightArrow") ? null : "<Keyboard>/rightArrow";
            if (flechaArriba != null || flechaAbajo != null || flechaIzq != null || flechaDer != null)
            {
                var comp = moverFlechas.AddCompositeBinding("2DVector");
                if (flechaArriba != null) comp.With("Up", flechaArriba);
                if (flechaAbajo != null) comp.With("Down", flechaAbajo);
                if (flechaIzq != null) comp.With("Left", flechaIzq);
                if (flechaDer != null) comp.With("Right", flechaDer);
            }

            accionSaltar = new InputAction("SaltarFigura", InputActionType.Button);
            accionSaltar.AddBinding(string.IsNullOrEmpty(salTec) ? "<Keyboard>/space" : salTec);
            accionSaltar.AddBinding(string.IsNullOrEmpty(salMan) ? "<Gamepad>/buttonWest" : salMan);

            if (estabaActiva)
            {
                mover.Enable();
                moverFlechas.Enable();
                accionSaltar.Enable();
            }
        }

        static bool FlechaOcupadaEnRecorrido(MapaDeControles mapa, string rutaFlecha)
        {
            if (mapa == null) return false;
            var acciones = MapaDeControles.Acciones;
            for (int i = 0; i < acciones.Count; i++)
            {
                AccionControl acc = acciones[i];
                if (acc is AccionControl.MoverArriba or AccionControl.MoverAbajo or AccionControl.MoverIzquierda or AccionControl.MoverDerecha
                    or AccionControl.Trazar or AccionControl.CancelarTrazo or AccionControl.SalirCuadro)
                    continue;
                if (string.Equals(mapa.ObtenerRuta(acc, DispositivoControl.Teclado), rutaFlecha, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        void Update()
        {
            bool bloqueadoEfectivo = Bloqueado || SuprimirMovimientoPorRescate;
            Vector2 entrada = mover.ReadValue<Vector2>();
            if (!bloqueadoEfectivo && entrada.sqrMagnitude < 0.01f && moverFlechas != null)
                entrada = moverFlechas.ReadValue<Vector2>();

            bool entradaIgnorada = Time.frameCount <= ignorarEntradaHastaFotograma;
            float dt = Time.deltaTime;

            if (mancha && mancha.ProcesarPaso(entrada, dt, bloqueadoEfectivo, entradaIgnorada))
            {
                EntradaActual = entrada;
                UltimaDireccion = Vector3.zero;
                ReiniciarEstadoSalto();
                return;
            }

            bool saltoPulsado = !bloqueadoEfectivo && !entradaIgnorada && accionSaltar != null && accionSaltar.WasPressedThisFrame();
            Avanzar(entrada, dt, saltoPulsado);
        }

        /// <summary>Ancla el giro anterior al producirse un corte de encuadre mientras la figura camina.</summary>
        public void NotificarCorte(float giroAnterior)
        {
            if (EntradaActual.sqrMagnitude <= 0.04f || CamaraEnManos) return;
            if (!referenciaAnclada)
            {
                giroReferencia = giroAnterior;
                referenciaAnclada = true;
                entradaAnclada = EntradaActual.normalized;
            }
        }

        /// <summary>Registra una solicitud de salto (respetando la memoria de botón de 0,1 s). Público para pruebas.</summary>
        public void SolicitarSalto()
        {
            if (Bloqueado || EstaEnMancha || SuprimirMovimientoPorRescate) return;
            memoriaSalto = memoriaBoton;
        }

        /// <summary>Devuelve la figura de inmediato a suelo firme si estuviese en una pared como mancha.</summary>
        public void AsegurarEnSueloFirme(bool alOrigen = true)
        {
            if (mancha && mancha.EstaActiva) mancha.ResolverEnSueloFirme(alOrigen);
            ReiniciarEstadoSalto();
        }

        /// <summary>Aplica un paso de movimiento. Público para poder probarlo sin dispositivo de entrada.</summary>
        public void Avanzar(Vector2 entrada, float dt) => Avanzar(entrada, dt, saltoPulsado: false);

        /// <summary>Aplica un paso de movimiento y salto corto con control en aire, margen de borde y memoria de botón.</summary>
        public void Avanzar(Vector2 entrada, float dt, bool saltoPulsado)
        {
            bool yaCaminaba = EntradaActual.sqrMagnitude > 0.04f;
            EntradaActual = entrada;
            if (Bloqueado || EstaEnMancha || SuprimirMovimientoPorRescate)
            {
                UltimaDireccion = Vector3.zero;
                memoriaSalto = 0f;
                return;
            }

            dt = Mathf.Clamp(dt, 0.0001f, 0.1f);
            if (saltoPulsado) memoriaSalto = memoriaBoton;
            else if (memoriaSalto > 0f) memoriaSalto = Mathf.Max(0f, memoriaSalto - dt);

            float giroActual = ObtenerGiroCamara();
            if (!referenciaInicializada)
            {
                giroReferencia = ultimoGiroCamara = giroActual;
                referenciaInicializada = true;
            }
            else if (yaCaminaba && Mathf.Abs(Mathf.DeltaAngle(ultimoGiroCamara, giroActual)) > umbralCorte && entrada.sqrMagnitude > 0.04f)
            {
                if (!referenciaAnclada)
                {
                    giroReferencia = ultimoGiroCamara;
                    referenciaAnclada = true;
                    entradaAnclada = entrada.normalized;
                }
            }
            ultimoGiroCamara = giroActual;

            if (entrada.sqrMagnitude <= 0.04f || CamaraEnManos)
            {
                referenciaAnclada = false;
                giroReferencia = giroActual;
            }
            else if (referenciaAnclada)
            {
                if (Vector2.Angle(entrada.normalized, entradaAnclada) > anguloSoltarReferencia)
                {
                    referenciaAnclada = false;
                    giroReferencia = giroActual;
                }
            }
            else
            {
                giroReferencia = giroActual;
            }

            Vector3 direccion = DireccionEnMundo(entrada, giroReferencia);
            UltimaDireccion = direccion;

            bool enSuelo = controlador.isGrounded || (estadoSalto is EstadoSalto.EnSuelo or EstadoSalto.Preparacion or EstadoSalto.Aterrizando && velocidadVertical <= 0.1f && HaySueloMuyCerca());
            if (enSuelo && estadoSalto != EstadoSalto.Subiendo)
            {
                tiempoSinSuelo = 0f;
                saltoUsadoEnAire = false;
                ultimaPosicionFirme = transform.position;
                tienePosicionFirme = true;
            }
            else
            {
                tiempoSinSuelo += dt;
            }

            // Disparo de salto: preparación breve en suelo, o despegue inmediato dentro del margen de borde (0,1 s).
            if (memoriaSalto > 0f && !saltoUsadoEnAire && estadoSalto != EstadoSalto.Preparacion)
            {
                if (enSuelo)
                {
                    estadoSalto = EstadoSalto.Preparacion;
                    relojSalto = 0f;
                    memoriaSalto = 0f;
                }
                else if (tiempoSinSuelo <= margenBorde)
                {
                    Despegar(direccion);
                }
            }

            if (estadoSalto == EstadoSalto.Preparacion)
            {
                relojSalto += dt;
                if (relojSalto >= duracionPreparacion)
                    Despegar(direccion);
            }
            else if (estadoSalto == EstadoSalto.Aterrizando)
            {
                relojSalto += dt;
                if (relojSalto >= duracionAterrizaje)
                    estadoSalto = EstadoSalto.EnSuelo;
            }

            // Orientación y velocidad horizontal: directa en suelo, suave en el aire.
            bool enAire = estadoSalto is EstadoSalto.Subiendo or EstadoSalto.Cayendo || (!enSuelo && tiempoSinSuelo > margenBorde);
            if (direccion.sqrMagnitude > 0.0001f)
            {
                Quaternion destino = Quaternion.LookRotation(direccion);
                float tasaGiro = enAire ? giroPorSegundo * 0.45f : giroPorSegundo;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, destino, tasaGiro * dt);
            }

            Vector3 objetivoHoriz = direccion * velocidad;
            velocidadHorizActual = enAire
                ? Vector3.MoveTowards(velocidadHorizActual, objetivoHoriz, aceleracionAire * dt)
                : objetivoHoriz;

            // Integración trapezoidal vertical: misma altura de ~0,9 m a 30, 60 o 144 fps.
            float dy;
            if (enSuelo && estadoSalto != EstadoSalto.Subiendo)
            {
                velocidadVertical = -2f;
                dy = velocidadVertical * dt;
            }
            else
            {
                float grav = velocidadVertical > 0f ? gravedadSubida : (estadoSalto == EstadoSalto.Cayendo ? gravedadBajada : gravedad);
                float vNueva = velocidadVertical + grav * dt;
                dy = (velocidadVertical + vNueva) * 0.5f * dt;
                velocidadVertical = vNueva;

                if (estadoSalto == EstadoSalto.Subiendo && velocidadVertical <= 0f)
                    estadoSalto = EstadoSalto.Cayendo;
                else if (estadoSalto == EstadoSalto.EnSuelo && !enSuelo && tiempoSinSuelo > 0.04f && velocidadVertical < -1.2f)
                    estadoSalto = EstadoSalto.Cayendo;
            }

            bool estabaEnAire = estadoSalto is EstadoSalto.Subiendo or EstadoSalto.Cayendo;
            float vAntesDeMover = velocidadVertical;

            CollisionFlags flags = controlador.Move(velocidadHorizActual * dt + Vector3.up * dy);

            if ((flags & CollisionFlags.Above) != 0 && velocidadVertical > 0f)
            {
                velocidadVertical = 0f;
                if (estadoSalto == EstadoSalto.Subiendo) estadoSalto = EstadoSalto.Cayendo;
            }

            if ((flags & CollisionFlags.Below) != 0 && velocidadVertical <= 0f)
            {
                tiempoSinSuelo = 0f;
                saltoUsadoEnAire = false;
                velocidadVertical = -2f;
                ultimaPosicionFirme = transform.position;
                tienePosicionFirme = true;

                if (estabaEnAire && (vAntesDeMover <= -2.6f || transform.position.y - yDespegue >= -0.05f))
                {
                    estadoSalto = EstadoSalto.Aterrizando;
                    relojSalto = 0f;
                }
                else if (estadoSalto == EstadoSalto.Cayendo)
                {
                    estadoSalto = EstadoSalto.EnSuelo;
                }
            }

            if (figuraEterea) figuraEterea.FijarEstadoSalto(estadoSalto, ProgresoFaseSalto, velocidadVertical);
        }

        void Despegar(Vector3 direccion)
        {
            estadoSalto = EstadoSalto.Subiendo;
            relojSalto = 0f;
            memoriaSalto = 0f;
            saltoUsadoEnAire = true;
            yDespegue = transform.position.y;
            velocidadVertical = VelocidadDespegue;
            if (direccion.sqrMagnitude > 0.001f) velocidadHorizActual = direccion * velocidad;
            AlSaltar?.Invoke();
        }

        void ReiniciarEstadoSalto()
        {
            estadoSalto = EstadoSalto.EnSuelo;
            relojSalto = 0f;
            tiempoSinSuelo = 0f;
            memoriaSalto = 0f;
            saltoUsadoEnAire = false;
            velocidadVertical = 0f;
            velocidadHorizActual = Vector3.zero;
            if (figuraEterea) figuraEterea.FijarEstadoSalto(EstadoSalto.EnSuelo, 0f, 0f);
        }

        bool HaySueloMuyCerca()
        {
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * 0.25f, Vector3.down, impactosSuelo, 0.35f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = impactosSuelo[i];
                if (!h.collider || h.collider.isTrigger) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.normal.y >= 0.55f) return true;
            }
            return false;
        }

        // El ancla existe para los cortes entre planos compuestos; con la cámara libre haría caminar hacia donde ya no se mira.
        bool CamaraEnManos => camaraCompuesta && camaraCompuesta.LaGiraQuienJuega;

        float ObtenerGiroCamara()
        {
            if (!camaraCompuesta && camara) camaraCompuesta = camara.GetComponent<CamaraCompuesta>();
            if (camaraCompuesta) return camaraCompuesta.GiroBaseMovimiento;
            return camara ? camara.eulerAngles.y : 0f;
        }

        public static Vector3 DireccionEnMundo(Vector2 entrada, float giroCamara)
        {
            entrada = Vector2.ClampMagnitude(entrada, 1f);
            return Quaternion.Euler(0f, giroCamara, 0f) * new Vector3(entrada.x, 0f, entrada.y);
        }
    }
}
