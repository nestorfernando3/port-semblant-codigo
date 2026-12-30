using System;
using UnityEngine;

namespace PortSemblant.Mercado
{
    public enum TipoAccionMercado
    {
        Ninguna = 0,
        DistraerSilueta = 1,
        ColgarDibujo = 2,
        AtraparSartenRodante = 3,
        AtraparDibujo = 4,
        TirarObjeto = 5,
        DescolgarDibujo = 6,
        SoltarDibujo = 7,
    }

    /// <summary>
    /// Decisión única de acción del Mercado calculada cada fotograma:
    /// el aviso la muestra y pulsar la tecla ejecuta exactamente este objeto.
    /// </summary>
    public readonly struct AccionSenalada : IEquatable<AccionSenalada>
    {
        public readonly TipoAccionMercado Tipo;
        public readonly object Objeto;
        public readonly Vector3 Punto;
        public readonly float Distancia;
        public readonly bool EnAlcance;
        public readonly string ClaveVerbo;

        public AccionSenalada(
            TipoAccionMercado tipo,
            object objeto,
            Vector3 punto,
            float distancia,
            bool enAlcance,
            string claveVerbo)
        {
            Tipo = tipo;
            Objeto = objeto;
            Punto = punto;
            Distancia = distancia;
            EnAlcance = enAlcance;
            ClaveVerbo = claveVerbo ?? string.Empty;
        }

        public static AccionSenalada Ninguna => default;

        public bool EsValida => Tipo != TipoAccionMercado.Ninguna;
        public CosaTirable Tirable => Objeto as CosaTirable;
        public DibujoSueltoMercado Dibujo => Objeto as DibujoSueltoMercado;
        public PuestoMercadoJuego Puesto => Objeto as PuestoMercadoJuego;
        public SiluetaDelMercado Silueta => Objeto as SiluetaDelMercado;

        public bool MismoObjetivo(AccionSenalada otra) =>
            Tipo == otra.Tipo && ReferenceEquals(Objeto, otra.Objeto);

        public bool Equals(AccionSenalada otra) =>
            Tipo == otra.Tipo &&
            ReferenceEquals(Objeto, otra.Objeto) &&
            EnAlcance == otra.EnAlcance &&
            string.Equals(ClaveVerbo, otra.ClaveVerbo, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is AccionSenalada otra && Equals(otra);

        public override int GetHashCode() =>
            HashCode.Combine((int)Tipo, Objeto, EnAlcance, ClaveVerbo);
    }

    /// <summary>
    /// Verbos observables por familia de objeto y por momento: describen el objeto físico
    /// y jamás revelan si ahí se esconde algo.
    /// </summary>
    public static class VerbosAccionMercado
    {
        public static string ClaveDeTirable(CosaTirable t)
        {
            if (!t) return "mercado.accion.cuerda";

            switch (t.Familia)
            {
                case FamiliaTirable.Lona:
                    return t.EstadoAlterno ? "mercado.accion.lona_bajar" : "mercado.accion.lona_levantar";
                case FamiliaTirable.TapaDeBalde:
                    return t.EstadoAlterno ? "mercado.accion.balde_destapar" : "mercado.accion.balde_tapar";
                case FamiliaTirable.Toldo:
                    return "mercado.accion.toldo";
                case FamiliaTirable.Gaviota:
                    return "mercado.accion.gaviota";
                case FamiliaTirable.PilaDeCajas:
                    return "mercado.accion.caja";
                case FamiliaTirable.Cesta:
                    return "mercado.accion.cesta";
                case FamiliaTirable.Barril:
                    return "mercado.accion.barril";
                case FamiliaTirable.CuerdaColgada:
                    if (!string.IsNullOrEmpty(t.IdTirable) &&
                        t.IdTirable.StartsWith("sarten_", StringComparison.Ordinal))
                        return "mercado.accion.sarten";
                    return "mercado.accion.cuerda";
                default:
                    return "mercado.accion.cuerda";
            }
        }
    }
}
