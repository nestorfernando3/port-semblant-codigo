using System;
using UnityEngine;

namespace PortSemblant.Mundos
{
    public enum ZonaJuegoBarrio
    {
        Calle = 0,
        PatioUmbral = 1,
        Carnaval = 2,
        TallerPostal = 3,
        CasaPostal = 4,
    }

    public enum ActoBarrioViejo
    {
        EnsenarPatio = 1,
        TorcerCopiasYCarnaval = 2,
        CerrarCasaPostal = 3,
        SalidaAbierta = 4,
    }

    /// <summary>
    /// Escena observable que produce cada acción o error del jugador en el Barrio Viejo.
    /// Cada equivocación devuelve un evento con escena clara que explica qué pasó, sin atascos.
    /// </summary>
    public enum TipoEventoBarrio
    {
        Ninguno = 0,
        PatioMarcaEcoGrabada = 1,
        PatioDevuelveAlPrincipio = 2,
        PatioEcoSostienePuerta = 3,
        UmbralResuelto = 4,
        SobrecorreccionGeneraCopia = 5,
        SiluetaOcupaPoseYChoca = 6,
        LineaSueltaDespejaCopias = 7,
        TallerResuelto = 8,
        CarnavalFolletoDespejado = 9,
        CarnavalPulsoMarcado = 10,
        CarnavalLlenoCopiadoPorSilueta = 11,
        CarnavalHuecoConAutonomia = 12,
        CarnavalResuelto = 13,
        CasaCopiaDespejadaPorChoque = 14,
        CasaAtadaAbsorcion = 15,
        CasaEsperandoApartarse = 16,
        CasaResueltaHabitantes = 17,
        CasaResueltaFiesta = 18,
    }

    /// <summary>
    /// Resultado de evaluar un compás completo del carnaval (4 tiempos).
    /// Recoge si la Silueta lo copió entero o cómo respondió cada uno de los 3 habitantes autónomos.
    /// </summary>
    public readonly struct ResultadoCompasCarnaval
    {
        public readonly bool CopiadoPorSilueta;
        public readonly bool CompasVivoAvanza;
        public readonly int PulsosMarcadosPorFigura;
        public readonly int HuecosDejados;
        public readonly RespuestaAutonomaCarnaval RespuestaA;
        public readonly RespuestaAutonomaCarnaval RespuestaB;
        public readonly RespuestaAutonomaCarnaval RespuestaC;
        public readonly int RondasCompletadas;
        public readonly bool CarnavalTerminado;

        public ResultadoCompasCarnaval(
            bool copiadoPorSilueta,
            bool compasVivoAvanza,
            int pulsosMarcados,
            int huecosDejados,
            RespuestaAutonomaCarnaval rA,
            RespuestaAutonomaCarnaval rB,
            RespuestaAutonomaCarnaval rC,
            int rondasCompletadas,
            bool carnavalTerminado)
        {
            CopiadoPorSilueta = copiadoPorSilueta;
            CompasVivoAvanza = compasVivoAvanza;
            PulsosMarcadosPorFigura = pulsosMarcados;
            HuecosDejados = huecosDejados;
            RespuestaA = rA;
            RespuestaB = rB;
            RespuestaC = rC;
            RondasCompletadas = rondasCompletadas;
            CarnavalTerminado = carnavalTerminado;
        }
    }

    /// <summary>
    /// Respuesta inmutable de la lógica pura ante una acción del jugador o del eco.
    /// </summary>
    public readonly struct ResultadoAccionBarrio
    {
        public readonly TipoEventoBarrio Evento;
        public readonly ZonaJuegoBarrio Zona;
        public readonly int CopiasVisibles;
        public readonly string IdSignoRehecho;
        public readonly string IdPersonaElegida;
        public readonly string IdPaletaElegida;
        public readonly bool TieneCompas;
        public readonly ResultadoCompasCarnaval Compas;

        public ResultadoAccionBarrio(
            TipoEventoBarrio evento,
            ZonaJuegoBarrio zona,
            int copiasVisibles = 0,
            string idSignoRehecho = "",
            string idPersonaElegida = "",
            string idPaletaElegida = "",
            bool tieneCompas = false,
            ResultadoCompasCarnaval compas = default)
        {
            Evento = evento;
            Zona = zona;
            CopiasVisibles = copiasVisibles;
            IdSignoRehecho = idSignoRehecho ?? string.Empty;
            IdPersonaElegida = idPersonaElegida ?? string.Empty;
            IdPaletaElegida = idPaletaElegida ?? string.Empty;
            TieneCompas = tieneCompas;
            Compas = compas;
        }
    }

