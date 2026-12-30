using System;
using System.Collections.Generic;

namespace PortSemblant.Gramatica
{
    public sealed class Propuesta
    {
        public Signo Signo { get; }
        public string Forma { get; }
        public Cosa Cosa { get; }
        public Persona QuienLaUsa { get; }

        internal Propuesta(Signo signo, string forma, Cosa cosa, Persona quienLaUsa)
        {
            Signo = signo;
            Forma = forma;
            Cosa = cosa;
            QuienLaUsa = quienLaUsa;
        }
    }

    [Flags]
    public enum Falta
    {
        Ninguna = 0,
        Forma = 1,
        Cosa = 2,
        QuienLaUsa = 4,
        Huella = 8,
        Parte = 16,
        Respaldo = 32,
        ExtremoAtado = 64,
    }

    public static class ExtensionesDeFalta
    {
        /// <summary>
        /// Precedencia única de faltas compartida entre CartelDeAbsorcion y GuiaInicial:
        /// primero las faltas propias de los verbos de barrio, luego el orden base (Cosa, QuienLaUsa, Forma).
        /// </summary>
        public static Falta FaltaPrincipal(this Falta faltas)
        {
            if ((faltas & Falta.ExtremoAtado) != 0) return Falta.ExtremoAtado;
            if ((faltas & Falta.Huella) != 0) return Falta.Huella;
            if ((faltas & Falta.Parte) != 0) return Falta.Parte;
            if ((faltas & Falta.Respaldo) != 0) return Falta.Respaldo;
            if ((faltas & Falta.Cosa) != 0) return Falta.Cosa;
            if ((faltas & Falta.QuienLaUsa) != 0) return Falta.QuienLaUsa;
            if ((faltas & Falta.Forma) != 0) return Falta.Forma;
            return Falta.Ninguna;
        }
    }

    public sealed class ResultadoDeSoltar
    {
        public Propuesta Propuesta { get; }
        public Falta Faltantes { get; }
        public bool Resiste => Faltantes == Falta.Ninguna;
        public string Paleta => Resiste ? Propuesta.QuienLaUsa?.Paleta : null;
        public IReadOnlyList<Vinculo> Vinculos { get; }
        public IReadOnlyList<Parte> PartesUnidas { get; }
        public IReadOnlyList<Nombre> NombresRespaldados { get; }
        public bool ConExtremoAbierto { get; }

        internal ResultadoDeSoltar(
            Propuesta propuesta,
            Falta faltantes,
            List<Vinculo> vinculos,
            List<Parte> partesUnidas = null,
            List<Nombre> nombresRespaldados = null,
            bool conExtremoAbierto = false)
        {
            Propuesta = propuesta;
            Faltantes = faltantes;
            Vinculos = Array.AsReadOnly(vinculos.ToArray());
            PartesUnidas = Array.AsReadOnly(partesUnidas != null ? partesUnidas.ToArray() : Array.Empty<Parte>());
            NombresRespaldados = Array.AsReadOnly(nombresRespaldados != null ? nombresRespaldados.ToArray() : Array.Empty<Nombre>());
            ConExtremoAbierto = conExtremoAbierto;
        }
    }
}
