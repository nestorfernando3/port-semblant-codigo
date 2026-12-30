using System;
using UnityEngine;

namespace PortSemblant.Mundo2
{
    /// <summary>Progresión en tres actos del barrio Almacenes del muelle (enseñar, torcer y combinar).</summary>
    public enum ActoAlmacenes
    {
        EnsenarPintura = 1,
        TorcerCajasYSilueta = 2,
        CombinarSacoCafe = 3,
        SalidaAbierta = 4,
    }

    /// <summary>Distingue las huellas vivas de una persona (varían) de las impresas por la Silueta (idénticas).</summary>
    public enum OrigenHuella
    {
        Persona = 0,
        SiluetaImpresa = 1,
    }

    /// <summary>Rastros jugables de los Almacenes del muelle.</summary>
    public enum TipoRastroAlmacenes
    {
        Ninguno = 0,
        PinturaFresca = 1,
        Melaza = 2,
        Sal = 3,
        TierraRoja = 4,
        CafeCultiva = 5,
        CafeCarga = 6,
        EscarchaHielo = 7,
    }

    /// <summary>Escenas explicativas cuando quien juega se equivoca o el rastro se seca antes de llegar.</summary>
    public enum TipoEscenaErrorAlmacenes
    {
        Ninguno = 0,
        RastroImpresoSilueta = 1,
        RastroSecoAntesDeLlegar = 2,
        DibujoEquivocadoEnSaco = 3,
        SacoSelladoAntesDeCajas = 4,
        CajaSecaAntesDeUmbral = 5,
    }

    /// <summary>Acción única disponible con el botón de actuar caminando por los Almacenes.</summary>
    public enum TipoAccionAlmacenes
    {
        Ninguna = 0,
        DistraerSilueta = 1,
        ColgarDibujoEnSaco = 2,
        ReclamarOrigenRastro = 3,
        InspeccionarSenueloImpreso = 4,
        RecogerDibujoCafe = 5,
        RefrescarManchaEnRuta = 6,
        BeberMancha = 7,
        SoltarDibujo = 8,
    }

    /// <summary>Una huella individual dentro de una rama de rastro.</summary>
    public readonly struct HuellaGenerada
    {
        public readonly int Indice;
        public readonly OrigenHuella Origen;
        public readonly Vector3 Posicion;
        public readonly float AnguloGrados;
        public readonly float EscalaLargo;
        public readonly float EscalaAncho;
        public readonly float DesplazamientoLateral;
        public readonly bool EsPieIzquierdo;
        public readonly float PresionTalon;
        public readonly bool TieneGotaExtra;
        public readonly Vector2 OffsetGota;

        public HuellaGenerada(
            int indice,
            OrigenHuella origen,
            Vector3 posicion,
            float anguloGrados,
            float escalaLargo,
            float escalaAncho,
            float desplazamientoLateral,
            bool esPieIzquierdo,
            float presionTalon,
            bool tieneGotaExtra,
            Vector2 offsetGota)
        {
            Indice = indice;
            Origen = origen;
            Posicion = posicion;
            AnguloGrados = anguloGrados;
            EscalaLargo = escalaLargo;
            EscalaAncho = escalaAncho;
            DesplazamientoLateral = desplazamientoLateral;
            EsPieIzquierdo = esPieIzquierdo;
            PresionTalon = presionTalon;
            TieneGotaExtra = tieneGotaExtra;
            OffsetGota = offsetGota;
        }
    }

    /// <summary>Métricas objetivas de variación física de una rama de huellas.</summary>
    public readonly struct MetricasVarianzaRastro
    {
        public readonly int CantidadHuellas;
        public readonly float VarianzaPaso;
        public readonly float VarianzaAngulo;
        public readonly float VarianzaEscala;
        public readonly bool AlternaPies;
        public readonly bool TieneDesplazamientoLateral;

        public bool EsHumanaVariada =>
            CantidadHuellas >= 4 &&
            VarianzaPaso > 0.03f &&
            VarianzaAngulo > 2.0f &&
            VarianzaEscala > 0.015f &&
            AlternaPies &&
            TieneDesplazamientoLateral;

        public bool EsImpresaIdentica =>
            CantidadHuellas >= 4 &&
            VarianzaPaso < 0.001f &&
            VarianzaAngulo < 0.05f &&
            VarianzaEscala < 0.001f &&
            !AlternaPies &&
            !TieneDesplazamientoLateral;

        public MetricasVarianzaRastro(
            int cantidadHuellas,
            float varianzaPaso,
            float varianzaAngulo,
            float varianzaEscala,
            bool alternaPies,
            bool tieneDesplazamientoLateral)
        {
            CantidadHuellas = cantidadHuellas;
            VarianzaPaso = varianzaPaso;
            VarianzaAngulo = varianzaAngulo;
            VarianzaEscala = varianzaEscala;
            AlternaPies = alternaPies;
            TieneDesplazamientoLateral = tieneDesplazamientoLateral;
        }
    }

