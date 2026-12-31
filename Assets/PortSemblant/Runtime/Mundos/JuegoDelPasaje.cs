using System;
using System.Collections.Generic;
using PortSemblant.Comun;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using PortSemblant.Silueta;
using PortSemblant.Sonido;
using UnityEngine;

namespace PortSemblant.Mundos
{
    /// <summary>
    /// Juego específico del Mundo 3 (El Pasaje · Desmontar · «Lo que no sale en la postal»):
    /// caminando con la línea y un botón, sin detener el mundo.
    /// Hereda <see cref="JuegoDeBarrioBase"/> para integrarse con <see cref="GestorDeMundo"/>,
    /// <see cref="HiloDeTinta"/>, <see cref="ControlDeLinea"/>, <see cref="ServicioAyudaDeBarrio"/>,
    /// <see cref="AvisoAccionDeBarrio"/>, <see cref="TarjetaDeObjetivo"/> y el guardado compatible.
    /// </summary>
    [DefaultExecutionOrder(9)]
    public sealed class JuegoDelPasaje : JuegoDeBarrioBase
    {
        public const float RadioZonaSigno = 7.8f;
        public const float RadioApartarSilueta = 2.15f;
        public const float ZInicioMarcoCalle = 15.0f;
        public const float ZInicioRotonda = 84.0f;
        public const float ZCentroRotonda = 95.0f;
        public const float ZFinRotonda = 106.0f;
        public const float ZFinMarcoCalle = 131.5f;

        public static readonly Vector3 PosBaseVendedoraRespaldo = new(-3.85f, 0f, 89.95f);
        public static readonly Vector3 PosBaseTallerRespaldo = new(-4.55f, 0f, 92.70f);
        public static readonly Vector3 PosBaseCargaRespaldo = new(-6.15f, 0f, 91.25f);
        public static readonly Vector3 PosBaseTelonRespaldo = new(-7.25f, 0f, 95.00f);
        public static readonly Vector3 PosBaseFotografoRespaldo = new(-6.15f, 0f, 97.75f);

        static readonly Color ColorTintaRevelador = new(0.14f, 0.22f, 0.36f, 1f);

        [SerializeField] int semillaPorDefecto = SemillaYVariacionPasaje.SemillaPorDefecto;
        [SerializeField] AudioClip clipEnmarcar;
        [SerializeField] AudioClip clipDesmontar;
        [SerializeField] AudioClip clipErrorPostal;
        [SerializeField] AudioClip clipBeberRevelador;

        readonly LogicaJuegoPasaje logica = new();
        readonly List<ComportamientoMundo3> habitantes = new(12);
        readonly List<TranseuntePasaje> transeuntes = new(6);
        readonly List<ElementoCuadroPasaje> bufferElementos = new(8);
        readonly List<Vector3> rutaRetornoFotografo = new(12);

        SignoEnEscena signoUmbral;
        SignoEnEscena signoTaza;
        SignoEnEscena signoPostal;
        SignoEnEscena signoRelectura;
        EscenaDePostal escenaPostal;
        GestoBordePostal gestoBorde;
        HabitanteEnEscena habitanteFotografo;
        HabitanteEnEscena habitanteVendedora;
        HabitanteEnEscena habitanteTaller;
        Transform parteCargaTr;
        Transform parteTelonTr;
        Transform parteFotografoTr;

        VisualMarcoCaminablePasaje visualMarco;
        VisualReveladorPasaje visualRevelador;
        ControladorSilueta silueta;
        AudioSource fuenteSfx;

        Vector3 posBaseFotografo;
        Quaternion rotBaseFotografo;
        bool baseFotografoGuardada;
        Vector3 posBaseVendedora;
        Vector3 posBaseTaller;
        Vector3 posBaseCarga;
        Vector3 posBaseTelon;
        Vector3 posBaseParteFotografo;
        bool basesEstudioGuardadas;
        bool fotografoEnCaminoDeVuelta;
        int indiceRetornoFotografo;
        float relojPulsoRetornoFotografo;
        int ultimoTramoGaleria = int.MinValue;
        bool recorteSiluetaPrevio;
        bool referenciasListas;
        bool marcoVisibleEnCalle;
        bool ensanchandoDesdeLinea;
        bool interaccionPuntualEnPulso;
        string estadoJsonPendiente;
        bool tieneEstadoPendiente;
        string usoDestacadoActual = string.Empty;
        TipoEscenaErrorPasaje ultimaEscenaError = TipoEscenaErrorPasaje.Ninguna;
        float tiempoTreguaSilueta;
        int alternanciaRecorte;
        int ultimoHitos = -1;
        string ultimaClaveAhora = string.Empty;
        bool ultimoTerminado;

        public event Action<ResultadoTomaPasaje> AlEvaluarToma;
        public event Action<TipoEscenaErrorPasaje> AlEmitirEscenaDeErrorPasaje;

        public override string IdMundo => LogicaJuegoPasaje.IdMundo;
        public override int OrdenMundo => 3;
        public override AccionDeLinea AccionPrincipal => AccionDeLinea.Enmarcar;
        public override string ClaveObjetivo => LogicaJuegoPasaje.ClaveObjetivo;
        public override string ClaveAhora => logica.ObtenerClaveAhora();
        public override int Hechos => logica.HitosHechos;
        public override int Total => LogicaJuegoPasaje.TotalHitosTarjeta;
        public override bool Terminado => logica.Terminado || base.Terminado;
        public override bool Listo => base.Listo && referenciasListas;

        public LogicaJuegoPasaje Logica => logica;
        public MarcoCaminablePasaje Marco => logica.Marco;
        public RastroReveladorPasaje Revelador => logica.Revelador;
        public ControladorSilueta Silueta => silueta;
        public EscenaDePostal EscenaPostal => escenaPostal;
        public bool MarcoVisibleEnCalle => marcoVisibleEnCalle;
        public IReadOnlyList<TranseuntePasaje> Transeuntes => transeuntes;
        public IReadOnlyList<ComportamientoMundo3> Habitantes => habitantes;
        public string UsoDestacadoActual => usoDestacadoActual;
        public TipoEscenaErrorPasaje UltimaEscenaError => ultimaEscenaError;

        public void PrepararEnEditor(
            AudioClip enmarcar = null,
            AudioClip desmontar = null,
            AudioClip errorPostal = null,
            AudioClip beberRevelador = null)
        {
            clipEnmarcar = enmarcar;
            clipDesmontar = desmontar;
            clipErrorPostal = errorPostal;
            clipBeberRevelador = beberRevelador;
        }

        // ---- Ciclo de vida JuegoDeBarrioBase ----

        protected override void AlActivar(ContextoDeBarrio contexto)
        {
            AsegurarRespaldoTextosPasajeSiFaltan();
            RecogerReferenciasDeEscena();
            AsegurarVisualesYTranseuntes();
            AsegurarSilueta();
            ultimoTramoGaleria = int.MinValue;
            recorteSiluetaPrevio = false;
            relojPulsoRetornoFotografo = 0f;

            int semillaBase = contexto != null && contexto.Semilla != 0
                ? contexto.Semilla
                : SemillaYVariacionPasaje.NormalizarSemilla(semillaPorDefecto);

            if (tieneEstadoPendiente)
            {
                AplicarEstadoJsonYReconciliar(estadoJsonPendiente, semillaBase);
                tieneEstadoPendiente = false;
                estadoJsonPendiente = null;
            }
            else
            {
                logica.IniciarNuevaPartida(semillaBase);
                SincronizarDesdeSignosEnEscena();
            }

            SemillaActiva = logica.Configuracion.Semilla;
            ensanchandoDesdeLinea = false;
            interaccionPuntualEnPulso = false;
            fotografoEnCaminoDeVuelta = false;
            tiempoTreguaSilueta = 0f;
            alternanciaRecorte = 0;

            ReconstruirVisualReveladorYPosicionarFotografo();
            SincronizarEstadoSilueta(inmediato: true);
            RefrescarObjetivoSiCambio(forzar: true);
        }

