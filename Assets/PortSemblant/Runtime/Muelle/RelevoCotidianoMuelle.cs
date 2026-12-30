using System;
using PortSemblant.Comun;
using PortSemblant.Continuidad;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using PortSemblant.Semiotica;
using UnityEngine;

namespace PortSemblant.Muelle
{
    /// <summary>
    /// Relevo cotidiano visible en el Muelle (P1): cuando el gesto del cartel del prólogo
    /// deja pasar a la figura hacia la explanada, dos personas del muelle se pasan la <see cref="CestaRemendada"/>
    /// a la vista y a distancia de juego, sin quitar el control al jugador, sin girar la cámara, sin añadir
    /// texto ni tarjeta y sin modificar jamás la partida.
    /// <para>
    /// En partida nueva (sin decisión guardada en <c>mundo-1/seco</c>), el relevo es estrictamente neutro
    /// (cesta vacía cotidiana, sin anticipar decisiones que aún no existen). Si ya existe una decisión guardada
    /// en la partida, refleja ese uso mediante <see cref="LecturaDeSecado.DesdePartida"/> en modo solo lectura.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(48)]
    public sealed class RelevoCotidianoMuelle : MonoBehaviour
    {
        [SerializeField] Transform personaOrigen;
        [SerializeField] Transform personaDestino;
        [SerializeField] CestaRemendada cesta;
        [SerializeField] RelevoDeCesta relevo;
        [SerializeField] Transform referenciaSuelo;
        [SerializeField] int ladoOrigen = -1;
        [SerializeField] int ladoDestino = 1;
        [SerializeField] float umbralZTrasPrologo = -44.5f;

        PresentadorCestaSemantica presentadorOrigen;
        PresentadorCestaSemantica presentadorDestino;
        Transform manoOrigen;
        Transform manoDestino;

        GestorDeMundo gestorEnlazado;
        FiguraEterea figuraCache;
        GestoCartelPrologo cartelCache;

        bool inicializado;
        bool relevoLiberadoTrasPrologo;
        bool bloqueoManualPrologo;
        float relojBusqueda;

        public Transform PersonaOrigen => personaOrigen;
        public Transform PersonaDestino => personaDestino;
        public CestaRemendada Cesta => cesta;
        public RelevoDeCesta Relevo => relevo;
        public PresentadorCestaSemantica PresentadorOrigen => presentadorOrigen;
        public PresentadorCestaSemantica PresentadorDestino => presentadorDestino;
        public bool RelevoLiberadoTrasPrologo => relevoLiberadoTrasPrologo;
        public bool EnModoNeutro => relevo && relevo.EsRelevoNeutroCotidiano;
        public UsoDeSecado UsoActual => relevo ? relevo.UsoActivo : UsoDeSecado.Ninguno;
        public float UmbralZTrasPrologo => umbralZTrasPrologo;

        public void Preparar(
            Transform origen,
            Transform destino,
            CestaRemendada instanciaCesta,
            RelevoDeCesta componenteRelevo,
            Transform suelo,
            int ladoCestaOrigen = -1,
            int ladoCestaDestino = 1,
            float umbralZ = -44.5f)
        {
            personaOrigen = origen;
            personaDestino = destino;
            cesta = instanciaCesta;
            relevo = componenteRelevo;
            referenciaSuelo = suelo;
            ladoOrigen = ladoCestaOrigen >= 0 ? 1 : -1;
            ladoDestino = ladoCestaDestino >= 0 ? 1 : -1;
            umbralZTrasPrologo = umbralZ;
        }

        void Awake()
        {
            AsegurarInicializacion();
        }

        void OnEnable()
        {
            AsegurarInicializacion();
            EnlazarConGestorSiExiste();
            SincronizarUsoDesdeGestor();
            EvaluarPasoTrasPrologo();
        }

        void Start()
        {
            EnlazarConGestorSiExiste();
            SincronizarUsoDesdeGestor();
            EvaluarPasoTrasPrologo();
        }

        void OnDisable()
        {
            DesenlazarDeGestor();
        }

        void OnDestroy()
        {
            DesenlazarDeGestor();
        }

