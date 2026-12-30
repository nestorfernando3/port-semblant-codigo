using System;
using System.Collections.Generic;

namespace PortSemblant.Mercado
{
    /// <summary>Práctica visible anticipada o ejecutada en el puesto de secado (doble uso).</summary>
    public enum PracticaSecadoMercado
    {
        Ninguna = 0,
        Atado = 1,
        Desembarco = 2,
    }

    /// <summary>Objeto visible de oficio que sostiene un testigo al leer el pez cualquiera según su propia demanda.</summary>
    public enum ObjetoTestigoAmbiguo
    {
        Ninguno = 0,
        Sarten = 1,
        Cubo = 2,
        Atado = 3,
        Red = 4,
    }

    public readonly struct CandidatoTestigoPez
    {
        public readonly int Indice;
        public readonly bool TieneNubeActiva;
        public readonly bool TieneDemandaMostrada;
        public readonly string IdDemanda;
        public readonly bool VisibleEnCuadroSinObstaculo;
        public readonly float Distancia;

        public CandidatoTestigoPez(
            int indice,
            bool tieneNubeActiva,
            bool tieneDemandaMostrada,
            string idDemanda,
            bool visibleEnCuadroSinObstaculo,
            float distancia)
        {
            Indice = indice;
            TieneNubeActiva = tieneNubeActiva;
            TieneDemandaMostrada = tieneDemandaMostrada;
            IdDemanda = idDemanda;
            VisibleEnCuadroSinObstaculo = visibleEnCuadroSinObstaculo;
            Distancia = distancia;
        }
    }

    public readonly struct AsignacionTestigosPez
    {
        public readonly bool Valida;
        public readonly int Cantidad;
        public readonly int IndiceA;
        public readonly string InterpretacionA;
        public readonly ObjetoTestigoAmbiguo ObjetoA;
        public readonly int IndiceB;
        public readonly string InterpretacionB;
        public readonly ObjetoTestigoAmbiguo ObjetoB;

        public bool TienePrimero => IndiceA >= 0 && ObjetoA != ObjetoTestigoAmbiguo.Ninguno && !string.IsNullOrEmpty(InterpretacionA);
        public bool TieneSegundo => IndiceB >= 0 && ObjetoB != ObjetoTestigoAmbiguo.Ninguno && !string.IsNullOrEmpty(InterpretacionB);

        public AsignacionTestigosPez(
            int indiceA, string interpretacionA, ObjetoTestigoAmbiguo objetoA)
        {
            bool aValido = indiceA >= 0 &&
                           objetoA != ObjetoTestigoAmbiguo.Ninguno &&
                           !string.IsNullOrEmpty(interpretacionA);
            Valida = aValido;
            Cantidad = aValido ? 1 : 0;
            IndiceA = aValido ? indiceA : -1;
            InterpretacionA = aValido ? interpretacionA : null;
            ObjetoA = aValido ? objetoA : ObjetoTestigoAmbiguo.Ninguno;
            IndiceB = -1;
            InterpretacionB = null;
            ObjetoB = ObjetoTestigoAmbiguo.Ninguno;
        }

        public AsignacionTestigosPez(
            int indiceA, string interpretacionA, ObjetoTestigoAmbiguo objetoA,
            int indiceB, string interpretacionB, ObjetoTestigoAmbiguo objetoB)
        {
            bool aValido = indiceA >= 0 && objetoA != ObjetoTestigoAmbiguo.Ninguno && !string.IsNullOrEmpty(interpretacionA);
            bool bValido = indiceB >= 0 && indiceB != indiceA &&
                           objetoB != ObjetoTestigoAmbiguo.Ninguno &&
                           !string.IsNullOrEmpty(interpretacionB) &&
                           !string.Equals(interpretacionA, interpretacionB, StringComparison.Ordinal);

            if (aValido && bValido)
            {
                Valida = true;
                Cantidad = 2;
                IndiceA = indiceA;
                InterpretacionA = interpretacionA;
                ObjetoA = objetoA;
                IndiceB = indiceB;
                InterpretacionB = interpretacionB;
                ObjetoB = objetoB;
            }
            else if (aValido)
            {
                Valida = true;
                Cantidad = 1;
                IndiceA = indiceA;
                InterpretacionA = interpretacionA;
                ObjetoA = objetoA;
                IndiceB = -1;
                InterpretacionB = null;
                ObjetoB = ObjetoTestigoAmbiguo.Ninguno;
            }
            else
            {
                Valida = false;
                Cantidad = 0;
                IndiceA = -1;
                InterpretacionA = null;
                ObjetoA = ObjetoTestigoAmbiguo.Ninguno;
                IndiceB = -1;
                InterpretacionB = null;
                ObjetoB = ObjetoTestigoAmbiguo.Ninguno;
            }
        }
    }

