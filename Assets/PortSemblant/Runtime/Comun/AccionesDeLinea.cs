using System;
using PortSemblant.Juego;

namespace PortSemblant.Comun
{
    /// <summary>
    /// Acción que la línea de tinta aprende en cada barrio de Port-Semblant con el mismo botón.
    /// Cada barrio suma una acción y conserva todas las anteriores.
    /// </summary>
    public enum AccionDeLinea
    {
        Ninguna = 0,
        Tirar = 1,
        Beber = 2,
        Enmarcar = 3,
        Invitar = 4,
        Soltar = 5,
    }

    /// <summary>Conjunto acumulativo de acciones aprendidas por la línea de tinta.</summary>
    [Flags]
    public enum CapacidadesDeLinea
    {
        Ninguna = 0,
        Tirar = 1 << 0,
        Beber = 1 << 1,
        Enmarcar = 1 << 2,
        Invitar = 1 << 3,
        Soltar = 1 << 4,
        Todas = Tirar | Beber | Enmarcar | Invitar | Soltar,
    }

    /// <summary>
    /// Fotograma de entrada del botón de la línea de tinta entregado al juego de barrio activo.
    /// Reúne el botón principal (mantener o alternar), el botón secundario de soltar y la cancelación.
    /// </summary>
    public readonly struct SolicitudAccionDeLinea
    {
        public readonly AccionDeLinea AccionSugerida;
        public readonly CapacidadesDeLinea Capacidades;
        public readonly bool Pulso;
        public readonly bool Solto;
        public readonly bool SostenidaActiva;
        public readonly bool InicioSostenida;
        public readonly bool FinSostenida;
        public readonly bool PulsoSecundario;
        public readonly bool PulsoCancelar;
        public readonly bool UsaMando;

        public SolicitudAccionDeLinea(
            AccionDeLinea accionSugerida,
            CapacidadesDeLinea capacidades,
            bool pulso,
            bool solto,
            bool sostenidaActiva,
            bool inicioSostenida,
            bool finSostenida,
            bool pulsoSecundario,
            bool pulsoCancelar,
            bool usaMando)
        {
            AccionSugerida = accionSugerida;
            Capacidades = capacidades;
            Pulso = pulso;
            Solto = solto;
            SostenidaActiva = sostenidaActiva;
            InicioSostenida = inicioSostenida;
            FinSostenida = finSostenida;
            PulsoSecundario = pulsoSecundario;
            PulsoCancelar = pulsoCancelar;
            UsaMando = usaMando;
        }

        public bool TieneEvento => Pulso || Solto || InicioSostenida || FinSostenida || PulsoSecundario || PulsoCancelar;

        public bool PuedeUsar(AccionDeLinea accion) => AprendizajeDeLinea.EstaAprendida(Capacidades, accion);
    }

    /// <summary>
    /// Regla acumulativa del aprendizaje de la línea de tinta:
    /// Mercado (Tirar), Almacenes (Beber), El Pasaje (Enmarcar), Ciudad Alta (Invitar) y Barrio Viejo (Soltar).
    /// </summary>
    public static class AprendizajeDeLinea
    {
        public static int OrdenDeMundo(string idMundo) => idMundo switch
        {
            "mundo-1" => 1,
            "mundo-2" => 2,
            "mundo-3" => 3,
            "mundo-4" => 4,
            "mundo-5" => 5,
            "regreso" => 6,
            _ => 0,
        };

        public static AccionDeLinea AccionPropiaDeOrden(int ordenMundo) => ordenMundo switch
        {
            1 => AccionDeLinea.Tirar,
            2 => AccionDeLinea.Beber,
            3 => AccionDeLinea.Enmarcar,
            4 => AccionDeLinea.Invitar,
            5 => AccionDeLinea.Soltar,
            _ => AccionDeLinea.Ninguna,
        };

        public static AccionDeLinea AccionPropiaDeMundo(string idMundo) =>
            AccionPropiaDeOrden(OrdenDeMundo(idMundo));

