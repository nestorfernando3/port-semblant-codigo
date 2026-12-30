using System;
using UnityEngine;

namespace PortSemblant.Mercado.Intercambio
{
    /// <summary>Los siete tratos propios del Mercado (incluidos los dos dibujos del puesto de secado).</summary>
    public enum TipoTratoMercado
    {
        CestasMar = 0,
        Frito = 1,
        Hielo = 2,
        Vivo = 3,
        SecoRegatea = 4,
        SecoReparte = 5,
        Toldos = 6,
    }

    public enum FaseTratoMercado
    {
        Inactivo = 0,
        Senalar = 1,
        Elegir = 2,
        PrepararOPesar = 3,
        PasarMercancia = 4,
        DarACambio = 5,
        Despedida = 6,
    }

    public enum TipoPagoTrato
    {
        Moneda = 0,
        Huevo = 1,
        PromesaMano = 2,
    }

    public enum MotivoCorteIntercambio
    {
        Ninguno = 0,
        FiguraSeFue = 1,
        SiluetaLlego = 2,
        OtroTrato = 3,
        CambioDeMundo = 4,
        SignoRetirado = 5,
        ParticipanteNulo = 6,
    }

    /// <summary>
    /// Definición declarativa de un intercambio entre comprador y vendedor en espacio local del puesto.
    /// </summary>
    public readonly struct DefinicionTratoMercado
    {
        public readonly TipoTratoMercado Tipo;
        public readonly string IdSigno;
        public readonly string IdPersona;
        public readonly float DuracionTotal;
        public readonly TipoPagoTrato TipoPago;
        public readonly bool EsRegateo;
        public readonly bool EsReparto;
        public readonly bool UsaRomana;
        public readonly float PesoMercancia;

        // Puntos de escena en espacio local de SignoEnEscena (+Z hacia el pasillo).
        public readonly Vector3 PosVendedorLocal;
        public readonly Vector3 PosCompradorLocal;
        public readonly Vector3 PuntoSenalarLocal;
        public readonly Vector3 PuntoRecogerLocal;
        public readonly Vector3 PuntoPrepararLocal;
        public readonly Vector3 PuntoTraspasoLocal;
        public readonly Vector3 PuntoPagoLocal;

        // Límites temporales de cada tiempo del trato (en segundos).
        public readonly float TFinSenalar;
        public readonly float TFinElegir;
        public readonly float TFinPreparar;
        public readonly float TFinTraspaso;
        public readonly float TFinPago;

        public DefinicionTratoMercado(
            TipoTratoMercado tipo,
            string idSigno,
            string idPersona,
            float duracionTotal,
            TipoPagoTrato tipoPago,
            bool esRegateo,
            bool esReparto,
            bool usaRomana,
            float pesoMercancia,
            Vector3 posVendedorLocal,
            Vector3 posCompradorLocal,
            Vector3 puntoSenalarLocal,
            Vector3 puntoRecogerLocal,
            Vector3 puntoPrepararLocal,
            Vector3 puntoTraspasoLocal,
            Vector3 puntoPagoLocal,
            float tFinSenalar,
            float tFinElegir,
            float tFinPreparar,
            float tFinTraspaso,
            float tFinPago)
        {
            Tipo = tipo;
            IdSigno = idSigno;
            IdPersona = idPersona;
            DuracionTotal = duracionTotal;
            TipoPago = tipoPago;
            EsRegateo = esRegateo;
            EsReparto = esReparto;
            UsaRomana = usaRomana;
            PesoMercancia = pesoMercancia;
            PosVendedorLocal = posVendedorLocal;
            PosCompradorLocal = posCompradorLocal;
            PuntoSenalarLocal = puntoSenalarLocal;
            PuntoRecogerLocal = puntoRecogerLocal;
            PuntoPrepararLocal = puntoPrepararLocal;
            PuntoTraspasoLocal = puntoTraspasoLocal;
            PuntoPagoLocal = puntoPagoLocal;
            TFinSenalar = tFinSenalar;
            TFinElegir = tFinElegir;
            TFinPreparar = tFinPreparar;
            TFinTraspaso = tFinTraspaso;
            TFinPago = tFinPago;
        }

        public string ClaveUnica => $"{IdSigno}|{IdPersona}";
        public float TiempoPicoPreparar => (TFinElegir + TFinPreparar) * 0.5f;
        public float TiempoPicoTraspaso => Mathf.Lerp(TFinPreparar, TFinTraspaso, 0.48f);
        public float TiempoPicoPago => Mathf.Lerp(TFinTraspaso, TFinPago, 0.50f);
    }

