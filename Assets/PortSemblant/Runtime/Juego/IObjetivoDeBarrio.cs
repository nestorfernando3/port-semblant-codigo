using System;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Lo que un barrio le cuenta a la tarjeta de objetivo: qué se quiere conseguir, cuánto falta y qué conviene hacer ahora.
    /// Cada juego lo implementa y la interfaz solo lo lee, sin conocer sus reglas.
    /// </summary>
    public interface IObjetivoDeBarrio
    {
        string IdMundo { get; }

        /// <summary>Clave del texto con lo que se quiere conseguir en el barrio.</summary>
        string ClaveObjetivo { get; }

        /// <summary>Clave de la ayuda inmediata, o vacía cuando no hace falta decir nada.</summary>
        string ClaveAhora { get; }

        int Hechos { get; }
        int Total { get; }
        bool Terminado { get; }

        /// <summary>Lugar que la ayuda inmediata señala, o nulo si no señala ninguno.</summary>
        Transform LugarSenalado { get; }

        event Action AlCambiar;
    }
}
