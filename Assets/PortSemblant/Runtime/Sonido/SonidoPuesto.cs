using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Coordina en un puesto el simulacro, el trazo de tinta y agua y la entrada del sonido vivo
    /// enganchándose al estado público de ZonaDeColor a lo largo de la mancha (9 s) y el secado (5 s).
    /// </summary>
    public sealed class SonidoPuesto : MonoBehaviour
    {
        [Serializable]
        public struct EnlaceZona
        {
            public ZonaDeColor Zona;
            public SonidoVivoPuesto Vivo;
        }

        [SerializeField] SonidoSimulacro simulacro;
        [SerializeField] AudioSource fuenteTrazo;
        [SerializeField] AudioClip clipRuptura;
        [SerializeField] AudioClip clipTrazo;
        [SerializeField] EnlaceZona[] enlaces = Array.Empty<EnlaceZona>();
        [SerializeField, Range(0f, 1f)] float volumenRuptura = 0.52f;
        [SerializeField, Range(0f, 1f)] float volumenTrazo = 0.54f;

        ZonaDeColor zonaActual;
        SignoEnEscena signoEnEscena;
        bool enCambioDeVariante;
        bool enRelecturaDiferida;
        bool estadoIdleSincronizado;
        float ultimoTiempoSincronizado = -1f;
        float ultimaEscalaVoces = -1f;
        bool trazoDetenido = true;
        float ultimoVolTrazo = -1f;

        public SonidoSimulacro Simulacro => simulacro;
        public EnlaceZona[] Enlaces => enlaces;
        public bool EnRelecturaDiferida => enRelecturaDiferida;

        /// <summary>
        /// Marca una relectura con inicio de color diferido para no restaurar el simulacro mientras
        /// se retira la zona anterior y la nueva aún no arranca.
        /// </summary>
        public void PrepararRelecturaDiferida()
        {
            enRelecturaDiferida = true;
            estadoIdleSincronizado = false;
            ultimoTiempoSincronizado = -1f;
            if (simulacro) simulacro.Detener();
        }

        public void Preparar(
            SonidoSimulacro sim,
            AudioSource trazoFuente,
            AudioClip ruptura,
            AudioClip trazo,
            params EnlaceZona[] pares)
        {
            Suscribir(false);
            simulacro = sim;
            fuenteTrazo = trazoFuente;
            clipRuptura = ruptura;
            clipTrazo = trazo;
            enlaces = pares ?? Array.Empty<EnlaceZona>();
            estadoIdleSincronizado = false;
            ultimoTiempoSincronizado = -1f;
            trazoDetenido = false;
            ultimoVolTrazo = -1f;
            ConfigurarFuenteTrazo();
            Suscribir(true);
            Sincronizar();
        }

        void Awake()
        {
            signoEnEscena = GetComponentInParent<SignoEnEscena>();
            ConfigurarFuenteTrazo();
        }

        void OnEnable()
        {
            if (!signoEnEscena) signoEnEscena = GetComponentInParent<SignoEnEscena>();
            estadoIdleSincronizado = false;
            ultimoTiempoSincronizado = -1f;
            ultimoVolTrazo = -1f;
            ConfigurarFuenteTrazo();
            Suscribir(true);
            Sincronizar();
        }

        void OnDisable()
        {
            Suscribir(false);
            if (fuenteTrazo && fuenteTrazo.isPlaying) fuenteTrazo.Stop();
            trazoDetenido = true;
            ultimoVolTrazo = 0f;
            zonaActual = null;
            enCambioDeVariante = false;
            enRelecturaDiferida = false;
            estadoIdleSincronizado = false;
            ultimoTiempoSincronizado = -1f;
        }

        void Update() => Sincronizar();

        /// <summary>Refleja de inmediato el estado público de las zonas enlazadas. Público para pruebas.</summary>
        public void Sincronizar()
        {
            ZonaDeColor activa = BuscarZonaActiva();
            if (activa == null && zonaActual == null && !enRelecturaDiferida && estadoIdleSincronizado)
                return;

            if (activa != zonaActual)
            {
                estadoIdleSincronizado = false;
                ultimoTiempoSincronizado = -1f;
                ZonaDeColor previa = zonaActual;
                bool eraOtraActiva = previa != null && activa != null;
                zonaActual = activa;
                if (zonaActual)
                {
                    bool veniaDeRelectura = eraOtraActiva || enRelecturaDiferida || (simulacro && simulacro.EstaApagado);
                    enRelecturaDiferida = false;
                    enCambioDeVariante = veniaDeRelectura;
                    if (enCambioDeVariante)
                    {
                        if (simulacro) simulacro.Detener();
                        IniciarTrazoSinRuptura(zonaActual);
                    }
                    else
                    {
                        IniciarRuptura(zonaActual);
                    }
                }
                else
                {
                    enCambioDeVariante = false;
                    if (enRelecturaDiferida || EsRelecturaDiferida(previa))
                    {
                        enRelecturaDiferida = true;
                        MantenerSilencioEnRelectura();
                    }
                    else
                    {
                        VolverASimulacro();
                    }
                }
            }

            if (!zonaActual)
            {
                if (enRelecturaDiferida && signoEnEscena && !signoEnEscena.EstaRehecho)
                {
                    enRelecturaDiferida = false;
                    VolverASimulacro();
                    estadoIdleSincronizado = true;
                    return;
                }
                ApagarVivos(null);
                if (!enRelecturaDiferida) estadoIdleSincronizado = true;
                return;
            }

            float t = zonaActual.Tiempo;
            float escalaVoces = MezcladorDeVolumen.Voces;
            if (Mathf.Approximately(t, ultimoTiempoSincronizado)
                && Mathf.Approximately(escalaVoces, ultimaEscalaVoces)
                && trazoDetenido
                && (!simulacro || simulacro.EstaApagado))
            {
                return;
            }

            ultimoTiempoSincronizado = t;
            ultimaEscalaVoces = escalaVoces;

            float dur = Mathf.Max(0.1f, zonaActual.Duracion);
            float sec = Mathf.Max(0.1f, zonaActual.Secado);

            if (simulacro)
            {
                if (enCambioDeVariante)
                {
                    if (!simulacro.EstaApagado || simulacro.VolumenActual > 0f) simulacro.Detener();
                }
                else if (!simulacro.EstaApagado)
                {
                    simulacro.AplicarRuptura(t, dur, sec);
                }
            }
            ActualizarTrazo(t, dur, escalaVoces);

            float presencia = CalcularPresenciaViva(t, dur, sec);
            for (int i = 0; i < enlaces.Length; i++)
            {
                if (!enlaces[i].Vivo) continue;
                enlaces[i].Vivo.Presencia = enlaces[i].Zona == zonaActual ? presencia : 0f;
            }
        }

        void AlComenzarZona(ZonaDeColor z)
        {
            if (zonaActual == z) return;
            estadoIdleSincronizado = false;
            ultimoTiempoSincronizado = -1f;
            bool eraOtraActiva = zonaActual != null;
            zonaActual = z;
            enCambioDeVariante = eraOtraActiva || enRelecturaDiferida || (simulacro && simulacro.EstaApagado);
            enRelecturaDiferida = false;
            if (enCambioDeVariante)
            {
                if (simulacro) simulacro.Detener();
                IniciarTrazoSinRuptura(z);
            }
            else
            {
                IniciarRuptura(z);
            }
            Sincronizar();
        }

        void AlRetirarZona(ZonaDeColor z)
        {
            if (zonaActual != z) return;
            estadoIdleSincronizado = false;
            ultimoTiempoSincronizado = -1f;
            if (EsRelecturaDiferida(z)) enRelecturaDiferida = true;
            Sincronizar();
        }

        void AlRetirarSigno(SignoEnEscena _)
        {
            bool estabaDiferida = enRelecturaDiferida;
            enRelecturaDiferida = false;
            estadoIdleSincronizado = false;
            ultimoTiempoSincronizado = -1f;
            Sincronizar();
            if (estabaDiferida && !zonaActual)
                VolverASimulacro();
        }

        bool EsRelecturaDiferida(ZonaDeColor zonaRetirada)
        {
            if (!signoEnEscena) signoEnEscena = GetComponentInParent<SignoEnEscena>();
            if (!signoEnEscena || !signoEnEscena.EstaRehecho) return false;
            if (signoEnEscena.EnRelecturaDiferida) return true;
            return signoEnEscena.ZonaActiva != null && signoEnEscena.ZonaActiva != zonaRetirada;
        }

        void MantenerSilencioEnRelectura()
        {
            if (fuenteTrazo && fuenteTrazo.isPlaying) fuenteTrazo.Stop();
            trazoDetenido = true;
            ultimoVolTrazo = 0f;
            ApagarVivos(null);
            if (simulacro && (!simulacro.EstaApagado || simulacro.VolumenActual > 0f))
                simulacro.Detener();
        }

        void IniciarTrazoSinRuptura(ZonaDeColor z)
        {
            if (fuenteTrazo && Application.isPlaying && isActiveAndEnabled && clipTrazo && z.Tiempo < z.Duracion)
            {
                MemoriaSonido.AsegurarCargado(clipTrazo);
                fuenteTrazo.clip = clipTrazo;
                fuenteTrazo.time = Mathf.Clamp(z.Tiempo, 0f, Mathf.Max(0f, clipTrazo.length - 0.02f));
                float v = volumenTrazo * MezcladorDeVolumen.Voces;
                fuenteTrazo.volume = v;
                ultimoVolTrazo = v;
                trazoDetenido = false;
                fuenteTrazo.Play();
            }
        }

        void IniciarRuptura(ZonaDeColor z)
        {
            if (fuenteTrazo && Application.isPlaying && isActiveAndEnabled)
            {
                if (clipRuptura && z.Tiempo < 0.5f)
                {
                    MemoriaSonido.AsegurarCargado(clipRuptura);
                    fuenteTrazo.PlayOneShot(clipRuptura, volumenRuptura * MezcladorDeVolumen.Voces);
                }

                if (clipTrazo && z.Tiempo < z.Duracion)
                {
                    MemoriaSonido.AsegurarCargado(clipTrazo);
                    fuenteTrazo.clip = clipTrazo;
                    fuenteTrazo.time = Mathf.Clamp(z.Tiempo, 0f, Mathf.Max(0f, clipTrazo.length - 0.02f));
                    float v = volumenTrazo * MezcladorDeVolumen.Voces;
                    fuenteTrazo.volume = v;
                    ultimoVolTrazo = v;
                    trazoDetenido = false;
                    fuenteTrazo.Play();
                }
            }
        }

        void VolverASimulacro()
        {
            if (fuenteTrazo && fuenteTrazo.isPlaying) fuenteTrazo.Stop();
            trazoDetenido = true;
            ultimoVolTrazo = 0f;
            ApagarVivos(null);
            if (simulacro) simulacro.Restaurar();
        }

        void ActualizarTrazo(float t, float dur, float escalaVoces)
        {
            if (!fuenteTrazo) { trazoDetenido = true; return; }
            float fin = dur + 0.6f;
            if (t >= fin)
            {
                if (!trazoDetenido)
                {
                    fuenteTrazo.volume = 0f;
                    if (fuenteTrazo.isPlaying) fuenteTrazo.Stop();
                    ultimoVolTrazo = 0f;
                    trazoDetenido = true;
                }
                return;
            }
            float salida = t > dur - 0.8f ? 1f - Mathf.SmoothStep(0f, 1f, (t - (dur - 0.8f)) / 1.4f) : 1f;
            float vol = volumenTrazo * salida * escalaVoces;
            if (Mathf.Abs(vol - ultimoVolTrazo) > 0.0001f)
            {
                fuenteTrazo.volume = vol;
                ultimoVolTrazo = vol;
            }
        }

        void ApagarVivos(ZonaDeColor excepto)
        {
            for (int i = 0; i < enlaces.Length; i++)
                if (enlaces[i].Vivo && enlaces[i].Zona != excepto)
                    enlaces[i].Vivo.Presencia = 0f;
        }

        ZonaDeColor BuscarZonaActiva()
        {
            if (zonaActual && zonaActual.Activa) return zonaActual;
            for (int i = 0; i < enlaces.Length; i++)
                if (enlaces[i].Zona && enlaces[i].Zona.Activa)
                    return enlaces[i].Zona;
            return null;
        }

        void Suscribir(bool activar)
        {
            if (!signoEnEscena) signoEnEscena = GetComponentInParent<SignoEnEscena>();
            if (signoEnEscena)
            {
                signoEnEscena.AlRetirarRehecho -= AlRetirarSigno;
                if (activar) signoEnEscena.AlRetirarRehecho += AlRetirarSigno;
            }
            if (enlaces == null) return;
            for (int i = 0; i < enlaces.Length; i++)
            {
                ZonaDeColor z = enlaces[i].Zona;
                if (!z) continue;
                z.AlComenzar -= AlComenzarZona;
                z.AlRetirar -= AlRetirarZona;
                if (activar)
                {
                    z.AlComenzar += AlComenzarZona;
                    z.AlRetirar += AlRetirarZona;
                }
            }
        }

        void ConfigurarFuenteTrazo()
        {
            if (!fuenteTrazo) return;
            fuenteTrazo.playOnAwake = false;
            fuenteTrazo.loop = false;
            fuenteTrazo.dopplerLevel = 0f;
            fuenteTrazo.spatialBlend = 0.85f;
            fuenteTrazo.minDistance = 2.2f;
            fuenteTrazo.maxDistance = 14f;
        }

        public static float CalcularPresenciaViva(float t, float duracionMancha, float secado)
        {
            const float inicio = 1.5f;
            if (t <= inicio) return 0f;
            if (t < duracionMancha)
                return 0.72f * Mathf.SmoothStep(0f, 1f, (t - inicio) / Mathf.Max(0.1f, duracionMancha - inicio));
            if (t < duracionMancha + secado)
                return Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0f, 1f, (t - duracionMancha) / Mathf.Max(0.1f, secado)));
            return 1f;
        }
    }
}
