using System;
using System.Collections.Generic;
using PortSemblant.Comun;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using PortSemblant.Silueta;
using PortSemblant.Sonido;
using UnityEngine;

namespace PortSemblant.Mundo2
{
    /// <summary>
    /// Juego callejero del Barrio 2 (Almacenes del muelle — «¿De dónde salió esto?»).
    /// Implementa el contrato <see cref="JuegoDeBarrioBase"/> (<see cref="IJuegoDeBarrio"/> e <see cref="IObjetivoDeBarrio"/>):
    /// se juega caminando con la línea y un solo botón sin detener el mundo, activa <see cref="ControladorSilueta"/>
    /// en Acto 2 y 3, tiñe <see cref="HiloDeTinta"/> con <c>Beber</c>, rehace los signos a través de
    /// <see cref="GestorDeMundo.RehacerSignoDesdeBarrio"/> (conservando <see cref="EscenaSacoCafe"/>, ambos usos,
    /// paletas, sonido vivo y Regreso) y guarda su estado de forma compatible con partidas v1.0.0.
    /// </summary>
    [DefaultExecutionOrder(18)]
    public sealed class JuegoDeAlmacenes : JuegoDeBarrioBase
    {
        [Header("Sonidos de acción")]
        [SerializeField] AudioClip clipBeberMancha;
        [SerializeField] AudioClip clipEcoHuellas;
        [SerializeField] AudioClip clipErrorSello;
        [SerializeField] AudioClip clipAciertoOrigen;

        GestoTinteHiloAlmacenes gestoTinteBase;
        EscenaSacoCafe escenaSacoCafe;
        BifurcacionRastroAlmacenes bifurcacion;
        VisualRastrosAlmacenes visuales;
        InterfazAlmacenes interfaz;
        ControladorSilueta siluetaEscena;
        AudioSource fuenteAudio;

        LogicaJuegoAlmacenes logica;
        bool estadoPendienteRestaurado;

        readonly List<RamaDeRastro> bufferRamasSilueta = new(8);
        readonly List<Vector3> bufferPuntosRutaSilueta = new(24);

        bool siluetaSincronizadaActiva;
        bool siluetaRutaConfigurada;
        int ultimoActoSilueta = -1;
        int fotogramaUltimaAccion = -1;
        string ultimoObjetivoEnAlcance = string.Empty;
        int ultimoConteoGestoTinte;
        int mascaraHitosVisitados;
        int ultimoActoHitos = -1;
        int hitosRecorridoDisparados;
        Vector3 posUltimaRespuestaDesplazamiento;
        bool tienePosUltimaRespuesta;
        ComportamientoMundo2[] habitantesEscena = Array.Empty<ComportamientoMundo2>();
        ComportamientoMundo2 ultimoHabitanteMirando;

        static readonly Vector3[] HitosRecorridoMuelle =
        {
            new(-5.4f, 0f, 21.0f), // Cartel de Mercancía (círculo cerrado)
            new(5.4f, 0f, 21.0f),  // Pizarra «la que inspecciona»
            new(14.5f, 0f, 28.8f), // Vano central del muelle sur
            new(28.0f, 0f, 26.5f), // Cantil del canal frente a las cajas
            new(37.5f, 0f, 35.0f), // Muelle sur-este entre estibas
            new(44.5f, 0f, 27.0f), // Esquina este del muelle sobre el canal
            new(44.2f, 0f, 44.0f), // Paso entre naves
            new(44.2f, 0f, 54.0f), // Acceso norte hacia la Nave Alta del Café
            new(24.0f, 0f, 59.0f), // Boca del callejón frigorífico
            new(12.5f, 0f, 59.5f), // Interior del callejón frigorífico
            new(42.5f, 0f, 62.5f), // Entrada a la Nave Alta del Café bajo el lucernario
            new(62.0f, 0f, 68.0f), // Terraza de la salida hacia El Pasaje
        };

        public event Action<ResultadoAccionAlmacenes> AlEjecutarAccion;
        public event Action<EscenaErrorAlmacenes> AlOcurrirEscenaDeError;

        public override string IdMundo => DatosRastroAlmacenes.IdMundo;
        public override int OrdenMundo => 2;
        public override AccionDeLinea AccionPrincipal => AccionDeLinea.Beber;
        public override bool BloquearEncuadreManual => true;

        public override string ClaveObjetivo =>
            TieneClaveEnTextos(LogicaJuegoAlmacenes.ClaveObjetivoBarrio)
                ? LogicaJuegoAlmacenes.ClaveObjetivoBarrio
                : "sentido.obj.mundo2";

        public override string ClaveAhora
        {
            get
            {
                string clavePropia = logica != null ? logica.ClaveAhora : "almacenes.ahora.pintura";
                if (TieneClaveEnTextos(clavePropia)) return clavePropia;
                if (Terminado) return "sentido.ahora.salida";
                return Hechos == 0 ? "sentido.ahora.empezar" : "sentido.ahora.siguiente";
            }
        }

        public override int Hechos => logica != null ? logica.Hechos : 0;
        public override int Total => logica != null ? logica.Total : EstadoSerializableAlmacenes.TotalHitosTarjeta;
        public override bool Terminado => logica != null && logica.Terminado;
        public override bool Listo => base.Listo && logica != null;

