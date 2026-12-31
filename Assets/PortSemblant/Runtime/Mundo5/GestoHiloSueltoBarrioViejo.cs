using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PortSemblant.Mundos
{
    public enum EstadoGestoHilo
    {
        Reposo,
        IntervaloSuelto,
        Respondiendo,
        Resuelto,
        Retrayendo,
    }

    public enum RespuestaHiloSuelto
    {
        Ninguna = -1,
        CompletarOnda = 0,
        RechazarRitmo = 1,
        CompletarTecho = 2,
        Esperar = 3,
        SeguirConOtroRitmo = 4,
        CompletarDobleArco = 5,
    }

    /// <summary>
    /// Gesto jugable pequeño, aislado y reversible del Barrio Viejo (Mundo 5):
    /// junto a un poste de la plaza nocturna, la figura puede dejar un intervalo suelto del hilo de tinta
    /// con teclado, ratón o mando. La vecina del barrio responde por su cuenta y nunca obedece a la figura:
    /// unas veces completa el intervalo con figuras distintas y otras rechaza el ritmo, espera en silencio
    /// sin tocar el hilo o sigue aparte con su propio ritmo separado. Si la figura no suelta, no ocurre nada.
    /// No se guarda en la partida ni en opciones y puede desactivarse sin afectar al resto de la escena.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class GestoHiloSueltoBarrioViejo : MonoBehaviour
    {
        public const int CantidadVariaciones = 4;
        public const int CantidadRespuestas = 6;
        const int PuntosIntervaloSuelto = 8;
        const int TotalPuntosCompletado = 24;
        const int PuntosOtroRitmo = 14;

        [SerializeField] SignoEnEscena signoCasa;
        [SerializeField] EscenaDeCasaBarrioViejo escenaCasa;
        [SerializeField] Transform puntoAnclaPoste;
        [SerializeField] Transform raizVecinaHilo;
        [SerializeField] float radioAlcance = 3.8f;
        [SerializeField] float radioRetiroAutomatico = 5.8f;
        [SerializeField] float esperaAutonoma = 0.50f;
        [SerializeField] float duracionRespuesta = 0.85f;
        [SerializeField] float duracionPermanencia = 2.40f;
        [SerializeField] float duracionRetirar = 0.45f;
        [SerializeField] AudioClip clipSoltar;
        [SerializeField] AudioClip[] clipsVariacion = Array.Empty<AudioClip>();

        InputAction accionSoltarTecladoMando;
        InputAction accionCancelar;
        AudioSource fuente;
        CamaraCompuesta camaraCache;
        FiguraEterea figuraCache;
        MovimientoFigura movimientoCache;
        HiloDeTinta hiloCache;
        MenuDePartida menuCache;
        EsqueletoPersonaje esqueletoVecina;

        LineRenderer lineaHilo;
        LineRenderer lineaOtroRitmo;
        Material matLinea;
        readonly Vector3[] puntosActuales = new Vector3[TotalPuntosCompletado];
        readonly Vector3[] puntosOtroRitmo = new Vector3[PuntosOtroRitmo];
        int cantidadPuntosActuales;
        int cantidadPuntosOtroRitmo;

        EstadoGestoHilo estado = EstadoGestoHilo.Reposo;
        RespuestaHiloSuelto respuestaActual = RespuestaHiloSuelto.Ninguna;
        float tiempoEstado;
        float tiempoInterno;
        int ultimoIndiceUsado = -1;
        int vecesRespondido;
        int vecesCompletado;
        int vecesSinCompletar;
        int sonidosReproducidos;
        float distanciaManoAlHilo = -1f;
        bool atrayendoHilo;
        bool fijadoPorCaptura;
        bool pulsoSoltarPendiente;
        bool pulsoCancelarPendiente;
        Vector3 posBaseVecina;
        Quaternion rotBaseVecina;
        bool baseGuardada;

        readonly List<RespuestaHiloSuelto> historialRespuestas = new();
        readonly HashSet<AudioClip> clipsRetenidos = new();

        public EstadoGestoHilo Estado => estado;
        public RespuestaHiloSuelto RespuestaActual => respuestaActual;
        public bool Disponible => ComprobarDisponible();
        public bool IntervaloSueltoActivo => estado != EstadoGestoHilo.Reposo;
        public bool IntervaloCompletado => estado == EstadoGestoHilo.Resuelto && RespuestaCompletaIntervalo(respuestaActual);
        public bool TieneRitmoPropioSeparado =>
            respuestaActual == RespuestaHiloSuelto.SeguirConOtroRitmo && cantidadPuntosOtroRitmo >= 2;
        public int IndiceVariacionActual => (int)respuestaActual;
        public int VecesRespondido => vecesRespondido;
        public int VecesCompletado => vecesCompletado;
        public int VecesSinCompletar => vecesSinCompletar;
        public int SonidosReproducidos => sonidosReproducidos;
        public float DistanciaManoAlHilo => distanciaManoAlHilo;
        public IReadOnlyList<RespuestaHiloSuelto> HistorialRespuestas => historialRespuestas;
        public Vector3 PuntoPosteMundo => puntoAnclaPoste ? puntoAnclaPoste.position : transform.position;
        public Transform RaizVecinaHilo => raizVecinaHilo;

        public static bool RespuestaCompletaIntervalo(RespuestaHiloSuelto r) =>
            r == RespuestaHiloSuelto.CompletarOnda
            || r == RespuestaHiloSuelto.CompletarTecho
            || r == RespuestaHiloSuelto.CompletarDobleArco;

        public bool TodosLosClipsSonValidos
        {
            get
            {
                if (!ClipValido(clipSoltar)) return false;
                if (clipsVariacion == null || clipsVariacion.Length < CantidadVariaciones) return false;
                for (int i = 0; i < CantidadVariaciones; i++)
                    if (!ClipValido(clipsVariacion[i])) return false;
                return true;
            }
        }

        static bool ClipValido(AudioClip c) => c && c.length > 0.01f;

        public void Preparar(
            SignoEnEscena signo,
            EscenaDeCasaBarrioViejo escena,
            Transform anclaPoste,
            Transform vecina,
            AudioClip soltar,
            AudioClip[] variaciones)
        {
            signoCasa = signo;
            escenaCasa = escena;
            puntoAnclaPoste = anclaPoste;
            raizVecinaHilo = vecina;
            clipSoltar = soltar;
            clipsVariacion = variaciones ?? Array.Empty<AudioClip>();
            baseGuardada = false;
            GuardarBase();
        }

        /// <summary>Devuelve una copia del trazo del poste (solo 8 puntos si el intervalo quedó sin completar).</summary>
        public Vector3[] ObtenerPuntosTrazoActual()
        {
            var copia = new Vector3[cantidadPuntosActuales];
            Array.Copy(puntosActuales, copia, cantidadPuntosActuales);
            return copia;
        }

        /// <summary>Devuelve el trazo independiente que marca la vecina al seguir con otro ritmo.</summary>
        public Vector3[] ObtenerPuntosOtroRitmoActual()
        {
            var copia = new Vector3[cantidadPuntosOtroRitmo];
            Array.Copy(puntosOtroRitmo, copia, cantidadPuntosOtroRitmo);
            return copia;
        }

        /// <summary>Coloca una respuesta concreta lista para capturas sin guardar nada.</summary>
        public void FijarEstadoParaCaptura(RespuestaHiloSuelto respuesta, float avance, bool mantenerEnUpdate = false)
        {
            GuardarBase();
            fijadoPorCaptura = mantenerEnUpdate;
            respuestaActual = respuesta;
            estado = avance <= 0.01f ? EstadoGestoHilo.IntervaloSuelto : EstadoGestoHilo.Resuelto;
            tiempoEstado = 0.5f;
            AsegurarLineas();
            ActualizarGeometriaYVecina(Mathf.Clamp01(avance), 1f);
        }

        public void FijarEstadoParaCaptura(int indiceRespuesta, float avance, bool mantenerEnUpdate = false)
        {
            int norm = ((indiceRespuesta % CantidadRespuestas) + CantidadRespuestas) % CantidadRespuestas;
            FijarEstadoParaCaptura((RespuestaHiloSuelto)norm, avance, mantenerEnUpdate);
        }

        /// <summary>Cancela de inmediato cualquier intervalo suelto y devuelve el poste al reposo.</summary>
        public void RestablecerAReposo()
        {
            fijadoPorCaptura = false;
            estado = EstadoGestoHilo.Reposo;
            respuestaActual = RespuestaHiloSuelto.Ninguna;
            tiempoEstado = 0f;
            cantidadPuntosActuales = 0;
            cantidadPuntosOtroRitmo = 0;
            distanciaManoAlHilo = -1f;
            if (lineaHilo) lineaHilo.enabled = false;
            if (lineaOtroRitmo) lineaOtroRitmo.enabled = false;
            SoltarAtraccionHilo();
            AplicarPoseVecina(0f, null, 0f);
        }

        void Awake()
        {
            GuardarBase();
            if (raizVecinaHilo) OrigenEstable.Fijar(raizVecinaHilo.gameObject);
            ReconstruirAcciones();
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAcciones;
            ReconstruirAcciones();
            accionSoltarTecladoMando?.Enable();
            accionCancelar?.Enable();
            RetenerSonidos();
            AplicarPoseVecina(0f, null, 0f);
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            accionSoltarTecladoMando?.Disable();
            accionCancelar?.Disable();
            SoltarAtraccionHilo();
            LiberarSonidos();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            accionSoltarTecladoMando?.Dispose();
            accionCancelar?.Dispose();
            if (matLinea) Destroy(matLinea);
        }

        void ReconstruirAcciones()
        {
            bool activar = isActiveAndEnabled || (accionSoltarTecladoMando != null && accionSoltarTecladoMando.enabled);
            accionSoltarTecladoMando?.Disable();
            accionSoltarTecladoMando?.Dispose();
            accionCancelar?.Disable();
            accionCancelar?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string tec = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado);
            string man = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Mando);

            accionSoltarTecladoMando = new InputAction("SoltarIntervaloHilo", InputActionType.Button);
            accionSoltarTecladoMando.AddBinding(string.IsNullOrEmpty(tec) ? "<Keyboard>/e" : tec);
            accionSoltarTecladoMando.AddBinding(string.IsNullOrEmpty(man) ? "<Gamepad>/buttonSouth" : man);
            accionSoltarTecladoMando.performed += _ => pulsoSoltarPendiente = true;

            string cancTec = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Teclado);
            string cancMan = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Mando);
            string salirMan = mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Mando);
            accionCancelar = new InputAction("CancelarIntervaloHilo", InputActionType.Button);
            if (!string.IsNullOrEmpty(cancTec)) accionCancelar.AddBinding(cancTec);
            if (!string.IsNullOrEmpty(cancMan)) accionCancelar.AddBinding(cancMan);
            if (!string.IsNullOrEmpty(salirMan) && !string.Equals(salirMan, cancMan, StringComparison.OrdinalIgnoreCase))
                accionCancelar.AddBinding(salirMan);
            accionCancelar.performed += _ => pulsoCancelarPendiente = true;

            if (activar)
            {
                accionSoltarTecladoMando.Enable();
                accionCancelar.Enable();
            }
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            GuardarBase();
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            tiempoInterno += dt;

            if (fijadoPorCaptura)
            {
                ActualizarGeometriaYVecina(estado == EstadoGestoHilo.IntervaloSuelto ? 0f : 1f, 1f);
                return;
            }

            bool disp = ComprobarDisponible();
            if (disp && estado == EstadoGestoHilo.Reposo)
                AtraerHiloHaciaPoste();
            else
                SoltarAtraccionHilo();

            bool punteroEnUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool pulsoRaton = disp && !punteroEnUi && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool pulsoAccion = disp && (pulsoSoltarPendiente
                || (accionSoltarTecladoMando != null && accionSoltarTecladoMando.WasPressedThisFrame())
                || pulsoRaton);
            bool pulsoCancelar = disp && estado != EstadoGestoHilo.Reposo
                && (pulsoCancelarPendiente || (accionCancelar != null && accionCancelar.WasPressedThisFrame()));
            pulsoSoltarPendiente = false;
            pulsoCancelarPendiente = false;

            if (pulsoCancelar)
            {
                IniciarRetiro();
            }
            else if (pulsoAccion)
            {
                if (estado == EstadoGestoHilo.Reposo || estado == EstadoGestoHilo.Retrayendo)
                    SoltarIntervalo();
                else
                    IniciarRetiro();
            }

            if (estado != EstadoGestoHilo.Reposo && estado != EstadoGestoHilo.Retrayendo && FiguraDemasiadoLejos())
                IniciarRetiro();

            AvanzarMaquinaEstados(dt);
        }

        void SoltarIntervalo()
        {
            estado = EstadoGestoHilo.IntervaloSuelto;
            tiempoEstado = 0f;
            respuestaActual = ElegirSiguienteRespuestaDistinta();
            AsegurarLineas();
            ReproducirSonido(clipSoltar, 0.56f);
            ActualizarGeometriaYVecina(0f, 1f);
        }

        void IniciarRetiro()
        {
            if (estado == EstadoGestoHilo.Reposo || estado == EstadoGestoHilo.Retrayendo) return;
            estado = EstadoGestoHilo.Retrayendo;
            tiempoEstado = 0f;
        }

        static readonly int IdImpreso = Shader.PropertyToID("_Impreso");
        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");
        static readonly int IdPulso = Shader.PropertyToID("_Pulso");
        static readonly int IdFiloPapel = Shader.PropertyToID("_FiloPapel");
        bool poseReposoAplicada;
        bool ultimoReducirReposo;
        float ultimaOpacidadMatLinea = -1f;
        bool constantesMatLineaFijadas;
        Transform objDVecinaCache;
        Transform objIVecinaCache;
        Transform brazoDVecinaCache;
        Transform antebrazoDVecinaCache;
        Transform brazoIVecinaCache;
        Transform antebrazoIVecinaCache;
        Camera camaraRealCache;

        void AvanzarMaquinaEstados(float dt)
        {
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            tiempoEstado += dt;

            switch (estado)
            {
                case EstadoGestoHilo.Reposo:
                    cantidadPuntosActuales = 0;
                    cantidadPuntosOtroRitmo = 0;
                    if (lineaHilo && lineaHilo.enabled) lineaHilo.enabled = false;
                    if (lineaOtroRitmo && lineaOtroRitmo.enabled) lineaOtroRitmo.enabled = false;
                    if (reducir)
                    {
                        if (!poseReposoAplicada || !ultimoReducirReposo)
                        {
                            AplicarPoseVecina(0f, null, 0f);
                            poseReposoAplicada = true;
                            ultimoReducirReposo = true;
                        }
                    }
                    else
                    {
                        poseReposoAplicada = false;
                        ultimoReducirReposo = false;
                        if (!camaraRealCache || !camaraRealCache.isActiveAndEnabled)
                        {
                            CamaraCompuesta cc = ObtenerCamara();
                            camaraRealCache = cc ? cc.GetComponent<Camera>() : Camera.main;
                        }
                        if (!camaraRealCache || !raizVecinaHilo || (camaraRealCache.transform.position - raizVecinaHilo.position).sqrMagnitude <= 42f * 42f)
                            AplicarPoseVecina(0f, null, 0f);
                    }
                    break;

                case EstadoGestoHilo.IntervaloSuelto:
                    poseReposoAplicada = false;
                    ActualizarGeometriaYVecina(0f, 1f);
                    float espera = reducir ? 0.16f : esperaAutonoma;
                    if (tiempoEstado >= espera)
                    {
                        estado = EstadoGestoHilo.Respondiendo;
                        tiempoEstado = 0f;
                        ReproducirSonidoDeRespuesta(respuestaActual);
                    }
                    break;

                case EstadoGestoHilo.Respondiendo:
                    float durResp = reducir ? 0.08f : duracionRespuesta;
                    float uResp = Mathf.Clamp01(tiempoEstado / Mathf.Max(durResp, 0.01f));
                    ActualizarGeometriaYVecina(Mathf.SmoothStep(0f, 1f, uResp), 1f);
                    if (uResp >= 1f)
                    {
                        estado = EstadoGestoHilo.Resuelto;
                        tiempoEstado = 0f;
                        vecesRespondido++;
                        if (RespuestaCompletaIntervalo(respuestaActual)) vecesCompletado++;
                        else vecesSinCompletar++;
                        historialRespuestas.Add(respuestaActual);
                    }
                    break;

                case EstadoGestoHilo.Resuelto:
                    ActualizarGeometriaYVecina(1f, 1f);
                    if (tiempoEstado >= duracionPermanencia)
                        IniciarRetiro();
                    break;

                case EstadoGestoHilo.Retrayendo:
                    float durRet = reducir ? 0.06f : duracionRetirar;
                    float op = 1f - Mathf.Clamp01(tiempoEstado / Mathf.Max(durRet, 0.01f));
                    ActualizarGeometriaYVecina(op, op);
                    if (op <= 0.001f)
                        RestablecerAReposo();
                    break;
            }
        }

        void ReproducirSonidoDeRespuesta(RespuestaHiloSuelto resp)
        {
            // En Esperar la vecina guarda silencio real (ningún sonido forzado).
            if (resp == RespuestaHiloSuelto.Esperar) return;
            if (clipsVariacion == null || clipsVariacion.Length < CantidadVariaciones) return;

            switch (resp)
            {
                case RespuestaHiloSuelto.CompletarOnda:
                    ReproducirSonido(clipsVariacion[0], 0.64f);
                    break;
                case RespuestaHiloSuelto.RechazarRitmo:
                    ReproducirSonido(clipsVariacion[3], 0.42f);
                    break;
                case RespuestaHiloSuelto.CompletarTecho:
                    ReproducirSonido(clipsVariacion[1], 0.64f);
                    break;
                case RespuestaHiloSuelto.SeguirConOtroRitmo:
                    ReproducirSonido(clipsVariacion[2], 0.60f);
                    break;
                case RespuestaHiloSuelto.CompletarDobleArco:
                    ReproducirSonido(clipsVariacion[3], 0.64f);
                    break;
            }
        }

        RespuestaHiloSuelto ElegirSiguienteRespuestaDistinta()
        {
            // Alterna respuestas sin repetir jamás la anterior, mezclando completaciones con rechazo, espera y otro ritmo.
            ultimoIndiceUsado = (ultimoIndiceUsado + 1) % CantidadRespuestas;
            return (RespuestaHiloSuelto)ultimoIndiceUsado;
        }

        void ActualizarGeometriaYVecina(float avance, float opacidad)
        {
            AsegurarLineas();
            if (!lineaHilo) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float ondaEsc = reducir ? 0f : 1f;
            Vector3 ancla = PuntoPosteMundo;
            Vector3 vecBase = raizVecinaHilo ? raizVecinaHilo.position : ancla + transform.right * -1.03f;
            Vector3 dirHaciaVecina = vecBase - ancla;
            dirHaciaVecina.y = 0f;
            float sep = dirHaciaVecina.magnitude;
            if (sep < 0.05f) { dirHaciaVecina = Vector3.right; sep = 1.0f; }
            else dirHaciaVecina /= sep;
            Vector3 perp = Vector3.Cross(Vector3.up, dirHaciaVecina).normalized;

            // Tramo 1 (0..7): intervalo suelto que deja la figura colgando del poste en el aire abierto.
            Vector3 puntaSuelta = ancla + dirHaciaVecina * 0.36f + Vector3.up * (-0.06f);
            for (int i = 0; i < PuntosIntervaloSuelto; i++)
            {
                float u = i / (float)(PuntosIntervaloSuelto - 1);
                Vector3 p = Vector3.Lerp(ancla, puntaSuelta, u);
                p.y -= Mathf.Sin(u * Mathf.PI) * 0.08f;
                p += perp * (Mathf.Sin(tiempoInterno * 2.4f - u * 3.5f) * 0.035f * u * ondaEsc);
                puntosActuales[i] = p;
            }

            bool completa = RespuestaCompletaIntervalo(respuestaActual);
            int visibles = PuntosIntervaloSuelto;

            if (completa && avance > 0.001f)
            {
                visibles = Mathf.Clamp(
                    PuntosIntervaloSuelto + Mathf.RoundToInt(avance * (TotalPuntosCompletado - PuntosIntervaloSuelto)),
                    PuntosIntervaloSuelto, TotalPuntosCompletado);
                for (int i = PuntosIntervaloSuelto; i < TotalPuntosCompletado; i++)
                {
                    float v = (i - (PuntosIntervaloSuelto - 1f)) / (TotalPuntosCompletado - PuntosIntervaloSuelto);
                    puntosActuales[i] = EvaluarPuntoCompletado(respuestaActual, puntaSuelta, dirHaciaVecina, perp, v, ondaEsc);
                }
            }

            cantidadPuntosActuales = visibles;
            lineaHilo.enabled = opacidad > 0.01f && visibles >= 2;
            lineaHilo.positionCount = visibles;
            lineaHilo.widthMultiplier = 0.078f;
            for (int i = 0; i < visibles; i++)
                lineaHilo.SetPosition(i, puntosActuales[i]);

            // Tramo independiente cuando la vecina elige SeguirConOtroRitmo (el intervalo del poste queda sin completar).
            Vector3? objetivoMano = null;
            bool usarManoIzquierda = false;
            if (respuestaActual == RespuestaHiloSuelto.SeguirConOtroRitmo && avance > 0.05f && lineaOtroRitmo)
            {
                int visOtro = Mathf.Clamp(Mathf.RoundToInt(avance * PuntosOtroRitmo), 2, PuntosOtroRitmo);
                // Trazo separado en su costado hacia la calle y la cámara (+dir, +perp), claramente desligado del poste.
                Vector3 origenPropio = vecBase + dirHaciaVecina * 0.28f + Vector3.up * 1.12f + perp * 0.20f;
                for (int i = 0; i < PuntosOtroRitmo; i++)
                {
                    float v = i / (float)(PuntosOtroRitmo - 1);
                    puntosOtroRitmo[i] = origenPropio
                        + dirHaciaVecina * (0.06f * v + 0.14f * Mathf.Sin(v * Mathf.PI * 2f))
                        + Vector3.up * (0.30f * v + Mathf.Sin(v * Mathf.PI * 3f) * 0.07f)
                        + perp * (0.10f * v + Mathf.Cos(v * Mathf.PI * 2f) * 0.04f * ondaEsc);
                }
                cantidadPuntosOtroRitmo = visOtro;
                lineaOtroRitmo.enabled = opacidad > 0.01f && visOtro >= 2;
                lineaOtroRitmo.positionCount = visOtro;
                lineaOtroRitmo.widthMultiplier = 0.072f;
                for (int i = 0; i < visOtro; i++)
                    lineaOtroRitmo.SetPosition(i, puntosOtroRitmo[i]);
                objetivoMano = puntosOtroRitmo[visOtro - 1];
                usarManoIzquierda = true;
            }
            else
            {
                cantidadPuntosOtroRitmo = 0;
                if (lineaOtroRitmo) lineaOtroRitmo.enabled = false;
                if (completa && avance > 0.05f)
                    objetivoMano = puntosActuales[Mathf.Clamp(visibles - 1, PuntosIntervaloSuelto - 1, TotalPuntosCompletado - 1)];
            }

            if (matLinea)
            {
                if (!constantesMatLineaFijadas)
                {
                    constantesMatLineaFijadas = true;
                    matLinea.SetFloat(IdImpreso, 0f);
                    matLinea.SetFloat(IdPulso, 0f);
                    matLinea.SetFloat(IdFiloPapel, 1f);
                }
                float op = 0.96f * Mathf.Clamp01(opacidad);
                if (Mathf.Abs(op - ultimaOpacidadMatLinea) > 0.001f)
                {
                    ultimaOpacidadMatLinea = op;
                    matLinea.SetFloat(IdOpacidad, op);
                }
            }

            AplicarPoseVecina(avance, objetivoMano, objetivoMano.HasValue ? Mathf.Clamp01(opacidad) : 0f, usarManoIzquierda);
        }

        Vector3 EvaluarPuntoCompletado(RespuestaHiloSuelto resp, Vector3 inicio, Vector3 eje, Vector3 perp, float v, float ondaEsc)
        {
            // Todas las figuras se dibujan claramente en el aire libre entre el poste y la vecina,
            // acabando dentro del alcance cómodo de su mano derecha (sin atravesar su abrigo).
            float brisa = Mathf.Sin(tiempoInterno * 1.8f - v * 4.0f) * 0.025f * ondaEsc;
            return resp switch
            {
                // Onda alta de canto: arco lírico elevado hacia el cielo oscuro sobre el poste.
                RespuestaHiloSuelto.CompletarOnda => inicio
                    + eje * (0.34f * v)
                    + Vector3.up * (Mathf.Sin(v * Mathf.PI) * 0.56f + 0.32f * v)
                    + perp * (Mathf.Sin(v * Mathf.PI * 1.5f) * 0.14f + brisa),

                // Techo de casa: cresta angular a dos aguas en el espacio abierto entre ambos.
                RespuestaHiloSuelto.CompletarTecho => inicio
                    + eje * (0.38f * v)
                    + Vector3.up * (v < 0.48f
                        ? Mathf.Lerp(0f, 0.54f, v / 0.48f)
                        : Mathf.Lerp(0.54f, 0.08f, (v - 0.48f) / 0.52f))
                    + perp * (0.10f * Mathf.Sin(v * Mathf.PI) + brisa),

                // Doble arco festivo bajo: dos hondas claras hacia la plaza.
                _ => inicio
                    + eje * (0.36f * v)
                    + Vector3.up * (-Mathf.Abs(Mathf.Sin(v * Mathf.PI * 2f)) * 0.28f + 0.02f * v)
                    + perp * (-0.18f * Mathf.Sin(v * Mathf.PI) + brisa),
            };
        }

        void AplicarPoseVecina(float avance, Vector3? objetivoMano, float pesoIk, bool usarManoIzquierda = false)
        {
            if (!raizVecinaHilo) return;
            if (esqueletoVecina == null)
            {
                esqueletoVecina = new EsqueletoPersonaje(raizVecinaHilo);
                objDVecinaCache = esqueletoVecina.ObtenerTransform("Objeto.D");
                objIVecinaCache = esqueletoVecina.ObtenerTransform("Objeto.I");
                brazoDVecinaCache = esqueletoVecina.ObtenerTransform("Brazo.D");
                antebrazoDVecinaCache = esqueletoVecina.ObtenerTransform("Antebrazo.D");
                brazoIVecinaCache = esqueletoVecina.ObtenerTransform("Brazo.I");
                antebrazoIVecinaCache = esqueletoVecina.ObtenerTransform("Antebrazo.I");
                if (objDVecinaCache) objDVecinaCache.localScale = Vector3.one * 0.001f;
                if (objIVecinaCache) objIVecinaCache.localScale = Vector3.one * 0.001f;
            }

            if (baseGuardada)
            {
                Vector3 dir = PuntoPosteMundo - raizVecinaHilo.position;
                dir.y = 0f;
                Quaternion rotObjetivoLocal = rotBaseVecina;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion rotHaciaPoste = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    float desvioGrados = respuestaActual switch
                    {
                        RespuestaHiloSuelto.RechazarRitmo => -48f,
                        RespuestaHiloSuelto.Esperar => -18f,
                        RespuestaHiloSuelto.SeguirConOtroRitmo => -135f,
                        _ => 0f,
                    };
                    Quaternion rotMundo = rotHaciaPoste * Quaternion.Euler(0f, desvioGrados, 0f);
                    rotObjetivoLocal = raizVecinaHilo.parent
                        ? Quaternion.Inverse(raizVecinaHilo.parent.rotation) * rotMundo
                        : rotMundo;
                }
                raizVecinaHilo.localPosition = posBaseVecina;
                raizVecinaHilo.localRotation = Quaternion.Slerp(rotBaseVecina, rotObjetivoLocal, Mathf.Clamp01(avance * 1.6f));
            }

            int idxPose = respuestaActual == RespuestaHiloSuelto.Ninguna ? 0 : (int)respuestaActual;
            PoseArticulada pose = GestosMundo5.EvaluarVecinoHiloSuelto(
                idxPose, avance, tiempoInterno, OpcionesDelJuego.ReducirMovimiento);
            esqueletoVecina.Aplicar(pose, Vector3.zero, Vector3.zero, 0f, 0f);

            Transform mano = usarManoIzquierda ? esqueletoVecina.ManoI : esqueletoVecina.ManoD;
            if (objetivoMano.HasValue && pesoIk > 0.05f && mano)
            {
                Vector3 polo = raizVecinaHilo.TransformPoint(usarManoIzquierda
                    ? new Vector3(-0.42f, 1.16f, -0.14f)
                    : new Vector3(0.42f, 1.18f, -0.14f));
                ComportamientoMundo5.ResolverIkDosHuesos(
                    usarManoIzquierda ? brazoIVecinaCache : brazoDVecinaCache,
                    usarManoIzquierda ? antebrazoIVecinaCache : antebrazoDVecinaCache,
                    mano,
                    objetivoMano.Value,
                    polo,
                    pesoIk);
                distanciaManoAlHilo = Vector3.Distance(mano.position, objetivoMano.Value);
            }
            else
            {
                distanciaManoAlHilo = -1f;
            }
        }

        bool ComprobarDisponible()
        {
            if (!puntoAnclaPoste) return false;
            if (escenaCasa && escenaCasa.Estado == EstadoEscenaCasa.EnCurso) return false;

            MenuDePartida menu = ObtenerMenu();
            if (menu && menu.Abierto) return false;

            CamaraCompuesta cam = ObtenerCamara();
            if (cam && (cam.EstaEncuadrando || cam.EnPlanoBreve || cam.SaltoPlanoBreveEnEsteFotograma || cam.BloquearInteraccionExterna))
                return false;
            if (cam && cam.SignoCercano != null)
                return false;

            MovimientoFigura mov = ObtenerMovimiento();
            if (mov && (mov.Bloqueado || mov.EstaEnElAire || mov.EstaEnMancha || mov.SuprimirMovimientoPorRescate))
                return false;

            FiguraEterea fig = ObtenerFigura();
            if (!fig) return false;

            Vector3 d = fig.transform.position - puntoAnclaPoste.position;
            d.y = 0f;
            return d.sqrMagnitude <= radioAlcance * radioAlcance;
        }

        bool FiguraDemasiadoLejos()
        {
            FiguraEterea fig = ObtenerFigura();
            if (!fig || !puntoAnclaPoste) return false;
            Vector3 d = fig.transform.position - puntoAnclaPoste.position;
            d.y = 0f;
            return d.sqrMagnitude > radioRetiroAutomatico * radioRetiroAutomatico;
        }

        void AtraerHiloHaciaPoste()
        {
            HiloDeTinta hilo = ObtenerHilo();
            if (!hilo || !puntoAnclaPoste) return;
            hilo.AtraccionPunta = puntoAnclaPoste.position;
            atrayendoHilo = true;
        }

        void SoltarAtraccionHilo()
        {
            if (!atrayendoHilo) return;
            HiloDeTinta hilo = ObtenerHilo();
            if (hilo) hilo.AtraccionPunta = null;
            atrayendoHilo = false;
        }

        void AsegurarLineas()
        {
            if (lineaHilo && lineaOtroRitmo) return;
            Shader s = Shader.Find("PortSemblant/LineaDeVinculo");
            if (!s) return;

            if (!matLinea)
            {
                matLinea = new Material(s) { hideFlags = HideFlags.DontSave };
                matLinea.SetFloat("_PruebaZ", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
            }
            if (!lineaHilo) lineaHilo = CrearRendererLinea("IntervaloHiloSuelto");
            if (!lineaOtroRitmo) lineaOtroRitmo = CrearRendererLinea("OtroRitmoVecina");
        }

        LineRenderer CrearRendererLinea(string nombre)
        {
            var go = new GameObject(nombre);
            go.hideFlags = HideFlags.DontSave;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(transform, true);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCornerVertices = 4;
            lr.numCapVertices = 4;
            lr.textureMode = LineTextureMode.Stretch;
            lr.sharedMaterial = matLinea;
            lr.enabled = false;
            return lr;
        }

        void ReproducirSonido(AudioClip clip, float volumen)
        {
            if (!ClipValido(clip) || !Application.isPlaying) return;
            if (!fuente)
            {
                fuente = gameObject.AddComponent<AudioSource>();
                fuente.playOnAwake = false;
                fuente.loop = false;
                fuente.dopplerLevel = 0f;
                fuente.spatialBlend = 0.7f;
                fuente.minDistance = 2f;
                fuente.maxDistance = 14f;
            }
            MemoriaSonido.AsegurarCargado(clip);
            fuente.PlayOneShot(clip, Mathf.Clamp01(volumen) * MezcladorDeVolumen.Voces);
            sonidosReproducidos++;
        }

        void RetenerSonidos()
        {
            if (clipSoltar && clipsRetenidos.Add(clipSoltar)) MemoriaSonido.Retener(clipSoltar);
            if (clipsVariacion == null) return;
            for (int i = 0; i < clipsVariacion.Length; i++)
                if (clipsVariacion[i] && clipsRetenidos.Add(clipsVariacion[i]))
                    MemoriaSonido.Retener(clipsVariacion[i]);
        }

        void LiberarSonidos()
        {
            foreach (AudioClip c in clipsRetenidos)
                MemoriaSonido.Liberar(c);
            clipsRetenidos.Clear();
        }

        void GuardarBase()
        {
            if (baseGuardada || !raizVecinaHilo) return;
            posBaseVecina = raizVecinaHilo.localPosition;
            rotBaseVecina = raizVecinaHilo.localRotation;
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
