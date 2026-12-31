using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant
{
    /// <summary>
    /// Recorrido escalable en superficie (fachada y cornisa) para la mancha de tinta.
    /// Contrato compartido con el encargo 58: <see cref="Id"/>, <see cref="Puntos"/> y <see cref="Configurar"/>.
    /// Genera automáticamente la veta de pigmento vivo y tinta húmeda que lo señala en la pared.
    /// </summary>
    [ExecuteAlways]
    public class CaminoDeTinta : MonoBehaviour
    {
        public const string RutaMaterialVeta = "Tinta/VetaDeTinta";
        const float RadioEsquina = 0.16f;
        const float DesplazamientoSuperficie = 0.020f;
        const float PasoMuestra = 0.22f;

        static readonly List<CaminoDeTinta> activos = new();
        static readonly int IdPigmentoVeta = Shader.PropertyToID("_PigmentoVeta");
        static readonly int IdCercania = Shader.PropertyToID("_Cercania");
        static readonly int IdSemilla = Shader.PropertyToID("_Semilla");
        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");
        const float OpacidadDefecto = 0.94f;

        [SerializeField] string id;
        [SerializeField] Transform[] puntos = Array.Empty<Transform>();
        [SerializeField] float ancho = 0.5f;
        [SerializeField] Transform llegadaAbajo;
        [SerializeField] Transform llegadaArriba;
        [SerializeField] Color pigmentoVeta = new(0.14f, 0.56f, 0.68f, 1f);

        struct Muestra
        {
            public float Distancia;
            public Vector3 Posicion;
            public Vector3 Normal;
            public Vector3 Tangente;
        }

        readonly List<Muestra> muestras = new();
        readonly RaycastHit[] impactos = new RaycastHit[12];
        Mesh mallaVeta;
        MeshFilter filtroVeta;
        MeshRenderer renderVeta;
        MaterialPropertyBlock bloqueVeta;
        float longitudTotal;
        float cercaniaActual;
        float atenuacionVista = 1f;
        int huellaPuntos;
        int frameUltimaHuella = -1;
        float semillaVetaCache = -1f;
        Vector3 baseAbajoCache;
        Vector3 llegadaAbajoCache;
        bool tieneCacheAbajo;
        Vector3 baseArribaCache;
        Vector3 llegadaArribaCache;
        bool tieneCacheArriba;

        public static IReadOnlyList<CaminoDeTinta> Activos => activos;

        public string Id
        {
            get => string.IsNullOrEmpty(id) ? name : id;
            set => id = value;
        }

        public IReadOnlyList<Transform> Puntos => puntos;
        public float Ancho => Mathf.Max(0.18f, ancho);
        public Transform LlegadaAbajo => llegadaAbajo;
        public Transform LlegadaArriba => llegadaArriba;
        public float LongitudTotal
        {
            get
            {
                AsegurarMuestras();
                return longitudTotal;
            }
        }

        public bool EsValido => puntos != null && puntos.Length >= 2 && LongitudTotal > 0.15f;
        public MeshRenderer RenderVeta => renderVeta;
        public float AtenuacionVista => atenuacionVista;

        public void Configurar(string id, Transform[] puntos, Transform abajo, Transform arriba, float ancho)
        {
            this.id = id;
            this.puntos = puntos ?? Array.Empty<Transform>();
            llegadaAbajo = abajo;
            llegadaArriba = arriba;
            this.ancho = Mathf.Max(0.18f, ancho);
            huellaPuntos = 0;
            frameUltimaHuella = -1;
            semillaVetaCache = -1f;
            tieneCacheAbajo = false;
            tieneCacheArriba = false;
            ReconstruirRecorridoYVeta();
        }

        public void FijarPigmento(Color color)
        {
            pigmentoVeta = color;
            AplicarPropiedadesVeta();
        }

        public void FijarCercania(float intensidad)
        {
            float v = Mathf.Clamp01(intensidad);
            if (Mathf.Abs(v - cercaniaActual) < 0.005f) return;
            cercaniaActual = v;
            AplicarPropiedadesVeta();
        }

        /// <summary>
        /// Atenúa temporalmente la opacidad de la veta (0..1) cuando tapa un cartel o habitante en alcance,
        /// conservando su presencia y restaurándola al 100 % en cuanto deja de estorbar.
        /// </summary>
        public void FijarAtenuacionVista(float factor)
        {
            float v = Mathf.Clamp01(factor);
            if (Mathf.Abs(v - atenuacionVista) < 0.004f) return;
            atenuacionVista = v;
            AplicarPropiedadesVeta();
        }

        void OnEnable()
        {
            if (!activos.Contains(this)) activos.Add(this);
            atenuacionVista = 1f;
            frameUltimaHuella = -1;
            tieneCacheAbajo = false;
            tieneCacheArriba = false;
            ReconstruirRecorridoYVeta();
        }

        void OnDisable()
        {
            atenuacionVista = 1f;
            AplicarPropiedadesVeta();
            activos.Remove(this);
        }

        void OnDestroy()
        {
            activos.Remove(this);
            if (mallaVeta)
            {
                if (Application.isPlaying) Destroy(mallaVeta);
                else DestroyImmediate(mallaVeta);
                mallaVeta = null;
            }
        }

        void OnValidate()
        {
            ancho = Mathf.Max(0.18f, ancho);
            huellaPuntos = 0;
            frameUltimaHuella = -1;
            semillaVetaCache = -1f;
            tieneCacheAbajo = false;
            tieneCacheArriba = false;
        }

        /// <summary>Evalúa posición en superficie, normal saliente y tangente (hacia arriba) a una distancia s.</summary>
        public void Evaluar(float distancia, out Vector3 posicion, out Vector3 normal, out Vector3 tangente)
        {
            AsegurarMuestras();
            if (muestras.Count == 0)
            {
                posicion = transform.position;
                normal = transform.forward;
                tangente = Vector3.up;
                return;
            }
            if (muestras.Count == 1)
            {
                Muestra m0 = muestras[0];
                posicion = m0.Posicion;
                normal = m0.Normal;
                tangente = m0.Tangente;
                return;
            }

            float s = Mathf.Clamp(distancia, 0f, longitudTotal);
            int izq = 0;
            int der = muestras.Count - 1;
            while (izq + 1 < der)
            {
                int med = (izq + der) >> 1;
                if (muestras[med].Distancia <= s) izq = med;
                else der = med;
            }

            Muestra a = muestras[izq];
            Muestra b = muestras[der];
            float tramo = Mathf.Max(0.0001f, b.Distancia - a.Distancia);
            float t = Mathf.Clamp01((s - a.Distancia) / tramo);

            posicion = Vector3.Lerp(a.Posicion, b.Posicion, t);
            normal = Vector3.Slerp(a.Normal, b.Normal, t);
            if (normal.sqrMagnitude < 0.0001f) normal = a.Normal;
            normal.Normalize();

            tangente = Vector3.Lerp(a.Tangente, b.Tangente, t);
            tangente = Vector3.ProjectOnPlane(tangente, normal);
            if (tangente.sqrMagnitude < 0.0001f) tangente = Vector3.ProjectOnPlane(b.Posicion - a.Posicion, normal);
            if (tangente.sqrMagnitude < 0.0001f) tangente = Vector3.Cross(normal, Vector3.right);
            if (tangente.sqrMagnitude < 0.0001f) tangente = Vector3.up;
            tangente.Normalize();
        }

        /// <summary>Posición firme en el extremo inferior (arriba=false) o superior (arriba=true).</summary>
        public Vector3 PosicionLlegada(bool arriba)
        {
            if (!IntentarBaseLlegada(arriba, out Vector3 basePos))
                return transform.position;

            if (Application.isPlaying)
            {
                if (arriba)
                {
                    if (tieneCacheArriba && (basePos - baseArribaCache).sqrMagnitude < 1e-6f)
                        return llegadaArribaCache;
                    Vector3 ajustada = AjustarASueloFirme(basePos);
                    baseArribaCache = basePos;
                    llegadaArribaCache = ajustada;
                    tieneCacheArriba = true;
                    return ajustada;
                }
                else
                {
                    if (tieneCacheAbajo && (basePos - baseAbajoCache).sqrMagnitude < 1e-6f)
                        return llegadaAbajoCache;
                    Vector3 ajustada = AjustarASueloFirme(basePos);
                    baseAbajoCache = basePos;
                    llegadaAbajoCache = ajustada;
                    tieneCacheAbajo = true;
                    return ajustada;
                }
            }
            return AjustarASueloFirme(basePos);
        }

        bool IntentarBaseLlegada(bool arriba, out Vector3 basePos)
        {
            Transform objetivo = arriba ? llegadaArriba : llegadaAbajo;
            if (objetivo)
            {
                basePos = objetivo.position;
                return true;
            }

            AsegurarMuestras();
            if (muestras.Count > 0)
            {
                Muestra m = arriba ? muestras[muestras.Count - 1] : muestras[0];
                basePos = m.Posicion + m.Normal * 0.65f;
                return true;
            }
            basePos = transform.position;
            return false;
        }

        /// <summary>Comprueba si la figura está al alcance de alguno de los dos extremos del camino.</summary>
        public bool EstaAlAlcance(Vector3 posFigura, float radioHorizontal, float toleranciaVertical, out bool desdeArriba, out float distancia)
        {
            desdeArriba = false;
            distancia = float.PositiveInfinity;
            if (!EsValido) return false;

            float dAbajo = DistanciaAExtremo(posFigura, false, toleranciaVertical, radioHorizontal);
            float dArriba = DistanciaAExtremo(posFigura, true, toleranciaVertical, radioHorizontal);

            if (dAbajo <= dArriba)
            {
                distancia = dAbajo;
                desdeArriba = false;
            }
            else
            {
                distancia = dArriba;
                desdeArriba = true;
            }
            return distancia <= radioHorizontal;
        }

        /// <summary>Punto de anclaje visual del aviso en pantalla para el extremo indicado.</summary>
        public Vector3 PosicionAviso(bool arriba)
        {
            AsegurarMuestras();
            if (muestras.Count == 0) return transform.position + Vector3.up * 2.1f;
            Muestra m = arriba ? muestras[muestras.Count - 1] : muestras[0];
            Vector3 der = Vector3.Cross(m.Normal, m.Tangente);
            if (der.sqrMagnitude < 0.001f) der = Vector3.right;
            der.Normalize();
            return m.Posicion + m.Normal * 0.16f + der * 0.42f + Vector3.up * (arriba ? 0.95f : 2.05f);
        }

        /// <summary>Reconstruye el muestreo interno y la malla visual de la veta de tinta.</summary>
        public void ReconstruirRecorridoYVeta()
        {
            tieneCacheAbajo = false;
            tieneCacheArriba = false;
            frameUltimaHuella = -1;
            ConstruirMuestras();
            ReconstruirMallaVeta();
            AplicarPropiedadesVeta();
        }

        float DistanciaAExtremo(Vector3 posFigura, bool arriba, float toleranciaVertical, float radioHorizontal)
        {
            float d2 = float.PositiveInfinity;
            if (muestras.Count > 0)
            {
                Vector3 entradaPared = arriba ? muestras[muestras.Count - 1].Posicion : muestras[0].Posicion;
                d2 = DistanciaPlanoConAltura(posFigura, entradaPared, toleranciaVertical);
            }

            float d1 = float.PositiveInfinity;
            if (IntentarBaseLlegada(arriba, out Vector3 baseLlegada))
            {
                // AjustarASueloFirme no altera X ni Z y solo desplaza Y dentro de [-1,36, +0,84].
                float dx = posFigura.x - baseLlegada.x;
                float dz = posFigura.z - baseLlegada.z;
                if (dx * dx + dz * dz <= radioHorizontal * radioHorizontal
                    && Mathf.Abs(posFigura.y - baseLlegada.y) <= toleranciaVertical + 1.5f)
                {
                    Vector3 llegada = PosicionLlegada(arriba);
                    d1 = DistanciaPlanoConAltura(posFigura, llegada, toleranciaVertical);
                }
            }
            else if (muestras.Count == 0)
            {
                d1 = DistanciaPlanoConAltura(posFigura, transform.position, toleranciaVertical);
            }

            return Mathf.Min(d1, d2);
        }

        static float DistanciaPlanoConAltura(Vector3 a, Vector3 b, float toleranciaY)
        {
            if (Mathf.Abs(a.y - b.y) > toleranciaY) return float.PositiveInfinity;
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        Vector3 AjustarASueloFirme(Vector3 basePos)
        {
            int n = Physics.RaycastNonAlloc(basePos + Vector3.up * 0.8f, Vector3.down, impactos, 2.2f, ~0, QueryTriggerInteraction.Ignore);
            float mejor = float.MaxValue;
            float ySuelo = basePos.y;
            bool hallado = false;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = impactos[i];
                if (!h.collider || h.collider.isTrigger) continue;
                if (h.collider.GetComponentInParent<FiguraEterea>() != null) continue;
                if (h.normal.y < 0.6f) continue;
                if (h.distance < mejor)
                {
                    mejor = h.distance;
                    ySuelo = h.point.y;
                    hallado = true;
                }
            }
            return hallado ? new Vector3(basePos.x, ySuelo + 0.04f, basePos.z) : basePos;
        }

        void AsegurarMuestras()
        {
            if (Application.isPlaying && muestras.Count > 0 && frameUltimaHuella == Time.frameCount)
                return;
            int h = CalcularHuella();
            if (h != huellaPuntos || muestras.Count == 0)
            {
                huellaPuntos = h;
                tieneCacheAbajo = false;
                tieneCacheArriba = false;
                ConstruirMuestras();
            }
            if (Application.isPlaying)
                frameUltimaHuella = Time.frameCount;
        }

        int CalcularHuella()
        {
            if (puntos == null || puntos.Length == 0) return 0;
            int h = puntos.Length * 397;
            for (int i = 0; i < puntos.Length; i++)
            {
                Transform t = puntos[i];
                if (!t) continue;
                Vector3 p = t.position;
                Vector3 f = t.forward;
                h = unchecked(h * 31 + Mathf.RoundToInt(p.x * 100f) + Mathf.RoundToInt(p.y * 100f) * 7 + Mathf.RoundToInt(p.z * 100f) * 13);
                h = unchecked(h * 31 + Mathf.RoundToInt(f.x * 50f) + Mathf.RoundToInt(f.y * 50f) * 5 + Mathf.RoundToInt(f.z * 50f) * 11);
            }
            return h;
        }

        void ConstruirMuestras()
        {
            muestras.Clear();
            longitudTotal = 0f;
            if (puntos == null || puntos.Length < 2) return;

            var validos = new List<Transform>(puntos.Length);
            for (int i = 0; i < puntos.Length; i++)
                if (puntos[i]) validos.Add(puntos[i]);
            if (validos.Count < 2) return;

            // Suaviza únicamente las esquinas con un chaflán corto para doblar cornisas sin penetrar la pared.
            var nodosPos = new List<Vector3>(validos.Count * 3);
            var nodosNorm = new List<Vector3>(validos.Count * 3);

            nodosPos.Add(validos[0].position);
            nodosNorm.Add(NormalDe(validos[0]));

            for (int i = 1; i < validos.Count - 1; i++)
            {
                Vector3 prev = validos[i - 1].position;
                Vector3 curr = validos[i].position;
                Vector3 next = validos[i + 1].position;
                Vector3 nPrev = NormalDe(validos[i - 1]);
                Vector3 nCurr = NormalDe(validos[i]);
                Vector3 nNext = NormalDe(validos[i + 1]);

                Vector3 dIn = curr - prev;
                Vector3 dOut = next - curr;
                float lIn = dIn.magnitude;
                float lOut = dOut.magnitude;
                if (lIn < 0.001f || lOut < 0.001f) continue;

                float bisel = Mathf.Min(RadioEsquina, lIn * 0.30f, lOut * 0.30f);
                Vector3 pAntes = curr - (dIn / lIn) * bisel;
                Vector3 pDespues = curr + (dOut / lOut) * bisel;
                Vector3 pEsquina = Vector3.Lerp(0.5f * (pAntes + pDespues), curr, 0.72f);

                nodosPos.Add(pAntes);
                nodosNorm.Add(Vector3.Slerp(nPrev, nCurr, 0.75f).normalized);

                nodosPos.Add(pEsquina);
                nodosNorm.Add(nCurr);

                nodosPos.Add(pDespues);
                nodosNorm.Add(Vector3.Slerp(nCurr, nNext, 0.25f).normalized);
            }

            nodosPos.Add(validos[validos.Count - 1].position);
            nodosNorm.Add(NormalDe(validos[validos.Count - 1]));

            // Remuestreo uniforme por longitud de arco.
            float acumulado = 0f;
            for (int i = 0; i < nodosPos.Count - 1; i++)
            {
                Vector3 a = nodosPos[i];
                Vector3 b = nodosPos[i + 1];
                Vector3 nA = nodosNorm[i];
                Vector3 nB = nodosNorm[i + 1];
                float largo = Vector3.Distance(a, b);
                if (largo < 0.0005f) continue;

                int pasos = Mathf.Max(1, Mathf.CeilToInt(largo / PasoMuestra));
                int inicio = i == 0 ? 0 : 1;
                for (int s = inicio; s <= pasos; s++)
                {
                    float t = s / (float)pasos;
                    Vector3 p = Vector3.Lerp(a, b, t);
                    Vector3 n = Vector3.Slerp(nA, nB, t).normalized;
                    Vector3 tang = Vector3.ProjectOnPlane(b - a, n);
                    if (tang.sqrMagnitude < 0.0001f) tang = (b - a).normalized;
                    else tang.Normalize();
                    muestras.Add(new Muestra
                    {
                        Distancia = acumulado + largo * t,
                        Posicion = p,
                        Normal = n,
                        Tangente = tang,
                    });
                }
                acumulado += largo;
            }

            longitudTotal = acumulado;

            // Suaviza las tangentes en vértices interiores para que la cinta de la veta no tenga pliegues.
            for (int i = 1; i < muestras.Count - 1; i++)
            {
                Muestra m = muestras[i];
                Vector3 tang = muestras[i + 1].Posicion - muestras[i - 1].Posicion;
                tang = Vector3.ProjectOnPlane(tang, m.Normal);
                if (tang.sqrMagnitude > 0.0001f)
                {
                    m.Tangente = tang.normalized;
                    muestras[i] = m;
                }
            }
        }

        static Vector3 NormalDe(Transform t)
        {
            Vector3 f = t ? t.forward : Vector3.forward;
            return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
        }

        void ReconstruirMallaVeta()
        {
            if (muestras.Count < 2) return;

            AsegurarObjetoVeta();
            if (!filtroVeta || !renderVeta) return;

            int filas = muestras.Count;
            var verts = new Vector3[filas * 2];
            var norms = new Vector3[filas * 2];
            var uvs = new Vector2[filas * 2];
            var uv2 = new Vector2[filas * 2];
            var tris = new int[(filas - 1) * 6];

            Matrix4x4 mInv = filtroVeta.transform.worldToLocalMatrix;
            float semiAncho = Ancho * 0.56f; // ligera holgura para bordes irregulares y halo de papel

            for (int i = 0; i < filas; i++)
            {
                Muestra m = muestras[i];
                Vector3 der = Vector3.Cross(m.Normal, m.Tangente);
                if (der.sqrMagnitude < 0.0001f) der = Vector3.right;
                der.Normalize();

                Vector3 centro = m.Posicion + m.Normal * DesplazamientoSuperficie;
                Vector3 izqW = centro - der * semiAncho;
                Vector3 derW = centro + der * semiAncho;
                Vector3 nLocal = mInv.MultiplyVector(m.Normal).normalized;

                int k = i * 2;
                verts[k] = mInv.MultiplyPoint3x4(izqW);
                verts[k + 1] = mInv.MultiplyPoint3x4(derW);
                norms[k] = norms[k + 1] = nLocal;

                float norm = longitudTotal > 0.001f ? m.Distancia / longitudTotal : 0f;
                uvs[k] = new Vector2(0f, m.Distancia);
                uvs[k + 1] = new Vector2(1f, m.Distancia);
                uv2[k] = new Vector2(norm, longitudTotal);
                uv2[k + 1] = new Vector2(norm, longitudTotal);

                if (i < filas - 1)
                {
                    int q = i * 6;
                    tris[q + 0] = k;
                    tris[q + 1] = k + 2;
                    tris[q + 2] = k + 1;
                    tris[q + 3] = k + 1;
                    tris[q + 4] = k + 2;
                    tris[q + 5] = k + 3;
                }
            }

            if (!mallaVeta)
            {
                mallaVeta = new Mesh { name = "VetaDeTinta_" + Id, hideFlags = HideFlags.HideAndDontSave };
            }
            else
            {
                mallaVeta.Clear();
            }

            mallaVeta.vertices = verts;
            mallaVeta.normals = norms;
            mallaVeta.uv = uvs;
            mallaVeta.uv2 = uv2;
            mallaVeta.triangles = tris;
            mallaVeta.RecalculateBounds();
            filtroVeta.sharedMesh = mallaVeta;
        }

        void AsegurarObjetoVeta()
        {
            Transform hijo = transform.Find("VetaDeTintaVisual");
            GameObject go = hijo ? hijo.gameObject : new GameObject("VetaDeTintaVisual");
            if (!hijo)
            {
                go.transform.SetParent(transform, false);
                go.hideFlags = HideFlags.DontSave;
                go.layer = OclusionCamara.CapaIgnorarRayos;
            }

            filtroVeta = go.GetComponent<MeshFilter>();
            if (!filtroVeta) filtroVeta = go.AddComponent<MeshFilter>();
            renderVeta = go.GetComponent<MeshRenderer>();
            if (!renderVeta) renderVeta = go.AddComponent<MeshRenderer>();
            renderVeta.shadowCastingMode = ShadowCastingMode.Off;
            renderVeta.receiveShadows = false;
            if (!renderVeta.sharedMaterial)
            {
                Material mat = Resources.Load<Material>(RutaMaterialVeta);
                if (mat) renderVeta.sharedMaterial = mat;
            }
        }

        void AplicarPropiedadesVeta()
        {
            if (!renderVeta) return;
            bloqueVeta ??= new MaterialPropertyBlock();
            renderVeta.GetPropertyBlock(bloqueVeta);
            bloqueVeta.SetColor(IdPigmentoVeta, pigmentoVeta.linear);
            bloqueVeta.SetFloat(IdCercania, cercaniaActual);
            if (semillaVetaCache < 0f)
                semillaVetaCache = Mathf.Abs((Id?.GetHashCode() ?? 17) % 97) * 0.37f + 1.3f;
            bloqueVeta.SetFloat(IdSemilla, semillaVetaCache);
            float opBase = renderVeta.sharedMaterial && renderVeta.sharedMaterial.HasProperty(IdOpacidad)
                ? renderVeta.sharedMaterial.GetFloat(IdOpacidad)
                : OpacidadDefecto;
            bloqueVeta.SetFloat(IdOpacidad, opBase * atenuacionVista);
            renderVeta.SetPropertyBlock(bloqueVeta);
        }
    }
}
