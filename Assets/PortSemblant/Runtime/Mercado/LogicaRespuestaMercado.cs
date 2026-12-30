using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Reglas puras de la respuesta de quien vende, la caída de la hoja equivocada,
    /// la celebración única por puesto y el plazo máximo de progreso del Mercado de Hierro.
    /// </summary>
    public static class LogicaRespuestaMercado
    {
        public const float DuracionRespuestaVendedor = 3.0f;
        public const float DuracionFaseNegar = 1.15f;
        public const float DuracionFaseReducidaNegar = 1.35f;
        public const float DuracionGloboVendedor = 3.4f;
        public const float DuracionGloboPistaCelebracion = 4.2f;
        public const float RetrasoGloboPistaCelebracion = 0.55f;
        public const float DuracionSenalOficio = 3.2f;
        public const float DuracionCelebracionOficio = 3.8f;

        /// <summary>
        /// Plazo máximo jugable (en segundos, congelado en pausa) para distinguir un puesto con la hoja correcta
        /// cuando los compradores se atascan, no llegan o se van. Inferior a 12 s para cumplir el tope medido con holgura.
        /// </summary>
        public const float PlazoMaximoProgreso = 11.4f;

        /// <summary>Ventana visible previa al color para mostrar una acción de uso sustitutiva cuando falta comprador.</summary>
        public const float DuracionAccionSustitutiva = 1.2f;

        /// <summary>Duración mínima visible de la acción sustitutiva si la Silueta acaba de ser distraída pasado el plazo.</summary>
        public const float DuracionMinimaSustitutivaTrasSilueta = 0.45f;

        /// <summary>
        /// Distancia horizontal desde <c>PosicionFrente</c> alejándose de <c>PosicionLetreroMundo</c> al dejar la hoja:
        /// queda en el suelo junto al pie del puesto, a ~4,3 m del letrero (> <c>AlcanceColgar = 3,55 m</c> respecto al cartel)
        /// y a ~2,60 m de <c>PosicionFrente</c> (< 3,0 m en <c>PruebasMundo1</c>).
        /// </summary>
        public const float DistanciaDejadaDesdeFrente = 2.50f;

        static readonly string[] PuestosPrincipales = { "seco", "frito", "hielo", "vivo" };

        public static bool EsDibujoDePescado(string idDibujo) => idDibujo is "pez" or "pescado-en-agua" or "pescado-tendido" or "pez-salto";

        public static bool EsDibujoDePescadoNadando(string idDibujo) => idDibujo is "pez" or "pescado-en-agua" or "pez-salto";

        public static string ClaveRespuestaVendedor(string idSigno, bool esRepeticion, string idDibujo = null)
        {
            string raiz = idSigno switch
            {
                "seco" => "mercado.vendedor.seco",
                "frito" => "mercado.vendedor.frito",
                "hielo" => "mercado.vendedor.hielo",
                "vivo" => "mercado.vendedor.vivo",
                "umbral-cestas" => "mercado.vendedor.cestas",
                "toldos" => "mercado.vendedor.toldos",
                _ => string.Empty,
            };
            if (string.IsNullOrEmpty(raiz)) return string.Empty;
            if (esRepeticion) return raiz + ".corto";
            if (string.IsNullOrEmpty(idDibujo)) return raiz;

            // Solo usa las frases largas que mencionan pescado o estar nadando cuando la hoja colgada realmente lo es.
            bool fraseLargaCoherente = idSigno switch
            {
                "seco" => EsDibujoDePescado(idDibujo),
                "frito" => EsDibujoDePescadoNadando(idDibujo),
                "hielo" => EsDibujoDePescado(idDibujo),
                "toldos" => EsDibujoDePescado(idDibujo),
                _ => true,
            };
            return fraseLargaCoherente ? raiz : raiz + ".corto";
        }

        public static string ClavePistaOtroPuesto(string idSigno) => idSigno switch
        {
            "seco" => "mercado.vendedor.pista.seco",
            "frito" => "mercado.vendedor.pista.frito",
            "hielo" => "mercado.vendedor.pista.hielo",
            "vivo" => "mercado.vendedor.pista.vivo",
            _ => string.Empty,
        };

        /// <summary>
        /// Elige deterministamente (según la semilla de partida) OTRO puesto principal sin resolver
        /// para dejar caer su pista al celebrar un acierto. Nunca devuelve el recién resuelto ni uno ya rehecho.
        /// </summary>
        public static string ElegirOtroPuestoSinResolver(
            string idRecienResuelto,
            EstadoProgresoMercado progreso,
            string ultimoSugerido,
            int semilla)
        {
            var pendientes = new List<string>(4);
            for (int i = 0; i < PuestosPrincipales.Length; i++)
            {
                string id = PuestosPrincipales[i];
                if (string.Equals(id, idRecienResuelto, StringComparison.Ordinal)) continue;
                if (progreso.EstaPuestoPrincipalHecho(id)) continue;
                pendientes.Add(id);
            }

            if (pendientes.Count == 0) return string.Empty;
            if (pendientes.Count == 1) return pendientes[0];

            // Evita repetir la última pista sugerida cuando queda otra opción pendiente.
            if (!string.IsNullOrEmpty(ultimoSugerido))
            {
                for (int i = pendientes.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(pendientes[i], ultimoSugerido, StringComparison.Ordinal) && pendientes.Count > 1)
                        pendientes.RemoveAt(i);
                }
            }

            int hash = Math.Abs(semilla * 31 + (idRecienResuelto?.GetHashCode() ?? 0) * 17 + progreso.LetrerosHechos * 13);
            return pendientes[hash % pendientes.Count];
        }

        /// <summary>
        /// Con la Silueta despierta y en camino hacia este puesto principal, la hoja equivocada sirve de cebo
        /// y no se descuelga al terminar la respuesta de quien vende.
        /// </summary>
        public static bool DebeQuedarseComoCeboParaSilueta(
            bool siluetaActiva,
            EstadoSilueta estadoSilueta,
            bool amenazaEstePuesto,
            bool esPuestoPrincipal)
        {
            if (!siluetaActiva || !esPuestoPrincipal) return false;
            if (amenazaEstePuesto) return true;
            return estadoSilueta == EstadoSilueta.Despegando || estadoSilueta == EstadoSilueta.Patrullando;
        }

        /// <summary>
        /// Indica cuándo arrancar la acción visible de uso sustitutiva antes de que aparezca el color por plazo.
        /// </summary>
        public static bool DebeIniciarAccionSustitutiva(
            float tiempoJugableColgado,
            bool amenazadaPorSilueta,
            bool yaResueltoParaUso,
            bool faltanCompradores)
        {
            if (yaResueltoParaUso || amenazadaPorSilueta || !faltanCompradores) return false;
            return tiempoJugableColgado >= PlazoMaximoProgreso - DuracionAccionSustitutiva;
        }

        /// <summary>
        /// Comprueba si el puesto con hoja correcta debe distinguirse por plazo máximo,
        /// respetando siempre a la Silueta cuando amenaza y sin repetir un uso ya rehecho.
        /// </summary>
        public static bool DebeDistinguirsePorPlazo(
            float tiempoJugableColgado,
            bool amenazadaPorSilueta,
            bool yaResueltoParaUso)
        {
            if (yaResueltoParaUso || amenazadaPorSilueta) return false;
            return tiempoJugableColgado >= PlazoMaximoProgreso;
        }

        /// <summary>
        /// Garantiza que la acción de uso sustitutiva se haya visto antes de disparar el color por plazo.
        /// </summary>
        public static bool PuedeCompletarPlazoConSustitutiva(
            float tiempoJugableColgado,
            float tiempoSustitutiva,
            bool amenazadaPorSilueta,
            bool yaResueltoParaUso)
        {
            if (!DebeDistinguirsePorPlazo(tiempoJugableColgado, amenazadaPorSilueta, yaResueltoParaUso))
                return false;
            return tiempoSustitutiva >= DuracionMinimaSustitutivaTrasSilueta;
        }

        public static string ClaveCelebracion(string idSigno, string idPersona) =>
            $"{idSigno ?? string.Empty}|{idPersona ?? string.Empty}";

        public static bool IntentarRegistrarCelebracion(HashSet<string> registradas, string idSigno, string idPersona)
        {
            if (registradas == null || string.IsNullOrEmpty(idSigno)) return false;
            return registradas.Add(ClaveCelebracion(idSigno, idPersona));
        }

        /// <summary>
        /// Calcula el punto del suelo despejado al pie del mostrador donde cae la hoja equivocada:
        /// reposa plana en los adoquines (<c>y = 0,036 m</c>), desplazada ligeramente hacia el lado libre
        /// y fuera de <c>AlcanceColgar</c> respecto al letrero.
        /// </summary>
        public static Vector3 CalcularPosicionDejadaAlPie(Vector3 posLetrero, Vector3 posFrente, Vector3 posSoltarBase)
        {
            Vector3 desdeLetrero = posFrente - posLetrero;
            desdeLetrero.y = 0f;
            if (desdeLetrero.sqrMagnitude < 0.01f)
            {
                desdeLetrero = posSoltarBase - posFrente;
                desdeLetrero.y = 0f;
            }
            if (desdeLetrero.sqrMagnitude < 0.01f)
                desdeLetrero = posFrente.x < 0f ? Vector3.right : Vector3.left;

            desdeLetrero.Normalize();
            Vector3 lateral = Vector3.Cross(Vector3.up, desdeLetrero);
            // Desplaza 0,65 m hacia el costado para que no quede pegada a los pies ni al primer plano de la cámara.
            Vector3 destino = posFrente + desdeLetrero * (DistanciaDejadaDesdeFrente - 0.15f) + lateral * 0.65f;
            destino.y = 0.036f;
            return destino;
        }
    }
}
