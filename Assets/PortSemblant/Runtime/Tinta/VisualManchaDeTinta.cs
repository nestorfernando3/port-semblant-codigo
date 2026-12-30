using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant
{
    /// <summary>
    /// Malla curva de baja carga (~120 triángulos) que conforma la mancha de tinta viva sobre
    /// fachadas y cornisas sin sobresalir en las esquinas ni atravesar muros.
    /// </summary>
    public sealed class VisualManchaDeTinta : MonoBehaviour
    {
        public const string RutaMaterialMancha = "Tinta/ManchaDeTinta";

        const int Columnas = 6;
        const int Filas = 10;
        const float DesplazamientoSobreVeta = 0.032f;

        static readonly int IdPresencia = Shader.PropertyToID("_Presencia");
        static readonly int IdEstiramiento = Shader.PropertyToID("_Estiramiento");
        static readonly int IdRapidez = Shader.PropertyToID("_Rapidez");
        static readonly int IdApertura = Shader.PropertyToID("_Apertura");
        static readonly int IdCargaTinta = Shader.PropertyToID("_CargaTinta");
        static readonly int IdPoseReducida = Shader.PropertyToID("_PoseReducida");
        static readonly int IdPigmentoMancha = Shader.PropertyToID("_PigmentoMancha");
        static readonly int IdCantidadMancha = Shader.PropertyToID("_CantidadMancha");

        Mesh malla;
        MeshFilter filtro;
        MeshRenderer renderizador;
        MaterialPropertyBlock bloque;
        Vector3[] vertices;
        Vector3[] normales;
        bool visible;

        public bool Visible => visible && renderizador && renderizador.enabled;
        public MeshRenderer Renderizador => renderizador;
        public int CantidadTriangulos => malla ? malla.triangles.Length / 3 : 0;

        void Awake() => AsegurarPreparado();

        void OnDestroy()
        {
            if (malla)
            {
                if (Application.isPlaying) Destroy(malla);
                else DestroyImmediate(malla);
                malla = null;
            }
        }

        public void AsegurarPreparado()
        {
            if (malla) return;
            gameObject.layer = OclusionCamara.CapaIgnorarRayos;
            filtro = GetComponent<MeshFilter>();
            if (!filtro) filtro = gameObject.AddComponent<MeshFilter>();
            renderizador = GetComponent<MeshRenderer>();
            if (!renderizador) renderizador = gameObject.AddComponent<MeshRenderer>();
            renderizador.shadowCastingMode = ShadowCastingMode.Off;
            renderizador.receiveShadows = false;
            if (!renderizador.sharedMaterial)
            {
                Material mat = Resources.Load<Material>(RutaMaterialMancha);
                if (mat) renderizador.sharedMaterial = mat;
            }

            int totalVerts = (Columnas + 1) * (Filas + 1);
            vertices = new Vector3[totalVerts];
            normales = new Vector3[totalVerts];
            var uvs = new Vector2[totalVerts];
            var tris = new int[Columnas * Filas * 6];

            int idx = 0;
            for (int r = 0; r <= Filas; r++)
            {
                float v = r / (float)Filas;
                for (int c = 0; c <= Columnas; c++)
                {
                    float u = c / (float)Columnas;
                    uvs[idx++] = new Vector2(u, v);
                }
            }

            int q = 0;
            for (int r = 0; r < Filas; r++)
            {
                for (int c = 0; c < Columnas; c++)
                {
                    int a = r * (Columnas + 1) + c;
                    int b = a + (Columnas + 1);
                    tris[q++] = a; tris[q++] = b; tris[q++] = a + 1;
                    tris[q++] = a + 1; tris[q++] = b; tris[q++] = b + 1;
                }
            }

            malla = new Mesh { name = "ManchaDeTintaViva", hideFlags = HideFlags.HideAndDontSave };
            malla.MarkDynamic();
            malla.vertices = vertices;
            malla.normals = normales;
            malla.uv = uvs;
            malla.triangles = tris;
            malla.bounds = new Bounds(Vector3.zero, Vector3.one * 3.5f);
            filtro.sharedMesh = malla;
            Ocultar();
        }

        public void Ocultar()
        {
            visible = false;
            if (renderizador) renderizador.enabled = false;
        }

        /// <summary>
        /// Proyecta la mancha sobre el camino de tinta de forma que doble limpiamente cornisas y esquinas.
        /// </summary>
        public void ActualizarSobreCamino(
            CaminoDeTinta camino,
            float distanciaEnCamino,
            float presencia,
            float estiramiento,
            float rapidez,
            float aperturaCabeza,
            float cargaTinta,
            Color pigmento,
            float intensidadPigmento)
        {
            AsegurarPreparado();
            if (!camino || !camino.EsValido || presencia <= 0.002f)
            {
                Ocultar();
                return;
            }

            visible = true;
            if (renderizador) renderizador.enabled = true;

            camino.Evaluar(distanciaEnCamino, out Vector3 centroW, out Vector3 normalCentro, out Vector3 tangenteCentro);
            transform.SetPositionAndRotation(centroW, Quaternion.identity);
            Matrix4x4 mInv = transform.worldToLocalMatrix;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float magEst = reducir ? (rapidez > 0.15f ? 0.50f : 0f) : Mathf.Abs(estiramiento);
            float anchoBase = Mathf.Clamp(camino.Ancho * 1.78f, 0.84f, 1.24f) * Mathf.Lerp(0.45f, 1.0f, presencia);
            float largoBase = Mathf.Lerp(1.12f, 1.84f, magEst) * Mathf.Lerp(0.45f, 1.0f, presencia);

            int idx = 0;
            for (int r = 0; r <= Filas; r++)
            {
                float v = r / (float)Filas - 0.5f;
                float sMuestra = distanciaEnCamino + v * largoBase;
                Vector3 pFila, nFila, tFila;
                if (sMuestra < 0f)
                {
                    camino.Evaluar(0f, out pFila, out nFila, out tFila);
                    pFila += tFila * sMuestra;
                }
                else if (sMuestra > camino.LongitudTotal)
                {
                    camino.Evaluar(camino.LongitudTotal, out pFila, out nFila, out tFila);
                    pFila += tFila * (sMuestra - camino.LongitudTotal);
                }
                else
                {
                    camino.Evaluar(sMuestra, out pFila, out nFila, out tFila);
                }

                Vector3 der = Vector3.Cross(nFila, tFila);
                if (der.sqrMagnitude < 0.0001f) der = Vector3.Cross(normalCentro, tangenteCentro);
                if (der.sqrMagnitude < 0.0001f) der = Vector3.right;
                der.Normalize();

                Vector3 nLocal = mInv.MultiplyVector(nFila).normalized;
                for (int c = 0; c <= Columnas; c++)
                {
                    float u = c / (float)Columnas - 0.5f;
                    Vector3 posW = pFila + der * (u * anchoBase) + nFila * DesplazamientoSobreVeta;
                    vertices[idx] = mInv.MultiplyPoint3x4(posW);
                    normales[idx] = nLocal;
                    idx++;
                }
            }

            malla.SetVertices(vertices);
            malla.SetNormals(normales);
            malla.RecalculateBounds();

            bloque ??= new MaterialPropertyBlock();
            renderizador.GetPropertyBlock(bloque);
            bloque.SetFloat(IdPresencia, Mathf.Clamp01(presencia));
            bloque.SetFloat(IdEstiramiento, Mathf.Clamp(estiramiento, -1f, 1f));
            bloque.SetFloat(IdRapidez, Mathf.Clamp01(rapidez));
            bloque.SetFloat(IdApertura, Mathf.Clamp(aperturaCabeza, 0.08f, 0.45f));
            bloque.SetFloat(IdCargaTinta, Mathf.Clamp01(cargaTinta));
            bloque.SetFloat(IdPoseReducida, rapidez > 0.15f ? 1f : 0f);
            bloque.SetColor(IdPigmentoMancha, pigmento.linear);
            bloque.SetFloat(IdCantidadMancha, Mathf.Clamp01(intensidadPigmento));
            renderizador.SetPropertyBlock(bloque);
        }
    }
}