        void Update()
        {
            if (!Application.isPlaying) return;

            relojBusqueda -= Time.deltaTime;
            if ((!gestorEnlazado || !figuraCache || !cartelCache) && relojBusqueda <= 0f)
            {
                relojBusqueda = 0.25f;
                EnlazarConGestorSiExiste();
                if (!figuraCache) figuraCache = FindAnyObjectByType<FiguraEterea>();
                if (!cartelCache) cartelCache = FindAnyObjectByType<GestoCartelPrologo>();
            }

            EvaluarPasoTrasPrologo();
        }

        /// <summary>
        /// Garantiza la conexión de presentadores, carga visual y <see cref="RelevoDeCesta"/> en modo neutro cotidiano.
        /// </summary>
        public void AsegurarInicializacion()
        {
            if (inicializado) return;
            inicializado = true;

            if (personaOrigen) OrigenEstable.Fijar(personaOrigen.gameObject);
            if (personaDestino) OrigenEstable.Fijar(personaDestino.gameObject);

            if (!relevo)
                relevo = GetComponent<RelevoDeCesta>() ?? gameObject.AddComponent<RelevoDeCesta>();

            if (!cesta)
                cesta = GetComponentInChildren<CestaRemendada>(true);

            if (cesta)
            {
                OrigenEstable.Fijar(cesta.gameObject);
                CargaVisualCesta.AsegurarEn(cesta);
            }

            if (personaOrigen && cesta)
            {
                presentadorOrigen = PresentadorCestaSemantica.Conectar(personaOrigen, cesta);
                manoOrigen = ResolverAnclaMano(presentadorOrigen, ladoOrigen >= 0);
            }
            if (personaDestino && cesta)
            {
                presentadorDestino = PresentadorCestaSemantica.Conectar(personaDestino, cesta);
                manoDestino = ResolverAnclaMano(presentadorDestino, ladoDestino >= 0);
            }

            relevo.PermitirRelevoNeutroCotidiano = true;
            relevo.RespetarMenuDePartida = true;
            relevo.CondicionPausa = DebeEsperarAlPrologo;
            if (referenciaSuelo)
                relevo.FijarReferenciaSuelo(referenciaSuelo);

            relevo.Configurar(
                UsoDeSecado.Ninguno,
                manoOrigen,
                manoDestino,
                cesta,
                presentadorOrigen,
                presentadorDestino,
                ocultarSinSigno: false,
                gesto: GestoSemanticoCesta.Cargar,
                ladoOrigen: ladoOrigen,
                ladoDestino: ladoDestino);
        }

        /// <summary>
        /// Consulta <paramref name="partida"/> en modo estrictamente solo lectura mediante
        /// <see cref="LecturaDeSecado.DesdePartida"/>. Sin decisión guardada mantiene el relevo neutro cotidiano.
        /// </summary>
        public UsoDeSecado AplicarDesdePartida(DatosDeProgreso partida)
        {
            AsegurarInicializacion();
            UsoDeSecado uso = LecturaDeSecado.DesdePartida(partida);
            AplicarUsoResuelto(uso);
            return uso;
        }

        /// <summary>Aplica un uso ya resuelto (o <see cref="UsoDeSecado.Ninguno"/> para relevo cotidiano neutro).</summary>
        public void AplicarUsoResuelto(UsoDeSecado uso)
        {
            AsegurarInicializacion();
            if (!relevo) return;
            relevo.PermitirRelevoNeutroCotidiano = true;
            relevo.RestaurarAlCargar(uso, manoOrigen, manoDestino, cesta, presentadorOrigen, presentadorDestino);
        }

        /// <summary>Relee la partida vigente del gestor sin modificar ni escribir ningún dato.</summary>
        public UsoDeSecado SincronizarUsoDesdeGestor()
        {
            AsegurarInicializacion();
            UsoDeSecado uso = LeerUsoDesdeGestorSoloLectura();
            AplicarUsoResuelto(uso);
            return uso;
        }

        /// <summary>Permite fijar explícitamente el estado tras el prólogo en pruebas deterministas.</summary>
        public void ForzarPasoTrasPrologo(bool liberado)
        {
            bloqueoManualPrologo = true;
            relevoLiberadoTrasPrologo = liberado;
        }

