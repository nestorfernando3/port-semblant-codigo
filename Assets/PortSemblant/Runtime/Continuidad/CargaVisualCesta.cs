using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Continuidad
{
    /// <summary>
    /// Montaje visual reutilizable bajo una <see cref="CestaRemendada"/> existente para distinguir por forma y
    /// contraste de valor el <see cref="CargaSemanticaCesta.AtadoDeSecado"/> (paquete alto y claro con peces secos
    /// y fajas negras de cuerda) de la <see cref="CargaSemanticaCesta.CestaMojadaDesembarco"/> (banda oscura de
    /// humedad, pesca fresca volcada sobre el borde abierto, gotas y cerco húmedo en el suelo).
    /// Reutiliza únicamente los materiales <c>PortSemblant/Grisalla</c> ya presentes en <see cref="CestaRemendada"/>
    /// y acepta modelos existentes opcionales sin duplicar recursos.
    /// </summary>
    public sealed class CargaVisualCesta : MonoBehaviour
    {
        public static readonly Vector3 PuntoAtadoLocal = new(0.012f, 0.435f, 0.042f);
        public static readonly Vector3 PuntoAsaAltaLocal = new(-0.116f, 0.486f, -0.048f);
        public static readonly Vector3 PuntoBordeExteriorLocal = new(-0.146f, 0.246f, 0.010f);
        public static readonly Vector3 PuntoBordeInteriorLocal = new(0.136f, 0.246f, 0.010f);

        CestaRemendada cesta;
        Transform raizCarga;
        GameObject grupoSecado;
        GameObject grupoDesembarco;
        Transform anclaAtado;
        Transform anclaModeloSecado;
        Transform anclaModeloDesembarco;
        Transform cercoSuelo;
        GameObject mallaSecadoBase;
        GameObject mallaDesembarcoPezBase;
        GameObject instanciaModeloSecado;
        GameObject instanciaModeloDesembarco;

        Material matPalma;
        Material matPalmaOscura;
        Material matInterior;
        Material matHiloTinta;
        Material matCargaClara;
        Material matCargaMedia;

        CargaSemanticaCesta cargaActual = CargaSemanticaCesta.Ninguna;
        bool mostrarCercoSuelo = true;
        bool inicializado;

        // Mallas compartidas en memoria (una sola creación por sesión; cero duplicación entre instancias).
        static Mesh mallaPaqueteSecado;
        static Mesh mallaPecesSecos;
        static Mesh mallaFajasCuerda;
        static Mesh mallaBandaHumedad;
        static Mesh mallaLechoAgua;
        static Mesh mallaPezDesembarco;
        static Mesh mallaGotasBorde;
        static Mesh mallaCercoSuelo;

        public CargaSemanticaCesta CargaActual => cargaActual;
        public bool CercoSueloActivo => cercoSuelo && cercoSuelo.gameObject.activeSelf;
        public GameObject GrupoSecado => grupoSecado;
        public GameObject GrupoDesembarco => grupoDesembarco;
        public Transform CercoSuelo => cercoSuelo;
        public Transform AnclaAtado => anclaAtado;

        /// <summary>Punto de agarre real del lazo superior del atado de secado en espacio mundo.</summary>
        public Vector3 PuntoAtadoMundo => anclaAtado
            ? anclaAtado.position
            : (cesta ? cesta.transform.TransformPoint(PuntoAtadoLocal) : transform.TransformPoint(PuntoAtadoLocal));

        /// <summary>Cima arqueada del asa (despejada del nudo) para llevar baja la cesta mojada del desembarco.</summary>
        public Vector3 PuntoAsaAltaMundo => cesta
            ? cesta.transform.TransformPoint(PuntoAsaAltaLocal)
            : transform.TransformPoint(PuntoAsaAltaLocal);

        /// <summary>Borde exterior (-X) a la altura del labio de la cesta para agarre bilateral al pasarla.</summary>
        public Vector3 PuntoBordeExteriorMundo => cesta
            ? cesta.transform.TransformPoint(PuntoBordeExteriorLocal)
            : transform.TransformPoint(PuntoBordeExteriorLocal);

        /// <summary>Borde interior (+X) a la altura del labio de la cesta para agarre bilateral al pasarla.</summary>
        public Vector3 PuntoBordeInteriorMundo => cesta
            ? cesta.transform.TransformPoint(PuntoBordeInteriorLocal)
            : transform.TransformPoint(PuntoBordeInteriorLocal);

        /// <summary>
        /// Garantiza un único <see cref="CargaVisualCesta"/> sobre la <see cref="CestaRemendada"/> existente.
        /// </summary>
        public static CargaVisualCesta AsegurarEn(CestaRemendada cestaRemendada)
        {
            if (!cestaRemendada) throw new ArgumentNullException(nameof(cestaRemendada));
            CargaVisualCesta visual = cestaRemendada.GetComponent<CargaVisualCesta>();
            if (!visual) visual = cestaRemendada.gameObject.AddComponent<CargaVisualCesta>();
            visual.Inicializar(cestaRemendada);
            return visual;
        }

        public void Inicializar(CestaRemendada cestaRemendada)
        {
            if (!cestaRemendada) return;
            cesta = cestaRemendada;
            if (inicializado && raizCarga) return;
            inicializado = true;

            ExtraerMaterialesExistentes();
            AsegurarMallasCompartidas();
            ConstruirJerarquia();
            AplicarCarga(CargaSemanticaCesta.Ninguna, mostrarCerco: false);
        }

        /// <summary>
        /// Permite reutilizar modelos o prefabs ya cargados por la escena (por ejemplo <c>trato_atado_seco</c>
        /// o <c>trato_pesca_fresca</c>) en lugar de las mallas de respaldo, sin duplicar recursos en disco.
        /// </summary>
        public void ConfigurarModelos(GameObject plantillaAtadoSecado, GameObject plantillaPescaDesembarco)
        {
            Inicializar(cesta ? cesta : GetComponent<CestaRemendada>());

            if (instanciaModeloSecado)
            {
                DestruirSeguro(instanciaModeloSecado);
                instanciaModeloSecado = null;
            }
            if (instanciaModeloDesembarco)
            {
                DestruirSeguro(instanciaModeloDesembarco);
                instanciaModeloDesembarco = null;
            }

            if (plantillaAtadoSecado && anclaModeloSecado)
            {
                instanciaModeloSecado = InstanciarModeloSeguro(plantillaAtadoSecado, anclaModeloSecado, "ModeloAtadoSecado");
                instanciaModeloSecado.transform.SetLocalPositionAndRotation(
                    new Vector3(0.00f, 0.44f, 0.02f),
                    Quaternion.Euler(14f, 18f, -12f));
                instanciaModeloSecado.transform.localScale = Vector3.one * 0.92f;
                if (mallaSecadoBase) mallaSecadoBase.SetActive(false);
            }
            else if (mallaSecadoBase)
            {
                mallaSecadoBase.SetActive(true);
            }

            if (plantillaPescaDesembarco && anclaModeloDesembarco)
            {
                instanciaModeloDesembarco = InstanciarModeloSeguro(plantillaPescaDesembarco, anclaModeloDesembarco, "ModeloPescaDesembarco");
                instanciaModeloDesembarco.transform.SetLocalPositionAndRotation(
                    new Vector3(-0.04f, 0.25f, 0.08f),
                    Quaternion.Euler(68f, -38f, 24f));
                instanciaModeloDesembarco.transform.localScale = Vector3.one * 0.88f;
                if (mallaDesembarcoPezBase) mallaDesembarcoPezBase.SetActive(false);
            }
            else if (mallaDesembarcoPezBase)
            {
                mallaDesembarcoPezBase.SetActive(true);
            }

            AplicarCarga(cargaActual, mostrarCercoSuelo);
        }

        /// <summary>
        /// Muestra la carga semántica elegida u oculta toda carga semántica restaurando <see cref="CestaRemendada.GrupoCarga"/>.
        /// </summary>
        public void AplicarCarga(CargaSemanticaCesta carga, bool mostrarCerco = true)
        {
            if (!inicializado) Inicializar(cesta ? cesta : GetComponent<CestaRemendada>());

            cargaActual = carga;
            mostrarCercoSuelo = mostrarCerco;

            bool esSecado = carga == CargaSemanticaCesta.AtadoDeSecado;
            bool esDesembarco = carga == CargaSemanticaCesta.CestaMojadaDesembarco;

            if (grupoSecado) grupoSecado.SetActive(esSecado);
            if (grupoDesembarco) grupoDesembarco.SetActive(esDesembarco);
            if (cercoSuelo) cercoSuelo.gameObject.SetActive(esDesembarco && mostrarCerco);

            // Al mostrar una carga semántica específica oculta el bulto genérico para evitar solapes,
            // conservando intacto CestaRemendada.Estado y CestaRemiendoExtra.
            if (cesta && cesta.GrupoCarga)
            {
                bool mostrarBase = carga == CargaSemanticaCesta.Ninguna
                    && cesta.Estado == EstadoCestaRemendada.ConCarga;
                cesta.GrupoCarga.SetActive(mostrarBase);
            }
        }

        /// <summary>
        /// Mantiene el cerco húmedo horizontal sobre el suelo real bajo la cesta inclinada del desembarco.
        /// </summary>
        public void ActualizarCercoEnSuelo(float ySueloMundo)
        {
            if (!cercoSuelo || !cercoSuelo.gameObject.activeSelf || !cesta) return;
            Vector3 centroCesta = cesta.transform.position;
            cercoSuelo.position = new Vector3(centroCesta.x, ySueloMundo + 0.008f, centroCesta.z);
            cercoSuelo.rotation = Quaternion.Euler(0f, cesta.transform.eulerAngles.y, 0f);
        }

        /// <summary>Calcula los límites combinados en mundo de los renderers visibles de la carga semántica activa.</summary>
        public bool IntentarCalcularBoundsActivos(out Bounds bounds)
        {
            GameObject activo = cargaActual switch
            {
                CargaSemanticaCesta.AtadoDeSecado => grupoSecado,
                CargaSemanticaCesta.CestaMojadaDesembarco => grupoDesembarco,
                _ => null,
            };
            if (!activo || !activo.activeInHierarchy)
            {
                bounds = default;
                return false;
            }

            bool primero = true;
            bounds = default;
            MeshRenderer[] mrs = activo.GetComponentsInChildren<MeshRenderer>(false);
            for (int i = 0; i < mrs.Length; i++)
            {
                MeshRenderer mr = mrs[i];
                if (!mr || !mr.enabled) continue;
                if (cercoSuelo && mr.transform == cercoSuelo) continue;
                if (primero)
                {
                    bounds = mr.bounds;
                    primero = false;
                }
                else
                {
                    bounds.Encapsulate(mr.bounds);
                }
            }
            return !primero;
        }

        void ExtraerMaterialesExistentes()
        {
            MeshRenderer[] mrs = cesta ? cesta.GetComponentsInChildren<MeshRenderer>(true) : Array.Empty<MeshRenderer>();
            Material respaldo = null;
            for (int i = 0; i < mrs.Length; i++)
            {
                Material[] mats = mrs[i] ? mrs[i].sharedMaterials : null;
                if (mats == null) continue;
                for (int k = 0; k < mats.Length; k++)
                {
                    Material m = mats[k];
                    if (!m) continue;
                    respaldo ??= m;
                    string n = m.name;
                    if (n.IndexOf("Mat_CestaPalmaOscura", StringComparison.OrdinalIgnoreCase) >= 0) matPalmaOscura = m;
                    else if (n.IndexOf("Mat_CestaPalma", StringComparison.OrdinalIgnoreCase) >= 0) matPalma = m;
                    else if (n.IndexOf("Mat_CestaInterior", StringComparison.OrdinalIgnoreCase) >= 0) matInterior = m;
                    else if (n.IndexOf("Mat_CestaHiloTinta", StringComparison.OrdinalIgnoreCase) >= 0) matHiloTinta = m;
                    else if (n.IndexOf("Mat_CestaCargaClara", StringComparison.OrdinalIgnoreCase) >= 0) matCargaClara = m;
                    else if (n.IndexOf("Mat_CestaCargaMedia", StringComparison.OrdinalIgnoreCase) >= 0) matCargaMedia = m;
                }
            }

            matPalma ??= respaldo;
            matPalmaOscura ??= matPalma;
            matInterior ??= matPalmaOscura;
            matHiloTinta ??= matInterior;
            matCargaClara ??= matPalma;
            matCargaMedia ??= matPalmaOscura;
        }

        void ConstruirJerarquia()
        {
            Transform existente = transform.Find("CargaSemantica");
            if (existente) DestruirSeguro(existente.gameObject);

            raizCarga = new GameObject("CargaSemantica").transform;
            raizCarga.SetParent(transform, false);
            raizCarga.localPosition = Vector3.zero;
            raizCarga.localRotation = Quaternion.identity;
            raizCarga.localScale = Vector3.one;

            // 1. Atado de secado: envoltorio claro alto, dos peces secos en abanico y fajas negras de cuerda con lazo superior.
            grupoSecado = new GameObject("AtadoDeSecado");
            grupoSecado.transform.SetParent(raizCarga, false);

            CrearPieza(grupoSecado.transform, "PaqueteAtadoClaro", mallaPaqueteSecado, matCargaClara);
            mallaSecadoBase = CrearPieza(grupoSecado.transform, "PecesSecosAbanico", mallaPecesSecos, matPalmaOscura);
            CrearPieza(grupoSecado.transform, "FajasCuerdaTinta", mallaFajasCuerda, matHiloTinta);

            anclaModeloSecado = new GameObject("AnclaModeloSecado").transform;
            anclaModeloSecado.SetParent(grupoSecado.transform, false);

            anclaAtado = new GameObject("PuntoAtado").transform;
            anclaAtado.SetParent(grupoSecado.transform, false);
            anclaAtado.localPosition = PuntoAtadoLocal;

            // 2. Cesta mojada del desembarco: banda oscura de humedad inferior, agua/pesca fresca abierta sobre el borde, gotas y cerco.
            grupoDesembarco = new GameObject("CestaMojadaDesembarco");
            grupoDesembarco.transform.SetParent(raizCarga, false);

            CrearPieza(grupoDesembarco.transform, "BandaHumedadPalma", mallaBandaHumedad, matInterior);
            CrearPieza(grupoDesembarco.transform, "LechoHumedoBoca", mallaLechoAgua, matCargaMedia);
            mallaDesembarcoPezBase = CrearPieza(grupoDesembarco.transform, "PezDesembarcoBorde", mallaPezDesembarco, matCargaClara);
            CrearPieza(grupoDesembarco.transform, "GotasEscurrimiento", mallaGotasBorde, matInterior);

            GameObject goCerco = CrearPieza(grupoDesembarco.transform, "CercoHumedoSuelo", mallaCercoSuelo, matInterior);
            cercoSuelo = goCerco.transform;

            anclaModeloDesembarco = new GameObject("AnclaModeloDesembarco").transform;
            anclaModeloDesembarco.SetParent(grupoDesembarco.transform, false);

            OrigenEstable.Fijar(raizCarga.gameObject);
        }

        static GameObject CrearPieza(Transform padre, string nombre, Mesh malla, Material material)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            if (material) mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }

        static GameObject InstanciarModeloSeguro(GameObject plantilla, Transform padre, string nombre)
        {
            GameObject inst = Instantiate(plantilla, padre, false);
            inst.name = nombre;
            foreach (Collider col in inst.GetComponentsInChildren<Collider>(true))
                DestruirSeguro(col);
            foreach (Light luz in inst.GetComponentsInChildren<Light>(true))
                DestruirSeguro(luz);
            OrigenEstable.Fijar(inst);
            return inst;
        }

        static void DestruirSeguro(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        static void AsegurarMallasCompartidas()
        {
            if (!mallaPaqueteSecado) mallaPaqueteSecado = ConstruirMallaPaqueteSecado();
            if (!mallaPecesSecos) mallaPecesSecos = ConstruirMallaPecesSecos();
            if (!mallaFajasCuerda) mallaFajasCuerda = ConstruirMallaFajasCuerda();
            if (!mallaBandaHumedad) mallaBandaHumedad = ConstruirMallaBandaHumedad();
            if (!mallaLechoAgua) mallaLechoAgua = ConstruirMallaLechoAgua();
            if (!mallaPezDesembarco) mallaPezDesembarco = ConstruirMallaPezDesembarco();
            if (!mallaGotasBorde) mallaGotasBorde = ConstruirMallaGotasBorde();
            if (!mallaCercoSuelo) mallaCercoSuelo = ConstruirMallaCercoSuelo();
        }

        // ---- Construcción de mallas compartidas (solo una vez en memoria, estilo tallado/pintado de Port-Semblant) ----

        sealed class AcumuladorMalla
        {
            readonly List<Vector3> verts = new(256);
            readonly List<int> tris = new(512);

            public void AnadirOvoide(Vector3 centro, Vector3 radios, Vector3 eulerGrados, int segU = 12, int segV = 8, float ruido = 0.05f, float semilla = 1f)
            {
                Quaternion rot = Quaternion.Euler(eulerGrados);
                int idxBase = verts.Count;

                int iTop = verts.Count;
                verts.Add(centro + rot * new Vector3(0f, radios.y, 0f));

                for (int v = 1; v < segV; v++)
                {
                    float phi = Mathf.PI * v / segV;
                    float sp = Mathf.Sin(phi);
                    float cp = Mathf.Cos(phi);
                    for (int u = 0; u < segU; u++)
                    {
                        float th = 2f * Mathf.PI * u / segU;
                        float nx = sp * Mathf.Cos(th);
                        float nz = sp * Mathf.Sin(th);
                        float ny = cp;
                        float r = 1f + ruido * (0.6f * Mathf.Sin(nx * 4.1f + ny * 3.3f + semilla) + 0.4f * Mathf.Cos(nz * 3.7f - ny * 2.9f + semilla * 1.7f));
                        verts.Add(centro + rot * new Vector3(nx * radios.x * r, ny * radios.y * r, nz * radios.z * r));
                    }
                }

                int iBot = verts.Count;
                verts.Add(centro + rot * new Vector3(0f, -radios.y, 0f));

                int ring0 = idxBase + 1;
                for (int u = 0; u < segU; u++)
                {
                    int nu = (u + 1) % segU;
                    // Winding horario visto desde fuera (Unity mano izquierda).
                    AnadirTri(iTop, ring0 + nu, ring0 + u);
                }

                for (int v = 0; v < segV - 2; v++)
                {
                    int a = ring0 + v * segU;
                    int b = ring0 + (v + 1) * segU;
                    for (int u = 0; u < segU; u++)
                    {
                        int nu = (u + 1) % segU;
                        AnadirQuad(a + u, a + nu, b + nu, b + u);
                    }
                }

                int ringLast = ring0 + (segV - 2) * segU;
                for (int u = 0; u < segU; u++)
                {
                    int nu = (u + 1) % segU;
                    AnadirTri(iBot, ringLast + u, ringLast + nu);
                }
            }

            public void AnadirTubo(Vector3[] puntos, float[] radios, int lados = 7, bool cerrar = false, bool tapas = true)
            {
                if (puntos == null || puntos.Length < 2) return;
                int n = puntos.Length;
                var tangs = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    Vector3 t = cerrar
                        ? puntos[(i + 1) % n] - puntos[(i - 1 + n) % n]
                        : (i == 0 ? puntos[1] - puntos[0] : (i == n - 1 ? puntos[n - 1] - puntos[n - 2] : puntos[i + 1] - puntos[i - 1]));
                    tangs[i] = t.sqrMagnitude > 1e-6f ? t.normalized : Vector3.up;
                }

                Vector3 refV = Mathf.Abs(Vector3.Dot(tangs[0], Vector3.up)) < 0.9f ? Vector3.up : Vector3.right;
                Vector3 normal = (refV - tangs[0] * Vector3.Dot(refV, tangs[0])).normalized;
                Vector3 binormal = Vector3.Cross(tangs[0], normal).normalized;

                int baseIdx = verts.Count;
                for (int i = 0; i < n; i++)
                {
                    if (i > 0)
                    {
                        Quaternion q = Quaternion.FromToRotation(tangs[i - 1], tangs[i]);
                        normal = q * normal;
                        normal = (normal - tangs[i] * Vector3.Dot(normal, tangs[i])).normalized;
                        binormal = Vector3.Cross(tangs[i], normal).normalized;
                    }
                    float rad = radios != null && radios.Length > 0 ? radios[Mathf.Clamp(i, 0, radios.Length - 1)] : 0.01f;
                    for (int k = 0; k < lados; k++)
                    {
                        float a = 2f * Mathf.PI * k / lados;
                        verts.Add(puntos[i] + (normal * Mathf.Cos(a) + binormal * Mathf.Sin(a)) * rad);
                    }
                }

                int tramos = cerrar ? n : n - 1;
                for (int i = 0; i < tramos; i++)
                {
                    int ni = (i + 1) % n;
                    int rA = baseIdx + i * lados;
                    int rB = baseIdx + ni * lados;
                    for (int k = 0; k < lados; k++)
                    {
                        int nk = (k + 1) % lados;
                        AnadirQuad(rA + k, rA + nk, rB + nk, rB + k);
                    }
                }

                if (tapas && !cerrar)
                {
                    int c0 = verts.Count;
                    verts.Add(puntos[0]);
                    int c1 = verts.Count;
                    verts.Add(puntos[n - 1]);
                    int rLast = baseIdx + (n - 1) * lados;
                    for (int k = 0; k < lados; k++)
                    {
                        int nk = (k + 1) % lados;
                        AnadirTri(c0, baseIdx + nk, baseIdx + k);
                        AnadirTri(c1, rLast + k, rLast + nk);
                    }
                }
            }

            public void AnadirColaPez(Vector3 baseCola, Vector3 dirLargo, Vector3 dirAncho, Vector3 dirGrosor, float largo, float ancho, float grosor)
            {
                Vector3 dl = dirLargo.normalized;
                Vector3 da = dirAncho.normalized;
                Vector3 dg = dirGrosor.normalized * (grosor * 0.5f);

                Vector3 p0 = baseCola;
                Vector3 p1 = baseCola + dl * (largo * 0.95f) + da * (ancho * 0.55f);
                Vector3 p2 = baseCola + dl * (largo * 0.62f);
                Vector3 p3 = baseCola + dl * (largo * 0.95f) - da * (ancho * 0.55f);

                int f0 = verts.Count;
                verts.Add(p0 + dg); verts.Add(p1 + dg); verts.Add(p2 + dg); verts.Add(p3 + dg);
                int b0 = verts.Count;
                verts.Add(p0 - dg); verts.Add(p1 - dg); verts.Add(p2 - dg); verts.Add(p3 - dg);

                // Cara frontal y trasera (dos triángulos en V ahorquillada).
                AnadirTri(f0, f0 + 1, f0 + 2);
                AnadirTri(f0, f0 + 2, f0 + 3);
                AnadirTri(b0, b0 + 2, b0 + 1);
                AnadirTri(b0, b0 + 3, b0 + 2);
                // Borde perimetral cerrado.
                AnadirQuad(f0, b0, b0 + 1, f0 + 1);
                AnadirQuad(f0 + 1, b0 + 1, b0 + 2, f0 + 2);
                AnadirQuad(f0 + 2, b0 + 2, b0 + 3, f0 + 3);
                AnadirQuad(f0 + 3, b0 + 3, b0, f0);
            }

            public void AnadirAnilloElip(float yInf, float ySup, float rxInf, float rzInf, float rxSup, float rzSup, int segs = 20, float onda = 0.008f)
            {
                int iInf = verts.Count;
                for (int k = 0; k < segs; k++)
                {
                    float a = 2f * Mathf.PI * k / segs;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float ap = ca > 0f ? 0.91f : 1f;
                    verts.Add(new Vector3(ca * rxInf * ap, yInf, sa * rzInf));
                }
                int iSup = verts.Count;
                for (int k = 0; k < segs; k++)
                {
                    float a = 2f * Mathf.PI * k / segs;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float ap = ca > 0f ? 0.91f : 1f;
                    float yOnd = ySup + Mathf.Sin(a * 3f + 0.6f) * onda;
                    verts.Add(new Vector3(ca * rxSup * ap, yOnd, sa * rzSup));
                }

                for (int k = 0; k < segs; k++)
                {
                    int nk = (k + 1) % segs;
                    AnadirQuad(iInf + k, iInf + nk, iSup + nk, iSup + k);
                }
            }

            public void AnadirDiscoOrganico(float y, float rx, float rz, float grosor, int segs = 18, float semilla = 3f)
            {
                int cSup = verts.Count;
                verts.Add(new Vector3(0f, y + grosor, 0f));
                int rSup = verts.Count;
                for (int k = 0; k < segs; k++)
                {
                    float a = 2f * Mathf.PI * k / segs;
                    float ond = 1f + 0.14f * Mathf.Sin(a * 3f + semilla) + 0.08f * Mathf.Cos(a * 5f - semilla * 1.4f);
                    verts.Add(new Vector3(Mathf.Cos(a) * rx * ond, y + grosor, Mathf.Sin(a) * rz * ond));
                }

                int rInf = verts.Count;
                for (int k = 0; k < segs; k++)
                {
                    Vector3 p = verts[rSup + k];
                    verts.Add(new Vector3(p.x, y, p.z));
                }

                for (int k = 0; k < segs; k++)
                {
                    int nk = (k + 1) % segs;
                    AnadirTri(cSup, rSup + nk, rSup + k);
                    AnadirQuad(rInf + k, rInf + nk, rSup + nk, rSup + k);
                }
            }

            void AnadirTri(int a, int b, int c)
            {
                tris.Add(a); tris.Add(b); tris.Add(c);
            }

            void AnadirQuad(int a, int b, int c, int d)
            {
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }

            public Mesh Finalizar(string nombre)
            {
                var m = new Mesh { name = nombre };
                m.SetVertices(verts);
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        static Mesh ConstruirMallaPaqueteSecado()
        {
            var a = new AcumuladorMalla();
            // Paquete vertical compacto de tela clara sobresaliendo claramente sobre la boca (y = 0,20..0,44 m).
            a.AnadirOvoide(new Vector3(0.012f, 0.305f, 0.010f), new Vector3(0.118f, 0.132f, 0.142f), new Vector3(4f, 6f, -6f), 12, 8, 0.06f, 11f);
            // Cuello recogido del envoltorio atado en la parte alta.
            a.AnadirOvoide(new Vector3(0.016f, 0.415f, 0.032f), new Vector3(0.066f, 0.056f, 0.072f), new Vector3(8f, -10f, -4f), 10, 6, 0.07f, 17f);
            // Solapa doblada de tela clara ceñida hacia delante.
            a.AnadirOvoide(new Vector3(-0.020f, 0.275f, 0.105f), new Vector3(0.068f, 0.072f, 0.058f), new Vector3(-16f, 12f, 8f), 10, 6, 0.05f, 23f);
            return a.Finalizar("Malla_CestaAtadoPaquete");
        }

        static Mesh ConstruirMallaPecesSecos()
        {
            var a = new AcumuladorMalla();
            // Dos pescados secos aplanados asomando en V alta y angulosa sobre el atado (silueta inconfundible a 320 px).
            a.AnadirOvoide(new Vector3(-0.038f, 0.415f, -0.020f), new Vector3(0.042f, 0.112f, 0.022f), new Vector3(-8f, 16f, 18f), 10, 6, 0.05f, 31f);
            a.AnadirColaPez(
                new Vector3(-0.064f, 0.500f, -0.034f),
                new Vector3(-0.34f, 0.92f, -0.14f),
                new Vector3(0.86f, 0.30f, 0.38f),
                new Vector3(-0.18f, 0.12f, 0.95f),
                largo: 0.095f, ancho: 0.115f, grosor: 0.016f);

            a.AnadirOvoide(new Vector3(0.062f, 0.405f, -0.012f), new Vector3(0.040f, 0.106f, 0.022f), new Vector3(-6f, -14f, -20f), 10, 6, 0.05f, 37f);
            a.AnadirColaPez(
                new Vector3(0.090f, 0.488f, -0.024f),
                new Vector3(0.36f, 0.91f, -0.12f),
                new Vector3(0.86f, -0.32f, -0.34f),
                new Vector3(0.16f, 0.12f, 0.96f),
                largo: 0.090f, ancho: 0.108f, grosor: 0.016f);

            return a.Finalizar("Malla_CestaPecesSecos");
        }

        static Mesh ConstruirMallaFajasCuerda()
        {
            var a = new AcumuladorMalla();
            // Faja horizontal ceñida en el cuello del atado (contraste negro de tinta sobre el paquete claro).
            var anilloCuello = new Vector3[14];
            for (int i = 0; i < anilloCuello.Length; i++)
            {
                float ang = 2f * Mathf.PI * i / anilloCuello.Length;
                anilloCuello[i] = new Vector3(0.015f + Mathf.Cos(ang) * 0.088f, 0.392f + Mathf.Sin(ang * 2f) * 0.005f, 0.028f + Mathf.Sin(ang) * 0.096f);
            }
            a.AnadirTubo(anilloCuello, new[] { 0.0115f }, lados: 6, cerrar: true, tapas: false);

            // Faja cruzada longitudinal abrazando el paquete hasta el borde de la cesta.
            a.AnadirTubo(
                new[]
                {
                    new Vector3(0.012f, 0.242f, -0.168f),
                    new Vector3(0.014f, 0.355f, -0.132f),
                    new Vector3(0.014f, 0.442f, 0.020f),
                    new Vector3(0.010f, 0.362f, 0.155f),
                    new Vector3(0.004f, 0.244f, 0.188f),
                },
                new[] { 0.010f, 0.011f, 0.012f, 0.011f, 0.010f },
                lados: 6, cerrar: false, tapas: true);

            // Faja transversal cruzada por los costados del atado.
            a.AnadirTubo(
                new[]
                {
                    new Vector3(-0.140f, 0.246f, 0.010f),
                    new Vector3(-0.102f, 0.362f, 0.028f),
                    new Vector3(0.012f, 0.438f, 0.042f),
                    new Vector3(0.112f, 0.358f, 0.026f),
                    new Vector3(0.132f, 0.246f, 0.008f),
                },
                new[] { 0.010f, 0.011f, 0.012f, 0.011f, 0.010f },
                lados: 6, cerrar: false, tapas: true);

            // Nudo y lazo superior en PuntoAtadoLocal para que la mano contraria lo tense con contacto real.
            a.AnadirOvoide(PuntoAtadoLocal, new Vector3(0.026f, 0.022f, 0.026f), new Vector3(12f, -18f, 8f), 8, 6, 0.08f, 41f);
            a.AnadirTubo(
                new[]
                {
                    PuntoAtadoLocal,
                    PuntoAtadoLocal + new Vector3(-0.028f, 0.042f, 0.022f),
                    PuntoAtadoLocal + new Vector3(0.014f, 0.062f, 0.044f),
                    PuntoAtadoLocal + new Vector3(0.036f, 0.026f, 0.018f),
                    PuntoAtadoLocal,
                },
                new[] { 0.009f },
                lados: 5, cerrar: true, tapas: false);

            return a.Finalizar("Malla_CestaFajasCuerda");
        }

        static Mesh ConstruirMallaBandaHumedad()
        {
            var a = new AcumuladorMalla();
            // Banda oscura de palma empapada bien legible en grisalla sobre el tercio inferior exterior.
            a.AnadirAnilloElip(0.008f, 0.078f, 0.120f, 0.158f, 0.160f, 0.211f, segs: 20, onda: 0.009f);
            a.AnadirAnilloElip(0.078f, 0.148f, 0.160f, 0.211f, 0.168f, 0.224f, segs: 20, onda: 0.016f);
            // Labio superior mojado en la mitad exterior (-X) donde escurre la pesca fresca.
            a.AnadirTubo(
                new[]
                {
                    new Vector3(-0.015f, 0.256f, -0.212f),
                    new Vector3(-0.120f, 0.258f, -0.145f),
                    new Vector3(-0.164f, 0.258f, 0.000f),
                    new Vector3(-0.120f, 0.256f, 0.148f),
                    new Vector3(-0.010f, 0.254f, 0.212f),
                },
                new[] { 0.019f, 0.022f, 0.024f, 0.022f, 0.019f },
                lados: 6, cerrar: false, tapas: true);
            return a.Finalizar("Malla_CestaBandaHumedad");
        }

        static Mesh ConstruirMallaLechoAgua()
        {
            var a = new AcumuladorMalla();
            // Superficie húmeda baja asentada dentro de la boca abierta de la cesta (sin paquete alto).
            a.AnadirDiscoOrganico(0.185f, 0.132f, 0.184f, 0.024f, segs: 16, semilla: 5.2f);
            // Segundo pez más hundido en el fondo húmedo para dar volumen de pesca recién traída.
            a.AnadirOvoide(new Vector3(0.026f, 0.212f, -0.055f), new Vector3(0.058f, 0.040f, 0.108f), new Vector3(10f, 24f, -8f), 10, 6, 0.05f, 51f);
            return a.Finalizar("Malla_CestaLechoAgua");
        }

        static Mesh ConstruirMallaPezDesembarco()
        {
            var a = new AcumuladorMalla();
            // Pez grande recién desembarcado cruzando en diagonal y volcando la cola curva sobre el borde exterior abierto.
            a.AnadirOvoide(new Vector3(-0.032f, 0.242f, 0.048f), new Vector3(0.068f, 0.052f, 0.138f), new Vector3(-16f, -34f, 18f), 12, 8, 0.04f, 61f);
            // Cabeza del pez descansando hacia dentro-atrás.
            a.AnadirOvoide(new Vector3(0.038f, 0.218f, -0.046f), new Vector3(0.048f, 0.042f, 0.056f), new Vector3(-10f, -32f, 12f), 10, 6, 0.04f, 63f);
            // Cola ancha derramándose hacia fuera-delante sobre el borde (-X, +Z) para perfil bajo y abierto.
            a.AnadirColaPez(
                new Vector3(-0.106f, 0.268f, 0.146f),
                new Vector3(-0.62f, 0.16f, 0.76f),
                new Vector3(0.16f, 0.96f, -0.18f),
                new Vector3(0.76f, -0.20f, 0.61f),
                largo: 0.118f, ancho: 0.132f, grosor: 0.018f);
            // Aleta lateral arqueada sobre el lomo.
            a.AnadirColaPez(
                new Vector3(-0.025f, 0.285f, 0.028f),
                new Vector3(-0.35f, 0.85f, -0.35f),
                new Vector3(-0.42f, 0.18f, 0.88f),
                new Vector3(0.84f, 0.36f, 0.38f),
                largo: 0.062f, ancho: 0.072f, grosor: 0.012f);
            return a.Finalizar("Malla_CestaPezDesembarco");
        }

        static Mesh ConstruirMallaGotasBorde()
        {
            var a = new AcumuladorMalla();
            // Tres gotas / escurriduras oscuras colgando del borde exterior inclinado.
            a.AnadirOvoide(new Vector3(-0.168f, 0.185f, 0.088f), new Vector3(0.012f, 0.032f, 0.012f), Vector3.zero, 7, 5, 0.06f, 71f);
            a.AnadirOvoide(new Vector3(-0.172f, 0.155f, 0.015f), new Vector3(0.011f, 0.028f, 0.011f), Vector3.zero, 7, 5, 0.06f, 73f);
            a.AnadirOvoide(new Vector3(-0.145f, 0.198f, 0.152f), new Vector3(0.010f, 0.024f, 0.010f), Vector3.zero, 7, 5, 0.06f, 79f);
            return a.Finalizar("Malla_CestaGotasBorde");
        }

        static Mesh ConstruirMallaCercoSuelo()
        {
            var a = new AcumuladorMalla();
            // Cerco húmedo plano en el suelo bajo la cesta del desembarco (sin colisionador).
            a.AnadirDiscoOrganico(0.0f, 0.275f, 0.320f, 0.004f, segs: 20, semilla: 9.7f);
            // Dos goterones pequeños junto al borde exterior del cerco.
            a.AnadirOvoide(new Vector3(-0.24f, 0.002f, 0.18f), new Vector3(0.055f, 0.003f, 0.048f), Vector3.zero, 8, 4, 0.08f, 83f);
            a.AnadirOvoide(new Vector3(-0.19f, 0.002f, -0.21f), new Vector3(0.045f, 0.003f, 0.042f), Vector3.zero, 8, 4, 0.08f, 89f);
            return a.Finalizar("Malla_CestaCercoSuelo");
        }
    }
}
