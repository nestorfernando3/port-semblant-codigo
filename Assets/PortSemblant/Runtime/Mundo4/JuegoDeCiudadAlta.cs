using System;
using System.Collections.Generic;
using PortSemblant.Comun;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Silueta;
using PortSemblant.Sonido;
using UnityEngine;

namespace PortSemblant.Mundo4
{
    /// <summary>
    /// Juego callejero de Ciudad Alta (Mundo 4 · Disputar · «¿Quién le puso ese nombre?»).
    /// Implementa <see cref="JuegoDeBarrioBase"/> (<see cref="IJuegoDeBarrio"/>) y coordina:
    /// - Enseñar en el banco (Terraza 1),
    /// - Complicar en la grúa combinando tirar/distinguir del Mercado (Terraza 2),
    /// - Torcer con la Silueta (<see cref="ControladorSilueta"/>) juntando firmas idénticas alrededor de la placa,
    /// - Llevar dos grupos (Port-Semblant y La Otra Orilla) a la plaza sin borrar a ninguno,
    /// - Elegir o releer ambos usos (biblioteca o plaza) pasando íntegro por <see cref="GramaticaDelSigno"/>,
    /// - Conservar intactos la oficina vacía, el cuadro del jugador en venta, el balcón sobre la ciudad tendida y su silencio.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed class JuegoDeCiudadAlta : JuegoDeBarrioBase
    {
        public const float AlcanceInteraccion = 3.75f;
        public const float RadioLlegadaSigno = 3.85f;
        const float DuracionAnclaHilo = 0.28f;
        const int MaxPuntosRastro = 96;
        const float PasoGrabacionRastro = 0.35f;

        public static readonly Vector3 PosBancoDestino = new(11.5f, 1.5f, 43.5f);
        public static readonly Vector3 PosGruaDestino = new(-11.5f, 4.5f, 74.5f);
        public static readonly Vector3 PosPlacaPlaza = new(0.0f, 7.5f, 117.5f);
        public static readonly Vector3 PosLadoPortSemblant = new(-3.2f, 7.5f, 114.2f);
        public static readonly Vector3 PosLadoLaOtraOrilla = new(3.2f, 7.5f, 114.2f);
        public static readonly Vector3 PosCajaDestino = new(25.2f, 7.5f, 108.5f);

        [SerializeField] Material matPintadoBanc12;
        [SerializeField] Material matPintadoMirador;
        [SerializeField] Material matPintadoGrue407;
        [SerializeField] Material matPintadoGarua;
        [SerializeField] Material matPintadoPortSemblant;
        [SerializeField] Material matPintadoLaOtraOrilla;
        [SerializeField] Material matPintadoProduit;
        [SerializeField] Material matPintadoCanaSal;
        [SerializeField] Material matImpresoBanc12;
        [SerializeField] Material matImpresoGrue407;
        [SerializeField] Material matImpresoPortSemblant;
        [SerializeField] Material matImpresoProduit;
        [SerializeField] Material matHierroSoporte;
        [SerializeField] Material matTintaBase;

        [SerializeField] AudioClip clipInvitar;
        [SerializeField] AudioClip clipPintarSuelo;
        [SerializeField] AudioClip clipCartelPapel;
        [SerializeField] AudioClip clipRechazo;

        SilencioDelBalcon silencioBalcon;
        GestoDespegarCopias gestoOficina;

        LogicaJuegoCiudadAlta logica;
        PintorSueloCiudadAlta pintorSuelo;
        ControladorSilueta silueta;
        AudioSource fuenteSfx;

        readonly List<VozDeCiudadAlta> vocesEscena = new(12);
        readonly Dictionary<string, VozDeCiudadAlta> vocesPorId = new(StringComparer.Ordinal);
        readonly List<ElementoInteractivoCiudadAlta> interactivos = new(20);
        readonly Dictionary<string, ElementoInteractivoCiudadAlta> cartelesPorId = new(StringComparer.Ordinal);
        readonly Dictionary<string, ElementoInteractivoCiudadAlta> referenciasPorId = new(StringComparer.Ordinal);
        readonly Dictionary<string, Transform> anclasHabitanteCache = new(StringComparer.Ordinal);
        readonly List<Vector3> rastroFigura = new(MaxPuntosRastro);

        ActoCiudadAlta ultimoActoHuella = (ActoCiudadAlta)(-1);
        int ultimoHechosHuella = -1;
        string ultimaClaveHuella;
        string huellaAyudaCache = string.Empty;

        bool escenaPreparada;
        bool enBalconCache;
        Vector3 ultimaPosFigura;
        float velocidadFigura;
        float enfriamientoAvisoSigno;
        float relojMurmulloVivo;
        bool siluetaEstabaActiva;
        int ultimaFirmaSiluetaProcesada;
        bool atrayendoPuntaPropia;

        enum TipoCandidato { Ninguno, Silueta, Cartel, Voz, Referencia, PoloBiblioteca, PoloPlaza }
        struct CandidatoAccion
        {
            public TipoCandidato Tipo;
            public AccionDeLinea AccionLinea;
            public string ClaveEtiqueta;
            public string IdObjetivo;
            public Vector3 PuntoMundo;
            public float Distancia;
        }
        CandidatoAccion candidatoActual;

        // ---- Contrato JuegoDeBarrioBase / IObjetivoDeBarrio ----

        public override string IdMundo => IdsCiudadAlta.IdMundo;
        public override int OrdenMundo => 4;
        public override AccionDeLinea AccionPrincipal => AccionDeLinea.Invitar;
        public override bool Listo => base.Listo && escenaPreparada && logica != null;

        public override string ClaveObjetivo
        {
            get
            {
                if (silencioBalcon && silencioBalcon.EnBalcon) return string.Empty;
                string clave = logica != null ? logica.CalcularClaveObjetivo() : "ciudad.objetivo";
                string resuelto = TextosDelJuego.Obtener(clave);
                return string.Equals(resuelto, clave, StringComparison.Ordinal) ? TextosCiudadAlta.Obtener(clave) : clave;
            }
        }

        public override string ClaveAhora
        {
            get
            {
                if (silencioBalcon && silencioBalcon.EnBalcon) return string.Empty;
                if (logica == null) return string.Empty;
                string clave = logica.CalcularClaveAhora();
                string resuelto = TextosDelJuego.Obtener(clave);
                return string.Equals(resuelto, clave, StringComparison.Ordinal) ? TextosCiudadAlta.Obtener(clave) : clave;
            }
        }

        public override int Hechos => logica != null ? logica.Hechos : 0;
        public override int Total => logica != null ? logica.Total : LogicaJuegoCiudadAlta.TotalHitosPrincipales;
        public override bool Terminado => logica != null && logica.Terminado;

        public override Transform LugarSenalado
        {
            get
            {
                if (silencioBalcon && silencioBalcon.EnBalcon) return null;
                return base.LugarSenalado;
            }
        }

        // ---- Acceso de lectura para pruebas y pilotos ----

        public LogicaJuegoCiudadAlta Logica => logica;
        public ControladorSilueta Silueta => silueta;
        public PintorSueloCiudadAlta PintorSuelo => pintorSuelo;
        public IReadOnlyList<VozDeCiudadAlta> VocesEnEscena => vocesEscena;
        public IReadOnlyList<ElementoInteractivoCiudadAlta> ElementosInteractivos => interactivos;
        public bool HayAccionAlAlcance => candidatoActual.Tipo != TipoCandidato.Ninguno;
        public string ClaveAccionActual => candidatoActual.ClaveEtiqueta ?? string.Empty;

        public void PrepararMaterialesEnEditor(
            Material banc12, Material mirador, Material grue407, Material garua,
            Material portSemblant, Material laOtraOrilla, Material produit, Material canaSal,
            Material impBanc12, Material impGrue407, Material impPortSemblant, Material impProduit,
            Material hierroSoporte, Material tintaBase,
            AudioClip sfxInvitar, AudioClip sfxPintar, AudioClip sfxPapel, AudioClip sfxRechazo)
        {
            matPintadoBanc12 = banc12;
            matPintadoMirador = mirador;
            matPintadoGrue407 = grue407;
            matPintadoGarua = garua;
            matPintadoPortSemblant = portSemblant;
            matPintadoLaOtraOrilla = laOtraOrilla;
            matPintadoProduit = produit;
            matPintadoCanaSal = canaSal;
            matImpresoBanc12 = impBanc12;
            matImpresoGrue407 = impGrue407;
            matImpresoPortSemblant = impPortSemblant;
            matImpresoProduit = impProduit;
            matHierroSoporte = hierroSoporte;
            matTintaBase = tintaBase;
            clipInvitar = sfxInvitar;
            clipPintarSuelo = sfxPintar;
            clipCartelPapel = sfxPapel;
            clipRechazo = sfxRechazo;
        }

        void OnDestroy()
        {
            RetenerClips(false);
            if (silueta && silueta.CiudadAlta != null)
                silueta.CiudadAlta.AlEstamparFirma -= AlEstamparFirmaSiluetaVisual;
        }

        protected override void AlActivar(ContextoDeBarrio contexto)
        {
            silencioBalcon = FindAnyObjectByType<SilencioDelBalcon>();
            gestoOficina = FindAnyObjectByType<GestoDespegarCopias>();
            RetenerClips(true);

            if (contexto != null && contexto.Figura)
                ultimaPosFigura = contexto.Figura.transform.position;

            if (!TryGetComponent(out fuenteSfx))
                fuenteSfx = gameObject.AddComponent<AudioSource>();
            fuenteSfx.playOnAwake = false;
            fuenteSfx.spatialBlend = 0f;

            if (!TryGetComponent(out pintorSuelo))
                pintorSuelo = gameObject.AddComponent<PintorSueloCiudadAlta>();
            pintorSuelo.PrepararMateriales(
                matPintadoBanc12, matPintadoMirador, matPintadoGrue407, matPintadoGarua,
                matPintadoPortSemblant, matPintadoLaOtraOrilla, matPintadoProduit, matPintadoCanaSal,
                matImpresoPortSemblant, matTintaBase);

            int semilla = SemillaActiva > 0 ? SemillaActiva : 4201;
            logica = new LogicaJuegoCiudadAlta(semilla);
            ConectarEventosLogica();

            anclasHabitanteCache.Clear();
            ConstruirReferenciasYPolos();
            EnlazarHabitantesDeEscena();
            AsegurarSiluetaEnEscena();

            SincronizarDesdeProgresoDePartida(contexto != null && contexto.Gestor ? contexto.Gestor.EstadoPartida : null);
            ReubicarVocesYCartelesSegunPlan();
            pintorSuelo.Sincronizar(logica.TrazosSuelo);
            OcultarPuntosDeVinculoResiduales(ocultar: true);

            escenaPreparada = true;
            enBalconCache = silencioBalcon && silencioBalcon.EnBalcon;
            NotificarCambioObjetivo();
        }

        protected override void AlDesactivar()
        {
            RetenerClips(false);
            if (silueta && silueta.Activa) silueta.Desactivar();
            siluetaEstabaActiva = false;
            SoltarAtraccionPuntaPropia();
            OcultarAvisoAccion();
        }

        protected override void AlReiniciarConSemilla(int semilla)
        {
            if (logica == null) logica = new LogicaJuegoCiudadAlta(semilla);
            else logica.ReiniciarConSemilla(semilla);

            ultimaFirmaSiluetaProcesada = 0;
            rastroFigura.Clear();
            if (pintorSuelo) pintorSuelo.LimpiarTodo();
            if (Contexto != null && Contexto.Globos) Contexto.Globos.Ocultar();

            if (silueta)
            {
                silueta.CiudadAlta.LimpiarFirmas();
                silueta.Desactivar();
            }
            siluetaEstabaActiva = false;

            if (escenaPreparada)
            {
                ReubicarVocesYCartelesSegunPlan();
                OcultarPuntosDeVinculoResiduales(ocultar: true);
            }
        }

        public override string SerializarEstadoBarrio() =>
            logica != null ? logica.ExportarJson() : string.Empty;

        public override void RestaurarEstadoBarrio(string estadoJson, DatosDeProgreso progreso)
        {
            if (logica == null)
                logica = new LogicaJuegoCiudadAlta(SemillaActiva > 0 ? SemillaActiva : 4201);

            if (!string.IsNullOrWhiteSpace(estadoJson))
            {
                logica.ImportarJson(estadoJson);
                SemillaActiva = logica.Semilla;
            }
            else
            {
                // Restaurar solo lee: quien asegura la semilla en la partida es GestorDeMundo, y nunca en visita de prueba.
                int semilla = progreso != null ? progreso.ObtenerSemillaBarrio(IdMundo) : 0;
                if (semilla <= 0) semilla = SemillaActiva > 0 ? SemillaActiva : 4201;
                SemillaActiva = semilla;
                logica.ReiniciarConSemilla(semilla);
            }

            SincronizarDesdeProgresoDePartida(progreso);
            if (escenaPreparada)
            {
                rastroFigura.Clear();
                ReubicarVocesYCartelesSegunPlan();
                if (pintorSuelo) pintorSuelo.Sincronizar(logica.TrazosSuelo);
                SincronizarEstadoSiluetaDesdeLogica();
                OcultarPuntosDeVinculoResiduales(ocultar: true);
            }
            NotificarCambioObjetivo();
        }

        protected override void AlActualizar(float dt, bool bloqueado)
        {
            if (!escenaPreparada || logica == null) return;

            ComprobarSilencioBalcon();

            Transform tFig = Contexto?.Figura ? Contexto.Figura.transform : null;
            if (tFig)
            {
                Vector3 posActual = tFig.position;
                Vector3 difXZ = new(posActual.x - ultimaPosFigura.x, 0f, posActual.z - ultimaPosFigura.z);
                velocidadFigura = dt > 0.0001f ? difXZ.magnitude / dt : 0f;
                ultimaPosFigura = posActual;
                GrabarRastroFigura(posActual);
            }

            if (!bloqueado)
            {
                if (enfriamientoAvisoSigno > 0f)
                    enfriamientoAvisoSigno = Mathf.Max(0f, enfriamientoAvisoSigno - dt);

                ActualizarCalmaParaVocesPausadas(dt);
                ActualizarSiluetaEnEscena(dt);
                ActualizarPasoYPinturaSuelo();
                ActualizarLlegadasAutomaticasASignos();
                ActualizarCandidatoYAviso();
                ActualizarMurmullosVivos(dt);
            }
            else
            {
                OcultarAvisoAccion();
            }

            bool menuAbierto = Contexto?.Gestor && Contexto.Gestor.Menu && Contexto.Gestor.Menu.Abierto;
            if (!menuAbierto)
                ActualizarMovimientoVoces(dt);
        }

        public override bool IntentarEjecutarAccionDeLinea(SolicitudAccionDeLinea solicitud)
        {
            if (!escenaPreparada || logica == null) return false;
            if (gestoOficina && gestoOficina.Disponible) return false;
            if (Contexto != null && Contexto.Movimiento &&
                (Contexto.Movimiento.Bloqueado || Contexto.Movimiento.EstaEnElAire ||
                 Contexto.Movimiento.EstaEnMancha || Contexto.Movimiento.SuprimirMovimientoPorRescate))
                return false;

            // Soporta pulsación directa (mantener o alternar) y también soltar una invitación sostenida.
            bool disparar = solicitud.Pulso || solicitud.InicioSostenida;
            if (!disparar) return false;

            ActualizarCandidatoYAviso();
            return EjecutarCandidato(candidatoActual);
        }

        /// <summary>Permite a las pruebas ejecutar la acción contextual vigente en calle.</summary>
        public bool EjecutarAccionActual()
        {
            if (!escenaPreparada || logica == null) return false;
            ActualizarCandidatoYAviso();
            return EjecutarCandidato(candidatoActual);
        }

        protected override ContextoDeAyudaDeBarrio ResolverContextoDeAyuda()
        {
            if (logica == null || logica.Terminado || (silencioBalcon && silencioBalcon.EnBalcon))
                return default;

            string clave = logica.CalcularClaveAhora();
            Transform objetivo = null;
            if (!logica.BancoRehecho)
            {
                VozDeCiudadAlta vBanco = BuscarPrimeraVozEsperandoDeSigno(IdsCiudadAlta.SignoUmbralBanco);
                objetivo = vBanco ? vBanco.RaizHabitante : null;
            }
            else if (!logica.GruaRehecha)
            {
                if (!logica.CajaGemelaDistinguida && cartelesPorId.TryGetValue(IdsCiudadAlta.RefGruaCajaGemela, out ElementoInteractivoCiudadAlta cg) && cg)
                    objetivo = cg.transform;
                else
                {
                    VozDeCiudadAlta vGrua = BuscarPrimeraVozEsperandoDeSigno(IdsCiudadAlta.SignoDesarrolloGrua);
                    objetivo = vGrua ? vGrua.RaizHabitante : null;
                }
            }
            else if (!logica.DosGruposReunidosEnPlaza)
            {
                VozDeCiudadAlta vPlaza = BuscarPrimeraVozEsperandoDeSigno(IdsCiudadAlta.SignoClaveNombreCiudad);
                objetivo = vPlaza ? vPlaza.RaizHabitante : null;
            }
            else
                objetivo = BuscarAnclaDeHabitantePorId(IdsCiudadAlta.PersonaQuienCuidaBiblioteca);

            ActoCiudadAlta acto = logica.ActoActual;
            int hechos = logica.Hechos;
            if (acto != ultimoActoHuella || hechos != ultimoHechosHuella || !string.Equals(clave, ultimaClaveHuella, StringComparison.Ordinal))
            {
                ultimoActoHuella = acto;
                ultimoHechosHuella = hechos;
                ultimaClaveHuella = clave;
                huellaAyudaCache = $"{acto}:{hechos}:{clave}";
            }

            return new ContextoDeAyudaDeBarrio
            {
                Huella = huellaAyudaCache,
                ClaveComentario = clave,
                ClaveIndicacion = clave,
                DestinoTransform = objetivo,
                DestinoMundo = objetivo ? objetivo.position : PosPlacaPlaza,
                TieneDestino = objetivo != null,
                AnclaComentario = objetivo,
            };
        }

        // ---- Eventos de la lógica pura ----

        void ConectarEventosLogica()
        {
            logica.AlSumarseVoz += f =>
            {
                Transform tFig = Contexto?.Figura ? Contexto.Figura.transform : null;
                if (vocesPorId.TryGetValue(f.idPersona, out VozDeCiudadAlta v))
                {
                    v.AplicarEstado(EstadoVozHabitante.Siguiendo, teletransportar: false, tFig);
                    MostrarGloboTraducido(ClaveVozParaNombre(f.nombreQueDice), v.RaizHabitante, Vector3.up * 2.15f, 2.6f);
                }
                ReproducirSfx(clipInvitar, 0.72f);
                RegistrarRespuestaDelMundo(conAvance: true);
                NotificarCambioObjetivo();
            };

            logica.AlOcurrirEscenaError += err =>
            {
                Transform ancla = Contexto?.Figura ? Contexto.Figura.transform : transform;
                Transform objetivoGesto = null;
                if (!string.IsNullOrEmpty(err.idPersona) && vocesPorId.TryGetValue(err.idPersona, out VozDeCiudadAlta v))
                {
                    ancla = v.RaizHabitante;
                    FichaVozCiudadAlta ficha = logica.BuscarVoz(err.idPersona);
                    if (err.motivo == MotivoEscenaError.EstorbaCartelImpreso && ficha != null &&
                        cartelesPorId.TryGetValue(ficha.idCartelEstorbo, out ElementoInteractivoCiudadAlta c))
                        objetivoGesto = c.transform;
                    else if (err.motivo == MotivoEscenaError.FaltaReferenciaDelLugar && ficha != null &&
                             referenciasPorId.TryGetValue(ficha.idReferenciaAsociada, out ElementoInteractivoCiudadAlta r))
                        objetivoGesto = r.transform;
                    v.ReproducirGestoRechazo(objetivoGesto);
                }
                else
                {
                    Transform encontrada = BuscarAnclaDeHabitantePorId(err.idPersona);
                    if (encontrada) ancla = encontrada;
                }

                MostrarGloboTraducido(err.claveTexto, ancla, Vector3.up * 2.25f, 3.6f);
                ReproducirSfx(clipRechazo, 0.65f);
                RegistrarEscenaDeError(err.motivo.ToString());
                NotificarCambioObjetivo();
            };

            logica.AlPintarSuelo += _ =>
            {
                if (pintorSuelo) pintorSuelo.Sincronizar(logica.TrazosSuelo);
                ReproducirSfx(clipPintarSuelo, 0.55f);
                RegistrarRespuestaDelMundo(conAvance: false);
            };

            logica.AlImprimirFirmaSilueta += _ =>
            {
                if (pintorSuelo) pintorSuelo.Sincronizar(logica.TrazosSuelo);
                RegistrarRespuestaDelMundo(conAvance: false);
            };

            logica.AlDespejarCartel += idCartel =>
            {
                if (cartelesPorId.TryGetValue(idCartel, out ElementoInteractivoCiudadAlta el))
                    el.MarcarActivado(inmediato: false);
                ReproducirSfx(clipCartelPapel, 0.78f);
                RegistrarRespuestaDelMundo(conAvance: true);
                NotificarCambioObjetivo();
            };

            logica.AlTocarReferencia += idRef =>
            {
                if (referenciasPorId.TryGetValue(idRef, out ElementoInteractivoCiudadAlta el))
                    el.MarcarActivado(inmediato: false);
                ReproducirSfx(clipInvitar, 0.60f);
                RegistrarRespuestaDelMundo(conAvance: true);
                NotificarCambioObjetivo();
            };

            logica.AlListoSigno += idSigno =>
            {
                AplicarSignoRehechoEnMundo(idSigno);
                Contexto?.GuardarEstado();
                NotificarCambioObjetivo();
            };

            logica.AlElegirUsoPlaza += uso =>
            {
                AplicarSignoRehechoEnMundo(IdsCiudadAlta.SignoClaveNombreCiudad);
                string clave = uso == UsoNombreCiudad.Biblioteca ? "ciudad.hecho.plaza_biblioteca" : "ciudad.hecho.plaza_plaza";
                Transform ancla = BuscarAnclaDeHabitantePorId(uso == UsoNombreCiudad.Biblioteca
                    ? IdsCiudadAlta.PersonaQuienCuidaBiblioteca
                    : IdsCiudadAlta.PersonaQuienCantaPlaza);
                MostrarGloboTraducido(clave, ancla ? ancla : transform, Vector3.up * 2.3f, 3.8f);
                Contexto?.GuardarEstado();
                NotificarCambioObjetivo();
            };

            logica.AlCambiarEstado += () =>
            {
                ActualizarEstadosVisualesDeVoces();
                if (pintorSuelo) pintorSuelo.Sincronizar(logica.TrazosSuelo);
                SincronizarEstadoSiluetaDesdeLogica();
                NotificarCambioObjetivo();
            };
        }

        // ---- Integración con GramaticaDelSigno vía Contexto.RehacerSigno ----

        void AplicarSignoRehechoEnMundo(string idSigno)
        {
            if (Contexto == null) return;

            if (idSigno == IdsCiudadAlta.SignoUmbralBanco)
            {
                RehacerSigno(
                    IdsCiudadAlta.SignoUmbralBanco,
                    IdsCiudadAlta.IdFormaDosNombres,
                    IdsCiudadAlta.PersonaQuienUsaBanco,
                    out _,
                    idsNombresRespaldados: new[] { "nombre-placa-oficial", "nombre-banco-vecinos" });
            }
            else if (idSigno == IdsCiudadAlta.SignoDesarrolloGrua)
            {
                RehacerSigno(
                    IdsCiudadAlta.SignoDesarrolloGrua,
                    IdsCiudadAlta.IdFormaDosNombres,
                    IdsCiudadAlta.PersonaQuienMantieneGrua,
                    out _,
                    idCosa: "brazo-de-grua",
                    idsNombresRespaldados: new[] { "nombre-numero-grua", "nombre-propio-grua" });
            }
            else if (idSigno == IdsCiudadAlta.SignoClaveNombreCiudad)
            {
                bool esPlaza = logica.UsoPlazaElegido == UsoNombreCiudad.Plaza;
                RehacerSigno(
                    IdsCiudadAlta.SignoClaveNombreCiudad,
                    esPlaza ? IdsCiudadAlta.IdFormaPlazaCanto : IdsCiudadAlta.IdFormaDosNombres,
                    esPlaza ? IdsCiudadAlta.PersonaQuienCantaPlaza : IdsCiudadAlta.PersonaQuienCuidaBiblioteca,
                    out _,
                    idsNombresRespaldados: new[] { "nombre-port-semblant", "nombre-la-otra-orilla" },
                    permitirRelectura: true);
            }
            else if (idSigno == IdsCiudadAlta.SignoRelecturaCaja)
            {
                RehacerSigno(
                    IdsCiudadAlta.SignoRelecturaCaja,
                    IdsCiudadAlta.IdFormaSaco,
                    IdsCiudadAlta.PersonaQuienAnotaCaja,
                    out _,
                    idCosa: "caja-sellada-puerto",
                    idsNombresRespaldados: new[] { "nombre-sello-francia", "nombre-origen-isla" });
            }

            OcultarPuntosDeVinculoResiduales(ocultar: true);
        }

        void SincronizarDesdeProgresoDePartida(DatosDeProgreso progreso)
        {
            if (logica == null) return;
            GestorDeMundo g = Contexto?.Gestor;
            SignoGuardado sBanco = g ? g.BuscarSignoGuardadoEnPartida(IdsCiudadAlta.IdMundo, IdsCiudadAlta.SignoUmbralBanco) : progreso?.BuscarSignoRehecho(IdsCiudadAlta.IdMundo, IdsCiudadAlta.SignoUmbralBanco);
            SignoGuardado sGrua = g ? g.BuscarSignoGuardadoEnPartida(IdsCiudadAlta.IdMundo, IdsCiudadAlta.SignoDesarrolloGrua) : progreso?.BuscarSignoRehecho(IdsCiudadAlta.IdMundo, IdsCiudadAlta.SignoDesarrolloGrua);
            SignoGuardado sPlaza = g ? g.BuscarSignoGuardadoEnPartida(IdsCiudadAlta.IdMundo, IdsCiudadAlta.SignoClaveNombreCiudad) : progreso?.BuscarSignoRehecho(IdsCiudadAlta.IdMundo, IdsCiudadAlta.SignoClaveNombreCiudad);
            SignoGuardado sCaja = g ? g.BuscarSignoGuardadoEnPartida(IdsCiudadAlta.IdMundo, IdsCiudadAlta.SignoRelecturaCaja) : progreso?.BuscarSignoRehecho(IdsCiudadAlta.IdMundo, IdsCiudadAlta.SignoRelecturaCaja);

            UsoNombreCiudad uso = UsoNombreCiudad.Ninguno;
            if (sPlaza != null)
            {
                if (string.Equals(sPlaza.paleta, IdsCiudadAlta.IdPaletaPlaza, StringComparison.Ordinal) ||
                    string.Equals(sPlaza.idPersona, IdsCiudadAlta.PersonaQuienCantaPlaza, StringComparison.Ordinal))
                    uso = UsoNombreCiudad.Plaza;
                else if (string.Equals(sPlaza.paleta, IdsCiudadAlta.IdPaletaBiblioteca, StringComparison.Ordinal) ||
                         string.Equals(sPlaza.idPersona, IdsCiudadAlta.PersonaQuienCuidaBiblioteca, StringComparison.Ordinal))
                    uso = UsoNombreCiudad.Biblioteca;
            }

            logica.SincronizarDesdeSignosGuardados(sBanco != null, sGrua != null, sPlaza != null, sCaja != null, uso);
            SincronizarEstadoSiluetaDesdeLogica();
        }

        // ---- Montaje dinámico sobre habitantes y referencias de CiudadAlta.unity ----

        void EnlazarHabitantesDeEscena()
        {
            vocesEscena.Clear();
            vocesPorId.Clear();

            var habitantesPorId = new Dictionary<string, HabitanteEnEscena>(StringComparer.Ordinal);
            foreach (HabitanteEnEscena h in FindObjectsByType<HabitanteEnEscena>(FindObjectsSortMode.None))
                if (h && !string.IsNullOrEmpty(h.IdPersona))
                    habitantesPorId[h.IdPersona] = h;

            for (int i = 0; i < logica.Voces.Count; i++)
            {
                FichaVozCiudadAlta ficha = logica.Voces[i];
                if (!habitantesPorId.TryGetValue(ficha.idPersona, out HabitanteEnEscena hab)) continue;

                if (!hab.TryGetComponent(out VozDeCiudadAlta comp))
                    comp = hab.gameObject.AddComponent<VozDeCiudadAlta>();
                (Vector3 posEsp, float giroEsp) = PuntoEsperaPorSemilla(ficha.idPersona, ficha.variantePosicion);
                comp.Configurar(
                    hab, ficha.idPersona, ficha.idSigno, ficha.nombreQueDice,
                    posEsp, Quaternion.Euler(0f, giroEsp, 0f),
                    DestinoSostenerDeVoz(ficha.idPersona), RotacionSostenerDeVoz(ficha.idPersona));

                vocesEscena.Add(comp);
                vocesPorId[ficha.idPersona] = comp;
            }
        }

        void ConstruirReferenciasYPolos()
        {
            interactivos.Clear();
            cartelesPorId.Clear();
            referenciasPorId.Clear();

            Transform cont = transform.Find("InteractivosCiudadAlta");
            if (cont) Destroy(cont.gameObject);
            cont = new GameObject("InteractivosCiudadAlta").transform;
            cont.SetParent(transform, false);

            AnadirReferencia(cont, IdsCiudadAlta.RefBancoPlaca, IdsCiudadAlta.SignoUmbralBanco,
                new Vector3(11.3f, 1.5f, 45.6f), 3.6f);
            AnadirReferencia(cont, IdsCiudadAlta.RefGruaGancho, IdsCiudadAlta.SignoDesarrolloGrua,
                new Vector3(-13.2f, 4.5f, 77.8f), 4.2f);
            AnadirReferencia(cont, IdsCiudadAlta.RefPlazaAtril, IdsCiudadAlta.SignoClaveNombreCiudad,
                new Vector3(-2.85f, 7.5f, 116.1f), 3.8f);
            AnadirReferencia(cont, IdsCiudadAlta.RefPlazaQuiosco, IdsCiudadAlta.SignoClaveNombreCiudad,
                new Vector3(11.5f, 7.5f, 114.2f), 4.2f);
            AnadirReferencia(cont, IdsCiudadAlta.RefCajaManchas, IdsCiudadAlta.SignoRelecturaCaja,
                new Vector3(26.2f, 7.5f, 109.1f), 3.8f);

            GameObject goGemela = GameObject.Find("PlacaInventarioGemela");
            Transform gemela = goGemela ? goGemela.transform : null;
            Vector3 posGemela = gemela ? gemela.position : new Vector3(-12.75f, 4.5f, 70.75f);
            ElementoInteractivoCiudadAlta cajaGemela = ElementoInteractivoCiudadAlta.CrearCartelEstorboImpreso(
                cont, IdsCiudadAlta.RefGruaCajaGemela, IdsCiudadAlta.SignoDesarrolloGrua,
                new Vector3(posGemela.x + 0.75f, 4.5f, posGemela.z + 0.25f), 90f,
                matImpresoGrue407, matHierroSoporte);
            interactivos.Add(cajaGemela);
            cartelesPorId[IdsCiudadAlta.RefGruaCajaGemela] = cajaGemela;

            Transform tBib = BuscarAnclaDeHabitantePorId(IdsCiudadAlta.PersonaQuienCuidaBiblioteca);
            AnadirPoloUso(cont, TipoElementoInteractivoCiudadAlta.PoloUsoBiblioteca, IdsCiudadAlta.PersonaQuienCuidaBiblioteca,
                tBib ? tBib.position : new Vector3(-2.05f, 7.5f, 115.85f));

            Transform tPlaza = BuscarAnclaDeHabitantePorId(IdsCiudadAlta.PersonaQuienCantaPlaza);
            AnadirPoloUso(cont, TipoElementoInteractivoCiudadAlta.PoloUsoPlaza, IdsCiudadAlta.PersonaQuienCantaPlaza,
                tPlaza ? tPlaza.position : new Vector3(2.05f, 7.5f, 115.65f));
        }

        void AnadirReferencia(Transform padre, string idRef, string idSigno, Vector3 posMundo, float radio)
        {
            var go = new GameObject("Referencia_" + idRef);
            go.transform.SetParent(padre, false);
            go.transform.position = posMundo;
            var el = go.AddComponent<ElementoInteractivoCiudadAlta>();
            el.Configurar(TipoElementoInteractivoCiudadAlta.ReferenciaLugar, idRef, idSigno, radio);
            interactivos.Add(el);
            referenciasPorId[idRef] = el;
        }

        void AnadirPoloUso(Transform padre, TipoElementoInteractivoCiudadAlta tipo, string idPersona, Vector3 posMundo)
        {
            var go = new GameObject("PoloUso_" + idPersona);
            go.transform.SetParent(padre, false);
            go.transform.position = posMundo;
            var el = go.AddComponent<ElementoInteractivoCiudadAlta>();
            el.Configurar(tipo, idPersona, IdsCiudadAlta.SignoClaveNombreCiudad, 3.8f);
            interactivos.Add(el);
        }

        void ReubicarVocesYCartelesSegunPlan()
        {
            Transform cont = transform.Find("InteractivosCiudadAlta");
            for (int i = interactivos.Count - 1; i >= 0; i--)
            {
                ElementoInteractivoCiudadAlta el = interactivos[i];
                if (!el || el.Tipo != TipoElementoInteractivoCiudadAlta.CartelEstorbo) continue;
                if (el.IdElemento == IdsCiudadAlta.RefGruaCajaGemela)
                {
                    if (logica.CajaGemelaDistinguida) el.MarcarActivado(inmediato: true);
                    else el.Restablecer();
                    continue;
                }
                cartelesPorId.Remove(el.IdElemento);
                interactivos.RemoveAt(i);
                Destroy(el.gameObject);
            }

            foreach (ElementoInteractivoCiudadAlta r in referenciasPorId.Values)
            {
                if (logica.ReferenciaEstaTocada(r.IdElemento)) r.MarcarActivado(inmediato: true);
                else r.Restablecer();
            }

            Transform tFig = Contexto?.Figura ? Contexto.Figura.transform : null;
            for (int i = 0; i < logica.Voces.Count; i++)
            {
                FichaVozCiudadAlta ficha = logica.Voces[i];
                if (!vocesPorId.TryGetValue(ficha.idPersona, out VozDeCiudadAlta voz)) continue;

                (Vector3 posEsp, float giroEsp) = PuntoEsperaPorSemilla(ficha.idPersona, ficha.variantePosicion);
                voz.Configurar(
                    voz.RaizHabitante.GetComponent<HabitanteEnEscena>(),
                    ficha.idPersona, ficha.idSigno, ficha.nombreQueDice,
                    posEsp, Quaternion.Euler(0f, giroEsp, 0f),
                    DestinoSostenerDeVoz(ficha.idPersona), RotacionSostenerDeVoz(ficha.idPersona));

                voz.AplicarEstado(ficha.estado, teletransportar: true, tFig);

                if (ficha.razon == RazonDeSuma.DespejarCartelImpreso && cont)
                {
                    Vector3 offset = Quaternion.Euler(0f, giroEsp, 0f) * new Vector3(1.15f, 0f, 1.35f);
                    Vector3 posCartel = posEsp + offset;
                    posCartel.y = PintorSueloCiudadAlta.MuestrearAlturaSuelo(posCartel.x, posCartel.z);

                    ElementoInteractivoCiudadAlta cartel = ElementoInteractivoCiudadAlta.CrearCartelEstorboImpreso(
                        cont, ficha.idCartelEstorbo, ficha.idSigno, posCartel, giroEsp,
                        MaterialImpresoParaSigno(ficha.idSigno), matHierroSoporte);
                    if (ficha.cartelDespejado || logica.CartelEstaDespejado(ficha.idCartelEstorbo))
                        cartel.MarcarActivado(inmediato: true);
                    interactivos.Add(cartel);
                    cartelesPorId[ficha.idCartelEstorbo] = cartel;
                }
            }
        }

        // ---- Silueta (contrato PortSemblant.Silueta) ----

        void AsegurarSiluetaEnEscena()
        {
            if (silueta) return;
            silueta = GetComponentInChildren<ControladorSilueta>(true);
            if (!silueta)
                silueta = ControladorSilueta.CrearEnEscena(transform, "SiluetaCiudadAlta");

            silueta.CiudadAlta.ConfigurarPlaca(
                new Vector3(PosPlacaPlaza.x, PosPlacaPlaza.y, PosPlacaPlaza.z - 2.6f),
                nuevoRadioAnillo: 2.85f,
                nuevoIntervaloFirma: LogicaJuegoCiudadAlta.IntervaloFirmaSilueta,
                nuevoMaximoFirmas: LogicaJuegoCiudadAlta.MaxFirmasImpresas,
                nuevaRubrica: "PORT-SEMBLANT",
                nuevaVelocidadRonda: 1.55f);

            silueta.CiudadAlta.AlEstamparFirma -= AlEstamparFirmaSiluetaVisual;
            silueta.CiudadAlta.AlEstamparFirma += AlEstamparFirmaSiluetaVisual;
            silueta.AvanceAutomaticoEnUpdate = false;
            silueta.Desactivar();
        }

        void AlEstamparFirmaSiluetaVisual(FirmaImpresaSilueta firma)
        {
            if (logica == null || !logica.SiluetaActiva || logica.PlazaRehecha || logica.DosGruposReunidosEnPlaza) return;
            if (firma.Indice <= ultimaFirmaSiluetaProcesada) return;
            ultimaFirmaSiluetaProcesada = firma.Indice;
            logica.DepositarFirmaImpresaSilueta(firma.Posicion.x, firma.Posicion.z);
        }

        void SincronizarEstadoSiluetaDesdeLogica()
        {
            if (!silueta || logica == null) return;
            if (logica.SiluetaActiva && !logica.PlazaRehecha && !logica.DosGruposReunidosEnPlaza)
            {
                if (!silueta.Activa)
                {
                    Vector3 posInicio = new(PosPlacaPlaza.x + 2.8f, PosPlacaPlaza.y, PosPlacaPlaza.z - 2.6f);
                    silueta.ActivarParaMundo(4, posInicio, Vector3.left);
                }
                siluetaEstabaActiva = true;
            }
            else
            {
                silueta.CiudadAlta.LimpiarFirmas();
                if (silueta.Activa) silueta.Retirar();
                siluetaEstabaActiva = false;
            }
        }

        void ActualizarSiluetaEnEscena(float dt)
        {
            bool debeEstarActiva = logica.SiluetaActiva && !logica.PlazaRehecha && !logica.DosGruposReunidosEnPlaza;
            if (debeEstarActiva != siluetaEstabaActiva)
                SincronizarEstadoSiluetaDesdeLogica();

            if (silueta && silueta.Activa)
            {
                if (!logica.SiluetaPausada)
                    silueta.Avanzar(dt);

                Vector3 p = silueta.transform.position;
                p.y = PosPlacaPlaza.y;
                silueta.transform.position = p;
            }

            logica.AvanzarTiempo(dt, PosPlacaPlaza.x, PosPlacaPlaza.z - 2.6f);
        }

        // ---- Paso, pintura en suelo, llegadas y acción de la línea ----

        void GrabarRastroFigura(Vector3 pos)
        {
            if (rastroFigura.Count == 0) { rastroFigura.Add(pos); return; }
            Vector3 ult = rastroFigura[rastroFigura.Count - 1];
            if ((pos - ult).sqrMagnitude >= PasoGrabacionRastro * PasoGrabacionRastro)
            {
                if (rastroFigura.Count >= MaxPuntosRastro) rastroFigura.RemoveAt(0);
                rastroFigura.Add(pos);
            }
        }

        void ActualizarCalmaParaVocesPausadas(float dt)
        {
            Transform tFig = Contexto?.Figura ? Contexto.Figura.transform : null;
            if (!tFig) return;
            Vector3 posFig = tFig.position;
            for (int i = 0; i < vocesEscena.Count; i++)
            {
                VozDeCiudadAlta v = vocesEscena[i];
                if (!v || v.EstadoActual != EstadoVozHabitante.Esperando) continue;
                if (Vector3.Distance(posFig, v.PosicionMundo) <= AlcanceInteraccion + 0.6f)
                    logica.RegistrarCalmaCercaDeVoz(v.IdPersona, dt, velocidadFigura);
            }
        }

        void ActualizarPasoYPinturaSuelo()
        {
            Transform tFig = Contexto?.Figura ? Contexto.Figura.transform : null;
            if (!tFig || logica.CantidadVocesEnGrupo <= 0) return;
            Vector3 p = tFig.position;
            ResultadoPasoSuelo paso = logica.RegistrarPasoDelGrupo(p.x, p.z);
            if (paso.FirmasSiluetaCubiertas > 0 && silueta)
                silueta.CiudadAlta.RetrocederPorVocesDistintas(logica.CantidadVocesEnGrupo);
        }

        void ActualizarLlegadasAutomaticasASignos()
        {
            Transform tFig = Contexto != null && Contexto.Figura ? Contexto.Figura.transform : null;
            if (!tFig) return;
            Vector3 p = tFig.position;

            if (!logica.BancoRehecho && TieneVozEnGrupoDe(IdsCiudadAlta.SignoUmbralBanco) &&
                DistanciaHorizontal(p, PosBancoDestino) <= RadioLlegadaSigno && Mathf.Abs(p.y - PosBancoDestino.y) < 1.2f)
            {
                ResultadoPresentacion r = logica.PresentarGrupoEnSigno(IdsCiudadAlta.SignoUmbralBanco);
                ActualizarEstadosVisualesDeVoces();
                if (!r.SignoCompletado) enfriamientoAvisoSigno = 3.2f;
            }

            bool puedePresentarGrua = TieneVozEnGrupoDe(IdsCiudadAlta.SignoDesarrolloGrua) ||
                (logica.CajaGemelaDistinguida && ContarSosteniendoDe(IdsCiudadAlta.SignoDesarrolloGrua) >= 2);
            if (!logica.GruaRehecha && puedePresentarGrua &&
                DistanciaHorizontal(p, PosGruaDestino) <= RadioLlegadaSigno + 0.6f && Mathf.Abs(p.y - PosGruaDestino.y) < 1.2f)
            {
                ResultadoPresentacion r = logica.PresentarGrupoEnSigno(IdsCiudadAlta.SignoDesarrolloGrua);
                ActualizarEstadosVisualesDeVoces();
                if (!r.SignoCompletado) enfriamientoAvisoSigno = 3.2f;
            }

            if (Mathf.Abs(p.y - PosPlacaPlaza.y) < 1.2f && TieneVozEnGrupoDe(IdsCiudadAlta.SignoClaveNombreCiudad))
            {
                if (DistanciaHorizontal(p, PosLadoPortSemblant) <= RadioLlegadaSigno)
                {
                    if (TieneVozEnGrupoDeNombre(NombreEnDisputa.PortSemblant) || enfriamientoAvisoSigno <= 0f)
                    {
                        ResultadoPresentacion r = logica.PresentarGrupoEnLadoPlaza(NombreEnDisputa.PortSemblant);
                        ActualizarEstadosVisualesDeVoces();
                        if (r.VocesAsentadas && silueta)
                            silueta.CiudadAlta.RetrocederPorVocesDistintas(logica.VocesSosteniendoPortSemblant + logica.VocesSosteniendoLaOtraOrilla);
                        if (r.MotivoError != MotivoEscenaError.Ninguno) enfriamientoAvisoSigno = 3.2f;
                    }
                }
                else if (DistanciaHorizontal(p, PosLadoLaOtraOrilla) <= RadioLlegadaSigno)
                {
                    if (TieneVozEnGrupoDeNombre(NombreEnDisputa.LaOtraOrilla) || enfriamientoAvisoSigno <= 0f)
                    {
                        ResultadoPresentacion r = logica.PresentarGrupoEnLadoPlaza(NombreEnDisputa.LaOtraOrilla);
                        ActualizarEstadosVisualesDeVoces();
                        if (r.VocesAsentadas && silueta)
                            silueta.CiudadAlta.RetrocederPorVocesDistintas(logica.VocesSosteniendoPortSemblant + logica.VocesSosteniendoLaOtraOrilla);
                        if (r.MotivoError != MotivoEscenaError.Ninguno) enfriamientoAvisoSigno = 3.2f;
                    }
                }
            }

            if (!logica.CajaRehecha && TieneVozEnGrupoDe(IdsCiudadAlta.SignoRelecturaCaja) &&
                DistanciaHorizontal(p, PosCajaDestino) <= RadioLlegadaSigno && Mathf.Abs(p.y - PosCajaDestino.y) < 1.2f)
            {
                ResultadoPresentacion r = logica.PresentarGrupoEnSigno(IdsCiudadAlta.SignoRelecturaCaja);
                ActualizarEstadosVisualesDeVoces();
                if (!r.SignoCompletado) enfriamientoAvisoSigno = 3.2f;
            }
        }

        void ActualizarCandidatoYAviso()
        {
            candidatoActual = default;
            Transform tFig = Contexto != null && Contexto.Figura ? Contexto.Figura.transform : null;
            bool movimientoRestringido = Contexto != null && Contexto.Movimiento &&
                (Contexto.Movimiento.Bloqueado || Contexto.Movimiento.EstaEnElAire ||
                 Contexto.Movimiento.EstaEnMancha || Contexto.Movimiento.SuprimirMovimientoPorRescate);
            if (!tFig || movimientoRestringido || (gestoOficina && gestoOficina.Disponible) || (silencioBalcon && silencioBalcon.EnBalcon))
            {
                OcultarAvisoAccion();
                SoltarAtraccionPuntaPropia();
                return;
            }

            Vector3 posFig = tFig.position;
            float mejorDist = AlcanceInteraccion;

            if (silueta && silueta.Activa && !logica.SiluetaPausada)
            {
                float dSil = DistanciaHorizontal(posFig, silueta.Posicion);
                if (dSil <= 3.6f && Mathf.Abs(posFig.y - silueta.Posicion.y) < 1.5f)
                {
                    candidatoActual = new CandidatoAccion
                    {
                        Tipo = TipoCandidato.Silueta,
                        AccionLinea = AccionDeLinea.Tirar,
                        ClaveEtiqueta = "ciudad.accion.silueta",
                        PuntoMundo = silueta.Posicion,
                        Distancia = dSil,
                    };
                    mejorDist = dSil - 0.5f;
                }
            }

            for (int i = 0; i < interactivos.Count; i++)
            {
                ElementoInteractivoCiudadAlta el = interactivos[i];
                if (!el || el.Tipo != TipoElementoInteractivoCiudadAlta.CartelEstorbo || el.DespejadoOTocado) continue;
                float d = Vector3.Distance(posFig, el.PosicionMundo);
                if (d <= el.RadioInteraccion && d < mejorDist + 0.35f)
                {
                    mejorDist = d;
                    candidatoActual = new CandidatoAccion
                    {
                        Tipo = TipoCandidato.Cartel,
                        AccionLinea = AccionDeLinea.Tirar,
                        ClaveEtiqueta = "ciudad.accion.tirar_cartel",
                        IdObjetivo = el.IdElemento,
                        PuntoMundo = el.PosicionMundo,
                        Distancia = d,
                    };
                }
            }

            for (int i = 0; i < vocesEscena.Count; i++)
            {
                VozDeCiudadAlta v = vocesEscena[i];
                if (!v || v.EstadoActual != EstadoVozHabitante.Esperando) continue;
                float d = Vector3.Distance(posFig, v.PosicionMundo);
                if (d > AlcanceInteraccion) continue;

                // Si la voz tiene un cartel estorboso aún en pie y ese cartel ya está seleccionado al alcance,
                // conserva el cartel salvo que la figura esté claramente más pegada a la voz que al cartel.
                if (candidatoActual.Tipo == TipoCandidato.Cartel)
                {
                    FichaVozCiudadAlta fv = logica.BuscarVoz(v.IdPersona);
                    if (fv != null && fv.razon == RazonDeSuma.DespejarCartelImpreso && !fv.cartelDespejado &&
                        string.Equals(fv.idCartelEstorbo, candidatoActual.IdObjetivo, StringComparison.Ordinal) &&
                        d >= candidatoActual.Distancia - 0.55f)
                        continue;
                }

                if (d < mejorDist)
                {
                    mejorDist = d;
                    candidatoActual = new CandidatoAccion
                    {
                        Tipo = TipoCandidato.Voz,
                        AccionLinea = AccionDeLinea.Invitar,
                        ClaveEtiqueta = "ciudad.accion.invitar",
                        IdObjetivo = v.IdPersona,
                        PuntoMundo = v.PosicionMundo,
                        Distancia = d,
                    };
                }
            }

            // Las referencias del lugar (atril, placa, gancho, quiosco, caja) tienen prioridad sobre los polos
            // de elección de uso mientras aún faltan grupos en la plaza, para que el atril no quede tapado por la biblioteca.
            for (int i = 0; i < interactivos.Count; i++)
            {
                ElementoInteractivoCiudadAlta el = interactivos[i];
                if (!el || el.Tipo != TipoElementoInteractivoCiudadAlta.ReferenciaLugar || el.DespejadoOTocado) continue;
                float d = Vector3.Distance(posFig, el.PosicionMundo);
                if (d <= el.RadioInteraccion && d < mejorDist)
                {
                    mejorDist = d;
                    candidatoActual = new CandidatoAccion
                    {
                        Tipo = TipoCandidato.Referencia,
                        AccionLinea = AccionDeLinea.Invitar,
                        ClaveEtiqueta = "ciudad.accion.tocar_ref",
                        IdObjetivo = el.IdElemento,
                        PuntoMundo = el.PosicionMundo,
                        Distancia = d,
                    };
                }
            }

            if (logica.DosGruposReunidosEnPlaza || logica.PlazaRehecha)
            {
                for (int i = 0; i < interactivos.Count; i++)
                {
                    ElementoInteractivoCiudadAlta el = interactivos[i];
                    if (!el) continue;
                    if (el.Tipo != TipoElementoInteractivoCiudadAlta.PoloUsoBiblioteca &&
                        el.Tipo != TipoElementoInteractivoCiudadAlta.PoloUsoPlaza)
                        continue;
                    float d = Vector3.Distance(posFig, el.PosicionMundo);
                    if (d <= el.RadioInteraccion && d < mejorDist)
                    {
                        bool esBib = el.Tipo == TipoElementoInteractivoCiudadAlta.PoloUsoBiblioteca;
                        mejorDist = d;
                        candidatoActual = new CandidatoAccion
                        {
                            Tipo = esBib ? TipoCandidato.PoloBiblioteca : TipoCandidato.PoloPlaza,
                            AccionLinea = AccionDeLinea.Invitar,
                            ClaveEtiqueta = esBib ? "ciudad.accion.elegir_biblioteca" : "ciudad.accion.elegir_plaza",
                            IdObjetivo = el.IdElemento,
                            PuntoMundo = el.PosicionMundo,
                            Distancia = d,
                        };
                    }
                }
            }

            if (candidatoActual.Tipo != TipoCandidato.Ninguno)
            {
                string claveMostrar = ResolverClaveParaAviso(candidatoActual.ClaveEtiqueta, candidatoActual.AccionLinea);
                MostrarAvisoAccion(new DatosAvisoAccion(
                    claveMostrar,
                    candidatoActual.PuntoMundo + Vector3.up * 1.35f,
                    enAlcance: true,
                    distancia: candidatoActual.Distancia));
                if (Contexto != null && Contexto.Hilo)
                {
                    Contexto.Hilo.AtraccionPunta = candidatoActual.PuntoMundo + Vector3.up * 1.15f;
                    atrayendoPuntaPropia = true;
                }
            }
            else
            {
                OcultarAvisoAccion();
                SoltarAtraccionPuntaPropia();
            }
        }

        void SoltarAtraccionPuntaPropia()
        {
            if (!atrayendoPuntaPropia) return;
            atrayendoPuntaPropia = false;
            if (Contexto != null && Contexto.Hilo)
                Contexto.Hilo.AtraccionPunta = null;
        }

        bool EjecutarCandidato(CandidatoAccion cand)
        {
            if (cand.Tipo == TipoCandidato.Ninguno || logica == null) return false;

            Vector3 puntoHilo = cand.PuntoMundo + Vector3.up * 1.1f;
            if (Contexto?.Hilo)
            {
                if (cand.AccionLinea == AccionDeLinea.Tirar)
                    Contexto.Hilo.EjecutarTirar(puntoHilo, DuracionAnclaHilo);
                else
                    Contexto.Hilo.EjecutarInvitar(puntoHilo, DuracionAnclaHilo);
            }
            Contexto?.NotificarAccionDeLinea(cand.AccionLinea, puntoHilo);

            switch (cand.Tipo)
            {
                case TipoCandidato.Silueta:
                    bool okSil = logica.InterrumpirSiluetaTirandoHojas();
                    if (okSil && silueta)
                        silueta.CiudadAlta.RetrocederPorVocesDistintas(2);
                    if (pintorSuelo) pintorSuelo.Sincronizar(logica.TrazosSuelo);
                    ReproducirSfx(clipCartelPapel, 0.80f);
                    RegistrarRespuestaDelMundo(conAvance: false);
                    return okSil;

                case TipoCandidato.Cartel:
                    return logica.DespejarCartel(cand.IdObjetivo);

                case TipoCandidato.Voz:
                    ResultadoInvitacion rVoz = logica.IntentarInvitarVoz(
                        cand.IdObjetivo, velocidadFigura, OpcionesDelJuego.ReducirMovimiento);
                    ActualizarEstadosVisualesDeVoces();
                    return rVoz.Aceptada;

                case TipoCandidato.Referencia:
                    return logica.TocarReferencia(cand.IdObjetivo);

                case TipoCandidato.PoloBiblioteca:
                    return logica.ElegirUsoNombreCiudad(UsoNombreCiudad.Biblioteca).SignoCompletado;

                case TipoCandidato.PoloPlaza:
                    return logica.ElegirUsoNombreCiudad(UsoNombreCiudad.Plaza).SignoCompletado;

                default:
                    return false;
            }
        }

        void ActualizarMurmullosVivos(float dt)
        {
            Transform tFig = Contexto?.Figura ? Contexto.Figura.transform : null;
            if (!tFig) return;

            for (int i = 0; i < logica.GrupoCaminante.Count; i++)
            {
                if (!vocesPorId.TryGetValue(logica.GrupoCaminante[i], out VozDeCiudadAlta v)) continue;
                if (v.DebeCantarEnFila(dt, 6.2f + i * 1.3f))
                {
                    MostrarGloboTraducido(ClaveVozParaNombre(v.NombreQueDice), v.RaizHabitante, Vector3.up * 2.15f, 2.2f);
                    logica.RegistrarRespuesta();
                    RegistrarRespuestaDelMundo(conAvance: false);
                    break;
                }
            }

            relojMurmulloVivo += dt;
            if (TiempoDesdeUltimaRespuesta >= 11.5f && relojMurmulloVivo >= 4.0f)
            {
                relojMurmulloVivo = 0f;
                VozDeCiudadAlta cercana = BuscarVozEsperandoMasCercana(tFig.position, 22f);
                if (cercana)
                {
                    MostrarGloboTraducido(ClaveVozParaNombre(cercana.NombreQueDice), cercana.RaizHabitante, Vector3.up * 2.15f, 2.2f);
                    logica.RegistrarRespuesta();
                    RegistrarRespuestaDelMundo(conAvance: false);
                }
            }
        }

        void ActualizarMovimientoVoces(float dt)
        {
            Transform tFig = Contexto?.Figura ? Contexto.Figura.transform : null;
            for (int i = 0; i < vocesEscena.Count; i++)
            {
                VozDeCiudadAlta v = vocesEscena[i];
                if (!v) continue;
                int idxFila = v.EstadoActual == EstadoVozHabitante.Siguiendo
                    ? IndiceEnLista(logica.GrupoCaminante, v.IdPersona)
                    : 0;
                v.ActualizarMovimiento(dt, rastroFigura, Mathf.Max(0, idxFila), tFig);
            }
        }

        void ActualizarEstadosVisualesDeVoces()
        {
            Transform tFig = Contexto?.Figura ? Contexto.Figura.transform : null;
            for (int i = 0; i < logica.Voces.Count; i++)
            {
                FichaVozCiudadAlta f = logica.Voces[i];
                if (vocesPorId.TryGetValue(f.idPersona, out VozDeCiudadAlta v) && v.EstadoActual != f.estado)
                    v.AplicarEstado(f.estado, teletransportar: false, tFig);
            }
        }

        void ComprobarSilencioBalcon()
        {
            bool ahora = silencioBalcon && silencioBalcon.EnBalcon;
            if (ahora == enBalconCache) return;
            enBalconCache = ahora;
            NotificarCambioObjetivo();
            if (Contexto?.Gestor && Contexto.Gestor.TarjetaObjetivo)
                Contexto.Gestor.TarjetaObjetivo.RefrescarAhora();
        }

        void MostrarGloboTraducido(string clave, Transform objetivo, Vector3 offset, float duracion)
        {
            if (Contexto?.Globos == null || string.IsNullOrEmpty(clave)) return;
            string texto = TextosCiudadAlta.Obtener(clave);
            if (!string.IsNullOrEmpty(texto))
                Contexto.Globos.MostrarFormateado(texto, objetivo, offset, duracion);
        }

        static string ResolverClaveParaAviso(string clavePropia, AccionDeLinea accion)
        {
            string resuelto = TextosDelJuego.Obtener(clavePropia);
            if (!string.IsNullOrEmpty(resuelto) && !string.Equals(resuelto, clavePropia, StringComparison.Ordinal))
                return clavePropia;
            string respaldo = TextosCiudadAlta.Obtener(clavePropia);
            if (!string.IsNullOrEmpty(respaldo) && !string.Equals(respaldo, clavePropia, StringComparison.Ordinal))
                return respaldo;
            string claveAccion = AprendizajeDeLinea.ClaveVerboDeAccion(accion);
            string resueltoAccion = TextosDelJuego.Obtener(claveAccion);
            return string.Equals(resueltoAccion, claveAccion, StringComparison.Ordinal)
                ? TextosCiudadAlta.Obtener("ciudad.accion.invitar")
                : claveAccion;
        }

        void OcultarPuntosDeVinculoResiduales(bool ocultar)
        {
            foreach (SignoEnEscena s in FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None))
            {
                if (!s) continue;
                for (int i = 0; i < s.Puntos.Count; i++)
                    if (s.Puntos[i]) s.Puntos[i].FijarEstado(!ocultar);
            }
        }

