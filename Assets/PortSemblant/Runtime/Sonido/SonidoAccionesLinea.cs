using System;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Reproduce los cuatro sonidos propios de las acciones que la línea aprende en los barrios 2 a 5
    /// (beber, enmarcar, invitar y soltar), respetando <see cref="MezcladorDeVolumen.Voces"/>,
    /// <see cref="OpcionesDelJuego.ReducirMovimiento"/> y <see cref="MemoriaSonido"/>.
    /// </summary>
    public sealed class SonidoAccionesLinea : MonoBehaviour
    {
        [Header("Clips opcionales (si faltan, carga desde BancoSonidoMecanicas)")]
        [SerializeField] AudioClip clipBeber;
        [SerializeField] AudioClip clipEnmarcar;
        [SerializeField] AudioClip clipInvitar;
        [SerializeField] AudioClip clipSoltar;

        [Header("Mezcla y espacialización")]
        [SerializeField, Range(0f, 1f)] float volumenBase = 0.72f;
        [SerializeField] bool espacial = true;
        [SerializeField] float distanciaMinima = 2f;
        [SerializeField] float distanciaMaxima = 14f;
        [SerializeField] float intervaloMinimo = 0.08f;

        AudioSource fuente;
        System.Random azar;
        float ultimoTiempo = float.NegativeInfinity;

        public AccionLineaSonido UltimaAccion { get; private set; }
        public AudioClip UltimoClip { get; private set; }
        public float UltimoVolumenEfectivo { get; private set; }
        public int TotalReproducciones { get; private set; }
        public AudioSource Fuente => fuente;
        public float VolumenBase { get => volumenBase; set => volumenBase = Mathf.Clamp01(value); }

        public event Action<AccionLineaSonido, AudioClip, float> AlReproducir;

        public static SonidoAccionesLinea AsegurarEn(GameObject objetivo)
        {
            if (!objetivo) return null;
            SonidoAccionesLinea existente = objetivo.GetComponent<SonidoAccionesLinea>();
            return existente ? existente : objetivo.AddComponent<SonidoAccionesLinea>();
        }

        public static bool ReproducirEn(Transform origen, AccionLineaSonido accion, float escala = 1f)
        {
            if (!origen) return false;
            SonidoAccionesLinea comp = AsegurarEn(origen.gameObject);
            return comp && comp.Reproducir(accion, escala);
        }

        public void Preparar(
            AudioClip beber,
            AudioClip enmarcar,
            AudioClip invitar,
            AudioClip soltar,
            float volumen = 0.72f)
        {
            clipBeber = beber;
            clipEnmarcar = enmarcar;
            clipInvitar = invitar;
            clipSoltar = soltar;
            volumenBase = Mathf.Clamp01(volumen);
            AsegurarFuente();
        }

        public void ReiniciarEstado()
        {
            ultimoTiempo = float.NegativeInfinity;
            UltimoClip = null;
            UltimoVolumenEfectivo = 0f;
            TotalReproducciones = 0;
        }

        public AudioClip ClipPara(AccionLineaSonido accion)
        {
            AudioClip explicito = accion switch
            {
                AccionLineaSonido.Beber => clipBeber,
                AccionLineaSonido.Enmarcar => clipEnmarcar,
                AccionLineaSonido.Invitar => clipInvitar,
                AccionLineaSonido.Soltar => clipSoltar,
                _ => null,
            };
            return explicito ? explicito : BancoSonidoMecanicas.Cargar(accion);
        }

        public bool ReproducirPorMundo(int ordenMundo, float escala = 1f)
        {
            return BancoSonidoMecanicas.AccionLineaParaMundo(ordenMundo, out AccionLineaSonido accion)
                && Reproducir(accion, escala);
        }

        /// <summary>
        /// Posiciona la fuente espacial en <paramref name="posicionMundo"/> y reproduce el sonido de la acción.
        /// </summary>
        public bool ReproducirEnPosicion(Vector3 posicionMundo, AccionLineaSonido accion, float escala = 1f)
        {
            AsegurarFuente();
            if (fuente) fuente.transform.position = posicionMundo;
            return Reproducir(accion, escala);
        }

        public bool Reproducir(AccionLineaSonido accion, float escala = 1f)
        {
            AudioClip clip = ClipPara(accion);
            if (!clip) return false;

            float ahora = Application.isPlaying ? Time.unscaledTime : float.PositiveInfinity;
            if (Application.isPlaying && ahora - ultimoTiempo < intervaloMinimo)
                return false;

            AsegurarFuente();
            ultimoTiempo = ahora;
            float vol = Mathf.Clamp01(volumenBase * Mathf.Clamp01(escala) * MezcladorDeVolumen.Voces);

            UltimaAccion = accion;
            UltimoClip = clip;
            UltimoVolumenEfectivo = vol;
            TotalReproducciones++;

            if (fuente)
            {
                fuente.pitch = OpcionesDelJuego.ReducirMovimiento
                    ? 1f
                    : 0.97f + (float)ObtenerAzar().NextDouble() * 0.06f;

                if (Application.isPlaying && isActiveAndEnabled && vol > 0.0005f)
                {
                    MemoriaSonido.AsegurarCargado(clip);
                    fuente.PlayOneShot(clip, vol);
                }
            }

            AlReproducir?.Invoke(accion, clip, vol);
            return true;
        }

        void Awake() => AsegurarFuente();

        System.Random ObtenerAzar() => azar ??= new System.Random(6501 ^ GetInstanceID());

        void AsegurarFuente()
        {
            if (fuente) return;
            Transform hijo = transform.Find("Sonido · Linea");
            GameObject go = hijo ? hijo.gameObject : new GameObject("Sonido · Linea");
            go.transform.SetParent(transform, false);
            fuente = go.GetComponent<AudioSource>();
            if (!fuente) fuente = go.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = false;
            fuente.dopplerLevel = 0f;
            fuente.spatialBlend = espacial ? 0.35f : 0f;
            fuente.minDistance = distanciaMinima;
            fuente.maxDistance = distanciaMaxima;
        }
    }
}
