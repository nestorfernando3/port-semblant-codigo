using System;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Efectos breves del Mercado de Hierro: los 5 originales del juego, los 8 propios de cada familia tirable
    /// y los sonidos de búsquedas y sorpresas. Todos son WAV mono a 48 kHz generados por código.
    /// </summary>
    [Serializable]
    public sealed class BancoSonidoMercado
    {
        public AudioClip atrapar;
        public AudioClip colgar;
        public AudioClip arrugar;
        public AudioClip contenta;
        public AudioClip hojas;

        public AudioClip tirarLona;
        public AudioClip tirarTapa;
        public AudioClip tirarCesta;
        public AudioClip tirarCajas;
        public AudioClip tirarCuerda;
        public AudioClip tirarToldo;
        public AudioClip tirarGaviota;
        public AudioClip tirarBarril;

        public AudioClip sartenSuena;
        public AudioClip sartenMuda;
        public AudioClip gaviotaPapel;
        public AudioClip frio;

        public AudioClip sorpresaChapoteo;
        public AudioClip sorpresaGato;
        public AudioClip sorpresaBostezo;
        public AudioClip sorpresaRodar;

        public AudioClip ClipDeFamilia(FamiliaTirable familia) => familia switch
        {
            FamiliaTirable.Lona => tirarLona,
            FamiliaTirable.TapaDeBalde => tirarTapa,
            FamiliaTirable.Cesta => tirarCesta,
            FamiliaTirable.PilaDeCajas => tirarCajas,
            FamiliaTirable.CuerdaColgada => tirarCuerda,
            FamiliaTirable.Toldo => tirarToldo,
            FamiliaTirable.Gaviota => tirarGaviota,
            FamiliaTirable.Barril => tirarBarril,
            _ => atrapar,
        };

        public AudioClip ClipDeSorpresa(TipoSorpresaMercado tipo) => tipo switch
        {
            TipoSorpresaMercado.NaranjasRodando => sorpresaRodar,
            TipoSorpresaMercado.GatoCorriendo => sorpresaGato,
            TipoSorpresaMercado.DurmienteBosteza => sorpresaBostezo,
            TipoSorpresaMercado.TorreCajasCae => tirarCajas,
            TipoSorpresaMercado.PezSalta => sorpresaChapoteo,
            TipoSorpresaMercado.CangrejoLateral => tirarCesta,
            TipoSorpresaMercado.ZapatoViejo => sorpresaRodar,
            TipoSorpresaMercado.BotellaRodando => sorpresaRodar,
            TipoSorpresaMercado.PajarosAlVuelo => tirarGaviota,
            TipoSorpresaMercado.OllaRodando => sartenSuena,
            TipoSorpresaMercado.ChorroBarril => sorpresaChapoteo,
            TipoSorpresaMercado.NubeDeSal => tirarLona,
            _ => null,
        };
    }
}
