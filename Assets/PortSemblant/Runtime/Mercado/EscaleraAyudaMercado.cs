using System;
using PortSemblant.Marco;

namespace PortSemblant.Mercado
{
    public enum EscalonAyudaMercado
    {
        Ninguno = 0,
        IndicioAmbiental = 1,
        Comentario = 2,
        HiloInclinado = 3,
        IndicacionConcreta = 4,
        OfertaLocalizar = 5,
    }

    public enum EstadoOfertaLocalizar
    {
        Inactiva = 0,
        Ofrecida = 1,
        Aceptada = 2,
        Rechazada = 3,
    }

    public enum SituacionAyudaMercado
    {
        Ninguna = 0,
        SiluetaEnCamino = 1,
        PezCualquieraEnMano = 2,
        HojaBuenaEnMano = 3,
        DibujoUtilSuelto = 4,
        BusquedaAbierta = 5,
        SalidaAbierta = 6,
    }

    public readonly struct PasoAyudaResultado
    {
        public readonly EscalonAyudaMercado Escalon;
        public readonly bool EmitirPulsoAmbiental;
        public readonly bool EmitirComentario;
        public readonly bool HiloInclinadoActivo;
        public readonly bool IndicacionConcretaActiva;
        public readonly bool OfertaLocalizarActiva;
        public readonly bool SenalarLugarActivo;

        public PasoAyudaResultado(
            EscalonAyudaMercado escalon,
            bool emitirPulsoAmbiental,
            bool emitirComentario,
            bool hiloInclinadoActivo,
            bool indicacionConcretaActiva,
            bool ofertaLocalizarActiva,
            bool senalarLugarActivo)
        {
            Escalon = escalon;
            EmitirPulsoAmbiental = emitirPulsoAmbiental;
            EmitirComentario = emitirComentario;
            HiloInclinadoActivo = hiloInclinadoActivo;
            IndicacionConcretaActiva = indicacionConcretaActiva;
            OfertaLocalizarActiva = ofertaLocalizarActiva;
            SenalarLugarActivo = senalarLugarActivo;
        }
    }

    /// <summary>
    /// Escalera única y progresiva de ayuda del Mercado de Hierro en tiempo jugable sin avance real:
    /// 30 s indicio ambiental, 60 s comentario cercano, 120 s hilo inclinado, 180 s indicación concreta
    /// con control real y 300 s oferta voluntaria de localizar (solo señala si se acepta).
    /// </summary>
    public sealed class EscaleraAyudaMercado
    {
        public const float SegundosIndicioAmbiental = 30.0f;
        public const float SegundosComentario = 60.0f;
        public const float SegundosHilo = 120.0f;
        public const float SegundosIndicacion = 180.0f;
        public const float SegundosOfertaLocalizar = 300.0f;
        public const float IntervaloPulsoAmbiental = 11.0f;

        float tiempoSinAvance;
        float relojPulsoAmbiental;
        EstadoOfertaLocalizar estadoOferta = EstadoOfertaLocalizar.Inactiva;
        string ultimaHuellaContexto = string.Empty;
        bool pulsoInicialEmitido;
        bool comentarioEmitidoEnContexto;
        ModoAyudaMercado ultimoModo = ModoAyudaMercado.Completa;

        public float TiempoSinAvance => tiempoSinAvance;
        public EstadoOfertaLocalizar EstadoOferta => estadoOferta;
        public int PulsosAmbientalesEmitidos { get; private set; }
        public int ComentariosEmitidos { get; private set; }

        public EscalonAyudaMercado EscalonActual => CalcularEscalon(tiempoSinAvance, ultimoModo);
        public bool HiloInclinadoActivo => ultimoModo == ModoAyudaMercado.Completa && tiempoSinAvance >= SegundosHilo;
        public bool IndicacionConcretaActiva =>
            ultimoModo == ModoAyudaMercado.Completa &&
            tiempoSinAvance >= SegundosIndicacion &&
            estadoOferta == EstadoOfertaLocalizar.Inactiva;
        public bool OfertaLocalizarActiva =>
            ultimoModo == ModoAyudaMercado.Completa &&
            tiempoSinAvance >= SegundosOfertaLocalizar &&
            estadoOferta == EstadoOfertaLocalizar.Ofrecida;
        public bool SenalarLugarActivo =>
            ultimoModo == ModoAyudaMercado.Completa &&
            tiempoSinAvance >= SegundosOfertaLocalizar &&
            estadoOferta == EstadoOfertaLocalizar.Aceptada;

        public static EscalonAyudaMercado CalcularEscalon(float segundos, ModoAyudaMercado modo)
        {
            if (modo == ModoAyudaMercado.Ninguna || segundos < SegundosIndicioAmbiental)
                return EscalonAyudaMercado.Ninguno;
            if (modo == ModoAyudaMercado.SoloAmbiental)
                return EscalonAyudaMercado.IndicioAmbiental;
            if (segundos >= SegundosOfertaLocalizar) return EscalonAyudaMercado.OfertaLocalizar;
            if (segundos >= SegundosIndicacion) return EscalonAyudaMercado.IndicacionConcreta;
            if (segundos >= SegundosHilo) return EscalonAyudaMercado.HiloInclinado;
            if (segundos >= SegundosComentario) return EscalonAyudaMercado.Comentario;
            return EscalonAyudaMercado.IndicioAmbiental;
        }