    /// <summary>
    /// Catálogo y lógica pura de tiempos de los siete intercambios del Mercado.
    /// Todos duran entre 4,8 s y 5,6 s (dentro del margen de 4 a 6 segundos).
    /// Las posiciones respetan el mostrador (z local en [0,20..1,20]) sin atravesar madera ni carteles.
    /// </summary>
    public static class CatalogoTratosMercado
    {
        public static readonly DefinicionTratoMercado[] Todos =
        {
            // 1. Umbral de las cestas: frente abierto ante la cesta del mar (despejado de ambos letreros en z=1,32).
            new(
                TipoTratoMercado.CestasMar, "umbral-cestas", "quien-recoge-cestas",
                duracionTotal: 4.8f, TipoPagoTrato.Moneda,
                esRegateo: false, esReparto: false, usaRomana: false, pesoMercancia: 0.03f,
                posVendedorLocal: new Vector3(-0.38f, 0f, 1.88f),
                posCompradorLocal: new Vector3(0.50f, 0f, 2.26f),
                puntoSenalarLocal: new Vector3(-0.92f, 0.96f, 0.95f),
                puntoRecogerLocal: new Vector3(-0.72f, 1.02f, 1.38f),
                puntoPrepararLocal: new Vector3(-0.10f, 1.14f, 1.98f),
                puntoTraspasoLocal: new Vector3(0.06f, 1.18f, 2.08f),
                puntoPagoLocal: new Vector3(0.06f, 1.15f, 2.06f),
                tFinSenalar: 0.78f, tFinElegir: 1.50f, tFinPreparar: 2.55f, tFinTraspaso: 3.55f, tFinPago: 4.45f),

            // 2. Lo fríe: hueco despejado junto al caldero (x=0,42), cucurucho caliente y moneda.
            new(
                TipoTratoMercado.Frito, "frito", "quien-frie",
                duracionTotal: 5.2f, TipoPagoTrato.Moneda,
                esRegateo: false, esReparto: false, usaRomana: false, pesoMercancia: 0.025f,
                posVendedorLocal: new Vector3(0.42f, 0f, 0.08f),
                posCompradorLocal: new Vector3(0.42f, 0f, 1.30f),
                puntoSenalarLocal: new Vector3(-0.48f, 1.38f, 0.72f),
                puntoRecogerLocal: new Vector3(0.02f, 1.28f, 0.62f),
                puntoPrepararLocal: new Vector3(0.42f, 1.24f, 0.56f),
                puntoTraspasoLocal: new Vector3(0.45f, 1.25f, 0.69f),
                puntoPagoLocal: new Vector3(0.38f, 1.23f, 0.69f),
                tFinSenalar: 0.85f, tFinElegir: 1.65f, tFinPreparar: 2.80f, tFinTraspaso: 3.90f, tFinPago: 4.85f),

            // 3. Solo vende hielo: hueco limpio a la derecha del serrón (x=1,22), bloque de hielo por un huevo.
            new(
                TipoTratoMercado.Hielo, "hielo", "quien-vende-hielo",
                duracionTotal: 5.2f, TipoPagoTrato.Huevo,
                esRegateo: false, esReparto: false, usaRomana: false, pesoMercancia: 0.06f,
                posVendedorLocal: new Vector3(1.22f, 0f, 0.08f),
                posCompradorLocal: new Vector3(1.22f, 0f, 1.30f),
                puntoSenalarLocal: new Vector3(0.15f, 1.34f, 0.72f),
                puntoRecogerLocal: new Vector3(0.72f, 1.24f, 0.62f),
                puntoPrepararLocal: new Vector3(1.22f, 1.20f, 0.56f),
                puntoTraspasoLocal: new Vector3(1.25f, 1.24f, 0.69f),
                puntoPagoLocal: new Vector3(1.18f, 1.22f, 0.69f),
                tFinSenalar: 0.82f, tFinElegir: 1.60f, tFinPreparar: 2.82f, tFinTraspaso: 3.92f, tFinPago: 4.88f),

            // 4. Lo trae vivo: hueco entre tina y caja (x=0,46), pesa balde en romana de mano y moneda.
            new(
                TipoTratoMercado.Vivo, "vivo", "quien-lo-trae-vivo",
                duracionTotal: 5.4f, TipoPagoTrato.Moneda,
                esRegateo: false, esReparto: false, usaRomana: true, pesoMercancia: 0.05f,
                posVendedorLocal: new Vector3(0.46f, 0f, 0.08f),
                posCompradorLocal: new Vector3(0.46f, 0f, 1.20f),
                puntoSenalarLocal: new Vector3(-0.35f, 1.32f, 0.72f),
                puntoRecogerLocal: new Vector3(0.08f, 1.24f, 0.62f),
                puntoPrepararLocal: new Vector3(0.46f, 1.48f, 0.58f),
                puntoTraspasoLocal: new Vector3(0.49f, 1.30f, 0.69f),
                puntoPagoLocal: new Vector3(0.42f, 1.23f, 0.69f),
                tFinSenalar: 0.85f, tFinElegir: 1.65f, tFinPreparar: 2.95f, tFinTraspaso: 4.05f, tFinPago: 5.05f),

            // 5a. Seca el pescado (Uso A: quien seca REGATEA): centro abierto (x=-0,15), regateo visible y moneda.
            new(
                TipoTratoMercado.SecoRegatea, "seco", "quien-seca",
                duracionTotal: 5.6f, TipoPagoTrato.Moneda,
                esRegateo: true, esReparto: false, usaRomana: false, pesoMercancia: 0.035f,
                posVendedorLocal: new Vector3(-0.15f, 0f, 0.08f),
                posCompradorLocal: new Vector3(-0.15f, 0f, 1.30f),
                puntoSenalarLocal: new Vector3(-0.62f, 1.48f, 0.72f),
                puntoRecogerLocal: new Vector3(-0.44f, 1.34f, 0.64f),
                puntoPrepararLocal: new Vector3(-0.15f, 1.24f, 0.58f),
                puntoTraspasoLocal: new Vector3(-0.12f, 1.26f, 0.69f),
                puntoPagoLocal: new Vector3(-0.18f, 1.23f, 0.69f),
                tFinSenalar: 0.80f, tFinElegir: 1.65f, tFinPreparar: 3.15f, tFinTraspaso: 4.25f, tFinPago: 5.25f),

            // 5b. Seca el pescado (Uso B: quien pesca REPARTE): paso abierto al sur del puesto, despejado de la red (x=3,15).
            new(
                TipoTratoMercado.SecoReparte, "seco", "quien-pesca",
                duracionTotal: 5.4f, TipoPagoTrato.PromesaMano,
                esRegateo: false, esReparto: true, usaRomana: false, pesoMercancia: 0.04f,
                posVendedorLocal: new Vector3(1.58f, 0f, 2.02f),
                posCompradorLocal: new Vector3(1.58f, 0f, 3.04f),
                puntoSenalarLocal: new Vector3(2.45f, 0.92f, 2.15f),
                puntoRecogerLocal: new Vector3(2.05f, 1.04f, 2.10f),
                puntoPrepararLocal: new Vector3(1.58f, 1.16f, 2.40f),
                puntoTraspasoLocal: new Vector3(1.62f, 1.20f, 2.53f),
                puntoPagoLocal: new Vector3(1.58f, 1.16f, 2.53f),
                tFinSenalar: 0.82f, tFinElegir: 1.65f, tFinPreparar: 2.85f, tFinTraspaso: 3.95f, tFinPago: 5.05f),

            // 6. Los toldos (opcional): hueco limpio (x=0,45), rollo de lona rayada y promesa con la mano.
            new(
                TipoTratoMercado.Toldos, "toldos", "quien-tiende-toldo",
                duracionTotal: 4.8f, TipoPagoTrato.PromesaMano,
                esRegateo: false, esReparto: false, usaRomana: false, pesoMercancia: 0.035f,
                posVendedorLocal: new Vector3(0.45f, 0f, 0.10f),
                posCompradorLocal: new Vector3(0.45f, 0f, 1.28f),
                puntoSenalarLocal: new Vector3(-0.68f, 1.34f, 0.72f),
                puntoRecogerLocal: new Vector3(-0.18f, 1.26f, 0.60f),
                puntoPrepararLocal: new Vector3(0.45f, 1.22f, 0.56f),
                puntoTraspasoLocal: new Vector3(0.47f, 1.25f, 0.69f),
                puntoPagoLocal: new Vector3(0.45f, 1.24f, 0.69f),
                tFinSenalar: 0.78f, tFinElegir: 1.50f, tFinPreparar: 2.55f, tFinTraspaso: 3.55f, tFinPago: 4.48f),
        };

