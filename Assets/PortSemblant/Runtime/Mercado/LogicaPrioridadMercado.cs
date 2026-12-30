using System;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Ajuste contextual de prioridad para cosas tirables del Mercado:
    /// da preferencia a la familia del misterio pendiente sin delatar cuál objeto es el bueno,
    /// y retrasa el decorado en el último puesto sin ocultar ni anular ninguna interacción.
    /// </summary>
    public static class LogicaPrioridadMercado
    {
        public const float BonificacionPendiente = -1.1f;
        public const float BonificacionUltimoPuesto = -1.6f;
        public const float PenalizacionDecoradoUltimoPuesto = 0.6f;

        /// <summary>
        /// Devuelve el desplazamiento que se suma al puntaje del tirable (menor puntaje gana).
        /// </summary>
        public static float Ajuste(
            string idBusquedaPendiente,
            FamiliaTirable familia,
            string idTirable,
            bool ultimoPuesto)
        {
            if (string.IsNullOrEmpty(idBusquedaPendiente))
                return 0f;

            if (EsDeBusquedaPendiente(idBusquedaPendiente, familia, idTirable))
                return ultimoPuesto ? BonificacionUltimoPuesto : BonificacionPendiente;

            if (ultimoPuesto && EsDecorado(familia, idTirable))
                return PenalizacionDecoradoUltimoPuesto;

            return 0f;
        }

        const float MiradaAlDecorado = 0.95f;
        const float MiradaAlPendiente = 0.98f;

        /// <summary>
        /// La preferencia desempata entre cosas que se miran a la vez. Si la figura mira de frente un objeto
        /// y el misterio pendiente queda a un lado, manda la mirada: nadie sacude un toldo al ir a volcar una cesta.
        /// </summary>
        public static bool MandaLaMirada(bool miraOtraCosaDeFrente, float alineacionDelPreferido, float ajusteDelPreferido) =>
            miraOtraCosaDeFrente && ajusteDelPreferido < 0f && alineacionDelPreferido < MiradaAlPendiente;

        /// <summary>Cierto si es algo ajeno al misterio pendiente y la figura lo tiene justo delante.</summary>
        public static bool EsAjenoYDeFrente(float alineacion, float ajuste) =>
            ajuste >= 0f && alineacion >= MiradaAlDecorado;

        public static bool EsDeBusquedaPendiente(
            string idBusquedaPendiente,
            FamiliaTirable familia,
            string idTirable)
        {
            if (string.IsNullOrEmpty(idBusquedaPendiente))
                return false;

            switch (idBusquedaPendiente)
            {
                case "sarten":
                    return familia == FamiliaTirable.CuerdaColgada && EsTirableDeSarten(idTirable);
                case "hielo":
                    return familia == FamiliaTirable.Lona;
                case "pescado-en-agua":
                    return familia == FamiliaTirable.TapaDeBalde;
                case "toldos-seco":
                    return familia == FamiliaTirable.Toldo;
                case "gaviota":
                    return familia == FamiliaTirable.Gaviota;
                default:
                    return false;
            }
        }

        public static bool EsDecorado(FamiliaTirable familia, string idTirable)
        {
            switch (familia)
            {
                case FamiliaTirable.PilaDeCajas:
                    return !EsPizarraDePuesto(idTirable);
                case FamiliaTirable.Barril:
                case FamiliaTirable.Cesta:
                    return true;
                case FamiliaTirable.CuerdaColgada:
                    return EsCuerdaDeTrapos(idTirable);
                default:
                    return false;
            }
        }

        static bool EsTirableDeSarten(string idTirable)
        {
            if (string.IsNullOrEmpty(idTirable))
                return false;

            return idTirable.StartsWith("sarten_", StringComparison.Ordinal) ||
                   idTirable.StartsWith("cuerda_sartenes_", StringComparison.Ordinal);
        }

        static bool EsCuerdaDeTrapos(string idTirable)
        {
            if (string.IsNullOrEmpty(idTirable))
                return false;

            return idTirable.StartsWith("cuerda_trapos_", StringComparison.Ordinal) ||
                   (idTirable.StartsWith("rec_", StringComparison.Ordinal) &&
                    idTirable.EndsWith("_cuerda", StringComparison.Ordinal));
        }

        static bool EsPizarraDePuesto(string idTirable) =>
            !string.IsNullOrEmpty(idTirable) &&
            idTirable.StartsWith("pizarra_", StringComparison.Ordinal);
    }
}