    /// <summary>Una rama completa de huellas que nace de una mancha (humana variada o impresa idéntica).</summary>
    public sealed class RamaDeRastro
    {
        public string IdRama { get; }
        public TipoRastroAlmacenes TipoRastro { get; }
        public TipoTintaAlmacenes TipoTinta { get; }
        public OrigenHuella Origen { get; }
        public Vector3 PuntoInicio { get; }
        public Vector3 PuntoDestino { get; }
        public string IdDestino { get; }
        public string ClaveLugar { get; }
        public HuellaGenerada[] Huellas { get; }
        public int[] IndicesRefresco { get; }
        public float LongitudTotal { get; }

        public RamaDeRastro(
            string idRama,
            TipoRastroAlmacenes tipoRastro,
            TipoTintaAlmacenes tipoTinta,
            OrigenHuella origen,
            Vector3 puntoInicio,
            Vector3 puntoDestino,
            string idDestino,
            string claveLugar,
            HuellaGenerada[] huellas,
            int[] indicesRefresco,
            float longitudTotal)
        {
            IdRama = idRama;
            TipoRastro = tipoRastro;
            TipoTinta = tipoTinta;
            Origen = origen;
            PuntoInicio = puntoInicio;
            PuntoDestino = puntoDestino;
            IdDestino = idDestino;
            ClaveLugar = claveLugar;
            Huellas = huellas ?? Array.Empty<HuellaGenerada>();
            IndicesRefresco = indicesRefresco ?? Array.Empty<int>();
            LongitudTotal = longitudTotal;
        }
    }

    /// <summary>Fuente de mancha donde la figura puede beber para teñir la línea.</summary>
    public sealed class FuenteDeManchaAlmacenes
    {
        public string IdFuente { get; }
        public TipoRastroAlmacenes TipoRastro { get; }
        public TipoTintaAlmacenes TipoTinta { get; }
        public Vector3 Posicion { get; }
        public string IdSignoAsociado { get; }
        public int IndiceRanuraCaja { get; }

        public FuenteDeManchaAlmacenes(
            string idFuente,
            TipoRastroAlmacenes tipoRastro,
            TipoTintaAlmacenes tipoTinta,
            Vector3 posicion,
            string idSignoAsociado,
            int indiceRanuraCaja = -1)
        {
            IdFuente = idFuente;
            TipoRastro = tipoRastro;
            TipoTinta = tipoTinta;
            Posicion = posicion;
            IdSignoAsociado = idSignoAsociado;
            IndiceRanuraCaja = indiceRanuraCaja;
        }
    }

    /// <summary>Carretilla en tránsito o sombra de carga de grúa que exige seguir el rastro a buen paso.</summary>
    public sealed class ObstaculoMovilAlmacenes
    {
        public string IdObstaculo { get; }
        public bool EsGrua { get; }
        public Vector3 PuntoA { get; }
        public Vector3 PuntoB { get; }
        public float Velocidad { get; }
        public float Radio { get; }
        public float FaseInicial { get; }

        public ObstaculoMovilAlmacenes(
            string idObstaculo,
            bool esGrua,
            Vector3 puntoA,
            Vector3 puntoB,
            float velocidad,
            float radio,
            float faseInicial)
        {
            IdObstaculo = idObstaculo;
            EsGrua = esGrua;
            PuntoA = puntoA;
            PuntoB = puntoB;
            Velocidad = Mathf.Max(0.15f, velocidad);
            Radio = Mathf.Max(0.45f, radio);
            FaseInicial = faseInicial;
        }

        /// <summary>Calcula la posición actual en el patio; en movimiento reducido queda quieta en un extremo despejado.</summary>
        public Vector3 EvaluarPosicion(float tiempo, bool reducirMovimiento)
        {
            if (reducirMovimiento)
                return PuntoA;

            float distancia = Mathf.Max(0.5f, Vector3.Distance(PuntoA, PuntoB));
            float ciclo = (tiempo * Velocidad / distancia) + FaseInicial;
            float u = Mathf.PingPong(ciclo, 1f);
            float suave = Mathf.SmoothStep(0f, 1f, u);
            return Vector3.Lerp(PuntoA, PuntoB, suave);
        }