    /// <summary>
    /// Reglas puras de semiótica del Mercado de Hierro:
    /// selección de hasta dos personas con demanda ya mostrada atraídas por el pez cualquiera consultando
    /// <see cref="TablaDeDibujosMercado"/> (una sola lectura válida; nunca inventa la segunda ni incluye hielo),
    /// reposición de demandas distintas en ciclos nuevos sin nube, puerta del ensayo reversible en secado
    /// y alcance de salida de quien seca al extremo abierto del mostrador.
    /// </summary>
    public static class LogicaSemanticaMercado
    {
        public const string IdSignoSecado = "seco";
        public const string IdDibujoPezAmbiguo = "pez";
        public const string IdObjetivoSenueloPez = "__senuelo-pez__";
        public const float DuracionTestimonioPez = 1.85f;
        public const float TopeEsperaTestimonioPez = 8.0f;
        public const float DistanciaMaximaTestigoPez = 5.0f;
        public const float AlcanceSalidaSeca = 1.80f;

        public static PracticaSecadoMercado PracticaParaPersonaSeco(string idPersona) => idPersona switch
        {
            "quien-seca" => PracticaSecadoMercado.Atado,
            "quien-pesca" => PracticaSecadoMercado.Desembarco,
            _ => PracticaSecadoMercado.Ninguna,
        };

        public static PracticaSecadoMercado PracticaParaDibujoSeco(
            TablaDeDibujosMercado tabla,
            string idDibujo,
            out string idForma,
            out string idPersona)
        {
            idForma = null;
            idPersona = null;
            if (tabla == null || string.IsNullOrWhiteSpace(idDibujo)) return PracticaSecadoMercado.Ninguna;
            if (!tabla.SirveEnPuesto(idDibujo, IdSignoSecado, out ReglaAciertoPuesto regla) || regla == null)
                return PracticaSecadoMercado.Ninguna;

            idForma = regla.idForma;
            idPersona = regla.idPersona;
            return PracticaParaPersonaSeco(regla.idPersona);
        }

        public static bool DebeActivarEnsayoSeco(
            TipoAccionMercado tipoAccion,
            bool enAlcance,
            string idSignoAccion,
            string idDibujoLlevado,
            bool puestoEstaRehecho,
            bool puestoPermiteSegundoUso,
            string idPersonaRehecha,
            bool enTrato,
            bool bloqueado,
            TablaDeDibujosMercado tabla,
            out string idForma,
            out string idPersona)
        {
            idForma = null;
            idPersona = null;
            if (bloqueado || enTrato || !enAlcance || tabla == null) return false;
            if (tipoAccion != TipoAccionMercado.ColgarDibujo) return false;
            if (!string.Equals(idSignoAccion, IdSignoSecado, StringComparison.Ordinal)) return false;
            if (string.IsNullOrWhiteSpace(idDibujoLlevado)) return false;
            if (!tabla.PuedeColgarEnPuesto(IdSignoSecado, puestoEstaRehecho, puestoPermiteSegundoUso, idPersonaRehecha, idDibujoLlevado))
                return false;

            return PracticaParaDibujoSeco(tabla, idDibujoLlevado, out idForma, out idPersona) != PracticaSecadoMercado.Ninguna;
        }