        public LogicaJuegoAlmacenes Logica => logica;
        public BifurcacionRastroAlmacenes Bifurcacion => bifurcacion;
        public VisualRastrosAlmacenes Visuales => visuales;
        public InterfazAlmacenes Interfaz => interfaz;
        public ControladorSilueta Silueta => siluetaEscena;
        public ActoAlmacenes ActoActual => logica != null ? logica.ActoActual : ActoAlmacenes.EnsenarPintura;
        public int HitosRecorridoDisparados => hitosRecorridoDisparados;

        public void PrepararSonidos(AudioClip beber, AudioClip eco, AudioClip errorSello = null, AudioClip acierto = null)
        {
            clipBeberMancha = beber;
            clipEcoHuellas = eco;
            clipErrorSello = errorSello;
            clipAciertoOrigen = acierto;
        }

        protected override void AlActivar(ContextoDeBarrio contexto)
        {
            gestoTinteBase = FindAnyObjectByType<GestoTinteHiloAlmacenes>();
            escenaSacoCafe = FindAnyObjectByType<EscenaSacoCafe>();
            bifurcacion = FindAnyObjectByType<BifurcacionRastroAlmacenes>();
            if (!bifurcacion)
            {
                var goBif = new GameObject("Bifurcacion: Nudo impreso y marca de carga");
                goBif.transform.SetParent(transform, false);
                goBif.transform.position = BifurcacionRastroAlmacenes.PosicionCruceMundo;
                bifurcacion = goBif.AddComponent<BifurcacionRastroAlmacenes>();
                bifurcacion.PrepararSonidos(clipBeberMancha, clipEcoHuellas);
            }

            fuenteAudio = GetComponent<AudioSource>();
            if (!fuenteAudio) fuenteAudio = gameObject.AddComponent<AudioSource>();
            fuenteAudio.playOnAwake = false;
            fuenteAudio.spatialBlend = 0.25f;

            visuales = GetComponentInChildren<VisualRastrosAlmacenes>(true);
            if (!visuales)
            {
                var goVis = new GameObject("VisualRastrosAlmacenes");
                goVis.transform.SetParent(transform, false);
                visuales = goVis.AddComponent<VisualRastrosAlmacenes>();
            }

            interfaz = GetComponentInChildren<InterfazAlmacenes>(true);
            if (!interfaz)
            {
                var goUi = new GameObject("InterfazAlmacenesHost");
                goUi.transform.SetParent(transform, false);
                interfaz = goUi.AddComponent<InterfazAlmacenes>();
            }
            interfaz.AsegurarConstruida();

            siluetaEscena = GetComponentInChildren<ControladorSilueta>(true);
            if (!siluetaEscena)
            {
                siluetaEscena = ControladorSilueta.CrearEnEscena(transform, "SiluetaAlmacenes");
                siluetaEscena.AvanceAutomaticoEnUpdate = false;
                siluetaEscena.MostrarVisualesDeModo = true;
            }

            if (!estadoPendienteRestaurado || logica == null)
            {
                int semilla = contexto != null && contexto.Semilla > 0 ? contexto.Semilla : 2401;
                logica = new LogicaJuegoAlmacenes(semilla);
            }
            estadoPendienteRestaurado = false;

            SincronizarLogicaConSignosEnEscena();
            SemillaActiva = logica.Distribucion.Semilla;
            if (contexto != null) contexto.Semilla = SemillaActiva;

            visuales.ConstruirParaDistribucion(logica.Distribucion);
            bifurcacion.SincronizarDesdePartida(contexto?.Gestor?.EstadoPartida);
            bifurcacion.RestablecerEnCruceSilencioso();
            ReiniciarSiluetaDesdeLogica();

            if (contexto?.Gestor)
            {
                contexto.Gestor.AlSignoRehecho -= AlSignoRehechoExterno;
                contexto.Gestor.AlSignoRehecho += AlSignoRehechoExterno;
            }

            if (gestoTinteBase) ultimoConteoGestoTinte = gestoTinteBase.VecesMojado;
            habitantesEscena = FindObjectsByType<ComportamientoMundo2>(FindObjectsSortMode.None);
            ultimoHabitanteMirando = null;
            mascaraHitosVisitados = 0;
            ultimoActoHitos = (int)logica.ActoActual;
            hitosRecorridoDisparados = 0;
            tienePosUltimaRespuesta = false;
            ultimoObjetivoEnAlcance = string.Empty;
            interfaz.OcultarTodo();
            NotificarCambioObjetivo();
        }

        protected override void AlDesactivar()
        {
            if (Contexto != null && Contexto.Gestor)
                Contexto.Gestor.AlSignoRehecho -= AlSignoRehechoExterno;

            if (interfaz) interfaz.OcultarTodo();
            if (bifurcacion) bifurcacion.RestablecerEnCruceSilencioso();
            if (Contexto != null && Contexto.AvisoAccion) OcultarAvisoAccion();
            if (siluetaEscena && siluetaSincronizadaActiva)
            {
                siluetaEscena.Desactivar();
                siluetaSincronizadaActiva = false;
                siluetaRutaConfigurada = false;
            }
            if (Contexto != null && Contexto.Hilo)
            {
                Contexto.Hilo.AtraccionPunta = null;
                Contexto.Hilo.LimpiarTinte();
            }
        }