        public bool EstorbaA(Vector3 posFigura, float tiempo, bool reducirMovimiento)
        {
            Vector3 p = EvaluarPosicion(tiempo, reducirMovimiento);
            Vector2 d = new(posFigura.x - p.x, posFigura.z - p.z);
            return d.sqrMagnitude <= Radio * Radio;
        }
    }

    /// <summary>Descripción de una escena breve al equivocarse: nunca castiga ni atasca.</summary>
    public readonly struct EscenaErrorAlmacenes
    {
        public readonly TipoEscenaErrorAlmacenes Tipo;
        public readonly TipoRastroAlmacenes TipoRastro;
        public readonly string IdRama;
        public readonly Vector3 PosicionEscena;
        public readonly string ClaveTexto;
        public readonly bool SueltaHojaEquivocada;
        public readonly bool RequiereRebeber;

        public bool Existe => Tipo != TipoEscenaErrorAlmacenes.Ninguno;

        public EscenaErrorAlmacenes(
            TipoEscenaErrorAlmacenes tipo,
            TipoRastroAlmacenes tipoRastro,
            string idRama,
            Vector3 posicionEscena,
            string claveTexto,
            bool sueltaHojaEquivocada = false,
            bool requiereRebeber = false)
        {
            Tipo = tipo;
            TipoRastro = tipoRastro;
            IdRama = idRama ?? string.Empty;
            PosicionEscena = posicionEscena;
            ClaveTexto = claveTexto ?? string.Empty;
            SueltaHojaEquivocada = sueltaHojaEquivocada;
            RequiereRebeber = requiereRebeber;
        }
    }

    /// <summary>Acción evaluada para mostrar aviso en pantalla o ejecutar al pulsar el botón.</summary>
    public readonly struct AccionEvaluadaAlmacenes
    {
        public readonly TipoAccionAlmacenes Tipo;
        public readonly TipoRastroAlmacenes TipoRastro;
        public readonly string IdObjetivo;
        public readonly Vector3 PosicionObjetivo;
        public readonly string ClaveAviso;

        public bool EsValida => Tipo != TipoAccionAlmacenes.Ninguna;

        public AccionEvaluadaAlmacenes(
            TipoAccionAlmacenes tipo,
            TipoRastroAlmacenes tipoRastro,
            string idObjetivo,
            Vector3 posicionObjetivo,
            string claveAviso)
        {
            Tipo = tipo;
            TipoRastro = tipoRastro;
            IdObjetivo = idObjetivo ?? string.Empty;
            PosicionObjetivo = posicionObjetivo;
            ClaveAviso = claveAviso ?? string.Empty;
        }
    }

    /// <summary>Resultado concreto de ejecutar una acción del jugador en los Almacenes.</summary>
    public readonly struct ResultadoAccionAlmacenes
    {
        public readonly bool Ejecutada;
        public readonly TipoAccionAlmacenes Tipo;
        public readonly bool AvanzoProgreso;
        public readonly TipoRastroAlmacenes TipoRastro;
        public readonly string IdSignoRehecho;
        public readonly string IdPersonaRehecha;
        public readonly string IdFormaRehecha;
        public readonly string ClaveTextoRespuesta;
        public readonly EscenaErrorAlmacenes Error;
        public readonly bool UsoSacoCambiado;

        public ResultadoAccionAlmacenes(
            bool ejecutada,
            TipoAccionAlmacenes tipo,
            bool avanzoProgreso = false,
            TipoRastroAlmacenes tipoRastro = TipoRastroAlmacenes.Ninguno,
            string idSignoRehecho = null,
            string idPersonaRehecha = null,
            string idFormaRehecha = null,
            string claveTextoRespuesta = null,
            EscenaErrorAlmacenes error = default,
            bool usoSacoCambiado = false)
        {
            Ejecutada = ejecutada;
            Tipo = tipo;
            AvanzoProgreso = avanzoProgreso;
            TipoRastro = tipoRastro;
            IdSignoRehecho = idSignoRehecho ?? string.Empty;
            IdPersonaRehecha = idPersonaRehecha ?? string.Empty;
            IdFormaRehecha = idFormaRehecha ?? string.Empty;
            ClaveTextoRespuesta = claveTextoRespuesta ?? string.Empty;
            Error = error;
            UsoSacoCambiado = usoSacoCambiado;
        }
    }

