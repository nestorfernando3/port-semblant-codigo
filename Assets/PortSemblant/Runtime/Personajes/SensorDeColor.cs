using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Consulta si una posición del mundo está alcanzada por alguna zona de color activa o seca (fundida),
    /// con respaldo sobre los globales de shader (_PSZonas y _PSZona) cuando no hay instancias registradas.
    /// </summary>
    public static class SensorDeColor
    {
        static readonly int IdZonas = Shader.PropertyToID("_PSZonas");
        static readonly int IdZona = Shader.PropertyToID("_PSZona");
        static readonly List<Vector4> cache = new(ZonaDeColor.Maximo);
        static int fotogramaGlobal = -1;
        static int limiteGlobal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar()
        {
            fotogramaGlobal = -1;
            limiteGlobal = 0;
            cache.Clear();
        }

        static int AsegurarCacheGlobal()
        {
            int frame = Time.frameCount;
            if (Application.isPlaying && fotogramaGlobal == frame)
                return limiteGlobal;

            fotogramaGlobal = frame;
            int total = Mathf.RoundToInt(Shader.GetGlobalFloat(IdZonas));
            if (total <= 0)
            {
                limiteGlobal = 0;
                return 0;
            }

            cache.Clear();
            Shader.GetGlobalVectorArray(IdZona, cache);
            limiteGlobal = Mathf.Min(total, cache.Count);
            return limiteGlobal;
        }

        /// <summary>Comprobación rápida sin distancia exacta cuando solo interesa saber si llegó el color.</summary>
        public static bool Alcanzado(Vector3 posicionMundo, float holgura = 0.25f)
        {
            if (ZonaDeColor.Activas > 0 || ZonaDeColor.Fundidas > 0)
                return ZonaDeColor.AlcanzaRapido(posicionMundo, holgura);

            int limite = AsegurarCacheGlobal();
            for (int i = 0; i < limite; i++)
            {
                Vector4 z = cache[i];
                if (z.w <= 0.001f) continue;
                float r = z.w + holgura;
                if (r < 0f) continue;
                float dx = posicionMundo.x - z.x;
                float dy = posicionMundo.y - z.y;
                float dz = posicionMundo.z - z.z;
                if (dx * dx + dy * dy + dz * dz <= r * r)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Devuelve cierto cuando la mancha de pintura de alguna zona activa o ya seca alcanza esta posición.
        /// </summary>
        public static bool Alcanzado(Vector3 posicionMundo, out float margenDentro, float holgura = 0.25f)
        {
            if (ZonaDeColor.Activas > 0 || ZonaDeColor.Fundidas > 0)
                return ZonaDeColor.Alcanza(posicionMundo, out margenDentro, holgura);

            margenDentro = -100f;
            int limite = AsegurarCacheGlobal();
            if (limite <= 0) return false;

            for (int i = 0; i < limite; i++)
            {
                Vector4 z = cache[i];
                if (z.w <= 0.001f) continue;
                float dx = posicionMundo.x - z.x;
                float dy = posicionMundo.y - z.y;
                float dz = posicionMundo.z - z.z;
                float dist = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                float dentro = z.w - dist + holgura;
                if (dentro > margenDentro) margenDentro = dentro;
            }
            return margenDentro >= 0f;
        }
    }
}