        /// <summary>Devuelve la comprobación automática según la posición real de la figura y Paquete 13.</summary>
        public void LiberarPasoManualPrologo()
        {
            bloqueoManualPrologo = false;
            EvaluarPasoTrasPrologo();
        }

        bool DebeEsperarAlPrologo()
        {
            if (!relevoLiberadoTrasPrologo) return true;
            if (cartelCache && cartelCache.EnCurso) return true;
            return false;
        }

        void EvaluarPasoTrasPrologo()
        {
            if (bloqueoManualPrologo) return;
            if (!figuraCache)
                figuraCache = gestorEnlazado && gestorEnlazado.Figura ? gestorEnlazado.Figura : FindAnyObjectByType<FiguraEterea>();
            if (!cartelCache)
                cartelCache = FindAnyObjectByType<GestoCartelPrologo>();

            if (!figuraCache) return;

            float zFig = figuraCache.transform.position.z;
            bool cartelActivo = cartelCache && cartelCache.EnCurso;

            // Al reiniciar partida en el extremo del embarcadero (z = -56) vuelve a esperar al paso por 13.
            if (zFig < umbralZTrasPrologo - 1.5f)
            {
                relevoLiberadoTrasPrologo = false;
                return;
            }

            if (!cartelActivo && zFig >= umbralZTrasPrologo)
                relevoLiberadoTrasPrologo = true;
        }

        UsoDeSecado LeerUsoDesdeGestorSoloLectura()
        {
            if (!gestorEnlazado) return UsoDeSecado.Ninguno;

            UsoDeSecado enMemoria = LecturaDeSecado.DesdePartida(gestorEnlazado.EstadoPartida);
            if (enMemoria != UsoDeSecado.Ninguno)
                return enMemoria;

            // En partida nueva o visita de prueba sin decisión en memoria, no inventa ni escribe nada.
            return UsoDeSecado.Ninguno;
        }

        void EnlazarConGestorSiExiste()
        {
            if (gestorEnlazado) return;
            gestorEnlazado = FindAnyObjectByType<GestorDeMundo>();
            if (!gestorEnlazado) return;

            gestorEnlazado.AlRestaurarEstado -= AlCambiarEstadoDePartida;
            gestorEnlazado.AlRestaurarEstado += AlCambiarEstadoDePartida;
            gestorEnlazado.AlCambiarDeMundo -= AlCambiarMundo;
            gestorEnlazado.AlCambiarDeMundo += AlCambiarMundo;
            gestorEnlazado.AlSignoRehecho -= AlSignoRehecho;
            gestorEnlazado.AlSignoRehecho += AlSignoRehecho;
        }

        void DesenlazarDeGestor()
        {
            if (!gestorEnlazado) return;
            gestorEnlazado.AlRestaurarEstado -= AlCambiarEstadoDePartida;
            gestorEnlazado.AlCambiarDeMundo -= AlCambiarMundo;
            gestorEnlazado.AlSignoRehecho -= AlSignoRehecho;
            gestorEnlazado = null;
        }

        void AlCambiarEstadoDePartida()
        {
            SincronizarUsoDesdeGestor();
            if (!bloqueoManualPrologo)
                EvaluarPasoTrasPrologo();
        }

        void AlCambiarMundo(Datos.DatosDeMundo _) => SincronizarUsoDesdeGestor();

        void AlSignoRehecho(SignoEnEscena signo, Gramatica.ResultadoDeSoltar _)
        {
            if (signo && signo.Datos && string.Equals(signo.Datos.idSigno, LecturaDeSecado.IdSignoSecado, StringComparison.Ordinal))
                SincronizarUsoDesdeGestor();
        }

        static Transform ResolverAnclaMano(PresentadorCestaSemantica pres, bool manoDerecha)
        {
            if (!pres) return null;
            EsqueletoPersonaje esq = pres.Esqueleto;
            if (esq == null) return pres.RaizEsqueleto;
            Transform mano = manoDerecha
                ? (esq.ManoD ? esq.ManoD : esq.ObtenerTransform("Mano.D"))
                : (esq.ManoI ? esq.ManoI : esq.ObtenerTransform("Mano.I"));
            return mano ? mano : pres.RaizEsqueleto;
        }
    }
}
