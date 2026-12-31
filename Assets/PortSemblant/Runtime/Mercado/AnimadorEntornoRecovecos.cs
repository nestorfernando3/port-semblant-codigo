using System;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Movimiento continuo y liviano en todos los recovecos del Mercado (un solo Update sin reservas en bucle):
    /// telas y papeles al viento, humo de chimenea y olla, lámparas colgantes, gato en muro, pájaros posados,
    /// boyas y objetos sobre el agua y cabezas de girasol que se mecen. Todo se detiene con Reducir movimiento.
    /// </summary>
    public sealed class AnimadorEntornoRecovecos : MonoBehaviour
    {
        [SerializeField] Transform[] telasAlViento = Array.Empty<Transform>();
        [SerializeField] Transform[] bocanadasHumo = Array.Empty<Transform>();
        [SerializeField] Vector3 origenHumoLocal = Vector3.zero;
        [SerializeField] Transform[] bocanadasOlla = Array.Empty<Transform>();
        [SerializeField] Vector3 origenOllaLocal = Vector3.zero;
        [SerializeField] Transform[] lamparasColgantes = Array.Empty<Transform>();
        [SerializeField] Transform[] gatos = Array.Empty<Transform>();
        [SerializeField] Transform[] pajaros = Array.Empty<Transform>();
        [SerializeField] Transform[] flotantesAgua = Array.Empty<Transform>();
        [SerializeField] Transform[] girasoles = Array.Empty<Transform>();

        Quaternion[] rotBaseTelas;
        Quaternion[] rotBaseLamparas;
        Vector3[] posBaseGatos;
        Quaternion[] rotBaseGatos;
        Vector3[] posBasePajaros;
        Quaternion[] rotBasePajaros;
        Vector3[] posBaseFlotantes;
        Quaternion[] rotBaseFlotantes;
        Quaternion[] rotBaseGirasoles;
        Camera camCache;
        static readonly Vector3 CentroMercadoRef = new(0f, 1.5f, 22f);
        const float DistanciaDormirRecovecosCuad = 52f * 52f;

        public int TotalElementosAnimados =>
            (telasAlViento?.Length ?? 0) +
            (bocanadasHumo?.Length ?? 0) +
            (bocanadasOlla?.Length ?? 0) +
            (lamparasColgantes?.Length ?? 0) +
            (gatos?.Length ?? 0) +
            (pajaros?.Length ?? 0) +
            (flotantesAgua?.Length ?? 0) +
            (girasoles?.Length ?? 0);

        public void ConfigurarEnEditor(
            Transform[] telas,
            Transform[] humosChimenea,
            Vector3 origenChimenea,
            Transform[] humosOlla = null,
            Vector3 origenOlla = default,
            Transform[] lamparas = null,
            Transform[] gatosArr = null,
            Transform[] pajarosArr = null,
            Transform[] flotantes = null,
            Transform[] girasolesArr = null)
        {
            telasAlViento = telas ?? Array.Empty<Transform>();
            bocanadasHumo = humosChimenea ?? Array.Empty<Transform>();
            origenHumoLocal = origenChimenea;
            bocanadasOlla = humosOlla ?? Array.Empty<Transform>();
            origenOllaLocal = origenOlla;
            lamparasColgantes = lamparas ?? Array.Empty<Transform>();
            gatos = gatosArr ?? Array.Empty<Transform>();
            pajaros = pajarosArr ?? Array.Empty<Transform>();
            flotantesAgua = flotantes ?? Array.Empty<Transform>();
            girasoles = girasolesArr ?? Array.Empty<Transform>();
        }

        void Awake()
        {
            rotBaseTelas = GuardarRots(telasAlViento);
            rotBaseLamparas = GuardarRots(lamparasColgantes);
            posBaseGatos = GuardarPos(gatos);
            rotBaseGatos = GuardarRots(gatos);
            posBasePajaros = GuardarPos(pajaros);
            rotBasePajaros = GuardarRots(pajaros);
            posBaseFlotantes = GuardarPos(flotantesAgua);
            rotBaseFlotantes = GuardarRots(flotantesAgua);
            rotBaseGirasoles = GuardarRots(girasoles);
        }

        void Update()
        {
            if (OpcionesDelJuego.ReducirMovimiento || Time.timeScale <= 0.001f) return;
            if (!camCache || !camCache.isActiveAndEnabled) camCache = Camera.main;
            if (camCache && (camCache.transform.position - CentroMercadoRef).sqrMagnitude > DistanciaDormirRecovecosCuad)
                return;
            float t = Time.time;

            for (int i = 0; i < telasAlViento.Length; i++)
            {
                Transform tela = telasAlViento[i];
                if (!tela) continue;
                float osc = Mathf.Sin(t * (1.45f + (i % 4) * 0.28f) + i * 1.37f) * 9.5f;
                float giro = Mathf.Cos(t * (1.15f + (i % 3) * 0.22f) + i * 2.1f) * 4.5f;
                tela.localRotation = rotBaseTelas[i] * Quaternion.Euler(osc, giro, osc * 0.35f);
            }

            AnimarColumnaHumo(bocanadasHumo, origenHumoLocal, t, velocidad: 0.24f, altura: 3.3f, radioMin: 0.36f, radioMax: 0.56f, derivaX: 0.30f);
            AnimarColumnaHumo(bocanadasOlla, origenOllaLocal, t + 1.7f, velocidad: 0.34f, altura: 1.95f, radioMin: 0.16f, radioMax: 0.32f, derivaX: 0.16f);

            for (int i = 0; i < lamparasColgantes.Length; i++)
            {
                Transform lamp = lamparasColgantes[i];
                if (!lamp) continue;
                float pendX = Mathf.Sin(t * (1.10f + i * 0.19f) + i * 2.3f) * 6.5f;
                float pendZ = Mathf.Cos(t * (0.85f + i * 0.13f) + i * 1.1f) * 4.2f;
                lamp.localRotation = rotBaseLamparas[i] * Quaternion.Euler(pendX, 0f, pendZ);
            }

            for (int i = 0; i < gatos.Length; i++)
            {
                Transform gato = gatos[i];
                if (!gato) continue;
                float resp = Mathf.Sin(t * 2.1f + i) * 0.012f;
                float mirada = Mathf.Sin(t * 0.75f + i * 1.8f) * 14f;
                float coleo = Mathf.Sin(t * 3.2f + i) * 3.5f;
                gato.localPosition = posBaseGatos[i] + new Vector3(0f, resp, 0f);
                gato.localRotation = rotBaseGatos[i] * Quaternion.Euler(coleo * 0.35f, mirada, coleo);
            }

            for (int i = 0; i < pajaros.Length; i++)
            {
                Transform paj = pajaros[i];
                if (!paj) continue;
                float ciclo = Mathf.Sin(t * (1.25f + i * 0.21f) + i * 2.4f);
                float cabeceo = Mathf.Sin(t * (3.6f + i * 0.3f) + i) * (ciclo > 0.35f ? 10f : 2.5f);
                float giroY = Mathf.Sin(t * (0.65f + i * 0.15f) + i * 1.5f) * 26f;
                float salto = Mathf.Max(0f, Mathf.Sin(t * 2.8f + i * 3.1f) - 0.86f) * 0.38f;
                paj.localPosition = posBasePajaros[i] + new Vector3(0f, salto, 0f);
                paj.localRotation = rotBasePajaros[i] * Quaternion.Euler(cabeceo, giroY, 0f);
            }

            for (int i = 0; i < flotantesAgua.Length; i++)
            {
                Transform fl = flotantesAgua[i];
                if (!fl) continue;
                float ola = Mathf.Sin(t * (1.30f + i * 0.23f) + i * 1.9f);
                float bal = Mathf.Cos(t * (1.05f + i * 0.17f) + i * 2.6f);
                fl.localPosition = posBaseFlotantes[i] + new Vector3(0f, ola * 0.09f, bal * 0.04f);
                fl.localRotation = rotBaseFlotantes[i] * Quaternion.Euler(ola * 5.5f, bal * 4.0f, bal * 7.5f);
            }

            for (int i = 0; i < girasoles.Length; i++)
            {
                Transform gir = girasoles[i];
                if (!gir) continue;
                float brisa = Mathf.Sin(t * (0.95f + (i % 3) * 0.22f) + i * 1.5f) * 7.5f;
                float seguimiento = Mathf.Sin(t * 0.38f + i * 2.1f) * 14f;
                gir.localRotation = rotBaseGirasoles[i] * Quaternion.Euler(brisa * 0.5f, seguimiento, brisa);
            }
        }

        static void AnimarColumnaHumo(
            Transform[] piezas, Vector3 origen, float t,
            float velocidad, float altura, float radioMin, float radioMax, float derivaX)
        {
            if (piezas == null || piezas.Length == 0) return;
            for (int i = 0; i < piezas.Length; i++)
            {
                Transform h = piezas[i];
                if (!h) continue;
                float u = Mathf.Repeat(t * velocidad + i / (float)piezas.Length, 1f);
                Vector3 p = origen;
                p.x += Mathf.Sin(u * 5.2f + i) * derivaX;
                p.y += u * altura;
                p.z += Mathf.Cos(u * 4.1f + i) * (derivaX * 0.65f);
                h.localPosition = p;
                float esc = Mathf.Sin(u * Mathf.PI) * Mathf.Lerp(radioMin, radioMax, u);
                h.localScale = Vector3.one * Mathf.Max(0.04f, esc);
            }
        }

        static Quaternion[] GuardarRots(Transform[] arr)
        {
            if (arr == null) return Array.Empty<Quaternion>();
            var r = new Quaternion[arr.Length];
            for (int i = 0; i < arr.Length; i++)
                if (arr[i]) r[i] = arr[i].localRotation;
            return r;
        }

        static Vector3[] GuardarPos(Transform[] arr)
        {
            if (arr == null) return Array.Empty<Vector3>();
            var p = new Vector3[arr.Length];
            for (int i = 0; i < arr.Length; i++)
                if (arr[i]) p[i] = arr[i].localPosition;
            return p;
        }
    }
}
