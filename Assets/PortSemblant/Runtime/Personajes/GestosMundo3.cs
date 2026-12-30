using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Los nueve habitantes del Mundo 3 (El Pasaje).
    /// Cada rol corresponde exactamente a un <c>idPersona</c> existente en <c>Pasaje.unity</c>.
    /// </summary>
    public enum RolMundo3
    {
        LaVendedora,
        TallerTelon,
        QuienFotografia,
        QuienLimpiaCristal,
        QuienLavaTazas,
        QuienPusoNombre,
        QuienCoseToldo,
        QuienEncuadraPasaje,
        QuienMiraPasaje,
    }

    public static class DatosRolMundo3
    {
        public static string IdPersona(RolMundo3 rol) => rol switch
        {
            RolMundo3.LaVendedora => "la-vendedora",
            RolMundo3.TallerTelon => "taller-telon",
            RolMundo3.QuienFotografia => "quien-fotografia",
            RolMundo3.QuienLimpiaCristal => "quien-limpia-cristal",
            RolMundo3.QuienLavaTazas => "quien-lava-tazas",
            RolMundo3.QuienPusoNombre => "quien-puso-nombre",
            RolMundo3.QuienCoseToldo => "quien-cose-toldo",
            RolMundo3.QuienEncuadraPasaje => "quien-encuadra-pasaje",
            RolMundo3.QuienMiraPasaje => "quien-mira-pasaje",
            _ => "la-vendedora",
        };

        public static string NombreArchivo(RolMundo3 rol) => rol switch
        {
            RolMundo3.LaVendedora => "LaVendedora",
            RolMundo3.TallerTelon => "TallerTelon",
            RolMundo3.QuienFotografia => "QuienFotografia",
            RolMundo3.QuienLimpiaCristal => "QuienLimpiaCristal",
            RolMundo3.QuienLavaTazas => "QuienLavaTazas",
            RolMundo3.QuienPusoNombre => "QuienPusoNombre",
            RolMundo3.QuienCoseToldo => "QuienCoseToldo",
            RolMundo3.QuienEncuadraPasaje => "QuienEncuadraPasaje",
            RolMundo3.QuienMiraPasaje => "QuienMiraPasaje",
            _ => "LaVendedora",
        };

        public static bool TryDesdeIdPersona(string idPersona, out RolMundo3 rol)
        {
            switch (idPersona)
            {
                case "la-vendedora": rol = RolMundo3.LaVendedora; return true;
                case "taller-telon": rol = RolMundo3.TallerTelon; return true;
                case "quien-fotografia": rol = RolMundo3.QuienFotografia; return true;
                case "quien-limpia-cristal": rol = RolMundo3.QuienLimpiaCristal; return true;
                case "quien-lava-tazas": rol = RolMundo3.QuienLavaTazas; return true;
                case "quien-puso-nombre": rol = RolMundo3.QuienPusoNombre; return true;
                case "quien-cose-toldo": rol = RolMundo3.QuienCoseToldo; return true;
                case "quien-encuadra-pasaje": rol = RolMundo3.QuienEncuadraPasaje; return true;
                case "quien-mira-pasaje": rol = RolMundo3.QuienMiraPasaje; return true;
                default: rol = default; return false;
            }
        }

        /// <summary>
        /// Quienes pertenecen a un signo del Pasaje parten de la pose cooptada «Postal»;
        /// los dos observadores de la llegada («la que posa») actúan ya en gesto propio.
        /// </summary>
        public static bool EsHabitanteDeSigno(RolMundo3 rol) => rol switch
        {
            RolMundo3.QuienEncuadraPasaje => false,
            RolMundo3.QuienMiraPasaje => false,
            _ => true,
        };

        public static void GravedadObjetos(RolMundo3 rol, out float gravD, out float gravI)
        {
            switch (rol)
            {
                case RolMundo3.LaVendedora:
                    gravD = 0.92f; gravI = 0f; return;
                case RolMundo3.QuienFotografia:
                    gravD = 0.40f; gravI = 0.88f; return;
                case RolMundo3.QuienCoseToldo:
                    gravD = 0f; gravI = 0.65f; return;
                case RolMundo3.QuienEncuadraPasaje:
                    gravD = 0.90f; gravI = 0f; return;
                case RolMundo3.QuienMiraPasaje:
                    gravD = 0f; gravI = 0.90f; return;
                default:
                    gravD = 0f; gravI = 0f; return;
            }
        }
    }

    /// <summary>
    /// Pose cooptada del cartel del Mundo 3 («Postal», encargo ajeno) y gestos propios de oficio de
    /// los nueve habitantes de El Pasaje. Sin ciclos idénticos: combina Perlin, frecuencias irracionales
    /// y pausas orgánicas de oficio.
    /// </summary>
    public static class GestosMundo3
    {
        public static PoseArticulada EvaluarPoseCopiada(float tiempo, bool reducirMovimiento = false)
        {
            float ciclo = Mathf.Repeat(tiempo, 2.2f);
            float pulso = reducirMovimiento ? 0f : (ciclo < 0.25f ? Mathf.Sin(ciclo / 0.25f * Mathf.PI) : 0f);
            return new PoseArticulada
            {
                DesplazamientoCadera = Vector3.zero,
                Cadera = new Vector3(0f, 0f, -4f),
                Columna = new Vector3(-2f + pulso * 1.8f, 0f, 5f),
                Pecho = new Vector3(-2f + pulso * 1.4f, 0f, 5f),
                Cuello = new Vector3(-1f, 0f, -8f),
                Cabeza = new Vector3(-4f, 6f, -10f - pulso * 2.5f),
                HombroD = new Vector3(-4f, 0f, 12f),
                BrazoD = new Vector3(-14f, 0f, 74f + pulso * 3f),
                AntebrazoD = new Vector3(-8f, 0f, 10f),
                ManoD = new Vector3(-16f, 0f, -28f),
                HombroI = new Vector3(0f, 0f, -4f),
                BrazoI = new Vector3(4f, 0f, -16f),
                AntebrazoI = new Vector3(-10f, 0f, 68f),
                ManoI = new Vector3(0f, 0f, 18f),
                MusloD = new Vector3(0f, 0f, -3f),
                MusloI = new Vector3(0f, 0f, 3f),
            };
        }

        public static PoseArticulada EvaluarPropio(RolMundo3 rol, float tiempo, float semilla, bool reducirMovimiento = false)
        {
            float amp = reducirMovimiento ? 0.16f : 1f;
            float p1 = Ruido(tiempo * 0.27f, semilla + 2.7f);
            float p2 = Ruido(tiempo * 0.43f, semilla + 8.9f);
            float p3 = Ruido(tiempo * 0.19f, semilla + 16.3f);
            float pausa = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(0.55f + 0.65f * Ruido(tiempo * 0.14f, semilla + 29.1f)));
            float labor = (Mathf.Sin(tiempo * 1.618f + semilla) * 0.60f + Mathf.Cos(tiempo * 2.236f + semilla * 1.9f) * 0.40f) * pausa * amp;
            float resp = (Mathf.Sin(tiempo * 0.707f + semilla * 0.6f) * 0.55f + p3 * 0.45f) * amp;

            return rol switch
            {
                RolMundo3.LaVendedora => GestoLaVendedora(labor, resp, p1 * amp, p2 * amp),
                RolMundo3.TallerTelon => GestoTallerTelon(labor, resp, p1 * amp, p2 * amp),
                RolMundo3.QuienFotografia => GestoQuienFotografia(labor, resp, p1 * amp, p2 * amp),
                RolMundo3.QuienLimpiaCristal => GestoQuienLimpiaCristal(labor, resp, p1 * amp, p2 * amp),
                RolMundo3.QuienLavaTazas => GestoQuienLavaTazas(labor, resp, p1 * amp, p2 * amp),
                RolMundo3.QuienPusoNombre => GestoQuienPusoNombre(labor, resp, p1 * amp, p2 * amp),
                RolMundo3.QuienCoseToldo => GestoQuienCoseToldo(labor, resp, p1 * amp, p2 * amp),
                RolMundo3.QuienEncuadraPasaje => GestoQuienEncuadraPasaje(labor, resp, p1 * amp, p2 * amp),
                RolMundo3.QuienMiraPasaje => GestoQuienMiraPasaje(labor, resp, p1 * amp, p2 * amp),
                _ => default,
            };
        }

        static float Ruido(float t, float s) => Mathf.PerlinNoise(t, s) * 2f - 1f;

        static PoseArticulada GestoLaVendedora(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(0.02f + p1 * 0.01f, 0f, 0.01f),
            Cadera = new Vector3(5f + resp * 1.5f, -14f + p1 * 4f, -5f),
            Columna = new Vector3(6f + resp * 2f, 8f + p2 * 3f, 6f),
            Pecho = new Vector3(5f + resp * 2f, 10f + p1 * 4f, 5f),
            Cuello = new Vector3(6f, -10f + p2 * 4f, -6f),
            Cabeza = new Vector3(8f + p2 * 4f, -14f + p1 * 6f, -8f),
            HombroD = new Vector3(-6f, 10f, 10f),
            BrazoD = new Vector3(-58f + labor * 5f, -14f, 34f + p1 * 3f),
            AntebrazoD = new Vector3(-52f - labor * 6f, 16f, 24f),
            ManoD = new Vector3(-12f + labor * 5f, 10f, -14f),
            HombroI = new Vector3(2f, 8f, -6f),
            BrazoI = new Vector3(-24f + labor * 6f, 12f, -18f),
            AntebrazoI = new Vector3(-58f - labor * 7f, -16f, 46f),
            ManoI = new Vector3(-10f + labor * 7f, 12f, 12f),
            MusloD = new Vector3(-18f, 12f, 12f),
            PiernaD = new Vector3(24f, 0f, 0f),
            PieD = new Vector3(-6f, 12f, 0f),
            MusloI = new Vector3(10f, -12f, -10f),
            PiernaI = new Vector3(12f, 0f, 0f),
            PieI = new Vector3(-6f, -12f, 0f),
            ObjetoD = new Vector3(labor * 4f, 34f + p2 * 6f, -4f),
            ObjetoI = new Vector3(8f + p1 * 4f, -16f, 12f),
        };

        static PoseArticulada GestoTallerTelon(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(-0.02f, -0.026f + Mathf.Abs(labor) * 0.006f, 0.02f),
            Cadera = new Vector3(8f + resp * 1.8f, -16f + p1 * 4f, -5f),
            Columna = new Vector3(10f + labor * 3.5f, 12f + p2 * 4f, 8f),
            Pecho = new Vector3(8f + labor * 3f, 16f + p1 * 5f, 8f),
            Cuello = new Vector3(-6f, -12f, -8f),
            Cabeza = new Vector3(-6f + p2 * 4f, -16f + p1 * 6f, -10f),
            HombroD = new Vector3(-4f, -8f, 8f),
            BrazoD = new Vector3(-34f + labor * 13f, -16f + p2 * 5f, 28f + labor * 7f),
            AntebrazoD = new Vector3(-38f - labor * 10f, 14f, 16f),
            ManoD = new Vector3(-12f + labor * 9f, 14f, -14f),
            HombroI = new Vector3(-4f, 10f, -10f),
            BrazoI = new Vector3(-38f + resp * 3f, 14f, -14f),
            AntebrazoI = new Vector3(-74f + p1 * 4f, -18f, 44f),
            ManoI = new Vector3(-10f, 14f, 12f),
            MusloD = new Vector3(-26f, 14f, 14f),
            PiernaD = new Vector3(34f, 0f, 0f),
            PieD = new Vector3(-8f, 14f, 0f),
            MusloI = new Vector3(14f, -14f, -14f),
            PiernaI = new Vector3(16f, 0f, 0f),
            PieI = new Vector3(-8f, -14f, 0f),
            ObjetoD = new Vector3(labor * 6f, p1 * 4f, 0f),
            ObjetoI = new Vector3(8f + p2 * 3f, -28f + p1 * 4f, 14f),
        };

        static PoseArticulada GestoQuienFotografia(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(0.02f, -0.012f, 0.02f),
            Cadera = new Vector3(10f + resp * 1.5f, 12f + p1 * 4f, -4f),
            Columna = new Vector3(12f + resp * 2f, -8f + p2 * 3f, 5f),
            Pecho = new Vector3(8f + resp * 2f, -10f, 4f),
            Cuello = new Vector3(-12f, 8f + p1 * 4f, -6f),
            Cabeza = new Vector3(-12f + p2 * 4f, 12f + p1 * 5f, -8f),
            HombroI = new Vector3(-6f, 10f, -14f),
            BrazoI = new Vector3(-52f + p2 * 4f, 12f, -18f + p1 * 3f),
            AntebrazoI = new Vector3(-66f + labor * 5f, -14f, 36f),
            ManoI = new Vector3(-10f + labor * 6f, 10f, 12f),
            HombroD = new Vector3(2f, -6f, 8f),
            BrazoD = new Vector3(-28f + labor * 5f, -14f, 26f),
            AntebrazoD = new Vector3(-44f - labor * 5f, 16f, 18f),
            ManoD = new Vector3(-14f + labor * 10f, 10f, -12f),
            MusloD = new Vector3(-26f, 12f, 12f),
            PiernaD = new Vector3(34f, 0f, 0f),
            PieD = new Vector3(-8f, 12f, 0f),
            MusloI = new Vector3(-6f, -12f, -12f),
            PiernaI = new Vector3(16f, 0f, 0f),
            PieI = new Vector3(-8f, -12f, 0f),
            ObjetoD = new Vector3(labor * 6f, 24f + p2 * 5f, 0f),
            ObjetoI = new Vector3(p2 * 4f, -18f + p1 * 5f, 0f),
        };

        static PoseArticulada GestoQuienLimpiaCristal(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(-0.02f + p1 * 0.012f, -0.012f, 0.01f),
            Cadera = new Vector3(5f + resp * 1.5f, -14f + p1 * 4f, -5f),
            Columna = new Vector3(7f + labor * 3f, 10f + p2 * 4f, 9f),
            Pecho = new Vector3(6f + labor * 3f, 14f + p1 * 5f, 8f),
            Cuello = new Vector3(-6f, -12f, -10f),
            Cabeza = new Vector3(-6f + p2 * 4f, -16f + p1 * 6f, -12f),
            HombroD = new Vector3(-6f, 8f, 12f),
            BrazoD = new Vector3(-34f + labor * 12f, -14f + p2 * 6f, 34f + labor * 8f),
            AntebrazoD = new Vector3(-24f - labor * 9f, 12f, 14f),
            ManoD = new Vector3(-14f + labor * 8f, 14f, -16f),
            HombroI = new Vector3(-2f, 4f, -10f),
            BrazoI = new Vector3(-20f + resp * 3f, 10f, -22f),
            AntebrazoI = new Vector3(-42f + p1 * 4f, -14f, 18f),
            ManoI = new Vector3(-10f, -10f, 14f),
            MusloD = new Vector3(-22f, 12f, 14f),
            PiernaD = new Vector3(28f, 0f, 0f),
            PieD = new Vector3(-4f, 12f, 0f),
            MusloI = new Vector3(14f, -12f, -14f),
            PiernaI = new Vector3(14f, 0f, 0f),
            PieI = new Vector3(-8f, -12f, 0f),
            ObjetoD = new Vector3(labor * 5f, p2 * 4f, 0f),
            ObjetoI = new Vector3(0f, 18f, 6f),
            Pelo = new Vector3(-10f + resp * 4f, 18f + labor * 5f, -28f + p1 * 5f),
        };

        static PoseArticulada GestoQuienLavaTazas(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(0.02f, -0.010f, 0.02f),
            Cadera = new Vector3(10f + resp * 1.5f, 24f + p1 * 4f, -4f),
            Columna = new Vector3(12f + labor * 3f, -12f + p2 * 3f, 6f),
            Pecho = new Vector3(8f + resp * 2f, -14f, 5f),
            Cuello = new Vector3(-2f, 12f + p1 * 4f, -8f),
            Cabeza = new Vector3(6f + p2 * 4f, 16f + p1 * 6f, -8f),
            HombroI = new Vector3(2f, 8f, -6f),
            BrazoI = new Vector3(-40f + resp * 3f, 14f, -10f),
            AntebrazoI = new Vector3(-56f + p1 * 4f, -14f, 24f),
            ManoI = new Vector3(-10f + labor * 4f, 12f, 12f),
            HombroD = new Vector3(-4f, -8f, 10f),
            BrazoD = new Vector3(-30f + labor * 10f, -12f + p2 * 5f, 34f + labor * 6f),
            AntebrazoD = new Vector3(-54f - labor * 11f, 14f, 18f),
            ManoD = new Vector3(-18f + labor * 12f, 14f, -14f),
            MusloD = new Vector3(-26f, 12f, 12f),
            PiernaD = new Vector3(34f, 0f, 0f),
            PieD = new Vector3(-8f, 12f, 0f),
            MusloI = new Vector3(14f, -12f, -10f),
            PiernaI = new Vector3(14f, 0f, 0f),
            PieI = new Vector3(-6f, -12f, 0f),
            ObjetoI = new Vector3(8f + p1 * 3f, 18f + p2 * 4f, 8f),
            ObjetoD = new Vector3(6f + labor * 8f, 12f, -10f),
        };

        static PoseArticulada GestoQuienPusoNombre(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(-0.02f, -0.012f, 0.01f),
            Cadera = new Vector3(5f + resp * 1.5f, -14f + p1 * 4f, -5f),
            Columna = new Vector3(6f + resp * 2f, 10f + p2 * 3f, 8f),
            Pecho = new Vector3(5f + resp * 2f, 14f + p1 * 4f, 7f),
            Cuello = new Vector3(6f, -12f + p2 * 4f, -10f),
            Cabeza = new Vector3(10f + p2 * 4f, -16f + p1 * 6f, -14f),
            HombroI = new Vector3(-6f, 10f, -10f),
            BrazoI = new Vector3(-42f + resp * 3f, 14f, -24f),
            AntebrazoI = new Vector3(-66f + p1 * 4f, -20f, 44f),
            ManoI = new Vector3(-10f, 14f, 12f),
            HombroD = new Vector3(-2f, -8f, 12f),
            BrazoD = new Vector3(-36f + labor * 8f, -14f + p2 * 5f, 24f + labor * 5f),
            AntebrazoD = new Vector3(-54f - labor * 9f, 18f, -8f),
            ManoD = new Vector3(-16f + labor * 11f, 16f, -14f),
            MusloD = new Vector3(-20f, 12f, 14f),
            PiernaD = new Vector3(26f, 0f, 0f),
            PieD = new Vector3(-6f, 14f, 0f),
            MusloI = new Vector3(12f, -12f, -12f),
            PiernaI = new Vector3(12f, 0f, 0f),
            PieI = new Vector3(-6f, -12f, 0f),
            ObjetoI = new Vector3(6f + p2 * 3f, -34f + p1 * 4f, 12f),
            ObjetoD = new Vector3(-8f + labor * 7f, 10f, -6f),
        };

        static PoseArticulada GestoQuienCoseToldo(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(0.03f, -0.018f, 0.02f),
            Cadera = new Vector3(8f + resp * 1.5f, -18f + p1 * 4f, -7f),
            Columna = new Vector3(10f + labor * 3f, 12f + p2 * 4f, -9f),
            Pecho = new Vector3(8f + resp * 2.5f, 18f + p1 * 4f, -8f),
            Cuello = new Vector3(4f, -10f, 10f),
            Cabeza = new Vector3(8f + p2 * 4f, -14f + p1 * 5f, 12f),
            HombroD = new Vector3(-2f, 8f, 8f),
            BrazoD = new Vector3(-40f + resp * 4f, -14f, 16f),
            AntebrazoD = new Vector3(-66f + p1 * 4f, 18f, -18f),
            ManoD = new Vector3(-10f, 12f, -12f),
            HombroI = new Vector3(-8f, -8f, -18f),
            BrazoI = new Vector3(-14f + labor * 11f, 14f, -52f - labor * 8f),
            AntebrazoI = new Vector3(-24f - labor * 10f, -12f, -14f),
            ManoI = new Vector3(-12f + labor * 10f, -14f, 18f),
            MusloD = new Vector3(14f, 10f, 8f),
            PiernaD = new Vector3(14f, 0f, 0f),
            PieD = new Vector3(-6f, 12f, 0f),
            MusloI = new Vector3(-28f, -12f, -10f),
            PiernaI = new Vector3(34f, 0f, 0f),
            PieI = new Vector3(-6f, -12f, 0f),
            ObjetoD = new Vector3(resp * 3f, 14f, 6f),
            ObjetoI = new Vector3(labor * 7f, 26f + p2 * 5f, 8f),
        };

        static PoseArticulada GestoQuienEncuadraPasaje(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(0.02f, -0.014f, 0.03f),
            Cadera = new Vector3(10f + resp * 1.5f, -12f + p1 * 4f, -4f),
            Columna = new Vector3(12f + resp * 2f, 8f + p2 * 4f, 6f),
            Pecho = new Vector3(10f + resp * 2f, 10f + p1 * 5f, 5f),
            Cuello = new Vector3(-8f, -6f + p2 * 4f, -6f),
            Cabeza = new Vector3(-8f + p2 * 4f, -10f + p1 * 6f, -8f),
            HombroD = new Vector3(-6f, 6f, 12f),
            BrazoD = new Vector3(-46f + labor * 6f, -10f + p1 * 5f, 38f + p2 * 4f),
            AntebrazoD = new Vector3(-64f - labor * 5f, 16f, 36f),
            ManoD = new Vector3(-10f + labor * 4f, 8f, -10f),
            HombroI = new Vector3(-6f, 10f, -8f),
            BrazoI = new Vector3(-52f + labor * 5f, 22f, -18f),
            AntebrazoI = new Vector3(-68f - labor * 5f, -24f, 48f),
            ManoI = new Vector3(-10f, -10f, 14f),
            MusloD = new Vector3(-26f, 12f, 14f),
            PiernaD = new Vector3(34f, 0f, 0f),
            PieD = new Vector3(-6f, 10f, 0f),
            MusloI = new Vector3(14f, -12f, -14f),
            PiernaI = new Vector3(16f, 0f, 0f),
            PieI = new Vector3(-8f, -10f, 0f),
            ObjetoD = new Vector3(p2 * 4f, 34f + p1 * 6f, 0f),
            Faldilla = new Vector3(18f + resp * 3f, 0f, -6f + p1 * 3f),
        };

        static PoseArticulada GestoQuienMiraPasaje(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(-0.02f, 0f, 0.01f),
            Cadera = new Vector3(8f + resp * 1.5f, 18f + p1 * 4f, 7f),
            Columna = new Vector3(10f + resp * 2f, -10f + p2 * 3f, 6f),
            Pecho = new Vector3(8f + resp * 2f, -14f, 5f),
            Cuello = new Vector3(4f, 14f + p1 * 5f, -8f),
            Cabeza = new Vector3(10f + p2 * 4f, 18f + p1 * 7f, -10f),
            HombroD = new Vector3(-4f, -6f, 10f),
            BrazoD = new Vector3(-42f + labor * 5f, -14f, 30f + p1 * 3f),
            AntebrazoD = new Vector3(-52f - labor * 5f, 16f, 16f),
            ManoD = new Vector3(-12f + labor * 6f, 14f, -12f),
            HombroI = new Vector3(2f, 4f, -6f),
            BrazoI = new Vector3(-10f + resp * 3f, 8f, -14f),
            AntebrazoI = new Vector3(-26f + p2 * 4f, -8f, 12f),
            ManoI = new Vector3(6f, -6f, 10f),
            MusloD = new Vector3(-20f, 12f, 10f),
            PiernaD = new Vector3(26f, 0f, 0f),
            PieD = new Vector3(-6f, 14f, 0f),
            MusloI = new Vector3(10f, -10f, -8f),
            PiernaI = new Vector3(12f, 0f, 0f),
            PieI = new Vector3(-6f, -12f, 0f),
            ObjetoD = new Vector3(10f + labor * 5f, 22f + p2 * 4f, -10f),
            ObjetoI = new Vector3(resp * 4f, 28f + p1 * 5f, 6f),
            Faldilla = new Vector3(12f + resp * 2f, 0f, 8f),
        };

        // ---- Poses coreografiadas para la escena de la postal del Pasaje ----

        public static PoseArticulada EvaluarVendedoraAlerta(float paso = 0f) => new()
        {
            DesplazamientoCadera = new Vector3(0f, -0.01f, 0.01f),
            Cadera = new Vector3(4f, -6f, 0f),
            Columna = new Vector3(5f, 4f, 0f),
            Pecho = new Vector3(4f, 6f, 0f),
            Cuello = new Vector3(4f, 10f, 0f),
            Cabeza = new Vector3(6f, 14f, 0f),
            HombroD = new Vector3(0f, 0f, -6f),
            BrazoD = new Vector3(8f, 0f, -12f),
            AntebrazoD = new Vector3(-16f, 0f, 8f),
            ManoD = new Vector3(0f, 0f, 0f),
            HombroI = new Vector3(0f, 0f, 6f),
            BrazoI = new Vector3(6f, 0f, 10f),
            AntebrazoI = new Vector3(-14f, 0f, -6f),
            ManoI = new Vector3(0f, 0f, 0f),
            MusloD = new Vector3(-14f * paso, 4f, 4f),
            PiernaD = new Vector3(18f * Mathf.Abs(paso), 0f, 0f),
            MusloI = new Vector3(14f * paso, -4f, -4f),
            PiernaI = new Vector3(14f * Mathf.Abs(paso), 0f, 0f),
        };

        public static PoseArticulada EvaluarVendedoraAgachada(float avanceArrastre, float faseAlzar = 0f)
        {
            float alzar = Mathf.Clamp01(faseAlzar);
            float zancada = Mathf.Sin(avanceArrastre * Mathf.PI * 3f) * (1f - alzar);
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, Mathf.Lerp(-0.18f, -0.04f, alzar), Mathf.Lerp(0.06f, 0.03f, alzar)),
                Cadera = new Vector3(Mathf.Lerp(18f, 6f, alzar), 2f, 0f),
                Columna = new Vector3(Mathf.Lerp(24f, 8f, alzar), 2f, 0f),
                Pecho = new Vector3(Mathf.Lerp(18f, 6f, alzar), 2f, 0f),
                Cuello = new Vector3(Mathf.Lerp(-14f, -4f, alzar), 0f, 0f),
                Cabeza = new Vector3(Mathf.Lerp(-12f, -2f, alzar), 0f, 0f),
                HombroD = new Vector3(6f, 8f, -6f),
                BrazoD = new Vector3(-50f, 8f, -8f),
                AntebrazoD = new Vector3(-32f, 0f, 8f),
                ManoD = new Vector3(10f, 0f, 0f),
                HombroI = new Vector3(6f, -8f, 6f),
                BrazoI = new Vector3(-50f, -8f, 8f),
                AntebrazoI = new Vector3(-32f, 0f, -8f),
                ManoI = new Vector3(10f, 0f, 0f),
                MusloD = new Vector3(Mathf.Lerp(-38f, -16f, alzar) + zancada * 10f, 6f, 6f),
                PiernaD = new Vector3(Mathf.Lerp(50f, 22f, alzar), 0f, 0f),
                PieD = new Vector3(Mathf.Lerp(-12f, -6f, alzar), 6f, 0f),
                MusloI = new Vector3(Mathf.Lerp(-26f, -12f, alzar) - zancada * 10f, -6f, -6f),
                PiernaI = new Vector3(Mathf.Lerp(36f, 18f, alzar), 0f, 0f),
                PieI = new Vector3(Mathf.Lerp(-10f, -6f, alzar), -6f, 0f),
            };
        }

        public static PoseArticulada EvaluarVendedoraSosteniendoMarco(float elevacionPalma) => new()
        {
            DesplazamientoCadera = new Vector3(0f, -0.008f, 0.01f),
            Cadera = new Vector3(2f, -4f, 0f),
            Columna = new Vector3(2f, 3f, 0f),
            Pecho = new Vector3(2f, 4f, 0f),
            Cuello = new Vector3(-1f, -6f * elevacionPalma, 0f),
            Cabeza = new Vector3(-2f, -10f * elevacionPalma, 0f),
            // Brazo derecho preparado para agarrar limpiamente el canto interior del montante izquierdo.
            HombroD = new Vector3(0f, -6f, 8f),
            BrazoD = new Vector3(-34f, -14f, 24f),
            AntebrazoD = new Vector3(-26f, 10f, -12f),
            ManoD = new Vector3(18f, -52f, -34f),
            // Brazo izquierdo bien extendido hacia quien fotografía con la palma abierta y separada de cabeza y torso.
            HombroI = new Vector3(-4f * elevacionPalma, 6f * elevacionPalma, Mathf.Lerp(4f, -16f, elevacionPalma)),
            BrazoI = new Vector3(Mathf.Lerp(6f, -68f, elevacionPalma), Mathf.Lerp(4f, 14f, elevacionPalma), Mathf.Lerp(8f, -32f, elevacionPalma)),
            AntebrazoI = new Vector3(Mathf.Lerp(-16f, -10f, elevacionPalma), 0f, Mathf.Lerp(-4f, -10f, elevacionPalma)),
            ManoI = new Vector3(Mathf.Lerp(-4f, -68f, elevacionPalma), Mathf.Lerp(0f, 12f, elevacionPalma), Mathf.Lerp(0f, 10f, elevacionPalma)),
            MusloD = new Vector3(-8f, 8f, 5f),
            PiernaD = new Vector3(11f, 0f, 0f),
            PieD = new Vector3(-3f, 8f, 0f),
            MusloI = new Vector3(6f, -8f, -5f),
            PiernaI = new Vector3(8f, 0f, 0f),
            PieI = new Vector3(-3f, -8f, 0f),
        };

        public static PoseArticulada EvaluarVendedoraDescanso() => new()
        {
            DesplazamientoCadera = Vector3.zero,
            Cadera = new Vector3(2f, -6f, -2f),
            Columna = new Vector3(3f, 4f, 2f),
            Pecho = new Vector3(2f, 6f, 2f),
            Cuello = new Vector3(2f, 6f, -2f),
            Cabeza = new Vector3(4f, 10f, -3f),
            HombroD = new Vector3(0f, 0f, -4f),
            BrazoD = new Vector3(4f, -4f, -8f),
            AntebrazoD = new Vector3(-16f, 4f, 4f),
            ManoD = new Vector3(-4f, 0f, 0f),
            HombroI = new Vector3(0f, 0f, 4f),
            BrazoI = new Vector3(4f, 4f, 8f),
            AntebrazoI = new Vector3(-16f, -4f, -4f),
            ManoI = new Vector3(-4f, 0f, 0f),
            MusloD = new Vector3(-8f, 6f, 5f),
            PiernaD = new Vector3(10f, 0f, 0f),
            MusloI = new Vector3(6f, -6f, -5f),
            PiernaI = new Vector3(8f, 0f, 0f),
        };

        public static PoseArticulada EvaluarTallerEnTelon(float inclinacion, bool brazoDerechoRelajado = false) => new()
        {
            DesplazamientoCadera = new Vector3(0f, -0.015f * inclinacion, 0.03f * inclinacion),
            Cadera = new Vector3(4f * inclinacion, -4f, -1f),
            Columna = new Vector3(6f * inclinacion, 5f, 1f),
            Pecho = new Vector3(5f * inclinacion, 6f, 1f),
            Cuello = new Vector3(-3f * inclinacion, -4f, -1f),
            Cabeza = new Vector3(-2f * inclinacion, -6f, -1f),
            // En el final fijo mantiene el brazo derecho alzado con el pincel junto al remate de la firma.
            HombroD = brazoDerechoRelajado ? new Vector3(-4f, 6f, 10f) : new Vector3(-2f, 6f, 8f),
            BrazoD = brazoDerechoRelajado ? new Vector3(-52f, -10f, 18f) : new Vector3(-56f, -12f, 14f),
            AntebrazoD = brazoDerechoRelajado ? new Vector3(-32f, 8f, 8f) : new Vector3(-36f, 10f, 10f),
            ManoD = brazoDerechoRelajado ? new Vector3(-14f, 6f, -8f) : new Vector3(-10f, 6f, -8f),
            HombroI = new Vector3(-4f, 8f, -8f),
            BrazoI = new Vector3(-54f, 14f, -12f),
            AntebrazoI = new Vector3(-34f, -10f, 12f),
            // Muñeca izquierda inclinada hacia la tela para apoyar los dedos sobre el doblez, no al aire.
            ManoI = new Vector3(34f, -16f, -20f),
            MusloD = new Vector3(-12f, 8f, 6f),
            PiernaD = new Vector3(15f, 0f, 0f),
            PieD = new Vector3(-4f, 8f, 0f),
            MusloI = new Vector3(8f, -8f, -6f),
            PiernaI = new Vector3(10f, 0f, 0f),
            PieI = new Vector3(-4f, -8f, 0f),
            ObjetoD = brazoDerechoRelajado ? new Vector3(-18f, 10f, -10f) : new Vector3(-10f, 4f, -6f),
            ObjetoI = new Vector3(6f, -22f, 10f),
        };

        public static PoseArticulada EvaluarTallerDescanso() => new()
        {
            DesplazamientoCadera = Vector3.zero,
            Cadera = new Vector3(2f, -6f, -1f),
            Columna = new Vector3(3f, 4f, 1f),
            Pecho = new Vector3(2f, 6f, 1f),
            Cuello = new Vector3(2f, -4f, -1f),
            Cabeza = new Vector3(4f, -6f, -1f),
            HombroD = new Vector3(0f, 0f, -4f),
            BrazoD = new Vector3(8f, -4f, -8f),
            AntebrazoD = new Vector3(-18f, 4f, 4f),
            ManoD = new Vector3(-6f, 0f, 0f),
            HombroI = new Vector3(0f, 0f, 4f),
            BrazoI = new Vector3(6f, 4f, 8f),
            AntebrazoI = new Vector3(-18f, -4f, -4f),
            ManoI = new Vector3(-4f, 0f, 0f),
            MusloD = new Vector3(-8f, 6f, 5f),
            PiernaD = new Vector3(10f, 0f, 0f),
            MusloI = new Vector3(6f, -6f, -5f),
            PiernaI = new Vector3(8f, 0f, 0f),
        };

        public static PoseArticulada EvaluarFotografoPreparado(float pulsoDisparo, float inclinacionVisor = 0f)
        {
            float inc = Mathf.Clamp01(inclinacionVisor);
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, Mathf.Lerp(-0.01f, -0.03f, inc), Mathf.Lerp(0.02f, 0.04f, inc)),
                Cadera = new Vector3(Mathf.Lerp(8f, 13f, inc), 4f, -2f),
                Columna = new Vector3(Mathf.Lerp(10f, 15f, inc), -4f, 2f),
                Pecho = new Vector3(Mathf.Lerp(7f, 11f, inc), -4f, 2f),
                Cuello = new Vector3(Mathf.Lerp(-8f, -12f, inc), 2f, -2f),
                Cabeza = new Vector3(Mathf.Lerp(-6f, -10f, inc), 4f, -2f),
                HombroI = new Vector3(-4f, 8f, -8f),
                BrazoI = new Vector3(-46f, 10f, -10f),
                AntebrazoI = new Vector3(-56f, -12f, 22f),
                ManoI = new Vector3(-10f, 8f, 8f),
                HombroD = new Vector3(0f, -4f, 6f),
                BrazoD = new Vector3(-38f - pulsoDisparo * 10f, -10f, 14f),
                AntebrazoD = new Vector3(-50f - pulsoDisparo * 14f, 12f, 10f),
                ManoD = new Vector3(-16f - pulsoDisparo * 18f, 8f, -8f),
                MusloD = new Vector3(Mathf.Lerp(-16f, -22f, inc), 10f, 8f),
                PiernaD = new Vector3(Mathf.Lerp(22f, 28f, inc), 0f, 0f),
                PieD = new Vector3(-6f, 10f, 0f),
                MusloI = new Vector3(Mathf.Lerp(-4f, -8f, inc), -10f, -8f),
                PiernaI = new Vector3(Mathf.Lerp(12f, 18f, inc), 0f, 0f),
                PieI = new Vector3(-5f, -10f, 0f),
            };
        }

        public static PoseArticulada EvaluarFotografoBajaCamara() => new()
        {
            DesplazamientoCadera = new Vector3(0f, -0.01f, 0.0f),
            Cadera = new Vector3(6f, 6f, 1f),
            Columna = new Vector3(8f, -4f, -1f),
            Pecho = new Vector3(6f, -4f, -1f),
            Cuello = new Vector3(14f, 6f, 0f),
            Cabeza = new Vector3(18f, 8f, 0f),
            // Brazo derecho caído en reposo; brazo izquierdo preparado para apoyar la mano sobre la cámara inclinada.
            HombroD = new Vector3(2f, 0f, -6f),
            BrazoD = new Vector3(10f, -4f, -10f),
            AntebrazoD = new Vector3(-16f, 4f, 4f),
            ManoD = new Vector3(-4f, 0f, 0f),
            HombroI = new Vector3(0f, 6f, -6f),
            BrazoI = new Vector3(-36f, 10f, -12f),
            AntebrazoI = new Vector3(-28f, -8f, 10f),
            ManoI = new Vector3(12f, 0f, 4f),
            MusloD = new Vector3(-8f, 6f, 5f),
            PiernaD = new Vector3(12f, 0f, 0f),
            PieD = new Vector3(-4f, 6f, 0f),
            MusloI = new Vector3(6f, -6f, -5f),
            PiernaI = new Vector3(8f, 0f, 0f),
            PieI = new Vector3(-4f, -6f, 0f),
        };

        /// <summary>Pose sentada sobre el taburete y saludando en alto de la niña descubierta tras el borde del telón.</summary>
        public static PoseArticulada EvaluarNinaSentadaSaludando(float faseSaludo, bool reducirMovimiento = false)
        {
            float onda = reducirMovimiento ? 0f : Mathf.Sin(faseSaludo * 3.8f) * 14f;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.22f, 0.05f),
                Cadera = new Vector3(4f, -2f, 0f),
                Columna = new Vector3(5f, 2f, -2f),
                Pecho = new Vector3(4f, 4f, -3f),
                Cuello = new Vector3(-4f, -3f, 3f),
                Cabeza = new Vector3(-2f, -4f, 4f + onda * 0.14f),
                // Brazo derecho levantado hacia fuera y arriba en gesto abierto (afinado además con IK).
                HombroD = new Vector3(-4f, 0f, -14f),
                BrazoD = new Vector3(-24f, 0f, -126f + onda * 0.35f),
                AntebrazoD = new Vector3(-12f, 0f, -18f + onda * 0.75f),
                ManoD = new Vector3(-12f, 0f, -8f + onda * 0.65f),
                // Brazo izquierdo descansando suavemente sobre el borde de la cesta pequeña.
                HombroI = new Vector3(2f, 4f, -4f),
                BrazoI = new Vector3(-18f, 8f, -14f),
                AntebrazoI = new Vector3(-36f, -6f, 14f),
                ManoI = new Vector3(-4f, 0f, 6f),
                // Piernas sentadas con naturalidad sobre el taburete, pies sobre el suelo sin hundirse.
                MusloD = new Vector3(-84f, 10f, 6f),
                PiernaD = new Vector3(86f, 0f, 0f),
                PieD = new Vector3(-4f, 8f, 0f),
                MusloI = new Vector3(-82f, -10f, -6f),
                PiernaI = new Vector3(84f, 0f, 0f),
                PieI = new Vector3(-4f, -8f, 0f),
            };
        }

        /// <summary>
        /// Cinemática inversa analítica de dos huesos para fijar con certeza la mano derecha de la niña
        /// en alto saludando (visible y despejada de la cabeza) tanto en editor como en partida.
        /// </summary>
        public static void AplicarIKSaludoNina(EsqueletoPersonaje esqueleto, Transform raizNina, float faseSaludo, bool reducirMovimiento = false)
        {
            if (esqueleto == null || !raizNina) return;
            Transform brazo = esqueleto.ObtenerTransform("Brazo.D");
            Transform antebrazo = esqueleto.ObtenerTransform("Antebrazo.D");
            Transform mano = esqueleto.ObtenerTransform("Mano.D");
            if (!brazo || !antebrazo || !mano) return;

            float vaiven = reducirMovimiento ? 0f : Mathf.Sin(faseSaludo * 4.2f) * 0.08f;
            // Punto alto al lado derecho de la niña (izquierda en pantalla), bien separado de la cabeza.
            Vector3 objetivo = raizNina.TransformPoint(new Vector3(0.52f + vaiven, 1.56f, 0.24f));
            Vector3 polo = raizNina.TransformPoint(new Vector3(0.68f, 1.06f, 0.04f));

            Vector3 pA = brazo.position;
            Vector3 pB = antebrazo.position;
            Vector3 pC = mano.position;
            float l1 = Vector3.Distance(pA, pB);
            float l2 = Vector3.Distance(pB, pC);
            if (l1 < 0.01f || l2 < 0.01f) return;

            Vector3 haciaObj = objetivo - pA;
            float dist = Mathf.Clamp(haciaObj.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.995f);
            Vector3 dir = haciaObj.normalized;

            Vector3 ejePlano = polo - pA;
            ejePlano -= dir * Vector3.Dot(ejePlano, dir);
            if (ejePlano.sqrMagnitude < 1e-5f) ejePlano = Vector3.Cross(dir, Vector3.up);
            ejePlano.Normalize();

            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));
            Vector3 pBNuevo = pA + (dir * cosA + ejePlano * sinA) * l1;

            Vector3 v1Orig = (pB - pA).normalized;
            Vector3 v1Dest = (pBNuevo - pA).normalized;
            brazo.rotation = Quaternion.FromToRotation(v1Orig, v1Dest) * brazo.rotation;

            Vector3 v2Orig = (mano.position - antebrazo.position).normalized;
            Vector3 v2Dest = (objetivo - antebrazo.position).normalized;
            antebrazo.rotation = Quaternion.FromToRotation(v2Orig, v2Dest) * antebrazo.rotation;
        }
    }
}
