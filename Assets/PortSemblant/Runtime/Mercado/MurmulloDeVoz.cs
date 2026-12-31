using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Murmullo vocal suave y espacial generado por código (sílabas sin palabras, distinto por voz).
    /// Va conectado al canal de voces (<see cref="MezcladorDeVolumen.Voces"/>).
    /// </summary>
    public sealed class MurmulloDeVoz : MonoBehaviour
    {
        const int Frecuencia = 22050;
        const float DuracionClip = 2.6f;
        const float VolumenBase = 0.14f;

        static readonly Dictionary<int, AudioClip> CacheClips = new();
        static bool ganchoSalidaRegistrado;

        static void AsegurarGanchoSalida()
        {
            if (ganchoSalidaRegistrado) return;
            ganchoSalidaRegistrado = true;
            Application.quitting += LiberarCacheEstatica;
        }

        public static void LiberarCacheEstatica()
        {
            foreach (AudioClip clip in CacheClips.Values)
            {
                if (!clip) continue;
                if (Application.isPlaying) Destroy(clip);
                else DestroyImmediate(clip);
            }
            CacheClips.Clear();
        }

        AudioSource fuente;
        int semillaVoz;
        float nivelActual;
        bool hablando;

        public int SemillaVoz => semillaVoz;
        public bool Hablando => hablando;
        public AudioSource Fuente => fuente;

        public void Configurar(int semilla)
        {
            semillaVoz = semilla == 0 ? 13 : semilla;
            fuente = GetComponent<AudioSource>();
            if (!fuente) fuente = gameObject.AddComponent<AudioSource>();
            fuente.clip = ObtenerOCrearClip(semillaVoz);
            fuente.loop = true;
            fuente.playOnAwake = false;
            fuente.spatialBlend = 1.0f;
            fuente.rolloffMode = AudioRolloffMode.Linear;
            fuente.minDistance = 1.6f;
            fuente.maxDistance = 9.5f;
            fuente.dopplerLevel = 0f;
            fuente.volume = 0f;
            if (!hablando && nivelActual <= 0.001f)
                enabled = false;
        }

        void OnEnable() => MezcladorDeVolumen.AlCambiarVolumenes += AplicarVolumen;
        void OnDisable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes -= AplicarVolumen;
            if (fuente && fuente.isPlaying) fuente.Stop();
            nivelActual = 0f;
        }

        public void FijarHablando(bool activo)
        {
            hablando = activo;
            if (!fuente) return;
            if (hablando)
            {
                if (!enabled) enabled = true;
                if (!fuente.isPlaying && fuente.clip)
                {
                    fuente.time = (Mathf.Abs(semillaVoz * 73) % 100) * 0.01f * Mathf.Max(0.1f, fuente.clip.length - 0.1f);
                    fuente.Play();
                }
            }
        }

        void Update()
        {
            if (!fuente)
            {
                enabled = false;
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            float obj = hablando ? 1f : 0f;
            nivelActual = Mathf.MoveTowards(nivelActual, obj, dt * (hablando ? 5.5f : 4.2f));
            AplicarVolumen();
            if (!hablando && nivelActual <= 0.001f)
            {
                if (fuente.isPlaying) fuente.Stop();
                enabled = false;
            }
        }

        void AplicarVolumen()
        {
            if (!fuente) return;
            fuente.volume = Mathf.Clamp01(nivelActual * VolumenBase * MezcladorDeVolumen.Voces);
        }

        public static AudioClip ObtenerOCrearClip(int semilla)
        {
            if (CacheClips.TryGetValue(semilla, out AudioClip existente) && existente)
                return existente;

            AsegurarGanchoSalida();
            float[] muestras = SintetizarMurmullo(semilla);
            var clip = AudioClip.Create("Murmullo_" + semilla, muestras.Length, 1, Frecuencia, false);
            clip.SetData(muestras, 0);
            clip.hideFlags = HideFlags.HideAndDontSave;
            CacheClips[semilla] = clip;
            return clip;
        }

        /// <summary>Sintetiza una secuencia de sílabas suaves formánticas (sin palabras) única por semilla.</summary>
        public static float[] SintetizarMurmullo(int semilla)
        {
            int n = Mathf.RoundToInt(Frecuencia * DuracionClip);
            var buf = new float[n];
            var rng = new System.Random(semilla * 977 + 31);

            // Cada voz tiene tesitura (grave a aguda), timbre formántico y cadencia silábica propia.
            float f0Base = 118f + (float)rng.NextDouble() * 145f; // 118..263 Hz
            float f1Base = 420f + (float)rng.NextDouble() * 240f;
            float f2Base = 1150f + (float)rng.NextDouble() * 680f;
            float tasaSilaba = 3.2f + (float)rng.NextDouble() * 1.9f;

            // Genera 7..10 sílabas suaves separadas por micro-pausas.
            int pos = 0;
            float faseF0 = 0f;
            float faseF1 = 0f;
            float faseF2 = 0f;
            float lp = 0f;

            while (pos < n)
            {
                float durSil = Mathf.Clamp((1f / tasaSilaba) * (0.65f + (float)rng.NextDouble() * 0.65f), 0.11f, 0.30f);
                float pausa = 0.04f + (float)rng.NextDouble() * 0.13f;
                int lenSil = Mathf.Min(n - pos, Mathf.RoundToInt(durSil * Frecuencia));
                int lenPausa = Mathf.Min(n - (pos + lenSil), Mathf.RoundToInt(pausa * Frecuencia));

                float f0Inicio = f0Base * (0.88f + (float)rng.NextDouble() * 0.24f);
                float f0Fin = f0Inicio * (0.90f + (float)rng.NextDouble() * 0.18f);
                float f1 = f1Base * (0.80f + (float)rng.NextDouble() * 0.45f);
                float f2 = f2Base * (0.78f + (float)rng.NextDouble() * 0.45f);
                float ampSil = 0.55f + (float)rng.NextDouble() * 0.45f;

                for (int i = 0; i < lenSil; i++)
                {
                    float u = lenSil > 1 ? (float)i / (lenSil - 1) : 0f;
                    float env = Mathf.Sin(u * Mathf.PI);
                    env = env * env * ampSil;

                    float f0 = Mathf.Lerp(f0Inicio, f0Fin, u);
                    faseF0 += 2f * Mathf.PI * f0 / Frecuencia;
                    faseF1 += 2f * Mathf.PI * f1 / Frecuencia;
                    faseF2 += 2f * Mathf.PI * f2 / Frecuencia;

                    // Pulso glotal cálido modulado por dos formantes vocales suaves + aliento tenue.
                    float glotal = 0.58f * Mathf.Sin(faseF0) + 0.28f * Mathf.Sin(faseF0 * 2f) + 0.14f * Mathf.Sin(faseF0 * 3f);
                    float vocal = glotal * (0.62f + 0.26f * Mathf.Sin(faseF1) + 0.12f * Mathf.Sin(faseF2));
                    float aliento = ((float)rng.NextDouble() * 2f - 1f) * 0.045f;
                    float muestra = (vocal + aliento) * env;

                    // Filtro paso-bajo de un polo (~1,1 kHz) para sonar íntimo y nunca estridente.
                    lp += 0.24f * (muestra - lp);
                    buf[pos + i] = lp;
                }
                pos += lenSil + lenPausa;
            }

            // Fundido de 60 ms en los extremos para bucle completamente sin clics.
            int fade = Mathf.Min(n / 8, Mathf.RoundToInt(Frecuencia * 0.06f));
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                buf[i] *= k;
                buf[n - 1 - i] *= k;
            }
            return buf;
        }
    }
}
