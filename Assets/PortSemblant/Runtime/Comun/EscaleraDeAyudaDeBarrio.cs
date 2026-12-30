using System;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Comun
{
    public enum EscalonDeAyudaDeBarrio
    {
        Ninguno = 0,
        IndicioAmbiental = 1,
        Comentario = 2,
        HiloInclinado = 3,
        IndicacionConcreta = 4,
        OfertaLocalizar = 5,
    }

    public enum EstadoOfertaDeBarrio
    {
        Inactiva = 0,
        Ofrecida = 1,
        Aceptada = 2,
        Rechazada = 3,
    }

    public readonly struct PasoDeAyudaDeBarrio
    {
        public readonly EscalonDeAyudaDeBarrio Escalon;
        public readonly bool EmitirPulsoAmbiental;
        public readonly bool EmitirComentario;
        public readonly bool HiloInclinadoActivo;
        public readonly bool IndicacionConcretaActiva;
        public readonly bool OfertaLocalizarActiva;
        public readonly bool SenalarLugarActivo;

        public PasoDeAyudaDeBarrio(
            EscalonDeAyudaDeBarrio escalon,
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
    /// Descripción del punto de ayuda actual de un barrio (sin revelar su ubicación en la tarjeta salvo
    /// aceptación voluntaria de la oferta).
    /// </summary>
    public struct ContextoDeAyudaDeBarrio
    {
        public string Huella;
        public string ClaveComentario;
        public string ClaveIndicacion;
        public string ClaveZona;
        public Transform DestinoTransform;
        public Vector3 DestinoMundo;
        public bool TieneDestino;
        public Transform AnclaComentario;

        public bool EsValido =>
            !string.IsNullOrEmpty(Huella) ||
            !string.IsNullOrEmpty(ClaveComentario) ||
            !string.IsNullOrEmpty(ClaveIndicacion) ||
            TieneDestino ||
            DestinoTransform != null;
    }

    /// <summary>
    /// Escalera progresiva y opcional reutilizable en los barrios 2 a 5, con la misma cadencia
    /// contrastada en el Mercado: 30 s indicio ambiental, 60 s comentario cercano, 120 s hilo inclinado,
    /// 180 s indicación concreta y 300 s oferta voluntaria de localizar (solo señala si se acepta).
    /// Respeta <see cref="ModoAyudaMercado"/> (<c>Completa</c>, <c>SoloAmbiental</c>, <c>Ninguna</c>).
    /// </summary>
    public sealed class EscaleraDeAyudaDeBarrio
    {
        public const float SegundosIndicioAmbiental = 30.0f;
        public const float SegundosComentario = 60.0f;
        public const float SegundosHilo = 120.0f;
        public const float SegundosIndicacion = 180.0f;
        public const float SegundosOfertaLocalizar = 300.0f;
        public const float IntervaloPulsoAmbiental = 11.0f;

        float tiempoSinAvance;
        float relojPulsoAmbiental;
        EstadoOfertaDeBarrio estadoOferta = EstadoOfertaDeBarrio.Inactiva;
        string ultimaHuellaContexto = string.Empty;
        bool pulsoInicialEmitido;
        bool comentarioEmitidoEnContexto;
        ModoAyudaMercado ultimoModo = ModoAyudaMercado.Completa;

        public float TiempoSinAvance => tiempoSinAvance;
        public EstadoOfertaDeBarrio EstadoOferta => estadoOferta;
        public int PulsosAmbientalesEmitidos { get; private set; }
        public int ComentariosEmitidos { get; private set; }

        public EscalonDeAyudaDeBarrio EscalonActual => CalcularEscalon(tiempoSinAvance, ultimoModo);
        public bool HiloInclinadoActivo => ultimoModo == ModoAyudaMercado.Completa && tiempoSinAvance >= SegundosHilo;
        public bool IndicacionConcretaActiva =>
            ultimoModo == ModoAyudaMercado.Completa &&
            tiempoSinAvance >= SegundosIndicacion &&
            estadoOferta == EstadoOfertaDeBarrio.Inactiva;
        public bool OfertaLocalizarActiva =>
            ultimoModo == ModoAyudaMercado.Completa &&
            tiempoSinAvance >= SegundosOfertaLocalizar &&
            estadoOferta == EstadoOfertaDeBarrio.Ofrecida;
        public bool SenalarLugarActivo =>
            ultimoModo == ModoAyudaMercado.Completa &&
            tiempoSinAvance >= SegundosOfertaLocalizar &&
            estadoOferta == EstadoOfertaDeBarrio.Aceptada;

        public static EscalonDeAyudaDeBarrio CalcularEscalon(float segundos, ModoAyudaMercado modo)
        {
            if (modo == ModoAyudaMercado.Ninguna || segundos < SegundosIndicioAmbiental)
                return EscalonDeAyudaDeBarrio.Ninguno;
            if (modo == ModoAyudaMercado.SoloAmbiental)
                return EscalonDeAyudaDeBarrio.IndicioAmbiental;
            if (segundos >= SegundosOfertaLocalizar) return EscalonDeAyudaDeBarrio.OfertaLocalizar;
            if (segundos >= SegundosIndicacion) return EscalonDeAyudaDeBarrio.IndicacionConcreta;
            if (segundos >= SegundosHilo) return EscalonDeAyudaDeBarrio.HiloInclinado;
            if (segundos >= SegundosComentario) return EscalonDeAyudaDeBarrio.Comentario;
            return EscalonDeAyudaDeBarrio.IndicioAmbiental;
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
            estadoOferta = EstadoOfertaDeBarrio.Inactiva;
            ultimaHuellaContexto = string.Empty;
            pulsoInicialEmitido = false;
            comentarioEmitidoEnContexto = false;
        }

        public bool AceptarOferta()
        {
            if (ultimoModo != ModoAyudaMercado.Completa || estadoOferta != EstadoOfertaDeBarrio.Ofrecida)
                return false;
            estadoOferta = EstadoOfertaDeBarrio.Aceptada;
            return true;
        }

        public bool RechazarOferta()
        {
            if (estadoOferta != EstadoOfertaDeBarrio.Ofrecida)
                return false;
            estadoOferta = EstadoOfertaDeBarrio.Rechazada;
            return true;
        }

        public PasoDeAyudaDeBarrio Avanzar(float dt, bool relojPausado, ModoAyudaMercado modo, string huellaContexto)
        {
            if (dt < 0f) dt = 0f;
            huellaContexto ??= string.Empty;

            if (modo != ModoAyudaMercado.Completa && estadoOferta != EstadoOfertaDeBarrio.Inactiva)
                estadoOferta = EstadoOfertaDeBarrio.Inactiva;

            bool cambioDeModo = modo != ultimoModo;
            ultimoModo = modo;

            if (relojPausado)
            {
                return new PasoDeAyudaDeBarrio(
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
                return new PasoDeAyudaDeBarrio(
                    EscalonDeAyudaDeBarrio.Ninguno,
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
                estadoOferta == EstadoOfertaDeBarrio.Inactiva)
            {
                estadoOferta = EstadoOfertaDeBarrio.Ofrecida;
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

            return new PasoDeAyudaDeBarrio(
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
