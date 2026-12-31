using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>
    /// Signo que la figura puede encuadrar para iniciar la gramática del signo rehecho.
    /// Compone un cuadro exacto que contiene todos los elementos que pueden unirse.
    /// </summary>
    public sealed class SignoEncuadrable : MonoBehaviour
    {
        [SerializeField] Transform[] elementos;
        [SerializeField] Vector3 centroActivacion = new(0f, 0f, 3.6f);
        [SerializeField] float radioActivacion = 4.8f;
        [SerializeField] Vector3 direccionVista = new(0f, 0.08f, 1f);
        [SerializeField, Range(24f, 60f)] float campoDeVision = 40f;
        [SerializeField, Range(0.02f, 0.2f)] float margenPantalla = 0.08f;
        [SerializeField, Range(30f, 70f)] float campoMaximoSiHayMuro = 56f;

        static readonly List<SignoEncuadrable> activos = new();
        static int versionActivos;
        static readonly float[] desviosVista = { 0f, 12f, -12f, 20f, -20f };
        static readonly RaycastHit[] impactosRayo = new RaycastHit[64];
        static readonly RaycastHit[] impactosEsfera = new RaycastHit[64];
        static readonly List<Renderer> renderersBuffer = new(16);
        static readonly List<Collider> collidersBuffer = new(16);
        readonly List<Transform> elementosDinamicos = new();
        readonly List<Vector3> esquinasBuffer = new(64);
        readonly List<Vector3> objetivosRayoBuffer = new(12);
        bool usarElementosDinamicos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstaticos()
        {
            activos.Clear();
            versionActivos = 0;
        }

        bool tieneCacheCuadro;
        float cacheAspecto;
        int cacheMascara;
        Transform cacheIgnorar;
        Vector3 cachePosIgnorar;
        bool cacheUsarDinamicos;
        int cacheFirmaGeometria;
        Vector3 cachePos;
        Quaternion cacheRot;
        float cacheFov;

        bool encuadreDesactivado;

        public static IReadOnlyList<SignoEncuadrable> Activos => activos;
        public static int VersionActivos => versionActivos;
        public IReadOnlyList<Transform> Elementos => elementos;
        public bool TieneCuadroDinamico => usarElementosDinamicos && elementosDinamicos.Count > 0;
        public Vector3 CentroActivacionMundo => transform.TransformPoint(centroActivacion);
        public float RadioActivacion => radioActivacion;
        public float MargenPantalla => margenPantalla;
        public bool EncuadreDesactivado
        {
            get => encuadreDesactivado;
            set
            {
                if (encuadreDesactivado == value) return;
                encuadreDesactivado = value;
                versionActivos++;
            }
        }

        /// <summary>
        /// Sustituye temporalmente los elementos encuadrados (por ejemplo al seguir huellas de Rastrear fuera del primer cuadro).
        /// CamaraCompuesta suaviza el desplazamiento hacia el nuevo encuadre sin tocar su código.
        /// </summary>
        public void FijarElementosDinamicos(IEnumerable<Transform> visibles)
        {
            elementosDinamicos.Clear();
            if (visibles is IReadOnlyList<Transform> lista)
            {
                for (int i = 0; i < lista.Count; i++)
                {
                    Transform t = lista[i];
                    if (t && !elementosDinamicos.Contains(t))
                        elementosDinamicos.Add(t);
                }
            }
            else if (visibles != null)
            {
                foreach (Transform t in visibles)
                    if (t && !elementosDinamicos.Contains(t))
                        elementosDinamicos.Add(t);
            }
            usarElementosDinamicos = elementosDinamicos.Count > 0;
            tieneCacheCuadro = false;
        }

        public void RestaurarCuadroBase()
        {
            elementosDinamicos.Clear();
            usarElementosDinamicos = false;
            tieneCacheCuadro = false;
        }

        public static void Recoger(List<SignoEncuadrable> destino)
        {
            destino.Clear();
            if (activos.Count > 0)
            {
                for (int i = 0; i < activos.Count; i++)
                    if (activos[i]) destino.Add(activos[i]);
                return;
            }
            if (!Application.isPlaying)
                destino.AddRange(FindObjectsByType<SignoEncuadrable>(FindObjectsSortMode.None));
        }

        public void Preparar(
            Transform[] elems, Vector3 centroLocal, float radio,
            Vector3 vistaLocal, float fov = 40f, float margen = 0.08f)
        {
            elementos = elems;
            centroActivacion = centroLocal;
            radioActivacion = Mathf.Max(0.5f, radio);
            direccionVista = vistaLocal.sqrMagnitude > 0.0001f ? vistaLocal.normalized : Vector3.forward;
            campoDeVision = Mathf.Clamp(fov, 24f, 60f);
            margenPantalla = Mathf.Clamp(margen, 0.02f, 0.2f);
            tieneCacheCuadro = false;
        }

        public bool EstaAlAlcance(Vector3 puntoMundo)
        {
            if (EncuadreDesactivado) return false;
            Vector3 d = puntoMundo - CentroActivacionMundo;
            d.y = 0f;
            return d.sqrMagnitude <= radioActivacion * radioActivacion;
        }

        public bool TryDistanciaHorizontalCuadradaSiAlAlcance(Vector3 puntoMundo, out float distSq)
        {
            distSq = float.PositiveInfinity;
            if (EncuadreDesactivado) return false;
            Vector3 centro = CentroActivacionMundo;
            float dx = puntoMundo.x - centro.x;
            float dz = puntoMundo.z - centro.z;
            distSq = dx * dx + dz * dz;
            return distSq <= radioActivacion * radioActivacion;
        }

        public float DistanciaHorizontal(Vector3 puntoMundo)
        {
            Vector3 d = puntoMundo - CentroActivacionMundo;
            d.y = 0f;
            return d.magnitude;
        }

        /// <summary>
        /// Calcula una posición, rotación y campo de visión exactos para que las cajas envolventes de todos
        /// los elementos queden dentro del encuadre con el margen pedido, para el aspecto actual.
        /// </summary>
        public void CalcularCuadro(
            float aspecto, out Vector3 posicion, out Quaternion rotacion, out float fov,
            LayerMask mascaraObstaculos = default, Transform ignorar = null)
        {
            aspecto = Mathf.Max(0.5f, aspecto);
            int firmaGeom = CalcularFirmaGeometria();
            Vector3 posIgn = ignorar ? ignorar.position : Vector3.zero;
            if (tieneCacheCuadro
                && Mathf.Abs(aspecto - cacheAspecto) < 0.0005f
                && mascaraObstaculos.value == cacheMascara
                && ReferenceEquals(ignorar, cacheIgnorar)
                && (!ignorar || (posIgn - cachePosIgnorar).sqrMagnitude < 0.0004f)
                && usarElementosDinamicos == cacheUsarDinamicos
                && firmaGeom == cacheFirmaGeometria)
            {
                posicion = cachePos;
                rotacion = cacheRot;
                fov = cacheFov;
                return;
            }

            Vector3 vistaBase = transform.TransformDirection(direccionVista);
            if (vistaBase.sqrMagnitude < 0.0001f) vistaBase = transform.forward;
            vistaBase.Normalize();

            Vector3 origen = RecogerEsquinas(esquinasBuffer, objetivosRayoBuffer);

            ElegirVistaDespejada(vistaBase, esquinasBuffer, objetivosRayoBuffer, origen, aspecto, mascaraObstaculos, ignorar,
                out posicion, out rotacion, out fov);

            tieneCacheCuadro = true;
            cacheAspecto = aspecto;
            cacheMascara = mascaraObstaculos.value;
            cacheIgnorar = ignorar;
            cachePosIgnorar = posIgn;
            cacheUsarDinamicos = usarElementosDinamicos;
            cacheFirmaGeometria = firmaGeom;
            cachePos = posicion;
            cacheRot = rotacion;
            cacheFov = fov;
        }

        int CalcularFirmaGeometria()
        {
            unchecked
            {
                int h = 17;
                Vector3 p = transform.position;
                Quaternion r = transform.rotation;
                h = h * 31 + Mathf.RoundToInt(p.x * 100f);
                h = h * 31 + Mathf.RoundToInt(p.y * 100f);
                h = h * 31 + Mathf.RoundToInt(p.z * 100f);
                h = h * 31 + Mathf.RoundToInt(r.y * 1000f);
                h = h * 31 + Mathf.RoundToInt(campoDeVision * 10f);
                IReadOnlyList<Transform> activosCuadro = ObtenerElementosParaCuadro();
                int count = activosCuadro != null ? activosCuadro.Count : 0;
                h = h * 31 + count;
                for (int i = 0; i < count; i++)
                {
                    Transform t = activosCuadro[i];
                    if (!t) continue;
                    Vector3 ep = t.position;
                    Vector3 es = t.lossyScale;
                    h = h * 31 + Mathf.RoundToInt(ep.x * 50f);
                    h = h * 31 + Mathf.RoundToInt(ep.y * 50f);
                    h = h * 31 + Mathf.RoundToInt(ep.z * 50f);
                    h = h * 31 + Mathf.RoundToInt(es.x * 50f);
                    h = h * 31 + Mathf.RoundToInt(es.y * 50f);
                }
                return h;
            }
        }

        void ElegirVistaDespejada(
            Vector3 vistaBase, List<Vector3> esquinas, List<Vector3> objetivosRayo, Vector3 origen,
            float aspecto, LayerMask mascaraObstaculos, Transform ignorar,
            out Vector3 mejorPos, out Quaternion mejorRot, out float mejorFov)
        {
            mejorPos = Vector3.zero;
            mejorRot = Quaternion.identity;
            mejorFov = campoDeVision;
            float mejorPuntaje = float.NegativeInfinity;

            for (int i = 0; i < desviosVista.Length; i++)
            {
                Vector3 vista = (Quaternion.AngleAxis(desviosVista[i], Vector3.up) * vistaBase).normalized;
                CalcularParaVista(vista, esquinas, origen, aspecto, mascaraObstaculos, ignorar,
                    out Vector3 pos, out Quaternion rot, out float fovUsado);

                bool libreDeMuros = mascaraObstaculos.value == 0 || !ObstaculoExternoEnPuntos(pos, objetivosRayo, mascaraObstaculos, ignorar);
                float holguraFigura = DistanciaFiguraAlEje(pos, origen, ignorar);
                bool figuraLibre = holguraFigura >= 1.15f;

                if (libreDeMuros && figuraLibre && fovUsado <= campoDeVision + 0.5f)
                {
                    mejorPos = pos;
                    mejorRot = rot;
                    mejorFov = fovUsado;
                    return;
                }

                float puntaje = (libreDeMuros ? 100f : 0f)
                                + Mathf.Min(holguraFigura, 2.5f) * 12f
                                - (fovUsado - campoDeVision) * 2f
                                - Mathf.Abs(desviosVista[i]) * 0.25f;
                if (puntaje > mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejorPos = pos;
                    mejorRot = rot;
                    mejorFov = fovUsado;
                }
            }
        }

        void CalcularParaVista(
            Vector3 vistaMundo, List<Vector3> esquinas, Vector3 origen,
            float aspecto, LayerMask mascaraObstaculos, Transform ignorar,
            out Vector3 posicion, out Quaternion rotacion, out float fov)
        {
            Vector3 adelante = -vistaMundo;
            rotacion = Quaternion.LookRotation(adelante, Vector3.up);
            Vector3 derecha = rotacion * Vector3.right;
            Vector3 arriba = rotacion * Vector3.up;

            fov = campoDeVision;
            CalcularAjuste(esquinas, origen, derecha, arriba, adelante, fov, aspecto, margenPantalla,
                out float cx, out float cy, out float d, out float dMinimo);

            Vector3 ejeCentro = origen + derecha * cx + arriba * cy;
            posicion = ejeCentro - adelante * d;

            if (mascaraObstaculos.value == 0) return;

            // Si un muro o columna detrás del pasillo limita el retroceso, acerca la cámara y abre el campo de visión.
            Vector3 salida = ejeCentro - adelante * dMinimo;
            float retroceso = d - dMinimo;
            if (retroceso <= 0.05f) return;

            if (BuscarObstaculo(salida, -adelante, retroceso, 0.24f, mascaraObstaculos, ignorar, out float limite))
            {
                float dPermitido = dMinimo + Mathf.Max(0f, limite - 0.16f);
                if (dPermitido < d)
                {
                    float bajo = campoDeVision, alto = Mathf.Max(campoDeVision, campoMaximoSiHayMuro);
                    for (int i = 0; i < 8; i++)
                    {
                        float medio = (bajo + alto) * 0.5f;
                        CalcularAjuste(esquinas, origen, derecha, arriba, adelante, medio, aspecto, margenPantalla,
                            out float _, out float _, out float dPrueba, out float _);
                        if (dPrueba <= dPermitido) alto = medio;
                        else bajo = medio;
                    }
                    fov = alto;
                    CalcularAjuste(esquinas, origen, derecha, arriba, adelante, fov, aspecto, margenPantalla,
                        out cx, out cy, out d, out dMinimo);
                    posicion = origen + derecha * cx + arriba * cy - adelante * Mathf.Min(d, dPermitido);
                }
            }
        }

        /// <summary>Comprueba que ningún volumen externo al puesto tape los elementos enlazables.</summary>
        public bool ElementosSinObstaculoExterno(Vector3 desdeCamara, LayerMask mascara, Transform ignorar = null) =>
            !ObstaculoExterno(desdeCamara, mascara, ignorar);

        /// <summary>Primer colisionador ajeno al signo que tapa alguno de sus elementos, o nulo.</summary>
        public Collider ObstaculoExterno(Vector3 desdeCamara, LayerMask mascara, Transform ignorar = null)
        {
            IReadOnlyList<Transform> activosCuadro = ObtenerElementosParaCuadro();
            if (activosCuadro == null) return null;
            for (int i = 0; i < activosCuadro.Count; i++)
            {
                if (!activosCuadro[i]) continue;
                Bounds b = LimitesDeElemento(activosCuadro[i]);
                Vector3 destino = new(b.center.x, Mathf.Lerp(b.center.y, b.max.y, 0.2f), b.center.z);
                Collider col = ObstaculoEnRayo(desdeCamara, destino, mascara, ignorar);
                if (col) return col;
            }
            return null;
        }

        Collider ObstaculoExternoEnPuntos(Vector3 desdeCamara, List<Vector3> destinos, LayerMask mascara, Transform ignorar)
        {
            for (int i = 0; i < destinos.Count; i++)
            {
                Collider col = ObstaculoEnRayo(desdeCamara, destinos[i], mascara, ignorar);
                if (col) return col;
            }
            return null;
        }

        Collider ObstaculoEnRayo(Vector3 desdeCamara, Vector3 destino, LayerMask mascara, Transform ignorar)
        {
            Vector3 vec = destino - desdeCamara;
            float dist = vec.magnitude;
            if (dist < 0.05f) return null;

            int n = Physics.RaycastNonAlloc(desdeCamara, vec / dist, impactosRayo, dist, mascara, QueryTriggerInteraction.Ignore);
            for (int h = 0; h < n; h++)
            {
                Collider col = impactosRayo[h].collider;
                if (!col || col.transform.IsChildOf(transform)) continue;
                if (ignorar && (col.transform == ignorar || col.transform.IsChildOf(ignorar))) continue;
                return col;
            }
            return null;
        }

        static float DistanciaFiguraAlEje(Vector3 camPos, Vector3 objetivo, Transform figura)
        {
            if (!figura) return 10f;
            Vector3 p = figura.position + Vector3.up * 1.0f;
            Vector3 ab = objetivo - camPos;
            float largoSq = ab.sqrMagnitude;
            if (largoSq < 0.001f) return 10f;
            float t = Vector3.Dot(p - camPos, ab) / largoSq;
            if (t <= 0.05f || t >= 0.95f) return 10f;
            Vector3 proy = camPos + ab * t;
            Vector3 diff = p - proy;
            diff.y *= 0.4f;
            return diff.magnitude;
        }

        public static Bounds LimitesDeElemento(Transform elemento)
        {
            var reservado = elemento.GetComponent<VolumenDeEncuadre>();
            if (reservado) return reservado.ObtenerLimitesMundo();

            renderersBuffer.Clear();
            elemento.GetComponentsInChildren(false, renderersBuffer);
            bool tiene = false;
            Bounds limites = default;
            for (int i = 0; i < renderersBuffer.Count; i++)
            {
                Renderer r = renderersBuffer[i];
                if (!r || !r.enabled) continue;
                if (!tiene) { limites = r.bounds; tiene = true; }
                else limites.Encapsulate(r.bounds);
            }
            renderersBuffer.Clear();
            if (tiene) return limites;

            collidersBuffer.Clear();
            elemento.GetComponentsInChildren(false, collidersBuffer);
            for (int i = 0; i < collidersBuffer.Count; i++)
            {
                Collider c = collidersBuffer[i];
                if (!c || !c.enabled || c.isTrigger) continue;
                if (!tiene) { limites = c.bounds; tiene = true; }
                else limites.Encapsulate(c.bounds);
            }
            collidersBuffer.Clear();
            return tiene ? limites : new Bounds(elemento.position, Vector3.one * 0.3f);
        }

        Vector3 RecogerEsquinas(List<Vector3> destino, List<Vector3> objetivosRayo)
        {
            destino.Clear();
            objetivosRayo.Clear();
            IReadOnlyList<Transform> activosCuadro = ObtenerElementosParaCuadro();
            if (activosCuadro != null && activosCuadro.Count > 0)
            {
                for (int i = 0; i < activosCuadro.Count; i++)
                {
                    if (!activosCuadro[i]) continue;
                    Bounds b = LimitesDeElemento(activosCuadro[i]);
                    AgregarEsquinas(b, destino);
                    objetivosRayo.Add(new Vector3(b.center.x, Mathf.Lerp(b.center.y, b.max.y, 0.2f), b.center.z));
                }
            }
            if (destino.Count == 0)
                AgregarEsquinas(new Bounds(transform.position + Vector3.up * 1.4f, Vector3.one * 2f), destino);

            Vector3 suma = Vector3.zero;
            for (int i = 0; i < destino.Count; i++) suma += destino[i];
            return suma / destino.Count;
        }

        IReadOnlyList<Transform> ObtenerElementosParaCuadro() =>
            usarElementosDinamicos && elementosDinamicos.Count > 0 ? elementosDinamicos : elementos;

        static void AgregarEsquinas(Bounds b, List<Vector3> destino)
        {
            Vector3 c = b.center, e = b.extents;
            destino.Add(new Vector3(c.x - e.x, c.y - e.y, c.z - e.z));
            destino.Add(new Vector3(c.x - e.x, c.y - e.y, c.z + e.z));
            destino.Add(new Vector3(c.x - e.x, c.y + e.y, c.z - e.z));
            destino.Add(new Vector3(c.x - e.x, c.y + e.y, c.z + e.z));
            destino.Add(new Vector3(c.x + e.x, c.y - e.y, c.z - e.z));
            destino.Add(new Vector3(c.x + e.x, c.y - e.y, c.z + e.z));
            destino.Add(new Vector3(c.x + e.x, c.y + e.y, c.z - e.z));
            destino.Add(new Vector3(c.x + e.x, c.y + e.y, c.z + e.z));
        }

        static void CalcularAjuste(
            List<Vector3> esquinas, Vector3 origen, Vector3 derecha, Vector3 arriba, Vector3 adelante,
            float fovGrados, float aspecto, float margen,
            out float cx, out float cy, out float d, out float dMinimo)
        {
            float escala = Mathf.Max(0.1f, 1f - 2f * margen);
            float kV = Mathf.Tan(fovGrados * 0.5f * Mathf.Deg2Rad) * escala;
            float kH = kV * aspecto;

            float lx = float.NegativeInfinity, rx = float.PositiveInfinity;
            float ly = float.NegativeInfinity, ry = float.PositiveInfinity;
            float zMin = float.PositiveInfinity;

            for (int i = 0; i < esquinas.Count; i++)
            {
                Vector3 rel = esquinas[i] - origen;
                float px = Vector3.Dot(rel, derecha);
                float py = Vector3.Dot(rel, arriba);
                float pz = Vector3.Dot(rel, adelante);

                lx = Mathf.Max(lx, px - pz * kH);
                rx = Mathf.Min(rx, px + pz * kH);
                ly = Mathf.Max(ly, py - pz * kV);
                ry = Mathf.Min(ry, py + pz * kV);
                zMin = Mathf.Min(zMin, pz);
            }

            cx = 0.5f * (lx + rx);
            cy = 0.5f * (ly + ry);
            float dx = (lx - rx) / (2f * kH);
            float dy = (ly - ry) / (2f * kV);
            dMinimo = -zMin + 1.0f;
            d = Mathf.Max(dx, dy, dMinimo);
        }

        bool BuscarObstaculo(Vector3 inicio, Vector3 direccion, float distancia, float radio, LayerMask mascara, Transform ignorar, out float menorDistancia)
        {
            menorDistancia = distancia;
            int n = Physics.SphereCastNonAlloc(inicio, radio, direccion, impactosEsfera, distancia, mascara, QueryTriggerInteraction.Ignore);
            bool hallado = false;
            for (int i = 0; i < n; i++)
            {
                Collider col = impactosEsfera[i].collider;
                if (!col || col.transform.IsChildOf(transform)) continue;
                if (ignorar && col.transform.IsChildOf(ignorar)) continue;
                if (impactosEsfera[i].distance < menorDistancia)
                {
                    menorDistancia = impactosEsfera[i].distance;
                    hallado = true;
                }
            }
            return hallado;
        }

        void OnEnable()
        {
            tieneCacheCuadro = false;
            if (!activos.Contains(this))
            {
                activos.Add(this);
                versionActivos++;
            }
        }

        void OnDisable()
        {
            tieneCacheCuadro = false;
            if (activos.Remove(this)) versionActivos++;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.95f, 0.35f, 0.55f, 0.7f);
            Gizmos.DrawWireSphere(CentroActivacionMundo, radioActivacion);
            if (elementos == null) return;
            foreach (Transform e in elementos)
            {
                if (!e) continue;
                Bounds b = LimitesDeElemento(e);
                Gizmos.DrawWireCube(b.center, b.size);
            }
        }
    }
}