        protected override void AlDesactivar()
        {
            ensanchandoDesdeLinea = false;
            interaccionPuntualEnPulso = false;
            OcultarMarcoYRestaurarHilo();
            if (silueta) silueta.Desactivar();
            if (habitanteFotografo) habitanteFotografo.enabled = true;
            for (int i = 0; i < habitantes.Count; i++)
            {
                if (!habitantes[i]) continue;
                habitantes[i].CongeladoEnMarco = false;
                habitantes[i].VivoFueraDelMarco = false;
            }
        }

        protected override void AlReiniciarConSemilla(int semilla)
        {
            RecogerReferenciasDeEscena();
            AsegurarVisualesYTranseuntes();
            AsegurarSilueta();

            int semNorm = SemillaYVariacionPasaje.NormalizarSemilla(semilla);
            SemillaActiva = semNorm;
            logica.IniciarNuevaPartida(semNorm);
            ultimaEscenaError = TipoEscenaErrorPasaje.Ninguna;
            ensanchandoDesdeLinea = false;
            interaccionPuntualEnPulso = false;
            fotografoEnCaminoDeVuelta = false;
            tiempoTreguaSilueta = 0f;
            alternanciaRecorte = 0;

            SincronizarDesdeSignosEnEscena();
            ReconstruirVisualReveladorYPosicionarFotografo();
            SincronizarEstadoSilueta(inmediato: true);
            RefrescarObjetivoSiCambio(forzar: true);
        }

        public override string SerializarEstadoBarrio() => logica.ExportarJson();

        public override void RestaurarEstadoBarrio(string estadoJson, DatosDeProgreso progreso)
        {
            int semRaw = progreso != null ? progreso.ObtenerSemillaBarrio(IdMundo) : 0;
            int semilla = SemillaYVariacionPasaje.NormalizarSemilla(semRaw);

            if (!Activo || !referenciasListas)
            {
                estadoJsonPendiente = estadoJson;
                tieneEstadoPendiente = true;
                logica.ImportarJson(estadoJson);
                if (string.IsNullOrWhiteSpace(estadoJson) && semilla != 0)
                    logica.IniciarNuevaPartida(semilla);
                SemillaActiva = logica.Configuracion.Semilla;
                return;
            }

            AplicarEstadoJsonYReconciliar(estadoJson, semilla);
            SemillaActiva = logica.Configuracion.Semilla;
            ReconstruirVisualReveladorYPosicionarFotografo();
            SincronizarEstadoSilueta(inmediato: true);
            RefrescarObjetivoSiCambio(forzar: true);
        }

        public override bool IntentarEjecutarAccionDeLinea(SolicitudAccionDeLinea solicitud)
        {
            if (!Activo || Contexto == null) return false;
            if (EstaEnEscenaPostalActiva()) return false;
            if (gestoBorde && gestoBorde.Disponible) return false;

            Vector3 posFig = Contexto.Figura ? Contexto.Figura.transform.position : Vector3.zero;
            Vector2 posFigXZ = new(posFig.x, posFig.z);
            bool enZonaCalle = posFig.z >= ZInicioMarcoCalle && posFig.z <= ZFinMarcoCalle;
            if (!enZonaCalle) return false;

            if (solicitud.PulsoCancelar)
            {
                if (ensanchandoDesdeLinea)
                {
                    ensanchandoDesdeLinea = false;
                    interaccionPuntualEnPulso = false;
                    logica.Marco.ColocarDirecto(logica.Marco.CentroXZ, logica.Marco.AdelanteXZ,
                        MarcoCaminablePasaje.AnchoMinimo, MarcoCaminablePasaje.FondoMinimo);
                    RegistrarRespuestaPasaje(conAvance: false);
                    return true;
                }
                return false;
            }

            // Al terminar la acción sostenida (soltar en mantener, o segundo toque en alternar): evalúa la toma del cuadro.
            if (solicitud.FinSostenida)
            {
                bool eraPuntual = interaccionPuntualEnPulso;
                bool estabaEnsanchando = ensanchandoDesdeLinea;
                interaccionPuntualEnPulso = false;
                ensanchandoDesdeLinea = false;

                if (!eraPuntual && estabaEnsanchando)
                {
                    EjecutarTomaDeCuadro(posFigXZ);
                    return true;
                }
                return false;
            }

            // Al pulsar / iniciar sostenida: primero comprueba acciones puntuales (beber revelador, descubrir fotógrafo, apartar Silueta).
            if (solicitud.InicioSostenida || solicitud.Pulso)
            {
                if (IntentarInteraccionPuntual(posFigXZ))
                {
                    interaccionPuntualEnPulso = true;
                    ensanchandoDesdeLinea = false;
                    Contexto.ControlLinea?.CancelarAccionSostenida();
                    return true;
                }

                interaccionPuntualEnPulso = false;
                ensanchandoDesdeLinea = solicitud.SostenidaActiva || solicitud.InicioSostenida;
                if (ensanchandoDesdeLinea)
                {
                    Vector3 centro = new(logica.Marco.CentroXZ.x, 0.25f, logica.Marco.CentroXZ.y);
                    Contexto.NotificarAccionDeLinea(AccionDeLinea.Enmarcar, centro);
                    ReproducirClip(clipEnmarcar, 0.32f);
                    RegistrarRespuestaPasaje(conAvance: false);
                }
                return true;
            }

            return false;
        }

        protected override void AlActualizar(float dt, bool bloqueado)
        {
            if (Contexto == null) return;

            bool enCuadroHeredado = Contexto.Camara && Contexto.Camara.EstaEncuadrando;
            if (enCuadroHeredado)
            {
                RestaurarFotografoParaCuadroHeredado();
                OcultarMarcoYRestaurarHilo();
                OcultarAvisoAccion();
                return;
            }

            bool enEscenaPostal = EstaEnEscenaPostalActiva();
            bool menuAbierto = Contexto.Gestor && Contexto.Gestor.Menu && Contexto.Gestor.Menu.Abierto;
            if (bloqueado || enEscenaPostal)
            {
                ensanchandoDesdeLinea = false;
                OcultarMarcoYRestaurarHilo();
                OcultarAvisoAccion();
                if (!menuAbierto)
                    ActualizarTranseuntes(dt, marcoParaEvaluar: null);
                // Mientras se reproduce la postal desmontable o un plano breve sin pausa, el mundo está respondiendo.
                if (!menuAbierto && (enEscenaPostal || (Contexto.Camara && Contexto.Camara.EnPlanoBreve)))
                    RegistrarRespuestaPasaje(conAvance: false);
                return;
            }

            logica.AvanzarRelojes(dt);
            if (tiempoTreguaSilueta > 0f)
                tiempoTreguaSilueta = Mathf.Max(0f, tiempoTreguaSilueta - dt);

            Vector3 posFig = Contexto.Figura ? Contexto.Figura.transform.position : Vector3.zero;
            Vector2 posFigXZ = new(posFig.x, posFig.z);
            Vector2 frenteXZ = Contexto.Figura
                ? new Vector2(Contexto.Figura.transform.forward.x, Contexto.Figura.transform.forward.z)
                : Vector2.up;

            // Al cruzar tramos nuevos de la galería acristalada (cada ~12 m) o tirar del borde de la postal,
            // el entorno responde al paseo sin dejar silencios > 20 s.
            int tramoActual = Mathf.FloorToInt(posFig.z / 12f);
            if (ultimoTramoGaleria != int.MinValue && tramoActual != ultimoTramoGaleria)
                RegistrarRespuestaPasaje(conAvance: false);
            ultimoTramoGaleria = tramoActual;
            if (gestoBorde && gestoBorde.Tirando)
                RegistrarRespuestaPasaje(conAvance: false);

            bool enZonaCalle = posFig.z >= ZInicioMarcoCalle && posFig.z <= ZFinMarcoCalle;
            bool cediendoAGestoBorde = gestoBorde && gestoBorde.Disponible;
            marcoVisibleEnCalle = enZonaCalle && !cediendoAGestoBorde;
            logica.Marco.FijarActivo(marcoVisibleEnCalle);

            bool sosteniendo = marcoVisibleEnCalle && ensanchandoDesdeLinea &&
                               (Contexto.ControlLinea == null || Contexto.ControlLinea.SostenidaActiva);

            if (marcoVisibleEnCalle)
            {
                // El marco acompaña siempre a la figura y se ensancha mientras sostiene/alterna.
                logica.Marco.Actualizar(
                    posFigXZ,
                    frenteXZ,
                    dt,
                    botonMantenido: sosteniendo,
                    modoAlternar: false,
                    botonPulsadoEsteFotograma: false,
                    reducirMovimiento: OpcionesDelJuego.ReducirMovimiento);
            }

            ActualizarReveladorYFotografo(posFigXZ, dt);
            ActualizarSiluetaDelPasaje(posFig, dt);
            ActualizarCongelacionDeHabitantes();
            ActualizarTranseuntes(dt, marcoVisibleEnCalle ? logica.Marco : null);

            Vector3? posUsoDestacado = CalcularIndicadorUsoEnRotonda(posFigXZ, out bool esUsoTaller);
            if (visualMarco)
                visualMarco.ActualizarVisual(logica.Marco, marcoVisibleEnCalle, dt, posUsoDestacado, esUsoTaller);

            ActualizarHiloDeTinta();
            ActualizarAvisoContextual(posFigXZ);
            RefrescarObjetivoSiCambio();
        }

