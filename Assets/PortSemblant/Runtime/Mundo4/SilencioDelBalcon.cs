using System;
using PortSemblant.Datos;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Al pisar el balcón sobre la ciudad tendida, el juego calla sin forzar ningún plano:
    /// retira la tarjeta de objetivo, baja con calma la música y deja la cámara libre;
    /// al alejarse del balcón —o al salir de golpe cambiando de mundo, pausando o cargando partida—
    /// devuelve todo al estado previo de inmediato.
    /// </summary>
    public sealed class SilencioDelBalcon : MonoBehaviour
    {
        [SerializeField] Bounds zonaBalconMundo = new(new Vector3(24.25f, 11.5f, 149.2f), new Vector3(21.5f, 4.0f, 15.0f));
        [SerializeField] float margenSalida = 0.65f;
        [SerializeField, Range(0f, 1f)] float factorMusicaEnBalcon = 0.14f;
        [SerializeField] float duracionBajada = 1.3f;
        [SerializeField] float duracionRegreso = 1.2f;

        ObjetivoSilencioBalcon objetivoSilencio;
        GestorDeMundo gestor;
        MenuDePartida menuConectado;
        Transform figura;
        bool gestorConectado;

        bool enBalcon;
        float factorMusica = 1f;
        float ultimoFactorAplicado = 1f;
        bool aplicandoMezclaPropia;

        public bool EnBalcon => enBalcon;
        public float FactorMusicaActual => factorMusica;
        public float FactorMusicaObjetivo => factorMusicaEnBalcon;
        public bool TarjetaSilenciada => objetivoSilencio && objetivoSilencio.gameObject.activeSelf;
        public Bounds ZonaBalconMundo => zonaBalconMundo;

        public void Preparar(Bounds zonaMundo, float factorEnBalcon = 0.14f)
        {
            zonaBalconMundo = zonaMundo;
            factorMusicaEnBalcon = Mathf.Clamp01(factorEnBalcon);
        }

        void Awake()
        {
            AsegurarObjetivoSilencio();
        }

        void OnEnable()
        {
            AsegurarObjetivoSilencio();
            OpcionesDelJuego.AlCambiar += AlCambiarOpciones;
            MezcladorDeVolumen.AlCambiarVolumenes += AlCambiarMezcladorExterno;
            if (Application.isPlaying)
                ConectarGestor();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            MezcladorDeVolumen.AlCambiarVolumenes -= AlCambiarMezcladorExterno;
            DesconectarGestor();
            RestaurarTodoInmediato();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            MezcladorDeVolumen.AlCambiarVolumenes -= AlCambiarMezcladorExterno;
            DesconectarGestor();
            RestaurarTodoInmediato();
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            EvaluarYAvanzar(Time.unscaledDeltaTime);
        }

        /// <summary>Evalúa la posición actual de la figura y avanza el silencio. Público para pruebas.</summary>
        public void EvaluarYAvanzar(float dt)
        {
            ConectarGestor();
            if (DebeInterrumpirSilencio())
            {
                if (enBalcon || TarjetaSilenciada || factorMusica < 0.999f || ultimoFactorAplicado < 0.999f)
                    RestaurarTodoInmediato();
                return;
            }

            if (!figura)
            {
                if (gestor && gestor.Figura) figura = gestor.Figura.transform;
                else
                {
                    var mov = FindAnyObjectByType<MovimientoFigura>();
                    if (mov) figura = mov.transform;
                }
            }
            if (!figura) return;

            bool ahoraEnBalcon = EstaDentroDeBalcon(figura.position);
            if (ahoraEnBalcon != enBalcon)
            {
                enBalcon = ahoraEnBalcon;
                AplicarSilencioTarjeta(enBalcon);
            }

            float meta = enBalcon ? factorMusicaEnBalcon : 1f;
            float dur = enBalcon ? duracionBajada : duracionRegreso;
            if (OpcionesDelJuego.ReducirMovimiento || dur <= 0.01f)
                factorMusica = meta;
            else
                factorMusica = Mathf.MoveTowards(factorMusica, meta, Mathf.Max(0f, dt) / dur);

            if (Mathf.Abs(factorMusica - ultimoFactorAplicado) > 0.001f)
                AplicarFactorMusica();
        }

        bool DebeInterrumpirSilencio()
        {
            if (gestor)
            {
                if (gestor.EnTransicionDeMundo) return true;
                if (gestor.MundoActivo != null && gestor.MundoActivo.idMundo != "mundo-4") return true;
                if (gestor.Menu && gestor.Menu.Abierto) return true;
            }
            if (menuConectado && menuConectado.Abierto) return true;
            return false;
        }

        float siguienteBusquedaMenu;

        void ConectarGestor()
        {
            if (!gestor) gestor = FindAnyObjectByType<GestorDeMundo>();
            if (gestor && !gestorConectado)
            {
                gestor.AlCambiarDeMundo -= AlCambiarDeMundo;
                gestor.AlCambiarDeMundo += AlCambiarDeMundo;
                gestor.AlRestaurarEstado -= AlRestaurarEstado;
                gestor.AlRestaurarEstado += AlRestaurarEstado;
                gestorConectado = true;
            }

            MenuDePartida menuActual = gestor && gestor.Menu ? gestor.Menu : menuConectado;
            if (!menuActual && Time.unscaledTime >= siguienteBusquedaMenu)
            {
                siguienteBusquedaMenu = Time.unscaledTime + 0.5f;
                menuActual = FindAnyObjectByType<MenuDePartida>();
            }
            if (menuActual && menuActual != menuConectado)
            {
                if (menuConectado) menuConectado.AlCambiarPantalla -= AlCambiarPantallaMenu;
                menuConectado = menuActual;
                menuConectado.AlCambiarPantalla -= AlCambiarPantallaMenu;
                menuConectado.AlCambiarPantalla += AlCambiarPantallaMenu;
            }
        }

        void DesconectarGestor()
        {
            if (gestor)
            {
                gestor.AlCambiarDeMundo -= AlCambiarDeMundo;
                gestor.AlRestaurarEstado -= AlRestaurarEstado;
            }
            gestorConectado = false;
            if (menuConectado)
            {
                menuConectado.AlCambiarPantalla -= AlCambiarPantallaMenu;
                menuConectado = null;
            }
        }

        void AlCambiarPantallaMenu(PantallaMenu pantalla)
        {
            if (pantalla != PantallaMenu.Ninguna)
                RestaurarTodoInmediato();
        }

        void AlCambiarDeMundo(DatosDeMundo _) => RestaurarTodoInmediato();

        void AlRestaurarEstado() => RestaurarTodoInmediato();

        bool EstaDentroDeBalcon(Vector3 pos)
        {
            if (!enBalcon) return zonaBalconMundo.Contains(pos);
            Bounds ampliada = zonaBalconMundo;
            ampliada.Expand(new Vector3(margenSalida * 2f, 0.5f, margenSalida * 2f));
            return ampliada.Contains(pos);
        }

        void AplicarSilencioTarjeta(bool silenciar)
        {
            AsegurarObjetivoSilencio();
            if (!objetivoSilencio) return;

            bool cambio = objetivoSilencio.gameObject.activeSelf != silenciar;
            objetivoSilencio.gameObject.SetActive(silenciar);
            if (cambio && gestor && gestor.TarjetaObjetivo)
            {
                gestor.TarjetaObjetivo.RefrescarFuenteObjetivo();
                gestor.TarjetaObjetivo.RefrescarAhora();
            }
        }

        void AplicarFactorMusica()
        {
            ultimoFactorAplicado = factorMusica;
            aplicandoMezclaPropia = true;
            try
            {
                MezcladorDeVolumen.Aplicar(
                    OpcionesDelJuego.VolumenGeneral,
                    OpcionesDelJuego.VolumenAmbiente,
                    OpcionesDelJuego.VolumenVoces,
                    OpcionesDelJuego.VolumenSimulacro,
                    OpcionesDelJuego.VolumenMusica * factorMusica);
            }
            finally
            {
                aplicandoMezclaPropia = false;
            }
        }

        public void RestaurarTodoInmediato()
        {
            enBalcon = false;
            AplicarSilencioTarjeta(false);
            bool necesitabaRestaurarMusica =
                Mathf.Abs(ultimoFactorAplicado - 1f) > 0.001f ||
                Mathf.Abs(factorMusica - 1f) > 0.001f ||
                Mathf.Abs(MezcladorDeVolumen.Musica - OpcionesDelJuego.VolumenMusica) > 0.005f;
            factorMusica = 1f;
            ultimoFactorAplicado = 1f;
            if (necesitabaRestaurarMusica)
                AplicarFactorMusica();
        }

        void AlCambiarOpciones()
        {
            if (DebeInterrumpirSilencio()) return;
            if (enBalcon || factorMusica < 0.999f)
                AplicarFactorMusica();
        }

        void AlCambiarMezcladorExterno()
        {
            if (aplicandoMezclaPropia || DebeInterrumpirSilencio()) return;
            if (enBalcon && factorMusica < 0.999f)
            {
                float esperado = OpcionesDelJuego.VolumenMusica * factorMusica;
                if (Mathf.Abs(MezcladorDeVolumen.Musica - esperado) > 0.005f)
                    AplicarFactorMusica();
            }
        }

        void AsegurarObjetivoSilencio()
        {
            if (objetivoSilencio) return;
            Transform hijo = transform.Find("ObjetivoSilencioBalcon");
            if (!hijo)
            {
                var go = new GameObject("ObjetivoSilencioBalcon");
                go.transform.SetParent(transform, false);
                go.SetActive(false);
                objetivoSilencio = go.AddComponent<ObjetivoSilencioBalcon>();
            }
            else
            {
                if (!hijo.TryGetComponent(out objetivoSilencio))
                    objetivoSilencio = hijo.gameObject.AddComponent<ObjetivoSilencioBalcon>();
                hijo.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Objetivo vacío que solo se activa mientras la figura está en el balcón, retirando la tarjeta
    /// y el aro sin afectar al resto de Ciudad Alta ni a <see cref="GuiaInicial"/>.
    /// </summary>
    public sealed class ObjetivoSilencioBalcon : MonoBehaviour, IObjetivoDeBarrio
    {
        public string IdMundo => "mundo-4";
        public string ClaveObjetivo => string.Empty;
        public string ClaveAhora => string.Empty;
        public int Hechos => 0;
        public int Total => 0;
        public bool Terminado => false;
        public Transform LugarSenalado => null;

        public event Action AlCambiar;

        void OnEnable() => AlCambiar?.Invoke();
        void OnDisable() => AlCambiar?.Invoke();
    }
}
