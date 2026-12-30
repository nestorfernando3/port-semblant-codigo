using System;

namespace PortSemblant.Mercado
{
    public sealed class DefinicionConversacion
    {
        public string IdCharla { get; }
        public int TotalFrases { get; }
        public bool[] HablanteEsB { get; }

        public DefinicionConversacion(string idCharla, params bool[] hablanteEsB)
        {
            IdCharla = idCharla;
            HablanteEsB = hablanteEsB ?? Array.Empty<bool>();
            TotalFrases = HablanteEsB.Length;
        }

        public string ClaveFrase(int indice) => $"{IdCharla}.{indice}";

        public bool EsHablanteB(int indice)
        {
            if (HablanteEsB.Length == 0) return false;
            if (indice >= 0 && indice < HablanteEsB.Length) return HablanteEsB[indice];
            // La frase de ayuda final la dice quien no dijo la última frase para mantener el diálogo.
            return !HablanteEsB[HablanteEsB.Length - 1];
        }
    }

    /// <summary>
    /// Catálogo declarativo de las diez conversaciones de los recovecos, sus turnos A/B,
    /// las claves de ayuda de búsqueda y las líneas de voz de los cinco puestos.
    /// </summary>
    public static class DatosConversacionesMercado
    {
        public const float BaseDuracionFrase = 2.4f;
        public const float SegundosPorLetra = 0.045f;

        public static readonly DefinicionConversacion[] Todas =
        {
            new("charla.pez_pintado", false, true, false, true, false, true),
            new("charla.palabra",     false, true, false, true, false, true),
            new("charla.humo",        false, true, false, true, false, true),
            new("charla.plano",       false, true, false, true, false, true, false),
            new("charla.retrato",     false, true, false, true, false),
            new("charla.gusto",       false, true, false, true, false, true),
            new("charla.original",    false, true, false, true, false, true),
            new("charla.gesto",       false, true, false, true, false, true, false),
            new("charla.firma",       false, true, false, true),
            new("charla.girasol",     false, true, false, true, false),
        };

        public static readonly string[] ClavesAyuda =
        {
            "charla.ayuda.gaviota",
            "charla.ayuda.sarten",
            "charla.ayuda.agua",
            "charla.ayuda.hielo",
            "charla.ayuda.toldos",
        };

        public static readonly string[] ClavesVozPuesto =
        {
            "puesto.voz.seco",
            "puesto.voz.vivo",
            "puesto.voz.frito",
            "puesto.voz.hielo",
            "puesto.voz.toldos",
        };

        public static DefinicionConversacion Buscar(string idCharla)
        {
            if (string.IsNullOrWhiteSpace(idCharla)) return null;
            for (int i = 0; i < Todas.Length; i++)
                if (string.Equals(Todas[i].IdCharla, idCharla, StringComparison.Ordinal))
                    return Todas[i];
            return null;
        }

        public static float CalcularDuracionFrase(string texto)
        {
            int letras = string.IsNullOrEmpty(texto) ? 0 : texto.Length;
            return BaseDuracionFrase + SegundosPorLetra * letras;
        }

        public static string ClaveAyudaDeBusqueda(string idBusqueda) => idBusqueda switch
        {
            "gaviota" => "charla.ayuda.gaviota",
            "sarten" => "charla.ayuda.sarten",
            "pescado-en-agua" => "charla.ayuda.agua",
            "hielo" => "charla.ayuda.hielo",
            "toldos-seco" => "charla.ayuda.toldos",
            _ => string.Empty,
        };

        public static string ClaveVozDePuesto(string idSigno) => idSigno switch
        {
            "seco" => "puesto.voz.seco",
            "vivo" => "puesto.voz.vivo",
            "frito" => "puesto.voz.frito",
            "hielo" => "puesto.voz.hielo",
            "toldos" => "puesto.voz.toldos",
            _ => string.Empty,
        };
    }
}