        protected override ContextoDeAyudaDeBarrio ResolverContextoDeAyuda()
        {
            if (Terminado || !referenciasListas) return default;

            if (!logica.UmbralHecho && signoUmbral)
            {
                return new ContextoDeAyudaDeBarrio
                {
                    Huella = "pasaje-umbral",
                    ClaveComentario = "pasaje.ayuda.voz.escaparate",
                    ClaveIndicacion = "pasaje.ahora.escaparate",
                    DestinoTransform = signoUmbral.transform,
                    DestinoMundo = signoUmbral.transform.position,
                    TieneDestino = true,
                    AnclaComentario = BuscarHabitanteMasCercano(signoUmbral.transform.position),
                };
            }

            if (!logica.TazaHecha && signoTaza)
            {
                return new ContextoDeAyudaDeBarrio
                {
                    Huella = "pasaje-taza",
                    ClaveComentario = "pasaje.ayuda.voz.silueta",
                    ClaveIndicacion = "pasaje.ahora.taza",
                    DestinoTransform = signoTaza.transform,
                    DestinoMundo = signoTaza.transform.position,
                    TieneDestino = true,
                    AnclaComentario = BuscarHabitanteMasCercano(signoTaza.transform.position),
                };
            }

            if (!logica.FotografoEnTripode)
            {
                Vector3 dest = logica.Revelador.TieneReveladorEnLinea
                    ? new Vector3(logica.Configuracion.EsconditeFotografo.PosicionXZ.x, 1.2f, logica.Configuracion.EsconditeFotografo.PosicionXZ.y)
                    : new Vector3(logica.Configuracion.PosicionManchaOrigenXZ.x, 0.4f, logica.Configuracion.PosicionManchaOrigenXZ.y);

                return new ContextoDeAyudaDeBarrio
                {
                    Huella = logica.Revelador.TieneReveladorEnLinea ? "pasaje-seguir-revelador" : "pasaje-beber-revelador",
                    ClaveComentario = "pasaje.ayuda.voz.revelador",
                    ClaveIndicacion = logica.Revelador.TieneReveladorEnLinea
                        ? "pasaje.ahora.seguir_revelador"
                        : "pasaje.ahora.buscar_revelador",
                    DestinoTransform = visualRevelador ? visualRevelador.ManchaOrigenTransform : null,
                    DestinoMundo = dest,
                    TieneDestino = true,
                    AnclaComentario = habitanteVendedora ? habitanteVendedora.transform : null,
                };
            }

            if (signoPostal)
            {
                return new ContextoDeAyudaDeBarrio
                {
                    Huella = "pasaje-postal",
                    ClaveComentario = "pasaje.ayuda.voz.postal",
                    ClaveIndicacion = "pasaje.ahora.postal_reunir",
                    DestinoTransform = signoPostal.transform,
                    DestinoMundo = signoPostal.transform.position,
                    TieneDestino = true,
                    AnclaComentario = habitanteVendedora ? habitanteVendedora.transform : null,
                };
            }

            return default;
        }

        /// <summary>
        /// Permite a pruebas o pilotos disparar una toma directa con el estado actual del marco.
        /// </summary>
        public ResultadoTomaPasaje ForzarTomaActual(string usoPreferidoOpcional = null)
        {
            Vector3 p = Contexto?.Figura
                ? Contexto.Figura.transform.position
                : new Vector3(logica.Marco.CentroXZ.x, 0f, logica.Marco.CentroXZ.y);
            return EjecutarTomaDeCuadro(new Vector2(p.x, p.z), usoPreferidoOpcional);
        }

        // ---- Preparación de escena ----

        void RecogerReferenciasDeEscena()
        {
            GestorDeMundo gestor = Contexto?.Gestor ? Contexto.Gestor : FindAnyObjectByType<GestorDeMundo>();
            if (gestor)
            {
                signoUmbral = gestor.BuscarSignoEnEscena(LogicaJuegoPasaje.IdSignoUmbral);
                signoTaza = gestor.BuscarSignoEnEscena(LogicaJuegoPasaje.IdSignoTaza);
                signoPostal = gestor.BuscarSignoEnEscena(LogicaJuegoPasaje.IdSignoPostal);
                signoRelectura = gestor.BuscarSignoEnEscena(LogicaJuegoPasaje.IdSignoRelectura);
            }

            if (signoPostal)
            {
                escenaPostal = signoPostal.GetComponent<EscenaDePostal>();
                gestoBorde = signoPostal.GetComponent<GestoBordePostal>();
                habitanteVendedora = escenaPostal ? escenaPostal.Vendedora : null;
                habitanteTaller = escenaPostal ? escenaPostal.Taller : null;
                habitanteFotografo = escenaPostal ? escenaPostal.Fotografo : null;
                parteCargaTr = signoPostal.transform.Find("Parte: Carga real de la vendedora");
                parteTelonTr = signoPostal.transform.Find("Parte: Telón pintado");
                parteFotografoTr = signoPostal.transform.Find("Parte: Cámara y fotógrafo");
            }

            habitantes.Clear();
            ComportamientoMundo3[] todos = FindObjectsByType<ComportamientoMundo3>(FindObjectsSortMode.None);
            for (int i = 0; i < todos.Length; i++)
            {
                ComportamientoMundo3 c = todos[i];
                if (!c) continue;
                habitantes.Add(c);
                if (c.Rol == RolMundo3.QuienFotografia && !habitanteFotografo)
                    habitanteFotografo = c.GetComponentInParent<HabitanteEnEscena>();
            }

            if (habitanteFotografo && !baseFotografoGuardada)
            {
                posBaseFotografo = habitanteFotografo.transform.position;
                rotBaseFotografo = habitanteFotografo.transform.rotation;
                baseFotografoGuardada = true;
            }

            if (!basesEstudioGuardadas && signoPostal)
            {
                // Coordenadas fijas del estudio en espacio local de signoPostal (inmunes a que EscenaDePostal
                // haya desplazado a los actores al cargar una partida guardada en FinalFijo).
                Transform sp = signoPostal.transform;
                posBaseVendedora = sp.TransformPoint(new Vector3(5.05f, 0f, 1.75f));
                posBaseTaller = sp.TransformPoint(new Vector3(2.30f, 0f, 1.05f));
                posBaseCarga = sp.TransformPoint(new Vector3(3.75f, 0f, -0.55f));
                posBaseTelon = sp.TransformPoint(new Vector3(0f, 0f, -1.65f));
                posBaseParteFotografo = sp.TransformPoint(new Vector3(-2.75f, 0f, -0.55f));
                basesEstudioGuardadas = true;
            }

            referenciasListas = signoPostal != null;
        }

