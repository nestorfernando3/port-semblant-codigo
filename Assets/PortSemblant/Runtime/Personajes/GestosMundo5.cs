using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Los diez habitantes del Mundo 5 (Barrio Viejo), ordenados por signo clave,
    /// desarrollo del carnaval, umbral de la fachada, relectura de la postal y ambiente.
    /// </summary>
    public enum RolMundo5
    {
        QuienesHabitan = 0,
        FiestaCalle = 1,
        HabitanteVecino = 2,
        FiestaVecino = 3,
        ComparsaImprovisa = 4,
        ComparsaVecinoB = 5,
        ComparsaVecinoC = 6,
        VecinaFachada = 7,
        VendedoraBarrio = 8,
        VecinaYaViviaAqui = 9,
    }

    /// <summary>
    /// Enlaza cada <c>idPersona</c> existente de la escena BarrioViejo con su rol, prefab,
    /// pertenencia al carnaval (lleva máscara en <c>Cabeza/ApoyoMascara</c>) y parámetros físicos.
    /// No altera ningún identificador de escena ni de audio.
    /// </summary>
    public static class DatosRolMundo5
    {
        static readonly Dictionary<string, RolMundo5> PorId = new(StringComparer.Ordinal)
        {
            ["quienes-habitan"] = RolMundo5.QuienesHabitan,
            ["fiesta-calle"] = RolMundo5.FiestaCalle,
            ["habitante-vecino"] = RolMundo5.HabitanteVecino,
            ["fiesta-vecino"] = RolMundo5.FiestaVecino,
            ["comparsa-improvisa"] = RolMundo5.ComparsaImprovisa,
            ["comparsa-vecino-b"] = RolMundo5.ComparsaVecinoB,
            ["comparsa-vecino-c"] = RolMundo5.ComparsaVecinoC,
            ["vecina-fachada"] = RolMundo5.VecinaFachada,
            ["vendedora-barrio"] = RolMundo5.VendedoraBarrio,
            ["vecina-ya-vivia-aqui"] = RolMundo5.VecinaYaViviaAqui,
        };

        public static bool IntentarDesdeIdPersona(string idPersona, out RolMundo5 rol)
        {
            if (string.IsNullOrEmpty(idPersona))
            {
                rol = default;
                return false;
            }
            return PorId.TryGetValue(idPersona, out rol);
        }

        public static string IdPersona(RolMundo5 rol) => rol switch
        {
            RolMundo5.QuienesHabitan => "quienes-habitan",
            RolMundo5.FiestaCalle => "fiesta-calle",
            RolMundo5.HabitanteVecino => "habitante-vecino",
            RolMundo5.FiestaVecino => "fiesta-vecino",
            RolMundo5.ComparsaImprovisa => "comparsa-improvisa",
            RolMundo5.ComparsaVecinoB => "comparsa-vecino-b",
            RolMundo5.ComparsaVecinoC => "comparsa-vecino-c",
            RolMundo5.VecinaFachada => "vecina-fachada",
            RolMundo5.VendedoraBarrio => "vendedora-barrio",
            RolMundo5.VecinaYaViviaAqui => "vecina-ya-vivia-aqui",
            _ => "quienes-habitan",
        };

        public static string NombreArchivo(RolMundo5 rol) => rol switch
        {
            RolMundo5.QuienesHabitan => "QuienesHabitan",
            RolMundo5.FiestaCalle => "FiestaCalle",
            RolMundo5.HabitanteVecino => "HabitanteVecino",
            RolMundo5.FiestaVecino => "FiestaVecino",
            RolMundo5.ComparsaImprovisa => "ComparsaImprovisa",
            RolMundo5.ComparsaVecinoB => "ComparsaVecinoB",
            RolMundo5.ComparsaVecinoC => "ComparsaVecinoC",
            RolMundo5.VecinaFachada => "VecinaFachada",
            RolMundo5.VendedoraBarrio => "VendedoraBarrio",
            RolMundo5.VecinaYaViviaAqui => "VecinaYaViviaAqui",
            _ => "QuienesHabitan",
        };

        /// <summary>Los cinco personajes de fiesta y carnaval que reciben máscara en Cabeza/ApoyoMascara.</summary>
        public static bool LlevaMascaraDeCarnaval(RolMundo5 rol) => rol is
            RolMundo5.FiestaCalle or
            RolMundo5.FiestaVecino or
            RolMundo5.ComparsaImprovisa or
            RolMundo5.ComparsaVecinoB or
            RolMundo5.ComparsaVecinoC;

        /// <summary>La vecina que reconoce a la figura arranca ya en gesto propio (ConstruirMundo5.Arquitectura).</summary>
        public static bool IniciaEnPropio(RolMundo5 rol) => rol == RolMundo5.VecinaYaViviaAqui;

        public static (float gravD, float gravI) GravedadObjetos(RolMundo5 rol) => rol switch
        {
            RolMundo5.QuienesHabitan => (0f, 0.92f),
            RolMundo5.FiestaCalle => (0.86f, 0f),
            RolMundo5.VecinaFachada => (0f, 0.88f),
            RolMundo5.VendedoraBarrio => (0.90f, 0f),
            RolMundo5.VecinaYaViviaAqui => (0f, 0.90f),
            _ => (0f, 0f),
        };
    }

    /// <summary>
    /// Pose cooptada común del cartel del Mundo 5 (Fachada):
    /// cuerpo plano de decorado con antebrazo derecho en ángulo rígido de toldo y brazo izquierdo recto
    /// separado un palmo para que farol, atillo y llaves respiren en espacio negativo.
    /// Sincronizada con Tools/blender/personajes/mundo5/poses_m5.py.
    /// </summary>
    public static class PoseCartelMundo5
    {
        public static PoseArticulada Evaluar(float tiempo, bool reducirMovimiento = false)
        {
            float respiro = 0f;
            float tiron = 0f;
            if (!reducirMovimiento)
            {
                respiro = Mathf.Sin(tiempo * 1.40f) * 0.6f;
                float ciclo = Mathf.Repeat(tiempo, 2.2f);
                if (ciclo < 0.24f) tiron = Mathf.Sin(ciclo / 0.24f * Mathf.PI) * 2.0f;
            }

            return new PoseArticulada
            {
                DesplazamientoCadera = Vector3.zero,
                Cadera = Vector3.zero,
                Columna = new Vector3(respiro * 0.4f, 0f, 0f),
                Pecho = new Vector3(respiro * 0.6f, 0f, 0f),
                Cuello = Vector3.zero,
                Cabeza = new Vector3(tiron * 0.4f, 0f, 0f),

                HombroD = new Vector3(0f, 0f, -4f),
                BrazoD = new Vector3(0f, 0f, -14f),
                AntebrazoD = new Vector3(0f, 0f, 74f + tiron),
                ManoD = new Vector3(0f, 0f, -4f),

                HombroI = new Vector3(0f, 0f, 4f),
                BrazoI = new Vector3(0f, 0f, 12f),
                AntebrazoI = new Vector3(-4f, 0f, -6f),
                ManoI = Vector3.zero,

                MusloD = Vector3.zero,
                PiernaD = Vector3.zero,
                PieD = Vector3.zero,
                MusloI = Vector3.zero,
                PiernaI = Vector3.zero,
                PieI = Vector3.zero,
                ObjetoD = Vector3.zero,
                ObjetoI = Vector3.zero,
                Pelo = Vector3.zero,
                Faldilla = Vector3.zero,
            };
        }
    }

    /// <summary>
    /// Diez gestos propios del Mundo 5 (Barrio Viejo), incluida la vendedora de la postal trabajando
    /// y decidiendo su propio encuadre con el bastidor hueco de madera.
    /// Sincronizados con Tools/blender/personajes/mundo5/poses_m5.py.
    /// </summary>
    public static class GestosMundo5
    {
        const float Phi = 1.6180339f;
        const float Raiz2 = 1.4142135f;

        public static PoseArticulada Evaluar(RolMundo5 rol, float tiempo, float semilla, bool reducirMovimiento = false)
        {
            float deriva = 0f;
            float micro = 0f;
            float act = 0f;
            if (!reducirMovimiento)
            {
                deriva = Mathf.PerlinNoise(semilla * 1.81f, tiempo * 0.20f) * 2f - 1f;
                micro = Mathf.PerlinNoise(semilla * 3.29f + 11.3f, tiempo * 0.56f) * 2f - 1f;
                float pulso = Mathf.PerlinNoise(semilla * 4.91f + 6.7f, tiempo * 0.16f);
                act = Mathf.SmoothStep(0.24f, 0.74f, pulso);
            }
            float t = tiempo + semilla * 3.3f;

            return rol switch
            {
                RolMundo5.QuienesHabitan => QuienesHabitan(t, deriva, micro, act),
                RolMundo5.FiestaCalle => FiestaCalle(t, deriva, micro, act),
                RolMundo5.HabitanteVecino => HabitanteVecino(t, deriva, micro, act),
                RolMundo5.FiestaVecino => FiestaVecino(t, deriva, micro, act),
                RolMundo5.ComparsaImprovisa => ComparsaImprovisa(t, deriva, micro, act),
                RolMundo5.ComparsaVecinoB => ComparsaVecinoB(t, deriva, micro, act),
                RolMundo5.ComparsaVecinoC => ComparsaVecinoC(t, deriva, micro, act),
                RolMundo5.VecinaFachada => VecinaFachada(t, deriva, micro, act),
                RolMundo5.VendedoraBarrio => VendedoraBarrio(t, deriva, micro, act),
                RolMundo5.VecinaYaViviaAqui => VecinaYaViviaAqui(t, deriva, micro, act),
                _ => default,
            };
        }

        static float Onda(float t, float f1, float f2) =>
            Mathf.Sin(t * f1) * 0.62f + Mathf.Sin(t * f2 * Phi + 1.2f) * 0.38f;

        static PoseArticulada QuienesHabitan(float t, float d, float m, float a)
        {
            float alumbrar = Onda(t, 0.84f, 0.52f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.02f + 0.01f * d, 0.010f + 0.005f * alumbrar, 0f),
                Cadera = new Vector3(4f, -12f + d * 4f, -6f),
                Columna = new Vector3(6f, 8f + d * 4f, -5f),
                Pecho = new Vector3(4f, 10f + alumbrar * 5f, -4f),
                Cuello = new Vector3(4f, -8f + d * 5f, -10f),
                Cabeza = new Vector3(6f + alumbrar * 4f, -14f + d * 8f, -12f - m * 3f),
                HombroD = new Vector3(2f, -4f, 4f),
                BrazoD = new Vector3(-20f, -8f, 14f),
                AntebrazoD = new Vector3(-46f, 20f, -90f + m * 5f),
                ManoD = new Vector3(-12f, 12f, 14f),
                HombroI = new Vector3(-4f, 4f, -10f),
                BrazoI = new Vector3(-26f - alumbrar * 8f, 10f, -14f - alumbrar * 6f),
                AntebrazoI = new Vector3(-34f - alumbrar * 6f, -14f, -84f - m * 6f),
                ManoI = new Vector3(12f, -8f, 12f),
                MusloD = new Vector3(-18f, 12f, 8f),
                PiernaD = new Vector3(24f, 0f, 0f),
                PieD = new Vector3(-6f, 14f, 0f),
                MusloI = new Vector3(8f, -10f, -7f),
                PiernaI = new Vector3(8f, 0f, 0f),
                PieI = new Vector3(-4f, -10f, 0f),
                ObjetoI = new Vector3(4f + alumbrar * 5f, 6f + d * 6f, 4f),
                Faldilla = new Vector3(8f + d * 3f, 0f, 6f),
            };
        }

        static PoseArticulada FiestaCalle(float t, float d, float m, float a)
        {
            float paso = Onda(t, 1.48f, 0.94f) * a;
            float cinta = Mathf.Sin(t * 1.18f * Raiz2 + d) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.03f + 0.018f * paso, -0.080f + 0.014f * Mathf.Abs(paso), 0.02f),
                Cadera = new Vector3(8f, 16f + paso * 8f, 8f + paso * 5f),
                Columna = new Vector3(-4f + paso * 4f, -14f - paso * 6f, 10f),
                Pecho = new Vector3(-6f, -16f - paso * 8f, 8f),
                Cuello = new Vector3(4f, 10f + d * 5f, -8f),
                Cabeza = new Vector3(6f + paso * 5f, 14f + d * 9f, -12f - m * 4f),
                HombroD = new Vector3(-10f, 4f, 16f),
                BrazoD = new Vector3(-22f - cinta * 12f, -10f, 86f + cinta * 12f),
                AntebrazoD = new Vector3(-18f - cinta * 10f, 12f, 26f + m * 10f),
                ManoD = new Vector3(-12f + cinta * 16f, 20f, -18f),
                HombroI = new Vector3(4f, -6f, -8f),
                BrazoI = new Vector3(16f + paso * 10f, 10f, -28f - paso * 8f),
                AntebrazoI = new Vector3(-46f, -18f, 46f + m * 8f),
                ManoI = new Vector3(12f, -14f, 16f),
                MusloD = new Vector3(-28f + paso * 6f, 14f, 16f),
                PiernaD = new Vector3(34f, 0f, 0f),
                PieD = new Vector3(-6f, 14f, 0f),
                MusloI = new Vector3(14f - paso * 6f, -14f, -14f),
                PiernaI = new Vector3(18f, 0f, 0f),
                PieI = new Vector3(-6f, -14f, 0f),
                ObjetoD = new Vector3(0f, 6f + cinta * 16f, -10f + cinta * 12f),
                Faldilla = new Vector3(12f + paso * 6f, 0f, -10f - d * 5f),
            };
        }

        static PoseArticulada HabitanteVecino(float t, float d, float m, float a)
        {
            float calma = Onda(t, 0.68f, 0.44f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.01f + 0.008f * d, 0.013f + 0.005f * calma, 0.03f),
                Cadera = new Vector3(10f, -10f + d * 4f, -4f),
                Columna = new Vector3(18f + calma * 2.5f, 6f, -5f),
                Pecho = new Vector3(16f + calma * 2.5f, 8f, -4f),
                Cuello = new Vector3(-8f, -6f + d * 4f, -8f),
                Cabeza = new Vector3(-12f + calma * 5f, -12f + d * 9f, -10f - m * 3f),
                HombroD = new Vector3(2f, -4f, -6f),
                BrazoD = new Vector3(-26f - calma * 8f, -10f, -10f),
                AntebrazoD = new Vector3(-54f - calma * 10f, 18f, 84f + calma * 6f),
                ManoD = new Vector3(-12f + m * 6f, 12f, -16f),
                HombroI = new Vector3(4f, 4f, 4f),
                BrazoI = new Vector3(-34f, 12f, 4f),
                AntebrazoI = new Vector3(-38f, -18f, 74f),
                ManoI = new Vector3(-8f, -10f, 10f),
                MusloD = new Vector3(-18f, 10f, 7f),
                PiernaD = new Vector3(24f, 0f, 0f),
                PieD = new Vector3(-6f, 10f, 0f),
                MusloI = new Vector3(-8f, -10f, -7f),
                PiernaI = new Vector3(14f, 0f, 0f),
                PieI = new Vector3(-5f, -10f, 0f),
                ObjetoD = new Vector3(8f, -8f + d * 4f, -4f),
            };
        }

        static PoseArticulada FiestaVecino(float t, float d, float m, float a)
        {
            // Percusión alternada irregular con ambas baquetas.
            float golpeD = Onda(t, 2.20f, 1.38f) * a;
            float golpeI = Onda(t + 0.9f, 2.20f, 1.38f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.02f + 0.012f * golpeD, -0.003f + 0.010f * Mathf.Abs(golpeD), 0.02f),
                Cadera = new Vector3(12f, 14f + golpeD * 5f, 6f),
                Columna = new Vector3(10f + golpeD * 3f, -10f, 6f),
                Pecho = new Vector3(6f, -14f - golpeD * 6f, 5f),
                Cuello = new Vector3(-6f, 8f + d * 4f, -8f),
                Cabeza = new Vector3(-8f + golpeD * 6f, 14f + d * 8f, -10f - m * 4f),
                HombroD = new Vector3(-4f, -4f, 10f),
                BrazoD = new Vector3(-28f - golpeD * 14f, -12f, 20f + golpeD * 10f),
                AntebrazoD = new Vector3(-36f - golpeD * 16f, 16f, 74f + golpeD * 12f),
                ManoD = new Vector3(14f + golpeD * 20f, 14f, -18f),
                HombroI = new Vector3(2f, 6f, 4f),
                BrazoI = new Vector3(-32f - golpeI * 14f, 14f, 6f - golpeI * 8f),
                AntebrazoI = new Vector3(-46f - golpeI * 16f, -20f, 52f - golpeI * 12f),
                ManoI = new Vector3(12f + golpeI * 20f, -14f, 14f),
                MusloD = new Vector3(-32f, 16f, 16f),
                PiernaD = new Vector3(42f, 0f, 0f),
                PieD = new Vector3(-10f, 16f, 0f),
                MusloI = new Vector3(-20f, -16f, -14f),
                PiernaI = new Vector3(28f, 0f, 0f),
                PieI = new Vector3(-8f, -16f, 0f),
                ObjetoD = new Vector3(-10f + golpeD * 12f, 14f, -14f),
                ObjetoI = new Vector3(8f + golpeI * 12f, -14f, 12f),
            };
        }

        static PoseArticulada ComparsaImprovisa(float t, float d, float m, float a)
        {
            float giro = Onda(t, 1.56f, 0.98f) * a;
            float impulso = Mathf.Sin(t * 1.22f * Raiz2 + d) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.03f + 0.016f * giro, -0.004f + 0.015f * Mathf.Abs(giro), 0.02f),
                Cadera = new Vector3(8f, -22f + giro * 9f, -8f - giro * 5f),
                Columna = new Vector3(4f + impulso * 4f, 16f + giro * 6f, -10f),
                Pecho = new Vector3(-4f, 20f + giro * 8f, -8f),
                Cuello = new Vector3(4f, -14f + d * 5f, 10f),
                Cabeza = new Vector3(6f + impulso * 5f, -20f + d * 9f, 14f + m * 4f),
                HombroD = new Vector3(2f, -6f, 6f),
                BrazoD = new Vector3(-28f - giro * 10f, -10f, 22f + giro * 8f),
                AntebrazoD = new Vector3(-48f - impulso * 10f, 22f, -94f + m * 8f),
                ManoD = new Vector3(-14f + giro * 16f, 14f, 16f),
                HombroI = new Vector3(-8f, 8f, -16f),
                BrazoI = new Vector3(18f - impulso * 12f, 16f, -78f - giro * 12f),
                AntebrazoI = new Vector3(-34f - impulso * 10f, -18f, -28f - m * 8f),
                ManoI = new Vector3(-14f + impulso * 18f, -16f, 18f),
                MusloD = new Vector3(-32f + giro * 8f, 16f, 12f),
                PiernaD = new Vector3(38f, 0f, 0f),
                PieD = new Vector3(-8f, 14f, 0f),
                MusloI = new Vector3(22f - giro * 8f, -12f, -12f),
                PiernaI = new Vector3(18f, 0f, 0f),
                PieI = new Vector3(-6f, -12f, 0f),
                Faldilla = new Vector3(12f + giro * 7f, 0f, -14f - impulso * 6f),
            };
        }

        static PoseArticulada ComparsaVecinoB(float t, float d, float m, float a)
        {
            float solemne = Onda(t, 0.92f, 0.58f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.03f + 0.012f * solemne, -0.020f + 0.008f * Mathf.Abs(solemne), 0f),
                Cadera = new Vector3(6f, -16f + solemne * 6f, 8f),
                Columna = new Vector3(6f, 12f + solemne * 5f, 10f),
                Pecho = new Vector3(4f, 14f + solemne * 6f, 8f),
                Cuello = new Vector3(-4f, -10f + d * 5f, -10f),
                Cabeza = new Vector3(-6f + solemne * 5f, -16f + d * 9f, -12f - m * 3f),
                HombroD = new Vector3(-6f, -4f, 14f),
                BrazoD = new Vector3(-22f - solemne * 10f, -12f, 62f + solemne * 10f),
                AntebrazoD = new Vector3(-26f - solemne * 8f, 14f, 28f + m * 8f),
                ManoD = new Vector3(-14f + solemne * 14f, 16f, -18f),
                HombroI = new Vector3(6f, 6f, -8f),
                BrazoI = new Vector3(14f + solemne * 6f, 12f, -26f),
                AntebrazoI = new Vector3(-38f, -14f, 42f + d * 6f),
                ManoI = new Vector3(10f, -12f, 14f),
                MusloD = new Vector3(-24f, 14f, 14f),
                PiernaD = new Vector3(30f, 0f, 0f),
                PieD = new Vector3(-6f, 14f, 0f),
                MusloI = new Vector3(10f, -14f, -14f),
                PiernaI = new Vector3(14f, 0f, 0f),
                PieI = new Vector3(-6f, -14f, 0f),
                Faldilla = new Vector3(10f + solemne * 6f, 0f, 12f + d * 5f),
            };
        }

        static PoseArticulada ComparsaVecinoC(float t, float d, float m, float a)
        {
            float baile = Onda(t, 1.62f, 1.04f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.02f + 0.016f * baile, -0.001f + 0.014f * Mathf.Abs(baile), 0.02f),
                Cadera = new Vector3(8f, 18f + baile * 10f, -7f - baile * 5f),
                Columna = new Vector3(6f + baile * 3f, -14f - baile * 6f, -8f),
                Pecho = new Vector3(2f, -18f - baile * 8f, -6f),
                Cuello = new Vector3(-4f, 12f + d * 5f, 8f),
                Cabeza = new Vector3(-8f + baile * 5f, 18f + d * 9f, 12f + m * 4f),
                HombroD = new Vector3(-6f, -6f, 14f),
                BrazoD = new Vector3(-46f - baile * 10f, -12f, 56f + baile * 12f),
                AntebrazoD = new Vector3(-36f - baile * 8f, 18f, 32f + m * 10f),
                ManoD = new Vector3(-16f + baile * 16f, 16f, -18f),
                HombroI = new Vector3(-6f, 6f, -14f),
                BrazoI = new Vector3(18f + baile * 10f, 16f, -74f - baile * 12f),
                AntebrazoI = new Vector3(-26f - baile * 8f, -16f, -22f - m * 10f),
                ManoI = new Vector3(-14f + baile * 16f, -18f, 18f),
                MusloD = new Vector3(-24f + baile * 8f, 14f, 14f),
                PiernaD = new Vector3(32f, 0f, 0f),
                PieD = new Vector3(-8f, 14f, 0f),
                MusloI = new Vector3(16f - baile * 8f, -14f, -12f),
                PiernaI = new Vector3(24f, 0f, 0f),
                PieI = new Vector3(-8f, -14f, 0f),
                Faldilla = new Vector3(14f + baile * 8f, 0f, -12f - baile * 7f),
            };
        }

        static PoseArticulada VecinaFachada(float t, float d, float m, float a)
        {
            float asoma = Onda(t, 0.86f, 0.54f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.02f + 0.01f * d, 0.009f, 0.02f),
                Cadera = new Vector3(8f, -18f + d * 4f, -6f),
                Columna = new Vector3(12f + asoma * 3f, 14f + asoma * 5f, -8f),
                Pecho = new Vector3(12f, 16f + asoma * 6f, -6f),
                Cuello = new Vector3(4f, -12f + d * 6f, -14f),
                Cabeza = new Vector3(6f + asoma * 5f, -20f + d * 10f, -18f - m * 4f),
                HombroD = new Vector3(2f, -4f, -6f),
                BrazoD = new Vector3(-36f - asoma * 10f, -12f, -4f + asoma * 6f),
                AntebrazoD = new Vector3(-26f - asoma * 8f, 14f, 26f + m * 8f),
                ManoD = new Vector3(-12f + asoma * 14f, 12f, -10f),
                HombroI = new Vector3(4f, 4f, 4f),
                BrazoI = new Vector3(-10f, 8f, -6f),
                AntebrazoI = new Vector3(-44f + d * 5f, -12f, 52f),
                ManoI = new Vector3(12f, -8f, 10f),
                MusloD = new Vector3(-22f, 12f, 8f),
                PiernaD = new Vector3(28f, 0f, 0f),
                PieD = new Vector3(-6f, 12f, 0f),
                MusloI = new Vector3(8f, -12f, -8f),
                PiernaI = new Vector3(10f, 0f, 0f),
                PieI = new Vector3(-4f, -12f, 0f),
                ObjetoI = new Vector3(4f, 8f + d * 6f, 4f),
                Faldilla = new Vector3(10f + asoma * 4f, 0f, 8f),
                Pelo = new Vector3(8f, -8f, -8f + asoma * 5f),
            };
        }

        static PoseArticulada VendedoraBarrio(float t, float d, float m, float a)
        {
            // Trabaja y decide: mueve con deliberación el bastidor hueco de madera mirando qué encuadra.
            float encuadre = Onda(t, 0.78f, 0.49f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.02f + 0.01f * d, 0.002f, 0.01f),
                Cadera = new Vector3(6f, 14f + d * 4f, 5f),
                Columna = new Vector3(8f, -8f - encuadre * 4f, 5f),
                Pecho = new Vector3(6f, -12f - encuadre * 6f, 4f),
                Cuello = new Vector3(-2f, 8f + d * 5f, -6f),
                Cabeza = new Vector3(-4f + encuadre * 5f, 14f + d * 9f, -8f - m * 3f),
                HombroD = new Vector3(-2f, -4f, 6f),
                BrazoD = new Vector3(-20f - encuadre * 10f, -8f, 12f + encuadre * 8f),
                AntebrazoD = new Vector3(-36f - encuadre * 8f, 14f, 88f + m * 6f),
                ManoD = new Vector3(-10f + encuadre * 8f, -18f, -14f),
                HombroI = new Vector3(2f, 4f, -8f),
                BrazoI = new Vector3(-14f, 10f, -14f),
                AntebrazoI = new Vector3(-44f, -16f, 74f),
                ManoI = new Vector3(-10f, -12f, 14f),
                MusloD = new Vector3(-20f, 14f, 10f),
                PiernaD = new Vector3(26f, 0f, 0f),
                PieD = new Vector3(-6f, 14f, 0f),
                MusloI = new Vector3(8f, -12f, -9f),
                PiernaI = new Vector3(10f, 0f, 0f),
                PieI = new Vector3(-5f, -12f, 0f),
                ObjetoD = new Vector3(4f + encuadre * 6f, -8f + encuadre * 10f, -6f + m * 4f),
            };
        }

        static PoseArticulada VecinaYaViviaAqui(float t, float d, float m, float a)
        {
            float saludo = Onda(t, 0.96f, 0.62f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.02f + 0.01f * d, 0.017f, 0f),
                Cadera = new Vector3(5f, 10f + d * 4f, 6f),
                Columna = new Vector3(6f, -8f, 6f),
                Pecho = new Vector3(4f, -10f - saludo * 4f, 5f),
                Cuello = new Vector3(4f, 8f + d * 4f, -10f),
                Cabeza = new Vector3(6f + saludo * 4f, 14f + d * 8f, -14f - m * 3f),
                HombroD = new Vector3(-4f, -4f, 10f),
                BrazoD = new Vector3(-24f - saludo * 8f, -10f, 38f + saludo * 8f),
                AntebrazoD = new Vector3(-32f - saludo * 8f, 14f, 64f + m * 8f),
                ManoD = new Vector3(-12f + saludo * 14f, 14f, -14f),
                HombroI = new Vector3(4f, 4f, 6f),
                BrazoI = new Vector3(-10f, 6f, 12f),
                AntebrazoI = new Vector3(-20f, -10f, -18f + d * 5f),
                ManoI = new Vector3(8f, -8f, 8f),
                MusloD = new Vector3(-16f, 12f, 8f),
                PiernaD = new Vector3(22f, 0f, 0f),
                PieD = new Vector3(-6f, 12f, 0f),
                MusloI = new Vector3(8f, -10f, -7f),
                PiernaI = new Vector3(8f, 0f, 0f),
                PieI = new Vector3(-4f, -10f, 0f),
                ObjetoI = new Vector3(4f, 6f + d * 8f, 4f),
            };
        }

        // ---- Poses de coreografía para las dos noches de la Casa de la Postal y el gesto del hilo ----

        public static PoseArticulada EvaluarPasoCaminando(float fase, float amplitud = 1f)
        {
            float s = Mathf.Sin(fase * Mathf.PI * 2f) * amplitud;
            float c = Mathf.Cos(fase * Mathf.PI * 2f) * amplitud;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, Mathf.Abs(c) * 0.022f - 0.015f, 0f),
                Cadera = new Vector3(4f, s * 6f, -s * 3f),
                Columna = new Vector3(6f, -s * 5f, s * 2f),
                Pecho = new Vector3(4f, -s * 6f, 0f),
                Cabeza = new Vector3(-2f, s * 3f, 0f),
                BrazoD = new Vector3(s * 18f, 0f, 8f),
                AntebrazoD = new Vector3(-18f - Mathf.Max(0f, -s) * 14f, 0f, 16f),
                BrazoI = new Vector3(-s * 18f, 0f, -8f),
                AntebrazoI = new Vector3(-18f - Mathf.Max(0f, s) * 14f, 0f, -16f),
                MusloD = new Vector3(-s * 24f, 0f, 4f),
                PiernaD = new Vector3(Mathf.Max(0f, s) * 32f + 8f, 0f, 0f),
                PieD = new Vector3(-6f, 0f, 0f),
                MusloI = new Vector3(s * 24f, 0f, -4f),
                PiernaI = new Vector3(Mathf.Max(0f, -s) * 32f + 8f, 0f, 0f),
                PieI = new Vector3(-6f, 0f, 0f),
                Faldilla = new Vector3(8f + Mathf.Abs(s) * 6f, 0f, s * 4f),
            };
        }

        public static PoseArticulada EvaluarHabitanteLlevandoSilla(float peso, float paso)
        {
            float s = Mathf.Sin(paso * Mathf.PI * 3f) * peso;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.045f * peso, 0.02f),
                Cadera = new Vector3(12f * peso, s * 5f, -3f),
                Columna = new Vector3(14f * peso, -s * 4f, 0f),
                Pecho = new Vector3(10f * peso, 0f, 0f),
                Cuello = new Vector3(-8f * peso, 0f, 0f),
                Cabeza = new Vector3(-10f * peso, 4f, -4f),
                HombroD = new Vector3(4f, 6f, -6f),
                BrazoD = new Vector3(-34f, -8f, -10f),
                AntebrazoD = new Vector3(-28f, 12f, 22f),
                HombroI = new Vector3(4f, -6f, 6f),
                BrazoI = new Vector3(-34f, 8f, 10f),
                AntebrazoI = new Vector3(-28f, -12f, -22f),
                MusloD = new Vector3(-22f - s * 14f, 8f, 6f),
                PiernaD = new Vector3(28f + Mathf.Max(0f, s) * 16f, 0f, 0f),
                PieD = new Vector3(-6f, 8f, 0f),
                MusloI = new Vector3(-10f + s * 14f, -8f, -6f),
                PiernaI = new Vector3(18f + Mathf.Max(0f, -s) * 16f, 0f, 0f),
                PieI = new Vector3(-6f, -8f, 0f),
                Faldilla = new Vector3(10f, 0f, 4f),
            };
        }

        public static PoseArticulada EvaluarHabitanteSirviendoPlato(float alcance)
        {
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.01f, -0.095f * alcance, 0.07f * alcance),
                Cadera = new Vector3(14f * alcance, -8f, -4f),
                Columna = new Vector3(22f * alcance, 10f * alcance, -4f),
                Pecho = new Vector3(16f * alcance, 12f * alcance, -3f),
                Cuello = new Vector3(-10f * alcance, -6f, -4f),
                Cabeza = new Vector3(-6f, -10f, -6f),
                HombroD = new Vector3(4f, 8f, -4f),
                BrazoD = new Vector3(-40f, -10f, -6f),
                AntebrazoD = new Vector3(-26f, 10f, 18f),
                HombroI = new Vector3(2f, -4f, 6f),
                BrazoI = new Vector3(-22f, 10f, 14f),
                AntebrazoI = new Vector3(-36f, -12f, -24f),
                MusloD = new Vector3(-18f, 10f, 7f),
                PiernaD = new Vector3(24f, 0f, 0f),
                PieD = new Vector3(-6f, 10f, 0f),
                MusloI = new Vector3(-8f, -8f, -6f),
                PiernaI = new Vector3(14f, 0f, 0f),
                PieI = new Vector3(-6f, -8f, 0f),
                Faldilla = new Vector3(8f, 0f, 5f),
            };
        }

        public static PoseArticulada EvaluarHabitanteEsperandoEnMesa()
        {
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.0f, -0.025f, 0.01f),
                Cadera = new Vector3(6f, 8f, 3f),
                Columna = new Vector3(10f, -6f, 2f),
                Pecho = new Vector3(8f, -8f, 2f),
                Cuello = new Vector3(-2f, 6f, 4f),
                Cabeza = new Vector3(4f, 10f, 4f),
                HombroD = new Vector3(2f, -4f, -4f),
                BrazoD = new Vector3(-12f, -4f, -6f),
                AntebrazoD = new Vector3(-34f, 10f, 24f),
                ManoD = new Vector3(-6f, 8f, -8f),
                HombroI = new Vector3(2f, 6f, 6f),
                BrazoI = new Vector3(-30f, 8f, 10f),
                AntebrazoI = new Vector3(-24f, -10f, -16f),
                ManoI = new Vector3(6f, -8f, 8f),
                MusloD = new Vector3(-10f, 6f, 4f),
                PiernaD = new Vector3(14f, 0f, 0f),
                PieD = new Vector3(-4f, 6f, 0f),
                MusloI = new Vector3(6f, -6f, -4f),
                PiernaI = new Vector3(8f, 0f, 0f),
                PieI = new Vector3(-4f, -6f, 0f),
                Faldilla = new Vector3(6f, 0f, 3f),
            };
        }

        public static PoseArticulada EvaluarVecinoPegandoDibujo(float presion, bool apartadoFinal)
        {
            if (apartadoFinal)
            {
                return new PoseArticulada
                {
                    DesplazamientoCadera = Vector3.zero,
                    Cadera = new Vector3(4f, -12f, -3f),
                    Columna = new Vector3(6f, 8f, -3f),
                    Pecho = new Vector3(4f, 10f, -2f),
                    Cabeza = new Vector3(2f, -8f, -5f),
                    BrazoD = new Vector3(-18f, -6f, -10f),
                    AntebrazoD = new Vector3(-42f, 14f, 52f),
                    BrazoI = new Vector3(-14f, 8f, 10f),
                    AntebrazoI = new Vector3(-34f, -12f, -36f),
                    MusloD = new Vector3(-12f, 8f, 6f),
                    PiernaD = new Vector3(16f, 0f, 0f),
                    MusloI = new Vector3(6f, -8f, -6f),
                    PiernaI = new Vector3(8f, 0f, 0f),
                };
            }
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, 0.01f * presion, 0.03f * presion),
                Cadera = new Vector3(6f, 6f, 2f),
                Columna = new Vector3(10f * presion, -6f, 2f),
                Pecho = new Vector3(8f * presion, -8f, 2f),
                Cabeza = new Vector3(-8f * presion, 6f, -4f),
                BrazoD = new Vector3(-56f, -8f, 28f),
                AntebrazoD = new Vector3(-24f, 10f, 14f),
                BrazoI = new Vector3(-34f, 8f, -14f),
                AntebrazoI = new Vector3(-32f, -12f, -20f),
                MusloD = new Vector3(-16f, 10f, 6f),
                PiernaD = new Vector3(20f, 0f, 0f),
                MusloI = new Vector3(8f, -8f, -6f),
                PiernaI = new Vector3(12f, 0f, 0f),
            };
        }

        public static PoseArticulada EvaluarFiestaEmpujandoMesa(float esfuerzo)
        {
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.11f * esfuerzo, 0.06f * esfuerzo),
                Cadera = new Vector3(18f * esfuerzo, 4f, 3f),
                Columna = new Vector3(22f * esfuerzo, -4f, 2f),
                Pecho = new Vector3(16f * esfuerzo, 0f, 0f),
                Cuello = new Vector3(-12f * esfuerzo, 0f, 0f),
                Cabeza = new Vector3(-14f * esfuerzo, 4f, -4f),
                HombroD = new Vector3(8f, 10f, -6f),
                BrazoD = new Vector3(-54f, -6f, -8f),
                AntebrazoD = new Vector3(-20f, 8f, 12f),
                HombroI = new Vector3(8f, -10f, 6f),
                BrazoI = new Vector3(-54f, 6f, 8f),
                AntebrazoI = new Vector3(-20f, -8f, -12f),
                MusloD = new Vector3(-34f * esfuerzo, 10f, 10f),
                PiernaD = new Vector3(44f * esfuerzo, 0f, 0f),
                PieD = new Vector3(-10f * esfuerzo, 10f, 0f),
                MusloI = new Vector3(18f * esfuerzo, -10f, -10f),
                PiernaI = new Vector3(20f * esfuerzo, 0f, 0f),
                PieI = new Vector3(-8f * esfuerzo, -10f, 0f),
                Faldilla = new Vector3(14f * esfuerzo, 0f, -6f),
            };
        }

        public static PoseArticulada EvaluarFiestaSosteniendoPuerta(float apertura)
        {
            // Cuerpo apoyado con aplomo contra la hoja abierta, brazo izquierdo sosteniéndola y brazo derecho
            // en gesto cálido de bienvenida hacia el interior (sin abrir piernas en exceso ni alzar bastón al techo).
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.02f, -0.02f, 0.01f),
                Cadera = new Vector3(4f, 14f, 4f),
                Columna = new Vector3(-2f, -12f, 5f),
                Pecho = new Vector3(-4f, -14f, 4f),
                Cuello = new Vector3(2f, 10f, -4f),
                Cabeza = new Vector3(4f, 18f, -6f),
                HombroD = new Vector3(-4f, 4f, 8f),
                BrazoD = new Vector3(-28f, -14f, 34f + apertura * 10f),
                AntebrazoD = new Vector3(-30f, 16f, 26f),
                ManoD = new Vector3(-10f, 14f, -12f),
                HombroI = new Vector3(4f, -6f, -10f),
                BrazoI = new Vector3(-20f, 10f, -36f),
                AntebrazoI = new Vector3(-20f, -10f, -14f),
                ManoI = new Vector3(6f, -8f, 8f),
                MusloD = new Vector3(-14f, 10f, 6f),
                PiernaD = new Vector3(18f, 0f, 0f),
                PieD = new Vector3(-4f, 10f, 0f),
                MusloI = new Vector3(10f, -10f, -6f),
                PiernaI = new Vector3(12f, 0f, 0f),
                PieI = new Vector3(-4f, -10f, 0f),
                Faldilla = new Vector3(8f, 0f, -6f),
            };
        }

        public static PoseArticulada EvaluarInvitadoFiesta(float fase, bool dentroSala, bool reducir)
        {
            float amp = reducir ? 0f : 1f;
            float paso = Mathf.Sin(fase * Mathf.PI * 2f) * amp;
            if (dentroSala)
            {
                return new PoseArticulada
                {
                    DesplazamientoCadera = new Vector3(0.02f * paso, -0.02f + Mathf.Abs(paso) * 0.015f, 0f),
                    Cadera = new Vector3(6f, -14f + paso * 8f, -6f),
                    Columna = new Vector3(-4f, 12f - paso * 6f, -6f),
                    Pecho = new Vector3(-4f, 14f, -5f),
                    Cabeza = new Vector3(4f, -12f, -8f),
                    BrazoD = new Vector3(-34f, -12f, 36f + paso * 8f),
                    AntebrazoD = new Vector3(-54f, 22f, 48f),
                    BrazoI = new Vector3(-28f, 12f, -34f - paso * 6f),
                    AntebrazoI = new Vector3(-48f, -20f, -44f),
                    MusloD = new Vector3(-20f + paso * 8f, 12f, 8f),
                    PiernaD = new Vector3(26f, 0f, 0f),
                    MusloI = new Vector3(10f - paso * 8f, -12f, -8f),
                    PiernaI = new Vector3(14f, 0f, 0f),
                    Faldilla = new Vector3(10f, 0f, -8f),
                };
            }
            // Cruzando el umbral de la puerta: zancada larga viva y brazo levantado saludando.
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.03f, 0.03f),
                Cadera = new Vector3(8f, 12f, 5f),
                Columna = new Vector3(8f, -10f, 4f),
                Pecho = new Vector3(4f, -12f, 3f),
                Cabeza = new Vector3(-4f, 8f, -6f),
                BrazoD = new Vector3(-44f, -8f, 38f),
                AntebrazoD = new Vector3(-28f, 12f, 24f),
                BrazoI = new Vector3(18f, 8f, -18f),
                AntebrazoI = new Vector3(-34f, -12f, -20f),
                MusloD = new Vector3(-32f, 8f, 8f),
                PiernaD = new Vector3(26f, 0f, 0f),
                PieD = new Vector3(-6f, 8f, 0f),
                MusloI = new Vector3(24f, -8f, -8f),
                PiernaI = new Vector3(32f, 0f, 0f),
                PieI = new Vector3(-12f, -8f, 0f),
                Faldilla = new Vector3(12f, 0f, 6f),
            };
        }

        public static PoseArticulada EvaluarVecinoHiloSuelto(int respuesta, float avance, float tiempo, bool reducir)
        {
            float amp = reducir ? 0f : 1f;
            float respiro = Mathf.Sin(tiempo * 1.4f) * amp;
            if (avance <= 0.02f)
            {
                // Reposo autónomo tranquilo: nadie espera órdenes de la figura.
                return new PoseArticulada
                {
                    DesplazamientoCadera = new Vector3(0f, 0.006f * respiro, 0f),
                    Cadera = new Vector3(4f, -8f, -3f),
                    Columna = new Vector3(6f + respiro * 1.5f, 6f, -3f),
                    Pecho = new Vector3(4f, 8f, -2f),
                    Cabeza = new Vector3(4f + respiro * 2f, -10f, -6f),
                    BrazoD = new Vector3(-16f, -6f, -10f),
                    AntebrazoD = new Vector3(-42f, 14f, 46f),
                    BrazoI = new Vector3(-14f, 8f, 12f),
                    AntebrazoI = new Vector3(-38f, -12f, -36f),
                    MusloD = new Vector3(-14f, 8f, 6f),
                    PiernaD = new Vector3(18f, 0f, 0f),
                    MusloI = new Vector3(6f, -8f, -6f),
                    PiernaI = new Vector3(8f, 0f, 0f),
                };
            }

            // Seis respuestas autónomas: tres completan el intervalo y tres no (rechazar ritmo, esperar, seguir otro ritmo).
            return respuesta switch
            {
                0 => new PoseArticulada
                {
                    // CompletarOnda: brazo derecho alto trazando un arco de canto en el aire abierto.
                    DesplazamientoCadera = new Vector3(0.02f, 0.015f, 0f),
                    Cadera = new Vector3(4f, -12f, -5f),
                    Columna = new Vector3(-4f, 10f, -5f),
                    Pecho = new Vector3(-6f, 12f, -4f),
                    Cabeza = new Vector3(-8f, -8f, -8f),
                    BrazoD = new Vector3(-54f, -10f, 58f + respiro * 5f),
                    AntebrazoD = new Vector3(-22f, 12f, 20f),
                    BrazoI = new Vector3(-16f, 10f, -20f),
                    AntebrazoI = new Vector3(-36f, -12f, -24f),
                    MusloD = new Vector3(-16f, 10f, 7f),
                    PiernaD = new Vector3(20f, 0f, 0f),
                    MusloI = new Vector3(8f, -10f, -7f),
                    PiernaI = new Vector3(10f, 0f, 0f),
                },
                1 => new PoseArticulada
                {
                    // RechazarRitmo: gira la cabeza negando y aparta la palma derecha hacia fuera sin tocar el hilo.
                    DesplazamientoCadera = new Vector3(-0.02f, 0.0f, -0.02f),
                    Cadera = new Vector3(4f, 16f, 4f),
                    Columna = new Vector3(-3f, -10f, 5f),
                    Pecho = new Vector3(-4f, -12f, 4f),
                    Cuello = new Vector3(2f, 12f, -6f),
                    Cabeza = new Vector3(4f, 24f + Mathf.Sin(tiempo * 4.2f) * 8f * amp, -8f),
                    HombroD = new Vector3(-4f, -6f, 12f),
                    BrazoD = new Vector3(-34f, -16f, 52f + respiro * 4f),
                    AntebrazoD = new Vector3(-42f, 20f, 36f),
                    ManoD = new Vector3(-28f, 16f, -22f),
                    BrazoI = new Vector3(-10f, 8f, -12f),
                    AntebrazoI = new Vector3(-40f, -12f, -34f),
                    MusloD = new Vector3(-14f, 10f, 6f),
                    PiernaD = new Vector3(18f, 0f, 0f),
                    MusloI = new Vector3(10f, -10f, -6f),
                    PiernaI = new Vector3(12f, 0f, 0f),
                },
                2 => new PoseArticulada
                {
                    // CompletarTecho: silueta angular de tejado a dos aguas entre el poste y la vecina.
                    DesplazamientoCadera = new Vector3(0f, -0.01f, 0.02f),
                    Cadera = new Vector3(6f, 4f, 2f),
                    Columna = new Vector3(8f, -4f, 2f),
                    Pecho = new Vector3(6f, -4f, 0f),
                    Cabeza = new Vector3(-4f, 6f, 8f),
                    BrazoD = new Vector3(-44f, -12f, 34f),
                    AntebrazoD = new Vector3(-40f, 18f, 42f),
                    BrazoI = new Vector3(-38f, 12f, -32f),
                    AntebrazoI = new Vector3(-38f, -16f, -38f),
                    MusloD = new Vector3(-16f, 10f, 8f),
                    PiernaD = new Vector3(20f, 0f, 0f),
                    MusloI = new Vector3(-10f, -10f, -8f),
                    PiernaI = new Vector3(16f, 0f, 0f),
                },
                3 => new PoseArticulada
                {
                    // Esperar: observa el hilo suelto en silencio con las manos recogidas en calma, sin obedecer.
                    DesplazamientoCadera = new Vector3(0f, 0.004f * respiro, 0f),
                    Cadera = new Vector3(2f, -6f, -2f),
                    Columna = new Vector3(4f + respiro, 6f, -2f),
                    Pecho = new Vector3(4f, 6f, -2f),
                    Cuello = new Vector3(2f, -6f, 8f),
                    Cabeza = new Vector3(6f, -12f, 12f),
                    BrazoD = new Vector3(-14f, -4f, -8f),
                    AntebrazoD = new Vector3(-56f, 18f, 58f),
                    ManoD = new Vector3(8f, 10f, -8f),
                    BrazoI = new Vector3(-14f, 4f, 8f),
                    AntebrazoI = new Vector3(-54f, -18f, -54f),
                    ManoI = new Vector3(8f, -10f, 8f),
                    MusloD = new Vector3(-10f, 6f, 4f),
                    PiernaD = new Vector3(12f, 0f, 0f),
                    MusloI = new Vector3(6f, -6f, -4f),
                    PiernaI = new Vector3(8f, 0f, 0f),
                },
                4 => new PoseArticulada
                {
                    // SeguirConOtroRitmo: se abre hacia la calle ignorando el hilo del poste y marca su propio compás aparte.
                    DesplazamientoCadera = new Vector3(-0.02f, -0.01f + Mathf.Abs(respiro) * 0.01f, 0.02f),
                    Cadera = new Vector3(6f, 18f, 6f),
                    Columna = new Vector3(-4f, -14f, 6f),
                    Pecho = new Vector3(-4f, -16f, 5f),
                    Cabeza = new Vector3(-6f, 14f, -10f),
                    BrazoD = new Vector3(-42f, -14f, 48f + respiro * 8f),
                    AntebrazoD = new Vector3(-26f, 16f, 24f),
                    BrazoI = new Vector3(-26f, 12f, -42f - respiro * 6f),
                    AntebrazoI = new Vector3(-34f, -14f, -26f),
                    MusloD = new Vector3(-20f, 12f, 8f),
                    PiernaD = new Vector3(26f, 0f, 0f),
                    MusloI = new Vector3(12f, -12f, -8f),
                    PiernaI = new Vector3(16f, 0f, 0f),
                },
                _ => new PoseArticulada
                {
                    // CompletarDobleArco: se inclina hacia el aire abierto trazando dos crestas bajas y sueltas.
                    DesplazamientoCadera = new Vector3(0.02f, -0.02f, 0.02f),
                    Cadera = new Vector3(8f, -14f, -5f),
                    Columna = new Vector3(8f, 12f, -6f),
                    Pecho = new Vector3(6f, 14f, -5f),
                    Cabeza = new Vector3(-4f, -12f, -8f),
                    BrazoD = new Vector3(-32f, -12f, 44f + respiro * 6f),
                    AntebrazoD = new Vector3(-22f, 12f, 18f),
                    BrazoI = new Vector3(-20f, 12f, -34f - respiro * 4f),
                    AntebrazoI = new Vector3(-30f, -12f, -22f),
                    MusloD = new Vector3(-20f, 12f, 10f),
                    PiernaD = new Vector3(26f, 0f, 0f),
                    MusloI = new Vector3(12f, -10f, -10f),
                    PiernaI = new Vector3(16f, 0f, 0f),
                },
            };
        }
    }
}