        protected override void AlReiniciarConSemilla(int semilla)
        {
            logica ??= new LogicaJuegoAlmacenes(semilla);
            logica.Iniciar(semilla);
            SincronizarLogicaConSignosEnEscena();
            SemillaActiva = logica.Distribucion.Semilla;
            mascaraHitosVisitados = 0;
            ultimoActoHitos = (int)logica.ActoActual;
            hitosRecorridoDisparados = 0;
            tienePosUltimaRespuesta = false;
            ultimoObjetivoEnAlcance = string.Empty;
            ultimoHabitanteMirando = null;
            if (gestoTinteBase) ultimoConteoGestoTinte = gestoTinteBase.VecesMojado;
            visuales?.ConstruirParaDistribucion(logica.Distribucion);
            if (bifurcacion)
            {
                bifurcacion.SincronizarDesdePartida(Contexto?.Gestor?.EstadoPartida);
                bifurcacion.RestablecerEnCruceSilencioso();
            }
            ReiniciarSiluetaDesdeLogica();
            interfaz?.OcultarTodo();
            Contexto?.Hilo?.LimpiarTinte();
            NotificarCambioObjetivo();
        }

        bool visualesPausadosEnBloqueo;
        int ultimoActoHuella = -1;
        int ultimoHechosHuella = -1;
        int ultimoRastroHuella = -1;
        string ultimoDibujoHuella;
        string huellaAyudaCache = string.Empty;
        string ultimaManchaSilueta;

        protected override void AlActualizar(float dt, bool bloqueado)
        {
            if (logica == null || Contexto == null || !Contexto.Figura) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (bloqueado)
            {
                interfaz?.Actualizar(dt, ocultarPorMenu: true, default, logica.Seguimiento);
                OcultarAvisoAccion();
                bifurcacion?.ActualizarEnBarrio(0f, bloqueado: true, Contexto.Figura, Contexto.Hilo, logica.Seguimiento, permitirAtraccionHilo: false);
                if (!visualesPausadosEnBloqueo)
                {
                    visualesPausadosEnBloqueo = true;
                    visuales?.Actualizar(0f, logica, Contexto.Figura, Contexto.Hilo);
                }
                return;
            }
            visualesPausadosEnBloqueo = false;

            Vector3 posFig = Contexto.Figura.transform.position;
            if (!tienePosUltimaRespuesta)
            {
                posUltimaRespuestaDesplazamiento = posFig;
                tienePosUltimaRespuesta = true;
            }

            float prevSinResp = logica.TiempoDesdeUltimaRespuesta;
            EscenaErrorAlmacenes errAvance = logica.Avanzar(dt, posFig, reducir);

            // Sincroniza cualquier respuesta orgánica detectada por la lógica (paso por huella, Silueta, carretilla).
            if (logica.TiempoDesdeUltimaRespuesta < prevSinResp)
            {
                RegistrarRespuestaDelMundo(conAvance: false);
                posUltimaRespuestaDesplazamiento = posFig;
            }

            // Mientras la coreografía del saco de café se representa en escena, el barrio está respondiendo activamente.
            if (escenaSacoCafe && escenaSacoCafe.Estado == EstadoEscenaCafe.EnCurso)
            {
                logica.RegistrarRespuestaDelMundo(conAvance: false);
                RegistrarRespuestaDelMundo(conAvance: false);
                posUltimaRespuestaDesplazamiento = posFig;
            }

            // El gesto ambiental del hilo teñido (despertar manchas cercanas) cuenta como respuesta real del barrio.
            if (gestoTinteBase && gestoTinteBase.VecesMojado != ultimoConteoGestoTinte)
            {
                ultimoConteoGestoTinte = gestoTinteBase.VecesMojado;
                logica.RegistrarRespuestaDelMundo(conAvance: false);
                RegistrarRespuestaDelMundo(conAvance: false);
                posUltimaRespuestaDesplazamiento = posFig;
            }

            // Al cambiar de acto, el muelle transformado vuelve a despertar sus hitos y miradas al paso de la figura.
            int actoActualNum = (int)logica.ActoActual;
            if (actoActualNum != ultimoActoHitos)
            {
                ultimoActoHitos = actoActualNum;
                mascaraHitosVisitados = 0;
                ultimoHabitanteMirando = null;
            }

            // Cada lugar emblemático del muelle responde cuando quien juega lo cruza en el acto actual.
            for (int h = 0; h < HitosRecorridoMuelle.Length; h++)
            {
                int bit = 1 << h;
                if ((mascaraHitosVisitados & bit) != 0) continue;
                Vector3 d = posFig - HitosRecorridoMuelle[h];
                if (d.x * d.x + d.z * d.z <= 30.25f) // 5,5 m
                {
                    mascaraHitosVisitados |= bit;
                    hitosRecorridoDisparados++;
                    logica.RegistrarRespuestaDelMundo(conAvance: false);
                    RegistrarRespuestaDelMundo(conAvance: false);
                    posUltimaRespuestaDesplazamiento = posFig;
                }
            }

            // Cuando un habitante distinto del muelle gira cabeza y torso al paso de la figura, es respuesta real del barrio.
            for (int i = 0; i < habitantesEscena.Length; i++)
            {
                ComportamientoMundo2 hab = habitantesEscena[i];
                if (!hab || hab == ultimoHabitanteMirando || hab.PesoMirada < 0.25f) continue;
                ultimoHabitanteMirando = hab;
                logica.RegistrarRespuestaDelMundo(conAvance: false);
                RegistrarRespuestaDelMundo(conAvance: false);
                posUltimaRespuestaDesplazamiento = posFig;
                break;
            }

            // Eco de muelle en tramos largos de regreso solo mientras la figura se desplaza activamente (nunca quieta).
            Vector3 dRecorrido = posFig - posUltimaRespuestaDesplazamiento;
            float distRecorridoSq = dRecorrido.x * dRecorrido.x + dRecorrido.z * dRecorrido.z;
            float silencioActual = Mathf.Max(logica.TiempoDesdeUltimaRespuesta, TiempoDesdeUltimaRespuesta);
            if (distRecorridoSq >= 42.25f && silencioActual >= 10.5f) // >= 6,5 m recorridos
            {
                hitosRecorridoDisparados++;
                ReproducirClip(clipEcoHuellas, 0.22f);
                logica.RegistrarRespuestaDelMundo(conAvance: false);
                RegistrarRespuestaDelMundo(conAvance: false);
                posUltimaRespuestaDesplazamiento = posFig;
            }

            if (errAvance.Existe)
                ProcesarEscenaError(errAvance);

            SincronizarTinteDeHiloConSecado();
            SincronizarSiluetaEnEscena(dt);

            AccionEvaluadaAlmacenes accionActual = logica.EvaluarAccionDisponible(posFig);
            if (accionActual.EsValida)
            {
                if (!string.Equals(ultimoObjetivoEnAlcance, accionActual.IdObjetivo, StringComparison.Ordinal))
                {
                    ultimoObjetivoEnAlcance = accionActual.IdObjetivo;
                    logica.RegistrarRespuestaDelMundo(conAvance: false);
                    RegistrarRespuestaDelMundo(conAvance: false);
                    posUltimaRespuestaDesplazamiento = posFig;
                }
            }
            else
            {
                ultimoObjetivoEnAlcance = string.Empty;
            }
            ActualizarAtraccionDeHilo(accionActual);
            bifurcacion?.ActualizarEnBarrio(dt, bloqueado: false, Contexto.Figura, Contexto.Hilo, logica.Seguimiento, permitirAtraccionHilo: !accionActual.EsValida);
            ActualizarAvisosEnPantalla(dt, accionActual);
            visuales?.Actualizar(dt, logica, Contexto.Figura, Contexto.Hilo);
        }

