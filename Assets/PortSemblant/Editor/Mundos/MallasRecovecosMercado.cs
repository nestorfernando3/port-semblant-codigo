using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Genera y guarda mallas low-poly hechas por código en <c>Assets/PortSemblant/Mallas/</c>
    /// para los objetos singulares de los recovecos del Mercado (barca volcada, jarrones completos,
    /// a medio hacer, rotos y añicos, moldes de yeso y macetas) con leve pulso manual.
    /// </summary>
    public static class MallasRecovecosMercado
    {
        public static Mesh BarcaVolcada()
        {
            const int nLen = 12;
            const int nArc = 10;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            int stride = nArc + 1;
            for (int i = 0; i <= nLen; i++)
            {
                float t = (float)i / nLen;
                float z = -1.65f + t * 3.30f;
                float perfil = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI));
                float ancho = 0.08f + 0.72f * Mathf.Pow(perfil, 0.72f);
                float alto = 0.16f + 0.50f * Mathf.Pow(perfil, 0.65f);
                for (int j = 0; j <= nArc; j++)
                {
                    float ang = ((float)j / nArc) * Mathf.PI;
                    float x = -Mathf.Cos(ang) * ancho;
                    float y = Mathf.Sin(ang) * alto;
                    float pulso = Mathf.Sin(i * 2.1f + j * 1.7f) * 0.012f;
                    verts.Add(new Vector3(x + pulso, Mathf.Max(0f, y + pulso * 0.5f), z));
                }
            }

            int offsetInt = verts.Count;
            for (int k = 0; k < offsetInt; k++)
            {
                Vector3 v = verts[k];
                verts.Add(new Vector3(v.x * 0.92f, Mathf.Max(0.01f, v.y - 0.05f), v.z * 0.96f));
            }

            for (int i = 0; i < nLen; i++)
            {
                for (int j = 0; j < nArc; j++)
                {
                    int a = i * stride + j;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);

                    int ai = offsetInt + a, bi = offsetInt + b, ci = offsetInt + c, di = offsetInt + d;
                    tris.Add(ai); tris.Add(bi); tris.Add(ci);
                    tris.Add(bi); tris.Add(di); tris.Add(ci);
                }
            }

            return GuardarMalla("Recoveco_BarcaVolcada", verts, tris);
        }

        public static Mesh JarronTorneado()
        {
            (float r, float y)[] perfil =
            {
                (0.13f, 0.00f),
                (0.15f, 0.07f),
                (0.23f, 0.23f),
                (0.24f, 0.38f),
                (0.16f, 0.52f),
                (0.105f, 0.62f),
                (0.145f, 0.70f),
                (0.135f, 0.73f),
                (0.095f, 0.72f),
                (0.08f, 0.60f),
            };
            return Revolucion("Recoveco_Jarron", perfil, 14, cerrarBase: true, pulso: 0.005f);
        }

        /// <summary>Jarrón a medio tornear (sin cuello afinado y con borde irregular de barro crudo).</summary>
        public static Mesh JarronMedioHacer()
        {
            (float r, float y)[] perfil =
            {
                (0.14f, 0.00f),
                (0.17f, 0.09f),
                (0.24f, 0.24f),
                (0.22f, 0.38f),
                (0.18f, 0.46f),
                (0.14f, 0.45f),
                (0.15f, 0.32f),
            };
            return Revolucion("Recoveco_JarronMedio", perfil, 12, cerrarBase: true, pulso: 0.015f);
        }

        /// <summary>Jarrón partido diagonalmente con boca quebrada para el suelo de E2.</summary>
        public static Mesh JarronRoto()
        {
            (float r, float y)[] perfil =
            {
                (0.13f, 0.00f),
                (0.16f, 0.08f),
                (0.23f, 0.24f),
                (0.21f, 0.38f),
                (0.17f, 0.42f),
                (0.14f, 0.36f),
            };
            const int segs = 12;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < perfil.Length; i++)
            {
                (float r, float y) = perfil[i];
                for (int s = 0; s < segs; s++)
                {
                    float ang = (float)s / segs * Mathf.PI * 2f;
                    // Recorte oblicuo y dentado en los anillos superiores para simular fractura.
                    float rotura = i >= 3 ? (Mathf.Sin(ang) * 0.11f + Mathf.Cos(ang * 3f) * 0.03f) : 0f;
                    float yy = Mathf.Max(0.06f, y + rotura);
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, yy, Mathf.Sin(ang) * r));
                }
            }
            for (int i = 0; i < perfil.Length - 1; i++)
            {
                int rowA = i * segs;
                int rowB = (i + 1) * segs;
                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    tris.Add(rowA + s); tris.Add(rowB + s); tris.Add(rowA + sn);
                    tris.Add(rowA + sn); tris.Add(rowB + s); tris.Add(rowB + sn);
                }
            }
            int centro = verts.Count;
            verts.Add(Vector3.zero);
            for (int s = 0; s < segs; s++)
            {
                int sn = (s + 1) % segs;
                tris.Add(centro); tris.Add(s); tris.Add(sn);
            }
            return GuardarMalla("Recoveco_JarronRoto", verts, tris);
        }

        /// <summary>Media carcasa de molde de alfarero abierta.</summary>
        public static Mesh MoldeMitad()
        {
            (float r, float y)[] perfil =
            {
                (0.17f, 0.00f),
                (0.27f, 0.26f),
                (0.28f, 0.42f),
                (0.20f, 0.62f),
                (0.18f, 0.72f),
            };
            const int nArc = 7;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int stride = nArc + 1;
            for (int i = 0; i < perfil.Length; i++)
            {
                (float r, float y) = perfil[i];
                for (int j = 0; j <= nArc; j++)
                {
                    float ang = ((float)j / nArc) * Mathf.PI;
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r));
                }
            }
            int offsetInt = verts.Count;
            for (int i = 0; i < perfil.Length; i++)
            {
                (float r, float y) = perfil[i];
                float ri = Mathf.Max(0.06f, r - 0.055f);
                for (int j = 0; j <= nArc; j++)
                {
                    float ang = ((float)j / nArc) * Mathf.PI;
                    verts.Add(new Vector3(Mathf.Cos(ang) * ri, y, Mathf.Sin(ang) * ri));
                }
            }
            for (int i = 0; i < perfil.Length - 1; i++)
            {
                for (int j = 0; j < nArc; j++)
                {
                    int a = i * stride + j, b = a + 1, c = a + stride, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                    int ai = offsetInt + a, bi = offsetInt + b, ci = offsetInt + c, di = offsetInt + d;
                    tris.Add(ai); tris.Add(ci); tris.Add(bi);
                    tris.Add(bi); tris.Add(ci); tris.Add(di);
                }
            }
            return GuardarMalla("Recoveco_MoldeMitad", verts, tris);
        }

        public static Mesh MacetaBarro()
        {
            (float r, float y)[] perfil =
            {
                (0.16f, 0.00f),
                (0.22f, 0.34f),
                (0.26f, 0.36f),
                (0.26f, 0.43f),
                (0.22f, 0.43f),
                (0.21f, 0.36f),
            };
            return Revolucion("Recoveco_Maceta", perfil, 14, cerrarBase: true, pulso: 0.006f);
        }

        static Mesh Revolucion(string nombre, (float r, float y)[] perfil, int segs, bool cerrarBase, float pulso)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            int anillos = perfil.Length;
            for (int i = 0; i < anillos; i++)
            {
                (float r, float y) = perfil[i];
                for (int s = 0; s < segs; s++)
                {
                    float ang = (float)s / segs * Mathf.PI * 2f;
                    float jitter = Mathf.Sin(i * 3.1f + s * 2.3f) * pulso;
                    verts.Add(new Vector3(Mathf.Cos(ang) * (r + jitter), y, Mathf.Sin(ang) * (r + jitter)));
                }
            }

            for (int i = 0; i < anillos - 1; i++)
            {
                int rowA = i * segs;
                int rowB = (i + 1) * segs;
                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    tris.Add(rowA + s); tris.Add(rowB + s); tris.Add(rowA + sn);
                    tris.Add(rowA + sn); tris.Add(rowB + s); tris.Add(rowB + sn);
                }
            }

            if (cerrarBase)
            {
                int centro = verts.Count;
                verts.Add(new Vector3(0f, perfil[0].y, 0f));
                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    tris.Add(centro); tris.Add(s); tris.Add(sn);
                }
            }

            return GuardarMalla(nombre, verts, tris);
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
            return existente;
        }
    }
}
