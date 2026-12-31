using System;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mundo2
{
    /// <summary>
    /// Motas de polvo de café flotando dentro de haces de luz pintados de media mañana.
    /// Sin luces dinámicas ni asignaciones por fotograma; se congela en composición fija con ReducirMovimiento.
    /// </summary>
    public sealed class PolvoLuzAlmacenes : MonoBehaviour
    {
        [Serializable]
        public struct MotaPolvo
        {
            public Transform transform;
            public Vector3 baseLocal;
            public float fase;
            public float amplitud;
            public float velocidad;
        }

        [SerializeField] MotaPolvo[] motas = Array.Empty<MotaPolvo>();

        float reloj;
        bool congeladoReducido;

        public int CantidadMotas => motas != null ? motas.Length : 0;

        public void Preparar(MotaPolvo[] lista)
        {
            motas = lista ?? Array.Empty<MotaPolvo>();
            congeladoReducido = false;
        }

        void Update()
        {
            if (motas == null || motas.Length == 0) return;
            if (OpcionesDelJuego.ReducirMovimiento)
            {
                if (!congeladoReducido)
                {
                    congeladoReducido = true;
                    Aplicar(0f);
                }
                return;
            }
            congeladoReducido = false;
            reloj += Mathf.Min(Time.deltaTime, 0.1f);
            Aplicar(reloj);
        }

        void Aplicar(float t)
        {
            for (int i = 0; i < motas.Length; i++)
            {
                MotaPolvo m = motas[i];
                if (!m.transform) continue;
                float a = t * m.velocidad + m.fase;
                Vector3 desp = t <= 0f
                    ? Vector3.zero
                    : new Vector3(
                        Mathf.Sin(a) * m.amplitud,
                        Mathf.Cos(a * 0.72f) * m.amplitud * 0.65f,
                        Mathf.Sin(a * 0.58f + 1.3f) * m.amplitud * 0.8f);
                m.transform.localPosition = m.baseLocal + desp;
            }
        }
    }
}
