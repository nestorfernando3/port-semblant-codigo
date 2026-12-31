using System;
using System.Collections.Generic;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Comun
{
    /// <summary>
    /// Clase base opcional para los juegos de los barrios 2 a 5.
    /// Gestiona el enlace con <see cref="ContextoDeBarrio"/>, la telemetría de respuesta del mundo
    /// (regla de menos de 20 s sin respuesta), la ayuda progresiva compartida, el aviso contextual de la
    /// línea, los globos de papel y la notificación a <see cref="Marco.TarjetaDeObjetivo"/> y a la gramática.
    /// Cada barrio solo implementa sus reglas propias.
    /// </summary>
    public abstract class JuegoDeBarrioBase : MonoBehaviour, IJuegoDeBarrio
    {
        static readonly List<JuegoDeBarrioBase> instancias = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarInstancias() => instancias.Clear();

        public static IJuegoDeBarrio BuscarInstanciaPorMundo(string idMundo)
        {
            if (string.IsNullOrWhiteSpace(idMundo)) return null;
            for (int i = instancias.Count - 1; i >= 0; i--)
            {
                JuegoDeBarrioBase inst = instancias[i];
                if (!inst)
                {
                    instancias.RemoveAt(i);
                    continue;
                }
                if (inst.isActiveAndEnabled && string.Equals(inst.IdMundo, idMundo, StringComparison.Ordinal))
                    return inst;
            }
            return null;
        }

        float tiempoSinAvanceLocal;

        protected ContextoDeBarrio Contexto { get; private set; }
        public bool Activo { get; private set; }
        public virtual bool Listo => Activo && Contexto != null;
        public int SemillaActiva { get; protected set; }
        public float TiempoDesdeUltimaRespuesta { get; private set; }
        public float MayorTramoSinRespuesta { get; private set; }
        public float TiempoSinAvance => Contexto?.AyudaProgresiva != null
            ? Mathf.Max(tiempoSinAvanceLocal, Contexto.AyudaProgresiva.Escalera.TiempoSinAvance)
            : tiempoSinAvanceLocal;
        public int EscenasDeErrorEmitidas { get; private set; }

        public abstract string IdMundo { get; }
        public abstract int OrdenMundo { get; }
        public virtual AccionDeLinea AccionPrincipal => AprendizajeDeLinea.AccionPropiaDeOrden(OrdenMundo);
        public virtual bool BloquearEncuadreManual => true;

        public abstract string ClaveObjetivo { get; }
        public abstract string ClaveAhora { get; }
        public abstract int Hechos { get; }
        public abstract int Total { get; }
        public virtual bool Terminado => Contexto?.Gestor && Contexto.Gestor.PuedeAbrirSalida();

        /// <summary>
        /// La tarjeta nunca señala dónde está lo buscado mientras se investiga: solo señala la salida abierta
        /// o el lugar si quien juega aceptó de forma voluntaria la oferta de la ayuda progresiva.
        /// </summary>
        public virtual Transform LugarSenalado
        {
            get
            {
                if (Terminado && Contexto?.Gestor && Contexto.Gestor.SalidaActiva)
                    return Contexto.Gestor.SalidaActiva.transform;
                if (Contexto?.AyudaProgresiva && Contexto.AyudaProgresiva.LocalizacionAceptada)
                    return Contexto.AyudaProgresiva.LugarSenaladoSiAceptado;
                return null;
            }
        }

        public event Action AlCambiar;
        public event Action<SignoEnEscena, ResultadoDeSoltar> AlRehacerSignoEnBarrio;
        public event Action<string> AlEmitirEscenaDeError;

        protected virtual void OnEnable()
        {
            if (!instancias.Contains(this)) instancias.Add(this);
        }

        protected virtual void Start()
        {
            if (!instancias.Contains(this)) instancias.Add(this);
            if (Activo) return;
            GestorDeMundo gestor = GestorDeMundo.Instancia ? GestorDeMundo.Instancia : FindAnyObjectByType<GestorDeMundo>();
            if (gestor && gestor.Listo && gestor.MundoActivo &&
                string.Equals(gestor.MundoActivo.idMundo, IdMundo, StringComparison.Ordinal))
            {
                gestor.RegistrarJuegoDeBarrio(this);
            }
        }

        protected virtual void OnDisable()
        {
            instancias.Remove(this);
            if (Activo) DesactivarEnMundo();
        }

        protected virtual void OnDestroy()
        {
            instancias.Remove(this);
        }

        public void ActivarEnMundo(ContextoDeBarrio contexto)
        {
            if (Activo) DesactivarEnMundo();
            Contexto = contexto;
            SemillaActiva = contexto != null ? contexto.Semilla : 0;
            TiempoDesdeUltimaRespuesta = 0f;
            MayorTramoSinRespuesta = 0f;
            tiempoSinAvanceLocal = 0f;
            EscenasDeErrorEmitidas = 0;
            Activo = true;

            if (Contexto?.AyudaProgresiva)
            {
                Contexto.AyudaProgresiva.AlCambiarLocalizacion -= NotificarCambioObjetivo;
                Contexto.AyudaProgresiva.AlCambiarLocalizacion += NotificarCambioObjetivo;
                Contexto.AyudaProgresiva.AlEmitirIndicioAmbiental -= AlEmitirIndicioAmbiental;
                Contexto.AyudaProgresiva.AlEmitirIndicioAmbiental += AlEmitirIndicioAmbiental;
                Contexto.AyudaProgresiva.AlEmitirComentario -= AlEmitirComentarioAyuda;
                Contexto.AyudaProgresiva.AlEmitirComentario += AlEmitirComentarioAyuda;
                Contexto.AyudaProgresiva.Reiniciar();
            }

            AlActivar(contexto);
            Marco.LaminasDeCiudad.AplicarIdiomaActual();
            NotificarCambioObjetivo();
        }

        public void DesactivarEnMundo()
        {
            if (!Activo) return;
            Activo = false;

            if (Contexto != null)
            {
                if (Contexto.AyudaProgresiva)
                {
                    Contexto.AyudaProgresiva.AlCambiarLocalizacion -= NotificarCambioObjetivo;
                    Contexto.AyudaProgresiva.AlEmitirIndicioAmbiental -= AlEmitirIndicioAmbiental;
                    Contexto.AyudaProgresiva.AlEmitirComentario -= AlEmitirComentarioAyuda;
                    Contexto.AyudaProgresiva.OcultarTodo();
                }
                if (Contexto.AvisoAccion) Contexto.AvisoAccion.Ocultar();
                if (Contexto.Globos) Contexto.Globos.Ocultar();
                if (Contexto.Hilo) Contexto.Hilo.LimpiarAccionDeBarrio();
            }

            AlDesactivar();
        }

        public void ActualizarJuegoDeBarrio(float dt, bool bloqueado)
        {
            if (!Activo) return;

            if (!bloqueado && dt > 0f)
            {
                TiempoDesdeUltimaRespuesta += dt;
                tiempoSinAvanceLocal += dt;
                if (TiempoDesdeUltimaRespuesta > MayorTramoSinRespuesta)
                    MayorTramoSinRespuesta = TiempoDesdeUltimaRespuesta;
            }

            AlActualizar(dt, bloqueado);

            if (Contexto?.AyudaProgresiva)
            {
                if (Contexto.AyudaProgresiva.NecesitaContexto(bloqueado))
                {
                    ContextoDeAyudaDeBarrio ctxAyuda = ResolverContextoDeAyuda();
                    Contexto.AyudaProgresiva.Actualizar(dt, bloqueado, ctxAyuda, Contexto.CamaraEscena);
                }
                else
                {
                    Contexto.AyudaProgresiva.ActualizarSinContexto(dt, bloqueado);
                }
            }

            if (Contexto?.Globos && Contexto.Globos.Activo)
            {
                RectTransform rectTarjeta = Contexto.Gestor && Contexto.Gestor.TarjetaObjetivo && Contexto.Gestor.TarjetaObjetivo.Visible
                    ? Contexto.Gestor.TarjetaObjetivo.RectTarjeta
                    : null;
                Transform tfFigura = Contexto.Figura ? Contexto.Figura.transform : null;
                Contexto.Globos.Actualizar(dt, Contexto.CamaraEscena, bloqueado, rectTarjeta, tfFigura);
            }
        }

        public void ReiniciarConSemilla(int semilla)
        {
            SemillaActiva = semilla > 0 ? semilla : 4201;
            TiempoDesdeUltimaRespuesta = 0f;
            MayorTramoSinRespuesta = 0f;
            tiempoSinAvanceLocal = 0f;
            EscenasDeErrorEmitidas = 0;
            if (Contexto != null)
            {
                Contexto.Semilla = SemillaActiva;
                if (Contexto.Gestor && !Contexto.Gestor.EnVisitaDePrueba && Contexto.Gestor.EstadoPartida != null)
                    Contexto.Gestor.EstadoPartida.GuardarEstadoBarrio(IdMundo, SemillaActiva, string.Empty);
                if (Contexto.AyudaProgresiva) Contexto.AyudaProgresiva.Reiniciar();
                if (Contexto.AvisoAccion) Contexto.AvisoAccion.Ocultar();
                if (Contexto.Globos) Contexto.Globos.Ocultar();
                if (Contexto.Hilo) Contexto.Hilo.LimpiarAccionDeBarrio();
            }
            AlReiniciarConSemilla(SemillaActiva);
            Marco.LaminasDeCiudad.AplicarIdiomaActual();
            NotificarCambioObjetivo();
        }

        public abstract bool IntentarEjecutarAccionDeLinea(SolicitudAccionDeLinea solicitud);
        public abstract string SerializarEstadoBarrio();
        public abstract void RestaurarEstadoBarrio(string estadoJson, DatosDeProgreso progreso);

        protected virtual void AlActivar(ContextoDeBarrio contexto) { }
        protected virtual void AlDesactivar() { }
        protected virtual void AlActualizar(float dt, bool bloqueado) { }
        protected virtual void AlReiniciarConSemilla(int semilla) { }
        protected virtual ContextoDeAyudaDeBarrio ResolverContextoDeAyuda() => default;
        protected virtual void AlEmitirIndicioAmbiental(ContextoDeAyudaDeBarrio contexto) { }

        protected virtual void AlEmitirComentarioAyuda(ContextoDeAyudaDeBarrio contexto)
        {
            if (Contexto?.Globos && !string.IsNullOrEmpty(contexto.ClaveComentario))
                Contexto.Globos.Mostrar(contexto.ClaveComentario, contexto.AnclaComentario, Vector3.up * 2.5f, 4.6f);
        }

        protected void NotificarCambioObjetivo() => AlCambiar?.Invoke();

        protected void RegistrarRespuestaDelMundo(bool conAvance = false)
        {
            TiempoDesdeUltimaRespuesta = 0f;
            if (conAvance)
            {
                tiempoSinAvanceLocal = 0f;
                if (Contexto != null && Contexto.AyudaProgresiva)
                    Contexto.AyudaProgresiva.RegistrarAvanceReal();
            }
        }

        /// <summary>
        /// Registra una escena explicativa producida por un error del jugador (sin castigo ni atasco):
        /// cuenta como respuesta visible del mundo y notifica a los pilotos/pruebas.
        /// </summary>
        protected void RegistrarEscenaDeError(string motivo = null)
        {
            EscenasDeErrorEmitidas++;
            RegistrarRespuestaDelMundo(conAvance: false);
            AlEmitirEscenaDeError?.Invoke(motivo ?? string.Empty);
        }

        protected void MostrarAvisoAccion(DatosAvisoAccion datos)
        {
            if (Contexto?.AvisoAccion == null) return;
            RectTransform rectTarjeta = Contexto.Gestor && Contexto.Gestor.TarjetaObjetivo && Contexto.Gestor.TarjetaObjetivo.Visible
                ? Contexto.Gestor.TarjetaObjetivo.RectTarjeta
                : null;
            Contexto.AvisoAccion.ActualizarContenido(datos, Contexto.CamaraEscena, rectTarjeta);
        }

        protected void OcultarAvisoAccion()
        {
            if (Contexto != null && Contexto.AvisoAccion) Contexto.AvisoAccion.Ocultar();
        }

        protected void MostrarGlobo(string claveTexto, Transform objetivo, Vector3 desplazamiento, float duracion = 3.6f)
        {
            if (Contexto != null && Contexto.Globos)
                Contexto.Globos.Mostrar(claveTexto, objetivo, desplazamiento, duracion);
        }

        protected bool RehacerSigno(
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
            if (Contexto == null) return false;
            if (!Contexto.RehacerSigno(idSigno, idForma, idPersona, out resultado, idCosa, idsPartesUnidas, idsNombresRespaldados, permitirRelectura))
                return false;

            SignoEnEscena enEscena = Contexto.Gestor ? Contexto.Gestor.BuscarSignoEnEscena(idSigno) : null;
            RegistrarRespuestaDelMundo(conAvance: true);
            AlRehacerSignoEnBarrio?.Invoke(enEscena, resultado);
            NotificarCambioObjetivo();
            return true;
        }
    }
}
