using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Rotaciones incrementales en espacio de la raíz del personaje (+X derecha, +Y arriba, +Z frente).
    /// Independiza la animación de los ejes internos de los huesos exportados por Blender.
    /// </summary>
    public struct PoseArticulada
    {
        public Vector3 DesplazamientoCadera;
        public Vector3 Cadera, Columna, Pecho, Cuello, Cabeza;
        public Vector3 HombroD, BrazoD, AntebrazoD, ManoD;
        public Vector3 HombroI, BrazoI, AntebrazoI, ManoI;
        public Vector3 MusloD, PiernaD, PieD;
        public Vector3 MusloI, PiernaI, PieI;
        public Vector3 ObjetoD, ObjetoI, Pelo, Faldilla;

        /// <summary>
        /// Mezcla dos poses por cadenas: las manos arrancan primero, siguen los brazos y al final el cuerpo entero.
        /// </summary>
        public static PoseArticulada MezclarPorCadena(in PoseArticulada a, in PoseArticulada b, float manos, float brazos, float cuerpo)
        {
            manos = Mathf.Clamp01(manos);
            brazos = Mathf.Clamp01(brazos);
            cuerpo = Mathf.Clamp01(cuerpo);
            return new PoseArticulada
            {
                DesplazamientoCadera = Vector3.LerpUnclamped(a.DesplazamientoCadera, b.DesplazamientoCadera, cuerpo),
                Cadera = Vector3.LerpUnclamped(a.Cadera, b.Cadera, cuerpo),
                Columna = Vector3.LerpUnclamped(a.Columna, b.Columna, cuerpo),
                Pecho = Vector3.LerpUnclamped(a.Pecho, b.Pecho, cuerpo),
                Cuello = Vector3.LerpUnclamped(a.Cuello, b.Cuello, cuerpo),
                Cabeza = Vector3.LerpUnclamped(a.Cabeza, b.Cabeza, cuerpo),
                MusloD = Vector3.LerpUnclamped(a.MusloD, b.MusloD, cuerpo),
                PiernaD = Vector3.LerpUnclamped(a.PiernaD, b.PiernaD, cuerpo),
                PieD = Vector3.LerpUnclamped(a.PieD, b.PieD, cuerpo),
                MusloI = Vector3.LerpUnclamped(a.MusloI, b.MusloI, cuerpo),
                PiernaI = Vector3.LerpUnclamped(a.PiernaI, b.PiernaI, cuerpo),
                PieI = Vector3.LerpUnclamped(a.PieI, b.PieI, cuerpo),
                Pelo = Vector3.LerpUnclamped(a.Pelo, b.Pelo, cuerpo),
                Faldilla = Vector3.LerpUnclamped(a.Faldilla, b.Faldilla, cuerpo),

                HombroD = Vector3.LerpUnclamped(a.HombroD, b.HombroD, brazos),
                BrazoD = Vector3.LerpUnclamped(a.BrazoD, b.BrazoD, brazos),
                AntebrazoD = Vector3.LerpUnclamped(a.AntebrazoD, b.AntebrazoD, brazos),
                HombroI = Vector3.LerpUnclamped(a.HombroI, b.HombroI, brazos),
                BrazoI = Vector3.LerpUnclamped(a.BrazoI, b.BrazoI, brazos),
                AntebrazoI = Vector3.LerpUnclamped(a.AntebrazoI, b.AntebrazoI, brazos),

                ManoD = Vector3.LerpUnclamped(a.ManoD, b.ManoD, manos),
                ManoI = Vector3.LerpUnclamped(a.ManoI, b.ManoI, manos),
                ObjetoD = Vector3.LerpUnclamped(a.ObjetoD, b.ObjetoD, manos),
                ObjetoI = Vector3.LerpUnclamped(a.ObjetoI, b.ObjetoI, manos),
            };
        }

        /// <summary>Diferencia angular acumulada (grados) entre dos poses, útil para pruebas.</summary>
        public static float Diferencia(in PoseArticulada a, in PoseArticulada b)
        {
            return (a.Columna - b.Columna).magnitude
                 + (a.Pecho - b.Pecho).magnitude
                 + (a.Cabeza - b.Cabeza).magnitude
                 + (a.BrazoD - b.BrazoD).magnitude
                 + (a.AntebrazoD - b.AntebrazoD).magnitude
                 + (a.ManoD - b.ManoD).magnitude
                 + (a.BrazoI - b.BrazoI).magnitude
                 + (a.AntebrazoI - b.AntebrazoI).magnitude
                 + (a.ManoI - b.ManoI).magnitude
                 + (a.MusloD - b.MusloD).magnitude
                 + (a.MusloI - b.MusloI).magnitude;
        }
    }
}