        public override bool IntentarEjecutarAccionDeLinea(SolicitudAccionDeLinea solicitud)
        {
            if (!Activo || logica == null || Contexto == null || !Contexto.Figura) return false;

            if (solicitud.PulsoCancelar || solicitud.PulsoSecundario)
            {
                bool cambio = false;
                if (bifurcacion && bifurcacion.CancelarPruebaActiva(out _))
                    cambio = true;
                if (logica.LlevandoDibujo)
                    cambio |= logica.SoltarDibujoLlevado();
                if (logica.Seguimiento.EstaMojada)
                {
                    logica.Seguimiento.LimpiarTinte();
                    Contexto.Hilo?.LimpiarTinte();
                    cambio = true;
                }
                if (cambio)
                {
                    RegistrarRespuestaDelMundo(conAvance: false);
                    NotificarCambioObjetivo();
                }
                return cambio;
            }

            if (!solicitud.Pulso) return false;
            return EjecutarAccionPrincipal().Ejecutada;
        }

        /// <summary>Ejecuta la acción contextual disponible en la posición actual (público para pruebas y pilotos).</summary>
        public ResultadoAccionAlmacenes PulsarAccion() => EjecutarAccionPrincipal();

        public override string SerializarEstadoBarrio() =>
            logica != null ? logica.ExportarEstado().SerializarJson() : string.Empty;

        public override void RestaurarEstadoBarrio(string estadoJson, DatosDeProgreso progreso)
        {
            // Restaurar solo lee: jamás normaliza ni escribe sobre DatosDeProgreso (tampoco en visita de prueba).
            int semillaFallback = LeerSemillaSinModificar(progreso, DatosRastroAlmacenes.IdMundo);
            if (semillaFallback <= 0) semillaFallback = SemillaActiva > 0 ? SemillaActiva : GestorDeMundo.GenerarSemillaMercado();

            logica ??= new LogicaJuegoAlmacenes(semillaFallback);

            if (EstadoSerializableAlmacenes.IntentarDeserializarJson(estadoJson, out EstadoSerializableAlmacenes cargado))
                logica.AplicarEstadoGuardado(cargado);
            else
                logica.Iniciar(semillaFallback);

            SincronizarLogicaDesdeProgreso(progreso);
            SincronizarLogicaConSignosEnEscena();
            SemillaActiva = logica.Distribucion.Semilla;
            estadoPendienteRestaurado = true;

            if (!bifurcacion)
                bifurcacion = FindAnyObjectByType<BifurcacionRastroAlmacenes>();
            if (bifurcacion)
            {
                bifurcacion.SincronizarDesdePartida(progreso);
                bifurcacion.RestablecerEnCruceSilencioso();
            }

            if (Activo)
            {
                visuales?.ConstruirParaDistribucion(logica.Distribucion);
                ReiniciarSiluetaDesdeLogica();
                NotificarCambioObjetivo();
            }
        }

