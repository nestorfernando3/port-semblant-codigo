using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo5
    {
        public readonly struct CajaColisionM5
        {
            public readonly Vector3 Centro;
            public readonly Vector3 Tamano;
            public CajaColisionM5(Vector3 centro, Vector3 tamano) { Centro = centro; Tamano = tamano; }
        }

        public readonly struct FichaModeloM5
        {
            public readonly string Nombre;
            public readonly string ArchivoFbx;
            public readonly int MaxTriangulos;
            public readonly CajaColisionM5[] Colisiones;

            public string RutaFbx => CarpetaModelosM5 + ArchivoFbx;
            public string RutaPrefab => CarpetaPrefabsM5 + Nombre + ".prefab";

            public FichaModeloM5(string nombre, string archivoFbx, int maxTriangulos, params CajaColisionM5[] colisiones)
            {
                Nombre = nombre;
                ArchivoFbx = archivoFbx;
                MaxTriangulos = maxTriangulos;
                Colisiones = colisiones;
            }
        }

        public static readonly FichaModeloM5[] CatalogoModelosM5 =
        {
            // Signo clave: casa de la postal con interior hueco transitable (vano libre de x en [-1.24, +1.24]).
            new("M5_CasaPostalExterior", "casa_postal_exterior.fbx", 3800,
                new CajaColisionM5(new Vector3(-2.82f, 2.95f, 0.0f), new Vector3(3.14f, 5.90f, 0.42f)),
                new CajaColisionM5(new Vector3(2.82f, 2.95f, 0.0f), new Vector3(3.14f, 5.90f, 0.42f)),
                new CajaColisionM5(new Vector3(0.0f, 2.95f, -5.60f), new Vector3(8.80f, 5.90f, 0.42f)),
                new CajaColisionM5(new Vector3(-4.24f, 2.95f, -2.80f), new Vector3(0.42f, 5.90f, 5.60f)),
                new CajaColisionM5(new Vector3(4.24f, 2.95f, -2.80f), new Vector3(0.42f, 5.90f, 5.60f))),

            // Mobiliario interior fijo (alfombra, alacena, cortina, hamaca, lámpara y objetos usados).
            new("M5_CasaPostalInterior", "casa_postal_interior.fbx", 2400,
                new CajaColisionM5(new Vector3(-1.92f, 1.04f, -5.02f), new Vector3(1.88f, 2.08f, 0.68f))),

            // Piezas movibles y objetos usados de la Casa de la Postal (las dos noches).
            new("M5_HojaPuertaCasa", "hoja_puerta_casa.fbx", 900),
            new("M5_MesaCasa", "mesa_casa.fbx", 1400,
                new CajaColisionM5(new Vector3(0.0f, 0.39f, 0.0f), new Vector3(1.74f, 0.78f, 1.02f))),
            new("M5_SillaRemendada", "silla_remendada.fbx", 900),
            new("M5_SillaCasa", "silla_casa.fbx", 800),
            new("M5_PlatoExtra", "plato_extra.fbx", 500),

            // Fachadas copiadas de tramoya, esquinas curvas, arcos y pórtico del mirador.
            new("M5_FachadaCopiada", "fachada_copiada.fbx", 1500,
                new CajaColisionM5(new Vector3(0.0f, 2.70f, -0.35f), new Vector3(5.40f, 5.40f, 1.10f))),
            new("M5_FachadaEsquinaCurva", "fachada_esquina_curva.fbx", 1500,
                new CajaColisionM5(new Vector3(0.0f, 3.00f, 0.20f), new Vector3(7.40f, 6.00f, 3.10f))),
            new("M5_ArcoCallejon", "arco_callejon.fbx", 1500,
                new CajaColisionM5(new Vector3(-2.85f, 2.65f, 0.0f), new Vector3(1.15f, 5.30f, 1.20f)),
                new CajaColisionM5(new Vector3(2.85f, 2.65f, 0.0f), new Vector3(1.15f, 5.30f, 1.20f))),
            new("M5_PuertaMiradorMar", "puerta_mirador_mar.fbx", 1500,
                new CajaColisionM5(new Vector3(-5.25f, 1.80f, 0.0f), new Vector3(4.30f, 3.60f, 0.90f)),
                new CajaColisionM5(new Vector3(5.25f, 1.80f, 0.0f), new Vector3(4.30f, 3.60f, 0.90f))),

            // Luces de fiesta, ropa tendida y piezas de signos.
            new("M5_GuirnaldaFiesta", "guirnalda_fiesta.fbx", 1500),
            new("M5_TendederoRopa", "tendedero_ropa.fbx", 1400),
            new("M5_TarimaCarnaval", "tarima_carnaval.fbx", 1500,
                new CajaColisionM5(new Vector3(0.0f, 2.55f, -2.35f), new Vector3(7.20f, 5.10f, 0.42f)),
                new CajaColisionM5(new Vector3(0.0f, 0.20f, -1.05f), new Vector3(6.80f, 0.40f, 2.80f))),
            new("M5_PuestoPostales", "puesto_postales.fbx", 1500,
                new CajaColisionM5(new Vector3(0.0f, 2.55f, -1.15f), new Vector3(6.20f, 5.10f, 0.42f)),
                new CajaColisionM5(new Vector3(1.48f, 0.46f, 0.62f), new Vector3(1.68f, 0.92f, 0.82f))),
            new("M5_FarolNoche", "farol_noche.fbx", 1200,
                new CajaColisionM5(new Vector3(0.0f, 1.70f, 0.0f), new Vector3(0.42f, 3.40f, 0.42f))),
            new("M5_CaballetePostal", "caballete_postal.fbx", 1200,
                new CajaColisionM5(new Vector3(0.0f, 1.00f, -0.10f), new Vector3(1.15f, 2.00f, 0.72f))),
            new("M5_TamborCarnaval", "tambor_carnaval.fbx", 1400,
                new CajaColisionM5(new Vector3(0.08f, 0.48f, 0.08f), new Vector3(1.10f, 0.96f, 0.85f))),
            new("M5_PercheroMascaras", "perchero_mascaras.fbx", 1200,
                new CajaColisionM5(new Vector3(0.0f, 1.00f, 0.0f), new Vector3(0.95f, 2.00f, 0.70f))),
            new("M5_MaceteroNoche", "macetero_noche.fbx", 1000,
                new CajaColisionM5(new Vector3(0.0f, 0.42f, 0.0f), new Vector3(0.70f, 0.84f, 0.70f))),
        };

        static readonly Dictionary<string, Material> materialesM5 = new(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, GameObject> prefabsM5 = new(StringComparer.Ordinal);

        public static Material MaterialM5(string clave)
        {
            if (materialesM5.TryGetValue(clave, out Material mat) && mat) return mat;
            PrepararMaterialesM5();
            return materialesM5.TryGetValue(clave, out mat) ? mat : null;
        }

        static void PrepararPrefabsMundo5()
        {
            Directory.CreateDirectory(CarpetaMaterialesM5);
            Directory.CreateDirectory(CarpetaPrefabsM5);
            prefabsM5.Clear();
            PrepararMaterialesM5();

            bool reimporto = false;
            foreach (FichaModeloM5 ficha in CatalogoModelosM5)
                reimporto |= ConfigurarImportadorM5(ficha);

            if (reimporto) AssetDatabase.Refresh();

            foreach (FichaModeloM5 ficha in CatalogoModelosM5)
                prefabsM5[ficha.Nombre] = CrearPrefabM5(ficha);
        }

        // Identificador compartido de origen para suelo, adoquines y charcos pintados:
        // evita que PasadaDeTinta dibuje un aro negro duro alrededor de cada charco de luz.
        static readonly Vector4 OrigenSueloComun = new(13f, 7f, 19f, 1f);

        static void PrepararMaterialesM5()
        {
            materialesM5.Clear();
            // Valores calibrados para noche densa con empaste visible y contraste claro frente a ventanas y faroles.
            materialesM5["estuco_fachada"] = GrisM5("M5_Estuco_Fachada", 0.68f, 0);
            materialesM5["estuco_noche"] = GrisM5("M5_Estuco_Noche", 0.29f, 3);
            materialesM5["piedra_calle"] = GrisM5("M5_Piedra_Calle", 0.26f, 3, origenFijo: OrigenSueloComun);
            materialesM5["piedra_clara"] = GrisM5("M5_Piedra_Clara", 0.50f, 3, origenFijo: OrigenSueloComun);
            materialesM5["teja"] = GrisM5("M5_Teja", 0.24f, 1);
            materialesM5["ladrillo_fresco"] = GrisM5("M5_Ladrillo_Fresco", 0.60f, 2);
            materialesM5["madera"] = GrisM5("M5_Madera", 0.66f, 1);
            materialesM5["madera_oscura"] = GrisM5("M5_Madera_Oscura", 0.28f, 1);
            materialesM5["hierro"] = GrisM5("M5_Hierro", 0.14f, 3);
            materialesM5["tela"] = GrisM5("M5_Tela", 0.80f, 0);
            materialesM5["tela_fiesta"] = GrisM5("M5_Tela_Fiesta", 0.74f, 2);
            materialesM5["cuerda"] = GrisM5("M5_Cuerda", 0.56f, 1);
            // Ventanas encendidas y faroles: brillo cálido de lámpara nocturna incluso en grisalla y dorado al óleo.
            materialesM5["luz_fiesta"] = GrisM5("M5_Luz_Fiesta", 0.99f, 2,
                propio: new Color(1.0f, 0.88f, 0.48f, 0.82f),
                tinteDirecto: new Color(1.0f, 0.68f, 0.16f, 0.48f));
            // Charco de luz con borde de pincel sin tinte uniforme en el polígono exterior (el borde se funde invisible con la piedra).
            Texture2D texCharco = ImportarTexturaPintadaM5(CarpetaTexturasM5 + "M5_CharcoPincel.png");
            materialesM5["charco_pincel"] = GrisTrazoM5("M5_Charco_Pincel", texCharco,
                valorFondo: 0.50f, valorTrazo: 0.96f, valorAcento: 0.74f,
                pigmento: 2, pigTrazo: 2, pigAcento: 0,
                propio: new Color(1.0f, 0.86f, 0.48f, 0.64f),
                tinteDirecto: null,
                origenFijo: OrigenSueloComun);
            materialesM5["charco_oscuro"] = GrisTrazoM5("M5_Charco_Oscuro", texCharco,
                valorFondo: 0.26f, valorTrazo: 0.95f, valorAcento: 0.70f,
                pigmento: 2, pigTrazo: 2, pigAcento: 0,
                propio: new Color(1.0f, 0.84f, 0.46f, 0.64f),
                tinteDirecto: null,
                origenFijo: OrigenSueloComun);
            // Pinceladas cálidas suaves en el corazón del charco (calidez dorada contenida dentro del borde difuso).
            materialesM5["charco_nucleo"] = GrisM5("M5_Charco_Nucleo", 0.92f, 2,
                propio: new Color(1.0f, 0.88f, 0.52f, 0.72f),
                tinteDirecto: new Color(1.0f, 0.78f, 0.30f, 0.24f),
                origenFijo: OrigenSueloComun);
            materialesM5["luz_suelo"] = materialesM5["charco_pincel"];
            // Dibujo a mano de la mesa desde dentro: G = papel luminoso (_ValorAcento 0,92 -> esTiza), R = tinta nítida (0,06).
            Texture2D texDibujo = ImportarTexturaPintadaM5(CarpetaTexturasM5 + "M5_DibujoMesaInterior.png");
            materialesM5["dibujo_mesa_pared"] = GrisTrazoM5("M5_Dibujo_MesaPared", texDibujo,
                valorFondo: 0.88f, valorTrazo: 0.06f, valorAcento: 0.92f,
                pigmento: 3, pigTrazo: 1, pigAcento: 3,
                propio: new Color(0.96f, 0.91f, 0.80f, 0.52f));
            materialesM5["follaje"] = GrisM5("M5_Follaje", 0.28f, 1);
            materialesM5["ceramica"] = GrisM5("M5_Ceramica", 0.88f, 2);
        }

        static Texture2D ImportarTexturaPintadaM5(string ruta)
        {
            if (!File.Exists(ruta))
                throw new FileNotFoundException("Falta textura pintada de Mundo 5: " + ruta);
            if (AssetImporter.GetAtPath(ruta) is not TextureImporter imp)
            {
                AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
            }
            if (imp)
            {
                bool cambia = imp.textureType != TextureImporterType.Default
                    || imp.wrapMode != TextureWrapMode.Clamp
                    || imp.mipmapEnabled
                    || imp.textureCompression != TextureImporterCompression.CompressedHQ;
                if (cambia)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.filterMode = FilterMode.Bilinear;
                    imp.mipmapEnabled = false;
                    imp.textureCompression = TextureImporterCompression.CompressedHQ;
                    imp.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        static Material GrisM5(
            string nombre, float valor, int pigmento,
            Color? propio = null, bool soloConColor = false,
            Color? tinteDirecto = null, Vector4? origenFijo = null)
        {
            string ruta = CarpetaMaterialesM5 + nombre + ".mat";
            Shader shader = Shader.Find(ConstruirModelos.ShaderGrisalla);
            if (!shader) throw new InvalidOperationException("Falta el shader " + ConstruirModelos.ShaderGrisalla);

            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m && m.shader == shader)
                return m;
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = shader;
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Deriva", 0f);
            m.SetFloat("_Pigmento", pigmento);
            m.SetColor("_ColorPropio", propio ?? new Color(1f, 1f, 1f, 0f));
            m.SetVector("_Franjas", Vector4.zero);
            m.SetVector("_OrigenFijo", origenFijo ?? Vector4.zero);
            m.SetColor("_TinteDirecto", tinteDirecto ?? new Color(1f, 1f, 1f, 0f));
            m.SetFloat("_SoloConColor", soloConColor ? 1f : 0f);
            if (soloConColor) m.EnableKeyword("_SOLOCONCOLOR_ON");
            else m.DisableKeyword("_SOLOCONCOLOR_ON");
            m.DisableKeyword("_TRAZOTEXTO_ON");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material GrisTrazoM5(
            string nombre, Texture2D textura,
            float valorFondo, float valorTrazo, float valorAcento,
            int pigmento, int pigTrazo, int pigAcento,
            Color? propio = null, Color? tinteDirecto = null, Vector4? origenFijo = null)
        {
            string ruta = CarpetaMaterialesM5 + nombre + ".mat";
            Material existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (existente && existente.shader && existente.shader.name == ConstruirModelos.ShaderGrisalla)
                return existente;

            Material m = GrisM5(nombre, valorFondo, pigmento, propio: propio, tinteDirecto: tinteDirecto, origenFijo: origenFijo);
            m.SetTexture("_MainTex", textura);
            m.SetFloat("_ValorTrazo", valorTrazo);
            m.SetFloat("_ValorAcento", valorAcento);
            m.SetFloat("_PigmentoTrazo", pigTrazo);
            m.SetFloat("_PigmentoAcento", pigAcento);
            m.EnableKeyword("_TRAZOTEXTO_ON");
            EditorUtility.SetDirty(m);
            return m;
        }

        static bool ConfigurarImportadorM5(FichaModeloM5 ficha)
        {
            if (!File.Exists(ficha.RutaFbx))
                throw new FileNotFoundException("Falta el FBX de Mundo 5: " + ficha.RutaFbx);

            if (AssetImporter.GetAtPath(ficha.RutaFbx) is not ModelImporter imp)
            {
                AssetDatabase.ImportAsset(ficha.RutaFbx, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(ficha.RutaFbx) as ModelImporter;
            }
            if (!imp) throw new InvalidOperationException("No es un ModelImporter: " + ficha.RutaFbx);

            bool cambio = false;
            void Fijar<T>(T actual, T deseado, Action aplicar)
            {
                if (!EqualityComparer<T>.Default.Equals(actual, deseado)) { aplicar(); cambio = true; }
            }

            Fijar(imp.globalScale, 1f, () => imp.globalScale = 1f);
            Fijar(imp.useFileScale, true, () => imp.useFileScale = true);
            Fijar(imp.importCameras, false, () => imp.importCameras = false);
            Fijar(imp.importLights, false, () => imp.importLights = false);
            Fijar(imp.importAnimation, false, () => imp.importAnimation = false);
            Fijar(imp.animationType, ModelImporterAnimationType.None, () => imp.animationType = ModelImporterAnimationType.None);
            Fijar(imp.importNormals, ModelImporterNormals.Import, () => imp.importNormals = ModelImporterNormals.Import);
            Fijar(imp.importTangents, ModelImporterTangents.None, () => imp.importTangents = ModelImporterTangents.None);
            Fijar(imp.addCollider, false, () => imp.addCollider = false);
            Fijar(imp.isReadable, true, () => imp.isReadable = true);
            Fijar(imp.materialImportMode, ModelImporterMaterialImportMode.ImportStandard, () => imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard);

            if (cambio) imp.SaveAndReimport();
            return cambio;
        }

        static GameObject CrearPrefabM5(FichaModeloM5 ficha)
        {
            GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaPrefab);
            if (existente) return existente;

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaFbx);
            if (!fbx) throw new InvalidOperationException("No se pudo cargar " + ficha.RutaFbx);

            MeshFilter[] filtros = fbx.GetComponentsInChildren<MeshFilter>(true);
            if (filtros.Length == 0)
                throw new InvalidOperationException("El FBX no contiene mallas: " + ficha.RutaFbx);

            var raiz = new GameObject(ficha.Nombre);
            if (filtros.Length == 1)
            {
                MeshFilter origenF = filtros[0];
                MeshRenderer origenR = origenF.GetComponent<MeshRenderer>();
                raiz.AddComponent<MeshFilter>().sharedMesh = origenF.sharedMesh;
                MeshRenderer r = raiz.AddComponent<MeshRenderer>();
                r.sharedMaterials = ResolverMaterialesM5(origenR.sharedMaterials, ficha.Nombre);
            }
            else
            {
                foreach (MeshFilter origenF in filtros)
                {
                    MeshRenderer origenR = origenF.GetComponent<MeshRenderer>();
                    var parte = new GameObject(origenF.gameObject.name);
                    parte.transform.SetParent(raiz.transform, false);
                    parte.transform.localPosition = origenF.transform.localPosition;
                    parte.transform.localRotation = origenF.transform.localRotation;
                    parte.transform.localScale = Vector3.one;
                    parte.AddComponent<MeshFilter>().sharedMesh = origenF.sharedMesh;
                    MeshRenderer r = parte.AddComponent<MeshRenderer>();
                    r.sharedMaterials = ResolverMaterialesM5(origenR.sharedMaterials, ficha.Nombre);
                }
            }

            if (ficha.Colisiones is { Length: > 0 })
            {
                foreach (CajaColisionM5 c in ficha.Colisiones)
                {
                    var col = raiz.AddComponent<BoxCollider>();
                    col.center = c.Centro;
                    col.size = c.Tamano;
                }
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, ficha.RutaPrefab);
            Object.DestroyImmediate(raiz);
            return prefab;
        }

        static Material[] ResolverMaterialesM5(Material[] origen, string pieza)
        {
            if (origen == null || origen.Length == 0)
                return new[] { materialesM5["estuco_noche"] };

            var salida = new Material[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                string nombre = origen[i] ? origen[i].name : "";
                int punto = nombre.IndexOf('.');
                if (punto > 0) nombre = nombre.Substring(0, punto);
                string clave = nombre.Trim().ToLowerInvariant();

                if (!materialesM5.TryGetValue(clave, out Material destino))
                {
                    Debug.LogWarning($"[ConstruirMundo5] Ranura desconocida '{clave}' en {pieza}; se usa 'estuco_noche'.");
                    destino = materialesM5["estuco_noche"];
                }
                salida[i] = destino;
            }
            return salida;
        }

        static Transform InstanciarM5(
            string nombrePrefab,
            Transform padre,
            Vector3 posLocal,
            float giroY = 0f,
            string nombreObjeto = null,
            bool conColision = true,
            bool proyectarSombra = true)
        {
            if (!prefabsM5.TryGetValue(nombrePrefab, out GameObject prefab) || !prefab)
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabsM5 + nombrePrefab + ".prefab");
            if (!prefab)
                throw new InvalidOperationException("Falta el prefab de Mundo 5: " + nombrePrefab);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.transform.localRotation = Quaternion.Euler(0f, giroY, 0f);
            go.transform.localScale = Vector3.one;
            if (!string.IsNullOrEmpty(nombreObjeto))
                go.name = nombreObjeto;

            if (!conColision)
            {
                foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(col);
            }

            if (!proyectarSombra)
            {
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }

            return go.transform;
        }

        /// <summary>Coloca un charco de luz pintada con borde de pincel fundido y corazón de brochazos cálidos.</summary>
        static Transform CrearCharcoPintado(
            Transform padre, string nombre, Vector3 posLocal,
            float radioX, float radioZ = -1f, float giroY = 0f, bool sobrePiedraOscura = false)
        {
            if (radioZ <= 0f) radioZ = radioX;
            var go = new GameObject("CharcoLuz_" + nombre);
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(posLocal, Quaternion.Euler(0f, giroY, 0f));
            go.transform.localScale = new Vector3(radioX, 1f, radioZ);
            go.AddComponent<MeshFilter>().sharedMesh = MallaDibujoM5("charco_pincel");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialM5(sobrePiedraOscura ? "charco_oscuro" : "charco_pincel");
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // Brochazos cálidos en el corazón del charco (contenidos dentro del núcleo luminoso, sin aristas exteriores).
            var nucleo = new GameObject("BrochazoCalido_" + nombre);
            nucleo.transform.SetParent(go.transform, false);
            nucleo.transform.localPosition = new Vector3(0f, 0.003f, 0f);
            nucleo.transform.localRotation = Quaternion.Euler(0f, 27f, 0f);
            nucleo.transform.localScale = Vector3.one * 0.60f;
            nucleo.AddComponent<MeshFilter>().sharedMesh = MallaDibujoM5("brochazo_luz");
            var mrN = nucleo.AddComponent<MeshRenderer>();
            mrN.sharedMaterial = MaterialM5("charco_nucleo");
            mrN.shadowCastingMode = ShadowCastingMode.Off;
            mrN.receiveShadows = false;

            return go.transform;
        }

        /// <summary>
        /// Añade charco cálido pintado a pincel en el suelo y, solo en hitos principales (<paramref name="conLuzUnity"/>),
        /// una luz puntual sin sombras de Unity para mantener bajo el coste de cuadro.
        /// </summary>
        static void AnadirLuzPuntualYCharco(
            Transform padre, string nombre, Vector3 posLuz, float rango, float intensidad, Color color,
            bool conCharcoSuelo = true, float radioCharco = 2.4f, bool conLuzUnity = true, float alturaSuelo = 0.034f)
        {
            if (conLuzUnity)
            {
                var go = new GameObject("Luz: " + nombre);
                go.transform.SetParent(padre, false);
                go.transform.localPosition = posLuz;
                var luz = go.AddComponent<Light>();
                luz.type = LightType.Point;
                luz.range = rango;
                luz.intensity = intensidad;
                luz.color = color;
                luz.shadows = LightShadows.None;
            }

            if (conCharcoSuelo)
            {
                float giro = Mathf.Abs((nombre ?? "").GetHashCode()) % 360;
                CrearCharcoPintado(padre, nombre, new Vector3(posLuz.x, alturaSuelo, posLuz.z),
                    radioCharco * 0.72f, radioCharco * 0.64f, giro);
            }
        }
    }
}
