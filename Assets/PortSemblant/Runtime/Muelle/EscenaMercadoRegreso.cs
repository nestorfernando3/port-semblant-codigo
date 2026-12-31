using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Mercado.Intercambio;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Muelle
{
    /// <summary>
    /// Escena autónoma del Tramo 1 (Mercado de Hierro) en el Regreso:
    /// sin la figura ni globos de texto, la gente del barrio compra y negocia sola en el puesto
    /// según el uso que se eligió en el Mercado:
    /// - Uso 0 (<c>quien-seca</c>): regatea el atado de pescado seco con moneda frente al mostrador.
    /// - Uso 1 (<c>quien-pesca</c>): reparte pesca fresca junto a la red con apretón de manos.
    /// Al cambiar de uso, recargar o volver a grisalla reconstruye manos, objetos y posturas sin residuos.
    /// </summary>
    [DefaultExecutionOrder(30)]
    public sealed class EscenaMercadoRegreso : MonoBehaviour, ISincronizadorDeTramoRegreso
    {
        public const string IdQuienSeca = "quien-seca";
        public const string IdQuienPesca = "quien-pesca";

        [SerializeField] HabitanteEnEscena quienSeca;
        [SerializeField] HabitanteEnEscena quienPesca;
        [SerializeField] Transform compradorAuxiliar;
        [SerializeField] GameObject propAtadoSeco;
        [SerializeField] GameObject propMoneda;
        [SerializeField] GameObject propPescaFresca;

        bool baseGuardada;
        Vector3 posBaseSeca, posBasePesca, posBaseComprador;
        Quaternion rotBaseSeca, rotBasePesca, rotBaseComprador;

        EsqueletoPersonaje esqSeca;
        EsqueletoPersonaje esqPesca;
        EsqueletoPersonaje esqComprador;
        MenuDePartida menuCache;
        float siguienteBusquedaMenu;
        Camera camCache;

        bool activo;
        int indiceUsoActual = -1;
        float tiempoInterno;
        bool poseReducidaAplicada;
        const float DistanciaDormirTramoCuad = 38f * 38f;

        float distanciaManoVendedorMercancia = -1f;
        float distanciaManoCompradorMercancia = -1f;
        float distanciaManosPago = -1f;

        public bool EstadoActivoRegreso => activo;
        public int IndiceUsoRegreso => indiceUsoActual;
        public HabitanteEnEscena QuienSeca => quienSeca;
        public HabitanteEnEscena QuienPesca => quienPesca;
        public Transform CompradorAuxiliar => compradorAuxiliar;
        public GameObject PropAtadoSeco => propAtadoSeco;
        public GameObject PropMoneda => propMoneda;
        public GameObject PropPescaFresca => propPescaFresca;
        public float DistanciaManoVendedorMercancia => distanciaManoVendedorMercancia;
        public float DistanciaManoCompradorMercancia => distanciaManoCompradorMercancia;
        public float DistanciaManosPago => distanciaManosPago;
        public Vector3 PosBaseSecaLocal => posBaseSeca;
        public Vector3 PosBasePescaLocal => posBasePesca;

        public void Preparar(
            HabitanteEnEscena habSeca,
            HabitanteEnEscena habPesca,
            Transform comprador,
            GameObject atadoSeco,
            GameObject moneda,
            GameObject pescaFresca)
        {
            quienSeca = habSeca;
            quienPesca = habPesca;
            compradorAuxiliar = comprador;
            propAtadoSeco = atadoSeco;
            propMoneda = moneda;
            propPescaFresca = pescaFresca;
            OcultarAuxiliares();
        }

        void Awake()
        {
            AsegurarEstadoBaseRegreso();
            if (compradorAuxiliar) OrigenEstable.Fijar(compradorAuxiliar.gameObject);
            if (propAtadoSeco) OrigenEstable.Fijar(propAtadoSeco);
            if (propMoneda) OrigenEstable.Fijar(propMoneda);
            if (propPescaFresca) OrigenEstable.Fijar(propPescaFresca);
            OcultarAuxiliares();
        }

        void OnEnable()
        {
            AsegurarEstadoBaseRegreso();
        }

        void OnDisable()
        {
            if (activo) RestaurarEstadoBaseRegreso();
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || !activo) return;
            if (EstaPausado()) return;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (reducir)
            {
                if (!poseReducidaAplicada)
                {
                    AplicarComposicionActual(0f);
                    poseReducidaAplicada = true;
                }
                return;
            }
            poseReducidaAplicada = false;

            if (!camCache || !camCache.isActiveAndEnabled) camCache = Camera.main;
            if (camCache && (camCache.transform.position - transform.position).sqrMagnitude > DistanciaDormirTramoCuad)
                return;

            tiempoInterno += Mathf.Min(Time.deltaTime, 0.1f);
            AplicarComposicionActual(tiempoInterno);
        }

        public void AsegurarEstadoBaseRegreso()
        {
            if (baseGuardada) return;
            baseGuardada = true;
            if (quienSeca)
            {
                posBaseSeca = quienSeca.transform.localPosition;
                rotBaseSeca = quienSeca.transform.localRotation;
            }
            if (quienPesca)
            {
                posBasePesca = quienPesca.transform.localPosition;
                rotBasePesca = quienPesca.transform.localRotation;
            }
            if (compradorAuxiliar)
            {
                posBaseComprador = compradorAuxiliar.localPosition;
                rotBaseComprador = compradorAuxiliar.localRotation;
            }
        }

        public void AplicarUsoRegreso(int indiceUso, string idPersona, string forma)
        {
            AsegurarEstadoBaseRegreso();
            RestaurarEstadoBaseRegreso();

            int usoResuelto = indiceUso == 1 || (!string.IsNullOrEmpty(idPersona) && idPersona.Contains("pesca", StringComparison.OrdinalIgnoreCase))
                ? 1
                : 0;

            activo = true;
            indiceUsoActual = usoResuelto;
            tiempoInterno = 0f;
            poseReducidaAplicada = false;

            // Garantiza una sola vez que el habitante del uso NO elegido conserva su pose y herramientas sin restos.
            if (usoResuelto == 1) RestaurarHabitanteBase(quienSeca, ref esqSeca, posBaseSeca, rotBaseSeca);
            else RestaurarHabitanteBase(quienPesca, ref esqPesca, posBasePesca, rotBasePesca);

            AplicarComposicionActual(0f);
            poseReducidaAplicada = OpcionesDelJuego.ReducirMovimiento;
        }

        public void RestaurarEstadoBaseRegreso()
        {
            AsegurarEstadoBaseRegreso();
            activo = false;
            indiceUsoActual = -1;
            tiempoInterno = 0f;
            poseReducidaAplicada = false;
            distanciaManoVendedorMercancia = -1f;
            distanciaManoCompradorMercancia = -1f;
            distanciaManosPago = -1f;

            RestaurarHabitanteBase(quienSeca, ref esqSeca, posBaseSeca, rotBaseSeca);
            RestaurarHabitanteBase(quienPesca, ref esqPesca, posBasePesca, rotBasePesca);

            if (esqComprador != null)
                IkManosIntercambio.FijarEscalaObjetosPropios(esqComprador, 1f, 1f);

            if (compradorAuxiliar)
            {
                compradorAuxiliar.SetLocalPositionAndRotation(posBaseComprador, rotBaseComprador);
                compradorAuxiliar.gameObject.SetActive(false);
            }
            OcultarAuxiliares();
        }

        void AplicarComposicionActual(float t)
        {
            bool esUsoPesca = indiceUsoActual == 1;
            HabitanteEnEscena vendedor = esUsoPesca ? quienPesca : quienSeca;

            if (!vendedor || !compradorAuxiliar)
            {
                OcultarAuxiliares();
                return;
            }

            if (vendedor.enabled) vendedor.enabled = false;
            if (!compradorAuxiliar.gameObject.activeSelf) compradorAuxiliar.gameObject.SetActive(true);

            EsqueletoPersonaje esqV = esUsoPesca
                ? (esqPesca ??= IkManosIntercambio.ObtenerEsqueletoOriginal(vendedor.transform))
                : (esqSeca ??= IkManosIntercambio.ObtenerEsqueletoOriginal(vendedor.transform));
            EsqueletoPersonaje esqC = esqComprador ??= IkManosIntercambio.ObtenerEsqueletoOriginal(compradorAuxiliar);

            // Uso 0 (quien-seca): vendedor junto al borde interior del mostrador (z = 0,26) y comprador despejado delante (z = 1,40);
            // separación 1,17 m en tres cuartos para cero roce de piernas y contacto IK real (< 4 cm) en ambas manos.
            // Uso 1 (quien-pesca): junto a la red en vista de tres cuartos (separación 1,15 m) para apretón de manos (< 4 cm) y lectura limpia.
            Vector3 posVendLocal = esUsoPesca ? new Vector3(1.99f, 0f, 1.94f) : new Vector3(0.42f, 0f, 0.26f);
            Vector3 posCompLocal = esUsoPesca ? new Vector3(1.09f, 0f, 2.66f) : new Vector3(0.14f, 0f, 1.40f);

            Vector3 posVendW = transform.TransformPoint(posVendLocal);
            Vector3 posCompW = transform.TransformPoint(posCompLocal);
            Vector3 dirVC = posCompW - posVendW;
            dirVC.y = 0f;
            dirVC = dirVC.sqrMagnitude > 1e-4f ? dirVC.normalized : transform.forward;

            Quaternion rotV = Quaternion.LookRotation(dirVC, Vector3.up);
            Quaternion rotC = Quaternion.LookRotation(-dirVC, Vector3.up);
            vendedor.transform.SetPositionAndRotation(posVendW, rotV);
            compradorAuxiliar.SetPositionAndRotation(posCompW, rotC);

            // Respiración y asentimiento suaves (totalmente quietos en ReducirMovimiento cuando t == 0).
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float pulso = reducir ? 0f : Mathf.Sin(t * 1.25f);
            float pulsoPago = reducir ? 0f : Mathf.Sin(t * 1.25f + 1.15f);

            PoseArticulada poseV = CrearPoseTrato(
                caderaY: -0.036f, caderaZ: 0.082f,
                inclinacion: 11f + pulso * 1.2f,
                giroPecho: esUsoPesca ? 4f : -3f + pulso * 2.5f,
                cabezaPitch: 5f + pulso * 3.5f,
                cabezaYaw: pulso * 4f);
            PoseArticulada poseC = CrearPoseTrato(
                caderaY: -0.034f, caderaZ: 0.082f,
                inclinacion: 10.5f - pulso * 1.0f,
                giroPecho: esUsoPesca ? -4f : 3f - pulso * 2.2f,
                cabezaPitch: 4f + pulsoPago * 3.0f,
                cabezaYaw: -pulso * 3.5f);

            esqV?.Aplicar(poseV, Vector3.zero, Vector3.zero, 0f, 0f);
            esqC?.Aplicar(poseC, Vector3.zero, Vector3.zero, 0f, 0f);

            IkManosIntercambio.LimpiarArticulacionesBrazos(esqV, vendedor.transform);
            IkManosIntercambio.LimpiarArticulacionesBrazos(esqC, compradorAuxiliar);
            IkManosIntercambio.FijarEscalaObjetosPropios(esqV, 0.001f, 0.001f);
            IkManosIntercambio.FijarEscalaObjetosPropios(esqC, 0.001f, 0.001f);

            Vector3 poloVD = IkManosIntercambio.CalcularPoloNatural(esqV, vendedor.transform, derecha: true);
            Vector3 poloVI = IkManosIntercambio.CalcularPoloNatural(esqV, vendedor.transform, derecha: false);
            Vector3 poloCD = IkManosIntercambio.CalcularPoloNatural(esqC, compradorAuxiliar, derecha: true);
            Vector3 poloCI = IkManosIntercambio.CalcularPoloNatural(esqC, compradorAuxiliar, derecha: false);

            Vector3 medio = (posVendW + posCompW) * 0.5f;
            Vector3 derechaV = rotV * Vector3.right;

            // 1. Mercancía (atado de pescado seco o pesca fresca): mano derecha del vendedor + mano izquierda del comprador.
            float yMerc = (esUsoPesca ? 1.18f : 1.24f) + pulso * 0.018f;
            Vector3 pMercDeseado = medio + derechaV * 0.14f + Vector3.up * yMerc;
            Vector3 pMercComun = IkManosIntercambio.AcotarEnAlcanceComun(esqV, true, esqC, false, pMercDeseado);
            Vector3 objVMerc = IkManosIntercambio.AcotarEnAlcancePropio(esqV, true, pMercComun - dirVC * 0.015f);
            Vector3 objCMerc = IkManosIntercambio.AcotarEnAlcancePropio(esqC, false, pMercComun + dirVC * 0.015f);

            IkManosIntercambio.ResolverBrazo(esqV, true, objVMerc, poloVD, 1f);
            IkManosIntercambio.ResolverBrazo(esqC, false, objCMerc, poloCI, 1f);

            Vector3 manoVMerc = IkManosIntercambio.PosicionManoMundo(esqV, true, objVMerc);
            Vector3 manoCMerc = IkManosIntercambio.PosicionManoMundo(esqC, false, objCMerc);
            Vector3 centroMerc = (manoVMerc + manoCMerc) * 0.5f;

            GameObject propMerc = esUsoPesca ? propPescaFresca : propAtadoSeco;
            GameObject propOtraMerc = esUsoPesca ? propAtadoSeco : propPescaFresca;
            if (propOtraMerc) propOtraMerc.SetActive(false);
            if (propMerc)
            {
                propMerc.SetActive(true);
                Vector3 fwd = Quaternion.Slerp(rotV, rotC, 0.5f) * Vector3.forward;
                fwd.y = 0f;
                Quaternion rotVertical = fwd.sqrMagnitude > 1e-4f
                    ? Quaternion.LookRotation(fwd.normalized, Vector3.up)
                    : Quaternion.identity;
                propMerc.transform.SetPositionAndRotation(centroMerc, rotVertical);
                distanciaManoVendedorMercancia = Vector3.Distance(manoVMerc, propMerc.transform.position);
                distanciaManoCompradorMercancia = Vector3.Distance(manoCMerc, propMerc.transform.position);
            }

            // 2. Intercambio a cambio: moneda (Uso 0, quien-seca) o apretón de manos (Uso 1, quien-pesca).
            float yPago = (esUsoPesca ? 1.11f : 1.16f) + pulsoPago * 0.016f;
            Vector3 pPagoDeseado = medio - derechaV * 0.14f + Vector3.up * yPago;
            Vector3 pPagoComun = IkManosIntercambio.AcotarEnAlcanceComun(esqV, false, esqC, true, pPagoDeseado);

            IkManosIntercambio.ResolverBrazo(esqV, false, pPagoComun, poloVI, 1f);
            IkManosIntercambio.ResolverBrazo(esqC, true, pPagoComun, poloCD, 1f);

            Vector3 manoVPago = IkManosIntercambio.PosicionManoMundo(esqV, false, pPagoComun);
            Vector3 manoCPago = IkManosIntercambio.PosicionManoMundo(esqC, true, pPagoComun);
            Vector3 centroPago = (manoVPago + manoCPago) * 0.5f;

            if (propMoneda)
            {
                bool mostrarMoneda = !esUsoPesca;
                propMoneda.SetActive(mostrarMoneda);
                if (mostrarMoneda)
                    propMoneda.transform.SetPositionAndRotation(centroPago, Quaternion.Slerp(rotC, rotV, 0.5f));
            }
            distanciaManosPago = esUsoPesca
                ? Vector3.Distance(manoVPago, manoCPago)
                : Mathf.Max(Vector3.Distance(manoVPago, centroPago), Vector3.Distance(manoCPago, centroPago));
        }

        void RestaurarHabitanteBase(
            HabitanteEnEscena hab,
            ref EsqueletoPersonaje esq,
            Vector3 posBase,
            Quaternion rotBase)
        {
            if (!hab) return;
            hab.enabled = true;
            hab.transform.SetLocalPositionAndRotation(posBase, rotBase);
            esq ??= IkManosIntercambio.ObtenerEsqueletoOriginal(hab.transform);
            if (esq != null) IkManosIntercambio.FijarEscalaObjetosPropios(esq, 1f, 1f);
            ComportamientoPersonaje comp = hab.GetComponentInChildren<ComportamientoPersonaje>(true);
            if (comp) comp.Avanzar(0f);
        }

        void OcultarAuxiliares()
        {
            if (compradorAuxiliar) compradorAuxiliar.gameObject.SetActive(false);
            if (propAtadoSeco) propAtadoSeco.SetActive(false);
            if (propMoneda) propMoneda.SetActive(false);
            if (propPescaFresca) propPescaFresca.SetActive(false);
        }

        bool EstaPausado()
        {
            if (!menuCache && Time.unscaledTime >= siguienteBusquedaMenu)
            {
                siguienteBusquedaMenu = Time.unscaledTime + 0.5f;
                menuCache = FindAnyObjectByType<MenuDePartida>();
            }
            return menuCache && menuCache.Abierto;
        }

        static PoseArticulada CrearPoseTrato(
            float caderaY, float caderaZ,
            float inclinacion, float giroPecho,
            float cabezaPitch, float cabezaYaw)
        {
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, caderaY, caderaZ),
                Cadera = new Vector3(inclinacion * 0.24f, -giroPecho * 0.25f, 0f),
                Columna = new Vector3(inclinacion * 0.40f, giroPecho * 0.45f, 0f),
                Pecho = new Vector3(inclinacion * 0.36f, giroPecho * 0.55f, 0f),
                Cuello = new Vector3(-inclinacion * 0.35f + cabezaPitch * 0.35f, cabezaYaw * 0.35f, 0f),
                Cabeza = new Vector3(-inclinacion * 0.40f + cabezaPitch * 0.65f, cabezaYaw * 0.65f, 0f),
                HombroD = Vector3.zero, BrazoD = Vector3.zero, AntebrazoD = Vector3.zero, ManoD = Vector3.zero,
                HombroI = Vector3.zero, BrazoI = Vector3.zero, AntebrazoI = Vector3.zero, ManoI = Vector3.zero,
                MusloD = new Vector3(-7f, 6f, 4f), PiernaD = new Vector3(11f, 0f, 0f), PieD = new Vector3(-4f, 6f, 0f),
                MusloI = new Vector3(-5f, -6f, -4f), PiernaI = new Vector3(8f, 0f, 0f), PieI = new Vector3(-3f, -6f, 0f),
            };
        }
    }
}
