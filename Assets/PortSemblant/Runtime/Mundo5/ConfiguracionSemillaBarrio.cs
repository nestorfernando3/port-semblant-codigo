using System;
using UnityEngine;

namespace PortSemblant.Mundos
{
    /// <summary>
    /// Modo autónomo con que cada habitante del carnaval responde a un hueco abierto en el compás.
    /// Ninguno obedece mecánicamente a la figura: unos continúan a su manera, otros esperan, otros
    /// se niegan y otros siguen con un contratiempo propio que la Silueta no logra copiar.
    /// </summary>
    public enum RespuestaAutonomaCarnaval
    {
        CompletarASuManera = 0,
        Esperar = 1,
        Negarse = 2,
        SeguirDeOtroModo = 3,
    }

    /// <summary>
    /// Configuración de una ronda (un compás de 4 pulsos) del Carnaval del Barrio Viejo.
    /// </summary>
    [Serializable]
    public struct RondaCarnavalBarrio
    {
        public int numeroRonda;
        /// <summary>Máscara de 4 bits (0..3) de los pulsos donde suena el tambor de llamada.</summary>
        public int mascaraLlamada;
        /// <summary>Cantidad mínima de huecos que la figura debe dejar abiertos en el compás.</summary>
        public int huecosMinimos;
        /// <summary>Respuesta autónoma base de los 3 habitantes de la comparsa en esta ronda.</summary>
        public RespuestaAutonomaCarnaval respuestaVecinoA;
        public RespuestaAutonomaCarnaval respuestaVecinoB;
        public RespuestaAutonomaCarnaval respuestaVecinoC;

        public RespuestaAutonomaCarnaval RespuestaDeHabitante(int indice) => indice switch
        {
            0 => respuestaVecinoA,
            1 => respuestaVecinoB,
            _ => respuestaVecinoC,
        };
    }

    /// <summary>
    /// Variación determinista por semilla de una partida del Barrio Viejo («La que me copia»).
    /// Garantiza que cada partida cambie el par de placas del patio, la pose del taller,
    /// los compases y personalidades del carnaval, y el lado de copia inicial en la plaza de la casa.
    /// </summary>
    [Serializable]
    public sealed class ConfiguracionSemillaBarrio
    {
        public const int SemillaPorDefecto = 5201;
        public const int TotalRondasCarnaval = 3;
        public const int PulsosPorCompas = 4;

        public int semilla;
        public float retrasoEcoSegundos;

        // Acto 1 (Enseñar): patio del Umbral (3 variantes de pares de placas / cerrojos).
        public int variantePatio;
        public string claveRumorPatio;

        // Acto 2 (Torcer): taller de postales y carteles duplicados (3 marcas de pose distintas).
        public int copiasInicialesTaller;
        public int indicePoseTaller;
        public string claveRumorTaller;

        // Acto 3 (Combinar): compás del carnaval y autonomía de la comparsa.
        public float bpmCarnaval;
        public float duracionPulsoSegundos;
        public RondaCarnavalBarrio[] rondasCarnaval;
        public string claveRumorCarnaval;

        // Cierre (La Casa de la Postal): lado inicial de la copia impresa en la plaza (-1 oeste, +1 este).
        public int ladoCopiaInicialCasa;

        public static int NormalizarSemilla(int semillaEntrada) =>
            semillaEntrada == 0 ? SemillaPorDefecto : Mathf.Abs(semillaEntrada);

