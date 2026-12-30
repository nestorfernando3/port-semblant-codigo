using System;
using System.Collections.Generic;

namespace PortSemblant.Mercado
{
    public readonly struct EstadoPuestoLectura
    {
        public readonly string IdSigno;
        public readonly string IdDibujoColgado;
        public readonly bool EstaRehecho;
        public readonly string IdPersonaRehecha;
        public readonly bool PermiteSegundoUso;

        public EstadoPuestoLectura(
            string idSigno,
            string idDibujoColgado = null,
            bool estaRehecho = false,
            string idPersonaRehecha = null,
            bool permiteSegundoUso = false)
        {
            IdSigno = idSigno;
            IdDibujoColgado = idDibujoColgado;
            EstaRehecho = estaRehecho;
            IdPersonaRehecha = idPersonaRehecha;
            PermiteSegundoUso = permiteSegundoUso;
        }
    }

    public enum MotivoDecisionCompra
    {
        SinPuestos = 0,
        UnicoQueResponde = 1,
        VariosRespondenAzar = 2,
        NingunoRespondeAzar = 3,
    }

    public readonly struct DecisionCompra
    {
        public readonly string IdSignoElegido;
        public readonly MotivoDecisionCompra Motivo;
        public readonly int CantidadQueResponden;

        public DecisionCompra(string idSigno, MotivoDecisionCompra motivo, int responden)
        {
            IdSignoElegido = idSigno;
            Motivo = motivo;
            CantidadQueResponden = responden;
        }
    }

    public enum ResultadoVisitaPuesto
    {
        Contenta = 0,
        DefraudadaSinDibujo = 1,
        DefraudadaDibujoEquivocado = 2,
        DefraudadaDibujoAmbiguo = 3,
        DefraudadaOtroPuesto = 4,
    }

    /// <summary>
    /// Lógica pura de decisión y reacción de una compradora del Mercado:
    /// si un solo puesto responde a lo que busca, va a él; si varios o ninguno, prueba uno al azar.
    /// El pez cualquiera nunca satisface ni rehace ningún puesto, y a la segunda defraudada cae un dibujo equivocado.
    /// </summary>
    public static class DecisorDeCompraMercado
    {
        public const int PersonasParaRehacer = 2;
        public const int DefraudadasParaCaer = 2;

        static readonly List<EstadoPuestoLectura> bufferElegibles = new(8);
        static readonly List<EstadoPuestoLectura> bufferResponden = new(8);

        public static DecisionCompra ElegirPuesto(
            TablaDeDibujosMercado tabla,
            string idDemanda,
            IReadOnlyList<EstadoPuestoLectura> puestos,
            Func<int, int> elegirIndice)
        {
            if (tabla == null || string.IsNullOrWhiteSpace(idDemanda) || puestos == null || puestos.Count == 0)
                return new DecisionCompra(null, MotivoDecisionCompra.SinPuestos, 0);

            bufferElegibles.Clear();
            bufferResponden.Clear();

            tabla.BuscarDemanda(idDemanda, out DefinicionDemandaMercado demanda);
            string[] filtro = demanda?.idsPuestosElegibles;
            bool tieneFiltro = filtro != null && filtro.Length > 0;

            for (int i = 0; i < puestos.Count; i++)
            {
                EstadoPuestoLectura p = puestos[i];
                if (string.IsNullOrWhiteSpace(p.IdSigno)) continue;
                if (tieneFiltro && !Contiene(filtro, p.IdSigno)) continue;
                bufferElegibles.Add(p);

                if (PuestoResponde(tabla, p, idDemanda))
                    bufferResponden.Add(p);
            }

            if (bufferElegibles.Count == 0)
                return new DecisionCompra(null, MotivoDecisionCompra.SinPuestos, 0);

            if (bufferResponden.Count == 1)
                return new DecisionCompra(bufferResponden[0].IdSigno, MotivoDecisionCompra.UnicoQueResponde, 1);

            if (bufferResponden.Count > 1)
            {
                int idx = NormalizarIndice(elegirIndice, bufferResponden.Count);
                return new DecisionCompra(bufferResponden[idx].IdSigno, MotivoDecisionCompra.VariosRespondenAzar, bufferResponden.Count);
            }

            int azarIdx = NormalizarIndice(elegirIndice, bufferElegibles.Count);
            return new DecisionCompra(bufferElegibles[azarIdx].IdSigno, MotivoDecisionCompra.NingunoRespondeAzar, 0);
        }

