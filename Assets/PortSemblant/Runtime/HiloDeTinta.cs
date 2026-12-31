using System;
using PortSemblant.Comun;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>Hilo de tinta que la figura lleva en la mano. Es la misma línea con la que trazará vínculos.</summary>
    [DefaultExecutionOrder(15)]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class HiloDeTinta : MonoBehaviour
    {
        static readonly int IdTinte = Shader.PropertyToID("_Tinte");
        static readonly int IdIntensidadTinte = Shader.PropertyToID("_IntensidadTinte");

        [SerializeField] int puntos = 26;
        [SerializeField] float tramo = 0.078f;
        [SerializeField] float peso = 1.45f;
        [SerializeField] float viento = 0.82f;
        [SerializeField] float alturaMinima = 0.05f;

        const float Paso = 1f / 60f;
        const float SaltoMaximo = 1.5f;
        const float RadioTorso = 0.42f;
        const int PuntosMarco = 28;

        LineRenderer linea;
        FiguraEterea figura;
        MaterialPropertyBlock bloquePropiedades;
        Vector3[] actual, previo;
        Vector3[] puntosMarcoBuffer;
        readonly Vector3[] esquinasMarco = new Vector3[5];
        float resto, reloj;
        Vector3? anclaExterna;
        Vector3? atraccionPunta;
        object duenoAnclaExterna;
        object duenoAtraccionPunta;
        float temblorCercania;
        AnimationCurve curvaBase;
        AnimationCurve curvaDinamica;
        float ultimoFactorPunta = -1f;
        float factorRecogida;

        // Estado de acciones aprendidas por la línea en los cinco barrios.
        CapacidadesDeLinea capacidadesAprendidas = CapacidadesDeLinea.Tirar;
        AccionDeLinea accionActiva = AccionDeLinea.Ninguna;
        float tiempoAccionTemporal;
        Vector3 puntoAccionTemporal;
        Color? tinteActivo;
        float intensidadTinte;
        bool marcoActivo;
        Vector3 centroMarcoMundo;
        Vector2 tamanoMarco = new(2.2f, 1.5f);
        Quaternion rotacionMarco = Quaternion.identity;
        Vector3? destinoInvitacion;
        bool lineaSuelta;
        Vector3? puntoSoltadoMundo;

        public event Action<AccionDeLinea, Vector3> AlCambiarAccion;

        public Vector3 OrigenMundo => transform.position;
        public Vector3 PuntaMundo => actual != null && actual.Length > 0 ? actual[actual.Length - 1] : transform.position;

        public CapacidadesDeLinea CapacidadesAprendidas
        {
            get => capacidadesAprendidas;
            set => capacidadesAprendidas = value;
        }

        public bool TieneCapacidad(AccionDeLinea accion) =>
            AprendizajeDeLinea.EstaAprendida(capacidadesAprendidas, accion);

        public AccionDeLinea AccionActiva => accionActiva;
        public Color? TinteActivo => tinteActivo;
        public float IntensidadTinte => intensidadTinte;
        public bool EstaTenido => tinteActivo.HasValue && intensidadTinte > 0.01f;
        public bool MarcoActivo => marcoActivo;
        public Vector3 CentroMarcoMundo => centroMarcoMundo;
        public Vector2 TamanoMarco => tamanoMarco;
        public Quaternion RotacionMarco => rotacionMarco;
        public Vector3? DestinoInvitacion => destinoInvitacion;
        public bool LineaSuelta => lineaSuelta;
        public Vector3? PuntoSoltadoMundo => puntoSoltadoMundo;

        /// <summary>Punto cercano al alcance hacia el que se inclina la punta del hilo sin tensarse del todo.</summary>
        public Vector3? AtraccionPunta
        {
            get => atraccionPunta;
            set
            {
                if (!value.HasValue) duenoAtraccionPunta = null;
                atraccionPunta = value;
            }
        }

        public object DuenoAnclaExterna => duenoAnclaExterna;
        public object DuenoAtraccionPunta => duenoAtraccionPunta;

        /// <summary>Arbitraje por dueño del ancla externa: evita que un componente borre el ancla de otro gesto activo.</summary>
        public void SolicitarAncla(object dueno, Vector3 puntoMundo)
        {
            if (!this) return;
            duenoAnclaExterna = dueno;
            AnclaExterna = puntoMundo;
        }

        /// <summary>Libera el ancla externa únicamente si pertenecía al dueño indicado (o si nadie tenía dueño).</summary>
        public void SoltarAncla(object dueno)
        {
            if (!this) return;
            if (duenoAnclaExterna != null && !ReferenceEquals(duenoAnclaExterna, dueno)) return;
            duenoAnclaExterna = null;
            AnclaExterna = null;
        }

        /// <summary>Arbitraje por dueño de la atracción de la punta libre.</summary>
        public void SolicitarAtraccionPunta(object dueno, Vector3 puntoMundo)
        {
            if (!this) return;
            duenoAtraccionPunta = dueno;
            atraccionPunta = puntoMundo;
        }

        /// <summary>Libera la atracción de la punta únicamente si pertenecía al dueño indicado.</summary>
        public void SoltarAtraccionPunta(object dueno)
        {
            if (!this) return;
            if (duenoAtraccionPunta != null && !ReferenceEquals(duenoAtraccionPunta, dueno)) return;
            duenoAtraccionPunta = null;
            atraccionPunta = null;
        }

        /// <summary>Intensidad (0..1) de cercanía a un dibujo escondido: tiembla la punta o engrosa con ReducirMovimiento.</summary>
        public float TemblorCercania { get => temblorCercania; set => temblorCercania = Mathf.Clamp01(value); }

        /// <summary>Factor actual de grosor en la punta (1 normal, mayor al acercarse con ReducirMovimiento).</summary>
        public float FactorGrosorPuntaActual => ultimoFactorPunta > 0f ? ultimoFactorPunta : 1f;

        /// <summary>Recoge el hilo hacia la mano durante la transformación en mancha (0 suelto, 1 recogido).</summary>
        public float FactorRecogida
        {
            get => factorRecogida;
            set
            {
                factorRecogida = Mathf.Clamp01(value);
                if (!linea) linea = GetComponent<LineRenderer>();
                if (linea) linea.enabled = factorRecogida < 0.96f;
            }
        }

        /// <summary>Cuando se fija al encuadrar o trazar, el hilo se tiende hacia el punto activo del cuadro.</summary>
        public Vector3? AnclaExterna
        {
            get => anclaExterna;
            set
            {
                if (!value.HasValue) duenoAnclaExterna = null;
                bool soltoAncla = anclaExterna.HasValue && !value.HasValue;
                anclaExterna = value;
                if (soltoAncla && actual != null && actual.Length == puntos)
                {
                    // Al soltar un ancla estirada evita que los segmentos colapsen quebrados sobre el torso.
                    Reiniciar();
                    Simular(24);
                }
            }
        }

        /// <summary>Tirar (Barrio 1 y combinaciones): tiende un tirón breve hacia un destino y vuelve solo.</summary>
        public void EjecutarTirar(Vector3 destino, float duracion = 0.16f)
        {
            marcoActivo = false;
            destinoInvitacion = null;
            lineaSuelta = false;
            puntoSoltadoMundo = null;
            accionActiva = AccionDeLinea.Tirar;
            puntoAccionTemporal = destino;
            tiempoAccionTemporal = OpcionesDelJuego.ReducirMovimiento ? 0.05f : Mathf.Max(0.05f, duracion);
            AlCambiarAccion?.Invoke(AccionDeLinea.Tirar, destino);
            TenderHacia(destino, reloj);
        }

        /// <summary>Beber (Barrio 2 y revelador): tiñe la línea con el color de una mancha.</summary>
        public void FijarTinte(Color color, float intensidad = 1f)
        {
            tinteActivo = color;
            intensidadTinte = Mathf.Clamp01(intensidad);
            if (intensidadTinte <= 0.01f)
            {
                LimpiarTinte();
                return;
            }
            if (accionActiva == AccionDeLinea.Ninguna) accionActiva = AccionDeLinea.Beber;
            AplicarBloqueTinte();
        }

        /// <summary>Beber: sumerge brevemente la punta en la mancha y deja la línea teñida.</summary>
        public void EjecutarBeber(Vector3 puntoMancha, Color colorTinte, float duracionInmersion = 0.24f)
        {
            marcoActivo = false;
            destinoInvitacion = null;
            lineaSuelta = false;
            puntoSoltadoMundo = null;
            tinteActivo = colorTinte;
            intensidadTinte = 1f;
            accionActiva = AccionDeLinea.Beber;
            puntoAccionTemporal = puntoMancha;
            tiempoAccionTemporal = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Max(0.05f, duracionInmersion);
            AplicarBloqueTinte();
            AlCambiarAccion?.Invoke(AccionDeLinea.Beber, puntoMancha);
            if (tiempoAccionTemporal > 0f) TenderHacia(puntoMancha, reloj);
        }

        public void LimpiarTinte()
        {
            tinteActivo = null;
            intensidadTinte = 0f;
            if (accionActiva == AccionDeLinea.Beber && tiempoAccionTemporal <= 0f)
                accionActiva = ResolverAccionBaseActiva();
            AplicarBloqueTinte();
        }

        /// <summary>Enmarcar (Barrio 3): forma un marco de tinta abierto que la figura lleva por la calle.</summary>
        public void FijarMarco(Vector3 centroMundo, Vector2 tamano, Quaternion rotacion)
        {
            bool eraNuevo = !marcoActivo;
            marcoActivo = true;
            lineaSuelta = false;
            puntoSoltadoMundo = null;
            destinoInvitacion = null;
            tiempoAccionTemporal = 0f;
            centroMarcoMundo = centroMundo;
            tamanoMarco = new Vector2(Mathf.Max(0.4f, tamano.x), Mathf.Max(0.3f, tamano.y));
            rotacionMarco = rotacion;
            accionActiva = AccionDeLinea.Enmarcar;
            DibujarMarcoEnLinea(reloj);
            if (eraNuevo) AlCambiarAccion?.Invoke(AccionDeLinea.Enmarcar, centroMundo);
        }

        public void CerrarMarco()
        {
            if (!marcoActivo) return;
            marcoActivo = false;
            if (linea && linea.positionCount != puntos)
                linea.positionCount = puntos;
            accionActiva = ResolverAccionBaseActiva();
            Reiniciar();
            Simular(12);
        }

        /// <summary>Invitar (Barrio 4): tiende un arco abierto y suave hacia quien se invita a caminar.</summary>
        public void FijarInvitacion(Vector3? destinoMundo)
        {
            destinoInvitacion = destinoMundo;
            if (destinoMundo.HasValue)
            {
                marcoActivo = false;
                lineaSuelta = false;
                puntoSoltadoMundo = null;
                tiempoAccionTemporal = 0f;
                accionActiva = AccionDeLinea.Invitar;
                DibujarInvitacionEnLinea(destinoMundo.Value, reloj);
            }
            else if (accionActiva == AccionDeLinea.Invitar)
            {
                accionActiva = ResolverAccionBaseActiva();
            }
        }

        public void EjecutarInvitar(Vector3 destinoMundo, float duracion = 0.45f)
        {
            marcoActivo = false;
            lineaSuelta = false;
            puntoSoltadoMundo = null;
            destinoInvitacion = destinoMundo;
            accionActiva = AccionDeLinea.Invitar;
            puntoAccionTemporal = destinoMundo;
            tiempoAccionTemporal = OpcionesDelJuego.ReducirMovimiento ? 0.12f : Mathf.Max(0.10f, duracion);
            DibujarInvitacionEnLinea(destinoMundo, reloj);
            AlCambiarAccion?.Invoke(AccionDeLinea.Invitar, destinoMundo);
        }

        /// <summary>Soltar (Barrio 5 y Regreso): deja el extremo libre abierto en el aire o en un punto.</summary>
        public void SoltarLinea(Vector3? puntoMundo = null)
        {
            bool eraNueva = !lineaSuelta;
            marcoActivo = false;
            destinoInvitacion = null;
            tiempoAccionTemporal = 0f;
            lineaSuelta = true;
            puntoSoltadoMundo = puntoMundo;
            accionActiva = AccionDeLinea.Soltar;
            if (linea && linea.positionCount != puntos) linea.positionCount = puntos;
            if (puntoMundo.HasValue)
                DibujarLineaSueltaHacia(puntoMundo.Value, reloj);
            if (eraNueva) AlCambiarAccion?.Invoke(AccionDeLinea.Soltar, puntoMundo ?? PuntaMundo);
        }

        public void RecogerLinea()
        {
            if (!lineaSuelta) return;
            lineaSuelta = false;
            puntoSoltadoMundo = null;
            accionActiva = ResolverAccionBaseActiva();
            Reiniciar();
            Simular(12);
        }

        /// <summary>Limpia todo estado temporal de acciones de barrio al cambiar de mundo, pausar o reiniciar.</summary>
        public void LimpiarAccionDeBarrio()
        {
            if (!this) return;
            tiempoAccionTemporal = 0f;
            marcoActivo = false;
            destinoInvitacion = null;
            lineaSuelta = false;
            puntoSoltadoMundo = null;
            tinteActivo = null;
            intensidadTinte = 0f;
            anclaExterna = null;
            atraccionPunta = null;
            duenoAnclaExterna = null;
            duenoAtraccionPunta = null;
            temblorCercania = 0f;
            accionActiva = AccionDeLinea.Ninguna;
            AplicarBloqueTinte();
            if (linea && linea.positionCount != puntos)
                linea.positionCount = puntos;
        }

        AccionDeLinea ResolverAccionBaseActiva()
        {
            if (marcoActivo) return AccionDeLinea.Enmarcar;
            if (lineaSuelta) return AccionDeLinea.Soltar;
            if (destinoInvitacion.HasValue) return AccionDeLinea.Invitar;
            if (EstaTenido) return AccionDeLinea.Beber;
            return AccionDeLinea.Ninguna;
        }

        void AplicarBloqueTinte()
        {
            if (!this) return;
            if (!linea) linea = GetComponent<LineRenderer>();
            if (!linea) return;
            bloquePropiedades ??= new MaterialPropertyBlock();
            linea.GetPropertyBlock(bloquePropiedades);
            if (EstaTenido && tinteActivo.HasValue)
            {
                Color c = tinteActivo.Value;
                if (OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto)
                    c = Color.Lerp(c, new Color(c.r * 0.85f, c.g * 0.85f, c.b * 0.85f, 1f), 0.25f);
                bloquePropiedades.SetColor(IdTinte, c);
                bloquePropiedades.SetFloat(IdIntensidadTinte, intensidadTinte);
            }
            else
            {
                bloquePropiedades.SetColor(IdTinte, Color.clear);
                bloquePropiedades.SetFloat(IdIntensidadTinte, 0f);
            }
            linea.SetPropertyBlock(bloquePropiedades);
        }

        void DibujarMarcoEnLinea(float tiempo)
        {
            if (!linea) linea = GetComponent<LineRenderer>();
            if (!linea) return;
            if (puntosMarcoBuffer == null || puntosMarcoBuffer.Length != PuntosMarco)
                puntosMarcoBuffer = new Vector3[PuntosMarco];

            Vector3 origen = transform.position;
            float mw = tamanoMarco.x * 0.5f;
            float mh = tamanoMarco.y * 0.5f;
            Vector3 der = rotacionMarco * Vector3.right * mw;
            Vector3 arr = rotacionMarco * Vector3.up * mh;

            // Cuatro esquinas del marco; la última arista deja una leve apertura fiel al círculo abierto.
            Vector3 e0 = centroMarcoMundo - der - arr;
            Vector3 e1 = centroMarcoMundo + der - arr;
            Vector3 e2 = centroMarcoMundo + der + arr;
            Vector3 e3 = centroMarcoMundo - der + arr;
            Vector3 e4 = Vector3.Lerp(e3, e0, 0.84f);

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float pasoT = reducir ? 0f : Mathf.Floor(tiempo * 4f) * 1.13f;
            float amp = reducir ? 0f : 0.018f;

            // Primeros 4 puntos unen la mano al inicio del marco; los 24 siguientes trazan los cuatro lados.
            for (int i = 0; i < 4; i++)
            {
                float u = i / 3f;
                Vector3 p = Vector3.Lerp(origen, e0, u);
                p.y -= Mathf.Sin(u * Mathf.PI) * 0.10f;
                puntosMarcoBuffer[i] = p;
            }

            esquinasMarco[0] = e0;
            esquinasMarco[1] = e1;
            esquinasMarco[2] = e2;
            esquinasMarco[3] = e3;
            esquinasMarco[4] = e4;
            Vector3 arribaMarco = rotacionMarco * Vector3.up;
            int idx = 4;
            for (int lado = 0; lado < 4; lado++)
            {
                const int muestras = 6;
                for (int k = 1; k <= muestras; k++)
                {
                    float u = (float)k / muestras;
                    Vector3 p = Vector3.Lerp(esquinasMarco[lado], esquinasMarco[lado + 1], u);
                    if (amp > 0f)
                    {
                        float n = (Mathf.PerlinNoise(idx * 0.7f + pasoT, 1.9f) - 0.5f) * amp;
                        p += arribaMarco * n;
                    }
                    puntosMarcoBuffer[idx++] = p;
                }
            }

            linea.useWorldSpace = true;
            linea.positionCount = PuntosMarco;
            linea.SetPositions(puntosMarcoBuffer);
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            ActualizarGrosorPunta(alto ? 1.55f : 1.25f);
        }

        void DibujarInvitacionEnLinea(Vector3 destino, float tiempo)
        {
            if (actual == null || actual.Length != puntos) Reiniciar();
            if (!linea) linea = GetComponent<LineRenderer>();
            if (linea.positionCount != puntos) linea.positionCount = puntos;

            Transform raiz = RaizFigura;
            Vector3 origen = transform.position;
            Vector3 salida = DireccionSalidaMano(raiz);
            Vector3 centroCuerpo = raiz.position;
            float dist = Vector3.Distance(origen, destino);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float onda = reducir ? 0f : Mathf.Sin(tiempo * 3.1f) * 0.045f;

            // Arco abierto y amable que se tiende hacia la persona sin llegar a atarla por la fuerza.
            Vector3 puntaObjetivo = Vector3.Lerp(origen, destino, 0.88f);
            Vector3 control = Vector3.Lerp(origen, puntaObjetivo, 0.45f) + Vector3.up * Mathf.Min(0.32f, dist * 0.09f) + salida * 0.25f;

            for (int i = 0; i < puntos; i++)
            {
                float t = (float)i / (puntos - 1);
                float u = 1f - t;
                Vector3 p = u * u * origen + 2f * u * t * control + t * t * puntaObjetivo;
                p.y += Mathf.Sin(t * Mathf.PI) * onda;
                if (i >= 2 && i < puntos - 1) p = DespejarTorso(p, centroCuerpo, salida, RadioTorso);
                else if (i == 1) p = DespejarTorso(p, centroCuerpo, salida, 0.24f);
                actual[i] = previo[i] = p;
            }
            linea.SetPositions(actual);
            ActualizarGrosorPunta(OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto ? 1.45f : 1.18f);
        }

        void DibujarLineaSueltaHacia(Vector3 destino, float tiempo)
        {
            if (actual == null || actual.Length != puntos) Reiniciar();
            if (!linea) linea = GetComponent<LineRenderer>();
            if (linea.positionCount != puntos) linea.positionCount = puntos;

            Vector3 origen = transform.position;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float dist = Vector3.Distance(origen, destino);
            float comba = Mathf.Min(0.55f, dist * 0.16f + 0.14f);
            Vector3 lado = RaizFigura.right;
            lado.y = 0f;
            if (lado.sqrMagnitude < 0.001f) lado = Vector3.right;
            lado.Normalize();

            for (int i = 0; i < puntos; i++)
            {
                float t = (float)i / (puntos - 1);
                Vector3 p = Vector3.Lerp(origen, destino, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * comba;
                if (!reducir)
                    p += lado * (Mathf.Sin(tiempo * 2.1f - t * 3.8f) * 0.05f * t);
                actual[i] = previo[i] = p;
            }
            linea.SetPositions(actual);
            ActualizarGrosorPunta(1f);
        }

        Transform RaizFigura => figura ? figura.transform : transform.root;

        void OnEnable() => Reiniciar();

        public void Reiniciar()
        {
            linea = GetComponent<LineRenderer>();
            figura = GetComponentInParent<FiguraEterea>();
            if (curvaBase == null && linea)
                curvaBase = new AnimationCurve(linea.widthCurve.keys);
            linea.useWorldSpace = true;
            linea.positionCount = puntos;
            actual = new Vector3[puntos];
            previo = new Vector3[puntos];

            Transform raiz = RaizFigura;
            Vector3 afuera = DireccionSalidaMano(raiz);
            Vector3 centroCuerpo = raiz.position;
            float suelo = centroCuerpo.y + alturaMinima;
            for (int i = 0; i < puntos; i++)
            {
                Vector3 p = transform.position + afuera * (tramo * i);
                if (i >= 2) p = DespejarTorso(p, centroCuerpo, afuera, RadioTorso);
                else if (i == 1) p = DespejarTorso(p, centroCuerpo, afuera, 0.24f);
                if (p.y < suelo) p.y = suelo;
                actual[i] = previo[i] = p;
            }
            linea.SetPositions(actual);
        }

        /// <summary>Pega el primer punto del hilo a la mano en el mismo fotograma (p. ej. tras mover la postura).</summary>
        public void SincronizarOrigen()
        {
            if (!linea) linea = GetComponent<LineRenderer>();
            if (actual == null || actual.Length != puntos) { Reiniciar(); return; }
            actual[0] = previo[0] = transform.position;
            linea.SetPosition(0, actual[0]);
        }

        void LateUpdate()
        {
            if (actual == null || actual.Length != puntos) Reiniciar();
            // Si la figura salta de lugar, el hilo aparece con ella en vez de cruzar la escena.
            if ((transform.position - actual[0]).sqrMagnitude > SaltoMaximo * SaltoMaximo) Reiniciar();

            float dt = Mathf.Min(Time.deltaTime, 0.1f);

            if (tiempoAccionTemporal > 0f)
            {
                if (!OpcionesDelJuego.ReducirMovimiento) reloj += dt;
                tiempoAccionTemporal = Mathf.Max(0f, tiempoAccionTemporal - dt);
                if (accionActiva == AccionDeLinea.Invitar)
                {
                    DibujarInvitacionEnLinea(puntoAccionTemporal, reloj);
                    if (tiempoAccionTemporal <= 0f)
                    {
                        destinoInvitacion = null;
                        accionActiva = ResolverAccionBaseActiva();
                    }
                    return;
                }
                if (accionActiva is AccionDeLinea.Tirar or AccionDeLinea.Beber)
                {
                    ActualizarGrosorPunta(1f);
                    TenderHacia(puntoAccionTemporal, Time.time);
                    if (tiempoAccionTemporal <= 0f)
                        accionActiva = ResolverAccionBaseActiva();
                    return;
                }
            }

            if (anclaExterna.HasValue)
            {
                if (linea.positionCount != puntos) linea.positionCount = puntos;
                ActualizarGrosorPunta(1f);
                TenderHacia(anclaExterna.Value, Time.time);
                return;
            }

            if (marcoActivo)
            {
                if (!OpcionesDelJuego.ReducirMovimiento) reloj += dt;
                DibujarMarcoEnLinea(reloj);
                return;
            }

            if (destinoInvitacion.HasValue)
            {
                if (!OpcionesDelJuego.ReducirMovimiento) reloj += dt;
                DibujarInvitacionEnLinea(destinoInvitacion.Value, reloj);
                return;
            }

            if (lineaSuelta && puntoSoltadoMundo.HasValue)
            {
                if (!OpcionesDelJuego.ReducirMovimiento) reloj += dt;
                DibujarLineaSueltaHacia(puntoSoltadoMundo.Value, reloj);
                return;
            }

            if (linea.positionCount != puntos) linea.positionCount = puntos;
            resto = Mathf.Min(resto + dt, 0.1f);
            for (; resto >= Paso; resto -= Paso) Avanzar();
            actual[0] = transform.position;
            Vector3[] salida = AplicarTemblorOGrosorCercania();
            linea.SetPositions(salida);
        }

        Vector3[] puntosDibujo;

        Vector3[] AplicarTemblorOGrosorCercania()
        {
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float factorGrosor = atraccionPunta.HasValue ? 1.22f : 1f;
            if (temblorCercania <= 0.01f)
            {
                ActualizarGrosorPunta(factorGrosor);
                return actual;
            }

            if (reducir)
            {
                factorGrosor = Mathf.Max(factorGrosor, Mathf.Lerp(1.25f, 2.55f, temblorCercania));
                ActualizarGrosorPunta(factorGrosor);
                return actual;
            }

            if (puntosDibujo == null || puntosDibujo.Length != puntos)
                puntosDibujo = new Vector3[puntos];
            System.Array.Copy(actual, puntosDibujo, puntos);

            float freq = Mathf.Lerp(24f, 44f, temblorCercania);
            float amp = Mathf.Lerp(0.018f, 0.072f, temblorCercania);
            Vector3 lado = RaizFigura.right;
            lado.y = 0f;
            if (lado.sqrMagnitude < 0.001f) lado = Vector3.right;
            lado.Normalize();
            float tiempoAhora = Time.time;
            float invN = 1f / (puntos - 1);
            for (int i = 1; i < puntos; i++)
            {
                float u = i * invN;
                if (u < 0.45f) continue;
                float peso = Mathf.Pow((u - 0.45f) / 0.55f, 1.4f);
                float s1 = Mathf.Sin(tiempoAhora * freq + i * 1.9f);
                float s2 = Mathf.Cos(tiempoAhora * (freq * 1.37f) + i * 2.3f);
                puntosDibujo[i] += (lado * s1 + Vector3.up * (s2 * 0.75f)) * (amp * peso);
            }
            ActualizarGrosorPunta(factorGrosor);
            return puntosDibujo;
        }

        void ActualizarGrosorPunta(float factorPunta)
        {
            if (!linea || curvaBase == null) return;
            if (Mathf.Abs(factorPunta - ultimoFactorPunta) < 0.02f) return;
            ultimoFactorPunta = factorPunta;

            if (Mathf.Abs(factorPunta - 1f) < 0.02f)
            {
                linea.widthCurve = curvaBase;
                return;
            }

            float v0 = curvaBase.Evaluate(0f);
            float vMid = curvaBase.Evaluate(0.55f);
            float vEnd = curvaBase.Evaluate(1f) * factorPunta;
            curvaDinamica ??= new AnimationCurve(new Keyframe(0f, v0), new Keyframe(0.55f, vMid), new Keyframe(1f, vEnd));
            curvaDinamica.MoveKey(0, new Keyframe(0f, v0));
            curvaDinamica.MoveKey(1, new Keyframe(0.55f, vMid));
            curvaDinamica.MoveKey(2, new Keyframe(1f, vEnd));
            linea.widthCurve = curvaDinamica;
        }

        public void TenderHacia(Vector3 destino, float tiempo = 0f)
        {
            if (actual == null || actual.Length != puntos) Reiniciar();
            Transform raiz = RaizFigura;
            Vector3 origen = transform.position;
            float distancia = Vector3.Distance(origen, destino);
            float comba = Mathf.Min(0.45f, distancia * 0.12f);
            float pasoT = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Floor(tiempo * 4f) * 1.17f;
            float amplitudTemblor = OpcionesDelJuego.ReducirMovimiento ? 0f : 0.035f;
            Vector3 salida = DireccionSalidaMano(raiz);
            // Punto de control adelantado hacia fuera de la mano para salir limpio sin cortar el torso.
            Vector3 control = Vector3.Lerp(origen, destino, 0.35f) + salida * Mathf.Min(0.65f, distancia * 0.25f);
            Vector3 centroCuerpo = raiz.position;

            for (int i = 0; i < puntos; i++)
            {
                float t = (float)i / (puntos - 1);
                float u = 1f - t;
                Vector3 p = u * u * origen + 2f * u * t * control + t * t * destino;
                float arco = Mathf.Sin(t * Mathf.PI);
                p.y -= comba * arco;
                float n = (Mathf.PerlinNoise(t * 5.3f + pasoT, 2.7f) - 0.5f) * amplitudTemblor * arco;
                p += Vector3.up * n;
                if (i >= 2 && i < puntos - 1)
                    p = DespejarTorso(p, centroCuerpo, salida, RadioTorso);
                else if (i == 1)
                    p = DespejarTorso(p, centroCuerpo, salida, 0.24f);
                actual[i] = previo[i] = p;
            }
            linea.SetPositions(actual);
        }

        /// <summary>Adelanta la simulación; sirve para las capturas, donde no corre el tiempo de juego.</summary>
        public void Simular(int pasos)
        {
            if (actual == null || actual.Length != puntos) Reiniciar();
            float avance = Paso * Mathf.Max(1, pasos);
            if (anclaExterna.HasValue)
            {
                if (!OpcionesDelJuego.ReducirMovimiento) reloj += avance;
                TenderHacia(anclaExterna.Value, reloj);
                return;
            }
            if (marcoActivo)
            {
                if (!OpcionesDelJuego.ReducirMovimiento) reloj += avance;
                DibujarMarcoEnLinea(reloj);
                return;
            }
            if (destinoInvitacion.HasValue)
            {
                if (!OpcionesDelJuego.ReducirMovimiento) reloj += avance;
                DibujarInvitacionEnLinea(destinoInvitacion.Value, reloj);
                return;
            }
            if (lineaSuelta && puntoSoltadoMundo.HasValue)
            {
                if (!OpcionesDelJuego.ReducirMovimiento) reloj += avance;
                DibujarLineaSueltaHacia(puntoSoltadoMundo.Value, reloj);
                return;
            }
            for (int i = 0; i < pasos; i++) Avanzar();
            actual[0] = transform.position;
            linea.SetPositions(actual);
        }

        void Avanzar()
        {
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (!reducir) reloj += Paso;
            Transform raiz = RaizFigura;
            float suelo = raiz.position.y + alturaMinima;
            float vientoEfectivo = reducir ? 0f : viento;
            float rafaga = reducir ? 0f : 3.2f;

            // El hilo nace de la muñeca articulada pero el viento usa la raíz de la figura para jamás cruzar el torso.
            Vector3 afuera = raiz.right;
            afuera.y = 0f;
            if (afuera.sqrMagnitude < 0.0001f) afuera = Vector3.right;
            afuera.Normalize();

            Vector3 delante = raiz.forward;
            delante.y = 0f;
            if (delante.sqrMagnitude < 0.0001f) delante = Vector3.forward;
            delante.Normalize();

            Vector3 centroCuerpo = raiz.position;
            PosturaFigura postura = figura ? figura.Postura : PosturaFigura.Quieta;
            float pesoActual = (postura == PosturaFigura.Soltar || lineaSuelta) ? peso * 0.45f : peso;
            if (reducir) pesoActual *= 4f;

            Vector3 posMano = transform.position;
            float tramoEfectivo = tramo * Mathf.Lerp(1f, 0.04f, factorRecogida);
            float paso2 = Paso * Paso;
            float invN = 1f / (puntos - 1);
            bool tieneViento = vientoEfectivo > 0f || rafaga > 0f;
            for (int i = 1; i < puntos; i++)
            {
                float u = i * invN;
                Vector3 fuerza;
                if (tieneViento)
                {
                    float n = Mathf.Sin(reloj * 1.9f + i * 0.37f) * 0.32f + Mathf.Cos(reloj * 1.15f - i * 0.23f) * 0.18f;
                    float m = Mathf.Cos(reloj * 2.2f + i * 0.41f + 1.3f) * 0.30f + Mathf.Sin(reloj * 1.35f + i * 0.19f) * 0.15f;
                    fuerza = afuera * (vientoEfectivo * (0.90f + n * 0.85f))
                           + Vector3.up * (-pesoActual + m * rafaga * 0.50f)
                           + delante * (vientoEfectivo * (-0.28f + n * 0.45f));
                }
                else
                {
                    fuerza = new Vector3(0f, -pesoActual, 0f);
                }

                if (reducir && actual[i].y <= suelo + 0.002f && fuerza.y < 0f)
                    fuerza.y = 0f;

                if (!reducir)
                {
                    // Al señalar proyecta el primer tercio; al soltar se abre hacia fuera con ligereza.
                    if (postura == PosturaFigura.Senalar)
                        fuerza += (delante * 1.45f + Vector3.up * 0.35f) * (1f - u * 0.7f);
                    else if (postura == PosturaFigura.Soltar)
                        fuerza += (delante * 0.9f + afuera * 0.75f + Vector3.up * 0.55f) * u;
                }

                if (atraccionPunta.HasValue && u > 0.25f)
                {
                    Vector3 hacia = atraccionPunta.Value - actual[i];
                    float distObj = hacia.magnitude;
                    if (distObj > 0.04f)
                    {
                        float pesoAtr = u * u * (reducir ? 5.2f : 7.8f);
                        fuerza += (hacia / distObj) * Mathf.Min(distObj * 2.2f, 3.6f) * pesoAtr;
                    }
                }

                float amortiguacion = reducir
                    ? (actual[i].y <= suelo + 0.002f ? 0.20f : 0.85f)
                    : 0.935f;
                Vector3 nuevo = actual[i] + (actual[i] - previo[i]) * amortiguacion + fuerza * paso2;
                previo[i] = actual[i];
                actual[i] = nuevo;
            }
            int vueltas = reducir ? 10 : 5;
            for (int vuelta = 0; vuelta < vueltas; vuelta++)
            {
                actual[0] = posMano;
                for (int i = 1; i < puntos; i++)
                {
                    Vector3 d = actual[i] - actual[i - 1];
                    float d2 = d.sqrMagnitude;
                    if (d2 > 0.00000001f)
                    {
                        float mag = Mathf.Sqrt(d2);
                        if (!reducir || mag > tramoEfectivo || actual[i].y > suelo + 0.002f)
                        {
                            Vector3 ajuste = d * ((mag - tramoEfectivo) / mag);
                            if (i == 1)
                            {
                                actual[i] -= ajuste;
                            }
                            else
                            {
                                float w1 = reducir && actual[i].y <= suelo + 0.002f ? 0.15f : 0.5f;
                                actual[i] -= ajuste * w1;
                                actual[i - 1] += ajuste * (1f - w1);
                            }
                        }
                    }
                    if (factorRecogida > 0.01f)
                        actual[i] = Vector3.Lerp(actual[i], posMano, factorRecogida * 0.35f);
                    if (i >= 2) actual[i] = DespejarTorso(actual[i], centroCuerpo, afuera, RadioTorso);
                    else actual[i] = DespejarTorso(actual[i], centroCuerpo, afuera, 0.21f);
                    if (actual[i].y < suelo) actual[i].y = suelo;
                }
            }
            // Mantiene el primer tramo unido sin hueco ni tirón a la palma de la mano en todos los fotogramas.
            actual[0] = posMano;
            Vector3 salidaMano = actual[1] - actual[0];
            if (salidaMano.sqrMagnitude > tramoEfectivo * tramoEfectivo * 1.35f)
                actual[1] = actual[0] + salidaMano.normalized * (tramoEfectivo * 1.15f);
        }

        static Vector3 DireccionSalidaMano(Transform raiz)
        {
            Vector3 dir = raiz.right * 0.85f + raiz.forward * 0.22f - Vector3.up * 0.14f;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right;
        }

        static Vector3 DespejarTorso(Vector3 p, Vector3 centroCuerpo, Vector3 respaldoAfuera, float radio)
        {
            if (p.y < centroCuerpo.y + 0.05f || p.y > centroCuerpo.y + 1.65f) return p;
            Vector2 horiz = new(p.x - centroCuerpo.x, p.z - centroCuerpo.z);
            float dist = horiz.magnitude;
            if (dist >= radio) return p;

            Vector2 dir = dist > 0.001f
                ? horiz / dist
                : new Vector2(respaldoAfuera.x, respaldoAfuera.z).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;
            p.x = centroCuerpo.x + dir.x * radio;
            p.z = centroCuerpo.z + dir.y * radio;
            return p;
        }
    }
}
