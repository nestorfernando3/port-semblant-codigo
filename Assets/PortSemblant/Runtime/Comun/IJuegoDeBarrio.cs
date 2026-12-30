using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Comun
{
    /// <summary>
    /// Referencias y servicios compartidos que <see cref="GestorDeMundo"/> entrega al juego de un barrio
    /// al activarlo en la calle.
    /// </summary>
    public sealed class ContextoDeBarrio
    {
        public GestorDeMundo Gestor { get; }
        public DatosDeMundo DatosMundo { get; }
        public CamaraCompuesta Camara { get; }
        public Camera CamaraEscena { get; }
        public FiguraEterea Figura { get; }
        public MovimientoFigura Movimiento { get; }
        public HiloDeTinta Hilo { get; }
        public ControlDeLinea ControlLinea { get; }
        public ServicioAyudaDeBarrio AyudaProgresiva { get; }
        public AvisoAccionDeBarrio AvisoAccion { get; }
        public GloboDePapelComun Globos { get; }
        public CapacidadesDeLinea CapacidadesLinea { get; internal set; }
        public int Semilla { get; internal set; }

        public ContextoDeBarrio(
            GestorDeMundo gestor,
            DatosDeMundo datosMundo,
            CamaraCompuesta camara,
            Camera camaraEscena,
            FiguraEterea figura,
            MovimientoFigura movimiento,
            HiloDeTinta hilo,
            ControlDeLinea controlLinea,
            ServicioAyudaDeBarrio ayudaProgresiva,
            AvisoAccionDeBarrio avisoAccion,
            GloboDePapelComun globos,
            CapacidadesDeLinea capacidadesLinea,
            int semilla)
        {
            Gestor = gestor;
            DatosMundo = datosMundo;
            Camara = camara;
            CamaraEscena = camaraEscena;
            Figura = figura;
            Movimiento = movimiento;
            Hilo = hilo;
            ControlLinea = controlLinea;
            AyudaProgresiva = ayudaProgresiva;
            AvisoAccion = avisoAccion;
            Globos = globos;
            CapacidadesLinea = capacidadesLinea;
            Semilla = semilla;
        }

        public bool PuedeUsarAccion(AccionDeLinea accion) =>
            AprendizajeDeLinea.EstaAprendida(CapacidadesLinea, accion);

        public bool EstaSignoRehecho(string idSigno)
        {
            if (!Gestor || string.IsNullOrWhiteSpace(idSigno)) return false;
            SignoEnEscena s = Gestor.BuscarSignoEnEscena(idSigno);
            if (s && s.EstaRehecho) return true;
            return Gestor.TryObtenerSignoGramatica(idSigno, out Signo g) &&
                   Gestor.Gramatica != null &&
                   Gestor.Gramatica.SignosRehechos.ContainsKey(g);
        }

        /// <summary>
        /// Rehace un signo del mundo activo pasando íntegramente por <see cref="GramaticaDelSigno"/>
        /// (forma, cosa y uso, con ambos usos y paletas en el signo clave), dispara color, salida y guardado.
        /// </summary>
        public bool RehacerSigno(
            string idSigno,
            string idForma,
            string idPersona,
            out ResultadoDeSoltar resultado,
            string idCosa = null,
            IReadOnlyList<string> idsPartesUnidas = null,
            IReadOnlyList<string> idsNombresRespaldados = null,
            bool permitirRelectura = true)
        {
            resultado = null;
            return Gestor && Gestor.RehacerSignoDesdeBarrio(
                idSigno,
                idForma,
                idPersona,
                out resultado,
                idCosa,
                idsPartesUnidas,
                idsNombresRespaldados,
                permitirRelectura);
        }

        public void NotificarAccionDeLinea(AccionDeLinea accion, Vector3 puntoMundo)
        {
            if (Gestor) Gestor.NotificarAccionDeLinea(accion, puntoMundo);
        }

        public void GuardarEstado()
        {
            if (Gestor) Gestor.GuardarProgreso();
        }
    }

    /// <summary>
    /// Contrato común para el juego en la calle de cada barrio (Almacenes, El Pasaje, Ciudad Alta y Barrio Viejo).
    /// Hereda <see cref="IObjetivoDeBarrio"/> para alimentar automáticamente a <see cref="Marco.TarjetaDeObjetivo"/>.
    /// </summary>
    public interface IJuegoDeBarrio : IObjetivoDeBarrio
    {
        int OrdenMundo { get; }

        /// <summary>Acción propia que aprende la línea en este barrio (Beber, Enmarcar, Invitar o Soltar).</summary>
        AccionDeLinea AccionPrincipal { get; }

        bool Activo { get; }
        bool Listo { get; }
        int SemillaActiva { get; }

        /// <summary>
        /// Si es verdadero, la entrada manual al cuadro quieto clásico queda desactivada mientras este barrio juega en la calle.
        /// Un barrio puede devolver falso temporalmente si desea permitir el cuadro de un signo concreto.
        /// </summary>
        bool BloquearEncuadreManual { get; }

        /// <summary>Segundos transcurridos desde la última respuesta observable del mundo.</summary>
        float TiempoDesdeUltimaRespuesta { get; }

        /// <summary>Tramo más largo sin respuesta observable del mundo durante la sesión en este barrio.</summary>
        float MayorTramoSinRespuesta { get; }

        /// <summary>Segundos de juego activos sin avance real (alineado con la escalera de ayuda).</summary>
        float TiempoSinAvance { get; }

        /// <summary>Número de escenas explicativas emitidas ante errores (sin castigo ni atasco).</summary>
        int EscenasDeErrorEmitidas { get; }

        void ActivarEnMundo(ContextoDeBarrio contexto);

        void DesactivarEnMundo();

        void ActualizarJuegoDeBarrio(float dt, bool bloqueado);

        /// <summary>Reinicia la disposición variable del barrio con una semilla determinista (pruebas y pilotos).</summary>
        void ReiniciarConSemilla(int semilla);

        /// <summary>
        /// Recibe las acciones del botón unificado de la línea en la calle.
        /// Devuelve verdadero si el barrio consumió la acción.
        /// </summary>
        bool IntentarEjecutarAccionDeLinea(SolicitudAccionDeLinea solicitud);

        /// <summary>Serializa a JSON el estado propio del barrio (sin duplicar <see cref="SignoGuardado"/>).</summary>
        string SerializarEstadoBarrio();

        /// <summary>Restaura el estado propio del barrio tras cargar, continuar o empezar de nuevo (cadena vacía).</summary>
        void RestaurarEstadoBarrio(string estadoJson, DatosDeProgreso progreso);

        event Action<SignoEnEscena, ResultadoDeSoltar> AlRehacerSignoEnBarrio;
        event Action<string> AlEmitirEscenaDeError;
    }
}
