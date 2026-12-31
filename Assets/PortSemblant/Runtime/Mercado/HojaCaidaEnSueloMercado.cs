using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Hace caer una hoja equivocada descolgada por quien vende hasta descansar plana sobre el suelo,
    /// a escala real de papel (sin flotar de pie en primer plano), sin modificar <see cref="DibujoSueltoMercado"/>.
    /// Se desactiva sola en cuanto la hoja vuelve a recogerse, colgarse o trasladarse fuera del sitio de caída.
    /// </summary>
    [DefaultExecutionOrder(35)]
    public sealed class HojaCaidaEnSueloMercado : MonoBehaviour
    {
        const float DuracionCaida = 0.46f;
        const float AlturaSuelo = 0.036f;

        static readonly Vector2 EscalaSueloNormal = new(0.52f, 0.38f);
        static readonly Vector2 EscalaSueloAmbigua = new(0.58f, 0.34f);

        DibujoSueltoMercado dibujo;
        Transform papelTransform;

        bool activa;
        bool pausado;
        float tiempoCaida;
        Vector3 origenCaida;
        Vector3 destinoSuelo;
        float yawSuelo;
        float semillaGiro;

        public bool Activa => activa;
        public bool EnSuelo => activa && tiempoCaida >= DuracionCaida;
        public bool Pausado { get => pausado; set => pausado = value; }
        public float AlturaActual => transform.position.y;
        public Vector3 EscalaAplicada => papelTransform ? papelTransform.localScale : Vector3.zero;

        void Awake()
        {
            dibujo = GetComponent<DibujoSueltoMercado>();
            BuscarPapel();
            enabled = false;
        }

        void BuscarPapel()
        {
            if (papelTransform) return;
            MeshRenderer mr = GetComponentInChildren<MeshRenderer>(true);
            if (mr) papelTransform = mr.transform;
        }

        public void IniciarCaida(Vector3 desdeLetrero, Vector3 hastaSuelo, float yawGrados)
        {
            if (!dibujo) dibujo = GetComponent<DibujoSueltoMercado>();
            BuscarPapel();

            origenCaida = desdeLetrero;
            destinoSuelo = new Vector3(hastaSuelo.x, AlturaSuelo, hastaSuelo.z);
            yawSuelo = yawGrados;
            semillaGiro = Mathf.Abs(hastaSuelo.x * 7.3f + hastaSuelo.z * 3.1f);
            tiempoCaida = OpcionesDelJuego.ReducirMovimiento ? DuracionCaida : 0f;
            activa = true;
            enabled = true;

            AplicarTransform(tiempoCaida / DuracionCaida);
        }

        public void Detener()
        {
            activa = false;
            enabled = false;
            RestaurarPapelLocal();
        }

        void OnDisable() => RestaurarPapelLocal();

        void RestaurarPapelLocal()
        {
            if (!papelTransform) return;
            papelTransform.localPosition = Vector3.zero;
            papelTransform.localRotation = Quaternion.identity;
        }

        void Update() => ActualizarCaida(avanzarTiempo: true);

        void ActualizarCaida(bool avanzarTiempo)
        {
            if (!activa) return;
            if (!dibujo || dibujo.Estado != EstadoDibujoMercado.Suelto || dibujo.Planeando)
            {
                Detener();
                return;
            }

            // Si alguien movió la hoja externamente (p. ej. prueba o rescate de recinto), cede el control.
            Vector2 posActualXZ = new(transform.position.x, transform.position.z);
            Vector2 destXZ = new(destinoSuelo.x, destinoSuelo.z);
            if (Vector2.Distance(posActualXZ, destXZ) > 0.55f)
            {
                Detener();
                return;
            }

            if (avanzarTiempo && !pausado && tiempoCaida < DuracionCaida)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f);
                tiempoCaida = OpcionesDelJuego.ReducirMovimiento
                    ? DuracionCaida
                    : Mathf.Min(DuracionCaida, tiempoCaida + dt);
            }

            AplicarTransform(Mathf.Clamp01(tiempoCaida / DuracionCaida));
        }

        void AplicarTransform(float u)
        {
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            // La raíz descansa ya en el punto final de suelo (2,44 m de PosicionFrente, fuera de AlcanceColgar),
            // mientras la hoja hija planea suavemente desde el letrero hasta posarse plana sobre los adoquines.
            Quaternion rotSuelo = Quaternion.Euler(90f, yawSuelo, 0f);
            transform.SetPositionAndRotation(destinoSuelo, rotSuelo);

            if (!papelTransform) return;

            Vector2 esc = dibujo && dibujo.EsFormaSiluetaAmbigua ? EscalaSueloAmbigua : EscalaSueloNormal;
            papelTransform.localScale = new Vector3(esc.x, esc.y, 1f);

            if (u >= 0.999f || reducir)
            {
                papelTransform.localPosition = Vector3.zero;
                papelTransform.localRotation = Quaternion.identity;
                return;
            }

            float easeX = 1f - (1f - u) * (1f - u);
            float easeY = u * u;
            float x = Mathf.Lerp(origenCaida.x, destinoSuelo.x, easeX);
            float z = Mathf.Lerp(origenCaida.z, destinoSuelo.z, easeX);
            float y = Mathf.Lerp(origenCaida.y, AlturaSuelo, easeY);
            float vaiven = Mathf.Sin(u * Mathf.PI * 2.2f + semillaGiro) * 0.14f * (1f - u);
            Vector3 posMundoVisual = new(x + vaiven, y, z);

            float pitch = Mathf.Lerp(22f, 90f, easeX);
            float roll = Mathf.Sin(u * Mathf.PI * 2.5f + semillaGiro) * 18f * (1f - u);
            Quaternion rotMundoVisual = Quaternion.Euler(pitch, yawSuelo, roll);

            papelTransform.localPosition = transform.InverseTransformPoint(posMundoVisual);
            papelTransform.localRotation = Quaternion.Inverse(rotSuelo) * rotMundoVisual;
        }
    }
}
