using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Azoteas;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Construye la pasarela ligera de hierro colado y listones de madera del Mercado de Hierro
    /// pegada a la fila oeste interior de columnas (<c>x = -5</c>, <c>z = 16..40</c>, suelo a <c>y = 4,55 m</c>),
    /// dos <see cref="CaminoDeTinta"/> cortos en las columnas sur y norte, colisiones firmes de contención,
    /// y la persona en color vivo apoyada en la barandilla con sus dos frases (<c>mercado.pasarela.0</c>/<c>.1</c>).
    /// </summary>
    public static class ConstruirMercadoPasarela
    {
        public const string NombreRaiz = "Pasarela del mercado";
        public const string CarpetaModelos = "Assets/PortSemblant/Modelos/PasarelaMercado/";
        public const string CarpetaMateriales = CarpetaModelos + "Materiales/";
        public const string CarpetaPrefabs = CarpetaModelos + "Prefabs/";

        public const float AlturaSuelo = 4.55f;
        public const float CentroX = -4.04f;
        public const float ZInicio = 16.0f;
        public const float ZFin = 40.0f;

        static readonly Color PigmentoVetaPasarela = new(0.86f, 0.44f, 0.18f);
        static readonly Color ColorPrendaPersona = new(0.86f, 0.46f, 0.16f);
        static readonly Color ColorSecundariaPersona = new(0.14f, 0.52f, 0.58f);
        static readonly Color ColorPanoBase = new(0.86f, 0.34f, 0.18f);
        static readonly Color ColorPanoFranja = new(0.95f, 0.74f, 0.24f);

        static readonly string[] NombresFbx =
        {
            "pasarela_tramo",
            "pasarela_mensula",
            "pasarela_remate",
        };

        /// <summary>
        /// Construye la pasarela dentro de la escena <c>Mercado</c>. Idempotente: borra cualquier montaje previo.
        /// Invocado en una sola línea desde <see cref="ConstruirMundo1.Construir(MaterialesBase)"/>.
        /// </summary>
        public static void ConstruirEnMercado(Transform raiz, MaterialesBase m)
        {
            if (!raiz) throw new ArgumentNullException(nameof(raiz));

            Transform previo = raiz.Find(NombreRaiz);
            if (previo) Object.DestroyImmediate(previo.gameObject);

            Directory.CreateDirectory(CarpetaMateriales);
            Directory.CreateDirectory(CarpetaPrefabs);

            FabricaDeModelos.PrepararMaterialesCompartidos();
            Dictionary<string, GameObject> prefabs = PrepararPrefabsEstructura(m);

            Transform cont = MaterialesBase.Contenedor(NombreRaiz, raiz);
            cont.localPosition = Vector3.zero;
            cont.localRotation = Quaternion.identity;

            // 1. Estructura ligera de hierro colado y listones de madera (sin Animator para que DespejarVista
            //    la aparte al mirar hacia abajo desde la calle, y nunca al caminar arriba).
            Transform grpEstructura = MaterialesBase.Contenedor("Estructura", cont);
            float[] centrosTramoZ = { 19f, 25f, 31f, 37f };
            for (int i = 0; i < centrosTramoZ.Length; i++)
            {
                InstanciarEstructura(prefabs["pasarela_tramo"], grpEstructura,
                    new Vector3(CentroX, AlturaSuelo, centrosTramoZ[i]), 0f, $"PasarelaTramo_{i}");
            }

            float[] columnasZ = { 16f, 22f, 28f, 34f, 40f };
            for (int i = 0; i < columnasZ.Length; i++)
            {
                InstanciarEstructura(prefabs["pasarela_mensula"], grpEstructura,
                    new Vector3(-5.00f, AlturaSuelo, columnasZ[i]), 0f, $"PasarelaMensula_{i}");
            }

            // Ambos remates llevan giroY = 0 para mantener el portillo del camino de tinta pegado a la columna oeste (-X).
            InstanciarEstructura(prefabs["pasarela_remate"], grpEstructura,
                new Vector3(CentroX, AlturaSuelo, ZInicio), 0f, "PasarelaRemate_Sur");
            InstanciarEstructura(prefabs["pasarela_remate"], grpEstructura,
                new Vector3(CentroX, AlturaSuelo, ZFin), 0f, "PasarelaRemate_Norte");

            // 2. Suelo firme (>= 1,5 m de ancho y margen de 0,62 m para SueloSeguro) y barreras invisibles
            //    de contención que impiden caer incluso saltando contra barandillas y portillos.
            Transform grpCol = MaterialesBase.Contenedor("Colisiones", cont);
            CrearCajaColision(grpCol, "SueloPasarela",
                new Vector3(CentroX, AlturaSuelo - 0.09f, (ZInicio + ZFin) * 0.5f),
                new Vector3(2.16f, 0.18f, (ZFin - ZInicio) + 0.28f),
                ignorarRayos: false);

            // Nombres sin prefijos Limite/Bloqueo/Cierre para que SueloSeguro.TieneLineaSinLimites acepte guardar arriba.
            CrearCajaColision(grpCol, "SeguridadPasarelaOeste",
                new Vector3(-4.84f, AlturaSuelo + 1.40f, (ZInicio + ZFin) * 0.5f),
                new Vector3(0.20f, 2.90f, (ZFin - ZInicio) + 0.30f),
                ignorarRayos: true);
            CrearCajaColision(grpCol, "SeguridadPasarelaEste",
                new Vector3(-3.22f, AlturaSuelo + 1.40f, (ZInicio + ZFin) * 0.5f),
                new Vector3(0.20f, 2.90f, (ZFin - ZInicio) + 0.30f),
                ignorarRayos: true);
            CrearCajaColision(grpCol, "SeguridadPasarelaSur",
                new Vector3(CentroX, AlturaSuelo + 1.40f, ZInicio - 0.08f),
                new Vector3(1.88f, 2.90f, 0.24f),
                ignorarRayos: true);
            CrearCajaColision(grpCol, "SeguridadPasarelaNorte",
                new Vector3(CentroX, AlturaSuelo + 1.40f, ZFin + 0.08f),
                new Vector3(1.88f, 2.90f, 0.24f),
                ignorarRayos: true);

            // 3. Dos caminos de tinta cortos sobre las columnas z = 16 (cara sur) y z = 40 (cara norte).
            Transform grpCaminos = MaterialesBase.Contenedor("CaminosDeTinta", cont);
            var (camSur, abajoSur, arribaSur) = CrearCaminoColumna(
                grpCaminos, "pasarela-mercado-sur", zColumna: ZInicio, signoAfueraZ: -1f);
            var (camNorte, abajoNorte, arribaNorte) = CrearCaminoColumna(
                grpCaminos, "pasarela-mercado-norte", zColumna: ZFin, signoAfueraZ: 1f);

            // 4. Persona en color vivo arriba + paño pintado plegado sobre la barandilla este (pista sutil desde la calle).
            Transform grpPersona = MaterialesBase.Contenedor("PersonaEnPasarela", cont);
            // Protege a la persona y al paño de DespejarVista al acercarse la cámara en la pasarela.
            var animProt = grpPersona.gameObject.AddComponent<Animator>();
            animProt.enabled = false;

            Transform persona = MontarPersonaPasarela(grpPersona, new Vector3(-3.80f, AlturaSuelo, 27.30f), 86f);

            // Paño orgánico de color vivo (azotea_tela_cornisa.fbx) doblado sobre el pasamanos este.
            Transform pano = CrearPanoBarandilla(grpPersona, new Vector3(-3.26f, AlturaSuelo + 1.045f, 27.06f));

            // Puntos reales de contacto para IK de dos huesos (< 4 cm medidos) sobre pasamanos y paño.
            Transform contactoIzq = CrearPunto(grpPersona, "ContactoManoIzq", new Vector3(-3.27f, AlturaSuelo + 1.045f, 27.54f));
            Transform contactoDer = CrearPunto(grpPersona, "ContactoManoDer", new Vector3(-3.27f, AlturaSuelo + 1.052f, 27.06f));

            // 5. Puntos reales de observación a altura de ojos a lo largo de la pasarela (para VistazoDesdeAzotea).
            Transform grpVista = MaterialesBase.Contenedor("PuntosObservacion", cont);
            var puntosVista = new List<Transform>(11);
            float[] zsVista = { 16.8f, 19.5f, 22.5f, 24.4f, 27.0f, 30.5f, 34.0f, 37.5f, 39.2f };
            for (int i = 0; i < zsVista.Length; i++)
            {
                // Lado este (hacia el pasillo y toldo_0, toldo_2, toldo_4) y lado oeste en la zona de toldo_1.
                float xObs = (i == 2 || i == 3) ? -4.40f : -3.55f;
                puntosVista.Add(CrearPunto(grpVista, $"Vista_{i:00}", new Vector3(xObs, AlturaSuelo + 1.62f, zsVista[i])));
            }
            puntosVista.Add(CrearPunto(grpVista, "Vista_OesteToldo1", new Vector3(-4.48f, AlturaSuelo + 1.62f, 25.30f)));
            puntosVista.Add(CrearPunto(grpVista, "Vista_SurEste", new Vector3(-3.52f, AlturaSuelo + 1.62f, 16.60f)));

            var comp = cont.gameObject.AddComponent<PasarelaMercado>();
            comp.ConfigurarEnEditor(
                "pasarela-mercado",
                camSur, camNorte,
                abajoSur, arribaSur,
                abajoNorte, arribaNorte,
                AlturaSuelo,
                new Vector3(CentroX, AlturaSuelo + 1.40f, (ZInicio + ZFin) * 0.5f),
                new Vector3(2.10f, 3.20f, (ZFin - ZInicio) + 0.40f),
                persona,
                contactoIzq,
                contactoDer,
                pano,
                puntosVista.ToArray());
        }

        /// <summary>
        /// Reconstrucción rápida: vuelve a generar y guardar únicamente <c>Mercado.unity</c>
        /// con su sonido, sus azoteas y la pasarela, sin tocar <c>Base</c>, <c>Muelle</c> ni los demás mundos.
        /// </summary>
        [MenuItem("Port-Semblant/Reconstruir solo pasarela del mercado")]
        public static void ReconstruirSoloPasarelaMercado()
        {
            AssetDatabase.Refresh();
            var materiales = new MaterialesBase();
            FabricaDeModelos.PrepararMaterialesCompartidos();

            var mundo1 = new ConstruirMundo1();
            mundo1.Construir(materiales);

            string rutaMercado = MaterialesBase.CarpetaEscenas + "Mercado.unity";
            Scene escena = EditorSceneManager.OpenScene(rutaMercado, OpenSceneMode.Single);
            ConstruirSonido.ConfigurarImportacion();
            ConstruirSonidoMundos.CrearOActualizarDatos();
            ConstruirSonido.MontarSonido();
            ConstruirSonidoMundos.MontarMercadoSeleccion(escena);
            ConstruirAzoteas.AplicarA(escena);

            if (!EditorSceneManager.SaveScene(escena, rutaMercado))
                throw new InvalidOperationException("[ConstruirMercadoPasarela] No se pudo guardar " + rutaMercado);

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Mercado.unity reconstruida con pasarela, sonido y azoteas.");
        }

        static Dictionary<string, GameObject> PrepararPrefabsEstructura(MaterialesBase m)
        {
            var resultado = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            Material matHierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material matMadera = FabricaDeModelos.MaterialModelo("Modelo_Madera_Estructura")
                              ?? FabricaDeModelos.MaterialModelo("Modelo_Madera")
                              ?? m.Mostrador;

            for (int i = 0; i < NombresFbx.Length; i++)
            {
                string nombre = NombresFbx[i];
                string rutaFbx = CarpetaModelos + nombre + ".fbx";
                if (!File.Exists(rutaFbx))
                    throw new FileNotFoundException("[ConstruirMercadoPasarela] Falta el modelo FBX: " + rutaFbx);

                ConfigurarImportadorFbx(rutaFbx);
                resultado[nombre] = CrearOActualizarPrefab(nombre, rutaFbx, matHierro, matMadera);
            }
            return resultado;
        }

        static void ConfigurarImportadorFbx(string rutaFbx)
        {
            var imp = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
            if (!imp) return;

            bool dirty = false;
            if (!Mathf.Approximately(imp.globalScale, 1f)) { imp.globalScale = 1f; dirty = true; }
            if (!imp.useFileScale) { imp.useFileScale = true; dirty = true; }
            if (imp.importCameras) { imp.importCameras = false; dirty = true; }
            if (imp.importLights) { imp.importLights = false; dirty = true; }
            if (imp.importAnimation) { imp.importAnimation = false; dirty = true; }
            if (imp.animationType != ModelImporterAnimationType.None) { imp.animationType = ModelImporterAnimationType.None; dirty = true; }
            if (imp.importNormals != ModelImporterNormals.Import) { imp.importNormals = ModelImporterNormals.Import; dirty = true; }
            if (imp.importTangents != ModelImporterTangents.None) { imp.importTangents = ModelImporterTangents.None; dirty = true; }
            if (imp.addCollider) { imp.addCollider = false; dirty = true; }
            if (!imp.isReadable) { imp.isReadable = true; dirty = true; }
            if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                dirty = true;
            }
            if (dirty) imp.SaveAndReimport();
        }

        static GameObject CrearOActualizarPrefab(string nombre, string rutaFbx, Material matHierro, Material matMadera)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(rutaFbx);
            if (!fbx) throw new InvalidOperationException("[ConstruirMercadoPasarela] No se pudo cargar: " + rutaFbx);

            MeshFilter[] filtros = fbx.GetComponentsInChildren<MeshFilter>(true);
            if (filtros.Length == 0)
                throw new InvalidOperationException("[ConstruirMercadoPasarela] El FBX no tiene mallas: " + rutaFbx);

            var raiz = new GameObject(nombre);
            if (filtros.Length == 1)
            {
                MeshFilter mf = filtros[0];
                MeshRenderer mrOrigen = mf.GetComponent<MeshRenderer>();
                raiz.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                MeshRenderer mr = raiz.AddComponent<MeshRenderer>();
                mr.sharedMaterials = ResolverMaterialesPasarela(mrOrigen ? mrOrigen.sharedMaterials : null, matHierro, matMadera);
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            else
            {
                foreach (MeshFilter mf in filtros)
                {
                    MeshRenderer mrOrigen = mf.GetComponent<MeshRenderer>();
                    var parte = new GameObject(mf.gameObject.name);
                    parte.transform.SetParent(raiz.transform, false);
                    parte.transform.SetLocalPositionAndRotation(mf.transform.localPosition, mf.transform.localRotation);
                    parte.transform.localScale = Vector3.one;
                    parte.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    MeshRenderer mr = parte.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = ResolverMaterialesPasarela(mrOrigen ? mrOrigen.sharedMaterials : null, matHierro, matMadera);
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            string rutaPrefab = CarpetaPrefabs + nombre + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, rutaPrefab);
            Object.DestroyImmediate(raiz);
            return prefab;
        }

        static Material[] ResolverMaterialesPasarela(Material[] origen, Material matHierro, Material matMadera)
        {
            if (origen == null || origen.Length == 0) return new[] { matHierro };
            var salida = new Material[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                string clave = origen[i] ? origen[i].name : string.Empty;
                int punto = clave.IndexOf('.');
                if (punto > 0) clave = clave.Substring(0, punto);
                clave = clave.Trim().ToLowerInvariant();
                salida[i] = clave.Contains("madera") ? matMadera : matHierro;
            }
            return salida;
        }

        static Transform InstanciarEstructura(GameObject prefab, Transform padre, Vector3 pos, float giroY, string nombre)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            go.transform.localScale = Vector3.one;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
            return go.transform;
        }

        static void CrearCajaColision(Transform padre, string nombre, Vector3 centro, Vector3 tamano, bool ignorarRayos)
        {
            var go = new GameObject(nombre);
            if (ignorarRayos) go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = centro;
            go.AddComponent<BoxCollider>().size = tamano;
        }

        /// <summary>
        /// Construye un <see cref="CaminoDeTinta"/> corto (~5,7 m) subiendo por la cara exterior de la columna
        /// de hierro (<c>x = -5,0</c>) y doblando limpiamente por el portillo oeste hacia el tablero de la pasarela.
        /// Todos los tramos despejan el colisionador de <c>ColumnaAlta</c> y la esquina de <c>SueloPasarela</c>.
        /// </summary>
        static (CaminoDeTinta camino, Transform abajo, Transform arriba) CrearCaminoColumna(
            Transform padre, string idCamino, float zColumna, float signoAfueraZ)
        {
            Transform cont = MaterialesBase.Contenedor("CaminoDeTinta · " + idCamino, padre);
            cont.localPosition = Vector3.zero;
            cont.localRotation = Quaternion.identity;

            Vector3 normalCara = new(0f, 0f, signoAfueraZ);
            Vector3 dirHaciaCol = -normalCara;

            Vector3 posAbajo = new(-4.82f, 0.02f, zColumna + signoAfueraZ * 1.45f);
            Vector3 posArriba = new(CentroX, AlturaSuelo + 0.02f, zColumna - signoAfueraZ * 1.15f);

            Transform abajo = new GameObject("LlegadaAbajo").transform;
            abajo.SetParent(cont, false);
            abajo.position = posAbajo;
            abajo.rotation = Quaternion.LookRotation(dirHaciaCol, Vector3.up);

            Transform arriba = new GameObject("LlegadaArriba").transform;
            arriba.SetParent(cont, false);
            arriba.position = posArriba;
            arriba.rotation = Quaternion.LookRotation(dirHaciaCol, Vector3.up);

            float zCara = zColumna + signoAfueraZ * 0.245f;
            var definiciones = new (Vector3 pos, Vector3 norm)[]
            {
                (new Vector3(-4.98f, 0.04f, zColumna + signoAfueraZ * 0.96f), Vector3.up),
                (new Vector3(-5.00f, 0.26f, zCara), normalCara),
                (new Vector3(-5.00f, 1.65f, zCara), normalCara),
                (new Vector3(-5.00f, 3.15f, zCara), normalCara),
                (new Vector3(-5.00f, 4.38f, zCara), normalCara),
                (new Vector3(-4.62f, AlturaSuelo + 0.05f, zColumna + signoAfueraZ * 0.22f), (normalCara + Vector3.up).normalized),
                (new Vector3(-4.48f, AlturaSuelo + 0.06f, zColumna - signoAfueraZ * 0.34f), Vector3.up),
                (new Vector3(-4.18f, AlturaSuelo + 0.04f, zColumna - signoAfueraZ * 0.86f), Vector3.up),
            };

            Transform grpPuntos = MaterialesBase.Contenedor("Puntos", cont);
            var puntos = new Transform[definiciones.Length];
            for (int i = 0; i < definiciones.Length; i++)
            {
                var pGo = new GameObject($"Punto_{i:00}");
                Transform pt = pGo.transform;
                pt.SetParent(grpPuntos, false);
                pt.position = definiciones[i].pos;
                Vector3 norm = definiciones[i].norm.normalized;
                Vector3 upRef = Mathf.Abs(Vector3.Dot(norm, Vector3.up)) > 0.90f ? dirHaciaCol : Vector3.up;
                pt.rotation = Quaternion.LookRotation(norm, upRef);
                puntos[i] = pt;
            }

            var camino = cont.gameObject.AddComponent<CaminoDeTinta>();
            camino.Configurar(idCamino, puntos, abajo, arriba, 0.44f);
            camino.FijarPigmento(PigmentoVetaPasarela);

            Material matOrilla = MaterialPintado("Pasarela_VetaTinta", 0.14f, new Color(0.14f, 0.18f, 0.26f), 0.85f);
            Material matNucleo = MaterialPintado("Pasarela_VetaPigmento", 0.66f, PigmentoVetaPasarela, 1.0f);
            CrearCharcoExtremo(cont, "Charco_Abajo", posAbajo + dirHaciaCol * 0.28f, dirHaciaCol, matOrilla, matNucleo);
            CrearCharcoExtremo(cont, "Charco_Arriba", posArriba - dirHaciaCol * 0.24f, -dirHaciaCol, matOrilla, matNucleo);

            return (camino, abajo, arriba);
        }

        static void CrearCharcoExtremo(
            Transform padre, string nombre, Vector3 centroSuelo, Vector3 dir, Material matTinta, Material matPigmento)
        {
            Transform grp = MaterialesBase.Contenedor(nombre, padre);
            grp.position = new Vector3(centroSuelo.x, centroSuelo.y + 0.006f, centroSuelo.z);
            grp.rotation = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir, Vector3.up) : Quaternion.identity;

            Transform baseT = MaterialesBase.Pieza(PrimitiveType.Cylinder, "Orilla", grp,
                Vector3.zero, new Vector3(0.46f, 0.006f, 0.56f), matTinta, false);
            baseT.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform alma = MaterialesBase.Pieza(PrimitiveType.Cylinder, "Pigmento", grp,
                new Vector3(0.02f, 0.005f, 0.03f), new Vector3(0.28f, 0.006f, 0.36f), matPigmento, false);
            alma.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform gota = MaterialesBase.Pieza(PrimitiveType.Cylinder, "Gota", grp,
                new Vector3(-0.16f, 0.004f, 0.28f), new Vector3(0.10f, 0.005f, 0.14f), matPigmento, false);
            gota.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static Transform MontarPersonaPasarela(Transform padre, Vector3 posMundo, float giroY)
        {
            const string rutaPrefab = "Assets/PortSemblant/Personajes/Mundo3/QuienCoseToldo.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab)
                throw new FileNotFoundException("[ConstruirMercadoPasarela] Falta el prefab: " + rutaPrefab);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "PersonaPasarela";
            go.transform.SetParent(padre, false);
            go.transform.SetPositionAndRotation(posMundo, Quaternion.Euler(0f, giroY, 0f));
            go.transform.localScale = Vector3.one;

            // Sin HabitanteEnEscena ni idPersona ni colisión que estreche el paso.
            foreach (HabitanteEnEscena h in go.GetComponentsInChildren<HabitanteEnEscena>(true))
                Object.DestroyImmediate(h);
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb is IComportamientoHabitante) Object.DestroyImmediate(mb);
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            Transform huesoCabeza = null;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.Replace('_', '.');
                if (n == "Objeto.D" || n == "Objeto.I") t.localScale = Vector3.zero;
                else if (n == "Cabeza") huesoCabeza = t;
            }

            Material mPrenda = MaterialPintado("Pasarela_Persona_Prenda", 0.56f, ColorPrendaPersona, 1f);
            Material mSec = MaterialPintado("Pasarela_Persona_Sec", 0.60f, ColorSecundariaPersona, 1f);
            Material mCuerpo = MaterialPintado("Pasarela_Persona_Cuerpo", 0.50f, new Color(0.72f, 0.50f, 0.34f), 0.92f);
            Material mOsc = MaterialPintado("Pasarela_Persona_Osc", 0.22f, new Color(0.20f, 0.16f, 0.16f), 0.85f);
            Material mTinta = MaterialGris("Pasarela_Persona_Tinta", 0.04f);

            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer smr)
                {
                    smr.updateWhenOffscreen = true;
                    smr.forceMatrixRecalculationPerRender = true;
                }
                r.shadowCastingMode = ShadowCastingMode.Off;
                Material[] prev = r.sharedMaterials;
                var map = new Material[prev.Length];
                for (int i = 0; i < prev.Length; i++)
                {
                    string nm = prev[i] ? prev[i].name.ToLowerInvariant() : string.Empty;
                    if (nm.Contains("tinta")) map[i] = mTinta;
                    else if (nm.Contains("oscuro")) map[i] = mOsc;
                    else if (nm.Contains("cuerpo")) map[i] = mCuerpo;
                    else if (nm.Contains("secundaria")) map[i] = mSec;
                    else map[i] = mPrenda;
                }
                r.sharedMaterials = map;
            }

            // Monta rasgos dignos de trazo de tinta (mismo modelo azotea_rostro_c sin ojos blancos).
            const string rutaRostro = "Assets/PortSemblant/Modelos/Azoteas/azotea_rostro_c.fbx";
            GameObject fbxRostro = AssetDatabase.LoadAssetAtPath<GameObject>(rutaRostro);
            if (fbxRostro && huesoCabeza)
            {
                var rostro = (GameObject)PrefabUtility.InstantiatePrefab(fbxRostro);
                PrefabUtility.UnpackPrefabInstance(rostro, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                rostro.name = "RasgosRostro";
                rostro.transform.SetParent(go.transform, false);
                rostro.transform.localPosition = new Vector3(0f, 1.54f, 0.03f);
                rostro.transform.localRotation = Quaternion.identity;
                rostro.transform.localScale = new Vector3(0.116f, 0.128f, 0.124f);
                foreach (MeshRenderer mr in rostro.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = new Material[mr.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = mTinta;
                    mr.sharedMaterials = mats;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
                rostro.transform.SetParent(huesoCabeza, worldPositionStays: true);
            }

            return go.transform;
        }

        /// <summary>
        /// Paño plegado de color vivo sobre la barandilla este: marca sutilmente desde la calle dónde hay
        /// alguien arriba conservando el color y sirve de apoyo real a la mano derecha.
        /// </summary>
        static Transform CrearPanoBarandilla(Transform padre, Vector3 posMundo)
        {
            Transform pano = MaterialesBase.Contenedor("PanoBarandilla", padre);
            pano.position = posMundo;

            Material matBase = MaterialPintado("Pasarela_PanoBase", 0.62f, ColorPanoBase, 1f);
            Material matFranja = MaterialPintado("Pasarela_PanoFranja", 0.78f, ColorPanoFranja, 1f);
            Material matBorde = MaterialPintado("Pasarela_PanoBorde", 0.56f, ColorSecundariaPersona, 1f);

            const string rutaTela = "Assets/PortSemblant/Modelos/Azoteas/azotea_tela_cornisa.fbx";
            GameObject fbxTela = AssetDatabase.LoadAssetAtPath<GameObject>(rutaTela);
            if (fbxTela)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbxTela);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.name = "TelaBarandilla";
                inst.transform.SetParent(pano, false);
                inst.transform.localPosition = new Vector3(0.02f, 0.012f, 0f);
                inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                inst.transform.localScale = new Vector3(0.74f, 0.82f, 0.52f);
                foreach (MeshRenderer mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material[] prev = mr.sharedMaterials;
                    var nuevos = new Material[prev.Length];
                    for (int i = 0; i < prev.Length; i++)
                    {
                        string nm = prev[i] ? prev[i].name.ToLowerInvariant() : string.Empty;
                        if (nm.Contains("acento")) nuevos[i] = matFranja;
                        else if (nm.Contains("tela_b")) nuevos[i] = matBorde;
                        else nuevos[i] = matBase;
                    }
                    mr.sharedMaterials = nuevos;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
                foreach (Collider c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                return pano;
            }

            // Respaldo geométrico solo si faltase el FBX.
            CajaSinSombra("PanoLomo", pano, 0f, 0.014f, 0f, 0.14f, 0.032f, 0.56f, matBase);
            CajaSinSombra("PanoCaidaExt", pano, 0.068f, -0.22f, 0f, 0.032f, 0.48f, 0.54f, matBase);
            CajaSinSombra("PanoFranjaExt", pano, 0.072f, -0.34f, 0f, 0.034f, 0.09f, 0.54f, matFranja);
            CajaSinSombra("PanoRibeteExt", pano, 0.072f, -0.43f, 0f, 0.034f, 0.05f, 0.54f, matBorde);
            return pano;
        }

        static void CajaSinSombra(string nombre, Transform padre, float x, float y, float z, float sx, float sy, float sz, Material mat)
        {
            Transform t = MaterialesBase.Caja(nombre, padre, x, y, z, sx, sy, sz, mat, false);
            Renderer r = t.GetComponent<Renderer>();
            if (r) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Transform CrearPunto(Transform padre, string nombre, Vector3 posMundo)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = posMundo;
            return go.transform;
        }

        static Material MaterialGris(string nombre, float valor)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader sh = Shader.Find("PortSemblant/Grisalla")
                ?? throw new InvalidOperationException("Falta el shader PortSemblant/Grisalla");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = sh;
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Pigmento", 3f);
            m.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            m.SetVector("_TinteDirecto", Vector4.zero);
            m.SetVector("_Franjas", Vector4.zero);
            m.SetFloat("_SoloConColor", 0f);
            m.DisableKeyword("_SOLOCONCOLOR_ON");
            m.DisableKeyword("_TRAZOTEXTO_ON");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MaterialPintado(string nombre, float valor, Color colorSrgb, float fuerza)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader sh = Shader.Find("PortSemblant/Grisalla")
                ?? throw new InvalidOperationException("Falta el shader PortSemblant/Grisalla");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, ruta);
            }
            Color lin = colorSrgb.linear;
            m.shader = sh;
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Pigmento", 3f);
            m.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            m.SetVector("_TinteDirecto", new Vector4(lin.r, lin.g, lin.b, Mathf.Clamp01(fuerza)));
            m.SetVector("_Franjas", Vector4.zero);
            m.SetFloat("_SoloConColor", 0f);
            m.DisableKeyword("_SOLOCONCOLOR_ON");
            m.DisableKeyword("_TRAZOTEXTO_ON");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
