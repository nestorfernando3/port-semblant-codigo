using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Decisiones puras de la pista que avanza y de la ayuda de quienes ya recuperaron su letrero.
    /// No consulta la escena: recibe posiciones y estado, y devuelve claves de texto.
    /// </summary>
    public static class LogicaUltimoPuestoMercado
    {
        public const float SegundosZona = 45f;
        public const float SegundosEscondite = 90f;
        public const float AlcanceAyuda = 5.5f;
        public const float DistanciaCortar = 9f;
        public const float SegundosPorFrase = 4.6f;
        public const float EsperaMismoPuesto = 40f;

        const float MargenMismaAltura = 3f;
        const float ZFondoDeNave = 24f;

        public const string ClaveSartenProbada = "mercado.progreso.sarten.probada";
        public const string ClaveSartenRodando = "mercado.progreso.sarten.rodando";
        const string PrefijoCuenta = "mercado.progreso.sarten.cuenta.";
        const string PrefijoMemoria = "mercado.ultimo.memoria.";
        const string PrefijoDireccion = "mercado.ultimo.direccion.";

        public static bool FaltaUno(EstadoProgresoMercado p) =>
            p.LetrerosHechos == LogicaActosMercado.TotalLetreros - 1;

        /// <summary>El único letrero que falta, o vacío si falta más de uno o ninguno.</summary>
        public static string IdPendiente(EstadoProgresoMercado p)
        {
            if (!FaltaUno(p)) return string.Empty;
            if (!p.UmbralHecho) return "umbral-cestas";
            if (!p.FritoHecho) return "frito";
            if (!p.HieloHecho) return "hielo";
            if (!p.VivoHecho) return "vivo";
            return "seco";
        }

        /// <summary>0: rumor. 1: zona real de esta partida. 2: escondite.</summary>
        public static int Fase(float segundosSinAvance, bool ayudaCompleta)
        {
            if (!ayudaCompleta || segundosSinAvance < SegundosZona) return 0;
            return segundosSinAvance < SegundosEscondite ? 1 : 2;
        }

        /// <summary>Clave de la tarjeta. En fase 2 el escondite concreto prevalece sobre la cuerda ya probada.</summary>
        public static string ClaveDePista(
            int fase,
            string claveRumor,
            string claveZona,
            string claveEscondite,
            bool sartenRodando,
            bool cuerdaDeLaMudaProbada)
        {
            if (sartenRodando) return ClaveSartenRodando;
            if (fase >= 2 && !string.IsNullOrEmpty(claveEscondite)) return claveEscondite;
            if (cuerdaDeLaMudaProbada) return ClaveSartenProbada;
            if (fase >= 1 && !string.IsNullOrEmpty(claveZona)) return claveZona;
            return claveRumor;
        }

        /// <summary>Puesto de la sartén muda en su cuerda, contando desde la entrada (z creciente).</summary>
        public static string ClaveCuentaDeSarten(float zMuda, float zA, float zB, float zC, float zD)
        {
            int antes = (zA < zMuda ? 1 : 0) + (zB < zMuda ? 1 : 0) + (zC < zMuda ? 1 : 0) + (zD < zMuda ? 1 : 0);
            return Mathf.Clamp(antes + 1, 1, 4) switch
            {
                1 => "mercado.progreso.sarten.cuenta.1",
                2 => "mercado.progreso.sarten.cuenta.2",
                3 => "mercado.progreso.sarten.cuenta.3",
                _ => "mercado.progreso.sarten.cuenta.4",
            };
        }

        /// <summary>Puesto de la sartén muda nombrando explícitamente la cuerda (oeste o fondo este) y el orden desde la entrada.</summary>
        public static string ClaveCuentaDeSarten(bool ladoOeste, float zMuda, float zA, float zB, float zC, float zD)
        {
            int antes = (zA < zMuda ? 1 : 0) + (zB < zMuda ? 1 : 0) + (zC < zMuda ? 1 : 0) + (zD < zMuda ? 1 : 0);
            int pos = Mathf.Clamp(antes + 1, 1, 4);
            if (ladoOeste)
            {
                return pos switch
                {
                    1 => "mercado.progreso.sarten.cuenta.oeste.1",
                    2 => "mercado.progreso.sarten.cuenta.oeste.2",
                    3 => "mercado.progreso.sarten.cuenta.oeste.3",
                    _ => "mercado.progreso.sarten.cuenta.oeste.4",
                };
            }
            return pos switch
            {
                1 => "mercado.progreso.sarten.cuenta.este.1",
                2 => "mercado.progreso.sarten.cuenta.este.2",
                3 => "mercado.progreso.sarten.cuenta.este.3",
                _ => "mercado.progreso.sarten.cuenta.este.4",
            };
        }

        public static string ClaveMemoria(string idPendiente) => idPendiente switch
        {
            "frito" => "mercado.ultimo.memoria.frito",
            "hielo" => "mercado.ultimo.memoria.hielo",
            "vivo" => "mercado.ultimo.memoria.vivo",
            "seco" => "mercado.ultimo.memoria.seco",
            _ => string.Empty,
        };

        /// <summary>
        /// Dirección real desde quien habla hasta el puesto que falta.
        /// El oeste es x negativa y el fondo es z creciente.
        /// </summary>
        public static string ClaveDireccion(Vector3 desde, Vector3 hacia, bool desdeEntrada)
        {
            if (desdeEntrada)
            {
                if (hacia.x < 0f)
                    return hacia.z >= ZFondoDeNave ? "mercado.ultimo.direccion.nave_oeste_fondo" : "mercado.ultimo.direccion.nave_oeste_entrada";
                return hacia.z >= ZFondoDeNave ? "mercado.ultimo.direccion.nave_este_fondo" : "mercado.ultimo.direccion.nave_este_entrada";
            }

            float dz = hacia.z - desde.z;
            if (desde.x < 0f == hacia.x < 0f)
                return dz >= 0f ? "mercado.ultimo.direccion.fila_fondo" : "mercado.ultimo.direccion.fila_entrada";
            if (Mathf.Abs(dz) < MargenMismaAltura)
                return "mercado.ultimo.direccion.enfrente";
            return dz >= 0f ? "mercado.ultimo.direccion.enfrente_fondo" : "mercado.ultimo.direccion.enfrente_entrada";
        }
    }
}
