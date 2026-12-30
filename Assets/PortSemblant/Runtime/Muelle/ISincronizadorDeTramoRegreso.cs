namespace PortSemblant.Muelle
{
    /// <summary>
    /// Contrato modular para que cada tramo del Regreso reconstruya de inmediato y sin residuos
    /// manos, objetos y posturas de la gente haciendo sola lo que se jugó en su barrio,
    /// según el uso elegido o restaurando la grisalla inicial si el signo quedó sin rehacer.
    /// </summary>
    public interface ISincronizadorDeTramoRegreso
    {
        bool EstadoActivoRegreso { get; }
        int IndiceUsoRegreso { get; }
        void AsegurarEstadoBaseRegreso();
        void AplicarUsoRegreso(int indiceUso, string idPersona, string forma);
        void RestaurarEstadoBaseRegreso();
    }
}
