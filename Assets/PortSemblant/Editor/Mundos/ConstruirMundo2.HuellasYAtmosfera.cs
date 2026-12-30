using System.Collections.Generic;
using System.IO;
using PortSemblant.Juego;
using PortSemblant.Mundo2;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Huellas de uso a lo largo de la ruta del café (surcos de carretilla, suelo pulido, marcas de
    /// manos a la altura del hombro en puertas, sogas gastadas, tiza de cuentas, granos en las juntas,
    /// silla y taza de descanso), haces de luz pintados con polvo sin luces nuevas, y manchas de tinta
    /// verdaderas y falsas (que responden por igual al mojar el hilo).
    /// </summary>
    public sealed partial class ConstruirMundo2
    {
        public const string RutaTexturaHazLuz = CarpetaDatos + "Texturas/HazDeLuzAlmacenes.png";
        public const string RutaMaterialHazLuz = CarpetaMaterialesM2 + "Mundo2_HazDeLuz.mat";
        public const string RutaTexturaPolvoBlando = CarpetaDatos + "Texturas/PolvoBlandoAlmacenes.png";
        public const string RutaMaterialPolvoBlando = CarpetaMaterialesM2 + "Mundo2_PolvoBlando.mat";
        public const string RutaTexturaSueloPulido = CarpetaDatos + "Texturas/SueloPulidoAlmacenes.png";
        public const string RutaMaterialSueloPulido = CarpetaMaterialesM2 + "Mundo2_SueloPulidoWash.mat";

        static void ConstruirHuellasDeUsoYAtmosfera(Transform raiz, MaterialesBase m)
        {
            Material cafe = MaterialM2("cafe") ?? m.Tinta;
            Material polvoClaro = MaterialM2("polvo_claro") ?? m.Papel;
            Material pintura = MaterialM2("pintura") ?? m.Tinta;
            Material melaza = MaterialM2("melaza") ?? m.Tinta;
            Material hielo = MaterialM2("hielo") ?? m.Papel;
            Material sacoClaro = MaterialM2("saco_claro") ?? m.Papel;

            Transform huellas = MaterialesBase.Contenedor("Huellas de uso y ruta del café", raiz);

            // 1. Primer término de carga visible ya en llegada (flancos sin tapar paso ni signos) y a lo largo de la ruta.
            InstanciarM2("Almacen_CarretillaCafe", huellas, new Vector3(-3.35f, 0f, 15.8f), 54f, "CarretillaLlegada_Oeste");
            InstanciarM2("Almacen_CarretillaCafe", huellas, new Vector3(4.35f, 0f, 16.4f), -58f, "CarretillaLlegada_Este");
            InstanciarM2("Almacen_CarretillaCafe", huellas, new Vector3(10.6f, 0f, 38.6f), -34f, "CarretillaInteriorNaveSur", conColision: false);
            InstanciarM2("Almacen_CarretillaCafe", huellas, new Vector3(40.2f, 0f, 33.8f), 26f, "CarretillaPasoEntrada");
            InstanciarM2("Almacen_CarretillaCafe", huellas, new Vector3(54.8f, 0f, 66.2f), -62f, "CarretillaNaveCafe");

            // 2. Surcos de carretilla con granos en juntas dibujando la ruta del café del muelle a la nave alta.
            //    En la explanada de llegada corren por el flanco este (no bajo el eje de entrada) para no confundirse
            //    con las huellas de mancha ni los sellos impresos de la Silueta en escala de grises.
            (Vector3 pos, float yaw)[] surcos =
            {
                // Flanco este de la explanada hacia el muelle de carga.
                (new Vector3(4.10f, 0.004f, 18.6f), 14f),
                (new Vector3(5.30f, 0.004f, 22.8f), 42f),
                (new Vector3(6.80f, 0.004f, 26.2f), 74f),
                // Muelle de carga este (Z = 27.0, despejado al sur de las pistas de los signos).
                (new Vector3(9.6f, 0.004f, 27.0f), 90f),
                (new Vector3(13.8f, 0.004f, 27.0f), 90f),
                (new Vector3(18.0f, 0.004f, 27.0f), 90f),
                (new Vector3(22.2f, 0.004f, 27.0f), 90f),
                (new Vector3(26.4f, 0.004f, 27.0f), 90f),
                (new Vector3(30.6f, 0.004f, 27.0f), 90f),
                (new Vector3(34.8f, 0.004f, 27.0f), 90f),
                (new Vector3(39.0f, 0.004f, 27.0f), 90f),
                (new Vector3(43.0f, 0.004f, 28.8f), 46f),
                // Paso entre naves rumbo a la Nave Alta del Café.
                (new Vector3(44.8f, 0.004f, 33.4f), 2f),
                (new Vector3(44.8f, 0.004f, 37.8f), 0f),
                (new Vector3(44.8f, 0.004f, 42.2f), -2f),
                (new Vector3(44.8f, 0.004f, 46.6f), 0f),
                (new Vector3(44.8f, 0.004f, 51.0f), 2f),
                (new Vector3(44.8f, 0.004f, 55.4f), 0f),
                (new Vector3(44.6f, 0.004f, 59.8f), -4f),
                // Desembocadura en la Nave Alta del Café hacia la tarima de descarga y báscula.
                (new Vector3(44.0f, 0.004f, 64.2f), -18f),
                (new Vector3(42.4f, 0.004f, 66.8f), -48f),
                // Ramal entrando al vano abierto de la Nave Sur (profundidad visible desde llegada).
                (new Vector3(10.8f, 0.004f, 33.2f), 4f),
                (new Vector3(11.0f, 0.004f, 37.4f), 0f),
            };
            for (int i = 0; i < surcos.Length; i++)
                InstanciarM2("Almacen_SurcoCarretilla", huellas, surcos[i].pos, surcos[i].yaw,
                    $"SurcoCarretilla_{i:D2}", conColision: false, proyectarSombra: false);

            // 3. Suelo pulido por el paso repetido: aguada suave sin bordes de tinta rectangulares.
            Transform pulidos = MaterialesBase.Contenedor("Suelo pulido por el paso", huellas);
            Material matPulido = AsegurarMaterialSueloPulido();
            (Vector3 pos, Vector2 tam, float yaw)[] tramosPulidos =
            {
                (new Vector3(0.45f, 0.010f, 17.6f), new Vector2(2.2f, 6.8f), 11f),
                (new Vector3(3.60f, 0.010f, 24.4f), new Vector2(2.2f, 6.4f), 54f),
                (new Vector3(15.5f, 0.010f, 27.0f), new Vector2(2.2f, 16.0f), 90f),
                (new Vector3(33.0f, 0.010f, 27.0f), new Vector2(2.2f, 15.0f), 90f),
                (new Vector3(11.0f, 0.010f, 35.6f), new Vector2(3.6f, 5.2f), 0f),
                (new Vector3(-4.6f, 0.010f, 35.6f), new Vector2(2.8f, 4.6f), 0f),
                (new Vector3(44.8f, 0.010f, 46.8f), new Vector2(2.4f, 22.0f), 0f),
                (new Vector3(43.2f, 0.010f, 65.4f), new Vector2(2.8f, 5.6f), -24f),
                (new Vector3(41.2f, 0.010f, 67.8f), new Vector2(5.2f, 2.6f), 0f),
                (new Vector3(48.4f, 0.010f, 75.8f), new Vector2(4.2f, 4.4f), 0f),
            };
            for (int i = 0; i < tramosPulidos.Length; i++)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"SueloPulido_{i:D2}";
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(pulidos, false);
                q.transform.localPosition = tramosPulidos[i].pos;
                q.transform.localRotation = Quaternion.Euler(90f, tramosPulidos[i].yaw, 0f);
                q.transform.localScale = new Vector3(tramosPulidos[i].tam.x, tramosPulidos[i].tam.y, 1f);
                Renderer r = q.GetComponent<Renderer>();
                r.sharedMaterial = matPulido;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            // 4. Marcas de manos a la altura del hombro (y = 1,36 m) bien salientes sobre hojas y jambas de las naves.
            (Vector3 pos, float yaw)[] marcasHombro =
            {
                // Hojas abiertas y jambas de la Nave Sur (visibles desde llegada y desde el vano).
                (new Vector3(-8.05f, 1.36f, 35.38f), 180f),
                (new Vector3(-1.45f, 1.36f, 35.42f), 180f),
                (new Vector3(5.65f, 1.36f, 35.38f), 180f),
                (new Vector3(16.45f, 1.36f, 35.38f), 180f),
                // Puertas y esquinas del paso entre naves.
                (new Vector3(52.32f, 1.36f, 39.2f), -90f),
                (new Vector3(52.32f, 1.36f, 50.8f), -90f),
                (new Vector3(37.68f, 1.36f, 40.4f), 90f),
                (new Vector3(37.68f, 1.36f, 48.2f), 90f),
                // Hojas abiertas de la Nave Alta del Café y pilar oeste.
                (new Vector3(42.25f, 1.36f, 75.44f), 180f),
                (new Vector3(54.45f, 1.36f, 75.44f), 180f),
                (new Vector3(35.16f, 1.36f, 63.5f), 90f),
            };
            for (int i = 0; i < marcasHombro.Length; i++)
                InstanciarM2("Almacen_MarcasHombro", huellas, marcasHombro[i].pos, marcasHombro[i].yaw,
                    $"MarcasHombro_{i:D2}", conColision: false, proyectarSombra: false);

            // 5. Sogas gastadas y deshilachadas en muelle, boca de nave, paso y junto a la tarima del café.
            (Vector3 pos, float yaw)[] sogas =
            {
                (new Vector3(-2.35f, 0f, 16.4f), 28f),
                (new Vector3(2.85f, 0f, 16.2f), -134f),
                (new Vector3(7.45f, 0f, 34.4f), 112f),
                (new Vector3(40.1f, 0f, 41.8f), 76f),
                (new Vector3(37.6f, 0f, 71.8f), -48f),
                (new Vector3(45.2f, 0f, 66.4f), 156f),
            };
            for (int i = 0; i < sogas.Length; i++)
                InstanciarM2("Almacen_SogaGastada", huellas, sogas[i].pos, sogas[i].yaw,
                    $"SogaGastada_{i:D2}", conColision: false, proyectarSombra: false);

            // 6. Tablones con tiza de cuentas (grupos de cinco) bien visibles junto a portones y en la nave del café.
            (Vector3 pos, float yaw)[] tizas =
            {
                (new Vector3(4.55f, 1.48f, 35.38f), 180f),
                (new Vector3(17.45f, 1.48f, 35.38f), 180f),
                (new Vector3(-8.55f, 1.48f, 35.38f), 180f),
                (new Vector3(52.32f, 1.48f, 45.2f), -90f),
                (new Vector3(41.25f, 1.48f, 75.44f), 180f),
                (new Vector3(55.45f, 1.48f, 75.44f), 180f),
            };
            for (int i = 0; i < tizas.Length; i++)
                InstanciarM2("Almacen_TizaCuentas", huellas, tizas[i].pos, tizas[i].yaw,
                    $"TizaCuentas_{i:D2}", conColision: false, proyectarSombra: false);

            // 7. Granos de café atrapados en las juntas de tablones en llegada, paso y nave del café.
            Transform granos = MaterialesBase.Contenedor("Granos en las juntas", huellas);
            Vector3[] puntosGranos =
            {
                new(-1.1f, 0.014f, 13.8f), new(1.4f, 0.014f, 17.2f), new(0.8f, 0.014f, 20.6f),
                new(3.2f, 0.014f, 24.0f), new(10.8f, 0.014f, 27.1f), new(24.2f, 0.014f, 26.9f),
                new(38.6f, 0.014f, 27.2f), new(44.6f, 0.014f, 36.2f), new(44.9f, 0.014f, 45.0f),
                new(44.7f, 0.014f, 54.6f), new(43.6f, 0.014f, 64.8f), new(42.0f, 0.014f, 67.6f),
                new(40.1f, 0.014f, 68.2f), new(44.2f, 0.014f, 68.4f), new(48.6f, 0.014f, 68.8f),
            };
            for (int i = 0; i < puntosGranos.Length; i++)
            {
                Vector3 baseP = puntosGranos[i];
                for (int k = 0; k < 4; k++)
                {
                    float ox = (k - 1.5f) * 0.14f + Mathf.Sin(i * 3.1f + k) * 0.04f;
                    float oz = Mathf.Cos(i * 2.7f + k * 1.9f) * 0.05f;
                    Transform g = MaterialesBase.Pieza(PrimitiveType.Sphere, $"GranoJunta_{i}_{k}", granos,
                        baseP + new Vector3(ox, 0f, oz), new Vector3(0.065f, 0.022f, 0.044f), cafe, false);
                    g.localRotation = Quaternion.Euler(0f, (i * 29f + k * 47f) % 180f, 0f);
                    g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // 8. Silla gastada con almohadilla de carga y cajón con taza de descanso (en ruta y en la nave del café).
            InstanciarM2("Almacen_SillaDescanso", huellas, new Vector3(39.4f, 0f, 52.8f), 54f, "SillaDescanso_Paso");
            InstanciarM2("Almacen_SillaDescanso", huellas, new Vector3(36.6f, 0f, 68.2f), 62f, "SillaDescanso_NaveCafe");

            // 9. Haces de luz de media mañana pintados con motas de polvo flotando (CERO luces dinámicas nuevas).
            ConstruirHacesDeLuzYPolvo(raiz, polvoClaro);

            // 10. Manchas de tinta en tramos del recorrido: verdaderas y falsas de la misma tinta (responden por igual).
            ConstruirManchasDeTintaRecorrido(raiz, pintura, melaza, cafe, hielo, sacoClaro);
        }

        static void ConstruirHacesDeLuzYPolvo(Transform raiz, Material polvoClaro)
        {
            Transform atm = MaterialesBase.Contenedor("Atmósfera: Haces de luz y polvo", raiz);
            Material matHaz = AsegurarMaterialHazDeLuz();

            // Todos los haces quedan dentro de los vanos abiertos o detrás/al costado de los signos,
            // fuera de los rayos de comprobación de letreros y SoporteFormas.
            (string nombre, Vector3 pos, Vector3 rot, Vector3 esc)[] haces =
            {
                // Interior de los vanos abiertos de la Nave Sur (profundidad visible desde llegada).
                ("HazLuz_NaveSurOeste", new Vector3(-4.6f, 3.8f, 40.6f), new Vector3(16f, -32f, 22f), new Vector3(3.8f, 7.2f, 1f)),
                ("HazLuz_NaveSurCentroA", new Vector3(9.6f, 4.1f, 40.8f), new Vector3(16f, -32f, 22f), new Vector3(4.4f, 7.8f, 1f)),
                ("HazLuz_NaveSurCentroB", new Vector3(13.4f, 4.0f, 43.6f), new Vector3(16f, -32f, 22f), new Vector3(3.6f, 7.4f, 1f)),
                // Nave Alta del Café: detrás de la tarima del saco, flanco este hacia báscula y vano abierto norte.
                ("HazLuz_CafeFondoSaco", new Vector3(43.0f, 4.4f, 72.8f), new Vector3(14f, -34f, 24f), new Vector3(3.8f, 7.8f, 1f)),
                ("HazLuz_CafeNaveEste", new Vector3(50.8f, 4.5f, 71.0f), new Vector3(14f, -34f, 24f), new Vector3(4.2f, 8.2f, 1f)),
                ("HazLuz_CafeNaveOeste", new Vector3(36.6f, 4.3f, 72.4f), new Vector3(14f, -34f, 24f), new Vector3(3.1f, 7.4f, 1f)),
                ("HazLuz_CafeAnexoA", new Vector3(46.2f, 4.2f, 78.6f), new Vector3(14f, -34f, 24f), new Vector3(4.0f, 7.6f, 1f)),
                ("HazLuz_CafeAnexoB", new Vector3(50.8f, 4.1f, 80.2f), new Vector3(14f, -34f, 24f), new Vector3(3.6f, 7.2f, 1f)),
            };

            for (int i = 0; i < haces.Length; i++)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = haces[i].nombre;
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(atm, false);
                q.transform.localPosition = haces[i].pos;
                q.transform.localRotation = Quaternion.Euler(haces[i].rot);
                q.transform.localScale = haces[i].esc;
                Renderer r = q.GetComponent<Renderer>();
                r.sharedMaterial = matHaz;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            // Motas pintadas de polvo de café flotando dentro de los haces (congeladas con ReducirMovimiento).
            Transform contPolvo = MaterialesBase.Contenedor("PolvoEnHaces", atm);
            var motas = new List<PolvoLuzAlmacenes.MotaPolvo>();
            Vector3[] centrosPolvo =
            {
                new(10.6f, 2.5f, 40.8f),
                new(43.2f, 2.7f, 72.8f),
                new(50.4f, 2.8f, 71.2f),
                new(48.0f, 2.6f, 78.8f),
            };
            int idx = 0;
            for (int c = 0; c < centrosPolvo.Length; c++)
            {
                for (int k = 0; k < 7; k++)
                {
                    float a = (k / 7f) * Mathf.PI * 2f + c * 1.1f;
                    float rad = 0.65f + (k % 3) * 0.55f;
                    float dy = ((k % 4) - 1.5f) * 0.65f;
                    Vector3 p = centrosPolvo[c] + new Vector3(Mathf.Cos(a) * rad, dy, Mathf.Sin(a) * rad * 0.7f);
                    float tam = 0.042f + (k % 3) * 0.016f;
                    Transform mPolvo = MaterialesBase.Pieza(PrimitiveType.Sphere, $"MotaPolvo_{idx:D2}", contPolvo,
                        p, new Vector3(tam, tam * 0.7f, tam), polvoClaro, false);
                    mPolvo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    motas.Add(new PolvoLuzAlmacenes.MotaPolvo
                    {
                        transform = mPolvo,
                        baseLocal = p,
                        fase = idx * 0.87f,
                        amplitud = 0.08f + (k % 3) * 0.035f,
                        velocidad = 0.55f + (k % 4) * 0.14f,
                    });
                    idx++;
                }
            }
            contPolvo.gameObject.AddComponent<PolvoLuzAlmacenes>().Preparar(motas.ToArray());
        }

        static Material AsegurarMaterialHazDeLuz()
        {
            AsegurarCarpetaAsset(CarpetaDatos + "Texturas/");
            if (!File.Exists(RutaTexturaHazLuz))
            {
                const int w = 64, h = 128;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false);
                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)(h - 1);
                    float vertical = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.28f, v))
                                     * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.0f, 0.72f, v));
                    for (int x = 0; x < w; x++)
                    {
                        float u = x / (float)(w - 1);
                        float borde = Mathf.Sin(u * Mathf.PI);
                        float estrias = 0.76f + 0.24f * Mathf.Sin(u * Mathf.PI * 5f + 0.4f) * Mathf.Cos(u * Mathf.PI * 3f);
                        float a = Mathf.Clamp01(borde * borde * vertical * estrias);
                        tex.SetPixel(x, y, new Color(1f, 0.97f, 0.89f, a));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(RutaTexturaHazLuz, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(RutaTexturaHazLuz, ImportAssetOptions.ForceSynchronousImport);

                var imp = AssetImporter.GetAtPath(RutaTexturaHazLuz) as TextureImporter;
                if (imp)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.alphaIsTransparency = true;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
            }

            Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexturaHazLuz);
            Shader sh = Shader.Find("Sprites/Default");
            if (!sh) sh = Shader.Find("Universal Render Pipeline/Unlit");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialHazLuz);
            if (!mat)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, RutaMaterialHazLuz);
            }
            mat.shader = sh;
            mat.mainTexture = textura;
            mat.color = new Color(1.0f, 0.96f, 0.86f, 0.22f);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static Material AsegurarMaterialPolvoBlando()
        {
            AsegurarCarpetaAsset(CarpetaDatos + "Texturas/");
            if (!File.Exists(RutaTexturaPolvoBlando))
            {
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false);
                for (int y = 0; y < s; y++)
                {
                    float ny = (y / (float)(s - 1)) * 2f - 1f;
                    for (int x = 0; x < s; x++)
                    {
                        float nx = (x / (float)(s - 1)) * 2f - 1f;
                        float r = Mathf.Sqrt(nx * nx * 0.85f + ny * ny * 1.15f);
                        float ang = Mathf.Atan2(ny, nx);
                        float lobulo = 1f + 0.16f * Mathf.Sin(ang * 3f + 0.8f) + 0.10f * Mathf.Cos(ang * 5f - 0.5f);
                        float dist = r / lobulo;
                        float a = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.18f, 0.96f, dist));
                        float grano = 0.84f + 0.16f * Mathf.Sin(x * 0.37f + y * 0.23f) * Mathf.Cos(x * 0.19f - y * 0.41f);
                        tex.SetPixel(x, y, new Color(0.95f, 0.91f, 0.82f, Mathf.Clamp01(a * a * grano)));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(RutaTexturaPolvoBlando, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(RutaTexturaPolvoBlando, ImportAssetOptions.ForceSynchronousImport);

                var imp = AssetImporter.GetAtPath(RutaTexturaPolvoBlando) as TextureImporter;
                if (imp)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.alphaIsTransparency = true;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
            }

            Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexturaPolvoBlando);
            Shader sh = Shader.Find("Sprites/Default");
            if (!sh) sh = Shader.Find("Universal Render Pipeline/Unlit");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialPolvoBlando);
            if (!mat)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, RutaMaterialPolvoBlando);
            }
            mat.shader = sh;
            mat.mainTexture = textura;
            mat.color = new Color(0.96f, 0.91f, 0.80f, 0.58f);
            mat.renderQueue = 3010;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material AsegurarMaterialSueloPulido()
        {
            AsegurarCarpetaAsset(CarpetaDatos + "Texturas/");
            if (!File.Exists(RutaTexturaSueloPulido))
            {
                const int w = 64, h = 128;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false);
                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)(h - 1);
                    float envV = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.0f, 0.18f, v))
                                 * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.0f, 0.82f, v));
                    for (int x = 0; x < w; x++)
                    {
                        float u = x / (float)(w - 1);
                        float d = Mathf.Abs(u - 0.5f) * 2f;
                        float borde = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.28f, 0.96f, d));
                        float veta = 0.80f + 0.20f * Mathf.Sin(u * 19f + Mathf.Sin(v * 9f) * 1.4f);
                        float a = Mathf.Clamp01(borde * envV * veta);
                        tex.SetPixel(x, y, new Color(0.98f, 0.96f, 0.91f, a));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(RutaTexturaSueloPulido, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(RutaTexturaSueloPulido, ImportAssetOptions.ForceSynchronousImport);

                var imp = AssetImporter.GetAtPath(RutaTexturaSueloPulido) as TextureImporter;
                if (imp)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.alphaIsTransparency = true;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
            }

            Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexturaSueloPulido);
            Shader sh = Shader.Find("Sprites/Default");
            if (!sh) sh = Shader.Find("Universal Render Pipeline/Unlit");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialSueloPulido);
            if (!mat)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, RutaMaterialSueloPulido);
            }
            mat.shader = sh;
            mat.mainTexture = textura;
            mat.color = new Color(0.98f, 0.96f, 0.90f, 0.38f);
            mat.renderQueue = 2995;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void ConstruirManchasDeTintaRecorrido(
            Transform raiz, Material pintura, Material melaza, Material cafe, Material hielo, Material sacoClaro)
        {
            Transform cont = MaterialesBase.Contenedor("Manchas de tinta (verdaderas y falsas)", raiz);

            // Tramos de pintura (muelle oeste): verdaderas hacia los zapatos, falsas hacia el canal.
            CrearManchaRecorrido(cont, "ManchaPintura_Verdadera_A", new Vector3(5.4f, 0.012f, 31.8f), TipoTintaAlmacenes.Pintura, esFalsa: false, pintura, sacoClaro, 0.42f);
            CrearManchaRecorrido(cont, "ManchaPintura_Verdadera_B", new Vector3(7.6f, 0.012f, 31.7f), TipoTintaAlmacenes.Pintura, esFalsa: false, pintura, sacoClaro, 0.38f);
            CrearManchaRecorrido(cont, "ManchaPintura_Falsa_A", new Vector3(3.8f, 0.012f, 25.8f), TipoTintaAlmacenes.Pintura, esFalsa: true, pintura, sacoClaro, 0.42f);
            CrearManchaRecorrido(cont, "ManchaPintura_Falsa_B", new Vector3(6.8f, 0.012f, 24.4f), TipoTintaAlmacenes.Pintura, esFalsa: true, pintura, sacoClaro, 0.38f);

            // Tramos de melaza (patio este): verdadera hacia las cajas, falsas hacia el muelle sur.
            CrearManchaRecorrido(cont, "ManchaMelaza_Verdadera_A", new Vector3(31.6f, 0.012f, 31.6f), TipoTintaAlmacenes.Melaza, esFalsa: false, melaza, sacoClaro, 0.44f);
            CrearManchaRecorrido(cont, "ManchaMelaza_Falsa_A", new Vector3(28.2f, 0.012f, 25.6f), TipoTintaAlmacenes.Melaza, esFalsa: true, melaza, sacoClaro, 0.44f);
            CrearManchaRecorrido(cont, "ManchaMelaza_Falsa_B", new Vector3(24.6f, 0.012f, 24.6f), TipoTintaAlmacenes.Melaza, esFalsa: true, melaza, sacoClaro, 0.40f);

            // Tramos de café (paso y Nave Alta del Café):
            // - fuente al entrar en la nave (para mojar el hilo fácilmente),
            // - manchas verdaderas hacia la báscula y el saco,
            // - manchas falsas del mismo café desviando hacia el callejón y hacia la mesa de cambio de origen.
            CrearManchaRecorrido(cont, "ManchaCafe_FuenteNave", new Vector3(44.6f, 0.012f, 59.8f), TipoTintaAlmacenes.Cafe, esFalsa: false, cafe, sacoClaro, 0.56f);
            CrearManchaRecorrido(cont, "ManchaCafe_Verdadera_A", new Vector3(45.4f, 0.012f, 68.1f), TipoTintaAlmacenes.Cafe, esFalsa: false, cafe, sacoClaro, 0.48f);
            CrearManchaRecorrido(cont, "ManchaCafe_Verdadera_B", new Vector3(48.8f, 0.012f, 68.5f), TipoTintaAlmacenes.Cafe, esFalsa: false, cafe, sacoClaro, 0.46f);
            CrearManchaRecorrido(cont, "ManchaCafe_Falsa_OesteA", new Vector3(40.2f, 0.012f, 62.2f), TipoTintaAlmacenes.Cafe, esFalsa: true, cafe, sacoClaro, 0.48f);
            CrearManchaRecorrido(cont, "ManchaCafe_Falsa_OesteB", new Vector3(37.4f, 0.012f, 63.8f), TipoTintaAlmacenes.Cafe, esFalsa: true, cafe, sacoClaro, 0.46f);
            CrearManchaRecorrido(cont, "ManchaCafe_Falsa_MesaA", new Vector3(47.4f, 0.012f, 63.8f), TipoTintaAlmacenes.Cafe, esFalsa: true, cafe, sacoClaro, 0.48f);
            CrearManchaRecorrido(cont, "ManchaCafe_Falsa_MesaB", new Vector3(52.4f, 0.012f, 65.4f), TipoTintaAlmacenes.Cafe, esFalsa: true, cafe, sacoClaro, 0.46f);

            // Tramos de escarcha (callejón frigorífico): verdadera hacia cámara, falsas hacia el sur del callejón.
            CrearManchaRecorrido(cont, "ManchaEscarcha_Verdadera_A", new Vector3(11.6f, 0.012f, 62.6f), TipoTintaAlmacenes.Escarcha, esFalsa: false, hielo, sacoClaro, 0.44f);
            CrearManchaRecorrido(cont, "ManchaEscarcha_Falsa_A", new Vector3(9.4f, 0.012f, 55.2f), TipoTintaAlmacenes.Escarcha, esFalsa: true, hielo, sacoClaro, 0.44f);
            CrearManchaRecorrido(cont, "ManchaEscarcha_Falsa_B", new Vector3(13.6f, 0.012f, 53.8f), TipoTintaAlmacenes.Escarcha, esFalsa: true, hielo, sacoClaro, 0.40f);
        }

        static ManchaDeTintaAlmacenes CrearManchaRecorrido(
            Transform padre,
            string nombre,
            Vector3 pos,
            TipoTintaAlmacenes tipo,
            bool esFalsa,
            Material matMancha,
            Material matAro,
            float radio)
        {
            Transform nodo = MaterialesBase.Contenedor(nombre, padre);
            nodo.localPosition = pos;

            // Cuerpo de mancha muy bajo en el suelo (sin colisión ni sombra) para no confundirse con pistas de signo.
            Transform cuerpo = MaterialesBase.Pieza(PrimitiveType.Cylinder, "ManchaCuerpo", nodo,
                Vector3.zero, new Vector3(radio * 1.45f, 0.008f, radio * 1.25f), matMancha, false);
            cuerpo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Gotas secundarias: orgánicas e irregulares en las verdaderas; parejas en las falsas de catálogo.
            for (int i = 0; i < 3; i++)
            {
                float ang = esFalsa ? i * 120f * Mathf.Deg2Rad : (i * 105f + 22f) * Mathf.Deg2Rad;
                float dist = radio * (esFalsa ? 0.88f : 0.72f + (i % 2) * 0.28f);
                float esc = radio * (esFalsa ? 0.34f : 0.26f + i * 0.08f);
                Transform gota = MaterialesBase.Pieza(PrimitiveType.Cylinder, $"Gota_{i}", nodo,
                    new Vector3(Mathf.Cos(ang) * dist, 0.001f, Mathf.Sin(ang) * dist),
                    new Vector3(esc, 0.007f, esc * (esFalsa ? 1.0f : 0.78f)), matMancha, false);
                gota.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            // Aro de respuesta (inicialmente oculto; se enciende con idéntica fuerza en verdaderas y falsas al mojar el hilo).
            Transform aro = CrearAroRespuestaMancha(nodo, matAro, radio * 2.15f);

            var comp = nodo.gameObject.AddComponent<ManchaDeTintaAlmacenes>();
            comp.Preparar(tipo, esFalsa, puedeMojar: true, ocultarEnReposo: false, punto: nodo, visual: null, aro: aro);
            return comp;
        }

        static void MontarManchaEnHuellaSigno(Transform huella, TipoTintaAlmacenes tipo, Material matAro)
        {
            if (!huella) return;
            Transform aro = CrearAroRespuestaMancha(huella, matAro, 1.45f);
            var comp = huella.gameObject.AddComponent<ManchaDeTintaAlmacenes>();
            comp.Preparar(tipo, falsa: false, puedeMojar: true, ocultarEnReposo: false, punto: huella, visual: null, aro: aro);
        }

        static Transform CrearAroRespuestaMancha(Transform padre, Material matAro, float diametro)
        {
            Transform aro = MaterialesBase.Contenedor("AroRespuestaTinta", padre);
            aro.localPosition = new Vector3(0f, 0.015f, 0f);
            const int segmentos = 10;
            float r = diametro * 0.5f;
            float largoSeg = 2f * Mathf.PI * r / segmentos * 0.86f;
            for (int i = 0; i < segmentos; i++)
            {
                float ang = (i / (float)segmentos) * Mathf.PI * 2f;
                Transform seg = MaterialesBase.Caja($"AroSeg_{i}", aro,
                    Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r,
                    largoSeg, 0.012f, 0.085f, matAro, false);
                seg.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f);
                seg.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            aro.gameObject.SetActive(false);
            return aro;
        }
    }
}