        void AsegurarVisualesYTranseuntes()
        {
            if (!visualMarco)
            {
                var go = new GameObject("VisualMarcoCaminablePasaje");
                go.transform.SetParent(transform, false);
                visualMarco = go.AddComponent<VisualMarcoCaminablePasaje>();
                visualMarco.AsegurarConstruido();
            }

            if (!visualRevelador)
            {
                var go = new GameObject("VisualReveladorPasaje");
                go.transform.SetParent(transform, false);
                visualRevelador = go.AddComponent<VisualReveladorPasaje>();
            }

            if (transeuntes.Count == 0)
            {
                CrearTranseunte("VisitanteGaleriaSur", new Vector3(-1.4f, 0f, 30.0f), new Vector3(-1.4f, 0f, 47.0f), 1.38f, 0.25f, 0.42f);
                CrearTranseunte("VisitanteGaleriaCentro", new Vector3(1.5f, 0f, 54.0f), new Vector3(1.5f, 0f, 76.0f), 1.48f, 0.52f, 0.52f);
                CrearTranseunte("VisitanteRotondaPostal", new Vector3(2.8f, 0f, 88.5f), new Vector3(2.2f, 0f, 102.0f), 1.32f, 0.35f, 0.36f);
                CrearTranseunte("VisitanteGaleriaNorte", new Vector3(-1.1f, 0f, 108.0f), new Vector3(1.4f, 0f, 125.0f), 1.42f, 0.15f, 0.48f);
            }
        }

        void CrearTranseunte(string nombre, Vector3 a, Vector3 b, float vel, float fase, float tono)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            var t = go.AddComponent<TranseuntePasaje>();
            t.Configurar(a, b, vel, fase, tono);
            transeuntes.Add(t);
        }

        void AsegurarSilueta()
        {
            if (silueta) return;
            silueta = ControladorSilueta.CrearEnEscena(transform, "SiluetaDelPasaje");
            silueta.Pasaje.FijarParametrosRecorte(
                fraccionRecorteObjetivo: 0.34f,
                velocidadMetrosPorSegundo: 4.4f,
                velocidadCierre: 0.78f,
                duracionPausaAlApartar: 4.5f);
            silueta.Desactivar();
        }

        void AplicarEstadoJsonYReconciliar(string estadoJson, int semillaRespaldo)
        {
            bool umb = signoUmbral && signoUmbral.EstaRehecho;
            bool taz = signoTaza && signoTaza.EstaRehecho;
            bool pos = signoPostal && signoPostal.EstaRehecho;
            string uso = signoPostal ? signoPostal.PersonaElegida : null;
            bool rel = signoRelectura && signoRelectura.EstaRehecho;

            if (string.IsNullOrWhiteSpace(estadoJson))
            {
                logica.IniciarNuevaPartida(semillaRespaldo);
                logica.SincronizarDesdeSignosRehechos(umb, taz, pos, uso, rel);
            }
            else
            {
                logica.ImportarJson(estadoJson, umb, taz, pos, uso, rel);
            }
        }

        void SincronizarDesdeSignosEnEscena()
        {
            bool umb = signoUmbral && signoUmbral.EstaRehecho;
            bool taz = signoTaza && signoTaza.EstaRehecho;
            bool pos = signoPostal && signoPostal.EstaRehecho;
            string uso = signoPostal ? signoPostal.PersonaElegida : null;
            bool rel = signoRelectura && signoRelectura.EstaRehecho;
            logica.SincronizarDesdeSignosRehechos(umb, taz, pos, uso, rel);
        }

        void ReconstruirVisualReveladorYPosicionarFotografo()
        {
            if (visualRevelador)
                visualRevelador.ConstruirPara(logica.Configuracion);

            if (!habitanteFotografo || !baseFotografoGuardada) return;

            if (logica.PostalHecha || logica.FotografoEnTripode)
            {
                // En su trípode, ligeramente abierto hacia el pasillo para que su cabeza y gesto se lean a 320 px grises.
                habitanteFotografo.enabled = true;
                habitanteFotografo.transform.SetPositionAndRotation(posBaseFotografo, rotBaseFotografo);
                fotografoEnCaminoDeVuelta = false;
            }
            else if (logica.Configuracion != null)
            {
                // Mientras está escondido fuera de la rotonda, pausamos HabitanteEnEscena.Update() para que
                // no arrastre la raíz de vuelta al trípode; su esqueleto ComportamientoMundo3 sigue activo.
                habitanteFotografo.enabled = false;
                EsconditeFotografoDato esc = logica.Configuracion.EsconditeFotografo;
                habitanteFotografo.transform.SetPositionAndRotation(
                    new Vector3(esc.PosicionXZ.x, 0f, esc.PosicionXZ.y),
                    Quaternion.Euler(0f, esc.GiroGrados, 0f));
                fotografoEnCaminoDeVuelta = false;
            }
        }

        void RestaurarFotografoParaCuadroHeredado()
        {
            if (habitanteFotografo && baseFotografoGuardada)
            {
                habitanteFotografo.enabled = true;
                habitanteFotografo.transform.SetPositionAndRotation(posBaseFotografo, rotBaseFotografo);
            }
        }

        void SincronizarEstadoSilueta(bool inmediato)
        {
            if (!silueta) return;
            if (!logica.SiluetaActiva)
            {
                if (inmediato) silueta.Desactivar();
                else silueta.Retirar();
                logica.Marco.AplicarRecorteSilueta(LadoRecorteSilueta.Ninguno, 0f);
                return;
            }

            if (!silueta.Activa)
            {
                Vector3 posInicio = Contexto?.Figura
                    ? Contexto.Figura.transform.position + Vector3.forward * 6.5f + Vector3.right * 1.8f
                    : new Vector3(1.8f, 0f, 52.0f);
                posInicio.y = 0f;
                posInicio.x = Mathf.Clamp(posInicio.x, -3.8f, 3.8f);
                silueta.ActivarParaMundo(3, posInicio, Vector3.back);
            }
        }

        // ---- Acciones puntuales, revelador, Silueta y congelación ----

