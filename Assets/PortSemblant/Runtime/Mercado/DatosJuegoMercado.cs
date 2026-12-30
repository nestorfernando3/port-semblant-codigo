using System;
using UnityEngine;

namespace PortSemblant.Mercado
{
    public enum ModoDibujoSuelto
    {
        Quieto = 0,
        Viento = 1,
        GaviotaPosada = 2,
    }

    [Serializable]
    public sealed class DefinicionDibujoMercado
    {
        public string idDibujo;
        public string icono;
        public ModoDibujoSuelto modoSuelto;
        public int actoAparicion = 1;
        public bool esOpcional;
        public bool esAmbiguo;
        public string[] demandasQueAtrae = Array.Empty<string>();
        public Vector3 posicionOrigen;
        public Vector3[] rutaViento = Array.Empty<Vector3>();
    }

    [Serializable]
    public sealed class ReglaAciertoPuesto
    {
        public string idDibujo;
        public string idSigno;
        public string idCosa;
        public string idPersona;
        public string idForma;
        public string idDemandaNecesaria;
    }

    [Serializable]
    public sealed class DefinicionDemandaMercado
    {
        public string idDemanda;
        public string icono;
        public string idSignoQueSatisface;
        public string idPersonaRequerida;
        public string claveVozIgual;
        public string[] idsPuestosElegibles = Array.Empty<string>();
    }

    /// <summary>
    /// Datos declarativos del juego del Mercado de Hierro: qué dibujo sirve en qué puesto,
    /// a quién atrae, cómo aparece suelto y qué busca cada compradora.
    /// </summary>
    [CreateAssetMenu(menuName = "Port-Semblant/Datos juego del mercado", fileName = "JuegoMercado")]
    public sealed class DatosJuegoMercado : ScriptableObject
    {
        public DefinicionDibujoMercado[] dibujos = Array.Empty<DefinicionDibujoMercado>();
        public ReglaAciertoPuesto[] aciertos = Array.Empty<ReglaAciertoPuesto>();
        public DefinicionDemandaMercado[] demandas = Array.Empty<DefinicionDemandaMercado>();
        public string[] puestosPrincipales = { "frito", "hielo", "vivo", "seco" };
        public string idUmbral = "umbral-cestas";
        public string idPuestoDobleUso = "seco";
        public string idPuestoOpcional = "toldos";

        public TablaDeDibujosMercado ConstruirTabla() => new(dibujos, aciertos, demandas);
    }
}