    /// <summary>
    /// Estado serializable en JSON del juego del Barrio Viejo (compatible con v1.0.0: si falta
    /// en un guardado anterior se reconstruye a partir de los <c>SignoGuardado</c> de mundo-5).
    /// </summary>
    [Serializable]
    public sealed class EstadoBarrioViejoGuardado
    {
        public const int VersionActual = 1;

        public int version = VersionActual;
        public int semilla = ConfiguracionSemillaBarrio.SemillaPorDefecto;

        public bool patioAbierto;
        public bool umbralResuelto;

        public bool poseTallerChocada;
        public bool tallerResuelto;
        public int copiasTaller;

        public bool folletoCarnavalDespejado;
        public int copiasCarnaval;
        public int rondasCarnavalCompletadas;
        public bool carnavalResuelto;

        public bool copiaCasaDespejada;
        public bool casaResuelta;
        public string idPersonaCasa = string.Empty;

        public int vecesPatioDevuelto;
        public int vecesSobrecorregido;
        public int vecesCarnavalCopiado;

        public string AJson() => JsonUtility.ToJson(this);

        public static EstadoBarrioViejoGuardado DesdeJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var estado = JsonUtility.FromJson<EstadoBarrioViejoGuardado>(json);
                if (estado != null && estado.semilla == 0)
                    estado.semilla = ConfiguracionSemillaBarrio.SemillaPorDefecto;
                return estado;
            }
            catch
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Lógica pura del juego del Barrio Viejo (Mundo 5 · Dudar · «La que me copia»):
    /// 1) Enseñar (Patio del Umbral): un patio que devuelve siempre al principio hasta que el eco
    ///    de la Silueta sostiene la placa/puerta A mientras la figura abre B.
    /// 2) Torcer (Sobrecorrección vs Soltar y Pose): cuanto más se corrige un cartel repetido más
    ///    copias aparecen; llevar al eco a ocupar la pose y soltar la línea despeja las copias.
    /// 3) Combinar (El Carnaval): compases de 4 tiempos donde se marca ritmo con la línea y se
    ///    dejan huecos; si se llenan todos los tiempos, la Silueta los copia; si se dejan huecos,
    ///    los habitantes responden con autonomía (continuar a su manera, esperar, negarse, seguir
    ///    de otro modo) y no hay nada fijo que copiar.
    /// 4) Cierre (La Casa de la Postal): despejar la copia y soltar la línea apartándose hacia
    ///    quienes la habitan (<c>quienes-habitan</c>) o hacia la fiesta (<c>fiesta-calle</c>),
    ///    conservando las dos noches y permitiendo relectura libre.
    /// </summary>
    public sealed class LogicaJuegoBarrioViejo
    {
        public const string IdMundo = "mundo-5";
        public const string IdSignoUmbral = "umbral-fachada";
        public const string IdSignoCarnaval = "desarrollo-carnaval";
        public const string IdSignoTaller = "relectura-postal";
        public const string IdSignoCasa = "casa-postal";
        public const string IdUsoHabitantes = "quienes-habitan";
        public const string IdUsoFiesta = "fiesta-calle";
        public const string PaletaHabitantes = "habitantes";
        public const string PaletaFiesta = "fiesta";
        public const string ClaveObjetivoBarrio = "barrio.objetivo";

        public const int TotalHitosBarrio = 4;
        public const int MaximoCopiasSobrecorreccion = 4;
        public const float DistanciaMinimaApartarseCasa = 2.8f;

        ConfiguracionSemillaBarrio config;
        EstadoBarrioViejoGuardado estado;

        // Estado transitorio de cada zona (no bloquea ni corrompe guardado).
        bool placaAMarcadaPorFigura;
        bool ecoSosteniendoPlacaA;
        bool lineaSueltaEnCasa;
        Vector3 origenLineaSueltaCasa;
        int mascaraPulsosCompasActual;
        int compasesIntentadosEnRonda;
        bool vioEsperarEnCarnaval;
        bool vioNegarseEnCarnaval;
        bool vioSeguirDeOtroModoEnCarnaval;
        TipoEventoBarrio ultimoEvento = TipoEventoBarrio.Ninguno;

        public ConfiguracionSemillaBarrio Config => config;
        public EstadoBarrioViejoGuardado Estado => estado;
        public TipoEventoBarrio UltimoEvento => ultimoEvento;