    /// <summary>
    /// Estado serializable del juego de los Almacenes. Compatible con JsonUtility y con partidas
    /// anteriores a esta mecánica mediante sincronización desde signos ya rehechos.
    /// </summary>
    [Serializable]
    public sealed class EstadoSerializableAlmacenes
    {
        public const int VersionActual = 1;
        public const int TotalHitosTarjeta = 5;

        public int version = VersionActual;
        public int semilla = 2401;
        public bool umbralPinturaResuelto;
        public bool melazaResuelta;
        public bool salResuelta;
        public bool tierraRojaResuelta;
        public bool cajasResueltas;
        public bool rastroCultivaDescubierto;
        public bool rastroCargaDescubierto;
        public bool cafeResuelto;
        public string idPersonaCafeElegida = string.Empty;
        public string idFormaCafeElegida = string.Empty;
        public bool hieloReleido;
        public bool siluetaActiva;
        public int erroresExplicados;
        public int vecesSiluetaDistraida;

        public int HechosTarjeta =>
            (umbralPinturaResuelto ? 1 : 0) +
            (melazaResuelta ? 1 : 0) +
            (salResuelta ? 1 : 0) +
            (tierraRojaResuelta ? 1 : 0) +
            (cafeResuelto ? 1 : 0);

        public bool TodasLasCajasReclamadas => melazaResuelta && salResuelta && tierraRojaResuelta;
        public bool Terminado => umbralPinturaResuelto && cajasResueltas && cafeResuelto;

        public void Normalizar()
        {
            if (version <= 0) version = VersionActual;
            if (semilla <= 0) semilla = 2401;
            idPersonaCafeElegida ??= string.Empty;
            idFormaCafeElegida ??= string.Empty;
            if (cajasResueltas)
            {
                melazaResuelta = true;
                salResuelta = true;
                tierraRojaResuelta = true;
            }
            else if (TodasLasCajasReclamadas)
            {
                cajasResueltas = true;
            }

            if (cafeResuelto)
            {
                bool esCarga = string.Equals(idPersonaCafeElegida, DatosRastroAlmacenes.IdPersonaCarga, StringComparison.Ordinal);
                bool esCultiva = string.Equals(idPersonaCafeElegida, DatosRastroAlmacenes.IdPersonaCultiva, StringComparison.Ordinal);
                if (esCarga)
                {
                    if (string.IsNullOrEmpty(idFormaCafeElegida))
                        idFormaCafeElegida = DatosRastroAlmacenes.IdFormaCarga;
                    rastroCargaDescubierto = true;
                }
                else if (esCultiva)
                {
                    if (string.IsNullOrEmpty(idFormaCafeElegida))
                        idFormaCafeElegida = DatosRastroAlmacenes.IdFormaCultiva;
                    rastroCultivaDescubierto = true;
                }
            }
        }

        public string SerializarJson()
        {
            Normalizar();
            return JsonUtility.ToJson(this);
        }

        public static bool IntentarDeserializarJson(string json, out EstadoSerializableAlmacenes estado)
        {
            estado = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                EstadoSerializableAlmacenes cargado = JsonUtility.FromJson<EstadoSerializableAlmacenes>(json);
                if (cargado == null) return false;
                cargado.Normalizar();
                estado = cargado;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public EstadoSerializableAlmacenes Clonar()
        {
            string json = SerializarJson();
            IntentarDeserializarJson(json, out EstadoSerializableAlmacenes copia);
            return copia ?? new EstadoSerializableAlmacenes { semilla = semilla };
        }
    }

    /// <summary>Identificadores inmutables de signos, personas, formas y propiedades de cada rastro del Mundo 2.</summary>
    public static class DatosRastroAlmacenes
    {
        public const string IdMundo = "mundo-2";

        // Identificadores exactos de DatosDeSigno (no cambiar jamás).
        public const string IdSignoUmbral = "umbral-huellas";
        public const string IdSignoCajas = "desarrollo-cajas";
        public const string IdSignoCafe = "clave-saco-cafe";
        public const string IdSignoHielo = "relectura-hielo";

        // Identificadores exactos de UsoDato.idPersona (no cambiar jamás).
        public const string IdPersonaRepinta = "quien-repinta";
        public const string IdPersonaEstiba = "quien-estiba-cajas";
        public const string IdPersonaCultiva = "quien-cultiva";
        public const string IdPersonaCarga = "quien-carga";
        public const string IdPersonaFrigorifico = "quien-cuida-frigorifico";