        public void Reiniciar()
        {
            RegistrarAvanceReal();
            PulsosAmbientalesEmitidos = 0;
            ComentariosEmitidos = 0;
        }

        public void RegistrarAvanceReal()
        {
            tiempoSinAvance = 0f;
            relojPulsoAmbiental = 0f;
            estadoOferta = EstadoOfertaLocalizar.Inactiva;
            ultimaHuellaContexto = string.Empty;
            pulsoInicialEmitido = false;
            comentarioEmitidoEnContexto = false;
        }

        public bool AceptarOferta()
        {
            if (ultimoModo != ModoAyudaMercado.Completa || estadoOferta != EstadoOfertaLocalizar.Ofrecida)
                return false;
            estadoOferta = EstadoOfertaLocalizar.Aceptada;
            return true;
        }

        public bool RechazarOferta()
        {
            if (estadoOferta != EstadoOfertaLocalizar.Ofrecida)
                return false;
            estadoOferta = EstadoOfertaLocalizar.Rechazada;
            return true;
        }

        public PasoAyudaResultado Avanzar(float dt, bool relojPausado, ModoAyudaMercado modo, string huellaContexto)
        {
            if (dt < 0f) dt = 0f;
            huellaContexto ??= string.Empty;

            // Si se desactiva la ayuda completa a mitad de juego, retira cualquier oferta o localización en curso.
            if (modo != ModoAyudaMercado.Completa && estadoOferta != EstadoOfertaLocalizar.Inactiva)
                estadoOferta = EstadoOfertaLocalizar.Inactiva;

            bool cambioDeModo = modo != ultimoModo;
            ultimoModo = modo;

            if (relojPausado)
            {
                return new PasoAyudaResultado(
                    EscalonActual,
                    emitirPulsoAmbiental: false,
                    emitirComentario: false,
                    hiloInclinadoActivo: false,
                    indicacionConcretaActiva: false,
                    ofertaLocalizarActiva: false,
                    senalarLugarActivo: false);
            }

            tiempoSinAvance += dt;

            if (modo == ModoAyudaMercado.Ninguna)
            {
                return new PasoAyudaResultado(
                    EscalonAyudaMercado.Ninguno,
                    emitirPulsoAmbiental: false,
                    emitirComentario: false,
                    hiloInclinadoActivo: false,
                    indicacionConcretaActiva: false,
                    ofertaLocalizarActiva: false,
                    senalarLugarActivo: false);
            }

            bool cambioContexto = !string.IsNullOrEmpty(huellaContexto) &&
                                  !string.Equals(huellaContexto, ultimaHuellaContexto, StringComparison.Ordinal);
            if (cambioContexto)
            {
                ultimaHuellaContexto = huellaContexto;
                comentarioEmitidoEnContexto = false;
                if (tiempoSinAvance >= SegundosIndicioAmbiental)
                    relojPulsoAmbiental = 0f;
            }

            if (cambioDeModo && modo == ModoAyudaMercado.Completa)
                comentarioEmitidoEnContexto = false;

            if (modo == ModoAyudaMercado.Completa &&
                tiempoSinAvance >= SegundosOfertaLocalizar &&
                estadoOferta == EstadoOfertaLocalizar.Inactiva)
            {
                estadoOferta = EstadoOfertaLocalizar.Ofrecida;
            }

            bool emitirPulso = false;
            if (tiempoSinAvance >= SegundosIndicioAmbiental)
            {
                if (!pulsoInicialEmitido)
                {
                    pulsoInicialEmitido = true;
                    relojPulsoAmbiental = IntervaloPulsoAmbiental;
                    emitirPulso = true;
                    PulsosAmbientalesEmitidos++;
                }
                else
                {
                    relojPulsoAmbiental -= dt;
                    if (relojPulsoAmbiental <= 0f)
                    {
                        relojPulsoAmbiental = IntervaloPulsoAmbiental;
                        emitirPulso = true;
                        PulsosAmbientalesEmitidos++;
                    }
                }
            }

            // Una sola voz a la vez: el comentario cercano solo suena entre 60 s y 180 s (antes de la indicación o la oferta).
            bool emitirComentario = false;
            if (modo == ModoAyudaMercado.Completa &&
                tiempoSinAvance >= SegundosComentario &&
                tiempoSinAvance < SegundosIndicacion &&
                !comentarioEmitidoEnContexto)
            {
                comentarioEmitidoEnContexto = true;
                emitirComentario = true;
                ComentariosEmitidos++;
            }

            return new PasoAyudaResultado(
                EscalonActual,
                emitirPulsoAmbiental: emitirPulso,
                emitirComentario: emitirComentario,
                hiloInclinadoActivo: HiloInclinadoActivo,
                indicacionConcretaActiva: IndicacionConcretaActiva,
                ofertaLocalizarActiva: OfertaLocalizarActiva,
                senalarLugarActivo: SenalarLugarActivo);
        }
    }
}