        public bool PlacaAMarcadaPorFigura => placaAMarcadaPorFigura;
        public bool EcoSosteniendoPlacaA => ecoSosteniendoPlacaA;
        public bool LineaSueltaEsperandoEnCasa => lineaSueltaEnCasa;
        public int MascaraPulsosCompasActual => mascaraPulsosCompasActual;
        public int CopiasTaller => estado.copiasTaller;
        public int CopiasCarnaval => estado.copiasCarnaval;
        public bool VioEsperarEnCarnaval => vioEsperarEnCarnaval;
        public bool VioNegarseEnCarnaval => vioNegarseEnCarnaval;
        public bool VioSeguirDeOtroModoEnCarnaval => vioSeguirDeOtroModoEnCarnaval;

        public int Hechos
        {
            get
            {
                int n = 0;
                if (estado.umbralResuelto) n++;
                if (estado.carnavalResuelto) n++;
                if (estado.tallerResuelto) n++;
                if (estado.casaResuelta) n++;
                return n;
            }
        }

        public int Total => TotalHitosBarrio;
        public bool Terminado => estado.umbralResuelto && estado.casaResuelta;
        public bool CasaDesbloqueada => estado.umbralResuelto && (estado.carnavalResuelto || estado.tallerResuelto);

        public ActoBarrioViejo ActoActual
        {
            get
            {
                if (Terminado) return ActoBarrioViejo.SalidaAbierta;
                if (!estado.umbralResuelto) return ActoBarrioViejo.EnsenarPatio;
                if (!CasaDesbloqueada) return ActoBarrioViejo.TorcerCopiasYCarnaval;
                return ActoBarrioViejo.CerrarCasaPostal;
            }
        }

        public LogicaJuegoBarrioViejo(int semilla = ConfiguracionSemillaBarrio.SemillaPorDefecto)
        {
            Reiniciar(semilla);
        }

        public void Reiniciar(int semilla)
        {
            config = ConfiguracionSemillaBarrio.Generar(semilla);
            estado = new EstadoBarrioViejoGuardado
            {
                semilla = config.semilla,
                copiasTaller = config.copiasInicialesTaller,
                copiasCarnaval = 1,
            };
            LimpiarTransitorios();
        }

        /// <summary>Restaura el estado exacto desde JSON o desde un guardado v1.0.0 solo con signos rehechos.</summary>
        public void RestaurarDesde(
            EstadoBarrioViejoGuardado guardado,
            bool umbralYaRehecho,
            bool carnavalYaRehecho,
            bool tallerYaRehecho,
            bool casaYaRehecha,
            string idPersonaCasaGuardada)
        {
            int semilla = guardado != null && guardado.semilla != 0
                ? guardado.semilla
                : ConfiguracionSemillaBarrio.SemillaPorDefecto;

            config = ConfiguracionSemillaBarrio.Generar(semilla);
            estado = guardado != null
                ? EstadoBarrioViejoGuardado.DesdeJson(guardado.AJson()) ?? new EstadoBarrioViejoGuardado { semilla = config.semilla }
                : new EstadoBarrioViejoGuardado
                {
                    semilla = config.semilla,
                    copiasTaller = config.copiasInicialesTaller,
                    copiasCarnaval = 1,
                };

            // El progreso real de signos siempre manda (compatibilidad con partidas v1.0.0 y relecturas).
            if (umbralYaRehecho)
            {
                estado.patioAbierto = true;
                estado.umbralResuelto = true;
            }
            if (carnavalYaRehecho)
            {
                estado.folletoCarnavalDespejado = true;
                estado.copiasCarnaval = 0;
                estado.rondasCarnavalCompletadas = ConfiguracionSemillaBarrio.TotalRondasCarnaval;
                estado.carnavalResuelto = true;
            }
            if (tallerYaRehecho)
            {
                estado.poseTallerChocada = true;
                estado.copiasTaller = 0;
                estado.tallerResuelto = true;
            }
            if (casaYaRehecha)
            {
                estado.copiaCasaDespejada = true;
                estado.casaResuelta = true;
                if (!string.IsNullOrEmpty(idPersonaCasaGuardada))
                    estado.idPersonaCasa = idPersonaCasaGuardada;
                else
                    estado.idPersonaCasa ??= string.Empty;
            }

            LimpiarTransitorios();
        }

        public EstadoBarrioViejoGuardado ExportarEstado() =>
            EstadoBarrioViejoGuardado.DesdeJson(estado.AJson());

        void LimpiarTransitorios()
        {
            placaAMarcadaPorFigura = false;
            ecoSosteniendoPlacaA = false;
            lineaSueltaEnCasa = false;
            origenLineaSueltaCasa = Vector3.zero;
            mascaraPulsosCompasActual = 0;
            compasesIntentadosEnRonda = 0;
            ultimoEvento = TipoEventoBarrio.Ninguno;
        }