        protected override ContextoDeAyudaDeBarrio ResolverContextoDeAyuda()
        {
            if (logica == null || logica.Terminado) return default;

            int actoInt = (int)logica.ActoActual;
            int hechos = logica.Hechos;
            int rastroInt = logica.Seguimiento.EstaMojada ? (int)logica.Seguimiento.RastroActivo : 0;
            string dibujo = logica.IdDibujoLlevado ?? string.Empty;
            if (actoInt != ultimoActoHuella || hechos != ultimoHechosHuella ||
                rastroInt != ultimoRastroHuella || !string.Equals(dibujo, ultimoDibujoHuella, StringComparison.Ordinal))
            {
                ultimoActoHuella = actoInt;
                ultimoHechosHuella = hechos;
                ultimoRastroHuella = rastroInt;
                ultimoDibujoHuella = dibujo;
                huellaAyudaCache = $"{actoInt}:{hechos}:{rastroInt}:{dibujo}";
            }
            string huella = huellaAyudaCache;
            string comentario = logica.ActoActual switch
            {
                ActoAlmacenes.EnsenarPintura => "almacenes.ayuda.comentario_pintura",
                ActoAlmacenes.TorcerCajasYSilueta => "almacenes.ayuda.comentario_cajas",
                _ => "almacenes.ayuda.comentario_cafe",
            };
            string indicacion = logica.LlevandoDibujo
                ? "almacenes.ayuda.indicacion_colgar"
                : logica.Seguimiento.EstaMojada
                    ? "almacenes.ayuda.indicacion_seguir"
                    : "almacenes.ayuda.indicacion_beber";

            Transform dest = null;
            Vector3 destPos = Vector3.zero;
            if (visuales)
            {
                TipoRastroAlmacenes pendiente = logica.ActoActual switch
                {
                    ActoAlmacenes.EnsenarPintura => TipoRastroAlmacenes.PinturaFresca,
                    ActoAlmacenes.TorcerCajasYSilueta => !logica.Estado.melazaResuelta
                        ? TipoRastroAlmacenes.Melaza
                        : (!logica.Estado.salResuelta ? TipoRastroAlmacenes.Sal : TipoRastroAlmacenes.TierraRoja),
                    _ => TipoRastroAlmacenes.CafeCultiva,
                };
                dest = visuales.BuscarTransformFuente(pendiente);
                if (dest) destPos = dest.position;
            }

            return new ContextoDeAyudaDeBarrio
            {
                Huella = huella,
                ClaveComentario = TieneClaveEnTextos(comentario) ? comentario : string.Empty,
                ClaveIndicacion = TieneClaveEnTextos(indicacion) ? indicacion : string.Empty,
                DestinoTransform = dest,
                DestinoMundo = destPos,
                TieneDestino = dest != null,
                AnclaComentario = Contexto?.Figura ? Contexto.Figura.transform : null,
            };
        }

        protected override void AlEmitirComentarioAyuda(ContextoDeAyudaDeBarrio contexto)
        {
            if (logica == null) return;
            string clave = logica.ActoActual switch
            {
                ActoAlmacenes.EnsenarPintura => "almacenes.ayuda.comentario_pintura",
                ActoAlmacenes.TorcerCajasYSilueta => "almacenes.ayuda.comentario_cajas",
                _ => "almacenes.ayuda.comentario_cafe",
            };
            if (TieneClaveEnTextos(clave))
                base.AlEmitirComentarioAyuda(contexto);
            else
                interfaz?.MostrarNota(clave, 4.6f);
        }

        ResultadoAccionAlmacenes EjecutarAccionPrincipal()
        {
            if (!Activo || logica == null || Contexto == null || !Contexto.Figura)
                return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.Ninguna);
            if (fotogramaUltimaAccion == Time.frameCount)
                return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.Ninguna);

            Vector3 posFig = Contexto.Figura.transform.position;
            AccionEvaluadaAlmacenes evaluada = logica.EvaluarAccionDisponible(posFig);

            // Si no hay acción prioritaria del seguimiento de huellas, permite probar por contacto la primera bifurcación P4
            // (se suma al seguimiento sin sustituirlo, sin texto y sin escribir progreso).
            if (!evaluada.EsValida && bifurcacion &&
                bifurcacion.IntentarTocarEnPosicion(posFig, Contexto.Hilo, logica.Seguimiento, out _))
            {
                fotogramaUltimaAccion = Time.frameCount;
                logica.RegistrarRespuestaDelMundo(conAvance: false);
                RegistrarRespuestaDelMundo(conAvance: false);
                posUltimaRespuestaDesplazamiento = posFig;
                return new ResultadoAccionAlmacenes(true, TipoAccionAlmacenes.Ninguna);
            }

