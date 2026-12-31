using System;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PortSemblant.Comun
{
    /// <summary>
    /// Control unificado de la línea de tinta para los barrios que se juegan caminando.
    /// Escucha el botón principal (<see cref="AccionControl.Encuadrar"/> más clic izquierdo), el botón secundario
    /// (<see cref="AccionControl.SoltarDibujo"/>) y la cancelación (<see cref="AccionControl.CancelarTrazo"/> más clic derecho).
    /// Respeta controles reasignados, teclado y mando, modo mantener o alternar (<see cref="OpcionesDelJuego.AlternarTrazado"/>)
    /// y se limpia al pausar o al desconectar el mando.
    /// </summary>
    public sealed class ControlDeLinea : IDisposable
    {
        InputAction accionPrincipal;
        InputAction accionSecundaria;
        InputAction accionCancelar;

        bool activo;
        bool desechado;
        bool sostenidaActiva;
        bool usaMando;
        bool pulsoEsteFotograma;
        bool soltoEsteFotograma;
        bool manteniendoAhora;
        bool inicioSostenidaEsteFotograma;
        bool finSostenidaEsteFotograma;
        bool pulsoSecundarioEsteFotograma;
        bool pulsoCancelarEsteFotograma;

        public bool Activo => activo;
        public bool SostenidaActiva => sostenidaActiva;
        public bool PulsoEsteFotograma => pulsoEsteFotograma;
        public bool SoltoEsteFotograma => soltoEsteFotograma;
        public bool ManteniendoAhora => manteniendoAhora;
        public bool InicioSostenidaEsteFotograma => inicioSostenidaEsteFotograma;
        public bool FinSostenidaEsteFotograma => finSostenidaEsteFotograma;
        public bool PulsoSecundarioEsteFotograma => pulsoSecundarioEsteFotograma;
        public bool PulsoCancelarEsteFotograma => pulsoCancelarEsteFotograma;
        public bool UsaMando => usaMando;

        public void Habilitar()
        {
            if (desechado) return;
            if (activo) return;
            activo = true;
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            OpcionesDelJuego.AlCambiarControles += ReconstruirAcciones;
            InputSystem.onDeviceChange -= AlCambiarDispositivo;
            InputSystem.onDeviceChange += AlCambiarDispositivo;
            ReconstruirAcciones();
        }

        public void Deshabilitar()
        {
            if (!activo) return;
            activo = false;
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            InputSystem.onDeviceChange -= AlCambiarDispositivo;
            CancelarAccionSostenida();
            LiberarAcciones();
        }

        public void Dispose()
        {
            if (desechado) return;
            Deshabilitar();
            desechado = true;
        }

        public void CancelarAccionSostenida()
        {
            sostenidaActiva = false;
            pulsoEsteFotograma = false;
            soltoEsteFotograma = false;
            manteniendoAhora = false;
            inicioSostenidaEsteFotograma = false;
            finSostenidaEsteFotograma = false;
            pulsoSecundarioEsteFotograma = false;
            pulsoCancelarEsteFotograma = false;
        }

        /// <summary>Lee el estado de entrada del fotograma actual y construye la solicitud para el barrio.</summary>
        public SolicitudAccionDeLinea LeerFotograma(
            AccionDeLinea accionSugerida,
            CapacidadesDeLinea capacidades,
            bool bloqueado,
            bool cursorCapturado = false)
        {
            usaMando = EtiquetasDeGuia.DetectarMando(usaMando);
            if (!activo || bloqueado)
                return ProcesarEstadoSimulado(
                    accionSugerida,
                    capacidades,
                    pulso: false,
                    mantenido: false,
                    solto: false,
                    secundario: false,
                    cancelar: false,
                    alternarTrazado: OpcionesDelJuego.AlternarTrazado,
                    bloqueado: true,
                    usaMandoActual: usaMando);

            bool pulsoCrudo = accionPrincipal != null && accionPrincipal.WasPressedThisFrame();
            bool solto = accionPrincipal != null && accionPrincipal.WasReleasedThisFrame();
            bool mantenidoCrudo = accionPrincipal != null && accionPrincipal.IsPressed();
            bool secundario = accionSecundaria != null && accionSecundaria.WasPressedThisFrame();
            bool cancelarCrudo = accionCancelar != null && accionCancelar.WasPressedThisFrame();

            bool esRatonPrincipal = (pulsoCrudo || mantenidoCrudo) && accionPrincipal.activeControl?.device is Mouse;
            bool esRatonCancelar = cancelarCrudo && accionCancelar.activeControl?.device is Mouse;
            bool ignorarRaton = !cursorCapturado && (esRatonPrincipal || esRatonCancelar)
                && EventSystem.current && EventSystem.current.IsPointerOverGameObject();

            bool pulso = pulsoCrudo && !(esRatonPrincipal && ignorarRaton);
            bool mantenido = mantenidoCrudo && !(esRatonPrincipal && ignorarRaton);
            bool cancelar = cancelarCrudo && !(esRatonCancelar && ignorarRaton);

            if (pulso && accionPrincipal?.activeControl?.device is Gamepad) usaMando = true;
            else if (pulso && accionPrincipal?.activeControl?.device is Keyboard or Mouse) usaMando = false;

            return ProcesarEstadoSimulado(
                accionSugerida,
                capacidades,
                pulso,
                mantenido,
                solto,
                secundario,
                cancelar,
                OpcionesDelJuego.AlternarTrazado,
                bloqueado: false,
                usaMandoActual: usaMando);
        }

        /// <summary>
        /// Evalúa un paso de entrada puro (mantener o alternar, bloqueo y cancelación) sin requerir dispositivos físicos.
        /// </summary>
        public SolicitudAccionDeLinea ProcesarEstadoSimulado(
            AccionDeLinea accionSugerida,
            CapacidadesDeLinea capacidades,
            bool pulso,
            bool mantenido,
            bool solto,
            bool secundario,
            bool cancelar,
            bool alternarTrazado,
            bool bloqueado,
            bool usaMandoActual = false)
        {
            usaMando = usaMandoActual;
            bool previa = sostenidaActiva;

            if (bloqueado)
            {
                sostenidaActiva = false;
                pulsoEsteFotograma = false;
                soltoEsteFotograma = false;
                manteniendoAhora = false;
                pulsoSecundarioEsteFotograma = false;
                pulsoCancelarEsteFotograma = false;
                inicioSostenidaEsteFotograma = false;
                finSostenidaEsteFotograma = previa;
            }
            else
            {
                pulsoEsteFotograma = pulso;
                soltoEsteFotograma = solto;
                manteniendoAhora = mantenido;
                pulsoSecundarioEsteFotograma = secundario;
                pulsoCancelarEsteFotograma = cancelar;

                if (alternarTrazado)
                {
                    if (cancelar || secundario)
                        sostenidaActiva = false;
                    else if (pulso)
                        sostenidaActiva = !sostenidaActiva;
                }
                else
                {
                    if (cancelar || secundario)
                        sostenidaActiva = false;
                    else
                        sostenidaActiva = mantenido || (pulso && !solto);
                }

                inicioSostenidaEsteFotograma = !previa && sostenidaActiva;
                finSostenidaEsteFotograma = previa && !sostenidaActiva;
            }

            return new SolicitudAccionDeLinea(
                accionSugerida,
                capacidades,
                pulsoEsteFotograma,
                soltoEsteFotograma,
                sostenidaActiva,
                inicioSostenidaEsteFotograma,
                finSostenidaEsteFotograma,
                pulsoSecundarioEsteFotograma,
                pulsoCancelarEsteFotograma,
                usaMando);
        }

        public void ReconstruirAcciones()
        {
            LiberarAcciones();
            if (!activo || desechado) return;

            OpcionesDelJuego.AsegurarInicializado();
            MapaDeControles mapa = OpcionesDelJuego.Controles;

            string rutaTec = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado);
            string rutaMan = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Mando);
            string rutaSecTec = mapa.ObtenerRuta(AccionControl.SoltarDibujo, DispositivoControl.Teclado);
            string rutaSecMan = mapa.ObtenerRuta(AccionControl.SoltarDibujo, DispositivoControl.Mando);
            string rutaCanTec = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Teclado);
            string rutaCanMan = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Mando);

            accionPrincipal = new InputAction("LineaAccionPrincipal", InputActionType.Button);
            accionPrincipal.AddBinding(string.IsNullOrWhiteSpace(rutaTec) ? "<Keyboard>/e" : rutaTec);
            accionPrincipal.AddBinding(string.IsNullOrWhiteSpace(rutaMan) ? "<Gamepad>/buttonSouth" : rutaMan);
            accionPrincipal.AddBinding("<Mouse>/leftButton");

            accionSecundaria = new InputAction("LineaAccionSecundaria", InputActionType.Button);
            accionSecundaria.AddBinding(string.IsNullOrWhiteSpace(rutaSecTec) ? "<Keyboard>/q" : rutaSecTec);
            accionSecundaria.AddBinding(string.IsNullOrWhiteSpace(rutaSecMan) ? "<Gamepad>/dpad/down" : rutaSecMan);

            accionCancelar = new InputAction("LineaAccionCancelar", InputActionType.Button);
            accionCancelar.AddBinding("<Mouse>/rightButton");
            if (!string.IsNullOrWhiteSpace(rutaCanTec)) accionCancelar.AddBinding(rutaCanTec);
            if (!string.IsNullOrWhiteSpace(rutaCanMan)) accionCancelar.AddBinding(rutaCanMan);

            accionPrincipal.Enable();
            accionSecundaria.Enable();
            accionCancelar.Enable();
        }

        void AlCambiarDispositivo(InputDevice dispositivo, InputDeviceChange cambio)
        {
            if (dispositivo is not Gamepad) return;
            if (cambio != InputDeviceChange.Removed && cambio != InputDeviceChange.Disconnected) return;
            sostenidaActiva = false;
        }

        void LiberarAcciones()
        {
            if (accionPrincipal != null)
            {
                accionPrincipal.Disable();
                accionPrincipal.Dispose();
                accionPrincipal = null;
            }
            if (accionSecundaria != null)
            {
                accionSecundaria.Disable();
                accionSecundaria.Dispose();
                accionSecundaria = null;
            }
            if (accionCancelar != null)
            {
                accionCancelar.Disable();
                accionCancelar.Dispose();
                accionCancelar = null;
            }
        }
    }
}
