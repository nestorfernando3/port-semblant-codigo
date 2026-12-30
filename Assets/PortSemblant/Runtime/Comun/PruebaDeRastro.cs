using PortSemblant.Juego;

namespace PortSemblant.Comun
{
    /// <summary>
    /// Ramas disponibles en la primera bifurcación de Almacenes al probar el nudo por contacto.
    /// </summary>
    public enum RamaDeBifurcacion
    {
        Ninguna = 0,
        Prensa = 1,
        Transporte = 2,
    }

    /// <summary>
    /// Evidencia material visible en la rama de transporte del cruce, derivada del uso de secado del Mercado.
    /// Sin dato de secado permanece neutral y no atribuye ninguna decisión.
    /// </summary>
    public enum MarcaMaterialEnCruce
    {
        Neutral = 0,
        ImpresionDeCuerdaEntreSuperficies = 1,
        BordeMojadoDeCesta = 2,
    }

    /// <summary>
    /// Diferencia que revela la prueba por contacto entre lo impreso por una prensa y lo dejado por el transporte.
    /// </summary>
    public enum LecturaDeContacto
    {
        Ninguna = 0,
        RepeticionDePrensa = 1,
        ContactoDeTransporte = 2,
    }

    /// <summary>
    /// Efecto observable que el cruce de Almacenes deberá mostrar al recibir cada suceso.
    /// </summary>
    public enum EfectoVisualEnCruce
    {
        CruceEnReposo = 0,
        RepeticionHastaBordeDePlancha = 1,
        ImpresionDeCuerdaEntreSuperficies = 2,
        BordeMojadoDeCesta = 3,
        ContactoDeCargaNeutral = 4,
    }

    /// <summary>
    /// Suceso que el seguimiento de huellas entrega a <see cref="PruebaDeRastro"/> en la bifurcación.
    /// </summary>
    public enum TipoSucesoDeRastro
    {
        Ninguno = 0,
        ProbarContacto = 1,
        VolverAlCruce = 2,
        Cancelar = 3,
    }

    /// <summary>
    /// Entrada compacta que conecta el seguimiento de huellas de Almacenes con la prueba por contacto del cruce.
    /// </summary>
    public readonly struct SucesoDeRastro
    {
        public readonly TipoSucesoDeRastro Tipo;
        public readonly RamaDeBifurcacion Rama;

        public SucesoDeRastro(TipoSucesoDeRastro tipo, RamaDeBifurcacion rama)
        {
            Tipo = tipo;
            Rama = rama;
        }

        public static SucesoDeRastro Probar(RamaDeBifurcacion rama) =>
            new(TipoSucesoDeRastro.ProbarContacto, rama);

        public static SucesoDeRastro VolverAlCruce() =>
            new(TipoSucesoDeRastro.VolverAlCruce, RamaDeBifurcacion.Ninguna);

        public static SucesoDeRastro Cancelar() =>
            new(TipoSucesoDeRastro.Cancelar, RamaDeBifurcacion.Ninguna);
    }

    /// <summary>
    /// Resultado inmutable en memoria que describe qué debe mostrar el cruce tras un suceso.
    /// Nunca certifica origen, no escribe progreso y no impone contador ni orden obligatorio.
    /// </summary>
    public readonly struct EfectoEnCruce
    {
        public readonly TipoSucesoDeRastro Suceso;
        public readonly RamaDeBifurcacion RamaActiva;
        public readonly RamaDeBifurcacion RamaAnterior;
        public readonly MarcaMaterialEnCruce MarcaEnCruce;
        public readonly LecturaDeContacto Lectura;
        public readonly EfectoVisualEnCruce EfectoVisual;
        public readonly bool AportaInformacion;
        public readonly bool AnticipaRepeticionDePrensa;
        public readonly bool FueCancelado;

        public EfectoEnCruce(
            TipoSucesoDeRastro suceso,
            RamaDeBifurcacion ramaActiva,
            RamaDeBifurcacion ramaAnterior,
            MarcaMaterialEnCruce marcaEnCruce,
            LecturaDeContacto lectura,
            EfectoVisualEnCruce efectoVisual,
            bool aportaInformacion,
            bool anticipaRepeticionDePrensa,
            bool fueCancelado)
        {
            Suceso = suceso;
            RamaActiva = ramaActiva;
            RamaAnterior = ramaAnterior;
            MarcaEnCruce = marcaEnCruce;
            Lectura = lectura;
            EfectoVisual = efectoVisual;
            AportaInformacion = aportaInformacion;
            AnticipaRepeticionDePrensa = anticipaRepeticionDePrensa;
            FueCancelado = fueCancelado;
        }

        /// <summary>El cruce queda en reposo cuando no hay ninguna rama en prueba activa.</summary>
        public bool EnCruce => RamaActiva == RamaDeBifurcacion.Ninguna;

        /// <summary>Volver al cruce permanece disponible en todo momento, sin encerrar al jugador en ninguna rama.</summary>
        public bool PermiteVolverAlCruce => true;

        /// <summary>Seguir una mancha o probar un contacto nunca certifica el origen de la mercancía.</summary>
        public bool CertificaOrigen => false;
    }

