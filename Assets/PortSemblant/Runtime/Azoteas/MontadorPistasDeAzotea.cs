using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Mercado;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Azoteas
{
    /// <summary>
    /// Montaje automático al cargar <c>Mercado.unity</c> sin tocar escenas ni constructores:
    /// acopla <see cref="ConversacionDeAzoteaMercado"/> a <c>azotea-mercado-sabana</c> y
    /// <c>azotea-mercado-trenzar</c> junto con un <see cref="CoordinadorAzoteasMercado"/> en esa escena.
    /// </summary>
    public static class MontadorPistasDeAzotea
    {
        static bool suscrito;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AlArrancar()
        {
            if (!suscrito)
            {
                suscrito = true;
                SceneManager.sceneLoaded += AlCargarEscena;
            }

            int total = SceneManager.sceneCount;
            for (int i = 0; i < total; i++)
                AsegurarEnEscena(SceneManager.GetSceneAt(i));
        }

        static void AlCargarEscena(Scene escena, LoadSceneMode _) => AsegurarEnEscena(escena);

        public static CoordinadorAzoteasMercado AsegurarEnEscena(Scene escena)
        {
            if (!escena.IsValid() || !escena.isLoaded) return null;

            GameObject[] raices = escena.GetRootGameObjects();
            var refugiosMercado = new List<RefugioAzotea>(2);
            CoordinadorAzoteasMercado existente = null;

            for (int i = 0; i < raices.Length; i++)
            {
                GameObject r = raices[i];
                if (!r) continue;
                if (!existente)
                    existente = r.GetComponentInChildren<CoordinadorAzoteasMercado>(true);

                RefugioAzotea[] refs = r.GetComponentsInChildren<RefugioAzotea>(true);
                for (int k = 0; k < refs.Length; k++)
                {
                    if (refs[k] && LogicaPistasDeAzotea.EsAzoteaDelMercado(refs[k].IdAzotea))
                        refugiosMercado.Add(refs[k]);
                }
            }

            if (refugiosMercado.Count == 0) return existente;

            if (!existente)
            {
                var go = new GameObject("CoordinadorAzoteasMercado");
                SceneManager.MoveGameObjectToScene(go, escena);
                existente = go.AddComponent<CoordinadorAzoteasMercado>();
            }

            existente.RegistrarRefugios(refugiosMercado);
            return existente;
        }
    }

    /// <summary>
    /// Coordina las dos azoteas del Mercado, su <see cref="GloboDeConversacionMercado"/> único,
    /// <see cref="VistazoDesdeAzotea"/> y la sincronización de lo aprendido con <see cref="SelectorAyudaMercado"/>
    /// y <see cref="DatosDeProgreso"/>.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class CoordinadorAzoteasMercado : MonoBehaviour
    {
        struct EntradaConversacion
        {
            public ConversacionDeAzoteaMercado Conv;
            public Func<DialogoAzoteaElegido> ConstruirDialogo;
            public Action<DialogoAzoteaElegido> AlCompletar;
        }

        readonly List<ConversacionDeAzoteaMercado> conversaciones = new(2);
        readonly List<EntradaConversacion> entradas = new(2);
        readonly MemoriaPistasAzotea memoria = new();
        readonly EstadoBusquedaAbierta[] bufferUnico = new EstadoBusquedaAbierta[1];

        GloboDeConversacionMercado globo;
        VistazoDesdeAzotea vistazo;

        GestorDeMundo gestor;
        JuegoDelMercado mercado;
        CamaraCompuesta camaraCompuesta;
        Camera camaraEscena;
        FiguraEterea figura;
        MovimientoFigura movimiento;

        int ultimaSemilla;
        int ultimaMascaraPuestos = -1;
        bool conectadoAGestor;
        bool conectadoAMercado;

        public IReadOnlyList<ConversacionDeAzoteaMercado> Conversaciones => conversaciones;
        public MemoriaPistasAzotea Memoria => memoria;
        public GloboDeConversacionMercado Globo => globo;
        public VistazoDesdeAzotea Vistazo => vistazo;
        public bool Listo => gestor && gestor.Listo && mercado && mercado.Listo;

        public bool EstaBloqueado
        {
            get
            {
                if (!gestor || !gestor.Listo) return true;
                if (gestor.MundoActivo == null || gestor.MundoActivo.idMundo != "mundo-1") return true;
                if (gestor.EnTransicionDeMundo) return true;
                if (gestor.Menu && (gestor.Menu.Abierto || gestor.Menu.EnSecuenciaFinal)) return true;
                if (gestor.Vinetas && gestor.Vinetas.Activa) return true;
                if (gestor.CierreDeBarrio && gestor.CierreDeBarrio.Visible) return true;
                if (camaraCompuesta && (camaraCompuesta.EstaEncuadrando || camaraCompuesta.EnPlanoBreve)) return true;
                return false;
            }
        }

        public ConversacionDeAzoteaMercado BuscarPorId(string idAzotea)
        {
            for (int i = 0; i < conversaciones.Count; i++)
                if (conversaciones[i] && string.Equals(conversaciones[i].IdAzotea, idAzotea, StringComparison.Ordinal))
                    return conversaciones[i];
            return null;
        }

        public void RegistrarRefugios(IReadOnlyList<RefugioAzotea> refugios)
        {
            AsegurarSubcomponentes();
            if (refugios == null) return;

            for (int i = 0; i < refugios.Count; i++)
            {
                RefugioAzotea r = refugios[i];
                if (!r) continue;
                ConversacionDeAzoteaMercado conv = r.GetComponent<ConversacionDeAzoteaMercado>();
                if (!conv) conv = r.gameObject.AddComponent<ConversacionDeAzoteaMercado>();
                conv.Configurar(r, this);
                if (!conversaciones.Contains(conv))
                {
                    conversaciones.Add(conv);
                    RefugioAzotea refugioLocal = r;
                    ConversacionDeAzoteaMercado convLocal = conv;
                    entradas.Add(new EntradaConversacion
                    {
                        Conv = convLocal,
                        ConstruirDialogo = () => ConstruirDialogoPara(refugioLocal),
                        AlCompletar = d => AlCompletarDialogo(convLocal, d),
                    });
                }
            }
        }

        public FotoMercadoAzotea ObtenerFotoPara(RefugioAzotea azotea)
        {
            if (!mercado || !mercado.Listo || !azotea) return default;
            AsegurarSubcomponentes();
            return vistazo.ConstruirFoto(mercado, azotea);
        }

        void Awake() => AsegurarSubcomponentes();

        void OnDestroy()
        {
            Desconectar();
        }

        bool estabaEnMercado = true;

        void Update()
        {
            if (!IntentarConectar()) return;

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            bool enMercado = gestor.MundoActivo != null && gestor.MundoActivo.idMundo == "mundo-1";
            if (!enMercado)
            {
                if (estabaEnMercado)
                {
                    estabaEnMercado = false;
                    if (globo) globo.Ocultar();
                    if (vistazo) vistazo.OcultarTodos();
                    for (int i = 0; i < conversaciones.Count; i++)
                        conversaciones[i]?.SilenciarMurmullos();
                }
                return;
            }
            estabaEnMercado = true;

            SincronizarSemillaYProgresoSiCambio();
            vistazo.ActualizarVisualesEscondites(mercado, dt);

            bool bloqueado = EstaBloqueado;
            bool otroGloboMandando = mercado.Hallazgos && mercado.Hallazgos.MuestraActiva;

            bool enMancha = movimiento && movimiento.EstaEnMancha;

            ConversacionDeAzoteaMercado hablandoActiva = null;
            for (int i = 0; i < entradas.Count; i++)
            {
                EntradaConversacion ent = entradas[i];
                ConversacionDeAzoteaMercado conv = ent.Conv;
                if (!conv || !conv.Refugio) continue;

                bool figuraArribaEnPie = conv.Refugio.FiguraEnAzotea && !enMancha;
                bool otraAzoteaHablando = hablandoActiva != null && hablandoActiva != conv;

                conv.AvanzarTurno(
                    dt,
                    figuraArribaEnPie,
                    bloqueado,
                    otroGloboMandando || otraAzoteaHablando,
                    construirDialogo: ent.ConstruirDialogo,
                    alCompletar: ent.AlCompletar);

                if (conv.Hablando && !hablandoActiva)
                    hablandoActiva = conv;
            }

            if (!bloqueado && !otroGloboMandando && hablandoActiva != null &&
                mercado.Conversaciones != null && mercado.Conversaciones.Globo && mercado.Conversaciones.Globo.Visible)
            {
                // Arriba a > 9 m de altura manda la charla de la azotea sobre un recoveco callejero que solo mide XZ.
                mercado.Conversaciones.Globo.Ocultar();
            }

            ActualizarGlobo(hablandoActiva, bloqueado || otroGloboMandando);
        }

        void AsegurarSubcomponentes()
        {
            if (!vistazo)
                vistazo = GetComponent<VistazoDesdeAzotea>() ?? gameObject.AddComponent<VistazoDesdeAzotea>();

            if (!globo)
            {
                var goGlobo = new GameObject("GloboConversacionAzoteas");
                goGlobo.transform.SetParent(transform, false);
                globo = goGlobo.AddComponent<GloboDeConversacionMercado>();
                globo.Configurar();
            }
        }

        bool IntentarConectar()
        {
            if (!gestor) gestor = FindAnyObjectByType<GestorDeMundo>();
            if (!mercado) mercado = FindAnyObjectByType<JuegoDelMercado>();
            if (!gestor || !gestor.Listo || !mercado || !mercado.Listo) return false;

            if (!camaraCompuesta) camaraCompuesta = gestor.Camara ? gestor.Camara : FindAnyObjectByType<CamaraCompuesta>();
            if (!camaraEscena) camaraEscena = camaraCompuesta ? camaraCompuesta.GetComponent<Camera>() : Camera.main;
            if (!figura) figura = gestor.Figura ? gestor.Figura : FindAnyObjectByType<FiguraEterea>();
            if (!movimiento) movimiento = gestor.Movimiento ? gestor.Movimiento : (figura ? figura.GetComponent<MovimientoFigura>() : null);

            if (!conectadoAGestor)
            {
                conectadoAGestor = true;
                gestor.AlRestaurarEstado -= AlRestaurarEstado;
                gestor.AlRestaurarEstado += AlRestaurarEstado;
            }

            if (!conectadoAMercado)
            {
                conectadoAMercado = true;
                mercado.AlDistinguirPuesto -= AlDistinguirPuesto;
                mercado.AlDistinguirPuesto += AlDistinguirPuesto;
            }

            if (ultimaSemilla == 0)
                CargarMemoriaDesdeEstadoActual();

            return true;
        }

        void Desconectar()
        {
            if (conectadoAGestor && gestor)
                gestor.AlRestaurarEstado -= AlRestaurarEstado;
            if (conectadoAMercado && mercado)
                mercado.AlDistinguirPuesto -= AlDistinguirPuesto;
            conectadoAGestor = false;
            conectadoAMercado = false;
        }

        void AlRestaurarEstado()
        {
            if (!mercado || !mercado.Listo) return;
            CargarMemoriaDesdeEstadoActual();
            for (int i = 0; i < conversaciones.Count; i++)
                conversaciones[i]?.ReiniciarPorCambioDeSemillaOProgreso();
            if (globo) globo.Ocultar();
        }

        void AlDistinguirPuesto(PuestoMercadoJuego _)
        {
            for (int i = 0; i < conversaciones.Count; i++)
                conversaciones[i]?.InterrumpirDescansoSiCambioEstado();
        }

        void SincronizarSemillaYProgresoSiCambio()
        {
            int sem = mercado.Busquedas.SemillaActual;
            if (sem != 0 && sem != ultimaSemilla)
            {
                CargarMemoriaDesdeEstadoActual();
                for (int i = 0; i < conversaciones.Count; i++)
                    conversaciones[i]?.ReiniciarPorCambioDeSemillaOProgreso();
                if (globo) globo.Ocultar();
            }

            EstadoProgresoMercado est = mercado.EstadoProgreso;
            int masc = (est.UmbralHecho ? 1 : 0)
                     | (est.FritoHecho ? 2 : 0)
                     | (est.HieloHecho ? 4 : 0)
                     | (est.VivoHecho ? 8 : 0)
                     | (est.SecoHecho ? 16 : 0);
            if (ultimaMascaraPuestos >= 0 && masc != ultimaMascaraPuestos)
            {
                for (int i = 0; i < conversaciones.Count; i++)
                    conversaciones[i]?.InterrumpirDescansoSiCambioEstado();
            }
            ultimaMascaraPuestos = masc;
        }

        void CargarMemoriaDesdeEstadoActual()
        {
            int sem = mercado && mercado.Busquedas != null && mercado.Busquedas.SemillaActual != 0
                ? mercado.Busquedas.SemillaActual
                : 4201;
            ultimaSemilla = sem;
            memoria.CargarDesdeProgreso(gestor ? gestor.EstadoPartida : null, sem);
            AplicarMemoriaASelectorDeAyuda();
        }

        DialogoAzoteaElegido ConstruirDialogoPara(RefugioAzotea azotea)
        {
            FotoMercadoAzotea foto = vistazo.ConstruirFoto(mercado, azotea);
            return LogicaPistasDeAzotea.ElegirDialogo(azotea.IdAzotea, in foto, memoria);
        }

        void AlCompletarDialogo(ConversacionDeAzoteaMercado conv, DialogoAzoteaElegido dialogo)
        {
            if (dialogo.EsVidaCotidiana) return;

            bool cambio = memoria.RegistrarAprendido(in dialogo, gestor ? gestor.EstadoPartida : null);
            SincronizarConSelectorDeAyuda(dialogo.IdAzotea, dialogo.IdBusqueda);
            if (cambio && gestor && !gestor.EnVisitaDePrueba)
                gestor.GuardarProgreso();
        }

        void AplicarMemoriaASelectorDeAyuda()
        {
            if (!mercado || mercado.SelectorAyuda == null) return;
            foreach (string idBusq in memoria.PistasContadas)
                SincronizarConSelectorDeAyuda(LogicaPistasDeAzotea.IdAzoteaSabana, idBusq);
        }

        void SincronizarConSelectorDeAyuda(string idAzotea, string idBusqueda)
        {
            if (!mercado || mercado.SelectorAyuda == null || string.IsNullOrEmpty(idBusqueda))
                return;

            // Registra lo ya contado arriba en SelectorAyudaMercado para que la siguiente charla de recoveco
            // y la siguiente ayuda global elijan otra búsqueda pendiente sin contradecir ni repetir.
            bufferUnico[0] = new EstadoBusquedaAbierta(idBusqueda, abierta: true, resuelta: false);
            mercado.SelectorAyuda.ElegirClaveParaConversacion(bufferUnico, idAzotea);
            mercado.SelectorAyuda.RegistrarAvance(idBusqueda);
        }

        void ActualizarGlobo(ConversacionDeAzoteaMercado activa, bool ocultar)
        {
            if (!globo) return;
            if (ocultar || !activa || !activa.Hablando || string.IsNullOrEmpty(activa.ClaveFraseActual))
            {
                globo.Ocultar();
                return;
            }

            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            RectTransform rectTarjeta = gestor && gestor.TarjetaObjetivo && gestor.TarjetaObjetivo.Visible
                ? gestor.TarjetaObjetivo.RectTarjeta
                : null;

            activa.SincronizarAnclasDeGlobo();
            globo.Mostrar(
                activa.ClaveFraseActual,
                activa.AnclaHablanteActual,
                Vector3.up * activa.AlturaGloboActual,
                esHablanteB: activa.HablanteActualEsB);
            globo.Actualizar(cam, figura ? figura.transform : null, ocultarPorInterfazOJuego: false, tarjeta: rectTarjeta);
        }
    }
}
