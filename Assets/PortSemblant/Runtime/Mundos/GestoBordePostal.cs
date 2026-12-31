using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PortSemblant.Mundos
{
    /// <summary>
    /// Gesto jugable pequeño, aislado y reversible del Pasaje: después de soltar la postal,
    /// al acercarse al borde del marco y tirar con la línea (<c>E</c> o botón Sur del mando),
    /// se desplaza el borde para descubrir tras el telón a la niña que cargaba la cesta con la
    /// vendedora, sentada y saludando; al soltar, el borde vuelve a cerrarse.
    /// Puede retirarse o desactivarse sin romper el recorrido ni el resto de la escena.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class GestoBordePostal : MonoBehaviour
    {
        [SerializeField] SignoEnEscena signo;
        [SerializeField] EscenaDePostal escenaPostal;
        [SerializeField] Transform bordeDesplazable;
        [SerializeField] Transform puntoAnclaBorde;
        [SerializeField] Transform elementoOcultoExterior;
        [SerializeField] Transform raizNinaSaludando;
        [SerializeField] Vector3 desplazamientoMaximoLocal = new(1.26f, 0f, 0.08f);
        [SerializeField] float radioAlcance = 3.8f;
        [SerializeField] float velocidadAbrir = 3.2f;
        [SerializeField] float velocidadVolver = 4.4f;
        [SerializeField] AudioClip clipRoceBorde;

        InputAction accionTirar;
        AudioSource fuente;
        CamaraCompuesta camaraCache;
        FiguraEterea figuraCache;
        MovimientoFigura movimientoCache;
        HiloDeTinta hiloCache;
        MenuDePartida menuCache;
        EsqueletoPersonaje esqueletoNina;

        Vector3 posBaseBorde;
        Vector3 posBaseAncla;
        bool baseGuardada;
        Transform anillaBordeCache;
        bool anillaBordeBuscada;
        Transform objDNinaCache;
        Transform objINinaCache;
        bool desplazamientoAplicado;
        bool ultimoMostrarBorde;
        float ultimoUDesplazamiento = -1f;
        float ultimaFaseSaludoAplicada = -1f;
        bool ultimoReducirBorde;
        float aperturaTirada;
        float faseSaludo;
        bool tirando;
        bool alternadoAbierto;
        bool sonidoEnCurso;
        bool atrayendoHilo;
        bool anclandoHilo;
        bool fijadoPorCaptura;

        public bool Disponible => ComprobarDisponible();
        public bool Tirando => tirando;
        public float AperturaTirada => aperturaTirada;
        public Vector3 PuntoBordeMundo => puntoAnclaBorde ? puntoAnclaBorde.position : transform.position;

        public void FijarAperturaParaCaptura(float u, float fase = 0.6f, bool mantenerEnUpdate = false)
        {
            GuardarBase();
            fijadoPorCaptura = mantenerEnUpdate;
            aperturaTirada = Mathf.Clamp01(u);
            faseSaludo = fase;
            AplicarDesplazamiento(aperturaTirada, forzarVisibleBorde: true);
        }

        public void Preparar(
            SignoEnEscena s,
            EscenaDePostal esc,
            Transform borde,
            Transform ancla,
            Transform ocultoExterior = null,
            AudioClip clipRoce = null,
            Transform ninaSaludando = null)
        {
            signo = s;
            escenaPostal = esc;
            bordeDesplazable = borde;
            puntoAnclaBorde = ancla;
            elementoOcultoExterior = ocultoExterior;
            raizNinaSaludando = ninaSaludando;
            clipRoceBorde = clipRoce;
            baseGuardada = false;
            GuardarBase();
        }

        void Awake()
        {
            GuardarBase();
            ReconstruirAccion();
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccion;
            ReconstruirAccion();
            accionTirar?.Enable();
            if (clipRoceBorde) MemoriaSonido.Retener(clipRoceBorde);
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccion;
            accionTirar?.Disable();
            SoltarHiloSiPropio();
            if (clipRoceBorde) MemoriaSonido.Liberar(clipRoceBorde);
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccion;
            accionTirar?.Dispose();
        }

        void ReconstruirAccion()
        {
            bool activar = isActiveAndEnabled || (accionTirar != null && accionTirar.enabled);
            accionTirar?.Disable();
            accionTirar?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string tec = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado);
            string man = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Mando);

            accionTirar = new InputAction("TirarBordePostal", InputActionType.Button);
            accionTirar.AddBinding(string.IsNullOrEmpty(tec) ? "<Keyboard>/e" : tec);
            accionTirar.AddBinding(string.IsNullOrEmpty(man) ? "<Gamepad>/buttonSouth" : man);
            accionTirar.AddBinding("<Mouse>/leftButton");
            if (activar) accionTirar.Enable();
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            GuardarBase();
            if (fijadoPorCaptura)
            {
                AplicarDesplazamiento(aperturaTirada, forzarVisibleBorde: true);
                return;
            }

            if (!signo || !signo.EstaRehecho)
            {
                if (tirando || aperturaTirada > 0f || !desplazamientoAplicado || ultimoMostrarBorde)
                {
                    tirando = false;
                    alternadoAbierto = false;
                    sonidoEnCurso = false;
                    aperturaTirada = 0f;
                    SoltarHiloSiPropio();
                    AplicarDesplazamiento(0f, forzarVisibleBorde: false);
                }
                return;
            }

            bool disp = ComprobarDisponible();
            bool esRaton = accionTirar?.activeControl?.device is Mouse;
            bool punteroEnUi = esRaton && EventSystem.current && EventSystem.current.IsPointerOverGameObject();

            if (!disp)
            {
                alternadoAbierto = false;
            }
            else if (OpcionesDelJuego.AlternarTrazado && accionTirar != null && accionTirar.WasPressedThisFrame() && !punteroEnUi)
            {
                alternadoAbierto = !alternadoAbierto;
            }

            bool mantenido = disp && (OpcionesDelJuego.AlternarTrazado
                ? alternadoAbierto
                : (accionTirar != null && accionTirar.IsPressed() && !punteroEnUi));

            if (mantenido)
            {
                if (!tirando)
                {
                    tirando = true;
                    ReproducirRoce();
                }
                FijarHilo(anclar: true);
            }
            else
            {
                tirando = false;
                sonidoEnCurso = false;
                if (disp) FijarHilo(anclar: false);
                else SoltarHiloSiPropio();
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            float objetivo = tirando ? 1f : 0f;
            if (OpcionesDelJuego.ReducirMovimiento)
            {
                aperturaTirada = objetivo;
            }
            else
            {
                float vel = tirando ? velocidadAbrir : velocidadVolver;
                aperturaTirada = Mathf.MoveTowards(aperturaTirada, objetivo, vel * dt);
            }

            if (aperturaTirada > 0.04f && !OpcionesDelJuego.ReducirMovimiento)
                faseSaludo += dt;

            AplicarDesplazamiento(aperturaTirada, forzarVisibleBorde: false);
        }

        bool ComprobarDisponible()
        {
            if (!signo || !signo.EstaRehecho || !puntoAnclaBorde) return false;
            if (escenaPostal && escenaPostal.Estado == EstadoEscenaPostal.EnCurso) return false;

            MenuDePartida menu = ObtenerMenu();
            if (menu && menu.Abierto) return false;

            CamaraCompuesta cam = ObtenerCamara();
            if (cam && (cam.BloquearInteraccionExterna || cam.EstaEncuadrando || cam.EnPlanoBreve || cam.SaltoPlanoBreveEnEsteFotograma))
                return false;
            // Respeta el encuadre de relectura cuando el jugador está en el área principal del signo.
            if (cam && cam.SignoCercano == signo.Encuadrable)
                return false;

            MovimientoFigura mov = ObtenerMovimiento();
            if (mov && (mov.EstaEnElAire || mov.EstaEnMancha || mov.SuprimirMovimientoPorRescate))
                return false;

            FiguraEterea fig = ObtenerFigura();
            if (!fig) return false;

            Vector3 d = fig.transform.position - puntoAnclaBorde.position;
            d.y = 0f;
            return d.sqrMagnitude <= radioAlcance * radioAlcance;
        }

        void AplicarDesplazamiento(float u, bool forzarVisibleBorde)
        {
            bool mostrarBorde = forzarVisibleBorde
                || (signo && signo.EstaRehecho && (!escenaPostal || escenaPostal.Estado == EstadoEscenaPostal.FinalFijo));
            float uClamped = Mathf.Clamp01(u);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            bool revelar = mostrarBorde && uClamped > 0.06f;

            if (desplazamientoAplicado &&
                mostrarBorde == ultimoMostrarBorde &&
                Mathf.Abs(uClamped - ultimoUDesplazamiento) < 0.0001f &&
                reducir == ultimoReducirBorde &&
                (!revelar || Mathf.Abs(faseSaludo - ultimaFaseSaludoAplicada) < 0.0001f))
                return;

            desplazamientoAplicado = true;
            ultimoMostrarBorde = mostrarBorde;
            ultimoUDesplazamiento = uClamped;
            ultimoReducirBorde = reducir;
            ultimaFaseSaludoAplicada = faseSaludo;

            float s = Mathf.SmoothStep(0f, 1f, uClamped);

            if (bordeDesplazable)
            {
                if (bordeDesplazable.gameObject.activeSelf != mostrarBorde)
                    bordeDesplazable.gameObject.SetActive(mostrarBorde);
                if (mostrarBorde && baseGuardada)
                {
                    bordeDesplazable.localPosition = posBaseBorde + desplazamientoMaximoLocal * s;
                    // Al correrse la cortina hacia el lateral se recoge suavemente en sus pliegues.
                    bordeDesplazable.localScale = new Vector3(Mathf.Lerp(1f, 0.62f, s), 1f, 1f);
                }
            }

            if (puntoAnclaBorde)
            {
                if (!anillaBordeBuscada && bordeDesplazable)
                {
                    anillaBordeBuscada = true;
                    anillaBordeCache = bordeDesplazable.Find("AnillaBordeGesto");
                }
                if (anillaBordeCache)
                    puntoAnclaBorde.position = anillaBordeCache.position;
                else if (baseGuardada)
                    puntoAnclaBorde.localPosition = posBaseAncla + desplazamientoMaximoLocal * s;
            }

            if (elementoOcultoExterior)
            {
                bool revelarReal = mostrarBorde && s > 0.06f;
                if (elementoOcultoExterior.gameObject.activeSelf != revelarReal)
                    elementoOcultoExterior.gameObject.SetActive(revelarReal);
                if (revelarReal)
                    AplicarPoseNina();
            }
        }

        void AplicarPoseNina()
        {
            if (!raizNinaSaludando) return;
            if (esqueletoNina == null)
            {
                esqueletoNina = new EsqueletoPersonaje(raizNinaSaludando);
                objDNinaCache = esqueletoNina.ObtenerTransform("Objeto.D");
                objINinaCache = esqueletoNina.ObtenerTransform("Objeto.I");
                if (objDNinaCache) objDNinaCache.localScale = Vector3.one * 0.001f;
                if (objINinaCache) objINinaCache.localScale = Vector3.one * 0.001f;
            }
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            PoseArticulada pose = GestosMundo3.EvaluarNinaSentadaSaludando(faseSaludo, reducir);
            esqueletoNina.Aplicar(pose, Vector3.zero, Vector3.zero, 0f, 0f);
            GestosMundo3.AplicarIKSaludoNina(esqueletoNina, raizNinaSaludando, faseSaludo, reducir);
        }

        void FijarHilo(bool anclar)
        {
            HiloDeTinta hilo = ObtenerHilo();
            if (!hilo || !puntoAnclaBorde) return;
            if (anclar)
            {
                hilo.AnclaExterna = puntoAnclaBorde.position;
                hilo.AtraccionPunta = null;
                anclandoHilo = true;
                atrayendoHilo = false;
            }
            else
            {
                if (anclandoHilo)
                {
                    hilo.AnclaExterna = null;
                    anclandoHilo = false;
                }
                hilo.AtraccionPunta = puntoAnclaBorde.position;
                atrayendoHilo = true;
            }
        }

        void SoltarHiloSiPropio()
        {
            HiloDeTinta hilo = ObtenerHilo();
            if (!hilo) return;
            if (anclandoHilo)
            {
                hilo.AnclaExterna = null;
                anclandoHilo = false;
            }
            if (atrayendoHilo)
            {
                hilo.AtraccionPunta = null;
                atrayendoHilo = false;
            }
        }

        void ReproducirRoce()
        {
            if (sonidoEnCurso || !clipRoceBorde || !Application.isPlaying) return;
            sonidoEnCurso = true;
            if (!fuente)
            {
                fuente = gameObject.AddComponent<AudioSource>();
                fuente.playOnAwake = false;
                fuente.loop = false;
                fuente.spatialBlend = 0.7f;
                fuente.minDistance = 2f;
                fuente.maxDistance = 12f;
            }
            MemoriaSonido.AsegurarCargado(clipRoceBorde);
            fuente.PlayOneShot(clipRoceBorde, 0.42f * MezcladorDeVolumen.Voces);
        }

        void GuardarBase()
        {
            if (baseGuardada || !bordeDesplazable) return;
            posBaseBorde = bordeDesplazable.localPosition;
            if (puntoAnclaBorde) posBaseAncla = puntoAnclaBorde.localPosition;
            baseGuardada = true;
        }

        CamaraCompuesta ObtenerCamara() => camaraCache ? camaraCache : camaraCache = FindAnyObjectByType<CamaraCompuesta>();
        FiguraEterea ObtenerFigura() => figuraCache ? figuraCache : figuraCache = FindAnyObjectByType<FiguraEterea>();
        MovimientoFigura ObtenerMovimiento() => movimientoCache ? movimientoCache : movimientoCache = FindAnyObjectByType<MovimientoFigura>();
        MenuDePartida ObtenerMenu() => menuCache ? menuCache : menuCache = FindAnyObjectByType<MenuDePartida>();
        HiloDeTinta ObtenerHilo()
        {
            if (hiloCache) return hiloCache;
            FiguraEterea f = ObtenerFigura();
            return hiloCache = f ? f.GetComponentInChildren<HiloDeTinta>(true) : null;
        }
    }
}
