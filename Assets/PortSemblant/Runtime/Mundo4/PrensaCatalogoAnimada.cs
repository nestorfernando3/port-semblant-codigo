using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Mueve de forma autónoma y mecánica la prensa de Le Catalogue en la oficina vacía:
    /// imprime sin parar hojas del primer cuadro del jugador que bajan por la rampa y caen en un montón.
    /// Con movimiento reducido avanza por pasos discretos y cada hoja caída aparece con un fundido.
    /// </summary>
    public sealed class PrensaCatalogoAnimada : MonoBehaviour
    {
        [SerializeField] Transform rodilloSuperior;
        [SerializeField] Transform rodilloInferior;
        [SerializeField] Transform volante;
        [SerializeField] Transform[] placasEnRampa;
        [SerializeField] Vector3 inicioRampaLocal = new(0f, 1.08f, -0.28f);
        [SerializeField] Vector3 finRampaLocal = new(0f, 0.72f, -1.12f);
        [SerializeField] Vector3 destinoMontonLocal = new(0f, 0.64f, -1.36f);
        [SerializeField] float gradosPorSegundo = 68f;
        [SerializeField] float ciclosPorSegundo = 0.28f;
        [SerializeField] float periodoPasoReducido = 2.2f;
        [SerializeField] float duracionFundidoReducido = 0.65f;
        [SerializeField] CuadroDelJugadorEnVenta visorCuadro;

        Renderer[] renderersHojas;
        float tiempoSimulado;
        float temporizadorPaso;
        float progresoFundido = 1f;
        int pasoActual;
        bool estabaEnReducido;

        public bool Activa => enabled && rodilloSuperior != null;
        public int PasoActual => pasoActual;
        public float OpacidadHojaCaida => progresoFundido;
        public bool ModoReducidoActivo => OpcionesDelJuego.ReducirMovimiento;
        public int CantidadHojasEnRampa => placasEnRampa != null ? placasEnRampa.Length : 0;
        public Transform RodilloSuperior => rodilloSuperior;
        public Transform[] HojasEnRampa => placasEnRampa;
        public float PeriodoPasoReducido => periodoPasoReducido;

        void Awake()
        {
            OrigenEstable.Fijar(gameObject);
            CachearRenderers();
        }

        public void Preparar(
            Transform sup, Transform inf, Transform vol,
            Transform[] placas, Vector3 inicioRampa, Vector3 finRampa)
        {
            rodilloSuperior = sup;
            rodilloInferior = inf;
            volante = vol;
            placasEnRampa = placas;
            inicioRampaLocal = inicioRampa;
            finRampaLocal = finRampa;
            destinoMontonLocal = new Vector3(finRampa.x, finRampa.y - 0.08f, finRampa.z - 0.24f);
            CachearRenderers();
            ActualizarHojasContinuo(0f);
        }

        public void PrepararConMonton(
            Transform sup, Transform inf, Transform vol,
            Transform[] hojas, Vector3 inicioRampa, Vector3 finRampa, Vector3 destinoMonton,
            CuadroDelJugadorEnVenta visor)
        {
            rodilloSuperior = sup;
            rodilloInferior = inf;
            volante = vol;
            placasEnRampa = hojas;
            inicioRampaLocal = inicioRampa;
            finRampaLocal = finRampa;
            destinoMontonLocal = destinoMonton;
            visorCuadro = visor;
            CachearRenderers();
            ActualizarHojasContinuo(0f);
        }

        bool fundidoReducidoAplicado;
        bool visorCuadroBuscado;

        /// <summary>Avanza el ciclo de la prensa de forma determinista para pruebas y capturas.</summary>
        public void AvanzarTiempo(float dt)
        {
            dt = Mathf.Max(0f, dt);
            bool reducido = OpcionesDelJuego.ReducirMovimiento;

            if (reducido)
            {
                if (!estabaEnReducido)
                {
                    estabaEnReducido = true;
                    temporizadorPaso = 0f;
                    progresoFundido = 0f;
                    fundidoReducidoAplicado = false;
                    ColocarHojasEnPasoReducido();
                }

                temporizadorPaso += dt;
                bool avanzoPaso = false;
                if (temporizadorPaso >= periodoPasoReducido)
                {
                    temporizadorPaso -= periodoPasoReducido;
                    pasoActual++;
                    progresoFundido = 0f;
                    fundidoReducidoAplicado = false;
                    avanzoPaso = true;
                    if (rodilloSuperior) rodilloSuperior.Rotate(30f, 0f, 0f, Space.Self);
                    if (rodilloInferior) rodilloInferior.Rotate(-34f, 0f, 0f, Space.Self);
                    if (volante) volante.Rotate(24f, 0f, 0f, Space.Self);
                    ColocarHojasEnPasoReducido();
                }

                if (!fundidoReducidoAplicado || progresoFundido < 1f)
                {
                    float dtFundido = avanzoPaso ? Mathf.Min(dt, temporizadorPaso) : dt;
                    progresoFundido = Mathf.MoveTowards(progresoFundido, 1f, dtFundido / Mathf.Max(0.05f, duracionFundidoReducido));
                    AplicarFundidoHojaCaida(progresoFundido);
                    if (progresoFundido >= 1f)
                        fundidoReducidoAplicado = true;
                }
                return;
            }

            if (estabaEnReducido)
            {
                estabaEnReducido = false;
                progresoFundido = 1f;
                RestaurarOpacidadHojas();
            }

            tiempoSimulado += dt;
            float giro = gradosPorSegundo * dt;
            if (rodilloSuperior) rodilloSuperior.Rotate(giro, 0f, 0f, Space.Self);
            if (rodilloInferior) rodilloInferior.Rotate(-giro * 1.15f, 0f, 0f, Space.Self);
            if (volante) volante.Rotate(giro * 0.85f, 0f, 0f, Space.Self);

            ActualizarHojasContinuo(tiempoSimulado * ciclosPorSegundo);
        }

        void Update()
        {
            AvanzarTiempo(Time.deltaTime);
        }

        void ActualizarHojasContinuo(float fase)
        {
            if (placasEnRampa == null || placasEnRampa.Length == 0) return;
            CachearRenderers();
            int n = placasEnRampa.Length;
            for (int i = 0; i < n; i++)
            {
                Transform h = placasEnRampa[i];
                if (!h) continue;
                float u = Mathf.Repeat(fase + (float)i / n, 1f);
                float vaivenX = Mathf.Sin((u + i * 0.37f) * Mathf.PI * 2f) * 0.045f;

                if (u < 0.68f)
                {
                    float t = u / 0.68f;
                    h.localPosition = Vector3.Lerp(inicioRampaLocal, finRampaLocal, t) + new Vector3(vaivenX * 0.35f, 0.015f, 0f);
                    h.localRotation = Quaternion.Euler(68f, 0f, Mathf.Sin(t * Mathf.PI) * 2.5f);
                    AplicarVisualHoja(i, new Vector4(0.18f * t, 0.50f, 0.16f, 1f), 1f);
                }
                else
                {
                    // Cae suavemente desde el labio de la rampa hasta posarse en el montón del cajón.
                    float t = (u - 0.68f) / 0.32f;
                    float arcoY = Mathf.Sin(t * Mathf.PI) * 0.11f;
                    Vector3 pos = Vector3.Lerp(finRampaLocal, destinoMontonLocal, Mathf.SmoothStep(0f, 1f, t));
                    pos.y += arcoY;
                    pos.x += vaivenX;
                    h.localPosition = pos;
                    float rotX = Mathf.Lerp(68f, 90f, Mathf.SmoothStep(0f, 1f, t));
                    float rotY = Mathf.Lerp(0f, (i - 1) * 9f, t);
                    h.localRotation = Quaternion.Euler(rotX, rotY, 0f);
                    float curl = Mathf.Sin(t * Mathf.PI) * 0.42f;
                    AplicarVisualHoja(i, new Vector4(curl, 0.52f, 0.22f, (i % 2 == 0) ? 1f : -1f), 1f);
                }
            }
        }

        void ColocarHojasEnPasoReducido()
        {
            if (placasEnRampa == null || placasEnRampa.Length == 0) return;
            CachearRenderers();
            int n = placasEnRampa.Length;
            for (int i = 0; i < n; i++)
            {
                Transform h = placasEnRampa[i];
                if (!h) continue;
                int rol = (i + pasoActual) % n;
                if (rol == n - 1)
                {
                    // Hoja recién caída sobre el montón: aparece en su sitio con un fundido, sin vuelo.
                    float desfaseYaw = ((pasoActual * 13) % 19) - 9f;
                    h.localPosition = destinoMontonLocal + new Vector3(0f, 0.014f, 0f);
                    h.localRotation = Quaternion.Euler(90f, desfaseYaw, 0f);
                    AplicarVisualHoja(i, new Vector4(0.08f, 0.50f, 0.12f, 1f), progresoFundido);
                }
                else
                {
                    float t = (rol + 0.5f) / Mathf.Max(1, n - 1);
                    h.localPosition = Vector3.Lerp(inicioRampaLocal, finRampaLocal, t * 0.72f);
                    h.localRotation = Quaternion.Euler(68f, 0f, 0f);
                    AplicarVisualHoja(i, Vector4.zero, 1f);
                }
            }
        }

        void AplicarFundidoHojaCaida(float opacidad)
        {
            if (placasEnRampa == null || placasEnRampa.Length == 0) return;
            int n = placasEnRampa.Length;
            for (int i = 0; i < n; i++)
            {
                int rol = (i + pasoActual) % n;
                if (rol == n - 1)
                    AplicarVisualHoja(i, new Vector4(0.08f, 0.50f, 0.12f, 1f), opacidad);
            }
        }

        void RestaurarOpacidadHojas()
        {
            if (placasEnRampa == null) return;
            for (int i = 0; i < placasEnRampa.Length; i++)
                AplicarVisualHoja(i, Vector4.zero, 1f);
        }

        void AplicarVisualHoja(int indice, Vector4 doblez, float opacidad)
        {
            if (renderersHojas == null || indice < 0 || indice >= renderersHojas.Length) return;
            Renderer r = renderersHojas[indice];
            if (!r) return;
            if (!visorCuadro && !visorCuadroBuscado)
            {
                visorCuadroBuscado = true;
                visorCuadro = FindAnyObjectByType<CuadroDelJugadorEnVenta>();
            }
            if (visorCuadro)
                visorCuadro.FijarDoblezYOpacidad(r, doblez, opacidad);
        }

        void CachearRenderers()
        {
            if (placasEnRampa == null) { renderersHojas = null; return; }
            if (renderersHojas != null && renderersHojas.Length == placasEnRampa.Length) return;
            renderersHojas = new Renderer[placasEnRampa.Length];
            for (int i = 0; i < placasEnRampa.Length; i++)
                renderersHojas[i] = placasEnRampa[i] ? placasEnRampa[i].GetComponentInChildren<Renderer>(true) : null;
        }
    }
}
