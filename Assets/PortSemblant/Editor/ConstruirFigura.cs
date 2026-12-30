using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Marco;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Genera las mallas, los materiales y el prefab de la figura:
    /// manto, piernas y cintas vivas (<see cref="CuerpoDeTinta"/>), círculo abierto que nunca se cierra,
    /// y un solo brazo continuo con piel (SkinnedMeshRenderer) de hombro a codo, muñeca, palma y dedos,
    /// más el hilo de tinta.
    /// </summary>
    public static class ConstruirFigura
    {
        const string Carpeta = "Assets/PortSemblant/Figura/";
        public const string RutaPrefab = Carpeta + "Figura.prefab";

        [MenuItem("Port-Semblant/Reconstruir figura")]
        public static GameObject Ejecutar()
        {
            Directory.CreateDirectory(Carpeta);
            AssetDatabase.Refresh();

            Material telaManto = Material("Figura_Manto", "PortSemblant/FiguraPincelada");
            telaManto.SetFloat("_Modo", 0f);
            EditorUtility.SetDirty(telaManto);
            Material tintaPiernas = Material("Figura_Piernas", "PortSemblant/FiguraPincelada");
            tintaPiernas.SetFloat("_Modo", 1f);
            EditorUtility.SetDirty(tintaPiernas);

            Material aguadaBrazo = Material("Figura_Brazo", "PortSemblant/FiguraPincelada");
            aguadaBrazo.SetFloat("_Modo", 2f);
            aguadaBrazo.SetFloat("_CantidadMancha", 0f);
            aguadaBrazo.SetFloat("_CantidadManchas", 0f);
            EditorUtility.SetDirty(aguadaBrazo);

            Material trazo = Material("Figura_Trazo", "PortSemblant/TrazoAbierto");
            Material tinta = Material("Figura_Hilo", "PortSemblant/HiloDeTinta");
            Material matMarcas = Material("Figura_Marcas", "PortSemblant/MarcaDeTintaSuelo");

            var raiz = new GameObject("Figura");
            var cc = raiz.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.28f; cc.center = new Vector3(0f, 0.92f, 0f); cc.stepOffset = 0.35f;

            Transform cuerpo = new GameObject("Cuerpo").transform;
            cuerpo.SetParent(raiz.transform, false);

            // Manto, piernas, cintas y piscina única de marcas cuelgan de la raíz.
            Renderer manto = Parte("Manto", raiz.transform, Guardar(CuerpoDeTinta.CrearMallaManto(), "Manto"), telaManto);
            Renderer piernas = Parte("Piernas", raiz.transform, Guardar(CuerpoDeTinta.CrearMallaPiernas(), "Piernas"), tintaPiernas);
            var marcasGo = new GameObject("MarcasDeTinta");
            marcasGo.transform.SetParent(raiz.transform, false);
            var mfMarcas = marcasGo.AddComponent<MeshFilter>();
            mfMarcas.sharedMesh = Guardar(MarcasDeTinta.CrearMallaVacia(), "MarcasDeTinta");
            var mrMarcas = marcasGo.AddComponent<MeshRenderer>();
            mrMarcas.sharedMaterial = matMarcas;
            mrMarcas.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mrMarcas.receiveShadows = false;
            var marcasComp = marcasGo.AddComponent<MarcasDeTinta>();
            marcasComp.ConfigurarEnEditor(mfMarcas);

            var cintas = new LineRenderer[CuerpoDeTinta.CantidadCintas];
            for (int i = 0; i < cintas.Length; i++) cintas[i] = Cinta(raiz.transform, i);

            // Jerarquía de huesos del ÚNICO brazo (derecho): encajado dentro del hombro del abrigo sin costura.
            Transform hombro = new GameObject("Hombro").transform;
            hombro.SetParent(cuerpo, false);
            hombro.localPosition = new Vector3(0.140f, 1.442f, -0.004f);

            Transform codo = new GameObject("Codo").transform;
            codo.SetParent(hombro, false);
            codo.localPosition = new Vector3(0.032f, -0.285f, -0.008f);

            Transform muneca = new GameObject("Muneca").transform;
            muneca.SetParent(codo, false);
            muneca.localPosition = new Vector3(-0.008f, -0.265f, 0.016f);

            Transform pulgar = new GameObject("Pulgar").transform;
            pulgar.SetParent(muneca, false);
            pulgar.localPosition = new Vector3(-0.022f, -0.034f, 0.008f);

            Transform indice = new GameObject("Indice").transform;
            indice.SetParent(muneca, false);
            indice.localPosition = new Vector3(-0.020f, -0.082f, 0.005f);

            Transform dedos = new GameObject("Dedos").transform;
            dedos.SetParent(muneca, false);
            dedos.localPosition = new Vector3(0.010f, -0.082f, 0.003f);

            // Una sola malla continua con piel que reúne manga-hombro, codo suave, antebrazo, muñeca, palma y cinco dedos.
            Transform[] huesosBrazo = { hombro, codo, muneca, pulgar, indice, dedos };
            Mesh mallaBrazo = Guardar(BrazoYManoConPiel(huesosBrazo, cuerpo), "BrazoContinuo");
            var brazoGo = new GameObject("BrazoEtereo");
            brazoGo.transform.SetParent(cuerpo, false);
            var smrBrazo = brazoGo.AddComponent<SkinnedMeshRenderer>();
            smrBrazo.sharedMesh = mallaBrazo;
            smrBrazo.bones = huesosBrazo;
            smrBrazo.rootBone = hombro;
            smrBrazo.sharedMaterial = aguadaBrazo;
            smrBrazo.updateWhenOffscreen = true;
            smrBrazo.forceMatrixRecalculationPerRender = true;

            // Hilo de tinta: sellado dentro de la palma de la mano articulada para no separarse en ningún fotograma.
            var manoHilo = new GameObject("Hilo de tinta");
            manoHilo.transform.SetParent(muneca, false);
            manoHilo.transform.localPosition = new Vector3(-0.004f, -0.082f, 0.011f);
            var linea = manoHilo.AddComponent<LineRenderer>();
            linea.sharedMaterial = tinta;
            linea.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.030f), new Keyframe(0.22f, 0.052f),
                new Keyframe(0.68f, 0.030f), new Keyframe(1f, 0.006f));
            linea.numCornerVertices = 4;
            linea.textureMode = LineTextureMode.Stretch;
            linea.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            manoHilo.AddComponent<HiloDeTinta>();

            // Círculo de pincel abierto: plano ampliado a 0,62 m (espacio [-1,24..+1,24]) para que la cola abierta no se corte.
            var cabeza = new GameObject("Trazo abierto");
            cabeza.transform.SetParent(cuerpo, false);
            cabeza.transform.localPosition = new Vector3(0f, 1.732f, 0.008f);
            cabeza.transform.localScale = Vector3.one * 0.62f;
            cabeza.AddComponent<MeshFilter>().sharedMesh = Guardar(Cuadro(), "Cuadro");
            var rc = cabeza.AddComponent<MeshRenderer>();
            rc.sharedMaterial = trazo;
            rc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var eterea = raiz.AddComponent<FiguraEterea>();
            eterea.Preparar(cuerpo, new Renderer[] { manto, piernas, smrBrazo }, rc);
            var vivo = raiz.AddComponent<CuerpoDeTinta>();
            vivo.ConfigurarEnEditor(cuerpo, manto.GetComponent<MeshFilter>(), piernas.GetComponent<MeshFilter>(), cintas, marcasComp);
            eterea.PrepararCuerpoDeTinta(vivo);
            eterea.PrepararArticulacion(hombro, codo, muneca, pulgar, indice, dedos);
            raiz.AddComponent<MovimientoFigura>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
            UnityEngine.Object.DestroyImmediate(raiz);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        /// <summary>
        /// Sustituye únicamente la copia desempaquetada de la otra figura en Regreso.unity sin tocar nada más de la escena.
        /// </summary>
        [MenuItem("Port-Semblant/Actualizar figura en Regreso")]
        public static void ActualizarOtraFiguraEnRegreso()
        {
            GameObject prefab = Ejecutar();
            const string rutaRegreso = "Assets/PortSemblant/Escenas/Regreso.unity";
            Scene escena = EditorSceneManager.OpenScene(rutaRegreso, OpenSceneMode.Single);
            ActoFinalMuelle acto = UnityEngine.Object.FindAnyObjectByType<ActoFinalMuelle>(FindObjectsInactive.Include);
            if (!acto) throw new InvalidOperationException("No se encontró ActoFinalMuelle en Regreso.unity.");

            Transform previa = acto.OtraFigura;
            if (!previa) throw new InvalidOperationException("Falta OtraFigura en ActoFinalMuelle.");

            Transform padre = previa.parent;
            Vector3 pos = previa.position;
            Quaternion rot = previa.rotation;
            Vector3 escala = previa.localScale;
            int indice = previa.GetSiblingIndex();
            bool activa = previa.gameObject.activeSelf;

            var nueva = (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
            PrefabUtility.UnpackPrefabInstance(nueva, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            nueva.name = previa.name;
            nueva.transform.SetParent(padre, true);
            nueva.transform.SetSiblingIndex(indice);
            nueva.transform.SetPositionAndRotation(pos, rot);
            nueva.transform.localScale = escala;

            var mov = nueva.GetComponent<MovimientoFigura>();
            if (mov) UnityEngine.Object.DestroyImmediate(mov);
            var cc = nueva.GetComponent<CharacterController>();
            if (cc) UnityEngine.Object.DestroyImmediate(cc);
            foreach (HiloDeTinta hilo in nueva.GetComponentsInChildren<HiloDeTinta>(true))
                UnityEngine.Object.DestroyImmediate(hilo.gameObject);
            foreach (MarcasDeTinta m in nueva.GetComponentsInChildren<MarcasDeTinta>(true))
                UnityEngine.Object.DestroyImmediate(m.gameObject);

            FiguraEterea eterea = nueva.GetComponent<FiguraEterea>();
            if (eterea) eterea.Definicion = 0.25f;
            nueva.SetActive(activa);

            var so = new SerializedObject(acto);
            so.FindProperty("otraFigura").objectReferenceValue = nueva.transform;
            so.FindProperty("otraFiguraEterea").objectReferenceValue = eterea;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEngine.Object.DestroyImmediate(previa.gameObject);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
        }

        static LineRenderer Cinta(Transform padre, int indice)
        {
            Material m = Material("Figura_Cinta_" + indice, "PortSemblant/CintaDeTinta");
            m.SetFloat("_Semilla", 3.7f + indice * 5.3f);
            m.SetFloat("_EsCabeza", indice == 0 ? 1f : 0f);
            EditorUtility.SetDirty(m);

            var go = new GameObject("Cinta_" + indice);
            go.transform.SetParent(padre, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = m;
            l.useWorldSpace = true;
            l.alignment = LineAlignment.View;
            l.textureMode = LineTextureMode.Stretch;
            l.numCornerVertices = 3;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float ancho = CuerpoDeTinta.AnchoDeCinta(indice);
            // Pincelada caligráfica de grosor variable: nace fina y se ensancha antes de afilarse en punta de pincel.
            l.widthCurve = indice == 0
                ? new AnimationCurve(
                    new Keyframe(0f, ancho * 0.56f), new Keyframe(0.24f, ancho * 0.98f),
                    new Keyframe(0.64f, ancho * 0.62f), new Keyframe(1f, ancho * 0.08f))
                : new AnimationCurve(
                    new Keyframe(0f, ancho * 0.30f), new Keyframe(0.28f, ancho * 1.00f),
                    new Keyframe(0.68f, ancho * 0.54f), new Keyframe(1f, ancho * 0.09f));
            l.positionCount = 0;
            return l;
        }

        static Renderer Parte(string nombre, Transform padre, Mesh malla, Material m)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            return r;
        }

        /// <summary>
        /// Construye el brazo único completo (hombro disuelto dentro del velo, codo, antebrazo, muñeca,
        /// palma y cinco dedos redondeados) en una sola malla con piel y UV longitudinal para fundir el hombro.
        /// </summary>
        static Mesh BrazoYManoConPiel(Transform[] huesos, Transform espacioRaiz)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var pesos = new List<BoneWeight>();

            Vector3 pHom = espacioRaiz.InverseTransformPoint(huesos[0].position);
            Vector3 pCod = espacioRaiz.InverseTransformPoint(huesos[1].position);
            Vector3 pMun = espacioRaiz.InverseTransformPoint(huesos[2].position);

            // 1. Brazo-manga continuo desde dentro del hombro (t=0) con codo suave hasta los nudillos de la palma (t=1).
            AnadirTuboConPiel(verts, norms, uvs, tris, pesos, 16, 30, (u, t) =>
            {
                float ang = u * Mathf.PI * 2f;
                float cosA = Mathf.Cos(ang);
                float sinA = Mathf.Sin(ang);
                Vector3 centro;
                float rx, rz;
                if (t < 0.46f)
                {
                    float s = t / 0.46f;
                    float sSuave = Mathf.SmoothStep(0f, 1f, s);
                    // Arranca bien recogido dentro de la elipse del hombro para no asomar jamás por el pecho ni la espalda.
                    Vector3 origenHombro = pHom + new Vector3(-0.040f, 0.008f, -0.008f);
                    centro = Vector3.Lerp(origenHombro, pCod, s)
                           + new Vector3(0.014f * Mathf.Sin(s * Mathf.PI), 0f, -0.006f * Mathf.Sin(s * Mathf.PI));
                    // Manga fluida de manto que emerge limpia del hombro y se afina orgánicamente al codo.
                    float r = Mathf.Lerp(0.048f, 0.029f, sSuave);
                    float caidaManga = Mathf.Sin(s * Mathf.PI) * 0.010f * Mathf.Clamp01(-sinA);
                    rx = r;
                    rz = Mathf.Lerp(0.048f, 0.026f, sSuave);
                    return centro + new Vector3(cosA * rx, -caidaManga, sinA * rz);
                }
                else if (t < 0.84f)
                {
                    float s = (t - 0.46f) / 0.38f;
                    centro = Vector3.Lerp(pCod, pMun, s)
                           + new Vector3(0.005f * Mathf.Sin(s * Mathf.PI), 0f, 0.006f * Mathf.Sin(s * Mathf.PI));
                    float r = Mathf.Lerp(0.031f, 0.0175f, Mathf.SmoothStep(0f, 1f, s));
                    rx = r; rz = r * 0.86f;
                }
                else
                {
                    float s = (t - 0.84f) / 0.16f;
                    // Palma escultórica: ensancha desde la muñeca hasta los nudillos y cierra redondeada sin picos.
                    float cierre = s > 0.86f ? Mathf.Cos(((s - 0.86f) / 0.14f) * Mathf.PI * 0.5f) : 1f;
                    centro = pMun + new Vector3(0.001f * s, -s * 0.090f, s * s * 0.008f);
                    rx = Mathf.Lerp(0.0175f, 0.0365f, Mathf.SmoothStep(0f, 1f, Mathf.Min(s * 1.18f, 1f))) * Mathf.Max(cierre, 0.16f);
                    rz = Mathf.Lerp(0.0145f, 0.0110f, s) * Mathf.Max(cierre, 0.20f);
                }
                return centro + new Vector3(cosA * rx, 0f, sinA * rz);
            }, t =>
            {
                // Transición larga en el codo (0,28..0,60) para doblarse con curva pintada sin quiebre en V.
                if (t < 0.28f) return Peso(0, 1f);
                if (t < 0.60f) return Peso(0, 1f - Mathf.SmoothStep(0f, 1f, (t - 0.28f) / 0.32f), 1);
                if (t < 0.72f) return Peso(1, 1f);
                if (t < 0.88f) return Peso(1, 1f - Mathf.SmoothStep(0f, 1f, (t - 0.72f) / 0.16f), 2);
                return Peso(2, 1f);
            }, t => t);

            // 2. Pulgar redondeado (hueso 3 fundido suavemente con muñeca 2 a lo largo de la base).
            AnadirDedo(verts, norms, uvs, tris, pesos,
                pMun + new Vector3(-0.011f, -0.025f, 0.005f),
                new Vector3(-0.044f, -0.058f, 0.018f),
                new Vector3(-0.004f, 0f, 0.010f),
                0.0126f, 0.0070f, 3);

            // 3. Cuatro dedos esculpidos con yema redondeada (índice en hueso 4; medio, anular y meñique en hueso 5).
            AnadirDedo(verts, norms, uvs, tris, pesos,
                pMun + new Vector3(-0.022f, -0.072f, 0.004f),
                new Vector3(-0.006f, -0.086f, 0.014f),
                new Vector3(0f, 0f, 0.012f),
                0.0086f, 0.0060f, 4);

            AnadirDedo(verts, norms, uvs, tris, pesos,
                pMun + new Vector3(-0.005f, -0.075f, 0.003f),
                new Vector3(-0.001f, -0.094f, 0.015f),
                new Vector3(0f, 0f, 0.014f),
                0.0088f, 0.0062f, 5);

            AnadirDedo(verts, norms, uvs, tris, pesos,
                pMun + new Vector3(0.012f, -0.072f, 0.002f),
                new Vector3(0.004f, -0.085f, 0.014f),
                new Vector3(0f, 0f, 0.013f),
                0.0082f, 0.0058f, 5);

            AnadirDedo(verts, norms, uvs, tris, pesos,
                pMun + new Vector3(0.026f, -0.066f, 0.001f),
                new Vector3(0.009f, -0.068f, 0.012f),
                new Vector3(0f, 0f, 0.011f),
                0.0072f, 0.0052f, 5);

            var m = new Mesh
            {
                name = "BrazoContinuo",
                vertices = verts.ToArray(),
                normals = norms.ToArray(),
                uv = uvs.ToArray(),
                triangles = tris.ToArray(),
                boneWeights = pesos.ToArray(),
            };
            // Guarda las posiciones de reposo en UV1 para que el grano del papel no resbale al mover el brazo.
            m.SetUVs(1, verts);
            var bind = new Matrix4x4[huesos.Length];
            for (int i = 0; i < huesos.Length; i++)
                bind[i] = huesos[i].worldToLocalMatrix * espacioRaiz.localToWorldMatrix;
            m.bindposes = bind;
            m.RecalculateBounds();
            Bounds lim = m.bounds; lim.Expand(1.4f); m.bounds = lim;
            return m;
        }

        /// <summary>
        /// Esculpe un dedo cilíndrico suavemente curvado con yema semiesférica (nunca en pico)
        /// y transición larga de pesos entre la muñeca (hueso 2) y el hueso del dedo.
        /// </summary>
        static void AnadirDedo(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, List<BoneWeight> pesos,
            Vector3 origen, Vector3 desplazamiento, Vector3 arco, float radioBase, float radioPunta, int huesoDedo)
        {
            Vector3 dir = desplazamiento.normalized;
            Vector3 ejeX = Vector3.Cross(Vector3.forward, dir);
            if (ejeX.sqrMagnitude < 0.001f) ejeX = Vector3.right;
            ejeX.Normalize();
            Vector3 ejeZ = Vector3.Cross(dir, ejeX).normalized;

            AnadirTuboConPiel(verts, norms, uvs, tris, pesos, 8, 8, (u, t) =>
            {
                float ang = u * Mathf.PI * 2f;
                // Yema redondeada en los últimos dos anillos para que nunca acabe en aguja ni pico.
                float yema = t > 0.84f ? Mathf.Cos(((t - 0.84f) / 0.16f) * Mathf.PI * 0.48f) : 1f;
                float r = Mathf.Lerp(radioBase, radioPunta, t) * Mathf.Max(yema, 0.10f);
                Vector3 c = origen + desplazamiento * t + arco * (t * t);
                return c + ejeX * (Mathf.Cos(ang) * r) + ejeZ * (Mathf.Sin(ang) * r * 0.88f);
            }, t =>
            {
                float wDedo = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.48f));
                return Peso(2, 1f - wDedo, huesoDedo);
            }, t => Mathf.Lerp(0.90f, 1f, t));
        }

        static BoneWeight Peso(int b0, float w0, int b1 = 0)
        {
            w0 = Mathf.Clamp01(w0);
            return new BoneWeight { boneIndex0 = b0, weight0 = w0, boneIndex1 = b1, weight1 = 1f - w0 };
        }

        static void AnadirTuboConPiel(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, List<BoneWeight> pesos,
            int lados, int anillos, Func<float, float, Vector3> forma, Func<float, BoneWeight> pesoFn, Func<float, float> uvYFn)
        {
            Mesh sub = Tubo("Sub", lados, anillos, forma);
            int baseV = verts.Count;
            verts.AddRange(sub.vertices);
            norms.AddRange(sub.normals);
            foreach (int idx in sub.triangles) tris.Add(baseV + idx);
            for (int j = 0; j <= anillos; j++)
            {
                float t = (float)j / anillos;
                BoneWeight bw = pesoFn(t);
                float vy = uvYFn(t);
                for (int i = 0; i <= lados; i++)
                {
                    pesos.Add(bw);
                    uvs.Add(new Vector2((float)i / lados, vy));
                }
            }
            UnityEngine.Object.DestroyImmediate(sub);
        }

        static Mesh Tubo(string nombre, int lados, int anillos, Func<float, float, Vector3> forma)
        {
            var v = new Vector3[(lados + 1) * (anillos + 1)];
            var tri = new int[lados * anillos * 6];
            for (int j = 0, k = 0; j <= anillos; j++)
                for (int i = 0; i <= lados; i++, k++)
                    v[k] = forma((float)i / lados, (float)j / anillos);
            for (int j = 0, q = 0; j < anillos; j++)
                for (int i = 0; i < lados; i++)
                {
                    int a = j * (lados + 1) + i, b = a + lados + 1;
                    tri[q++] = a; tri[q++] = a + 1; tri[q++] = b;
                    tri[q++] = a + 1; tri[q++] = b + 1; tri[q++] = b;
                }
            var m = new Mesh { name = nombre, vertices = v, triangles = tri };
            m.RecalculateNormals();
            Vector3[] n = m.normals;
            for (int j = 0; j <= anillos; j++)
            {
                int a = j * (lados + 1), b = a + lados;
                n[a] = n[b] = (n[a] + n[b]).normalized;
            }
            m.normals = n;
            int medio = anillos / 2 * (lados + 1);
            Vector3 centro = Vector3.zero;
            for (int i = 0; i < lados; i++) centro += v[medio + i];
            if (Vector3.Dot(n[medio], v[medio] - centro / lados) < 0f)
            {
                Array.Reverse(tri);
                m.triangles = tri;
                for (int i = 0; i < n.Length; i++) n[i] = -n[i];
                m.normals = n;
            }
            m.RecalculateBounds();
            Bounds limites = m.bounds; limites.Expand(1.2f); m.bounds = limites;
            return m;
        }

        static Mesh Cuadro() => new()
        {
            name = "Cuadro",
            vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
            triangles = new[] { 0, 2, 1, 1, 2, 3 },
            bounds = new Bounds(Vector3.zero, Vector3.one * 1.0f),
        };

        static Mesh Guardar(Mesh m, string nombre)
        {
            string ruta = Carpeta + nombre + ".asset";
            var previa = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (!previa) { AssetDatabase.CreateAsset(m, ruta); return m; }
            // Limpia explícitamente la malla previa para evitar desajustes de búfer cuando cambia el número de vértices.
            previa.Clear();
            previa.name = m.name;
            previa.vertices = m.vertices;
            previa.normals = m.normals;
            if (m.uv != null && m.uv.Length == m.vertexCount) previa.uv = m.uv;
            var reposo = new List<Vector3>();
            m.GetUVs(1, reposo);
            if (reposo.Count == m.vertexCount) previa.SetUVs(1, reposo);
            previa.triangles = m.triangles;
            if (m.boneWeights != null && m.boneWeights.Length == m.vertexCount) previa.boneWeights = m.boneWeights;
            if (m.bindposes != null && m.bindposes.Length > 0) previa.bindposes = m.bindposes;
            previa.bounds = m.bounds;
            EditorUtility.SetDirty(previa);
            UnityEngine.Object.DestroyImmediate(m);
            return previa;
        }

        static Material Material(string nombre, string shader)
        {
            string ruta = Carpeta + nombre + ".mat";
            Shader s = Shader.Find(shader);
            if (!s) throw new InvalidOperationException("Falta el shader " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, ruta); }
            m.shader = s;
            return m;
        }
    }
}