    /// <summary>
    /// Regla pura en memoria para la prueba por contacto del nudo en la primera bifurcación de Almacenes (P4).
    /// Recibe únicamente <c>idPersona</c> del signo de secado guardado (<c>quien-seca</c> o <c>quien-pesca</c>;
    /// integración lo enlazará luego con <c>UsoDeSecado</c>) sin duplicar la lectura de partidas,
    /// sin escribir progreso, sin autorresolver y sin contador ni texto visible.
    /// </summary>
    public sealed class PruebaDeRastro
    {
        public const string IdPersonaQuienSeca = LecturaDeSecado.IdPersonaQuienSeca;
        public const string IdPersonaQuienPesca = LecturaDeSecado.IdPersonaQuienPesca;

        MarcaMaterialEnCruce marcaEnCruce;
        RamaDeBifurcacion ramaActiva;
        EfectoEnCruce efectoActual;

        public PruebaDeRastro(string idPersonaSecado = null)
            : this(LecturaDeSecado.DesdePersona(idPersonaSecado))
        {
        }

        public PruebaDeRastro(UsoDeSecado usoDeSecado)
        {
            marcaEnCruce = ResolverMarcaDeSecado(usoDeSecado);
            ramaActiva = RamaDeBifurcacion.Ninguna;
            efectoActual = ConstruirEfecto(
                TipoSucesoDeRastro.Ninguno,
                RamaDeBifurcacion.Ninguna,
                RamaDeBifurcacion.Ninguna,
                marcaEnCruce,
                fueCancelado: false);
        }

        public MarcaMaterialEnCruce MarcaEnCruce => marcaEnCruce;
        public bool TieneDecisionDeSecado => marcaEnCruce != MarcaMaterialEnCruce.Neutral;
        public RamaDeBifurcacion RamaActiva => ramaActiva;
        public bool EnCruce => ramaActiva == RamaDeBifurcacion.Ninguna;
        public EfectoEnCruce EfectoActual => efectoActual;

        /// <summary>
        /// Traduce el identificador de persona del signo de secado a la marca material del cruce.
        /// Cualquier valor ausente o distinto de los dos usos reconocidos queda neutral sin inventar decisión.
        /// </summary>
        public static MarcaMaterialEnCruce ResolverMarcaDeSecado(string idPersonaSecado) =>
            ResolverMarcaDeSecado(LecturaDeSecado.DesdePersona(idPersonaSecado));

        /// <summary>Traduce el uso de secado (<see cref="UsoDeSecado"/>) a la marca material del cruce.</summary>
        public static MarcaMaterialEnCruce ResolverMarcaDeSecado(UsoDeSecado uso) => uso switch
        {
            UsoDeSecado.QuienSeca => MarcaMaterialEnCruce.ImpresionDeCuerdaEntreSuperficies,
            UsoDeSecado.QuienPesca => MarcaMaterialEnCruce.BordeMojadoDeCesta,
            _ => MarcaMaterialEnCruce.Neutral,
        };

        /// <summary>Al entrar o releer, consulta el progreso en memoria sin guardar otra elección.</summary>
        public EfectoEnCruce LeerPartida(DatosDeProgreso partida) =>
            CambiarMarca(ResolverMarcaDeSecado(LecturaDeSecado.DesdePartida(partida)));

        /// <summary>
        /// Actualiza la marca material del cruce ante una relectura del puesto de secado o cambio de guardado en memoria.
        /// </summary>
        public EfectoEnCruce ConfigurarUsoDeSecado(string idPersonaSecado) =>
            CambiarMarca(ResolverMarcaDeSecado(idPersonaSecado));

        /// <summary>Actualiza la marca material del cruce directamente desde <see cref="UsoDeSecado"/>.</summary>
        public EfectoEnCruce ConfigurarUsoDeSecado(UsoDeSecado usoDeSecado) =>
            CambiarMarca(ResolverMarcaDeSecado(usoDeSecado));

        EfectoEnCruce CambiarMarca(MarcaMaterialEnCruce marca)
        {
            marcaEnCruce = marca;
            efectoActual = ConstruirEfecto(
                efectoActual.Suceso,
                ramaActiva,
                efectoActual.RamaAnterior,
                marcaEnCruce,
                efectoActual.FueCancelado);
            return efectoActual;
        }

