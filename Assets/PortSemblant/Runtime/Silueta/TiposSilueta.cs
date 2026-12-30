using System;
using UnityEngine;

namespace PortSemblant.Silueta
{
    /// <summary>
    /// Modos de comportamiento que los barrios 2 a 5 activan sobre el mismo cuerpo impreso de la Silueta.
    /// En el Mercado (mundo 1) sigue aplazada por decisión anterior y no existe modo activo para él.
    /// </summary>
    public enum ModoSilueta
    {
        Inactiva = 0,
        HuellasAlmacenes = 2,
        RecortePasaje = 3,
        FirmasCiudadAlta = 4,
        EcoBarrioViejo = 5,
    }

    /// <summary>Estado operativo actual de la Silueta en escena. Nunca ataca ni produce derrota.</summary>
    public enum EstadoActividadSilueta
    {
        EnCartel = 0,
        Despegando = 1,
        Caminando = 2,
        Actuando = 3,
        Distraida = 4,
        Retirandose = 5,
    }

    /// <summary>Orientación de la lámina plana respecto a la dirección de marcha de la raíz.</summary>
    public enum OrientacionVisualSilueta
    {
        /// <summary>Camina de perfil: el plano impreso corre a lo largo del avance con el brazo delante.</summary>
        DePerfil = 0,
        /// <summary>Se muestra de frente como cartel plano recortado.</summary>
        DeFrente = 1,
        /// <summary>Ángulo intermedio legible al actuar frente a una placa o marco.</summary>
        TresCuartos = 2,
    }

    /// <summary>Eventos discretos que la Silueta anuncia para que el sistema de sonido responda por barrio.</summary>
    public enum TipoEventoSonidoSilueta
    {
        Despegar = 0,
        Paso = 1,
        HuellaImpresa = 2,
        RecorteMarco = 3,
        FirmaImpresa = 4,
        EcoPaso = 5,
        EcoGesto = 6,
        ChoqueConCopia = 7,
        Retirada = 8,
    }

    /// <summary>Lado del marco callejero sobre el que la Silueta aplica un recorte en El Pasaje.</summary>
    public enum LadoDeMarco
    {
        Izquierdo = 0,
        Derecho = 1,
        Superior = 2,
        Inferior = 3,
    }

    /// <summary>Gestos reproducibles con retraso en el Barrio Viejo.</summary>
    public enum TipoGestoEco
    {
        Ninguno = 0,
        Paso = 1,
        Tirar = 2,
        MarcarRitmo = 3,
        Colgar = 4,
        Sostener = 5,
        Pose = 6,
        SoltarLinea = 7,
    }

    /// <summary>Carga de evento sonoro emitida por la Silueta en cada barrio. Nunca contiene texto visible.</summary>
    public readonly struct EventoSonidoSilueta
    {
        public readonly ModoSilueta Modo;
        public readonly int OrdenMundo;
        public readonly TipoEventoSonidoSilueta Tipo;
        public readonly Vector3 Posicion;
        public readonly float Intensidad;
        public readonly string Etiqueta;
        public readonly bool MovimientoReducido;

        public EventoSonidoSilueta(
            ModoSilueta modo,
            TipoEventoSonidoSilueta tipo,
            Vector3 posicion,
            float intensidad = 1f,
            string etiqueta = null,
            bool movimientoReducido = false)
        {
            Modo = modo;
            OrdenMundo = ReglasSilueta.OrdenDeMundo(modo);
            Tipo = tipo;
            Posicion = posicion;
            Intensidad = Mathf.Clamp01(intensidad);
            Etiqueta = etiqueta ?? string.Empty;
            MovimientoReducido = movimientoReducido;
        }
    }

