using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Silueta
{
    /// <summary>
    /// Visuales impresos auxiliares en escena para cada modo de la Silueta (huellas idénticas en M2,
    /// banda de recorte en M3, sellos de firma idénticos en M4 y eco plano retrasado en M5).
    /// Todo se agrupa en piscinas sin asignaciones por fotograma y usa exclusivamente <c>PortSemblant/Impreso</c>
    /// y las cuatro tintas de <see cref="PaletaImpresa"/>, sin flechas.
    /// </summary>
    public sealed class VisualesModoSilueta : MonoBehaviour
    {
        const int PoolHuellas = ComportamientoSiluetaAlmacenes.MaximoHuellasSimultaneas;
        const int PoolFirmas = 24;

        CuerpoImpresoSilueta cuerpo;
        Transform raizVisuales;

        Transform grupoHuellas;
        readonly Transform[] instanciasHuellas = new Transform[PoolHuellas];

        Transform grupoRecorte;
        Transform barraRecorteCarmin;
        Transform barraRecorteNegro;
        Transform barraRecorteCrema;

        Transform grupoFirmas;
        readonly Transform[] instanciasFirmas = new Transform[PoolFirmas];

        Transform grupoEco;
        Transform sombraEco;

        Mesh mallaSelloHuella;
        Mesh mallaBordeHuella;
        Mesh mallaDiscoFirma;
        Mesh mallaAroFirma;
        Mesh mallaCajaUnitaria;
        Mesh mallaEcoTunica;
        Mesh mallaEcoTunicaBorde;
        Mesh mallaEcoAro;
        Mesh mallaEcoAroBorde;

        bool inicializado;
        bool visibles = true;

        public bool Visibles
        {
            get => visibles;
            set
            {
                visibles = value;
                if (raizVisuales && raizVisuales.gameObject.activeSelf != visibles)
                    raizVisuales.gameObject.SetActive(visibles);
            }
        }

        public void Preparar(CuerpoImpresoSilueta cuerpoReferencia)
        {
            cuerpo = cuerpoReferencia;
            if (inicializado || !cuerpo) return;
            cuerpo.AsegurarConstruido();
            inicializado = true;

            raizVisuales = new GameObject("VisualesModoSilueta").transform;
            raizVisuales.SetParent(transform.parent, false);

            mallaSelloHuella = CrearMallaPlanaSuelo("Silueta_HuellaInterior", 0.17f, 0.34f);
            mallaBordeHuella = CrearMallaPlanaSuelo("Silueta_HuellaBorde", 0.22f, 0.40f);
            mallaDiscoFirma = MallasSilueta.CrearDisco("Silueta_FirmaDisco", 0.34f, 0.018f, 24);
            mallaDiscoFirma.hideFlags = HideFlags.HideAndDontSave;
            mallaAroFirma = MallasSilueta.CrearAroCerrado("Silueta_FirmaAro", 0.33f, 0.41f, 0.022f, 24);
            mallaAroFirma.hideFlags = HideFlags.HideAndDontSave;
            mallaCajaUnitaria = CrearCajaUnitaria("Silueta_BarraRecorte");
            mallaEcoTunica = MallasSilueta.CrearMallaContornoTunica(0.010f, 0.022f);
            mallaEcoTunica.hideFlags = HideFlags.HideAndDontSave;
            mallaEcoTunicaBorde = MallasSilueta.CrearMallaContornoTunica(0.026f, 0.014f);
            mallaEcoTunicaBorde.hideFlags = HideFlags.HideAndDontSave;
            mallaEcoAro = MallasSilueta.CrearAroCerrado("Silueta_EcoAro", 0.122f, 0.200f, 0.024f, 28);
            mallaEcoAro.hideFlags = HideFlags.HideAndDontSave;
            mallaEcoAroBorde = MallasSilueta.CrearAroCerrado("Silueta_EcoAroBorde", 0.106f, 0.218f, 0.016f, 28);
            mallaEcoAroBorde.hideFlags = HideFlags.HideAndDontSave;

            ConstruirPoolHuellas();
            ConstruirBarraRecorte();
            ConstruirPoolFirmas();
            ConstruirEcoVisual();
            OcultarTodo();
        }

        public void OcultarTodo()
        {
            if (grupoHuellas) grupoHuellas.gameObject.SetActive(false);
            if (grupoRecorte) grupoRecorte.gameObject.SetActive(false);
            if (grupoFirmas) grupoFirmas.gameObject.SetActive(false);
            if (grupoEco) grupoEco.gameObject.SetActive(false);
        }

        public void SincronizarAlmacenes(IReadOnlyList<HuellaImpresaSilueta> huellas, bool contrasteAlto)
        {
            if (!inicializado || !visibles) return;
            OcultarSalvo(grupoHuellas);
            if (!grupoHuellas) return;

            int count = huellas != null ? Mathf.Min(huellas.Count, PoolHuellas) : 0;
            for (int i = 0; i < PoolHuellas; i++)
            {
                Transform t = instanciasHuellas[i];
                if (!t) continue;
                if (i < count)
                {
                    HuellaImpresaSilueta h = huellas[i];
                    t.gameObject.SetActive(true);
                    t.position = new Vector3(h.Posicion.x, h.Posicion.y + 0.024f, h.Posicion.z);
                    t.rotation = Quaternion.Euler(0f, h.AnguloGrados, 0f);
                    // Todas idénticas en proporción; solo se desvanecen al secarse acercándose a cero al final.
                    float escala = h.Intensidad > 0.2f ? 1f : Mathf.Lerp(0.35f, 1f, h.Intensidad / 0.2f);
                    float boost = contrasteAlto ? 1.12f : 1f;
                    t.localScale = new Vector3(escala * boost, 1f, escala * boost);
                }
                else if (t.gameObject.activeSelf)
                {
                    t.gameObject.SetActive(false);
                }
            }
        }

        public void SincronizarPasaje(EstadoRecorteMarco recorte, bool contrasteAlto)
        {
            if (!inicializado || !visibles) return;
            OcultarSalvo(grupoRecorte);
            if (!grupoRecorte) return;

            if (!recorte.Activo)
            {
                grupoRecorte.gameObject.SetActive(false);
                return;
            }

            grupoRecorte.gameObject.SetActive(true);
            RectMarcoCalle orig = recorte.MarcoOriginal;
            bool lateral = recorte.Lado == LadoDeMarco.Izquierdo || recorte.Lado == LadoDeMarco.Derecho;
            float largoBarra = lateral ? orig.Alto : orig.Ancho;
            float profundidadRecorte = (lateral ? orig.Ancho : orig.Alto) * recorte.FraccionRecorte;

            Vector3 normalHaciaAfuera = recorte.Lado switch
            {
                LadoDeMarco.Izquierdo => -orig.EjeDerecho,
                LadoDeMarco.Derecho => orig.EjeDerecho,
                LadoDeMarco.Superior => orig.EjeProfundidad,
                LadoDeMarco.Inferior => -orig.EjeProfundidad,
                _ => orig.EjeDerecho,
            };

            Vector3 centroFranja = recorte.PuntoBordeMundo + normalHaciaAfuera * (profundidadRecorte * 0.5f);
            Quaternion rot = Quaternion.LookRotation(lateral ? orig.EjeProfundidad : orig.EjeDerecho, Vector3.up);

            grupoRecorte.SetPositionAndRotation(new Vector3(centroFranja.x, orig.Centro.y + 0.032f, centroFranja.z), rot);
            float anchoCarmin = Mathf.Max(0.14f, profundidadRecorte);
            barraRecorteCarmin.localScale = new Vector3(anchoCarmin, 0.022f, largoBarra);
            barraRecorteNegro.localPosition = new Vector3((recorte.Lado == LadoDeMarco.Derecho || recorte.Lado == LadoDeMarco.Superior ? -0.5f : 0.5f) * anchoCarmin, 0.012f, 0f);
            barraRecorteNegro.localScale = new Vector3(contrasteAlto ? 0.14f : 0.09f, 0.028f, largoBarra + 0.06f);
            barraRecorteCrema.localPosition = new Vector3(0f, 0.014f, 0f);
            barraRecorteCrema.localScale = new Vector3(anchoCarmin * 0.36f, 0.020f, largoBarra * 0.88f);
        }

        public void SincronizarCiudadAlta(IReadOnlyList<FirmaImpresaSilueta> firmas, bool contrasteAlto)
        {
            if (!inicializado || !visibles) return;
            OcultarSalvo(grupoFirmas);
            if (!grupoFirmas) return;

            int count = firmas != null ? Mathf.Min(firmas.Count, PoolFirmas) : 0;
            float esc = contrasteAlto ? 1.12f : 1f;
            for (int i = 0; i < PoolFirmas; i++)
            {
                Transform t = instanciasFirmas[i];
                if (!t) continue;
                if (i < count)
                {
                    FirmaImpresaSilueta f = firmas[i];
                    t.gameObject.SetActive(true);
                    t.position = new Vector3(f.Posicion.x, f.Posicion.y + 0.025f, f.Posicion.z);
                    t.rotation = Quaternion.Euler(90f, f.AnguloGrados, 0f);
                    t.localScale = Vector3.one * esc;
                }
                else if (t.gameObject.activeSelf)
                {
                    t.gameObject.SetActive(false);
                }
            }
        }

        public void SincronizarBarrioViejo(Vector3 posicionSilueta, Vector3 direccion, bool tieneEco, bool enHueco, bool chocoCopia, bool contrasteAlto)
        {
            if (!inicializado || !visibles) return;
            OcultarSalvo(grupoEco);
            if (!grupoEco || !sombraEco) return;

            bool mostrar = tieneEco && !enHueco;
            grupoEco.gameObject.SetActive(mostrar);
            if (!mostrar) return;

            Vector3 dir = new Vector3(direccion.x, 0f, direccion.z);
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            dir.Normalize();

            // Doble lámina impresa rezagada 0,32 m detrás de la Silueta para hacer visible el eco incluso en imagen quieta.
            float separacion = chocoCopia ? 0.14f : 0.34f;
            sombraEco.position = posicionSilueta - dir * separacion;
            sombraEco.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0f, -90f, 0f);
            sombraEco.localScale = Vector3.one * (contrasteAlto ? 1.04f : 0.96f);
        }

        void OnDestroy()
        {
            if (raizVisuales) DestruirSeguro(raizVisuales.gameObject);
            DestruirMalla(mallaSelloHuella);
            DestruirMalla(mallaBordeHuella);
            DestruirMalla(mallaDiscoFirma);
            DestruirMalla(mallaAroFirma);
            DestruirMalla(mallaCajaUnitaria);
            DestruirMalla(mallaEcoTunica);
            DestruirMalla(mallaEcoTunicaBorde);
            DestruirMalla(mallaEcoAro);
            DestruirMalla(mallaEcoAroBorde);
        }

        void OcultarSalvo(Transform activo)
        {
            if (grupoHuellas) grupoHuellas.gameObject.SetActive(grupoHuellas == activo);
            if (grupoRecorte) grupoRecorte.gameObject.SetActive(grupoRecorte == activo);
            if (grupoFirmas) grupoFirmas.gameObject.SetActive(grupoFirmas == activo);
            if (grupoEco) grupoEco.gameObject.SetActive(grupoEco == activo);
        }

        void ConstruirPoolHuellas()
        {
            grupoHuellas = new GameObject("HuellasImpresas_M2").transform;
            grupoHuellas.SetParent(raizVisuales, false);

            for (int i = 0; i < PoolHuellas; i++)
            {
                var h = new GameObject("HuellaImpresa_" + i).transform;
                h.SetParent(grupoHuellas, false);
                AnadirPieza("BordeCrema", h, mallaBordeHuella, cuerpo.MaterialCrema, Vector3.zero);
                AnadirPieza("SelloNegro", h, mallaSelloHuella, cuerpo.MaterialNegro, new Vector3(0f, 0.004f, 0f));
                Transform barra = AnadirPieza("MarcaCarmin", h, mallaCajaUnitaria, cuerpo.MaterialCarmin, new Vector3(0f, 0.009f, 0.05f));
                barra.localScale = new Vector3(0.12f, 0.006f, 0.06f);
                h.gameObject.SetActive(false);
                instanciasHuellas[i] = h;
            }
        }

        void ConstruirBarraRecorte()
        {
            grupoRecorte = new GameObject("RecorteMarco_M3").transform;
            grupoRecorte.SetParent(raizVisuales, false);
            barraRecorteCarmin = AnadirPieza("FranjaCarmin", grupoRecorte, mallaCajaUnitaria, cuerpo.MaterialCarmin, Vector3.zero);
            barraRecorteNegro = AnadirPieza("FiloNegro", grupoRecorte, mallaCajaUnitaria, cuerpo.MaterialNegro, Vector3.zero);
            barraRecorteCrema = AnadirPieza("BandaCrema", grupoRecorte, mallaCajaUnitaria, cuerpo.MaterialCrema, Vector3.zero);
        }

        void ConstruirPoolFirmas()
        {
            grupoFirmas = new GameObject("FirmasImpresas_M4").transform;
            grupoFirmas.SetParent(raizVisuales, false);

            for (int i = 0; i < PoolFirmas; i++)
            {
                var f = new GameObject("FirmaImpresa_" + i).transform;
                f.SetParent(grupoFirmas, false);
                AnadirPieza("AroNegro", f, mallaAroFirma, cuerpo.MaterialNegro, Vector3.zero);
                AnadirPieza("FondoCrema", f, mallaDiscoFirma, cuerpo.MaterialCrema, new Vector3(0f, 0f, -0.002f));
                Transform sello = AnadirPieza("RubricaCarmin", f, mallaCajaUnitaria, cuerpo.MaterialCarmin, new Vector3(0f, 0f, -0.012f));
                sello.localScale = new Vector3(0.42f, 0.11f, 0.008f);
                f.gameObject.SetActive(false);
                instanciasFirmas[i] = f;
            }
        }

        void ConstruirEcoVisual()
        {
            grupoEco = new GameObject("EcoImpreso_M5").transform;
            grupoEco.SetParent(raizVisuales, false);
            sombraEco = new GameObject("DobleLaminaEco").transform;
            sombraEco.SetParent(grupoEco, false);
            AnadirPieza("EcoTunicaBordeNegro", sombraEco, mallaEcoTunicaBorde, cuerpo.MaterialNegro, Vector3.zero);
            AnadirPieza("EcoTunicaCrema", sombraEco, mallaEcoTunica, cuerpo.MaterialCrema, Vector3.zero);
            AnadirPieza("EcoAroBordeNegro", sombraEco, mallaEcoAroBorde, cuerpo.MaterialNegro, new Vector3(0f, 1.735f, 0f));
            AnadirPieza("EcoAroMostaza", sombraEco, mallaEcoAro, cuerpo.MaterialMostaza, new Vector3(0f, 1.735f, 0f));
        }

        static Transform AnadirPieza(string nombre, Transform padre, Mesh malla, Material mat, Vector3 pos)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        static Mesh CrearMallaPlanaSuelo(string nombre, float anchoX, float largoZ)
        {
            float hx = anchoX * 0.5f;
            float hz = largoZ * 0.5f;
            // Suela impresa octogonal simétrica (claramente mecánica y repetitiva, sin flechas).
            Vector2[] contorno =
            {
                new(-hx * 0.72f, -hz),
                new( hx * 0.72f, -hz),
                new( hx,         -hz * 0.65f),
                new( hx,          hz * 0.65f),
                new( hx * 0.72f,  hz),
                new(-hx * 0.72f,  hz),
                new(-hx,          hz * 0.65f),
                new(-hx,         -hz * 0.65f),
            };
            Mesh vertical = MallasSilueta.CrearLaminaPoligono(nombre, contorno, 0.014f);
            Vector3[] v = vertical.vertices;
            Vector3[] n = vertical.normals;
            // Rotación propia de +90 grados sobre X (determinante +1): conserva las normales hacia fuera.
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = new Vector3(v[i].x, -v[i].z, v[i].y);
                n[i] = new Vector3(n[i].x, -n[i].z, n[i].y);
            }
            vertical.vertices = v;
            vertical.normals = n;
            vertical.RecalculateBounds();
            vertical.hideFlags = HideFlags.HideAndDontSave;
            return vertical;
        }

        static Mesh CrearCajaUnitaria(string nombre)
        {
            Vector2[] cuad =
            {
                new(-0.5f, -0.5f),
                new( 0.5f, -0.5f),
                new( 0.5f,  0.5f),
                new(-0.5f,  0.5f),
            };
            Mesh m = MallasSilueta.CrearLaminaPoligono(nombre, cuad, 1f);
            m.hideFlags = HideFlags.HideAndDontSave;
            return m;
        }

        static void DestruirMalla(Mesh m) => DestruirSeguro(m);

        static void DestruirSeguro(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
