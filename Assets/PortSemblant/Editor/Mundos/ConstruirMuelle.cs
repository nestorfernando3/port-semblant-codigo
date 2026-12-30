using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Continuidad;
using PortSemblant.Juego;
using PortSemblant.Muelle;
using PortSemblant.Personajes;
using PortSemblant.Semiotica;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Construye la escena del muelle y el prologo (la pared iluminada con el cartel de circulo cerrado,
    /// el reflejo pintado en franjas sobre el agua con el circulo abierto y el gesto reversible de mojar
    /// la punta del hilo en el borde), conectando los prefabs portuarios y las colinas del horizonte.
    /// </summary>
    public static class ConstruirMuelle
    {
        public const float AlturaAguaPreAmanecer = -0.78f;
        public const string CarpetaModelosMuelle = "Assets/PortSemblant/Modelos/Muelle/";
        public const string CarpetaMaterialesMuelle = CarpetaModelosMuelle + "Materiales/";
        public const string CarpetaPrefabsMuelle = CarpetaModelosMuelle + "Prefabs/";
        public const string CarpetaMallasMuelle = CarpetaModelosMuelle + "Mallas/";
        public const string CarpetaSonidoMuelle = "Assets/PortSemblant/Sonido/Muelle/";

        public const string ShaderReflejoAgua = "PortSemblant/Muelle/ReflejoAguaPintado";
        public const string ShaderAnilloTinta = "PortSemblant/Muelle/AnilloTintaAgua";
        public const string ShaderCharcoMadrugada = "PortSemblant/Muelle/CharcoMadrugada";
        public const string ShaderLuzPapel = "PortSemblant/Muelle/LuzPapelMadrugada";

        static readonly string[] PiezasMadrugadaFbx =
        {
            "muelle_silla",
            "muelle_mesa_madrugada",
            "muelle_balde_escoba",
            "muelle_serrin_monton",
            "muelle_carreta_mano",
            "muelle_farol_colgante",
        };

        public static void Ejecutar(MaterialesBase m)
        {
            PrepararRecursosMuelle();

            Scene escena = MaterialesBase.NuevaEscena();
            Transform raiz = new GameObject("Muelle").transform;

            // Marea alta previa al amanecer (superficie en y = -0,78), identica al Regreso para que principio y final rimen.
            MaterialesBase.Caja("Mar", raiz, 0f, AlturaAguaPreAmanecer - 0.5f, -60f, 420f, 1f, 420f, m.Mar);
            MaterialesBase.Caja("Explanada", raiz, 0f, -1.5f, -8f, 64f, 3f, 36f, m.Claro);

            // Embarcadero en 9 modulos de 4 m (z = -61..-25), cara superior exacta en y = 0.
            // Cada modulo conserva «Embarcadero» en su nombre para que PasosFigura detecte madera.
            Transform embarcadero = MaterialesBase.Contenedor("Embarcadero", raiz);
            for (int i = 0; i < 9; i++)
            {
                float z = -59f + i * 4f;
                FabricaDeModelos.TablonesEmbarcadero(embarcadero, new Vector3(0f, -0.6f, z), $"Embarcadero_Tablones_{i}");
                FabricaDeModelos.Pilote(embarcadero, new Vector3(-2.42f, -2.62f, z), i * 47f);
                FabricaDeModelos.Pilote(embarcadero, new Vector3(2.42f, -2.62f, z), -i * 53f + 30f);
            }

            // Barandas invisibles: la figura no debe caer al mar.
            MaterialesBase.Limite("Límite izquierdo", raiz, -2.6f, -43.5f, 0.2f, 35f);
            MaterialesBase.Limite("Límite derecho", raiz, 2.6f, -43.5f, 0.2f, 35f);
            MaterialesBase.Limite("Límite del mar", raiz, 0f, -61f, 5.4f, 0.2f);
            MaterialesBase.Limite("Límite explanada izq.", raiz, -17.4f, -26f, 29.6f, 0.2f);
            MaterialesBase.Limite("Límite explanada der.", raiz, 17.4f, -26f, 29.6f, 0.2f);
            MaterialesBase.Limite("Límite oeste", raiz, -32f, -8f, 0.2f, 36f);
            MaterialesBase.Limite("Límite este", raiz, 32f, -8f, 0.2f, 36f);

            Transform bolardos = MaterialesBase.Contenedor("Bolardos", raiz);
            for (int i = 0; i < 6; i++)
                FabricaDeModelos.Bolardo(bolardos, new Vector3(-15f + i * 6f, 0f, -24.6f), i * 27f - 15f);
            FabricaDeModelos.Bolardo(bolardos, new Vector3(-2.15f, 0f, -59.8f), 18f);
            FabricaDeModelos.Bolardo(bolardos, new Vector3(2.15f, 0f, -59.8f), -22f);

            // Faroles apagados en el cantil y junto a los almacenes, despejando el corredor y las vistas de camara.
            Transform faroles = MaterialesBase.Contenedor("Faroles", raiz);
            FabricaDeModelos.Farol(faroles, new Vector3(-11.8f, 0f, -24.2f), 180f);
            FabricaDeModelos.Farol(faroles, new Vector3(11.8f, 0f, -24.2f), 180f);
            FabricaDeModelos.Farol(faroles, new Vector3(-15.5f, 0f, -10.0f), 90f);
            FabricaDeModelos.Farol(faroles, new Vector3(15.5f, 0f, -10.0f), -90f);
            FabricaDeModelos.Farol(faroles, new Vector3(-11.2f, 0f, 3.8f), 75f);
            FabricaDeModelos.Farol(faroles, new Vector3(11.2f, 0f, 3.8f), -75f);

            // Prologo: unica pared iluminada junto al embarcadero con el cartel de la figura de circulo cerrado.
            Transform cartelPrologo = FabricaDeModelos.CartelPrologo(raiz, new Vector3(-4.4f, 0f, -47.0f), -28f, m);
            if (cartelPrologo && !cartelPrologo.GetComponent<GestoCartelPrologo>())
                cartelPrologo.gameObject.AddComponent<GestoCartelPrologo>();

            // Reflejo pintado en el agua junto al cartel (circulo abierto) y gesto opcional de mojar la punta del hilo.
            ConstruirReflejoYGestoEnAgua(raiz);

            // Barcos portuarios y zepelines tomados de «City Lights».
            Transform flota = MaterialesBase.Contenedor("Barcos", raiz);
            FabricaDeModelos.Barco(flota, new Vector3(-26f, -1.6f, -52f), 12f);
            FabricaDeModelos.Barco(flota, new Vector3(36f, -1.6f, -68f), -162f);
            FabricaDeModelos.Barco(flota, new Vector3(-46f, -1.6f, -84f), 26f, proyectarSombra: false);

            Transform zepelines = MaterialesBase.Contenedor("Zepelines", raiz);
            ConstruirMundo4.CrearZepelinImpreso(
                zepelines, new Vector3(-38f, 44f, 70f), -14f, "ZepelinMuelle_0", m, inclinacionZ: -8f);
            ConstruirMundo4.CrearZepelinImpreso(
                zepelines, new Vector3(36f, 53f, 100f), 18f, "ZepelinMuelle_1", m, inclinacionZ: -8f);

            // Almacenes: segundo mundo, aqui fachada portuaria mirando hacia la explanada.
            Transform almacenes = MaterialesBase.Contenedor("Almacenes", raiz);
            for (int i = 0; i < 3; i++)
            {
                float z = -18f + i * 10.5f;
                FabricaDeModelos.Almacen(almacenes, new Vector3(-25f, 0f, z), 90f);
                FabricaDeModelos.Almacen(almacenes, new Vector3(25f, 0f, z), -90f);
            }

            // Grupos de carga portuaria (cajas, redes, cestas y sogas) pegados a cantiles y almacenes.
            VestirExplanada(raiz, m);

            // Relevo cotidiano del muelle (P1): visible a distancia de juego tras pasar el cartel del prologo (13),
            // neutro en partida nueva y despejado del paso central hacia el Mercado.
            ConstruirRelevoCotidianoMuelle(raiz);

            // La ciudad descansa sobre un cuerpo tendido: las colinas sustituyen los bloques provisionales de casas.
            MaterialesBase.Caja("Terreno", raiz, 0f, -1.6f, 152f, 420f, 3f, 212f, m.Claro);
            FabricaDeModelos.ColinasDeFondo(raiz, new Vector3(0f, 0f, 264f));

            Transform encuadres = MaterialesBase.Contenedor("Encuadres", raiz);
            MaterialesBase.CrearEncuadre("Encuadre: Embarcadero", encuadres,
                new Vector3(0f, 3f, -52.5f), new Vector3(10f, 8f, 21f),
                new Vector3(0f, 0f, -56f), new Vector3(-0.9f, 3.1f, -66.5f), new Vector3(-0.2f, 2.0f, -26.0f),
                44f, new Vector2(16f, 9f), 0);
            MaterialesBase.CrearEncuadre("Encuadre: Entrada de la explanada", encuadres,
                new Vector3(0f, 3f, -30.5f), new Vector3(68f, 8f, 25f),
                new Vector3(0f, 0f, -31f), new Vector3(6.0f, 3.8f, -51.5f), new Vector3(-0.5f, 1.9f, -24.0f),
                46f, new Vector2(18f, 10f), 1);
            MaterialesBase.CrearEncuadre("Encuadre: Explanada", encuadres,
                new Vector3(0f, 3f, -7.0f), new Vector3(68f, 8f, 24f),
                new Vector3(0f, 0f, -7f), new Vector3(-5.0f, 4.1f, -29.5f), new Vector3(0.4f, 1.7f, 3.0f),
                46f, new Vector2(18f, 10f), 2);

            MaterialesBase.GuardarEscena(escena, "Muelle");
        }

        /// <summary>
        /// Modo rapido: reconstruye unicamente Muelle.unity y Regreso.unity con sus recursos y sonido montado,
        /// sin tocar Base, Mercado ni los demas mundos.
        /// </summary>
        [MenuItem("Port-Semblant/Reconstruir solo Muelle y Regreso")]
        public static void ReconstruirSoloMuelleYRegreso()
        {
            var m = new MaterialesBase();
            FabricaDeModelos.PrepararMaterialesCompartidos();
            PrepararRecursosMuelle();
            ConstruirSonido.ConfigurarImportacion();
            ConstruirSonidoMundos.ConfigurarImportacion();
            ConstruirSonidoMundos.CrearOActualizarDatos();

            Ejecutar(m);

            var constructorRegreso = new ConstruirRegreso();
            constructorRegreso.Construir(m);

            Scene escenaRegreso = EditorSceneManager.OpenScene(MaterialesBase.CarpetaEscenas + "Regreso.unity", OpenSceneMode.Single);
            ConstruirSonidoMundos.MontarRegresoEnEscena(escenaRegreso);
            EditorSceneManager.SaveScene(escenaRegreso);

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Reconstruidas unicamente Muelle.unity y Regreso.unity con recursos y sonido montados.");
        }

        static void ConstruirReflejoYGestoEnAgua(Transform raiz)
        {
            Transform contenedor = MaterialesBase.Contenedor("Reflejo y agua del prologo", raiz);
            Mesh mallaPlano = CargarMallaPlanoAgua();

            // 1. Reflejo pintado en franjas horizontales de tinta junto al cartel (circulo abierto).
            var goReflejo = new GameObject("ReflejoPintadoPrologo");
            goReflejo.layer = OclusionCamara.CapaIgnorarRayos;
            goReflejo.transform.SetParent(contenedor, false);
            goReflejo.transform.position = new Vector3(-4.15f, AlturaAguaPreAmanecer + 0.04f, -53.95f);
            goReflejo.AddComponent<MeshFilter>().sharedMesh = mallaPlano;
            var mrRef = goReflejo.AddComponent<MeshRenderer>();
            mrRef.sharedMaterial = CargarMaterialMuelle("Muelle_ReflejoAgua");
            mrRef.shadowCastingMode = ShadowCastingMode.Off;
            mrRef.receiveShadows = false;
            var reflejo = goReflejo.AddComponent<ReflejoDeAguaMuelle>();
            reflejo.ConfigurarPrologo(
                mrRef,
                yAgua: AlturaAguaPreAmanecer,
                xBase: -4.45f,
                zDesp: 1.55f,
                ancho: 3.10f,
                largo: 7.00f,
                apertura: 0.27f);

            // 2. Anillo abierto de tinta sobre el agua para el gesto de mojar la punta del hilo (E en el borde).
            var goAnillo = new GameObject("AnilloTintaAguaPrologo");
            goAnillo.layer = OclusionCamara.CapaIgnorarRayos;
            goAnillo.transform.SetParent(contenedor, false);
            goAnillo.transform.position = new Vector3(-3.05f, AlturaAguaPreAmanecer + 0.055f, -51.5f);
            goAnillo.AddComponent<MeshFilter>().sharedMesh = mallaPlano;
            var mrAnillo = goAnillo.AddComponent<MeshRenderer>();
            mrAnillo.sharedMaterial = CargarMaterialMuelle("Muelle_AnilloTinta");
            mrAnillo.shadowCastingMode = ShadowCastingMode.Off;
            mrAnillo.receiveShadows = false;
            mrAnillo.enabled = false;

            var gestoGo = new GameObject("GestoMojarHiloMuelle");
            gestoGo.transform.SetParent(contenedor, false);
            gestoGo.transform.position = new Vector3(-2.35f, 0f, -51.5f);
            var gesto = gestoGo.AddComponent<GestoMojarHiloMuelle>();
            AudioClip c1 = CargarSonidoMuelle("muelle_mojar_hilo_01");
            AudioClip c2 = CargarSonidoMuelle("muelle_mojar_hilo_02");
            var clips = new List<AudioClip>(2);
            if (c1) clips.Add(c1);
            if (c2) clips.Add(c2);
            gesto.Preparar(reflejo, mrAnillo, clips.ToArray(), AlturaAguaPreAmanecer);
        }

        public static void PrepararRecursosMuelle()
        {
            Directory.CreateDirectory(CarpetaMaterialesMuelle);
            Directory.CreateDirectory(CarpetaPrefabsMuelle);
            Directory.CreateDirectory(CarpetaMallasMuelle);
            AssetDatabase.Refresh();

            AsegurarMallaPlanoAgua();
            AsegurarMaterialesMuelle();
            ImportarSonidosMuelle();
            PrepararPrefabsMadrugada();
            AssetDatabase.SaveAssets();
        }

        public static Mesh CargarMallaPlanoAgua()
        {
            const string ruta = CarpetaMallasMuelle + "MallaReflejoAgua.asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            return m ? m : AsegurarMallaPlanoAgua();
        }

        public static Material CargarMaterialMuelle(string nombre)
        {
            string ruta = CarpetaMaterialesMuelle + nombre + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                AsegurarMaterialesMuelle();
                mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            }
            return mat;
        }

        public static AudioClip CargarSonidoMuelle(string nombreSinExtension)
        {
            string ruta = CarpetaSonidoMuelle + nombreSinExtension + ".wav";
            return AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
        }

        public static Transform InstanciarPiezaMadrugada(
            string nombrePrefab,
            Transform padre,
            Vector3 posLocal,
            float giroY,
            Vector3? rotacionEuler = null,
            float escala = 1f,
            bool conColision = false,
            bool proyectarSombra = true)
        {
            string ruta = CarpetaPrefabsMuelle + nombrePrefab + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (!prefab)
            {
                PrepararPrefabsMadrugada();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            }
            if (!prefab)
                throw new InvalidOperationException("Falta el prefab de madrugada: " + ruta);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.transform.localRotation = rotacionEuler.HasValue
                ? Quaternion.Euler(rotacionEuler.Value)
                : Quaternion.Euler(0f, giroY, 0f);
            go.transform.localScale = Vector3.one * escala;

            if (!conColision)
            {
                foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }
            if (!proyectarSombra)
            {
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }
            return go.transform;
        }

        static Mesh AsegurarMallaPlanoAgua()
        {
            const string ruta = CarpetaMallasMuelle + "MallaReflejoAgua.asset";
            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente) return existente;

            Mesh nueva = ReflejoDeAguaMuelle.CrearMallaPlanoAgua("MallaReflejoAgua");
            AssetDatabase.CreateAsset(nueva, ruta);
            EditorUtility.SetDirty(nueva);
            return nueva;
        }

        static void AsegurarMaterialesMuelle()
        {
            CrearMaterialShader("Muelle_ReflejoAgua", ShaderReflejoAgua, mat =>
            {
                mat.SetFloat("_Apertura", 0.27f);
                mat.SetFloat("_Temblor", 0f);
                mat.SetFloat("_Deshacer", 0f);
                mat.SetFloat("_Opacidad", 0.96f);
                mat.SetFloat("_Aspecto", 0.85f);
                mat.SetFloat("_Franjas", 32f);
                mat.SetFloat("_GiroApertura", 2.29f);
            });

            CrearMaterialShader("Muelle_AnilloTinta", ShaderAnilloTinta, mat =>
            {
                mat.SetFloat("_Progreso", 0f);
                mat.SetFloat("_Apertura", 0.26f);
                mat.SetFloat("_Giro", 0.92f);
                mat.SetFloat("_Opacidad", 0f);
            });

            CrearMaterialShader("Muelle_CharcoAgua", ShaderCharcoMadrugada, mat =>
            {
                mat.SetFloat("_Opacidad", 0.86f);
                mat.SetFloat("_ValorReflejo", 0.93f);
                mat.SetFloat("_Semilla", 1.7f);
            });

            CrearMaterialShader("Muelle_LuzVentana", ShaderLuzPapel, mat =>
            {
                mat.SetFloat("_Valor", 0.98f);
                mat.SetFloat("_Opacidad", 0.90f);
                mat.SetFloat("_SuavidadBorde", 0.12f);
                mat.SetFloat("_Semilla", 2.1f);
            });

            CrearMaterialShader("Muelle_LuzHalo", ShaderLuzPapel, mat =>
            {
                mat.SetFloat("_Valor", 0.98f);
                mat.SetFloat("_Opacidad", 0.44f);
                mat.SetFloat("_SuavidadBorde", 0.94f);
                mat.SetFloat("_Semilla", 3.4f);
            });

            // Materiales de grisalla luminosa y neutra (sin color propio) para suelo claro, losas, serrin y madera clara.
            CrearMaterialGrisalla("Muelle_SueloClaro", 0.96f, 3);
            CrearMaterialGrisalla("Muelle_LosaClara", 1.00f, 3);
            CrearMaterialGrisalla("Muelle_Serrin", 1.00f, 1);
            CrearMaterialGrisalla("Muelle_MaderaClara", 0.80f, 1);
        }

        static Material CrearMaterialShader(string nombre, string nombreShader, Action<Material> configurar)
        {
            string ruta = CarpetaMaterialesMuelle + nombre + ".mat";
            Shader shader = Shader.Find(nombreShader);
            if (!shader)
                throw new InvalidOperationException("No se encontro el shader: " + nombreShader);

            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = shader;
            configurar?.Invoke(mat);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material CrearMaterialGrisalla(string nombre, float valor, int pigmento)
        {
            return CrearMaterialShader(nombre, ConstruirModelos.ShaderGrisalla, mat =>
            {
                mat.SetFloat("_Valor", valor);
                mat.SetFloat("_Deriva", 0f);
                mat.SetFloat("_Pigmento", pigmento);
                mat.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
                mat.SetVector("_Franjas", Vector4.zero);
                mat.SetFloat("_SoloConColor", 0f);
            });
        }

        static void ImportarSonidosMuelle()
        {
            if (!Directory.Exists(CarpetaSonidoMuelle)) return;
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { CarpetaSonidoMuelle.TrimEnd('/') });
            for (int i = 0; i < guids.Length; i++)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guids[i]);
                var imp = AssetImporter.GetAtPath(ruta) as AudioImporter;
                if (!imp) continue;
                var aj = imp.defaultSampleSettings;
                bool cambia = !imp.forceToMono
                    || imp.loadInBackground
                    || aj.loadType != AudioClipLoadType.DecompressOnLoad
                    || aj.compressionFormat != AudioCompressionFormat.PCM
                    || aj.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate
                    || !aj.preloadAudioData;
                if (!cambia) continue;
                imp.forceToMono = true;
                imp.loadInBackground = false;
                aj.loadType = AudioClipLoadType.DecompressOnLoad;
                aj.compressionFormat = AudioCompressionFormat.PCM;
                aj.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                aj.preloadAudioData = true;
                imp.defaultSampleSettings = aj;
                imp.SaveAndReimport();
            }
        }

        static void PrepararPrefabsMadrugada()
        {
            Material matMadera = CargarMaterialMuelle("Muelle_MaderaClara");
            Material matMaderaOsc = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura");
            Material matHierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro");
            Material matAgua = FabricaDeModelos.MaterialModelo("Modelo_Agua");
            Material matCuerda = FabricaDeModelos.MaterialModelo("Modelo_Cuerda");
            Material matSerrin = CargarMaterialMuelle("Muelle_Serrin");
            Material matLuz = CargarMaterialMuelle("Muelle_LuzVentana");

            var tabla = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase)
            {
                ["madera"] = matMadera,
                ["madera_oscura"] = matMaderaOsc ? matMaderaOsc : matMadera,
                ["hierro"] = matHierro ? matHierro : matMadera,
                ["agua"] = matAgua ? matAgua : matMadera,
                ["cuerda"] = matCuerda ? matCuerda : matMadera,
                ["piedra_clara"] = matSerrin,
                ["vidrio"] = matLuz,
            };

            for (int i = 0; i < PiezasMadrugadaFbx.Length; i++)
            {
                string baseNombre = PiezasMadrugadaFbx[i];
                string rutaFbx = CarpetaModelosMuelle + baseNombre + ".fbx";
                if (!File.Exists(rutaFbx)) continue;

                var imp = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
                if (imp)
                {
                    bool dirty = imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard
                        || imp.importAnimation
                        || imp.importCameras
                        || imp.importLights;
                    if (dirty)
                    {
                        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                        imp.importAnimation = false;
                        imp.importCameras = false;
                        imp.importLights = false;
                        imp.SaveAndReimport();
                    }
                }

                GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(rutaFbx);
                if (!fbx) continue;

                var instancia = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                try
                {
                    PrefabUtility.UnpackPrefabInstance(instancia, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    instancia.name = baseNombre;
                    foreach (Renderer r in instancia.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] orig = r.sharedMaterials;
                        var nuevos = new Material[orig.Length];
                        for (int k = 0; k < orig.Length; k++)
                        {
                            string slot = orig[k] ? orig[k].name : "madera";
                            nuevos[k] = tabla.TryGetValue(slot, out Material elegido) && elegido ? elegido : matMadera;
                        }
                        r.sharedMaterials = nuevos;
                    }
                    PrefabUtility.SaveAsPrefabAsset(instancia, CarpetaPrefabsMuelle + baseNombre + ".prefab");
                }
                finally
                {
                    Object.DestroyImmediate(instancia);
                }
            }
        }

        static void VestirExplanada(Transform raiz, MaterialesBase m)
        {
            Transform carga = MaterialesBase.Contenedor("Carga portuaria", raiz);

            // Cantil oeste: cajas, red tendida y rollo de soga (separados de almacenes en |x| >= 18,5 y entre si).
            FabricaDeModelos.Cajas(carga, new Vector3(-13.8f, 0f, -21.0f), 22f);
            FabricaDeModelos.Red(carga, new Vector3(-11.4f, 0f, -21.8f), 14f);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(-12.5f, 0f, -22.8f), 10f, m);

            // Frente de los almacenes oeste (despejados de la visera en x = -18,5).
            FabricaDeModelos.Cajas(carga, new Vector3(-17.1f, 0f, -14.0f), -18f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(-15.5f, 0f, -13.2f), 24f, m);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(-15.5f, 0f, -14.9f), -30f, m);

            FabricaDeModelos.Cajas(carga, new Vector3(-17.0f, 0f, -3.5f), 12f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(-15.3f, 0f, -2.5f), -15f, m);

            // Cantil este: cajas, red de pesca y soga.
            FabricaDeModelos.Cajas(carga, new Vector3(13.6f, 0f, -21.0f), -26f);
            FabricaDeModelos.Red(carga, new Vector3(11.3f, 0f, -21.7f), -18f);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(12.2f, 0f, -22.8f), 32f, m);

            // Frente de los almacenes este (despejados de la visera en x = +18,5).
            FabricaDeModelos.Cajas(carga, new Vector3(17.1f, 0f, -13.0f), 16f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(15.4f, 0f, -12.1f), -20f, m);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(15.6f, 0f, -13.9f), 15f, m);

            FabricaDeModelos.Cajas(carga, new Vector3(17.0f, 0f, -1.8f), -14f);
            FabricaDeModelos.Red(carga, new Vector3(15.2f, 0f, -0.8f), -108f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(15.4f, 0f, -2.9f), 40f, m);

            // Flanco este ante la entrada del mercado (equilibra el umbral de las dos cestas al oeste).
            FabricaDeModelos.Cajas(carga, new Vector3(10.8f, 0f, 5.8f), -32f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(9.1f, 0f, 4.9f), 12f, m);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(9.4f, 0f, 6.9f), -18f, m);
        }

        static void ConstruirRelevoCotidianoMuelle(Transform raiz)
        {
            Transform cont = MaterialesBase.Contenedor("Relevo cotidiano del muelle", raiz);

            // Flanco oeste de la explanada, justo al salir del embarcadero: visible a distancia de juego al avanzar
            // tras el cartel del prologo (z = -47) sin interferir con el paso central (|x| <= 2,6) ni con la camara.
            Transform personaOrigen = InstanciarFiguraMuelleSinId(
                "Assets/PortSemblant/Personajes/Mundo2/AmbMuelleEste.prefab",
                cont, "RelevoMuelle_PersonaOrigen", new Vector3(-4.55f, 0f, -20.60f), 156f);
            Transform personaDestino = InstanciarFiguraMuelleSinId(
                "Assets/PortSemblant/Personajes/Mundo2/AmbCanal.prefab",
                cont, "RelevoMuelle_PersonaDestino", new Vector3(-2.70f, 0f, -21.00f), 214f);

            CestaRemendada cesta = InstanciarCestaMuelleSinColision(
                cont, "RelevoMuelle_Cesta", new Vector3(-3.62f, 0f, -20.80f));

            Transform sueloRef = MaterialesBase.Contenedor("ReferenciaSueloRelevoMuelle", cont);
            sueloRef.position = new Vector3(-3.62f, 0f, -20.80f);

            var relevo = cont.gameObject.AddComponent<RelevoDeCesta>();
            var cotidiano = cont.gameObject.AddComponent<RelevoCotidianoMuelle>();
            cotidiano.Preparar(
                personaOrigen,
                personaDestino,
                cesta,
                relevo,
                sueloRef,
                ladoCestaOrigen: -1,
                ladoCestaDestino: 1,
                umbralZ: -44.5f);
        }

        static Transform InstanciarFiguraMuelleSinId(string rutaPrefab, Transform padre, string nombre, Vector3 posMundo, float giroY)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab)
            {
                Debug.LogWarning($"[ConstruirMuelle] No se encontro prefab '{rutaPrefab}'.");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetPositionAndRotation(posMundo, Quaternion.Euler(0f, giroY, 0f));

            // Sin HabitanteEnEscena, sin idPersona, sin comportamiento automatico y sin colisionadores.
            foreach (HabitanteEnEscena h in go.GetComponentsInChildren<HabitanteEnEscena>(true))
                Object.DestroyImmediate(h);
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb is IComportamientoHabitante)
                    Object.DestroyImmediate(mb);
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
            foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
                smr.forceMatrixRecalculationPerRender = true;
            }

            return go.transform;
        }

        static CestaRemendada InstanciarCestaMuelleSinColision(Transform padre, string nombre, Vector3 posMundo)
        {
            const string rutaPrefab = "Assets/PortSemblant/Modelos/Continuidad/Resources/Continuidad/CestaRemendada.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab)
            {
                Debug.LogWarning($"[ConstruirMuelle] No se encontro prefab de cesta '{rutaPrefab}'.");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetPositionAndRotation(posMundo, Quaternion.identity);
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
            var cesta = go.GetComponent<CestaRemendada>() ?? go.AddComponent<CestaRemendada>();
            cesta.AplicarEstadoSinNotificar(EstadoCestaRemendada.Vacia);
            return cesta;
        }
    }
}