        bool IntentarInteraccionPuntual(Vector2 posFigXZ)
        {
            // A. Beber la mancha de revelador (combina Rastrear del Barrio 2).
            if (!logica.FotografoEnTripode && !logica.FotografoEncontrado)
            {
                ResultadoPasoRevelador r = logica.Revelador.IntentarBeberMancha(posFigXZ);
                if (r == ResultadoPasoRevelador.ManchaBebida)
                {
                    Vector3 pMancha = new(logica.Configuracion.PosicionManchaOrigenXZ.x, 0.08f, logica.Configuracion.PosicionManchaOrigenXZ.y);
                    HiloDeTinta hilo = Contexto != null ? Contexto.Hilo : null;
                    if (hilo) hilo.EjecutarBeber(pMancha, ColorTintaRevelador, 0.24f);
                    Contexto?.NotificarAccionDeLinea(AccionDeLinea.Beber, pMancha);
                    RegistrarRespuestaPasaje(conAvance: true);
                    ReproducirClip(clipBeberRevelador, 0.55f);
                    RefrescarObjetivoSiCambio(forzar: true);
                    return true;
                }
            }

            // B. Descubrir a quien fotografió en su escondite de esta partida (solo con revelador activo en la línea).
            if (!logica.FotografoEncontrado &&
                logica.Revelador.TieneReveladorEnLinea &&
                logica.Revelador.IntentarDescubrirFotografo(posFigXZ, logica.Marco))
            {
                IniciarRetornoFotografoATripode();
                Vector3 pFoto = new(logica.Configuracion.EsconditeFotografo.PosicionXZ.x, 1.0f, logica.Configuracion.EsconditeFotografo.PosicionXZ.y);
                Contexto?.NotificarAccionDeLinea(AccionDeLinea.Enmarcar, pFoto);
                RegistrarRespuestaPasaje(conAvance: true);
                ReproducirClip(clipDesmontar, 0.50f);
                RefrescarObjetivoSiCambio(forzar: true);
                return true;
            }

            // C. Apartar a la Silueta cuando recorta un borde cercano (combina Tirar del Barrio 1).
            if (silueta && silueta.Activa && silueta.Pasaje.EstadoRecorte.Activo)
            {
                Vector3 posSil = silueta.Posicion;
                Vector3 posBorde = silueta.Pasaje.EstadoRecorte.PuntoBordeMundo;
                float dSil = Vector2.Distance(posFigXZ, new Vector2(posSil.x, posSil.z));
                float dBorde = Vector2.Distance(posFigXZ, new Vector2(posBorde.x, posBorde.z));
                if (Mathf.Min(dSil, dBorde) <= RadioApartarSilueta)
                {
                    silueta.Pasaje.ApartarRecorte();
                    logica.Marco.DespejarRecorteTemporal(4.8f);
                    tiempoTreguaSilueta = 4.8f;
                    alternanciaRecorte++;
                    HiloDeTinta hilo = Contexto != null ? Contexto.Hilo : null;
                    if (hilo) hilo.EjecutarTirar(posBorde, 0.16f);
                    Contexto?.NotificarAccionDeLinea(AccionDeLinea.Tirar, posBorde);
                    RegistrarRespuestaPasaje(conAvance: false);
                    ReproducirClip(clipEnmarcar, 0.45f);
                    RefrescarObjetivoSiCambio(forzar: true);
                    return true;
                }
            }

            return false;
        }

        void ActualizarReveladorYFotografo(Vector2 posFigXZ, float dt)
        {
            if (!logica.FotografoEnTripode)
            {
                ResultadoPasoRevelador paso = logica.Revelador.Actualizar(posFigXZ, dt);
                if (paso == ResultadoPasoRevelador.HuellaRealAvanzada)
                {
                    RegistrarRespuestaPasaje(conAvance: false);
                }
                else if (paso == ResultadoPasoRevelador.TrampaImpresaDescubierta)
                {
                    logica.NotificarTrampaImpresaRevelador();
                    EmitirEscenaDeErrorVisual(
                        TipoEscenaErrorPasaje.RastroFalsoImpreso,
                        new Vector3(logica.Configuracion.PosicionTrampaSiluetaXZ.x, 1.2f, logica.Configuracion.PosicionTrampaSiluetaXZ.y));
                }
                else if (paso == ResultadoPasoRevelador.RastroSecado)
                {
                    HiloDeTinta hilo = Contexto != null ? Contexto.Hilo : null;
                    if (hilo) hilo.LimpiarTinte();
                    RegistrarRespuestaPasaje(conAvance: false);
                }

                // Descubrimiento al meter a quien fotografió dentro del marco caminable tras beber el revelador
                // (evita descubrirlo por accidente al pasar por la galería durante Actos 1 y 2).
                if (!logica.FotografoEncontrado &&
                    logica.Revelador.TieneReveladorEnLinea &&
                    marcoVisibleEnCalle &&
                    logica.Marco.EvaluarPunto(logica.Configuracion.EsconditeFotografo.PosicionXZ, 0.65f) == EstadoEnMarcoPasaje.DentroPostal &&
                    logica.Revelador.IntentarDescubrirFotografo(posFigXZ, logica.Marco))
                {
                    IniciarRetornoFotografoATripode();
                    RegistrarRespuestaPasaje(conAvance: true);
                    ReproducirClip(clipDesmontar, 0.50f);
                }
            }

            if (fotografoEnCaminoDeVuelta && habitanteFotografo && baseFotografoGuardada)
                AvanzarRetornoFotografo(dt);

            if (visualRevelador)
            {
                bool mostrarMancha = !logica.PostalHecha && !logica.FotografoEnTripode;
                visualRevelador.Actualizar(logica.Revelador, mostrarMancha, dt);
            }
        }

        void IniciarRetornoFotografoATripode()
        {
            fotografoEnCaminoDeVuelta = true;
            rutaRetornoFotografo.Clear();
            Vector2[] ruta = logica.Configuracion.EsconditeFotografo.PuntosRutaReal;
            for (int i = ruta.Length - 2; i >= 0; i--)
                rutaRetornoFotografo.Add(new Vector3(ruta[i].x, 0f, ruta[i].y));
            rutaRetornoFotografo.Add(posBaseFotografo);
            indiceRetornoFotografo = 0;
            HiloDeTinta hilo = Contexto != null ? Contexto.Hilo : null;
            if (hilo) hilo.LimpiarTinte();

            if (OpcionesDelJuego.ReducirMovimiento && habitanteFotografo && baseFotografoGuardada)
            {
                habitanteFotografo.enabled = true;
                habitanteFotografo.transform.SetPositionAndRotation(posBaseFotografo, rotBaseFotografo);
                fotografoEnCaminoDeVuelta = false;
                logica.Revelador.MarcarFotografoEnTripode();
                Contexto?.GuardarEstado();
            }
        }

        void AvanzarRetornoFotografo(float dt)
        {
            if (indiceRetornoFotografo >= rutaRetornoFotografo.Count)
            {
                habitanteFotografo.enabled = true;
                habitanteFotografo.transform.SetPositionAndRotation(posBaseFotografo, rotBaseFotografo);
                fotografoEnCaminoDeVuelta = false;
                logica.Revelador.MarcarFotografoEnTripode();
                RegistrarRespuestaPasaje(conAvance: true);
                Contexto?.GuardarEstado();
                RefrescarObjetivoSiCambio(forzar: true);
                return;
            }

            Vector3 destino = rutaRetornoFotografo[indiceRetornoFotografo];
            Vector3 actual = habitanteFotografo.transform.position;
            Vector3 delta = destino - actual;
            delta.y = 0f;
            float dist = delta.magnitude;
            const float velocidadRetorno = 6.4f;

            if (dist <= 0.25f)
            {
                indiceRetornoFotografo++;
                RegistrarRespuestaPasaje(conAvance: false);
                return;
            }

            relojPulsoRetornoFotografo += dt;
            if (relojPulsoRetornoFotografo >= 2.2f)
            {
                relojPulsoRetornoFotografo = 0f;
                RegistrarRespuestaPasaje(conAvance: false);
            }

            Vector3 dir = delta / dist;
            habitanteFotografo.transform.position = actual + dir * Mathf.Min(dist, velocidadRetorno * dt);
            habitanteFotografo.transform.rotation = Quaternion.Slerp(
                habitanteFotografo.transform.rotation,
                Quaternion.LookRotation(dir, Vector3.up),
                dt * 8f);
        }

