using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Hace notar el objeto del oficio a la vez que quien vende lo señala (tiembla, suena en 3D y se aclara
    /// en valor de papel de grisalla con contorno de tinta, sin luces nuevas ni color) y aporta respaldo ligero
    /// al celebrar cuando <see cref="OficioDePuesto"/> aún no está montado en escena.
    /// </summary>
    public sealed class PulsoOficioMercado : MonoBehaviour
    {
        static readonly int IdValor = Shader.PropertyToID("_Valor");
        static readonly int IdResalteTinta = Shader.PropertyToID("_ResalteTinta");
        static readonly int IdTinteDirecto = Shader.PropertyToID("_TinteDirecto");

        struct GrupoOficioRenderer
        {
            public Renderer Renderer;
            public Material[] Originales;
            public Material[] Instancias;
            public float[] ValoresOriginales;
            public bool[] EsOficio;
            public bool UsandoInstancias;
        }

        readonly List<GrupoOficioRenderer> gruposOficio = new(8);

        string idSigno;
        Transform raizPuesto;
        Transform puntoOficio;
        Transform objetoOficio;
        Transform letreroImpreso;
        AudioSource fuenteOficio;

        Vector3 posBaseOficio;
        Quaternion rotBaseOficio;
        Vector3 escalaBaseOficio = Vector3.one;
        bool baseOficioGuardada;

        Vector3 posBaseLetrero;
        Quaternion rotBaseLetrero;
        bool baseLetreroGuardada;

        float tiempoPulso;
        float duracionPulso;
        float claridadActual;
        float desplazamientoTemblorActual;
        bool esCelebracion;
        bool aficheDesprendido;
        float tiempoDesprendimiento;
        bool pausado;
        bool tieneOficioPropio;

        public bool PulsoActivo => duracionPulso > 0f && tiempoPulso < duracionPulso;
        public bool AficheDesprendido => aficheDesprendido;
        public float ClaridadActual => claridadActual;
        public float DesplazamientoTemblorActual => desplazamientoTemblorActual;
        public int VecesSonado { get; private set; }
        public bool Pausado { get => pausado; set => pausado = value; }

        public void Configurar(
            string signo,
            Transform puestoRaiz,
            Transform puntoVisualOficio,
            Transform objetoAnimable,
            Transform letrero,
            bool existeOficioDePuesto)
        {
            idSigno = signo;
            raizPuesto = puestoRaiz;
            puntoOficio = puntoVisualOficio ? puntoVisualOficio : objetoAnimable;
            objetoOficio = objetoAnimable;
            letreroImpreso = letrero;
            tieneOficioPropio = existeOficioDePuesto;

            if (objetoOficio && !baseOficioGuardada)
            {
                posBaseOficio = objetoOficio.localPosition;
                rotBaseOficio = objetoOficio.localRotation;
                escalaBaseOficio = objetoOficio.localScale;
                baseOficioGuardada = true;
            }
            if (letreroImpreso && !baseLetreroGuardada)
            {
                posBaseLetrero = letreroImpreso.localPosition;
                rotBaseLetrero = letreroImpreso.localRotation;
                baseLetreroGuardada = true;
            }

            RecogerSubmallasDeOficio();

            if (!fuenteOficio)
            {
                var go = new GameObject("AudioOficio_" + idSigno);
                go.transform.SetParent(puntoOficio ? puntoOficio : transform, false);
                go.transform.localPosition = Vector3.zero;
                fuenteOficio = go.AddComponent<AudioSource>();
                fuenteOficio.playOnAwake = false;
                fuenteOficio.spatialBlend = 0.9f;
                fuenteOficio.minDistance = 2.0f;
                fuenteOficio.maxDistance = 14.0f;
                fuenteOficio.rolloffMode = AudioRolloffMode.Linear;
                fuenteOficio.dopplerLevel = 0f;
            }
        }

        void RecogerSubmallasDeOficio()
        {
            LiberarInstanciasOficio();
            gruposOficio.Clear();

            // 1. Renderers directos del objeto separado del oficio (Pez_Colgado, Pez_Vivo, Pez_Frito, Pez_Sobre_Hielo o PuntoPista).
            if (objetoOficio)
                AgregarRenderersDeObjeto(objetoOficio, filtrarPorMaterial: false);

            // 2. Submallas del oficio dentro del prefab del puesto (pescado colgado/cuerda, agua/pescado, hielo, fogón/piedra clara).
            if (!raizPuesto) return;
            Transform prefabPuesto = BuscarPrefabPuesto(raizPuesto);
            if (prefabPuesto)
                AgregarRenderersDeObjeto(prefabPuesto, filtrarPorMaterial: true);
        }

        void AgregarRenderersDeObjeto(Transform raiz, bool filtrarPorMaterial)
        {
            Renderer[] rends = raiz.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                if (!r || YaRegistrado(r)) continue;
                Material[] shared = r.sharedMaterials;
                if (shared == null || shared.Length == 0) continue;

                bool alguno = false;
                var esOficio = new bool[shared.Length];
                for (int m = 0; m < shared.Length; m++)
                {
                    Material mat = shared[m];
                    if (!mat || !mat.HasProperty(IdValor)) continue;
                    if (filtrarPorMaterial && !EsMaterialDeOficio(idSigno, mat.name)) continue;
                    esOficio[m] = true;
                    alguno = true;
                }
                if (!alguno) continue;

                var origs = new Material[shared.Length];
                var insts = new Material[shared.Length];
                var vOrigs = new float[shared.Length];
                for (int m = 0; m < shared.Length; m++)
                {
                    origs[m] = shared[m];
                    if (esOficio[m])
                    {
                        vOrigs[m] = shared[m].GetFloat(IdValor);
                        insts[m] = new Material(shared[m]) { name = shared[m].name + "_OficioPulso", hideFlags = HideFlags.HideAndDontSave };
                    }
                    else
                    {
                        insts[m] = shared[m];
                    }
                }

                gruposOficio.Add(new GrupoOficioRenderer
                {
                    Renderer = r,
                    Originales = origs,
                    Instancias = insts,
                    ValoresOriginales = vOrigs,
                    EsOficio = esOficio,
                    UsandoInstancias = false,
                });
            }
        }

        bool YaRegistrado(Renderer r)
        {
            for (int i = 0; i < gruposOficio.Count; i++)
                if (gruposOficio[i].Renderer == r)
                    return true;
            return false;
        }

        void LiberarInstanciasOficio()
        {
            for (int i = 0; i < gruposOficio.Count; i++)
            {
                GrupoOficioRenderer g = gruposOficio[i];
                if (g.UsandoInstancias && g.Renderer && g.Originales != null)
                    g.Renderer.sharedMaterials = g.Originales;
                if (g.Instancias != null)
                {
                    for (int m = 0; m < g.Instancias.Length; m++)
                        if (g.EsOficio != null && m < g.EsOficio.Length && g.EsOficio[m] && g.Instancias[m])
                            Destroy(g.Instancias[m]);
                }
            }
        }

        void OnDestroy() => LiberarInstanciasOficio();

        static Transform BuscarPrefabPuesto(Transform raiz)
        {
            for (int i = 0; i < raiz.childCount; i++)
            {
                Transform h = raiz.GetChild(i);
                if (h && h.name.StartsWith("Puesto_", StringComparison.Ordinal))
                    return h;
            }
            return null;
        }

        static bool EsMaterialDeOficio(string id, string nombreMat)
        {
            if (string.IsNullOrEmpty(nombreMat)) return false;
            return id switch
            {
                "seco" => nombreMat.Contains("Pescado", StringComparison.OrdinalIgnoreCase) ||
                          nombreMat.Contains("Cuerda", StringComparison.OrdinalIgnoreCase),
                "vivo" => nombreMat.Contains("Agua", StringComparison.OrdinalIgnoreCase) ||
                          nombreMat.Contains("Pescado", StringComparison.OrdinalIgnoreCase),
                "frito" => nombreMat.Contains("Pescado", StringComparison.OrdinalIgnoreCase) ||
                           nombreMat.Contains("Piedra", StringComparison.OrdinalIgnoreCase) ||
                           nombreMat.Contains("Humo", StringComparison.OrdinalIgnoreCase),
                "hielo" => nombreMat.Contains("Hielo", StringComparison.OrdinalIgnoreCase) ||
                           nombreMat.Contains("Pescado", StringComparison.OrdinalIgnoreCase),
                _ => false,
            };
        }

        public void SenalarOficio(float segundos, BancoSonidoMercado banco)
        {
            tiempoPulso = 0f;
            duracionPulso = Mathf.Max(0.8f, segundos);
            esCelebracion = false;
            AplicarClaridadOficio(OpcionesDelJuego.ReducirMovimiento ? 1f : 0.65f);
            ReproducirSonidoOficio(banco, volumen: 0.78f);
            enabled = true;
        }

        public void CelebrarOficio(float segundos, BancoSonidoMercado banco, bool existeOficioDePuesto)
        {
            tieneOficioPropio = existeOficioDePuesto;
            tiempoPulso = 0f;
            duracionPulso = Mathf.Max(1.2f, segundos);
            esCelebracion = true;
            if (!tieneOficioPropio && letreroImpreso)
            {
                aficheDesprendido = true;
                tiempoDesprendimiento = 0f;
            }
            ReproducirSonidoOficio(banco, volumen: 0.88f);
            enabled = true;
        }

        public void RestaurarEstado(bool revelado, bool inmediato, bool existeOficioDePuesto)
        {
            tieneOficioPropio = existeOficioDePuesto;
            tiempoPulso = 0f;
            duracionPulso = 0f;
            esCelebracion = false;
            RestaurarTransformOficio();
            AplicarClaridadOficio(0f);

            if (letreroImpreso && baseLetreroGuardada)
            {
                letreroImpreso.localPosition = posBaseLetrero;
                letreroImpreso.localRotation = rotBaseLetrero;
                // Con oficio propio, el afiche lo gobierna OficioDePuesto: volver a encenderlo aquí lo mostraría tras cargar.
                if (!tieneOficioPropio) FijarRenderersLetrero(!(revelado && inmediato));
            }
            aficheDesprendido = revelado && !tieneOficioPropio;
            tiempoDesprendimiento = inmediato ? 2.0f : 0f;
            enabled = !tieneOficioPropio && aficheDesprendido && letreroImpreso && baseLetreroGuardada && tiempoDesprendimiento < 1.3f;
        }

        void OnDisable() => AplicarClaridadOficio(0f);

        void Update()
        {
            if (pausado) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (duracionPulso > 0f && tiempoPulso < duracionPulso)
            {
                tiempoPulso += dt;
                if (tiempoPulso >= duracionPulso)
                {
                    RestaurarTransformOficio();
                    AplicarClaridadOficio(0f);
                }
                else
                {
                    float f = Mathf.Clamp01(tiempoPulso / duracionPulso);
                    // En señalización (error): aclara en grisalla pura (sin color); en celebración deja paso al color real.
                    if (!esCelebracion)
                    {
                        float envClar = reducir
                            ? (f < 0.90f ? 1f : 0f)
                            : Mathf.Clamp01(Mathf.Min(f / 0.12f, (1f - f) / 0.18f));
                        AplicarClaridadOficio(envClar);
                    }
                    else
                    {
                        AplicarClaridadOficio(0f);
                    }

                    if (objetoOficio && baseOficioGuardada)
                    {
                        if (reducir)
                        {
                            float u = f < 0.88f ? 1f : 0f;
                            desplazamientoTemblorActual = 0.08f * u;
                            objetoOficio.localPosition = posBaseOficio + Vector3.up * desplazamientoTemblorActual;
                            objetoOficio.localRotation = rotBaseOficio;
                            objetoOficio.localScale = escalaBaseOficio * (1f + 0.08f * u);
                        }
                        else
                        {
                            float env = Mathf.Sin(f * Mathf.PI);
                            float amp = esCelebracion ? 1.35f : 1.25f;
                            float temblorRot = Mathf.Sin(tiempoPulso * 16.5f) * 11.5f * env * amp;
                            float salto = Mathf.Abs(Mathf.Sin(tiempoPulso * 10.4f)) * 0.10f * env * amp;
                            float lat = Mathf.Sin(tiempoPulso * 21.0f) * 0.032f * env * amp;
                            desplazamientoTemblorActual = salto + Mathf.Abs(lat);
                            objetoOficio.localPosition = posBaseOficio + new Vector3(lat, salto, 0f);
                            objetoOficio.localRotation = rotBaseOficio * Quaternion.Euler(temblorRot * 0.55f, 0f, temblorRot);
                            objetoOficio.localScale = escalaBaseOficio * (1f + 0.10f * env * amp);
                        }
                    }
                }
            }

            if (!tieneOficioPropio && aficheDesprendido && letreroImpreso && baseLetreroGuardada && tiempoDesprendimiento < 1.3f)
            {
                tiempoDesprendimiento += dt;
                if (reducir)
                {
                    if (tiempoDesprendimiento >= 0.25f)
                        OcultarRenderersLetrero();
                }
                else
                {
                    float u = Mathf.Clamp01(tiempoDesprendimiento / 0.85f);
                    float curva = u * u;
                    letreroImpreso.localPosition = posBaseLetrero + new Vector3(0.18f * curva, -1.65f * curva, 0.34f * u);
                    letreroImpreso.localRotation = rotBaseLetrero * Quaternion.Euler(26f * u, 14f * u, -22f * curva);
                    if (u >= 0.99f)
                        OcultarRenderersLetrero();
                }
            }

            bool pulsoActivo = duracionPulso > 0f && tiempoPulso < duracionPulso;
            bool caidaActiva = !tieneOficioPropio && aficheDesprendido && letreroImpreso && baseLetreroGuardada && tiempoDesprendimiento < 1.3f;
            if (!pulsoActivo && !caidaActiva)
                enabled = false;
        }

        bool claridadOficioInicializada;

        void AplicarClaridadOficio(float peso)
        {
            float nueva = Mathf.Clamp01(peso);
            if (claridadOficioInicializada && Mathf.Abs(nueva - claridadActual) < 0.002f)
                return;
            claridadOficioInicializada = true;
            claridadActual = nueva;
            bool activar = claridadActual > 0.005f;

            for (int i = 0; i < gruposOficio.Count; i++)
            {
                GrupoOficioRenderer g = gruposOficio[i];
                if (!g.Renderer) continue;

                if (!activar)
                {
                    if (g.UsandoInstancias)
                    {
                        g.Renderer.sharedMaterials = g.Originales;
                        g.UsandoInstancias = false;
                        gruposOficio[i] = g;
                    }
                    continue;
                }

                for (int m = 0; m < g.Instancias.Length; m++)
                {
                    if (!g.EsOficio[m] || !g.Instancias[m]) continue;
                    float vObjetivo = Mathf.Clamp01(Mathf.Max(0.96f, g.ValoresOriginales[m] + 0.45f));
                    g.Instancias[m].SetFloat(IdValor, Mathf.Lerp(g.ValoresOriginales[m], vObjetivo, claridadActual));
                    if (g.Instancias[m].HasProperty(IdResalteTinta))
                        g.Instancias[m].SetFloat(IdResalteTinta, 0.85f * claridadActual);
                    if (g.Instancias[m].HasProperty(IdTinteDirecto))
                        g.Instancias[m].SetVector(IdTinteDirecto, new Vector4(0.92f, 0.92f, 0.92f, 0.72f * claridadActual));
                }

                if (!g.UsandoInstancias)
                {
                    g.Renderer.sharedMaterials = g.Instancias;
                    g.UsandoInstancias = true;
                    gruposOficio[i] = g;
                }
            }
        }

        void OcultarRenderersLetrero() => FijarRenderersLetrero(false);

        void FijarRenderersLetrero(bool visible)
        {
            if (!letreroImpreso) return;
            foreach (Renderer r in letreroImpreso.GetComponentsInChildren<Renderer>(true))
                if (r) r.enabled = visible;
        }

        void RestaurarTransformOficio()
        {
            desplazamientoTemblorActual = 0f;
            if (!objetoOficio || !baseOficioGuardada) return;
            objetoOficio.localPosition = posBaseOficio;
            objetoOficio.localRotation = rotBaseOficio;
            objetoOficio.localScale = escalaBaseOficio;
        }

        void ReproducirSonidoOficio(BancoSonidoMercado banco, float volumen)
        {
            VecesSonado++;
            if (!fuenteOficio || banco == null) return;
            AudioClip clip = ElegirClipOficio(idSigno, banco);
            if (!clip) return;
            float vol = Mathf.Clamp01(volumen * MezcladorDeVolumen.Voces);
            if (vol > 0.001f)
                fuenteOficio.PlayOneShot(clip, vol);
        }

        static AudioClip ElegirClipOficio(string id, BancoSonidoMercado banco) => id switch
        {
            "seco" => banco.tirarCuerda ? banco.tirarCuerda : banco.tirarToldo,
            "vivo" => banco.sorpresaChapoteo ? banco.sorpresaChapoteo : banco.tirarTapa,
            "frito" => banco.sartenSuena ? banco.sartenSuena : banco.tirarTapa,
            "hielo" => banco.frio ? banco.frio : banco.tirarLona,
            "umbral-cestas" => banco.tirarCesta ? banco.tirarCesta : banco.tirarGaviota,
            "toldos" => banco.tirarToldo ? banco.tirarToldo : banco.tirarLona,
            _ => banco.contenta,
        };
    }
}