            // Cede el paso al gesto libre de ManchaCafe_FuenteNave cuando ninguna fuente propia está al alcance.
            if (!evaluada.EsValida && gestoTinteBase && gestoTinteBase.ManchaCercana)
                return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.Ninguna);

            if (!evaluada.EsValida)
                return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.Ninguna);

            fotogramaUltimaAccion = Time.frameCount;
            ResultadoAccionAlmacenes res = logica.EjecutarAccion(posFig, OpcionesDelJuego.ReducirMovimiento);
            if (!res.Ejecutada) return res;

            if (res.Error.Existe)
            {
                ProcesarEscenaError(res.Error);
            }
            else
            {
                ProcesarExitoAccion(res, evaluada.PosicionObjetivo);
            }

            AlEjecutarAccion?.Invoke(res);
            NotificarCambioObjetivo();
            return res;
        }

        void ProcesarExitoAccion(ResultadoAccionAlmacenes res, Vector3 puntoAccion)
        {
            switch (res.Tipo)
            {
                case TipoAccionAlmacenes.BeberMancha:
                case TipoAccionAlmacenes.RefrescarManchaEnRuta:
                    Color colTinte = DatosRastroAlmacenes.ColorDeRastro(res.TipoRastro);
                    Contexto?.Hilo?.EjecutarBeber(puntoAccion, colTinte);
                    Contexto?.NotificarAccionDeLinea(AccionDeLinea.Beber, puntoAccion);
                    ReproducirClip(clipBeberMancha, 0.58f);
                    ReproducirClip(clipEcoHuellas, 0.40f);
                    break;

                case TipoAccionAlmacenes.DistraerSilueta:
                    Contexto?.Hilo?.EjecutarTirar(puntoAccion);
                    Contexto?.NotificarAccionDeLinea(AccionDeLinea.Tirar, puntoAccion);
                    ReproducirClip(clipErrorSello ? clipErrorSello : clipEcoHuellas, 0.55f);
                    break;

                case TipoAccionAlmacenes.ColgarDibujoEnSaco:
                case TipoAccionAlmacenes.RecogerDibujoCafe:
                    Contexto?.Hilo?.EjecutarTirar(puntoAccion);
                    Contexto?.NotificarAccionDeLinea(AccionDeLinea.Tirar, puntoAccion);
                    ReproducirClip(clipAciertoOrigen ? clipAciertoOrigen : clipEcoHuellas, 0.65f);
                    break;

                case TipoAccionAlmacenes.ReclamarOrigenRastro:
                    Contexto?.Hilo?.LimpiarTinte();
                    ReproducirClip(clipAciertoOrigen ? clipAciertoOrigen : clipEcoHuellas, 0.65f);
                    break;
            }

            if (!string.IsNullOrEmpty(res.ClaveTextoRespuesta))
                interfaz?.MostrarNota(res.ClaveTextoRespuesta, 3.8f);

            if (!string.IsNullOrEmpty(res.IdSignoRehecho))
            {
                RehacerSigno(
                    res.IdSignoRehecho,
                    res.IdFormaRehecha,
                    res.IdPersonaRehecha,
                    out _,
                    permitirRelectura: true);
            }
            else if (res.AvanzoProgreso)
            {
                RegistrarRespuestaDelMundo(conAvance: true);
                Contexto?.GuardarEstado();
            }
            else
            {
                RegistrarRespuestaDelMundo(conAvance: false);
            }
        }

        void ProcesarEscenaError(EscenaErrorAlmacenes err)
        {
            Contexto?.Hilo?.LimpiarTinte();
            visuales?.DispararAnimacionError(err);
            ReproducirClip(clipErrorSello ? clipErrorSello : clipBeberMancha, 0.58f);
            if (!string.IsNullOrEmpty(err.ClaveTexto))
                interfaz?.MostrarNota(err.ClaveTexto, 4.6f);
            RegistrarEscenaDeError(err.Tipo.ToString());
            AlOcurrirEscenaDeError?.Invoke(err);
        }

        void SincronizarTinteDeHiloConSecado()
        {
            HiloDeTinta hilo = Contexto?.Hilo;
            if (!hilo || logica == null) return;
            if (logica.Seguimiento.EstaMojada)
            {
                Color col = DatosRastroAlmacenes.ColorDeRastro(logica.Seguimiento.RastroActivo);
                hilo.FijarTinte(col, logica.Seguimiento.HumedadNormalizada);
            }
            else if (hilo.EstaTenido &&
                     (!gestoTinteBase || !gestoTinteBase.EstaTenido) &&
                     (!bifurcacion || !bifurcacion.EstaMostrandoInmersionDeContacto))
            {
                hilo.LimpiarTinte();
            }
        }

        void SincronizarSiluetaEnEscena(float dt)
        {
            if (!siluetaEscena || logica == null) return;

            bool debeEstarActiva = logica.Silueta.Activa && !logica.Terminado;
            if (debeEstarActiva && !siluetaSincronizadaActiva)
            {
                siluetaSincronizadaActiva = siluetaEscena.ActivarParaMundo(2, logica.Silueta.Posicion, logica.Silueta.DireccionMirada);
                siluetaRutaConfigurada = false;
            }
            else if (!debeEstarActiva && siluetaSincronizadaActiva)
            {
                siluetaEscena.Almacenes.LimpiarHuellas();
                siluetaEscena.Desactivar();
                siluetaSincronizadaActiva = false;
                siluetaRutaConfigurada = false;
            }

            if (!siluetaSincronizadaActiva) return;

            int acto = (int)logica.ActoActual;
            if (!siluetaRutaConfigurada || acto != ultimoActoSilueta)
            {
                ultimoActoSilueta = acto;
                ConfigurarRutaSiluetaActual();
            }

            if (logica.Seguimiento.EstaMojada)
            {
                string mancha = NombreManchaSilueta(logica.Seguimiento.RastroActivo);
                if (!string.Equals(mancha, ultimaManchaSilueta, StringComparison.Ordinal))
                {
                    ultimaManchaSilueta = mancha;
                    siluetaEscena.Almacenes.CambiarMancha(mancha);
                }
            }
            else
            {
                ultimaManchaSilueta = null;
            }

            if (logica.Silueta.Estado != EstadoSiluetaAlmacenes.DistraidaRecogiendoSellos)
            {
                siluetaEscena.Avanzar(dt);
                logica.Silueta.SincronizarPosicionExterna(siluetaEscena.Posicion, siluetaEscena.DireccionPerfil);
            }
        }

        static string NombreManchaSilueta(TipoRastroAlmacenes rastro) => rastro switch
        {
            TipoRastroAlmacenes.Melaza => "melaza",
            TipoRastroAlmacenes.Sal => "sal",
            TipoRastroAlmacenes.TierraRoja => "tierra_roja",
            TipoRastroAlmacenes.CafeCultiva or TipoRastroAlmacenes.CafeCarga => "cafe",
            TipoRastroAlmacenes.EscarchaHielo => "escarcha",
            _ => "pintura",
        };

        void ConfigurarRutaSiluetaActual()
        {
            if (!siluetaEscena || logica?.Distribucion == null) return;

            bufferRamasSilueta.Clear();
            bufferPuntosRutaSilueta.Clear();
            ActoAlmacenes acto = logica.ActoActual;
            string mancha = acto == ActoAlmacenes.CombinarSacoCafe ? "cafe" : "melaza";

            for (int i = 0; i < logica.Distribucion.Ramas.Count; i++)
            {
                RamaDeRastro r = logica.Distribucion.Ramas[i];
                if (r.Origen != OrigenHuella.SiluetaImpresa) continue;
                bool sirve = acto == ActoAlmacenes.CombinarSacoCafe
                    ? r.TipoRastro is TipoRastroAlmacenes.CafeCultiva or TipoRastroAlmacenes.CafeCarga
                    : r.TipoRastro is TipoRastroAlmacenes.Melaza or TipoRastroAlmacenes.Sal or TipoRastroAlmacenes.TierraRoja;
                if (!sirve) continue;
                bufferRamasSilueta.Add(r);
                if (bufferRamasSilueta.Count >= 2) break;
            }

            for (int i = 0; i < bufferRamasSilueta.Count; i++)
            {
                RamaDeRastro r = bufferRamasSilueta[i];
                if (r.Huellas != null && r.Huellas.Length > 0)
                {
                    int idxInicio = Mathf.Min(2, r.Huellas.Length - 1);
                    bufferPuntosRutaSilueta.Add(r.Huellas[idxInicio].Posicion);
                    if (r.Huellas.Length > 4)
                        bufferPuntosRutaSilueta.Add(r.Huellas[r.Huellas.Length / 2].Posicion);
                }
                bufferPuntosRutaSilueta.Add(r.PuntoDestino);
            }

            if (bufferPuntosRutaSilueta.Count >= 2)
            {
                siluetaEscena.Almacenes.ConfigurarRuta(
                    mancha,
                    bufferPuntosRutaSilueta,
                    velocidadMetrosPorSegundo: 1.75f,
                    pasoFijoMetros: 1.15f,
                    duracionSecadoSegundos: 12f,
                    rutaCiclica: true);
                siluetaRutaConfigurada = true;
            }
        }

        void ReiniciarSiluetaDesdeLogica()
        {
            if (!siluetaEscena) return;
            siluetaEscena.Desactivar();
            siluetaSincronizadaActiva = false;
            siluetaRutaConfigurada = false;
            ultimoActoSilueta = -1;
            if (logica != null && logica.Silueta.Activa && !logica.Terminado)
                SincronizarSiluetaEnEscena(0f);
        }

        void ActualizarAvisosEnPantalla(float dt, AccionEvaluadaAlmacenes accionActual)
        {
            // Usa AvisoAccionDeBarrio cuando las claves oficiales ya estén en TextosDelJuego;
            // si aún no se fusionó TEXTOS-almacenes.json, InterfazAlmacenes pinta el aviso traducido sin claves crudas.
            bool usarAvisoComun = accionActual.EsValida && TieneClaveEnTextos(accionActual.ClaveAviso);
            if (usarAvisoComun)
            {
                float dist = Contexto?.Figura
                    ? Vector3.Distance(Contexto.Figura.transform.position, accionActual.PosicionObjetivo)
                    : 1.5f;
                MostrarAvisoAccion(new DatosAvisoAccion(accionActual.ClaveAviso, accionActual.PosicionObjetivo, enAlcance: true, distancia: dist));
                interfaz?.Actualizar(dt, ocultarPorMenu: false, default, logica.Seguimiento);
            }
            else
            {
                OcultarAvisoAccion();
                interfaz?.Actualizar(dt, ocultarPorMenu: false, accionActual, logica.Seguimiento);
            }
        }

        void ActualizarAtraccionDeHilo(AccionEvaluadaAlmacenes accion)
        {
            HiloDeTinta hilo = Contexto?.Hilo;
            if (!hilo) return;
            if (accion.EsValida)
                hilo.AtraccionPunta = accion.PosicionObjetivo + Vector3.up * 0.25f;
            else if (hilo.AtraccionPunta.HasValue &&
                     (!gestoTinteBase || !gestoTinteBase.ManchaCercana) &&
                     (!bifurcacion || !bifurcacion.EstaAtrayendoHilo))
                hilo.AtraccionPunta = null;
        }

        void SincronizarLogicaDesdeProgreso(DatosDeProgreso progreso)
        {
            if (progreso == null || logica == null) return;
            SignoGuardado sUmbral = BuscarSignoSinModificar(progreso, DatosRastroAlmacenes.IdMundo, DatosRastroAlmacenes.IdSignoUmbral);
            SignoGuardado sCajas = BuscarSignoSinModificar(progreso, DatosRastroAlmacenes.IdMundo, DatosRastroAlmacenes.IdSignoCajas);
            SignoGuardado sCafe = BuscarSignoSinModificar(progreso, DatosRastroAlmacenes.IdMundo, DatosRastroAlmacenes.IdSignoCafe);
            SignoGuardado sHielo = BuscarSignoSinModificar(progreso, DatosRastroAlmacenes.IdMundo, DatosRastroAlmacenes.IdSignoHielo);

            logica.SincronizarDesdeSignosRehechos(
                umbralRehecho: sUmbral != null,
                cajasRehechas: sCajas != null,
                cafeRehecho: sCafe != null,
                idPersonaCafe: sCafe?.idPersona ?? string.Empty,
                idFormaCafe: sCafe?.forma ?? string.Empty,
                hieloRehecho: sHielo != null);
        }

        static SignoGuardado BuscarSignoSinModificar(DatosDeProgreso progreso, string idMundo, string idSigno)
        {
            if (progreso?.signosRehechos == null || string.IsNullOrWhiteSpace(idSigno)) return null;
            for (int i = progreso.signosRehechos.Count - 1; i >= 0; i--)
            {
                SignoGuardado s = progreso.signosRehechos[i];
                if (s != null && s.idSigno == idSigno && (string.IsNullOrWhiteSpace(idMundo) || s.idMundo == idMundo))
                    return s;
            }
            return null;
        }

        static int LeerSemillaSinModificar(DatosDeProgreso progreso, string idMundo)
        {
            if (progreso?.estadosDeBarrio == null || string.IsNullOrWhiteSpace(idMundo)) return 0;
            for (int i = 0; i < progreso.estadosDeBarrio.Count; i++)
            {
                EstadoDeBarrioGuardado e = progreso.estadosDeBarrio[i];
                if (e != null && string.Equals(e.idMundo, idMundo, StringComparison.Ordinal))
                    return e.semilla;
            }
            return 0;
        }

        void SincronizarLogicaConSignosEnEscena()
        {
            GestorDeMundo gestor = Contexto?.Gestor;
            if (!gestor || logica == null) return;
            SignoEnEscena sUmbral = gestor.BuscarSignoEnEscena(DatosRastroAlmacenes.IdSignoUmbral);
            SignoEnEscena sCajas = gestor.BuscarSignoEnEscena(DatosRastroAlmacenes.IdSignoCajas);
            SignoEnEscena sCafe = gestor.BuscarSignoEnEscena(DatosRastroAlmacenes.IdSignoCafe);
            SignoEnEscena sHielo = gestor.BuscarSignoEnEscena(DatosRastroAlmacenes.IdSignoHielo);

            logica.SincronizarDesdeSignosRehechos(
                umbralRehecho: sUmbral && sUmbral.EstaRehecho,
                cajasRehechas: sCajas && sCajas.EstaRehecho,
                cafeRehecho: sCafe && sCafe.EstaRehecho,
                idPersonaCafe: sCafe ? sCafe.PersonaElegida : string.Empty,
                idFormaCafe: sCafe ? sCafe.FormaElegida : string.Empty,
                hieloRehecho: sHielo && sHielo.EstaRehecho);
        }

        void AlSignoRehechoExterno(SignoEnEscena signo, ResultadoDeSoltar _)
        {
            if (!Activo || logica == null) return;
            SincronizarLogicaConSignosEnEscena();
            bifurcacion?.SincronizarDesdePartida(Contexto?.Gestor?.EstadoPartida);
            NotificarCambioObjetivo();
        }

        void ReproducirClip(AudioClip clip, float volumen)
        {
            if (!clip || clip.length <= 0.01f || !fuenteAudio || !Application.isPlaying) return;
            MemoriaSonido.AsegurarCargado(clip);
            fuenteAudio.PlayOneShot(clip, Mathf.Clamp01(volumen) * MezcladorDeVolumen.Voces);
        }

        static bool TieneClaveEnTextos(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return false;
            string valor = TextosDelJuego.Obtener(clave);
            return !string.IsNullOrEmpty(valor) && !string.Equals(valor, clave, StringComparison.Ordinal);
        }
    }
}
