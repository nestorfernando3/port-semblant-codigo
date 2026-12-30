using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Reproduce los cuatro sonidos impresos y mecánicos propios de la Silueta (barrios 2 a 5),
    /// respetando el canal <see cref="MezcladorDeVolumen.Simulacro"/>, notificando a
    /// <see cref="AvisoSimulacro"/> para activar <see cref="AvisoVisualSimulacro"/> cuando está
    /// encendido y garantizando silencio absoluto en Regreso (sin añadir ningún <see cref="SonidoSimulacro"/>).
    /// </summary>
    public sealed class SonidoSilueta : MonoBehaviour
    {
        static readonly List<SonidoSilueta> activos = new();

        public static IReadOnlyList<SonidoSilueta> Activos => activos;

        [Header("Clips opcionales (si faltan, carga desde BancoSonidoMecanicas)")]
        [SerializeField] AudioClip clipHuellasAlmacenes;
        [SerializeField] AudioClip clipRecortePasaje;
        [SerializeField] AudioClip clipFirmasCiudadAlta;
        [SerializeField] AudioClip clipEcoBarrioViejo;

        [Header("Mezcla, aviso visual y espacialización")]
        [SerializeField] AvisoSimulacro avisoSimulacro;
        [SerializeField, Range(0f, 1f)] float volumenBase = 0.62f;
        [SerializeField, Range(0f, 1f)] float intensidadAvisoVisual = 0.72f;
        [SerializeField] float duracionAvisoVisual = 0.65f;
        [SerializeField] bool espacial = true;
        [SerializeField] float distanciaMinima = 1.8f;
        [SerializeField] float distanciaMaxima = 14f;
        [SerializeField] float intervaloMinimo = 0.14f;

        AudioSource fuente;
        float ultimoTiempo = float.NegativeInfinity;

        public ModoSiluetaSonido UltimoModo { get; private set; }
        public AudioClip UltimoClip { get; private set; }
        public float UltimoVolumenEfectivo { get; private set; }
        public float UltimoPulsoVisual { get; private set; }
        public int TotalReproducciones { get; private set; }
        public AudioSource Fuente => fuente;
        public float VolumenBase { get => volumenBase; set => volumenBase = Mathf.Clamp01(value); }

        public event Action<ModoSiluetaSonido, AudioClip, float> AlReproducir;

        public static SonidoSilueta AsegurarEn(GameObject objetivo)
        {
            if (!objetivo) return null;
            SonidoSilueta existente = objetivo.GetComponent<SonidoSilueta>();
            return existente ? existente : objetivo.AddComponent<SonidoSilueta>();
        }

        public static bool ReproducirEn(Transform origen, ModoSiluetaSonido modo, float escala = 1f)
        {
            if (!origen) return false;
            SonidoSilueta comp = AsegurarEn(origen.gameObject);
            return comp && comp.Reproducir(modo, escala);
        }

        public void Preparar(
            AudioClip huellas,
            AudioClip recorte,
            AudioClip firmas,
            AudioClip eco,
            AvisoSimulacro aviso = null,
            float volumen = 0.62f)
        {
            clipHuellasAlmacenes = huellas;
            clipRecortePasaje = recorte;
            clipFirmasCiudadAlta = firmas;
            clipEcoBarrioViejo = eco;
            if (aviso) avisoSimulacro = aviso;
            volumenBase = Mathf.Clamp01(volumen);
            AsegurarFuente();
        }

        public void AsignarAviso(AvisoSimulacro aviso) => avisoSimulacro = aviso;

        public void ReiniciarEstado()
        {
            ultimoTiempo = float.NegativeInfinity;
            UltimoClip = null;
            UltimoVolumenEfectivo = 0f;
            UltimoPulsoVisual = 0f;
            TotalReproducciones = 0;
        }

        public AudioClip ClipPara(ModoSiluetaSonido modo)
        {
            AudioClip explicito = modo switch
            {
                ModoSiluetaSonido.HuellasAlmacenes => clipHuellasAlmacenes,
                ModoSiluetaSonido.RecortePasaje => clipRecortePasaje,
                ModoSiluetaSonido.FirmasCiudadAlta => clipFirmasCiudadAlta,
                ModoSiluetaSonido.EcoBarrioViejo => clipEcoBarrioViejo,
                _ => null,
            };
            return explicito ? explicito : BancoSonidoMecanicas.Cargar(modo);
        }

        /// <summary>
        /// Reproduce el sonido de la Silueta correspondiente al barrio (solo mundos 2 a 5).
        /// Devuelve <c>false</c> en Mercado (1) y Regreso (6).
        /// </summary>
        public bool ReproducirPorMundo(int ordenMundo, float escala = 1f)
        {
            if (ordenMundo < 2 || ordenMundo > 5) return false;
            return BancoSonidoMecanicas.ModoSiluetaParaMundo(ordenMundo, out ModoSiluetaSonido modo)
                && Reproducir(modo, escala);
        }

        /// <summary>
        /// Posiciona la fuente espacial en <paramref name="posicionMundo"/> y reproduce el sonido del modo.
        /// </summary>
        public bool ReproducirEnPosicion(Vector3 posicionMundo, ModoSiluetaSonido modo, float escala = 1f)
        {
            AsegurarFuente();
            if (fuente) fuente.transform.position = posicionMundo;
            return Reproducir(modo, escala);
        }

        public bool Reproducir(ModoSiluetaSonido modo, float escala = 1f)
        {
            // En Regreso nunca existe simulacro ni actividad sonora/visual de la Silueta.
            if (BancoSonidoMecanicas.EsEscenaRegresoActiva()) return false;

            AudioClip clip = ClipPara(modo);
            if (!clip) return false;

            float ahora = Application.isPlaying ? Time.unscaledTime : float.PositiveInfinity;
            if (Application.isPlaying && ahora - ultimoTiempo < intervaloMinimo)
                return false;

            AsegurarFuente();
            ultimoTiempo = ahora;

            float factor = Mathf.Clamp01(escala);
            float vol = Mathf.Clamp01(volumenBase * factor * MezcladorDeVolumen.Simulacro);
            float pulsoVisual = Mathf.Clamp01(intensidadAvisoVisual * factor);

            UltimoModo = modo;
            UltimoClip = clip;
            UltimoVolumenEfectivo = vol;
            UltimoPulsoVisual = pulsoVisual;
            TotalReproducciones++;

            if (fuente)
            {
                // Carácter impreso: altura exacta y plana, sin variación orgánica.
                fuente.pitch = 1f;
                if (Application.isPlaying && isActiveAndEnabled && vol > 0.0005f)
                {
                    MemoriaSonido.AsegurarCargado(clip);
                    fuente.PlayOneShot(clip, vol);
                }
            }

            // Avisa visualmente incluso con el canal Simulacro silenciado (accesibilidad sorda/muda).
            if (pulsoVisual > 0.001f)
            {
                AvisoSimulacro aviso = ResolverAviso();
                if (aviso) aviso.NotificarPulsoSilueta(pulsoVisual, duracionAvisoVisual);
            }

            AlReproducir?.Invoke(modo, clip, vol);
            return true;
        }

        void Awake() => AsegurarFuente();

        void OnEnable()
        {
            if (!activos.Contains(this)) activos.Add(this);
        }

        void OnDisable()
        {
            activos.Remove(this);
            if (fuente) fuente.Stop();
        }

        AvisoSimulacro ResolverAviso()
        {
            if (avisoSimulacro) return avisoSimulacro;
            avisoSimulacro = FindAnyObjectByType<AvisoSimulacro>();
            return avisoSimulacro;
        }

        void AsegurarFuente()
        {
            if (fuente) return;
            Transform hijo = transform.Find("Sonido · Silueta");
            GameObject go = hijo ? hijo.gameObject : new GameObject("Sonido · Silueta");
            go.transform.SetParent(transform, false);
            fuente = go.GetComponent<AudioSource>();
            if (!fuente) fuente = go.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = false;
            fuente.dopplerLevel = 0f;
            fuente.spatialBlend = espacial ? 0.85f : 0f;
            fuente.minDistance = distanciaMinima;
            fuente.maxDistance = distanciaMaxima;
        }
    }
}
