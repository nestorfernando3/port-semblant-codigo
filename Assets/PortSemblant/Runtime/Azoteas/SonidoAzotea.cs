using System;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;

namespace PortSemblant.Azoteas
{
    /// <summary>
    /// Emite los sonidos suaves propios de la acción cotidiana de una azotea,
    /// respetando el canal de ambiente/voces de <see cref="MezcladorDeVolumen"/> y descargando clips al salir.
    /// </summary>
    public sealed class SonidoAzotea : MonoBehaviour
    {
        [SerializeField] AudioClip[] clips = Array.Empty<AudioClip>();
        [SerializeField, Range(0f, 1f)] float volumenBase = 0.42f;
        [SerializeField] float esperaMinima = 2.0f;
        [SerializeField] float esperaMaxima = 4.4f;
        [SerializeField] float distanciaMinima = 2.2f;
        [SerializeField] float distanciaMaxima = 14.0f;
        [SerializeField] int semilla = 580;

        AudioSource fuente;
        System.Random azar;
        float cuentaAtras;
        int ultimoIndice = -1;
        float presencia = 1f;

        public AudioClip[] Clips => clips;

        public void ConfigurarEnEditor(AudioClip[] nuevosClips, int nuevaSemilla, float volumen = 0.42f)
        {
            clips = nuevosClips ?? Array.Empty<AudioClip>();
            semilla = nuevaSemilla;
            volumenBase = Mathf.Clamp01(volumen);
        }

        public void FijarPresencia(float valor)
        {
            presencia = Mathf.Clamp01(valor);
            ActualizarVolumen();
        }

        void Awake()
        {
            fuente = GetComponent<AudioSource>();
            if (!fuente) fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = false;
            fuente.spatialBlend = 1f;
            fuente.rolloffMode = AudioRolloffMode.Logarithmic;
            fuente.minDistance = distanciaMinima;
            fuente.maxDistance = distanciaMaxima;
            fuente.dopplerLevel = 0f;
            azar = new System.Random(semilla);
            cuentaAtras = 0.6f;
        }

        void OnEnable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes += ActualizarVolumen;
            MemoriaSonido.RetenerTodos(clips);
            ActualizarVolumen();
        }

        void OnDisable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes -= ActualizarVolumen;
            if (fuente) fuente.Stop();
            MemoriaSonido.LiberarTodos(clips);
            MemoriaSonido.DescargarTodosSiSinUso(clips);
        }

        void Update()
        {
            if (clips == null || clips.Length == 0 || !fuente) return;
            cuentaAtras -= Mathf.Min(Time.deltaTime, 0.1f);
            if (cuentaAtras > 0f) return;

            int idx = ElegirClip();
            AudioClip clip = clips[idx];
            if (clip)
            {
                fuente.clip = clip;
                fuente.pitch = 0.95f + (float)azar.NextDouble() * 0.10f;
                fuente.volume = volumenBase * presencia * MezcladorDeVolumen.Ambiente;
                fuente.Play();
            }

            float espera = esperaMinima + (float)azar.NextDouble() * Mathf.Max(0.2f, esperaMaxima - esperaMinima);
            cuentaAtras = espera + (clip ? clip.length * 0.7f : 0f);
        }

        int ElegirClip()
        {
            if (clips.Length <= 1) return 0;
            int idx = azar.Next(clips.Length);
            if (idx == ultimoIndice) idx = (idx + 1) % clips.Length;
            ultimoIndice = idx;
            return idx;
        }

        void ActualizarVolumen()
        {
            if (fuente && fuente.isPlaying)
                fuente.volume = volumenBase * presencia * MezcladorDeVolumen.Ambiente;
        }
    }
}