        /// <summary>
        /// Punto de entrada único para el seguimiento de huellas en la bifurcación.
        /// </summary>
        public EfectoEnCruce Aplicar(SucesoDeRastro suceso)
        {
            switch (suceso.Tipo)
            {
                case TipoSucesoDeRastro.ProbarContacto:
                    return Probar(suceso.Rama);

                case TipoSucesoDeRastro.VolverAlCruce:
                    return VolverAlCruce();

                case TipoSucesoDeRastro.Cancelar:
                    return Cancelar();

                default:
                    return efectoActual;
            }
        }

        /// <summary>
        /// Prueba por contacto una de las dos ramas del cruce (<see cref="RamaDeBifurcacion.Prensa"/> o
        /// <see cref="RamaDeBifurcacion.Transporte"/>). Ambas ramas aportan información en cualquier orden
        /// y pueden repetirse sin bloqueo.
        /// </summary>
        public EfectoEnCruce Probar(RamaDeBifurcacion rama)
        {
            if (rama != RamaDeBifurcacion.Prensa && rama != RamaDeBifurcacion.Transporte)
                return efectoActual;

            RamaDeBifurcacion anterior = ramaActiva;
            ramaActiva = rama;
            efectoActual = ConstruirEfecto(
                TipoSucesoDeRastro.ProbarContacto,
                ramaActiva,
                anterior,
                marcaEnCruce,
                fueCancelado: false);
            return efectoActual;
        }

        /// <summary>
        /// Devuelve el estado al punto de cruce con ambas ramas disponibles y la marca material intacta.
        /// </summary>
        public EfectoEnCruce VolverAlCruce()
        {
            RamaDeBifurcacion anterior = ramaActiva;
            ramaActiva = RamaDeBifurcacion.Ninguna;
            efectoActual = ConstruirEfecto(
                TipoSucesoDeRastro.VolverAlCruce,
                RamaDeBifurcacion.Ninguna,
                anterior,
                marcaEnCruce,
                fueCancelado: false);
            return efectoActual;
        }

        /// <summary>
        /// Descarta la prueba activa por interrupción (secado del hilo, pausa, desconexión o cancelación),
        /// conservando la marca del cruce y dejando ambas ramas listas para volver a probarse.
        /// </summary>
        public EfectoEnCruce Cancelar()
        {
            RamaDeBifurcacion anterior = ramaActiva;
            bool habiaPruebaActiva = anterior != RamaDeBifurcacion.Ninguna;
            ramaActiva = RamaDeBifurcacion.Ninguna;
            efectoActual = ConstruirEfecto(
                TipoSucesoDeRastro.Cancelar,
                RamaDeBifurcacion.Ninguna,
                anterior,
                marcaEnCruce,
                fueCancelado: habiaPruebaActiva);
            return efectoActual;
        }

        static EfectoEnCruce ConstruirEfecto(
            TipoSucesoDeRastro suceso,
            RamaDeBifurcacion ramaActiva,
            RamaDeBifurcacion ramaAnterior,
            MarcaMaterialEnCruce marcaEnCruce,
            bool fueCancelado)
        {
            if (ramaActiva == RamaDeBifurcacion.Prensa)
            {
                return new EfectoEnCruce(
                    suceso,
                    RamaDeBifurcacion.Prensa,
                    ramaAnterior,
                    marcaEnCruce,
                    LecturaDeContacto.RepeticionDePrensa,
                    EfectoVisualEnCruce.RepeticionHastaBordeDePlancha,
                    aportaInformacion: true,
                    anticipaRepeticionDePrensa: true,
                    fueCancelado: false);
            }

            if (ramaActiva == RamaDeBifurcacion.Transporte)
            {
                EfectoVisualEnCruce visualTransporte = marcaEnCruce switch
                {
                    MarcaMaterialEnCruce.ImpresionDeCuerdaEntreSuperficies => EfectoVisualEnCruce.ImpresionDeCuerdaEntreSuperficies,
                    MarcaMaterialEnCruce.BordeMojadoDeCesta => EfectoVisualEnCruce.BordeMojadoDeCesta,
                    _ => EfectoVisualEnCruce.ContactoDeCargaNeutral,
                };

                return new EfectoEnCruce(
                    suceso,
                    RamaDeBifurcacion.Transporte,
                    ramaAnterior,
                    marcaEnCruce,
                    LecturaDeContacto.ContactoDeTransporte,
                    visualTransporte,
                    aportaInformacion: true,
                    anticipaRepeticionDePrensa: false,
                    fueCancelado: false);
            }

            return new EfectoEnCruce(
                suceso,
                RamaDeBifurcacion.Ninguna,
                ramaAnterior,
                marcaEnCruce,
                LecturaDeContacto.Ninguna,
                EfectoVisualEnCruce.CruceEnReposo,
                aportaInformacion: false,
                anticipaRepeticionDePrensa: false,
                fueCancelado: fueCancelado);
        }
    }
}