        public static ConfiguracionSemillaBarrio Generar(int semillaEntrada)
        {
            int s = NormalizarSemilla(semillaEntrada);
            var azar = new System.Random(s ^ 0x5B4A73);

            int varPatio = azar.Next(3);
            int idxPose = azar.Next(3);
            int copiasIni = 1 + azar.Next(2); // 1 o 2 copias ya presentes al llegar
            float retraso = 2.00f + azar.Next(9) * 0.05f; // 2,00 s a 2,40 s
            float bpm = 58f + azar.Next(11); // 58 a 68 BPM (~0,88..1,03 s por pulso)
            int ladoCasa = azar.Next(2) == 0 ? -1 : 1;

            // Tres rondas distintas garantizando que aparezcan las 4 actitudes autónomas
            // (CompletarASuManera, Esperar, Negarse, SeguirDeOtroModo) y que siempre haya
            // alguien que continúe o varíe cuando se dejan huecos.
            var rondas = new RondaCarnavalBarrio[TotalRondasCarnaval];
            int[] llamadasBase = { 0b0001, 0b0101, 0b0011, 0b1001, 0b0110 };
            int giroOrden = azar.Next(3);

            // Permutación limpia de las tres combinaciones de autonomía para que cada ronda tenga carácter propio.
            (RespuestaAutonomaCarnaval a, RespuestaAutonomaCarnaval b, RespuestaAutonomaCarnaval c)[] trios =
            {
                (RespuestaAutonomaCarnaval.CompletarASuManera, RespuestaAutonomaCarnaval.Esperar, RespuestaAutonomaCarnaval.SeguirDeOtroModo),
                (RespuestaAutonomaCarnaval.Negarse, RespuestaAutonomaCarnaval.CompletarASuManera, RespuestaAutonomaCarnaval.Esperar),
                (RespuestaAutonomaCarnaval.SeguirDeOtroModo, RespuestaAutonomaCarnaval.Negarse, RespuestaAutonomaCarnaval.CompletarASuManera),
            };

            for (int r = 0; r < TotalRondasCarnaval; r++)
            {
                var trio = trios[(r + giroOrden) % trios.Length];
                // Rota quién de los 3 vecinos adopta cada rol según semilla y ronda.
                int rotVec = (azar.Next(3) + r) % 3;
                RespuestaAutonomaCarnaval v0 = rotVec == 0 ? trio.a : (rotVec == 1 ? trio.b : trio.c);
                RespuestaAutonomaCarnaval v1 = rotVec == 0 ? trio.b : (rotVec == 1 ? trio.c : trio.a);
                RespuestaAutonomaCarnaval v2 = rotVec == 0 ? trio.c : (rotVec == 1 ? trio.a : trio.b);

                int llamada = llamadasBase[(azar.Next(llamadasBase.Length) + r) % llamadasBase.Length];
                int huecosMin = r == 0 ? 2 : (r == 1 ? 2 : 1);

                rondas[r] = new RondaCarnavalBarrio
                {
                    numeroRonda = r + 1,
                    mascaraLlamada = llamada,
                    huecosMinimos = huecosMin,
                    respuestaVecinoA = v0,
                    respuestaVecinoB = v1,
                    respuestaVecinoC = v2,
                };
            }

            return new ConfiguracionSemillaBarrio
            {
                semilla = s,
                retrasoEcoSegundos = retraso,
                variantePatio = varPatio,
                claveRumorPatio = varPatio switch
                {
                    0 => "barrio.rumor.patio_0",
                    1 => "barrio.rumor.patio_1",
                    _ => "barrio.rumor.patio_2",
                },
                copiasInicialesTaller = copiasIni,
                indicePoseTaller = idxPose,
                claveRumorTaller = idxPose switch
                {
                    0 => "barrio.rumor.taller_0",
                    1 => "barrio.rumor.taller_1",
                    _ => "barrio.rumor.taller_2",
                },
                bpmCarnaval = bpm,
                duracionPulsoSegundos = 60f / bpm,
                rondasCarnaval = rondas,
                claveRumorCarnaval = (azar.Next(2) == 0) ? "barrio.rumor.carnaval_0" : "barrio.rumor.carnaval_1",
                ladoCopiaInicialCasa = ladoCasa,
            };
        }

        /// <summary>Huella textual compacta para comprobar que dos semillas producen configuraciones distintas.</summary>
        public string HuellaDeVariacion()
        {
            string r0 = rondasCarnaval is { Length: > 0 }
                ? $"{rondasCarnaval[0].mascaraLlamada}:{(int)rondasCarnaval[0].respuestaVecinoA}{(int)rondasCarnaval[0].respuestaVecinoB}{(int)rondasCarnaval[0].respuestaVecinoC}"
                : "-";
            return $"p{variantePatio}-t{indicePoseTaller}c{copiasInicialesTaller}-e{Mathf.RoundToInt(retrasoEcoSegundos * 100)}-b{Mathf.RoundToInt(bpmCarnaval)}-r{r0}-h{ladoCopiaInicialCasa}";
        }
    }
}
