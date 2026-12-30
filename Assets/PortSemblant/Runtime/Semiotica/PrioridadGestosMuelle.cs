using UnityEngine;

namespace PortSemblant.Semiotica
{
    public enum DestinoGestoMuelle
    {
        Ninguno = 0,
        CartelPrologo = 1,
        AguaMuelle = 2,
    }

    /// <summary>
    /// Resuelve por cercanía la prioridad entre el gesto del cartel del prólogo y el gesto
    /// de mojar el hilo en el agua cuando ambos comparten el tramo del embarcadero (z de -59 a -38)
    /// y la misma pulsación (E / Sur). Garantiza que una pulsación activa a lo sumo un gesto.
    /// </summary>
    public static class PrioridadGestosMuelle
    {
        static int ultimoFotogramaConsumido = -1;
        static DestinoGestoMuelle ultimoDestinoConsumido = DestinoGestoMuelle.Ninguno;

        /// <summary>
        /// Regla pura y determinista: elige el gesto disponible más cercano en el plano XZ.
        /// Si solo uno está disponible, gana ese. En empate exacto, favorece el cartel por ser puntual.
        /// </summary>
        public static DestinoGestoMuelle Resolver(
            bool cartelDisponible,
            float distanciaCartel,
            bool aguaDisponible,
            float distanciaAgua)
        {
            if (!cartelDisponible && !aguaDisponible) return DestinoGestoMuelle.Ninguno;
            if (cartelDisponible && !aguaDisponible) return DestinoGestoMuelle.CartelPrologo;
            if (!cartelDisponible) return DestinoGestoMuelle.AguaMuelle;

            bool cartelValida = !float.IsNaN(distanciaCartel) && !float.IsInfinity(distanciaCartel);
            bool aguaValida = !float.IsNaN(distanciaAgua) && !float.IsInfinity(distanciaAgua);
            if (!cartelValida && !aguaValida) return DestinoGestoMuelle.CartelPrologo;
            if (!cartelValida) return DestinoGestoMuelle.AguaMuelle;
            if (!aguaValida) return DestinoGestoMuelle.CartelPrologo;

            return distanciaCartel <= distanciaAgua
                ? DestinoGestoMuelle.CartelPrologo
                : DestinoGestoMuelle.AguaMuelle;
        }

        /// <summary>
        /// Si nadie consumió aún la pulsación en este fotograma y el candidato gana por cercanía,
        /// reserva el fotograma para ese único gesto.
        /// </summary>
        public static bool IntentarConsumirPulsacion(
            DestinoGestoMuelle candidato,
            int fotograma,
            bool cartelDisponible,
            float distanciaCartel,
            bool aguaDisponible,
            float distanciaAgua)
        {
            if (candidato == DestinoGestoMuelle.Ninguno) return false;
            if (ultimoFotogramaConsumido == fotograma) return false;

            DestinoGestoMuelle ganador = Resolver(cartelDisponible, distanciaCartel, aguaDisponible, distanciaAgua);
            if (ganador != candidato) return false;

            ultimoFotogramaConsumido = fotograma;
            ultimoDestinoConsumido = candidato;
            return true;
        }

        /// <summary>
        /// Marca el fotograma como consumido por un gesto ya activo (por ejemplo, al soltar en modo alternar)
        /// para evitar que la misma pulsación dispare el otro gesto en ese mismo fotograma.
        /// </summary>
        public static void RegistrarPulsacionConsumida(DestinoGestoMuelle destino, int fotograma)
        {
            ultimoFotogramaConsumido = fotograma;
            ultimoDestinoConsumido = destino;
        }

        public static bool PulsacionConsumidaEn(int fotograma) => ultimoFotogramaConsumido == fotograma;
        public static DestinoGestoMuelle UltimoDestinoConsumido => ultimoDestinoConsumido;

        public static void ReiniciarRegistroPulsacion()
        {
            ultimoFotogramaConsumido = -1;
            ultimoDestinoConsumido = DestinoGestoMuelle.Ninguno;
        }

        public static float DistanciaXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