        void ActualizarSiluetaDelPasaje(Vector3 posFig, float dt)
        {
            if (!silueta) return;
            if (!logica.SiluetaActiva)
            {
                if (silueta.Activa) silueta.Retirar();
                logica.Marco.AplicarRecorteSilueta(LadoRecorteSilueta.Ninguno, 0f);
                return;
            }

            if (!silueta.Activa)
                SincronizarEstadoSilueta(inmediato: false);

            bool enRotonda = posFig.z >= ZInicioRotonda - 2f && posFig.z <= ZFinRotonda + 2f;
            LadoRecorteSilueta lado = logica.CalcularLadoRecorteActual(enRotonda, (alternanciaRecorte % 2) == 1);
            LadoDeMarco ladoSilueta = lado == LadoRecorteSilueta.Izquierda ? LadoDeMarco.Izquierdo : LadoDeMarco.Derecho;

            if (marcoVisibleEnCalle && tiempoTreguaSilueta <= 0f)
            {
                var rect = new RectMarcoCalle(
                    new Vector3(logica.Marco.CentroXZ.x, 0.08f, logica.Marco.CentroXZ.y),
                    logica.Marco.Ancho,
                    logica.Marco.Fondo,
                    new Vector3(logica.Marco.DerechaXZ.x, 0f, logica.Marco.DerechaXZ.y),
                    new Vector3(logica.Marco.AdelanteXZ.x, 0f, logica.Marco.AdelanteXZ.y));

                // Si la figura avanzó a otro tramo del pasaje y la Silueta quedó atrás (> 11,5 m),
                // se despega de un cartel de Le Catalogue cercano a este tramo sin teletransportarse encima.
                Vector3 bordeObjetivo = rect.PuntoDeBorde(ladoSilueta);
                Vector3 deltaSil = bordeObjetivo - silueta.Posicion;
                deltaSil.y = 0f;
                if (silueta.Pasaje.Estado == EstadoActividadSilueta.Caminando && deltaSil.magnitude > 11.5f)
                {
                    float limiteX = enRotonda ? 5.6f : 3.4f;
                    Vector3 desdeLado = ladoSilueta == LadoDeMarco.Izquierdo ? -rect.EjeDerecho : rect.EjeDerecho;
                    Vector3 posCercana = bordeObjetivo + desdeLado * 2.8f + rect.EjeProfundidad * 2.2f;
                    posCercana.x = Mathf.Clamp(posCercana.x, -limiteX, limiteX);
                    posCercana.z = Mathf.Clamp(posCercana.z, ZInicioMarcoCalle + 4f, ZFinMarcoCalle - 4f);
                    posCercana.y = 0f;
                    Vector3 dirHaciaBorde = bordeObjetivo - posCercana;
                    dirHaciaBorde.y = 0f;
                    silueta.ActivarParaMundo(3, posCercana, dirHaciaBorde.sqrMagnitude > 0.01f ? dirHaciaBorde : Vector3.back);
                }

                silueta.Pasaje.ActualizarMarcoObjetivo(rect, ladoSilueta);

                EstadoRecorteMarco rec = silueta.Pasaje.EstadoRecorte;
                if (rec.Activo != recorteSiluetaPrevio)
                {
                    recorteSiluetaPrevio = rec.Activo;
                    RegistrarRespuestaPasaje(conAvance: false);
                }
                if (rec.Activo)
                {
                    LadoRecorteSilueta ladoAplicado = rec.Lado == LadoDeMarco.Izquierdo
                        ? LadoRecorteSilueta.Izquierda
                        : LadoRecorteSilueta.Derecha;
                    logica.Marco.AplicarRecorteSilueta(ladoAplicado, rec.FraccionRecorte);
                }
                else
                {
                    logica.Marco.AplicarRecorteSilueta(LadoRecorteSilueta.Ninguno, 0f);
                }
            }
            else
            {
                logica.Marco.AplicarRecorteSilueta(LadoRecorteSilueta.Ninguno, 0f);
            }
        }

        void ActualizarCongelacionDeHabitantes()
        {
            for (int i = 0; i < habitantes.Count; i++)
            {
                ComportamientoMundo3 h = habitantes[i];
                if (!h || h.CoreografiaActiva || h.EnColor) continue;

                h.VivoFueraDelMarco = true;
                Vector2 pXZ = new(h.transform.position.x, h.transform.position.z);
                bool dentro = marcoVisibleEnCalle && logica.Marco.EvaluarPunto(pXZ, 0.45f) == EstadoEnMarcoPasaje.DentroPostal;
                bool antes = h.CongeladoEnMarco;
                h.CongeladoEnMarco = dentro;
                if (dentro != antes)
                    RegistrarRespuestaPasaje(conAvance: false);
            }
        }

        void ActualizarTranseuntes(float dt, MarcoCaminablePasaje marcoParaEvaluar)
        {
            for (int i = 0; i < transeuntes.Count; i++)
            {
                TranseuntePasaje t = transeuntes[i];
                if (!t) continue;
                t.Actualizar(marcoParaEvaluar, dt, out bool cambio);
                if (cambio)
                    RegistrarRespuestaPasaje(conAvance: false);
            }
        }

        // ---- Evaluación de tomas y gramática ----

        ResultadoTomaPasaje EjecutarTomaDeCuadro(Vector2 posFigXZ, string usoPreferidoOpcional = null)
        {
            SignoEnEscena foco = BuscarSignoCercanoParaToma(posFigXZ);
            if (!foco || !foco.Datos)
            {
                RegistrarRespuestaPasaje(conAvance: false);
                ReproducirClip(clipEnmarcar, 0.35f);
                return new ResultadoTomaPasaje(false, string.Empty, string.Empty, string.Empty, string.Empty,
                    false, MotivoFalloPasaje.SinSignoEnFoco, TipoEscenaErrorPasaje.Ninguna, null, null, string.Empty);
            }

            string id = foco.Datos.idSigno;
            ResultadoTomaPasaje res;

            if (id == LogicaJuegoPasaje.IdSignoUmbral)
            {
                RecogerElementosDeSigno(foco, bufferElementos);
                res = logica.EvaluarEscaparate(bufferElementos);
            }
            else if (id == LogicaJuegoPasaje.IdSignoTaza)
            {
                RecogerElementosDeSigno(foco, bufferElementos);
                res = logica.EvaluarTazaExotique(bufferElementos);
            }
            else if (id == LogicaJuegoPasaje.IdSignoPostal)
            {
                RecogerElementosDePostal(bufferElementos, out Vector2 posVend, out Vector2 posTall);
                res = logica.EvaluarPostalClave(bufferElementos, posVend, posTall, usoPreferidoOpcional);
            }
            else if (id == LogicaJuegoPasaje.IdSignoRelectura)
            {
                RecogerElementosDeSigno(foco, bufferElementos);
                res = logica.EvaluarRelecturaToldo(bufferElementos);
            }
            else
            {
                return new ResultadoTomaPasaje(false, id, string.Empty, string.Empty, string.Empty,
                    false, MotivoFalloPasaje.SinSignoEnFoco, TipoEscenaErrorPasaje.Ninguna, null, null, string.Empty);
            }

            AlEvaluarToma?.Invoke(res);

            if (res.Exito)
            {
                // En la postal clave garantizamos que el fotógrafo esté en su trípode antes de lanzar EscenaDePostal.
                if (foco == signoPostal && habitanteFotografo && baseFotografoGuardada)
                {
                    habitanteFotografo.enabled = true;
                    habitanteFotografo.transform.SetPositionAndRotation(posBaseFotografo, rotBaseFotografo);
                }

                for (int i = 0; i < habitantes.Count; i++)
                    if (habitantes[i]) habitantes[i].CongeladoEnMarco = false;

                string idCosa = id == LogicaJuegoPasaje.IdSignoTaza ? "saco-cafe-almacenes" : null;
                if (RehacerSigno(id, res.IdForma, res.IdPersonaUso, out _, idCosa: idCosa, permitirRelectura: true))
                {
                    ReproducirClip(clipDesmontar, 0.60f);
                    SincronizarEstadoSilueta(inmediato: false);
                }
            }
            else if (res.EscenaError != TipoEscenaErrorPasaje.Ninguna)
            {
                EmitirEscenaDeErrorVisual(res.EscenaError, foco.transform.position + Vector3.up * 1.4f);
            }

            RefrescarObjetivoSiCambio(forzar: true);
            return res;
        }

        readonly SignoEnEscena[] candidatosSignoToma = new SignoEnEscena[4];