        /// <summary>
        /// Consulta directamente <see cref="TablaDeDibujosMercado"/> para saber a qué demandas atrae el pez cualquiera.
        /// Nunca incluye hielo ni demandas ajenas a la tabla.
        /// </summary>
        public static bool DemandaAtraidaPorPez(TablaDeDibujosMercado tabla, string idDemanda) =>
            tabla != null &&
            !string.IsNullOrWhiteSpace(idDemanda) &&
            tabla.RespondeADemanda(IdDibujoPezAmbiguo, idDemanda);

        public static ObjetoTestigoAmbiguo ObjetoParaInterpretacion(string idDemanda) => idDemanda switch
        {
            "frito" => ObjetoTestigoAmbiguo.Sarten,
            "vivo" => ObjetoTestigoAmbiguo.Cubo,
            "seco-seca" => ObjetoTestigoAmbiguo.Atado,
            "seco-pesca" => ObjetoTestigoAmbiguo.Red,
            _ => ObjetoTestigoAmbiguo.Ninguno,
        };

        public static string IdSignoDeInterpretacion(string idDemanda) => idDemanda switch
        {
            "frito" => "frito",
            "vivo" => "vivo",
            "seco-seca" or "seco-pesca" => "seco",
            _ => string.Empty,
        };

        public static bool EsCandidatoAtraiblePorPez(TablaDeDibujosMercado tabla, in CandidatoTestigoPez c) =>
            c.TieneNubeActiva &&
            c.TieneDemandaMostrada &&
            DemandaAtraidaPorPez(tabla, c.IdDemanda) &&
            ObjetoParaInterpretacion(c.IdDemanda) != ObjetoTestigoAmbiguo.Ninguno;

        public static bool EsCandidatoValidoParaPez(TablaDeDibujosMercado tabla, in CandidatoTestigoPez c) =>
            EsCandidatoAtraiblePorPez(tabla, in c) &&
            c.VisibleEnCuadroSinObstaculo;

        /// <summary>
        /// Elige hasta dos personas cuya demanda YA mostrada responde al pez en <see cref="TablaDeDibujosMercado"/>
        /// para que se acerquen andando por su ruta normal al cartel del puesto colgado.
        /// Prioriza el par más cercano con demandas distintas (minimizando el tiempo de llegada del más lejano).
        /// Si solo existe una persona elegible o varias con la misma demanda, devuelve únicamente 1 lectura real:
        /// nunca fabrica una segunda ni acepta hielo.
        /// </summary>
        public static AsignacionTestigosPez ElegirAtraidosParaPez(
            TablaDeDibujosMercado tabla,
            IReadOnlyList<CandidatoTestigoPez> candidatos)
        {
            if (tabla == null || candidatos == null || candidatos.Count == 0) return default;

            int mejorA = -1;
            int mejorB = -1;
            float mejorCostoPar = float.PositiveInfinity;

            int mejorSolo = -1;
            float menorDistSolo = float.PositiveInfinity;

            for (int i = 0; i < candidatos.Count; i++)
            {
                CandidatoTestigoPez a = candidatos[i];
                if (!EsCandidatoAtraiblePorPez(tabla, in a)) continue;

                if (a.Distancia < menorDistSolo)
                {
                    menorDistSolo = a.Distancia;
                    mejorSolo = i;
                }

                for (int j = i + 1; j < candidatos.Count; j++)
                {
                    CandidatoTestigoPez b = candidatos[j];
                    if (!EsCandidatoAtraiblePorPez(tabla, in b)) continue;
                    if (string.Equals(a.IdDemanda, b.IdDemanda, StringComparison.Ordinal)) continue;

                    float maxDist = a.Distancia > b.Distancia ? a.Distancia : b.Distancia;
                    float costo = maxDist + 0.25f * (a.Distancia + b.Distancia);
                    if (costo < mejorCostoPar)
                    {
                        mejorCostoPar = costo;
                        mejorA = i;
                        mejorB = j;
                    }
                }
            }

            if (mejorA >= 0 && mejorB >= 0)
            {
                CandidatoTestigoPez elegidoA = candidatos[mejorA];
                CandidatoTestigoPez elegidoB = candidatos[mejorB];
                return new AsignacionTestigosPez(
                    elegidoA.Indice, elegidoA.IdDemanda, ObjetoParaInterpretacion(elegidoA.IdDemanda),
                    elegidoB.Indice, elegidoB.IdDemanda, ObjetoParaInterpretacion(elegidoB.IdDemanda));
            }

            if (mejorSolo >= 0)
            {
                CandidatoTestigoPez solo = candidatos[mejorSolo];
                return new AsignacionTestigosPez(
                    solo.Indice, solo.IdDemanda, ObjetoParaInterpretacion(solo.IdDemanda));
            }

            return default;
        }

