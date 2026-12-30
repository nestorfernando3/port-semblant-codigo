using System;
using UnityEngine;

namespace PortSemblant.Mundos
{
    public enum ResultadoPasoRevelador
    {
        Nada = 0,
        ManchaBebida = 1,
        HuellaRealAvanzada = 2,
        TrampaImpresaDescubierta = 3,
        FotografoEncontrado = 4,
        RastroSecado = 5,
    }

    /// <summary>
    /// Lógica pura de la mancha de revelador en El Pasaje (combina Rastrear del Barrio 2):
    /// beber la mancha junto al trípode vacío tiñe la línea y hace visibles tanto las huellas reales
    /// (irregulares, de persona) como las impresas por la Silueta (idénticas).
    /// Las huellas se secan poco a poco; volver a tocar la mancha o una huella recién descubierta
    /// refresca la tinta sin atascar nunca al jugador.
    /// </summary>
    public sealed class RastroReveladorPasaje
    {
        public const float DuracionHumedadCompleta = 34f;
        public const float RefrescoPorHuellaNueva = 7.5f;
        public const float RadioManchaOrigen = 2.6f;
        public const float RadioHuella = 2.15f;
        public const float RadioFotografoEscondido = 3.2f;

        ConfiguracionPartidaPasaje config;
        float tiempoHumedadRestante;
        int mayorIndiceRealAlcanzado = -1;
        bool trampaDescubierta;
        bool fotografoEncontrado;
        bool fotografoEnTripode;

        public bool TieneReveladorEnLinea => tiempoHumedadRestante > 0f;
        public float HumedadNormalizada => Mathf.Clamp01(tiempoHumedadRestante / DuracionHumedadCompleta);
        public float TiempoHumedadRestante => tiempoHumedadRestante;
        public int MayorIndiceRealAlcanzado => mayorIndiceRealAlcanzado;
        public bool TrampaDescubierta => trampaDescubierta;
        public bool FotografoEncontrado => fotografoEncontrado;
        public bool FotografoEnTripode => fotografoEnTripode;
        public ConfiguracionPartidaPasaje Configuracion => config;

        public void Configurar(ConfiguracionPartidaPasaje nuevaConfig)
        {
            config = nuevaConfig ?? SemillaYVariacionPasaje.Generar(SemillaYVariacionPasaje.SemillaPorDefecto);
            tiempoHumedadRestante = 0f;
            mayorIndiceRealAlcanzado = -1;
            trampaDescubierta = false;
            fotografoEncontrado = false;
            fotografoEnTripode = false;
        }

        public void RestaurarEstado(bool encontrado, bool enTripode, bool trampaVista, int indiceAlcanzado)
        {
            fotografoEncontrado = encontrado || enTripode;
            fotografoEnTripode = enTripode;
            trampaDescubierta = trampaVista;
            mayorIndiceRealAlcanzado = indiceAlcanzado;
            if (fotografoEnTripode) tiempoHumedadRestante = 0f;
        }

        public bool EstaCercaDeManchaOrigen(Vector2 posFiguraXZ)
        {
            if (config == null) return false;
            return (posFiguraXZ - config.PosicionManchaOrigenXZ).sqrMagnitude <= RadioManchaOrigen * RadioManchaOrigen;
        }

        public ResultadoPasoRevelador IntentarBeberMancha(Vector2 posFiguraXZ)
        {
            if (config == null || fotografoEncontrado) return ResultadoPasoRevelador.Nada;
            if (!EstaCercaDeManchaOrigen(posFiguraXZ)) return ResultadoPasoRevelador.Nada;

            tiempoHumedadRestante = DuracionHumedadCompleta;
            return ResultadoPasoRevelador.ManchaBebida;
        }