    /// <summary>Reglas invariantes de la Silueta: bloqueo en Mercado, tintas de catálogo y círculo cerrado.</summary>
    public static class ReglasSilueta
    {
        /// <summary>El Mercado (mundo 1) mantiene la Silueta aplazada por decisión anterior.</summary>
        public const int OrdenMundoMercado = 1;
        public const float GrosorLaminaMetros = 0.048f;
        public const float AlturaTotalMetros = 1.94f;
        public const float AperturaCirculoSiempreCerrado = 0f;

        public static bool PermitidaEnMundo(int ordenMundo) => ordenMundo >= 2 && ordenMundo <= 5;

        public static ModoSilueta ModoParaMundo(int ordenMundo) => ordenMundo switch
        {
            2 => ModoSilueta.HuellasAlmacenes,
            3 => ModoSilueta.RecortePasaje,
            4 => ModoSilueta.FirmasCiudadAlta,
            5 => ModoSilueta.EcoBarrioViejo,
            _ => ModoSilueta.Inactiva,
        };

        public static int OrdenDeMundo(ModoSilueta modo) => modo switch
        {
            ModoSilueta.HuellasAlmacenes => 2,
            ModoSilueta.RecortePasaje => 3,
            ModoSilueta.FirmasCiudadAlta => 4,
            ModoSilueta.EcoBarrioViejo => 5,
            _ => 0,
        };

        /// <summary>Comprueba si un color coincide exactamente con una de las cuatro tintas de PaletaImpresa.</summary>
        public static bool EsTintaImpresaValida(Color color, float tolerancia = 0.02f) =>
            ColorCercano(color, PaletaImpresa.Carmin, tolerancia)
            || ColorCercano(color, PaletaImpresa.Mostaza, tolerancia)
            || ColorCercano(color, PaletaImpresa.Crema, tolerancia)
            || ColorCercano(color, PaletaImpresa.Negro, tolerancia);

        static bool ColorCercano(Color a, Color b, float tol) =>
            Mathf.Abs(a.r - b.r) <= tol
            && Mathf.Abs(a.g - b.g) <= tol
            && Mathf.Abs(a.b - b.b) <= tol;
    }

    /// <summary>Contrato mínimo que cualquier barrio (2 a 5) usa para activar y consultar a la Silueta.</summary>
    public interface ISiluetaDeBarrio
    {
        ModoSilueta ModoActual { get; }
        EstadoActividadSilueta Estado { get; }
        bool Activa { get; }
        bool CirculoCerrado { get; }
        bool MovimientoReducido { get; }
        bool ContrasteAlto { get; }
        Vector3 Posicion { get; }
        Vector3 DireccionPerfil { get; }

        /// <summary>Activa el comportamiento del mundo indicado (2 a 5). Devuelve false en mundo 1 (Mercado).</summary>
        bool ActivarParaMundo(int ordenMundo, Vector3 posicionInicial, Vector3 direccionInicial);

        /// <summary>Activa un modo concreto de los barrios 2 a 5. Devuelve false si es Inactiva.</summary>
        bool ActivarModo(ModoSilueta modo, Vector3 posicionInicial, Vector3 direccionInicial);

        void Desactivar();
        void Retirar();
        void Avanzar(float dt);

        event Action<EventoSonidoSilueta> AlEmitirEventoSonido;
        event Action<EstadoActividadSilueta, EstadoActividadSilueta> AlCambiarEstado;
    }

    /// <summary>Interfaz común para los cuatro comportamientos puros de la Silueta.</summary>
    public interface IComportamientoSilueta
    {
        ModoSilueta Modo { get; }
        EstadoActividadSilueta Estado { get; }
        Vector3 Posicion { get; }
        Vector3 Direccion { get; }
        bool EnAccion { get; }
        float ProgresoAccion { get; }
        float VelocidadActual { get; }

        void Reiniciar(Vector3 posicionInicial, Vector3 direccionInicial);
        void Avanzar(float dt, bool movimientoReducido, Action<EventoSonidoSilueta> emitirSonido);
        void SolicitarRetirada();
    }
}
