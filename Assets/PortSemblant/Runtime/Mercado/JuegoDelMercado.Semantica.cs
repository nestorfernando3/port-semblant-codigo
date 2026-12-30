using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Semiotica;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Orquestación semiótica en el Mercado de Hierro:
    /// - Único ensayo reversible de secado mediante <see cref="EnsayoDeUso"/> al entrar en alcance de colgar según <see cref="AccionActual"/>.
    /// - Anticipación visible (atado con quien seca saliendo hasta 1,8 m al extremo abierto del mostrador, o desembarco con quien pesca)
    ///   acoplada a <see cref="Continuidad.PresentadorCestaSemantica"/> (un solo controlador de manos).
    /// - Pez cualquiera (P2): al colgar el pez, hasta dos personas con demandas ya mostradas distintas atraídas por la tabla
    ///   se acercan andando por su ruta normal a ambos lados visibles del cartel (elegidos con raycast sin tapar cartel, vendedor ni figura),
    ///   testifican al llegar con su objeto de oficio (tope de espera 8 s; vendedor responde al instante) y luego caminan hacia el puesto
    ///   que sí resuelve su demanda (o compran si el puesto la resuelve). Una sola lectura es válida; nunca se inventa la segunda ni se incluye hielo.
    /// - Enganche de señuelo de pez en suelo sobre la Silueta de 23a sin modificar <c>LogicaSiluetaMercado</c> ni <c>SiluetaDelMercado</c>.
    /// - Acción de uso sustitutiva visible antes del color en el respaldo de 11,4 s cuando falta comprador.
    /// </summary>
    public sealed partial class JuegoDelMercado
    {
        static readonly Vector2[] ColumnasMercadoSemantica =
        {
            new(-5f, 10f), new(5f, 10f),
            new(-5f, 16f), new(5f, 16f),
            new(-5f, 22f), new(5f, 22f),
            new(-5f, 28f), new(5f, 28f),
            new(-5f, 34f), new(5f, 34f),
            new(-5f, 40f), new(5f, 40f),
            new(-5f, 46f), new(5f, 46f),
        };

        sealed class EstadoEsperaPez
        {
            public PuestoMercadoJuego Puesto;
            public DibujoSueltoMercado Dibujo;
            public float RelojEspera;
            public bool HojaSoltadaPorVendedor;
            public readonly List<CompradorDelMercado> Atraidos = new(2);
            public readonly HashSet<CompradorDelMercado> Llegados = new();
            public readonly HashSet<CompradorDelMercado> Finalizados = new();
            public readonly HashSet<CompradorDelMercado> ContadosEnCuadroBajo5m = new();
        }

        readonly EnsayoDeUso ensayoActual = new();
        readonly List<CandidatoTestigoPez> bufferCandidatosTestigo = new(8);
        readonly RaycastHit[] bufferRayosTestigo = new RaycastHit[16];
        readonly Collider[] bufferSolapeTestigo = new Collider[12];
        readonly List<string> bufferDemandasActivasNave = new(6);

        AnticipacionSecadoMercado anticipacionSecado;
        DespejarVista despejarVista;
        DibujoSueltoMercado dibujoPezSenuelo;
        EstadoEsperaPez esperaPezActiva;

        bool bloqueoEnsayoPorCambioControl;
        Vector3 posFiguraAlLimpiarEnsayo;
        DibujoSueltoMercado dibujoAlLimpiarEnsayo;
        bool tieneDispositivoSemantica;
        bool ultimoFueMandoSemantica;
        string puestoSustitutivoExternoActivo = string.Empty;

        public EnsayoDeUso EnsayoActual => ensayoActual;
        public AnticipacionSecadoMercado AnticipacionSecado => anticipacionSecado;
        public PracticaSecadoMercado PracticaSecadoAnticipada =>
            anticipacionSecado ? anticipacionSecado.PracticaActiva : PracticaSecadoMercado.Ninguna;
        public int VecesAccionSustitutiva { get; private set; }
        public string UltimoPuestoAccionSustitutiva { get; private set; } = string.Empty;
        public string UltimaPersonaAccionSustitutiva { get; private set; } = string.Empty;
        public bool TieneSenueloPezEnSuelo => dibujoPezSenuelo != null && dibujoPezSenuelo.PuedeSerAtrapado;
        public Vector3? PosicionSenueloPezActivo => TieneSenueloPezEnSuelo ? dibujoPezSenuelo.PosicionCaptura : (Vector3?)null;
        public bool SiluetaSiguiendoSenueloPez => silueta && silueta.SiguiendoSenueloPez;

        /// <summary>Conteo en vivo de compradores testigos en gesto de pez (estrictamente separado del vendedor).</summary>
        public int TestigosAmbiguosActivos
        {
            get
            {
                int n = 0;
                for (int i = 0; i < compradores.Count; i++)
                    if (compradores[i] && compradores[i].EnTestimonioAmbiguo) n++;
                return n;
            }
        }

        /// <summary>Conteo en vivo de compradores caminando hacia el cartel atraídos por el pez colgado.</summary>
        public int TestigosAtraidosEnCamino
        {
            get
            {
                int n = 0;
                for (int i = 0; i < compradores.Count; i++)
                    if (compradores[i] && compradores[i].EnCaminoTestimonioPez) n++;
                return n;
            }
        }

        /// <summary>Cierto mientras hay compradores atraídos caminando o testificando ante un pez colgado (tope 8 s).</summary>
        public bool EsperaTestimonioPezActiva => esperaPezActiva != null;

        public float RelojEsperaTestimonioPez => esperaPezActiva != null ? esperaPezActiva.RelojEspera : 0f;

        /// <summary>Número de testigos atraídos al colgar el último pez (0, 1 o 2; separado del vendedor).</summary>
        public int UltimoConteoAtraidosPez { get; private set; }

        /// <summary>Número de testigos distintos que llegaron a testificar ante el último pez (0, 1 o 2; separado del vendedor).</summary>
        public int UltimoConteoTestigosPez { get; private set; }

        /// <summary>Número de testigos distintos que testificaron a menos de 5 m y en cuadro sin obstáculo en el último pez (0, 1 o 2).</summary>
        public int UltimoConteoTestigosEnCuadroBajo5m { get; private set; }

        /// <summary>Indica si quien vende ofreció su gesto de oficio ante el último colgado de pez cualquiera.</summary>
        public bool VendedorRespondioAlUltimoPez { get; private set; }

        /// <summary>Total de respuestas de vendedor ante el pez cualquiera (separado del conteo de testigos).</summary>
        public int VecesRespuestaVendedorAlPez { get; private set; }

        public bool TieneAccionSustitutivaActiva(string idSigno = null)
        {
            if (!string.IsNullOrEmpty(idSigno))
                return vigilantesProgreso.TryGetValue(idSigno, out VigilanteProgresoPuesto v) && v.AccionSustitutivaIniciada;

            foreach (VigilanteProgresoPuesto v in vigilantesProgreso.Values)
                if (v.AccionSustitutivaIniciada) return true;
            return false;
        }

        /// <summary>
        /// Evalúa sin alterar ningún comprador cuántas personas distintas con demanda ya mostrada atraída por pez
        /// (según <see cref="TablaDeDibujosMercado"/>) están disponibles para acercarse (0, 1 o 2).
        /// </summary>
        public int ContarTestigosAtraiblesParaPez(PuestoMercadoJuego puestoReferencia = null)
        {
            RecogerCandidatosTestigosPez(puestoReferencia);
            return LogicaSemanticaMercado.ElegirAtraidosParaPez(tabla, bufferCandidatosTestigo).Cantidad;
        }

        /// <summary>
        /// Evalúa sin alterar ningún comprador cuántos testigos distintos con nube activa y demanda atraída por pez
        /// están ahora mismo en cuadro y sin obstáculo ante la cámara real (0, 1 o 2).
        /// </summary>
        public int ContarTestigosElegiblesEnCuadroParaPez(PuestoMercadoJuego puestoReferencia = null)
        {
            RecogerCandidatosTestigosPez(puestoReferencia);
            return LogicaSemanticaMercado.ElegirDosTestigosParaPez(tabla, bufferCandidatosTestigo).Cantidad;
        }

        /// <summary>Comprueba si un comprador concreto es visible en cuadro, sin obstáculo y a menos de 5 m del puesto.</summary>
        public bool EsTestigoVisibleBajo5m(CompradorDelMercado testigo, PuestoMercadoJuego puesto)
        {
            if (!testigo || puesto == null) return false;
            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            if (!cam) return false;
            float distPuesto = DistanciaXZ(testigo.transform.position, puesto.PosicionFrente);
            if (distPuesto >= LogicaSemanticaMercado.DistanciaMaximaTestigoPez) return false;
            return EsTestigoVisibleEnCuadroSinObstaculo(testigo, cam);
        }

        partial void IniciarSemantica()
        {
            if (puestosPorId.TryGetValue(LogicaSemanticaMercado.IdSignoSecado, out PuestoMercadoJuego seco) && seco?.Signo)
            {
                anticipacionSecado = seco.Signo.GetComponent<AnticipacionSecadoMercado>()
                    ?? seco.Signo.gameObject.AddComponent<AnticipacionSecadoMercado>();
                anticipacionSecado.Configurar(seco);
            }

            InputSystem.onDeviceChange -= AlCambiarDispositivoSistemaSemantica;
            InputSystem.onDeviceChange += AlCambiarDispositivoSistemaSemantica;
            OpcionesDelJuego.AlCambiarControles -= LimpiarEnsayoPorCambioDeControl;
            OpcionesDelJuego.AlCambiarControles += LimpiarEnsayoPorCambioDeControl;

            bloqueoEnsayoPorCambioControl = false;
            tieneDispositivoSemantica = false;
            dibujoPezSenuelo = null;
            esperaPezActiva = null;
            puestoSustitutivoExternoActivo = string.Empty;
            UltimoConteoAtraidosPez = 0;
            UltimoConteoTestigosPez = 0;
            UltimoConteoTestigosEnCuadroBajo5m = 0;
            VendedorRespondioAlUltimoPez = false;
            VecesRespuestaVendedorAlPez = 0;
        }

        partial void LiberarSemantica()
        {
            InputSystem.onDeviceChange -= AlCambiarDispositivoSistemaSemantica;
            OpcionesDelJuego.AlCambiarControles -= LimpiarEnsayoPorCambioDeControl;
            RestaurarSemanticaAlSalir();
        }

        void RestaurarSemanticaAlSalir()
        {
            CancelarEnsayoSeco(inmediato: true);
            DetenerTodasLasAccionesSustitutivas();
            DetenerTodosLosTestigosAmbiguos();
            LimpiarAtencionSecundariaDeVista();
            dibujoPezSenuelo = null;
            bloqueoEnsayoPorCambioControl = false;
        }

        void SincronizarSemanticaAlReiniciar()
        {
            CancelarEnsayoSeco(inmediato: true);
            DetenerTodasLasAccionesSustitutivas();
            DetenerTodosLosTestigosAmbiguos();
            LimpiarAtencionSecundariaDeVista();
            dibujoPezSenuelo = null;
            bloqueoEnsayoPorCambioControl = false;
            UltimoConteoAtraidosPez = 0;
            UltimoConteoTestigosPez = 0;
            UltimoConteoTestigosEnCuadroBajo5m = 0;
            VendedorRespondioAlUltimoPez = false;
        }

        void NotificarDispositivoSemantica(InputDevice dispositivo)
        {
            if (dispositivo == null) return;
            bool esMando = dispositivo is Gamepad;
            if (!esMando && dispositivo is not Keyboard && dispositivo is not Mouse) return;

            if (tieneDispositivoSemantica && ultimoFueMandoSemantica != esMando)
                LimpiarEnsayoPorCambioDeControl();

            tieneDispositivoSemantica = true;
            ultimoFueMandoSemantica = esMando;
        }

        void AlCambiarDispositivoSistemaSemantica(InputDevice dispositivo, InputDeviceChange cambio)
        {
            if (cambio == InputDeviceChange.Removed ||
                cambio == InputDeviceChange.Disconnected ||
                cambio == InputDeviceChange.Added ||
                cambio == InputDeviceChange.Reconnected)
            {
                LimpiarEnsayoPorCambioDeControl();
            }
        }

        void LimpiarEnsayoPorCambioDeControl()
        {
            bool habiaEnsayo = ensayoActual.Activo || (anticipacionSecado && anticipacionSecado.Activa && !anticipacionSecado.EsSustitutiva);
            CancelarEnsayoSeco(inmediato: false);
            if (!habiaEnsayo && !figura) return;
            bloqueoEnsayoPorCambioControl = true;
            posFiguraAlLimpiarEnsayo = figura ? figura.transform.position : Vector3.zero;
            dibujoAlLimpiarEnsayo = dibujoLlevado;
        }

        void CancelarEnsayoSeco(bool inmediato = false)
        {
            ensayoActual.Cancelar();
            if (anticipacionSecado && !anticipacionSecado.EsSustitutiva)
            {
                if (inmediato) anticipacionSecado.LimpiarInmediato();
                else anticipacionSecado.Limpiar();
            }
        }

        partial void ActualizarSemantica(float dt, bool bloqueado)
        {
            for (int i = 0; i < compradores.Count; i++)
                if (compradores[i]) compradores[i].PausadoTestimonio = bloqueado;

            bool secoEnTrato = puestosPorId.TryGetValue(LogicaSemanticaMercado.IdSignoSecado, out PuestoMercadoJuego puestoSeco) &&
                               EstaEnTrato(puestoSeco);

            if (anticipacionSecado)
            {
                anticipacionSecado.Pausado = bloqueado;
                anticipacionSecado.SilencioPorTrato = secoEnTrato;
            }

            if (dibujoPezSenuelo && !dibujoPezSenuelo.PuedeSerAtrapado)
                dibujoPezSenuelo = null;

            if (bloqueado || !EsMundo1Activo() || !figura)
            {
                CancelarEnsayoSeco(inmediato: false);
                LimpiarAtencionSecundariaDeVista();
                return;
            }

            ActualizarAtencionSecundariaDeVista(puestoSeco);
            ActualizarEsperaTestimonioPez(dt);

            if (bloqueoEnsayoPorCambioControl)
            {
                bool seMovio = DistanciaXZ(figura.transform.position, posFiguraAlLimpiarEnsayo) >= 0.20f;
                bool cambioDibujo = dibujoLlevado != dibujoAlLimpiarEnsayo;
                bool salioDeAlcance = accionSenaladaActual.Tipo != TipoAccionMercado.ColgarDibujo ||
                                      !accionSenaladaActual.EnAlcance ||
                                      accionSenaladaActual.Puesto == null ||
                                      !string.Equals(accionSenaladaActual.Puesto.IdSigno, LogicaSemanticaMercado.IdSignoSecado, StringComparison.Ordinal);
                if (seMovio || cambioDibujo || salioDeAlcance)
                    bloqueoEnsayoPorCambioControl = false;
            }

            PuestoMercadoJuego puestoAccion = accionSenaladaActual.Puesto;
            string idForma = null;
            string idPersona = null;
            bool puedeEnsayar = !bloqueoEnsayoPorCambioControl &&
                LogicaSemanticaMercado.DebeActivarEnsayoSeco(
                    accionSenaladaActual.Tipo,
                    accionSenaladaActual.EnAlcance,
                    puestoAccion != null ? puestoAccion.IdSigno : null,
                    dibujoLlevado != null ? dibujoLlevado.IdDibujo : null,
                    puestoAccion != null && puestoAccion.EstaRehecho,
                    puestoAccion != null && puestoAccion.PermiteSegundoUso,
                    puestoAccion != null ? puestoAccion.IdPersonaRehecha : null,
                    secoEnTrato,
                    bloqueado: false,
                    tabla,
                    out idForma,
                    out idPersona);

            if (puedeEnsayar)
            {
                ensayoActual.Proponer(LogicaSemanticaMercado.IdSignoSecado, idForma, idPersona);
                if (anticipacionSecado && !anticipacionSecado.EsSustitutiva)
                {
                    Camera cam = camaraEscena ? camaraEscena : Camera.main;
                    anticipacionSecado.FijarContextoVista(cam, figura ? figura.transform : null);
                    anticipacionSecado.FijarPractica(LogicaSemanticaMercado.PracticaParaPersonaSeco(idPersona), sustitutiva: false);
                }
            }
            else
            {
                CancelarEnsayoSeco(inmediato: false);
            }
        }

        void AlColgarEnPuestoSemantica(PuestoMercadoJuego puesto, DibujoSueltoMercado dibujo, bool sirve)
        {
            if (puesto == null || dibujo == null) return;

            if (dibujo == dibujoPezSenuelo)
                dibujoPezSenuelo = null;

            // El ensayo reversible previo al colgado termina al soltar la hoja; nunca autoriza ni bloquea la gramática.
            if (ensayoActual.Activo)
            {
                if (!sirve)
                {
                    RespuestaAlSoltar resp = tabla != null && tabla.EsAmbiguo(dibujo.IdDibujo)
                        ? RespuestaAlSoltar.FaltaEvidencia
                        : RespuestaAlSoltar.Contradice;
                    ensayoActual.Confirmar(ensayoActual.IdSigno, ensayoActual.IdForma, ensayoActual.IdPersona, resp);
                }
                CancelarEnsayoSeco(inmediato: false);
            }

            if (tabla != null && tabla.EsAmbiguo(dibujo.IdDibujo))
            {
                VendedorRespondioAlUltimoPez = false;
                IniciarAtraccionTestigosParaPez(puesto, dibujo);
            }
            else
            {
                AlRetirarORehacerPuestoSemantica(puesto);
            }
        }

        void AlRetirarORehacerPuestoSemantica(PuestoMercadoJuego puesto)
        {
            if (puesto == null) return;
            if (esperaPezActiva != null && esperaPezActiva.Puesto == puesto)
            {
                FinalizarEsperaTestimonioPez(redirigirRestantes: true);
            }
            else
            {
                DetenerTestigosAmbiguosEnPuesto(puesto.IdSigno);
            }
        }

        void RegistrarRespuestaVendedorAlPez(DibujoSueltoMercado dibujo, RespuestaVendedorMercado vendedor)
        {
            if (dibujo == null || tabla == null || !tabla.EsAmbiguo(dibujo.IdDibujo)) return;
            if (!vendedor) return;
            VendedorRespondioAlUltimoPez = true;
            VecesRespuestaVendedorAlPez++;
        }

        void NotificarHojaSoltadaPorVendedorSemantica(PuestoMercadoJuego puesto, DibujoSueltoMercado dibujo)
        {
            if (esperaPezActiva != null && esperaPezActiva.Puesto == puesto && esperaPezActiva.Dibujo == dibujo)
                esperaPezActiva.HojaSoltadaPorVendedor = true;
        }

        static bool EsContextoEsperaPezVigente(EstadoEsperaPez espera)
        {
            if (espera == null || espera.Puesto == null || espera.Dibujo == null) return false;
            if (espera.Puesto.EstaRehecho) return false;
            if (espera.Puesto.DibujoColgado == espera.Dibujo) return true;
            return espera.HojaSoltadaPorVendedor &&
                   espera.Puesto.DibujoColgado == null &&
                   espera.Dibujo.PuedeSerAtrapado;
        }

        void IniciarAtraccionTestigosParaPez(PuestoMercadoJuego puesto, DibujoSueltoMercado dibujo)
        {
            if (esperaPezActiva != null)
                FinalizarEsperaTestimonioPez(redirigirRestantes: true);

            UltimoConteoAtraidosPez = 0;
            UltimoConteoTestigosPez = 0;
            UltimoConteoTestigosEnCuadroBajo5m = 0;

            if (puesto == null || dibujo == null || compradores.Count == 0 || tabla == null) return;

            RecogerCandidatosTestigosPez(puesto);
            AsignacionTestigosPez asig = LogicaSemanticaMercado.ElegirAtraidosParaPez(tabla, bufferCandidatosTestigo);
            if (!asig.Valida || asig.Cantidad == 0) return;

            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            ElegirPuntosFlanqueoParaPez(puesto, cam, out Vector3 puntoIzq, out Vector3 puntoDer);

            var espera = new EstadoEsperaPez
            {
                Puesto = puesto,
                Dibujo = dibujo,
                RelojEspera = 0f,
            };

            if (asig.Cantidad == 2)
            {
                CompradorDelMercado cA = compradores[asig.IndiceA];
                CompradorDelMercado cB = compradores[asig.IndiceB];

                // Asigna lado izquierdo o derecho minimizando el recorrido máximo para evitar cruces y llegar antes del tope de 8 s.
                float maxDirecto = Mathf.Max(DistanciaXZ(cA.transform.position, puntoIzq), DistanciaXZ(cB.transform.position, puntoDer));
                float maxCruzado = Mathf.Max(DistanciaXZ(cA.transform.position, puntoDer), DistanciaXZ(cB.transform.position, puntoIzq));
                Vector3 metaA = maxDirecto <= maxCruzado ? puntoIzq : puntoDer;
                Vector3 metaB = maxDirecto <= maxCruzado ? puntoDer : puntoIzq;

                espera.Atraidos.Add(cA);
                espera.Atraidos.Add(cB);
                cA.AtraerAPuntoTestimonioPez(puesto, metaA, AlLlegarTestigoPez, AlTerminarTestimonioPez);
                cB.AtraerAPuntoTestimonioPez(puesto, metaB, AlLlegarTestigoPez, AlTerminarTestimonioPez);
                UltimoConteoAtraidosPez = 2;
            }
            else if (asig.TienePrimero)
            {
                CompradorDelMercado cA = compradores[asig.IndiceA];
                Vector3 metaA = DistanciaXZ(cA.transform.position, puntoIzq) <= DistanciaXZ(cA.transform.position, puntoDer)
                    ? puntoIzq
                    : puntoDer;
                espera.Atraidos.Add(cA);
                cA.AtraerAPuntoTestimonioPez(puesto, metaA, AlLlegarTestigoPez, AlTerminarTestimonioPez);
                UltimoConteoAtraidosPez = 1;
            }

            if (espera.Atraidos.Count > 0)
                esperaPezActiva = espera;
        }

        void ActualizarEsperaTestimonioPez(float dt)
        {
            if (esperaPezActiva == null) return;

            EstadoEsperaPez espera = esperaPezActiva;
            PuestoMercadoJuego puesto = espera.Puesto;

            // Si la hoja se retira a mano, se recoge del suelo, se cambia o el puesto se rehace, siguen su camino de inmediato.
            if (!EsContextoEsperaPezVigente(espera))
            {
                FinalizarEsperaTestimonioPez(redirigirRestantes: true);
                return;
            }

            espera.RelojEspera += dt;

            // Comprueba visibilidad en cuadro y < 5 m mientras los testigos están en gesto (cámara real).
            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            for (int i = 0; i < espera.Atraidos.Count; i++)
            {
                CompradorDelMercado c = espera.Atraidos[i];
                if (!c || !c.EnTestimonioAmbiguo || espera.ContadosEnCuadroBajo5m.Contains(c)) continue;
                if (cam && DistanciaXZ(c.transform.position, puesto.PosicionFrente) < LogicaSemanticaMercado.DistanciaMaximaTestigoPez &&
                    EsTestigoVisibleEnCuadroSinObstaculo(c, cam))
                {
                    espera.ContadosEnCuadroBajo5m.Add(c);
                    UltimoConteoTestigosEnCuadroBajo5m = espera.ContadosEnCuadroBajo5m.Count;
                }
            }

            bool todosFinalizados = true;
            for (int i = 0; i < espera.Atraidos.Count; i++)
            {
                CompradorDelMercado c = espera.Atraidos[i];
                if (!c || !c.gameObject.activeInHierarchy || c.EnIntercambio)
                {
                    espera.Finalizados.Add(c);
                    continue;
                }
                if (!espera.Finalizados.Contains(c) && (c.EnCaminoTestimonioPez || c.EnTestimonioAmbiguo))
                {
                    todosFinalizados = false;
                }
            }

            if (todosFinalizados)
            {
                esperaPezActiva = null;
                return;
            }

            // Tope de espera de 8 s: suelta la espera para dejar caer la hoja al pie sin atascar jamás.
            if (espera.RelojEspera >= LogicaSemanticaMercado.TopeEsperaTestimonioPez)
                FinalizarEsperaTestimonioPez(redirigirRestantes: true);
        }

        void AlLlegarTestigoPez(CompradorDelMercado testigo, PuestoMercadoJuego puesto)
        {
            if (!testigo || puesto == null) return;

            // Si el puesto ya resuelve su demanda (p. ej. acaba de rehacerse o ya coincide), compra como siempre.
            EstadoPuestoLectura lectura = puesto.CrearLectura();
            ResultadoVisitaPuesto eval = DecisorDeCompraMercado.EvaluarVisita(tabla, testigo.IdDemanda, lectura, out _);
            if (eval == ResultadoVisitaPuesto.Contenta)
            {
                if (esperaPezActiva != null && esperaPezActiva.Puesto == puesto)
                    esperaPezActiva.Finalizados.Add(testigo);
                EvaluarVisitaDePersona(testigo, puesto);
                return;
            }

            // Si la hoja de pez ya se retiró a mano, se recogió o cambió, sigue hacia el puesto que sí resuelve su demanda.
            bool pezSigueVigente = esperaPezActiva != null &&
                                   esperaPezActiva.Puesto == puesto &&
                                   EsContextoEsperaPezVigente(esperaPezActiva);
            if (!pezSigueVigente)
            {
                RedirigirTestigoHaciaPuestoDeSuDemanda(testigo, puesto);
                return;
            }

            string interpretacion = testigo.IdDemanda;
            ObjetoTestigoAmbiguo objeto = LogicaSemanticaMercado.ObjetoParaInterpretacion(interpretacion);
            if (objeto == ObjetoTestigoAmbiguo.Ninguno)
            {
                esperaPezActiva.Finalizados.Add(testigo);
                RedirigirTestigoHaciaPuestoDeSuDemanda(testigo, puesto);
                return;
            }

            string idSignoOficio = LogicaSemanticaMercado.IdSignoDeInterpretacion(interpretacion);
            Vector3 puntoOficio = puesto.PosicionLetreroMundo;
            if (!string.IsNullOrEmpty(idSignoOficio) && puestosPorId.TryGetValue(idSignoOficio, out PuestoMercadoJuego otro) && otro != null)
            {
                Transform pt = ResolverPuntoPistaDePuesto(otro);
                puntoOficio = pt ? pt.position : otro.PosicionLetreroMundo;
            }

            float restante = Mathf.Clamp(
                LogicaSemanticaMercado.TopeEsperaTestimonioPez - esperaPezActiva.RelojEspera,
                1.0f,
                LogicaSemanticaMercado.DuracionTestimonioPez);

            testigo.IniciarTestimonioAmbiguo(
                puesto.IdSigno,
                interpretacion,
                objeto,
                puesto.PosicionLetreroMundo,
                puntoOficio,
                restante,
                puesto,
                AlTerminarTestimonioPez);

            if (esperaPezActiva.Llegados.Add(testigo))
                UltimoConteoTestigosPez = esperaPezActiva.Llegados.Count;

            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            if (cam && DistanciaXZ(testigo.transform.position, puesto.PosicionFrente) < LogicaSemanticaMercado.DistanciaMaximaTestigoPez &&
                EsTestigoVisibleEnCuadroSinObstaculo(testigo, cam) &&
                esperaPezActiva.ContadosEnCuadroBajo5m.Add(testigo))
            {
                UltimoConteoTestigosEnCuadroBajo5m = esperaPezActiva.ContadosEnCuadroBajo5m.Count;
            }
        }

        void AlTerminarTestimonioPez(CompradorDelMercado testigo, PuestoMercadoJuego puesto)
        {
            if (!testigo) return;
            if (esperaPezActiva != null && (puesto == null || esperaPezActiva.Puesto == puesto))
                esperaPezActiva.Finalizados.Add(testigo);

            // Si mientras testificaba el puesto llegó a resolver su demanda, compra como siempre.
            if (puesto != null)
            {
                ResultadoVisitaPuesto eval = DecisorDeCompraMercado.EvaluarVisita(tabla, testigo.IdDemanda, puesto.CrearLectura(), out _);
                if (eval == ResultadoVisitaPuesto.Contenta)
                {
                    EvaluarVisitaDePersona(testigo, puesto);
                    return;
                }
            }

            // Si el puesto no resuelve su demanda, se marcha hacia el que sí, y ese camino es la pista.
            RedirigirTestigoHaciaPuestoDeSuDemanda(testigo, puesto);
        }

        void FinalizarEsperaTestimonioPez(bool redirigirRestantes)
        {
            EstadoEsperaPez espera = esperaPezActiva;
            esperaPezActiva = null;
            if (espera == null) return;

            for (int i = 0; i < espera.Atraidos.Count; i++)
            {
                CompradorDelMercado c = espera.Atraidos[i];
                if (!c || !c.gameObject.activeInHierarchy || c.EnIntercambio) continue;
                bool estabaInvolucrado = c.EnCaminoTestimonioPez || c.EnTestimonioAmbiguo;
                c.CancelarAtraccionTestimonioPez(detenerTestimonio: true);
                if (!redirigirRestantes || !estabaInvolucrado) continue;

                if (espera.Puesto != null && espera.Puesto.EstaRehecho)
                {
                    ResultadoVisitaPuesto eval = DecisorDeCompraMercado.EvaluarVisita(tabla, c.IdDemanda, espera.Puesto.CrearLectura(), out _);
                    if (eval == ResultadoVisitaPuesto.Contenta)
                    {
                        c.RedirigirAPuestoManteniendoDemanda(espera.Puesto, conPrisa: true);
                        continue;
                    }
                }
                RedirigirTestigoHaciaPuestoDeSuDemanda(c, espera.Puesto);
            }
        }

        void RedirigirTestigoHaciaPuestoDeSuDemanda(CompradorDelMercado testigo, PuestoMercadoJuego puestoActual)
        {
            if (!testigo || testigo.EnIntercambio || tabla == null) return;
            if (string.IsNullOrEmpty(testigo.IdDemanda)) return;

            if (tabla.BuscarDemanda(testigo.IdDemanda, out DefinicionDemandaMercado def) &&
                def != null && !string.IsNullOrEmpty(def.idSignoQueSatisface) &&
                puestosPorId.TryGetValue(def.idSignoQueSatisface, out PuestoMercadoJuego puestoPropio) &&
                puestoPropio != null && puestoPropio != puestoActual)
            {
                testigo.RedirigirAPuestoManteniendoDemanda(puestoPropio, conPrisa: false);
                return;
            }

            // Si su propio puesto era este y sigue sin resolver su demanda, se aparta a otro puesto abierto elegible o sale sin cambiar su demanda.
            if (def?.idsPuestosElegibles != null)
            {
                for (int i = 0; i < def.idsPuestosElegibles.Length; i++)
                {
                    string idAlt = def.idsPuestosElegibles[i];
                    if (puestosPorId.TryGetValue(idAlt, out PuestoMercadoJuego alt) && alt != null && alt != puestoActual)
                    {
                        testigo.RedirigirAPuestoManteniendoDemanda(alt, conPrisa: false);
                        return;
                    }
                }
            }

            testigo.EntrarEnDefraudada();
        }

        void RecogerCandidatosTestigosPez(PuestoMercadoJuego puestoReferencia)
        {
            bufferCandidatosTestigo.Clear();
            Camera cam = camaraEscena ? camaraEscena : Camera.main;
            Vector3 refPos = puestoReferencia != null
                ? puestoReferencia.PosicionFrente
                : (figura ? figura.transform.position : Vector3.zero);

            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c || !c.gameObject.activeInHierarchy || c.EnIntercambio) continue;
                if (c.Estado == EstadoComprador.ReaccionandoContenta ||
                    c.Estado == EstadoComprador.ReaccionandoDefraudada)
                    continue;

                bool visible = EsTestigoVisibleEnCuadroSinObstaculo(c, cam);
                float d = DistanciaXZ(c.transform.position, refPos);
                bufferCandidatosTestigo.Add(new CandidatoTestigoPez(
                    i,
                    c.TieneNubeActiva,
                    c.TieneDemandaMostrada,
                    c.IdDemanda,
                    visible,
                    d));
            }
        }

        void ElegirPuntosFlanqueoParaPez(PuestoMercadoJuego puesto, Camera cam, out Vector3 puntoIzq, out Vector3 puntoDer)
        {
            Vector3 posLet = new(puesto.PosicionLetreroMundo.x, 0f, puesto.PosicionLetreroMundo.z);
            Vector3 normal = puesto.Signo ? puesto.Signo.transform.forward : (puesto.PosicionFrente - posLet);
            normal.y = 0f;
            if (normal.sqrMagnitude < 0.001f) normal = Vector3.right;
            normal.Normalize();
            Vector3 lateral = Vector3.Cross(Vector3.up, normal).normalized;

            Vector3 posFig = figura ? new Vector3(figura.transform.position.x, 0f, figura.transform.position.z) : puesto.PosicionFrente;
            Transform anclaVend = BuscarAnclaVendedorDePuesto(puesto);
            Vector3 posVend = anclaVend ? new Vector3(anclaVend.position.x, 0f, anclaVend.position.z) : (posLet - normal * 0.9f);

            bool visIzq = ElegirMejorPuntoLateralPez(puesto, posLet, normal, lateral, -1f, posFig, posVend, cam, null, out puntoIzq);
            bool visDer = ElegirMejorPuntoLateralPez(puesto, posLet, normal, lateral, +1f, posFig, posVend, cam, puntoIzq, out puntoDer);

            // Si un borde quedó bloqueado (p. ej. por una columna de esquina), busca un segundo hueco visible separado >= 1,25 m.
            if (!visIzq && visDer)
                ElegirMejorPuntoLateralPez(puesto, posLet, normal, lateral, +1f, posFig, posVend, cam, puntoDer, out puntoIzq);
            else if (!visDer && visIzq)
                ElegirMejorPuntoLateralPez(puesto, posLet, normal, lateral, -1f, posFig, posVend, cam, puntoIzq, out puntoDer);
        }

        bool ElegirMejorPuntoLateralPez(
            PuestoMercadoJuego puesto,
            Vector3 posLet,
            Vector3 normal,
            Vector3 lateral,
            float signoLado,
            Vector3 posFig,
            Vector3 posVend,
            Camera cam,
            Vector3? otroPuntoElegido,
            out Vector3 resultado)
        {
            float[] avances = { 1.65f, 2.15f, 2.70f, 3.20f, 1.25f };
            float[] desvios = { 1.55f, 1.95f, 2.40f, 2.85f, 1.25f, 3.35f };

            Vector3 mejorVisible = posLet + normal * 1.75f + lateral * (signoLado * 1.80f);
            float mejorPuntajeVisible = float.PositiveInfinity;
            Vector3 mejorRespaldo = mejorVisible;
            float mejorPuntajeRespaldo = float.PositiveInfinity;

            Vector3 camPos = cam ? cam.transform.position : Vector3.zero;
            Vector3 posLet3 = puesto.PosicionLetreroMundo;

            for (int ia = 0; ia < avances.Length; ia++)
            {
                for (int id = 0; id < desvios.Length; id++)
                {
                    Vector3 cand = posLet + normal * avances[ia] + lateral * (signoLado * desvios[id]);
                    cand.y = 0f;

                    float distFrente = DistanciaXZ(cand, puesto.PosicionFrente);
                    if (distFrente > 4.65f) continue;
                    if (DistanciaXZ(cand, posFig) < 0.98f) continue;
                    if (DistanciaXZ(cand, posVend) < 0.90f) continue;
                    if (otroPuntoElegido.HasValue && DistanciaXZ(cand, otroPuntoElegido.Value) < 1.30f) continue;
                    if (CercaDeColumnaSemantica(cand, 0.76f)) continue;
                    if (SolapaObstaculoSolido(cand)) continue;

                    float puntajeBase = Mathf.Abs(avances[ia] - 1.65f) * 1.2f +
                                        Mathf.Abs(desvios[id] - 1.75f) * 0.85f +
                                        distFrente * 0.22f;

                    if (puntajeBase < mejorPuntajeRespaldo)
                    {
                        mejorPuntajeRespaldo = puntajeBase;
                        mejorRespaldo = cand;
                    }

                    if (!cam) continue;

                    // No debe tapar el cartel, al vendedor ni a la figura desde la cámara que mira al puesto.
                    if (DistanciaPuntoASegmentoXZ(cand, camPos, posLet3) < 0.62f) continue;
                    if (DistanciaPuntoASegmentoXZ(cand, camPos, posVend) < 0.48f) continue;
                    if (DistanciaPuntoASegmentoXZ(cand, camPos, posFig) < 0.48f) continue;

                    Vector3 torso = cand + Vector3.up * 1.15f;
                    Vector3 nube = cand + Vector3.up * 2.15f;
                    if (!PuntoDentroDelCuadro(cam, torso, margen: 0.08f) || !PuntoDentroDelCuadro(cam, nube, margen: 0.06f))
                        continue;

                    if (HayObstaculoEntreCamaraYTestigo(camPos, torso, null) ||
                        HayObstaculoEntreCamaraYTestigo(camPos, nube, null))
                        continue;

                    if (RespuestaVendedorMercado.TapadoPorCaminoDeTinta(camPos, torso) ||
                        RespuestaVendedorMercado.TapadoPorCaminoDeTinta(camPos, nube))
                        continue;

                    Vector3 vp = cam.WorldToViewportPoint(torso);
                    float bordePenal = Mathf.Abs(vp.x - 0.5f) * 0.65f;
                    float puntajeVis = puntajeBase + bordePenal;
                    if (puntajeVis < mejorPuntajeVisible)
                    {
                        mejorPuntajeVisible = puntajeVis;
                        mejorVisible = cand;
                    }
                }
            }

            if (mejorPuntajeVisible < float.PositiveInfinity)
            {
                resultado = mejorVisible;
                return true;
            }

            resultado = mejorRespaldo;
            return false;
        }

        static bool CercaDeColumnaSemantica(Vector3 punto, float margen)
        {
            float m2 = margen * margen;
            for (int i = 0; i < ColumnasMercadoSemantica.Length; i++)
            {
                float dx = punto.x - ColumnasMercadoSemantica[i].x;
                float dz = punto.z - ColumnasMercadoSemantica[i].y;
                if (dx * dx + dz * dz < m2) return true;
            }
            return false;
        }

        bool SolapaObstaculoSolido(Vector3 pies)
        {
            int hits = Physics.OverlapCapsuleNonAlloc(
                pies + Vector3.up * 0.45f,
                pies + Vector3.up * 1.55f,
                0.28f,
                bufferSolapeTestigo,
                OclusionCamara.MascaraPorDefecto,
                QueryTriggerInteraction.Ignore);

            Transform raizFig = figura ? figura.transform : null;
            for (int i = 0; i < hits; i++)
            {
                Collider col = bufferSolapeTestigo[i];
                if (!col) continue;
                if (raizFig && col.transform.IsChildOf(raizFig)) continue;
                if (col.GetComponentInParent<CompradorDelMercado>()) continue;
                return true;
            }
            return false;
        }

        static float DistanciaPuntoASegmentoXZ(Vector3 punto, Vector3 a, Vector3 b)
        {
            Vector2 p = new(punto.x, punto.z);
            Vector2 va = new(a.x, a.z);
            Vector2 vb = new(b.x, b.z);
            Vector2 ab = vb - va;
            float l2 = ab.sqrMagnitude;
            if (l2 < 0.0001f) return Vector2.Distance(p, va);
            float t = Mathf.Clamp01(Vector2.Dot(p - va, ab) / l2);
            return Vector2.Distance(p, va + ab * t);
        }

        bool EsTestigoVisibleEnCuadroSinObstaculo(CompradorDelMercado testigo, Camera cam)
        {
            if (!testigo || !cam) return false;

            Vector3 posTorso = testigo.transform.position + Vector3.up * 1.15f;
            Vector3 posNube = testigo.transform.position + Vector3.up * 2.15f;
            if (!PuntoDentroDelCuadro(cam, posTorso) || !PuntoDentroDelCuadro(cam, posNube))
                return false;

            Vector3 origen = cam.transform.position;
            return !HayObstaculoEntreCamaraYTestigo(origen, posTorso, testigo.transform) &&
                   !HayObstaculoEntreCamaraYTestigo(origen, posNube, testigo.transform) &&
                   !RespuestaVendedorMercado.TapadoPorCaminoDeTinta(origen, posTorso) &&
                   !RespuestaVendedorMercado.TapadoPorCaminoDeTinta(origen, posNube);
        }

        static bool PuntoDentroDelCuadro(Camera cam, Vector3 puntoMundo, float margen = 0.03f)
        {
            Vector3 vp = cam.WorldToViewportPoint(puntoMundo);
            return vp.z > 0.35f && vp.x >= margen && vp.x <= 1f - margen && vp.y >= margen && vp.y <= 1f - margen;
        }

        bool HayObstaculoEntreCamaraYTestigo(Vector3 origen, Vector3 destino, Transform raizTestigo)
        {
            Vector3 delta = destino - origen;
            float dist = delta.magnitude;
            if (dist < 0.25f) return false;

            int hits = Physics.RaycastNonAlloc(
                origen,
                delta / dist,
                bufferRayosTestigo,
                dist - 0.20f,
                OclusionCamara.MascaraPorDefecto,
                QueryTriggerInteraction.Ignore);

            Transform raizFigura = figura ? figura.transform : null;
            for (int i = 0; i < hits; i++)
            {
                Collider col = bufferRayosTestigo[i].collider;
                if (!col) continue;
                if (raizTestigo && col.transform.IsChildOf(raizTestigo)) continue;
                if (raizFigura && col.transform.IsChildOf(raizFigura)) continue;
                if (col.GetComponentInParent<CompradorDelMercado>()) continue;
                if (RespuestaVendedorMercado.EsObstaculoVisualmenteApartado(col)) continue;
                return true;
            }
            return false;
        }

        void DetenerTestigosAmbiguosEnPuesto(string idSigno)
        {
            if (string.IsNullOrEmpty(idSigno)) return;
            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado c = compradores[i];
                if (!c) continue;
                if ((c.EnTestimonioAmbiguo && string.Equals(c.IdPuestoTestimonio, idSigno, StringComparison.Ordinal)) ||
                    (c.EnCaminoTestimonioPez && c.PuestoCaminoTestimonioPez != null &&
                     string.Equals(c.PuestoCaminoTestimonioPez.IdSigno, idSigno, StringComparison.Ordinal)))
                {
                    c.CancelarAtraccionTestimonioPez(detenerTestimonio: true);
                }
            }
        }

        void DetenerTodosLosTestigosAmbiguos()
        {
            esperaPezActiva = null;
            for (int i = 0; i < compradores.Count; i++)
                if (compradores[i]) compradores[i].CancelarAtraccionTestimonioPez(detenerTestimonio: true);
        }

        void RecogerDemandasActivasEnNave(CompradorDelMercado excluir, List<string> destino)
        {
            destino.Clear();
            for (int i = 0; i < compradores.Count; i++)
            {
                CompradorDelMercado otro = compradores[i];
                if (!otro || otro == excluir || !otro.gameObject.activeInHierarchy) continue;
                if (!otro.TieneDemandaMostrada || string.IsNullOrEmpty(otro.IdDemanda)) continue;
                destino.Add(otro.IdDemanda);
            }
        }

        void RegistrarSenueloPezSiCorresponde(DibujoSueltoMercado dibujo)
        {
            if (!dibujo || tabla == null || !tabla.EsAmbiguo(dibujo.IdDibujo)) return;
            if (!silueta || !silueta.Activa || EstadoProgreso.CuatroPuestosHechos) return;
            dibujoPezSenuelo = dibujo;
        }

        void LimpiarSenueloPezSiCoincide(DibujoSueltoMercado dibujo)
        {
            if (dibujo && dibujo == dibujoPezSenuelo)
                dibujoPezSenuelo = null;
        }

        void IniciarAccionSustitutivaDePlazo(PuestoMercadoJuego puesto, ReglaAciertoPuesto regla)
        {
            if (puesto == null || regla == null) return;

            VecesAccionSustitutiva++;
            UltimoPuestoAccionSustitutiva = puesto.IdSigno;
            UltimaPersonaAccionSustitutiva = regla.idPersona;

            if (pulsosPorPuesto.TryGetValue(puesto.IdSigno, out PulsoOficioMercado pulso) && pulso)
                pulso.SenalarOficio(LogicaRespuestaMercado.DuracionAccionSustitutiva, bancoSonido);

            if (string.Equals(puesto.IdSigno, LogicaSemanticaMercado.IdSignoSecado, StringComparison.Ordinal) && anticipacionSecado)
            {
                Camera cam = camaraEscena ? camaraEscena : Camera.main;
                anticipacionSecado.FijarContextoVista(cam, figura ? figura.transform : null);
                PracticaSecadoMercado practica = LogicaSemanticaMercado.PracticaParaPersonaSeco(regla.idPersona);
                anticipacionSecado.FijarPractica(practica, sustitutiva: true);
                return;
            }

            if (anticipacionSecado)
            {
                Transform hab = BuscarAnclaVendedorDePuesto(puesto);
                Transform obj = BuscarObjetoOficioAnimable(puesto);
                anticipacionSecado.IniciarSustitutivaEnPuestoExterno(hab, obj);
                puestoSustitutivoExternoActivo = puesto.IdSigno;
            }
        }

        void DetenerAccionSustitutivaDePlazo(string idSigno)
        {
            if (string.IsNullOrEmpty(idSigno) || !anticipacionSecado) return;
            if (string.Equals(idSigno, LogicaSemanticaMercado.IdSignoSecado, StringComparison.Ordinal))
            {
                if (anticipacionSecado.EsSustitutiva)
                    anticipacionSecado.Limpiar();
            }
            else if (string.Equals(puestoSustitutivoExternoActivo, idSigno, StringComparison.Ordinal))
            {
                anticipacionSecado.LimpiarSustitutivaExterna();
                puestoSustitutivoExternoActivo = string.Empty;
            }
        }

        void LimpiarAtencionSecundariaDeVista()
        {
            if (despejarVista)
                despejarVista.LimpiarAtencionSecundaria();
        }

        void ActualizarAtencionSecundariaDeVista(PuestoMercadoJuego puestoSeco)
        {
            if (!despejarVista && gestor)
                despejarVista = gestor.GetComponent<DespejarVista>();
            if (!despejarVista || !figura) return;

            PuestoMercadoJuego puestoEnAlcance = null;
            if (accionSenaladaActual.EsValida && accionSenaladaActual.EnAlcance &&
                (accionSenaladaActual.Tipo == TipoAccionMercado.ColgarDibujo ||
                 accionSenaladaActual.Tipo == TipoAccionMercado.DescolgarDibujo) &&
                accionSenaladaActual.Puesto != null)
            {
                puestoEnAlcance = accionSenaladaActual.Puesto;
            }
            else if (puestoSeco != null && anticipacionSecado && anticipacionSecado.Activa &&
                     puestoSeco.DistanciaHorizontal(figura.transform.position) <= AlcanceColgar)
            {
                puestoEnAlcance = puestoSeco;
            }

            if (puestoEnAlcance == null)
            {
                despejarVista.LimpiarAtencionSecundaria();
                return;
            }

            Vector3? puntoHabitante =
                string.Equals(puestoEnAlcance.IdSigno, LogicaSemanticaMercado.IdSignoSecado, StringComparison.Ordinal) &&
                anticipacionSecado
                    ? anticipacionSecado.PuntoAtencionHabitanteSeco
                    : null;
            despejarVista.FijarAtencionSecundaria(puestoEnAlcance.PosicionLetreroMundo, puntoHabitante);
        }

        void DetenerTodasLasAccionesSustitutivas()
        {
            if (!anticipacionSecado) return;
            if (anticipacionSecado.EsSustitutiva)
                anticipacionSecado.LimpiarInmediato();
            anticipacionSecado.LimpiarSustitutivaExterna();
            puestoSustitutivoExternoActivo = string.Empty;
        }
    }
}
