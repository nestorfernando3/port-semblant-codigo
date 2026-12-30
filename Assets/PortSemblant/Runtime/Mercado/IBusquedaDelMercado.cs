using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Interfaz común de las cinco búsquedas del Mercado de Hierro.
    /// Cada búsqueda encapsula su propio truco, sus señales visibles/audibles y su reinicio por semilla.
    /// </summary>
    public interface IBusquedaDelMercado
    {
        string IdBusqueda { get; }
        string IdDibujoPrincipal { get; }
        string ClaveRumor { get; }
        string ClavePistaClara { get; }

        /// <summary>Cierto cuando la búsqueda ya está abierta (cestas en acto 1; las cuatro restantes al terminarlo).</summary>
        bool Activa { get; set; }

        /// <summary>Cierto cuando el jugador ya sacó el dibujo (o ambos en los toldos).</summary>
        bool Encontrada { get; }

        /// <summary>Índice elegido por la semilla actual (para comprobar variación entre semillas).</summary>
        int IndiceGanador { get; }

        /// <summary>Posición del escondite activo (para temblor del hilo < 5 m y mirada de pista a los 45 s).</summary>
        Vector3 PosicionDelEscondite { get; }

        /// <summary>Transform estable para el aro de ayuda a los 100 s.</summary>
        Transform PuntoDeAyuda { get; }

        float DistanciaA(Vector3 posicion);
        bool EstaCerca(Vector3 posicion, float radio = 9.5f);

        void ReiniciarConSemilla(int semilla);
        void MarcarYaResueltaPorProgreso();
        void Actualizar(float dt, Transform figura, Camera camara, IReadOnlyList<CompradorDelMercado> gente);
    }
}
