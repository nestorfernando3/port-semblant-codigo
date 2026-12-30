using System;
using System.Collections.Generic;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Reglas puras del Mercado leídas desde datos: qué dibujo sirve en qué puesto,
    /// qué demandas responde cada dibujo y cuándo se puede cambiar un letrero ya pintado.
    /// </summary>
    public sealed class TablaDeDibujosMercado
    {
        readonly Dictionary<string, DefinicionDibujoMercado> dibujosPorId = new(StringComparer.Ordinal);
        readonly Dictionary<string, DefinicionDemandaMercado> demandasPorId = new(StringComparer.Ordinal);
        readonly List<ReglaAciertoPuesto> aciertos = new();

        public IReadOnlyDictionary<string, DefinicionDibujoMercado> Dibujos => dibujosPorId;
        public IReadOnlyDictionary<string, DefinicionDemandaMercado> Demandas => demandasPorId;
        public IReadOnlyList<ReglaAciertoPuesto> Aciertos => aciertos;

        public TablaDeDibujosMercado(
            IEnumerable<DefinicionDibujoMercado> defsDibujos,
            IEnumerable<ReglaAciertoPuesto> reglasAciertos,
            IEnumerable<DefinicionDemandaMercado> defsDemandas)
        {
            if (defsDibujos != null)
            {
                foreach (DefinicionDibujoMercado d in defsDibujos)
                    if (d != null && !string.IsNullOrWhiteSpace(d.idDibujo))
                        dibujosPorId[d.idDibujo] = d;
            }

            if (reglasAciertos != null)
            {
                foreach (ReglaAciertoPuesto r in reglasAciertos)
                    if (r != null && !string.IsNullOrWhiteSpace(r.idDibujo) && !string.IsNullOrWhiteSpace(r.idSigno))
                        aciertos.Add(r);
            }

            if (defsDemandas != null)
            {
                foreach (DefinicionDemandaMercado dm in defsDemandas)
                    if (dm != null && !string.IsNullOrWhiteSpace(dm.idDemanda))
                        demandasPorId[dm.idDemanda] = dm;
            }
        }

        public bool BuscarDibujo(string idDibujo, out DefinicionDibujoMercado def)
        {
            if (string.IsNullOrWhiteSpace(idDibujo)) { def = null; return false; }
            return dibujosPorId.TryGetValue(idDibujo, out def);
        }

        public bool BuscarDemanda(string idDemanda, out DefinicionDemandaMercado def)
        {
            if (string.IsNullOrWhiteSpace(idDemanda)) { def = null; return false; }
            return demandasPorId.TryGetValue(idDemanda, out def);
        }

        public bool EsAmbiguo(string idDibujo) =>
            BuscarDibujo(idDibujo, out DefinicionDibujoMercado def) && def.esAmbiguo;

        public bool SirveEnPuesto(string idDibujo, string idSigno, out ReglaAciertoPuesto regla)
        {
            regla = null;
            if (string.IsNullOrWhiteSpace(idDibujo) || string.IsNullOrWhiteSpace(idSigno)) return false;
            for (int i = 0; i < aciertos.Count; i++)
            {
                ReglaAciertoPuesto r = aciertos[i];
                if (string.Equals(r.idDibujo, idDibujo, StringComparison.Ordinal) &&
                    string.Equals(r.idSigno, idSigno, StringComparison.Ordinal))
                {
                    regla = r;
                    return true;
                }
            }
            return false;
        }

        public bool BuscarAciertoDeDibujo(string idDibujo, out ReglaAciertoPuesto regla)
        {
            regla = null;
            if (string.IsNullOrWhiteSpace(idDibujo)) return false;
            for (int i = 0; i < aciertos.Count; i++)
            {
                if (string.Equals(aciertos[i].idDibujo, idDibujo, StringComparison.Ordinal))
                {
                    regla = aciertos[i];
                    return true;
                }
            }
            return false;
        }

        public bool RespondeADemanda(string idDibujo, string idDemanda)
        {
            if (string.IsNullOrWhiteSpace(idDibujo) || string.IsNullOrWhiteSpace(idDemanda)) return false;
            if (BuscarDibujo(idDibujo, out DefinicionDibujoMercado def) && def.demandasQueAtrae != null)
            {
                for (int i = 0; i < def.demandasQueAtrae.Length; i++)
                    if (string.Equals(def.demandasQueAtrae[i], idDemanda, StringComparison.Ordinal))
                        return true;
            }
            for (int i = 0; i < aciertos.Count; i++)
            {
                if (string.Equals(aciertos[i].idDibujo, idDibujo, StringComparison.Ordinal) &&
                    string.Equals(aciertos[i].idDemandaNecesaria, idDemanda, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public bool PuestoRehechoRespondeADemanda(string idSigno, string idPersonaRehecha, string idDemanda)
        {
            if (!BuscarDemanda(idDemanda, out DefinicionDemandaMercado dm)) return false;
            if (!string.Equals(dm.idSignoQueSatisface, idSigno, StringComparison.Ordinal)) return false;
            if (string.IsNullOrWhiteSpace(dm.idPersonaRequerida)) return true;
            return string.Equals(dm.idPersonaRequerida, idPersonaRehecha, StringComparison.Ordinal);
        }

        /// <summary>
        /// Un letrero sin color acepta cualquier dibujo para poder probar y ver la reacción.
        /// Un letrero con color ya no se cambia, salvo el de secado, que admite su otro uso.
        /// </summary>
        public bool PuedeColgarEnPuesto(
            string idSigno,
            bool estaRehecho,
            bool permiteSegundoUso,
            string idPersonaActual,
            string idDibujoNuevo)
        {
            if (string.IsNullOrWhiteSpace(idSigno) || string.IsNullOrWhiteSpace(idDibujoNuevo)) return false;
            if (!estaRehecho) return true;
            if (!permiteSegundoUso) return false;
            if (!SirveEnPuesto(idDibujoNuevo, idSigno, out ReglaAciertoPuesto regla)) return false;
            return !string.Equals(regla.idPersona, idPersonaActual, StringComparison.Ordinal);
        }

        /// <summary>Construye la tabla oficial del Mercado de Hierro sin necesitar escena ni disco (para pruebas).</summary>
        public static TablaDeDibujosMercado CrearPorDefecto()
        {
            var dibujos = new[]
            {
                new DefinicionDibujoMercado { idDibujo = "gaviota", icono = "gaviota", modoSuelto = ModoDibujoSuelto.Quieto, actoAparicion = 1, demandasQueAtrae = new[] { "cesta-mar" } },
                new DefinicionDibujoMercado { idDibujo = "sarten", icono = "sarten", modoSuelto = ModoDibujoSuelto.Quieto, actoAparicion = 2, demandasQueAtrae = new[] { "frito" } },
                new DefinicionDibujoMercado { idDibujo = "bloque", icono = "bloque", modoSuelto = ModoDibujoSuelto.Viento, actoAparicion = 2, demandasQueAtrae = new[] { "hielo" } },
                new DefinicionDibujoMercado { idDibujo = "pez", icono = "pez", modoSuelto = ModoDibujoSuelto.Quieto, actoAparicion = 3, esAmbiguo = true, demandasQueAtrae = new[] { "frito", "vivo", "seco-seca", "seco-pesca" } },
                new DefinicionDibujoMercado { idDibujo = "pescado-en-agua", icono = "pescado-en-agua", modoSuelto = ModoDibujoSuelto.GaviotaPosada, actoAparicion = 3, demandasQueAtrae = new[] { "vivo" } },
                new DefinicionDibujoMercado { idDibujo = "pescado-tendido", icono = "pescado-tendido", modoSuelto = ModoDibujoSuelto.Quieto, actoAparicion = 3, demandasQueAtrae = new[] { "seco-seca" } },
                new DefinicionDibujoMercado { idDibujo = "pez-salto", icono = "pez-salto", modoSuelto = ModoDibujoSuelto.Viento, actoAparicion = 3, demandasQueAtrae = new[] { "seco-pesca" } },
                new DefinicionDibujoMercado { idDibujo = "franjas", icono = "franjas", modoSuelto = ModoDibujoSuelto.Quieto, actoAparicion = 2, esOpcional = true, demandasQueAtrae = new[] { "toldos" } },
            };

            var aciertos = new[]
            {
                new ReglaAciertoPuesto { idDibujo = "gaviota", idSigno = "umbral-cestas", idCosa = "gaviotas-del-mar", idPersona = "quien-recoge-cestas", idForma = "gaviota", idDemandaNecesaria = "cesta-mar" },
                new ReglaAciertoPuesto { idDibujo = "sarten", idSigno = "frito", idCosa = "pescado-frito", idPersona = "quien-frie", idForma = "sarten", idDemandaNecesaria = "frito" },
                new ReglaAciertoPuesto { idDibujo = "bloque", idSigno = "hielo", idCosa = "hielo-en-bloque", idPersona = "quien-vende-hielo", idForma = "bloque", idDemandaNecesaria = "hielo" },
                new ReglaAciertoPuesto { idDibujo = "pescado-en-agua", idSigno = "vivo", idCosa = "pescado-vivo", idPersona = "quien-lo-trae-vivo", idForma = "pescado-en-agua", idDemandaNecesaria = "vivo" },
                new ReglaAciertoPuesto { idDibujo = "pescado-tendido", idSigno = "seco", idCosa = "pescado-seco", idPersona = "quien-seca", idForma = "pescado-tendido", idDemandaNecesaria = "seco-seca" },
                new ReglaAciertoPuesto { idDibujo = "pez-salto", idSigno = "seco", idCosa = "pescado-seco", idPersona = "quien-pesca", idForma = "pez-salto", idDemandaNecesaria = "seco-pesca" },
                new ReglaAciertoPuesto { idDibujo = "franjas", idSigno = "toldos", idCosa = "lona-de-sombra", idPersona = "quien-tiende-toldo", idForma = "franjas", idDemandaNecesaria = "toldos" },
            };

            string[] cuatroPuestos = { "frito", "hielo", "vivo", "seco" };
            var demandas = new[]
            {
                new DefinicionDemandaMercado { idDemanda = "cesta-mar", icono = "gaviota", idSignoQueSatisface = "umbral-cestas", idPersonaRequerida = "quien-recoge-cestas", claveVozIgual = "mercado.voz.cesta_igual", idsPuestosElegibles = new[] { "umbral-cestas", "umbral-cesta-vacia" } },
                new DefinicionDemandaMercado { idDemanda = "frito", icono = "sarten", idSignoQueSatisface = "frito", idPersonaRequerida = "quien-frie", claveVozIgual = "mercado.voz.frito_igual", idsPuestosElegibles = cuatroPuestos },
                new DefinicionDemandaMercado { idDemanda = "hielo", icono = "bloque", idSignoQueSatisface = "hielo", idPersonaRequerida = "quien-vende-hielo", claveVozIgual = "mercado.voz.hielo_igual", idsPuestosElegibles = cuatroPuestos },
                new DefinicionDemandaMercado { idDemanda = "vivo", icono = "pescado-en-agua", idSignoQueSatisface = "vivo", idPersonaRequerida = "quien-lo-trae-vivo", claveVozIgual = "mercado.voz.pescado_igual", idsPuestosElegibles = cuatroPuestos },
                new DefinicionDemandaMercado { idDemanda = "seco-seca", icono = "pescado-tendido", idSignoQueSatisface = "seco", idPersonaRequerida = "quien-seca", claveVozIgual = "mercado.voz.pescado_igual", idsPuestosElegibles = cuatroPuestos },
                new DefinicionDemandaMercado { idDemanda = "seco-pesca", icono = "pez-salto", idSignoQueSatisface = "seco", idPersonaRequerida = "quien-pesca", claveVozIgual = "mercado.voz.pescado_igual", idsPuestosElegibles = cuatroPuestos },
                new DefinicionDemandaMercado { idDemanda = "toldos", icono = "franjas", idSignoQueSatisface = "toldos", idPersonaRequerida = "quien-tiende-toldo", claveVozIgual = "mercado.voz.pescado_igual", idsPuestosElegibles = new[] { "toldos" } },
            };

            return new TablaDeDibujosMercado(dibujos, aciertos, demandas);
        }
    }
}
