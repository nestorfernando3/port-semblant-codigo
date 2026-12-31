using System;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Azoteas
{
    /// <summary>
    /// Refugio en azotea donde alguien conservó el color desde el principio.
    /// Detecta la llegada de la figura para activar el gesto pequeño de bienvenida, anima de forma sutil
    /// la pista visible desde la calle (tela o humo pintado) y coordina el sonido suave del oficio.
    /// Es completamente opcional: no altera ningún signo, zona de color global ni objetivo del barrio.
    /// </summary>
    public sealed class RefugioAzotea : MonoBehaviour
    {
        [SerializeField] string idAzotea = string.Empty;
        [SerializeField] string nombreEdificioSoporte = string.Empty;
        [SerializeField] CaminoDeTinta camino;
        [SerializeField] Transform llegadaAbajo;
        [SerializeField] Transform llegadaArriba;
        [SerializeField] ParejaAzotea pareja;
        [SerializeField] SonidoAzotea sonido;
        [SerializeField] Vector3 centroInteriorLocal;
        [SerializeField] Vector3 tamanoInteriorLocal = new(5f, 3.5f, 5f);
        [SerializeField] Transform[] telasPistaCalle = Array.Empty<Transform>();
        [SerializeField] Transform[] humosPistaCalle = Array.Empty<Transform>();
        [SerializeField] Vector3 origenHumoLocal;

        FiguraEterea figuraCache;
        Vector3[] posBaseTelas;
        Quaternion[] rotBaseTelas;
        float reloj;
        bool figuraArriba;

        public string IdAzotea => idAzotea;
        public string NombreEdificioSoporte => nombreEdificioSoporte;
        public CaminoDeTinta Camino => camino;
        public Transform LlegadaAbajo => llegadaAbajo;
        public Transform LlegadaArriba => llegadaArriba;
        public ParejaAzotea Pareja => pareja;
        public SonidoAzotea Sonido => sonido;
        public bool FiguraEnAzotea => figuraArriba;

        public void ConfigurarEnEditor(
            string id,
            string edificioSoporte,
            CaminoDeTinta caminoSubida,
            Transform abajo,
            Transform arriba,
            ParejaAzotea compPareja,
            SonidoAzotea compSonido,
            Vector3 centroInterior,
            Vector3 tamanoInterior,
            Transform[] telasPista = null,
            Transform[] humosPista = null,
            Vector3 origenHumo = default)
        {
            idAzotea = id ?? string.Empty;
            nombreEdificioSoporte = edificioSoporte ?? string.Empty;
            camino = caminoSubida;
            llegadaAbajo = abajo;
            llegadaArriba = arriba;
            pareja = compPareja;
            sonido = compSonido;
            centroInteriorLocal = centroInterior;
            tamanoInteriorLocal = tamanoInterior;
            telasPistaCalle = telasPista ?? Array.Empty<Transform>();
            humosPistaCalle = humosPista ?? Array.Empty<Transform>();
            origenHumoLocal = origenHumo;
        }

        bool pistasReducidasAplicadas;

        void Awake()
        {
            GuardarBaseTelas();
            ActualizarPistasCalle(0f, reducir: true);
            pistasReducidasAplicadas = true;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (!reducir) reloj += dt;

            ActualizarPresenciaFigura();
            if (reducir)
            {
                if (!pistasReducidasAplicadas)
                {
                    ActualizarPistasCalle(0f, true);
                    pistasReducidasAplicadas = true;
                }
            }
            else
            {
                pistasReducidasAplicadas = false;
                ActualizarPistasCalle(reloj, false);
            }
        }

        void GuardarBaseTelas()
        {
            if (telasPistaCalle == null) return;
            posBaseTelas = new Vector3[telasPistaCalle.Length];
            rotBaseTelas = new Quaternion[telasPistaCalle.Length];
            for (int i = 0; i < telasPistaCalle.Length; i++)
            {
                if (!telasPistaCalle[i]) continue;
                posBaseTelas[i] = telasPistaCalle[i].localPosition;
                rotBaseTelas[i] = telasPistaCalle[i].localRotation;
            }
        }

        void ActualizarPresenciaFigura()
        {
            if (!figuraCache)
                figuraCache = FindAnyObjectByType<FiguraEterea>();

            bool dentro = false;
            float presenciaSonido = 0.28f;
            if (figuraCache)
            {
                Vector3 loc = transform.InverseTransformPoint(figuraCache.transform.position) - centroInteriorLocal;
                Vector3 mitad = tamanoInteriorLocal * 0.5f;
                dentro = Mathf.Abs(loc.x) <= mitad.x
                      && Mathf.Abs(loc.y) <= mitad.y
                      && Mathf.Abs(loc.z) <= mitad.z;

                float dist = Vector3.Distance(figuraCache.transform.position, transform.TransformPoint(centroInteriorLocal));
                presenciaSonido = dentro ? 1f : Mathf.Lerp(0.18f, 0.55f, Mathf.InverseLerp(14f, 4.5f, dist));
            }

            figuraArriba = dentro;
            if (pareja) pareja.FijarLlegadaFigura(dentro, figuraCache ? figuraCache.transform : null);
            if (sonido) sonido.FijarPresencia(presenciaSonido);
        }

        void ActualizarPistasCalle(float t, bool reducir)
        {
            if (telasPistaCalle != null && rotBaseTelas != null)
            {
                for (int i = 0; i < telasPistaCalle.Length; i++)
                {
                    Transform tr = telasPistaCalle[i];
                    if (!tr) continue;
                    float ang = reducir ? 0f : Mathf.Sin(t * 1.45f + i * 1.7f) * 7.5f;
                    tr.localRotation = rotBaseTelas[i] * Quaternion.Euler(ang * 0.45f, 0f, ang);
                }
            }

            if (humosPistaCalle != null && humosPistaCalle.Length > 0)
            {
                int n = humosPistaCalle.Length;
                for (int i = 0; i < n; i++)
                {
                    Transform h = humosPistaCalle[i];
                    if (!h) continue;
                    // Briznas delgadas y sinuosas de vapor subiendo por encima de los rostros sin tapar la cuchara.
                    float fase = reducir ? (0.12f + (float)i / n * 0.82f) : Mathf.Repeat(t * 0.22f + (float)i / n, 1f);
                    float altura = fase * 1.75f;
                    float derivaX = Mathf.Sin(fase * 4.8f + i * 1.4f) * 0.18f * fase;
                    float derivaZ = Mathf.Cos(fase * 3.9f + i * 1.9f) * 0.14f * fase;
                    h.localPosition = origenHumoLocal + new Vector3(derivaX, altura, derivaZ);
                    h.localRotation = Quaternion.Euler(0f, i * 85f + (reducir ? 0f : t * 22f), 0f);
                    float esc = Mathf.Lerp(0.55f, 1.05f, Mathf.Sin(fase * Mathf.PI));
                    h.localScale = new Vector3(esc, Mathf.Lerp(0.75f, 1.25f, fase), esc);
                }
            }
        }
    }
}
