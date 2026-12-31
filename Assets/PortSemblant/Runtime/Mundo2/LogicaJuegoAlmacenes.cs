using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mundo2
{
    /// <summary>
    /// Núcleo de reglas puras del Barrio 2 (Almacenes del muelle — «¿De dónde salió esto?»):
    /// - Se juega caminando con la línea y un solo botón, sin detener el mundo.
    /// - Progresión: Enseñar (pintura fresca hasta los zapatos) luego Torcer (cajas Produit de France
    ///   con la Silueta dejando huellas impresas idénticas) y Combinar (saco de café con dos manchas,
    ///   dos rastros y dos usos colgando en el saco el dibujo elegido como en el Mercado).
    /// - Ninguna pista en la tarjeta dice dónde está lo buscado: solo qué falta o qué ocurre.
    /// - Equivocarse produce siempre una escena clara; imposible quedar atascado.
    /// </summary>
    public sealed class LogicaJuegoAlmacenes
    {
        public const string ClaveObjetivoBarrio = "almacenes.objetivo";
        public const float RadioBeberMancha = 3.05f;
        public const float RadioRefrescarGota = 2.45f;
        public const float RadioReclamarDestino = 3.15f;
        public const float RadioColgarEnSaco = 3.85f;
        public const float RadioRecogerDibujo = 3.05f;

        public static readonly Vector3 PosicionCartelMercancia = new(-5.4f, 0f, 21.0f);

        readonly LogicaSecadoYSeguimiento seguimiento = new();
        readonly LogicaSiluetaAlmacenes silueta = new();
        readonly List<RamaDeRastro> bufferRamasActivas = new(6);
        readonly List<RamaDeRastro> bufferRamasImpresasSilueta = new(10);

        DistribucionPartidaAlmacenes distribucion;
        EstadoSerializableAlmacenes estado = new();

        string idDibujoLlevado = string.Empty;
        float tiempoJuego;
        float tiempoDesdeUltimaRespuesta;
        float mayorTramoSinRespuesta;
        float tiempoSinAvance;
        EscenaErrorAlmacenes ultimoError;

        public DistribucionPartidaAlmacenes Distribucion => distribucion;
        public EstadoSerializableAlmacenes Estado => estado;
        public LogicaSecadoYSeguimiento Seguimiento => seguimiento;
        public LogicaSiluetaAlmacenes Silueta => silueta;
        public string IdDibujoLlevado => idDibujoLlevado;
        public bool LlevandoDibujo => !string.IsNullOrEmpty(idDibujoLlevado);
        public EscenaErrorAlmacenes UltimoError => ultimoError;
        public float TiempoJuego => tiempoJuego;
        public float TiempoDesdeUltimaRespuesta => tiempoDesdeUltimaRespuesta;
        public float MayorTramoSinRespuesta => mayorTramoSinRespuesta;
        public float TiempoSinAvance => tiempoSinAvance;

        public int Hechos => estado.HechosTarjeta;
        public int Total => EstadoSerializableAlmacenes.TotalHitosTarjeta;
        public bool Terminado => estado.Terminado;
        public string ClaveObjetivo => ClaveObjetivoBarrio;

        public ActoAlmacenes ActoActual
        {
            get
            {
                if (!estado.umbralPinturaResuelto) return ActoAlmacenes.EnsenarPintura;
                if (!estado.cajasResueltas) return ActoAlmacenes.TorcerCajasYSilueta;
                if (!estado.cafeResuelto) return ActoAlmacenes.CombinarSacoCafe;
                return ActoAlmacenes.SalidaAbierta;
            }
        }

        /// <summary>
        /// Texto breve de ayuda en la tarjeta: dice qué falta o qué pasa, nunca dónde está lo buscado.
        /// </summary>
        public string ClaveAhora
        {
            get
            {
                if (Terminado) return "almacenes.ahora.salida";

                if (LlevandoDibujo)
                {
                    return string.Equals(idDibujoLlevado, DatosRastroAlmacenes.IdDibujoSelloFalso, StringComparison.Ordinal)
                        ? "almacenes.ahora.hoja_sello_falso"
                        : "almacenes.ahora.colgar_saco";
                }

                if (seguimiento.EstaMojada)
                {
                    return ActoActual == ActoAlmacenes.EnsenarPintura
                        ? "almacenes.ahora.seguir_pintura"
                        : "almacenes.ahora.seguir_huellas";
                }

                return ActoActual switch
                {
                    ActoAlmacenes.EnsenarPintura => "almacenes.ahora.pintura",
                    ActoAlmacenes.TorcerCajasYSilueta => "almacenes.ahora.cajas",
                    ActoAlmacenes.CombinarSacoCafe =>
                        (estado.rastroCultivaDescubierto || estado.rastroCargaDescubierto)
                            ? "almacenes.ahora.cafe_elegir"
                            : "almacenes.ahora.cafe_rastros",
                    _ => "almacenes.ahora.salida",
                };
            }
        }

        public LogicaJuegoAlmacenes(int semilla = 2401)
        {
            Iniciar(semilla);
        }

        public void Iniciar(int semilla)
        {
            if (semilla <= 0) semilla = 2401;
            estado = new EstadoSerializableAlmacenes { semilla = semilla };
            distribucion = GeneradorRastrosAlmacenes.Generar(semilla);
            seguimiento.ReiniciarTodo();
            silueta.ReiniciarEnCartel(PosicionCartelMercancia);
            idDibujoLlevado = string.Empty;
            tiempoJuego = 0f;
            tiempoDesdeUltimaRespuesta = 0f;
            mayorTramoSinRespuesta = 0f;
            tiempoSinAvance = 0f;
            ultimoError = default;
        }

        public void AplicarEstadoGuardado(EstadoSerializableAlmacenes guardado)
        {
            if (guardado == null)
            {
                Iniciar(2401);
                return;
            }

            estado = guardado.Clonar();
            estado.Normalizar();
            distribucion = GeneradorRastrosAlmacenes.Generar(estado.semilla);
            seguimiento.ReiniciarTodo();
            idDibujoLlevado = string.Empty;
            ultimoError = default;
            tiempoDesdeUltimaRespuesta = 0f;
            tiempoSinAvance = 0f;

            silueta.ReiniciarEnCartel(PosicionCartelMercancia);
            bool debeActivarSilueta = (estado.siluetaActiva || ActoActual == ActoAlmacenes.TorcerCajasYSilueta || ActoActual == ActoAlmacenes.CombinarSacoCafe)
                                      && !estado.Terminado;
            if (debeActivarSilueta)
            {
                estado.siluetaActiva = true;
                silueta.Despertar(PosicionCartelMercancia, inmediato: true);
            }
        }

        /// <summary>
        /// Compatibilidad con partidas v1.0.0 o progreso previo de <c>DatosDeProgreso.signosRehechos</c>
        /// sin estado propio de Almacenes: reconcilia los cuatro signos sin perder la elección del saco.
        /// </summary>
        public void SincronizarDesdeSignosRehechos(
            bool umbralRehecho,
            bool cajasRehechas,
            bool cafeRehecho,
            string idPersonaCafe,
            string idFormaCafe,
            bool hieloRehecho)
        {
            if (umbralRehecho) estado.umbralPinturaResuelto = true;
            if (cajasRehechas)
            {
                estado.melazaResuelta = true;
                estado.salResuelta = true;
                estado.tierraRojaResuelta = true;
                estado.cajasResueltas = true;
            }
            if (cafeRehecho)
            {
                estado.cafeResuelto = true;
                if (!string.IsNullOrEmpty(idPersonaCafe))
                    estado.idPersonaCafeElegida = idPersonaCafe;
                if (!string.IsNullOrEmpty(idFormaCafe))
                    estado.idFormaCafeElegida = idFormaCafe;
            }
            if (hieloRehecho) estado.hieloReleido = true;

            estado.Normalizar();

            if (ActoActual is ActoAlmacenes.TorcerCajasYSilueta or ActoAlmacenes.CombinarSacoCafe)
            {
                estado.siluetaActiva = true;
                if (!silueta.Activa) silueta.Despertar(PosicionCartelMercancia, inmediato: true);
            }
            else if (estado.Terminado && silueta.Activa)
            {
                silueta.Avanzar(0f, Array.Empty<RamaDeRastro>(), barrioTerminado: true, reducirMovimiento: false, out _, out _);
            }
        }

        public EstadoSerializableAlmacenes ExportarEstado()
        {
            estado.siluetaActiva = silueta.Activa && !estado.Terminado;
            estado.Normalizar();
            return estado.Clonar();
        }

        public bool EstaRastroResuelto(TipoRastroAlmacenes rastro) => rastro switch
        {
            TipoRastroAlmacenes.PinturaFresca => estado.umbralPinturaResuelto,
            TipoRastroAlmacenes.Melaza => estado.melazaResuelta,
            TipoRastroAlmacenes.Sal => estado.salResuelta,
            TipoRastroAlmacenes.TierraRoja => estado.tierraRojaResuelta,
            TipoRastroAlmacenes.CafeCultiva => estado.rastroCultivaDescubierto && estado.cafeResuelto &&
                                               string.Equals(estado.idPersonaCafeElegida, DatosRastroAlmacenes.IdPersonaCultiva, StringComparison.Ordinal),
            TipoRastroAlmacenes.CafeCarga => estado.rastroCargaDescubierto && estado.cafeResuelto &&
                                             string.Equals(estado.idPersonaCafeElegida, DatosRastroAlmacenes.IdPersonaCarga, StringComparison.Ordinal),
            TipoRastroAlmacenes.EscarchaHielo => estado.hieloReleido,
            _ => false,
        };

        /// <summary>Avanza secado, Silueta, obstáculos móviles y métricas de respuesta del mundo.</summary>
        public EscenaErrorAlmacenes Avanzar(float dt, Vector3 posFigura, bool reducirMovimiento = false)
        {
            dt = Mathf.Max(0f, dt);
            tiempoJuego += dt;
            tiempoSinAvance += dt;
            tiempoDesdeUltimaRespuesta += dt;
            if (tiempoDesdeUltimaRespuesta > mayorTramoSinRespuesta)
                mayorTramoSinRespuesta = tiempoDesdeUltimaRespuesta;

            EscenaErrorAlmacenes errorEstePaso = default;

            if (seguimiento.EstaMojada)
            {
                distribucion.RecogerRamasDe(seguimiento.RastroActivo, bufferRamasActivas);
                TipoRastroAlmacenes rastroPrevio = seguimiento.RastroActivo;
                seguimiento.Avanzar(dt, posFigura, bufferRamasActivas, out bool seSecoEnMarcha, out RamaDeRastro ramaPaso);

                if (ramaPaso != null)
                    RegistrarRespuestaDelMundo(conAvance: false);

                if (seSecoEnMarcha)
                {
                    estado.erroresExplicados++;
                    errorEstePaso = new EscenaErrorAlmacenes(
                        TipoEscenaErrorAlmacenes.RastroSecoAntesDeLlegar,
                        rastroPrevio,
                        string.Empty,
                        posFigura,
                        "almacenes.error.rastro_seco",
                        requiereRebeber: true);
                    ultimoError = errorEstePaso;
                    RegistrarRespuestaDelMundo(conAvance: false);
                }
            }

            if (silueta.Activa)
                RecogerRamasImpresasParaSilueta();
            silueta.Avanzar(dt, bufferRamasImpresasSilueta, Terminado, reducirMovimiento, out bool estampo, out Vector3 puntoSello);
            if (estampo && DistanciaXZ(posFigura, puntoSello) <= 14.0f)
                RegistrarRespuestaDelMundo(conAvance: false);

            // Pasar junto a una carretilla o grúa en marcha produce también respuesta física y sonora del puerto.
            for (int i = 0; i < distribucion.Obstaculos.Count; i++)
            {
                if (distribucion.Obstaculos[i].EstorbaA(posFigura, tiempoJuego, reducirMovimiento))
                {
                    RegistrarRespuestaDelMundo(conAvance: false);
                    break;
                }
            }

            return errorEstePaso;
        }

        /// <summary>Calcula la única acción disponible en este instante para el botón de actuar.</summary>
        public AccionEvaluadaAlmacenes EvaluarAccionDisponible(Vector3 posFigura)
        {
            // 1. Si lleva un dibujo en la línea y está junto al saco de café, colgarlo (como en el Mercado).
            if (LlevandoDibujo &&
                DistanciaXZ(posFigura, distribucion.PosicionSacoCafe) <= RadioColgarEnSaco)
            {
                return new AccionEvaluadaAlmacenes(
                    TipoAccionAlmacenes.ColgarDibujoEnSaco,
                    string.Equals(idDibujoLlevado, DatosRastroAlmacenes.IdDibujoCarga, StringComparison.Ordinal)
                        ? TipoRastroAlmacenes.CafeCarga
                        : TipoRastroAlmacenes.CafeCultiva,
                    DatosRastroAlmacenes.IdSignoCafe,
                    distribucion.PosicionSacoCafe,
                    "almacenes.accion.colgar_saco");
            }

            // 2. Si la línea está teñida y llegó al final de una rama (humana o impresa de la Silueta).
            if (seguimiento.EstaMojada)
            {
                distribucion.RecogerRamasDe(seguimiento.RastroActivo, bufferRamasActivas);
                RamaDeRastro destinoCercano = null;
                float mejorDist = RadioReclamarDestino;
                for (int i = 0; i < bufferRamasActivas.Count; i++)
                {
                    RamaDeRastro r = bufferRamasActivas[i];
                    float d = DistanciaXZ(posFigura, r.PuntoDestino);
                    if (d <= mejorDist)
                    {
                        mejorDist = d;
                        destinoCercano = r;
                    }
                }

                if (destinoCercano != null)
                {
                    bool humana = destinoCercano.Origen == OrigenHuella.Persona;
                    return new AccionEvaluadaAlmacenes(
                        humana ? TipoAccionAlmacenes.ReclamarOrigenRastro : TipoAccionAlmacenes.InspeccionarSenueloImpreso,
                        destinoCercano.TipoRastro,
                        destinoCercano.IdRama,
                        destinoCercano.PuntoDestino,
                        "almacenes.accion.comprobar_origen");
                }

                // 2b. Gota intermedia de refresco a lo largo de la ruta.
                for (int i = 0; i < bufferRamasActivas.Count; i++)
                {
                    RamaDeRastro r = bufferRamasActivas[i];
                    for (int k = 0; k < r.IndicesRefresco.Length; k++)
                    {
                        int idx = r.IndicesRefresco[k];
                        if (idx < 0 || idx >= r.Huellas.Length) continue;
                        Vector3 p = r.Huellas[idx].Posicion;
                        if (DistanciaXZ(posFigura, p) <= RadioRefrescarGota && seguimiento.HumedadNormalizada < 0.85f)
                        {
                            return new AccionEvaluadaAlmacenes(
                                TipoAccionAlmacenes.RefrescarManchaEnRuta,
                                r.TipoRastro,
                                r.IdRama,
                                p,
                                "almacenes.accion.beber_mancha");
                        }
                    }
                }
            }

            // 3. Recoger de nuevo un dibujo de café ya descubierto (para relectura de ambos usos sin atascar).
            if (estado.cajasResueltas)
            {
                if (TryEvaluarDibujoCafeDescubierto(posFigura, TipoRastroAlmacenes.CafeCultiva, DatosRastroAlmacenes.IdDibujoCultiva, estado.rastroCultivaDescubierto, out AccionEvaluadaAlmacenes accCult))
                    return accCult;
                if (TryEvaluarDibujoCafeDescubierto(posFigura, TipoRastroAlmacenes.CafeCarga, DatosRastroAlmacenes.IdDibujoCarga, estado.rastroCargaDescubierto, out AccionEvaluadaAlmacenes accCarg))
                    return accCarg;
            }

            // 4. Beber la mancha de una caja, del cartel de pintura, del saco de café o del hielo.
            FuenteDeManchaAlmacenes fuenteCercana = BuscarFuenteCercana(posFigura, RadioBeberMancha);
            float distFuente = fuenteCercana != null ? DistanciaXZ(posFigura, fuenteCercana.Posicion) : float.PositiveInfinity;

            // 5. Distraer a la Silueta cuando está cerca estampando sellos (sin robarle el botón a una fuente de mancha más cercana).
            if (silueta.PuedeSerDistraida)
            {
                float distSilueta = DistanciaXZ(posFigura, silueta.Posicion);
                if (distSilueta <= LogicaSiluetaAlmacenes.AlcanceDistraer && distSilueta + 0.35f < distFuente)
                {
                    return new AccionEvaluadaAlmacenes(
                        TipoAccionAlmacenes.DistraerSilueta,
                        TipoRastroAlmacenes.Ninguno,
                        "silueta-almacenes",
                        silueta.Posicion,
                        "almacenes.accion.distraer_silueta");
                }
            }

            if (fuenteCercana != null)
            {
                return new AccionEvaluadaAlmacenes(
                    TipoAccionAlmacenes.BeberMancha,
                    fuenteCercana.TipoRastro,
                    fuenteCercana.IdFuente,
                    fuenteCercana.Posicion,
                    "almacenes.accion.beber_mancha");
            }

            return default;
        }

        /// <summary>Ejecuta la acción única disponible en la posición actual.</summary>
        public ResultadoAccionAlmacenes EjecutarAccion(Vector3 posFigura, bool reducirMovimiento = false)
        {
            AccionEvaluadaAlmacenes acc = EvaluarAccionDisponible(posFigura);
            if (!acc.EsValida)
                return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.Ninguna);

            switch (acc.Tipo)
            {
                case TipoAccionAlmacenes.DistraerSilueta:
                    if (!silueta.Distraer())
                        return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.DistraerSilueta);
                    estado.vecesSiluetaDistraida++;
                    RegistrarRespuestaDelMundo(conAvance: false);
                    return new ResultadoAccionAlmacenes(
                        true,
                        TipoAccionAlmacenes.DistraerSilueta,
                        claveTextoRespuesta: "almacenes.voz.silueta_distraida");

                case TipoAccionAlmacenes.ColgarDibujoEnSaco:
                    return ResolverColgarEnSaco();

                case TipoAccionAlmacenes.ReclamarOrigenRastro:
                    return ResolverDestinoHumano(acc.IdObjetivo);

                case TipoAccionAlmacenes.InspeccionarSenueloImpreso:
                    return ResolverDestinoImpresoSilueta(acc.IdObjetivo);

                case TipoAccionAlmacenes.RecogerDibujoCafe:
                    idDibujoLlevado = acc.IdObjetivo;
                    seguimiento.LimpiarTinte();
                    RegistrarRespuestaDelMundo(conAvance: false);
                    return new ResultadoAccionAlmacenes(
                        true,
                        TipoAccionAlmacenes.RecogerDibujoCafe,
                        tipoRastro: acc.TipoRastro,
                        claveTextoRespuesta: acc.TipoRastro == TipoRastroAlmacenes.CafeCarga
                            ? "almacenes.voz.dibujo_carga"
                            : "almacenes.voz.dibujo_cultiva");

                case TipoAccionAlmacenes.RefrescarManchaEnRuta:
                    seguimiento.RefrescarConGota();
                    RegistrarRespuestaDelMundo(conAvance: false);
                    return new ResultadoAccionAlmacenes(
                        true,
                        TipoAccionAlmacenes.RefrescarManchaEnRuta,
                        tipoRastro: acc.TipoRastro,
                        claveTextoRespuesta: "almacenes.voz.mancha_fresca");

                case TipoAccionAlmacenes.BeberMancha:
                    return ResolverBeberMancha(acc.TipoRastro, acc.PosicionObjetivo, reducirMovimiento);

                default:
                    return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.Ninguna);
            }
        }

        /// <summary>Suelta voluntariamente la hoja llevada (nunca bloquea ni pierde progreso).</summary>
        public bool SoltarDibujoLlevado()
        {
            if (!LlevandoDibujo) return false;
            idDibujoLlevado = string.Empty;
            RegistrarRespuestaDelMundo(conAvance: false);
            return true;
        }

        /// <summary>Registra cualquier interacción ambiental o respuesta visible del barrio.</summary>
        public void RegistrarRespuestaDelMundo(bool conAvance)
        {
            tiempoDesdeUltimaRespuesta = 0f;
            if (conAvance) tiempoSinAvance = 0f;
        }

        ResultadoAccionAlmacenes ResolverBeberMancha(TipoRastroAlmacenes rastro, Vector3 posFuente, bool reducirMovimiento)
        {
            // Regla de progresión clara con escena explicativa si intenta saltarse el caso seguro o las cajas.
            if (!estado.umbralPinturaResuelto && rastro is TipoRastroAlmacenes.Melaza or TipoRastroAlmacenes.Sal or TipoRastroAlmacenes.TierraRoja)
            {
                estado.erroresExplicados++;
                ultimoError = new EscenaErrorAlmacenes(
                    TipoEscenaErrorAlmacenes.CajaSecaAntesDeUmbral,
                    rastro,
                    string.Empty,
                    posFuente,
                    "almacenes.error.pintura_primero");
                RegistrarRespuestaDelMundo(conAvance: false);
                return new ResultadoAccionAlmacenes(true, TipoAccionAlmacenes.BeberMancha, tipoRastro: rastro, error: ultimoError);
            }

            if (!estado.cajasResueltas && rastro is TipoRastroAlmacenes.CafeCultiva or TipoRastroAlmacenes.CafeCarga)
            {
                estado.erroresExplicados++;
                ultimoError = new EscenaErrorAlmacenes(
                    TipoEscenaErrorAlmacenes.SacoSelladoAntesDeCajas,
                    rastro,
                    string.Empty,
                    posFuente,
                    "almacenes.error.cajas_antes_cafe");
                RegistrarRespuestaDelMundo(conAvance: false);
                return new ResultadoAccionAlmacenes(true, TipoAccionAlmacenes.BeberMancha, tipoRastro: rastro, error: ultimoError);
            }

            // Al beber una mancha nueva, libera cualquier hoja de sello falso para no estorbar.
            if (string.Equals(idDibujoLlevado, DatosRastroAlmacenes.IdDibujoSelloFalso, StringComparison.Ordinal))
                idDibujoLlevado = string.Empty;

            if (!seguimiento.BeberMancha(rastro, reducirMovimiento))
                return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.BeberMancha);

            RegistrarRespuestaDelMundo(conAvance: false);
            return new ResultadoAccionAlmacenes(
                true,
                TipoAccionAlmacenes.BeberMancha,
                tipoRastro: rastro,
                claveTextoRespuesta: "almacenes.voz.linea_tenida");
        }

        ResultadoAccionAlmacenes ResolverDestinoHumano(string idRama)
        {
            RamaDeRastro rama = distribucion.BuscarRamaPorId(idRama);
            if (rama == null || rama.Origen != OrigenHuella.Persona)
                return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.ReclamarOrigenRastro);

            seguimiento.LimpiarTinte();

            switch (rama.TipoRastro)
            {
                case TipoRastroAlmacenes.PinturaFresca:
                    estado.umbralPinturaResuelto = true;
                    estado.siluetaActiva = true;
                    silueta.Despertar(PosicionCartelMercancia, inmediato: false);
                    RegistrarRespuestaDelMundo(conAvance: true);
                    return new ResultadoAccionAlmacenes(
                        true,
                        TipoAccionAlmacenes.ReclamarOrigenRastro,
                        avanzoProgreso: true,
                        tipoRastro: rama.TipoRastro,
                        idSignoRehecho: DatosRastroAlmacenes.IdSignoUmbral,
                        idPersonaRehecha: DatosRastroAlmacenes.IdPersonaRepinta,
                        idFormaRehecha: DatosRastroAlmacenes.IdFormaUmbral,
                        claveTextoRespuesta: "almacenes.voz.zapatos_pintura");

                case TipoRastroAlmacenes.Melaza:
                    return ResolverUnaCaja(ref estado.melazaResuelta, rama.TipoRastro, "almacenes.voz.caja_melaza");

                case TipoRastroAlmacenes.Sal:
                    return ResolverUnaCaja(ref estado.salResuelta, rama.TipoRastro, "almacenes.voz.caja_sal");

                case TipoRastroAlmacenes.TierraRoja:
                    return ResolverUnaCaja(ref estado.tierraRojaResuelta, rama.TipoRastro, "almacenes.voz.caja_tierra");

                case TipoRastroAlmacenes.CafeCultiva:
                    bool nuevoCult = !estado.rastroCultivaDescubierto;
                    estado.rastroCultivaDescubierto = true;
                    idDibujoLlevado = DatosRastroAlmacenes.IdDibujoCultiva;
                    RegistrarRespuestaDelMundo(conAvance: nuevoCult);
                    return new ResultadoAccionAlmacenes(
                        true,
                        TipoAccionAlmacenes.ReclamarOrigenRastro,
                        avanzoProgreso: nuevoCult,
                        tipoRastro: rama.TipoRastro,
                        claveTextoRespuesta: "almacenes.voz.dibujo_cultiva");

                case TipoRastroAlmacenes.CafeCarga:
                    bool nuevoCarg = !estado.rastroCargaDescubierto;
                    estado.rastroCargaDescubierto = true;
                    idDibujoLlevado = DatosRastroAlmacenes.IdDibujoCarga;
                    RegistrarRespuestaDelMundo(conAvance: nuevoCarg);
                    return new ResultadoAccionAlmacenes(
                        true,
                        TipoAccionAlmacenes.ReclamarOrigenRastro,
                        avanzoProgreso: nuevoCarg,
                        tipoRastro: rama.TipoRastro,
                        claveTextoRespuesta: "almacenes.voz.dibujo_carga");

                case TipoRastroAlmacenes.EscarchaHielo:
                    bool nuevoHielo = !estado.hieloReleido;
                    estado.hieloReleido = true;
                    RegistrarRespuestaDelMundo(conAvance: nuevoHielo);
                    return new ResultadoAccionAlmacenes(
                        true,
                        TipoAccionAlmacenes.ReclamarOrigenRastro,
                        avanzoProgreso: nuevoHielo,
                        tipoRastro: rama.TipoRastro,
                        idSignoRehecho: DatosRastroAlmacenes.IdSignoHielo,
                        idPersonaRehecha: DatosRastroAlmacenes.IdPersonaFrigorifico,
                        idFormaRehecha: DatosRastroAlmacenes.IdFormaHielo,
                        claveTextoRespuesta: "almacenes.voz.hielo_camara");

                default:
                    return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.ReclamarOrigenRastro);
            }
        }

        ResultadoAccionAlmacenes ResolverUnaCaja(ref bool banderaCaja, TipoRastroAlmacenes rastro, string claveVoz)
        {
            bool eraNueva = !banderaCaja;
            banderaCaja = true;
            bool completoTodas = false;
            if (!estado.cajasResueltas && estado.TodasLasCajasReclamadas)
            {
                estado.cajasResueltas = true;
                completoTodas = true;
            }

            RegistrarRespuestaDelMundo(conAvance: eraNueva || completoTodas);
            return new ResultadoAccionAlmacenes(
                true,
                TipoAccionAlmacenes.ReclamarOrigenRastro,
                avanzoProgreso: eraNueva || completoTodas,
                tipoRastro: rastro,
                idSignoRehecho: completoTodas ? DatosRastroAlmacenes.IdSignoCajas : string.Empty,
                idPersonaRehecha: completoTodas ? DatosRastroAlmacenes.IdPersonaEstiba : string.Empty,
                idFormaRehecha: completoTodas ? DatosRastroAlmacenes.IdFormaCajas : string.Empty,
                claveTextoRespuesta: completoTodas ? "almacenes.voz.cajas_todas" : claveVoz);
        }

        ResultadoAccionAlmacenes ResolverDestinoImpresoSilueta(string idRama)
        {
            RamaDeRastro rama = distribucion.BuscarRamaPorId(idRama);
            if (rama == null || rama.Origen != OrigenHuella.SiluetaImpresa)
                return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.InspeccionarSenueloImpreso);

            seguimiento.LimpiarTinte();
            estado.erroresExplicados++;

            // En el acto del saco de café, el señuelo entrega además un sello impreso vacío que puede probarse en el saco.
            if (rama.TipoRastro is TipoRastroAlmacenes.CafeCultiva or TipoRastroAlmacenes.CafeCarga)
                idDibujoLlevado = DatosRastroAlmacenes.IdDibujoSelloFalso;

            ultimoError = new EscenaErrorAlmacenes(
                TipoEscenaErrorAlmacenes.RastroImpresoSilueta,
                rama.TipoRastro,
                rama.IdRama,
                rama.PuntoDestino,
                "almacenes.error.huellas_identicas",
                requiereRebeber: true);

            RegistrarRespuestaDelMundo(conAvance: false);
            return new ResultadoAccionAlmacenes(
                true,
                TipoAccionAlmacenes.InspeccionarSenueloImpreso,
                avanzoProgreso: false,
                tipoRastro: rama.TipoRastro,
                claveTextoRespuesta: ultimoError.ClaveTexto,
                error: ultimoError);
        }

        ResultadoAccionAlmacenes ResolverColgarEnSaco()
        {
            if (!LlevandoDibujo)
                return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.ColgarDibujoEnSaco);

            if (string.Equals(idDibujoLlevado, DatosRastroAlmacenes.IdDibujoSelloFalso, StringComparison.Ordinal))
            {
                idDibujoLlevado = string.Empty;
                estado.erroresExplicados++;
                ultimoError = new EscenaErrorAlmacenes(
                    TipoEscenaErrorAlmacenes.DibujoEquivocadoEnSaco,
                    TipoRastroAlmacenes.CafeCultiva,
                    string.Empty,
                    distribucion.PosicionSacoCafe,
                    "almacenes.error.dibujo_sello_falso",
                    sueltaHojaEquivocada: true);
                RegistrarRespuestaDelMundo(conAvance: false);
                return new ResultadoAccionAlmacenes(
                    true,
                    TipoAccionAlmacenes.ColgarDibujoEnSaco,
                    avanzoProgreso: false,
                    claveTextoRespuesta: ultimoError.ClaveTexto,
                    error: ultimoError);
            }

            string idPersona = DatosRastroAlmacenes.IdPersonaDeDibujoCafe(idDibujoLlevado);
            string idForma = DatosRastroAlmacenes.IdFormaDeDibujoCafe(idDibujoLlevado);
            if (string.IsNullOrEmpty(idPersona))
                return new ResultadoAccionAlmacenes(false, TipoAccionAlmacenes.ColgarDibujoEnSaco);

            bool cambioUso = !estado.cafeResuelto || !string.Equals(estado.idPersonaCafeElegida, idPersona, StringComparison.Ordinal);
            estado.cafeResuelto = true;
            estado.idPersonaCafeElegida = idPersona;
            estado.idFormaCafeElegida = idForma;
            idDibujoLlevado = string.Empty;
            seguimiento.LimpiarTinte();

            RegistrarRespuestaDelMundo(conAvance: cambioUso);
            return new ResultadoAccionAlmacenes(
                true,
                TipoAccionAlmacenes.ColgarDibujoEnSaco,
                avanzoProgreso: cambioUso,
                tipoRastro: idPersona == DatosRastroAlmacenes.IdPersonaCarga ? TipoRastroAlmacenes.CafeCarga : TipoRastroAlmacenes.CafeCultiva,
                idSignoRehecho: DatosRastroAlmacenes.IdSignoCafe,
                idPersonaRehecha: idPersona,
                idFormaRehecha: idForma,
                claveTextoRespuesta: idPersona == DatosRastroAlmacenes.IdPersonaCarga
                    ? "almacenes.voz.saco_carga"
                    : "almacenes.voz.saco_cultiva",
                usoSacoCambiado: cambioUso);
        }

        bool TryEvaluarDibujoCafeDescubierto(
            Vector3 posFigura,
            TipoRastroAlmacenes tipo,
            string idDibujo,
            bool descubierto,
            out AccionEvaluadaAlmacenes accion)
        {
            accion = default;
            if (!descubierto || string.Equals(idDibujoLlevado, idDibujo, StringComparison.Ordinal))
                return false;

            RamaDeRastro rama = distribucion.BuscarRamaHumana(tipo);
            if (rama == null) return false;
            if (DistanciaXZ(posFigura, rama.PuntoDestino) > RadioRecogerDibujo) return false;

            accion = new AccionEvaluadaAlmacenes(
                TipoAccionAlmacenes.RecogerDibujoCafe,
                tipo,
                idDibujo,
                rama.PuntoDestino,
                "almacenes.accion.tomar_dibujo");
            return true;
        }

        FuenteDeManchaAlmacenes BuscarFuenteCercana(Vector3 posFigura, float radioMax)
        {
            FuenteDeManchaAlmacenes mejor = null;
            float mejorDist = radioMax;
            for (int i = 0; i < distribucion.Fuentes.Count; i++)
            {
                FuenteDeManchaAlmacenes f = distribucion.Fuentes[i];
                // Permite volver a beber manchas de café siempre (para elegir o releer ambos usos).
                bool repetible = f.TipoRastro is TipoRastroAlmacenes.CafeCultiva or TipoRastroAlmacenes.CafeCarga;
                if (!repetible && EstaRastroResuelto(f.TipoRastro)) continue;

                float d = DistanciaXZ(posFigura, f.Posicion);
                if (d <= mejorDist)
                {
                    mejorDist = d;
                    mejor = f;
                }
            }
            return mejor;
        }

        void RecogerRamasImpresasParaSilueta()
        {
            bufferRamasImpresasSilueta.Clear();
            ActoAlmacenes acto = ActoActual;
            for (int i = 0; i < distribucion.Ramas.Count; i++)
            {
                RamaDeRastro r = distribucion.Ramas[i];
                if (r.Origen != OrigenHuella.SiluetaImpresa) continue;
                bool perteneceAlActo = acto == ActoAlmacenes.TorcerCajasYSilueta
                    ? r.TipoRastro is TipoRastroAlmacenes.Melaza or TipoRastroAlmacenes.Sal or TipoRastroAlmacenes.TierraRoja
                    : acto == ActoAlmacenes.CombinarSacoCafe
                        && r.TipoRastro is TipoRastroAlmacenes.CafeCultiva or TipoRastroAlmacenes.CafeCarga;
                if (perteneceAlActo)
                    bufferRamasImpresasSilueta.Add(r);
            }
        }

        static float DistanciaXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
