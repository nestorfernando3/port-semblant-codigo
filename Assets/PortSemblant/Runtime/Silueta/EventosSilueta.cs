using System;
using System.Collections.Generic;

namespace PortSemblant.Silueta
{
    /// <summary>
    /// Bus estático de eventos y registro de instancias activas de la Silueta.
    /// Permite que el equipo de sonido escuche todos los barrios (2 a 5) sin acoplar escenas ni modificar archivos ajenos.
    /// </summary>
    public static class EventosSilueta
    {
        static readonly List<ControladorSilueta> activas = new();

        public static IReadOnlyList<ControladorSilueta> Activas => activas;

        /// <summary>Se dispara cada vez que cualquier Silueta emite un gesto o paso sonoro en los barrios 2 a 5.</summary>
        public static event Action<EventoSonidoSilueta> AlEmitirSonido;

        /// <summary>Se dispara al activarse una Silueta en un barrio permitido (2 a 5).</summary>
        public static event Action<ControladorSilueta, ModoSilueta> AlActivarSilueta;

        /// <summary>Se dispara al desactivarse o retirarse una Silueta.</summary>
        public static event Action<ControladorSilueta, ModoSilueta> AlDesactivarSilueta;

        internal static void RegistrarActiva(ControladorSilueta instancia)
        {
            if (instancia && !activas.Contains(instancia))
                activas.Add(instancia);
        }

        internal static void QuitarActiva(ControladorSilueta instancia)
        {
            if (instancia)
                activas.Remove(instancia);
        }

        internal static void NotificarSonido(EventoSonidoSilueta evento) => AlEmitirSonido?.Invoke(evento);

        internal static void NotificarActivacion(ControladorSilueta instancia, ModoSilueta modo) =>
            AlActivarSilueta?.Invoke(instancia, modo);

        internal static void NotificarDesactivacion(ControladorSilueta instancia, ModoSilueta modo) =>
            AlDesactivarSilueta?.Invoke(instancia, modo);

        /// <summary>Limpia entradas destruidas sin alterar suscriptores válidos.</summary>
        public static void DepurarActivas()
        {
            for (int i = activas.Count - 1; i >= 0; i--)
                if (!activas[i]) activas.RemoveAt(i);
        }
    }
}
