using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mundo4
{
    public readonly struct ResultadoInvitacion
    {
        public readonly bool Aceptada;
        public readonly bool YaEnGrupo;
        public readonly MotivoEscenaError MotivoError;
        public readonly string ClaveMensaje;

        public ResultadoInvitacion(bool aceptada, bool yaEnGrupo, MotivoEscenaError motivoError, string claveMensaje)
        {
            Aceptada = aceptada;
            YaEnGrupo = yaEnGrupo;
            MotivoError = motivoError;
            ClaveMensaje = claveMensaje ?? string.Empty;
        }
    }

    public readonly struct ResultadoPresentacion
    {
        public readonly bool SignoCompletado;
        public readonly bool VocesAsentadas;
        public readonly int CantidadAsentadas;
        public readonly MotivoEscenaError MotivoError;
        public readonly string ClaveMensaje;

        public ResultadoPresentacion(bool signoCompletado, bool vocesAsentadas, int cantidadAsentadas, MotivoEscenaError motivoError, string claveMensaje)
        {
            SignoCompletado = signoCompletado;
            VocesAsentadas = vocesAsentadas;
            CantidadAsentadas = cantidadAsentadas;
            MotivoError = motivoError;
            ClaveMensaje = claveMensaje ?? string.Empty;
        }
    }

    public readonly struct ResultadoPasoSuelo
    {
        public readonly bool TrazoPintado;
        public readonly int FirmasSiluetaCubiertas;
        public readonly MotivoEscenaError MotivoError;
        public readonly NombreEnDisputa NombrePintado;

        public ResultadoPasoSuelo(bool trazoPintado, int firmasCubiertas, MotivoEscenaError motivoError, NombreEnDisputa nombrePintado)
        {
            TrazoPintado = trazoPintado;
            FirmasSiluetaCubiertas = firmasCubiertas;
            MotivoError = motivoError;
            NombrePintado = nombrePintado;
        }
    }

    /// <summary>
    /// Motor puro del juego callejero de Ciudad Alta («¿Quién le puso ese nombre?», verbo Disputar).
    /// No depende de MonoBehaviour ni de contratos externos: gestiona invitaciones con la línea,
    /// motivaciones distintas por semilla, fila caminante, pintura del nombre en el suelo,
    /// competencia de voces distintas frente a firmas idénticas de la Silueta, reunión de dos grupos
    /// en la plaza sin borrar a ninguno, escenas explicativas al equivocarse, dos usos del signo clave
    /// y serialización completa.
    /// </summary>
    public sealed class LogicaJuegoCiudadAlta
    {
        public const int TotalHitosPrincipales = 3;
        public const float UmbralVelocidadPausada = 1.35f;
        public const float DuracionPausaRequerida = 0.85f;
        public const float DistanciaPasoPintura = 1.60f;
        public const float RadioCoberturaFirma = 2.80f;
        public const float IntervaloFirmaSilueta = 5.50f;
        public const float DuracionPausaSilueta = 7.50f;
        public const int MaxFirmasImpresas = 10;
        public const int MaxTrazosSuelo = 48;
        public const int VocesPorGrupoPlaza = 2;

        // Zonas lógicas de la Plaza Alta para detectar intento de borrar el suelo del otro grupo.
        // Oeste (+X en local de la estela, X < -2 en mundo) = Port-Semblant / Biblioteca.
        // Este (-X en local de la estela, X > +2 en mundo) = La Otra Orilla / Quiosco.
        public const float ZMinPlaza = 98.0f;
        public const float ZMaxPlaza = 123.5f;
        public const float LimiteXOestePlaza = -1.5f;
        public const float LimiteXEstePlaza = 1.5f;

        readonly List<FichaVozCiudadAlta> voces = new(12);
        readonly Dictionary<string, FichaVozCiudadAlta> vocesPorId = new(StringComparer.Ordinal);
        readonly List<string> grupoCaminante = new(8);
        readonly HashSet<string> referenciasTocadas = new(StringComparer.Ordinal);
        readonly HashSet<string> cartelesDespejados = new(StringComparer.Ordinal);
        readonly List<TrazoSueloCiudadAlta> trazosSuelo = new(MaxTrazosSuelo);

        int semilla;
        int siguienteIdTrazo = 1;
        int indiceAlternanciaNombre;
        bool tieneUltimoPaso;
        float ultimoPasoX;
        float ultimoPasoZ;

        bool bancoRehecho;
        bool gruaRehecha;
        bool plazaRehecha;
        bool cajaRehecha;
        UsoNombreCiudad usoNombreCiudad = UsoNombreCiudad.Ninguno;
        bool cajaGemelaDistinguida;

        bool siluetaActiva;
        float relojFirmaSilueta;
        float tiempoSiluetaPausada;
        int firmasImpresasSilueta;

        float tiempoJuego;
        float tiempoUltimaRespuesta;
        float tiempoUltimoAvance;
        float mayorTramoSinRespuesta;
        int escenasDeErrorEmitidas;
        EscenaErrorCiudadAlta ultimaEscenaError;

        public event Action<FichaVozCiudadAlta> AlSumarseVoz;
        public event Action<EscenaErrorCiudadAlta> AlOcurrirEscenaError;
        public event Action<TrazoSueloCiudadAlta> AlPintarSuelo;
        public event Action<TrazoSueloCiudadAlta> AlImprimirFirmaSilueta;
        public event Action<string> AlDespejarCartel;
        public event Action<string> AlTocarReferencia;
        public event Action<string> AlListoSigno;
        public event Action<UsoNombreCiudad> AlElegirUsoPlaza;
        public event Action AlCambiarEstado;

        public int Semilla => semilla;
        public IReadOnlyList<FichaVozCiudadAlta> Voces => voces;
        public IReadOnlyList<string> GrupoCaminante => grupoCaminante;
        public IReadOnlyList<TrazoSueloCiudadAlta> TrazosSuelo => trazosSuelo;
        public EscenaErrorCiudadAlta UltimaEscenaError => ultimaEscenaError;

        public bool BancoRehecho => bancoRehecho;
        public bool GruaRehecha => gruaRehecha;
        public bool PlazaRehecha => plazaRehecha;
        public bool CajaRehecha => cajaRehecha;
        public UsoNombreCiudad UsoPlazaElegido => usoNombreCiudad;
        public bool CajaGemelaDistinguida => cajaGemelaDistinguida;

        public bool SiluetaActiva => siluetaActiva;
        public bool SiluetaPausada => tiempoSiluetaPausada > 0.01f;
        public int FirmasImpresasSilueta => firmasImpresasSilueta;
        public int VocesDistintasSilueta => firmasImpresasSilueta > 0 ? 1 : 0;

        public float TiempoJuego => tiempoJuego;
        public float TiempoDesdeUltimaRespuesta => Mathf.Max(0f, tiempoJuego - tiempoUltimaRespuesta);
        public float TiempoSinAvance => Mathf.Max(0f, tiempoJuego - tiempoUltimoAvance);
        public float MayorTramoSinRespuesta => Mathf.Max(mayorTramoSinRespuesta, TiempoDesdeUltimaRespuesta);
        public int EscenasDeErrorEmitidas => escenasDeErrorEmitidas;

        public int Hechos => (bancoRehecho ? 1 : 0) + (gruaRehecha ? 1 : 0) + (plazaRehecha ? 1 : 0);
        public int Total => TotalHitosPrincipales;
        public bool Terminado => plazaRehecha;

        public ActoCiudadAlta ActoActual
        {
            get
            {
                if (plazaRehecha) return ActoCiudadAlta.OficinaYBalcon;
                if (!bancoRehecho) return ActoCiudadAlta.BancoUmbral;
                if (!gruaRehecha) return ActoCiudadAlta.GruaDesarrollo;
                return ActoCiudadAlta.PlazaDisputa;
            }
        }

        public int CantidadVocesEnGrupo => ContarVocesDistintasEnGrupo();

        public int VocesSosteniendoPortSemblant => ContarVocesEnEstado(IdsCiudadAlta.SignoClaveNombreCiudad, NombreEnDisputa.PortSemblant, EstadoVozHabitante.SosteniendoEnDestino);
        public int VocesSosteniendoLaOtraOrilla => ContarVocesEnEstado(IdsCiudadAlta.SignoClaveNombreCiudad, NombreEnDisputa.LaOtraOrilla, EstadoVozHabitante.SosteniendoEnDestino);

        public bool DosGruposReunidosEnPlaza =>
            plazaRehecha ||
            (VocesSosteniendoPortSemblant >= VocesPorGrupoPlaza &&
             VocesSosteniendoLaOtraOrilla >= VocesPorGrupoPlaza &&
             EvaluarCompetenciaVocesVsFirmas(VocesSosteniendoPortSemblant + VocesSosteniendoLaOtraOrilla, firmasImpresasSilueta));

        public LogicaJuegoCiudadAlta(int semillaInicial = 4201)
        {
            ReiniciarConSemilla(semillaInicial);
        }

        public void ReiniciarConSemilla(int nuevaSemilla)
        {
            semilla = nuevaSemilla == 0 ? 4201 : nuevaSemilla;
            voces.Clear();
            vocesPorId.Clear();
            grupoCaminante.Clear();
            referenciasTocadas.Clear();
            cartelesDespejados.Clear();
            trazosSuelo.Clear();

            siguienteIdTrazo = 1;
            indiceAlternanciaNombre = 0;
            tieneUltimoPaso = false;
            bancoRehecho = false;
            gruaRehecha = false;
            plazaRehecha = false;
            cajaRehecha = false;
            usoNombreCiudad = UsoNombreCiudad.Ninguno;
            cajaGemelaDistinguida = false;
            siluetaActiva = false;
            relojFirmaSilueta = 0f;
            tiempoSiluetaPausada = 0f;
            firmasImpresasSilueta = 0;
            tiempoJuego = 0f;
            tiempoUltimaRespuesta = 0f;
            tiempoUltimoAvance = 0f;
            mayorTramoSinRespuesta = 0f;
            escenasDeErrorEmitidas = 0;
            ultimaEscenaError = null;

            List<FichaVozCiudadAlta> plan = GeneradorVariacionCiudadAlta.ConstruirPlanParaSemilla(semilla);
            for (int i = 0; i < plan.Count; i++)
            {
                FichaVozCiudadAlta f = plan[i];
                voces.Add(f);
                vocesPorId[f.idPersona] = f;
            }
            AlCambiarEstado?.Invoke();
        }

        /// <summary>
        /// Sincroniza con signos ya rehechos en una partida previa (compatibilidad v1.0.0 / réplicas).
        /// </summary>
        public void SincronizarDesdeSignosGuardados(
            bool umbralBanco, bool desarrolloGrua, bool clavePlaza, bool relecturaCaja, UsoNombreCiudad usoClave)
        {
            if (umbralBanco)
            {
                bancoRehecho = true;
                AsentarTodasLasVocesDeSigno(IdsCiudadAlta.SignoUmbralBanco);
            }
            if (desarrolloGrua)
            {
                gruaRehecha = true;
                cajaGemelaDistinguida = true;
                AsentarTodasLasVocesDeSigno(IdsCiudadAlta.SignoDesarrolloGrua);
            }
            if (clavePlaza)
            {
                plazaRehecha = true;
                usoNombreCiudad = usoClave;
                AsentarTodasLasVocesDeSigno(IdsCiudadAlta.SignoClaveNombreCiudad);
                siluetaActiva = false;
            }
            else if (bancoRehecho)
            {
                siluetaActiva = true;
            }
            if (relecturaCaja)
            {
                cajaRehecha = true;
                AsentarTodasLasVocesDeSigno(IdsCiudadAlta.SignoRelecturaCaja);
            }
            AlCambiarEstado?.Invoke();
        }

        public FichaVozCiudadAlta BuscarVoz(string idPersona) =>
            !string.IsNullOrEmpty(idPersona) && vocesPorId.TryGetValue(idPersona, out FichaVozCiudadAlta f) ? f : null;

        public bool ReferenciaEstaTocada(string idReferencia) =>
            !string.IsNullOrEmpty(idReferencia) && referenciasTocadas.Contains(idReferencia);

        public bool CartelEstaDespejado(string idCartel) =>
            !string.IsNullOrEmpty(idCartel) && cartelesDespejados.Contains(idCartel);

        /// <summary>
        /// Regla temática central de Ciudad Alta:
        /// NO gana quien reúne más firmas idénticas, sino quien reúne voces distintas.
        /// La Silueta puede apilar cualquier cantidad de firmas idénticas (1 sola voz clonada);
        /// a partir de 2 voces distintas el grupo humano supera las firmas idénticas.
        /// </summary>
        public static bool EvaluarCompetenciaVocesVsFirmas(int vocesDistintasGrupo, int firmasIdSilueta)
        {
            if (vocesDistintasGrupo <= 0) return false;
            if (firmasIdSilueta <= 0) return true;
            return vocesDistintasGrupo >= 2;
        }

        /// <summary>Permite invitar con la línea a un habitante evaluando su motivación propia.</summary>
        public ResultadoInvitacion IntentarInvitarVoz(string idPersona, float velocidadFigura, bool reducirMovimiento = false)
        {
            FichaVozCiudadAlta ficha = BuscarVoz(idPersona);
            if (ficha == null)
                return new ResultadoInvitacion(false, false, MotivoEscenaError.Ninguno, string.Empty);

            if (ficha.estado == EstadoVozHabitante.Siguiendo || ficha.estado == EstadoVozHabitante.SosteniendoEnDestino)
            {
                RegistrarRespuesta();
                return new ResultadoInvitacion(true, true, MotivoEscenaError.Ninguno, ClaveVozDiciendoNombre(ficha.nombreQueDice));
            }

            if (!CumpleRazonDeSuma(ficha, velocidadFigura, reducirMovimiento, out MotivoEscenaError motivo, out string claveError))
            {
                EmitirError(motivo, ficha.idPersona, ficha.idSigno, claveError);
                return new ResultadoInvitacion(false, false, motivo, claveError);
            }

            ficha.estado = EstadoVozHabitante.Siguiendo;
            if (!grupoCaminante.Contains(ficha.idPersona))
                grupoCaminante.Add(ficha.idPersona);

            RegistrarRespuesta(conAvance: true);
            AlSumarseVoz?.Invoke(ficha);
            AlCambiarEstado?.Invoke();
            return new ResultadoInvitacion(true, false, MotivoEscenaError.Ninguno, ClaveVozDiciendoNombre(ficha.nombreQueDice));
        }

        bool CumpleRazonDeSuma(
            FichaVozCiudadAlta ficha, float velocidadFigura, bool reducirMovimiento,
            out MotivoEscenaError motivo, out string claveError)
        {
            switch (ficha.razon)
            {
                case RazonDeSuma.InvitacionFranca:
                    motivo = MotivoEscenaError.Ninguno;
                    claveError = string.Empty;
                    return true;

                case RazonDeSuma.RequiereCompania:
                    if (CantidadVocesEnGrupo >= 1 || ContarVocesSosteniendoEnSigno(ficha.idSigno) >= 1)
                    {
                        motivo = MotivoEscenaError.Ninguno;
                        claveError = string.Empty;
                        return true;
                    }
                    motivo = MotivoEscenaError.FaltaCompania;
                    claveError = "ciudad.error.compania";
                    return false;

                case RazonDeSuma.DespejarCartelImpreso:
                    if (ficha.cartelDespejado || cartelesDespejados.Contains(ficha.idCartelEstorbo))
                    {
                        ficha.cartelDespejado = true;
                        motivo = MotivoEscenaError.Ninguno;
                        claveError = string.Empty;
                        return true;
                    }
                    motivo = MotivoEscenaError.EstorbaCartelImpreso;
                    claveError = "ciudad.error.cartel";
                    return false;

                case RazonDeSuma.TocarReferenciaDelLugar:
                    if (referenciasTocadas.Contains(ficha.idReferenciaAsociada))
                    {
                        motivo = MotivoEscenaError.Ninguno;
                        claveError = string.Empty;
                        return true;
                    }
                    motivo = MotivoEscenaError.FaltaReferenciaDelLugar;
                    claveError = "ciudad.error.referencia";
                    return false;

                case RazonDeSuma.PasoPausado:
                    if (ficha.pausaCumplida || reducirMovimiento || velocidadFigura <= UmbralVelocidadPausada)
                    {
                        ficha.pausaCumplida = true;
                        motivo = MotivoEscenaError.Ninguno;
                        claveError = string.Empty;
                        return true;
                    }
                    // Tras el primer aviso de calma, bajar el paso en el siguiente intento ya basta.
                    motivo = MotivoEscenaError.DemasiadaPrisa;
                    claveError = "ciudad.error.prisa";
                    return false;

                case RazonDeSuma.EscucharOtroNombrePrimero:
                    NombreEnDisputa opuesto = IdsCiudadAlta.NombreOpuesto(ficha.nombreQueDice);
                    if (SeHaEscuchadoNombre(opuesto))
                    {
                        motivo = MotivoEscenaError.Ninguno;
                        claveError = string.Empty;
                        return true;
                    }
                    motivo = MotivoEscenaError.FaltaOtroNombreAntes;
                    claveError = "ciudad.error.otro_nombre";
                    return false;

                default:
                    motivo = MotivoEscenaError.Ninguno;
                    claveError = string.Empty;
                    return true;
            }
        }

        public bool SeHaEscuchadoNombre(NombreEnDisputa nombre)
        {
            if (nombre == NombreEnDisputa.Ninguno) return false;
            for (int i = 0; i < voces.Count; i++)
            {
                if (voces[i].nombreQueDice == nombre &&
                    (voces[i].estado == EstadoVozHabitante.Siguiendo || voces[i].estado == EstadoVozHabitante.SosteniendoEnDestino))
                    return true;
            }
            for (int i = 0; i < trazosSuelo.Count; i++)
            {
                if (!trazosSuelo[i].esImpresoSilueta && trazosSuelo[i].nombre == nombre)
                    return true;
            }
            return false;
        }

        public void RegistrarCalmaCercaDeVoz(string idPersona, float dt, float velocidadFigura)
        {
            FichaVozCiudadAlta ficha = BuscarVoz(idPersona);
            if (ficha == null || ficha.razon != RazonDeSuma.PasoPausado || ficha.pausaCumplida) return;
            if (velocidadFigura <= UmbralVelocidadPausada)
            {
                ficha.tiempoCalmaAcumulado += Mathf.Max(0f, dt);
                if (ficha.tiempoCalmaAcumulado >= DuracionPausaRequerida)
                {
                    ficha.pausaCumplida = true;
                    RegistrarRespuesta();
                }
            }
            else
            {
                ficha.tiempoCalmaAcumulado = Mathf.Max(0f, ficha.tiempoCalmaAcumulado - dt * 0.5f);
            }
        }

        /// <summary>Tira con la línea de un cartel/panfleto impreso estorboso o de la caja numerada gemela (Mercado).</summary>
        public bool DespejarCartel(string idCartel)
        {
            if (string.IsNullOrEmpty(idCartel)) return false;
            bool nuevo = cartelesDespejados.Add(idCartel);

            for (int i = 0; i < voces.Count; i++)
            {
                if (string.Equals(voces[i].idCartelEstorbo, idCartel, StringComparison.Ordinal))
                    voces[i].cartelDespejado = true;
            }

            if (string.Equals(idCartel, IdsCiudadAlta.RefGruaCajaGemela, StringComparison.Ordinal))
                cajaGemelaDistinguida = true;

            RegistrarRespuesta();
            if (nuevo)
            {
                AlDespejarCartel?.Invoke(idCartel);
                AlCambiarEstado?.Invoke();
            }
            return true;
        }

        /// <summary>Toca con la línea una referencia real del lugar (placa, gancho de la grúa, atril, quiosco, caja).</summary>
        public bool TocarReferencia(string idReferencia)
        {
            if (string.IsNullOrEmpty(idReferencia)) return false;
            bool nuevo = referenciasTocadas.Add(idReferencia);

            if (string.Equals(idReferencia, IdsCiudadAlta.RefGruaCajaGemela, StringComparison.Ordinal))
                cajaGemelaDistinguida = true;

            RegistrarRespuesta();
            if (nuevo)
            {
                AlTocarReferencia?.Invoke(idReferencia);
                AlCambiarEstado?.Invoke();
            }
            return true;
        }

        /// <summary>Tira con la línea del fajo de planillas de la Silueta para darle aire al grupo.</summary>
        public bool InterrumpirSiluetaTirandoHojas()
        {
            if (!siluetaActiva) return false;
            tiempoSiluetaPausada = DuracionPausaSilueta;

            int retiradas = 0;
            for (int i = trazosSuelo.Count - 1; i >= 0 && retiradas < 2; i--)
            {
                if (!trazosSuelo[i].esImpresoSilueta) continue;
                trazosSuelo.RemoveAt(i);
                firmasImpresasSilueta = Mathf.Max(0, firmasImpresasSilueta - 1);
                retiradas++;
            }

            RegistrarRespuesta();
            AlCambiarEstado?.Invoke();
            return true;
        }

        /// <summary>Avanza reloj del barrio y la competencia de la Silueta juntando firmas idénticas alrededor de la placa.</summary>
        public void AvanzarTiempo(float dt, float siluetaX = 0f, float siluetaZ = 114.5f)
        {
            if (dt <= 0f) return;
            tiempoJuego += dt;
            float tramoActual = tiempoJuego - tiempoUltimaRespuesta;
            if (tramoActual > mayorTramoSinRespuesta)
                mayorTramoSinRespuesta = tramoActual;

            if (!siluetaActiva || plazaRehecha || DosGruposReunidosEnPlaza)
                return;

            if (tiempoSiluetaPausada > 0f)
            {
                tiempoSiluetaPausada = Mathf.Max(0f, tiempoSiluetaPausada - dt);
                return;
            }

            relojFirmaSilueta += dt;
            if (relojFirmaSilueta >= IntervaloFirmaSilueta)
            {
                relojFirmaSilueta -= IntervaloFirmaSilueta;
                DepositarFirmaImpresaSilueta(siluetaX, siluetaZ);
            }
        }

        public TrazoSueloCiudadAlta DepositarFirmaImpresaSilueta(float x, float z)
        {
            if (!siluetaActiva || plazaRehecha) return null;
            if (firmasImpresasSilueta >= MaxFirmasImpresas) return null;

            // Distribuye firmas idénticas alrededor de la placa en espiral ordenada y repetitiva (estética de sello impreso).
            float ang = firmasImpresasSilueta * 0.72f;
            float radio = 1.15f + (firmasImpresasSilueta % 3) * 0.85f;
            var trazo = new TrazoSueloCiudadAlta
            {
                id = siguienteIdTrazo++,
                x = x + Mathf.Cos(ang) * radio,
                z = z + Mathf.Sin(ang) * radio,
                idSigno = IdsCiudadAlta.SignoClaveNombreCiudad,
                nombre = NombreEnDisputa.PortSemblant,
                esImpresoSilueta = true,
                vocesDistintasAlPintar = 1,
                intensidad = 1f,
            };

            AnadirTrazoConTope(trazo);
            firmasImpresasSilueta++;
            RegistrarRespuesta();
            AlImprimirFirmaSilueta?.Invoke(trazo);
            AlCambiarEstado?.Invoke();
            return trazo;
        }

        /// <summary>
        /// Al caminar con el grupo, pinta el nombre en el suelo.
        /// Las voces distintas cubren las firmas idénticas de la Silueta; una sola voz frente a firmas
        /// produce una escena explicativa; pisar el lado del otro grupo en la plaza avisa sin borrarlo.
        /// </summary>
        public ResultadoPasoSuelo RegistrarPasoDelGrupo(float x, float z)
        {
            int vocesDistintas = ContarVocesDistintasEnGrupo();
            if (vocesDistintas <= 0)
                return new ResultadoPasoSuelo(false, 0, MotivoEscenaError.Ninguno, NombreEnDisputa.Ninguno);

            if (tieneUltimoPaso)
            {
                float dx = x - ultimoPasoX;
                float dz = z - ultimoPasoZ;
                if (dx * dx + dz * dz < DistanciaPasoPintura * DistanciaPasoPintura)
                    return new ResultadoPasoSuelo(false, 0, MotivoEscenaError.Ninguno, NombreEnDisputa.Ninguno);
            }

            // Detecta qué nombres van en el grupo caminante.
            NombreEnDisputa nombrePaso = ElegirNombreDelPaso(out bool llevaPort, out bool llevaOrilla);

            // Comprueba si el grupo intenta tapar el lado pintado del otro nombre en la Plaza Alta.
            if (z >= ZMinPlaza && z <= ZMaxPlaza)
            {
                if (llevaPort && !llevaOrilla && x >= LimiteXEstePlaza && VocesSosteniendoLaOtraOrilla > 0)
                {
                    EmitirError(MotivoEscenaError.IntentoBorrarOtroGrupo, grupoCaminante[0], IdsCiudadAlta.SignoClaveNombreCiudad, "ciudad.error.no_borrar");
                    return new ResultadoPasoSuelo(false, 0, MotivoEscenaError.IntentoBorrarOtroGrupo, NombreEnDisputa.Ninguno);
                }
                if (llevaOrilla && !llevaPort && x <= LimiteXOestePlaza && VocesSosteniendoPortSemblant > 0)
                {
                    EmitirError(MotivoEscenaError.IntentoBorrarOtroGrupo, grupoCaminante[0], IdsCiudadAlta.SignoClaveNombreCiudad, "ciudad.error.no_borrar");
                    return new ResultadoPasoSuelo(false, 0, MotivoEscenaError.IntentoBorrarOtroGrupo, NombreEnDisputa.Ninguno);
                }
            }

            // Comprueba si pisa una firma impresa de la Silueta.
            int firmasCercanas = ContarFirmasSiluetaEnRadio(x, z, RadioCoberturaFirma);
            if (firmasCercanas > 0 && !EvaluarCompetenciaVocesVsFirmas(vocesDistintas, firmasImpresasSilueta))
            {
                EmitirError(MotivoEscenaError.FirmasRepetidasNoVencenSilueta, grupoCaminante[0], IdsCiudadAlta.SignoClaveNombreCiudad, "ciudad.error.firmas_silueta");
                tieneUltimoPaso = true;
                ultimoPasoX = x;
                ultimoPasoZ = z;
                return new ResultadoPasoSuelo(false, 0, MotivoEscenaError.FirmasRepetidasNoVencenSilueta, NombreEnDisputa.Ninguno);
            }

            int cubiertas = 0;
            if (firmasCercanas > 0)
                cubiertas = CubrirFirmasSiluetaEnRadio(x, z, RadioCoberturaFirma);

            var trazo = new TrazoSueloCiudadAlta
            {
                id = siguienteIdTrazo++,
                x = x,
                z = z,
                idSigno = IdsCiudadAlta.IdSignoDeNombre(nombrePaso),
                nombre = nombrePaso,
                esImpresoSilueta = false,
                vocesDistintasAlPintar = vocesDistintas,
                intensidad = 1f,
            };

            AnadirTrazoConTope(trazo);
            tieneUltimoPaso = true;
            ultimoPasoX = x;
            ultimoPasoZ = z;
            RegistrarRespuesta();
            AlPintarSuelo?.Invoke(trazo);
            if (cubiertas > 0) AlCambiarEstado?.Invoke();
            return new ResultadoPasoSuelo(true, cubiertas, MotivoEscenaError.Ninguno, nombrePaso);
        }

        /// <summary>
        /// Presenta el grupo caminante en uno de los signos (banco, grúa o caja).
        /// Las voces del signo se quedan sosteniendo su nombre para no perder nunca progreso.
        /// </summary>
        public ResultadoPresentacion PresentarGrupoEnSigno(string idSigno)
        {
            if (string.IsNullOrEmpty(idSigno))
                return new ResultadoPresentacion(false, false, 0, MotivoEscenaError.Ninguno, string.Empty);

            int asentadas = AsentarVocesDelGrupoParaSigno(idSigno, NombreEnDisputa.Ninguno);

            if (idSigno == IdsCiudadAlta.SignoUmbralBanco)
            {
                if (bancoRehecho)
                    return new ResultadoPresentacion(true, asentadas > 0, asentadas, MotivoEscenaError.Ninguno, string.Empty);

                bool tieneBanc = ContarVocesEnEstado(idSigno, NombreEnDisputa.Banc12, EstadoVozHabitante.SosteniendoEnDestino) > 0;
                bool tieneMirador = ContarVocesEnEstado(idSigno, NombreEnDisputa.ElMirador, EstadoVozHabitante.SosteniendoEnDestino) > 0;
                if (tieneBanc && tieneMirador)
                {
                    bancoRehecho = true;
                    siluetaActiva = true; // Tras enseñar en caso seguro, despierta la Silueta.
                    RegistrarRespuesta(conAvance: true);
                    AlListoSigno?.Invoke(idSigno);
                    AlCambiarEstado?.Invoke();
                    return new ResultadoPresentacion(true, true, asentadas, MotivoEscenaError.Ninguno, "ciudad.hecho.banco");
                }

                EmitirError(MotivoEscenaError.UnaSolaVozNoBasta, IdsCiudadAlta.PersonaQuienUsaBanco, idSigno, "ciudad.error.una_voz_banco");
                return new ResultadoPresentacion(false, asentadas > 0, asentadas, MotivoEscenaError.UnaSolaVozNoBasta, "ciudad.error.una_voz_banco");
            }

            if (idSigno == IdsCiudadAlta.SignoDesarrolloGrua)
            {
                if (gruaRehecha)
                    return new ResultadoPresentacion(true, asentadas > 0, asentadas, MotivoEscenaError.Ninguno, string.Empty);

                if (!cajaGemelaDistinguida)
                {
                    EmitirError(MotivoEscenaError.FaltaDistinguirCajaGemela, IdsCiudadAlta.PersonaQuienMantieneGrua, idSigno, "ciudad.error.grua_caja");
                    return new ResultadoPresentacion(false, asentadas > 0, asentadas, MotivoEscenaError.FaltaDistinguirCajaGemela, "ciudad.error.grua_caja");
                }

                bool tieneNum = ContarVocesEnEstado(idSigno, NombreEnDisputa.Grue407, EstadoVozHabitante.SosteniendoEnDestino) > 0;
                bool tieneGarua = ContarVocesEnEstado(idSigno, NombreEnDisputa.LaGarua, EstadoVozHabitante.SosteniendoEnDestino) > 0;
                if (tieneNum && tieneGarua)
                {
                    gruaRehecha = true;
                    siluetaActiva = true;
                    RegistrarRespuesta(conAvance: true);
                    AlListoSigno?.Invoke(idSigno);
                    AlCambiarEstado?.Invoke();
                    return new ResultadoPresentacion(true, true, asentadas, MotivoEscenaError.Ninguno, "ciudad.hecho.grua");
                }

                EmitirError(MotivoEscenaError.UnaSolaVozNoBasta, IdsCiudadAlta.PersonaQuienMantieneGrua, idSigno, "ciudad.error.una_voz_grua");
                return new ResultadoPresentacion(false, asentadas > 0, asentadas, MotivoEscenaError.UnaSolaVozNoBasta, "ciudad.error.una_voz_grua");
            }

            if (idSigno == IdsCiudadAlta.SignoRelecturaCaja)
            {
                if (cajaRehecha)
                    return new ResultadoPresentacion(true, asentadas > 0, asentadas, MotivoEscenaError.Ninguno, string.Empty);

                bool tieneFr = ContarVocesEnEstado(idSigno, NombreEnDisputa.ProduitDeFrance, EstadoVozHabitante.SosteniendoEnDestino) > 0;
                bool tieneCana = ContarVocesEnEstado(idSigno, NombreEnDisputa.CanaYSal, EstadoVozHabitante.SosteniendoEnDestino) > 0;
                if (tieneFr && tieneCana)
                {
                    cajaRehecha = true;
                    RegistrarRespuesta(conAvance: true);
                    AlListoSigno?.Invoke(idSigno);
                    AlCambiarEstado?.Invoke();
                    return new ResultadoPresentacion(true, true, asentadas, MotivoEscenaError.Ninguno, "ciudad.hecho.caja");
                }

                EmitirError(MotivoEscenaError.UnaSolaVozNoBasta, IdsCiudadAlta.PersonaQuienAnotaCaja, idSigno, "ciudad.error.una_voz_caja");
                return new ResultadoPresentacion(false, asentadas > 0, asentadas, MotivoEscenaError.UnaSolaVozNoBasta, "ciudad.error.una_voz_caja");
            }

            return new ResultadoPresentacion(false, asentadas > 0, asentadas, MotivoEscenaError.Ninguno, string.Empty);
        }

        /// <summary>
        /// Asienta un grupo en su lado de la Plaza Alta (`PortSemblant` oeste o `LaOtraOrilla` este)
        /// sin borrar nunca al otro grupo. Cuando ambos grupos reúnen sus voces distintas, vence las firmas
        /// idénticas de la Silueta y abre los dos usos (biblioteca y plaza).
        /// </summary>
        public ResultadoPresentacion PresentarGrupoEnLadoPlaza(NombreEnDisputa ladoDestino)
        {
            if (ladoDestino != NombreEnDisputa.PortSemblant && ladoDestino != NombreEnDisputa.LaOtraOrilla)
                return new ResultadoPresentacion(false, false, 0, MotivoEscenaError.Ninguno, string.Empty);

            NombreEnDisputa opuesto = IdsCiudadAlta.NombreOpuesto(ladoDestino);
            int enGrupoParaLado = ContarVocesEnGrupoDeNombre(ladoDestino);
            int enGrupoParaOpuesto = ContarVocesEnGrupoDeNombre(opuesto);

            // Si trae solo voces del nombre opuesto al lado ya ocupado, explica sin borrar al grupo asentado.
            if (enGrupoParaLado == 0 && enGrupoParaOpuesto > 0)
            {
                EmitirError(MotivoEscenaError.IntentoBorrarOtroGrupo, grupoCaminante[0], IdsCiudadAlta.SignoClaveNombreCiudad, "ciudad.error.no_borrar");
                return new ResultadoPresentacion(false, false, 0, MotivoEscenaError.IntentoBorrarOtroGrupo, "ciudad.error.no_borrar");
            }

            int asentadas = AsentarVocesDelGrupoParaSigno(IdsCiudadAlta.SignoClaveNombreCiudad, ladoDestino);

            // Si se asentaron voces distintas en la plaza, despejan firmas impresas de la Silueta alrededor de la placa.
            if (asentadas > 0 && EvaluarCompetenciaVocesVsFirmas(VocesSosteniendoPortSemblant + VocesSosteniendoLaOtraOrilla, firmasImpresasSilueta))
            {
                LimpiarTodasLasFirmasSiAmbosGrupos();
                RegistrarRespuesta();
                AlCambiarEstado?.Invoke();
            }

            if (DosGruposReunidosEnPlaza)
            {
                LimpiarTodasLasFirmasSiAmbosGrupos();
                RegistrarRespuesta();
                AlCambiarEstado?.Invoke();
                return new ResultadoPresentacion(false, asentadas > 0, asentadas, MotivoEscenaError.Ninguno, "ciudad.ahora.elegir_uso");
            }

            if (asentadas == 0)
            {
                string clave = ladoDestino == NombreEnDisputa.PortSemblant ? "ciudad.error.faltan_dos_grupos" : "ciudad.error.faltan_dos_grupos";
                EmitirError(MotivoEscenaError.FaltanLosDosGruposEnPlaza, string.Empty, IdsCiudadAlta.SignoClaveNombreCiudad, clave);
                return new ResultadoPresentacion(false, false, 0, MotivoEscenaError.FaltanLosDosGruposEnPlaza, clave);
            }

            return new ResultadoPresentacion(false, true, asentadas, MotivoEscenaError.Ninguno, string.Empty);
        }

        /// <summary>
        /// Cierra o relee el signo clave `nombre-ciudad` eligiendo Uso 1 (Biblioteca) o Uso 2 (Plaza).
        /// Exige que ambos grupos estén sosteniendo los dos nombres sin borrarse.
        /// </summary>
        public ResultadoPresentacion ElegirUsoNombreCiudad(UsoNombreCiudad uso)
        {
            if (uso == UsoNombreCiudad.Ninguno)
                return new ResultadoPresentacion(false, false, 0, MotivoEscenaError.Ninguno, string.Empty);

            if (!DosGruposReunidosEnPlaza)
            {
                string persona = uso == UsoNombreCiudad.Biblioteca
                    ? IdsCiudadAlta.PersonaQuienCuidaBiblioteca
                    : IdsCiudadAlta.PersonaQuienCantaPlaza;
                EmitirError(MotivoEscenaError.FaltanLosDosGruposEnPlaza, persona, IdsCiudadAlta.SignoClaveNombreCiudad, "ciudad.error.faltan_dos_grupos");
                return new ResultadoPresentacion(false, false, 0, MotivoEscenaError.FaltanLosDosGruposEnPlaza, "ciudad.error.faltan_dos_grupos");
            }

            plazaRehecha = true;
            usoNombreCiudad = uso;
            siluetaActiva = false;
            LimpiarTodasLasFirmasSiAmbosGrupos();
            if (uso == UsoNombreCiudad.Plaza)
                DespejarTrazosBajoMuralDePlaza();
            RegistrarRespuesta(conAvance: true);
            AlListoSigno?.Invoke(IdsCiudadAlta.SignoClaveNombreCiudad);
            AlElegirUsoPlaza?.Invoke(uso);
            AlCambiarEstado?.Invoke();

            string clave = uso == UsoNombreCiudad.Biblioteca ? "ciudad.hecho.plaza_biblioteca" : "ciudad.hecho.plaza_plaza";
            return new ResultadoPresentacion(true, true, 0, MotivoEscenaError.Ninguno, clave);
        }

        void DespejarTrazosBajoMuralDePlaza()
        {
            for (int i = trazosSuelo.Count - 1; i >= 0; i--)
            {
                TrazoSueloCiudadAlta t = trazosSuelo[i];
                if (t.z >= 107.0f && t.z <= 120.5f && Mathf.Abs(t.x) <= 7.5f)
                    trazosSuelo.RemoveAt(i);
            }
        }

        /// <summary>
        /// Devuelve la clave del texto de ayuda inmediata para la tarjeta:
        /// dice QUÉ falta o QUÉ pasa, NUNCA dónde está.
        /// </summary>
        public string CalcularClaveObjetivo() => "ciudad.objetivo";

        public string CalcularClaveAhora()
        {
            if (plazaRehecha) return "ciudad.ahora.salida";

            if (!bancoRehecho)
            {
                int enBanco = ContarVocesEnSignoActivas(IdsCiudadAlta.SignoUmbralBanco);
                if (enBanco == 0) return "ciudad.ahora.banco_invitar";
                if (enBanco == 1) return "ciudad.ahora.banco_segunda_voz";
                return "ciudad.ahora.banco_llevar";
            }

            if (!gruaRehecha)
            {
                if (!cajaGemelaDistinguida) return "ciudad.ahora.grua_distinguir";
                int enGrua = ContarVocesEnSignoActivas(IdsCiudadAlta.SignoDesarrolloGrua);
                if (enGrua < 2) return "ciudad.ahora.grua_voces";
                return "ciudad.ahora.grua_llevar";
            }

            if (DosGruposReunidosEnPlaza) return "ciudad.ahora.elegir_uso";

            if (firmasImpresasSilueta >= 4 && CantidadVocesEnGrupo < 2 &&
                VocesSosteniendoPortSemblant + VocesSosteniendoLaOtraOrilla < 2)
                return "ciudad.ahora.silueta_firmas";

            bool portCompleto = VocesSosteniendoPortSemblant >= VocesPorGrupoPlaza;
            bool orillaCompleta = VocesSosteniendoLaOtraOrilla >= VocesPorGrupoPlaza;
            if (portCompleto && !orillaCompleta) return "ciudad.ahora.falta_otra_orilla";
            if (orillaCompleta && !portCompleto) return "ciudad.ahora.falta_port_semblant";

            return "ciudad.ahora.plaza_dos_grupos";
        }

        // ---- Serialización completa y compatible ----

        public EstadoCiudadAltaGuardado ExportarEstado()
        {
            var est = new EstadoCiudadAltaGuardado
            {
                version = 1,
                semilla = semilla,
                bancoRehecho = bancoRehecho,
                gruaRehecha = gruaRehecha,
                plazaRehecha = plazaRehecha,
                cajaRehecha = cajaRehecha,
                usoNombreCiudad = (int)usoNombreCiudad,
                cajaGemelaDistinguida = cajaGemelaDistinguida,
                siluetaActiva = siluetaActiva,
                firmasImpresasSilueta = firmasImpresasSilueta,
                referenciasTocadas = new List<string>(referenciasTocadas),
                cartelesDespejados = new List<string>(cartelesDespejados),
                vocesSiguiendo = new List<string>(grupoCaminante),
                vocesSosteniendo = new List<string>(),
                trazosSuelo = new List<TrazoSueloCiudadAlta>(trazosSuelo.Count),
            };

            for (int i = 0; i < voces.Count; i++)
                if (voces[i].estado == EstadoVozHabitante.SosteniendoEnDestino)
                    est.vocesSosteniendo.Add(voces[i].idPersona);

            for (int i = 0; i < trazosSuelo.Count; i++)
            {
                TrazoSueloCiudadAlta t = trazosSuelo[i];
                est.trazosSuelo.Add(new TrazoSueloCiudadAlta
                {
                    id = t.id,
                    x = t.x,
                    z = t.z,
                    idSigno = t.idSigno,
                    nombre = t.nombre,
                    esImpresoSilueta = t.esImpresoSilueta,
                    vocesDistintasAlPintar = t.vocesDistintasAlPintar,
                    intensidad = t.intensidad,
                });
            }

            return est;
        }

        public void ImportarEstado(EstadoCiudadAltaGuardado est)
        {
            if (est == null) return;
            est.Normalizar();

            ReiniciarConSemilla(est.semilla != 0 ? est.semilla : semilla);

            bancoRehecho = est.bancoRehecho;
            gruaRehecha = est.gruaRehecha;
            plazaRehecha = est.plazaRehecha;
            cajaRehecha = est.cajaRehecha;
            usoNombreCiudad = Enum.IsDefined(typeof(UsoNombreCiudad), est.usoNombreCiudad)
                ? (UsoNombreCiudad)est.usoNombreCiudad
                : UsoNombreCiudad.Ninguno;
            cajaGemelaDistinguida = est.cajaGemelaDistinguida;
            siluetaActiva = est.siluetaActiva && !plazaRehecha;
            firmasImpresasSilueta = Mathf.Clamp(est.firmasImpresasSilueta, 0, MaxFirmasImpresas);

            for (int i = 0; i < est.referenciasTocadas.Count; i++)
                if (!string.IsNullOrEmpty(est.referenciasTocadas[i]))
                    referenciasTocadas.Add(est.referenciasTocadas[i]);

            for (int i = 0; i < est.cartelesDespejados.Count; i++)
            {
                string idC = est.cartelesDespejados[i];
                if (string.IsNullOrEmpty(idC)) continue;
                cartelesDespejados.Add(idC);
                for (int v = 0; v < voces.Count; v++)
                    if (string.Equals(voces[v].idCartelEstorbo, idC, StringComparison.Ordinal))
                        voces[v].cartelDespejado = true;
            }

            for (int i = 0; i < est.vocesSosteniendo.Count; i++)
            {
                FichaVozCiudadAlta f = BuscarVoz(est.vocesSosteniendo[i]);
                if (f != null) f.estado = EstadoVozHabitante.SosteniendoEnDestino;
            }

            for (int i = 0; i < est.vocesSiguiendo.Count; i++)
            {
                FichaVozCiudadAlta f = BuscarVoz(est.vocesSiguiendo[i]);
                if (f != null && f.estado != EstadoVozHabitante.SosteniendoEnDestino)
                {
                    f.estado = EstadoVozHabitante.Siguiendo;
                    if (!grupoCaminante.Contains(f.idPersona))
                        grupoCaminante.Add(f.idPersona);
                }
            }

            int maxId = 0;
            int firmasReales = 0;
            for (int i = 0; i < est.trazosSuelo.Count && trazosSuelo.Count < MaxTrazosSuelo; i++)
            {
                TrazoSueloCiudadAlta t = est.trazosSuelo[i];
                if (t == null) continue;
                trazosSuelo.Add(t);
                if (t.id > maxId) maxId = t.id;
                if (t.esImpresoSilueta) firmasReales++;
            }
            siguienteIdTrazo = maxId + 1;
            if (est.trazosSuelo.Count > 0) firmasImpresasSilueta = firmasReales;

            AlCambiarEstado?.Invoke();
        }

        public string ExportarJson() => JsonUtility.ToJson(ExportarEstado());

        public bool ImportarJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                var est = JsonUtility.FromJson<EstadoCiudadAltaGuardado>(json);
                if (est == null) return false;
                ImportarEstado(est);
                return true;
            }
            catch
            {
                return false;
            }
        }

        // ---- Utilidades internas ----

        public void RegistrarRespuesta(bool conAvance = false)
        {
            tiempoUltimaRespuesta = tiempoJuego;
            if (conAvance) tiempoUltimoAvance = tiempoJuego;
        }

        void EmitirError(MotivoEscenaError motivo, string idPersona, string idSigno, string claveTexto)
        {
            escenasDeErrorEmitidas++;
            ultimaEscenaError = new EscenaErrorCiudadAlta
            {
                motivo = motivo,
                idPersona = idPersona ?? string.Empty,
                idSigno = idSigno ?? string.Empty,
                claveTexto = claveTexto ?? string.Empty,
                instante = tiempoJuego,
            };
            RegistrarRespuesta();
            AlOcurrirEscenaError?.Invoke(ultimaEscenaError);
            AlCambiarEstado?.Invoke();
        }

        readonly HashSet<string> bufferVocesUnicas = new(StringComparer.Ordinal);
        readonly List<NombreEnDisputa> bufferNombresPaso = new(4);

        int ContarVocesDistintasEnGrupo()
        {
            if (grupoCaminante.Count == 0) return 0;
            bufferVocesUnicas.Clear();
            for (int i = 0; i < grupoCaminante.Count; i++)
                if (!string.IsNullOrEmpty(grupoCaminante[i]))
                    bufferVocesUnicas.Add(grupoCaminante[i]);
            return bufferVocesUnicas.Count;
        }

        int ContarVocesEnGrupoDeNombre(NombreEnDisputa nombre)
        {
            int n = 0;
            for (int i = 0; i < grupoCaminante.Count; i++)
            {
                FichaVozCiudadAlta f = BuscarVoz(grupoCaminante[i]);
                if (f != null && f.nombreQueDice == nombre) n++;
            }
            return n;
        }

        int ContarVocesEnEstado(string idSigno, NombreEnDisputa nombre, EstadoVozHabitante estado)
        {
            int n = 0;
            for (int i = 0; i < voces.Count; i++)
            {
                FichaVozCiudadAlta f = voces[i];
                if (f.idSigno == idSigno && f.nombreQueDice == nombre && f.estado == estado) n++;
            }
            return n;
        }

        int ContarVocesSosteniendoEnSigno(string idSigno)
        {
            int n = 0;
            for (int i = 0; i < voces.Count; i++)
                if (voces[i].idSigno == idSigno && voces[i].estado == EstadoVozHabitante.SosteniendoEnDestino) n++;
            return n;
        }

        int ContarVocesEnSignoActivas(string idSigno)
        {
            int n = 0;
            for (int i = 0; i < voces.Count; i++)
                if (voces[i].idSigno == idSigno &&
                    (voces[i].estado == EstadoVozHabitante.Siguiendo || voces[i].estado == EstadoVozHabitante.SosteniendoEnDestino))
                    n++;
            return n;
        }

        int AsentarVocesDelGrupoParaSigno(string idSigno, NombreEnDisputa filtroNombre)
        {
            int asentadas = 0;
            for (int i = grupoCaminante.Count - 1; i >= 0; i--)
            {
                FichaVozCiudadAlta f = BuscarVoz(grupoCaminante[i]);
                if (f == null || f.idSigno != idSigno) continue;
                if (filtroNombre != NombreEnDisputa.Ninguno && f.nombreQueDice != filtroNombre) continue;
                f.estado = EstadoVozHabitante.SosteniendoEnDestino;
                grupoCaminante.RemoveAt(i);
                asentadas++;
            }
            return asentadas;
        }

        void AsentarTodasLasVocesDeSigno(string idSigno)
        {
            for (int i = 0; i < voces.Count; i++)
            {
                if (voces[i].idSigno == idSigno && !voces[i].esOpcionalDeTerritorio)
                {
                    voces[i].estado = EstadoVozHabitante.SosteniendoEnDestino;
                    grupoCaminante.Remove(voces[i].idPersona);
                }
            }
        }

        NombreEnDisputa ElegirNombreDelPaso(out bool llevaPort, out bool llevaOrilla)
        {
            llevaPort = false;
            llevaOrilla = false;
            bufferNombresPaso.Clear();
            for (int i = 0; i < grupoCaminante.Count; i++)
            {
                FichaVozCiudadAlta f = BuscarVoz(grupoCaminante[i]);
                if (f == null || f.nombreQueDice == NombreEnDisputa.Ninguno) continue;
                if (f.nombreQueDice == NombreEnDisputa.PortSemblant) llevaPort = true;
                if (f.nombreQueDice == NombreEnDisputa.LaOtraOrilla) llevaOrilla = true;
                if (!bufferNombresPaso.Contains(f.nombreQueDice))
                    bufferNombresPaso.Add(f.nombreQueDice);
            }
            if (bufferNombresPaso.Count == 0) return NombreEnDisputa.Ninguno;
            NombreEnDisputa elegido = bufferNombresPaso[indiceAlternanciaNombre % bufferNombresPaso.Count];
            indiceAlternanciaNombre++;
            return elegido;
        }

        int ContarFirmasSiluetaEnRadio(float x, float z, float radio)
        {
            float r2 = radio * radio;
            int n = 0;
            for (int i = 0; i < trazosSuelo.Count; i++)
            {
                TrazoSueloCiudadAlta t = trazosSuelo[i];
                if (!t.esImpresoSilueta) continue;
                float dx = t.x - x, dz = t.z - z;
                if (dx * dx + dz * dz <= r2) n++;
            }
            return n;
        }

        int CubrirFirmasSiluetaEnRadio(float x, float z, float radio)
        {
            float r2 = radio * radio;
            int cubiertas = 0;
            for (int i = trazosSuelo.Count - 1; i >= 0; i--)
            {
                TrazoSueloCiudadAlta t = trazosSuelo[i];
                if (!t.esImpresoSilueta) continue;
                float dx = t.x - x, dz = t.z - z;
                if (dx * dx + dz * dz <= r2)
                {
                    trazosSuelo.RemoveAt(i);
                    firmasImpresasSilueta = Mathf.Max(0, firmasImpresasSilueta - 1);
                    cubiertas++;
                }
            }
            return cubiertas;
        }

        void LimpiarTodasLasFirmasSiAmbosGrupos()
        {
            if (VocesSosteniendoPortSemblant < VocesPorGrupoPlaza || VocesSosteniendoLaOtraOrilla < VocesPorGrupoPlaza)
                return;
            for (int i = trazosSuelo.Count - 1; i >= 0; i--)
            {
                if (trazosSuelo[i].esImpresoSilueta)
                    trazosSuelo.RemoveAt(i);
            }
            firmasImpresasSilueta = 0;
        }

        void AnadirTrazoConTope(TrazoSueloCiudadAlta trazo)
        {
            if (trazosSuelo.Count >= MaxTrazosSuelo)
            {
                if (trazosSuelo[0].esImpresoSilueta)
                    firmasImpresasSilueta = Mathf.Max(0, firmasImpresasSilueta - 1);
                trazosSuelo.RemoveAt(0);
            }
            trazosSuelo.Add(trazo);
        }

        static string ClaveVozDiciendoNombre(NombreEnDisputa nombre) => nombre switch
        {
            NombreEnDisputa.Banc12 => "ciudad.voz.banc12",
            NombreEnDisputa.ElMirador => "ciudad.voz.el_mirador",
            NombreEnDisputa.Grue407 => "ciudad.voz.grue407",
            NombreEnDisputa.LaGarua => "ciudad.voz.la_garua",
            NombreEnDisputa.PortSemblant => "ciudad.voz.port_semblant",
            NombreEnDisputa.LaOtraOrilla => "ciudad.voz.la_otra_orilla",
            NombreEnDisputa.ProduitDeFrance => "ciudad.voz.produit_france",
            NombreEnDisputa.CanaYSal => "ciudad.voz.cana_sal",
            _ => string.Empty,
        };
    }
}
