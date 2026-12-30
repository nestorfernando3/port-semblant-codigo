using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mundos
{
    public enum ActoPasaje
    {
        Acto1Escaparate = 1,
        Acto2GaleriaSilueta = 2,
        Acto3PostalRevelador = 3,
        Completado = 4,
    }

    public enum TipoEscenaErrorPasaje
    {
        Ninguna = 0,
        TranseunteFotografiaCristal = 1,
        SiluetaRecortaCuadro = 2,
        TazaVaciaExotique = 3,
        TripodeVacioSinFotografo = 4,
        GenteFotografiaPostalVacia = 5,
        RastroFalsoImpreso = 6,
    }

    public enum MotivoFalloPasaje
    {
        Ninguno = 0,
        SinSignoEnFoco = 1,
        FaltaReflejoOBastidor = 2,
        FaltaElementoTaza = 3,
        RecortadoPorSilueta = 4,
        FaltaQuienFotografia = 5,
        FaltaElementoPostal = 6,
        FaltaElementoRelectura = 7,
    }

    public readonly struct ElementoCuadroPasaje
    {
        public readonly string Id;
        public readonly Vector2 PosicionXZ;
        public readonly float Radio;
        public readonly bool EsCeboImpreso;

        public ElementoCuadroPasaje(string id, Vector2 posicionXZ, float radio = 0.55f, bool esCeboImpreso = false)
        {
            Id = id;
            PosicionXZ = posicionXZ;
            Radio = radio;
            EsCeboImpreso = esCeboImpreso;
        }
    }

    public readonly struct ResultadoTomaPasaje
    {
        public readonly bool Exito;
        public readonly string IdSigno;
        public readonly string IdPersonaUso;
        public readonly string IdForma;
        public readonly string IdPaleta;
        public readonly bool DisparaPostalDesmontable;
        public readonly MotivoFalloPasaje MotivoFallo;
        public readonly TipoEscenaErrorPasaje EscenaError;
        public readonly string[] Faltantes;
        public readonly string[] RecortadosPorSilueta;
        public readonly string ClaveAvisoError;

        public ResultadoTomaPasaje(
            bool exito,
            string idSigno,
            string idPersonaUso,
            string idForma,
            string idPaleta,
            bool disparaPostalDesmontable,
            MotivoFalloPasaje motivoFallo,
            TipoEscenaErrorPasaje escenaError,
            string[] faltantes,
            string[] recortadosPorSilueta,
            string claveAvisoError)
        {
            Exito = exito;
            IdSigno = idSigno;
            IdPersonaUso = idPersonaUso;
            IdForma = idForma;
            IdPaleta = idPaleta;
            DisparaPostalDesmontable = disparaPostalDesmontable;
            MotivoFallo = motivoFallo;
            EscenaError = escenaError;
            Faltantes = faltantes ?? Array.Empty<string>();
            RecortadosPorSilueta = recortadosPorSilueta ?? Array.Empty<string>();
            ClaveAvisoError = claveAvisoError ?? string.Empty;
        }
    }

    /// <summary>
    /// Estado serializable del juego de El Pasaje. Compatible con JsonUtility y
    /// diseñado para sumarse al guardado sin romper partidas de v1.0.0.
    /// </summary>
    [Serializable]
    public sealed class EstadoJuegoPasajeGuardado
    {
        public int version = 1;
        public int semilla;
        public bool umbralEscaparateHecho;
        public bool tazaExotiqueHecha;
        public bool fotografoEncontrado;
        public bool fotografoEnTripode;
        public bool trampaReveladorVista;
        public int indiceHuellaRevelador = -1;
        public bool postalVendedoraHecha;
        public string usoPostalElegido = string.Empty;
        public bool relecturaToldoHecha;
        public int intentosFallidos;
    }

    /// <summary>
    /// Lógica pura y completa de «Lo que no sale en la postal» (Mundo 3: El Pasaje, Desmontar):
    /// progresión en tres actos: Enseñar (escaparate con reflejo), Torcer (la Silueta recorta el marco
    /// por un lado y hay que elegir qué dejar fuera) y Combinar/Cierre (mancha de revelador para hallar
    /// a quien fotografió y reunir en un cuadro a la vendedora, su carga, el telón y quien fotografió
    /// hasta desembocar en la postal desmontable aprobada con sus dos usos y paletas).
    /// </summary>
    public sealed class LogicaJuegoPasaje
    {
        public const string IdMundo = "mundo-3";
        public const string IdSignoUmbral = "umbral-escaparate";
        public const string IdSignoTaza = "taza-exotique";
        public const string IdSignoPostal = "postal-vendedora";
        public const string IdSignoRelectura = "relectura-toldo";

        public const string ClaveObjetivo = "pasaje.objetivo";
        public const string ClaveFraseSalida = "pasaje.frase_salida";
        public const int TotalHitosTarjeta = 4;

        readonly MarcoCaminablePasaje marco = new();
        readonly RastroReveladorPasaje revelador = new();

        ConfiguracionPartidaPasaje config;
        bool umbralHecho;
        bool tazaHecha;
        bool postalHecha;
        bool relecturaHecha;
        string usoPostalElegido = string.Empty;
        int intentosFallidos;
        string ultimaClaveError = string.Empty;
        float tiempoErrorVisible;

        // Métricas de respuesta del mundo (control <= 20 s).
        float tiempoDesdeUltimaRespuesta;
        float mayorTramoSinRespuesta;
        float tiempoSinAvance;

        public MarcoCaminablePasaje Marco => marco;
        public RastroReveladorPasaje Revelador => revelador;
        public ConfiguracionPartidaPasaje Configuracion => config;

        public bool UmbralHecho => umbralHecho;
        public bool TazaHecha => tazaHecha;
        public bool FotografoEncontrado => revelador.FotografoEncontrado;
        public bool FotografoEnTripode => revelador.FotografoEnTripode;
        public bool PostalHecha => postalHecha;
        public bool RelecturaHecha => relecturaHecha;
        public string UsoPostalElegido => usoPostalElegido;
        public int IntentosFallidos => intentosFallidos;
        public float TiempoDesdeUltimaRespuesta => tiempoDesdeUltimaRespuesta;
        public float MayorTramoSinRespuesta => mayorTramoSinRespuesta;
        public float TiempoSinAvance => tiempoSinAvance;

        public bool SiluetaActiva => umbralHecho && !postalHecha;
        public bool Terminado => postalHecha;

        public int HitosHechos =>
            (umbralHecho ? 1 : 0) +
            (tazaHecha ? 1 : 0) +
            (revelador.FotografoEnTripode ? 1 : 0) +
            (postalHecha ? 1 : 0);

        public ActoPasaje ActoActual
        {
            get
            {
                if (postalHecha) return ActoPasaje.Completado;
                if (!umbralHecho) return ActoPasaje.Acto1Escaparate;
                if (!tazaHecha) return ActoPasaje.Acto2GaleriaSilueta;
                return ActoPasaje.Acto3PostalRevelador;
            }
        }

        public LogicaJuegoPasaje(int semilla = SemillaYVariacionPasaje.SemillaPorDefecto)
        {
            IniciarNuevaPartida(semilla);
        }

        public void IniciarNuevaPartida(int semilla)
        {
            config = SemillaYVariacionPasaje.Generar(semilla);
            umbralHecho = false;
            tazaHecha = false;
            postalHecha = false;
            relecturaHecha = false;
            usoPostalElegido = string.Empty;
            intentosFallidos = 0;
            ultimaClaveError = string.Empty;
            tiempoErrorVisible = 0f;
            tiempoDesdeUltimaRespuesta = 0f;
            mayorTramoSinRespuesta = 0f;
            tiempoSinAvance = 0f;
            marco.Reiniciar(new Vector2(0f, 6f), Vector2.up, iniciarActivo: true);
            revelador.Configurar(config);
        }

        public void AvanzarRelojes(float dt)
        {
            dt = Mathf.Clamp(dt, 0f, 0.25f);
            tiempoDesdeUltimaRespuesta += dt;
            if (tiempoDesdeUltimaRespuesta > mayorTramoSinRespuesta)
                mayorTramoSinRespuesta = tiempoDesdeUltimaRespuesta;
            tiempoSinAvance += dt;

            if (tiempoErrorVisible > 0f)
            {
                tiempoErrorVisible = Mathf.Max(0f, tiempoErrorVisible - dt);
                if (tiempoErrorVisible <= 0f) ultimaClaveError = string.Empty;
            }
        }

        public void RegistrarRespuestaDelMundo(bool conAvance)
        {
            tiempoDesdeUltimaRespuesta = 0f;
            if (conAvance) tiempoSinAvance = 0f;
        }

        /// <summary>
        /// Determina qué lado del marco recorta la Silueta según el acto y la zona de la galería.
        /// En el Acto 1 (caso seguro del escaparate) la Silueta nunca recorta.
        /// </summary>
        public LadoRecorteSilueta CalcularLadoRecorteActual(bool enRotondaPostal, bool alternadoPorReintento = false)
        {
            if (!SiluetaActiva) return LadoRecorteSilueta.Ninguno;
            LadoRecorteSilueta baseLado = enRotondaPostal ? config.LadoRecorteActo3 : config.LadoRecorteActo2;
            if (!alternadoPorReintento) return baseLado;
            return baseLado == LadoRecorteSilueta.Izquierda
                ? LadoRecorteSilueta.Derecha
                : LadoRecorteSilueta.Izquierda;
        }

        /// <summary>
        /// Evalúa una toma del marco caminable en el Escaparate (Acto 1: Enseñar).
        /// Reúne en el cuadro el reflejo de la trastienda, el bastidor oculto y quien limpia el cristal.
        /// </summary>
        public ResultadoTomaPasaje EvaluarEscaparate(IReadOnlyList<ElementoCuadroPasaje> elementos)
        {
            return EvaluarReunion(
                IdSignoUmbral,
                elementos,
                new[] { "parte-reflejo-trastienda", "parte-reflejo-bastidor", "quien-limpia-cristal" },
                idPersonaUso: "quien-limpia-cristal",
                idForma: "marco-ampliado",
                idPaleta: "escaparate",
                disparaPostal: false,
                motivoFallo: MotivoFalloPasaje.FaltaReflejoOBastidor,
                escenaError: TipoEscenaErrorPasaje.TranseunteFotografiaCristal,
                claveError: "pasaje.error.escaparate",
                exigirCeboFuera: false,
                alExito: () =>
                {
                    umbralHecho = true;
                    RegistrarRespuestaDelMundo(conAvance: true);
                });
        }

        /// <summary>
        /// Evalúa una toma del marco caminable en la taza «Exotique» (Acto 2: Torcer con recorte de Silueta).
        /// Exige reunir el lavado, el rotulista, el saco y quien lava tazas sin que la Silueta recorte ninguno.
        /// </summary>
        public ResultadoTomaPasaje EvaluarTazaExotique(IReadOnlyList<ElementoCuadroPasaje> elementos)
        {
            return EvaluarReunion(
                IdSignoTaza,
                elementos,
                new[] { "parte-lavado", "parte-rotulista", "saco-cafe-almacenes", "quien-lava-tazas" },
                idPersonaUso: "quien-lava-tazas",
                idForma: "saco",
                idPaleta: "taza-cafe",
                disparaPostal: false,
                motivoFallo: MotivoFalloPasaje.FaltaElementoTaza,
                escenaError: TipoEscenaErrorPasaje.TazaVaciaExotique,
                claveError: "pasaje.error.taza",
                exigirCeboFuera: false,
                alExito: () =>
                {
                    tazaHecha = true;
                    RegistrarRespuestaDelMundo(conAvance: true);
                });
        }

        /// <summary>
        /// Evalúa una toma del marco caminable en la rotonda de la postal clave (Acto 3: Combinar / Cierre).
        /// Exige que quien fotografió haya vuelto tras seguir la mancha de revelador, y reunir en un solo
        /// cuadro efectivo a la vendedora, su carga, el telón y quien fotografió.
        /// El uso elegido (`la-vendedora` o `taller-telon`) depende de hacia quién está centrado el encuadre
        /// (o del uso explícito si ya se eligió el otro en una relectura).
        /// </summary>
        public ResultadoTomaPasaje EvaluarPostalClave(
            IReadOnlyList<ElementoCuadroPasaje> elementos,
            Vector2 posVendedoraXZ,
            Vector2 posTallerXZ,
            string usoPreferidoOpcional = null)
        {
            if (!revelador.FotografoEnTripode)
            {
                intentosFallidos++;
                ultimaClaveError = "pasaje.error.falta_fotografo";
                tiempoErrorVisible = 5.5f;
                RegistrarRespuestaDelMundo(conAvance: false);
                return new ResultadoTomaPasaje(
                    exito: false,
                    idSigno: IdSignoPostal,
                    idPersonaUso: string.Empty,
                    idForma: string.Empty,
                    idPaleta: string.Empty,
                    disparaPostalDesmontable: false,
                    motivoFallo: MotivoFalloPasaje.FaltaQuienFotografia,
                    escenaError: TipoEscenaErrorPasaje.TripodeVacioSinFotografo,
                    faltantes: new[] { "parte-fotografo" },
                    recortadosPorSilueta: Array.Empty<string>(),
                    claveAvisoError: ultimaClaveError);
            }

            string idPersona = DeterminarUsoPostal(posVendedoraXZ, posTallerXZ, usoPreferidoOpcional);
            bool esTaller = idPersona == EscenaDePostal.IdTaller;
            string idForma = esTaller ? "telon" : "marco-ampliado";
            string idPaleta = esTaller ? "taller" : "vendedora";

            return EvaluarReunion(
                IdSignoPostal,
                elementos,
                new[] { "la-vendedora", "parte-carga", "parte-telon", "parte-fotografo" },
                idPersonaUso: idPersona,
                idForma: idForma,
                idPaleta: idPaleta,
                disparaPostal: true,
                motivoFallo: MotivoFalloPasaje.FaltaElementoPostal,
                escenaError: TipoEscenaErrorPasaje.GenteFotografiaPostalVacia,
                claveError: "pasaje.error.postal",
                exigirCeboFuera: false,
                alExito: () =>
                {
                    postalHecha = true;
                    usoPostalElegido = idPersona;
                    RegistrarRespuestaDelMundo(conAvance: true);
                });
        }

        /// <summary>
        /// Evalúa la relectura opcional del toldo del mercado desde el mirador este.
        /// </summary>
        public ResultadoTomaPasaje EvaluarRelecturaToldo(IReadOnlyList<ElementoCuadroPasaje> elementos)
        {
            return EvaluarReunion(
                IdSignoRelectura,
                elementos,
                new[] { "parte-costura-lona", "parte-brazo-hierro", "quien-cose-toldo" },
                idPersonaUso: "quien-cose-toldo",
                idForma: "franjas",
                idPaleta: "relectura-toldo",
                disparaPostal: false,
                motivoFallo: MotivoFalloPasaje.FaltaElementoRelectura,
                escenaError: TipoEscenaErrorPasaje.TranseunteFotografiaCristal,
                claveError: "pasaje.error.relectura",
                exigirCeboFuera: false,
                alExito: () =>
                {
                    relecturaHecha = true;
                    RegistrarRespuestaDelMundo(conAvance: true);
                });
        }

        /// <summary>
        /// Decide el uso de `postal-vendedora` según hacia quién se centra el marco caminable
        /// (o conserva la preferencia explícita). Permite cambiar al otro uso al releer.
        /// </summary>
        public string DeterminarUsoPostal(Vector2 posVendedoraXZ, Vector2 posTallerXZ, string usoPreferidoOpcional = null)
        {
            if (usoPreferidoOpcional == EscenaDePostal.IdVendedora || usoPreferidoOpcional == EscenaDePostal.IdTaller)
                return usoPreferidoOpcional;

            float dVend = (marco.CentroXZ - posVendedoraXZ).sqrMagnitude;
            float dTall = (marco.CentroXZ - posTallerXZ).sqrMagnitude;
            return dTall < dVend ? EscenaDePostal.IdTaller : EscenaDePostal.IdVendedora;
        }

        /// <summary>
        /// Clave de texto para la tarjeta de objetivo: dice qué falta o qué ocurrió, NUNCA dónde está.
        /// </summary>
        public string ObtenerClaveAhora()
        {
            if (!string.IsNullOrEmpty(ultimaClaveError) && tiempoErrorVisible > 0f)
                return ultimaClaveError;

            if (postalHecha) return ClaveFraseSalida;
            if (!umbralHecho) return "pasaje.ahora.escaparate";
            if (!tazaHecha)
            {
                if (marco.LadoRecorte != LadoRecorteSilueta.Ninguno)
                    return "pasaje.ahora.silueta_recorte";
                return "pasaje.ahora.taza";
            }

            if (!revelador.FotografoEnTripode)
            {
                if (revelador.FotografoEncontrado)
                    return "pasaje.ahora.fotografo_vuelve";
                if (revelador.TieneReveladorEnLinea)
                    return "pasaje.ahora.seguir_revelador";
                return "pasaje.ahora.buscar_revelador";
            }

            if (marco.LadoRecorte != LadoRecorteSilueta.Ninguno)
                return "pasaje.ahora.postal_silueta";
            return "pasaje.ahora.postal_reunir";
        }

        public void NotificarTrampaImpresaRevelador()
        {
            ultimaClaveError = "pasaje.error.rastro_falso";
            tiempoErrorVisible = 5.5f;
            RegistrarRespuestaDelMundo(conAvance: false);
        }

        public void SincronizarDesdeSignosRehechos(
            bool umbral, bool taza, bool postal, string usoPostal, bool relectura)
        {
            umbralHecho |= umbral;
            tazaHecha |= taza;
            if (postal)
            {
                postalHecha = true;
                revelador.MarcarFotografoEnTripode();
                if (!string.IsNullOrEmpty(usoPostal))
                    usoPostalElegido = usoPostal;
            }
            relecturaHecha |= relectura;
        }

        public EstadoJuegoPasajeGuardado ExportarEstado() => new()
        {
            version = 1,
            semilla = config != null ? config.Semilla : SemillaYVariacionPasaje.SemillaPorDefecto,
            umbralEscaparateHecho = umbralHecho,
            tazaExotiqueHecha = tazaHecha,
            fotografoEncontrado = revelador.FotografoEncontrado,
            fotografoEnTripode = revelador.FotografoEnTripode,
            trampaReveladorVista = revelador.TrampaDescubierta,
            indiceHuellaRevelador = revelador.MayorIndiceRealAlcanzado,
            postalVendedoraHecha = postalHecha,
            usoPostalElegido = usoPostalElegido ?? string.Empty,
            relecturaToldoHecha = relecturaHecha,
            intentosFallidos = intentosFallidos,
        };

        public string ExportarJson() => JsonUtility.ToJson(ExportarEstado());

        /// <summary>
        /// Restaura el estado guardado y reconcilia con los signos ya rehechos de una partida
        /// (incluidas partidas v1.0.0 donde <paramref name="datos"/> es nulo).
        /// </summary>
        public void ImportarEstado(
            EstadoJuegoPasajeGuardado datos,
            bool umbralRehecho = false,
            bool tazaRehecha = false,
            bool postalRehecha = false,
            string usoPostalGuardado = null,
            bool relecturaRehecha = false)
        {
            int semilla = (datos != null && datos.semilla != 0)
                ? datos.semilla
                : SemillaYVariacionPasaje.SemillaPorDefecto;

            config = SemillaYVariacionPasaje.Generar(semilla);
            revelador.Configurar(config);

            umbralHecho = (datos != null && datos.umbralEscaparateHecho) || umbralRehecho;
            tazaHecha = (datos != null && datos.tazaExotiqueHecha) || tazaRehecha;
            postalHecha = (datos != null && datos.postalVendedoraHecha) || postalRehecha;
            relecturaHecha = (datos != null && datos.relecturaToldoHecha) || relecturaRehecha;
            intentosFallidos = datos != null ? Math.Max(0, datos.intentosFallidos) : 0;

            usoPostalElegido = !string.IsNullOrEmpty(usoPostalGuardado)
                ? usoPostalGuardado
                : (datos != null ? datos.usoPostalElegido ?? string.Empty : string.Empty);

            bool fotoEnTripode = postalHecha || (datos != null && datos.fotografoEnTripode);
            bool fotoHallado = fotoEnTripode || (datos != null && datos.fotografoEncontrado);
            bool trampa = datos != null && datos.trampaReveladorVista;
            int idxHuella = datos != null ? datos.indiceHuellaRevelador : -1;
            revelador.RestaurarEstado(fotoHallado, fotoEnTripode, trampa, idxHuella);

            ultimaClaveError = string.Empty;
            tiempoErrorVisible = 0f;
        }

        public void ImportarJson(
            string json,
            bool umbralRehecho = false,
            bool tazaRehecha = false,
            bool postalRehecha = false,
            string usoPostalGuardado = null,
            bool relecturaRehecha = false)
        {
            EstadoJuegoPasajeGuardado datos = null;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try { datos = JsonUtility.FromJson<EstadoJuegoPasajeGuardado>(json); }
                catch (Exception) { datos = null; }
            }
            ImportarEstado(datos, umbralRehecho, tazaRehecha, postalRehecha, usoPostalGuardado, relecturaRehecha);
        }

        ResultadoTomaPasaje EvaluarReunion(
            string idSigno,
            IReadOnlyList<ElementoCuadroPasaje> elementos,
            string[] idsRequeridos,
            string idPersonaUso,
            string idForma,
            string idPaleta,
            bool disparaPostal,
            MotivoFalloPasaje motivoFallo,
            TipoEscenaErrorPasaje escenaError,
            string claveError,
            bool exigirCeboFuera,
            Action alExito)
        {
            var faltantes = new List<string>(idsRequeridos.Length);
            var recortados = new List<string>(idsRequeridos.Length);

            for (int i = 0; i < idsRequeridos.Length; i++)
            {
                string req = idsRequeridos[i];
                bool encontrado = false;
                EstadoEnMarcoPasaje estado = EstadoEnMarcoPasaje.Fuera;

                if (elementos != null)
                {
                    for (int k = 0; k < elementos.Count; k++)
                    {
                        if (elementos[k].Id != req) continue;
                        encontrado = true;
                        estado = marco.EvaluarPunto(elementos[k].PosicionXZ, elementos[k].Radio);
                        break;
                    }
                }

                if (!encontrado || estado == EstadoEnMarcoPasaje.Fuera)
                    faltantes.Add(req);
                else if (estado == EstadoEnMarcoPasaje.RecortadoPorSilueta)
                    recortados.Add(req);
            }

            if (exigirCeboFuera && elementos != null)
            {
                for (int k = 0; k < elementos.Count; k++)
                {
                    if (!elementos[k].EsCeboImpreso) continue;
                    if (marco.EvaluarPunto(elementos[k].PosicionXZ, elementos[k].Radio) == EstadoEnMarcoPasaje.DentroPostal)
                        faltantes.Add("cebo-dentro:" + elementos[k].Id);
                }
            }

            if (recortados.Count > 0)
            {
                intentosFallidos++;
                ultimaClaveError = "pasaje.error.silueta_recorte";
                tiempoErrorVisible = 5.0f;
                RegistrarRespuestaDelMundo(conAvance: false);
                return new ResultadoTomaPasaje(
                    exito: false,
                    idSigno: idSigno,
                    idPersonaUso: string.Empty,
                    idForma: string.Empty,
                    idPaleta: string.Empty,
                    disparaPostalDesmontable: false,
                    motivoFallo: MotivoFalloPasaje.RecortadoPorSilueta,
                    escenaError: TipoEscenaErrorPasaje.SiluetaRecortaCuadro,
                    faltantes: faltantes.ToArray(),
                    recortadosPorSilueta: recortados.ToArray(),
                    claveAvisoError: ultimaClaveError);
            }

            if (faltantes.Count > 0)
            {
                intentosFallidos++;
                ultimaClaveError = claveError;
                tiempoErrorVisible = 5.0f;
                RegistrarRespuestaDelMundo(conAvance: false);
                return new ResultadoTomaPasaje(
                    exito: false,
                    idSigno: idSigno,
                    idPersonaUso: string.Empty,
                    idForma: string.Empty,
                    idPaleta: string.Empty,
                    disparaPostalDesmontable: false,
                    motivoFallo: motivoFallo,
                    escenaError: escenaError,
                    faltantes: faltantes.ToArray(),
                    recortadosPorSilueta: Array.Empty<string>(),
                    claveAvisoError: ultimaClaveError);
            }

            ultimaClaveError = string.Empty;
            tiempoErrorVisible = 0f;
            alExito?.Invoke();

            return new ResultadoTomaPasaje(
                exito: true,
                idSigno: idSigno,
                idPersonaUso: idPersonaUso,
                idForma: idForma,
                idPaleta: idPaleta,
                disparaPostalDesmontable: disparaPostal,
                motivoFallo: MotivoFalloPasaje.Ninguno,
                escenaError: TipoEscenaErrorPasaje.Ninguna,
                faltantes: Array.Empty<string>(),
                recortadosPorSilueta: Array.Empty<string>(),
                claveAvisoError: string.Empty);
        }
    }
}
