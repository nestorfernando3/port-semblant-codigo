using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mundo2
{
    /// <summary>
    /// Mueve suavemente la pluma y el fardo suspendido de la grúa portuaria en el horizonte de los Almacenes.
    /// Respeta <see cref="OpcionesDelJuego.ReducirMovimiento"/> deteniéndose en una silueta clara de trabajo.
    /// </summary>
    public sealed class GruaLejanaAlmacenes : MonoBehaviour
    {
        [SerializeField] Transform plumaGiratoria;
        [SerializeField] float amplitudGiro = 18f;
        [SerializeField] float velocidadGiro = 0.22f;
        [SerializeField] float amplitudBalanceo = 1.6f;
        [SerializeField] float faseInicial = 0.4f;

        Quaternion rotBase;
        bool baseGuardada;
        bool congeladoReducido;
        float reloj;

        public float GiroActualGrados { get; private set; }

        public void Preparar(Transform pluma, float amplitud = 18f, float velocidad = 0.22f, float fase = 0.4f)
        {
            plumaGiratoria = pluma;
            amplitudGiro = amplitud;
            velocidadGiro = velocidad;
            faseInicial = fase;
            baseGuardada = false;
            congeladoReducido = false;
            GuardarBase();
        }

        void Awake() => GuardarBase();

        void OnEnable()
        {
            GuardarBase();
            congeladoReducido = false;
            Aplicar(faseInicial);
        }

        void Update()
        {
            if (!plumaGiratoria) return;
            GuardarBase();
            if (OpcionesDelJuego.ReducirMovimiento)
            {
                if (!congeladoReducido)
                {
                    congeladoReducido = true;
                    Aplicar(faseInicial);
                }
                return;
            }
            congeladoReducido = false;
            reloj += Mathf.Min(Time.deltaTime, 0.1f);
            Aplicar(faseInicial + reloj * velocidadGiro);
        }

        void Aplicar(float fase)
        {
            if (!plumaGiratoria) return;
            float giro = Mathf.Sin(fase) * amplitudGiro;
            float balanceo = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Cos(fase * 1.6f) * amplitudBalanceo;
            GiroActualGrados = giro;
            plumaGiratoria.localRotation = rotBase * Quaternion.Euler(0f, giro, balanceo);
        }

        void GuardarBase()
        {
            if (baseGuardada || !plumaGiratoria) return;
            rotBase = plumaGiratoria.localRotation;
            baseGuardada = true;
            if (Application.isPlaying)
                OrigenEstable.Fijar(plumaGiratoria.gameObject);
        }
    }
}
