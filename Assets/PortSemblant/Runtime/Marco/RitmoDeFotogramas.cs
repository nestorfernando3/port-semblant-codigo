using System;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Marco
{
    public enum EstadoDeRitmo
    {
        JuegoActivo = 0,
        MenuAnimado = 1,
        PantallaQuieta = 2,
        SegundoPlano = 3,
    }

    /// <summary>
    /// Controla el ritmo de fotogramas y el comportamiento en segundo plano sin tocar escenas ni mecánicas:
    /// - Por defecto limita el juego a 60 fps en cualquier pantalla (también las de 120 Hz), respetando la
    ///   opción del jugador (30, 60 o frecuencia de la pantalla).
    /// - Reduce el ritmo en título (30 fps) y en pantallas quietas de pausa/menús (15 fps), despertando al
    ///   instante al ritmo activo ante cualquier entrada de ratón, teclado o mando.
    /// - Sin la ventana delante, pausa simulación y sonido (y desactiva <c>Application.runInBackground</c>
    ///   en partida normal, con respaldo de mínimo ritmo a 5 fps) sin perder partida, música ni entrada.
    /// - Nunca interfiere con <c>-ps-medir</c> (sin límite) ni bloquea <c>-ps-consumo</c> ni las pruebas.
    /// </summary>
    public sealed class RitmoDeFotogramas : MonoBehaviour
    {
        public const int FpsSesenta = 60;
        public const int FpsTreinta = 30;
        public const int FpsMenuAnimado = 30;
        public const int FpsPantallaQuieta = 15;
        public const int FpsSegundoPlano = 5;
        public const float VentanaImpulsoEntradaSeg = 0.65f;

        static RitmoDeFotogramas instancia;

        /// <summary>Permite ejercitar el controlador real en pruebas automatizadas sin afectar a otras suites.</summary>
        public static bool PermitirEnPruebas { get; set; }

        GestorDeMundo gestor;
        float proximaBusquedaGestor;
        float tiempoUltimaEntrada = -10f;
        Vector2 ultimaPosRaton;
        bool tienePosRaton;
        bool enSegundoPlano;
        bool focoPerdido;
        bool pausaSistema;
        bool tiempoPausadoPorSegundoPlano;
        bool audioPausadoPorSegundoPlano;
        float escalaTiempoPrevia = 1f;

        EstadoDeRitmo estadoActual = EstadoDeRitmo.JuegoActivo;
        int ultimoVsyncAplicado = int.MinValue;
        int ultimoTargetAplicado = int.MinValue;
        bool ultimoAplicadoValido;

        public static RitmoDeFotogramas Instancia => instancia;
        public EstadoDeRitmo EstadoActual => estadoActual;
        public bool EnSegundoPlano => enSegundoPlano;
        public int UltimoVsyncAplicado => ultimoVsyncAplicado;
        public int UltimoTargetAplicado => ultimoTargetAplicado;
        public bool TiempoPausadoPorSegundoPlano => tiempoPausadoPorSegundoPlano;
        public bool AudioPausadoPorSegundoPlano => audioPausadoPorSegundoPlano;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InicializarAlArrancar()
        {
            AsegurarInstancia();
        }

        public static RitmoDeFotogramas AsegurarInstancia()
        {
            if (instancia) return instancia;
            instancia = FindAnyObjectByType<RitmoDeFotogramas>();
            if (instancia) return instancia;

            var go = new GameObject("RitmoDeFotogramas");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<RitmoDeFotogramas>();
            return instancia;
        }

        /// <summary>
        /// Calcula el par <c>(vSyncCount, targetFrameRate)</c> para la opción del jugador, el estado actual y la
        /// frecuencia de pantalla. Función pura para pruebas deterministas.
        /// En pantalla de 120 Hz, la opción por defecto (60) desactiva VSync fijo (que impondría 120 fps) y
        /// fija <c>targetFrameRate = 60</c> para evitar además saltos a 30 fps bajo ProMotion variable.
        /// </summary>
        public static void CalcularAjuste(
            LimiteFotogramas opcion,
            double frecuenciaPantallaHz,
            EstadoDeRitmo estado,
            out int vsync,
            out int targetFps)
        {
            if (estado == EstadoDeRitmo.SegundoPlano)
            {
                vsync = 0;
                targetFps = FpsSegundoPlano;
                return;
            }

            int fpsJuego = opcion switch
            {
                LimiteFotogramas.Treinta => FpsTreinta,
                LimiteFotogramas.Pantalla => 0,
                _ => FpsSesenta,
            };

            if (estado == EstadoDeRitmo.PantallaQuieta)
            {
                vsync = 0;
                targetFps = fpsJuego > 0 ? Mathf.Min(fpsJuego, FpsPantallaQuieta) : FpsPantallaQuieta;
                return;
            }

            if (estado == EstadoDeRitmo.MenuAnimado)
            {
                int meta = fpsJuego > 0 ? Mathf.Min(fpsJuego, FpsMenuAnimado) : FpsMenuAnimado;
                vsync = 0;
                targetFps = meta;
                return;
            }

            // JuegoActivo
            if (opcion == LimiteFotogramas.Pantalla)
            {
                vsync = 1;
                targetFps = -1;
                return;
            }

            // Si la pantalla ya funciona a la frecuencia objetivo (p. ej. 60 Hz para 60 fps), vSync=1 sincroniza sin deriva.
            if (fpsJuego == FpsSesenta && frecuenciaPantallaHz >= 57.0 && frecuenciaPantallaHz <= 63.0)
            {
                vsync = 1;
                targetFps = -1;
                return;
            }

            // En pantallas de alta frecuencia (120 Hz, 144 Hz, ProMotion) o límite de 30 fps:
            // vSync=0 + targetFrameRate aplica el tope exacto sin quedar atrapado a 120 Hz ni dividirse en ProMotion.
            vsync = 0;
            targetFps = fpsJuego;
        }

        public static bool DebeEjecutarseEnSegundoPlanoSistema() =>
            Application.isBatchMode
            || MedirAplicacion.EstaActivo
            || (!PermitirEnPruebas && MenuDePartida.EsEjecucionDePruebasAutomatizadas());

        public static bool DebeControlarRitmo()
        {
            if (MedirAplicacion.EsMedidaSinLimite) return false;
            if (PermitirEnPruebas) return true;
            if (MedirAplicacion.EsModoConsumo) return true;
            if (Application.isBatchMode || MenuDePartida.EsEjecucionDePruebasAutomatizadas()) return false;
            return true;
        }

        public static void AplicarDesdeOpciones()
        {
            if (instancia)
                instancia.AplicarAhora(forzar: true);
            else if (DebeControlarRitmo())
            {
                CalcularAjuste(
                    OpcionesDelJuego.LimiteDeFotogramas,
                    ObtenerFrecuenciaPantallaHz(),
                    EstadoDeRitmo.JuegoActivo,
                    out int vsync,
                    out int target);
                QualitySettings.vSyncCount = vsync;
                Application.targetFrameRate = target;
            }
        }

        public static double ObtenerFrecuenciaPantallaHz()
        {
            double hz = Screen.currentResolution.refreshRateRatio.value;
            return hz > 1.0 && !double.IsNaN(hz) && !double.IsInfinity(hz) ? hz : 60.0;
        }

        void Awake()
        {
            if (instancia && instancia != this)
            {
                Destroy(gameObject);
                return;
            }
            instancia = this;
            SincronizarPoliticaSegundoPlano();
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiar += AlCambiarOpciones;
            SincronizarPoliticaSegundoPlano();
            AplicarAhora(forzar: true);
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            RestaurarTrasSegundoPlano();
        }

        void OnDestroy()
        {
            RestaurarTrasSegundoPlano();
            if (instancia == this) instancia = null;
        }

        void AlCambiarOpciones() => AplicarAhora(forzar: true);

        public void SincronizarPoliticaSegundoPlano()
        {
            if (MedirAplicacion.EsMedidaSinLimite) return;
            if (!PermitirEnPruebas && (Application.isBatchMode || MenuDePartida.EsEjecucionDePruebasAutomatizadas()))
                return;

            // En partida real, desactivar runInBackground deja que macOS suspenda el bucle al pasar a otra ventana.
            // En -ps-medir, -ps-consumo y pruebas automáticas se mantiene activo para no detener ejecuciones desatendidas.
            Application.runInBackground = DebeEjecutarseEnSegundoPlanoSistema();
        }

        void OnApplicationFocus(bool tieneFoco)
        {
            if (MedirAplicacion.EstaActivo) return;
            if (!PermitirEnPruebas && (Application.isBatchMode || MenuDePartida.EsEjecucionDePruebasAutomatizadas()))
                return;

            focoPerdido = !tieneFoco;
            ActualizarEstadoSegundoPlano();
        }

        void OnApplicationPause(bool enPausa)
        {
            if (MedirAplicacion.EstaActivo) return;
            if (!PermitirEnPruebas && (Application.isBatchMode || MenuDePartida.EsEjecucionDePruebasAutomatizadas()))
                return;

            pausaSistema = enPausa;
            ActualizarEstadoSegundoPlano();
        }

        /// <summary>Permite a las pruebas simular pérdida y recuperación de foco sin cambiar la ventana real del SO.</summary>
        public void SimularFocoParaPruebas(bool tieneFoco)
        {
            focoPerdido = !tieneFoco;
            pausaSistema = false;
            ActualizarEstadoSegundoPlano();
        }

        void ActualizarEstadoSegundoPlano()
        {
            bool nuevo = focoPerdido || pausaSistema;
            if (nuevo == enSegundoPlano)
            {
                AplicarAhora(forzar: false);
                return;
            }

            enSegundoPlano = nuevo;
            if (enSegundoPlano)
            {
                if (!tiempoPausadoPorSegundoPlano && Time.timeScale > 0f)
                {
                    escalaTiempoPrevia = Time.timeScale;
                    Time.timeScale = 0f;
                    tiempoPausadoPorSegundoPlano = true;
                }
                if (!audioPausadoPorSegundoPlano && !AudioListener.pause)
                {
                    AudioListener.pause = true;
                    audioPausadoPorSegundoPlano = true;
                }
                if (gestor)
                {
                    gestor.Controlador?.CancelarTrazoActivo();
                    gestor.RegresoActivo?.ActoFinal?.CancelarTrazoActivo();
                }
            }
            else
            {
                RestaurarTrasSegundoPlano();
                tiempoUltimaEntrada = Time.unscaledTime;
            }

            AplicarAhora(forzar: true);
        }

        void RestaurarTrasSegundoPlano()
        {
            if (tiempoPausadoPorSegundoPlano)
            {
                Time.timeScale = escalaTiempoPrevia > 0f ? escalaTiempoPrevia : 1f;
                tiempoPausadoPorSegundoPlano = false;
            }
            if (audioPausadoPorSegundoPlano)
            {
                AudioListener.pause = false;
                audioPausadoPorSegundoPlano = false;
            }
        }

        void Update()
        {
            if (!DebeControlarRitmo()) return;

            if (!gestor && Time.unscaledTime >= proximaBusquedaGestor)
            {
                proximaBusquedaGestor = Time.unscaledTime + 0.5f;
                gestor = FindAnyObjectByType<GestorDeMundo>();
            }

            if (!enSegundoPlano && DetectarEntradaReciente())
                tiempoUltimaEntrada = Time.unscaledTime;

            AplicarAhora(forzar: false);
        }

        public void NotificarEntrada()
        {
            tiempoUltimaEntrada = Time.unscaledTime;
            AplicarAhora(forzar: false);
        }

        public void AplicarAhora(bool forzar)
        {
            if (!DebeControlarRitmo()) return;

            EstadoDeRitmo nuevoEstado = ResolverEstadoActual();
            CalcularAjuste(
                OpcionesDelJuego.LimiteDeFotogramas,
                ObtenerFrecuenciaPantallaHz(),
                nuevoEstado,
                out int vsync,
                out int target);

            estadoActual = nuevoEstado;
            if (!forzar && ultimoAplicadoValido && vsync == ultimoVsyncAplicado && target == ultimoTargetAplicado)
                return;

            ultimoVsyncAplicado = vsync;
            ultimoTargetAplicado = target;
            ultimoAplicadoValido = true;

            if (QualitySettings.vSyncCount != vsync)
                QualitySettings.vSyncCount = vsync;
            if (Application.targetFrameRate != target)
                Application.targetFrameRate = target;
        }

        EstadoDeRitmo ResolverEstadoActual()
        {
            if (enSegundoPlano) return EstadoDeRitmo.SegundoPlano;
            if (PantallaDeCarga.BloqueandoEntrada) return EstadoDeRitmo.JuegoActivo;

            bool impulsoEntrada = !MedirAplicacion.EsModoConsumo
                && (Time.unscaledTime - tiempoUltimaEntrada) < VentanaImpulsoEntradaSeg;

            if (gestor)
            {
                if (gestor.Menu && gestor.Menu.Abierto)
                {
                    PantallaMenu p = gestor.Menu.PantallaActual;
                    if (p == PantallaMenu.Creditos) return EstadoDeRitmo.JuegoActivo;
                    if (impulsoEntrada) return EstadoDeRitmo.JuegoActivo;
                    if (p == PantallaMenu.Titulo) return EstadoDeRitmo.MenuAnimado;
                    return EstadoDeRitmo.PantallaQuieta;
                }

                if (gestor.Vinetas && gestor.Vinetas.Activa)
                {
                    if (impulsoEntrada || gestor.Vinetas.ProgresoSalto > 0.001f)
                        return EstadoDeRitmo.JuegoActivo;
                    return EstadoDeRitmo.PantallaQuieta;
                }
            }

            return EstadoDeRitmo.JuegoActivo;
        }

        bool DetectarEntradaReciente()
        {
            Mouse raton = Mouse.current;
            if (raton != null)
            {
                Vector2 pos = raton.position.ReadValue();
                if (!tienePosRaton)
                {
                    ultimaPosRaton = pos;
                    tienePosRaton = true;
                }
                else if ((pos - ultimaPosRaton).sqrMagnitude > 0.25f)
                {
                    ultimaPosRaton = pos;
                    return true;
                }
                if (raton.scroll.ReadValue().sqrMagnitude > 0.01f
                    || raton.leftButton.isPressed
                    || raton.rightButton.isPressed
                    || raton.middleButton.isPressed)
                {
                    return true;
                }
            }

            Keyboard teclado = Keyboard.current;
            if (teclado != null && teclado.anyKey.isPressed)
                return true;

            Gamepad mando = Gamepad.current;
            if (mando != null)
            {
                if (mando.leftStick.ReadValue().sqrMagnitude > 0.02f
                    || mando.rightStick.ReadValue().sqrMagnitude > 0.02f
                    || mando.dpad.ReadValue().sqrMagnitude > 0.02f
                    || mando.buttonSouth.isPressed
                    || mando.buttonEast.isPressed
                    || mando.buttonWest.isPressed
                    || mando.buttonNorth.isPressed
                    || mando.startButton.isPressed
                    || mando.selectButton.isPressed
                    || mando.leftShoulder.isPressed
                    || mando.rightShoulder.isPressed)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