        // Identificadores exactos de FormaDato.id en Signo_*.asset.
        public const string IdFormaUmbral = "rastro-pintura";
        public const string IdFormaCajas = "carga-mar-sal";
        public const string IdFormaCultiva = "saco-mano";
        public const string IdFormaCarga = "lona-muelle";
        public const string IdFormaHielo = "hielo-frigorifico";

        // Identificadores de hojas de dibujo llevadas en la línea durante el cierre (combinar con el Mercado).
        public const string IdDibujoCultiva = "dibujo-cafe-cultiva";
        public const string IdDibujoCarga = "dibujo-cafe-carga";
        public const string IdDibujoSelloFalso = "dibujo-sello-impreso";

        public static TipoTintaAlmacenes TintaDeRastro(TipoRastroAlmacenes rastro) => rastro switch
        {
            TipoRastroAlmacenes.PinturaFresca => TipoTintaAlmacenes.Pintura,
            TipoRastroAlmacenes.Melaza => TipoTintaAlmacenes.Melaza,
            TipoRastroAlmacenes.Sal => TipoTintaAlmacenes.Sal,
            TipoRastroAlmacenes.TierraRoja => TipoTintaAlmacenes.TierraRoja,
            TipoRastroAlmacenes.CafeCultiva => TipoTintaAlmacenes.Cafe,
            TipoRastroAlmacenes.CafeCarga => TipoTintaAlmacenes.Cafe,
            TipoRastroAlmacenes.EscarchaHielo => TipoTintaAlmacenes.Escarcha,
            _ => TipoTintaAlmacenes.Ninguna,
        };

        public static Color ColorDeRastro(TipoRastroAlmacenes rastro) => rastro switch
        {
            TipoRastroAlmacenes.PinturaFresca => ManchaDeTintaAlmacenes.ColorPorDefecto(TipoTintaAlmacenes.Pintura),
            TipoRastroAlmacenes.Melaza => ManchaDeTintaAlmacenes.ColorPorDefecto(TipoTintaAlmacenes.Melaza),
            TipoRastroAlmacenes.Sal => ManchaDeTintaAlmacenes.ColorPorDefecto(TipoTintaAlmacenes.Sal),
            TipoRastroAlmacenes.TierraRoja => ManchaDeTintaAlmacenes.ColorPorDefecto(TipoTintaAlmacenes.TierraRoja),
            TipoRastroAlmacenes.CafeCultiva => new Color(0.56f, 0.27f, 0.14f, 1f),
            TipoRastroAlmacenes.CafeCarga => new Color(0.32f, 0.26f, 0.34f, 1f),
            TipoRastroAlmacenes.EscarchaHielo => ManchaDeTintaAlmacenes.ColorPorDefecto(TipoTintaAlmacenes.Escarcha),
            _ => Color.clear,
        };

        public static float DuracionSecadoBase(TipoRastroAlmacenes rastro) => rastro switch
        {
            TipoRastroAlmacenes.PinturaFresca => 26.0f,
            TipoRastroAlmacenes.Melaza => 24.5f,
            TipoRastroAlmacenes.Sal => 24.0f,
            TipoRastroAlmacenes.TierraRoja => 24.0f,
            TipoRastroAlmacenes.CafeCultiva => 23.5f,
            TipoRastroAlmacenes.CafeCarga => 23.5f,
            TipoRastroAlmacenes.EscarchaHielo => 24.0f,
            _ => 0f,
        };

        public static string IdSignoDeRastro(TipoRastroAlmacenes rastro) => rastro switch
        {
            TipoRastroAlmacenes.PinturaFresca => IdSignoUmbral,
            TipoRastroAlmacenes.Melaza => IdSignoCajas,
            TipoRastroAlmacenes.Sal => IdSignoCajas,
            TipoRastroAlmacenes.TierraRoja => IdSignoCajas,
            TipoRastroAlmacenes.CafeCultiva => IdSignoCafe,
            TipoRastroAlmacenes.CafeCarga => IdSignoCafe,
            TipoRastroAlmacenes.EscarchaHielo => IdSignoHielo,
            _ => string.Empty,
        };

        public static string IdPersonaDeDibujoCafe(string idDibujo) => idDibujo switch
        {
            IdDibujoCultiva => IdPersonaCultiva,
            IdDibujoCarga => IdPersonaCarga,
            _ => string.Empty,
        };

        public static string IdFormaDeDibujoCafe(string idDibujo) => idDibujo switch
        {
            IdDibujoCultiva => IdFormaCultiva,
            IdDibujoCarga => IdFormaCarga,
            _ => string.Empty,
        };
    }
}
