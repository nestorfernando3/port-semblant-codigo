using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mundo4
{
    public enum TipoElementoInteractivoCiudadAlta
    {
        CartelEstorbo = 0,
        ReferenciaLugar = 1,
        PoloUsoBiblioteca = 2,
        PoloUsoPlaza = 3,
    }

    /// <summary>
    /// Elemento interactivo callejero de Ciudad Alta:
    /// - Cartel o pila de folletos impresos que estorba a una voz y se despeja tirando con la línea (Mercado).
    /// - Referencia física del lugar (placa, gancho de la grúa, caja gemela, atril, quiosco, caja del Mundo 2).
    /// - Polos de elección de uso en la plaza (Biblioteca y Plaza).
    /// </summary>
    public sealed class ElementoInteractivoCiudadAlta : MonoBehaviour
    {
        [SerializeField] TipoElementoInteractivoCiudadAlta tipo;
        [SerializeField] string idElemento;
        [SerializeField] string idSigno;
        [SerializeField] float radioInteraccion = 3.2f;

        bool despejadoOTocado;
        float animacionCaida;
        Vector3 posInicialLocal;
        Quaternion rotInicialLocal;
        bool guardoInicial;
        Transform piezaVisual;

        public TipoElementoInteractivoCiudadAlta Tipo => tipo;
        public string IdElemento => idElemento;
        public string IdSigno => idSigno;
        public float RadioInteraccion => radioInteraccion;
        public bool DespejadoOTocado => despejadoOTocado;
        public Vector3 PosicionMundo => transform.position;

        public void Configurar(
            TipoElementoInteractivoCiudadAlta tipoElem,
            string id,
            string signo,
            float radio = 3.2f,
            Transform visual = null)
        {
            tipo = tipoElem;
            idElemento = id;
            idSigno = signo;
            radioInteraccion = radio;
            piezaVisual = visual ? visual : transform;
            GuardarInicial();
        }

        void GuardarInicial()
        {
            if (guardoInicial || !piezaVisual) return;
            posInicialLocal = piezaVisual.localPosition;
            rotInicialLocal = piezaVisual.localRotation;
            guardoInicial = true;
        }

        public void Restablecer()
        {
            GuardarInicial();
            despejadoOTocado = false;
            animacionCaida = 0f;
            if (piezaVisual)
            {
                piezaVisual.gameObject.SetActive(true);
                piezaVisual.localPosition = posInicialLocal;
                piezaVisual.localRotation = rotInicialLocal;
            }
        }

        public void MarcarActivado(bool inmediato = false)
        {
            GuardarInicial();
            despejadoOTocado = true;
            if (tipo != TipoElementoInteractivoCiudadAlta.CartelEstorbo) return;

            if (inmediato || OpcionesDelJuego.ReducirMovimiento)
            {
                animacionCaida = 1f;
                AplicarCaidaCartel(1f);
                enabled = false;
            }
            else
            {
                animacionCaida = 0.01f;
                enabled = true;
            }
        }

        void Awake() => enabled = false;

        void Update()
        {
            if (tipo != TipoElementoInteractivoCiudadAlta.CartelEstorbo || !despejadoOTocado)
            {
                enabled = false;
                return;
            }
            if (animacionCaida >= 1f)
            {
                enabled = false;
                return;
            }

            animacionCaida = Mathf.MoveTowards(animacionCaida, 1f, Time.deltaTime * 2.4f);
            AplicarCaidaCartel(animacionCaida);
            if (animacionCaida >= 1f)
                enabled = false;
        }

        void AplicarCaidaCartel(float t)
        {
            if (!piezaVisual) return;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            piezaVisual.localPosition = Vector3.Lerp(posInicialLocal, posInicialLocal + new Vector3(0.45f, -0.78f, 0.35f), s);
            piezaVisual.localRotation = Quaternion.Slerp(rotInicialLocal, rotInicialLocal * Quaternion.Euler(84f, 18f, 14f), s);
        }

        /// <summary>
        /// Construye un cartelito/atril impreso de Le Catalogue con lámina real (nunca caja de color suelta).
        /// </summary>
        public static ElementoInteractivoCiudadAlta CrearCartelEstorboImpreso(
            Transform padre,
            string idCartel,
            string idSigno,
            Vector3 posicionMundo,
            float giroY,
            Material matLaminaImpresa,
            Material matSoporteHierro)
        {
            var go = new GameObject("CartelEstorbo_" + idCartel);
            go.transform.SetParent(padre, false);
            go.transform.SetPositionAndRotation(posicionMundo, Quaternion.Euler(0f, giroY, 0f));

            var visual = new GameObject("VisualCartel");
            visual.transform.SetParent(go.transform, false);

            // Poste fino de hierro + chapa trasera + cara frontal con lámina impresa.
            GameObject poste = GameObject.CreatePrimitive(PrimitiveType.Cube);
            poste.name = "Poste";
            Destroy(poste.GetComponent<Collider>());
            poste.transform.SetParent(visual.transform, false);
            poste.transform.localPosition = new Vector3(0f, 0.62f, -0.04f);
            poste.transform.localScale = new Vector3(0.08f, 1.24f, 0.08f);
            var mrPoste = poste.GetComponent<MeshRenderer>();
            if (matSoporteHierro) mrPoste.sharedMaterial = matSoporteHierro;
            mrPoste.shadowCastingMode = ShadowCastingMode.Off;

            GameObject chapa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chapa.name = "Bastidor";
            Destroy(chapa.GetComponent<Collider>());
            chapa.transform.SetParent(visual.transform, false);
            chapa.transform.localPosition = new Vector3(0f, 1.18f, -0.01f);
            chapa.transform.localScale = new Vector3(1.18f, 0.56f, 0.04f);
            var mrChapa = chapa.GetComponent<MeshRenderer>();
            if (matSoporteHierro) mrChapa.sharedMaterial = matSoporteHierro;
            mrChapa.shadowCastingMode = ShadowCastingMode.Off;

            GameObject caraFrente = GameObject.CreatePrimitive(PrimitiveType.Quad);
            caraFrente.name = "LaminaFrente";
            Destroy(caraFrente.GetComponent<Collider>());
            caraFrente.transform.SetParent(visual.transform, false);
            caraFrente.transform.localPosition = new Vector3(0f, 1.18f, 0.018f);
            caraFrente.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            caraFrente.transform.localScale = new Vector3(1.10f, 0.48f, 1f);
            var mrFrente = caraFrente.GetComponent<MeshRenderer>();
            if (matLaminaImpresa) mrFrente.sharedMaterial = matLaminaImpresa;
            mrFrente.shadowCastingMode = ShadowCastingMode.Off;

            GameObject caraDorso = GameObject.CreatePrimitive(PrimitiveType.Quad);
            caraDorso.name = "LaminaDorso";
            Destroy(caraDorso.GetComponent<Collider>());
            caraDorso.transform.SetParent(visual.transform, false);
            caraDorso.transform.localPosition = new Vector3(0f, 1.18f, -0.036f);
            caraDorso.transform.localRotation = Quaternion.identity;
            caraDorso.transform.localScale = new Vector3(1.10f, 0.48f, 1f);
            var mrDorso = caraDorso.GetComponent<MeshRenderer>();
            if (matLaminaImpresa) mrDorso.sharedMaterial = matLaminaImpresa;
            mrDorso.shadowCastingMode = ShadowCastingMode.Off;

            var comp = go.AddComponent<ElementoInteractivoCiudadAlta>();
            comp.Configurar(TipoElementoInteractivoCiudadAlta.CartelEstorbo, idCartel, idSigno, 3.2f, visual.transform);
            return comp;
        }
    }
}
