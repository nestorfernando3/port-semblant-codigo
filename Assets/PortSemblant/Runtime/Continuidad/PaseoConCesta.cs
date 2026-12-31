using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Continuidad
{
    /// <summary>
    /// Paseo pausado para la caminante con cesta remendada del Mercado de Hierro:
    /// recorre el pasillo sin <see cref="RecorridoTranseunte"/> ni <c>CompradorDelMercado</c>,
    /// de modo que nunca compra, truequea, atiende un puesto ni lleva nube de pensamiento.
    /// Se detiene de forma natural mientras aprieta el nudo o si la figura cruza justo delante,
    /// y congela la marcha con <see cref="OpcionesDelJuego.ReducirMovimiento"/>.
    /// </summary>
    [DefaultExecutionOrder(2)]
    public sealed class PaseoConCesta : MonoBehaviour
    {
        [SerializeField] Vector3[] ruta = System.Array.Empty<Vector3>();
        [SerializeField] float velocidad = 1.05f;
        [SerializeField] float giroPorSegundo = 130f;
        [SerializeField] float pausaEnVertice = 2.4f;
        [SerializeField] float radioCederPaso = 1.25f;

        ComportamientoPersonaje comportamiento;
        GestoDelNudo gesto;
        bool componentesBuscados;
        Transform figura;
        bool figuraBuscada;
        int indice;
        float pausaRestante;
        float reloj;
        double ultimoCosteMs;

        public float Velocidad => velocidad;
        public double UltimoCosteMs => ultimoCosteMs;

        public void Configurar(Vector3[] puntosRuta, float nuevaVelocidad = 1.05f, float pausa = 2.4f)
        {
            ruta = puntosRuta ?? System.Array.Empty<Vector3>();
            velocidad = Mathf.Clamp(nuevaVelocidad, 0.5f, 1.6f);
            pausaEnVertice = Mathf.Max(0.4f, pausa);
            indice = 0;
            pausaRestante = 0.6f;
        }

        void Awake()
        {
            comportamiento = GetComponent<ComportamientoPersonaje>();
            gesto = GetComponent<GestoDelNudo>();
            componentesBuscados = true;
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Avanzar(Mathf.Min(Time.deltaTime, 0.1f));
            ultimoCosteMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        }

        public void Avanzar(float dt)
        {
            if (!componentesBuscados)
            {
                comportamiento = GetComponent<ComportamientoPersonaje>();
                gesto = GetComponent<GestoDelNudo>();
                componentesBuscados = true;
            }

            if (ruta == null || ruta.Length < 2 || OpcionesDelJuego.ReducirMovimiento)
            {
                if (comportamiento && comportamiento.IntensidadPaso != 0f)
                    comportamiento.IntensidadPaso = 0f;
                return;
            }

            // Al apretar el nudo detiene la marcha un instante para apoyar firme la cesta en la cadera.
            if (gesto && gesto.EnGesto)
            {
                if (comportamiento)
                    comportamiento.IntensidadPaso = Mathf.MoveTowards(comportamiento.IntensidadPaso, 0f, dt * 4.5f);
                return;
            }

            reloj += dt;

            // Cede paso suavemente si la figura se cruza justo por delante.
            if (FiguraDelante())
            {
                if (comportamiento)
                    comportamiento.IntensidadPaso = Mathf.MoveTowards(comportamiento.IntensidadPaso, 0f, dt * 4f);
                return;
            }

            if (pausaRestante > 0f)
            {
                pausaRestante -= dt;
                if (comportamiento)
                    comportamiento.IntensidadPaso = Mathf.MoveTowards(comportamiento.IntensidadPaso, 0f, dt * 3f);
                return;
            }

            Vector3 meta = ruta[indice];
            Vector3 plano = new(meta.x - transform.position.x, 0f, meta.z - transform.position.z);
            float dist = plano.magnitude;
            if (dist < 0.25f)
            {
                indice = (indice + 1) % ruta.Length;
                pausaRestante = pausaEnVertice * (0.65f + Mathf.PerlinNoise(reloj * 0.27f, indice * 2.3f) * 0.85f);
                return;
            }

            Vector3 dir = plano / dist;
            Quaternion destino = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, destino, giroPorSegundo * dt);
            transform.position += dir * (velocidad * dt);
            if (comportamiento)
                comportamiento.IntensidadPaso = Mathf.MoveTowards(comportamiento.IntensidadPaso, 1f, dt * 3.5f);
        }

        bool FiguraDelante()
        {
            if (!figuraBuscada)
            {
                figuraBuscada = true;
                FiguraEterea fig = FindAnyObjectByType<FiguraEterea>();
                if (fig) figura = fig.transform;
            }
            if (!figura) return false;
            Vector3 delta = figura.position - transform.position;
            delta.y = 0f;
            float r2 = radioCederPaso * radioCederPaso;
            if (delta.sqrMagnitude > r2) return false;
            return Vector3.Dot(transform.forward, delta.normalized) > 0.25f;
        }
    }
}
