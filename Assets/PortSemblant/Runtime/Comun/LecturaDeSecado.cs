using System;
using PortSemblant.Semiotica;
using PortSemblant.Juego;

namespace PortSemblant.Comun
{
    /// <summary>
    /// Uso elegido para el signo clave de secado (<c>seco</c>) en el Mercado de Hierro (<c>mundo-1</c>).
    /// <see cref="Ninguno"/> representa ausencia de decisión guardada, dibujo ambiguo o identificador desconocido.
    /// </summary>
    public enum UsoDeSecado
    {
        Ninguno = 0,
        QuienSeca = 1,
        QuienPesca = 2,
    }

    /// <summary>Traduce el dibujo que se ensaya y el uso que persiste entre barrios.</summary>
    public static class LecturaDeSecado
    {
        public const string IdMundoMercado = "mundo-1";
        public const string IdSignoSecado = "seco";
        public const string IdPersonaQuienSeca = "quien-seca";
        public const string IdPersonaQuienPesca = "quien-pesca";
        public const string IdDibujoPescadoTendido = "pescado-tendido";
        public const string IdDibujoPezSalto = "pez-salto";

        /// <summary>
        /// Traduce un <c>idPersona</c> canónico del signo <c>seco</c> (<c>quien-seca</c> o <c>quien-pesca</c>).
        /// Cualquier otro identificador, cadena vacía o valor nulo devuelve <see cref="UsoDeSecado.Ninguno"/>.
        /// </summary>
        public static UsoDeSecado DesdePersona(string idPersona) => idPersona switch
        {
            IdPersonaQuienSeca => UsoDeSecado.QuienSeca,
            IdPersonaQuienPesca => UsoDeSecado.QuienPesca,
            _ => UsoDeSecado.Ninguno,
        };

        /// <summary>
        /// Traduce un dibujo de anticipación del puesto de secado (<c>pescado-tendido</c> o <c>pez-salto</c>).
        /// El dibujo ambiguo (<c>pez</c>), otros dibujos y valores desconocidos devuelven <see cref="UsoDeSecado.Ninguno"/>.
        /// </summary>
        public static UsoDeSecado DesdeDibujo(string idDibujo) => idDibujo switch
        {
            IdDibujoPescadoTendido => UsoDeSecado.QuienSeca,
            IdDibujoPezSalto => UsoDeSecado.QuienPesca,
            _ => UsoDeSecado.Ninguno,
        };

        public static UsoDeSecado DesdePartida(DatosDeProgreso partida) =>
            DesdePersona(UsoVigente.Leer(partida, IdMundoMercado, IdSignoSecado).IdPersona);
    }
}
