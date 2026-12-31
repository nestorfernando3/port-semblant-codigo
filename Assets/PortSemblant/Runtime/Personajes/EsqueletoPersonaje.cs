using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Enlaza los huesos estándar exportados por Blender y aplica rotaciones en espacio de la raíz
    /// conservando la pose de reposo exacta de cada cuerpo.
    /// </summary>
    public sealed class EsqueletoPersonaje
    {
        struct Hueso
        {
            public Transform Transform;
            public Quaternion ReposoLocal;
            public Quaternion ReposoEnRaiz;
            public Quaternion PreDelta;
            public Vector3 PosicionReposoLocal;
            public bool Presente;
        }

        static readonly List<Transform> bufferTransforms = new(32);
        static readonly List<Vector3> bufferVertices = new(2048);
        static readonly List<BoneWeight> bufferPesos = new(2048);
        static readonly List<Matrix4x4> bufferBindposes = new(32);

        readonly Transform raiz;
        readonly Dictionary<string, Hueso> huesos = new(26);

        Hueso cadera, columna, pecho, cuello, cabeza;
        Hueso hombroD, brazoD, antebrazoD, manoD;
        Hueso hombroI, brazoI, antebrazoI, manoI;
        Hueso musloD, piernaD, pieD;
        Hueso musloI, piernaI, pieI;
        Hueso pelo, faldilla, objetoD, objetoI;
        Transform apoyoMascara;

        public Transform Cabeza => cabeza.Transform;
        public Transform Pecho => pecho.Transform;
        public Transform ManoD => manoD.Transform;
        public Transform ManoI => manoI.Transform;
        public Transform BrazoD => brazoD.Transform;
        public Transform AntebrazoD => antebrazoD.Transform;
        public Transform BrazoI => brazoI.Transform;
        public Transform AntebrazoI => antebrazoI.Transform;
        public Transform HombroD => hombroD.Transform;
        public Transform HombroI => hombroI.Transform;
        public Transform Cadera => cadera.Transform;
        public Transform ObjetoD => objetoD.Transform;
        public Transform ObjetoI => objetoI.Transform;
        public Transform ApoyoMascara => apoyoMascara;
        public int CantidadHuesos => huesos.Count;

        static string Normalizar(string nombre) =>
            nombre.IndexOf('_') >= 0 ? nombre.Replace('_', '.') : nombre;

        public EsqueletoPersonaje(Transform raizPersonaje)
        {
            raiz = raizPersonaje;
            Quaternion invRaiz = Quaternion.Inverse(raiz.rotation);
            bufferTransforms.Clear();
            raiz.GetComponentsInChildren(true, bufferTransforms);
            for (int i = 0; i < bufferTransforms.Count; i++)
            {
                Transform t = bufferTransforms[i];
                if (t == raiz) continue;
                // Unity sustituye '.' por '_' al importar FBX desde Blender; normalizamos para aceptar ambos.
                string clave = Normalizar(t.name);
                if (!huesos.ContainsKey(clave))
                {
                    Quaternion reposoLocal = t.localRotation;
                    Quaternion reposoEnRaiz = invRaiz * t.rotation;
                    var h = new Hueso
                    {
                        Transform = t,
                        ReposoLocal = reposoLocal,
                        ReposoEnRaiz = reposoEnRaiz,
                        PreDelta = reposoLocal * Quaternion.Inverse(reposoEnRaiz),
                        PosicionReposoLocal = t.localPosition,
                        Presente = true,
                    };
                    huesos[clave] = h;
                    AsignarHuesoDirecto(clave, in h);
                }
            }
            bufferTransforms.Clear();
        }

        void AsignarHuesoDirecto(string clave, in Hueso h)
        {
            switch (clave)
            {
                case "Cadera": cadera = h; break;
                case "Columna": columna = h; break;
                case "Pecho": pecho = h; break;
                case "Cuello": cuello = h; break;
                case "Cabeza": cabeza = h; break;
                case "Hombro.D": hombroD = h; break;
                case "Brazo.D": brazoD = h; break;
                case "Antebrazo.D": antebrazoD = h; break;
                case "Mano.D": manoD = h; break;
                case "Hombro.I": hombroI = h; break;
                case "Brazo.I": brazoI = h; break;
                case "Antebrazo.I": antebrazoI = h; break;
                case "Mano.I": manoI = h; break;
                case "Muslo.D": musloD = h; break;
                case "Pierna.D": piernaD = h; break;
                case "Pie.D": pieD = h; break;
                case "Muslo.I": musloI = h; break;
                case "Pierna.I": piernaI = h; break;
                case "Pie.I": pieI = h; break;
                case "Pelo": pelo = h; break;
                case "Faldilla": faldilla = h; break;
                case "Objeto.D": objetoD = h; break;
                case "Objeto.I": objetoI = h; break;
                case "ApoyoMascara": apoyoMascara = h.Transform; break;
            }
        }

        public Transform ObtenerTransform(string nombre) =>
            huesos.TryGetValue(Normalizar(nombre), out Hueso h) ? h.Transform : null;

        public void Aplicar(in PoseArticulada pose, Vector3 miradaPecho, Vector3 miradaCabeza, float gravedadObjetoD = 0f, float gravedadObjetoI = 0f)
        {
            if (cadera.Presente && cadera.Transform)
            {
                // Convierte el desplazamiento deseado en espacio de la raíz al padre de Cadera.
                Vector3 destino;
                if (pose.DesplazamientoCadera.sqrMagnitude <= 1e-12f)
                {
                    destino = cadera.PosicionReposoLocal;
                }
                else
                {
                    Vector3 dMundo = raiz.TransformDirection(pose.DesplazamientoCadera);
                    Transform padre = cadera.Transform.parent;
                    Vector3 dPadre = padre ? padre.InverseTransformDirection(dMundo) : dMundo;
                    destino = cadera.PosicionReposoLocal + dPadre;
                }
                // Se compara con la posición real: los gestos suman peso a la cadera después de esta pose.
                if ((destino - cadera.Transform.localPosition).sqrMagnitude > 1e-12f)
                    cadera.Transform.localPosition = destino;
            }

            Rotar(in cadera, pose.Cadera);
            Rotar(in columna, pose.Columna);
            Rotar(in pecho, pose.Pecho + miradaPecho);
            Rotar(in cuello, pose.Cuello + miradaCabeza * 0.35f);
            Rotar(in cabeza, pose.Cabeza + miradaCabeza * 0.65f);

            Rotar(in hombroD, pose.HombroD);
            Rotar(in brazoD, pose.BrazoD);
            Rotar(in antebrazoD, pose.AntebrazoD);
            Rotar(in manoD, pose.ManoD);

            Rotar(in hombroI, pose.HombroI);
            Rotar(in brazoI, pose.BrazoI);
            Rotar(in antebrazoI, pose.AntebrazoI);
            Rotar(in manoI, pose.ManoI);

            Rotar(in musloD, pose.MusloD);
            Rotar(in piernaD, pose.PiernaD);
            Rotar(in pieD, pose.PieD);

            Rotar(in musloI, pose.MusloI);
            Rotar(in piernaI, pose.PiernaI);
            Rotar(in pieI, pose.PieI);

            Rotar(in pelo, pose.Pelo);
            Rotar(in faldilla, pose.Faldilla);

            AplicarObjeto(in objetoD, pose.ObjetoD, gravedadObjetoD);
            AplicarObjeto(in objetoI, pose.ObjetoI, gravedadObjetoI);
        }

        static void Rotar(in Hueso h, Vector3 eulerEnRaiz)
        {
            if (!h.Presente || !h.Transform) return;
            if (eulerEnRaiz.x == 0f && eulerEnRaiz.y == 0f && eulerEnRaiz.z == 0f)
            {
                h.Transform.localRotation = h.ReposoLocal;
                return;
            }
            Quaternion delta = Quaternion.Euler(eulerEnRaiz);
            h.Transform.localRotation = h.PreDelta * delta * h.ReposoEnRaiz;
        }

        void AplicarObjeto(in Hueso h, Vector3 eulerEnRaiz, float fuerzaGravedad)
        {
            if (!h.Presente || !h.Transform) return;
            bool esCero = eulerEnRaiz.x == 0f && eulerEnRaiz.y == 0f && eulerEnRaiz.z == 0f;
            Quaternion delta = esCero ? Quaternion.identity : Quaternion.Euler(eulerEnRaiz);
            h.Transform.localRotation = esCero ? h.ReposoLocal : (h.PreDelta * delta * h.ReposoEnRaiz);
            if (fuerzaGravedad <= 0.001f) return;

            // Mantiene baldes, tenazas con hielo o bolsas colgando con la vertical real del mundo.
            Quaternion verticalEnMundo = raiz.rotation * delta * h.ReposoEnRaiz;
            h.Transform.rotation = Quaternion.Slerp(h.Transform.rotation, verticalEnMundo, Mathf.Clamp01(fuerzaGravedad));
        }

        internal static Vector3 CalcularOffsetExtremoHueso(Component origen, Transform hueso)
        {
            if (!origen || !hueso) return Vector3.zero;
            SkinnedMeshRenderer smr = origen.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!smr || !smr.sharedMesh) return Vector3.zero;

            Transform[] bones = smr.bones;
            if (bones == null) return Vector3.zero;
            int idxBone = System.Array.IndexOf(bones, hueso);
            if (idxBone < 0) return Vector3.zero;

            Mesh mesh = smr.sharedMesh;
            if (!mesh.isReadable) return Vector3.zero;

            bufferVertices.Clear();
            bufferPesos.Clear();
            bufferBindposes.Clear();
            mesh.GetVertices(bufferVertices);
            mesh.GetBoneWeights(bufferPesos);
            mesh.GetBindposes(bufferBindposes);
            if (bufferPesos.Count != bufferVertices.Count || idxBone >= bufferBindposes.Count)
                return Vector3.zero;

            Matrix4x4 bp = bufferBindposes[idxBone];
            float mejorDistSq = 0f;
            Vector3 mejorLocal = Vector3.zero;
            for (int i = 0; i < bufferVertices.Count; i++)
            {
                BoneWeight bw = bufferPesos[i];
                bool pertenece = (bw.boneIndex0 == idxBone && bw.weight0 > 0.5f)
                                 || (bw.boneIndex1 == idxBone && bw.weight1 > 0.5f);
                if (!pertenece) continue;
                Vector3 localBone = bp.MultiplyPoint3x4(bufferVertices[i]);
                float d2 = localBone.sqrMagnitude;
                if (d2 > mejorDistSq)
                {
                    mejorDistSq = d2;
                    mejorLocal = localBone;
                }
            }
            return mejorDistSq > 1e-4f ? mejorLocal : Vector3.zero;
        }
    }

    /// <summary>
    /// Criba por fotograma si un habitante está fuera del encuadre de la cámara y lejos de la zona
    /// de sombra cercana, para ahorrar evaluación de poses y escritura de huesos sin cambiar la imagen.
    /// </summary>
    internal static class CribadorDePersonajes
    {
        const float RadioSiempreVivoSq = 18f * 18f;
        const float RadioMaximoSq = 95f * 95f;
        static readonly Vector3 TamanoCajaCriba = new(7f, 5f, 7f);

        static readonly Plane[] planos = new Plane[6];
        static Camera camCache;
        static Vector3 posCam;
        static int fotograma = -1;
        static bool valido;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar()
        {
            camCache = null;
            fotograma = -1;
            valido = false;
        }

        public static bool DebeAplicarEsqueleto(Vector3 posicionRaiz)
        {
            if (!Application.isPlaying || Time.captureFramerate > 0) return true;

            int frameActual = Time.frameCount;
            if (fotograma != frameActual)
            {
                fotograma = frameActual;
                if (!camCache || !camCache.isActiveAndEnabled)
                    camCache = Camera.main;
                valido = camCache && camCache.isActiveAndEnabled;
                if (valido)
                {
                    GeometryUtility.CalculateFrustumPlanes(camCache, planos);
                    posCam = camCache.transform.position;
                }
            }

            if (!valido) return true;

            Vector3 centro = new(posicionRaiz.x, posicionRaiz.y + 0.9f, posicionRaiz.z);
            float distSq = (centro - posCam).sqrMagnitude;
            if (distSq <= RadioSiempreVivoSq) return true;
            if (distSq > RadioMaximoSq) return false;
            return GeometryUtility.TestPlanesAABB(planos, new Bounds(centro, TamanoCajaCriba));
        }
    }
}