        // ---- ACTO 1: ENSEÑAR · PATIO DEL UMBRAL (EL ECO SOSTIENE LA PUERTA) ----

        /// <summary>La figura pisa o marca la placa de apoyo A del patio, dejando su eco grabado ahí.</summary>
        public ResultadoAccionBarrio FiguraMarcaPlacaAPatio()
        {
            if (estado.umbralResuelto)
                return Registrar(new ResultadoAccionBarrio(TipoEventoBarrio.Ninguno, ZonaJuegoBarrio.PatioUmbral));

            placaAMarcadaPorFigura = true;
            return Registrar(new ResultadoAccionBarrio(TipoEventoBarrio.PatioMarcaEcoGrabada, ZonaJuegoBarrio.PatioUmbral));
        }

        /// <summary>Actualiza si la Silueta (eco con retraso) está sobre la placa A sosteniendo el mecanismo.</summary>
        public void ActualizarEcoEnPlacaA(bool ecoSobrePlacaA)
        {
            if (estado.umbralResuelto)
            {
                ecoSosteniendoPlacaA = false;
                return;
            }
            ecoSosteniendoPlacaA = ecoSobrePlacaA;
        }

        /// <summary>
        /// La figura intenta cruzar o abrir el cerrojo B del patio (el muro real).
        /// Sin el eco sosteniendo A, el patio la devuelve al principio con escena clara.
        /// Con el eco en A, el decorado cede, se ven los puntales y se rehace <c>umbral-fachada</c>.
        /// </summary>
        public ResultadoAccionBarrio FiguraIntentaAbrirPuertaBPatio()
        {
            if (estado.umbralResuelto)
                return Registrar(new ResultadoAccionBarrio(TipoEventoBarrio.Ninguno, ZonaJuegoBarrio.PatioUmbral));

            if (!ecoSosteniendoPlacaA)
            {
                estado.vecesPatioDevuelto++;
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.PatioDevuelveAlPrincipio,
                    ZonaJuegoBarrio.PatioUmbral));
            }