        /// <summary>
        /// Variante estricta sobre testigos ya presentes en cuadro y sin obstáculo (útil para verificación de encuadre).
        /// Devuelve 2 si hay par con demandas distintas en cuadro, 1 si solo hay una lectura válida en cuadro, o 0 si no hay ninguna.
        /// Nunca inventa lecturas ni acepta hielo.
        /// </summary>
        public static AsignacionTestigosPez ElegirDosTestigosParaPez(
            TablaDeDibujosMercado tabla,
            IReadOnlyList<CandidatoTestigoPez> candidatos)
        {
            if (tabla == null || candidatos == null || candidatos.Count == 0) return default;

            var visibles = new List<CandidatoTestigoPez>(candidatos.Count);
            for (int i = 0; i < candidatos.Count; i++)
                if (EsCandidatoValidoParaPez(tabla, candidatos[i]))
                    visibles.Add(candidatos[i]);

            return ElegirAtraidosParaPez(tabla, visibles);
        }

        /// <summary>
        /// Reposición autorizada para ciclos nuevos sin nube (acto 2..4):
        /// nunca altera ninguna demanda ya mostrada. Si hay menos de dos demandas distintas de pescado activas
        /// en la nave y al menos dos demandas distintas de pescado disponibles entre los puestos abiertos,
        /// favorece una demanda de pescado abierta que todavía no esté representada.
        /// </summary>
        public static string ElegirDemandaNuevaDistintaParaActo(
            TablaDeDibujosMercado tabla,
            IReadOnlyList<string> demandasAbiertas,
            IReadOnlyList<string> demandasActivasEnNave,
            int indiceAzar)
        {
            if (demandasAbiertas == null || demandasAbiertas.Count == 0) return null;
            int idxSeguro = Math.Abs(indiceAzar);
            if (tabla == null) return demandasAbiertas[idxSeguro % demandasAbiertas.Count];

            var activasPez = new HashSet<string>(StringComparer.Ordinal);
            if (demandasActivasEnNave != null)
            {
                for (int i = 0; i < demandasActivasEnNave.Count; i++)
                {
                    string d = demandasActivasEnNave[i];
                    if (DemandaAtraidaPorPez(tabla, d))
                        activasPez.Add(d);
                }
            }

            if (activasPez.Count < 2)
            {
                var abiertasPez = new List<string>(4);
                var faltantesPez = new List<string>(4);
                for (int i = 0; i < demandasAbiertas.Count; i++)
                {
                    string d = demandasAbiertas[i];
                    if (!DemandaAtraidaPorPez(tabla, d)) continue;
                    abiertasPez.Add(d);
                    if (!activasPez.Contains(d))
                        faltantesPez.Add(d);
                }

                // Prioriza cubrir al menos dos demandas distintas de pescado cuando quedan dos puestos de pescado abiertos.
                if (abiertasPez.Count >= 2 && faltantesPez.Count > 0)
                    return faltantesPez[idxSeguro % faltantesPez.Count];
            }

            return demandasAbiertas[idxSeguro % demandasAbiertas.Count];
        }
    }
}
