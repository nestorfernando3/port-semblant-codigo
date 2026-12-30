using PortSemblant.Comun;
using PortSemblant.Continuidad;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using PortSemblant.Semiotica;
using UnityEngine;

namespace PortSemblant.Muelle
{
    /// <summary>
    /// Montaje P5 del relevo de la <see cref="CestaRemendada"/> en el Tramo 1 (Mercado de Hierro) del Regreso.
    /// Implementa <see cref="ISincronizadorDeTramoRegreso"/> para que <c>TramoDeRegreso</c> gobierne su activación
    /// sin duplicar lógica, sin tocar la imagen final del Regreso, sin repetir celebración ni mancha, sin añadir
    /// <c>SonidoSimulacro</c>, sin tarjeta ni texto y sin modificar jamás el guardado.
    /// <para>
    /// Si falta decisión guardada para <c>mundo-1/seco</c>, la escena permanece neutra y sin relevo inventado.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(48)]
    public sealed class RelevoMercadoRegreso : MonoBehaviour, ISincronizadorDeTramoRegreso
    {
        [SerializeField] Transform personaOrigen;
        [SerializeField] Transform personaDestino;
        [SerializeField] CestaRemendada cesta;
        [SerializeField] RelevoDeCesta relevo;
        [SerializeField] Transform referenciaSuelo;
        [SerializeField] int ladoOrigen = 1;
        [SerializeField] int ladoDestino = -1;

        PresentadorCestaSemantica presentadorOrigen;
        PresentadorCestaSemantica presentadorDestino;
        Transform manoOrigen;
        Transform manoDestino;

        bool inicializado;
        bool activo;
        UsoDeSecado usoAplicado = UsoDeSecado.Ninguno;
        Vector3 posBaseOrigenLocal;
        Quaternion rotBaseOrigenLocal = Quaternion.identity;
        Vector3 posBaseDestinoLocal;
        Quaternion rotBaseDestinoLocal = Quaternion.identity;

        public bool EstadoActivoRegreso => activo;
        public int IndiceUsoRegreso => usoAplicado switch
        {
            UsoDeSecado.QuienSeca => 0,
            UsoDeSecado.QuienPesca => 1,
            _ => -1,
        };
        public UsoDeSecado UsoAplicado => usoAplicado;
        public Transform PersonaOrigen => personaOrigen;
        public Transform PersonaDestino => personaDestino;
        public CestaRemendada Cesta => cesta;
        public RelevoDeCesta Relevo => relevo;
        public PresentadorCestaSemantica PresentadorOrigen => presentadorOrigen;
        public PresentadorCestaSemantica PresentadorDestino => presentadorDestino;
        public Vector3 PosBaseOrigenLocal => posBaseOrigenLocal;
        public Vector3 PosBaseDestinoLocal => posBaseDestinoLocal;

        public void Preparar(
            Transform origen,
            Transform destino,
            CestaRemendada instanciaCesta,
            RelevoDeCesta componenteRelevo,
            Transform suelo,
            int ladoCestaOrigen = 1,
            int ladoCestaDestino = -1)
        {
            personaOrigen = origen;
            personaDestino = destino;
            cesta = instanciaCesta;
            relevo = componenteRelevo;
            referenciaSuelo = suelo;
            ladoOrigen = ladoCestaOrigen >= 0 ? 1 : -1;
            ladoDestino = ladoCestaDestino >= 0 ? 1 : -1;
        }

        void Awake()
        {
            AsegurarInicializacion();
            RestaurarEstadoBaseRegreso();
        }

        void OnDisable()
        {
            if (activo)
                RestaurarEstadoBaseRegreso();
        }

        /// <summary>Implementación de <see cref="ISincronizadorDeTramoRegreso.AsegurarEstadoBaseRegreso"/>.</summary>
        public void AsegurarEstadoBaseRegreso() => AsegurarInicializacion();

