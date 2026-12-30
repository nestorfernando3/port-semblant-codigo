using System;
using System.Collections.Generic;
using PortSemblant.Comun;
using PortSemblant.Continuidad;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Mercado.Intercambio;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Anticipación reversible y visible de las dos prácticas del puesto de secado (atado con quien seca
    /// saliendo hasta 1,8 m al extremo abierto del mostrador, o desembarco con quien pesca en silueta baja)
    /// acoplada en ejecución a <see cref="PresentadorCestaSemantica"/>, además de la acción de uso
    /// sustitutiva previa al color cuando falta comprador en el respaldo de 11,4 s.
    /// Garantiza un único controlador de manos por habitante y cesión limpia al cancelar, pausar, vender o negociar.
    /// </summary>
    [DefaultExecutionOrder(25)]
    public sealed class AnticipacionSecadoMercado : MonoBehaviour
    {
        const float VelocidadPasoSeca = 2.55f;
        const float VelocidadGiroHabitante = 9.0f;
        const float FlexionRodillaDesembarco = -0.09f;

        static readonly int IdTinteDirecto = Shader.PropertyToID("_TinteDirecto");
        static readonly int IdResalteTinta = Shader.PropertyToID("_ResalteTinta");

        // Candidatos en el extremo abierto sur del mostrador de seco (en espacio local del puesto, acotados a <= 1,80 m).
        static readonly Vector3[] CandidatosExtremoAbiertoSeco =
        {
            new(2.30f, 0f, 0.58f),
            new(2.16f, 0f, 0.76f),
            new(2.44f, 0f, 0.34f),
            new(2.04f, 0f, 0.88f),
        };

        readonly RaycastHit[] bufferRayos = new RaycastHit[12];
        readonly Collider[] bufferSolape = new Collider[10];
        readonly List<Renderer> renderersSeca = new(8);
        readonly List<Renderer> renderersPesca = new(8);
        MaterialPropertyBlock bloqueClaridad;

        Transform raizPuesto;
        Vector3 frentePuestoMundo;
        Camera camaraVista;
        Transform figuraVista;

        HabitanteEnEscena habSeca;
        Transform cuerpoSeca;
        ComportamientoPersonaje compSeca;
        EsqueletoPersonaje esqSeca;
        RespuestaVendedorMercado respSeca;
        PresentadorCestaSemantica presentadorSeca;
        Vector3 objetivoSalidaSecaLocal;
        Vector3 pasoIntermedioSecaLocal;
        bool tieneObjetivoSalidaSeca;
        float claridadSeca;

        HabitanteEnEscena habPesca;
        Transform cuerpoPesca;
        EsqueletoPersonaje esqPesca;
        PresentadorCestaSemantica presentadorPesca;
        float claridadPesca;

        Transform secadero;
        Vector3 posBaseSecadero;
        Quaternion rotBaseSecadero = Quaternion.identity;
        bool baseSecaderoGuardada;

        Transform red;
        Vector3 posBaseRed;
        Quaternion rotBaseRed = Quaternion.identity;
        bool baseRedGuardada;

        // Acción sustitutiva puntual para otro puesto distinto de seco cuando fallan compradores.
        Transform habitanteSustitutivoExterno;
        EsqueletoPersonaje esqSustitutivoExterno;
        Transform objetoSustitutivoExterno;
        Vector3 posBaseObjetoExterno;
        Quaternion rotBaseObjetoExterno = Quaternion.identity;
        bool baseObjetoExternoGuardada;

        PracticaSecadoMercado practicaActiva = PracticaSecadoMercado.Ninguna;
        bool esSustitutiva;
        bool pausado;
        bool silencioPorTrato;
        float reloj;
        float intensidadVisual;

        public PracticaSecadoMercado PracticaActiva => practicaActiva;
        public bool Activa => practicaActiva != PracticaSecadoMercado.Ninguna && !pausado && !silencioPorTrato && !VendedorRespondiendo;
        public bool EsSustitutiva => esSustitutiva;
        public float IntensidadVisualActual => intensidadVisual;
        public bool Pausado
        {
            get => pausado;
            set
            {
                if (pausado == value) return;
                pausado = value;
                SincronizarPresentadoresSeco();
            }
        }
        public bool SilencioPorTrato
        {
            get => silencioPorTrato;
            set
            {
                if (silencioPorTrato == value) return;
                silencioPorTrato = value;
                SincronizarPresentadoresSeco();
                if (silencioPorTrato)
                    RestaurarDesplazamientosInmediato();
            }
        }
        public bool SustitutivaExternaActiva => habitanteSustitutivoExterno != null && !pausado;

        public PresentadorCestaSemantica PresentadorSeca => presentadorSeca;
        public PresentadorCestaSemantica PresentadorPesca => presentadorPesca;

        public PresentadorCestaSemantica PresentadorActivo => practicaActiva switch
        {
            PracticaSecadoMercado.Atado => presentadorSeca && presentadorSeca.EstaActiva ? presentadorSeca : null,
            PracticaSecadoMercado.Desembarco => presentadorPesca && presentadorPesca.EstaActiva ? presentadorPesca : null,
            _ => null,
        };

        /// <summary>Distancia horizontal actual de quien seca desde su sitio base (acotada a 1,80 m).</summary>
        public float DesplazamientoSecaActual
        {
            get
            {
                if (!cuerpoSeca) return 0f;
                Vector3 lp = cuerpoSeca.localPosition;
                return new Vector2(lp.x, lp.z).magnitude;
            }
        }

        public bool QuienSecaEnExtremoAbierto =>
            practicaActiva == PracticaSecadoMercado.Atado &&
            !pausado && !silencioPorTrato && !VendedorRespondiendo &&
            cuerpoSeca != null && DesplazamientoSecaActual >= 0.45f;

        public bool QuienSecaVolviendo =>
            practicaActiva != PracticaSecadoMercado.Atado &&
            !VendedorRespondiendo && !silencioPorTrato &&
            cuerpoSeca != null && DesplazamientoSecaActual > 0.02f;

        /// <summary>Posición del habitante observado en secado (pecho) para despejar columnas y franjas en vista.</summary>
        public Vector3? PuntoAtencionHabitanteSeco
        {
            get
            {
                if (practicaActiva == PracticaSecadoMercado.Atado && cuerpoSeca)
                    return cuerpoSeca.position + Vector3.up * 1.25f;
                if (practicaActiva == PracticaSecadoMercado.Desembarco && cuerpoPesca)
                    return cuerpoPesca.position + Vector3.up * 1.05f;
                if (cuerpoSeca)
                    return cuerpoSeca.position + Vector3.up * 1.25f;
                return null;
            }
        }

        /// <summary>
        /// Verifica que en ningún habitante de secado compitan dos controladores de manos a la vez
        /// (PresentadorCestaSemantica frente a RespuestaVendedorMercado o GestorDeIntercambioMercado).
        /// </summary>
        public bool TieneUnSoloControladorDeManosEnSeco
        {
            get
            {
                bool secaPorCesta = presentadorSeca && presentadorSeca.EstaActiva && !presentadorSeca.ControlCedidoTemporalmente;
                bool pescaPorCesta = presentadorPesca && presentadorPesca.EstaActiva && !presentadorPesca.ControlCedidoTemporalmente;
                if (secaPorCesta && pescaPorCesta) return false;
                if (silencioPorTrato && (secaPorCesta || pescaPorCesta)) return false;
                if (VendedorRespondiendo && secaPorCesta) return false;
                return true;
            }
        }

        public Transform HabitanteProtagonista => practicaActiva switch
        {
            PracticaSecadoMercado.Atado => cuerpoSeca ? cuerpoSeca : (habSeca ? habSeca.transform : null),
            PracticaSecadoMercado.Desembarco => cuerpoPesca ? cuerpoPesca : (habPesca ? habPesca.transform : null),
            _ => null,
        };

        public Transform ObjetoProtagonista => practicaActiva switch
        {
            PracticaSecadoMercado.Atado => secadero,
            PracticaSecadoMercado.Desembarco => red,
            _ => null,
        };

        bool VendedorRespondiendo => respSeca && (respSeca.EstaRespondiendo || respSeca.EstaVolviendo || respSeca.EstaCelebrando);

        public void FijarContextoVista(Camera camara, Transform figura)
        {
            camaraVista = camara;
            figuraVista = figura;
        }

        public void Configurar(PuestoMercadoJuego puestoSeco)
        {
            RestaurarObjetosSeco();
            RestaurarPresentadoresInmediato();
            RestaurarDesplazamientosInmediato();
            if (puestoSeco?.Signo == null) return;

            SignoEnEscena signo = puestoSeco.Signo;
            raizPuesto = signo.transform;
            frentePuestoMundo = puestoSeco.PosicionFrente;

            VarianteVisualDeUso vSeca = signo.BuscarVariante("quien-seca");
            VarianteVisualDeUso vPesca = signo.BuscarVariante("quien-pesca");

            habSeca = vSeca != null ? vSeca.habitante : null;
            habPesca = vPesca != null ? vPesca.habitante : null;
            esqSeca = habSeca ? IkManosIntercambio.ObtenerEsqueletoOriginal(habSeca.transform) : null;
            esqPesca = habPesca ? IkManosIntercambio.ObtenerEsqueletoOriginal(habPesca.transform) : null;
            respSeca = habSeca ? habSeca.GetComponentInChildren<RespuestaVendedorMercado>(true) : null;
            compSeca = habSeca ? habSeca.GetComponentInChildren<ComportamientoPersonaje>(true) : null;

            // Conecta el presentador reutilizable en ejecución, sin tocar Mercado.unity.
            presentadorSeca = habSeca ? PresentadorCestaSemantica.Conectar(habSeca) : null;
            presentadorPesca = habPesca ? PresentadorCestaSemantica.Conectar(habPesca) : null;

            cuerpoSeca = presentadorSeca ? presentadorSeca.RaizEsqueleto : (compSeca ? compSeca.transform : null);
            cuerpoPesca = presentadorPesca ? presentadorPesca.RaizEsqueleto : null;

            RecogerRenderersCuerpo(cuerpoSeca, renderersSeca);
            RecogerRenderersCuerpo(cuerpoPesca, renderersPesca);

            secadero = BuscarHijo(signo.transform, "Pez_Colgado") ?? BuscarHijo(signo.transform, "Secadero");
            if (secadero)
            {
                posBaseSecadero = secadero.localPosition;
                rotBaseSecadero = secadero.localRotation;
                baseSecaderoGuardada = true;
            }

            red = BuscarHijo(signo.transform, "Red");
            if (red)
            {
                posBaseRed = red.localPosition;
                rotBaseRed = red.localRotation;
                baseRedGuardada = true;
            }
        }

        public void FijarPractica(PracticaSecadoMercado nuevaPractica, bool sustitutiva = false)
        {
            if (practicaActiva == nuevaPractica && esSustitutiva == sustitutiva)
            {
                SincronizarPresentadoresSeco();
                return;
            }

            RestaurarObjetosSeco();
            practicaActiva = nuevaPractica;
            esSustitutiva = nuevaPractica != PracticaSecadoMercado.Ninguna && sustitutiva;
            reloj = 0f;
            if (practicaActiva == PracticaSecadoMercado.Ninguna)
                intensidadVisual = 0f;

            if (practicaActiva == PracticaSecadoMercado.Atado)
                CalcularObjetivoSalidaSeca();
            else
                tieneObjetivoSalidaSeca = false;

            SincronizarPresentadoresSeco();
        }

        public void FijarComposicionReducida(int composicion)
        {
            if (presentadorSeca) presentadorSeca.FijarComposicionReducida(composicion);
            if (presentadorPesca) presentadorPesca.FijarComposicionReducida(composicion);
        }

        /// <summary>
        /// Cancela la práctica activa: cede de inmediato las manos/cesta y permite a quien seca volver andando a su sitio.
        /// En movimiento reducido vuelve a su sitio de inmediato sin desplazamiento continuo.
        /// </summary>
        public void Limpiar()
        {
            practicaActiva = PracticaSecadoMercado.Ninguna;
            esSustitutiva = false;
            reloj = 0f;
            intensidadVisual = 0f;
            tieneObjetivoSalidaSeca = false;
            RestaurarObjetosSeco();
            RestaurarPresentadoresInmediato();
            AplicarClaridadCuerpo(renderersSeca, ref claridadSeca, 0f);
            AplicarClaridadCuerpo(renderersPesca, ref claridadPesca, 0f);
            RestaurarCuerpoPescaInmediato();
            if (OpcionesDelJuego.ReducirMovimiento)
                RestaurarCuerpoSecaInmediato();
        }

        /// <summary>Limpia y devuelve de inmediato todas las posiciones y rotaciones base (p. ej. al salir o reiniciar).</summary>
        public void LimpiarInmediato()
        {
            Limpiar();
            RestaurarDesplazamientosInmediato();
        }

        public void IniciarSustitutivaEnPuestoExterno(Transform habitante, Transform objetoOficio)
        {
            LimpiarSustitutivaExterna();
            habitanteSustitutivoExterno = habitante;
            esqSustitutivoExterno = habitante ? IkManosIntercambio.ObtenerEsqueletoOriginal(habitante) : null;
            objetoSustitutivoExterno = objetoOficio;
            if (objetoSustitutivoExterno)
            {
                posBaseObjetoExterno = objetoSustitutivoExterno.localPosition;
                rotBaseObjetoExterno = objetoSustitutivoExterno.localRotation;
                baseObjetoExternoGuardada = true;
            }
        }

        public void LimpiarSustitutivaExterna()
        {
            if (objetoSustitutivoExterno && baseObjetoExternoGuardada)
            {
                objetoSustitutivoExterno.localPosition = posBaseObjetoExterno;
                objetoSustitutivoExterno.localRotation = rotBaseObjetoExterno;
            }
            habitanteSustitutivoExterno = null;
            esqSustitutivoExterno = null;
            objetoSustitutivoExterno = null;
            baseObjetoExternoGuardada = false;
        }

        void OnDisable()
        {
            RestaurarObjetosSeco();
            RestaurarPresentadoresInmediato();
            RestaurarDesplazamientosInmediato();
            LimpiarSustitutivaExterna();
        }

        void OnDestroy()
        {
            RestaurarObjetosSeco();
            RestaurarPresentadoresInmediato();
            RestaurarDesplazamientosInmediato();
            LimpiarSustitutivaExterna();
        }

        void LateUpdate()
        {
            SincronizarPresentadoresSeco();

            if (pausado)
            {
                if (compSeca && !VendedorRespondiendo) compSeca.IntensidadPaso = 0f;
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (VendedorRespondiendo || silencioPorTrato)
            {
                intensidadVisual = 0f;
                RestaurarObjetosSeco();
                AplicarClaridadCuerpo(renderersSeca, ref claridadSeca, 0f);
                AplicarClaridadCuerpo(renderersPesca, ref claridadPesca, 0f);
                if (silencioPorTrato)
                    RestaurarDesplazamientosInmediato();
                else
                    RestaurarCuerpoPescaInmediato();
                return;
            }

            if (practicaActiva != PracticaSecadoMercado.Ninguna)
            {
                reloj += dt;
                intensidadVisual = reducir ? 1f : Mathf.MoveTowards(intensidadVisual, 1f, dt * 6f);
                ActualizarPuestaEnEscenaSeco(practicaActiva, dt, reducir);
                AplicarPracticaSecado(practicaActiva, reducir);
            }
            else
            {
                intensidadVisual = 0f;
                RestaurarObjetosSeco();
                ActualizarRetornoSecaYReposoPesca(dt, reducir);
            }

            if (habitanteSustitutivoExterno != null)
                AplicarSustitutivaExterna(reducir);
        }

        void SincronizarPresentadoresSeco()
        {
            bool congelarEnPausa = pausado && esSustitutiva && !silencioPorTrato && !VendedorRespondiendo;
            if (presentadorSeca) presentadorSeca.Pausado = congelarEnPausa;
            if (presentadorPesca) presentadorPesca.Pausado = congelarEnPausa;
            if (congelarEnPausa) return;

            bool debeCeder = pausado || silencioPorTrato || VendedorRespondiendo || practicaActiva == PracticaSecadoMercado.Ninguna;
            if (debeCeder)
            {
                RestaurarPresentadoresInmediato();
                return;
            }

            GestoSemanticoCesta gesto = esSustitutiva ? GestoSemanticoCesta.Pasar : GestoSemanticoCesta.Cargar;
            bool inmediato = OpcionesDelJuego.ReducirMovimiento;

            if (practicaActiva == PracticaSecadoMercado.Atado)
            {
                if (presentadorPesca && presentadorPesca.EstaActiva)
                    presentadorPesca.RestaurarPresentacionPrevia(inmediato: true);

                // Lado +1 proyecta el atado alto de quien seca hacia el espacio abierto del pasillo.
                if (presentadorSeca && (!presentadorSeca.EstaActiva || presentadorSeca.CargaActiva != CargaSemanticaCesta.AtadoDeSecado || presentadorSeca.GestoActivo != gesto))
                    presentadorSeca.Ensayar(UsoDeSecado.QuienSeca, gesto, objetivoEntrega: figuraVista, inmediato: inmediato, ladoCesta: 1);
            }
            else if (practicaActiva == PracticaSecadoMercado.Desembarco)
            {
                if (presentadorSeca && presentadorSeca.EstaActiva)
                    presentadorSeca.RestaurarPresentacionPrevia(inmediato: true);

                // Lado -1 proyecta la cesta mojada baja de quien pesca hacia el suelo abierto (fuera de la red).
                if (presentadorPesca && (!presentadorPesca.EstaActiva || presentadorPesca.CargaActiva != CargaSemanticaCesta.CestaMojadaDesembarco || presentadorPesca.GestoActivo != gesto))
                    presentadorPesca.Ensayar(UsoDeSecado.QuienPesca, gesto, objetivoEntrega: figuraVista, inmediato: inmediato, ladoCesta: -1);
            }
        }

        void CalcularObjetivoSalidaSeca()
        {
            tieneObjetivoSalidaSeca = false;
            if (!habSeca || !raizPuesto) return;

            Camera cam = camaraVista ? camaraVista : Camera.main;
            Vector3 camPos = cam ? cam.transform.position : Vector3.zero;
            Vector3 posPescaMundo = habPesca ? habPesca.transform.position : new Vector3(-999f, 0f, -999f);

            Vector3 mejorLocal = Vector3.zero;
            float mejorPuntaje = float.PositiveInfinity;

            for (int i = 0; i < CandidatosExtremoAbiertoSeco.Length; i++)
            {
                Vector3 candMundo = raizPuesto.TransformPoint(CandidatosExtremoAbiertoSeco[i]);
                candMundo.y = habSeca.transform.position.y;
                Vector3 candLocal = habSeca.transform.InverseTransformPoint(candMundo);
                candLocal.y = 0f;

                float mag = new Vector2(candLocal.x, candLocal.z).magnitude;
                if (mag > LogicaSemanticaMercado.AlcanceSalidaSeca)
                    candLocal *= LogicaSemanticaMercado.AlcanceSalidaSeca / mag;

                Vector3 mundoAcotado = habSeca.transform.TransformPoint(candLocal);
                if (Vector2.Distance(new Vector2(mundoAcotado.x, mundoAcotado.z), new Vector2(posPescaMundo.x, posPescaMundo.z)) < 0.85f)
                    continue;
                if (SolapaMostrador(mundoAcotado))
                    continue;

                float puntaje = i * 0.25f;
                if (cam)
                {
                    Vector3 torso = mundoAcotado + Vector3.up * 1.18f;
                    Vector3 atadoAlto = mundoAcotado + Vector3.up * 1.56f;
                    Vector3 vp = cam.WorldToViewportPoint(torso);
                    bool enCuadro = vp.z > 0.35f && vp.x >= 0.06f && vp.x <= 0.94f && vp.y >= 0.06f && vp.y <= 0.94f;
                    if (!enCuadro) puntaje += 5f;
                    if (EstaBloqueadoDesdeCamara(camPos, torso) || RespuestaVendedorMercado.TapadoPorCaminoDeTinta(camPos, torso))
                        puntaje += 8f;
                    if (EstaBloqueadoDesdeCamara(camPos, atadoAlto) || RespuestaVendedorMercado.TapadoPorCaminoDeTinta(camPos, atadoAlto))
                        puntaje += 6f;
                }

                if (puntaje < mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejorLocal = candLocal;
                }
            }

            if (mejorPuntaje == float.PositiveInfinity)
            {
                Vector3 respaldoMundo = raizPuesto.TransformPoint(CandidatosExtremoAbiertoSeco[0]);
                mejorLocal = habSeca.transform.InverseTransformPoint(respaldoMundo);
                mejorLocal.y = 0f;
                float m = new Vector2(mejorLocal.x, mejorLocal.z).magnitude;
                if (m > LogicaSemanticaMercado.AlcanceSalidaSeca)
                    mejorLocal *= LogicaSemanticaMercado.AlcanceSalidaSeca / m;
            }

            objetivoSalidaSecaLocal = mejorLocal;
            Vector3 interP = new(CandidatosExtremoAbiertoSeco[0].x, 0f, -0.42f);
            Vector3 interLocal = habSeca.transform.InverseTransformPoint(raizPuesto.TransformPoint(interP));
            interLocal.y = 0f;
            float mInter = new Vector2(interLocal.x, interLocal.z).magnitude;
            if (mInter > LogicaSemanticaMercado.AlcanceSalidaSeca)
                interLocal *= LogicaSemanticaMercado.AlcanceSalidaSeca / mInter;
            pasoIntermedioSecaLocal = interLocal;
            tieneObjetivoSalidaSeca = true;
        }

        void ActualizarPuestaEnEscenaSeco(PracticaSecadoMercado practica, float dt, bool reducir)
        {
            if (practica == PracticaSecadoMercado.Atado)
            {
                if (!tieneObjetivoSalidaSeca)
                    CalcularObjetivoSalidaSeca();

                ActualizarSalidaQuienSeca(dt, reducir);
                ActualizarReposoQuienPesca(dt, reducir);
                AplicarClaridadCuerpo(renderersSeca, ref claridadSeca, reducir ? 1f : Mathf.MoveTowards(claridadSeca, 1f, dt * 4.5f));
                AplicarClaridadCuerpo(renderersPesca, ref claridadPesca, reducir ? 0f : Mathf.MoveTowards(claridadPesca, 0f, dt * 5.0f));
            }
            else if (practica == PracticaSecadoMercado.Desembarco)
            {
                ActualizarRetornoQuienSeca(dt, reducir);
                ActualizarPosturaBajaQuienPesca(dt, reducir);
                AplicarClaridadCuerpo(renderersSeca, ref claridadSeca, reducir ? 0f : Mathf.MoveTowards(claridadSeca, 0f, dt * 5.0f));
                AplicarClaridadCuerpo(renderersPesca, ref claridadPesca, reducir ? 1f : Mathf.MoveTowards(claridadPesca, 1f, dt * 4.5f));
            }
        }

        void ActualizarRetornoSecaYReposoPesca(float dt, bool reducir)
        {
            ActualizarRetornoQuienSeca(dt, reducir);
            ActualizarReposoQuienPesca(dt, reducir);
            AplicarClaridadCuerpo(renderersSeca, ref claridadSeca, reducir ? 0f : Mathf.MoveTowards(claridadSeca, 0f, dt * 5.0f));
            AplicarClaridadCuerpo(renderersPesca, ref claridadPesca, reducir ? 0f : Mathf.MoveTowards(claridadPesca, 0f, dt * 5.0f));
        }

        void ActualizarSalidaQuienSeca(float dt, bool reducir)
        {
            if (!cuerpoSeca || !habSeca) return;

            // Perfil tres cuartos hacia el pasillo abierto para recortar el atado alto fuera del poste del mostrador.
            Quaternion rotFrente = CalcularRotacionTresCuartos(habSeca.transform, cuerpoSeca.position, sesgoGrados: 48f);
            if (reducir)
            {
                cuerpoSeca.localPosition = objetivoSalidaSecaLocal;
                cuerpoSeca.localRotation = rotFrente;
                if (compSeca) compSeca.IntensidadPaso = 0f;
                return;
            }

            Vector3 actual = cuerpoSeca.localPosition;
            actual.y = 0f;
            float distFinal = Vector3.Distance(actual, objetivoSalidaSecaLocal);
            if (distFinal <= 0.04f)
            {
                cuerpoSeca.localPosition = objetivoSalidaSecaLocal;
                cuerpoSeca.localRotation = Quaternion.Slerp(cuerpoSeca.localRotation, rotFrente, 1f - Mathf.Exp(-VelocidadGiroHabitante * dt));
                if (compSeca) compSeca.IntensidadPaso = 0f;
                return;
            }

            // Rodea el extremo del mostrador pasando por el punto intermedio lateral si todavía está detrás.
            bool usarIntermedio = actual.z < 0.02f && Vector3.Distance(actual, pasoIntermedioSecaLocal) > 0.14f &&
                                  Vector3.Dot((pasoIntermedioSecaLocal - actual).normalized, (objetivoSalidaSecaLocal - actual).normalized) < 0.94f;
            Vector3 meta = usarIntermedio ? pasoIntermedioSecaLocal : objetivoSalidaSecaLocal;
            Vector3 siguiente = Vector3.MoveTowards(actual, meta, VelocidadPasoSeca * dt);
            float mag = new Vector2(siguiente.x, siguiente.z).magnitude;
            if (mag > LogicaSemanticaMercado.AlcanceSalidaSeca)
                siguiente *= LogicaSemanticaMercado.AlcanceSalidaSeca / mag;

            Vector3 dirPaso = siguiente - actual;
            dirPaso.y = 0f;
            cuerpoSeca.localPosition = siguiente;
            if (dirPaso.sqrMagnitude > 0.00001f)
            {
                Quaternion rotCamino = Quaternion.LookRotation(dirPaso.normalized, Vector3.up);
                cuerpoSeca.localRotation = Quaternion.Slerp(cuerpoSeca.localRotation, rotCamino, 1f - Mathf.Exp(-VelocidadGiroHabitante * dt));
            }
            if (compSeca) compSeca.IntensidadPaso = 0.85f;
        }

        void ActualizarRetornoQuienSeca(float dt, bool reducir)
        {
            if (!cuerpoSeca) return;

            if (reducir)
            {
                RestaurarCuerpoSecaInmediato();
                return;
            }

            Vector3 actual = cuerpoSeca.localPosition;
            actual.y = 0f;
            if (actual.sqrMagnitude <= 0.0004f)
            {
                cuerpoSeca.localPosition = Vector3.zero;
                cuerpoSeca.localRotation = Quaternion.Slerp(cuerpoSeca.localRotation, Quaternion.identity, 1f - Mathf.Exp(-VelocidadGiroHabitante * dt));
                if (compSeca) compSeca.IntensidadPaso = 0f;
                return;
            }

            bool usarIntermedio = actual.z > 0.08f && Vector3.Distance(actual, pasoIntermedioSecaLocal) > 0.14f;
            Vector3 meta = usarIntermedio ? pasoIntermedioSecaLocal : Vector3.zero;
            Vector3 siguiente = Vector3.MoveTowards(actual, meta, VelocidadPasoSeca * dt);
            Vector3 dirPaso = siguiente - actual;
            dirPaso.y = 0f;
            cuerpoSeca.localPosition = siguiente;
            if (dirPaso.sqrMagnitude > 0.00001f)
            {
                Quaternion rotVuelta = Quaternion.LookRotation(dirPaso.normalized, Vector3.up);
                cuerpoSeca.localRotation = Quaternion.Slerp(cuerpoSeca.localRotation, rotVuelta, 1f - Mathf.Exp(-VelocidadGiroHabitante * dt));
            }
            if (compSeca) compSeca.IntensidadPaso = 0.82f;
        }

        void ActualizarPosturaBajaQuienPesca(float dt, bool reducir)
        {
            if (!cuerpoPesca || !habPesca) return;

            // Gira tres cuartos hacia el pasillo/cámara y baja ligeramente el centro de gravedad (flexión natural bajo peso mojado)
            // para que su silueta baja con cesta vencida se recorte nítida a 320 px frente a la silueta alta de quien seca.
            Quaternion rotTresCuartos = CalcularRotacionTresCuartos(habPesca.transform, cuerpoPesca.position, sesgoGrados: 78f);
            Vector3 posBaja = new(0f, FlexionRodillaDesembarco, 0f);
            if (reducir)
            {
                cuerpoPesca.localPosition = posBaja;
                cuerpoPesca.localRotation = rotTresCuartos;
            }
            else
            {
                float k = 1f - Mathf.Exp(-VelocidadGiroHabitante * dt);
                cuerpoPesca.localPosition = Vector3.Lerp(cuerpoPesca.localPosition, posBaja, k);
                cuerpoPesca.localRotation = Quaternion.Slerp(cuerpoPesca.localRotation, rotTresCuartos, k);
            }
        }

        void ActualizarReposoQuienPesca(float dt, bool reducir)
        {
            if (!cuerpoPesca) return;
            if (reducir)
            {
                RestaurarCuerpoPescaInmediato();
                return;
            }

            float k = 1f - Mathf.Exp(-VelocidadGiroHabitante * dt);
            cuerpoPesca.localPosition = Vector3.Lerp(cuerpoPesca.localPosition, Vector3.zero, k);
            cuerpoPesca.localRotation = Quaternion.Slerp(cuerpoPesca.localRotation, Quaternion.identity, k);
        }

        Quaternion CalcularRotacionTresCuartos(Transform padreHabitante, Vector3 posMundo, float sesgoGrados)
        {
            Vector3 destino = figuraVista ? figuraVista.position : frentePuestoMundo;
            Vector3 dirMundo = destino - posMundo;
            dirMundo.y = 0f;
            if (dirMundo.sqrMagnitude < 0.01f) return Quaternion.identity;

            Vector3 dirLocal = padreHabitante.InverseTransformDirection(dirMundo.normalized);
            dirLocal.y = 0f;
            if (dirLocal.sqrMagnitude < 0.001f) return Quaternion.identity;
            float yaw = Mathf.Atan2(dirLocal.x, dirLocal.z) * Mathf.Rad2Deg + sesgoGrados;
            return Quaternion.Euler(0f, yaw, 0f);
        }

        void RestaurarDesplazamientosInmediato()
        {
            RestaurarCuerpoSecaInmediato();
            RestaurarCuerpoPescaInmediato();
            AplicarClaridadCuerpo(renderersSeca, ref claridadSeca, 0f);
            AplicarClaridadCuerpo(renderersPesca, ref claridadPesca, 0f);
        }

        void RestaurarCuerpoSecaInmediato()
        {
            if (cuerpoSeca && !VendedorRespondiendo)
            {
                cuerpoSeca.localPosition = Vector3.zero;
                cuerpoSeca.localRotation = Quaternion.identity;
            }
            if (compSeca && !VendedorRespondiendo) compSeca.IntensidadPaso = 0f;
        }

        void RestaurarCuerpoPescaInmediato()
        {
            if (cuerpoPesca)
            {
                cuerpoPesca.localPosition = Vector3.zero;
                cuerpoPesca.localRotation = Quaternion.identity;
            }
        }

        void AplicarClaridadCuerpo(List<Renderer> lista, ref float valorActual, float objetivo)
        {
            if (Mathf.Approximately(valorActual, objetivo)) return;
            valorActual = Mathf.Clamp01(objetivo);
            bloqueClaridad ??= new MaterialPropertyBlock();

            Vector4 tinte = valorActual > 0.005f
                ? new Vector4(0.90f, 0.90f, 0.90f, 0.62f * valorActual)
                : Vector4.zero;
            float resalte = 0.55f * valorActual;

            for (int i = 0; i < lista.Count; i++)
            {
                Renderer r = lista[i];
                if (!r) continue;
                r.GetPropertyBlock(bloqueClaridad);
                bloqueClaridad.SetVector(IdTinteDirecto, tinte);
                bloqueClaridad.SetFloat(IdResalteTinta, resalte);
                r.SetPropertyBlock(bloqueClaridad);
            }
        }

        static void RecogerRenderersCuerpo(Transform raiz, List<Renderer> destino)
        {
            destino.Clear();
            if (!raiz) return;
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (!r) continue;
                if (r.GetComponentInParent<CestaRemendada>(true)) continue;
                Material m = r.sharedMaterial;
                if (m && m.shader && m.shader.name == "PortSemblant/Grisalla")
                    destino.Add(r);
            }
        }

        bool SolapaMostrador(Vector3 piesMundo)
        {
            int hits = Physics.OverlapCapsuleNonAlloc(
                piesMundo + Vector3.up * 0.40f,
                piesMundo + Vector3.up * 1.50f,
                0.24f,
                bufferSolape,
                OclusionCamara.MascaraPorDefecto,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits; i++)
            {
                Collider c = bufferSolape[i];
                if (!c) continue;
                if (habSeca && c.transform.IsChildOf(habSeca.transform)) continue;
                if (habPesca && c.transform.IsChildOf(habPesca.transform)) continue;
                if (figuraVista && c.transform.IsChildOf(figuraVista)) continue;
                return true;
            }
            return false;
        }

        bool EstaBloqueadoDesdeCamara(Vector3 origen, Vector3 destino)
        {
            Vector3 delta = destino - origen;
            float dist = delta.magnitude;
            if (dist < 0.25f) return false;
            int hits = Physics.RaycastNonAlloc(
                origen, delta / dist, bufferRayos, dist - 0.18f,
                OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                Collider c = bufferRayos[i].collider;
                if (!c) continue;
                if (habSeca && c.transform.IsChildOf(habSeca.transform)) continue;
                if (figuraVista && c.transform.IsChildOf(figuraVista)) continue;
                if (RespuestaVendedorMercado.EsObstaculoVisualmenteApartado(c)) continue;
                return true;
            }
            return false;
        }

        void RestaurarPresentadoresInmediato()
        {
            if (presentadorSeca)
            {
                presentadorSeca.Pausado = false;
                if (presentadorSeca.EstaActiva)
                    presentadorSeca.RestaurarPresentacionPrevia(inmediato: true);
            }
            if (presentadorPesca)
            {
                presentadorPesca.Pausado = false;
                if (presentadorPesca.EstaActiva)
                    presentadorPesca.RestaurarPresentacionPrevia(inmediato: true);
            }
        }

        void AplicarPracticaSecado(PracticaSecadoMercado practica, bool reducir)
        {
            float pulso = reducir ? 1f : (0.5f + 0.5f * Mathf.Sin(reloj * 4.4f));

            if (practica == PracticaSecadoMercado.Atado)
            {
                RestaurarRed();
                if (secadero && baseSecaderoGuardada)
                {
                    // Indicio ambiental sobre el secadero mientras PresentadorCestaSemantica lleva en exclusiva las manos.
                    float tens = reducir ? 0.045f : (0.035f + 0.035f * pulso);
                    float giro = reducir ? 5.5f : (Mathf.Sin(reloj * 4.4f) * 7.5f);
                    secadero.localPosition = posBaseSecadero + new Vector3(0f, tens, 0f);
                    secadero.localRotation = rotBaseSecadero * Quaternion.Euler(0f, 0f, giro);
                }

                // Un solo controlador de manos: solo recurre al respaldo IK si faltara PresentadorCestaSemantica.
                if (habSeca && esqSeca != null && (!presentadorSeca || !presentadorSeca.EstaActiva))
                {
                    Vector3 ancla = secadero
                        ? secadero.position
                        : habSeca.transform.position + habSeca.transform.forward * 0.65f + Vector3.up * 1.45f;
                    AplicarGestoAtado(habSeca.transform, esqSeca, ancla, pulso, reducir);
                }
            }
            else if (practica == PracticaSecadoMercado.Desembarco)
            {
                RestaurarSecadero();
                if (red && baseRedGuardada)
                {
                    // Indicio ambiental sobre la red mientras PresentadorCestaSemantica lleva en exclusiva las manos.
                    float alzada = reducir ? 0.055f : (0.04f + 0.04f * pulso);
                    float vaiven = reducir ? -6.5f : (Mathf.Sin(reloj * 3.8f) * 8.5f);
                    red.localPosition = posBaseRed + new Vector3(0f, alzada, 0f);
                    red.localRotation = rotBaseRed * Quaternion.Euler(vaiven, 0f, vaiven * 0.4f);
                }

                // Un solo controlador de manos: solo recurre al respaldo IK si faltara PresentadorCestaSemantica.
                if (habPesca && esqPesca != null && (!presentadorPesca || !presentadorPesca.EstaActiva))
                {
                    Vector3 anclaRed = red
                        ? red.position + Vector3.up * 0.72f
                        : habPesca.transform.position + habPesca.transform.right * 0.55f + Vector3.up * 1.15f;
                    AplicarGestoDesembarco(habPesca.transform, esqPesca, anclaRed, pulso, reducir);
                }
            }
        }

        static void AplicarGestoAtado(Transform raiz, EsqueletoPersonaje esq, Vector3 puntoSecadero, float pulso, bool reducir)
        {
            IkManosIntercambio.LimpiarArticulacionesBrazos(esq, raiz);

            Vector3 hacia = puntoSecadero - raiz.position;
            hacia.y = 0f;
            Vector3 dir = hacia.sqrMagnitude > 0.01f ? hacia.normalized : raiz.forward;
            Vector3 der = Vector3.Cross(Vector3.up, dir).normalized;

            float tiron = reducir ? 0.06f : (pulso * 0.11f);
            Vector3 objetivoD = raiz.position + Vector3.up * (1.36f + tiron) + dir * 0.42f + der * 0.16f;
            Vector3 objetivoI = raiz.position + Vector3.up * (1.30f - tiron * 0.4f) + dir * 0.38f - der * 0.18f;

            Vector3 poloD = IkManosIntercambio.CalcularPoloNatural(esq, raiz, derecha: true);
            Vector3 poloI = IkManosIntercambio.CalcularPoloNatural(esq, raiz, derecha: false);
            IkManosIntercambio.ResolverBrazo(esq, true, IkManosIntercambio.AcotarEnAlcancePropio(esq, true, objetivoD), poloD, 0.92f);
            IkManosIntercambio.ResolverBrazo(esq, false, IkManosIntercambio.AcotarEnAlcancePropio(esq, false, objetivoI), poloI, 0.92f);

            if (esq.Cabeza)
                esq.Cabeza.localRotation *= Quaternion.Euler(-10f, -14f, 0f);
        }

        static void AplicarGestoDesembarco(Transform raiz, EsqueletoPersonaje esq, Vector3 puntoRed, float pulso, bool reducir)
        {
            IkManosIntercambio.LimpiarArticulacionesBrazos(esq, raiz);

            Vector3 haciaRed = puntoRed - raiz.position;
            haciaRed.y = 0f;
            Vector3 dirRed = haciaRed.sqrMagnitude > 0.01f ? haciaRed.normalized : raiz.right;
            Vector3 llegada = raiz.forward;

            float recogida = reducir ? 0.08f : (pulso * 0.14f);
            Vector3 objetivoD = raiz.position + Vector3.up * (1.16f + recogida) + dirRed * 0.48f;
            Vector3 objetivoI = raiz.position + Vector3.up * 1.24f + llegada * 0.44f - raiz.right * (0.26f + recogida * 0.5f);

            Vector3 poloD = IkManosIntercambio.CalcularPoloNatural(esq, raiz, derecha: true);
            Vector3 poloI = IkManosIntercambio.CalcularPoloNatural(esq, raiz, derecha: false);
            IkManosIntercambio.ResolverBrazo(esq, true, IkManosIntercambio.AcotarEnAlcancePropio(esq, true, objetivoD), poloD, 0.92f);
            IkManosIntercambio.ResolverBrazo(esq, false, IkManosIntercambio.AcotarEnAlcancePropio(esq, false, objetivoI), poloI, 0.92f);

            if (esq.Cabeza)
                esq.Cabeza.localRotation *= Quaternion.Euler(4f, 18f, 0f);
        }

        void AplicarSustitutivaExterna(bool reducir)
        {
            float pulso = reducir ? 1f : (0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f));
            if (objetoSustitutivoExterno && baseObjetoExternoGuardada)
            {
                float salto = reducir ? 0.05f : (0.04f + 0.04f * pulso);
                objetoSustitutivoExterno.localPosition = posBaseObjetoExterno + Vector3.up * salto;
            }

            if (esqSustitutivoExterno != null && habitanteSustitutivoExterno)
            {
                Vector3 objetivo = objetoSustitutivoExterno
                    ? objetoSustitutivoExterno.position
                    : habitanteSustitutivoExterno.position + habitanteSustitutivoExterno.forward * 0.48f + Vector3.up * 1.22f;
                IkManosIntercambio.LimpiarArticulacionesBrazos(esqSustitutivoExterno, habitanteSustitutivoExterno);
                Vector3 poloD = IkManosIntercambio.CalcularPoloNatural(esqSustitutivoExterno, habitanteSustitutivoExterno, derecha: true);
                IkManosIntercambio.ResolverBrazo(
                    esqSustitutivoExterno, true,
                    IkManosIntercambio.AcotarEnAlcancePropio(esqSustitutivoExterno, true, objetivo),
                    poloD, 0.88f);
            }
        }

        void RestaurarObjetosSeco()
        {
            RestaurarSecadero();
            RestaurarRed();
        }

        void RestaurarSecadero()
        {
            if (!secadero || !baseSecaderoGuardada) return;
            secadero.localPosition = posBaseSecadero;
            secadero.localRotation = rotBaseSecadero;
        }

        void RestaurarRed()
        {
            if (!red || !baseRedGuardada) return;
            red.localPosition = posBaseRed;
            red.localRotation = rotBaseRed;
        }

        static Transform BuscarHijo(Transform raiz, string nombre)
        {
            if (!raiz) return null;
            Transform directo = raiz.Find(nombre);
            if (directo) return directo;
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (string.Equals(t.name, nombre, StringComparison.Ordinal))
                    return t;
            return null;
        }
    }
}
