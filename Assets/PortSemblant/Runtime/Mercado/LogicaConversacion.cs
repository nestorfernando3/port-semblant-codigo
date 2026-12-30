using System;

namespace PortSemblant.Mercado
{
    public enum EstadoConversacion
    {
        Inactiva = 0,
        Hablando = 1,
        PausadaPorJuego = 2,
        PausadaPorLejania = 3,
        Descansando = 4,
    }

    public enum EventoConversacion
    {
        Ninguno = 0,
        FraseIniciada = 1,
        Pausada = 2,
        Reanudada = 3,
        TerminadaPrimeraVez = 4,
        TerminadaRepeticion = 5,
    }

    /// <summary>
    /// Máquina de estados pura (sin dependencias de escena) para una conversación de recoveco:
    /// - Arranca a menos de 6,5 m con línea de paso.
    /// - Avanza frase a frase (2,4 s + 0,045 s/letra).
    /// - Si llega una frase del juego, espera sin perder el punto.
    /// - Si la figura se aleja a más de 9 m, calla y al volver retoma donde iba.
    /// - Al terminar añade una frase de ayuda verdadera si queda búsqueda pendiente y descansa 40 s.
    /// - La segunda vez dice solo la última frase (y ayuda si aún queda búsqueda pendiente).
    /// </summary>
    public sealed class LogicaConversacion
    {
        public const float DistanciaInicio = 6.5f;
        public const float DistanciaSilencio = 9.0f;
        public const float SegundosDescanso = 40.0f;

        readonly DefinicionConversacion definicion;

        EstadoConversacion estado = EstadoConversacion.Inactiva;
        int indiceActual;
        float tiempoRestanteFrase;
        float tiempoDescanso;
        bool yaOidaEntera;
        bool enFraseDeAyuda;
        string claveFraseActual = string.Empty;

        public DefinicionConversacion Definicion => definicion;
        public string IdCharla => definicion.IdCharla;
        public EstadoConversacion Estado => estado;
        public int IndiceFraseActual => indiceActual;
        public float TiempoRestanteFrase => tiempoRestanteFrase;
        public float TiempoDescansoRestante => tiempoDescanso;
        public bool YaOidaEntera => yaOidaEntera;
        public bool EnFraseDeAyuda => enFraseDeAyuda;
        public string ClaveFraseActual => estado == EstadoConversacion.Hablando ? claveFraseActual : string.Empty;
        public bool HablanteActualEsB => definicion.EsHablanteB(enFraseDeAyuda ? definicion.TotalFrases : indiceActual);
        public bool EstaActiva => estado == EstadoConversacion.Hablando;

        public LogicaConversacion(DefinicionConversacion definicion)
        {
            this.definicion = definicion ?? throw new ArgumentNullException(nameof(definicion));
        }

        public void RestaurarYaOida()
        {
            yaOidaEntera = true;
            estado = EstadoConversacion.Inactiva;
            indiceActual = 0;
            tiempoRestanteFrase = 0f;
            tiempoDescanso = 0f;
            enFraseDeAyuda = false;
            claveFraseActual = string.Empty;
        }

        public void Reiniciar()
        {
            yaOidaEntera = false;
            estado = EstadoConversacion.Inactiva;
            indiceActual = 0;
            tiempoRestanteFrase = 0f;
            tiempoDescanso = 0f;
            enFraseDeAyuda = false;
            claveFraseActual = string.Empty;
        }

        public EventoConversacion Avanzar(
            float dt,
            float distancia,
            bool hayLineaDePaso,
            bool juegoHablando,
            bool puedeOcuparGlobo,
            Func<string, string> resolverTexto,
            Func<string> elegirClaveAyuda) =>
            AvanzarInterno(dt, distancia, hayLineaDePaso, juegoHablando, puedeOcuparGlobo, resolverTexto, elegirClaveAyuda, null);

        /// <summary>Sobrecarga sin cierres por fotograma que recibe el selector parametrizado por IdCharla.</summary>
        public EventoConversacion Avanzar(
            float dt,
            float distancia,
            bool hayLineaDePaso,
            bool juegoHablando,
            bool puedeOcuparGlobo,
            Func<string, string> resolverTexto,
            Func<string, string> elegirClaveAyudaPorId) =>
            AvanzarInterno(dt, distancia, hayLineaDePaso, juegoHablando, puedeOcuparGlobo, resolverTexto, null, elegirClaveAyudaPorId);

