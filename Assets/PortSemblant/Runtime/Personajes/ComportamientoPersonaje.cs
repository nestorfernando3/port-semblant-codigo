using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Controla los dos estados (cooptada y propia), el paso desde las manos al cambiar de estado,
    /// el gesto propio sin repetición exacta y la mirada hacia la figura con cabeza y torso.
    /// Cuando habita bajo <see cref="HabitanteEnEscena"/>, este dirige su estado como único responsable.
    /// </summary>
    [DefaultExecutionOrder(5)]
    public sealed class ComportamientoPersonaje : MonoBehaviour, IComportamientoHabitante
    {
        [SerializeField] RolPersonaje rol;
        [SerializeField] float semilla = 1f;
        [SerializeField] float duracionDespertar = 2.2f;
        [SerializeField] float duracionRetorno = 1.2f;
        [SerializeField] float radioMirada = 4.6f;
        [SerializeField] float tiempoAtencion = 3.6f;

        EsqueletoPersonaje esqueleto;
        Transform objetivoMirada;
        bool estadoForzado;
        bool forzadoPropio;
        float avancePropio;
        float tiempoInterno;
        float intensidadPaso;

        // Estado de mirada hacia la figura: mira al acercarse, mantiene atención y vuelve a lo suyo.
        float pesoMirada;
        float tiempoMirando;
        bool yaMiroCerca;
        Vector3 ultimaPosFigura;
        Vector3 miradaPechoActual, miradaCabezaActual;
        float proxBusquedaFigura;

        PoseArticulada ultimaPose;

        public RolPersonaje Rol => rol;
        public bool TieneEsqueleto => Esqueleto.CantidadHuesos > 0;
        public float Libertad => avancePropio;
        public float LibertadManos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(avancePropio / 0.36f));
        public float LibertadBrazos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.22f) / 0.46f));
        public float LibertadCuerpo => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.44f) / 0.56f));
        public bool EnColor { get; private set; }
        public float PesoMirada => pesoMirada;
        public PoseArticulada UltimaPose => ultimaPose;
        public EsqueletoPersonaje Esqueleto => esqueleto ??= new EsqueletoPersonaje(transform);
        public float IntensidadPaso { get => intensidadPaso; set => intensidadPaso = Mathf.Clamp01(value); }

        public void Configurar(RolPersonaje nuevoRol, float nuevaSemilla)
        {
            rol = nuevoRol;
            semilla = nuevaSemilla;
            if (!estadoForzado)
                avancePropio = DatosRolPersonaje.EsVendedor(rol) ? 0f : 1f;
        }

        /// <summary>Fija el estado dirigido por HabitanteEnEscena (pose de cartel o gesto propio).</summary>
        public void FijarEstadoDesdeHabitante(bool propio, bool inmediato = false) =>
            ForzarEstado(propio, inmediato);

        /// <summary>Fija manualmente el estado (cooptada o propia) para juego, láminas, depuración y pruebas.</summary>
        public void ForzarEstado(bool propio, bool inmediato = true)
        {
            estadoForzado = true;
            forzadoPropio = propio;
            EnColor = propio;
            if (inmediato)
            {
                avancePropio = propio ? 1f : 0f;
                EvaluarYAplicar();
            }
        }

        /// <summary>Devuelve el control al sensor de ZonaDeColor (escenas sin HabitanteEnEscena, como Elenco).</summary>
        public void UsarSensorColor() => estadoForzado = false;

        /// <summary>Asigna un objetivo de mirada explícito (si no se fija, busca FiguraEterea en la escena).</summary>
        public void FijarObjetivoMirada(Transform objetivo) => objetivoMirada = objetivo;

        void Awake()
        {
            OrigenEstable.Fijar(gameObject);
            esqueleto ??= new EsqueletoPersonaje(transform);
            if (!estadoForzado)
                avancePropio = DatosRolPersonaje.EsVendedor(rol) ? 0f : 1f;
        }

        void OnEnable() => EvaluarYAplicar();

        void LateUpdate() =>
            AvanzarInterno(Mathf.Min(Time.deltaTime, 0.1f), CribadorDePersonajes.DebeAplicarEsqueleto(transform.position));

        /// <summary>Avanza un paso de tiempo concreto; usable desde pruebas deterministas y capturas.</summary>
        public void Avanzar(float dt) => AvanzarInterno(dt, aplicarEsqueleto: true);

        void AvanzarInterno(float dt, bool aplicarEsqueleto)
        {
            // Con movimiento reducido se detienen los gestos, pero quien camina mueve las piernas: deslizarse molesta más.
            if (!OpcionesDelJuego.ReducirMovimiento || intensidadPaso > 0.05f)
                tiempoInterno += dt;
            ActualizarEstadoColor(dt);
            ActualizarMirada(dt);
            if (aplicarEsqueleto)
                EvaluarYAplicar();
        }

        void ActualizarEstadoColor(float dt)
        {
            bool objetivoPropio;
            if (estadoForzado)
            {
                objetivoPropio = forzadoPropio;
                EnColor = forzadoPropio;
            }
            else if (!DatosRolPersonaje.EsVendedor(rol))
            {
                // Las dos personas de paso caminan en su propio gesto; también detectan el color al cruzarlo.
                Vector3 p = transform.position;
                EnColor = SensorDeColor.Alcanzado(new Vector3(p.x, p.y + 0.9f, p.z));
                objetivoPropio = true;
            }
            else
            {
                Vector3 p = transform.position;
                EnColor = SensorDeColor.Alcanzado(new Vector3(p.x, p.y + 0.9f, p.z));
                objetivoPropio = EnColor;
            }

            float tasa = objetivoPropio ? (1f / Mathf.Max(duracionDespertar, 0.01f)) : (1f / Mathf.Max(duracionRetorno, 0.01f));
            avancePropio = Mathf.MoveTowards(avancePropio, objetivoPropio ? 1f : 0f, tasa * dt);
        }

        void ActualizarMirada(float dt)
        {
            if (!objetivoMirada)
            {
                FiguraEterea fig = FiguraEterea.Instancia;
                if (!fig && Time.unscaledTime >= proxBusquedaFigura)
                {
                    proxBusquedaFigura = Time.unscaledTime + 0.5f;
                    fig = FindAnyObjectByType<FiguraEterea>();
                }
                if (fig) objetivoMirada = fig.transform;
            }

            Vector3 objPecho = Vector3.zero;
            Vector3 objCabeza = Vector3.zero;
            bool debeMirar = false;

            if (objetivoMirada)
            {
                Vector3 posRaiz = transform.position;
                Vector3 posObj = objetivoMirada.position;
                Vector3 delta = new(posObj.x - posRaiz.x, (posObj.y + 1.65f) - (posRaiz.y + 1.55f), posObj.z - posRaiz.z);
                float distSq = delta.sqrMagnitude;
                float radioMax = radioMirada + 0.65f;

                if (distSq <= radioMirada * radioMirada && distSq > 0.0625f)
                {
                    float invDist = 1f / Mathf.Sqrt(distSq);
                    Vector3 local = transform.InverseTransformDirection(delta * invDist);
                    float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                    float pitch = -Mathf.Asin(Mathf.Clamp(local.y, -0.8f, 0.8f)) * Mathf.Rad2Deg;

                    // Si la figura se mueve de forma apreciable cerca, renueva la atención.
                    if (yaMiroCerca && (posObj - ultimaPosFigura).sqrMagnitude > 1.44f)
                    {
                        yaMiroCerca = false;
                        tiempoMirando = 0f;
                    }

                    if (Mathf.Abs(yaw) <= 118f && !yaMiroCerca)
                    {
                        debeMirar = true;
                        tiempoMirando += dt;
                        if (tiempoMirando >= tiempoAtencion)
                        {
                            yaMiroCerca = true;
                            ultimaPosFigura = posObj;
                        }

                        float yawClamped = Mathf.Clamp(yaw, -68f, 68f);
                        float pitchClamped = Mathf.Clamp(pitch, -22f, 22f);
                        objPecho = new Vector3(pitchClamped * 0.18f, yawClamped * 0.36f, 0f);
                        objCabeza = new Vector3(pitchClamped * 0.82f, yawClamped * 0.64f, 0f);
                    }
                }
                else if (distSq > radioMax * radioMax)
                {
                    yaMiroCerca = false;
                    tiempoMirando = 0f;
                }
            }

            if (!debeMirar && pesoMirada <= 0.0001f && miradaPechoActual.sqrMagnitude <= 1e-6f && miradaCabezaActual.sqrMagnitude <= 1e-6f)
            {
                pesoMirada = 0f;
                miradaPechoActual = Vector3.zero;
                miradaCabezaActual = Vector3.zero;
                return;
            }

            // En pose cooptada la mirada casi no cede; al recuperar el color responde con cabeza y torso.
            float factorEstado = (estadoForzado || DatosRolPersonaje.EsVendedor(rol)) ? Mathf.Lerp(0.18f, 1f, LibertadCuerpo) : 1f;
            float destinoPeso = debeMirar ? factorEstado : 0f;
            float mezcla = 1f - Mathf.Exp(-(debeMirar ? 4.8f : 2.6f) * Mathf.Max(dt, 0.0001f));
            pesoMirada = Mathf.Lerp(pesoMirada, destinoPeso, mezcla);
            miradaPechoActual = Vector3.Lerp(miradaPechoActual, objPecho * pesoMirada, mezcla);
            miradaCabezaActual = Vector3.Lerp(miradaCabezaActual, objCabeza * pesoMirada, mezcla);
        }

        void EvaluarYAplicar()
        {
            esqueleto ??= new EsqueletoPersonaje(transform);
            float libM = LibertadManos;
            float libB = LibertadBrazos;
            float libC = LibertadCuerpo;
            if (libM <= 0f)
            {
                ultimaPose = PoseCooptada.Evaluar(tiempoInterno);
            }
            else if (libC >= 1f)
            {
                ultimaPose = GestosPropios.Evaluar(rol, tiempoInterno, semilla,
                    OpcionesDelJuego.ReducirMovimiento ? intensidadPaso * 0.55f : intensidadPaso);
            }
            else
            {
                PoseArticulada cooptada = PoseCooptada.Evaluar(tiempoInterno);
                PoseArticulada propia = GestosPropios.Evaluar(rol, tiempoInterno, semilla,
                    OpcionesDelJuego.ReducirMovimiento ? intensidadPaso * 0.55f : intensidadPaso);
                // El paso arranca desde las manos (LibertadManos), sigue a brazos (LibertadBrazos) y cierra en cuerpo.
                ultimaPose = PoseArticulada.MezclarPorCadena(cooptada, propia, libM, libB, libC);
            }

            // Gravedad en objetos colgantes o sostenidos a plomo: pescados, balde, tenazas con hielo, paraguas y bolsa.
            float gravD = rol switch
            {
                RolPersonaje.SecaPescado => 0.90f,
                RolPersonaje.TraeVivo => 0.92f,
                RolPersonaje.VendeHielo => 0.92f,
                RolPersonaje.TranseunteParaguas => 0.97f,
                _ => 0f,
            };
            float gravI = rol == RolPersonaje.TranseunteParaguas ? 0.92f : 0f;

            esqueleto.Aplicar(ultimaPose, miradaPechoActual, miradaCabezaActual, gravD, gravI);
        }
    }
}
