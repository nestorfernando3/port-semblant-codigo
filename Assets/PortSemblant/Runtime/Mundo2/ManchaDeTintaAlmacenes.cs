using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mundo2
{
    public enum TipoTintaAlmacenes
    {
        Ninguna = 0,
        Pintura = 1,
        Melaza = 2,
        Sal = 3,
        TierraRoja = 4,
        Cafe = 5,
        Escarcha = 6,
    }

    /// <summary>
    /// Mancha o huella de tinta en los Almacenes. Puede mojar el hilo y responder durante unos segundos
    /// cuando el hilo está teñido con la misma tinta. Las manchas verdaderas y las falsas (de Le Catalogue)
    /// responden exactamente igual: quien juega decide cuál seguir.
    /// </summary>
    public sealed class ManchaDeTintaAlmacenes : MonoBehaviour
    {
        static readonly List<ManchaDeTintaAlmacenes> activas = new();
        static readonly int IdTinteDirecto = Shader.PropertyToID("_TinteDirecto");
        static readonly int IdResalteTinta = Shader.PropertyToID("_ResalteTinta");

        [SerializeField] TipoTintaAlmacenes tipoTinta = TipoTintaAlmacenes.Cafe;
        [SerializeField] bool esFalsa;
        [SerializeField] bool permiteMojar = true;
        [SerializeField] bool soloVisibleAlResponder;
        [SerializeField] Color colorTinta = new(0.36f, 0.21f, 0.11f, 1f);
        [SerializeField] Transform puntoMojar;
        [SerializeField] GameObject visualOculto;
        [SerializeField] Transform aroRespuesta;
        [SerializeField] Renderer[] renderersTinte;

        MaterialPropertyBlock bloque;
        float intensidadActual;
        Vector3 escalaBaseAro = Vector3.one;
        bool escalaAroGuardada;

        public static IReadOnlyList<ManchaDeTintaAlmacenes> Activas => activas;

        public TipoTintaAlmacenes TipoTinta => tipoTinta;
        public bool EsFalsa => esFalsa;
        public bool PermiteMojar => permiteMojar && (!soloVisibleAlResponder || intensidadActual > 0.05f);
        public bool SoloVisibleAlResponder => soloVisibleAlResponder;
        public Color ColorTinta => colorTinta;
        public float IntensidadRespuesta => intensidadActual;
        public bool EstaRespondiendo => intensidadActual > 0.05f;
        public Vector3 PuntoMojarMundo => puntoMojar ? puntoMojar.position : transform.position + Vector3.up * 0.05f;

        public static Color ColorPorDefecto(TipoTintaAlmacenes tipo) => tipo switch
        {
            TipoTintaAlmacenes.Pintura => new Color(0.76f, 0.30f, 0.20f, 1f),
            TipoTintaAlmacenes.Melaza => new Color(0.46f, 0.20f, 0.10f, 1f),
            TipoTintaAlmacenes.Sal => new Color(0.34f, 0.66f, 0.72f, 1f),
            TipoTintaAlmacenes.TierraRoja => new Color(0.78f, 0.26f, 0.16f, 1f),
            TipoTintaAlmacenes.Cafe => new Color(0.62f, 0.30f, 0.12f, 1f),
            TipoTintaAlmacenes.Escarcha => new Color(0.28f, 0.58f, 0.80f, 1f),
            _ => new Color(0.18f, 0.18f, 0.20f, 1f),
        };

        public void Preparar(
            TipoTintaAlmacenes tipo,
            bool falsa,
            bool puedeMojar = true,
            bool ocultarEnReposo = false,
            Transform punto = null,
            GameObject visual = null,
            Transform aro = null,
            Color? colorPersonalizado = null)
        {
            tipoTinta = tipo;
            esFalsa = falsa;
            permiteMojar = puedeMojar;
            soloVisibleAlResponder = ocultarEnReposo;
            colorTinta = colorPersonalizado ?? ColorPorDefecto(tipo);
            puntoMojar = punto ? punto : transform;
            visualOculto = visual;
            aroRespuesta = aro;
            RecogerRenderers();
            AplicarEstadoInicial();
        }

        void Awake()
        {
            RecogerRenderers();
            GuardarEscalaAro();
            AplicarEstadoInicial();
        }

        void OnEnable()
        {
            if (!activas.Contains(this)) activas.Add(this);
            RecogerRenderers();
            GuardarEscalaAro();
            AplicarEstadoInicial();
        }

        void OnDisable()
        {
            activas.Remove(this);
            FijarRespuesta(0f, colorTinta, 0f);
        }

        bool renderersRecogidos;
        bool tieneRespuestaAplicada;
        float ultIntensidadAplicada = -1f;
        Color ultColorAplicado;
        float ultPulsoAplicado = -1f;

        /// <summary>
        /// Aplica exactamente la misma respuesta visual a cualquier mancha de la tinta activa,
        /// sea verdadera o falsa, para que quien juega decida qué rastro seguir.
        /// </summary>
        public void FijarRespuesta(float intensidad, Color color, float pulso)
        {
            float nuevaInt = Mathf.Clamp01(intensidad);
            if (tieneRespuestaAplicada &&
                Mathf.Abs(nuevaInt - ultIntensidadAplicada) < 0.001f &&
                Mathf.Abs(pulso - ultPulsoAplicado) < 0.001f &&
                color == ultColorAplicado)
                return;

            tieneRespuestaAplicada = true;
            ultIntensidadAplicada = nuevaInt;
            ultColorAplicado = color;
            ultPulsoAplicado = pulso;

            intensidadActual = nuevaInt;
            bool activa = intensidadActual > 0.04f;

            if (soloVisibleAlResponder && visualOculto && visualOculto.activeSelf != activa)
                visualOculto.SetActive(activa);

            if (aroRespuesta)
            {
                GuardarEscalaAro();
                if (aroRespuesta.gameObject.activeSelf != activa)
                    aroRespuesta.gameObject.SetActive(activa);
                if (activa)
                {
                    float esc = Mathf.Lerp(0.86f, 1.12f, intensidadActual) * (1f + pulso * 0.06f);
                    aroRespuesta.localScale = new Vector3(escalaBaseAro.x * esc, escalaBaseAro.y, escalaBaseAro.z * esc);
                }
            }

            if (!renderersRecogidos && (renderersTinte == null || renderersTinte.Length == 0))
                RecogerRenderers();
            if (renderersTinte == null || renderersTinte.Length == 0) return;

            bloque ??= new MaterialPropertyBlock();
            Vector4 tinte = activa
                ? new Vector4(color.r, color.g, color.b, intensidadActual * 0.88f)
                : Vector4.zero;
            float resalte = activa ? intensidadActual * 0.92f : 0f;

            for (int i = 0; i < renderersTinte.Length; i++)
            {
                Renderer r = renderersTinte[i];
                if (!r) continue;
                r.GetPropertyBlock(bloque);
                bloque.SetVector(IdTinteDirecto, tinte);
                bloque.SetFloat(IdResalteTinta, resalte);
                r.SetPropertyBlock(bloque);
            }
        }

        void AplicarEstadoInicial()
        {
            tieneRespuestaAplicada = false;
            intensidadActual = 0f;
            if (soloVisibleAlResponder && visualOculto && visualOculto.activeSelf)
                visualOculto.SetActive(false);
            if (aroRespuesta && aroRespuesta.gameObject.activeSelf)
                aroRespuesta.gameObject.SetActive(false);
            FijarRespuesta(0f, colorTinta, 0f);
        }

        void GuardarEscalaAro()
        {
            if (escalaAroGuardada || !aroRespuesta) return;
            escalaBaseAro = aroRespuesta.localScale;
            escalaAroGuardada = true;
        }

        void RecogerRenderers()
        {
            renderersRecogidos = true;
            if (renderersTinte != null && renderersTinte.Length > 0) return;
            var lista = new List<Renderer>();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r || !r.sharedMaterial) continue;
                if (r.sharedMaterial.HasProperty(IdTinteDirecto))
                    lista.Add(r);
            }
            renderersTinte = lista.ToArray();
        }
    }
}