        public static bool Buscar(string idSigno, string idPersona, out DefinicionTratoMercado def)
        {
            for (int i = 0; i < Todos.Length; i++)
            {
                DefinicionTratoMercado d = Todos[i];
                if (!string.Equals(d.IdSigno, idSigno, StringComparison.Ordinal)) continue;
                if (string.IsNullOrEmpty(idPersona) || string.Equals(d.IdPersona, idPersona, StringComparison.Ordinal))
                {
                    def = d;
                    return true;
                }
            }
            def = default;
            return false;
        }

        public static FaseTratoMercado EvaluarFase(in DefinicionTratoMercado def, float tiempo)
        {
            if (tiempo < 0f || tiempo >= def.DuracionTotal) return FaseTratoMercado.Inactivo;
            if (tiempo < def.TFinSenalar) return FaseTratoMercado.Senalar;
            if (tiempo < def.TFinElegir) return FaseTratoMercado.Elegir;
            if (tiempo < def.TFinPreparar) return FaseTratoMercado.PrepararOPesar;
            if (tiempo < def.TFinTraspaso) return FaseTratoMercado.PasarMercancia;
            if (tiempo < def.TFinPago) return FaseTratoMercado.DarACambio;
            return FaseTratoMercado.Despedida;
        }

        /// <summary>
        /// Con movimiento reducido, cada trato se cuenta en dos composiciones fijas:
        /// 1 = entrega de mercancía en ambas manos; 2 = pago o promesa a cambio.
        /// </summary>
        public static int ComposicionReducida(in DefinicionTratoMercado def, float tiempo)
        {
            float mitad = def.DuracionTotal * 0.5f;
            return tiempo < mitad ? 1 : 2;
        }
    }
}