        EventoConversacion AvanzarInterno(
            float dt,
            float distancia,
            bool hayLineaDePaso,
            bool juegoHablando,
            bool puedeOcuparGlobo,
            Func<string, string> resolverTexto,
            Func<string> elegirClaveAyuda,
            Func<string, string> elegirClaveAyudaPorId)
        {
            if (dt < 0f) dt = 0f;

            // 1. Si se aleja más de 9 m mientras habla o espera al juego, calla conservando dónde iba.
            if (distancia > DistanciaSilencio)
            {
                if (estado == EstadoConversacion.Hablando || estado == EstadoConversacion.PausadaPorJuego)
                {
                    estado = EstadoConversacion.PausadaPorLejania;
                    return EventoConversacion.Pausada;
                }
                if (estado == EstadoConversacion.Descansando)
                {
                    tiempoDescanso -= dt;
                    if (tiempoDescanso <= 0f)
                    {
                        tiempoDescanso = 0f;
                        estado = EstadoConversacion.Inactiva;
                    }
                }
                return EventoConversacion.Ninguno;
            }

            // 2. Descanso entre escuchas (40 s).
            if (estado == EstadoConversacion.Descansando)
            {
                tiempoDescanso -= dt;
                if (tiempoDescanso <= 0f)
                {
                    tiempoDescanso = 0f;
                    estado = EstadoConversacion.Inactiva;
                }
                else
                {
                    return EventoConversacion.Ninguno;
                }
            }

            // 3. Si manda el juego, la conversación espera sin perder su frase.
            if (juegoHablando)
            {
                if (estado == EstadoConversacion.Hablando)
                {
                    estado = EstadoConversacion.PausadaPorJuego;
                    return EventoConversacion.Pausada;
                }
                return EventoConversacion.Ninguno;
            }

            // 4. Reanudar tras pausa por frase del juego.
            if (estado == EstadoConversacion.PausadaPorJuego)
            {
                if (!puedeOcuparGlobo) return EventoConversacion.Ninguno;
                estado = EstadoConversacion.Hablando;
                return EventoConversacion.Reanudada;
            }

            // 5. Reanudar tras alejarse a más de 9 m cuando la figura vuelve a acercarse (< 6,5 m y con línea de paso).
            if (estado == EstadoConversacion.PausadaPorLejania)
            {
                if (distancia < DistanciaInicio && hayLineaDePaso && puedeOcuparGlobo)
                {
                    estado = EstadoConversacion.Hablando;
                    if (tiempoRestanteFrase < 0.8f)
                        tiempoRestanteFrase = Math.Max(tiempoRestanteFrase, 1.2f);
                    return EventoConversacion.Reanudada;
                }
                return EventoConversacion.Ninguno;
            }

            // 6. Inicio desde inactiva (< 6,5 m y con línea de paso).
            if (estado == EstadoConversacion.Inactiva)
            {
                if (distancia < DistanciaInicio && hayLineaDePaso && puedeOcuparGlobo && definicion.TotalFrases > 0)
                {
                    indiceActual = yaOidaEntera ? definicion.TotalFrases - 1 : 0;
                    enFraseDeAyuda = false;
                    claveFraseActual = definicion.ClaveFrase(indiceActual);
                    tiempoRestanteFrase = CalcularDuracion(claveFraseActual, resolverTexto);
                    estado = EstadoConversacion.Hablando;
                    return EventoConversacion.FraseIniciada;
                }
                return EventoConversacion.Ninguno;
            }

            // 7. En marcha: consume el tiempo de la frase actual y avanza al siguiente turno.
            if (estado == EstadoConversacion.Hablando)
            {
                if (!puedeOcuparGlobo)
                {
                    estado = EstadoConversacion.PausadaPorJuego;
                    return EventoConversacion.Pausada;
                }

                tiempoRestanteFrase -= dt;
                if (tiempoRestanteFrase > 0f) return EventoConversacion.Ninguno;

                if (!enFraseDeAyuda)
                {
                    indiceActual++;
                    if (indiceActual < definicion.TotalFrases)
                    {
                        claveFraseActual = definicion.ClaveFrase(indiceActual);
                        tiempoRestanteFrase = CalcularDuracion(claveFraseActual, resolverTexto);
                        return EventoConversacion.FraseIniciada;
                    }

                    // Al terminar el diálogo propio, si queda alguna búsqueda sin resolver, añade una frase de ayuda verdadera.
                    string claveAyuda = elegirClaveAyudaPorId != null
                        ? elegirClaveAyudaPorId(definicion.IdCharla)
                        : (elegirClaveAyuda != null ? elegirClaveAyuda() : string.Empty);
                    if (!string.IsNullOrEmpty(claveAyuda))
                    {
                        enFraseDeAyuda = true;
                        claveFraseActual = claveAyuda;
                        tiempoRestanteFrase = CalcularDuracion(claveFraseActual, resolverTexto);
                        return EventoConversacion.FraseIniciada;
                    }
                }

                // Conversación completa.
                bool eraPrimera = !yaOidaEntera;
                yaOidaEntera = true;
                enFraseDeAyuda = false;
                claveFraseActual = string.Empty;
                indiceActual = 0;
                tiempoRestanteFrase = 0f;
                tiempoDescanso = SegundosDescanso;
                estado = EstadoConversacion.Descansando;
                return eraPrimera ? EventoConversacion.TerminadaPrimeraVez : EventoConversacion.TerminadaRepeticion;
            }

            return EventoConversacion.Ninguno;
        }

        static float CalcularDuracion(string clave, Func<string, string> resolverTexto)
        {
            string texto = resolverTexto != null ? resolverTexto(clave) : clave;
            return DatosConversacionesMercado.CalcularDuracionFrase(texto);
        }
    }
}
