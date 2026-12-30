namespace PortSemblant.Continuidad
{
    /// <summary>
    /// Motivo físico (peso y uso real) que dispara el gesto de apretar el nudo.
    /// El gesto nunca se rige por un reloj periódico.
    /// </summary>
    public enum MotivoGestoNudo
    {
        Ninguno = 0,
        AlCogerCesta = 1,
        AlCambiarDeLado = 2,
        TrasCaminarUnTrecho = 3,
        PorPesoDeCarga = 4,
    }
}
