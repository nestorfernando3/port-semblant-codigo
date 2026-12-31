using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>Posturas expresivas de la figura sin perder su carácter etéreo.</summary>
    public enum PosturaFigura
    {
        Quieta,
        Caminar,
        Senalar,
        Soltar,
    }

    /// <summary>
    /// Presencia visual de la figura: círculo abierto que nunca se cierra, un solo brazo articulado con codo,
    /// muñeca y mano, cuatro posturas (quieta, caminar, señalar, soltar), hasta cinco manchas de color y la lógica
    /// viva de la tinta (carga, flujo por el brazo al lanzar/recoger el hilo y dibujo de aparición en 1,2 s).
    /// El manto, las piernas, las cintas y las marcas en el suelo los mueve <see cref="CuerpoDeTinta"/>.
    /// <see cref="Definicion"/> sube 0,2 por cada mundo (de 0 a 1).
    /// </summary>
    [DefaultExecutionOrder(-5)]
    public sealed class FiguraEterea : MonoBehaviour
    {
        public const int MaximoManchas = 5;
        public const float DuracionDibujoAparicion = 1.2f;

        [SerializeField, Range(0f, 1f)] float definicion;
        [SerializeField] Transform cuerpo;
        [SerializeField] CuerpoDeTinta cuerpoDeTinta;
        [SerializeField] Renderer[] aguadas;
        [SerializeField] Renderer trazoCabeza;
        [SerializeField] Transform hombro;
        [SerializeField] Transform codo;
        [SerializeField] Transform muneca;
        [SerializeField] Transform pulgar;
        [SerializeField] Transform indice;
        [SerializeField] Transform dedos;
        [SerializeField] float arrastre = 0.11f;

        static readonly int IdDefinicion = Shader.PropertyToID("_Definicion");
        static readonly int IdMovimiento = Shader.PropertyToID("_Movimiento");
        static readonly int IdArrastre = Shader.PropertyToID("_Arrastre");
        static readonly int IdGiroVelo = Shader.PropertyToID("_GiroVelo");
        static readonly int IdPosturaVelo = Shader.PropertyToID("_PosturaVelo");
        static readonly int IdApertura = Shader.PropertyToID("_Apertura");
        static readonly int IdGiro = Shader.PropertyToID("_Giro");
        static readonly int IdEspejo = Shader.PropertyToID("_Espejo");
        static readonly int IdCargaTinta = Shader.PropertyToID("_CargaTinta");
        static readonly int IdDibujo = Shader.PropertyToID("_Dibujo");
        static readonly int IdFlujoHilo = Shader.PropertyToID("_FlujoHilo");
        static readonly int IdPulsoFlujo = Shader.PropertyToID("_PulsoFlujo");
        static readonly int IdFuerzaPulso = Shader.PropertyToID("_FuerzaPulso");
        static readonly int IdPigmentoMancha = Shader.PropertyToID("_PigmentoMancha");
        static readonly int IdCantidadMancha = Shader.PropertyToID("_CantidadMancha");
        static readonly int IdPigmentoMancha2 = Shader.PropertyToID("_PigmentoMancha2");
        static readonly int IdPigmentoMancha3 = Shader.PropertyToID("_PigmentoMancha3");
        static readonly int IdPigmentoMancha4 = Shader.PropertyToID("_PigmentoMancha4");
        static readonly int IdPigmentoMancha5 = Shader.PropertyToID("_PigmentoMancha5");
        static readonly int IdCantidadManchas = Shader.PropertyToID("_CantidadManchas");

        public static FiguraEterea Instancia { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarInstancia() => Instancia = null;

        readonly List<(string idMundo, int orden, Color color)> manchas = new();

        // Radio del trazo de la cabeza dentro de su cuadro, igual que en TrazoAbierto.shader.
        const float RadioTrazo = 0.67f;
        const float AlturaCabeza = 1.732f;

        MaterialPropertyBlock bloque;
        Transform camaraActual;
        HiloDeTinta hiloCacheado;
        bool hiloBuscado;
        bool anclaHiloPrevia;
        float giroTrazo = 1.98f;
        float espejoTrazo = 1f;
        Vector3 posicionPrevia, velocidad, velocidadPrevia, velocidadLenta, aceleracionSuave, arrastreMuelle, velArrastre;
        float anguloPrevio, velocidadGiro, giroMuelle, velGiroMuelle;
        float relojPostura;
        PosturaFigura postura = PosturaFigura.Quieta;
        bool posturaForzada;

        // Caché de propiedades enviadas por MaterialPropertyBlock para evitar escrituras redundantes.
        bool bloqueAguadasValido;
        bool bloqueCabezaValido;
        bool manchasLinealesSucias = true;
        Color c1Lin, c2Lin, c3Lin, c4Lin, c5Lin;
        float ultDefinicion, ultEnMovimiento, ultGiroVelo, ultCargaTinta, ultProgresoDibujo;
        float ultFlujoHilo, ultPulsoFlujo, ultFuerzaPulso, ultCantidadMancha;
        int ultTotalManchas;
        Vector4 ultArr, ultPostVelo;
        float ultCabApertura, ultCabMov, ultCabGiro, ultCabEspejo, ultCabCarga, ultCabDibujo;

        // Dinámica de peso: anticipación al arrancar, inercia al frenar, respiración serena y aterrizaje asentado.
        bool estabaQuieta = true;
        float relojArranque = 1f;
        float inerciaFreno, velInerciaFreno;
        float hundimientoAterrizaje, velHundimientoAterrizaje;
        float maxVelCaida;
        float respiracionActual;

        Color pigmentoMancha;
        float cantidadMancha;

        // Regla 5 (el hilo sale de ella): flujo de tinta a lo largo del brazo al lanzar o recoger el hilo.
        bool hiloLanzado;
        float flujoHilo;
        float pulsoFlujo = -0.3f;
        float fuerzaPulso;
        int sentidoPulso;

        // Regla 7 (al aparecer, se dibuja en 1,2 s sin retrasar el control).
        float progresoDibujo = 1f;
        float duracionDibujoActual = DuracionDibujoAparicion;

        // Salto corto y transformación a mancha de tinta (0 cuando camina normal).
        EstadoSalto estadoSalto = EstadoSalto.EnSuelo;
        float progresoFaseSalto;
        float velocidadVerticalSalto;
        float factorMancha;
        bool ocultaEnMancha;
        float escalaCabezaBase = 0.62f;

        // Estado suavizado de las articulaciones del único brazo.
        Vector3 rotHombro, rotCodo, rotMuneca, rotCuerpo;
        float cierrePulgar, cierreIndice, cierreDedos;
        Vector3 desplCabeza, desplCuerpo;

        public float Definicion
        {
            get => definicion;
            set { definicion = Mathf.Clamp01(value); Aplicar(); }
        }

        public PosturaFigura Postura
        {
            get => postura;
            set => FijarPostura(value, false);
        }

        public bool PosturaAutomatica
        {
            get => !posturaForzada;
            set => posturaForzada = !value;
        }

        public bool TieneMancha => cantidadMancha > 0.01f || manchas.Count > 0;
        public Color PigmentoMancha => pigmentoMancha;
        public int CantidadManchas => manchas.Count > 0 ? manchas.Count : (cantidadMancha > 0.01f ? 1 : 0);

        /// <summary>Apertura real del círculo de la cabeza. Nunca llega a cerrarse del todo.</summary>
        public float AperturaActual => Mathf.Lerp(0.32f, 0.09f, definicion);
        /// <summary>Alias conservado para las comprobaciones de partida y regreso.</summary>
        public float AperturaCirculoCabeza => AperturaActual;
        public bool CirculoCabezaAbierto => AperturaActual > 0.01f;

        /// <summary>La figura conserva siempre un único brazo.</summary>
        public int CantidadBrazos => hombro ? 1 : 0;

        public Transform Hombro => hombro;
        public Transform Codo => codo;
        public Transform Muneca => muneca;
        public Renderer TrazoCabeza => trazoCabeza;
        public CuerpoDeTinta CuerpoDeTinta => cuerpoDeTinta;
        public float CargaDeTinta => cuerpoDeTinta ? cuerpoDeTinta.CargaDeTinta : 0.85f;
        public float FlujoDeTintaEnBrazo => flujoHilo;
        public float PosicionPulsoBrazo => pulsoFlujo;
        public float FuerzaPulsoBrazo => fuerzaPulso;
        public float ProgresoDibujo => progresoDibujo;

        /// <summary>Tiñe las cintas con los pigmentos de los signos rehechos en el barrio actual.</summary>
        public void FijarPigmentosDelBarrio(IReadOnlyList<Color> colores)
        {
            if (cuerpoDeTinta) cuerpoDeTinta.FijarPigmentos(colores);
        }

        /// <summary>Regla 7: lanza el trazo continuo de aparición (1,2 s) sin bloquear el control.</summary>
        public void IniciarDibujoDeAparicion()
        {
            duracionDibujoActual = DuracionDibujoAparicion;
            progresoDibujo = 0f;
            if (cuerpoDeTinta) cuerpoDeTinta.FijarProgresoDibujo(0f);
            Aplicar();
        }

        /// <summary>Redibujo breve al volver a incorporarse desde una mancha de tinta.</summary>
        public void IniciarRedibujoRapido(float duracion = 0.42f)
        {
            duracionDibujoActual = Mathf.Max(0.12f, duracion);
            progresoDibujo = 0f;
            if (cuerpoDeTinta) cuerpoDeTinta.FijarProgresoDibujo(0f);
            Aplicar();
        }

        public void FijarEstadoSalto(EstadoSalto estado, float progresoFase, float velocidadVertical)
        {
            EstadoSalto previo = estadoSalto;
            if (estado == EstadoSalto.Cayendo)
                maxVelCaida = Mathf.Max(maxVelCaida, -velocidadVertical);
            else if (estado == EstadoSalto.Subiendo)
                maxVelCaida = 0f;

            bool impactoAterrizaje = previo == EstadoSalto.Cayendo &&
                (estado == EstadoSalto.Aterrizando || (estado == EstadoSalto.EnSuelo && maxVelCaida > 2.2f));
            if (impactoAterrizaje)
            {
                float fuerzaCaida = Mathf.Clamp01(Mathf.Max(maxVelCaida, 4.0f) / 7.0f);
                float escalaImpacto = OpcionesDelJuego.ReducirMovimiento ? 0.30f : 1f;
                velHundimientoAterrizaje = Mathf.Min(velHundimientoAterrizaje, -3.10f * fuerzaCaida * escalaImpacto);
                maxVelCaida = 0f;
            }

            estadoSalto = estado;
            progresoFaseSalto = Mathf.Clamp01(progresoFase);
            velocidadVerticalSalto = velocidadVertical;
            if (cuerpoDeTinta) cuerpoDeTinta.FijarEstadoSalto(estado, progresoFaseSalto, velocidadVertical);
        }

        public void FijarTransformacionMancha(float factor, bool ocultarEnMancha, Vector3 puntoSuperficie, Vector3 normalSuperficie)
        {
            factorMancha = Mathf.Clamp01(factor);
            ocultaEnMancha = ocultarEnMancha;

            bool mostrar = !ocultaEnMancha;
            if (aguadas != null)
            {
                for (int i = 0; i < aguadas.Length; i++)
                    if (aguadas[i]) aguadas[i].enabled = mostrar;
            }
            if (trazoCabeza)
            {
                trazoCabeza.enabled = mostrar;
                float esc = Mathf.Lerp(escalaCabezaBase, escalaCabezaBase * 0.56f, factorMancha);
                trazoCabeza.transform.localScale = Vector3.one * esc;
            }
            if (cuerpoDeTinta) cuerpoDeTinta.FijarColapsoMancha(factorMancha, ocultaEnMancha, puntoSuperficie, normalSuperficie);
            Aplicar();
        }

        public void CompletarDibujoDeAparicion()
        {
            progresoDibujo = 1f;
            if (cuerpoDeTinta) cuerpoDeTinta.FijarProgresoDibujo(1f);
            Aplicar();
        }

        /// <summary>Regla 5: hace correr la tinta del hombro a la mano al lanzar el hilo y salpica unas gotas.</summary>
        public void NotificarLanzarHilo(Vector3? direccion = null)
        {
            if (!hiloLanzado)
            {
                hiloLanzado = true;
                pulsoFlujo = 0.05f;
                fuerzaPulso = 1f;
                sentidoPulso = 1;
                if (cuerpoDeTinta && muneca)
                {
                    Vector3 dir = direccion.HasValue && direccion.Value.sqrMagnitude > 0.001f
                        ? direccion.Value.normalized
                        : (transform.forward + transform.right * 0.35f).normalized;
                    cuerpoDeTinta.SalpicarGesto(muneca.position, dir, 2.7f, 4);
                }
            }
        }

        /// <summary>Regla 5: recoge la tinta desde la mano de vuelta al brazo.</summary>
        public void NotificarRecogerHilo()
        {
            if (hiloLanzado)
            {
                hiloLanzado = false;
                pulsoFlujo = 0.98f;
                fuerzaPulso = 1f;
                sentidoPulso = -1;
            }
        }

        public void FijarMancha(Color color, float intensidad = 0.85f)
        {
            pigmentoMancha = color;
            cantidadMancha = Mathf.Clamp01(intensidad);
            manchasLinealesSucias = true;
            Aplicar();
        }

        public void FijarManchaDeMundo(string idMundo, int ordenMundo, Color color, float intensidad = 0.85f)
        {
            if (string.IsNullOrWhiteSpace(idMundo))
            {
                FijarMancha(color, intensidad);
                return;
            }

            bool encontrada = false;
            for (int i = 0; i < manchas.Count; i++)
            {
                if (manchas[i].idMundo == idMundo)
                {
                    manchas[i] = (idMundo, ordenMundo, color);
                    encontrada = true;
                    break;
                }
            }
            if (!encontrada)
            {
                if (manchas.Count >= MaximoManchas) manchas.RemoveAt(0);
                manchas.Add((idMundo, ordenMundo, color));
            }
            manchas.Sort((a, b) => a.orden.CompareTo(b.orden));

            pigmentoMancha = color;
            cantidadMancha = Mathf.Clamp01(intensidad);
            manchasLinealesSucias = true;
            Aplicar();
        }

        public bool TryObtenerManchaDeMundo(string idMundo, out Color color)
        {
            for (int i = 0; i < manchas.Count; i++)
            {
                if (manchas[i].idMundo == idMundo)
                {
                    color = manchas[i].color;
                    return true;
                }
            }
            color = Color.clear;
            return false;
        }

        public Color[] ObtenerManchasOrdenadas()
        {
            if (manchas.Count == 0)
                return cantidadMancha > 0.01f ? new[] { pigmentoMancha } : Array.Empty<Color>();
            var res = new Color[manchas.Count];
            for (int i = 0; i < manchas.Count; i++) res[i] = manchas[i].color;
            return res;
        }

        public void LimpiarMancha()
        {
            manchas.Clear();
            pigmentoMancha = Color.clear;
            cantidadMancha = 0f;
            manchasLinealesSucias = true;
            Aplicar();
        }

        /// <summary>Interfaz original conservada para compatibilidad.</summary>
        public void Preparar(Transform c, Renderer[] a, Renderer t)
        {
            cuerpo = c;
            aguadas = a;
            trazoCabeza = t;
            bloqueAguadasValido = false;
            bloqueCabezaValido = false;
        }

        public void PrepararCuerpoDeTinta(CuerpoDeTinta c) => cuerpoDeTinta = c;

        /// <summary>Configura el brazo único articulado con codo, muñeca y mano capaz de sostener y trazar.</summary>
        public void PrepararArticulacion(Transform h, Transform co, Transform mu, Transform pu, Transform ind, Transform de)
        {
            hombro = h;
            codo = co;
            muneca = mu;
            pulgar = pu;
            indice = ind;
            dedos = de;
        }

        /// <summary>Fija una postura explícita (útil para el gameplay de trazado, capturas y pruebas).</summary>
        public void FijarPostura(PosturaFigura nueva, bool inmediato = false)
        {
            PosturaFigura previa = postura;
            postura = nueva;
            posturaForzada = true;
            if (nueva == PosturaFigura.Senalar && previa != PosturaFigura.Senalar)
                NotificarLanzarHilo();
            else if (previa == PosturaFigura.Senalar && nueva != PosturaFigura.Senalar)
                NotificarRecogerHilo();
            if (inmediato)
            {
                AplicarPostura(1f);
                if (cuerpoDeTinta) cuerpoDeTinta.Recolocar();
                Aplicar();
            }
        }

        /// <summary>Vuelve a elegir automáticamente entre quieta y caminar según el movimiento.</summary>
        public void LiberarPostura()
        {
            posturaForzada = false;
            if (!hiloCacheado) hiloCacheado = GetComponentInChildren<HiloDeTinta>(true);
            if (!hiloCacheado || !hiloCacheado.AnclaExterna.HasValue) NotificarRecogerHilo();
        }

        void OnEnable()
        {
            Instancia = this;
            posicionPrevia = transform.position;
            anguloPrevio = transform.eulerAngles.y;
            hiloCacheado = GetComponentInChildren<HiloDeTinta>(true);
            hiloBuscado = hiloCacheado != null;
            bloqueAguadasValido = false;
            bloqueCabezaValido = false;
            manchasLinealesSucias = true;
            if (trazoCabeza && trazoCabeza.transform.localScale.x > 0.05f)
                escalaCabezaBase = trazoCabeza.transform.localScale.x;
            // Garantiza que la malla con piel del brazo recalcule sus huesos antes de cada render (incluidas capturas),
            // para que el nacimiento del hilo en la palma coincida al milímetro en todos los fotogramas.
            if (aguadas != null)
            {
                foreach (Renderer r in aguadas)
                {
                    if (r is SkinnedMeshRenderer smr)
                    {
                        smr.updateWhenOffscreen = true;
                        smr.forceMatrixRecalculationPerRender = true;
                    }
                }
            }
            AplicarPostura(1f);
            if (cuerpoDeTinta) cuerpoDeTinta.Recolocar();
            Aplicar();
        }

        void OnDisable()
        {
            if (Instancia == this) Instancia = null;
        }

        void LateUpdate() => AvanzarPostura(Mathf.Max(Time.deltaTime, 0.0001f));

        /// <summary>Avanza la física de tela, piernas, cintas, posturas y lógica de la tinta en un paso concreto.</summary>
        public void AvanzarPostura(float dt)
        {
            dt = Mathf.Clamp(dt, 0.0001f, 0.1f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (!reducir) relojPostura += dt;

            // Regla 7: avance continuo del trazo de aparición (1,2 s, o breve al salir de mancha).
            if (progresoDibujo < 1f)
            {
                progresoDibujo = Mathf.MoveTowards(progresoDibujo, 1f, dt / Mathf.Max(0.12f, duracionDibujoActual));
                if (cuerpoDeTinta) cuerpoDeTinta.FijarProgresoDibujo(progresoDibujo);
            }

            // Sincroniza automáticamente la regla 5 solo en los flancos de subida/bajada del ancla externa del hilo,
            // para no cancelar llamadas explícitas a NotificarLanzarHilo.
            if (!hiloBuscado && !hiloCacheado)
            {
                hiloCacheado = GetComponentInChildren<HiloDeTinta>(true);
                hiloBuscado = true;
            }
            if (hiloCacheado)
            {
                bool anclado = hiloCacheado.AnclaExterna.HasValue;
                if (anclado && !anclaHiloPrevia)
                    NotificarLanzarHilo(hiloCacheado.AnclaExterna.Value - (muneca ? muneca.position : transform.position));
                else if (!anclado && anclaHiloPrevia && postura != PosturaFigura.Senalar)
                    NotificarRecogerHilo();
                anclaHiloPrevia = anclado;
            }

            ActualizarFlujoBrazo(dt);

            // Velocidad horizontal, arranque y parada.
            Vector3 desplazamiento = transform.position - posicionPrevia;
            posicionPrevia = transform.position;
            if (desplazamiento.sqrMagnitude > 1.5f * 1.5f)
            {
                velocidad = velocidadPrevia = velocidadLenta = aceleracionSuave = arrastreMuelle = velArrastre = Vector3.zero;
                velocidadGiro = giroMuelle = velGiroMuelle = 0f;
                estabaQuieta = true;
                relojArranque = 1f;
                inerciaFreno = velInerciaFreno = 0f;
                hundimientoAterrizaje = velHundimientoAterrizaje = maxVelCaida = 0f;
                respiracionActual = 0f;
                anguloPrevio = transform.eulerAngles.y;
                if (!posturaForzada) postura = PosturaFigura.Quieta;
                AplicarPostura(1f);
                OrientarTrazoDeCabeza(dt);
                if (cuerpoDeTinta) cuerpoDeTinta.Recolocar(limpiarMarcas: true);
                Aplicar();
                return;
            }
            Vector3 instantanea = desplazamiento / dt;
            instantanea.y = 0f;
            Vector3 velLimitada = Vector3.ClampMagnitude(instantanea, 6f);
            velocidadPrevia = velocidad;
            velocidad = Vector3.Lerp(velocidad, velLimitada, 1f - Mathf.Exp(-7.5f * dt));
            velocidadLenta = Vector3.Lerp(velocidadLenta, velocidad, 1f - Mathf.Exp(-3.2f * dt));
            // Aceleración filtrada independiente de los fotogramas por segundo: limpia de picos y temblor.
            aceleracionSuave = Vector3.ClampMagnitude((velocidad - velocidadLenta) * 3.4f, 12f);

            float rapidez = velocidad.magnitude;
            if (reducir)
            {
                arrastreMuelle = Vector3.Lerp(arrastreMuelle, velocidad * (arrastre * 0.12f), 1f - Mathf.Exp(-8f * dt));
                velArrastre = Vector3.zero;
                velocidadGiro = 0f;
                giroMuelle = Mathf.Lerp(giroMuelle, 0f, 1f - Mathf.Exp(-8f * dt));
                velGiroMuelle = 0f;
                inerciaFreno = Mathf.Lerp(inerciaFreno, 0f, 1f - Mathf.Exp(-10f * dt));
                velInerciaFreno = 0f;
                relojArranque = 1f;
                estabaQuieta = rapidez < 0.22f;
                respiracionActual = 0f;
                anguloPrevio = transform.eulerAngles.y;
            }
            else
            {
                Vector3 objetivoArrastre = velocidad * arrastre + aceleracionSuave * (arrastre * 0.20f);
                velArrastre += (objetivoArrastre - arrastreMuelle) * (24f * dt);
                velArrastre *= Mathf.Exp(-6.2f * dt);
                arrastreMuelle += velArrastre * dt;

                float angActual = transform.eulerAngles.y;
                float deltaAng = Mathf.DeltaAngle(anguloPrevio, angActual);
                anguloPrevio = angActual;
                float giroInst = Mathf.Clamp(deltaAng / dt * Mathf.Deg2Rad, -7.5f, 7.5f);
                velocidadGiro = Mathf.Lerp(velocidadGiro, giroInst, 1f - Mathf.Exp(-8f * dt));
                velGiroMuelle += (velocidadGiro - giroMuelle) * (22f * dt);
                velGiroMuelle *= Mathf.Exp(-6.2f * dt);
                giroMuelle += velGiroMuelle * dt;

                // Anticipación breve y con peso al romper la quietud (responde desde el primer impulso).
                if (estabaQuieta && velLimitada.magnitude > 0.14f)
                {
                    estabaQuieta = false;
                    relojArranque = 0f;
                }
                else if (!estabaQuieta && rapidez < 0.12f && velLimitada.magnitude < 0.10f)
                {
                    estabaQuieta = true;
                }
                if (relojArranque < 1f) relojArranque = Mathf.Min(1f, relojArranque + dt);

                // Inercia al frenar (muelle críticamente amortiguado: cede y se asienta sin vibrar).
                float acelAdelante = Vector3.Dot(aceleracionSuave, transform.forward);
                float objetivoFreno = acelAdelante < -0.55f ? Mathf.Clamp(-acelAdelante / 5.5f, 0f, 1.20f) : 0f;
                velInerciaFreno += (objetivoFreno - inerciaFreno) * (34f * dt);
                velInerciaFreno *= Mathf.Exp(-11.2f * dt);
                inerciaFreno = Mathf.Clamp(inerciaFreno + velInerciaFreno * dt, -0.35f, 1.25f);

                // Respiración serena de ciclo lento (~3,6 s) con pausa suave al espirar.
                float faseResp = relojPostura * (Mathf.PI * 2f / 3.6f);
                float inhala = 0.5f - 0.5f * Mathf.Cos(faseResp);
                respiracionActual = Mathf.Pow(inhala, 1.35f) * 2f - 1f;
            }

            // Muelle críticamente amortiguado para el asentamiento real tras aterrizar (continúa tras EstadoSalto.Aterrizando).
            velHundimientoAterrizaje += (0f - hundimientoAterrizaje) * (46f * dt);
            velHundimientoAterrizaje *= Mathf.Exp(-13.2f * dt);
            hundimientoAterrizaje = Mathf.Clamp(hundimientoAterrizaje + velHundimientoAterrizaje * dt, -0.22f, 0.03f);

            if (!posturaForzada)
                postura = rapidez > 0.22f ? PosturaFigura.Caminar : PosturaFigura.Quieta;

            float tasaPostura = factorMancha > 0.001f ? 18f : 7.8f;
            float mezcla = 1f - Mathf.Exp(-tasaPostura * dt);
            AplicarPostura(mezcla);
            OrientarTrazoDeCabeza(dt);
            if (cuerpoDeTinta)
            {
                float calmaRespiro = postura == PosturaFigura.Quieta ? respiracionActual : respiracionActual * 0.25f;
                float asentamiento = Mathf.Clamp01(-hundimientoAterrizaje / 0.14f);
                cuerpoDeTinta.FijarDinamicaCuerpo(calmaRespiro, aceleracionSuave, giroMuelle, asentamiento);
                cuerpoDeTinta.Avanzar(dt);
            }
            if (hiloCacheado && !hiloCacheado.enabled) hiloCacheado.SincronizarOrigen();
            AplicarInterno(forzar: false);
        }

        void ActualizarFlujoBrazo(float dt)
        {
            float objetivoFlujo = hiloLanzado ? 1f : 0f;
            flujoHilo = Mathf.MoveTowards(flujoHilo, objetivoFlujo, dt * 1.9f);
            if (sentidoPulso != 0)
            {
                pulsoFlujo += sentidoPulso * dt * 2.0f;
                if ((sentidoPulso > 0 && pulsoFlujo >= 1.15f) || (sentidoPulso < 0 && pulsoFlujo <= -0.15f))
                {
                    sentidoPulso = 0;
                    fuerzaPulso = 0f;
                }
                else
                {
                    fuerzaPulso = Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(pulsoFlujo) * Mathf.PI) * 1.25f + 0.25f);
                }
            }
            else
            {
                fuerzaPulso = Mathf.MoveTowards(fuerzaPulso, 0f, dt * 3f);
            }
        }

        // El trazo de la cabeza toca siempre el cuello abajo; la cola abierta cae por el costado trasero y enlaza sin escalón con la cinta 0 por fuera del círculo.
        void OrientarTrazoDeCabeza(float dt)
        {
            if (!cuerpoDeTinta || !trazoCabeza) return;
            if (!camaraActual)
            {
                Camera principal = Camera.main;
                if (!principal) { cuerpoDeTinta.FijarAnclaCabeza(null, null); return; }
                camaraActual = principal.transform;
            }

            // Preferencia trasera-izquierda para que de frente y de espaldas la cola salga por un costado, nunca sobre el disco ni el cuello.
            Vector3 nuca = -transform.forward * 0.86f - transform.right * 0.44f - transform.up * 0.08f;
            var enPantalla = new Vector2(Vector3.Dot(nuca, camaraActual.right), Vector3.Dot(nuca, camaraActual.up));
            if (enPantalla.sqrMagnitude < 0.04f)
                enPantalla = new Vector2(-0.92f, 0.10f);
            enPantalla.Normalize();

            // Espejo con histéresis para que la cola barra siempre hacia fuera y hacia abajo en el costado trasero (coincidiendo con gravedad y arrastre).
            float nuevoEspejo = espejoTrazo;
            if (enPantalla.x < -0.18f) nuevoEspejo = 1f;
            else if (enPantalla.x > 0.18f) nuevoEspejo = -1f;
            bool cambioEspejo = !Mathf.Approximately(nuevoEspejo, espejoTrazo);
            espejoTrazo = nuevoEspejo;

            // En espacio sin espejar (cola a la izquierda): sv=0,96 en ~156° y las hebras de la cola barren hasta ~180°..215°,
            // manteniendo el tramo lleno sobre el cuello (-90°) y el hueco limpio en el costado inferior trasero.
            float largo = 1f - Mathf.Max(AperturaActual, 0.08f);
            float mov = Mathf.Clamp01(velocidad.magnitude / 3.6f);
            float anguloColaBase = (156f - mov * 6f + Mathf.Clamp(enPantalla.y, -0.3f, 0.3f) * 10f) * Mathf.Deg2Rad;
            float objetivoGiro = 0.96f * largo * Mathf.PI * 2f - anguloColaBase;
            if (cambioEspejo)
            {
                giroTrazo = Mathf.Repeat(objetivoGiro, Mathf.PI * 2f);
            }
            else
            {
                float dif = Mathf.DeltaAngle(giroTrazo * Mathf.Rad2Deg, objetivoGiro * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                giroTrazo = Mathf.Repeat(giroTrazo + dif * (1f - Mathf.Exp(-8f * dt)), Mathf.PI * 2f);
            }

            // Ancla justo sobre las hebras exteriores de la cola (sv=1,04, radio 0,76 fuera del disco de papel), tangente al barrido del pincel.
            float angLocal = 1.04f * largo * Mathf.PI * 2f - giroTrazo;
            Transform cabeza = trazoCabeza.transform;
            float escalaEspacio = cabeza.lossyScale.x / 2.48f;
            float radioCola = 0.76f * escalaEspacio;
            float cosA = Mathf.Cos(angLocal);
            float sinA = Mathf.Sin(angLocal);
            Vector3 dirRadialPantalla = (camaraActual.right * (espejoTrazo * cosA) + camaraActual.up * sinA).normalized;
            Vector3 dirTangentePantalla = (camaraActual.right * (espejoTrazo * -sinA) + camaraActual.up * cosA).normalized;
            Vector3 borde = cabeza.position
                + dirRadialPantalla * radioCola
                - transform.forward * (0.028f * transform.lossyScale.y);
            // Fluye hacia fuera y suavemente hacia abajo para prolongar la cola abierta sin levantarse en antena.
            Vector3 tangente = (dirTangentePantalla * 0.62f + dirRadialPantalla * 0.24f - transform.up * 0.24f - transform.forward * (0.30f + 0.42f * mov)).normalized;
            cuerpoDeTinta.FijarAnclaCabeza(borde, tangente);
        }

        void AplicarPostura(float mezcla)
        {
            if (!cuerpo) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float t = relojPostura;
            float respiro = reducir ? 0f : respiracionActual;
            Vector3 localVel = transform.InverseTransformDirection(velocidad);
            float escalaInclinacion = reducir ? 0.20f : 1f;

            // Anticipación suave y legible al arrancar (0..0,38 s): recoge peso hacia abajo y se impulsa al primer paso.
            float compresionArranque = 0f;
            float impulsoArranque = 0f;
            if (!reducir && relojArranque < 0.38f)
            {
                float uArr = relojArranque / 0.38f;
                compresionArranque = Mathf.Sin(uArr * Mathf.PI) * (1f - uArr * 0.40f);
                impulsoArranque = Mathf.Sin(Mathf.Clamp01(uArr / 0.55f) * Mathf.PI);
            }

            // Inercia de frenado y peralte suave al girar.
            float freno = reducir ? 0f : inerciaFreno;
            float peralteGiro = reducir ? 0f : Mathf.Clamp(giroMuelle, -2.0f, 2.0f);

            Vector3 objCuerpoRot, objCuerpoPos, objCabPos;
            Vector3 objHom, objCod, objMun;
            float objPul, objInd, objDed;

            // Zancada fluida: inclinación progresiva, hombros contrarrotados, fase de vuelo y brazo natural.
            float faseCiclo = cuerpoDeTinta ? cuerpoDeTinta.FaseMarcha : 0f;
            float faseRad = faseCiclo * Mathf.PI * 2f;
            float paso = reducir || !cuerpoDeTinta ? 0f : Mathf.Sin(faseRad);
            float alzadaVuelo = reducir || !cuerpoDeTinta ? 0f : Mathf.Pow(Mathf.Abs(Mathf.Sin((faseCiclo - 0.185f) * Mathf.PI * 2f)), 1.6f);
            float carrera = Mathf.Clamp01(localVel.magnitude / 4.4f);

            switch (postura)
            {
                case PosturaFigura.Caminar:
                    float bajaCarrera = Mathf.Lerp(-0.044f, -0.074f, carrera) - compresionArranque * 0.054f - Mathf.Max(0f, freno) * 0.040f;
                    float impulsoVuelo = alzadaVuelo * Mathf.Lerp(0.020f, 0.084f, carrera);
                    objCuerpoPos = new Vector3(paso * 0.013f - peralteGiro * 0.015f, bajaCarrera + impulsoVuelo, impulsoArranque * 0.030f + freno * 0.030f);
                    float inclinacion = (Mathf.Lerp(3.8f, 10.6f, carrera) + impulsoArranque * 6.5f + freno * 8.2f) * escalaInclinacion;
                    float yawTorso = (paso * Mathf.Lerp(5.5f, 13.5f, carrera) + peralteGiro * 5.8f) * escalaInclinacion;
                    float rollTorso = (paso * 2.0f - localVel.x * 2.4f - peralteGiro * 8.5f) * escalaInclinacion;
                    objCuerpoRot = new Vector3(inclinacion, yawTorso, rollTorso);
                    // La cabeza sigue pegada al cuello en todo momento, con una ligera continuidad de peso.
                    objCabPos = new Vector3(-paso * 0.004f, AlturaCabeza, 0.008f + Mathf.Clamp(freno * 0.006f, -0.004f, 0.008f));
                    // Brazo acompañando con arco fluido y codo suave (diferencia >= 18° respecto a Quieta en reposo).
                    objHom = new Vector3(7f + paso * Mathf.Lerp(18f, 36f, carrera) + impulsoArranque * 16f - freno * 16f, 6f, 12f + Mathf.Abs(peralteGiro) * 3.5f);
                    objCod = new Vector3(-26f - Mathf.Lerp(10f, 34f, carrera) + paso * 13f - freno * 8f, -5f, 5f);
                    objMun = new Vector3(-8f + paso * 8f, -5f, -9f);
                    objPul = 0.28f; objInd = 0.18f; objDed = 0.30f;
                    break;

                case PosturaFigura.Senalar:
                    objCuerpoPos = new Vector3(0f, -0.024f + respiro * 0.005f, 0.038f * escalaInclinacion);
                    objCuerpoRot = new Vector3(9.5f - respiro * 0.9f, -14f, -4.5f) * escalaInclinacion;
                    objCabPos = new Vector3(0.005f * escalaInclinacion, AlturaCabeza, 0.011f);
                    objHom = new Vector3(-62f, 12f, 24f);
                    objCod = new Vector3(-15f, -5f, 7f);
                    objMun = new Vector3(-11f, 7f, -9f);
                    objPul = 0.26f; objInd = 0.02f; objDed = 0.44f;
                    break;

                case PosturaFigura.Soltar:
                    objCuerpoPos = new Vector3(-0.028f * escalaInclinacion, -0.010f + respiro * 0.006f, -0.038f * escalaInclinacion);
                    objCuerpoRot = new Vector3(-7.5f - respiro * 0.9f, 16f, 5.5f) * escalaInclinacion;
                    objCabPos = new Vector3(-0.006f * escalaInclinacion, AlturaCabeza, 0.006f);
                    objHom = new Vector3(-24f, -16f, 54f);
                    objCod = new Vector3(-20f, 9f, 13f);
                    objMun = new Vector3(13f, 15f, 11f);
                    objPul = -0.06f; objInd = -0.05f; objDed = -0.06f;
                    break;

                default: // Quieta: porte erguido, respiración serena legible y brazo curvo relajado.
                    float peso = reducir ? 0f : Mathf.Sin(t * 0.88f);
                    objCuerpoPos = new Vector3(
                        peso * 0.024f,
                        0.014f + respiro * 0.020f - Mathf.Max(0f, freno) * 0.040f,
                        freno * 0.032f);
                    objCuerpoRot = new Vector3(
                        (localVel.z * 1.8f - respiro * 2.6f + freno * 8.8f) * escalaInclinacion,
                        (reducir ? 0f : Mathf.Sin(t * 0.56f) * 3.8f + peralteGiro * 4.5f) * escalaInclinacion,
                        (-peso * 3.0f - localVel.x * 1.8f - peralteGiro * 6.5f) * escalaInclinacion);
                    objCabPos = new Vector3(peso * 0.005f, AlturaCabeza + respiro * 0.007f, 0.008f + Mathf.Clamp(freno * 0.006f, -0.003f, 0.008f));
                    objHom = new Vector3(-12f - respiro * 5.5f - freno * 16f, 9f, 11f + respiro * 3.8f + peso * 2.2f);
                    objCod = new Vector3(-38f + respiro * 6.5f - freno * 9f, -7f, 11f);
                    objMun = new Vector3(-9f + respiro * 4.2f, 6f, -12f);
                    objPul = 0.34f; objInd = 0.16f; objDed = 0.34f;
                    break;
            }

            if (factorMancha > 0.001f)
            {
                // El manto cae y el círculo de la cabeza desciende hasta integrarse como anillo en la mancha.
                float s = Mathf.SmoothStep(0f, 1f, factorMancha);
                objCuerpoPos = new Vector3(0f, Mathf.Lerp(-0.02f, -0.58f, s), 0.14f * s);
                objCuerpoRot = new Vector3(Mathf.Lerp(0f, 32f, s), 0f, 0f);
                objCabPos = new Vector3(0f, Mathf.Lerp(AlturaCabeza, 0.62f, s), Mathf.Lerp(0.008f, 0.12f, s));
                objHom = new Vector3(Mathf.Lerp(-9f, 22f, s), 6f, Mathf.Lerp(14f, 6f, s));
                objCod = new Vector3(Mathf.Lerp(-31f, -72f, s), -5f, 8f);
            }
            else
            {
                if (estadoSalto != EstadoSalto.EnSuelo)
                {
                    switch (estadoSalto)
                    {
                        case EstadoSalto.Preparacion:
                            float prep = Mathf.Sin(progresoFaseSalto * Mathf.PI * 0.5f);
                            objCuerpoPos.y -= 0.165f * prep;
                            objCuerpoRot.x += 18f * prep * escalaInclinacion;
                            objHom.x += 26f * prep;
                            objCod.x -= 20f * prep;
                            break;
                        case EstadoSalto.Subiendo:
                            float sub = Mathf.Clamp01(velocidadVerticalSalto / 6f);
                            objCuerpoPos.y += 0.075f * sub;
                            objCuerpoRot.x -= 8.5f * sub * escalaInclinacion;
                            objHom = new Vector3(Mathf.Lerp(-12f, -44f, sub), 8f, 20f + 10f * sub);
                            objCod = new Vector3(-22f - 16f * sub, -4f, 7f);
                            break;
                        case EstadoSalto.Cayendo:
                            float cai = Mathf.Clamp01(-velocidadVerticalSalto / 6f);
                            objCuerpoPos.y += 0.02f;
                            objCuerpoRot.x += 10f * cai * escalaInclinacion;
                            objHom = new Vector3(Mathf.Lerp(-20f, -36f, cai), 4f, Mathf.Lerp(24f, 44f, cai));
                            objCod = new Vector3(-19f, 4f, 11f);
                            break;
                        case EstadoSalto.Aterrizando:
                            float ate = Mathf.Sin((1f - progresoFaseSalto) * Mathf.PI);
                            objCuerpoPos.y -= 0.14f * ate;
                            objCuerpoRot.x += 13f * ate * escalaInclinacion;
                            objHom.z += 22f * ate;
                            objCod.x -= 15f * ate;
                            break;
                    }
                }

                // Asentamiento amortiguado continuo al tocar el suelo: absorbe el peso y se incorpora sin cortes.
                if (Mathf.Abs(hundimientoAterrizaje) > 0.001f)
                {
                    float pesoAt = Mathf.Clamp01(-hundimientoAterrizaje / 0.16f);
                    objCuerpoPos.y += hundimientoAterrizaje * 0.72f;
                    objCuerpoRot.x += 14f * pesoAt * escalaInclinacion;
                    objHom.x += 10f * pesoAt;
                    objHom.z += 18f * pesoAt;
                    objCod.x -= 14f * pesoAt;
                }
            }

            desplCuerpo = Vector3.Lerp(desplCuerpo, objCuerpoPos, mezcla);
            rotCuerpo = Vector3.Lerp(rotCuerpo, objCuerpoRot, mezcla);
            desplCabeza = Vector3.Lerp(desplCabeza, objCabPos, mezcla);
            rotHombro = Vector3.Lerp(rotHombro, objHom, mezcla);
            rotCodo = Vector3.Lerp(rotCodo, objCod, mezcla);
            rotMuneca = Vector3.Lerp(rotMuneca, objMun, mezcla);
            cierrePulgar = Mathf.Lerp(cierrePulgar, objPul, mezcla);
            cierreIndice = Mathf.Lerp(cierreIndice, objInd, mezcla);
            cierreDedos = Mathf.Lerp(cierreDedos, objDed, mezcla);

            cuerpo.SetLocalPositionAndRotation(desplCuerpo, Quaternion.Euler(rotCuerpo));
            if (trazoCabeza) trazoCabeza.transform.localPosition = desplCabeza;
            if (hombro) hombro.localRotation = Quaternion.Euler(rotHombro);
            if (codo) codo.localRotation = Quaternion.Euler(rotCodo);
            if (muneca) muneca.localRotation = Quaternion.Euler(rotMuneca);
            if (pulgar) pulgar.localRotation = Quaternion.Euler(-cierrePulgar * 14f, 16f - cierrePulgar * 22f, -14f + cierrePulgar * 18f);
            if (indice) indice.localRotation = Quaternion.Euler(-cierreIndice * 22f, 0f, 0f);
            if (dedos) dedos.localRotation = Quaternion.Euler(-cierreDedos * 28f, 0f, 0f);
        }

        public void Aplicar() => AplicarInterno(forzar: true);

        void AplicarInterno(bool forzar)
        {
            bloque ??= new MaterialPropertyBlock();

            if (manchasLinealesSucias)
            {
                c1Lin = (manchas.Count > 0 ? manchas[0].color : pigmentoMancha).linear;
                c2Lin = (manchas.Count > 1 ? manchas[1].color : Color.clear).linear;
                c3Lin = (manchas.Count > 2 ? manchas[2].color : Color.clear).linear;
                c4Lin = (manchas.Count > 3 ? manchas[3].color : Color.clear).linear;
                c5Lin = (manchas.Count > 4 ? manchas[4].color : Color.clear).linear;
                manchasLinealesSucias = false;
                bloqueAguadasValido = false;
            }

            int totalManchas = CantidadManchas;
            float cargaTinta = CargaDeTinta;

            Vector4 arr = new(arrastreMuelle.x, arrastreMuelle.y, arrastreMuelle.z, velArrastre.magnitude);
            float enMovimiento = postura == PosturaFigura.Caminar
                ? Mathf.Clamp01(Mathf.Max(0.75f, velocidad.magnitude / 1.8f))
                : Mathf.Clamp01(velocidad.magnitude / 1.8f);
            Vector4 postVelo = postura switch
            {
                PosturaFigura.Caminar => new Vector4(0f, 0f, -0.8f, 0f),
                PosturaFigura.Senalar => new Vector4(-0.25f, 0f, 0.7f, 0f),
                PosturaFigura.Soltar => new Vector4(0.35f, 0f, -0.9f, 0f),
                _ => Vector4.zero,
            };

            if (aguadas != null && aguadas.Length > 0)
            {
                bool cambioAguadas = forzar || !bloqueAguadasValido
                    || Mathf.Abs(definicion - ultDefinicion) > 1e-5f
                    || Mathf.Abs(enMovimiento - ultEnMovimiento) > 1e-5f
                    || Mathf.Abs(giroMuelle - ultGiroVelo) > 1e-5f
                    || Mathf.Abs(cargaTinta - ultCargaTinta) > 1e-5f
                    || Mathf.Abs(progresoDibujo - ultProgresoDibujo) > 1e-5f
                    || Mathf.Abs(flujoHilo - ultFlujoHilo) > 1e-5f
                    || Mathf.Abs(pulsoFlujo - ultPulsoFlujo) > 1e-5f
                    || Mathf.Abs(fuerzaPulso - ultFuerzaPulso) > 1e-5f
                    || Mathf.Abs(cantidadMancha - ultCantidadMancha) > 1e-5f
                    || totalManchas != ultTotalManchas
                    || (arr - ultArr).sqrMagnitude > 1e-10f
                    || (postVelo - ultPostVelo).sqrMagnitude > 1e-10f;

                if (cambioAguadas)
                {
                    ultDefinicion = definicion;
                    ultEnMovimiento = enMovimiento;
                    ultGiroVelo = giroMuelle;
                    ultCargaTinta = cargaTinta;
                    ultProgresoDibujo = progresoDibujo;
                    ultFlujoHilo = flujoHilo;
                    ultPulsoFlujo = pulsoFlujo;
                    ultFuerzaPulso = fuerzaPulso;
                    ultCantidadMancha = cantidadMancha;
                    ultTotalManchas = totalManchas;
                    ultArr = arr;
                    ultPostVelo = postVelo;
                    bloqueAguadasValido = true;

                    for (int i = 0; i < aguadas.Length; i++)
                    {
                        Renderer r = aguadas[i];
                        if (!r) continue;
                        r.GetPropertyBlock(bloque);
                        bloque.SetFloat(IdDefinicion, definicion);
                        bloque.SetFloat(IdMovimiento, enMovimiento);
                        bloque.SetVector(IdArrastre, arr);
                        bloque.SetFloat(IdGiroVelo, giroMuelle);
                        bloque.SetVector(IdPosturaVelo, postVelo);
                        bloque.SetFloat(IdCargaTinta, cargaTinta);
                        bloque.SetFloat(IdDibujo, progresoDibujo);
                        bloque.SetFloat(IdFlujoHilo, flujoHilo);
                        bloque.SetFloat(IdPulsoFlujo, pulsoFlujo);
                        bloque.SetFloat(IdFuerzaPulso, fuerzaPulso);
                        bloque.SetColor(IdPigmentoMancha, c1Lin);
                        bloque.SetFloat(IdCantidadMancha, cantidadMancha);
                        bloque.SetColor(IdPigmentoMancha2, c2Lin);
                        bloque.SetColor(IdPigmentoMancha3, c3Lin);
                        bloque.SetColor(IdPigmentoMancha4, c4Lin);
                        bloque.SetColor(IdPigmentoMancha5, c5Lin);
                        bloque.SetFloat(IdCantidadManchas, totalManchas);
                        r.SetPropertyBlock(bloque);
                    }
                }
            }
            if (trazoCabeza)
            {
                float apertura = AperturaActual;
                bool cambioCabeza = forzar || !bloqueCabezaValido
                    || Mathf.Abs(apertura - ultCabApertura) > 1e-5f
                    || Mathf.Abs(enMovimiento - ultCabMov) > 1e-5f
                    || Mathf.Abs(giroTrazo - ultCabGiro) > 1e-5f
                    || Mathf.Abs(espejoTrazo - ultCabEspejo) > 1e-5f
                    || Mathf.Abs(cargaTinta - ultCabCarga) > 1e-5f
                    || Mathf.Abs(progresoDibujo - ultCabDibujo) > 1e-5f;

                if (cambioCabeza)
                {
                    ultCabApertura = apertura;
                    ultCabMov = enMovimiento;
                    ultCabGiro = giroTrazo;
                    ultCabEspejo = espejoTrazo;
                    ultCabCarga = cargaTinta;
                    ultCabDibujo = progresoDibujo;
                    bloqueCabezaValido = true;

                    trazoCabeza.GetPropertyBlock(bloque);
                    bloque.SetFloat(IdApertura, apertura); // nunca se cierra del todo
                    bloque.SetFloat(IdMovimiento, enMovimiento);
                    bloque.SetFloat(IdGiro, giroTrazo);
                    bloque.SetFloat(IdEspejo, espejoTrazo);
                    bloque.SetFloat(IdCargaTinta, cargaTinta);
                    bloque.SetFloat(IdDibujo, progresoDibujo);
                    trazoCabeza.SetPropertyBlock(bloque);
                }
            }
        }
    }
}
