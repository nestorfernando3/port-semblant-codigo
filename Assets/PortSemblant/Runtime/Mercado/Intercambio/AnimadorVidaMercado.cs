using System;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado.Intercambio
{
    /// <summary>
    /// Animación liviana sin reservas de memoria para la atmósfera y huellas de uso del Mercado:
    /// - Sistema único de humo transparente del freidor (fino abajo junto a la sartén, ancho y más alto arriba).
    /// - Sistema único de vapor frío pálido del hielo (rebosa del mostrador, cae y se arrastra por el suelo).
    /// - Delantales colgados con leve vaivén de brisa y brillo sutil del agua en el suelo.
    /// Todo se congela en poses legibles con Reducir movimiento.
    /// </summary>
    public sealed class AnimadorVidaMercado : MonoBehaviour
    {
        [SerializeField] Transform[] vaporesFreidor = Array.Empty<Transform>();
        [SerializeField] Vector3 origenFreidorLocal;
        [SerializeField] Transform[] vaporesHielo = Array.Empty<Transform>();
        [SerializeField] Vector3 origenHieloLocal;
        [SerializeField] Transform[] delantalesColgados = Array.Empty<Transform>();
        [SerializeField] Transform[] brillosAgua = Array.Empty<Transform>();

        Quaternion[] rotBaseDelantales = Array.Empty<Quaternion>();
        Vector3[] escalaBaseBrillos = Array.Empty<Vector3>();
        Camera camCache;
        bool reducidoCongelado;
        Vector3 ultimaCamPosReducido;

        public int TotalVaporesFreidor => vaporesFreidor?.Length ?? 0;
        public int TotalVaporesHielo => vaporesHielo?.Length ?? 0;
        public int TotalDelantales => delantalesColgados?.Length ?? 0;
        public Transform[] VaporesFreidor => vaporesFreidor;
        public Transform[] VaporesHielo => vaporesHielo;

        public void ConfigurarEnEditor(
            Transform[] vaporFrito, Vector3 origenFrito,
            Transform[] vaporHielo, Vector3 origenHielo,
            Transform[] delantales,
            Transform[] brillos)
        {
            vaporesFreidor = vaporFrito ?? Array.Empty<Transform>();
            origenFreidorLocal = origenFrito;
            vaporesHielo = vaporHielo ?? Array.Empty<Transform>();
            origenHieloLocal = origenHielo;
            delantalesColgados = delantales ?? Array.Empty<Transform>();
            brillosAgua = brillos ?? Array.Empty<Transform>();
        }

        void Awake()
        {
            rotBaseDelantales = new Quaternion[delantalesColgados.Length];
            for (int i = 0; i < delantalesColgados.Length; i++)
                if (delantalesColgados[i]) rotBaseDelantales[i] = delantalesColgados[i].localRotation;

            escalaBaseBrillos = new Vector3[brillosAgua.Length];
            for (int i = 0; i < brillosAgua.Length; i++)
                if (brillosAgua[i]) escalaBaseBrillos[i] = brillosAgua[i].localScale;
        }

        void LateUpdate()
        {
            if (Time.timeScale <= 0.001f) return;
            if (!camCache || !camCache.isActiveAndEnabled) camCache = Camera.main;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (reducir)
            {
                if (!reducidoCongelado)
                {
                    AnimarVaporFreidor(0f, camCache);
                    AnimarVaporHielo(0f, camCache);
                    reducidoCongelado = true;
                    ultimaCamPosReducido = camCache ? camCache.transform.position : Vector3.zero;
                }
                else if (camCache && (camCache.transform.position - ultimaCamPosReducido).sqrMagnitude > 0.0004f)
                {
                    ultimaCamPosReducido = camCache.transform.position;
                    for (int i = 0; i < vaporesFreidor.Length; i++)
                    {
                        Transform v = vaporesFreidor[i];
                        if (!v) continue;
                        float u = Mathf.Repeat(i / (float)vaporesFreidor.Length, 1f);
                        OrientarACamara(v, camCache, (i * 37f + u * 35f) % 360f);
                    }
                }
                return;
            }

            reducidoCongelado = false;
            float t = Time.time;

            AnimarVaporFreidor(t, camCache);
            AnimarVaporHielo(t, camCache);

            for (int i = 0; i < delantalesColgados.Length; i++)
            {
                Transform d = delantalesColgados[i];
                if (!d) continue;
                float osc = Mathf.Sin(t * (1.2f + (i % 3) * 0.25f) + i * 1.9f) * 3.8f;
                d.localRotation = rotBaseDelantales[i] * Quaternion.Euler(osc, 0f, osc * 0.45f);
            }

            for (int i = 0; i < brillosAgua.Length; i++)
            {
                Transform b = brillosAgua[i];
                if (!b) continue;
                float pulso = 1f + Mathf.Sin(t * (1.5f + (i % 4) * 0.22f) + i * 1.4f) * 0.035f;
                Vector3 baseEsc = escalaBaseBrillos[i];
                b.localScale = new Vector3(baseEsc.x * pulso, baseEsc.y, baseEsc.z * (2f - pulso));
            }
        }

        void AnimarVaporFreidor(float t, Camera cam)
        {
            int n = vaporesFreidor.Length;
            if (n == 0) return;

            // Columna única de humo oscuro transparente: fina abajo sobre la sartén (0,28 m),
            // rodea limpiamente el borde del cartel y se ensancha arriba hasta y ≈ 4,65 m (AABB < 0,86 m).
            for (int i = 0; i < n; i++)
            {
                Transform v = vaporesFreidor[i];
                if (!v) continue;
                float u = Mathf.Repeat(t * 0.24f + i / (float)n, 1f);
                float abanicoZ = ((i % 5) - 2) * 0.25f * Mathf.Pow(u, 1.05f);
                Vector3 pos = origenFreidorLocal;
                pos.y += u * 3.22f;
                pos.x += -u * 0.22f + Mathf.Sin(u * 3.8f + i * 1.3f) * (0.04f + 0.12f * u);
                pos.z += Mathf.Sin(u * Mathf.PI * 0.80f) * 1.02f + abanicoZ + Mathf.Cos(u * 3.0f + i * 1.7f) * 0.06f * u;
                v.localPosition = pos;

                float env = Mathf.Sin(Mathf.Lerp(0.10f, 0.92f, u) * Mathf.PI);
                float tam = Mathf.Lerp(0.28f, 0.60f, Mathf.Pow(u, 0.65f)) * Mathf.Lerp(0.84f, 1.0f, env);
                v.localScale = new Vector3(tam, tam * 0.94f, 1f);
                OrientarACamara(v, cam, (i * 37f + u * 35f) % 360f);
            }
        }

        void AnimarVaporHielo(float t, Camera cam)
        {
            for (int i = 0; i < vaporesHielo.Length; i++)
                if (vaporesHielo[i]) ColocarVeloHielo(vaporesHielo[i], i, vaporesHielo.Length, t, origenHieloLocal);
        }

        /// <summary>
        /// Velo frío: columnas solapadas en dos fases, para que se fundan en una cortina continua.
        /// Cinco novenos caen ante la madera oscura; el resto se arrastra por el suelo. Lo usan el constructor y la animación.
        /// </summary>
        public static void ColocarVeloHielo(Transform v, int i, int n, float t, Vector3 origen)
        {
            int mitad = Mathf.Max(1, n * 5 / 9);
            bool cae = i < mitad;
            int k = cae ? i : i - mitad;
            int columnas = Mathf.Max(1, (cae ? mitad : n - mitad) / 2);
            int col = k % columnas;
            float fase = k / columnas * 0.5f + Mathf.Repeat(col * 0.37f, 0.5f);
            float u = Mathf.Repeat(t * (cae ? 0.16f : 0.12f) + fase, 1f);
            float env = Mathf.Sin(u * Mathf.PI);
            float ancho = columnas > 1 ? col / (float)(columnas - 1) - 0.5f : 0f;
            Vector3 pos = origen;
            if (cae)
            {
                pos.x -= 0.08f + u * 0.20f + col * 0.012f;
                pos.y += -0.22f - u * 0.52f;
                pos.z += ancho * 1.36f + Mathf.Sin(u * 2.4f + col * 1.5f) * 0.04f;
                v.localScale = new Vector3(0.86f, Mathf.Lerp(0.34f, 0.86f, Mathf.Sqrt(env)), 1f);
                v.localRotation = Quaternion.Euler(6f, 90f, 0f);
            }
            else
            {
                pos.x -= 0.28f + u * 0.66f;
                pos.y -= 0.73f + u * 0.05f + col * 0.004f;
                pos.z += ancho * 1.30f + Mathf.Sin(u * 2.0f + col * 1.7f) * 0.06f;
                v.localScale = new Vector3(0.86f, Mathf.Lerp(0.34f, 0.80f, Mathf.Sqrt(env)), 1f);
                v.localRotation = Quaternion.Euler(86f, 90f, 0f);
            }
            v.localPosition = pos;
        }

        static void OrientarACamara(Transform t, Camera cam, float giroZ)
        {
            if (!cam) return;
            Vector3 haciaCam = cam.transform.position - t.position;
            if (haciaCam.sqrMagnitude > 0.001f)
                t.rotation = Quaternion.LookRotation(-haciaCam.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, giroZ);
        }
    }
}
