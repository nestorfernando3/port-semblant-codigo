namespace PortSemblant.Mercado
{
    public readonly struct EstadoProgresoMercado
    {
        public readonly bool UmbralHecho;
        public readonly bool FritoHecho;
        public readonly bool HieloHecho;
        public readonly bool VivoHecho;
        public readonly bool SecoHecho;
        public readonly bool SiluetaDespierta;
        public readonly bool SalidaHeredadaAbierta;

        public EstadoProgresoMercado(
            bool umbralHecho,
            bool fritoHecho,
            bool hieloHecho,
            bool vivoHecho,
            bool secoHecho,
            bool siluetaDespierta,
            bool salidaHeredadaAbierta = false)
        {
            UmbralHecho = umbralHecho;
            FritoHecho = fritoHecho;
            HieloHecho = hieloHecho;
            VivoHecho = vivoHecho;
            SecoHecho = secoHecho;
            SiluetaDespierta = siluetaDespierta;
            SalidaHeredadaAbierta = salidaHeredadaAbierta;
        }

        public int PuestosHechos =>
            (FritoHecho ? 1 : 0) + (HieloHecho ? 1 : 0) + (VivoHecho ? 1 : 0) + (SecoHecho ? 1 : 0);

        /// <summary>Lo que cuenta la tarjeta: las cestas de la entrada también son un letrero que se distingue.</summary>
        public int LetrerosHechos => (UmbralHecho ? 1 : 0) + PuestosHechos;

        public bool CuatroPuestosHechos => FritoHecho && HieloHecho && VivoHecho && SecoHecho;
        public bool Terminado => (UmbralHecho && CuatroPuestosHechos) || SalidaHeredadaAbierta;

        public bool EstaPuestoPrincipalHecho(string idSigno) => idSigno switch
        {
            "frito" => FritoHecho,
            "hielo" => HieloHecho,
            "vivo" => VivoHecho,
            "seco" => SecoHecho,
            _ => false,
        };
    }

    /// <summary>
    /// Progresión del Mercado de Hierro:
    /// tras las cestas (acto 1), las cuatro búsquedas de la nave quedan abiertas a la vez y en cualquier orden.
    /// Los actos cuentan puestos principales con color, no una secuencia fija.
    /// La Silueta despierta al colgar en el tercer puesto principal (cuando ya hay dos con color).
    /// </summary>
    public static class LogicaActosMercado
    {
        public const string ClaveObjetivo = "mercado.objetivo";
        public const string ClaveAhoraPezAmbiguo = "mercado.ahora.soltar_pez";
        public const int TotalLetreros = 5;

        public static int CalcularActo(EstadoProgresoMercado p)
        {
            if (p.SalidaHeredadaAbierta) return 5;
            if (!p.UmbralHecho) return 1;
            if (p.CuatroPuestosHechos) return 5;
            if (p.PuestosHechos < 2) return 2;
            return p.SiluetaDespierta ? 4 : 3;
        }

        public static bool DebeDespertarSiluetaAlColgar(EstadoProgresoMercado p, string idSignoColgado)
        {
            if (p.SalidaHeredadaAbierta || p.SiluetaDespierta || p.CuatroPuestosHechos || !p.UmbralHecho) return false;
            if (p.PuestosHechos < 2) return false;
            bool esPrincipal = idSignoColgado is "frito" or "hielo" or "vivo" or "seco";
            return esPrincipal && !p.EstaPuestoPrincipalHecho(idSignoColgado);
        }

        public static bool DebeEstarSiluetaActivaAlRestaurar(EstadoProgresoMercado p)
        {
            if (p.SalidaHeredadaAbierta || p.CuatroPuestosHechos || !p.UmbralHecho) return false;
            // Si al restaurar ya hay tres puestos principales con color, la Silueta despertó con el tercero.
            return p.PuestosHechos >= 3;
        }

        public static bool DibujoDisponibleEnActo(DefinicionDibujoMercado def, int actoActual)
        {
            if (def == null) return false;
            if (actoActual <= 1) return def.actoAparicion <= 1;
            // A partir del acto 2 todos los dibujos del Mercado están abiertos a la vez en cualquier orden.
            return true;
        }

        public static string CalcularClaveAhora(
            EstadoProgresoMercado progreso,
            bool llevandoDibujo,
            bool siluetaAmenazando,
            bool hayDibujoValidoColgadoSinColor,
            bool primerTironPendiente = false,
            string claveRumorMasCercano = null,
            bool dibujoEsAmbiguo = false)
        {
            if (progreso.Terminado) return "mercado.ahora.salida";
            if (siluetaAmenazando) return "mercado.ahora.silueta";
            if (llevandoDibujo) return dibujoEsAmbiguo ? ClaveAhoraPezAmbiguo : "mercado.ahora.colgar";
            if (hayDibujoValidoColgadoSinColor) return "mercado.ahora.mirar";
            if (primerTironPendiente) return "mercado.ahora.tirar";
            if (!string.IsNullOrEmpty(claveRumorMasCercano)) return claveRumorMasCercano;
            return "mercado.ahora.atrapar";
        }
    }
}
