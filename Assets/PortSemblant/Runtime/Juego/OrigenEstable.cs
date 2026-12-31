using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// La grisalla saca el tono, el grano y la identidad de tinta de cada objeto de su posición.
    /// Lo que se mueve debe conservar la de partida; si no, cambia de tono en cada fotograma.
    /// </summary>
    public static class OrigenEstable
    {
        static readonly int IdOrigenFijo = Shader.PropertyToID("_OrigenFijo");
        static readonly MaterialPropertyBlock bloqueCompartido = new();
        static readonly List<Renderer> renderersBuffer = new(32);

        public static void Fijar(GameObject raiz)
        {
            if (!raiz) return;
            renderersBuffer.Clear();
            raiz.GetComponentsInChildren(true, renderersBuffer);
            for (int i = 0; i < renderersBuffer.Count; i++)
            {
                Renderer r = renderersBuffer[i];
                if (!r || !r.sharedMaterial || !r.sharedMaterial.HasProperty(IdOrigenFijo)) continue;
                if (r.HasPropertyBlock())
                {
                    r.GetPropertyBlock(bloqueCompartido);
                    if (bloqueCompartido.GetVector(IdOrigenFijo).w > 0.5f) continue;
                }
                else
                {
                    bloqueCompartido.Clear();
                }
                Vector3 p = r.transform.position;
                bloqueCompartido.SetVector(IdOrigenFijo, new Vector4(p.x, p.y, p.z, 1f));
                r.SetPropertyBlock(bloqueCompartido);
            }
            renderersBuffer.Clear();
        }

        public static bool EstaFijado(Renderer r)
        {
            if (!r || !r.HasPropertyBlock()) return false;
            r.GetPropertyBlock(bloqueCompartido);
            return bloqueCompartido.GetVector(IdOrigenFijo).w > 0.5f;
        }
    }
}
