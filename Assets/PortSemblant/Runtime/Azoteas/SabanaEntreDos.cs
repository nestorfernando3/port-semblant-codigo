using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Azoteas
{
    /// <summary>
    /// Malla de sábana pintada de doble cara tendida entre cuatro esquinas reales (manos de dos personas).
    /// Las cuatro esquinas coinciden exactamente con los agarres para mantener contacto real sin huecos.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SabanaEntreDos : MonoBehaviour
    {
        const int PasosU = 12;
        const int PasosV = 8;

        [SerializeField] float caidaBase = 0.34f;
        [SerializeField] float amplitudBrisa = 0.055f;
        [SerializeField] float vueloLateral = 0.22f;
        [SerializeField] float vueloExtremos = 0.10f;

        Mesh malla;
        Vector3[] vertices;
        Vector3[] normales;
        readonly List<Vector3> normalesCalc = new();
        Vector2[] uvs;
        int[] triangulos;
        int cuentaCara;

        void Awake() => AsegurarMalla();

        void OnDestroy()
        {
            if (malla) Destroy(malla);
        }

        public void AsegurarMalla()
        {
            if (malla) return;
            cuentaCara = (PasosU + 1) * (PasosV + 1);
            vertices = new Vector3[cuentaCara * 2];
            normales = new Vector3[cuentaCara * 2];
            if (normalesCalc.Capacity < cuentaCara * 2) normalesCalc.Capacity = cuentaCara * 2;
            uvs = new Vector2[cuentaCara * 2];
            triangulos = new int[PasosU * PasosV * 12];

            for (int v = 0; v <= PasosV; v++)
            {
                float fv = (float)v / PasosV;
                for (int u = 0; u <= PasosU; u++)
                {
                    float fu = (float)u / PasosU;
                    int i = v * (PasosU + 1) + u;
                    uvs[i] = new Vector2(fu, fv);
                    uvs[cuentaCara + i] = new Vector2(fu, fv);
                }
            }

            int t = 0;
            for (int v = 0; v < PasosV; v++)
            {
                for (int u = 0; u < PasosU; u++)
                {
                    int a = v * (PasosU + 1) + u;
                    int b = a + 1;
                    int c = a + (PasosU + 1);
                    int d = c + 1;

                    // Cara superior.
                    triangulos[t++] = a; triangulos[t++] = c; triangulos[t++] = b;
                    triangulos[t++] = b; triangulos[t++] = c; triangulos[t++] = d;

                    // Cara inferior (doble cara limpia para cámara libre en 360°).
                    int a2 = cuentaCara + a;
                    int b2 = cuentaCara + b;
                    int c2 = cuentaCara + c;
                    int d2 = cuentaCara + d;
                    triangulos[t++] = a2; triangulos[t++] = b2; triangulos[t++] = c2;
                    triangulos[t++] = b2; triangulos[t++] = d2; triangulos[t++] = c2;
                }
            }

            malla = new Mesh { name = "Malla_SabanaEntreDos" };
            malla.MarkDynamic();
            malla.vertices = vertices;
            malla.uv = uvs;
            malla.triangles = triangulos;
            GetComponent<MeshFilter>().sharedMesh = malla;
        }

        /// <summary>
        /// Actualiza la sábana entre las cuatro esquinas en espacio mundo:
        /// (aIzq, aDer) manos de la persona A; (bIzq, bDer) manos de la persona B.
        /// </summary>
        public void Actualizar(
            Vector3 aIzqMundo,
            Vector3 aDerMundo,
            Vector3 bIzqMundo,
            Vector3 bDerMundo,
            float tiempo,
            float factorCaida,
            bool reducirMovimiento)
        {
            AsegurarMalla();

            // bDer enfrenta a aIzq y bIzq enfrenta a aDer cuando dos personas se miran de frente.
            Vector3 p00 = transform.InverseTransformPoint(aIzqMundo);
            Vector3 p10 = transform.InverseTransformPoint(aDerMundo);
            Vector3 p01 = transform.InverseTransformPoint(bDerMundo);
            Vector3 p11 = transform.InverseTransformPoint(bIzqMundo);

            // Extiende suavemente la sábana unos centímetros más allá de las 4 manos que la pellizcan,
            // con falda blanda cayendo a los costados para que se lea de inmediato como sábana amplia.
            Vector3 ejeAnchoA = (p10 - p00).normalized;
            Vector3 ejeAnchoB = (p11 - p01).normalized;
            Vector3 ejeLargoI = (p01 - p00).normalized;
            Vector3 ejeLargoD = (p11 - p10).normalized;

            Vector3 q00 = p00 - ejeAnchoA * vueloLateral - ejeLargoI * vueloExtremos;
            Vector3 q10 = p10 + ejeAnchoA * vueloLateral - ejeLargoD * vueloExtremos;
            Vector3 q01 = p01 - ejeAnchoB * vueloLateral + ejeLargoI * vueloExtremos;
            Vector3 q11 = p11 + ejeAnchoB * vueloLateral + ejeLargoD * vueloExtremos;

            float caida = caidaBase * Mathf.Clamp(factorCaida, 0.35f, 1.85f);
            float brisa = reducirMovimiento ? 0f : amplitudBrisa;

            for (int iv = 0; iv <= PasosV; iv++)
            {
                float v = (float)iv / PasosV;
                float sv = Mathf.Sin(v * Mathf.PI);
                // Las puntas que sobresalen hacia los lados caen suavemente por gravedad.
                float bordeV = Mathf.Max(0f, Mathf.Abs(v - 0.5f) - 0.36f) / 0.14f;
                Vector3 ladoI = Vector3.Lerp(q00, q01, v);
                Vector3 ladoD = Vector3.Lerp(q10, q11, v);

                for (int iu = 0; iu <= PasosU; iu++)
                {
                    float u = (float)iu / PasosU;
                    float su = Mathf.Sin(u * Mathf.PI);
                    float bordeU = Mathf.Max(0f, Mathf.Abs(u - 0.5f) - 0.34f) / 0.16f;
                    Vector3 p = Vector3.Lerp(ladoI, ladoD, u);

                    // Cero desplazamiento justo donde agarran las 4 manos (u ≈ 0.15/0.85, v ≈ 0.08/0.92).
                    float panzaCentro = caida * (sv * 0.74f + su * sv * 0.42f);
                    float faldaCostado = bordeU * bordeU * 0.24f + bordeV * bordeV * 0.07f;
                    float onda = brisa > 0f
                        ? (Mathf.Sin(tiempo * 2.1f + u * 4.4f + v * 3.1f) * 0.65f
                           + Mathf.Cos(tiempo * 1.35f - u * 3.2f + v * 5.0f) * 0.35f) * brisa * Mathf.Clamp01(sv + bordeU * 0.5f)
                        : 0f;

                    float pliegue = Mathf.Sin(u * Mathf.PI * 4f) * 0.018f * sv;

                    p.y -= panzaCentro + faldaCostado;
                    p.y += onda;
                    p.z += pliegue * 0.35f;

                    int idx = iv * (PasosU + 1) + iu;
                    vertices[idx] = p;
                    vertices[cuentaCara + idx] = p - new Vector3(0f, 0.010f, 0f);
                }
            }

            malla.SetVertices(vertices);
            malla.RecalculateNormals();

            // Invierte normales de la cara inferior para iluminación de doble cara limpia en Grisalla.
            malla.GetNormals(normalesCalc);
            int limite = Mathf.Min(cuentaCara, normalesCalc.Count);
            for (int i = 0; i < limite; i++)
            {
                Vector3 n = normalesCalc[i];
                normales[i] = n;
                normales[cuentaCara + i] = -n;
            }
            malla.SetNormals(normales);
            malla.RecalculateBounds();
        }
    }
}
