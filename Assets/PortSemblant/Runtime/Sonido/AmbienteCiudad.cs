using System;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Ambiente casi en silencio de la ciudad: conserva el cruce por coordenada Z entre muelle
    /// y mercado en el mundo 1, y cruza suavemente con los ambientes de los mundos 2 a 5,
    /// descargando de memoria los clips de los mundos que no están cargados.
    /// </summary>
    public sealed class AmbienteCiudad : MonoBehaviour
    {
        [Serializable]
        public struct AmbienteDeMundo
        {
            public int ordenMundo;
            public string nombreEscena;
            public AudioClip clip;
            [Range(0f, 0.5f)] public float volumenMaximo;
        }

        [SerializeField] AudioClip clipMuelle;
        [SerializeField] AudioClip clipMercado;
        [SerializeField] Transform objetivo;
        [SerializeField, Range(0f, 0.5f)] float volumenMaximo = 0.13f;
        [SerializeField] float inicioCruceZ = 6f;
        [SerializeField] float finCruceZ = 14f;
        [SerializeField] AmbienteDeMundo[] ambientesMundos = Array.Empty<AmbienteDeMundo>();
        [SerializeField] float duracionCruceMundo = 2.2f;

        AudioSource fuenteMuelle;
        AudioSource fuenteMercado;
        AudioSource[] fuentesMundos = Array.Empty<AudioSource>();
        float[] factoresMundos = Array.Empty<float>();
        bool[] retenidosMundos = Array.Empty<bool>();
        float[] ultimosVolMundos = Array.Empty<float>();
        bool[] detenidosMundos = Array.Empty<bool>();
        bool retenidoMuelle;
        bool retenidoMercado;
        float ultimoVolMuelle = -1f;
        float ultimoVolMercado = -1f;
        bool detenidoMuelle;
        bool detenidoMercado;
        bool fuentesListas;
        bool volumenesSucios = true;
        float ultimaEscalaGlobal = -1f;
        float ultimoZ = float.NaN;
        float proxBusquedaGestor;
        float proxBusquedaObjetivo;

        GestorDeMundo gestorEnlazado;
        float pesoMuelle = 1f;
        float pesoMercado;
        float factorMundo1 = 1f;
        int mundoObjetivo = 1;
        bool soloMuelle;

        public float PesoMuelle => pesoMuelle;
        public float PesoMercado => pesoMercado;
        public int MundoObjetivo => mundoObjetivo;
        public float VolumenMaximo
        {
            get => volumenMaximo;
            set
            {
                float nuevo = Mathf.Clamp01(value);
                if (!Mathf.Approximately(volumenMaximo, nuevo))
                {
                    volumenMaximo = nuevo;
                    volumenesSucios = true;
                }
            }
        }
        public float VolumenEfectivoMuelle => fuenteMuelle ? fuenteMuelle.volume : 0f;
        public float VolumenEfectivoMercado => fuenteMercado ? fuenteMercado.volume : 0f;

        public float PesoMundo(int ordenMundo)
        {
            if (ordenMundo <= 1) return factorMundo1;
            int idx = IndiceMundo(ordenMundo);
            return idx >= 0 && idx < factoresMundos.Length ? factoresMundos[idx] : 0f;
        }

        public float VolumenEfectivoMundo(int ordenMundo)
        {
            if (ordenMundo <= 1) return Mathf.Max(VolumenEfectivoMuelle, VolumenEfectivoMercado);
            int idx = IndiceMundo(ordenMundo);
            return idx >= 0 && idx < fuentesMundos.Length && fuentesMundos[idx] ? fuentesMundos[idx].volume : 0f;
        }

        public void Preparar(AudioClip muelle, AudioClip mercado, Transform seguir, float volumen = 0.13f)
        {
            clipMuelle = muelle;
            clipMercado = mercado;
            objetivo = seguir;
            volumenMaximo = Mathf.Clamp(volumen, 0f, 0.5f);
            fuentesListas = false;
            InvalidarCacheFuentes();
            AsegurarFuentes();
            Actualizar();
        }

        public void PrepararMundos(AmbienteDeMundo[] mundos, float duracionCruce = 2.2f)
        {
            ambientesMundos = mundos ?? Array.Empty<AmbienteDeMundo>();
            duracionCruceMundo = Mathf.Max(0.1f, duracionCruce);
            fuentesListas = false;
            InvalidarCacheFuentes();
            AsegurarFuentes();
            Actualizar();
        }

        public void CambiarAMundo(int ordenMundo, bool inmediato = false)
        {
            AsegurarFuentes();
            soloMuelle = ordenMundo == 6;
            int objetivoResuelto = ResolverOrden(ordenMundo);
            mundoObjetivo = objetivoResuelto;
            if (inmediato)
            {
                factorMundo1 = mundoObjetivo == 1 ? 1f : 0f;
                for (int i = 0; i < factoresMundos.Length; i++)
                    factoresMundos[i] = ambientesMundos[i].ordenMundo == mundoObjetivo ? 1f : 0f;
            }
            if (soloMuelle)
            {
                pesoMuelle = 1f;
                pesoMercado = 0f;
            }
            volumenesSucios = true;
            AplicarVolumenes();
        }

        /// <summary>Avanza el cruce suave entre mundos. Público para pruebas deterministas.</summary>
        public void AvanzarCruce(float dt)
        {
            AsegurarFuentes();
            AvanzarCruceInterno(dt);
            AplicarVolumenes();
        }

        bool AvanzarCruceInterno(float dt)
        {
            float paso = Mathf.Max(0f, dt) / Mathf.Max(0.05f, duracionCruceMundo);
            bool cambio = false;
            float meta1 = mundoObjetivo == 1 ? 1f : 0f;
            if (factorMundo1 != meta1)
            {
                factorMundo1 = Mathf.MoveTowards(factorMundo1, meta1, paso);
                cambio = true;
            }
            for (int i = 0; i < factoresMundos.Length; i++)
            {
                float meta = ambientesMundos[i].ordenMundo == mundoObjetivo ? 1f : 0f;
                if (factoresMundos[i] != meta)
                {
                    factoresMundos[i] = Mathf.MoveTowards(factoresMundos[i], meta, paso);
                    cambio = true;
                }
            }
            return cambio;
        }

        void Awake() => AsegurarFuentes();

        void OnEnable()
        {
            fuentesListas = false;
            InvalidarCacheFuentes();
            AsegurarFuentes();
            MezcladorDeVolumen.AlCambiarVolumenes += AlCambiarVolumenes;
            if (Application.isPlaying)
            {
                SceneManager.sceneLoaded += AlCargarEscena;
                SceneManager.sceneUnloaded += AlDescargarEscena;
                SincronizarMundoActivo(inmediato: true);
            }
            Actualizar();
        }

        void OnDisable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes -= AlCambiarVolumenes;
            if (gestorEnlazado) gestorEnlazado.AlCambiarDeMundo -= AlCambiarDeMundo;
            gestorEnlazado = null;
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneUnloaded -= AlDescargarEscena;

            DetenerYDescargar(fuenteMuelle, clipMuelle, ref retenidoMuelle);
            DetenerYDescargar(fuenteMercado, clipMercado, ref retenidoMercado);
            for (int i = 0; i < fuentesMundos.Length; i++)
                DetenerYDescargar(fuentesMundos[i], ambientesMundos[i].clip, ref retenidosMundos[i]);
            InvalidarCacheFuentes();
        }

        void AlCambiarVolumenes()
        {
            volumenesSucios = true;
            Actualizar();
        }

        void Update()
        {
            bool cambio = false;
            if (Application.isPlaying)
            {
                SincronizarMundoActivo(inmediato: false);
                cambio |= AvanzarCruceInterno(Time.deltaTime);
            }
            cambio |= ActualizarPosicionInterno();
            float escalaGlobal = MezcladorDeVolumen.Ambiente;
            if (cambio || volumenesSucios || !Mathf.Approximately(escalaGlobal, ultimaEscalaGlobal))
                AplicarVolumenes();
        }

        public void Actualizar()
        {
            ActualizarPosicionInterno();
            volumenesSucios = true;
            AplicarVolumenes();
        }

        bool ActualizarPosicionInterno()
        {
            if (!objetivo)
            {
                FiguraEterea fig = FiguraEterea.Instancia;
                if (fig) objetivo = fig.transform;
                else if (!Application.isPlaying || Time.unscaledTime >= proxBusquedaObjetivo)
                {
                    proxBusquedaObjetivo = Time.unscaledTime + 0.5f;
                    var mov = FindAnyObjectByType<MovimientoFigura>();
                    if (mov) objetivo = mov.transform;
                    else if (Camera.main) objetivo = Camera.main.transform;
                }
            }
            float z = objetivo ? objetivo.position.z : -50f;
            if (soloMuelle)
            {
                bool cambioMuelle = pesoMuelle != 1f || pesoMercado != 0f;
                pesoMuelle = 1f;
                pesoMercado = 0f;
                ultimoZ = z;
                return cambioMuelle;
            }
            if (!float.IsNaN(ultimoZ) && Mathf.Abs(z - ultimoZ) < 0.002f)
                return false;

            ultimoZ = z;
            float u = Mathf.InverseLerp(inicioCruceZ, finCruceZ, z);
            float nuevoMuelle = Mathf.Cos(u * Mathf.PI * 0.5f);
            float nuevoMercado = Mathf.Sin(u * Mathf.PI * 0.5f);
            bool cambio = Mathf.Abs(nuevoMuelle - pesoMuelle) > 0.0001f || Mathf.Abs(nuevoMercado - pesoMercado) > 0.0001f;
            pesoMuelle = nuevoMuelle;
            pesoMercado = nuevoMercado;
            return cambio;
        }

        /// <summary>Calcula la mezcla de igual potencia entre muelle y mercado para una coordenada Z.</summary>
        public void ActualizarConPosicion(float z)
        {
            AsegurarFuentes();
            ultimoZ = z;
            if (soloMuelle)
            {
                pesoMuelle = 1f;
                pesoMercado = 0f;
                volumenesSucios = true;
                AplicarVolumenes();
                return;
            }
            float u = Mathf.InverseLerp(inicioCruceZ, finCruceZ, z);
            pesoMuelle = Mathf.Cos(u * Mathf.PI * 0.5f);
            pesoMercado = Mathf.Sin(u * Mathf.PI * 0.5f);
            volumenesSucios = true;
            AplicarVolumenes();
        }

        void AlCambiarDeMundo(DatosDeMundo mundo)
        {
            if (mundo) CambiarAMundo(mundo.orden, inmediato: false);
        }

        void AlCargarEscena(Scene escena, LoadSceneMode modo) => SincronizarMundoActivo(inmediato: false, forzarEscenas: true);

        void AlDescargarEscena(Scene escena)
        {
            SincronizarMundoActivo(inmediato: false, forzarEscenas: true);
            InvalidarCacheFuentes();
            AplicarVolumenes();
        }

        void SincronizarMundoActivo(bool inmediato, bool forzarEscenas = false)
        {
            if (!gestorEnlazado)
            {
                gestorEnlazado = GestorDeMundo.Instancia;
                if (!gestorEnlazado && (!Application.isPlaying || forzarEscenas || Time.unscaledTime >= proxBusquedaGestor))
                {
                    proxBusquedaGestor = Time.unscaledTime + 0.5f;
                    gestorEnlazado = FindAnyObjectByType<GestorDeMundo>();
                }
                if (gestorEnlazado)
                {
                    gestorEnlazado.AlCambiarDeMundo -= AlCambiarDeMundo;
                    gestorEnlazado.AlCambiarDeMundo += AlCambiarDeMundo;
                }
            }

            if (gestorEnlazado && gestorEnlazado.MundoActivo)
            {
                int orden = gestorEnlazado.MundoActivo.orden;
                bool quiereSoloMuelle = orden == 6;
                if (ResolverOrden(orden) != mundoObjetivo || quiereSoloMuelle != soloMuelle)
                    CambiarAMundo(orden, inmediato);
                return;
            }

            if (!forzarEscenas) return;
            int porEscenas = DetectarMundoPorEscenas();
            if (porEscenas > 0)
            {
                bool quiereSoloMuelle = porEscenas == 6;
                if (ResolverOrden(porEscenas) != mundoObjetivo || quiereSoloMuelle != soloMuelle)
                    CambiarAMundo(porEscenas, inmediato);
            }
        }

        int DetectarMundoPorEscenas()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded) continue;
                if (s.name == "Regreso") return 6;
                for (int m = 0; m < ambientesMundos.Length; m++)
                    if (string.Equals(ambientesMundos[m].nombreEscena, s.name, StringComparison.Ordinal))
                        return ambientesMundos[m].ordenMundo;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.isLoaded && (s.name == "Mercado" || s.name == "Muelle")) return 1;
            }
            return 0;
        }

        int ResolverOrden(int ordenMundo)
        {
            if (ordenMundo <= 1 || ordenMundo > 5) return 1;
            return IndiceMundo(ordenMundo) >= 0 ? ordenMundo : 1;
        }

        int IndiceMundo(int ordenMundo)
        {
            if (ambientesMundos == null) return -1;
            for (int i = 0; i < ambientesMundos.Length; i++)
                if (ambientesMundos[i].ordenMundo == ordenMundo)
                    return i;
            return -1;
        }

        void AplicarVolumenes()
        {
            AsegurarFuentes();
            float escalaGlobal = MezcladorDeVolumen.Ambiente;
            ultimaEscalaGlobal = escalaGlobal;
            volumenesSucios = false;
            float ganancia1 = Mathf.Sin(Mathf.Clamp01(factorMundo1) * Mathf.PI * 0.5f);

            float volMuelle = pesoMuelle * ganancia1 * volumenMaximo * escalaGlobal;
            float volMercado = pesoMercado * ganancia1 * volumenMaximo * escalaGlobal;
            AplicarAFuente(fuenteMuelle, clipMuelle, volMuelle, factorMundo1 > 0.0005f, ref retenidoMuelle, ref ultimoVolMuelle, ref detenidoMuelle);
            AplicarAFuente(fuenteMercado, clipMercado, volMercado, factorMundo1 > 0.0005f && !soloMuelle, ref retenidoMercado, ref ultimoVolMercado, ref detenidoMercado);

            for (int i = 0; i < ambientesMundos.Length; i++)
            {
                float f = factoresMundos[i];
                float gan = Mathf.Sin(Mathf.Clamp01(f) * Mathf.PI * 0.5f);
                float maxV = ambientesMundos[i].volumenMaximo > 0.0001f ? ambientesMundos[i].volumenMaximo : volumenMaximo;
                float vol = gan * maxV * escalaGlobal;
                AplicarAFuente(fuentesMundos[i], ambientesMundos[i].clip, vol, f > 0.0005f, ref retenidosMundos[i], ref ultimosVolMundos[i], ref detenidosMundos[i]);
            }
        }

        void AplicarAFuente(AudioSource fuente, AudioClip clip, float volumen, bool activo, ref bool retenido, ref float ultimoVol, ref bool detenido)
        {
            if (!fuente) return;
            if (!Application.isPlaying)
            {
                fuente.clip = clip;
                fuente.volume = volumen;
                ultimoVol = volumen;
                return;
            }

            if (activo && clip)
            {
                detenido = false;
                if (!retenido)
                {
                    MemoriaSonido.Retener(clip);
                    retenido = true;
                }
                if (fuente.clip != clip) fuente.clip = clip;
                if (Mathf.Abs(volumen - ultimoVol) > 0.0001f)
                {
                    fuente.volume = volumen;
                    ultimoVol = volumen;
                }
                if (isActiveAndEnabled && !fuente.isPlaying)
                {
                    MemoriaSonido.AsegurarCargado(clip);
                    fuente.Play();
                }
            }
            else if (!detenido)
            {
                DetenerYDescargar(fuente, clip, ref retenido);
                ultimoVol = 0f;
                detenido = true;
            }
        }

        void InvalidarCacheFuentes()
        {
            volumenesSucios = true;
            ultimoVolMuelle = -1f;
            ultimoVolMercado = -1f;
            detenidoMuelle = false;
            detenidoMercado = false;
            for (int i = 0; i < ultimosVolMundos.Length; i++)
            {
                ultimosVolMundos[i] = -1f;
                detenidosMundos[i] = false;
            }
        }

        static void DetenerYDescargar(AudioSource fuente, AudioClip clip, ref bool retenido)
        {
            if (fuente)
            {
                fuente.volume = 0f;
                if (fuente.isPlaying) fuente.Stop();
                if (Application.isPlaying) fuente.clip = null;
            }
            if (!Application.isPlaying || !clip) return;
            if (retenido)
            {
                retenido = false;
                MemoriaSonido.Liberar(clip);
            }
            else
            {
                MemoriaSonido.DescargarSiSinUso(clip);
            }
        }

        void AsegurarFuentes()
        {
            int n = ambientesMundos != null ? ambientesMundos.Length : 0;
            if (fuentesListas && fuenteMuelle && fuenteMercado && fuentesMundos.Length == n)
                return;

            if (!fuenteMuelle) fuenteMuelle = CrearFuente("Ambiente · Muelle", clipMuelle);
            if (!fuenteMercado) fuenteMercado = CrearFuente("Ambiente · Mercado", clipMercado);
            if (!Application.isPlaying)
            {
                fuenteMuelle.clip = clipMuelle;
                fuenteMercado.clip = clipMercado;
            }

            if (fuentesMundos.Length != n)
            {
                fuentesMundos = new AudioSource[n];
                factoresMundos = new float[n];
                retenidosMundos = new bool[n];
                ultimosVolMundos = new float[n];
                detenidosMundos = new bool[n];
                for (int i = 0; i < n; i++) ultimosVolMundos[i] = -1f;
            }
            for (int i = 0; i < n; i++)
            {
                if (!fuentesMundos[i])
                    fuentesMundos[i] = CrearFuente($"Ambiente · Mundo {ambientesMundos[i].ordenMundo}", ambientesMundos[i].clip);
                if (!Application.isPlaying)
                    fuentesMundos[i].clip = ambientesMundos[i].clip;
            }
            fuentesListas = true;
        }

        AudioSource CrearFuente(string nombre, AudioClip clip)
        {
            Transform previo = transform.Find(nombre);
            GameObject go = previo ? previo.gameObject : new GameObject(nombre);
            go.transform.SetParent(transform, false);
            var f = go.GetComponent<AudioSource>() ? go.GetComponent<AudioSource>() : go.AddComponent<AudioSource>();
            if (!Application.isPlaying) f.clip = clip;
            f.loop = true;
            f.playOnAwake = false;
            f.spatialBlend = 0f;
            f.dopplerLevel = 0f;
            return f;
        }
    }
}