        /// <summary>
        /// Avanza el secado del revelador y evalúa si la figura pisó nuevas huellas reales o llegó
        /// a la trampa impresa de la Silueta.
        /// </summary>
        public ResultadoPasoRevelador Actualizar(Vector2 posFiguraXZ, float dt)
        {
            if (config == null || fotografoEnTripode) return ResultadoPasoRevelador.Nada;
            dt = Mathf.Clamp(dt, 0f, 0.25f);

            bool estabaTeñida = tiempoHumedadRestante > 0f;
            if (tiempoHumedadRestante > 0f)
                tiempoHumedadRestante = Mathf.Max(0f, tiempoHumedadRestante - dt);

            if (estabaTeñida && tiempoHumedadRestante <= 0f && !fotografoEncontrado)
                return ResultadoPasoRevelador.RastroSecado;

            if (!fotografoEncontrado && tiempoHumedadRestante > 0f)
            {
                HuellaReveladorDato[] reales = config.HuellasReales;
                for (int i = mayorIndiceRealAlcanzado + 1; i < reales.Length; i++)
                {
                    if ((posFiguraXZ - reales[i].PosicionXZ).sqrMagnitude <= RadioHuella * RadioHuella)
                    {
                        mayorIndiceRealAlcanzado = i;
                        tiempoHumedadRestante = Mathf.Min(DuracionHumedadCompleta, tiempoHumedadRestante + RefrescoPorHuellaNueva);
                        return ResultadoPasoRevelador.HuellaRealAvanzada;
                    }
                }

                if (!trampaDescubierta &&
                    (posFiguraXZ - config.PosicionTrampaSiluetaXZ).sqrMagnitude <= RadioHuella * RadioHuella)
                {
                    trampaDescubierta = true;
                    return ResultadoPasoRevelador.TrampaImpresaDescubierta;
                }
            }

            return ResultadoPasoRevelador.Nada;
        }

        /// <summary>
        /// Descubre a quien fotografió cuando el jugador sigue el rastro con revelador activo en la línea
        /// y lo alcanza o mete en su marco en el escondite de esta partida.
        /// Nunca se dispara por accidente antes de beber la mancha de revelador.
        /// </summary>
        public bool IntentarDescubrirFotografo(Vector2 posFiguraXZ, MarcoCaminablePasaje marco)
        {
            if (config == null || fotografoEncontrado || !TieneReveladorEnLinea) return false;

            Vector2 posEscondido = config.EsconditeFotografo.PosicionXZ;
            bool dentroMarco = marco != null && marco.EvaluarPunto(posEscondido, 0.85f) == EstadoEnMarcoPasaje.DentroPostal;
            bool cercaFigura = (posFiguraXZ - posEscondido).sqrMagnitude <= RadioFotografoEscondido * RadioFotografoEscondido;

            if (!dentroMarco && !cercaFigura) return false;

            fotografoEncontrado = true;
            return true;
        }

        public void MarcarFotografoEnTripode()
        {
            fotografoEncontrado = true;
            fotografoEnTripode = true;
            tiempoHumedadRestante = 0f;
        }

        /// <summary>
        /// Visibilidad (0..1) de cada huella real según humedad y cercanía al punto ya recorrido.
        /// </summary>
        public float CalcularVisibilidadHuellaReal(int indice)
        {
            if (config == null || fotografoEnTripode || tiempoHumedadRestante <= 0f) return 0f;
            if (indice < 0 || indice >= config.HuellasReales.Length) return 0f;

            // Revela un tramo adelantado respecto a la última huella pisada para invitar a caminar y mirar.
            int ventana = mayorIndiceRealAlcanzado + 4;
            if (indice > ventana) return 0f;
            return HumedadNormalizada;
        }

        public float CalcularVisibilidadHuellaFalsa(int indice)
        {
            if (config == null || fotografoEnTripode || tiempoHumedadRestante <= 0f) return 0f;
            if (indice < 0 || indice >= config.HuellasImpresasSilueta.Length) return 0f;
            return HumedadNormalizada * (trampaDescubierta ? 0.35f : 0.92f);
        }
    }
}