        SignoEnEscena BuscarSignoCercanoParaToma(Vector2 posFigXZ)
        {
            candidatosSignoToma[0] = signoUmbral;
            candidatosSignoToma[1] = signoTaza;
            candidatosSignoToma[2] = signoPostal;
            candidatosSignoToma[3] = signoRelectura;
            SignoEnEscena mejor = null;
            float menorDist = float.PositiveInfinity;
            Vector2 centroMarco = logica.Marco.CentroXZ;

            for (int i = 0; i < candidatosSignoToma.Length; i++)
            {
                SignoEnEscena s = candidatosSignoToma[i];
                if (!s) continue;
                Vector2 p = new(s.transform.position.x, s.transform.position.z);
                float d = Mathf.Min(Vector2.Distance(posFigXZ, p), Vector2.Distance(centroMarco, p));
                float radio = s == signoPostal ? RadioZonaSigno + 2.6f : RadioZonaSigno;
                if (d <= radio && d < menorDist)
                {
                    menorDist = d;
                    mejor = s;
                }
            }
            return mejor;
        }

        void RecogerElementosDeSigno(SignoEnEscena signo, List<ElementoCuadroPasaje> destino)
        {
            destino.Clear();
            if (!signo) return;
            for (int i = 0; i < signo.Puntos.Count; i++)
            {
                PuntoDeElemento pt = signo.Puntos[i];
                if (!pt) continue;
                Vector3 pos = pt.PosicionAnclaMundo;
                destino.Add(new ElementoCuadroPasaje(pt.IdElemento, new Vector2(pos.x, pos.z), 0.26f));
            }
        }

        /// <summary>
        /// Fuente única para las anclas de decisión de uso de la postal clave
        /// (compartida entre el indicador en rotonda y la evaluación de la toma).
        /// </summary>
        public static void CalcularAnclasPostal(
            Vector3 posVendedora,
            Vector3 posTaller,
            Vector3 posCarga,
            Vector3 posTelon,
            out Vector2 anclaVendedora,
            out Vector2 anclaTaller)
        {
            anclaVendedora = new Vector2((posVendedora.x + posCarga.x) * 0.5f, (posVendedora.z + posCarga.z) * 0.5f + 0.65f);
            anclaTaller = new Vector2((posTaller.x + posTelon.x) * 0.5f - 0.6f, posTelon.z + 0.60f);
        }

        public void ObtenerAnclasPostal(out Vector2 anclaVendedora, out Vector2 anclaTaller)
        {
            Vector3 pv = basesEstudioGuardadas ? posBaseVendedora : PosBaseVendedoraRespaldo;
            Vector3 pt = basesEstudioGuardadas ? posBaseTaller : PosBaseTallerRespaldo;
            Vector3 pc = basesEstudioGuardadas ? posBaseCarga : PosBaseCargaRespaldo;
            Vector3 pTel = basesEstudioGuardadas ? posBaseTelon : PosBaseTelonRespaldo;
            CalcularAnclasPostal(pv, pt, pc, pTel, out anclaVendedora, out anclaTaller);
        }

        void RecogerElementosDePostal(List<ElementoCuadroPasaje> destino, out Vector2 anclaVendedora, out Vector2 anclaTaller)
        {
            destino.Clear();
            Vector3 pv = basesEstudioGuardadas ? posBaseVendedora : PosBaseVendedoraRespaldo;
            Vector3 pt = basesEstudioGuardadas ? posBaseTaller : PosBaseTallerRespaldo;
            Vector3 pc = basesEstudioGuardadas ? posBaseCarga : PosBaseCargaRespaldo;
            Vector3 pTel = basesEstudioGuardadas ? posBaseTelon : PosBaseTelonRespaldo;
            Vector3 pFoto = basesEstudioGuardadas ? posBaseParteFotografo : PosBaseFotografoRespaldo;

            // Anclas equilibradas y fijas de cada mitad del estudio (mitad sur: vendedora y carga; mitad norte: taller y telón)
            // para que encuadrar o releer los cuatro elementos elija con naturalidad ambos usos sin deriva tras EscenaDePostal.
            ObtenerAnclasPostal(out anclaVendedora, out anclaTaller);

            destino.Add(new ElementoCuadroPasaje("la-vendedora", new Vector2(pv.x, pv.z), 0.90f));
            destino.Add(new ElementoCuadroPasaje("taller-telon", new Vector2(pt.x, pt.z), 0.90f));
            destino.Add(new ElementoCuadroPasaje("parte-carga", new Vector2(pc.x, pc.z), 0.95f));
            destino.Add(new ElementoCuadroPasaje("parte-telon", new Vector2(pTel.x, pTel.z), 1.40f));
            destino.Add(new ElementoCuadroPasaje("parte-fotografo", new Vector2(pFoto.x, pFoto.z), 1.00f));
        }

        void EmitirEscenaDeErrorVisual(TipoEscenaErrorPasaje tipo, Vector3 puntoObjetivo)
        {
            ultimaEscenaError = tipo;
            RegistrarEscenaDeError(tipo.ToString());
            ReproducirClip(clipErrorPostal, 0.48f);

            TranseuntePasaje cercano = BuscarTranseunteMasCercano(puntoObjetivo);
            if (cercano) cercano.ActivarEscenaError(puntoObjetivo, 2.5f);

            AlEmitirEscenaDeErrorPasaje?.Invoke(tipo);
        }

        TranseuntePasaje BuscarTranseunteMasCercano(Vector3 punto)
        {
            TranseuntePasaje mejor = null;
            float menor = float.PositiveInfinity;
            for (int i = 0; i < transeuntes.Count; i++)
            {
                TranseuntePasaje t = transeuntes[i];
                if (!t) continue;
                float d = (t.transform.position - punto).sqrMagnitude;
                if (d < menor) { menor = d; mejor = t; }
            }
            return mejor;
        }

        Transform BuscarHabitanteMasCercano(Vector3 punto)
        {
            Transform mejor = null;
            float menor = float.PositiveInfinity;
            for (int i = 0; i < habitantes.Count; i++)
            {
                ComportamientoMundo3 h = habitantes[i];
                if (!h) continue;
                float d = (h.transform.position - punto).sqrMagnitude;
                if (d < menor) { menor = d; mejor = h.transform; }
            }
            return mejor;
        }

        Vector3? CalcularIndicadorUsoEnRotonda(Vector2 posFigXZ, out bool esUsoTaller)
        {
            esUsoTaller = false;
            if (!marcoVisibleEnCalle || !logica.FotografoEnTripode || !signoPostal) return null;
            if (Mathf.Abs(posFigXZ.y - ZCentroRotonda) > 10.5f) return null;

            ObtenerAnclasPostal(out Vector2 anclaVend, out Vector2 anclaTall);
            string uso = logica.DeterminarUsoPostal(anclaVend, anclaTall);
            usoDestacadoActual = uso;
            esUsoTaller = uso == EscenaDePostal.IdTaller;
            Vector3 pvBase = basesEstudioGuardadas ? posBaseVendedora : PosBaseVendedoraRespaldo;
            Vector3 ptBase = basesEstudioGuardadas ? posBaseTaller : PosBaseTallerRespaldo;
            Vector3 pvVis = habitanteVendedora ? habitanteVendedora.transform.position : pvBase;
            Vector3 ptVis = habitanteTaller ? habitanteTaller.transform.position : ptBase;
            return esUsoTaller ? ptVis : pvVis;
        }