        public static ResultadoVisitaPuesto EvaluarVisita(
            TablaDeDibujosMercado tabla,
            string idDemanda,
            EstadoPuestoLectura puesto,
            out ReglaAciertoPuesto acierto)
        {
            acierto = null;
            if (tabla == null || string.IsNullOrWhiteSpace(idDemanda) || string.IsNullOrWhiteSpace(puesto.IdSigno))
                return ResultadoVisitaPuesto.DefraudadaSinDibujo;

            if (!string.IsNullOrWhiteSpace(puesto.IdDibujoColgado))
            {
                if (!tabla.EsAmbiguo(puesto.IdDibujoColgado) &&
                    tabla.SirveEnPuesto(puesto.IdDibujoColgado, puesto.IdSigno, out ReglaAciertoPuesto regla))
                {
                    if (string.Equals(regla.idDemandaNecesaria, idDemanda, StringComparison.Ordinal))
                    {
                        bool esUsoNuevoPendiente = !puesto.EstaRehecho ||
                            (puesto.PermiteSegundoUso && !string.Equals(puesto.IdPersonaRehecha, regla.idPersona, StringComparison.Ordinal));
                        if (esUsoNuevoPendiente)
                            acierto = regla;
                        return ResultadoVisitaPuesto.Contenta;
                    }

                    if (puesto.EstaRehecho &&
                        tabla.PuestoRehechoRespondeADemanda(puesto.IdSigno, puesto.IdPersonaRehecha, idDemanda))
                    {
                        return ResultadoVisitaPuesto.Contenta;
                    }

                    return ResultadoVisitaPuesto.DefraudadaOtroPuesto;
                }

                // Mientras una hoja ensayada no resista, el uso ya guardado sigue respondiendo sin contar para la nueva hoja.
                if (puesto.EstaRehecho &&
                    tabla.PuestoRehechoRespondeADemanda(puesto.IdSigno, puesto.IdPersonaRehecha, idDemanda))
                {
                    return ResultadoVisitaPuesto.Contenta;
                }

                return tabla.EsAmbiguo(puesto.IdDibujoColgado)
                    ? ResultadoVisitaPuesto.DefraudadaDibujoAmbiguo
                    : ResultadoVisitaPuesto.DefraudadaDibujoEquivocado;
            }

            if (puesto.EstaRehecho)
            {
                return tabla.PuestoRehechoRespondeADemanda(puesto.IdSigno, puesto.IdPersonaRehecha, idDemanda)
                    ? ResultadoVisitaPuesto.Contenta
                    : ResultadoVisitaPuesto.DefraudadaOtroPuesto;
            }

            return ResultadoVisitaPuesto.DefraudadaSinDibujo;
        }

        public static bool DebeCaerDibujoEquivocado(
            ResultadoVisitaPuesto resultado,
            int defraudadasPrevias,
            out int nuevoConteo)
        {
            if (resultado != ResultadoVisitaPuesto.DefraudadaDibujoEquivocado &&
                resultado != ResultadoVisitaPuesto.DefraudadaDibujoAmbiguo)
            {
                nuevoConteo = defraudadasPrevias;
                return false;
            }

            nuevoConteo = defraudadasPrevias + 1;
            if (nuevoConteo >= DefraudadasParaCaer)
            {
                nuevoConteo = 0;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Indica si la hoja colgada en el puesto corresponde a un acierto todavía pendiente de distinguirse
        /// (o a un segundo uso distinto en un puesto que lo permite).
        /// </summary>
        public static bool EsAciertoPendienteParaPuesto(
            TablaDeDibujosMercado tabla,
            EstadoPuestoLectura puesto,
            out ReglaAciertoPuesto regla)
        {
            regla = null;
            if (tabla == null || string.IsNullOrWhiteSpace(puesto.IdSigno) || string.IsNullOrWhiteSpace(puesto.IdDibujoColgado))
                return false;

            if (!tabla.SirveEnPuesto(puesto.IdDibujoColgado, puesto.IdSigno, out regla) || regla == null)
                return false;

            if (!puesto.EstaRehecho) return true;
            return puesto.PermiteSegundoUso && !string.Equals(puesto.IdPersonaRehecha, regla.idPersona, StringComparison.Ordinal);
        }

        /// <summary>
        /// Regla de demanda fija: solo puede redirigirse a un puesto quien ya pedía esa misma demanda
        /// o todavía no mostró ninguna demanda visible.
        /// </summary>
        public static bool PuedeRedirigirseSinCambiarDemanda(
            bool tieneDemandaMostrada,
            string idDemandaActual,
            string idDemandaObjetivo)
        {
            if (string.IsNullOrWhiteSpace(idDemandaObjetivo)) return false;
            if (!tieneDemandaMostrada) return true;
            return string.Equals(idDemandaActual, idDemandaObjetivo, StringComparison.Ordinal);
        }

        static bool PuestoResponde(TablaDeDibujosMercado tabla, EstadoPuestoLectura puesto, string idDemanda)
        {
            if (!string.IsNullOrWhiteSpace(puesto.IdDibujoColgado) &&
                tabla.RespondeADemanda(puesto.IdDibujoColgado, idDemanda))
                return true;

            if (puesto.EstaRehecho)
                return tabla.PuestoRehechoRespondeADemanda(puesto.IdSigno, puesto.IdPersonaRehecha, idDemanda);

            return false;
        }

        static bool Contiene(string[] arr, string valor)
        {
            for (int i = 0; i < arr.Length; i++)
                if (string.Equals(arr[i], valor, StringComparison.Ordinal))
                    return true;
            return false;
        }

        static int NormalizarIndice(Func<int, int> selector, int total)
        {
            if (total <= 1 || selector == null) return 0;
            int idx = selector(total);
            return ((idx % total) + total) % total;
        }
    }
}
