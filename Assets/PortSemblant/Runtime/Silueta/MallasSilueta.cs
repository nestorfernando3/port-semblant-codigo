using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Silueta
{
    /// <summary>
    /// Generador geométrico de láminas planas impresas para la Silueta:
    /// polígonos extruidos de poco grosor (cartón impreso), aros cerrados sin abertura,
    /// discos planos y trazos rectos con caras delantera, trasera y cantos sólidos para <c>PortSemblant/Impreso</c>.
    /// </summary>
    public static class MallasSilueta
    {
        /// <summary>Crea la túnica acampanada del cartel LA FIGURE (suelo en y=0, cuello en y=1,44).</summary>
        public static Mesh CrearMallaTunica(float grosorZ = ReglasSilueta.GrosorLaminaMetros)
        {
            Vector2[] contorno =
            {
                new(-0.275f, 0.00f),
                new( 0.275f, 0.00f),
                new( 0.228f, 0.22f),
                new( 0.184f, 0.48f),
                new( 0.142f, 0.78f),
                new( 0.118f, 0.98f),
                new( 0.130f, 1.18f),
                new( 0.134f, 1.32f),
                new( 0.105f, 1.41f),
                new( 0.052f, 1.44f),
                new(-0.052f, 1.44f),
                new(-0.105f, 1.41f),
                new(-0.134f, 1.32f),
                new(-0.130f, 1.18f),
                new(-0.118f, 0.98f),
                new(-0.142f, 0.78f),
                new(-0.184f, 0.48f),
                new(-0.228f, 0.22f),
            };
            return CrearLaminaPoligono("Silueta_Tunica", contorno, grosorZ);
        }

        /// <summary>Crea el contorno exterior ampliado del conjunto torso+falda para canto de papel o alto contraste.</summary>
        public static Mesh CrearMallaContornoTunica(float expansion, float grosorZ)
        {
            Vector2[] contorno =
            {
                new(-0.264f - expansion, 0.37f - expansion * 0.5f),
                new( 0.264f + expansion, 0.37f - expansion * 0.5f),
                new( 0.218f + expansion, 0.64f),
                new( 0.176f + expansion, 0.90f),
                new( 0.156f + expansion, 1.18f),
                new( 0.138f + expansion, 1.38f),
                new( 0.106f + expansion, 1.44f + expansion * 0.4f),
                new(-0.106f - expansion, 1.44f + expansion * 0.4f),
                new(-0.138f - expansion, 1.38f),
                new(-0.156f - expansion, 1.18f),
                new(-0.176f - expansion, 0.90f),
                new(-0.218f - expansion, 0.64f),
            };
            return CrearLaminaPoligono("Silueta_ContornoTunica", contorno, grosorZ);
        }

        /// <summary>Crea los cinco pliegues crema verticales sobre la falda del cartel (y=0,40 a y=0,88).</summary>
        public static Mesh CrearMallaPliegues(float grosorZ)
        {
            float[] us = { -0.118f, -0.059f, 0.000f, 0.059f, 0.118f };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i < us.Length; i++)
            {
                float u = us[i];
                Vector2 abajo = new(u * 1.78f, 0.40f);
                Vector2 arriba = new(u * 1.18f, 0.88f);
                AnadirBarraPlana(verts, norms, uvs, tris, abajo, arriba, ancho: 0.022f, grosorZ: grosorZ);
            }

            return ConstruirMalla("Silueta_Pliegues", verts, norms, uvs, tris);
        }

        /// <summary>Crea el torso superior negro de perfil recortado (referencia ayuda_4 y cartel_figure).</summary>
        public static Mesh CrearMallaTorso(float grosorZ = ReglasSilueta.GrosorLaminaMetros)
        {
            Vector2[] contorno =
            {
                new(-0.175f, 0.90f),
                new( 0.175f, 0.90f),
                new( 0.156f, 1.18f),
                new( 0.136f, 1.38f),
                new( 0.105f, 1.44f),
                new(-0.105f, 1.44f),
                new(-0.136f, 1.38f),
                new(-0.156f, 1.18f),
            };
            return CrearLaminaPoligono("Silueta_Torso", contorno, grosorZ);
        }

        /// <summary>Crea la falda acampanada inferior carmín con pliegues verticales crema (y=0,38 a y=0,90).</summary>
        public static Mesh CrearMallaFalda(float grosorZ = ReglasSilueta.GrosorLaminaMetros)
        {
            Vector2[] contorno =
            {
                new(-0.262f, 0.38f),
                new( 0.262f, 0.38f),
                new( 0.218f, 0.64f),
                new( 0.175f, 0.90f),
                new(-0.175f, 0.90f),
                new(-0.218f, 0.64f),
            };
            return CrearLaminaPoligono("Silueta_Falda", contorno, grosorZ);
        }

        /// <summary>Crea el borde negro nítido alrededor de la falda carmín.</summary>
        public static Mesh CrearMallaBordeFalda(float expansion, float grosorZ)
        {
            Vector2[] contorno =
            {
                new(-0.262f - expansion, 0.38f - expansion * 0.8f),
                new( 0.262f + expansion, 0.38f - expansion * 0.8f),
                new( 0.218f + expansion, 0.64f),
                new( 0.175f + expansion, 0.90f + expansion * 0.6f),
                new(-0.175f - expansion, 0.90f + expansion * 0.6f),
                new(-0.218f - expansion, 0.64f),
            };
            return CrearLaminaPoligono("Silueta_BordeFalda", contorno, grosorZ);
        }

        /// <summary>Crea una pierna plana recortada para el paso de perfil (pivote en cadera 0,0 hasta y=-0,42).</summary>
        public static Mesh CrearMallaPierna(float grosorZ)
        {
            Vector2[] contorno =
            {
                new(-0.036f,  0.02f),
                new( 0.036f,  0.02f),
                new( 0.026f, -0.42f),
                new(-0.026f, -0.42f),
            };
            return CrearLaminaPoligono("Silueta_Pierna", contorno, grosorZ);
        }

        /// <summary>Crea la faja de cintura (y=0,88 a y=0,95).</summary>
        public static Mesh CrearMallaFaja(float grosorZ)
        {
            Vector2[] contorno =
            {
                new(-0.180f, 0.885f),
                new( 0.000f, 0.875f),
                new( 0.180f, 0.885f),
                new( 0.176f, 0.940f),
                new( 0.000f, 0.930f),
                new(-0.176f, 0.940f),
            };
            return CrearLaminaPoligono("Silueta_Faja", contorno, grosorZ);
        }

        /// <summary>Crea el cuello recortado que une la túnica al círculo cerrado.</summary>
        public static Mesh CrearMallaCuello(float grosorZ)
        {
            Vector2[] contorno =
            {
                new(-0.036f, 1.41f),
                new( 0.036f, 1.41f),
                new( 0.034f, 1.54f),
                new(-0.034f, 1.54f),
            };
            return CrearLaminaPoligono("Silueta_Cuello", contorno, grosorZ);
        }

        /// <summary>Crea el único brazo plano recortado, originado en el hombro (0, 0) y extendido hacia +X.</summary>
        public static Mesh CrearMallaBrazo(float grosorZ)
        {
            Vector2[] contorno =
            {
                new(-0.028f,  0.042f),
                new( 0.210f, -0.078f),
                new( 0.435f, -0.175f),
                new( 0.465f, -0.120f),
                new( 0.245f, -0.015f),
                new( 0.025f,  0.088f),
            };
            return CrearLaminaPoligono("Silueta_Brazo", contorno, grosorZ);
        }

        /// <summary>Crea un aro 360 grados completamente cerrado (marca del simulacro) con canto sólido.</summary>
        public static Mesh CrearAroCerrado(string nombre, float radioInterior, float radioExterior, float grosorZ, int segmentos = 36)
        {
            segmentos = Mathf.Max(12, segmentos);
            radioInterior = Mathf.Max(0.005f, radioInterior);
            radioExterior = Mathf.Max(radioInterior + 0.005f, radioExterior);
            float hz = Mathf.Max(0.004f, grosorZ) * 0.5f;

            var verts = new List<Vector3>(segmentos * 12);
            var norms = new List<Vector3>(segmentos * 12);
            var uvs = new List<Vector2>(segmentos * 12);
            var tris = new List<int>(segmentos * 24);

            // Cara delantera (+Z) y trasera (-Z).
            for (int cara = 0; cara < 2; cara++)
            {
                float z = cara == 0 ? hz : -hz;
                Vector3 n = cara == 0 ? Vector3.forward : Vector3.back;
                int baseIdx = verts.Count;

                for (int i = 0; i <= segmentos; i++)
                {
                    float u = (float)i / segmentos;
                    float ang = u * Mathf.PI * 2f;
                    float c = Mathf.Cos(ang);
                    float s = Mathf.Sin(ang);

                    verts.Add(new Vector3(c * radioInterior, s * radioInterior, z));
                    norms.Add(n);
                    uvs.Add(new Vector2(u, 0f));

                    verts.Add(new Vector3(c * radioExterior, s * radioExterior, z));
                    norms.Add(n);
                    uvs.Add(new Vector2(u, 1f));
                }

                for (int i = 0; i < segmentos; i++)
                {
                    int a = baseIdx + i * 2;
                    int b = a + 1;
                    int cIdx = a + 2;
                    int d = a + 3;
                    if (cara == 0)
                    {
                        tris.Add(a); tris.Add(b); tris.Add(cIdx);
                        tris.Add(b); tris.Add(d); tris.Add(cIdx);
                    }
                    else
                    {
                        tris.Add(a); tris.Add(cIdx); tris.Add(b);
                        tris.Add(b); tris.Add(cIdx); tris.Add(d);
                    }
                }
            }

            // Canto exterior (normal hacia fuera) y canto interior (normal hacia dentro).
            AnadirCantoCilindrico(verts, norms, uvs, tris, radioExterior, hz, segmentos, haciaFuera: true);
            AnadirCantoCilindrico(verts, norms, uvs, tris, radioInterior, hz, segmentos, haciaFuera: false);

            return ConstruirMalla(nombre, verts, norms, uvs, tris);
        }

        /// <summary>Crea un disco plano cerrado con espesor sólido.</summary>
        public static Mesh CrearDisco(string nombre, float radio, float grosorZ, int segmentos = 36)
        {
            segmentos = Mathf.Max(12, segmentos);
            radio = Mathf.Max(0.005f, radio);
            float hz = Mathf.Max(0.004f, grosorZ) * 0.5f;

            var verts = new List<Vector3>(segmentos * 6 + 4);
            var norms = new List<Vector3>(segmentos * 6 + 4);
            var uvs = new List<Vector2>(segmentos * 6 + 4);
            var tris = new List<int>(segmentos * 12);

            for (int cara = 0; cara < 2; cara++)
            {
                float z = cara == 0 ? hz : -hz;
                Vector3 n = cara == 0 ? Vector3.forward : Vector3.back;
                int centro = verts.Count;
                verts.Add(new Vector3(0f, 0f, z));
                norms.Add(n);
                uvs.Add(new Vector2(0.5f, 0.5f));

                int bordeInicio = verts.Count;
                for (int i = 0; i <= segmentos; i++)
                {
                    float ang = (float)i / segmentos * Mathf.PI * 2f;
                    float c = Mathf.Cos(ang);
                    float s = Mathf.Sin(ang);
                    verts.Add(new Vector3(c * radio, s * radio, z));
                    norms.Add(n);
                    uvs.Add(new Vector2(0.5f + c * 0.5f, 0.5f + s * 0.5f));
                }

                for (int i = 0; i < segmentos; i++)
                {
                    int p0 = bordeInicio + i;
                    int p1 = bordeInicio + i + 1;
                    if (cara == 0)
                    {
                        tris.Add(centro); tris.Add(p0); tris.Add(p1);
                    }
                    else
                    {
                        tris.Add(centro); tris.Add(p1); tris.Add(p0);
                    }
                }
            }

            AnadirCantoCilindrico(verts, norms, uvs, tris, radio, hz, segmentos, haciaFuera: true);
            return ConstruirMalla(nombre, verts, norms, uvs, tris);
        }

        /// <summary>Crea una lámina plana extruida en Z a partir de un polígono 2D simple en orden antihorario (CCW).</summary>
        public static Mesh CrearLaminaPoligono(string nombre, Vector2[] contorno, float grosorZ)
        {
            if (contorno == null || contorno.Length < 3)
                throw new ArgumentException("El contorno debe tener al menos tres vértices.", nameof(contorno));

            Vector2[] pts = AsegurarAntihorario(contorno);
            int n = pts.Length;
            float hz = Mathf.Max(0.004f, grosorZ) * 0.5f;

            Vector2 min = pts[0];
            Vector2 max = pts[0];
            for (int i = 1; i < n; i++)
            {
                min = Vector2.Min(min, pts[i]);
                max = Vector2.Max(max, pts[i]);
            }
            Vector2 span = new(Mathf.Max(0.001f, max.x - min.x), Mathf.Max(0.001f, max.y - min.y));

            List<int> tris2D = TriangularPoligonoSimple(pts);

            var verts = new List<Vector3>(n * 6);
            var norms = new List<Vector3>(n * 6);
            var uvs = new List<Vector2>(n * 6);
            var tris = new List<int>(tris2D.Count * 2 + n * 6);

            // Cara delantera (+Z): el orden CCW en XY produce Cross(B-A, C-A) en +Z (hacia fuera).
            int baseFrente = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(pts[i].x, pts[i].y, hz));
                norms.Add(Vector3.forward);
                uvs.Add(new Vector2((pts[i].x - min.x) / span.x, (pts[i].y - min.y) / span.y));
            }
            for (int i = 0; i < tris2D.Count; i += 3)
            {
                tris.Add(baseFrente + tris2D[i]);
                tris.Add(baseFrente + tris2D[i + 1]);
                tris.Add(baseFrente + tris2D[i + 2]);
            }

            // Cara trasera (-Z): invierte el orden para que Cross apunte a -Z (hacia fuera).
            int baseAtras = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(pts[i].x, pts[i].y, -hz));
                norms.Add(Vector3.back);
                uvs.Add(new Vector2((pts[i].x - min.x) / span.x, (pts[i].y - min.y) / span.y));
            }
            for (int i = 0; i < tris2D.Count; i += 3)
            {
                tris.Add(baseAtras + tris2D[i]);
                tris.Add(baseAtras + tris2D[i + 2]);
                tris.Add(baseAtras + tris2D[i + 1]);
            }

            // Cantos perimetrales sólidos con normales hacia fuera.
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % n];
                Vector2 edge = b - a;
                Vector3 normal = new Vector3(edge.y, -edge.x, 0f).normalized;

                int idx = verts.Count;
                verts.Add(new Vector3(a.x, a.y,  hz));
                verts.Add(new Vector3(b.x, b.y,  hz));
                verts.Add(new Vector3(a.x, a.y, -hz));
                verts.Add(new Vector3(b.x, b.y, -hz));
                for (int k = 0; k < 4; k++) norms.Add(normal);
                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));

                tris.Add(idx);     tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx + 1); tris.Add(idx + 2); tris.Add(idx + 3);
            }

            return ConstruirMalla(nombre, verts, norms, uvs, tris);
        }

        static void AnadirBarraPlana(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector2 a, Vector2 b, float ancho, float grosorZ)
        {
            Vector2 dir = (b - a).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x) * (ancho * 0.5f);
            Vector2[] quad = { a - perp, a + perp, b + perp, b - perp };
            Mesh sub = CrearLaminaPoligono("SubBarra", quad, grosorZ);
            int baseIdx = verts.Count;
            verts.AddRange(sub.vertices);
            norms.AddRange(sub.normals);
            uvs.AddRange(sub.uv);
            int[] subTris = sub.triangles;
            for (int i = 0; i < subTris.Length; i++) tris.Add(baseIdx + subTris[i]);
            UnityEngine.Object.DestroyImmediate(sub);
        }

        static void AnadirCantoCilindrico(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            float radio, float hz, int segmentos, bool haciaFuera)
        {
            int baseIdx = verts.Count;
            for (int i = 0; i <= segmentos; i++)
            {
                float u = (float)i / segmentos;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                Vector3 n = haciaFuera ? new Vector3(c, s, 0f) : new Vector3(-c, -s, 0f);

                verts.Add(new Vector3(c * radio, s * radio, hz));
                norms.Add(n);
                uvs.Add(new Vector2(u, 1f));

                verts.Add(new Vector3(c * radio, s * radio, -hz));
                norms.Add(n);
                uvs.Add(new Vector2(u, 0f));
            }

            for (int i = 0; i < segmentos; i++)
            {
                int a = baseIdx + i * 2;
                int b = a + 1;
                int cIdx = a + 2;
                int d = a + 3;
                if (haciaFuera)
                {
                    tris.Add(a); tris.Add(b); tris.Add(cIdx);
                    tris.Add(b); tris.Add(d); tris.Add(cIdx);
                }
                else
                {
                    tris.Add(a); tris.Add(cIdx); tris.Add(b);
                    tris.Add(b); tris.Add(cIdx); tris.Add(d);
                }
            }
        }

        static Vector2[] AsegurarAntihorario(Vector2[] pts)
        {
            float area2 = 0f;
            for (int i = 0; i < pts.Length; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % pts.Length];
                area2 += (a.x * b.y - b.x * a.y);
            }
            var copia = new Vector2[pts.Length];
            if (area2 >= 0f)
            {
                Array.Copy(pts, copia, pts.Length);
            }
            else
            {
                for (int i = 0; i < pts.Length; i++)
                    copia[i] = pts[pts.Length - 1 - i];
            }
            return copia;
        }

        /// <summary>Triangulación por recorte de orejas para polígonos simples 2D en orden CCW.</summary>
        static List<int> TriangularPoligonoSimple(Vector2[] pts)
        {
            var indices = new List<int>(pts.Length);
            for (int i = 0; i < pts.Length; i++) indices.Add(i);

            var tris = new List<int>((pts.Length - 2) * 3);
            int guardia = pts.Length * pts.Length;

            while (indices.Count > 3 && guardia-- > 0)
            {
                bool encontroOreja = false;
                for (int i = 0; i < indices.Count; i++)
                {
                    int iPrev = indices[(i - 1 + indices.Count) % indices.Count];
                    int iCurr = indices[i];
                    int iNext = indices[(i + 1) % indices.Count];

                    Vector2 a = pts[iPrev];
                    Vector2 b = pts[iCurr];
                    Vector2 c = pts[iNext];
                    if (ProductoCruz2D(a, b, c) <= 0.000001f) continue;

                    bool contieneOtro = false;
                    for (int j = 0; j < indices.Count; j++)
                    {
                        int test = indices[j];
                        if (test == iPrev || test == iCurr || test == iNext) continue;
                        if (PuntoEnTriangulo(pts[test], a, b, c))
                        {
                            contieneOtro = true;
                            break;
                        }
                    }

                    if (!contieneOtro)
                    {
                        tris.Add(iPrev);
                        tris.Add(iCurr);
                        tris.Add(iNext);
                        indices.RemoveAt(i);
                        encontroOreja = true;
                        break;
                    }
                }

                if (!encontroOreja)
                {
                    // Respaldo seguro para polígonos casi colineales.
                    tris.Add(indices[0]);
                    tris.Add(indices[1]);
                    tris.Add(indices[2]);
                    indices.RemoveAt(1);
                }
            }

            if (indices.Count == 3)
            {
                tris.Add(indices[0]);
                tris.Add(indices[1]);
                tris.Add(indices[2]);
            }

            return tris;
        }

        static float ProductoCruz2D(Vector2 a, Vector2 b, Vector2 c) =>
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        static bool PuntoEnTriangulo(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float c1 = ProductoCruz2D(a, b, p);
            float c2 = ProductoCruz2D(b, c, p);
            float c3 = ProductoCruz2D(c, a, p);
            return c1 >= -0.00001f && c2 >= -0.00001f && c3 >= -0.00001f;
        }

        static Mesh ConstruirMalla(string nombre, List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris)
        {
            var m = new Mesh
            {
                name = nombre,
                vertices = verts.ToArray(),
                normals = norms.ToArray(),
                uv = uvs.ToArray(),
                triangles = tris.ToArray(),
            };
            m.RecalculateBounds();
            return m;
        }
    }
}
