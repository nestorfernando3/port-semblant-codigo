using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Decisión única de acción por fotograma (<see cref="AccionSenalada"/>) con histéresis,
    /// aviso de papel con el control real y el verbo propio del objeto, respuesta previa del mundo
    /// (hilo, cesión, sombras y sonido localizado), acción reasignable <see cref="AccionControl.SoltarDibujo"/>
    /// y protección contra bucles al soltar o colgar delante de un cartel.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed partial class JuegoDelMercado
    {
        const float MargenHisteresisAccion = 0.28f;
        const float MargenFueraDeAlcanceAccion = 1.65f;
        const float DistanciaLiberarDibujoSoltado = 1.50f;
        const float AlineacionRecogerSoltadoExpreso = 0.85f;
        const float EsperaMinimaRecogerSoltado = 0.25f;
        const float DistanciaLiberarBloqueoCartel = 1.50f;
        const float CooldownSonidoEnfoque = 1.80f;
        const float DesnivelMaximoAccionSuelo = 2.45f;

        AccionSenalada accionSenaladaActual;
        int fotogramaCalculoAccion = -1;
        bool accionSoloConTeclaSoltar;
        bool tienePosicionFiguraPrevia;
        Vector3 posicionFiguraPreviaAccion;

        // Acción dedicada y reasignable para soltar la hoja en cualquier lugar (Q / cruceta abajo por defecto).
        InputAction accionSoltarDibujo;
        AvisoAccionMercado avisoAccion;
        AudioSource fuenteEnfoqueObjeto;

        // Protección anti-recogida inmediata tras soltar (1,5 m o apuntar y pulsar de forma expresa).
        DibujoSueltoMercado dibujoProtegidoAlSoltar;
        Vector3 posDibujoAlSoltar;
        float tiempoDibujoSoltado = -10f;
        bool soltadoRequiereReapuntar;
        bool soltadoRequiereMoverse;
        Vector3 posFiguraAlSoltarQuienVende;

        // Protección anti-bucle al colgar o descolgar en un cartel sin moverse.
        PuestoMercadoJuego puestoBloqueadoTrasColgar;
        Vector3 posFiguraAlColgar;
        PuestoMercadoJuego puestoBloqueadoTrasDescolgar;
        DibujoSueltoMercado dibujoRecienDescolgado;
        Vector3 posFiguraAlDescolgar;

        // Seguimiento de tiempo de huida de la sartén y enfriamiento de sonido localizado al enfocar.
        float relojHuidaSartenAccion;
        bool tienePosRodantePrevia;
        Vector3 posRodantePreviaAccion;
        Vector3 dirRodanteEstimadaAccion = Vector3.forward;
        object ultimoObjetoSonidoEnfoque;
        readonly Dictionary<int, float> cooldownSonidoPorObjeto = new();

        // Prioridad contextual (36C): búsqueda pendiente calculada una vez por fotograma, sin cierres por fotograma.
        Func<CosaTirable, float> delegadoAjusteContextual;
        string idBusquedaPendienteAccion;
        bool ultimoPuestoAccion;

        public AccionSenalada AccionActual => accionSenaladaActual;
        public AvisoAccionMercado AvisoAccion => avisoAccion;
        public AudioSource FuenteSonidoEnfoque => fuenteEnfoqueObjeto;
        public Vector3 UltimoPuntoSonidoEnfoque { get; private set; }
        public int ContadorSonidosEnfoque { get; private set; }
        public bool DibujoProtegidoActivo => dibujoProtegidoAlSoltar != null;
        public bool PuedeSoltarConTeclaAhora => inicializado && dibujoLlevado != null;

        partial void IniciarAcciones()
        {
            if (!avisoAccion)
            {
                var goAviso = new GameObject("AvisoAccionMercadoHost");
                goAviso.transform.SetParent(transform, false);
                avisoAccion = goAviso.AddComponent<AvisoAccionMercado>();
            }

            ManchaDeTinta mancha = figura ? figura.GetComponent<ManchaDeTinta>() : null;
            AvisoCaminoDeTinta avisoCamino = mancha ? mancha.Aviso : (figura ? figura.GetComponent<AvisoCaminoDeTinta>() : null);
            avisoAccion.Configurar(avisoCamino, mancha, figura ? figura.transform : null);

            if (!fuenteEnfoqueObjeto)
            {
                var goSfx = new GameObject("SonidoEnfoqueMercado");
                goSfx.transform.SetParent(transform, false);
                fuenteEnfoqueObjeto = goSfx.AddComponent<AudioSource>();
                fuenteEnfoqueObjeto.playOnAwake = false;
                fuenteEnfoqueObjeto.spatialBlend = 1.0f;
                fuenteEnfoqueObjeto.rolloffMode = AudioRolloffMode.Linear;
                fuenteEnfoqueObjeto.minDistance = 1.4f;
                fuenteEnfoqueObjeto.maxDistance = 10.5f;
                fuenteEnfoqueObjeto.dopplerLevel = 0f;
            }

            delegadoAjusteContextual ??= CalcularAjusteContextualTirable;
            tirables.AjusteContextual = delegadoAjusteContextual;

            ReconstruirAccionSoltar();
            LimpiarEstadoAcciones(incluirProtecciones: true);
        }

        partial void ActualizarAcciones(float dt, bool bloqueado)
        {
            if (bloqueado || !EsMundo1Activo() || !figura)
            {
                LimpiarAccionSenaladaEnPausa();
                return;
            }

            if (avisoAccion)
            {
                RectTransform rectTarjeta = gestor && gestor.TarjetaObjetivo && gestor.TarjetaObjetivo.Visible
                    ? gestor.TarjetaObjetivo.RectTarjeta
                    : null;
                Camera cam = camaraEscena ? camaraEscena : Camera.main;
                // Mientras quien vende contesta en las inmediaciones, su frase no compite con avisos de otras cosas cercanas.
                bool ajeno = !dibujoLlevado && accionSenaladaActual.Tipo == TipoAccionMercado.TirarObjeto &&
                             TieneRespuestaVendedorActivaCerca(figura.transform.position, 5.5f);
                if (ajeno) avisoAccion.Ocultar();
                else avisoAccion.ActualizarContenido(accionSenaladaActual, dibujoLlevado != null, accionSoloConTeclaSoltar, cam, rectTarjeta);
            }

            ActualizarSonidoLocalizadoDeEnfoque();
        }

        partial void LiberarAcciones()
        {
            if (tirables.AjusteContextual == delegadoAjusteContextual)
                tirables.AjusteContextual = null;
            LiberarAccionSoltar();
            if (avisoAccion) avisoAccion.Ocultar();
            LimpiarEstadoAcciones(incluirProtecciones: true);
        }

        void ReconstruirAccionSoltar()
        {
            LiberarAccionSoltar();
            OpcionesDelJuego.AsegurarInicializado();
            string rutaTeclado = OpcionesDelJuego.Controles.ObtenerRuta(AccionControl.SoltarDibujo, DispositivoControl.Teclado);
            string rutaMando = OpcionesDelJuego.Controles.ObtenerRuta(AccionControl.SoltarDibujo, DispositivoControl.Mando);

            accionSoltarDibujo = new InputAction("SoltarDibujoMercado", InputActionType.Button);
            if (!string.IsNullOrWhiteSpace(rutaTeclado)) accionSoltarDibujo.AddBinding(rutaTeclado);
            if (!string.IsNullOrWhiteSpace(rutaMando)) accionSoltarDibujo.AddBinding(rutaMando);
            accionSoltarDibujo.performed += AlEjecutarDispositivoAccion;
            accionSoltarDibujo.Enable();
        }

        void LiberarAccionSoltar()
        {
            if (accionSoltarDibujo == null) return;
            accionSoltarDibujo.performed -= AlEjecutarDispositivoAccion;
            accionSoltarDibujo.Disable();
            accionSoltarDibujo.Dispose();
            accionSoltarDibujo = null;
        }

        void AlEjecutarDispositivoAccion(InputAction.CallbackContext ctx)
        {
            if (ctx.control?.device != null)
            {
                avisoAccion?.NotificarDispositivo(ctx.control.device);
                NotificarDispositivoSemantica(ctx.control.device);
            }
        }

        void LimpiarAccionSenaladaEnPausa()
        {
            accionSenaladaActual = AccionSenalada.Ninguna;
            accionSoloConTeclaSoltar = false;
            fotogramaCalculoAccion = -1;
            ultimoObjetoSonidoEnfoque = null;
            tirables.LimpiarResalte();
            if (avisoAccion) avisoAccion.Ocultar();
            CancelarEnsayoSeco();
        }

        void LimpiarEstadoAcciones(bool incluirProtecciones)
        {
            accionSenaladaActual = AccionSenalada.Ninguna;
            accionSoloConTeclaSoltar = false;
            fotogramaCalculoAccion = -1;
            tienePosicionFiguraPrevia = false;
            ultimoObjetoSonidoEnfoque = null;
            relojHuidaSartenAccion = 0f;
            tienePosRodantePrevia = false;
            idBusquedaPendienteAccion = null;
            ultimoPuestoAccion = false;
            if (avisoAccion) avisoAccion.Ocultar();

            if (incluirProtecciones)
            {
                dibujoProtegidoAlSoltar = null;
                soltadoRequiereReapuntar = false;
                soltadoRequiereMoverse = false;
                puestoBloqueadoTrasColgar = null;
                puestoBloqueadoTrasDescolgar = null;
                dibujoRecienDescolgado = null;
                cooldownSonidoPorObjeto.Clear();
            }
        }

        /// <summary>Calcula una sola vez por fotograma la acción señalada con histéresis.</summary>
        public AccionSenalada RecalcularAccionSenalada(float dt, bool forzarSinHisteresis = false)
        {
            if (!inicializado || !figura)
            {
                accionSenaladaActual = AccionSenalada.Ninguna;
                accionSoloConTeclaSoltar = false;
                return accionSenaladaActual;
            }

            if (busquedas.Sarten != null && busquedas.Sarten.Huyendo && !busquedas.Sarten.Encontrada)
            {
                relojHuidaSartenAccion += dt;
                Vector3 posRod = busquedas.Sarten.PosicionRodante;
                if (tienePosRodantePrevia)
                {
                    Vector3 pasoRod = posRod - posRodantePreviaAccion;
                    pasoRod.y = 0f;
                    if (pasoRod.sqrMagnitude > 0.0004f)
                        dirRodanteEstimadaAccion = pasoRod.normalized;
                }
                posRodantePreviaAccion = posRod;
                tienePosRodantePrevia = true;
            }
            else
            {
                relojHuidaSartenAccion = 0f;
                tienePosRodantePrevia = false;
            }

            Vector3 posFig = figura.transform.position;
            Vector3 frente = figura.transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.001f) frente = Vector3.forward;
            frente.Normalize();

            // Si la figura dio un salto brusco de posición (p. ej. recarga o prueba), no arrastra histéresis de otro lugar.
            bool saltoBrusco = !tienePosicionFiguraPrevia || DistanciaXZ(posFig, posicionFiguraPreviaAccion) > 1.0f;
            posicionFiguraPreviaAccion = posFig;
            tienePosicionFiguraPrevia = true;

            ActualizarContextoPrioridadAccion(posFig);
            ActualizarProteccionesDeAccion(posFig, frente);

            AccionSenalada anterior = (forzarSinHisteresis || saltoBrusco) ? AccionSenalada.Ninguna : accionSenaladaActual;
            accionSoloConTeclaSoltar = false;
            accionSenaladaActual = CalcularAccionSenaladaInterna(posFig, frente, anterior);
            fotogramaCalculoAccion = Time.frameCount;
            return accionSenaladaActual;
        }

        void ActualizarContextoPrioridadAccion(Vector3 posFig)
        {
            if (modoSoloTirarSinDibujos)
            {
                idBusquedaPendienteAccion = null;
                ultimoPuestoAccion = false;
                return;
            }

            EstadoProgresoMercado progreso = EstadoProgreso;
            ultimoPuestoAccion = progreso.LetrerosHechos == LogicaActosMercado.TotalLetreros - 1;
            IBusquedaDelMercado pendiente = busquedas.BusquedaMasCercanaSinResolver(posFig, progreso);
            idBusquedaPendienteAccion = pendiente != null ? pendiente.IdBusqueda : null;
        }

        float CalcularAjusteContextualTirable(CosaTirable tirable)
        {
            if (!tirable) return 0f;
            return LogicaPrioridadMercado.Ajuste(
                idBusquedaPendienteAccion,
                tirable.Familia,
                tirable.IdTirable,
                ultimoPuestoAccion);
        }

        void ActualizarProteccionesDeAccion(Vector3 posFig, Vector3 frente)
        {
            if (soltadoRequiereMoverse && DistanciaXZ(posFig, posFiguraAlSoltarQuienVende) >= 0.45f)
            {
                // Dar un paso ya es una decisión: desde aquí la hoja se recoge como cualquier otra.
                soltadoRequiereMoverse = false;
                soltadoRequiereReapuntar = false;
                dibujoProtegidoAlSoltar = null;
            }

            // Mientras no se dé un paso, la protección sigue aunque la hoja haya caído lejos.
            if (dibujoProtegidoAlSoltar != null && (!soltadoRequiereMoverse || !dibujoProtegidoAlSoltar.PuedeSerAtrapado))
            {
                if (!dibujoProtegidoAlSoltar.PuedeSerAtrapado ||
                    DistanciaXZ(posFig, dibujoProtegidoAlSoltar.PosicionCaptura) >= DistanciaLiberarDibujoSoltado ||
                    DistanciaXZ(dibujoProtegidoAlSoltar.PosicionCaptura, posDibujoAlSoltar) > 1.80f)
                {
                    dibujoProtegidoAlSoltar = null;
                    soltadoRequiereReapuntar = false;
                    soltadoRequiereMoverse = false;
                }
                else if (soltadoRequiereReapuntar &&
                         AlineacionXZ(posFig, frente, dibujoProtegidoAlSoltar.PosicionCaptura) < 0.55f)
                {
                    soltadoRequiereReapuntar = false;
                }
            }

            if (puestoBloqueadoTrasColgar != null)
            {
                if (puestoBloqueadoTrasColgar.DibujoColgado == null ||
                    puestoBloqueadoTrasColgar.EstaRehecho ||
                    DistanciaXZ(posFig, posFiguraAlColgar) >= DistanciaLiberarBloqueoCartel)
                {
                    puestoBloqueadoTrasColgar = null;
                }
            }

            if (puestoBloqueadoTrasDescolgar != null)
            {
                if (dibujoLlevado != dibujoRecienDescolgado ||
                    DistanciaXZ(posFig, posFiguraAlDescolgar) >= DistanciaLiberarBloqueoCartel)
                {
                    puestoBloqueadoTrasDescolgar = null;
                    dibujoRecienDescolgado = null;
                }
            }
        }

        bool PuedeRecogerDibujoProtegido(DibujoSueltoMercado dibujo, Vector3 posFig, Vector3 frente)
        {
            if (dibujo != dibujoProtegidoAlSoltar) return true;
            if (soltadoRequiereReapuntar || soltadoRequiereMoverse) return false;
            if (Time.time - tiempoDibujoSoltado < EsperaMinimaRecogerSoltado) return false;
            return AlineacionXZ(posFig, frente, dibujo.PosicionCaptura) >= AlineacionRecogerSoltadoExpreso;
        }

        AccionSenalada CalcularAccionSenaladaInterna(Vector3 posFig, Vector3 frente, AccionSenalada anterior)
        {
            Camera cam = camaraEscena ? camaraEscena : Camera.main;

            // 1. Silueta activa y al alcance: prioridad absoluta para poder quitarle las hojas.
            if (silueta && silueta.Activa &&
                silueta.Estado != EstadoSilueta.RecogiendoHojas &&
                silueta.Estado != EstadoSilueta.VolviendoAlCartel &&
                Mathf.Abs(posFig.y - silueta.Posicion.y) <= DesnivelMaximoAccionSuelo)
            {
                float dSil = DistanciaXZ(posFig, silueta.Posicion);
                if (dSil <= LogicaSiluetaMercado.AlcanceDistraer)
                {
                    return new AccionSenalada(
                        TipoAccionMercado.DistraerSilueta,
                        silueta,
                        silueta.Posicion + Vector3.up * 1.15f,
                        dSil,
                        enAlcance: true,
                        "mercado.accion.tirar_hojas");
                }
            }

            // 2. Llevando una hoja: sartén rodante delante > competencia mirada cartel/otra hoja > acercarse al hueco > soltar.
            if (dibujoLlevado != null)
            {
                if (SartenRodanteAtrapable(posFig, out Vector3 posRodLlevando, out float dRodLlevando))
                {
                    float umbralMiradaRod = anterior.Tipo == TipoAccionMercado.AtraparSartenRodante && anterior.EnAlcance
                        ? 0.15f
                        : 0.25f;
                    if (dRodLlevando <= 0.65f || AlineacionXZ(posFig, frente, posRodLlevando) >= umbralMiradaRod)
                    {
                        return new AccionSenalada(
                            TipoAccionMercado.AtraparSartenRodante,
                            busquedas.Sarten,
                            posRodLlevando,
                            dRodLlevando,
                            enAlcance: true,
                            "mercado.accion.atrapar_sarten");
                    }
                }

                PuestoMercadoJuego prefPuesto = anterior.Tipo == TipoAccionMercado.ColgarDibujo && anterior.EnAlcance
                    ? anterior.Puesto
                    : null;
                PuestoMercadoJuego puestoCercano = BuscarPuestoColgableConHisteresis(
                    posFig, frente, dibujoLlevado.IdDibujo, AlcanceColgar, prefPuesto, MargenHisteresisAccion,
                    filtrarPorMirada: true, out float distPuesto, out float alPuesto);

                DibujoSueltoMercado prefOtro = anterior.Tipo == TipoAccionMercado.AtraparDibujo && anterior.EnAlcance
                    ? anterior.Dibujo
                    : null;
                DibujoSueltoMercado otro = BuscarDibujoAtrapableConHisteresis(
                    posFig, frente, ignorar: dibujoLlevado, prefOtro, MargenHisteresisAccion, out float distOtro, out _);

                if (puestoCercano == null)
                    puestoCercano = BuscarPuestoColgableConHisteresis(
                        posFig, frente, dibujoLlevado.IdDibujo, AlcanceColgar, prefPuesto, MargenHisteresisAccion,
                        filtrarPorMirada: false, out distPuesto, out alPuesto);

                // Junto a un cartel se cuelga. Solo se cambia de hoja si se mira la otra (o se está sobre ella)
                // y no se mira el cartel ni se camina hacia su frente.
                bool cambiarDeHoja = otro != null;
                if (puestoCercano != null && otro != null)
                {
                    bool preferiaOtro = otro == prefOtro;
                    bool miraOtra = distOtro <= 0.35f ||
                        AlineacionXZ(posFig, frente, otro.PosicionCaptura) >= (preferiaOtro ? 0.35f : 0.5f);
                    float alCartel = alPuesto;
                    if (alPuesto > -0.1f && DistanciaXZ(posFig, puestoCercano.PosicionFrente) > 0.5f)
                        alCartel = Mathf.Max(alCartel, AlineacionXZ(posFig, frente, puestoCercano.PosicionFrente));
                    bool miraCartel = alCartel >= (preferiaOtro ? 0.65f : 0.5f);
                    cambiarDeHoja = miraOtra && !miraCartel;
                }

                if (puestoCercano != null && !cambiarDeHoja)
                {
                    return new AccionSenalada(
                        TipoAccionMercado.ColgarDibujo,
                        puestoCercano,
                        puestoCercano.PosicionLetreroMundo,
                        distPuesto,
                        enAlcance: true,
                        "mercado.accion.colgar");
                }

                if (cambiarDeHoja)
                {
                    return new AccionSenalada(
                        TipoAccionMercado.AtraparDibujo,
                        otro,
                        otro.PosicionCaptura,
                        distOtro,
                        enAlcance: true,
                        "mercado.accion.atrapar");
                }

                PuestoMercadoJuego conHueco = BuscarPuestoColgableConHisteresis(
                    posFig, frente, dibujoLlevado.IdDibujo, AlcanceVistaHueco, null, 0f,
                    filtrarPorMirada: false, out float distHueco, out _);
                bool huecoDisponible = conHueco != null && (conHueco.DibujoColgado == null ||
                    (tabla.EsAmbiguo(conHueco.DibujoColgado.IdDibujo) && !tabla.EsAmbiguo(dibujoLlevado.IdDibujo)));
                if (huecoDisponible)
                {
                    return new AccionSenalada(
                        TipoAccionMercado.ColgarDibujo,
                        conHueco,
                        conHueco.PosicionLetreroMundo,
                        distHueco,
                        enAlcance: false,
                        "mercado.accion.acercarse");
                }

                // Si acaba de descolgar esta hoja de este cartel sin apartarse 1,5 m, E no vuelve a colgarla ni la suelta: solo SoltarDibujo.
                if (puestoBloqueadoTrasDescolgar != null && dibujoLlevado == dibujoRecienDescolgado)
                    accionSoloConTeclaSoltar = true;

                return new AccionSenalada(
                    TipoAccionMercado.SoltarDibujo,
                    dibujoLlevado,
                    dibujoLlevado.PosicionCaptura,
                    0f,
                    enAlcance: true,
                    "mercado.accion.soltar");
            }

            // 3. Sin hoja en mano: sartén rodante > hoja suelta al alcance > competencia descolgar/tirar > Acércate.
            if (SartenRodanteAtrapable(posFig, out Vector3 posRod, out float dRod))
            {
                return new AccionSenalada(
                    TipoAccionMercado.AtraparSartenRodante,
                    busquedas.Sarten,
                    posRod,
                    dRod,
                    enAlcance: true,
                    "mercado.accion.atrapar_sarten");
            }

            DibujoSueltoMercado prefDib = anterior.Tipo == TipoAccionMercado.AtraparDibujo && anterior.EnAlcance ? anterior.Dibujo : null;
            float distDib = float.PositiveInfinity;
            DibujoSueltoMercado atrapable = modoSoloTirarSinDibujos
                ? null
                : BuscarDibujoAtrapableConHisteresis(posFig, frente, ignorar: null, prefDib, MargenHisteresisAccion, out distDib, out _);

            if (atrapable != null)
            {
                return new AccionSenalada(
                    TipoAccionMercado.AtraparDibujo,
                    atrapable,
                    atrapable.PosicionCaptura,
                    distDib,
                    enAlcance: true,
                    "mercado.accion.atrapar");
            }

            CosaTirable prefTir = anterior.Tipo == TipoAccionMercado.TirarObjeto && anterior.EnAlcance ? anterior.Tirable : null;
            CosaTirable tirableCercana = tirables.BuscarMejorAlAlcance(
                figura.transform, prefTir, MargenHisteresisAccion, out float distTir, out _, out float puntTirSinAjuste);

            // 4. Descolgar un dibujo de un cartel sin color compite por cercanía y mirada con objetos tirables cercanos
            // (si el jugador mira de frente el cartel con hoja colgada, no se lo roba una caja a dos metros de lado).
            PuestoMercadoJuego prefDesc = anterior.Tipo == TipoAccionMercado.DescolgarDibujo && anterior.EnAlcance ? anterior.Puesto : null;
            PuestoMercadoJuego puestoRetirable = BuscarPuestoRetirableConHisteresis(
                posFig, frente, prefDesc, MargenHisteresisAccion, out float distRet, out float puntRet);

            if (puestoRetirable != null && tirableCercana != null)
            {
                float compRet = puntRet;
                float compTir = puntTirSinAjuste;
                if (anterior.Tipo == TipoAccionMercado.DescolgarDibujo && ReferenceEquals(anterior.Objeto, puestoRetirable))
                    compRet -= MargenHisteresisAccion * 0.5f;
                else if (anterior.Tipo == TipoAccionMercado.TirarObjeto && ReferenceEquals(anterior.Objeto, tirableCercana))
                    compTir -= MargenHisteresisAccion * 0.5f;

                if (compRet <= compTir)
                {
                    return new AccionSenalada(
                        TipoAccionMercado.DescolgarDibujo,
                        puestoRetirable,
                        puestoRetirable.PosicionLetreroMundo,
                        distRet,
                        enAlcance: true,
                        "mercado.accion.descolgar");
                }
            }

            if (tirableCercana != null)
            {
                return new AccionSenalada(
                    TipoAccionMercado.TirarObjeto,
                    tirableCercana,
                    tirableCercana.PuntoAnclaMundo,
                    distTir,
                    enAlcance: true,
                    VerbosAccionMercado.ClaveDeTirable(tirableCercana));
            }

            if (puestoRetirable != null)
            {
                return new AccionSenalada(
                    TipoAccionMercado.DescolgarDibujo,
                    puestoRetirable,
                    puestoRetirable.PosicionLetreroMundo,
                    distRet,
                    enAlcance: true,
                    "mercado.accion.descolgar");
            }

            // 5. Algo visible justo fuera de alcance: «Acércate».
            return BuscarAccionFueraDeAlcance(posFig, frente, cam, anterior);
        }

        AccionSenalada BuscarAccionFueraDeAlcance(Vector3 posFig, Vector3 frente, Camera cam, AccionSenalada anterior)
        {
            // Silueta amenazando justo fuera de alcance.
            if (silueta && silueta.Activa &&
                silueta.Estado != EstadoSilueta.RecogiendoHojas &&
                silueta.Estado != EstadoSilueta.VolviendoAlCartel &&
                Mathf.Abs(posFig.y - silueta.Posicion.y) <= DesnivelMaximoAccionSuelo)
            {
                float dSil = DistanciaXZ(posFig, silueta.Posicion);
                if (dSil > LogicaSiluetaMercado.AlcanceDistraer &&
                    dSil <= LogicaSiluetaMercado.AlcanceDistraer + MargenFueraDeAlcanceAccion &&
                    EsVisibleDelante(posFig, frente, silueta.Posicion + Vector3.up * 1.15f, cam))
                {
                    return new AccionSenalada(
                        TipoAccionMercado.DistraerSilueta,
                        silueta,
                        silueta.Posicion + Vector3.up * 1.15f,
                        dSil,
                        enAlcance: false,
                        "mercado.accion.acercarse");
                }
            }

            // Dibujo suelto visible justo fuera de alcance.
            DibujoSueltoMercado mejorDib = null;
            float distMejorDib = float.PositiveInfinity;
            if (!modoSoloTirarSinDibujos)
            {
                float mejorPunt = float.PositiveInfinity;
                for (int i = 0; i < dibujos.Count; i++)
                {
                    DibujoSueltoMercado d = dibujos[i];
                    if (!d || !d.PuedeSerAtrapado || d == dibujoProtegidoAlSoltar) continue;
                    if (Mathf.Abs(posFig.y - d.PosicionCaptura.y) > DesnivelMaximoAccionSuelo) continue;
                    float dist = DistanciaXZ(posFig, d.PosicionCaptura);
                    float alc = d.Definicion.modoSuelto == ModoDibujoSuelto.GaviotaPosada ? AlcanceAtraparGaviota : AlcanceAtrapar;
                    if (dist <= alc || dist > alc + MargenFueraDeAlcanceAccion) continue;
                    if (!EsVisibleDelante(posFig, frente, d.PosicionCaptura, cam)) continue;

                    float punt = dist - AlineacionXZ(posFig, frente, d.PosicionCaptura) * 1.1f;
                    if (!anterior.EnAlcance && ReferenceEquals(anterior.Objeto, d))
                        punt -= MargenHisteresisAccion;
                    if (punt < mejorPunt)
                    {
                        mejorPunt = punt;
                        mejorDib = d;
                        distMejorDib = dist;
                    }
                }
            }

            // Objeto tirable visible justo fuera de alcance.
            CosaTirable prefTirLejos = !anterior.EnAlcance ? anterior.Tirable : null;
            CosaTirable mejorTir = tirables.BuscarMejorFueraDeAlcance(
                figura.transform, cam, MargenFueraDeAlcanceAccion, prefTirLejos, MargenHisteresisAccion, out float distMejorTir);

            if (mejorDib != null && (mejorTir == null || distMejorDib <= distMejorTir + 0.4f))
            {
                return new AccionSenalada(
                    TipoAccionMercado.AtraparDibujo,
                    mejorDib,
                    mejorDib.PosicionCaptura,
                    distMejorDib,
                    enAlcance: false,
                    "mercado.accion.acercarse");
            }

            if (mejorTir != null)
            {
                return new AccionSenalada(
                    TipoAccionMercado.TirarObjeto,
                    mejorTir,
                    mejorTir.PuntoAnclaMundo,
                    distMejorTir,
                    enAlcance: false,
                    "mercado.accion.acercarse");
            }

            return AccionSenalada.Ninguna;
        }

        DibujoSueltoMercado BuscarDibujoAtrapableConHisteresis(
            Vector3 posFig,
            Vector3 frente,
            DibujoSueltoMercado ignorar,
            DibujoSueltoMercado preferido,
            float margenHisteresis,
            out float distElegida,
            out float puntajeElegido)
        {
            distElegida = float.PositiveInfinity;
            puntajeElegido = float.PositiveInfinity;
            DibujoSueltoMercado mejor = null;
            float mejorPuntaje = float.PositiveInfinity;

            for (int i = 0; i < dibujos.Count; i++)
            {
                DibujoSueltoMercado d = dibujos[i];
                if (!d || d == ignorar || !d.PuedeSerAtrapado) continue;
                if (Mathf.Abs(posFig.y - d.PosicionCaptura.y) > DesnivelMaximoAccionSuelo) continue;
                if (!PuedeRecogerDibujoProtegido(d, posFig, frente)) continue;

                float dist = DistanciaXZ(posFig, d.PosicionCaptura);
                float alcance = d.Definicion.modoSuelto == ModoDibujoSuelto.GaviotaPosada ? AlcanceAtraparGaviota : AlcanceAtrapar;
                if (dist > alcance) continue;

                float alineacion = AlineacionXZ(posFig, frente, d.PosicionCaptura);
                float puntaje = dist - Mathf.Max(0f, alineacion) * 1.15f;
                if (d == preferido && margenHisteresis > 0f)
                    puntaje -= margenHisteresis;

                if (puntaje < mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejor = d;
                    distElegida = dist;
                }
            }

            puntajeElegido = mejorPuntaje;
            return mejor;
        }

        bool SartenRodanteAtrapable(Vector3 posFig, out Vector3 posRod, out float dRod)
        {
            posRod = Vector3.zero;
            dRod = float.PositiveInfinity;
            if (modoSoloTirarSinDibujos || busquedas.Sarten == null ||
                !busquedas.Sarten.Huyendo || busquedas.Sarten.Encontrada ||
                relojHuidaSartenAccion < 1.50f)
                return false;

            posRod = busquedas.Sarten.PosicionRodante;
            dRod = DistanciaXZ(posFig, posRod);
            if (Mathf.Abs(posFig.y - posRod.y) > BusquedaSarten.DesnivelMaximoCaptura || dRod > 2.85f)
                return false;

            Vector3 haciaFigRod = posFig - posRod;
            haciaFigRod.y = 0f;
            bool porDelanteRod = haciaFigRod.sqrMagnitude < 0.01f ||
                                 Vector3.Dot(dirRodanteEstimadaAccion, haciaFigRod.normalized) > 0.22f;
            return busquedas.Sarten.Descansando || porDelanteRod;
        }

        PuestoMercadoJuego BuscarPuestoColgableConHisteresis(
            Vector3 posFig,
            Vector3 frente,
            string idDibujo,
            float alcance,
            PuestoMercadoJuego preferido,
            float margenHisteresis,
            bool filtrarPorMirada,
            out float distElegida,
            out float alineacionElegida)
        {
            distElegida = float.PositiveInfinity;
            alineacionElegida = -1f;
            PuestoMercadoJuego mejor = null;
            float mejorPuntaje = float.PositiveInfinity;

            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p == null || p.EsCestaVacia) continue;
                if (p == puestoBloqueadoTrasDescolgar && dibujoLlevado == dibujoRecienDescolgado) continue;
                if (Mathf.Abs(posFig.y - p.PosicionFrente.y) > DesnivelMaximoAccionSuelo) continue;
                if (!tabla.PuedeColgarEnPuesto(p.IdSigno, p.EstaRehecho, p.PermiteSegundoUso, p.IdPersonaRehecha, idDibujo))
                    continue;

                float dist = p.DistanciaHorizontal(posFig);
                if (dist > alcance) continue;

                float al = AlineacionXZ(posFig, frente, p.PosicionLetreroMundo);
                if (filtrarPorMirada)
                {
                    float umbralMirada = (p == preferido && margenHisteresis > 0f) ? -0.10f : 0.05f;
                    if (al < umbralMirada && dist > 1.25f) continue;
                }

                float puntaje = filtrarPorMirada
                    ? dist - al * 1.65f
                    : dist - Mathf.Max(0f, al) * 0.45f;
                if (p == preferido && margenHisteresis > 0f)
                    puntaje -= margenHisteresis;

                if (puntaje < mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejor = p;
                    distElegida = dist;
                    alineacionElegida = al;
                }
            }
            return mejor;
        }

        PuestoMercadoJuego BuscarPuestoRetirableConHisteresis(
            Vector3 posFig,
            Vector3 frente,
            PuestoMercadoJuego preferido,
            float margenHisteresis,
            out float distElegida,
            out float puntajeElegido)
        {
            distElegida = float.PositiveInfinity;
            puntajeElegido = float.PositiveInfinity;
            PuestoMercadoJuego mejor = null;
            float mejorPuntaje = float.PositiveInfinity;

            for (int i = 0; i < puestos.Count; i++)
            {
                PuestoMercadoJuego p = puestos[i];
                if (p == null || p.EsCestaVacia || p.DibujoColgado == null) continue;
                if (p.EstaRehecho && !p.PermiteSegundoUso) continue;
                if (p == puestoBloqueadoTrasColgar) continue;
                if (Time.time - tiempoUltimoColgado < 1.2f && p == puestoRecienColgado) continue;
                if (silueta && silueta.AmenazaA(p.IdSigno)) continue;
                if (Mathf.Abs(posFig.y - p.PosicionFrente.y) > DesnivelMaximoAccionSuelo) continue;

                float dist = p.DistanciaHorizontal(posFig);
                if (dist > AlcanceColgar) continue;

                float al = AlineacionXZ(posFig, frente, p.PosicionLetreroMundo);
                if (al < 0.05f && dist > 1.25f) continue;

                float puntaje = dist - al * 1.65f;
                if (p == preferido && margenHisteresis > 0f)
                    puntaje -= margenHisteresis;

                if (puntaje < mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejor = p;
                    distElegida = dist;
                }
            }
            puntajeElegido = mejorPuntaje;
            return mejor;
        }

        /// <summary>
        /// Suelta la hoja llevada en cualquier lugar (también delante de un cartel) mediante <see cref="AccionControl.SoltarDibujo"/>.
        /// La deja a un costado despejado y la protege hasta que la figura se aparte 1,5 m o apunte expresamente hacia ella.
        /// </summary>
        public bool PulsarSoltarDibujo()
        {
            if (!inicializado || !figura || dibujoLlevado == null || EstaBloqueadoPorMenuOCuadro()) return false;
            if (accionSoltarDibujo?.activeControl?.device != null)
                avisoAccion?.NotificarDispositivo(accionSoltarDibujo.activeControl.device);

            SoltarDibujoLlevadoConProteccion(dibujoLlevado);
            RecalcularAccionSenalada(0f, forzarSinHisteresis: true);
            return true;
        }

        void SoltarDibujoLlevadoConProteccion(DibujoSueltoMercado dibujo)
        {
            if (!dibujo || !figura) return;

            Vector3 posFig = figura.transform.position;
            Vector3 frente = figura.transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.001f) frente = Vector3.forward;
            frente.Normalize();
            Vector3 derecha = Vector3.Cross(Vector3.up, frente).normalized;

            Vector3 posDejar = ElegirPuntoSoltarDespejado(posFig, frente, derecha, out bool cayoDelante);
            dibujo.SoltarSueltoEn(posDejar);
            if (dibujoLlevado == dibujo) dibujoLlevado = null;

            // Si la hoja recién soltada coincide con el bloqueo de descolgado, limpiarlo ya que ya no se lleva.
            if (dibujoRecienDescolgado == dibujo)
            {
                puestoBloqueadoTrasDescolgar = null;
                dibujoRecienDescolgado = null;
            }

            dibujoProtegidoAlSoltar = dibujo;
            soltadoRequiereMoverse = false;
            posDibujoAlSoltar = dibujo.PosicionCaptura;
            tiempoDibujoSoltado = Time.time;
            soltadoRequiereReapuntar = cayoDelante || AlineacionXZ(posFig, frente, dibujo.PosicionCaptura) >= 0.72f;
            RegistrarSenueloPezSiCorresponde(dibujo);

            if (hiloFigura && anclaHiloPropia)
            {
                hiloFigura.AnclaExterna = null;
                anclaHiloPropia = false;
            }
            ReproducirSfx(sfxAtrapar, 0.45f);
            RegistrarRespuestaDelMundo(conAvance: false);
            ActualizarObjetivo(notificarSiCambia: true);
        }

        static Vector3 ElegirPuntoSoltarDespejado(Vector3 posFig, Vector3 frente, Vector3 derecha, out bool cayoDelante)
        {
            // Se suelta al costado o atrás para que no quede delante de la vista ni se vuelva a atrapar por inercia,
            // respetando el suelo real (calle, bahías, pasarela o azoteas) y evitando clavar la hoja en colisionadores.
            Vector3[] candidatos =
            {
                derecha * 0.92f - frente * 0.18f,
                -derecha * 0.92f - frente * 0.18f,
                -frente * 0.95f,
                (derecha - frente).normalized * 0.85f,
                (-derecha - frente).normalized * 0.85f,
                frente * 1.05f,
                derecha * 0.50f,
                -derecha * 0.50f,
            };

            Vector3 origenRayo = posFig + Vector3.up * 0.75f;
            float sueloFigura = ResolverAlturaSueloEn(posFig, posFig.y);
            for (int i = 0; i < candidatos.Length; i++)
            {
                Vector3 dir = candidatos[i];
                float largo = dir.magnitude;
                if (largo < 0.01f) continue;
                if (Physics.Raycast(origenRayo, dir / largo, largo + 0.25f, ~0, QueryTriggerInteraction.Ignore))
                    continue;

                Vector3 p = posFig + dir;
                float sueloCand = ResolverAlturaSueloEn(p, sueloFigura);
                // Evita soltar sobre un vacío o desnivel brusco (p. ej. al borde de la pasarela o azotea).
                if (Mathf.Abs(sueloCand - sueloFigura) > 0.75f)
                    continue;

                p.y = sueloCand + 0.90f;
                if (Physics.CheckSphere(p, 0.22f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore))
                    continue;

                cayoDelante = (i == 5);
                return p;
            }

            cayoDelante = false;
            return new Vector3(posFig.x, sueloFigura + 0.90f, posFig.z);
        }

        static float ResolverAlturaSueloEn(Vector3 punto, float respaldoY)
        {
            Vector3 origen = new(punto.x, punto.y + 0.95f, punto.z);
            if (Physics.Raycast(origen, Vector3.down, out RaycastHit hit, 2.4f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return respaldoY;
        }

        void RegistrarBloqueoTrasColgar(PuestoMercadoJuego puesto)
        {
            puestoBloqueadoTrasColgar = puesto;
            posFiguraAlColgar = figura ? figura.transform.position : Vector3.zero;
            puestoBloqueadoTrasDescolgar = null;
            dibujoRecienDescolgado = null;
        }

        void RegistrarBloqueoTrasDescolgar(PuestoMercadoJuego puesto, DibujoSueltoMercado dibujo)
        {
            puestoBloqueadoTrasDescolgar = puesto;
            dibujoRecienDescolgado = dibujo;
            posFiguraAlDescolgar = figura ? figura.transform.position : Vector3.zero;
            puestoBloqueadoTrasColgar = null;
        }

        void LimpiarProteccionSiAtrapado(DibujoSueltoMercado dibujo)
        {
            if (dibujo == dibujoProtegidoAlSoltar)
            {
                dibujoProtegidoAlSoltar = null;
                soltadoRequiereReapuntar = false;
                soltadoRequiereMoverse = false;
            }
        }

        void ActualizarSonidoLocalizadoDeEnfoque()
        {
            if (!fuenteEnfoqueObjeto) return;

            bool enfocable = accionSenaladaActual.EsValida &&
                             accionSenaladaActual.EnAlcance &&
                             accionSenaladaActual.Tipo != TipoAccionMercado.SoltarDibujo &&
                             accionSenaladaActual.Objeto != null;
            if (!enfocable)
            {
                ultimoObjetoSonidoEnfoque = null;
                return;
            }

            if (ReferenceEquals(ultimoObjetoSonidoEnfoque, accionSenaladaActual.Objeto))
                return;

            ultimoObjetoSonidoEnfoque = accionSenaladaActual.Objeto;
            int idHash = accionSenaladaActual.Objeto.GetHashCode();
            if (cooldownSonidoPorObjeto.TryGetValue(idHash, out float ultimoTiempo) &&
                Time.time - ultimoTiempo < CooldownSonidoEnfoque)
                return;

            AudioClip clip = ResolverClipLeveDeEnfoque(accionSenaladaActual);
            if (!clip) return;

            cooldownSonidoPorObjeto[idHash] = Time.time;
            fuenteEnfoqueObjeto.transform.position = accionSenaladaActual.Punto;
            UltimoPuntoSonidoEnfoque = accionSenaladaActual.Punto;
            ContadorSonidosEnfoque++;

            float vol = Mathf.Clamp01(0.18f * MezcladorDeVolumen.Voces);
            if (vol <= 0.001f) return;
            fuenteEnfoqueObjeto.pitch = 1.14f + (Mathf.Abs(idHash) % 7) * 0.015f;
            fuenteEnfoqueObjeto.PlayOneShot(clip, vol);
        }

        AudioClip ResolverClipLeveDeEnfoque(AccionSenalada accion)
        {
            switch (accion.Tipo)
            {
                case TipoAccionMercado.TirarObjeto:
                    CosaTirable t = accion.Tirable;
                    if (!t || bancoSonido == null) return sfxAtrapar;
                    // En las sartenes suena un leve roce de cuerda para no delatar jamás cuál es la muda.
                    if (t.Familia == FamiliaTirable.CuerdaColgada &&
                        !string.IsNullOrEmpty(t.IdTirable) &&
                        t.IdTirable.StartsWith("sarten_", StringComparison.Ordinal))
                        return bancoSonido.tirarCuerda ? bancoSonido.tirarCuerda : sfxAtrapar;
                    return bancoSonido.ClipDeFamilia(t.Familia) ?? sfxAtrapar;
                case TipoAccionMercado.AtraparDibujo:
                    return sfxAtrapar ? sfxAtrapar : bancoSonido?.atrapar;
                case TipoAccionMercado.ColgarDibujo:
                case TipoAccionMercado.DescolgarDibujo:
                case TipoAccionMercado.DistraerSilueta:
                    return sfxHojas ? sfxHojas : bancoSonido?.hojas;
                case TipoAccionMercado.AtraparSartenRodante:
                    return bancoSonido != null && bancoSonido.sorpresaRodar ? bancoSonido.sorpresaRodar : sfxAtrapar;
                default:
                    return null;
            }
        }

        static float AlineacionXZ(Vector3 origen, Vector3 frenteNorm, Vector3 destino)
        {
            Vector3 d = destino - origen;
            d.y = 0f;
            float mag = d.magnitude;
            return mag > 0.05f ? Vector3.Dot(frenteNorm, d / mag) : 1f;
        }

        static bool EsVisibleDelante(Vector3 origen, Vector3 frenteNorm, Vector3 puntoMundo, Camera cam)
        {
            if (AlineacionXZ(origen, frenteNorm, puntoMundo) < 0.35f) return false;
            if (!cam) return true;
            Vector3 vp = cam.WorldToViewportPoint(puntoMundo);
            return vp.z > 0.25f && vp.x >= 0.06f && vp.x <= 0.94f && vp.y >= 0.06f && vp.y <= 0.94f;
        }
    }
}
