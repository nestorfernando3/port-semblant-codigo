using System;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Continuidad
{
    /// <summary>
    /// Visor liviano de la escena propia <c>CestaRemendada.unity</c> con cámara libre 360°,
    /// control con teclado, ratón y mando, disparo del gesto por uso real (coger, cambiar de lado,
    /// trecho caminado), suspensión por acción de manos, cambio de color/grisalla y estados de la cesta.
    /// </summary>
    public sealed class VisorCestaRemendada : MonoBehaviour
    {
        [SerializeField] GestoDelNudo[] gestos = Array.Empty<GestoDelNudo>();
        [SerializeField] ZonaDeColor zonaColor;
        [SerializeField] Camera camara;
        [SerializeField] float distanciaBase = 3.2f;
        [SerializeField] float alturaObjetivo = 1.02f;

        int indiceEnfocado;
        float yawGrados = 16f;
        float pitchGrados = 10f;
        float distancia = 3.2f;
        bool colorActivo;
        bool suspensionPruebaActiva;

        public int IndiceEnfocado => indiceEnfocado;
        public bool ColorActivo => colorActivo;
        public bool SuspensionPruebaActiva => suspensionPruebaActiva;
        public int CantidadPersonas => gestos != null ? gestos.Length : 0;

        public void Preparar(GestoDelNudo[] listaGestos, ZonaDeColor zona, Camera cam)
        {
            gestos = listaGestos ?? Array.Empty<GestoDelNudo>();
            zonaColor = zona;
            camara = cam;
            distancia = distanciaBase;
            AplicarCamara();
        }

        public void EnfocarPersona(int indice)
        {
            if (gestos == null || gestos.Length == 0) return;
            indiceEnfocado = ((indice % gestos.Length) + gestos.Length) % gestos.Length;
            if (OpcionesDelJuego.ReducirMovimiento && Application.isPlaying)
                FundidoDePapel.Asegurar().PulsoTransicion(0.10f, AplicarCamara);
            else
                AplicarCamara();
        }

        public void DispararGestoActual()
        {
            GestoDelNudo g = Actual();
            if (g) g.NotificarCogerCesta();
        }

        public void CambiarLadoActual()
        {
            GestoDelNudo g = Actual();
            if (g) g.NotificarCambioDeLado();
        }

        public void SimularTrechoActual()
        {
            GestoDelNudo g = Actual();
            if (g) g.NotificarTrechoCaminado(12f);
        }

        public void AlternarSuspensionActual()
        {
            suspensionPruebaActiva = !suspensionPruebaActiva;
            GestoDelNudo g = Actual();
            if (g) g.SuspenderPorAccionDeManos(suspensionPruebaActiva);
        }

        public void AlternarColor()
        {
            colorActivo = !colorActivo;
            if (!zonaColor) return;
            if (colorActivo) zonaColor.Fijar(zonaColor.Total);
            else zonaColor.Retirar();
        }

        public void AvanzarEstadoCestaActual()
        {
            GestoDelNudo g = Actual();
            if (!g || !g.Cesta) return;
            EstadoCestaRemendada siguiente = (EstadoCestaRemendada)(((int)g.Cesta.Estado + 1) % 3);
            g.Cesta.AplicarEstado(siguiente);
        }

        GestoDelNudo Actual()
        {
            if (gestos == null || gestos.Length == 0) return null;
            return gestos[Mathf.Clamp(indiceEnfocado, 0, gestos.Length - 1)];
        }

        void Start()
        {
            if (!camara) camara = Camera.main;
            if (gestos == null || gestos.Length == 0)
                gestos = FindObjectsByType<GestoDelNudo>(FindObjectsSortMode.None);

            for (int i = 0; i < gestos.Length; i++)
            {
                if (!gestos[i]) continue;
                Transform r = gestos[i].RaizEsqueleto;
                if (r.GetComponent<IComportamientoHabitante>() is IComportamientoHabitante comp)
                    comp.FijarEstadoDesdeHabitante(propio: true, inmediato: true);
            }

            distancia = distanciaBase;
            AplicarCamara();
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            float giroX = 0f;
            float giroY = 0f;
            float zoom = 0f;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) giroX -= 75f * dt;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) giroX += 75f * dt;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) giroY += 45f * dt;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) giroY -= 45f * dt;
                if (kb.qKey.isPressed) zoom += 2.2f * dt;
                if (kb.eKey.isPressed) zoom -= 2.2f * dt;

                if (kb.spaceKey.wasPressedThisFrame) DispararGestoActual();
                if (kb.lKey.wasPressedThisFrame) CambiarLadoActual();
                if (kb.tKey.wasPressedThisFrame) SimularTrechoActual();
                if (kb.xKey.wasPressedThisFrame) AlternarSuspensionActual();
                if (kb.tabKey.wasPressedThisFrame) EnfocarPersona(indiceEnfocado + 1);
                if (kb.cKey.wasPressedThisFrame) AlternarColor();
                if (kb.vKey.wasPressedThisFrame) AvanzarEstadoCestaActual();
                if (kb.digit1Key.wasPressedThisFrame) EnfocarPersona(0);
                if (kb.digit2Key.wasPressedThisFrame) EnfocarPersona(1);
                if (kb.digit3Key.wasPressedThisFrame) EnfocarPersona(2);
                if (kb.digit4Key.wasPressedThisFrame) EnfocarPersona(3);
                if (kb.digit5Key.wasPressedThisFrame) EnfocarPersona(4);
            }

            Mouse raton = Mouse.current;
            if (raton != null)
            {
                if (raton.rightButton.isPressed)
                {
                    Vector2 delta = raton.delta.ReadValue();
                    giroX += delta.x * 0.28f;
                    giroY -= delta.y * 0.20f;
                }
                if (raton.leftButton.wasPressedThisFrame)
                    DispararGestoActual();
                float rueda = raton.scroll.ReadValue().y;
                if (Mathf.Abs(rueda) > 0.01f)
                    zoom -= Mathf.Sign(rueda) * 0.35f;
            }

            Gamepad mando = Gamepad.current;
            if (mando != null)
            {
                Vector2 palanca = mando.rightStick.ReadValue();
                if (palanca.sqrMagnitude > 0.02f)
                {
                    giroX += palanca.x * 110f * dt;
                    giroY -= palanca.y * 65f * dt;
                }
                if (mando.buttonSouth.wasPressedThisFrame) DispararGestoActual();
                if (mando.buttonEast.wasPressedThisFrame) CambiarLadoActual();
                if (mando.rightShoulder.wasPressedThisFrame) EnfocarPersona(indiceEnfocado + 1);
                if (mando.leftShoulder.wasPressedThisFrame) EnfocarPersona(indiceEnfocado - 1);
                if (mando.buttonWest.wasPressedThisFrame) AlternarColor();
                if (mando.buttonNorth.wasPressedThisFrame) AvanzarEstadoCestaActual();
            }

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float escalaGiro = reducir ? 0.45f : 1f;
            yawGrados += giroX * escalaGiro;
            pitchGrados = Mathf.Clamp(pitchGrados + giroY * escalaGiro, -12f, 48f);
            distancia = Mathf.Clamp(distancia + zoom, 1.4f, 22f);

            AplicarCamara();
        }

        void AplicarCamara()
        {
            if (!camara || gestos == null || gestos.Length == 0) return;
            GestoDelNudo g = Actual();
            if (!g) return;

            Vector3 centro = g.RaizEsqueleto.position + Vector3.up * alturaObjetivo;
            Quaternion rot = Quaternion.Euler(pitchGrados, yawGrados, 0f);
            Vector3 pos = centro - rot * Vector3.forward * distancia;
            camara.transform.position = pos;
            camara.transform.LookAt(centro);
        }
    }
}
