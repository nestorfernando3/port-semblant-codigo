using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mundo4
{
    /// <summary>
    /// Pinta en el suelo de Ciudad Alta los nombres que el grupo sostiene al caminar
    /// (trazos orgánicos a pincel) frente a las firmas idénticas que imprime la Silueta
    /// alrededor de la placa (sellos rectangulares planos en tinta impresa).
    /// Usa un pool fijo reutilizable para mantener la mediana de fotograma por debajo de 8 ms.
    /// </summary>
    public sealed class PintorSueloCiudadAlta : MonoBehaviour
    {
        const int CapacidadPool = LogicaJuegoCiudadAlta.MaxTrazosSuelo + 4;

        sealed class PiezaSuelo
        {
            public int IdTrazo;
            public bool EsImpreso;
            public GameObject Raiz;
            public MeshRenderer RendererPlaca;
            public MeshRenderer RendererHalo;
        }

        [SerializeField] Material matPintadoBanc12;
        [SerializeField] Material matPintadoMirador;
        [SerializeField] Material matPintadoGrue407;
        [SerializeField] Material matPintadoGarua;
        [SerializeField] Material matPintadoPortSemblant;
        [SerializeField] Material matPintadoLaOtraOrilla;
        [SerializeField] Material matPintadoProduit;
        [SerializeField] Material matPintadoCanaSal;
        [SerializeField] Material matImpresoFirma;
        [SerializeField] Material matTintaBase;

        readonly List<PiezaSuelo> pool = new(CapacidadPool);
        readonly Dictionary<int, PiezaSuelo> activasPorId = new(CapacidadPool);
        static readonly RaycastHit[] BufferRayosSuelo = new RaycastHit[24];
        MaterialPropertyBlock bloque;
        Material matHaloPintado;
        Material matMarcoImpreso;
        Transform contenedor;

        public int CantidadTrazosPintadosVisibles => ContarVisibles(impreso: false);
        public int CantidadFirmasImpresasVisibles => ContarVisibles(impreso: true);

        public void PrepararMateriales(
            Material banc12, Material mirador, Material grue407, Material garua,
            Material portSemblant, Material laOtraOrilla, Material produit, Material canaSal,
            Material impresoFirma, Material tintaBase)
        {
            matPintadoBanc12 = banc12;
            matPintadoMirador = mirador;
            matPintadoGrue407 = grue407;
            matPintadoGarua = garua;
            matPintadoPortSemblant = portSemblant;
            matPintadoLaOtraOrilla = laOtraOrilla;
            matPintadoProduit = produit;
            matPintadoCanaSal = canaSal;
            matImpresoFirma = impresoFirma;
            matTintaBase = tintaBase;
        }

        void OnDestroy()
        {
            if (matHaloPintado) Destroy(matHaloPintado);
            if (matMarcoImpreso) Destroy(matMarcoImpreso);
        }

        void AsegurarPool()
        {
            if (contenedor) return;
            var go = new GameObject("SueloPintadoCiudadAlta");
            go.transform.SetParent(transform, false);
            contenedor = go.transform;

            Shader shImpreso = Shader.Find("PortSemblant/Impreso");
            if (!shImpreso) shImpreso = Shader.Find("Universal Render Pipeline/Unlit");
            if (shImpreso)
            {
                matMarcoImpreso = new Material(shImpreso) { name = "M4_MarcoFirmaImpresa_RT" };
                if (matMarcoImpreso.HasProperty("_BaseColor"))
                    matMarcoImpreso.SetColor("_BaseColor", new Color(0.76f, 0.14f, 0.16f, 1f)); // carmín impreso
                if (matMarcoImpreso.HasProperty("_Color"))
                    matMarcoImpreso.SetColor("_Color", new Color(0.76f, 0.14f, 0.16f, 1f));
            }

            Shader shGrisalla = Shader.Find("PortSemblant/Grisalla");
            if (!shGrisalla) shGrisalla = shImpreso;
            if (shGrisalla)
            {
                matHaloPintado = new Material(shGrisalla) { name = "M4_HaloTrazoPintado_RT" };
                if (matHaloPintado.HasProperty("_Valor")) matHaloPintado.SetFloat("_Valor", 0.22f);
                if (matHaloPintado.HasProperty("_Pigmento")) matHaloPintado.SetFloat("_Pigmento", 0f);
                if (matHaloPintado.HasProperty("_ColorPropio"))
                    matHaloPintado.SetColor("_ColorPropio", new Color(0.14f, 0.14f, 0.17f, 0.92f));
            }

            for (int i = 0; i < CapacidadPool; i++)
            {
                var raiz = new GameObject("TrazoSuelo_" + i);
                raiz.transform.SetParent(contenedor, false);

                // Placa principal sobre el suelo.
                GameObject placa = GameObject.CreatePrimitive(PrimitiveType.Quad);
                placa.name = "Placa";
                Destroy(placa.GetComponent<Collider>());
                placa.transform.SetParent(raiz.transform, false);
                placa.transform.localPosition = new Vector3(0f, 0.026f, 0f);
                placa.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var mrPlaca = placa.GetComponent<MeshRenderer>();
                mrPlaca.shadowCastingMode = ShadowCastingMode.Off;
                mrPlaca.receiveShadows = false;

                // Halo/marco inferior para distinguir en 320 px grises pincelada orgánica vs sello rígido impreso.
                GameObject halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                halo.name = "Marco";
                Destroy(halo.GetComponent<Collider>());
                halo.transform.SetParent(raiz.transform, false);
                halo.transform.localPosition = new Vector3(0f, 0.018f, 0f);
                halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var mrHalo = halo.GetComponent<MeshRenderer>();
                mrHalo.shadowCastingMode = ShadowCastingMode.Off;
                mrHalo.receiveShadows = false;

                raiz.SetActive(false);
                pool.Add(new PiezaSuelo
                {
                    IdTrazo = -1,
                    Raiz = raiz,
                    RendererPlaca = mrPlaca,
                    RendererHalo = mrHalo,
                });
            }
        }

        static readonly int IdValor = Shader.PropertyToID("_Valor");
        readonly HashSet<int> bufferVigentes = new();

        public void Sincronizar(IReadOnlyList<TrazoSueloCiudadAlta> trazos)
        {
            AsegurarPool();

            // Marca cuáles siguen vigentes.
            bufferVigentes.Clear();
            if (trazos != null)
            {
                for (int i = 0; i < trazos.Count; i++)
                    if (trazos[i] != null) bufferVigentes.Add(trazos[i].id);
            }

            // Libera piezas ya borradas (p. ej. firmas de la Silueta cubiertas por voces distintas).
            for (int i = 0; i < pool.Count; i++)
            {
                PiezaSuelo p = pool[i];
                if (p.IdTrazo >= 0 && !bufferVigentes.Contains(p.IdTrazo))
                {
                    activasPorId.Remove(p.IdTrazo);
                    p.IdTrazo = -1;
                    p.Raiz.SetActive(false);
                }
            }

            if (trazos == null) return;
            bool altoContraste = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;

            for (int i = 0; i < trazos.Count; i++)
            {
                TrazoSueloCiudadAlta t = trazos[i];
                if (t == null) continue;
                if (activasPorId.ContainsKey(t.id)) continue;

                PiezaSuelo libre = BuscarLibre();
                if (libre == null) break;

                float ySuelo = MuestrearAlturaSuelo(t.x, t.z);
                libre.IdTrazo = t.id;
                libre.EsImpreso = t.esImpresoSilueta;
                libre.Raiz.transform.position = new Vector3(t.x, ySuelo, t.z);

                if (t.esImpresoSilueta)
                {
                    // Sello impreso rígido, siempre alineado a 0 grados (mecánico, idéntico, carmín/crema/negro).
                    libre.Raiz.transform.rotation = Quaternion.identity;
                    libre.RendererPlaca.transform.localScale = new Vector3(1.50f, 0.54f, 1f);
                    libre.RendererHalo.transform.localScale = new Vector3(1.68f, 0.68f, 1f);
                    libre.RendererHalo.gameObject.SetActive(true);
                    libre.RendererPlaca.sharedMaterial = matImpresoFirma ? matImpresoFirma : matMarcoImpreso;
                    libre.RendererHalo.sharedMaterial = matMarcoImpreso ? matMarcoImpreso : matTintaBase;
                }
                else
                {
                    // Pincelada viva del grupo: ligera rotación orgánica según id y escala equilibrada sobre la piedra,
                    // sin marco rígido exterior para distinguirla al instante de los sellos impresos de la Silueta.
                    float ang = (((t.id * 37) % 29) - 14) * 1.15f;
                    float factorVoces = Mathf.Clamp(0.92f + t.vocesDistintasAlPintar * 0.09f, 0.96f, 1.22f);
                    libre.Raiz.transform.rotation = Quaternion.Euler(0f, ang, 0f);
                    libre.RendererPlaca.transform.localScale = new Vector3(1.36f * factorVoces, 0.56f * factorVoces, 1f);
                    libre.RendererHalo.gameObject.SetActive(altoContraste);
                    if (altoContraste)
                    {
                        libre.RendererHalo.transform.localScale = new Vector3(1.44f * factorVoces, 0.64f * factorVoces, 1f);
                        libre.RendererHalo.sharedMaterial = matHaloPintado ? matHaloPintado : matTintaBase;
                        bloque ??= new MaterialPropertyBlock();
                        libre.RendererHalo.GetPropertyBlock(bloque);
                        bloque.SetFloat(IdValor, 0.06f);
                        libre.RendererHalo.SetPropertyBlock(bloque);
                    }
                    libre.RendererPlaca.sharedMaterial = MaterialParaNombre(t.nombre);
                }

                libre.Raiz.SetActive(true);
                activasPorId[t.id] = libre;
            }
        }

        public void LimpiarTodo()
        {
            activasPorId.Clear();
            for (int i = 0; i < pool.Count; i++)
            {
                pool[i].IdTrazo = -1;
                if (pool[i].Raiz) pool[i].Raiz.SetActive(false);
            }
        }

        PiezaSuelo BuscarLibre()
        {
            for (int i = 0; i < pool.Count; i++)
                if (pool[i].IdTrazo < 0) return pool[i];
            return null;
        }

        Material MaterialParaNombre(NombreEnDisputa nombre) => nombre switch
        {
            NombreEnDisputa.Banc12 => matPintadoBanc12 ? matPintadoBanc12 : matTintaBase,
            NombreEnDisputa.ElMirador => matPintadoMirador ? matPintadoMirador : matTintaBase,
            NombreEnDisputa.Grue407 => matPintadoGrue407 ? matPintadoGrue407 : matTintaBase,
            NombreEnDisputa.LaGarua => matPintadoGarua ? matPintadoGarua : matTintaBase,
            NombreEnDisputa.PortSemblant => matPintadoPortSemblant ? matPintadoPortSemblant : matTintaBase,
            NombreEnDisputa.LaOtraOrilla => matPintadoLaOtraOrilla ? matPintadoLaOtraOrilla : matTintaBase,
            NombreEnDisputa.ProduitDeFrance => matPintadoProduit ? matPintadoProduit : matTintaBase,
            NombreEnDisputa.CanaYSal => matPintadoCanaSal ? matPintadoCanaSal : matTintaBase,
            _ => matPintadoPortSemblant ? matPintadoPortSemblant : matTintaBase,
        };

        int ContarVisibles(bool impreso)
        {
            int n = 0;
            for (int i = 0; i < pool.Count; i++)
                if (pool[i].IdTrazo >= 0 && pool[i].EsImpreso == impreso && pool[i].Raiz.activeSelf) n++;
            return n;
        }

        public static float MuestrearAlturaSuelo(float x, float z)
        {
            // Usa la elevación conocida de las terrazas de Ciudad Alta como punto de partida e ignora
            // cuerpos de la figura, habitantes, Silueta y carteles para que ningún trazo flote.
            float yEst = z < 32.0f ? 0.0f
                : z < 54.0f ? 1.5f
                : z < 65.0f ? 3.0f
                : z < 86.0f ? 4.5f
                : z < 97.0f ? 6.0f
                : z < 126.0f ? 7.5f
                : z < 137.0f ? 9.0f
                : 10.5f;

            var rayo = new Ray(new Vector3(x, yEst + 2.5f, z), Vector3.down);
            int hits = Physics.RaycastNonAlloc(rayo, BufferRayosSuelo, 5.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float mejorY = float.NegativeInfinity;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit h = BufferRayosSuelo[i];
                Collider col = h.collider;
                if (!col || h.normal.y < 0.65f) continue;
                if (col is CharacterController) continue;
                if (col.GetComponentInParent<FiguraEterea>() != null) continue;
                if (col.GetComponentInParent<PortSemblant.Juego.HabitanteEnEscena>() != null) continue;
                if (col.GetComponentInParent<VozDeCiudadAlta>() != null) continue;
                if (col.GetComponentInParent<ElementoInteractivoCiudadAlta>() != null) continue;
                if (col.GetComponentInParent<PortSemblant.Silueta.ControladorSilueta>() != null) continue;
                if (Mathf.Abs(h.point.y - yEst) > 1.25f) continue;
                if (h.point.y > mejorY) mejorY = h.point.y;
            }
            return mejorY > float.NegativeInfinity ? mejorY : yEst;
        }
    }
}