        void ActualizarHiloDeTinta()
        {
            HiloDeTinta hilo = Contexto?.Hilo;
            if (!hilo) return;

            if (!marcoVisibleEnCalle)
            {
                hilo.CerrarMarco();
                hilo.TemblorCercania = 0f;
                return;
            }

            if (logica.Revelador.TieneReveladorEnLinea)
                hilo.FijarTinte(ColorTintaRevelador, logica.Revelador.HumedadNormalizada);
            else if (hilo.EstaTenido)
                hilo.LimpiarTinte();

            Vector3 centroMarco = new(logica.Marco.CentroXZ.x, 0.24f, logica.Marco.CentroXZ.y);
            Vector3 dirAde = new(logica.Marco.AdelanteXZ.x, 0f, logica.Marco.AdelanteXZ.y);
            Quaternion rotMarco = dirAde.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dirAde, Vector3.up) : Quaternion.identity;
            hilo.FijarMarco(centroMarco, new Vector2(logica.Marco.AnchoEfectivo, logica.Marco.Fondo), rotMarco);
            hilo.TemblorCercania = logica.Revelador.TieneReveladorEnLinea ? 0.55f : (logica.Marco.Ensanchando ? 0.28f : 0f);
        }

        void ActualizarAvisoContextual(Vector2 posFigXZ)
        {
            if (!marcoVisibleEnCalle)
            {
                OcultarAvisoAccion();
                return;
            }

            if (!logica.FotografoEnTripode && !logica.FotografoEncontrado &&
                logica.Revelador.EstaCercaDeManchaOrigen(posFigXZ))
            {
                Vector3 p = new(logica.Configuracion.PosicionManchaOrigenXZ.x, 0.6f, logica.Configuracion.PosicionManchaOrigenXZ.y);
                MostrarAvisoAccion(new DatosAvisoAccion("linea.accion.beber", p, enAlcance: true, distancia: 1.5f));
                return;
            }

            if (silueta && silueta.Activa && silueta.Pasaje.EstadoRecorte.Activo)
            {
                Vector3 pBorde = silueta.Pasaje.EstadoRecorte.PuntoBordeMundo;
                float d = Vector2.Distance(posFigXZ, new Vector2(pBorde.x, pBorde.z));
                if (d <= RadioApartarSilueta)
                {
                    MostrarAvisoAccion(new DatosAvisoAccion("linea.accion.tirar", pBorde + Vector3.up * 0.9f, enAlcance: true, distancia: d));
                    return;
                }
            }

            SignoEnEscena cercano = BuscarSignoCercanoParaToma(posFigXZ);
            if (cercano)
            {
                string clave = logica.Marco.Ensanchando ? "linea.accion.enmarcar_cerrar" : "linea.accion.enmarcar";
                Vector3 p = new(logica.Marco.CentroXZ.x, 1.0f, logica.Marco.CentroXZ.y);
                MostrarAvisoAccion(new DatosAvisoAccion(clave, p, enAlcance: true, distancia: 2.0f));
                return;
            }

            OcultarAvisoAccion();
        }

        void OcultarMarcoYRestaurarHilo()
        {
            marcoVisibleEnCalle = false;
            if (visualMarco) visualMarco.ActualizarVisual(logica.Marco, visible: false, 0f);
            HiloDeTinta hilo = Contexto != null ? Contexto.Hilo : null;
            if (hilo)
            {
                hilo.CerrarMarco();
                if (hilo.EstaTenido) hilo.LimpiarTinte();
                hilo.TemblorCercania = 0f;
            }
        }

        bool EstaEnEscenaPostalActiva() => escenaPostal && escenaPostal.Estado == EstadoEscenaPostal.EnCurso;

        void RegistrarRespuestaPasaje(bool conAvance)
        {
            logica.RegistrarRespuestaDelMundo(conAvance);
            RegistrarRespuestaDelMundo(conAvance);
        }

        void RefrescarObjetivoSiCambio(bool forzar = false)
        {
            int hechos = logica.HitosHechos;
            string claveAhora = logica.ObtenerClaveAhora();
            bool term = Terminado;
            if (!forzar && hechos == ultimoHitos && claveAhora == ultimaClaveAhora && term == ultimoTerminado)
                return;

            ultimoHitos = hechos;
            ultimaClaveAhora = claveAhora;
            ultimoTerminado = term;
            NotificarCambioObjetivo();
        }

        void ReproducirClip(AudioClip clip, float volumen)
        {
            if (!clip || !Application.isPlaying) return;
            if (!fuenteSfx)
            {
                fuenteSfx = gameObject.AddComponent<AudioSource>();
                fuenteSfx.playOnAwake = false;
                fuenteSfx.loop = false;
                fuenteSfx.spatialBlend = 0f;
            }
            MemoriaSonido.AsegurarCargado(clip);
            fuenteSfx.PlayOneShot(clip, volumen * MezcladorDeVolumen.Voces);
        }

        /// <summary>
        /// Respaldo en memoria solo cuando esta rama corre aislada sin los JSON integrados de sonido.
        /// Nunca sobrescribe las claves oficiales de <c>Resources/Textos/{es,fr,en}.json</c>.
        /// </summary>
        static void AsegurarRespaldoTextosPasajeSiFaltan()
        {
            if (TextosDelJuego.ObtenerTabla(IdiomaJuego.Espanol) is not Dictionary<string, string> tabla)
                return;
            if (tabla.ContainsKey(LogicaJuegoPasaje.ClaveObjetivo))
                return;

            tabla["pasaje.objetivo"] = "Que se vea lo que dejó fuera la postal";
            tabla["pasaje.frase_salida"] = "Toda imagen deja algo fuera";
            tabla["pasaje.ahora.escaparate"] = "El cristal del escaparate esconde algo en su reflejo";
            tabla["pasaje.ahora.taza"] = "Un adjetivo impreso tapa quién lava la loza y de qué saco sale el café";
            tabla["pasaje.ahora.silueta_recorte"] = "La silueta recorta el marco por un lado: elige qué dejar fuera";
            tabla["pasaje.ahora.buscar_revelador"] = "Falta quien fotografió; junto al trípode hay una mancha de revelador";
            tabla["pasaje.ahora.seguir_revelador"] = "Unas huellas de revelador varían y otras son todas idénticas";
            tabla["pasaje.ahora.fotografo_vuelve"] = "Quien fotografió regresa al estudio de la rotonda";
            tabla["pasaje.ahora.postal_reunir"] = "Reúne en un solo cuadro a la vendedora, su carga, el telón y quien fotografió";
            tabla["pasaje.ahora.postal_silueta"] = "La silueta estrecha el marco de la postal: algo queda fuera";
            tabla["pasaje.error.escaparate"] = "El cuadro dejó fuera el bastidor o el reflejo de la trastienda";
            tabla["pasaje.error.taza"] = "Solo entró la etiqueta: faltan el saco, el lavado o quien puso el nombre";
            tabla["pasaje.error.silueta_recorte"] = "La silueta recortó parte del oficio fuera del cuadro";
            tabla["pasaje.error.falta_fotografo"] = "El trípode está solo: falta quien fotografió esta pose";
            tabla["pasaje.error.postal"] = "La postal volvió a dejar fuera parte de la escena";
            tabla["pasaje.error.rastro_falso"] = "Esas huellas eran todas idénticas: las imprimió la silueta";
            tabla["pasaje.error.relectura"] = "Faltó meter la costura o el brazo de hierro del toldo";
            tabla["pasaje.ayuda.voz.escaparate"] = "El vidrio solo enseña el abanico si no miras lo que refleja detrás.";
            tabla["pasaje.ayuda.voz.silueta"] = "Esa silueta siempre recorta el borde que más le estorba.";
            tabla["pasaje.ayuda.voz.revelador"] = "El revelador gotea distinto cuando camina una persona que cuando imprime un cartel.";
            tabla["pasaje.ayuda.voz.postal"] = "La gente fotografía el cartón y nadie mira quién carga la cesta ni quién pintó el telón.";
            tabla["pasaje.guia.marco"] = "Tu línea forma un marco al caminar: dentro se detiene como postal; mantén {0} para ensancharlo.";
            tabla["pasaje.guia.uso_vendedora"] = "Al centrar el cuadro sobre la vendedora, decide cómo aparece.";
            tabla["pasaje.guia.uso_taller"] = "Al centrar el cuadro sobre el telón, firma quien lo pintó.";
        }
    }
}