        void ReproducirSfx(AudioClip clip, float volumen)
        {
            if (!clip || !fuenteSfx || MedirAplicacion.EstaActivo) return;
            float vol = Mathf.Clamp01(volumen * MezcladorDeVolumen.Voces);
            if (vol > 0.001f) fuenteSfx.PlayOneShot(clip, vol);
        }

        void RetenerClips(bool retener)
        {
            AudioClip[] clips = { clipInvitar, clipPintarSuelo, clipCartelPapel, clipRechazo };
            for (int i = 0; i < clips.Length; i++)
            {
                if (!clips[i]) continue;
                if (retener) MemoriaSonido.Retener(clips[i]);
                else MemoriaSonido.Liberar(clips[i]);
            }
        }

        // ---- Utilidades espaciales ----

        static float DistanciaHorizontal(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static int IndiceEnLista(IReadOnlyList<string> lista, string valor)
        {
            for (int i = 0; i < lista.Count; i++)
                if (string.Equals(lista[i], valor, StringComparison.Ordinal)) return i;
            return -1;
        }

        bool TieneVozEnGrupoDe(string idSigno) => ContarEnGrupoDe(idSigno) > 0;

        int ContarEnGrupoDe(string idSigno)
        {
            int n = 0;
            for (int i = 0; i < logica.GrupoCaminante.Count; i++)
            {
                FichaVozCiudadAlta f = logica.BuscarVoz(logica.GrupoCaminante[i]);
                if (f != null && f.idSigno == idSigno) n++;
            }
            return n;
        }

        int ContarSosteniendoDe(string idSigno)
        {
            int n = 0;
            for (int i = 0; i < logica.Voces.Count; i++)
            {
                FichaVozCiudadAlta f = logica.Voces[i];
                if (f != null && f.idSigno == idSigno && f.estado == EstadoVozHabitante.SosteniendoEnDestino) n++;
            }
            return n;
        }

        bool TieneVozEnGrupoDeNombre(NombreEnDisputa nombre)
        {
            for (int i = 0; i < logica.GrupoCaminante.Count; i++)
            {
                FichaVozCiudadAlta f = logica.BuscarVoz(logica.GrupoCaminante[i]);
                if (f != null && f.nombreQueDice == nombre) return true;
            }
            return false;
        }

        VozDeCiudadAlta BuscarPrimeraVozEsperandoDeSigno(string idSigno)
        {
            for (int i = 0; i < vocesEscena.Count; i++)
                if (vocesEscena[i] && vocesEscena[i].IdSigno == idSigno && vocesEscena[i].EstadoActual == EstadoVozHabitante.Esperando)
                    return vocesEscena[i];
            return null;
        }

        VozDeCiudadAlta BuscarVozEsperandoMasCercana(Vector3 pos, float radioMax)
        {
            VozDeCiudadAlta mejor = null;
            float mejorD = radioMax;
            for (int i = 0; i < vocesEscena.Count; i++)
            {
                VozDeCiudadAlta v = vocesEscena[i];
                if (!v || v.EstadoActual != EstadoVozHabitante.Esperando) continue;
                float d = Vector3.Distance(pos, v.PosicionMundo);
                if (d < mejorD) { mejorD = d; mejor = v; }
            }
            return mejor;
        }

        Transform BuscarAnclaDeHabitantePorId(string idPersona)
        {
            if (string.IsNullOrEmpty(idPersona)) return null;
            if (anclasHabitanteCache.TryGetValue(idPersona, out Transform enCache) && enCache)
                return enCache;
            HabitanteEnEscena[] todos = FindObjectsByType<HabitanteEnEscena>(FindObjectsSortMode.None);
            Transform encontrado = null;
            for (int i = 0; i < todos.Length; i++)
            {
                HabitanteEnEscena h = todos[i];
                if (!h || string.IsNullOrEmpty(h.IdPersona)) continue;
                anclasHabitanteCache[h.IdPersona] = h.transform;
                if (h.IdPersona == idPersona) encontrado = h.transform;
            }
            return encontrado;
        }

        Material MaterialImpresoParaSigno(string idSigno) => idSigno switch
        {
            IdsCiudadAlta.SignoUmbralBanco => matImpresoBanc12 ? matImpresoBanc12 : matImpresoPortSemblant,
            IdsCiudadAlta.SignoDesarrolloGrua => matImpresoGrue407 ? matImpresoGrue407 : matImpresoPortSemblant,
            IdsCiudadAlta.SignoRelecturaCaja => matImpresoProduit ? matImpresoProduit : matImpresoPortSemblant,
            _ => matImpresoPortSemblant,
        };

        static string ClaveVozParaNombre(NombreEnDisputa nombre) => nombre switch
        {
            NombreEnDisputa.Banc12 => "ciudad.voz.banc12",
            NombreEnDisputa.ElMirador => "ciudad.voz.el_mirador",
            NombreEnDisputa.Grue407 => "ciudad.voz.grue407",
            NombreEnDisputa.LaGarua => "ciudad.voz.la_garua",
            NombreEnDisputa.PortSemblant => "ciudad.voz.port_semblant",
            NombreEnDisputa.LaOtraOrilla => "ciudad.voz.la_otra_orilla",
            NombreEnDisputa.ProduitDeFrance => "ciudad.voz.produit_france",
            NombreEnDisputa.CanaYSal => "ciudad.voz.cana_sal",
            _ => string.Empty,
        };

        static (Vector3 pos, float giroY) PuntoEsperaPorSemilla(string idPersona, int variante)
        {
            int v = ((variante % 3) + 3) % 3;
            return idPersona switch
            {
                IdsCiudadAlta.PersonaRespaldoPlacaBanco => v switch
                {
                    0 => (new Vector3(-5.2f, 1.5f, 40.5f), 78f),
                    1 => (new Vector3(3.4f, 1.5f, 38.2f), 12f),
                    _ => (new Vector3(-2.4f, 1.5f, 47.6f), 135f),
                },
                IdsCiudadAlta.PersonaRespaldoNombreBanco => v switch
                {
                    0 => (new Vector3(4.6f, 1.5f, 48.2f), -145f),
                    1 => (new Vector3(-6.2f, 1.5f, 46.0f), 96f),
                    _ => (new Vector3(8.2f, 1.5f, 38.6f), -42f),
                },
                IdsCiudadAlta.PersonaTrabajadorGruaA => v switch
                {
                    0 => (new Vector3(-5.5f, 4.5f, 70.0f), 42f),
                    1 => (new Vector3(-1.5f, 4.5f, 79.4f), -125f),
                    _ => (new Vector3(-9.5f, 4.5f, 80.5f), 130f),
                },
                IdsCiudadAlta.PersonaTrabajadorGruaB => v switch
                {
                    0 => (new Vector3(3.5f, 4.5f, 78.8f), -110f),
                    1 => (new Vector3(-3.0f, 4.5f, 68.6f), 32f),
                    _ => (new Vector3(6.0f, 4.5f, 70.5f), -64f),
                },
                IdsCiudadAlta.PersonaAmbienteMandaA => (new Vector3(9.4f, 4.5f, 72.1f), -90f),
                IdsCiudadAlta.PersonaAmbienteMandaB => (new Vector3(9.8f, 4.5f, 68.9f), -75f),
                IdsCiudadAlta.PersonaRespaldoPortSemblant => v switch
                {
                    0 => (new Vector3(-7.2f, 7.5f, 113.4f), 85f),
                    1 => (new Vector3(-8.4f, 7.5f, 103.6f), 55f),
                    _ => (new Vector3(-4.4f, 7.5f, 101.8f), 25f),
                },
                IdsCiudadAlta.PersonaAmbienteLectorBib => v switch
                {
                    0 => (new Vector3(-9.2f, 7.5f, 108.0f), 90f),
                    1 => (new Vector3(-6.2f, 7.5f, 118.4f), 140f),
                    _ => (new Vector3(-10.2f, 7.5f, 116.0f), 110f),
                },
                IdsCiudadAlta.PersonaRespaldoLaOtraOrilla => v switch
                {
                    0 => (new Vector3(7.6f, 7.5f, 114.6f), -88f),
                    1 => (new Vector3(11.6f, 7.5f, 106.4f), -58f),
                    _ => (new Vector3(5.6f, 7.5f, 103.6f), -28f),
                },
                IdsCiudadAlta.PersonaAmbienteVecinoQuiosco => v switch
                {
                    0 => (new Vector3(11.4f, 7.5f, 111.2f), -95f),
                    1 => (new Vector3(15.2f, 7.5f, 104.2f), -65f),
                    _ => (new Vector3(16.0f, 7.5f, 118.0f), -135f),
                },
                IdsCiudadAlta.PersonaRespaldoSelloAduana => v switch
                {
                    0 => (new Vector3(21.4f, 7.5f, 104.0f), 40f),
                    1 => (new Vector3(22.6f, 7.5f, 113.2f), 140f),
                    _ => (new Vector3(19.6f, 7.5f, 109.0f), 90f),
                },
                IdsCiudadAlta.PersonaRespaldoSelloCarga => v switch
                {
                    0 => (new Vector3(22.8f, 7.5f, 113.5f), 145f),
                    1 => (new Vector3(20.2f, 7.5f, 103.8f), 35f),
                    _ => (new Vector3(24.0f, 7.5f, 114.0f), 160f),
                },
                _ => (Vector3.zero, 0f),
            };
        }

        static Vector3 DestinoSostenerDeVoz(string idPersona) => idPersona switch
        {
            IdsCiudadAlta.PersonaRespaldoPlacaBanco => new Vector3(11.15f, 1.5f, 46.80f),
            IdsCiudadAlta.PersonaRespaldoNombreBanco => new Vector3(10.35f, 1.5f, 40.65f),
            IdsCiudadAlta.PersonaTrabajadorGruaA => new Vector3(-13.25f, 4.5f, 77.85f),
            IdsCiudadAlta.PersonaTrabajadorGruaB => new Vector3(-11.85f, 4.5f, 71.95f),
            IdsCiudadAlta.PersonaAmbienteMandaA => new Vector3(-9.6f, 4.5f, 76.5f),
            IdsCiudadAlta.PersonaAmbienteMandaB => new Vector3(-9.6f, 4.5f, 72.5f),
            IdsCiudadAlta.PersonaRespaldoPortSemblant => new Vector3(-3.65f, 7.5f, 116.95f),
            IdsCiudadAlta.PersonaAmbienteLectorBib => new Vector3(-5.10f, 7.5f, 115.60f),
            IdsCiudadAlta.PersonaRespaldoLaOtraOrilla => new Vector3(3.75f, 7.5f, 116.85f),
            IdsCiudadAlta.PersonaAmbienteVecinoQuiosco => new Vector3(5.20f, 7.5f, 115.50f),
            IdsCiudadAlta.PersonaRespaldoSelloAduana => new Vector3(26.05f, 7.5f, 111.55f),
            IdsCiudadAlta.PersonaRespaldoSelloCarga => new Vector3(25.95f, 7.5f, 105.65f),
            _ => Vector3.zero,
        };

        static Quaternion RotacionSostenerDeVoz(string idPersona) => idPersona switch
        {
            IdsCiudadAlta.PersonaRespaldoPlacaBanco => Quaternion.Euler(0f, -34f, 0f),
            IdsCiudadAlta.PersonaRespaldoNombreBanco => Quaternion.Euler(0f, -162f, 0f),
            IdsCiudadAlta.PersonaTrabajadorGruaA => Quaternion.Euler(0f, 26f, 0f),
            IdsCiudadAlta.PersonaTrabajadorGruaB => Quaternion.Euler(0f, 20f, 0f),
            IdsCiudadAlta.PersonaRespaldoPortSemblant => Quaternion.Euler(0f, 124f, 0f),
            IdsCiudadAlta.PersonaAmbienteLectorBib => Quaternion.Euler(0f, 112f, 0f),
            IdsCiudadAlta.PersonaRespaldoLaOtraOrilla => Quaternion.Euler(0f, -112f, 0f),
            IdsCiudadAlta.PersonaAmbienteVecinoQuiosco => Quaternion.Euler(0f, -104f, 0f),
            _ => Quaternion.identity,
        };
    }
}
