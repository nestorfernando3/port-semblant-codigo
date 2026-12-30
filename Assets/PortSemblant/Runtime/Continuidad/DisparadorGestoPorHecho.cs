using PortSemblant.Juego;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Continuidad
{
    /// <summary>
    /// Hecho real que provoca el gesto del nudo en un habitante quieto (nunca un reloj fijo).
    /// </summary>
    public enum HechoGestoCesta
    {
        Ninguno = 0,
        FiguraLlegaCerca = 1,
        VuelveElColor = 2,
    }

    /// <summary>
    /// Disparador liviano para habitantes quietos con la cesta remendada (barrios 2 a 5):
    /// el gesto nace únicamente de un hecho real (la figura llega cerca por primera vez o vuelve el color),
    /// sin reloj periódico, con enfriamiento largo y sin competir jamás con charlas, ventas ni gestos propios.
    /// </summary>
    [DefaultExecutionOrder(35)]
    public sealed class DisparadorGestoPorHecho : MonoBehaviour
    {
        [SerializeField] GestoDelNudo gesto;
        [SerializeField] float radioCercania = 6.2f;
        [SerializeField] float radioAlejamiento = 14.0f;
        [SerializeField] float enfriamientoLargo = 45.0f;
        [SerializeField] float radioColorBarrio = 32.0f;
        [SerializeField] bool liberarHabitanteAmbienteSinSigno;

        Transform figura;
        bool figuraBuscada;
        bool inicializado;
        ZonaDeColor[] zonasCercanas;
        bool zonasCacheadas;

        bool yaDisparoPorLlegada;
        bool yaDisparoPorColor;
        bool estabaEnColor;
        float tiempoDesdeLlegada = 999f;
        float tiempoDesdeColor = 999f;
        float tiempoDesdeCualquierDisparo = 999f;
        float relojSondeoColor;

        HechoGestoCesta ultimoHecho = HechoGestoCesta.Ninguno;
        int disparosPorLlegada;
        int disparosPorColor;
        double ultimoCosteMs;

        public GestoDelNudo Gesto => gesto;
        public float RadioCercania => radioCercania;
        public float EnfriamientoLargo => enfriamientoLargo;
        public HechoGestoCesta UltimoHecho => ultimoHecho;
        public int DisparosPorLlegada => disparosPorLlegada;
        public int DisparosPorColor => disparosPorColor;
        public int TotalDisparos => disparosPorLlegada + disparosPorColor;
        public double UltimoCosteMs => ultimoCosteMs;

        public void Configurar(
            GestoDelNudo gestoNudo,
            float radio = 6.2f,
            float enfriamientoSegundos = 45.0f,
            bool liberarAmbienteSinSigno = false,
            float radioColor = 32.0f)
        {
            gesto = gestoNudo;
            radioCercania = Mathf.Clamp(radio, 2.5f, 12f);
            radioAlejamiento = Mathf.Max(radioCercania + 6f, 14f);
            enfriamientoLargo = Mathf.Max(15f, enfriamientoSegundos);
            radioColorBarrio = Mathf.Max(8f, radioColor);
            liberarHabitanteAmbienteSinSigno = liberarAmbienteSinSigno;
        }

        /// <summary>Permite inyectar una figura explícita desde pruebas deterministas.</summary>
        public void FijarFigura(Transform nuevaFigura)
        {
            figura = nuevaFigura;
            figuraBuscada = nuevaFigura != null;
        }

        /// <summary>Reinicia contadores de hechos sin añadir ningún temporizador.</summary>
        public void ReiniciarHechos()
        {
            yaDisparoPorLlegada = false;
            yaDisparoPorColor = false;
            estabaEnColor = DetectarColorCercano();
            tiempoDesdeLlegada = enfriamientoLargo;
            tiempoDesdeColor = enfriamientoLargo;
            tiempoDesdeCualquierDisparo = enfriamientoLargo;
            ultimoHecho = HechoGestoCesta.Ninguno;
            disparosPorLlegada = 0;
            disparosPorColor = 0;
        }

        void Start()
        {
            AsegurarInicializacion();
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Evaluar(Mathf.Min(Time.deltaTime, 0.1f));
            ultimoCosteMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        }

        /// <summary>Evalúa los dos hechos (llegada de la figura y vuelta del color) sin reloj periódico.</summary>
        public void Evaluar(float dt)
        {
            AsegurarInicializacion();
            if (!gesto || !gesto.Cesta) return;

            float paso = Mathf.Max(0f, dt);
            tiempoDesdeLlegada += paso;
            tiempoDesdeColor += paso;
            tiempoDesdeCualquierDisparo += paso;

            // Si está suspendido por otra acción (charla, venta, coreografía o pose cooptada), no compite.
            if (gesto.SuspendidoPorOtraAccion || gesto.EnGesto || gesto.CediendoPorSuspension)
                return;

            // 1. Hecho «vuelve el color»: flanco de subida real (sin color -> con color) cerca de esta persona.
            relojSondeoColor -= paso;
            if (relojSondeoColor <= 0f)
            {
                relojSondeoColor = 0.18f;
                bool colorAhora = DetectarColorCercano();
                if (!colorAhora)
                {
                    estabaEnColor = false;
                    if (tiempoDesdeColor >= enfriamientoLargo)
                        yaDisparoPorColor = false;
                }
                else if (!estabaEnColor && tiempoDesdeCualquierDisparo >= 3.5f)
                {
                    estabaEnColor = true;
                    if (!yaDisparoPorColor && tiempoDesdeColor >= enfriamientoLargo)
                    {
                        if (gesto.NotificarCogerCesta())
                        {
                            yaDisparoPorColor = true;
                            tiempoDesdeColor = 0f;
                            tiempoDesdeCualquierDisparo = 0f;
                            ultimoHecho = HechoGestoCesta.VuelveElColor;
                            disparosPorColor++;
                            return;
                        }
                    }
                }
            }

            // 2. Hecho «la figura llega cerca por primera vez»: un solo gesto al entrar en radio de cercanía.
            Transform fig = ResolverFigura();
            if (!fig) return;

            Vector3 delta = fig.position - gesto.RaizEsqueleto.position;
            delta.y = 0f;
            float distSq = delta.sqrMagnitude;

            if (yaDisparoPorLlegada)
            {
                if (distSq >= radioAlejamiento * radioAlejamiento && tiempoDesdeLlegada >= enfriamientoLargo)
                    yaDisparoPorLlegada = false;
                return;
            }

            if (distSq <= radioCercania * radioCercania
                && tiempoDesdeLlegada >= enfriamientoLargo
                && tiempoDesdeCualquierDisparo >= 3.5f)
            {
                if (gesto.NotificarCogerCesta())
                {
                    yaDisparoPorLlegada = true;
                    tiempoDesdeLlegada = 0f;
                    tiempoDesdeCualquierDisparo = 0f;
                    ultimoHecho = HechoGestoCesta.FiguraLlegaCerca;
                    disparosPorLlegada++;
                }
            }
        }

        void AsegurarInicializacion()
        {
            if (inicializado) return;
            inicializado = true;

            if (!gesto) gesto = GetComponent<GestoDelNudo>();
            if (liberarHabitanteAmbienteSinSigno)
                LiberarSiEsAmbienteSinSigno();

            estabaEnColor = DetectarColorCercano();
            tiempoDesdeLlegada = enfriamientoLargo;
            tiempoDesdeColor = enfriamientoLargo;
            tiempoDesdeCualquierDisparo = enfriamientoLargo;
        }

        void LiberarSiEsAmbienteSinSigno()
        {
            HabitanteEnEscena hab = GetComponentInParent<HabitanteEnEscena>();
            if (!hab || hab.EnGestoPropio) return;
            if (hab.GetComponentInParent<SignoEnEscena>() != null) return;

            // Comprueba que ningún SignoEnEscena de la escena controle a este habitante de ambiente.
            foreach (SignoEnEscena s in FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None))
            {
                if (!s) continue;
                if (s.GetComponentsInChildren<HabitanteEnEscena>(true) is HabitanteEnEscena[] hijos)
                {
                    for (int i = 0; i < hijos.Length; i++)
                        if (hijos[i] == hab) return;
                }
            }

            hab.AplicarEstado(true, inmediato: true);
        }

        bool DetectarColorCercano()
        {
            if (!gesto) return false;
            Vector3 posPecho = gesto.RaizEsqueleto.position + Vector3.up * 0.9f;
            if (SensorDeColor.Alcanzado(posPecho, out _))
                return true;

            if (ZonaDeColor.Activas <= 0 && ZonaDeColor.Fundidas <= 0)
                return false;

            if (!zonasCacheadas)
            {
                zonasCacheadas = true;
                float radio = Mathf.Max(radioColorBarrio, 32f);
                float r2 = radio * radio;
                ZonaDeColor[] todas = FindObjectsByType<ZonaDeColor>(FindObjectsSortMode.None);
                var lista = new System.Collections.Generic.List<ZonaDeColor>(4);
                for (int i = 0; i < todas.Length; i++)
                {
                    ZonaDeColor z = todas[i];
                    if (!z || z.SoloPanorama) continue;
                    if ((z.transform.position - posPecho).sqrMagnitude <= r2)
                        lista.Add(z);
                }
                zonasCercanas = lista.ToArray();
            }

            if (zonasCercanas == null) return false;
            for (int i = 0; i < zonasCercanas.Length; i++)
            {
                ZonaDeColor z = zonasCercanas[i];
                if (z && z.Activa)
                    return true;
            }
            return false;
        }

        Transform ResolverFigura()
        {
            if (figura) return figura;
            if (figuraBuscada) return null;
            figuraBuscada = true;
            FiguraEterea fig = FindAnyObjectByType<FiguraEterea>();
            if (fig) figura = fig.transform;
            return figura;
        }
    }
}
