using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Mallas procedimentales esculpidas en una sola pieza para los oficios del Mercado.
    /// Una sola malla continua por objeto evita que <c>PasadaDeTinta</c> trace contornos internos
    /// entre primitivas sueltas (nada de rosarios de esferas en el humo ni platos planos en el vapor)
    /// y mantiene el coste de dibujado muy por debajo de 8 ms a 2560 x 1440.
    /// </summary>
    public static class MallasOficiosMercado
    {
        public static Mesh PescadoSecoAbierto()
        {
            // Pescado abierto al sol colgando por la cola (y = 0 arriba -> y = -1 abajo).
            // Perfil inconfundible: cola ahorquillada arriba, cintura fina, lomo ancho en mariposa y cabeza apuntada.
            const int nY = 18;
            const int nX = 8; // de borde izq (-1) a borde der (+1)
            var verts = new List<Vector3>((nY + 1) * (nX + 1) * 2);
            var tris = new List<int>();

            float AnchoEn(float t)
            {
                // t = 0 cola arriba, t = 1 cabeza abajo.
                if (t < 0.16f)
                {
                    // Aleta caudal ancha arriba que se estrecha hacia la cintura.
                    float u = t / 0.16f;
                    return Mathf.Lerp(0.20f, 0.042f, Mathf.Pow(u, 0.85f));
                }
                if (t < 0.24f)
                {
                    float u = (t - 0.16f) / 0.08f;
                    return Mathf.Lerp(0.042f, 0.16f, Mathf.SmoothStep(0f, 1f, u));
                }
                if (t < 0.78f)
                {
                    // Cuerpo abierto en mariposa bien ancho y orgánico.
                    float u = (t - 0.24f) / 0.54f;
                    return 0.16f + 0.13f * Mathf.Sin(u * Mathf.PI);
                }
                else
                {
                    // Hombro/cabeza afinándose en punta suave abajo.
                    float u = (t - 0.78f) / 0.22f;
                    return Mathf.Lerp(0.16f, 0.012f, Mathf.Pow(u, 1.35f));
                }
            }

            // Construye dos caras (frontal +Z y trasera -Z) cosidas en los bordes para formar un sólido limpio.
            int stride = nX + 1;
            int caraOffset = (nY + 1) * stride;

            for (int cara = 0; cara < 2; cara++)
            {
                float signoZ = cara == 0 ? 1f : -1f;
                for (int iy = 0; iy <= nY; iy++)
                {
                    float t = (float)iy / nY;
                    float w = AnchoEn(t);
                    for (int ix = 0; ix <= nX; ix++)
                    {
                        float s = Mathf.Lerp(-1f, 1f, (float)ix / nX); // -1..+1
                        float absS = Mathf.Abs(s);

                        // Escotadura en V en la cola superior (t cerca de 0 y centro |s| pequeño).
                        float muescaCola = (1f - Mathf.Clamp01(t / 0.12f)) * (1f - absS) * 0.095f;
                        // Ligera muesca en el borde de la cabeza abierta al sol abajo.
                        float muescaCabeza = Mathf.Clamp01((t - 0.90f) / 0.10f) * (1f - absS) * 0.03f;
                        float y = -t - muescaCola + muescaCabeza;

                        // Curvatura natural del pescado seco (lomo ligeramente abombado hacia fuera y hendidura central).
                        float borde = Mathf.Sqrt(Mathf.Max(0f, 1f - s * s));
                        float grosor = (0.012f + 0.026f * Mathf.Sin(Mathf.Clamp01((t - 0.14f) / 0.86f) * Mathf.PI)) * borde;
                        // Ligera hendidura en el espinazo central (s = 0) en la cara abierta (+Z).
                        float surco = cara == 0 && t > 0.22f && t < 0.82f ? -0.014f * Mathf.Exp(-s * s * 18f) : 0f;
                        // Suave combado de secado al sol.
                        float comba = 0.025f * Mathf.Sin(t * Mathf.PI) - 0.018f * absS;

                        float x = s * w;
                        float z = comba + signoZ * grosor + surco;
                        verts.Add(new Vector3(x, y, z));
                    }
                }
            }

            // Triángulos cara frontal (+Z) y cara trasera (-Z).
            for (int iy = 0; iy < nY; iy++)
            {
                for (int ix = 0; ix < nX; ix++)
                {
                    int a = iy * stride + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Frontal mira hacia +Z: Cross(c - a, b - a) = Cross(-Y, +X) = +Z.
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);

                    int a2 = caraOffset + a, b2 = caraOffset + b, c2 = caraOffset + c, d2 = caraOffset + d;
                    tris.Add(a2); tris.Add(b2); tris.Add(c2);
                    tris.Add(b2); tris.Add(d2); tris.Add(c2);
                }
            }

            return GuardarMalla("Oficio_PescadoSecoAbierto", verts, tris);
        }

        public static Mesh PescadoVivoSaltando()
        {
            // Pez entero arqueado en pleno salto (cabeza en -X, cola ahorquillada en +X, lomo curvado en +Y).
            const int nLen = 14;
            const int nAng = 10;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            int stride = nAng;
            for (int i = 0; i <= nLen; i++)
            {
                float t = (float)i / nLen; // 0 = hocico (-0,36), 1 = punta cola (+0,36)
                float x = Mathf.Lerp(-0.36f, 0.36f, t);
                // Arco dinámico de salto.
                float arcoY = 0.085f * Mathf.Sin(t * Mathf.PI);

                float alto, ancho;
                if (t < 0.72f)
                {
                    float u = t / 0.72f;
                    float perfil = Mathf.Sin(Mathf.Pow(u, 0.72f) * Mathf.PI);
                    alto = 0.015f + 0.115f * perfil;
                    ancho = 0.012f + 0.056f * perfil;
                }
                else
                {
                    // Aleta caudal en abanico vertical y delgada en Z.
                    float u = (t - 0.72f) / 0.28f;
                    alto = Mathf.Lerp(0.028f, 0.135f, u);
                    ancho = Mathf.Lerp(0.016f, 0.008f, u);
                }

                for (int j = 0; j < nAng; j++)
                {
                    float ang = (float)j / nAng * Mathf.PI * 2f;
                    float sy = Mathf.Sin(ang);
                    float sz = Mathf.Cos(ang);
                    // Aleta dorsal en la cresta superior y muesca en V en la cola.
                    float dorsal = (t > 0.28f && t < 0.56f && sy > 0.55f)
                        ? 0.042f * Mathf.Sin((t - 0.28f) / 0.28f * Mathf.PI) * ((sy - 0.55f) / 0.45f)
                        : 0f;
                    float muesca = (t > 0.90f) ? -0.055f * (1f - Mathf.Abs(sy)) * ((t - 0.90f) / 0.10f) : 0f;
                    verts.Add(new Vector3(x + muesca, arcoY + sy * alto + dorsal, sz * ancho));
                }
            }

            for (int i = 0; i < nLen; i++)
            {
                int r0 = i * stride;
                int r1 = (i + 1) * stride;
                for (int j = 0; j < nAng; j++)
                {
                    int jn = (j + 1) % nAng;
                    tris.Add(r0 + j); tris.Add(r1 + j); tris.Add(r0 + jn);
                    tris.Add(r0 + jn); tris.Add(r1 + j); tris.Add(r1 + jn);
                }
            }

            return GuardarMalla("Oficio_PescadoVivoSaltando", verts, tris);
        }

        public static Mesh RedPescaColgada()
        {
            // Red de pesca orgánica en malla de rombos (diagonales 45° con caída en catenaria y bolsa recogida abajo),
            // todo en una sola malla liviana sin aspecto de reja rígida.
            var verts = new List<Vector3>();
            var tris = new List<int>();

            const float ancho = 1.0f;
            const float alto = 1.0f;
            const float radioHilo = 0.0115f;

            Vector3 PuntoRed(float u, float v)
            {
                // u en [-0.5..0.5], v en [0..1] (0 arriba, 1 abajo).
                // La red se recoge levemente al bajar y se abomba hacia +Z con caída orgánica.
                float estrech = Mathf.Lerp(1.0f, 0.72f, Mathf.Pow(v, 1.3f));
                float x = u * ancho * estrech;
                float catenaria = 0.09f * (1f - 4f * u * u) * Mathf.Sin(v * Mathf.PI * 0.75f + 0.25f);
                float y = -v * alto - catenaria * 0.55f;
                float z = 0.11f * Mathf.Sin(v * Mathf.PI) * (0.4f + 0.6f * (1f - 4f * u * u))
                          + 0.025f * Mathf.Sin(u * 10f + v * 6f);
                return new Vector3(x, y, z);
            }

            void AgregarCuerda(Vector3[] pts, float r)
            {
                const int lados = 4;
                int baseIdx = verts.Count;
                for (int i = 0; i < pts.Length; i++)
                {
                    Vector3 tang = i == 0 ? (pts[1] - pts[0]) :
                                   i == pts.Length - 1 ? (pts[i] - pts[i - 1]) :
                                   (pts[i + 1] - pts[i - 1]);
                    tang = tang.sqrMagnitude > 1e-6f ? tang.normalized : Vector3.down;
                    Vector3 n1 = Vector3.Cross(tang, Vector3.forward);
                    if (n1.sqrMagnitude < 1e-4f) n1 = Vector3.Cross(tang, Vector3.right);
                    n1.Normalize();
                    Vector3 n2 = Vector3.Cross(tang, n1).normalized;

                    for (int s = 0; s < lados; s++)
                    {
                        float a = s * Mathf.PI * 2f / lados;
                        verts.Add(pts[i] + (n1 * Mathf.Cos(a) + n2 * Mathf.Sin(a)) * r);
                    }
                }
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    int r0 = baseIdx + i * lados;
                    int r1 = r0 + lados;
                    for (int s = 0; s < lados; s++)
                    {
                        int sn = (s + 1) % lados;
                        tris.Add(r0 + s); tris.Add(r0 + sn); tris.Add(r1 + s);
                        tris.Add(r0 + sn); tris.Add(r1 + sn); tris.Add(r1 + s);
                    }
                }
            }

            // Relinga superior e inferior más gruesas.
            var sup = new Vector3[9];
            var inf = new Vector3[9];
            for (int i = 0; i < 9; i++)
            {
                float u = Mathf.Lerp(-0.5f, 0.5f, i / 8f);
                sup[i] = PuntoRed(u, 0f);
                inf[i] = PuntoRed(u, 1f);
            }
            AgregarCuerda(sup, radioHilo * 1.9f);
            AgregarCuerda(inf, radioHilo * 1.6f);

            // Cabos laterales.
            var izq = new Vector3[9];
            var der = new Vector3[9];
            for (int i = 0; i < 9; i++)
            {
                float v = i / 8f;
                izq[i] = PuntoRed(-0.5f, v);
                der[i] = PuntoRed(0.5f, v);
            }
            AgregarCuerda(izq, radioHilo * 1.5f);
            AgregarCuerda(der, radioHilo * 1.5f);

            // Malla diagonal en rombos (dos familias cruzadas a ~45°).
            const int pasos = 8;
            for (int d = -5; d <= 5; d++)
            {
                float c = d * 0.19f;
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    var pts = new List<Vector3>(pasos + 1);
                    for (int k = 0; k <= pasos; k++)
                    {
                        float v = (float)k / pasos;
                        float u = c + dir * (v - 0.5f) * 0.85f;
                        if (u < -0.505f || u > 0.505f) continue;
                        pts.Add(PuntoRed(Mathf.Clamp(u, -0.5f, 0.5f), v));
                    }
                    if (pts.Count >= 2) AgregarCuerda(pts.ToArray(), radioHilo);
                }
            }

            return GuardarMalla("Oficio_RedPesca", verts, tris);
        }

        public static Mesh MontonSal()
        {
            // Pirámide cónica irregular y facetada de sal marina gruesa (radio base ~0,5, alto ~0,5).
            const int nAng = 14;
            const int nRad = 5;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int ir = 0; ir <= nRad; ir++)
            {
                float f = (float)ir / nRad; // 0 = base, 1 = cima
                float rBase = Mathf.Lerp(0.50f, 0.03f, Mathf.Pow(f, 0.92f));
                float yBase = Mathf.Pow(f, 0.82f) * 0.48f;
                for (int ia = 0; ia < nAng; ia++)
                {
                    float ang = (float)ia / nAng * Mathf.PI * 2f;
                    float cresta = (1f - f * 0.7f) * (0.045f * Mathf.Sin(ang * 3f + 0.5f) + 0.028f * Mathf.Cos(ang * 5f - 0.9f));
                    float facetaY = (1f - Mathf.Abs(f - 0.5f) * 2f) * 0.025f * Mathf.Sin(ang * 4f + ir * 1.4f);
                    float r = Mathf.Max(0.01f, rBase + cresta);
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, Mathf.Max(0f, yBase + facetaY), Mathf.Sin(ang) * r * 0.82f));
                }
            }

            int cima = verts.Count;
            verts.Add(new Vector3(0.01f, 0.50f, -0.01f));

            for (int ir = 0; ir < nRad; ir++)
            {
                int r0 = ir * nAng;
                int r1 = (ir + 1) * nAng;
                for (int ia = 0; ia < nAng; ia++)
                {
                    int ian = (ia + 1) % nAng;
                    tris.Add(r0 + ia); tris.Add(r1 + ia); tris.Add(r0 + ian);
                    tris.Add(r0 + ian); tris.Add(r1 + ia); tris.Add(r1 + ian);
                }
            }

            int ultimo = nRad * nAng;
            for (int ia = 0; ia < nAng; ia++)
            {
                int ian = (ia + 1) % nAng;
                tris.Add(ultimo + ia); tris.Add(cima); tris.Add(ultimo + ian);
            }

            return GuardarMalla("Oficio_MontonSal", verts, tris);
        }

        public static Mesh BolsaSalabre()
        {
            // Aro fino de hierro + bolsa cónica tejida colgando en punta suave (silueta esbelta de salabre, nunca tambor).
            const int nAng = 14;
            const int nY = 7;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Cono suave que cae desde y=0 (radio 0,34) hasta y=-0,56 (radio 0,04) con leve pandeo hacia +X.
            for (int iy = 0; iy <= nY; iy++)
            {
                float t = (float)iy / nY;
                float r = Mathf.Lerp(0.34f, 0.045f, Mathf.Pow(t, 0.78f));
                float y = -t * 0.56f;
                float pandeoX = 0.08f * t * t;
                for (int ia = 0; ia < nAng; ia++)
                {
                    float ang = (float)ia / nAng * Mathf.PI * 2f;
                    float pliegue = 1f + 0.06f * Mathf.Sin(ang * 5f + t * 4f) * t;
                    verts.Add(new Vector3(pandeoX + Mathf.Cos(ang) * r * pliegue, y, Mathf.Sin(ang) * r * pliegue));
                }
            }

            int fondo = verts.Count;
            verts.Add(new Vector3(0.085f, -0.59f, 0f));

            // Caras exteriores e interiores para que se vea desde abajo y desde arriba sin agujeros.
            for (int iy = 0; iy < nY; iy++)
            {
                int r0 = iy * nAng;
                int r1 = (iy + 1) * nAng;
                for (int ia = 0; ia < nAng; ia++)
                {
                    int ian = (ia + 1) % nAng;
                    // Exterior
                    tris.Add(r0 + ia); tris.Add(r0 + ian); tris.Add(r1 + ia);
                    tris.Add(r0 + ian); tris.Add(r1 + ian); tris.Add(r1 + ia);
                    // Interior
                    tris.Add(r0 + ia); tris.Add(r1 + ia); tris.Add(r0 + ian);
                    tris.Add(r0 + ian); tris.Add(r1 + ia); tris.Add(r1 + ian);
                }
            }

            int ult = nY * nAng;
            for (int ia = 0; ia < nAng; ia++)
            {
                int ian = (ia + 1) % nAng;
                tris.Add(ult + ia); tris.Add(ult + ian); tris.Add(fondo);
                tris.Add(ult + ia); tris.Add(fondo); tris.Add(ult + ian);
            }

            return GuardarMalla("Oficio_BolsaSalabre", verts, tris);
        }

        public static Mesh CharcoOrganico()
        {
            // Charco plano con contorno orgánico irregular lobulado (una sola silueta limpia sin discos superpuestos).
            const int nAng = 28;
            var verts = new List<Vector3>(nAng + 1);
            var tris = new List<int>(nAng * 3);

            verts.Add(new Vector3(0f, 0.008f, 0f));
            for (int i = 0; i < nAng; i++)
            {
                float a = (float)i / nAng * Mathf.PI * 2f;
                float lob = 1.0f
                    + 0.24f * Mathf.Sin(a * 2f + 0.4f)
                    + 0.16f * Mathf.Cos(a * 3f - 0.8f)
                    + 0.09f * Mathf.Sin(a * 5f + 1.3f)
                    + 0.05f * Mathf.Cos(a * 7f - 0.3f);
                verts.Add(new Vector3(Mathf.Cos(a) * 0.52f * lob, 0.004f, Mathf.Sin(a) * 0.34f * lob));
            }

            for (int i = 0; i < nAng; i++)
            {
                int a = 1 + i;
                int b = 1 + (i + 1) % nAng;
                tris.Add(0); tris.Add(b); tris.Add(a);
            }

            return GuardarMalla("Oficio_CharcoOrganico", verts, tris);
        }

        public static Mesh ArcoSalpicadura()
        {
            // Chorro arqueado de agua saltando (media luna líquida afinada en punta y cresta).
            const int nSeg = 10;
            const int nLados = 6;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i <= nSeg; i++)
            {
                float t = (float)i / nSeg;
                // Arco curvo desde (0, 0, 0) hacia arriba (+Y) y adelante (+Z).
                float z = t * 0.48f;
                float y = 0.24f * Mathf.Sin(t * Mathf.PI * 0.92f);
                float r = (0.014f + 0.042f * Mathf.Sin(t * Mathf.PI)) * (1f - t * 0.25f);
                Vector3 centro = new(0f, y, z);
                Vector3 tang = new Vector3(0f, 0.24f * Mathf.PI * 0.92f * Mathf.Cos(t * Mathf.PI * 0.92f), 0.48f).normalized;
                Vector3 n1 = Vector3.right;
                Vector3 n2 = Vector3.Cross(tang, n1).normalized;

                for (int s = 0; s < nLados; s++)
                {
                    float a = (float)s / nLados * Mathf.PI * 2f;
                    verts.Add(centro + (n1 * Mathf.Cos(a) * 0.85f + n2 * Mathf.Sin(a) * 1.15f) * r);
                }
            }

            for (int i = 0; i < nSeg; i++)
            {
                int r0 = i * nLados;
                int r1 = (i + 1) * nLados;
                for (int s = 0; s < nLados; s++)
                {
                    int sn = (s + 1) % nLados;
                    tris.Add(r0 + s); tris.Add(r0 + sn); tris.Add(r1 + s);
                    tris.Add(r0 + sn); tris.Add(r1 + sn); tris.Add(r1 + s);
                }
            }

            return GuardarMalla("Oficio_ArcoSalpicadura", verts, tris);
        }

        public static Mesh ColumnaHumoOscuro(string sufijo, float alto, float radioBase, float radioTope, float curvaX, float curvaZ, float fase)
        {
            // Columna CONTINUA y sinuosa de humo oscuro ascendente (una sola malla orgánica, cero bolas separadas).
            // Sube desde y=0 hasta y=alto ensanchándose con lóbulos ondulantes suaves.
            const int nY = 18;
            const int nAng = 10;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int iy = 0; iy <= nY; iy++)
            {
                float t = (float)iy / nY;
                float y = t * alto;
                // Sinuosidad ascendente en S.
                float cx = curvaX * t + Mathf.Sin(t * Mathf.PI * 2.1f + fase) * (0.14f + 0.14f * t);
                float cz = curvaZ * t + Mathf.Cos(t * Mathf.PI * 1.7f + fase * 1.3f) * (0.09f + 0.08f * t);

                // Se ensancha progresivamente al subir y se cierra suavemente en base y copete.
                float env = Mathf.Sin(Mathf.Pow(t, 0.72f) * Mathf.PI);
                float rBase = Mathf.Lerp(radioBase, radioTope, t) * (0.28f + 0.72f * Mathf.Pow(Mathf.Max(0.001f, env), 0.42f));
                // Bultos suaves de voluta de humo sin cortar la silueta.
                float voluta = 1f + 0.22f * Mathf.Sin(t * Mathf.PI * 4.5f + fase);

                for (int ia = 0; ia < nAng; ia++)
                {
                    float ang = (float)ia / nAng * Mathf.PI * 2f;
                    float ondul = 1f + 0.14f * Mathf.Sin(ang * 2f + t * 7.0f + fase) + 0.08f * Mathf.Cos(ang * 3f - t * 5.0f);
                    float r = rBase * voluta * ondul;
                    verts.Add(new Vector3(cx + Mathf.Cos(ang) * r, y, cz + Mathf.Sin(ang) * r));
                }
            }

            int baseCentro = verts.Count;
            verts.Add(new Vector3(0f, 0f, 0f));
            int topeCentro = verts.Count;
            verts.Add(new Vector3(curvaX, alto, curvaZ));

            for (int iy = 0; iy < nY; iy++)
            {
                int r0 = iy * nAng;
                int r1 = (iy + 1) * nAng;
                for (int ia = 0; ia < nAng; ia++)
                {
                    int ian = (ia + 1) % nAng;
                    tris.Add(r0 + ia); tris.Add(r1 + ia); tris.Add(r0 + ian);
                    tris.Add(r0 + ian); tris.Add(r1 + ia); tris.Add(r1 + ian);
                }
            }

            int ult = nY * nAng;
            for (int ia = 0; ia < nAng; ia++)
            {
                int ian = (ia + 1) % nAng;
                tris.Add(baseCentro); tris.Add(ia); tris.Add(ian);
                tris.Add(ult + ia); tris.Add(topeCentro); tris.Add(ult + ian);
            }

            return GuardarMalla("Oficio_Humo_" + sufijo, verts, tris);
        }

        public static Mesh LlamasFogon()
        {
            // Conjunto de 5 lenguas vivas de fuego (silueta afilada hacia arriba dentro de la boca del fogón).
            var verts = new List<Vector3>();
            var tris = new List<int>();

            var lenguas = new (float x, float z, float ancho, float alto, float inclina)[]
            {
                (-0.18f,  0.00f, 0.085f, 0.25f, -0.04f),
                (-0.07f,  0.02f, 0.105f, 0.34f,  0.03f),
                ( 0.04f, -0.01f, 0.115f, 0.38f, -0.03f),
                ( 0.15f,  0.01f, 0.095f, 0.29f,  0.05f),
                ( 0.23f,  0.00f, 0.075f, 0.22f,  0.04f),
            };

            const int nY = 5;
            const int nAng = 6;
            foreach (var l in lenguas)
            {
                int baseV = verts.Count;
                for (int iy = 0; iy <= nY; iy++)
                {
                    float t = (float)iy / nY;
                    float y = t * l.alto;
                    float r = l.ancho * Mathf.Pow(1f - t, 0.85f) * (0.75f + 0.35f * Mathf.Sin(t * Mathf.PI));
                    float dx = l.inclina * t * t + Mathf.Sin(t * Mathf.PI * 1.5f) * 0.018f;
                    for (int ia = 0; ia < nAng; ia++)
                    {
                        float a = (float)ia / nAng * Mathf.PI * 2f;
                        verts.Add(new Vector3(l.x + dx + Mathf.Cos(a) * r, y, l.z + Mathf.Sin(a) * r * 0.55f));
                    }
                }
                int punta = verts.Count;
                verts.Add(new Vector3(l.x + l.inclina, l.alto + 0.02f, l.z));

                for (int iy = 0; iy < nY; iy++)
                {
                    int r0 = baseV + iy * nAng;
                    int r1 = r0 + nAng;
                    for (int ia = 0; ia < nAng; ia++)
                    {
                        int ian = (ia + 1) % nAng;
                        tris.Add(r0 + ia); tris.Add(r1 + ia); tris.Add(r0 + ian);
                        tris.Add(r0 + ian); tris.Add(r1 + ia); tris.Add(r1 + ian);
                    }
                }
                int ult = baseV + nY * nAng;
                for (int ia = 0; ia < nAng; ia++)
                {
                    int ian = (ia + 1) % nAng;
                    tris.Add(ult + ia); tris.Add(punta); tris.Add(ult + ian);
                }
            }

            return GuardarMalla("Oficio_LlamasFogon", verts, tris);
        }

        public static Mesh CascadaVaporFrio()
        {
            // Velo continuo de vapor frío que SE DERRAMA desde la cima de los bloques de hielo (y=0, z=0)
            // cayendo por el borde hacia abajo (y=-1,22) y volcándose hacia delante (z=+1,15) en lenguas ondulantes.
            const int nU = 14; // ancho horizontal
            const int nV = 12; // caída desde borde superior hasta ras del suelo
            var verts = new List<Vector3>();
            var tris = new List<int>();

            int stride = nU + 1;
            int caraB = (nV + 1) * stride;

            for (int cara = 0; cara < 2; cara++)
            {
                float esp = cara == 0 ? 0.045f : -0.045f;
                for (int iv = 0; iv <= nV; iv++)
                {
                    float v = (float)iv / nV; // 0 = nacimiento alto, 1 = borde inferior arrastrándose
                    // Curva de cascada pesada que cae rápido y luego se tiende horizontal cerca del suelo.
                    float yBase = -1.20f * Mathf.Pow(v, 0.68f);
                    float zBase = 0.22f * v + 0.96f * Mathf.Pow(v, 1.45f);
                    float ancho = Mathf.Lerp(0.76f, 1.38f, Mathf.Pow(v, 0.75f));

                    for (int iu = 0; iu <= nU; iu++)
                    {
                        float u = Mathf.Lerp(-1f, 1f, (float)iu / nU);
                        // Tres festones orgánicos en el borde frontal del vapor.
                        float feston = (0.14f * Mathf.Cos(u * Mathf.PI * 2.5f) + 0.08f * Mathf.Sin(u * Mathf.PI * 4f)) * v;
                        float borde = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                        float ondaY = 0.055f * Mathf.Sin(u * 4.5f + v * 5.0f) * borde;
                        float grueso = esp * borde * (1f - 0.55f * v);

                        float x = u * ancho * 0.5f;
                        float y = yBase + ondaY + grueso * 0.65f;
                        float z = zBase + feston + grueso;
                        verts.Add(new Vector3(x, y, z));
                    }
                }
            }

            for (int iv = 0; iv < nV; iv++)
            {
                for (int iu = 0; iu < nU; iu++)
                {
                    int a = iv * stride + iu;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);

                    int a2 = caraB + a, b2 = caraB + b, c2 = caraB + c, d2 = caraB + d;
                    tris.Add(a2); tris.Add(b2); tris.Add(c2);
                    tris.Add(b2); tris.Add(d2); tris.Add(c2);
                }
            }

            return GuardarMalla("Oficio_CascadaVaporFrio", verts, tris);
        }

        public static Mesh MantoVaporSuelo()
        {
            // Lengua rasa y orgánica de vapor frío arrastrándose pegada al pavimento (y = 0,02..0,12, z = 0..1,35)
            // con tres dedos largos que avanzan hacia el pasillo, en una sola malla continua.
            const int nAng = 32;
            const int nRad = 4;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            verts.Add(new Vector3(0f, 0.11f, 0.12f));
            for (int ir = 1; ir <= nRad; ir++)
            {
                float fr = (float)ir / nRad;
                float y = Mathf.Lerp(0.105f, 0.015f, Mathf.Pow(fr, 1.25f));
                for (int ia = 0; ia < nAng; ia++)
                {
                    float ang = (float)ia / nAng * Mathf.PI * 2f;
                    // Forma asimétrica alargada con 3 lenguas de niebla fría avanzando en +Z.
                    float dedos = 1.0f
                        + 0.28f * Mathf.Sin(ang * 3f - 0.5f)
                        + 0.18f * Mathf.Cos(ang * 5f + 0.9f)
                        + 0.12f * Mathf.Sin(ang * 2f + 1.2f);
                    float rx = 0.96f * fr * dedos;
                    float rz = 0.58f * fr * dedos;
                    float onda = 0.022f * Mathf.Sin(ang * 4f + fr * 3f) * (1f - fr);
                    verts.Add(new Vector3(Mathf.Cos(ang) * rx, Mathf.Max(0.012f, y + onda), Mathf.Sin(ang) * rz + 0.18f * fr));
                }
            }

            // Anillo central.
            for (int ia = 0; ia < nAng; ia++)
            {
                int ian = (ia + 1) % nAng;
                tris.Add(0); tris.Add(1 + ian); tris.Add(1 + ia);
            }
            for (int ir = 0; ir < nRad - 1; ir++)
            {
                int r0 = 1 + ir * nAng;
                int r1 = 1 + (ir + 1) * nAng;
                for (int ia = 0; ia < nAng; ia++)
                {
                    int ian = (ia + 1) % nAng;
                    tris.Add(r0 + ia); tris.Add(r0 + ian); tris.Add(r1 + ia);
                    tris.Add(r0 + ian); tris.Add(r1 + ian); tris.Add(r1 + ia);
                }
            }

            return GuardarMalla("Oficio_MantoVaporSuelo", verts, tris);
        }

        public static Mesh BloqueHieloFacetado()
        {
            // Bloque CÚBICO limpio de hielo cortado a sierra, con caras planas y aristas biseladas rectas (3 %)
            // sin deformación arrugada para lectura inmediata a 320 px.
            float b = 0.468f;
            float e = 0.50f;
            var verts = new List<Vector3>
            {
                // Cara superior biselada (0..3)
                new(-b,  e, -b), new( b,  e, -b), new( b,  e,  b), new(-b,  e,  b),
                // Aro superior exterior (4..7)
                new(-e,  b, -e), new( e,  b, -e), new( e,  b,  e), new(-e,  b,  e),
                // Aro inferior exterior (8..11)
                new(-e, -b, -e), new( e, -b, -e), new( e, -b,  e), new(-e, -b,  e),
                // Cara inferior biselada (12..15)
                new(-b, -e, -b), new( b, -e, -b), new( b, -e,  b), new(-b, -e,  b),
            };

            var tris = new List<int>
            {
                // Tapa superior
                0, 3, 2, 0, 2, 1,
                // Tapa inferior
                12, 13, 14, 12, 14, 15,
            };

            void Cuad(int a, int b0, int c, int d)
            {
                tris.Add(a); tris.Add(b0); tris.Add(c);
                tris.Add(b0); tris.Add(d); tris.Add(c);
            }

            for (int i = 0; i < 4; i++)
            {
                int ni = (i + 1) % 4;
                Cuad(i, ni, 4 + i, 4 + ni);       // bisel superior
                Cuad(4 + i, 4 + ni, 8 + i, 8 + ni);   // caras laterales
                Cuad(8 + i, 8 + ni, 12 + i, 12 + ni); // bisel inferior
            }

            return GuardarMalla("Oficio_BloqueHieloFacetado", verts, tris);
        }

        public static Mesh LonaDobladaHielo()
        {
            // Lona gruesa caída y arrugada cubriendo un costado del hielo con pliegues naturales.
            const int nU = 10;
            const int nV = 10;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            int stride = nU + 1;
            int caraB = (nV + 1) * stride;

            for (int cara = 0; cara < 2; cara++)
            {
                float esp = cara == 0 ? 0.028f : -0.028f;
                for (int iv = 0; iv <= nV; iv++)
                {
                    float v = (float)iv / nV; // 0 = lomo doblado sobre el hielo, 1 = faldón colgando abajo
                    float xBase, yBase;
                    if (v < 0.45f)
                    {
                        float f = v / 0.45f;
                        xBase = Mathf.Lerp(-0.38f, 0.34f, f);
                        yBase = 0.24f - 0.10f * f * f;
                    }
                    else
                    {
                        float f = (v - 0.45f) / 0.55f;
                        xBase = 0.34f + 0.18f * f;
                        yBase = 0.14f - 0.72f * f;
                    }

                    for (int iu = 0; iu <= nU; iu++)
                    {
                        float u = Mathf.Lerp(-0.46f, 0.46f, (float)iu / nU);
                        float pliegue = 0.048f * Mathf.Sin(u * 13f + v * 3.5f) * (0.35f + 0.65f * v);
                        float arruga = 0.032f * Mathf.Cos(v * 9f - u * 4f);
                        verts.Add(new Vector3(xBase + pliegue + esp, yBase + arruga + (v < 0.45f ? esp : 0f), u));
                    }
                }
            }

            for (int iv = 0; iv < nV; iv++)
            {
                for (int iu = 0; iu < nU; iu++)
                {
                    int a = iv * stride + iu;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);

                    int a2 = caraB + a, b2 = caraB + b, c2 = caraB + c, d2 = caraB + d;
                    tris.Add(a2); tris.Add(c2); tris.Add(b2);
                    tris.Add(b2); tris.Add(c2); tris.Add(d2);
                }
            }

            return GuardarMalla("Oficio_LonaDoblada", verts, tris);
        }

        public static Mesh TenazaDeHielo()
        {
            // Tenaza forjada de hielo en forma de pinza curva cruzada (silueta icónica en X/C que cuelga de y=0).
            var verts = new List<Vector3>();
            var tris = new List<int>();

            void AgregarBrazo(Vector3[] pts, float radio)
            {
                const int lados = 6;
                int baseIdx = verts.Count;
                for (int i = 0; i < pts.Length; i++)
                {
                    Vector3 tang = i == 0 ? (pts[1] - pts[0]) :
                                   i == pts.Length - 1 ? (pts[i] - pts[i - 1]) :
                                   (pts[i + 1] - pts[i - 1]);
                    tang = tang.sqrMagnitude > 1e-6f ? tang.normalized : Vector3.down;
                    Vector3 n1 = Vector3.forward;
                    Vector3 n2 = Vector3.Cross(tang, n1).normalized;
                    float r = i == pts.Length - 1 ? radio * 0.45f : radio;
                    for (int s = 0; s < lados; s++)
                    {
                        float a = s * Mathf.PI * 2f / lados;
                        verts.Add(pts[i] + (n1 * Mathf.Cos(a) + n2 * Mathf.Sin(a)) * r);
                    }
                }
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    int r0 = baseIdx + i * lados;
                    int r1 = r0 + lados;
                    for (int s = 0; s < lados; s++)
                    {
                        int sn = (s + 1) % lados;
                        tris.Add(r0 + s); tris.Add(r0 + sn); tris.Add(r1 + s);
                        tris.Add(r0 + sn); tris.Add(r1 + sn); tris.Add(r1 + s);
                    }
                }
            }

            // Cadena/vástago superior y anilla.
            AgregarBrazo(new[]
            {
                new Vector3(0f, 0.00f, 0f),
                new Vector3(0f, -0.22f, 0f),
            }, 0.022f);

            // Dos brazos forjados en pinza curva (izquierdo y derecho) con púas hacia dentro abajo.
            for (int s = -1; s <= 1; s += 2)
            {
                AgregarBrazo(new[]
                {
                    new Vector3(0f, -0.20f, s * 0.01f),
                    new Vector3(s * 0.16f, -0.32f, s * 0.01f),
                    new Vector3(s * 0.28f, -0.52f, s * 0.01f),
                    new Vector3(s * 0.24f, -0.72f, s * 0.01f),
                    new Vector3(s * 0.11f, -0.78f, s * 0.01f),
                }, 0.026f);
            }

            return GuardarMalla("Oficio_TenazaHielo", verts, tris);
        }

        public static Mesh GanchoForjadoJ()
        {
            // Gancho de hierro forjado curvo en J para colgar bloques y sacos de hielo.
            var verts = new List<Vector3>();
            var tris = new List<int>();
            const int lados = 6;
            Vector3[] pts =
            {
                new(0.00f,  0.00f, 0f),
                new(0.00f, -0.38f, 0f),
                new(0.04f, -0.56f, 0f),
                new(0.16f, -0.66f, 0f),
                new(0.28f, -0.60f, 0f),
                new(0.32f, -0.44f, 0f),
                new(0.26f, -0.34f, 0f),
            };

            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 tang = i == 0 ? (pts[1] - pts[0]) :
                               i == pts.Length - 1 ? (pts[i] - pts[i - 1]) :
                               (pts[i + 1] - pts[i - 1]);
                tang = tang.normalized;
                Vector3 n1 = Vector3.forward;
                Vector3 n2 = Vector3.Cross(tang, n1).normalized;
                float r = i == pts.Length - 1 ? 0.012f : 0.026f;
                for (int s = 0; s < lados; s++)
                {
                    float a = s * Mathf.PI * 2f / lados;
                    verts.Add(pts[i] + (n1 * Mathf.Cos(a) + n2 * Mathf.Sin(a)) * r);
                }
            }
            for (int i = 0; i < pts.Length - 1; i++)
            {
                int r0 = i * lados;
                int r1 = r0 + lados;
                for (int s = 0; s < lados; s++)
                {
                    int sn = (s + 1) % lados;
                    tris.Add(r0 + s); tris.Add(r1 + s); tris.Add(r0 + sn);
                    tris.Add(r0 + sn); tris.Add(r1 + s); tris.Add(r1 + sn);
                }
            }

            return GuardarMalla("Oficio_GanchoForjado", verts, tris);
        }

        public static Mesh AnilloForjadoHueco()
        {
            // Toro fino de hierro forjado para la barandilla del hueco del río (hueco real, deja ver el agua!).
            const int nMaj = 14;
            const int nMin = 6;
            const float R = 0.068f;
            const float r = 0.013f;
            var verts = new List<Vector3>(nMaj * nMin);
            var tris = new List<int>(nMaj * nMin * 6);

            for (int i = 0; i < nMaj; i++)
            {
                float a = (float)i / nMaj * Mathf.PI * 2f;
                Vector3 c = new(0f, Mathf.Sin(a) * R, Mathf.Cos(a) * R);
                Vector3 radial = new(0f, Mathf.Sin(a), Mathf.Cos(a));
                for (int j = 0; j < nMin; j++)
                {
                    float b = (float)j / nMin * Mathf.PI * 2f;
                    verts.Add(c + radial * (Mathf.Cos(b) * r) + Vector3.right * (Mathf.Sin(b) * r));
                }
            }

            for (int i = 0; i < nMaj; i++)
            {
                int ni = (i + 1) % nMaj;
                int r0 = i * nMin;
                int r1 = ni * nMin;
                for (int j = 0; j < nMin; j++)
                {
                    int nj = (j + 1) % nMin;
                    tris.Add(r0 + j); tris.Add(r0 + nj); tris.Add(r1 + j);
                    tris.Add(r0 + nj); tris.Add(r1 + nj); tris.Add(r1 + j);
                }
            }

            return GuardarMalla("Oficio_AnilloForjado", verts, tris);
        }

        static Mesh GuardarMalla(string nombre, List<Vector3> verts, List<int> tris)
        {
            var mesh = new Mesh { name = nombre };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            Directory.CreateDirectory(MaterialesBase.CarpetaMallas);
            string ruta = MaterialesBase.CarpetaMallas + nombre + ".asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente && existente.vertexCount > 0)
            {
                UnityEngine.Object.DestroyImmediate(mesh);
                return existente;
            }
            if (!existente)
            {
                AssetDatabase.CreateAsset(mesh, ruta);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existente);
            EditorUtility.SetDirty(existente);
            UnityEngine.Object.DestroyImmediate(mesh);
            return existente;
        }
    }
}