            estado.patioAbierto = true;
            estado.umbralResuelto = true;
            placaAMarcadaPorFigura = false;
            ecoSosteniendoPlacaA = false;
            return Registrar(new ResultadoAccionBarrio(
                TipoEventoBarrio.UmbralResuelto,
                ZonaJuegoBarrio.PatioUmbral,
                copiasVisibles: 0,
                idSignoRehecho: IdSignoUmbral,
                idPersonaElegida: "vecina-fachada",
                idPaletaElegida: "fachada-noche"));
        }

        // ---- ACTO 2: TORCER · SOBRECORRECCIÓN VS SOLTAR LA LÍNEA Y POSE ----

        /// <summary>
        /// La figura intenta corregir, recolgar o arrancar el cartel duplicado de una zona.
        /// Cada corrección produce más copias (hasta 4) y confunde a los habitantes.
        /// </summary>
        public ResultadoAccionBarrio FiguraCorrigeCartel(ZonaJuegoBarrio zona)
        {
            if (zona == ZonaJuegoBarrio.TallerPostal && !estado.tallerResuelto)
            {
                estado.vecesSobrecorregido++;
                estado.copiasTaller = Mathf.Min(MaximoCopiasSobrecorreccion, estado.copiasTaller + 1);
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.SobrecorreccionGeneraCopia,
                    ZonaJuegoBarrio.TallerPostal,
                    copiasVisibles: estado.copiasTaller));
            }

            if (zona == ZonaJuegoBarrio.Carnaval && !estado.folletoCarnavalDespejado && !estado.carnavalResuelto)
            {
                estado.vecesSobrecorregido++;
                estado.copiasCarnaval = Mathf.Min(MaximoCopiasSobrecorreccion, estado.copiasCarnaval + 1);
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.SobrecorreccionGeneraCopia,
                    ZonaJuegoBarrio.Carnaval,
                    copiasVisibles: estado.copiasCarnaval));
            }

            if (zona == ZonaJuegoBarrio.CasaPostal)
            {
                estado.vecesSobrecorregido++;
                lineaSueltaEnCasa = false;
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.CasaAtadaAbsorcion,
                    ZonaJuegoBarrio.CasaPostal,
                    copiasVisibles: 2));
            }

            return Registrar(new ResultadoAccionBarrio(TipoEventoBarrio.Ninguno, zona));
        }

        /// <summary>
        /// El eco de la Silueta llega a la marca de pose del Taller (o de la Casa) y choca con su propia copia impresa.
        /// </summary>
        public ResultadoAccionBarrio EcoOcupaPoseYChoca(ZonaJuegoBarrio zona)
        {
            if (zona == ZonaJuegoBarrio.TallerPostal && !estado.tallerResuelto)
            {
                estado.poseTallerChocada = true;
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.SiluetaOcupaPoseYChoca,
                    ZonaJuegoBarrio.TallerPostal,
                    copiasVisibles: estado.copiasTaller));
            }

            if (zona == ZonaJuegoBarrio.CasaPostal && !estado.copiaCasaDespejada)
            {
                estado.copiaCasaDespejada = true;
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.CasaCopiaDespejadaPorChoque,
                    ZonaJuegoBarrio.CasaPostal,
                    copiasVisibles: 0));
            }

            return Registrar(new ResultadoAccionBarrio(TipoEventoBarrio.Ninguno, zona));
        }

        /// <summary>
        /// La figura suelta la línea en el aire (acción clave de Dudar: dejar de insistir y dar sitio).
        /// - En el Taller: despeja las copias; si el eco ya chocó en la pose (o tras soltar dos veces / sin copias),
        ///   la vendedora retoma su bastidor y se rehace <c>relectura-postal</c>.
        /// - En el Carnaval (antes de despejar el folleto): retira todas las copias del folleto y abre el compás.
        /// - En la Casa de la Postal: deja la línea abierta esperando a que la figura se aparte hacia un uso.
        /// </summary>
        public ResultadoAccionBarrio FiguraSueltaLinea(ZonaJuegoBarrio zona, Vector3 posicionFigura)
        {
            if (zona == ZonaJuegoBarrio.TallerPostal && !estado.tallerResuelto)
            {
                if (!estado.poseTallerChocada && estado.copiasTaller > 0)
                {
                    // Soltar la línea siempre limpia copias acumuladas y deja despejado el taller para el eco o el cierre.
                    estado.copiasTaller = 0;
                    return Registrar(new ResultadoAccionBarrio(
                        TipoEventoBarrio.LineaSueltaDespejaCopias,
                        ZonaJuegoBarrio.TallerPostal,
                        copiasVisibles: 0));
                }

                // Si la Silueta ya ocupó la pose (o el jugador ya limpió las copias y vuelve a soltar sin insistir),
                // la vendedora toma el espacio libre y decide su encuadre: imposible atascarse.
                estado.poseTallerChocada = true;
                estado.copiasTaller = 0;
                estado.tallerResuelto = true;
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.TallerResuelto,
                    ZonaJuegoBarrio.TallerPostal,
                    copiasVisibles: 0,
                    idSignoRehecho: IdSignoTaller,
                    idPersonaElegida: "vendedora-barrio",
                    idPaletaElegida: "postal-noche"));
            }

            if (zona == ZonaJuegoBarrio.Carnaval && !estado.carnavalResuelto && !estado.folletoCarnavalDespejado)
            {
                estado.folletoCarnavalDespejado = true;
                estado.copiasCarnaval = 0;
                mascaraPulsosCompasActual = 0;
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.CarnavalFolletoDespejado,
                    ZonaJuegoBarrio.Carnaval,
                    copiasVisibles: 0));
            }

            if (zona == ZonaJuegoBarrio.CasaPostal && (CasaDesbloqueada || estado.casaResuelta))
            {
                estado.copiaCasaDespejada = true;
                lineaSueltaEnCasa = true;
                origenLineaSueltaCasa = posicionFigura;
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.CasaEsperandoApartarse,
                    ZonaJuegoBarrio.CasaPostal,
                    copiasVisibles: 0));
            }

            return Registrar(new ResultadoAccionBarrio(TipoEventoBarrio.Ninguno, zona));
        }

        // ---- ACTO 3: COMBINAR · EL CARNAVAL (RITMO CON HUECOS Y AUTONOMÍA) ----

        /// <summary>Devuelve la ronda activa del carnaval (0..2).</summary>
        public RondaCarnavalBarrio RondaCarnavalActual()
        {
            int idx = Mathf.Clamp(estado.rondasCarnavalCompletadas, 0, config.rondasCarnaval.Length - 1);
            return config.rondasCarnaval[idx];
        }

        /// <summary>Marca uno de los 4 pulsos (0..3) del compás actual del carnaval con la línea.</summary>
        public ResultadoAccionBarrio MarcarPulsoCarnaval(int indicePulso)
        {
            if (estado.carnavalResuelto || !estado.folletoCarnavalDespejado)
                return Registrar(new ResultadoAccionBarrio(TipoEventoBarrio.Ninguno, ZonaJuegoBarrio.Carnaval));

            int p = Mathf.Clamp(indicePulso, 0, ConfiguracionSemillaBarrio.PulsosPorCompas - 1);
            mascaraPulsosCompasActual |= (1 << p);
            return Registrar(new ResultadoAccionBarrio(TipoEventoBarrio.CarnavalPulsoMarcado, ZonaJuegoBarrio.Carnaval));
        }

        /// <summary>
        /// Cierra el compás de 4 tiempos actual del carnaval y evalúa qué hace la Silueta o la comparsa:
        /// - Si la figura llenó los 4 tiempos (0 huecos): la Silueta los copia todos y el compás NO avanza.
        /// - Si no marcó ningún pulso (0 marcas): nadie tiene compás al que responder (la gente espera tranquila).
        /// - Si marcó al menos 1 tiempo y dejó huecos (>= huecosMinimos): los 3 habitantes responden con
        ///   autonomía real (algunos completan a su manera o siguen de otro modo; otros esperan o se niegan),
        ///   la Silueta no tiene copia fija que imitar y el carnaval avanza una ronda!
        /// </summary>
        public ResultadoAccionBarrio CerrarCompasCarnaval()
        {
            if (estado.carnavalResuelto || !estado.folletoCarnavalDespejado)
                return Registrar(new ResultadoAccionBarrio(TipoEventoBarrio.Ninguno, ZonaJuegoBarrio.Carnaval));

            int marcados = ContarBits(mascaraPulsosCompasActual, ConfiguracionSemillaBarrio.PulsosPorCompas);
            int huecos = ConfiguracionSemillaBarrio.PulsosPorCompas - marcados;
            mascaraPulsosCompasActual = 0;
            compasesIntentadosEnRonda++;

            RondaCarnavalBarrio ronda = RondaCarnavalActual();

            // 1. Llenar todos los tiempos (0 huecos) -> la Silueta los copia enteros.
            if (huecos == 0)
            {
                estado.vecesCarnavalCopiado++;
                var compasCopiado = new ResultadoCompasCarnaval(
                    copiadoPorSilueta: true,
                    compasVivoAvanza: false,
                    pulsosMarcados: marcados,
                    huecosDejados: 0,
                    rA: RespuestaAutonomaCarnaval.Esperar,
                    rB: RespuestaAutonomaCarnaval.Esperar,
                    rC: RespuestaAutonomaCarnaval.Esperar,
                    rondasCompletadas: estado.rondasCarnavalCompletadas,
                    carnavalTerminado: false);
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.CarnavalLlenoCopiadoPorSilueta,
                    ZonaJuegoBarrio.Carnaval,
                    copiasVisibles: 1,
                    tieneCompas: true,
                    compas: compasCopiado));
            }

            // 2. Silencio completo sin marcar un inicio -> la gente espera sin castigo.
            if (marcados == 0)
            {
                vioEsperarEnCarnaval = true;
                var compasSilencio = new ResultadoCompasCarnaval(
                    copiadoPorSilueta: false,
                    compasVivoAvanza: false,
                    pulsosMarcados: 0,
                    huecosDejados: huecos,
                    rA: RespuestaAutonomaCarnaval.Esperar,
                    rB: RespuestaAutonomaCarnaval.Esperar,
                    rC: RespuestaAutonomaCarnaval.Esperar,
                    rondasCompletadas: estado.rondasCarnavalCompletadas,
                    carnavalTerminado: false);
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.CarnavalHuecoConAutonomia,
                    ZonaJuegoBarrio.Carnaval,
                    tieneCompas: true,
                    compas: compasSilencio));
            }

            // 3. Quedaron pocos huecos para la ronda (p. ej. 3 de 4 cuando pide 2): alguien se niega, pero
            //    nunca bloquea (muestra rechazo autónomo y al siguiente intento con 2 huecos entra la comparsa).
            if (huecos < ronda.huecosMinimos)
            {
                vioNegarseEnCarnaval = true;
                vioEsperarEnCarnaval = true;
                var compasApretado = new ResultadoCompasCarnaval(
                    copiadoPorSilueta: false,
                    compasVivoAvanza: false,
                    pulsosMarcados: marcados,
                    huecosDejados: huecos,
                    rA: RespuestaAutonomaCarnaval.Negarse,
                    rB: RespuestaAutonomaCarnaval.Esperar,
                    rC: RespuestaAutonomaCarnaval.Negarse,
                    rondasCompletadas: estado.rondasCarnavalCompletadas,
                    carnavalTerminado: false);
                return Registrar(new ResultadoAccionBarrio(
                    TipoEventoBarrio.CarnavalHuecoConAutonomia,
                    ZonaJuegoBarrio.Carnaval,
                    tieneCompas: true,
                    compas: compasApretado));
            }

            // 4. Ritmo abierto con huecos suficientes: cada habitante responde a su manera!
            // Variamos levemente las respuestas si el jugador repite compases, manteniendo siempre
            // autonomía (unos continúan o varían, alguien espera o se niega).
            RespuestaAutonomaCarnaval rA = ronda.respuestaVecinoA;
            RespuestaAutonomaCarnaval rB = ronda.respuestaVecinoB;
            RespuestaAutonomaCarnaval rC = ronda.respuestaVecinoC;

            RegistrarActitudesObservadas(rA, rB, rC);

            estado.rondasCarnavalCompletadas++;
            compasesIntentadosEnRonda = 0;
            bool terminado = estado.rondasCarnavalCompletadas >= ConfiguracionSemillaBarrio.TotalRondasCarnaval;
            if (terminado)
                estado.carnavalResuelto = true;

            var compasVivo = new ResultadoCompasCarnaval(
                copiadoPorSilueta: false,
                compasVivoAvanza: true,
                pulsosMarcados: marcados,
                huecosDejados: huecos,
                rA: rA,
                rB: rB,
                rC: rC,
                rondasCompletadas: estado.rondasCarnavalCompletadas,
                carnavalTerminado: terminado);

            return Registrar(new ResultadoAccionBarrio(
                terminado ? TipoEventoBarrio.CarnavalResuelto : TipoEventoBarrio.CarnavalHuecoConAutonomia,
                ZonaJuegoBarrio.Carnaval,
                copiasVisibles: 0,
                idSignoRehecho: terminado ? IdSignoCarnaval : string.Empty,
                idPersonaElegida: terminado ? "comparsa-improvisa" : string.Empty,
                idPaletaElegida: terminado ? "carnaval-libre" : string.Empty,
                tieneCompas: true,
                compas: compasVivo));
        }

        // ---- CIERRE: LA CASA DE LA POSTAL (LAS DOS NOCHES) ----

        /// <summary>
        /// Evalúa si la figura, tras soltar la línea frente a la Casa de la Postal, se ha apartado
        /// lo suficiente hacia el oeste (quienes la habitan) o hacia el este (la fiesta que la cruza).
        /// Quedarse cerca no castiga ni resuelve.
        /// </summary>
        public ResultadoAccionBarrio ActualizarApartarseEnCasa(Vector3 posicionFigura, Vector3 centroCasaMundo)
        {
            if (!lineaSueltaEnCasa)
                return new ResultadoAccionBarrio(TipoEventoBarrio.Ninguno, ZonaJuegoBarrio.CasaPostal);

            Vector2 deltaOrigen = new(posicionFigura.x - origenLineaSueltaCasa.x, posicionFigura.z - origenLineaSueltaCasa.z);
            if (deltaOrigen.magnitude < DistanciaMinimaApartarseCasa)
                return new ResultadoAccionBarrio(TipoEventoBarrio.Ninguno, ZonaJuegoBarrio.CasaPostal);

            // Oeste (-X respecto al portal de la casa en X=8) = quienes la habitan; Este (+X) = la fiesta.
            // (Coincide con ConstruirMundo5.Datos.cs: ladoApartarse = -1 para habitantes, +1 para fiesta.)
            float dxDesdeOrigen = posicionFigura.x - origenLineaSueltaCasa.x;
            float dxDesdeCentro = posicionFigura.x - centroCasaMundo.x;
            int lado = Mathf.Abs(dxDesdeOrigen) >= 0.45f
                ? (dxDesdeOrigen < 0f ? -1 : 1)
                : (dxDesdeCentro < 0f ? -1 : 1);

            lineaSueltaEnCasa = false;
            estado.casaResuelta = true;
            estado.copiaCasaDespejada = true;

            bool esFiesta = lado > 0;
            string idPersona = esFiesta ? IdUsoFiesta : IdUsoHabitantes;
            string idPaleta = esFiesta ? PaletaFiesta : PaletaHabitantes;
            estado.idPersonaCasa = idPersona;

            return Registrar(new ResultadoAccionBarrio(
                esFiesta ? TipoEventoBarrio.CasaResueltaFiesta : TipoEventoBarrio.CasaResueltaHabitantes,
                ZonaJuegoBarrio.CasaPostal,
                copiasVisibles: 0,
                idSignoRehecho: IdSignoCasa,
                idPersonaElegida: idPersona,
                idPaletaElegida: idPaleta));
        }

        public void CancelarEsperaCasa() => lineaSueltaEnCasa = false;

        // ---- TARJETA DE OBJETIVO (DICE QUÉ FALTA, NUNCA DÓNDE ESTÁ) ----

        /// <summary>
        /// Devuelve la clave de texto actual para la tarjeta de objetivo: describe qué pasa o qué falta
        /// según la situación actual y la zona donde camina la figura, nunca coordenadas ni direcciones.
        /// </summary>
        public string CalcularClaveAhora(ZonaJuegoBarrio zonaActual, bool silencioProlongado)
        {
            if (Terminado)
            {
                bool faltaVisitaOpcional = !estado.carnavalResuelto || !estado.tallerResuelto;
                return faltaVisitaOpcional ? "barrio.ahora.salida_opcional" : "barrio.ahora.salida";
            }

            // Acto 1: Enseñar el patio del eco.
            if (!estado.umbralResuelto)
            {
                if (ecoSosteniendoPlacaA) return "barrio.ahora.patio_abierto";
                if (placaAMarcadaPorFigura) return "barrio.ahora.patio_cruzar";
                if (estado.vecesPatioDevuelto > 0 || silencioProlongado) return config.claveRumorPatio;
                return "barrio.ahora.patio_eco";
            }

            // Si está en una zona concreta sin resolver, responde a lo que está ocurriendo allí.
            if (zonaActual == ZonaJuegoBarrio.Carnaval && !estado.carnavalResuelto)
            {
                if (!estado.folletoCarnavalDespejado)
                {
                    if (estado.copiasCarnaval > 1) return "barrio.ahora.copias_soltar";
                    return "barrio.ahora.carnaval_folleto";
                }
                if (estado.vecesCarnavalCopiado > 0) return "barrio.ahora.carnaval_huecos";
                return silencioProlongado ? config.claveRumorCarnaval : "barrio.ahora.carnaval_ritmo";
            }

            if (zonaActual == ZonaJuegoBarrio.TallerPostal && !estado.tallerResuelto)
            {
                if (estado.copiasTaller > config.copiasInicialesTaller) return "barrio.ahora.copias_soltar";
                if (estado.poseTallerChocada) return "barrio.ahora.taller_soltar";
                return silencioProlongado ? config.claveRumorTaller : "barrio.ahora.taller_pose";
            }

            if (zonaActual == ZonaJuegoBarrio.CasaPostal)
            {
                if (!CasaDesbloqueada) return "barrio.ahora.casa_espera_barrio";
                if (lineaSueltaEnCasa) return "barrio.ahora.casa_apartarse";
                return "barrio.ahora.casa_soltar";
            }

            // En la calle general, separa el trayecto necesario de la visita opcional sin decir dónde está.
            if (!CasaDesbloqueada)
                return silencioProlongado ? config.claveRumorCarnaval : "barrio.ahora.carnaval_ritmo";
            if (lineaSueltaEnCasa)
                return "barrio.ahora.casa_apartarse";
            if (!estado.carnavalResuelto || !estado.tallerResuelto)
                return "barrio.ahora.casa_abierta_opcional";
            return "barrio.ahora.casa_soltar";
        }

        void RegistrarActitudesObservadas(RespuestaAutonomaCarnaval a, RespuestaAutonomaCarnaval b, RespuestaAutonomaCarnaval c)
        {
            if (a == RespuestaAutonomaCarnaval.Esperar || b == RespuestaAutonomaCarnaval.Esperar || c == RespuestaAutonomaCarnaval.Esperar)
                vioEsperarEnCarnaval = true;
            if (a == RespuestaAutonomaCarnaval.Negarse || b == RespuestaAutonomaCarnaval.Negarse || c == RespuestaAutonomaCarnaval.Negarse)
                vioNegarseEnCarnaval = true;
            if (a == RespuestaAutonomaCarnaval.SeguirDeOtroModo || b == RespuestaAutonomaCarnaval.SeguirDeOtroModo || c == RespuestaAutonomaCarnaval.SeguirDeOtroModo)
                vioSeguirDeOtroModoEnCarnaval = true;
        }

        ResultadoAccionBarrio Registrar(ResultadoAccionBarrio r)
        {
            ultimoEvento = r.Evento;
            return r;
        }

        static int ContarBits(int mascara, int cantidad)
        {
            int c = 0;
            for (int i = 0; i < cantidad; i++)
                if ((mascara & (1 << i)) != 0) c++;
            return c;
        }
    }
}
