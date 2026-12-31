using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PortSemblant
{
    public enum EstadoMancha
    {
        Normal = 0,
        Transformando = 1,
        EnPared = 2,
        Volviendo = 3,
        Redibujando = 4,
    }

    /// <summary>
    /// Transformación de la figura en mancha de tinta plana sobre <see cref="CaminoDeTinta"/>.
    /// Soporta subir, parar, bajar, volver al extremo más cercano al soltar o pulsar de nuevo,
    /// modo de accesibilidad de un solo toque, movimiento reducido en dos poses fijas con fundido
    /// y retorno seguro a suelo firme ante pausa, cambio de mundo, guardado o carga.
    /// </summary>
    public sealed class ManchaDeTinta : MonoBehaviour
    {
        public const float VelocidadMancha = 3.0f;
        public const float VelocidadRetorno = 2.0f;
        public const float DuracionTransformacion = 0.42f;
        public const float DuracionRedibujo = 0.42f;
        const float RadioDeteccionExtremo = 1.65f;
        const float ToleranciaVerticalExtremo = 1.45f;

        MovimientoFigura movimiento;
        CharacterController controlador;
        FiguraEterea figura;
        HiloDeTinta hilo;
        PasosFigura pasos;
        CamaraCompuesta camaraCompuesta;
        Camera camCache;
        GestorDeMundo gestor;
        MenuDePartida menuConectado;
        float proxBusquedaGestor;
        float proxBusquedaCamara;
        bool hayCercaniaVetaActiva;

        VisualManchaDeTinta visualMancha;
        AvisoCaminoDeTinta avisoCamino;
        InputAction accionMancha;

        EstadoMancha estado = EstadoMancha.Normal;
        CaminoDeTinta caminoActivo;
        CaminoDeTinta caminoCercano;
        bool cercanoDesdeArriba;
        bool inicioArriba;
        bool destinoArriba;
        bool modoUnToqueEnUso;
        bool controlManualEnUnToque;
        bool salioDeExtremoInicial;
        float distanciaEnCamino;
        float velocidadActual;
        float relojFase;
        float ultimoSentido = 1f;
        Vector3 posicionFirmePartida;
        Vector3 posicionInicioTransform;
        Vector3 ultimaNormalPared = Vector3.forward;
        Vector3 ultimaTangenteCamino = Vector3.up;
        bool yaEjecutoPulsoReducido;
        bool esperarSoltarTrasSalir;
        readonly RaycastHit[] impactosSuelo = new RaycastHit[12];

        public event Action<CaminoDeTinta> AlEntrarEnMancha;
        public event Action<CaminoDeTinta, bool> AlSalirDeMancha;

        public EstadoMancha Estado => estado;
        public bool EstaActiva => estado != EstadoMancha.Normal;
        public bool EstaEnPared => estado == EstadoMancha.EnPared;
        public CaminoDeTinta CaminoActivo => caminoActivo;
        public CaminoDeTinta CaminoCercano => caminoCercano;
        public bool CercanoDesdeArriba => cercanoDesdeArriba;
        public float DistanciaEnCamino => distanciaEnCamino;
        public float ProgresoEnCamino => caminoActivo && caminoActivo.LongitudTotal > 0.001f
            ? Mathf.Clamp01(distanciaEnCamino / caminoActivo.LongitudTotal)
            : 0f;
        public float ProgresoFase => estado switch
        {
            EstadoMancha.Transformando => Mathf.Clamp01(relojFase / DuracionTransformacion),
            EstadoMancha.Redibujando => Mathf.Clamp01(relojFase / DuracionRedibujo),
            _ => 1f,
        };
        public Vector3 PosicionFirmeDePartida => EstaActiva ? posicionFirmePartida : transform.position;
        public VisualManchaDeTinta Visual => visualMancha;
        public AvisoCaminoDeTinta Aviso => avisoCamino;

        void Awake()
        {
            movimiento = GetComponent<MovimientoFigura>();
            controlador = GetComponent<CharacterController>();
            figura = GetComponent<FiguraEterea>();
            hilo = GetComponentInChildren<HiloDeTinta>(true);
            pasos = GetComponent<PasosFigura>();

            var visGo = new GameObject("ManchaDeTintaVisual");
            visGo.transform.SetParent(transform, false);
            visualMancha = visGo.AddComponent<VisualManchaDeTinta>();
            visualMancha.AsegurarPreparado();

            avisoCamino = GetComponent<AvisoCaminoDeTinta>();
            if (!avisoCamino) avisoCamino = gameObject.AddComponent<AvisoCaminoDeTinta>();
            ReconstruirAccion();
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccion;
            SceneManager.sceneUnloaded += AlDescargarEscena;
            ReconstruirAccion();
            accionMancha?.Enable();
            IntentarConectarGestor();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccion;
            SceneManager.sceneUnloaded -= AlDescargarEscena;
            DesconectarGestor();
            accionMancha?.Disable();
            if (EstaActiva) ResolverEnSueloFirme(alOrigen: true);
            avisoCamino?.Ocultar();
            LimpiarCercaniaVetas();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccion;
            SceneManager.sceneUnloaded -= AlDescargarEscena;
            DesconectarGestor();
            accionMancha?.Dispose();
        }

        void ReconstruirAccion()
        {
            bool activar = isActiveAndEnabled || (accionMancha != null && accionMancha.enabled);
            accionMancha?.Disable();
            accionMancha?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string tec = mapa.ObtenerRuta(AccionControl.HacerseMancha, DispositivoControl.Teclado);
            string man = mapa.ObtenerRuta(AccionControl.HacerseMancha, DispositivoControl.Mando);

            accionMancha = new InputAction("HacerseMancha", InputActionType.Button);
            accionMancha.AddBinding(string.IsNullOrEmpty(tec) ? "<Keyboard>/leftShift" : tec);
            accionMancha.AddBinding(string.IsNullOrEmpty(man) ? "<Gamepad>/leftShoulder" : man);
            if (activar) accionMancha.Enable();
        }

        void IntentarConectarGestor()
        {
            if (!gestor)
            {
                gestor = GestorDeMundo.Instancia;
                if (!gestor && (!Application.isPlaying || Time.unscaledTime >= proxBusquedaGestor))
                {
                    proxBusquedaGestor = Time.unscaledTime + 0.5f;
                    gestor = FindAnyObjectByType<GestorDeMundo>();
                }
            }
            if (gestor)
            {
                if (!camaraCompuesta && gestor.Camara)
                {
                    camaraCompuesta = gestor.Camara;
                    camCache = camaraCompuesta.GetComponent<Camera>();
                }
                gestor.AlCambiarDeMundo -= AlCambiarDeMundo;
                gestor.AlRestaurarEstado -= AlRestaurarEstado;
                gestor.AlCambiarDeMundo += AlCambiarDeMundo;
                gestor.AlRestaurarEstado += AlRestaurarEstado;

                if (gestor.Menu && menuConectado != gestor.Menu)
                {
                    if (menuConectado) menuConectado.AlCambiarPantalla -= AlCambiarPantallaMenu;
                    menuConectado = gestor.Menu;
                    menuConectado.AlCambiarPantalla += AlCambiarPantallaMenu;
                }
            }
        }

        void AsegurarCamaraCompuesta()
        {
            if (camaraCompuesta) return;
            if (gestor && gestor.Camara)
            {
                camaraCompuesta = gestor.Camara;
                camCache = camaraCompuesta.GetComponent<Camera>();
                return;
            }
            if (!Application.isPlaying || Time.unscaledTime >= proxBusquedaCamara)
            {
                proxBusquedaCamara = Time.unscaledTime + 0.5f;
                camaraCompuesta = FindAnyObjectByType<CamaraCompuesta>();
                if (camaraCompuesta) camCache = camaraCompuesta.GetComponent<Camera>();
            }
        }

        Camera ObtenerCamara()
        {
            AsegurarCamaraCompuesta();
            if (camaraCompuesta)
            {
                if (!camCache || camCache.transform != camaraCompuesta.transform)
                    camCache = camaraCompuesta.GetComponent<Camera>();
                return camCache;
            }
            return Camera.main;
        }

        void DesconectarGestor()
        {
            if (gestor)
            {
                gestor.AlCambiarDeMundo -= AlCambiarDeMundo;
                gestor.AlRestaurarEstado -= AlRestaurarEstado;
            }
            if (menuConectado) menuConectado.AlCambiarPantalla -= AlCambiarPantallaMenu;
            menuConectado = null;
        }

        void AlCambiarPantallaMenu(PantallaMenu pantalla)
        {
            if (pantalla != PantallaMenu.Ninguna && EstaActiva)
                ResolverEnSueloFirme(alOrigen: true);
        }

        void AlCambiarDeMundo(DatosDeMundo _)
        {
            if (EstaActiva) AbandonarSinMover();
            caminoCercano = null;
            avisoCamino?.Ocultar();
        }

        void AlRestaurarEstado()
        {
            if (EstaActiva) ResolverEnSueloFirme(alOrigen: true);
            else SanearPosicionSiQuedoEnPared();
        }

        void AlDescargarEscena(Scene escena)
        {
            if (caminoActivo && caminoActivo.gameObject.scene == escena)
                AbandonarSinMover();
            if (caminoCercano && caminoCercano.gameObject.scene == escena)
                caminoCercano = null;
        }

        /// <summary>Avanza un paso de la lógica de mancha desde <see cref="MovimientoFigura"/>.</summary>
        public bool ProcesarPaso(Vector2 entradaMovimiento, float dt, bool bloqueado, bool entradaIgnorada)
        {
            if (!gestor || (gestor.Menu && !menuConectado)) IntentarConectarGestor();
            AsegurarCamaraCompuesta();
            if (!hilo) hilo = GetComponentInChildren<HiloDeTinta>(true);

            // Al bloquearse (pausa, encuadre, transición de mundo, viñetas), nunca queda atrapada en pared.
            if (bloqueado || (camaraCompuesta && camaraCompuesta.EstaEncuadrando))
            {
                if (EstaActiva) ResolverEnSueloFirme(alOrigen: true);
                avisoCamino?.Ocultar();
                LimpiarCercaniaVetas();
                return false;
            }

            bool pulsado = !entradaIgnorada && accionMancha != null && accionMancha.WasPressedThisFrame();
            bool mantenido = !entradaIgnorada && accionMancha != null && accionMancha.IsPressed();

            return Avanzar(entradaMovimiento, mantenido, pulsado, dt);
        }

        /// <summary>Avance explícito (público para pruebas deterministas y capturas).</summary>
        public bool Avanzar(Vector2 entradaMovimiento, bool botonMantenido, bool botonPulsado, float dt)
        {
            dt = Mathf.Clamp(dt, 0.0001f, 0.1f);
            AsegurarCamaraCompuesta();

            if (estado == EstadoMancha.Normal)
            {
                if (!botonMantenido) esperarSoltarTrasSalir = false;
                ActualizarCercaniaYSenal();
                bool quiereEntrar = OpcionesDelJuego.SubirManchaUnToque
                    ? botonPulsado
                    : (botonPulsado || (botonMantenido && !esperarSoltarTrasSalir));
                if (quiereEntrar && caminoCercano != null && (!movimiento || !movimiento.EstaEnElAire))
                {
                    IniciarTransformacion(caminoCercano, cercanoDesdeArriba, OpcionesDelJuego.SubirManchaUnToque);
                    return true;
                }
                return false;
            }

            avisoCamino?.Ocultar();

            if (!caminoActivo || !caminoActivo.EsValido)
            {
                ResolverEnSueloFirme(alOrigen: true);
                return false;
            }

            switch (estado)
            {
                case EstadoMancha.Transformando:
                    ActualizarTransformando(botonMantenido, botonPulsado, dt);
                    break;
                case EstadoMancha.EnPared:
                    ActualizarEnPared(entradaMovimiento, botonMantenido, botonPulsado, dt);
                    break;
                case EstadoMancha.Volviendo:
                    ActualizarVolviendo(dt);
                    break;
                case EstadoMancha.Redibujando:
                    ActualizarRedibujando(dt);
                    break;
            }

            return true;
        }

        /// <summary>Inicia la entrada al camino cercano o indicado (útil para capturas y pruebas).</summary>
        public bool IntentarEntrar(CaminoDeTinta camino = null, bool? desdeArriba = null, bool? unToque = null)
        {
            if (EstaActiva) return false;
            if (!camino) ActualizarCercaniaYSenal();
            CaminoDeTinta objetivo = camino ? camino : caminoCercano;
            if (!objetivo || !objetivo.EsValido) return false;

            bool arriba = desdeArriba ?? cercanoDesdeArriba;
            IniciarTransformacion(objetivo, arriba, unToque ?? OpcionesDelJuego.SubirManchaUnToque);
            return true;
        }

        /// <summary>Ordena volver despacio al extremo más cercano (reversible siempre).</summary>
        public void SolicitarRetornoAlExtremoCercano()
        {
            if (estado != EstadoMancha.EnPared && estado != EstadoMancha.Transformando) return;
            if (!caminoActivo) { ResolverEnSueloFirme(alOrigen: true); return; }

            if (estado == EstadoMancha.Transformando)
            {
                destinoArriba = inicioArriba;
                IniciarRedibujo(inicioArriba);
                return;
            }

            destinoArriba = distanciaEnCamino >= caminoActivo.LongitudTotal * 0.5f;
            estado = EstadoMancha.Volviendo;
            velocidadActual = 0f;
        }

        /// <summary>
        /// Termina de inmediato sobre suelo firme (extremo de partida si <paramref name="alOrigen"/> es verdadero,
        /// o el más cercano en caso contrario). Garantiza que pausa, guardado, carga o cambio de mundo jamás atrapan.
        /// </summary>
        public void ResolverEnSueloFirme(bool alOrigen = false)
        {
            Vector3 destino = transform.position;
            Quaternion rotacion = transform.rotation;

            if (caminoActivo && caminoActivo.EsValido)
            {
                bool arriba = alOrigen ? inicioArriba : (distanciaEnCamino >= caminoActivo.LongitudTotal * 0.5f);
                destino = alOrigen ? posicionFirmePartida : caminoActivo.PosicionLlegada(arriba);
                caminoActivo.Evaluar(arriba ? caminoActivo.LongitudTotal : 0f, out _, out Vector3 nPared, out _);
                Vector3 mirar = new(nPared.x, 0f, nPared.z);
                if (mirar.sqrMagnitude > 0.001f) rotacion = Quaternion.LookRotation(mirar.normalized, Vector3.up);
            }
            else if (EstaActiva)
            {
                destino = posicionFirmePartida;
            }

            RestaurarCuerpoCompleto();
            ColocarEnSueloFirme(destino, rotacion);
            caminoActivo = null;
            estado = EstadoMancha.Normal;
            esperarSoltarTrasSalir = true;
        }

        /// <summary>
        /// Si al cargar una partida la figura apareciese colgada en mitad de una pared o en el aire sobre un camino,
        /// la devuelve de inmediato al suelo firme del extremo de partida o más cercano.
        /// </summary>
        public bool SanearPosicionSiQuedoEnPared()
        {
            if (TieneSueloFirmeDebajo(transform.position)) return false;

            CaminoDeTinta mejor = null;
            bool mejorArriba = false;
            float menorDist = float.PositiveInfinity;
            IReadOnlyList<CaminoDeTinta> lista = CaminoDeTinta.Activos;
            for (int i = 0; i < lista.Count; i++)
            {
                CaminoDeTinta c = lista[i];
                if (!c || !c.EsValido) continue;
                for (int k = 0; k <= 8; k++)
                {
                    float s = c.LongitudTotal * (k / 8f);
                    c.Evaluar(s, out Vector3 p, out _, out _);
                    float d = Vector3.Distance(transform.position, p);
                    if (d < menorDist)
                    {
                        menorDist = d;
                        mejor = c;
                        mejorArriba = s >= c.LongitudTotal * 0.5f;
                    }
                }
            }

            if (mejor && menorDist < 4.5f)
            {
                Vector3 firme = mejor.PosicionLlegada(arriba: false);
                ColocarEnSueloFirme(firme, transform.rotation);
                return true;
            }
            return false;
        }

        void AbandonarSinMover()
        {
            RestaurarCuerpoCompleto();
            caminoActivo = null;
            estado = EstadoMancha.Normal;
        }

        void IniciarTransformacion(CaminoDeTinta camino, bool desdeArriba, bool unToque)
        {
            caminoActivo = camino;
            inicioArriba = desdeArriba;
            destinoArriba = !desdeArriba;
            modoUnToqueEnUso = unToque;
            controlManualEnUnToque = false;
            salioDeExtremoInicial = false;
            relojFase = 0f;
            velocidadActual = 0f;
            yaEjecutoPulsoReducido = false;

            distanciaEnCamino = desdeArriba ? camino.LongitudTotal : 0f;
            ultimoSentido = desdeArriba ? -1f : 1f;
            posicionFirmePartida = camino.PosicionLlegada(desdeArriba);
            posicionInicioTransform = transform.position;

            if (controlador) controlador.enabled = false;
            if (pasos) pasos.enabled = false;
            estado = EstadoMancha.Transformando;

            camino.Evaluar(distanciaEnCamino, out Vector3 pPared, out ultimaNormalPared, out ultimaTangenteCamino);
            ActualizarCamaraMancha(true, ultimaNormalPared, ultimaTangenteCamino * ultimoSentido);
            AlEntrarEnMancha?.Invoke(camino);
        }

        void ActualizarTransformando(bool botonMantenido, bool botonPulsado, float dt)
        {
            // En modo mantener, soltar durante la transformación cancela suavemente al extremo de partida.
            if (!modoUnToqueEnUso && !botonMantenido && relojFase > 0.08f)
            {
                IniciarRedibujo(inicioArriba);
                return;
            }
            if (modoUnToqueEnUso && botonPulsado && relojFase > 0.08f)
            {
                IniciarRedibujo(inicioArriba);
                return;
            }

            relojFase += dt;
            float t = Mathf.Clamp01(relojFase / DuracionTransformacion);
            caminoActivo.Evaluar(distanciaEnCamino, out Vector3 pPared, out Vector3 nPared, out Vector3 tPared);
            ultimaNormalPared = nPared;
            ultimaTangenteCamino = tPared;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (reducir)
            {
                if (!yaEjecutoPulsoReducido && t >= 0.35f)
                {
                    yaEjecutoPulsoReducido = true;
                    FundidoDePapel.Instancia?.PulsoTransicion(0.10f);
                }
                bool yaMancha = t >= 0.45f;
                transform.position = yaMancha ? pPared : posicionInicioTransform;
                AplicarEstadoVisualTransformacion(yaMancha ? 1f : 0f, yaMancha, pPared, nPared);
            }
            else
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                Vector3 destinoAncla = pPared + nPared * 0.06f;
                transform.position = Vector3.Lerp(posicionInicioTransform, destinoAncla, s);
                // Orienta el cuerpo mirando hacia la pared mientras el manto cae hacia la veta.
                Vector3 haciaPared = new(-nPared.x, 0f, -nPared.z);
                if (haciaPared.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(haciaPared.normalized, Vector3.up), dt * 10f);

                AplicarEstadoVisualTransformacion(s, ocultarEnMancha: s >= 0.94f, pPared, nPared);
            }

            ActualizarCamaraMancha(true, nPared, tPared * ultimoSentido);

            if (t >= 1f)
            {
                estado = EstadoMancha.EnPared;
                relojFase = 0f;
                transform.position = pPared;
                AplicarEstadoVisualTransformacion(1f, ocultarEnMancha: true, pPared, nPared);
            }
        }

        void ActualizarEnPared(Vector2 entrada, bool botonMantenido, bool botonPulsado, float dt)
        {
            // Reversible siempre: soltar (modo mantener) o pulsar de nuevo (modo un toque) devuelve al extremo más cercano.
            if (!modoUnToqueEnUso && !botonMantenido)
            {
                SolicitarRetornoAlExtremoCercano();
                return;
            }
            if (botonPulsado)
            {
                SolicitarRetornoAlExtremoCercano();
                return;
            }

            caminoActivo.Evaluar(distanciaEnCamino, out Vector3 posActual, out Vector3 nPared, out Vector3 tPared);
            ultimaNormalPared = nPared;
            ultimaTangenteCamino = tPared;

            float mandoAvance = CalcularAvanceEnCamino(entrada, tPared);
            if (modoUnToqueEnUso)
            {
                if (entrada.sqrMagnitude > 0.06f)
                {
                    controlManualEnUnToque = true;
                }
                else if (!controlManualEnUnToque)
                {
                    mandoAvance = destinoArriba ? 1f : -1f;
                }
            }

            float velObjetivo = mandoAvance * VelocidadMancha;
            velocidadActual = OpcionesDelJuego.ReducirMovimiento
                ? velObjetivo
                : Mathf.MoveTowards(velocidadActual, velObjetivo, 18f * dt);

            if (Mathf.Abs(velocidadActual) > 0.12f)
                ultimoSentido = Mathf.Sign(velocidadActual);

            float distPrevia = distanciaEnCamino;
            distanciaEnCamino = Mathf.Clamp(distanciaEnCamino + velocidadActual * dt, 0f, caminoActivo.LongitudTotal);

            float distDesdeInicio = inicioArriba ? (caminoActivo.LongitudTotal - distanciaEnCamino) : distanciaEnCamino;
            if (distDesdeInicio >= 0.28f) salioDeExtremoInicial = true;

            if (Mathf.Abs(distanciaEnCamino - distPrevia) > 1e-6f)
            {
                caminoActivo.Evaluar(distanciaEnCamino, out posActual, out nPared, out tPared);
                ultimaNormalPared = nPared;
                ultimaTangenteCamino = tPared;
            }
            transform.position = posActual;

            float rapidezNorm = Mathf.Clamp01(Mathf.Abs(velocidadActual) / VelocidadMancha);
            float estira = rapidezNorm * ultimoSentido;
            ActualizarVisualManchaEnCamino(1f, estira, rapidezNorm);
            ActualizarCamaraMancha(true, nPared, tPared * ultimoSentido);

            bool llegoArriba = distanciaEnCamino >= caminoActivo.LongitudTotal - 0.03f;
            bool llegoAbajo = distanciaEnCamino <= 0.03f;

            // Al llegar al extremo opuesto o regresar intencionadamente al inicial, se vuelve a dibujar en suelo firme.
            if (llegoArriba && (!inicioArriba || (salioDeExtremoInicial && mandoAvance > 0.1f)))
                IniciarRedibujo(arriba: true);
            else if (llegoAbajo && (inicioArriba || (salioDeExtremoInicial && mandoAvance < -0.1f)))
                IniciarRedibujo(arriba: false);
        }

        void ActualizarVolviendo(float dt)
        {
            float meta = destinoArriba ? caminoActivo.LongitudTotal : 0f;
            float dir = meta >= distanciaEnCamino ? 1f : -1f;
            ultimoSentido = dir;

            distanciaEnCamino = Mathf.MoveTowards(distanciaEnCamino, meta, VelocidadRetorno * dt);
            caminoActivo.Evaluar(distanciaEnCamino, out Vector3 posActual, out Vector3 nPared, out Vector3 tPared);
            ultimaNormalPared = nPared;
            ultimaTangenteCamino = tPared;
            transform.position = posActual;

            float rapidezNorm = VelocidadRetorno / VelocidadMancha;
            ActualizarVisualManchaEnCamino(1f, rapidezNorm * dir, rapidezNorm);
            ActualizarCamaraMancha(true, nPared, tPared * dir);

            if (Mathf.Abs(distanciaEnCamino - meta) <= 0.03f)
                IniciarRedibujo(destinoArriba);
        }

        void IniciarRedibujo(bool arriba)
        {
            destinoArriba = arriba;
            relojFase = 0f;
            velocidadActual = 0f;
            yaEjecutoPulsoReducido = false;
            estado = EstadoMancha.Redibujando;

            Vector3 llegada = caminoActivo.PosicionLlegada(arriba);
            caminoActivo.Evaluar(arriba ? caminoActivo.LongitudTotal : 0f, out _, out Vector3 nPared, out _);
            Vector3 mirar = new(nPared.x, 0f, nPared.z);
            Quaternion rot = mirar.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(mirar.normalized, Vector3.up)
                : transform.rotation;

            ColocarEnSueloFirme(llegada, rot);

            if (OpcionesDelJuego.ReducirMovimiento)
            {
                FundidoDePapel.Instancia?.PulsoTransicion(0.10f);
                RestaurarCuerpoCompleto();
            }
            else
            {
                if (figura)
                {
                    figura.FijarTransformacionMancha(0f, ocultarEnMancha: false, llegada, Vector3.up);
                    figura.IniciarRedibujoRapido(DuracionRedibujo);
                }
                if (hilo)
                {
                    hilo.FactorRecogida = 1f;
                    hilo.Reiniciar();
                }
            }
            ActualizarCamaraMancha(false, Vector3.forward, Vector3.zero);
        }

        void ActualizarRedibujando(float dt)
        {
            relojFase += dt;
            float t = Mathf.Clamp01(relojFase / DuracionRedibujo);

            if (OpcionesDelJuego.ReducirMovimiento)
            {
                visualMancha?.Ocultar();
                if (t >= 0.45f) FinalizarRedibujo();
                return;
            }

            float s = Mathf.SmoothStep(0f, 1f, t);
            if (hilo) hilo.FactorRecogida = 1f - s;

            // La mancha del extremo se absorbe hacia la figura mientras esta se redibuja.
            float sExtremo = destinoArriba ? caminoActivo.LongitudTotal : 0f;
            float presenciaRestante = Mathf.Clamp01(1f - t * 1.45f);
            if (presenciaRestante > 0.01f)
            {
                ActualizarVisualManchaEnCamino(presenciaRestante, 0f, 0f, distanciaForzada: sExtremo);
            }
            else
            {
                visualMancha?.Ocultar();
            }

            if (t >= 1f) FinalizarRedibujo();
        }

        void FinalizarRedibujo()
        {
            CaminoDeTinta terminado = caminoActivo;
            bool llegoArriba = destinoArriba;
            RestaurarCuerpoCompleto();
            caminoActivo = null;
            estado = EstadoMancha.Normal;
            esperarSoltarTrasSalir = true;
            AlSalirDeMancha?.Invoke(terminado, llegoArriba);
        }

        float CalcularAvanceEnCamino(Vector2 entrada, Vector3 tangente)
        {
            if (entrada.sqrMagnitude < 0.04f) return 0f;
            entrada = Vector2.ClampMagnitude(entrada, 1f);

            Camera cam = ObtenerCamara();
            Vector3 camDer = cam ? cam.transform.right : Vector3.right;
            camDer.y = 0f;
            if (camDer.sqrMagnitude < 0.001f) camDer = Vector3.right; else camDer.Normalize();

            // Arriba/abajo (W/S o palanca vertical) siempre sube hacia la azotea o baja hacia la calle sin invertirse
            // al doblar cornisas salientes aunque la cámara mire desde arriba.
            float vertical = entrada.y;

            // Izquierda/derecha (A/D o palanca horizontal) guía a lo largo de tramos horizontales según la pantalla.
            float lateral = 0f;
            Vector3 tangHoriz = new(tangente.x, 0f, tangente.z);
            if (tangHoriz.sqrMagnitude > 0.04f && Mathf.Abs(entrada.x) > 0.05f)
            {
                float proyDer = Vector3.Dot(tangHoriz.normalized, camDer);
                if (Mathf.Abs(proyDer) > 0.20f)
                    lateral = Mathf.Sign(proyDer) * entrada.x;
            }

            float avance = Mathf.Abs(entrada.x) > Mathf.Abs(entrada.y) && Mathf.Abs(lateral) > 0.05f
                ? lateral
                : (Mathf.Abs(vertical) > 0.05f ? vertical : lateral);
            return Mathf.Clamp(avance, -1f, 1f);
        }

        void AplicarEstadoVisualTransformacion(float factor, bool ocultarEnMancha, Vector3 puntoPared, Vector3 normalPared)
        {
            if (figura) figura.FijarTransformacionMancha(factor, ocultarEnMancha, puntoPared, normalPared);
            if (hilo) hilo.FactorRecogida = Mathf.Clamp01(factor * 1.25f);

            float presenciaMancha = Mathf.SmoothStep(0.12f, 0.88f, factor);
            if (presenciaMancha > 0.01f)
                ActualizarVisualManchaEnCamino(presenciaMancha, 0f, 0f);
            else
                visualMancha?.Ocultar();
        }

        void ActualizarVisualManchaEnCamino(float presencia, float estiramiento, float rapidez, float? distanciaForzada = null)
        {
            if (!visualMancha || !caminoActivo) return;
            float apertura = figura ? figura.AperturaActual : 0.22f;
            float carga = figura ? figura.CargaDeTinta : 0.85f;
            Color pig = figura && figura.TieneMancha ? figura.PigmentoMancha : new Color(0.11f, 0.36f, 0.46f, 1f);
            float cantPig = figura && figura.TieneMancha ? 0.85f : 0f;

            visualMancha.ActualizarSobreCamino(
                caminoActivo,
                distanciaForzada ?? distanciaEnCamino,
                presencia,
                estiramiento,
                rapidez,
                apertura,
                carga,
                pig,
                cantPig);
        }

        void RestaurarCuerpoCompleto()
        {
            visualMancha?.Ocultar();
            if (figura)
            {
                figura.FijarTransformacionMancha(0f, ocultarEnMancha: false, transform.position, Vector3.up);
                figura.CompletarDibujoDeAparicion();
            }
            if (hilo)
            {
                hilo.FactorRecogida = 0f;
                hilo.Reiniciar();
            }
            if (controlador) controlador.enabled = true;
            if (pasos) pasos.enabled = true;
            ActualizarCamaraMancha(false, Vector3.forward, Vector3.zero);
        }

        void ColocarEnSueloFirme(Vector3 posicion, Quaternion rotacion)
        {
            bool habiaCC = controlador && controlador.enabled;
            if (controlador) controlador.enabled = false;
            transform.SetPositionAndRotation(posicion, rotacion);
            if (controlador) controlador.enabled = true;
            Physics.SyncTransforms();
            if (figura && figura.CuerpoDeTinta) figura.CuerpoDeTinta.Recolocar(limpiarMarcas: false);
            if (hilo) hilo.Reiniciar();
            if (!habiaCC && controlador) controlador.enabled = true;
        }

        void ActualizarCamaraMancha(bool activa, Vector3 normalPared, Vector3 direccionAvance)
        {
            AsegurarCamaraCompuesta();
            if (camaraCompuesta) camaraCompuesta.FijarSeguimientoMancha(activa, normalPared, direccionAvance);
        }

        void ActualizarCercaniaYSenal()
        {
            CaminoDeTinta mejor = null;
            bool mejorArriba = false;
            float menorDist = float.PositiveInfinity;
            Vector3 pos = transform.position;
            bool algunaCerca = false;

            IReadOnlyList<CaminoDeTinta> lista = CaminoDeTinta.Activos;
            for (int i = 0; i < lista.Count; i++)
            {
                CaminoDeTinta c = lista[i];
                if (!c || !c.EsValido) continue;
                bool cerca = c.EstaAlAlcance(pos, RadioDeteccionExtremo, ToleranciaVerticalExtremo, out bool arriba, out float d);
                float brillo = cerca ? Mathf.Clamp01(1f - d / RadioDeteccionExtremo) : 0f;
                if (brillo > 0.005f) algunaCerca = true;
                c.FijarCercania(brillo);
                if (cerca && d < menorDist)
                {
                    menorDist = d;
                    mejor = c;
                    mejorArriba = arriba;
                }
            }

            hayCercaniaVetaActiva = algunaCerca;
            caminoCercano = mejor;
            cercanoDesdeArriba = mejorArriba;

            if (caminoCercano && isActiveAndEnabled)
            {
                Camera cam = ObtenerCamara();
                if (cam) avisoCamino?.MostrarEn(caminoCercano.PosicionAviso(cercanoDesdeArriba), cam);
                else avisoCamino?.Ocultar();
            }
            else
            {
                avisoCamino?.Ocultar();
            }
        }

        void LimpiarCercaniaVetas()
        {
            if (!hayCercaniaVetaActiva) return;
            hayCercaniaVetaActiva = false;
            IReadOnlyList<CaminoDeTinta> lista = CaminoDeTinta.Activos;
            for (int i = 0; i < lista.Count; i++)
                if (lista[i]) lista[i].FijarCercania(0f);
        }

        bool TieneSueloFirmeDebajo(Vector3 pos)
        {
            int n = Physics.RaycastNonAlloc(pos + Vector3.up * 0.45f, Vector3.down, impactosSuelo, 0.95f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = impactosSuelo[i];
                if (!h.collider || h.collider.isTrigger) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.normal.y >= 0.65f) return true;
            }
            return false;
        }
    }
}