        /// <summary>
        /// Garantiza la conexión única de <see cref="PresentadorCestaSemantica"/>, <see cref="CargaVisualCesta"/>
        /// y <see cref="RelevoDeCesta"/> antes de que las pruebas midan los hijos iniciales del tramo.
        /// </summary>
        public void AsegurarInicializacion()
        {
            if (inicializado) return;
            inicializado = true;

            if (personaOrigen)
            {
                posBaseOrigenLocal = personaOrigen.localPosition;
                rotBaseOrigenLocal = personaOrigen.localRotation;
                OrigenEstable.Fijar(personaOrigen.gameObject);
            }
            if (personaDestino)
            {
                posBaseDestinoLocal = personaDestino.localPosition;
                rotBaseDestinoLocal = personaDestino.localRotation;
                OrigenEstable.Fijar(personaDestino.gameObject);
            }

            if (!relevo)
                relevo = GetComponent<RelevoDeCesta>() ?? gameObject.AddComponent<RelevoDeCesta>();

            if (!cesta)
                cesta = GetComponentInChildren<CestaRemendada>(true);

            // Activa temporalmente las referencias para que PresentadorCestaSemantica y CargaVisualCesta
            // inicialicen sus métricas y subárbol fijo una sola vez en Awake (cero duplicación al alternar usos).
            bool origActivoPrev = personaOrigen && personaOrigen.gameObject.activeSelf;
            bool destActivoPrev = personaDestino && personaDestino.gameObject.activeSelf;
            bool cestaActivaPrev = cesta && cesta.gameObject.activeSelf;

            if (personaOrigen) personaOrigen.gameObject.SetActive(true);
            if (personaDestino) personaDestino.gameObject.SetActive(true);
            if (cesta)
            {
                cesta.gameObject.SetActive(true);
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

            relevo.PermitirRelevoNeutroCotidiano = false;
            relevo.RespetarMenuDePartida = true;
            if (referenciaSuelo)
                relevo.FijarReferenciaSuelo(referenciaSuelo);

            relevo.Configurar(
                UsoDeSecado.Ninguno,
                manoOrigen,
                manoDestino,
                cesta,
                presentadorOrigen,
                presentadorDestino,
                ocultarSinSigno: true,
                gesto: GestoSemanticoCesta.Cargar,
                ladoOrigen: ladoOrigen,
                ladoDestino: ladoDestino);

            if (personaOrigen) personaOrigen.gameObject.SetActive(origActivoPrev);
            if (personaDestino) personaDestino.gameObject.SetActive(destActivoPrev);
            if (cesta) cesta.gameObject.SetActive(cestaActivaPrev);
        }

        /// <summary>
        /// Sincroniza el relevo del tramo desde el <paramref name="idPersona"/> resuelto por <c>TramoDeRegreso</c>.
        /// Usa estrictamente <see cref="LecturaDeSecado.DesdePersona"/> y nunca inventa un uso si falta persona.
        /// </summary>
        public void AplicarUsoRegreso(int indiceUso, string idPersona, string forma)
        {
            AplicarUsoResuelto(LecturaDeSecado.DesdePersona(idPersona));
        }

        /// <summary>
        /// Lee <paramref name="partida"/> en modo estrictamente solo lectura mediante
        /// <see cref="LecturaDeSecado.DesdePartida"/> (última decisión guardada en <c>mundo-1/seco</c>).
        /// </summary>
        public bool AplicarDesdePartida(DatosDeProgreso partida)
        {
            return AplicarUsoResuelto(LecturaDeSecado.DesdePartida(partida));
        }

        /// <summary>
        /// Aplica un <see cref="UsoDeSecado"/> ya resuelto; ante <see cref="UsoDeSecado.Ninguno"/>
        /// deja el tramo en estado neutro sin relevo inventado.
        /// </summary>
        public bool AplicarUsoResuelto(UsoDeSecado uso)
        {
            AsegurarInicializacion();

            if (uso == UsoDeSecado.Ninguno)
            {
                RestaurarEstadoBaseRegreso();
                return false;
            }

            bool mismoUsoActivo = activo && usoAplicado == uso;
            usoAplicado = uso;
            activo = true;

            if (!mismoUsoActivo)
            {
                if (personaOrigen)
                {
                    personaOrigen.SetLocalPositionAndRotation(posBaseOrigenLocal, rotBaseOrigenLocal);
                    personaOrigen.gameObject.SetActive(true);
                }
                if (personaDestino)
                {
                    personaDestino.SetLocalPositionAndRotation(posBaseDestinoLocal, rotBaseDestinoLocal);
                    personaDestino.gameObject.SetActive(true);
                }
            }

            if (relevo)
            {
                if (referenciaSuelo)
                    relevo.FijarReferenciaSuelo(referenciaSuelo);
                return relevo.RestaurarAlCargar(uso, manoOrigen, manoDestino, cesta, presentadorOrigen, presentadorDestino);
            }

            return false;
        }

        /// <summary>
        /// Devuelve el relevo a estado neutro sin residuos ni objetos duplicados cuando el tramo vuelve a gris
        /// o no existe decisión guardada para el signo de secado.
        /// </summary>
        public void RestaurarEstadoBaseRegreso()
        {
            AsegurarInicializacion();

            activo = false;
            usoAplicado = UsoDeSecado.Ninguno;

            if (relevo)
                relevo.LimpiarSinSigno();

            if (personaOrigen)
            {
                personaOrigen.SetLocalPositionAndRotation(posBaseOrigenLocal, rotBaseOrigenLocal);
                personaOrigen.gameObject.SetActive(false);
            }
            if (personaDestino)
            {
                personaDestino.SetLocalPositionAndRotation(posBaseDestinoLocal, rotBaseDestinoLocal);
                personaDestino.gameObject.SetActive(false);
            }
            if (cesta && cesta.gameObject.activeSelf)
                cesta.gameObject.SetActive(false);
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
