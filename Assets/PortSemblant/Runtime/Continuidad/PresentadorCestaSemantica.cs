using System;
using System.Collections.Generic;
using PortSemblant.Comun;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Continuidad
{
    /// <summary>
    /// Herramienta reutilizable para presentar la <see cref="CestaRemendada"/> con su carga semántica
    /// (<see cref="CargaSemanticaCesta.AtadoDeSecado"/> o <see cref="CargaSemanticaCesta.CestaMojadaDesembarco"/>)
    /// y uno de los tres gestos (<see cref="GestoSemanticoCesta.Cargar"/>,
    /// <see cref="GestoSemanticoCesta.MostrarRemiendo"/> o <see cref="GestoSemanticoCesta.Pasar"/>)
    /// sobre cualquier habitante existente de los cinco mundos (secado, Almacenes y Regreso).
    /// <para>
    /// Características garantizadas:
    /// - Reutiliza la cesta, <see cref="GestoDelNudo"/>, esqueleto y materiales existentes sin duplicar recursos.
    /// - Permite ensayar (<see cref="Ensayar(CargaSemanticaCesta, GestoSemanticoCesta, int, Transform, bool)"/>),
    ///   retirar el ensayo (<see cref="RetirarEnsayo"/>), confirmar (<see cref="Confirmar(CargaSemanticaCesta, GestoSemanticoCesta, int, Transform, bool)"/>)
    ///   y restaurar exactamente la presentación previa (<see cref="RestaurarPresentacionPrevia"/>).
    /// - No modifica guardado, <c>idPersona</c> ni gestos espontáneos.
    /// - Soporta movimiento reducido con dos composiciones fijas (0 y 1) y respeta la pausa del juego.
    /// - Corre en orden 45, estrictamente después de <c>Comportamiento*</c> (5..6), interacciones de Mercado (15..30)
    ///   y <see cref="GestoDelNudo"/> (40), sin introducir otro sistema de animación.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(45)]
    public sealed class PresentadorCestaSemantica : MonoBehaviour
    {
        public const int OrdenDeEjecucion = 45;
        const float DuracionTransicion = 0.34f;
        const float DuracionCambioComposicionReducida = 1.15f;

        [SerializeField] Transform raizEsqueleto;
        [SerializeField] CestaRemendada cesta;
        [SerializeField] GestoDelNudo gestoNudo;

        EsqueletoPersonaje esqueleto;
        CargaVisualCesta visualCarga;
        MenuDePartida menuCache;
        float siguienteBusquedaMenu;

        // Instantánea de la presentación previa para restaurar sin alterar guardado, idPersona ni gestos espontáneos.
        bool instantaneaGuardada;
        bool teniaCestaPrevia;
        bool cestaActivaPrevia;
        EstadoCestaRemendada estadoCestaPrevio = EstadoCestaRemendada.Vacia;
        Vector3 posCestaPrevia;
        Quaternion rotCestaPrevia = Quaternion.identity;
        Vector3 escalaObjetoDPrevia = Vector3.one;
        Vector3 escalaObjetoIPrevia = Vector3.one;
        int ladoPrevio = -1;

        // Referencias de huesos cacheadas.
        Transform hCadera, hColumna, hPecho, hCuello, hCabeza;
        Transform hHombroD, hBrazoD, hAntebrazoD, hManoD, hObjetoD;
        Transform hHombroI, hBrazoI, hAntebrazoI, hManoI, hObjetoI;

        // Métricas reales medidas una vez sobre el SkinnedMeshRenderer del habitante.
        bool metricasCalculadas;
        Vector3 offsetLocalPulgarD, ejePulgarLocalD, ejeDedosLocalD, offsetLocalPalmaD;
        Vector3 offsetLocalPulgarI, ejePulgarLocalI, ejeDedosLocalI, offsetLocalPalmaI;
        float sepMunecaPulgarD, sepMunecaPulgarI;
        float sepMunecaPalmaD, sepMunecaPalmaI;
        float largoBrazoD = 0.54f, largoBrazoI = 0.54f;
        float alturaCaderaLocal = 0.80f;
        float radioCaderaIzq = 0.21f, radioCaderaDer = 0.21f;

        // Estado semántico en memoria (nunca escribe guardado).
        ModoPresentacionCesta modoActual = ModoPresentacionCesta.Ninguno;
        EspecificacionCestaSemantica especificacionActiva;
        bool tieneConfirmado;
        EspecificacionCestaSemantica especificacionConfirmada;
        bool retirandoHaciaPrevia;

        float pesoTransicion;
        float tiempoEnPresentacion;
        int ladoActual = -1;
        bool suspendiendoGestoNudo;

        // Suspensión externa opcional, cesión temporal de control (relevo) y pausa.
        bool pausadoManual;
        bool suspensionManual;
        readonly HashSet<object> fuentesSuspension = new();
        static readonly object FuenteCesionPorDefecto = new();
        readonly Dictionary<object, bool> fuentesCesionControl = new();
        bool gestoNudoDesactivadoPorCesion;
        bool gestoNudoHabilitadoAntesDeCesion;

        // Movimiento reducido: dos composiciones fijas (0 = preparación, 1 = uso/contacto pleno).
        int composicionReducidaForzada = -1;
        int composicionReducidaActual = 1;
        bool enModoReducido;
        bool tieneInstantaneaReducida;
        CargaSemanticaCesta claveCargaReducida;
        GestoSemanticoCesta claveGestoReducida;
        int claveCompReducida = -1;
        int claveLadoReducida;
        Transform claveObjetivoReducida;
        readonly Dictionary<Transform, Quaternion> rotReducida = new();
        Vector3 posCaderaReducida;
        Vector3 posCestaReducida;
        Quaternion rotCestaReducida = Quaternion.identity;
        float tensionReducida;

        // Instantánea congelada para pausa o composición fija sin deriva.
        bool tieneInstantaneaPausa;
        readonly Dictionary<Transform, Quaternion> rotInstantanea = new();
        Vector3 posCaderaInstantanea;
        Vector3 posCestaInstantanea;
        Quaternion rotCestaInstantanea = Quaternion.identity;
        float tensionInstantanea;

        // Pose base del fotograma actual capturada una sola vez para no acumular rotaciones en llamadas múltiples.
        int frameBaseCapturado = -1;
        readonly Dictionary<Transform, Quaternion> rotBaseFrame = new();
        Vector3 posCaderaBaseFrame;
        readonly Dictionary<Transform, Quaternion> rotSemanticaTemp = new();

        // Captura determinista.
        bool fijadoParaCaptura;
        float tiempoFijadoCaptura;

        // Modelos de carga opcionales inyectados por el llamador.
        GameObject plantillaAtadoSecado;
        GameObject plantillaPescaDesembarco;
        bool modelosPendientesAplicar;

        // Telemetría observable para pruebas.
        Transform manoPrincipalContacto;
        Transform manoSecundariaContacto;
        Vector3 puntoObjetivoPrincipalMundo;
        Vector3 puntoObjetivoSecundarioMundo;
        float distanciaContactoPrincipal = float.PositiveInfinity;
        float distanciaContactoSecundario = float.PositiveInfinity;
        float tensionActual;
        double ultimoCosteMs;

        public ModoPresentacionCesta ModoActual => modoActual;
        public CargaSemanticaCesta CargaActiva => modoActual == ModoPresentacionCesta.Ninguno ? CargaSemanticaCesta.Ninguna : especificacionActiva.Carga;
        public GestoSemanticoCesta GestoActivo => modoActual == ModoPresentacionCesta.Ninguno ? GestoSemanticoCesta.Ninguno : especificacionActiva.Gesto;
        public EspecificacionCestaSemantica EspecificacionActiva => especificacionActiva;
        public bool TieneEnsayoActivo => modoActual == ModoPresentacionCesta.Ensayo;
        public bool TieneConfirmado => tieneConfirmado;
        public EspecificacionCestaSemantica? EspecificacionConfirmada => tieneConfirmado ? especificacionConfirmada : (EspecificacionCestaSemantica?)null;
        public bool EstaActiva => modoActual != ModoPresentacionCesta.Ninguno || retirandoHaciaPrevia;
        public bool ReutilizoCestaExistente => teniaCestaPrevia;
        public CestaRemendada Cesta => cesta;
        public GestoDelNudo GestoNudo => gestoNudo;
        public CargaVisualCesta VisualCarga => visualCarga;
        public Transform RaizEsqueleto => raizEsqueleto ? raizEsqueleto : transform;
        public EsqueletoPersonaje Esqueleto => AsegurarEsqueleto();
        public int LadoActual => ladoActual;
        public float PesoAplicado => pesoTransicion;
        public float TiempoEnPresentacion => tiempoEnPresentacion;
        public bool EnModoReducido => enModoReducido;
        public int ComposicionReducidaActual => composicionReducidaActual;
        public float TensionActual => tensionActual;
        public Transform ManoPrincipalContacto => manoPrincipalContacto;
        public Transform ManoSecundariaContacto => manoSecundariaContacto;
        public Vector3 PuntoObjetivoPrincipalMundo => puntoObjetivoPrincipalMundo;
        public Vector3 PuntoObjetivoSecundarioMundo => puntoObjetivoSecundarioMundo;
        public float DistanciaContactoPrincipal => distanciaContactoPrincipal;
        public float DistanciaContactoSecundario => distanciaContactoSecundario;
        public double UltimoCosteMs => ultimoCosteMs;

        public bool Pausado
        {
            get => pausadoManual;
            set => pausadoManual = value;
        }

        public bool EstaPausado =>
            pausadoManual
            || Time.timeScale <= 0.0001f
            || (ObtenerMenu() is MenuDePartida m && m.Abierto);

        public bool SuspendidoExternamente => suspensionManual || fuentesSuspension.Count > 0;
        public bool ControlCedidoTemporalmente => fuentesCesionControl.Count > 0;
        public bool ContenidoVisibleDuranteCesion
        {
            get
            {
                if (fuentesCesionControl.Count == 0) return false;
                foreach (bool conservar in fuentesCesionControl.Values)
                    if (!conservar) return false;
                return true;
            }
        }

        /// <summary>Posición real en mundo de la punta del pulgar del brazo indicado.</summary>
        public Vector3 PosicionPulgarMundo(bool derecha)
        {
            AsegurarEsqueleto();
            return derecha
                ? (hManoD ? hManoD.TransformPoint(offsetLocalPulgarD) : RaizEsqueleto.position)
                : (hManoI ? hManoI.TransformPoint(offsetLocalPulgarI) : RaizEsqueleto.position);
        }

        /// <summary>Posición real en mundo de la palma del brazo indicado.</summary>
        public Vector3 PosicionPalmaMundo(bool derecha)
        {
            AsegurarEsqueleto();
            return derecha
                ? (hManoD ? hManoD.TransformPoint(offsetLocalPalmaD) : RaizEsqueleto.position)
                : (hManoI ? hManoI.TransformPoint(offsetLocalPalmaI) : RaizEsqueleto.position);
        }

        /// <summary>
        /// Conecta la herramienta reutilizable a un <see cref="HabitanteEnEscena"/> existente (en Mercado, Almacenes o Regreso).
        /// Resuelve automáticamente su cuerpo articulado y reutiliza cualquier <see cref="CestaRemendada"/> o
        /// <see cref="GestoDelNudo"/> ya montado, sin alterar <c>idPersona</c> ni duplicar recursos.
        /// </summary>
        public static PresentadorCestaSemantica Conectar(
            HabitanteEnEscena habitante,
            CestaRemendada cestaExistente = null,
            GestoDelNudo gestoExistente = null)
        {
            if (!habitante) throw new ArgumentNullException(nameof(habitante));
            return Conectar(habitante.transform, cestaExistente, gestoExistente);
        }

        /// <summary>
        /// Conecta la herramienta reutilizable a cualquier raíz de habitante (wrapper o cuerpo articulado).
        /// Llamarlo varias veces sobre la misma persona devuelve siempre la misma instancia.
        /// </summary>
        public static PresentadorCestaSemantica Conectar(
            Transform raizHabitante,
            CestaRemendada cestaExistente = null,
            GestoDelNudo gestoExistente = null)
        {
            if (!raizHabitante) throw new ArgumentNullException(nameof(raizHabitante));

            Transform cuerpo = ResolverRaizCuerpo(raizHabitante);
            PresentadorCestaSemantica pres = cuerpo.GetComponent<PresentadorCestaSemantica>()
                ?? raizHabitante.GetComponentInChildren<PresentadorCestaSemantica>(true);
            if (!pres)
                pres = cuerpo.gameObject.AddComponent<PresentadorCestaSemantica>();

            pres.Inicializar(cuerpo, cestaExistente, gestoExistente);
            return pres;
        }

        /// <summary>
        /// Opcional: inyecta modelos existentes en escena (como <c>trato_atado_seco</c> o <c>trato_pesca_fresca</c>)
        /// para vestir la cesta sin duplicar recursos. Si no se llama, se usan las mallas compartidas en Grisalla.
        /// </summary>
        public void ConfigurarModelosDeCarga(GameObject modeloAtadoSecado, GameObject modeloPescaDesembarco)
        {
            plantillaAtadoSecado = modeloAtadoSecado;
            plantillaPescaDesembarco = modeloPescaDesembarco;
            if (visualCarga)
            {
                visualCarga.ConfigurarModelos(plantillaAtadoSecado, plantillaPescaDesembarco);
                modelosPendientesAplicar = false;
            }
            else
            {
                modelosPendientesAplicar = plantillaAtadoSecado != null || plantillaPescaDesembarco != null;
            }
        }

        /// <summary>Suspende o reanuda temporalmente el gesto semántico sin perder el estado confirmado.</summary>
        public void SuspenderTemporalmente(bool activa) => suspensionManual = activa;

        /// <summary>Registra o libera una fuente concreta de suspensión externa.</summary>
        public void MarcarSuspension(object fuente, bool activa)
        {
            if (fuente == null) return;
            if (activa) fuentesSuspension.Add(fuente);
            else fuentesSuspension.Remove(fuente);
        }

        /// <summary>
        /// Cede temporalmente el control del cuerpo y del transform de la cesta a un relevo externo (por ejemplo el
        /// traspaso entre dos personas en Regreso) conservando visible la cesta y su carga semántica activa.
        /// Al pasar <paramref name="activo"/> en falso devuelve el control al presentador sin perder el estado confirmado.
        /// </summary>
        public void CederControlTemporal(bool activo, bool conservarContenidoVisible = true, bool inmediato = false) =>
            CederControlTemporal(FuenteCesionPorDefecto, activo, conservarContenidoVisible, inmediato);

        /// <summary>
        /// Variante con <paramref name="fuente"/> explícita para ceder y recuperar el control temporal sin interferencias.
        /// </summary>
        public void CederControlTemporal(object fuente, bool activo, bool conservarContenidoVisible = true, bool inmediato = false)
        {
            object clave = fuente ?? FuenteCesionPorDefecto;
            if (activo)
            {
                fuentesCesionControl[clave] = conservarContenidoVisible;
                AplicarEstadoCesionControl();
            }
            else
            {
                if (!fuentesCesionControl.Remove(clave)) return;
                if (fuentesCesionControl.Count > 0)
                {
                    AplicarEstadoCesionControl();
                    return;
                }
                ReanudarTrasCesionControl(inmediato);
            }
        }

        /// <summary>
        /// En movimiento reducido, permite fijar explícitamente la composición 0 (preparación) o 1 (pleno);
        /// pasa -1 para dejar la selección automática según el instante.
        /// </summary>
        public void FijarComposicionReducida(int composicion)
        {
            composicionReducidaForzada = composicion < 0 ? -1 : Mathf.Clamp(composicion, 0, 1);
            if (composicionReducidaForzada >= 0)
                composicionReducidaActual = composicionReducidaForzada;
            tieneInstantaneaReducida = false;
            if (EstaActiva && !EstaPausado)
                AplicarEstadoActual(dt: 0f);
        }

        // ---- API principal: Ensayar, Retirar ensayo, Confirmar y Restaurar ----

        /// <summary>
        /// Ensaya en memoria una carga y gesto al acercar una hoja o probar una opción.
        /// No altera el guardado; <see cref="RetirarEnsayo"/> devuelve al estado confirmado previo o a la presentación previa.
        /// </summary>
        public bool Ensayar(
            CargaSemanticaCesta carga,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            int ladoCesta = 0,
            Transform objetivoEntrega = null,
            bool inmediato = false) =>
            Ensayar(new EspecificacionCestaSemantica(
                carga,
                gesto,
                ladoCesta,
                objetivoEntrega,
                estadoBaseCesta: null,
                mostrarCercoSuelo: carga == CargaSemanticaCesta.CestaMojadaDesembarco),
                inmediato);

        public bool Ensayar(in EspecificacionCestaSemantica especificacion, bool inmediato = false)
        {
            if (!especificacion.EsValida)
                return false;

            ActivarEspecificacion(especificacion, ModoPresentacionCesta.Ensayo, inmediato);
            return true;
        }

        /// <summary>
        /// Ensaya en memoria a partir de una hoja/dibujo sin persona (<c>"pescado-tendido"</c> o <c>"pez-salto"</c>)
        /// antes de colgar. Devuelve falso ante el pez ambiguo (<c>"pez"</c>), <c>"espina"</c> o dibujos desconocidos.
        /// </summary>
        public bool EnsayarPorDibujo(
            string idDibujo,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            Transform objetivoEntrega = null,
            bool inmediato = false,
            int ladoCesta = 0)
        {
            if (!ReglasSemanticaCesta.TryConstruirDesdeDibujo(
                    idDibujo, gesto, out EspecificacionCestaSemantica esp, ladoCesta, objetivoEntrega))
                return false;

            return Ensayar(esp, inmediato);
        }

        /// <summary>Ensaya en memoria a partir de un <see cref="UsoDeSecado"/> del contrato común.</summary>
        public bool Ensayar(
            UsoDeSecado uso,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            Transform objetivoEntrega = null,
            bool inmediato = false,
            int ladoCesta = 0)
        {
            if (!ReglasSemanticaCesta.TryConstruirDesdeUsoDeSecado(
                    uso, gesto, out EspecificacionCestaSemantica esp, ladoCesta, objetivoEntrega))
                return false;

            return Ensayar(esp, inmediato);
        }

        /// <summary>
        /// Atajo para ensayar a partir de un <c>idPersona</c> (<c>"quien-seca"</c> / <c>"quien-pesca"</c>)
        /// o, si no hay persona todavía, anticipar una hoja (<c>"pescado-tendido"</c> / <c>"pez-salto"</c>).
        /// Devuelve falso y no cambia nada si el dibujo es ambiguo (como <c>"pez"</c>).
        /// </summary>
        public bool EnsayarPorUso(
            string idPersona,
            string idFormaODibujo = null,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            Transform objetivoEntrega = null,
            bool inmediato = false,
            int ladoCesta = 0)
        {
            if (!ReglasSemanticaCesta.TryConstruirEspecificacion(
                    idPersona, idFormaODibujo, gesto, out EspecificacionCestaSemantica esp, ladoCesta, objetivoEntrega))
                return false;

            return Ensayar(esp, inmediato);
        }

        /// <summary>
        /// Retira únicamente el ensayo en curso. Si existía una presentación confirmada previa, la restablece;
        /// en caso contrario devuelve exactamente la presentación previa del habitante.
        /// </summary>
        public void RetirarEnsayo(bool inmediato = false)
        {
            if (modoActual != ModoPresentacionCesta.Ensayo)
                return;

            fijadoParaCaptura = false;
            if (tieneConfirmado)
            {
                ActivarEspecificacion(especificacionConfirmada, ModoPresentacionCesta.Confirmado, inmediato);
                return;
            }

            IniciarRetornoAPrevia(inmediato);
        }

        /// <summary>
        /// Confirma en memoria la presentación elegida (tras colgar la hoja o al reconstruir Almacenes/Regreso).
        /// No escribe en disco ni modifica <see cref="DatosDeProgreso"/>.
        /// </summary>
        public bool Confirmar(
            CargaSemanticaCesta carga,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            int ladoCesta = 0,
            Transform objetivoEntrega = null,
            bool inmediato = false) =>
            Confirmar(new EspecificacionCestaSemantica(
                carga,
                gesto,
                ladoCesta,
                objetivoEntrega,
                estadoBaseCesta: null,
                mostrarCercoSuelo: carga == CargaSemanticaCesta.CestaMojadaDesembarco),
                inmediato);

        public bool Confirmar(in EspecificacionCestaSemantica especificacion, bool inmediato = false)
        {
            if (!especificacion.EsValida)
                return false;

            tieneConfirmado = true;
            especificacionConfirmada = especificacion;
            ActivarEspecificacion(especificacion, ModoPresentacionCesta.Confirmado, inmediato);
            return true;
        }

        /// <summary>Confirma en memoria a partir de un <see cref="UsoDeSecado"/> del contrato común.</summary>
        public bool Confirmar(
            UsoDeSecado uso,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            Transform objetivoEntrega = null,
            bool inmediato = false,
            int ladoCesta = 0)
        {
            if (!ReglasSemanticaCesta.TryConstruirDesdeUsoDeSecado(
                    uso, gesto, out EspecificacionCestaSemantica esp, ladoCesta, objetivoEntrega))
                return false;

            return Confirmar(esp, inmediato);
        }

        /// <summary>
        /// Confirma un uso a partir de <paramref name="idPersona"/> canónico mediante <see cref="LecturaDeSecado.DesdePersona"/>.
        /// Nunca inventa una confirmación desde un dibujo si falta <c>idPersona</c>.
        /// </summary>
        public bool ConfirmarPorUso(
            string idPersona,
            string idFormaODibujo = null,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            Transform objetivoEntrega = null,
            bool inmediato = false,
            int ladoCesta = 0)
        {
            if (!ReglasSemanticaCesta.TryConstruirDesdePersona(
                    idPersona, gesto, out EspecificacionCestaSemantica esp, ladoCesta, objetivoEntrega))
                return false;

            return Confirmar(esp, inmediato);
        }

        /// <summary>
        /// Aplica un <see cref="UsoDeSecado"/> ya resuelto (p. ej. tras comprobar <c>EnVisitaDePrueba</c>):
        /// confirma si corresponde a secado o pesca, o restaura la presentación previa si es <see cref="UsoDeSecado.Ninguno"/>.
        /// </summary>
        public bool AplicarDesdeUso(
            UsoDeSecado uso,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            Transform objetivoEntrega = null,
            bool inmediato = true,
            int ladoCesta = 0)
        {
            CargaSemanticaCesta carga = ReglasSemanticaCesta.DesdeUsoDeSecado(uso);
            if (carga == CargaSemanticaCesta.Ninguna)
            {
                RestaurarPresentacionPrevia(inmediato);
                return false;
            }

            return Confirmar(carga, gesto, ladoCesta, objetivoEntrega, inmediato);
        }

        /// <summary>
        /// Atajo de solo lectura sobre <see cref="LecturaDeSecado.DesdePartida"/> para el signo de secado (<c>mundo-1</c>/<c>seco</c>).
        /// </summary>
        public bool AplicarDesdePartida(
            DatosDeProgreso partida,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            Transform objetivoEntrega = null,
            bool inmediato = true,
            int ladoCesta = 0) =>
            AplicarDesdeUso(LecturaDeSecado.DesdePartida(partida), gesto, objetivoEntrega, inmediato, ladoCesta);

        /// <summary>
        /// Lee <paramref name="progreso"/> sin modificarlo mediante <see cref="LecturaDeSecado.DesdePartida"/> y
        /// <see cref="UsoVigente.Leer"/> y aplica el uso vigente del signo indicado (por defecto <c>"seco"</c>).
        /// Si falta el signo o falta <c>idPersona</c>, restaura la presentación previa sin atribuir elección y devuelve falso.
        /// </summary>
        public bool AplicarDesdeProgreso(
            DatosDeProgreso progreso,
            GestoSemanticoCesta gesto = GestoSemanticoCesta.Cargar,
            string idSigno = ReglasSemanticaCesta.IdSignoSecado,
            Transform objetivoEntrega = null,
            bool inmediato = true,
            int ladoCesta = 0,
            string idMundo = ReglasSemanticaCesta.IdMundoMercado)
        {
            CargaSemanticaCesta carga = ReglasSemanticaCesta.ResolverCargaDesdeProgreso(progreso, idSigno, idMundo);
            if (carga == CargaSemanticaCesta.Ninguna)
            {
                RestaurarPresentacionPrevia(inmediato);
                return false;
            }

            return Confirmar(carga, gesto, ladoCesta, objetivoEntrega, inmediato);
        }

        /// <summary>
        /// Limpia tanto el ensayo como la presentación confirmada y devuelve el habitante a su presentación previa
        /// exacta (cesta, estado base, objetos de mano y gestos espontáneos).
        /// </summary>
        public void RestaurarPresentacionPrevia(bool inmediato = false)
        {
            fijadoParaCaptura = false;
            tieneConfirmado = false;
            especificacionConfirmada = default;
            if (modoActual == ModoPresentacionCesta.Ninguno && !retirandoHaciaPrevia)
            {
                FinalizarRestauracionPrevia();
                return;
            }

            IniciarRetornoAPrevia(inmediato);
        }

        /// <summary>Fija un instante concreto para pruebas o capturas deterministas.</summary>
        public void FijarParaCaptura(
            CargaSemanticaCesta carga,
            GestoSemanticoCesta gesto,
            float tiempoSegundos = 1.15f,
            int ladoCesta = -1,
            Transform objetivoEntrega = null,
            bool mostrarCercoSuelo = true)
        {
            var esp = new EspecificacionCestaSemantica(carga, gesto, ladoCesta, objetivoEntrega, null, mostrarCercoSuelo);
            ActivarEspecificacion(esp, ModoPresentacionCesta.Confirmado, inmediato: true);
            fijadoParaCaptura = true;
            tiempoFijadoCaptura = Mathf.Max(0f, tiempoSegundos);
            tiempoEnPresentacion = tiempoFijadoCaptura;
            pesoTransicion = 1f;
            AplicarEstadoActual(dt: 0f);
        }

        /// <summary>Libera el bloqueo de captura determinista.</summary>
        public void LiberarCaptura() => fijadoParaCaptura = false;

        // ---- Ciclo de vida y actualización ----

        void Awake()
        {
            if (!raizEsqueleto) raizEsqueleto = transform;
        }

        void OnDisable()
        {
            RestaurarHabilitadoGestoNudoPorCesion();
            LiberarSuspensionGestoNudo();
        }

        void LateUpdate()
        {
            if (!EstaActiva && !fijadoParaCaptura) return;
            if (!Application.isPlaying && !fijadoParaCaptura) return;

            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Avanzar(Mathf.Min(Time.deltaTime, 0.1f));
            ultimoCosteMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        }

        /// <summary>
        /// Avanza un paso de tiempo concreto. Respeta la pausa (<see cref="EstaPausado"/>) congelando relojes
        /// y sosteniendo la pose exacta sin deriva ni saltos.
        /// </summary>
        public void Avanzar(float dt)
        {
            if (!EstaActiva && !fijadoParaCaptura) return;
            AsegurarEsqueleto();

            if (fijadoParaCaptura)
            {
                tiempoEnPresentacion = tiempoFijadoCaptura;
                pesoTransicion = 1f;
                AplicarEstadoActual(dt: 0f);
                return;
            }

            if (EstaPausado)
            {
                if (tieneInstantaneaPausa)
                    AplicarInstantaneaPausa();
                return;
            }

            float paso = Mathf.Max(0f, dt);

            if (ControlCedidoTemporalmente)
            {
                // Mientras el control está cedido a un relevo externo, no pisa huesos ni transform de la cesta,
                // pero mantiene visible el contenido y el cerco en suelo bajo la posición actual de la cesta.
                if (ContenidoVisibleDuranteCesion && visualCarga)
                    visualCarga.ActualizarCercoEnSuelo(RaizEsqueleto.position.y);
                return;
            }

            if (SuspendidoExternamente)
            {
                pesoTransicion = Mathf.MoveTowards(pesoTransicion, 0f, paso / DuracionTransicion);
                if (pesoTransicion <= 0.001f)
                {
                    RestaurarEscalaObjetosMano();
                    return;
                }
                AplicarEstadoActual(paso);
                return;
            }

            if (retirandoHaciaPrevia)
            {
                if (OpcionesDelJuego.ReducirMovimiento)
                    pesoTransicion = 0f;
                else
                    pesoTransicion = Mathf.MoveTowards(pesoTransicion, 0f, paso / DuracionTransicion);

                if (pesoTransicion <= 0.001f)
                {
                    FinalizarRestauracionPrevia();
                    return;
                }

                AplicarEstadoActual(paso);
                return;
            }

            tiempoEnPresentacion += paso;
            if (OpcionesDelJuego.ReducirMovimiento)
                pesoTransicion = 1f;
            else
                pesoTransicion = Mathf.MoveTowards(pesoTransicion, 1f, paso / DuracionTransicion);

            AplicarEstadoActual(paso);
        }

        // ---- Inicialización e instantánea previa ----

        void Inicializar(Transform cuerpo, CestaRemendada cestaExterna, GestoDelNudo gestoExterno)
        {
            raizEsqueleto = cuerpo ? cuerpo : transform;
            AsegurarEsqueleto();

            if (!gestoNudo)
                gestoNudo = gestoExterno ? gestoExterno : raizEsqueleto.GetComponent<GestoDelNudo>();
            if (!cesta)
                cesta = cestaExterna ? cestaExterna : (gestoNudo && gestoNudo.Cesta ? gestoNudo.Cesta : raizEsqueleto.GetComponentInChildren<CestaRemendada>(true));

            if (!instantaneaGuardada)
            {
                instantaneaGuardada = true;
                teniaCestaPrevia = cesta != null;
                cestaActivaPrevia = cesta != null && cesta.gameObject.activeSelf;
                estadoCestaPrevio = cesta != null ? cesta.Estado : EstadoCestaRemendada.Vacia;
                posCestaPrevia = cesta != null ? cesta.transform.localPosition : Vector3.zero;
                rotCestaPrevia = cesta != null ? cesta.transform.localRotation : Quaternion.identity;
                escalaObjetoDPrevia = hObjetoD ? hObjetoD.localScale : Vector3.one;
                escalaObjetoIPrevia = hObjetoI ? hObjetoI.localScale : Vector3.one;
                ladoPrevio = gestoNudo ? gestoNudo.LadoCesta : -1;
                ladoActual = ladoPrevio;
            }

            if (cesta)
            {
                visualCarga = CargaVisualCesta.AsegurarEn(cesta);
                if (modelosPendientesAplicar)
                {
                    visualCarga.ConfigurarModelos(plantillaAtadoSecado, plantillaPescaDesembarco);
                    modelosPendientesAplicar = false;
                }
            }
        }

        void AsegurarCestaDisponible()
        {
            if (!cesta)
            {
                cesta = CestaRemendada.Crear(RaizEsqueleto, EstadoCestaRemendada.Vacia);
                cesta.name = "CestaRemendada";
            }
            if (!visualCarga)
                visualCarga = CargaVisualCesta.AsegurarEn(cesta);
            if (modelosPendientesAplicar)
            {
                visualCarga.ConfigurarModelos(plantillaAtadoSecado, plantillaPescaDesembarco);
                modelosPendientesAplicar = false;
            }
        }

        void ActivarEspecificacion(in EspecificacionCestaSemantica esp, ModoPresentacionCesta nuevoModo, bool inmediato)
        {
            if (!instantaneaGuardada)
                Inicializar(raizEsqueleto ? raizEsqueleto : transform, cesta, gestoNudo);

            AsegurarEsqueleto();
            AsegurarCestaDisponible();

            bool cambioReal = modoActual != nuevoModo || !especificacionActiva.Equals(esp) || retirandoHaciaPrevia;
            modoActual = nuevoModo;
            especificacionActiva = esp;
            retirandoHaciaPrevia = false;

            if (esp.LadoCesta != 0)
                ladoActual = esp.LadoCesta;
            else if (ladoActual == 0)
                ladoActual = ladoPrevio != 0 ? ladoPrevio : -1;

            // Suspende GestoDelNudo espontáneo mientras la presentación semántica dirige la cesta y las manos.
            if (gestoNudo && !suspendiendoGestoNudo)
            {
                gestoNudo.MarcarAccionDeManos(this, true);
                suspendiendoGestoNudo = true;
            }

            if (!cesta.gameObject.activeSelf)
                cesta.gameObject.SetActive(true);

            cesta.AplicarEstadoSinNotificar(esp.EstadoBaseCesta ?? estadoCestaPrevio);

            visualCarga.AplicarCarga(esp.Carga, esp.MostrarCercoSuelo);

            if (cambioReal)
            {
                tiempoEnPresentacion = 0f;
                tieneInstantaneaReducida = false;
            }

            if (inmediato || OpcionesDelJuego.ReducirMovimiento)
                pesoTransicion = 1f;
            else if (pesoTransicion < 0.01f)
                pesoTransicion = 0.02f;

            if (ControlCedidoTemporalmente)
            {
                AplicarEstadoCesionControl();
                return;
            }

            AplicarEstadoActual(dt: 0f);
        }

        void AplicarEstadoCesionControl()
        {
            if (gestoNudo)
            {
                if (!suspendiendoGestoNudo)
                {
                    gestoNudo.MarcarAccionDeManos(this, true);
                    suspendiendoGestoNudo = true;
                }
                if (!gestoNudoDesactivadoPorCesion)
                {
                    gestoNudoHabilitadoAntesDeCesion = gestoNudo.enabled;
                    gestoNudo.enabled = false;
                    gestoNudoDesactivadoPorCesion = true;
                }
            }

            bool conservar = ContenidoVisibleDuranteCesion;
            if (cesta)
            {
                if (conservar && modoActual != ModoPresentacionCesta.Ninguno)
                {
                    cesta.gameObject.SetActive(true);
                    if (visualCarga)
                        visualCarga.AplicarCarga(especificacionActiva.Carga, especificacionActiva.MostrarCercoSuelo);
                }
                else if (!conservar)
                {
                    cesta.gameObject.SetActive(false);
                }
            }

            if (conservar && modoActual != ModoPresentacionCesta.Ninguno)
            {
                if (hObjetoD) hObjetoD.localScale = Vector3.one * 0.001f;
                if (hObjetoI) hObjetoI.localScale = Vector3.one * 0.001f;
            }
            else if (!conservar)
            {
                RestaurarEscalaObjetosMano();
            }

            tieneInstantaneaReducida = false;
            tieneInstantaneaPausa = false;
        }

        void ReanudarTrasCesionControl(bool inmediato)
        {
            RestaurarHabilitadoGestoNudoPorCesion();
            tieneInstantaneaReducida = false;
            tieneInstantaneaPausa = false;
            frameBaseCapturado = -1;

            if (modoActual == ModoPresentacionCesta.Ninguno)
            {
                if (!retirandoHaciaPrevia)
                    FinalizarRestauracionPrevia();
                return;
            }

            if (cesta)
            {
                cesta.gameObject.SetActive(true);
                if (visualCarga)
                    visualCarga.AplicarCarga(especificacionActiva.Carga, especificacionActiva.MostrarCercoSuelo);
            }

            if (inmediato || OpcionesDelJuego.ReducirMovimiento)
                pesoTransicion = 1f;

            if (!EstaPausado)
                AplicarEstadoActual(dt: 0f);
        }

        void RestaurarHabilitadoGestoNudoPorCesion()
        {
            if (!gestoNudoDesactivadoPorCesion) return;
            gestoNudoDesactivadoPorCesion = false;
            if (gestoNudo)
                gestoNudo.enabled = gestoNudoHabilitadoAntesDeCesion;
        }

        void IniciarRetornoAPrevia(bool inmediato)
        {
            modoActual = ModoPresentacionCesta.Ninguno;
            especificacionActiva = default;
            if (inmediato || OpcionesDelJuego.ReducirMovimiento || pesoTransicion <= 0.02f)
            {
                FinalizarRestauracionPrevia();
                return;
            }

            retirandoHaciaPrevia = true;
        }

        void FinalizarRestauracionPrevia()
        {
            fuentesCesionControl.Clear();
            RestaurarHabilitadoGestoNudoPorCesion();
            modoActual = ModoPresentacionCesta.Ninguno;
            especificacionActiva = default;
            retirandoHaciaPrevia = false;
            pesoTransicion = 0f;
            tiempoEnPresentacion = 0f;
            tensionActual = 0f;
            tieneInstantaneaPausa = false;
            tieneInstantaneaReducida = false;
            frameBaseCapturado = -1;
            manoPrincipalContacto = null;
            manoSecundariaContacto = null;
            distanciaContactoPrincipal = float.PositiveInfinity;
            distanciaContactoSecundario = float.PositiveInfinity;

            if (visualCarga)
                visualCarga.AplicarCarga(CargaSemanticaCesta.Ninguna, mostrarCerco: false);

            if (cesta)
            {
                cesta.AplicarTiron(0f);
                cesta.AplicarEstadoSinNotificar(estadoCestaPrevio);
                if (teniaCestaPrevia)
                {
                    cesta.transform.localPosition = posCestaPrevia;
                    cesta.transform.localRotation = rotCestaPrevia;
                    cesta.gameObject.SetActive(cestaActivaPrevia);
                }
                else
                {
                    cesta.gameObject.SetActive(false);
                }
            }

            ladoActual = ladoPrevio;
            RestaurarEscalaObjetosMano();
            LiberarSuspensionGestoNudo();
        }

        void LiberarSuspensionGestoNudo()
        {
            if (!suspendiendoGestoNudo) return;
            suspendiendoGestoNudo = false;
            if (gestoNudo)
                gestoNudo.MarcarAccionDeManos(this, false);
        }

        void RestaurarEscalaObjetosMano()
        {
            if (hObjetoD) hObjetoD.localScale = escalaObjetoDPrevia;
            if (hObjetoI) hObjetoI.localScale = escalaObjetoIPrevia;
        }

        // ---- Evaluación de postura e IK reutilizando el esquema de GestoDelNudo ----

        void AplicarEstadoActual(float dt)
        {
            if (!cesta) return;
            AsegurarEsqueleto();

            float peso = Mathf.Clamp01(pesoTransicion);
            if (peso <= 0.0001f) return;

            Transform raiz = RaizEsqueleto;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            enModoReducido = reducir;

            GestoSemanticoCesta gesto = especificacionActiva.Gesto;
            CargaSemanticaCesta carga = especificacionActiva.Carga;
            if (gesto == GestoSemanticoCesta.Ninguno && carga != CargaSemanticaCesta.Ninguna)
                gesto = GestoSemanticoCesta.Cargar;

            // Captura o restaura la pose base del fotograma para evitar acumular rotaciones si se llama varias veces en un mismo fotograma.
            AsegurarBaseDeFotograma();

            // Determina composición fija (0 ó 1) en movimiento reducido o fase viva en movimiento normal.
            if (reducir)
            {
                if (composicionReducidaForzada >= 0)
                    composicionReducidaActual = composicionReducidaForzada;
                else
                    composicionReducidaActual = (modoActual == ModoPresentacionCesta.Confirmado || tiempoEnPresentacion >= DuracionCambioComposicionReducida) ? 1 : 0;

                // Si la misma composición fija ya fue capturada, se aplica intacta sin deriva de mirada base.
                if (tieneInstantaneaReducida
                    && peso >= 0.999f
                    && claveCargaReducida == carga
                    && claveGestoReducida == gesto
                    && claveCompReducida == composicionReducidaActual
                    && claveLadoReducida == ladoActual
                    && claveObjetivoReducida == especificacionActiva.ObjetivoEntrega)
                {
                    AplicarInstantaneaReducida();
                    GuardarInstantaneaPausa();
                    return;
                }
            }
            else
            {
                composicionReducidaActual = 1;
                tieneInstantaneaReducida = false;
            }

            PerfilPosturaCesta perfil = ReglasSemanticaCesta.EvaluarPerfilPostura(
                carga, gesto, reducir ? composicionReducidaActual : 1);

            // Despeja herramientas propias de la mano solo mientras el gesto semántico está activo.
            if (hObjetoD) hObjetoD.localScale = Vector3.Lerp(escalaObjetoDPrevia, Vector3.one * 0.001f, peso);
            if (hObjetoI) hObjetoI.localScale = Vector3.Lerp(escalaObjetoIPrevia, Vector3.one * 0.001f, peso);

            // Tensión en el nudo cuando se muestra el remiendo.
            float tension = 0f;
            if (gesto == GestoSemanticoCesta.MostrarRemiendo)
            {
                if (reducir)
                    tension = composicionReducidaActual == 1 ? 0.35f : 0f;
                else
                {
                    float ciclo = Mathf.Repeat(tiempoEnPresentacion, 2.4f);
                    tension = PulsoSuave(ciclo, 0.72f, 1.06f) * 0.85f + PulsoSuave(ciclo, 1.24f, 1.62f);
                    tension = Mathf.Clamp01(tension);
                }
            }
            else if (gesto == GestoSemanticoCesta.Cargar && carga == CargaSemanticaCesta.AtadoDeSecado && !reducir)
            {
                tension = 0.25f * (0.5f + 0.5f * Mathf.Sin(tiempoEnPresentacion * 2.1f));
            }
            tensionActual = tension;
            cesta.AplicarTiron(tension);

            float pulsoVivo = reducir ? 0f : Mathf.Sin(tiempoEnPresentacion * 1.65f);
            float signoLado = ladoActual >= 0 ? 1f : -1f;
            bool cestaEnIzquierda = signoLado < 0f;

            // 1. Torso y cabeza: lectura inmediata de atado alto/ceñido frente a cesta mojada en contrapeso o entrega.
            AplicarTorsoYCabeza(raiz, gesto, carga, perfil, signoLado, peso, pulsoVivo, tension);

            // 2. Posición y rotación de la cesta (acotada al alcance real de los hombros de este esqueleto).
            PosicionarCestaSemantica(raiz, gesto, carga, perfil, signoLado, peso, pulsoVivo, tension);

            // 3. Cerco húmedo pegado al suelo bajo la cesta del desembarco.
            if (visualCarga)
                visualCarga.ActualizarCercoEnSuelo(raiz.position.y);

            // 4. Brazos y manos con IK analítico de dos huesos (contacto medible < 4 cm).
            AplicarBrazosSemantica(raiz, gesto, carga, perfil, cestaEnIzquierda, signoLado, peso, pulsoVivo);

            if (reducir && peso >= 0.999f)
                GuardarInstantaneaReducida(carga, gesto, composicionReducidaActual, ladoActual, especificacionActiva.ObjetivoEntrega);

            GuardarInstantaneaPausa();
        }

        void AsegurarBaseDeFotograma()
        {
            int frame = Time.frameCount;
            if (frameBaseCapturado == frame && rotBaseFrame.Count > 0)
            {
                if (hCadera) hCadera.localPosition = posCaderaBaseFrame;
                foreach (KeyValuePair<Transform, Quaternion> kv in rotBaseFrame)
                    if (kv.Key) kv.Key.localRotation = kv.Value;
                return;
            }

            frameBaseCapturado = frame;
            rotBaseFrame.Clear();
            foreach (Transform t in TodosLosHuesosTocados())
                if (t) rotBaseFrame[t] = t.localRotation;
            if (hCadera) posCaderaBaseFrame = hCadera.localPosition;
        }

        void AplicarTorsoYCabeza(
            Transform raiz,
            GestoSemanticoCesta gesto,
            CargaSemanticaCesta carga,
            in PerfilPosturaCesta perfil,
            float signoLado,
            float peso,
            float pulsoVivo,
            float tension)
        {
            float yawEntrega = CalcularYawHaciaObjetivo(raiz, especificacionActiva.ObjetivoEntrega, maxGrados: 42f);

            // Construye una pose natural y legible sobre EsqueletoPersonaje (neutralizando inclinaciones extremas
            // de oficios previos) y mezcla suavemente por peso solo en tren superior.
            bool esMojada = carga == CargaSemanticaCesta.CestaMojadaDesembarco;
            bool esSecado = carga == CargaSemanticaCesta.AtadoDeSecado;
            bool esPescaCargando = esMojada && gesto == GestoSemanticoCesta.Cargar;
            float despX = esPescaCargando
                ? -signoLado * 0.055f
                : (gesto == GestoSemanticoCesta.Pasar ? 0f : signoLado * 0.012f);
            float despY = esPescaCargando
                ? -0.118f
                : (esSecado ? -0.090f : -0.075f);
            float despZ = gesto == GestoSemanticoCesta.Pasar
                ? 0.068f
                : (esPescaCargando ? 0.042f : 0.048f);

            // En Unity (+X derecha, +Y arriba, +Z frente): rotar +Z inclina la parte superior hacia -X (izquierda).
            // Por tanto -signoLado inclina hacia el lado de la cesta y +signoLado hace contrapeso al lado opuesto.
            float rollTorso = -signoLado * perfil.ContrapesoTorsoGrados;
            float pitchTorso = perfil.InclinacionFrontalTorsoGrados + pulsoVivo * 1.1f;
            float yawTorso = gesto == GestoSemanticoCesta.Pasar
                ? yawEntrega * 0.55f
                : (gesto == GestoSemanticoCesta.MostrarRemiendo
                    ? signoLado * 10f
                    : (esMojada ? -signoLado * 10f : signoLado * 6f));

            // Cuello y cabeza recogidos con naturalidad: el torso ya acompaña hacia delante (~20-24°),
            // evitando estirar el cuello hacia fuera o ladearlo en exceso en QuienSeca.
            Vector3 cuelloEuler;
            Vector3 cabezaEuler;
            if (gesto == GestoSemanticoCesta.Pasar)
            {
                cuelloEuler = new Vector3(-2f, yawEntrega * 0.22f, 0f);
                cabezaEuler = new Vector3(4f, yawEntrega * 0.30f, 0f);
            }
            else if (gesto == GestoSemanticoCesta.MostrarRemiendo)
            {
                cuelloEuler = new Vector3(-1f + tension * 1.2f, signoLado * 6f, -rollTorso * 0.40f);
                cabezaEuler = new Vector3(8f + tension * 2.0f, signoLado * 10f, -signoLado * 3f);
            }
            else if (esSecado)
            {
                // Cuello centrado y compacto (sin estirar hacia fuera ni sumar inclinación lateral),
                // barbilla suavemente recogida mirando hacia el atado alto.
                cuelloEuler = new Vector3(3f + pulsoVivo * 0.5f, signoLado * 7f, -rollTorso * 0.35f);
                cabezaEuler = new Vector3(10f + pulsoVivo * 0.8f, signoLado * 12f, -signoLado * 3f);
            }
            else if (esMojada)
            {
                // Cuerpo vencido por el peso mojado; cuello compacto y cabeza nivelada mirando el camino.
                float yawMira = especificacionActiva.ObjetivoEntrega ? yawEntrega : -signoLado * 9f;
                cuelloEuler = new Vector3(-5f + pulsoVivo * 0.5f, yawMira * 0.40f, -rollTorso * 0.48f);
                cabezaEuler = new Vector3(-2f + pulsoVivo * 0.7f, yawMira * 0.55f, -rollTorso * 0.42f);
            }
            else
            {
                cuelloEuler = new Vector3(-1f, signoLado * 3f, 0f);
                cabezaEuler = new Vector3(4f, signoLado * 5f, 0f);
            }

            // Hombros con caída orgánica (en pose A: HombroI +Z cae y +Y adelanta; HombroD -Z cae y -Y adelanta).
            // En pesca el hombro cargado cae vencido bajo el peso mojado; en secado ambos redondean hacia delante sin caja rígida.
            Vector3 hombroI;
            Vector3 hombroD;
            if (esPescaCargando)
            {
                if (signoLado < 0f)
                {
                    hombroI = new Vector3(12f, 12f, 28f);   // hombro izq vencido hacia abajo-delante por la cesta mojada
                    hombroD = new Vector3(2f, -4f, -8f);    // hombro der caído natural en contrapeso
                }
                else
                {
                    hombroD = new Vector3(12f, -12f, -28f);
                    hombroI = new Vector3(2f, 4f, 8f);
                }
            }
            else if (esSecado && gesto == GestoSemanticoCesta.Cargar)
            {
                hombroI = new Vector3(6f, 10f, 8f);
                hombroD = new Vector3(6f, -10f, -8f);
            }
            else
            {
                hombroI = new Vector3(4f, 8f, 6f);
                hombroD = new Vector3(4f, -8f, -6f);
            }

            // En pesca la cadera entra levemente bajo el peso mientras columna y pecho se vencen en curva de contrapeso.
            Vector3 caderaEuler = esPescaCargando
                ? new Vector3(pitchTorso * 0.24f, yawTorso * 0.20f, -rollTorso * 0.16f)
                : new Vector3(pitchTorso * 0.24f, yawTorso * 0.25f, rollTorso * 0.28f);
            Vector3 columnaEuler = esPescaCargando
                ? new Vector3(pitchTorso * 0.50f, yawTorso * 0.45f, rollTorso * 0.70f)
                : new Vector3(pitchTorso * 0.48f, yawTorso * 0.45f, rollTorso * 0.42f);
            Vector3 pechoEuler = esPescaCargando
                ? new Vector3(pitchTorso * 0.48f, yawTorso * 0.50f, rollTorso * 0.62f)
                : new Vector3(pitchTorso * 0.46f, yawTorso * 0.50f, rollTorso * 0.36f);

            var poseSemantica = new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(despX, despY, despZ),
                Cadera = caderaEuler,
                Columna = columnaEuler,
                Pecho = pechoEuler,
                Cuello = cuelloEuler,
                Cabeza = cabezaEuler,
                HombroD = hombroD,
                HombroI = hombroI,
            };

            // Salva tren inferior/accesorios del fotograma base y evalúa solo el tren superior desde ReposoLocal.
            Transform[] trenSuperior = { hCadera, hColumna, hPecho, hCuello, hCabeza, hHombroD, hHombroI };
            Transform[] piernasYExtras =
            {
                esqueleto.ObtenerTransform("Muslo.D"), esqueleto.ObtenerTransform("Pierna.D"), esqueleto.ObtenerTransform("Pie.D"),
                esqueleto.ObtenerTransform("Muslo.I"), esqueleto.ObtenerTransform("Pierna.I"), esqueleto.ObtenerTransform("Pie.I"),
                esqueleto.ObtenerTransform("Pelo"), esqueleto.ObtenerTransform("Faldilla"),
                hBrazoD, hAntebrazoD, hManoD, hBrazoI, hAntebrazoI, hManoI,
            };

            rotSemanticaTemp.Clear();
            foreach (Transform t in piernasYExtras)
                if (t) rotSemanticaTemp[t] = t.localRotation;

            esqueleto.Aplicar(poseSemantica, Vector3.zero, Vector3.zero);
            Vector3 posCaderaSem = hCadera ? hCadera.localPosition : Vector3.zero;

            // Mezcla por peso el tren superior respecto a la pose base del fotograma.
            if (hCadera)
                hCadera.localPosition = Vector3.Lerp(posCaderaBaseFrame, posCaderaSem, peso);

            foreach (Transform t in trenSuperior)
            {
                if (!t) continue;
                Quaternion objetivo = t.localRotation;
                if (rotBaseFrame.TryGetValue(t, out Quaternion baseLoc))
                    t.localRotation = Quaternion.Slerp(baseLoc, objetivo, peso);
            }

            // Restaura piernas, faldilla, pelo y brazos base (los brazos se resuelven a continuación con IK).
            foreach (KeyValuePair<Transform, Quaternion> kv in rotSemanticaTemp)
                if (kv.Key) kv.Key.localRotation = kv.Value;
        }

        void PosicionarCestaSemantica(
            Transform raiz,
            GestoSemanticoCesta gesto,
            CargaSemanticaCesta carga,
            in PerfilPosturaCesta perfil,
            float signoLado,
            float peso,
            float pulsoVivo,
            float tension)
        {
            bool enIzquierda = signoLado < 0f;
            float zAdelantoTorso = 0f;
            if (hColumna) zAdelantoTorso = Mathf.Max(0f, raiz.InverseTransformPoint(hColumna.position).z);
            if (hPecho) zAdelantoTorso = Mathf.Max(zAdelantoTorso, raiz.InverseTransformPoint(hPecho.position).z * 0.78f);
            zAdelantoTorso = Mathf.Clamp(zAdelantoTorso, 0f, 0.14f);

            Vector3 caderaLocalCesta = cesta.PuntoCaderaLocal;
            Vector3 posObjetivoLocal;
            Quaternion rotObjetivoLocal;

            if (gesto == GestoSemanticoCesta.Pasar)
            {
                float yawEntrega = CalcularYawHaciaObjetivo(raiz, especificacionActiva.ObjetivoEntrega, maxGrados: 42f);
                Quaternion qYaw = Quaternion.Euler(0f, yawEntrega, 0f);
                float avance = perfil.AvanceFrontal + pulsoVivo * 0.015f;
                float yBase = Mathf.Clamp(alturaCaderaLocal - caderaLocalCesta.y + perfil.AlturaRelativaCadera, 0.34f, alturaCaderaLocal + 0.24f);
                Vector3 frenteRotado = qYaw * new Vector3(0f, 0f, avance + zAdelantoTorso * 0.6f);
                posObjetivoLocal = new Vector3(frenteRotado.x, yBase, frenteRotado.z);
                rotObjetivoLocal = qYaw * Quaternion.Euler(perfil.InclinacionVolcadoGrados, 0f, 0f);
            }
            else
            {
                float radioCadera = enIzquierda ? radioCaderaIzq : radioCaderaDer;
                bool colgandoPesca = carga == CargaSemanticaCesta.CestaMojadaDesembarco && gesto == GestoSemanticoCesta.Cargar;
                float factorAnchoCesta = colgandoPesca ? 0.62f : 0.92f;
                float xCentro = signoLado * (radioCadera + perfil.SeparacionLateralExtra + Mathf.Abs(caderaLocalCesta.x) * factorAnchoCesta);
                float yCentro = Mathf.Max(0.22f, alturaCaderaLocal - caderaLocalCesta.y + perfil.AlturaRelativaCadera + pulsoVivo * 0.008f);
                float zCentro = perfil.AvanceFrontal + zAdelantoTorso + (enIzquierda ? 0f : 0.025f);
                posObjetivoLocal = new Vector3(xCentro, yCentro, zCentro);

                // Volcado en Z hacia el exterior de la cadera (-signoLado * volcado en Unity):
                // En cadera izquierda (-1): +Z vuelca la parte superior hacia -X (exterior).
                // En cadera derecha (+1): girada +86° en Y para exponer el nudo; -Z vuelca hacia +X (exterior).
                if (enIzquierda)
                {
                    float pitch = carga == CargaSemanticaCesta.CestaMojadaDesembarco ? 9f : -4f + tension * 2.5f;
                    float yaw = gesto == GestoSemanticoCesta.MostrarRemiendo ? 6f - tension * 3f : (carga == CargaSemanticaCesta.CestaMojadaDesembarco ? -6f : 8f);
                    float roll = perfil.InclinacionVolcadoGrados - tension * 3.5f;
                    rotObjetivoLocal = Quaternion.Euler(pitch, yaw, roll);
                }
                else
                {
                    float pitch = carga == CargaSemanticaCesta.CestaMojadaDesembarco ? 9f : -4f + tension * 2.5f;
                    float yaw = gesto == GestoSemanticoCesta.MostrarRemiendo ? 86f + tension * 3f : (carga == CargaSemanticaCesta.CestaMojadaDesembarco ? 92f : 78f);
                    float roll = -perfil.InclinacionVolcadoGrados + tension * 3.5f;
                    rotObjetivoLocal = Quaternion.Euler(pitch, yaw, roll);
                }
            }

            // Acota la posición objetivo dentro del alcance real de los hombros implicados (garantiza contacto < 4 cm).
            posObjetivoLocal = AcotarPosicionAlAlcance(raiz, gesto, carga, perfil, enIzquierda, posObjetivoLocal, rotObjetivoLocal);

            // Posición de partida suave durante la entrada/salida.
            Vector3 posBaseLocal = teniaCestaPrevia
                ? posCestaPrevia
                : new Vector3(signoLado * (radioCaderaIzq + 0.16f), Mathf.Max(0.18f, alturaCaderaLocal - 0.30f), 0.06f);
            Quaternion rotBaseLocal = teniaCestaPrevia
                ? rotCestaPrevia
                : (enIzquierda ? Quaternion.Euler(2f, 2f, 3f) : Quaternion.Euler(2f, 84f, -2f));

            Vector3 posFinal = Vector3.Lerp(posBaseLocal, posObjetivoLocal, peso);
            Quaternion rotFinal = Quaternion.Slerp(rotBaseLocal, rotObjetivoLocal, peso);
            cesta.transform.SetPositionAndRotation(raiz.TransformPoint(posFinal), raiz.rotation * rotFinal);
        }

        Vector3 AcotarPosicionAlAlcance(
            Transform raiz,
            GestoSemanticoCesta gesto,
            CargaSemanticaCesta carga,
            in PerfilPosturaCesta perfil,
            bool enIzquierda,
            Vector3 posLocal,
            Quaternion rotLocal)
        {
            Transform brazoS = enIzquierda ? hBrazoI : hBrazoD;
            Transform brazoP = enIzquierda ? hBrazoD : hBrazoI;
            float largoS = enIzquierda ? largoBrazoI : largoBrazoD;
            float largoP = enIzquierda ? largoBrazoD : largoBrazoI;
            float sepPalmaS = enIzquierda ? sepMunecaPalmaI : sepMunecaPalmaD;
            float sepPulgarP = enIzquierda ? sepMunecaPulgarD : sepMunecaPulgarI;

            bool agarreAsaAlta = gesto == GestoSemanticoCesta.Cargar && carga == CargaSemanticaCesta.CestaMojadaDesembarco;
            Vector3 anclaSLocal = gesto == GestoSemanticoCesta.Pasar
                ? CargaVisualCesta.PuntoBordeExteriorLocal
                : (agarreAsaAlta
                    ? CargaVisualCesta.PuntoAsaAltaLocal
                    : (enIzquierda ? cesta.PuntoAsaLocal : new Vector3(0.015f, cesta.PuntoAsaLocal.y, 0.185f)));

            Vector3 anclaPLocal = gesto switch
            {
                GestoSemanticoCesta.MostrarRemiendo => cesta.PuntoNudoLocal,
                GestoSemanticoCesta.Pasar => CargaVisualCesta.PuntoBordeInteriorLocal,
                _ => CargaVisualCesta.PuntoAtadoLocal,
            };

            if (gesto == GestoSemanticoCesta.Pasar)
            {
                // En Pasar, Brazo.I sujeta borde exterior (-X) y Brazo.D sujeta borde interior (+X).
                brazoS = hBrazoI;
                brazoP = hBrazoD;
                largoS = largoBrazoI;
                largoP = largoBrazoD;
                sepPalmaS = sepMunecaPalmaI;
                sepPulgarP = sepMunecaPalmaD;
            }

            Vector3 p = posLocal;
            for (int it = 0; it < 6; it++)
            {
                if (brazoS)
                {
                    Vector3 hombroS = raiz.InverseTransformPoint(brazoS.position);
                    Vector3 objS = p + rotLocal * anclaSLocal;
                    float maxS = Mathf.Max(0.34f, largoS + sepPalmaS * 0.65f) * 0.90f;
                    Vector3 dS = objS - hombroS;
                    if (dS.magnitude > maxS)
                        p += (hombroS + dS.normalized * maxS - objS) * 0.90f;
                }

                if (perfil.ManoOpuestaEnContacto && brazoP)
                {
                    Vector3 hombroP = raiz.InverseTransformPoint(brazoP.position);
                    Vector3 objP = p + rotLocal * anclaPLocal;
                    float maxP = Mathf.Max(0.34f, largoP + sepPulgarP * 0.72f) * 0.87f;
                    Vector3 dP = objP - hombroP;
                    if (dP.magnitude > maxP)
                        p += (hombroP + dP.normalized * maxP - objP) * 0.94f;
                }
            }

            p.y = Mathf.Max(0.16f, p.y);
            return p;
        }

        void AplicarBrazosSemantica(
            Transform raiz,
            GestoSemanticoCesta gesto,
            CargaSemanticaCesta carga,
            in PerfilPosturaCesta perfil,
            bool cestaEnIzquierda,
            float signoLado,
            float peso,
            float pulsoVivo)
        {
            manoPrincipalContacto = null;
            manoSecundariaContacto = null;
            distanciaContactoPrincipal = float.PositiveInfinity;
            distanciaContactoSecundario = float.PositiveInfinity;

            if (gesto == GestoSemanticoCesta.Pasar)
            {
                // Ambas manos toman los dos bordes de la cesta hacia delante.
                Vector3 objIzq = visualCarga ? visualCarga.PuntoBordeExteriorMundo : cesta.PuntoAsaMundo;
                Vector3 objDer = visualCarga ? visualCarga.PuntoBordeInteriorMundo : cesta.PuntoAsaOpuestoMundo;
                Vector3 poloI = raiz.TransformPoint(new Vector3(-0.56f, alturaCaderaLocal + 0.02f, -0.20f));
                Vector3 poloD = raiz.TransformPoint(new Vector3(0.56f, alturaCaderaLocal + 0.02f, -0.20f));

                if (hBrazoI && hAntebrazoI && hManoI)
                {
                    ResolverIkConOffset(hBrazoI, hAntebrazoI, hManoI, offsetLocalPalmaI, objIzq, poloI, peso,
                        iteraciones: 6, orientarPulgar: false, Vector3.zero, Vector3.zero, raiz, signoLado: -1f);
                    manoPrincipalContacto = hManoI;
                    puntoObjetivoPrincipalMundo = objIzq;
                    distanciaContactoPrincipal = Vector3.Distance(hManoI.TransformPoint(offsetLocalPalmaI), objIzq);
                }
                if (hBrazoD && hAntebrazoD && hManoD)
                {
                    ResolverIkConOffset(hBrazoD, hAntebrazoD, hManoD, offsetLocalPalmaD, objDer, poloD, peso,
                        iteraciones: 6, orientarPulgar: false, Vector3.zero, Vector3.zero, raiz, signoLado: 1f);
                    manoSecundariaContacto = hManoD;
                    puntoObjetivoSecundarioMundo = objDer;
                    distanciaContactoSecundario = Vector3.Distance(hManoD.TransformPoint(offsetLocalPalmaD), objDer);
                }
                return;
            }

            // En Cargar y MostrarRemiendo: brazo sostenedor en el costado de la cesta y brazo opuesto según uso/gesto.
            Transform brazoS = cestaEnIzquierda ? hBrazoI : hBrazoD;
            Transform antS = cestaEnIzquierda ? hAntebrazoI : hAntebrazoD;
            Transform manoS = cestaEnIzquierda ? hManoI : hManoD;
            Vector3 offsetPalmaS = cestaEnIzquierda ? offsetLocalPalmaI : offsetLocalPalmaD;

            Transform brazoP = cestaEnIzquierda ? hBrazoD : hBrazoI;
            Transform antP = cestaEnIzquierda ? hAntebrazoD : hAntebrazoI;
            Transform manoP = cestaEnIzquierda ? hManoD : hManoI;
            Vector3 offsetPulgarP = cestaEnIzquierda ? offsetLocalPulgarD : offsetLocalPulgarI;
            Vector3 ejePulgarP = cestaEnIzquierda ? ejePulgarLocalD : ejePulgarLocalI;
            Vector3 ejeDedosP = cestaEnIzquierda ? ejeDedosLocalD : ejeDedosLocalI;

            // Brazo sostenedor: en cesta mojada cuelga a plomo de la cima del asa con dedos rodeándola; en el resto abraza el asa/borde.
            bool agarreAsaAlta = gesto == GestoSemanticoCesta.Cargar && carga == CargaSemanticaCesta.CestaMojadaDesembarco;
            if (brazoS && antS && manoS)
            {
                Vector3 objPalma = agarreAsaAlta && visualCarga
                    ? visualCarga.PuntoAsaAltaMundo
                    : (cestaEnIzquierda ? cesta.PuntoAsaMundo : cesta.PuntoAsaOpuestoMundo);
                Vector3 poloS = raiz.TransformPoint(new Vector3(
                    signoLado * (agarreAsaAlta ? 0.34f : 0.52f),
                    alturaCaderaLocal + (agarreAsaAlta ? 0.16f : 0.04f),
                    agarreAsaAlta ? -0.44f : -0.38f));
                Vector3 ejePulgarS = cestaEnIzquierda ? ejePulgarLocalI : ejePulgarLocalD;
                Vector3 ejeDedosS = cestaEnIzquierda ? ejeDedosLocalI : ejeDedosLocalD;
                if (agarreAsaAlta)
                {
                    ResolverIkAgarreAsa(brazoS, antS, manoS, offsetPalmaS, objPalma, poloS, peso,
                        iteraciones: 8, ejePulgarS, ejeDedosS, raiz, signoLado);
                }
                else
                {
                    // Abraza el costado/frente de la cesta recogiendo los dedos hacia dentro sin sobresalir hacia fuera.
                    Vector3 dedosAbrazo = raiz.TransformDirection(new Vector3(-signoLado * 0.42f, -0.45f, 0.78f)).normalized;
                    Vector3 palmaAbrazo = raiz.TransformDirection(new Vector3(-signoLado * 0.85f, 0.35f, -0.25f)).normalized;
                    ResolverIkConOrientacion(brazoS, antS, manoS, offsetPalmaS, objPalma, poloS, peso,
                        iteraciones: 8, ejePulgarS, ejeDedosS, dedosAbrazo, palmaAbrazo);
                }
                manoPrincipalContacto = manoS;
                puntoObjetivoPrincipalMundo = objPalma;
                distanciaContactoPrincipal = Vector3.Distance(manoS.TransformPoint(offsetPalmaS), objPalma);
            }

            // Brazo opuesto según gesto y carga.
            if (!brazoP || !antP || !manoP) return;

            if (gesto == GestoSemanticoCesta.MostrarRemiendo)
            {
                if (perfil.ManoOpuestaEnContacto)
                {
                    Vector3 objNudo = cesta.PuntoNudoMundo;
                    Vector3 poloP = raiz.TransformPoint(new Vector3(-signoLado * 0.48f, alturaCaderaLocal - 0.12f, cestaEnIzquierda ? 0.34f : 0.44f));
                    ResolverIkConOffset(brazoP, antP, manoP, offsetPulgarP, objNudo, poloP, peso,
                        iteraciones: 8, orientarPulgar: true, ejePulgarP, ejeDedosP, raiz, signoLado);
                    manoSecundariaContacto = manoP;
                    puntoObjetivoSecundarioMundo = objNudo;
                    distanciaContactoSecundario = Vector3.Distance(manoP.TransformPoint(offsetPulgarP), objNudo);
                }
                else
                {
                    // Composición reducida 0: mano cerca pero despejada dejando ver el nudo sin taparlo.
                    Vector3 objPrep = cesta.PuntoNudoMundo + raiz.TransformDirection(new Vector3(-signoLado * 0.16f, -0.10f, 0.08f));
                    Vector3 poloP = raiz.TransformPoint(new Vector3(-signoLado * 0.52f, alturaCaderaLocal - 0.14f, 0.24f));
                    ResolverIkConOffset(brazoP, antP, manoP, offsetPulgarP, objPrep, poloP, peso,
                        iteraciones: 4, orientarPulgar: false, Vector3.zero, Vector3.zero, raiz, signoLado);
                }
                return;
            }

            if (carga == CargaSemanticaCesta.AtadoDeSecado)
            {
                Vector3 objAtado = visualCarga ? visualCarga.PuntoAtadoMundo : cesta.PuntoNudoMundo;
                // Codo con holgura hacia fuera-delante-abajo para que la manga pase limpia por delante del pecho.
                Vector3 poloP = raiz.TransformPoint(new Vector3(-signoLado * 0.56f, alturaCaderaLocal - 0.08f, 0.46f));
                if (perfil.ManoOpuestaEnContacto)
                {
                    ResolverIkConOffset(brazoP, antP, manoP, offsetPulgarP, objAtado, poloP, peso,
                        iteraciones: 8, orientarPulgar: true, ejePulgarP, ejeDedosP, raiz, signoLado);
                    manoSecundariaContacto = manoP;
                    puntoObjetivoSecundarioMundo = objAtado;
                    distanciaContactoSecundario = Vector3.Distance(manoP.TransformPoint(offsetPulgarP), objAtado);
                }
                else
                {
                    Vector3 objPrep = objAtado + raiz.TransformDirection(new Vector3(-signoLado * 0.14f, -0.11f, 0.08f));
                    ResolverIkConOffset(brazoP, antP, manoP, offsetPulgarP, objPrep, poloP, peso,
                        iteraciones: 4, orientarPulgar: false, Vector3.zero, Vector3.zero, raiz, signoLado);
                }
                return;
            }

            if (carga == CargaSemanticaCesta.CestaMojadaDesembarco)
            {
                // Brazo libre en caída diagonal relajada de contrapeso (extensión real de muñeca proporcional
                // al esqueleto sin tope fijo: garantiza codo abierto y fluido ~145-155° a 320 px).
                Vector3 hombroLibreLoc = raiz.InverseTransformPoint(brazoP.position);
                float largoLibre = cestaEnIzquierda ? largoBrazoD : largoBrazoI;
                float extensionMuneca = Mathf.Max(0.32f, largoLibre * 0.962f);
                float apertura = perfil.ContrapesoTorsoGrados < -14f ? 0.34f : 0.24f;
                Vector3 dirDiagonal = new Vector3(-signoLado * apertura, -0.93f, 0.12f).normalized;
                Vector3 objMunecaLibre = raiz.TransformPoint(
                    hombroLibreLoc + dirDiagonal * extensionMuneca + new Vector3(0f, pulsoVivo * 0.012f, 0f));
                Vector3 poloEq = raiz.TransformPoint(
                    hombroLibreLoc + new Vector3(-signoLado * 0.06f, -0.22f, -0.48f));
                ResolverIkBrazoLibreRelajado(brazoP, antP, manoP, objMunecaLibre, poloEq, peso,
                    ejePulgarP, ejeDedosP, raiz, signoLado);
            }
        }

        // ---- Instantánea de pausa ----

        Transform[] TodosLosHuesosTocados() => new[]
        {
            hCadera, hColumna, hPecho, hCuello, hCabeza,
            hHombroD, hBrazoD, hAntebrazoD, hManoD,
            hHombroI, hBrazoI, hAntebrazoI, hManoI,
        };

        void GuardarInstantaneaReducida(
            CargaSemanticaCesta carga,
            GestoSemanticoCesta gesto,
            int composicion,
            int lado,
            Transform objetivo)
        {
            rotReducida.Clear();
            foreach (Transform t in TodosLosHuesosTocados())
                if (t) rotReducida[t] = t.localRotation;
            if (hCadera) posCaderaReducida = hCadera.localPosition;
            if (cesta)
            {
                posCestaReducida = cesta.transform.localPosition;
                rotCestaReducida = cesta.transform.localRotation;
            }
            tensionReducida = tensionActual;
            claveCargaReducida = carga;
            claveGestoReducida = gesto;
            claveCompReducida = composicion;
            claveLadoReducida = lado;
            claveObjetivoReducida = objetivo;
            tieneInstantaneaReducida = true;
        }

        void AplicarInstantaneaReducida()
        {
            if (hCadera) hCadera.localPosition = posCaderaReducida;
            foreach (KeyValuePair<Transform, Quaternion> kv in rotReducida)
                if (kv.Key) kv.Key.localRotation = kv.Value;
            if (cesta)
            {
                cesta.transform.localPosition = posCestaReducida;
                cesta.transform.localRotation = rotCestaReducida;
                cesta.AplicarTiron(tensionReducida);
            }
            if (hObjetoD) hObjetoD.localScale = Vector3.one * 0.001f;
            if (hObjetoI) hObjetoI.localScale = Vector3.one * 0.001f;
            if (visualCarga)
                visualCarga.ActualizarCercoEnSuelo(RaizEsqueleto.position.y);
            tensionActual = tensionReducida;
        }

        void GuardarInstantaneaPausa()
        {
            rotInstantanea.Clear();
            foreach (Transform t in TodosLosHuesosTocados())
                if (t) rotInstantanea[t] = t.localRotation;
            if (hCadera) posCaderaInstantanea = hCadera.localPosition;
            if (cesta)
            {
                posCestaInstantanea = cesta.transform.localPosition;
                rotCestaInstantanea = cesta.transform.localRotation;
            }
            tensionInstantanea = tensionActual;
            tieneInstantaneaPausa = true;
        }

        void AplicarInstantaneaPausa()
        {
            if (hCadera) hCadera.localPosition = posCaderaInstantanea;
            foreach (KeyValuePair<Transform, Quaternion> kv in rotInstantanea)
                if (kv.Key) kv.Key.localRotation = kv.Value;
            if (cesta)
            {
                cesta.transform.localPosition = posCestaInstantanea;
                cesta.transform.localRotation = rotCestaInstantanea;
                cesta.AplicarTiron(tensionInstantanea);
            }
            if (hObjetoD) hObjetoD.localScale = Vector3.Lerp(escalaObjetoDPrevia, Vector3.one * 0.001f, pesoTransicion);
            if (hObjetoI) hObjetoI.localScale = Vector3.Lerp(escalaObjetoIPrevia, Vector3.one * 0.001f, pesoTransicion);
            if (visualCarga)
                visualCarga.ActualizarCercoEnSuelo(RaizEsqueleto.position.y);
        }

        // ---- Matemáticas de IK y métricas de malla (idénticas al estándar de GestoDelNudo) ----

        static float CalcularYawHaciaObjetivo(Transform raiz, Transform objetivo, float maxGrados)
        {
            if (!raiz || !objetivo) return 0f;
            Vector3 delta = objetivo.position - raiz.position;
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.002f) return 0f;
            Vector3 local = raiz.InverseTransformDirection(delta.normalized);
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            return Mathf.Clamp(yaw, -maxGrados, maxGrados);
        }

        static void AplicarRotacionEnRaiz(Transform hueso, Transform raiz, Vector3 eulerEnRaiz)
        {
            if (!hueso || eulerEnRaiz.sqrMagnitude < 1e-6f) return;
            Quaternion rotMundoDelta = raiz.rotation * Quaternion.Euler(eulerEnRaiz) * Quaternion.Inverse(raiz.rotation);
            hueso.rotation = rotMundoDelta * hueso.rotation;
        }

        static void OrientarManoEnMarco(
            Transform mano, Vector3 ejePulgarLoc, Vector3 ejeDedosLoc, Vector3 dedosDeseadosMundo, Vector3 pulgarDeseadoMundo)
        {
            if (!mano || ejePulgarLoc.sqrMagnitude < 1e-5f || ejeDedosLoc.sqrMagnitude < 1e-5f) return;

            Vector3 locFwd = ejeDedosLoc.normalized;
            Vector3 locUp = ejePulgarLoc - locFwd * Vector3.Dot(ejePulgarLoc, locFwd);
            if (locUp.sqrMagnitude < 1e-4f) return;
            locUp.Normalize();

            Vector3 wFwd = dedosDeseadosMundo.normalized;
            Vector3 wUp = pulgarDeseadoMundo - wFwd * Vector3.Dot(pulgarDeseadoMundo, wFwd);
            if (wUp.sqrMagnitude < 1e-4f) return;
            wUp.Normalize();

            Quaternion baseLocal = Quaternion.LookRotation(locFwd, locUp);
            Quaternion baseMundo = Quaternion.LookRotation(wFwd, wUp);
            mano.rotation = baseMundo * Quaternion.Inverse(baseLocal);
        }

        static void ResolverIkAgarreAsa(
            Transform brazo,
            Transform antebrazo,
            Transform mano,
            Vector3 offsetLocalEnMano,
            Vector3 objetivoPalmaMundo,
            Vector3 poloMundo,
            float peso,
            int iteraciones,
            Vector3 ejePulgarLoc,
            Vector3 ejeDedosLoc,
            Transform raiz,
            float signoLado)
        {
            if (!brazo || !antebrazo || !mano || peso <= 0.001f) return;

            // Dedos cayendo sobre el arco del asa hacia abajo-adentro; palma cerrada hacia el interior del asa.
            Vector3 dedosAgarre = raiz.TransformDirection(new Vector3(-signoLado * 0.34f, -0.92f, 0.16f)).normalized;
            Vector3 palmaAgarre = raiz.TransformDirection(new Vector3(-signoLado * 0.85f, -0.15f, 0.42f)).normalized;
            ResolverIkConOrientacion(brazo, antebrazo, mano, offsetLocalEnMano, objetivoPalmaMundo, poloMundo, peso,
                iteraciones, ejePulgarLoc, ejeDedosLoc, dedosAgarre, palmaAgarre);
        }

        static void ResolverIkConOrientacion(
            Transform brazo,
            Transform antebrazo,
            Transform mano,
            Vector3 offsetLocalEnMano,
            Vector3 objetivoPalmaMundo,
            Vector3 poloMundo,
            float peso,
            int iteraciones,
            Vector3 ejePulgarLoc,
            Vector3 ejeDedosLoc,
            Vector3 dedosDeseadosMundo,
            Vector3 pulgarDeseadoMundo)
        {
            if (!brazo || !antebrazo || !mano || peso <= 0.001f) return;

            Quaternion origBrazoLoc = brazo.localRotation;
            Quaternion origAntLoc = antebrazo.localRotation;
            Quaternion origManoLoc = mano.localRotation;

            antebrazo.localRotation = Quaternion.identity;
            mano.localRotation = Quaternion.identity;

            OrientarManoEnMarco(mano, ejePulgarLoc, ejeDedosLoc, dedosDeseadosMundo, pulgarDeseadoMundo);
            Vector3 objetivoMuneca = objetivoPalmaMundo - (mano.TransformPoint(offsetLocalEnMano) - mano.position);
            for (int it = 0; it < iteraciones; it++)
            {
                ResolverIkDosHuesos(brazo, antebrazo, mano, objetivoMuneca, poloMundo, 1f);
                OrientarManoEnMarco(mano, ejePulgarLoc, ejeDedosLoc, dedosDeseadosMundo, pulgarDeseadoMundo);
                Vector3 palmaActual = mano.TransformPoint(offsetLocalEnMano);
                Vector3 error = objetivoPalmaMundo - palmaActual;
                if (error.sqrMagnitude < 4e-6f) break;
                objetivoMuneca += error * 0.88f;
            }

            if (peso < 0.999f)
            {
                Quaternion resBrazoLoc = brazo.localRotation;
                Quaternion resAntLoc = antebrazo.localRotation;
                Quaternion resManoLoc = mano.localRotation;
                brazo.localRotation = Quaternion.Slerp(origBrazoLoc, resBrazoLoc, peso);
                antebrazo.localRotation = Quaternion.Slerp(origAntLoc, resAntLoc, peso);
                mano.localRotation = Quaternion.Slerp(origManoLoc, resManoLoc, peso);
            }
        }

        static void ResolverIkBrazoLibreRelajado(
            Transform brazo,
            Transform antebrazo,
            Transform mano,
            Vector3 objetivoMunecaMundo,
            Vector3 poloMundo,
            float peso,
            Vector3 ejePulgarLoc,
            Vector3 ejeDedosLoc,
            Transform raiz,
            float signoLado)
        {
            if (!brazo || !antebrazo || !mano || peso <= 0.001f) return;

            Quaternion origBrazoLoc = brazo.localRotation;
            Quaternion origAntLoc = antebrazo.localRotation;
            Quaternion origManoLoc = mano.localRotation;

            antebrazo.localRotation = Quaternion.identity;
            mano.localRotation = Quaternion.identity;

            ResolverIkDosHuesos(brazo, antebrazo, mano, objetivoMunecaMundo, poloMundo, 1f);

            // Mano suelta acompañando la caída natural del antebrazo con la palma orientada hacia el muslo
            // (sin palma abierta plana de frente a la cámara).
            Vector3 dirAntebrazo = (mano.position - antebrazo.position).normalized;
            Vector3 dedosSueltos = (dirAntebrazo * 0.65f + raiz.TransformDirection(new Vector3(-signoLado * 0.14f, -0.98f, 0.10f)) * 0.35f).normalized;
            Vector3 palmaHaciaCuerpo = raiz.TransformDirection(new Vector3(signoLado * 0.92f, -0.10f, 0.34f)).normalized;
            OrientarManoEnMarco(mano, ejePulgarLoc, ejeDedosLoc, dedosSueltos, palmaHaciaCuerpo);

            if (peso < 0.999f)
            {
                Quaternion resBrazoLoc = brazo.localRotation;
                Quaternion resAntLoc = antebrazo.localRotation;
                Quaternion resManoLoc = mano.localRotation;
                brazo.localRotation = Quaternion.Slerp(origBrazoLoc, resBrazoLoc, peso);
                antebrazo.localRotation = Quaternion.Slerp(origAntLoc, resAntLoc, peso);
                mano.localRotation = Quaternion.Slerp(origManoLoc, resManoLoc, peso);
            }
        }

        static void OrientarManoPulgarHaciaObjetivo(
            Transform mano, Vector3 ejePulgarLoc, Vector3 ejeDedosLoc, Transform raiz, Vector3 objetivoMundo, float signoLado)
        {
            if (!mano || ejePulgarLoc.sqrMagnitude < 1e-5f || ejeDedosLoc.sqrMagnitude < 1e-5f) return;

            Vector3 dedosDeseados = raiz.TransformDirection(new Vector3(signoLado * 0.55f, -0.78f, 0.28f)).normalized;
            Vector3 pulgarDeseado = raiz.TransformDirection(new Vector3(signoLado * 0.78f, 0.22f, 0.58f)).normalized;
            Vector3 hacia = objetivoMundo - mano.position;
            if (hacia.sqrMagnitude > 1e-5f)
                pulgarDeseado = (hacia.normalized * 0.55f + pulgarDeseado * 0.45f).normalized;

            Vector3 locFwd = ejeDedosLoc.normalized;
            Vector3 locUp = ejePulgarLoc - locFwd * Vector3.Dot(ejePulgarLoc, locFwd);
            if (locUp.sqrMagnitude < 1e-4f) return;
            locUp.Normalize();

            Vector3 wUp = pulgarDeseado - dedosDeseados * Vector3.Dot(pulgarDeseado, dedosDeseados);
            if (wUp.sqrMagnitude < 1e-4f) return;
            wUp.Normalize();

            Quaternion baseLocal = Quaternion.LookRotation(locFwd, locUp);
            Quaternion baseMundo = Quaternion.LookRotation(dedosDeseados, wUp);
            mano.rotation = baseMundo * Quaternion.Inverse(baseLocal);
        }

        static void ResolverIkConOffset(
            Transform brazo,
            Transform antebrazo,
            Transform mano,
            Vector3 offsetLocalEnMano,
            Vector3 objetivoPuntaMundo,
            Vector3 poloMundo,
            float peso,
            int iteraciones,
            bool orientarPulgar,
            Vector3 ejePulgarLoc,
            Vector3 ejeDedosLoc,
            Transform raiz,
            float signoLado)
        {
            if (!brazo || !antebrazo || !mano || peso <= 0.001f) return;

            Quaternion origBrazoLoc = brazo.localRotation;
            Quaternion origAntLoc = antebrazo.localRotation;
            Quaternion origManoLoc = mano.localRotation;

            // Endereza el codo antes del IK analítico para evitar heredar dobleces de poses previas.
            antebrazo.localRotation = Quaternion.identity;
            mano.localRotation = Quaternion.identity;

            Vector3 objetivoMuneca = objetivoPuntaMundo - (mano.TransformPoint(offsetLocalEnMano) - mano.position);
            for (int it = 0; it < iteraciones; it++)
            {
                ResolverIkDosHuesos(brazo, antebrazo, mano, objetivoMuneca, poloMundo, 1f);
                if (orientarPulgar)
                    OrientarManoPulgarHaciaObjetivo(mano, ejePulgarLoc, ejeDedosLoc, raiz, objetivoPuntaMundo, signoLado);
                Vector3 puntaActual = mano.TransformPoint(offsetLocalEnMano);
                Vector3 error = objetivoPuntaMundo - puntaActual;
                if (error.sqrMagnitude < 4e-6f) break;
                objetivoMuneca += error * 0.88f;
            }

            if (peso < 0.999f)
            {
                Quaternion resBrazoLoc = brazo.localRotation;
                Quaternion resAntLoc = antebrazo.localRotation;
                Quaternion resManoLoc = mano.localRotation;
                brazo.localRotation = Quaternion.Slerp(origBrazoLoc, resBrazoLoc, peso);
                antebrazo.localRotation = Quaternion.Slerp(origAntLoc, resAntLoc, peso);
                mano.localRotation = Quaternion.Slerp(origManoLoc, resManoLoc, peso);
            }
        }

        static void ResolverIkDosHuesos(
            Transform brazo, Transform antebrazo, Transform mano,
            Vector3 objetivoMundo, Vector3 poloMundo, float peso)
        {
            Vector3 a = brazo.position;
            Vector3 b = antebrazo.position;
            Vector3 c = mano.position;
            float l1 = Vector3.Distance(a, b);
            float l2 = Vector3.Distance(b, c);
            if (l1 < 0.01f || l2 < 0.01f) return;

            Vector3 hacia = objetivoMundo - a;
            float dist = hacia.magnitude;
            if (dist < 0.001f) return;

            Vector3 dir = hacia / dist;
            float dMin = Mathf.Abs(l1 - l2) + 0.015f;
            float dMax = (l1 + l2) - 0.003f;
            float d = Mathf.Clamp(dist, dMin, dMax);

            Vector3 pista = poloMundo - a;
            Vector3 plano = pista - dir * Vector3.Dot(pista, dir);
            if (plano.sqrMagnitude < 1e-5f)
            {
                plano = Vector3.Cross(dir, Vector3.up);
                if (plano.sqrMagnitude < 1e-5f) plano = Vector3.Cross(dir, Vector3.right);
            }
            plano.Normalize();

            float cosAlfa = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            float sinAlfa = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAlfa * cosAlfa));
            Vector3 bDeseado = a + (dir * cosAlfa + plano * sinAlfa) * l1;

            Vector3 v1Actual = (b - a).normalized;
            Vector3 v1Deseado = (bDeseado - a).normalized;
            Quaternion rotBrazo = Quaternion.FromToRotation(v1Actual, v1Deseado) * brazo.rotation;
            brazo.rotation = Quaternion.Slerp(brazo.rotation, rotBrazo, peso);

            Vector3 bNuevo = antebrazo.position;
            Vector3 cNuevo = mano.position;
            Vector3 v2Actual = (cNuevo - bNuevo).normalized;
            Vector3 v2Deseado = (objetivoMundo - bNuevo).normalized;
            if (v2Actual.sqrMagnitude > 1e-5f && v2Deseado.sqrMagnitude > 1e-5f)
            {
                Quaternion rotAntebrazo = Quaternion.FromToRotation(v2Actual, v2Deseado) * antebrazo.rotation;
                antebrazo.rotation = Quaternion.Slerp(antebrazo.rotation, rotAntebrazo, peso);
            }
        }

        static float PulsoSuave(float t, float inicio, float fin)
        {
            if (t <= inicio || t >= fin) return 0f;
            float u = (t - inicio) / (fin - inicio);
            return u < 0.4f
                ? Mathf.SmoothStep(0f, 1f, u / 0.4f)
                : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.4f) / 0.6f);
        }

        MenuDePartida ObtenerMenu()
        {
            if (menuCache) return menuCache;
            if (Time.unscaledTime < siguienteBusquedaMenu) return null;
            siguienteBusquedaMenu = Time.unscaledTime + 0.5f;
            menuCache = FindAnyObjectByType<MenuDePartida>();
            return menuCache;
        }

        EsqueletoPersonaje AsegurarEsqueleto()
        {
            if (esqueleto == null)
            {
                if (!raizEsqueleto) raizEsqueleto = transform;
                esqueleto = ObtenerEsqueletoDeRaiz(raizEsqueleto);
            }
            if (!hCadera) EnlazarHuesos();
            if (!metricasCalculadas) CalcularMetricasEsqueleto();
            return esqueleto;
        }

        void EnlazarHuesos()
        {
            if (esqueleto == null) return;
            hCadera = esqueleto.ObtenerTransform("Cadera");
            hColumna = esqueleto.ObtenerTransform("Columna");
            hPecho = esqueleto.ObtenerTransform("Pecho");
            hCuello = esqueleto.ObtenerTransform("Cuello");
            hCabeza = esqueleto.ObtenerTransform("Cabeza");

            hHombroD = esqueleto.ObtenerTransform("Hombro.D");
            hBrazoD = esqueleto.ObtenerTransform("Brazo.D");
            hAntebrazoD = esqueleto.ObtenerTransform("Antebrazo.D");
            hManoD = esqueleto.ObtenerTransform("Mano.D");
            hObjetoD = esqueleto.ObtenerTransform("Objeto.D");

            hHombroI = esqueleto.ObtenerTransform("Hombro.I");
            hBrazoI = esqueleto.ObtenerTransform("Brazo.I");
            hAntebrazoI = esqueleto.ObtenerTransform("Antebrazo.I");
            hManoI = esqueleto.ObtenerTransform("Mano.I");
            hObjetoI = esqueleto.ObtenerTransform("Objeto.I");
        }

        void CalcularMetricasEsqueleto()
        {
            metricasCalculadas = true;
            Transform raiz = RaizEsqueleto;

            if (hCadera)
                alturaCaderaLocal = Mathf.Clamp(raiz.InverseTransformPoint(hCadera.position).y, 0.55f, 1.25f);

            if (hBrazoD && hAntebrazoD && hManoD)
                largoBrazoD = Vector3.Distance(hBrazoD.position, hAntebrazoD.position)
                            + Vector3.Distance(hAntebrazoD.position, hManoD.position);
            if (hBrazoI && hAntebrazoI && hManoI)
                largoBrazoI = Vector3.Distance(hBrazoI.position, hAntebrazoI.position)
                            + Vector3.Distance(hAntebrazoI.position, hManoI.position);

            offsetLocalPulgarD = new Vector3(0f, 0.11f, 0.05f);
            offsetLocalPulgarI = new Vector3(0f, 0.11f, 0.05f);
            offsetLocalPalmaD = new Vector3(0f, 0.08f, 0f);
            offsetLocalPalmaI = new Vector3(0f, 0.08f, 0f);
            ejePulgarLocalD = offsetLocalPulgarD.normalized;
            ejePulgarLocalI = offsetLocalPulgarI.normalized;
            ejeDedosLocalD = Vector3.up;
            ejeDedosLocalI = Vector3.up;
            sepMunecaPulgarD = offsetLocalPulgarD.magnitude;
            sepMunecaPulgarI = offsetLocalPulgarI.magnitude;
            sepMunecaPalmaD = offsetLocalPalmaD.magnitude;
            sepMunecaPalmaI = offsetLocalPalmaI.magnitude;
            radioCaderaIzq = 0.21f;
            radioCaderaDer = 0.21f;

            SkinnedMeshRenderer smr = raiz.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!smr || !smr.sharedMesh || !smr.sharedMesh.isReadable || smr.bones == null)
                return;

            Mesh mesh = smr.sharedMesh;
            Vector3[] verts = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            Matrix4x4[] bindposes = mesh.bindposes;
            Transform[] bones = smr.bones;
            if (verts == null || weights == null || weights.Length != verts.Length || bindposes == null)
                return;

            int idxManoD = hManoD ? Array.IndexOf(bones, hManoD) : -1;
            int idxAntD = hAntebrazoD ? Array.IndexOf(bones, hAntebrazoD) : -1;
            int idxManoI = hManoI ? Array.IndexOf(bones, hManoI) : -1;
            int idxAntI = hAntebrazoI ? Array.IndexOf(bones, hAntebrazoI) : -1;
            int idxPieD = esqueleto.ObtenerTransform("Pie.D") is Transform pD && pD ? Array.IndexOf(bones, pD) : -1;
            int idxCadera = hCadera ? Array.IndexOf(bones, hCadera) : -1;
            int idxColumna = hColumna ? Array.IndexOf(bones, hColumna) : -1;
            int idxFaldilla = esqueleto.ObtenerTransform("Faldilla") is Transform fal && fal ? Array.IndexOf(bones, fal) : -1;

            Vector3 upRest = Vector3.up;
            if (idxCadera >= 0 && hCabeza)
            {
                int idxCabeza = Array.IndexOf(bones, hCabeza);
                if (idxCabeza >= 0)
                {
                    Vector3 pCad = bindposes[idxCadera].inverse.MultiplyPoint3x4(Vector3.zero);
                    Vector3 pCab = bindposes[idxCabeza].inverse.MultiplyPoint3x4(Vector3.zero);
                    if ((pCab - pCad).sqrMagnitude > 0.04f)
                        upRest = (pCab - pCad).normalized;
                }
            }

            Vector3 fwdRest = Vector3.forward;
            if (idxPieD >= 0 && idxPieD < bindposes.Length)
            {
                Vector3 tobRest = bindposes[idxPieD].inverse.MultiplyPoint3x4(Vector3.zero);
                Vector3 sumaPunta = Vector3.zero;
                float mejorHoriz = 0f;
                for (int i = 0; i < verts.Length; i++)
                {
                    if (!PerteneceAHueso(weights[i], idxPieD)) continue;
                    Vector3 d = verts[i] - tobRest;
                    d -= upRest * Vector3.Dot(d, upRest);
                    float d2 = d.sqrMagnitude;
                    if (d2 > mejorHoriz)
                    {
                        mejorHoriz = d2;
                        sumaPunta = d;
                    }
                }
                if (mejorHoriz > 0.004f)
                    fwdRest = sumaPunta.normalized;
            }

            MedirManoEnMalla(verts, weights, bindposes, idxManoD, idxAntD, upRest, fwdRest,
                ref offsetLocalPulgarD, ref sepMunecaPulgarD, ref ejePulgarLocalD, ref ejeDedosLocalD, ref offsetLocalPalmaD);
            MedirManoEnMalla(verts, weights, bindposes, idxManoI, idxAntI, upRest, fwdRest,
                ref offsetLocalPulgarI, ref sepMunecaPulgarI, ref ejePulgarLocalI, ref ejeDedosLocalI, ref offsetLocalPalmaI);

            sepMunecaPalmaD = offsetLocalPalmaD.magnitude;
            sepMunecaPalmaI = offsetLocalPalmaI.magnitude;

            if (idxCadera >= 0 && idxCadera < bindposes.Length)
            {
                Vector3 pCadRest = bindposes[idxCadera].inverse.MultiplyPoint3x4(Vector3.zero);
                float yCadRest = Vector3.Dot(pCadRest, upRest);
                // Usa la altura erguida real de la cadera desde el bindpose (inmune a poses agachadas al conectar).
                if (yCadRest > 0.50f && yCadRest < 1.30f)
                    alturaCaderaLocal = yCadRest;
                Vector3 latIzqRest = Vector3.Cross(upRest, fwdRest).normalized;
                if (hBrazoI)
                {
                    int idxBrazoI = Array.IndexOf(bones, hBrazoI);
                    if (idxBrazoI >= 0)
                    {
                        Vector3 pBI = bindposes[idxBrazoI].inverse.MultiplyPoint3x4(Vector3.zero) - pCadRest;
                        if (Vector3.Dot(pBI, latIzqRest) < 0f) latIzqRest = -latIzqRest;
                    }
                }

                float maxIzq = 0.15f;
                float maxDer = 0.15f;
                for (int i = 0; i < verts.Length; i++)
                {
                    bool deTorso = PerteneceAHueso(weights[i], idxCadera)
                                || (idxColumna >= 0 && PerteneceAHueso(weights[i], idxColumna))
                                || (idxFaldilla >= 0 && PerteneceAHueso(weights[i], idxFaldilla));
                    if (!deTorso) continue;
                    float yV = Vector3.Dot(verts[i], upRest);
                    if (Mathf.Abs(yV - yCadRest) > 0.14f) continue;
                    float proy = Vector3.Dot(verts[i] - pCadRest, latIzqRest);
                    if (proy > maxIzq && proy < 0.42f) maxIzq = proy;
                    if (-proy > maxDer && -proy < 0.42f) maxDer = -proy;
                }
                radioCaderaIzq = Mathf.Clamp(maxIzq, 0.16f, 0.34f);
                radioCaderaDer = Mathf.Clamp(maxDer, 0.16f, 0.34f);
            }
        }

        static void MedirManoEnMalla(
            Vector3[] verts, BoneWeight[] weights, Matrix4x4[] bindposes,
            int idxMano, int idxAnt, Vector3 upRest, Vector3 fwdRest,
            ref Vector3 offsetPulgar, ref float sepPulgar, ref Vector3 ejePulgar, ref Vector3 ejeDedos, ref Vector3 offsetPalma)
        {
            if (idxMano < 0 || idxMano >= bindposes.Length) return;

            Matrix4x4 bp = bindposes[idxMano];
            Vector3 munecaRest = bp.inverse.MultiplyPoint3x4(Vector3.zero);
            Vector3 dirDedosRest = -upRest;
            if (idxAnt >= 0 && idxAnt < bindposes.Length)
            {
                Vector3 codoRest = bindposes[idxAnt].inverse.MultiplyPoint3x4(Vector3.zero);
                if ((munecaRest - codoRest).sqrMagnitude > 1e-4f)
                    dirDedosRest = (munecaRest - codoRest).normalized;
            }

            var mejoresScore = new float[4] { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
            var mejoresLocal = new Vector3[4];
            int encontrados = 0;

            Vector3 sumaPalma = Vector3.zero;
            int cuentaPalma = 0;

            for (int i = 0; i < verts.Length; i++)
            {
                if (!PerteneceAHueso(weights[i], idxMano)) continue;
                Vector3 pLoc = bp.MultiplyPoint3x4(verts[i]);
                float distLoc = pLoc.magnitude;
                if (distLoc >= 0.045f && distLoc <= 0.135f)
                {
                    sumaPalma += pLoc;
                    cuentaPalma++;
                }

                Vector3 rel = verts[i] - munecaRest;
                float uFrente = Vector3.Dot(rel, fwdRest);
                float uDedos = Vector3.Dot(rel, dirDedosRest);
                if (uDedos < 0.04f) continue;

                float score = uFrente - 0.28f * Mathf.Max(0f, uDedos - 0.145f);
                int idxMenor = 0;
                for (int k = 1; k < 4; k++)
                    if (mejoresScore[k] < mejoresScore[idxMenor]) idxMenor = k;

                if (score > mejoresScore[idxMenor])
                {
                    mejoresScore[idxMenor] = score;
                    mejoresLocal[idxMenor] = pLoc;
                    encontrados = Mathf.Min(4, encontrados + 1);
                }
            }

            if (encontrados > 0)
            {
                Vector3 promedio = Vector3.zero;
                for (int k = 0; k < encontrados; k++) promedio += mejoresLocal[k];
                offsetPulgar = promedio / encontrados;
                sepPulgar = offsetPulgar.magnitude;
                ejePulgar = sepPulgar > 1e-4f ? offsetPulgar.normalized : Vector3.up;
            }

            Vector3 dirDedosLoc = bp.MultiplyVector(dirDedosRest);
            ejeDedos = dirDedosLoc.sqrMagnitude > 1e-4f ? dirDedosLoc.normalized : Vector3.up;

            if (cuentaPalma > 0)
                offsetPalma = sumaPalma / cuentaPalma;
        }

        static bool PerteneceAHueso(in BoneWeight bw, int idx) =>
            idx >= 0 && ((bw.boneIndex0 == idx && bw.weight0 > 0.45f)
                      || (bw.boneIndex1 == idx && bw.weight1 > 0.45f));

        static Transform ResolverRaizCuerpo(Transform origen)
        {
            if (origen.GetComponent<IComportamientoHabitante>() != null
                || origen.GetComponent<GestoDelNudo>() != null)
                return origen;

            if (origen.GetComponentInChildren<IComportamientoHabitante>(true) is Component comp && comp)
                return comp.transform;

            if (origen.GetComponentInChildren<GestoDelNudo>(true) is GestoDelNudo gn && gn)
                return gn.RaizEsqueleto;

            return origen;
        }

        static EsqueletoPersonaje ObtenerEsqueletoDeRaiz(Transform raiz)
        {
            if (raiz.GetComponent<ComportamientoPersonaje>() is ComportamientoPersonaje c1 && c1) return c1.Esqueleto;
            if (raiz.GetComponent<ComportamientoMundo2>() is ComportamientoMundo2 c2 && c2) return c2.Esqueleto;
            if (raiz.GetComponent<ComportamientoMundo3>() is ComportamientoMundo3 c3 && c3) return c3.Esqueleto;
            if (raiz.GetComponent<ComportamientoMundo4>() is ComportamientoMundo4 c4 && c4) return c4.Esqueleto;
            if (raiz.GetComponent<ComportamientoMundo5>() is ComportamientoMundo5 c5 && c5) return c5.Esqueleto;
            return new EsqueletoPersonaje(raiz);
        }
    }
}