        public static CapacidadesDeLinea BanderaDe(AccionDeLinea accion) => accion switch
        {
            AccionDeLinea.Tirar => CapacidadesDeLinea.Tirar,
            AccionDeLinea.Beber => CapacidadesDeLinea.Beber,
            AccionDeLinea.Enmarcar => CapacidadesDeLinea.Enmarcar,
            AccionDeLinea.Invitar => CapacidadesDeLinea.Invitar,
            AccionDeLinea.Soltar => CapacidadesDeLinea.Soltar,
            _ => CapacidadesDeLinea.Ninguna,
        };

        /// <summary>Devuelve todas las acciones aprendidas hasta el orden de mundo indicado (inclusive).</summary>
        public static CapacidadesDeLinea CapacidadesHastaOrden(int ordenMundo)
        {
            if (ordenMundo <= 0) return CapacidadesDeLinea.Ninguna;
            if (ordenMundo >= 5) return CapacidadesDeLinea.Todas;

            CapacidadesDeLinea caps = CapacidadesDeLinea.Ninguna;
            if (ordenMundo >= 1) caps |= CapacidadesDeLinea.Tirar;
            if (ordenMundo >= 2) caps |= CapacidadesDeLinea.Beber;
            if (ordenMundo >= 3) caps |= CapacidadesDeLinea.Enmarcar;
            if (ordenMundo >= 4) caps |= CapacidadesDeLinea.Invitar;
            return caps;
        }

        /// <summary>
        /// Calcula las capacidades vigentes para un mundo y el progreso de la partida.
        /// Nunca pierde acciones ya aprendidas al volver a un barrio anterior y siempre incluye
        /// las acciones hasta el barrio en curso.
        /// </summary>
        public static CapacidadesDeLinea CapacidadesParaMundo(string idMundo, DatosDeProgreso progreso = null)
        {
            int mayorOrden = OrdenDeMundo(idMundo);
            if (mayorOrden >= 5) return CapacidadesDeLinea.Todas;

            if (progreso != null)
            {
                mayorOrden = Math.Max(mayorOrden, OrdenDeMundo(progreso.mundoActual));
                if (mayorOrden >= 5) return CapacidadesDeLinea.Todas;

                if (progreso.mundosVisitados != null)
                {
                    for (int i = 0; i < progreso.mundosVisitados.Count; i++)
                    {
                        mayorOrden = Math.Max(mayorOrden, OrdenDeMundo(progreso.mundosVisitados[i]));
                        if (mayorOrden >= 5) return CapacidadesDeLinea.Todas;
                    }
                }

                if (progreso.mundosCompletados != null)
                {
                    for (int i = 0; i < progreso.mundosCompletados.Count; i++)
                    {
                        mayorOrden = Math.Max(mayorOrden, OrdenDeMundo(progreso.mundosCompletados[i]));
                        if (mayorOrden >= 5) return CapacidadesDeLinea.Todas;
                    }
                }

                if (progreso.signosRehechos != null)
                {
                    for (int i = 0; i < progreso.signosRehechos.Count; i++)
                    {
                        SignoGuardado s = progreso.signosRehechos[i];
                        if (s != null)
                        {
                            mayorOrden = Math.Max(mayorOrden, OrdenDeMundo(s.idMundo));
                            if (mayorOrden >= 5) return CapacidadesDeLinea.Todas;
                        }
                    }
                }
            }

            return CapacidadesHastaOrden(mayorOrden);
        }

        public static bool EstaAprendida(CapacidadesDeLinea capacidades, AccionDeLinea accion)
        {
            CapacidadesDeLinea bandera = BanderaDe(accion);
            return bandera != CapacidadesDeLinea.Ninguna && (capacidades & bandera) == bandera;
        }

        public static string ClaveVerboDeAccion(AccionDeLinea accion) => accion switch
        {
            AccionDeLinea.Tirar => "linea.accion.tirar",
            AccionDeLinea.Beber => "linea.accion.beber",
            AccionDeLinea.Enmarcar => "linea.accion.enmarcar",
            AccionDeLinea.Invitar => "linea.accion.invitar",
            AccionDeLinea.Soltar => "linea.accion.soltar",
            _ => string.Empty,
        };
    }
}
