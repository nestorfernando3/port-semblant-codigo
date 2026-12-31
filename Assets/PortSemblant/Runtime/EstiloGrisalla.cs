using UnityEngine;

namespace PortSemblant
{
    /// <summary>Ajustes de la grisalla. Se aplican como parámetros globales, comunes a todos los shaders pintados.</summary>
    public sealed class EstiloGrisalla : ScriptableObject
    {
        public Texture2D pigmento;
        public Texture2D oleo;

        [Header("Bandas de sombra")]
        [Range(0f, 1f)] public float umbralSombra = 0.13f;
        [Range(0f, 1f)] public float umbralLuz = 0.55f;
        [Range(0.005f, 0.3f)] public float suavidad = 0.03f;
        [Range(0f, 1f)] public float irregularidad = 0.2f;
        [Range(0f, 1f)] public float tonoSombra = 0.4f;
        [Range(0f, 1f)] public float tonoMedio = 0.8f;
        [Range(0f, 0.6f)] public float charco = 0.15f;
        [Range(0f, 0.8f)] public float quiebreSombra = 0.2f;

        [Header("Pigmento")]
        [Range(0f, 1f)] public float mancha = 0.2f;
        [Range(0f, 1f)] public float trazo = 0.1f;
        [Range(0f, 1f)] public float grano = 0.15f;
        [Range(0f, 1f)] public float seco;
        public float escalaPincel = 0.22f;
        public float escalaGrano = 0.9f;
        [Range(0f, 0.4f)] public float variacionPorObjeto = 0.08f;

        [Header("Tinta")]
        public float grosor = 1.6f;
        public float desvio = 2f;
        public float desfase;
        [Range(0f, 1f)] public float rotura = 0.3f;
        [Range(0f, 1f)] public float opacidad = 0.95f;
        public float redibujos = 4f;

        [Header("Papel")]
        public Color papel = new(0.95f, 0.94f, 0.915f);
        public Color tinta = new(0.05f, 0.05f, 0.065f);
        [Range(0f, 1f)] public float niebla = 0.84f;

        static readonly int IdPigmento = Shader.PropertyToID("_PSPigmento");
        static readonly int IdOleo = Shader.PropertyToID("_PSOleo");
        static readonly int IdBandas = Shader.PropertyToID("_PSBandas");
        static readonly int IdTonos = Shader.PropertyToID("_PSTonos");
        static readonly int IdPincel = Shader.PropertyToID("_PSPincel");
        static readonly int IdEscala = Shader.PropertyToID("_PSEscala");
        static readonly int IdPapel = Shader.PropertyToID("_PSPapel");
        static readonly int IdTinta = Shader.PropertyToID("_PSTinta");
        static readonly int IdNiebla = Shader.PropertyToID("_PSNiebla");
        static readonly int IdNocheCielo = Shader.PropertyToID("_PSNocheCielo");
        static readonly int IdLinea = Shader.PropertyToID("_PSLinea");
        static readonly int IdLinea2 = Shader.PropertyToID("_PSLinea2");

        public void Aplicar()
        {
            Shader.SetGlobalTexture(IdPigmento, pigmento);
            if (oleo) Shader.SetGlobalTexture(IdOleo, oleo);
            Shader.SetGlobalVector(IdBandas, new Vector4(umbralSombra, umbralLuz, suavidad, irregularidad));
            Shader.SetGlobalVector(IdTonos, new Vector4(tonoSombra, tonoMedio, charco, quiebreSombra));
            Shader.SetGlobalVector(IdPincel, new Vector4(mancha, trazo, grano, seco));
            Shader.SetGlobalVector(IdEscala, new Vector4(escalaPincel, escalaGrano, 7f, variacionPorObjeto));
            Shader.SetGlobalVector(IdPapel, papel);   // en espacio perceptual, sin conversión
            Shader.SetGlobalVector(IdTinta, tinta);
            Shader.SetGlobalFloat(IdNiebla, niebla);
            Shader.SetGlobalFloat(IdNocheCielo, 0f);
            Shader.SetGlobalVector(IdLinea, new Vector4(grosor, desvio, rotura, opacidad));
            Shader.SetGlobalVector(IdLinea2, new Vector4(redibujos, desfase, 260f, 0f));
        }

        void OnValidate() { if (pigmento) Aplicar(); }
    }
}
