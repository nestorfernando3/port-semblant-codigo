using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Mercado.Intercambio
{
    /// <summary>
    /// Poses articuladas erguidas, con peso natural, pausas y lenguaje corporal legible para los siete tratos.
    /// Los brazos se orientan siempre en espacio mundo mediante <see cref="IkManosIntercambio"/> para neutralizar
    /// cualquier pose previa de escena o de otros mundos.
    /// </summary>
    public static class PosesIntercambioMercado
    {
        public static PoseArticulada EvaluarVendedor(
            in DefinicionTratoMercado def,
            FaseTratoMercado fase,
            float uFase,
            bool reducirMovimiento,
            int composicionReducida)
        {
            if (reducirMovimiento)
                return ComposicionVendedor(def, composicionReducida);

            float suave = Mathf.SmoothStep(0f, 1f, uFase);
            float pulso = Mathf.Sin(uFase * Mathf.PI);

            float inclinacion = 5f;
            float giroPecho = 0f;
            float cabezaPitch = 3f;
            float cabezaYaw = 0f;
            float cabezaRoll = 0f;
            float caderaY = -0.022f;
            float caderaZ = 0.030f;

            switch (fase)
            {
                case FaseTratoMercado.Senalar:
                    inclinacion = Mathf.Lerp(4f, 7f, suave);
                    cabezaYaw = Mathf.Lerp(-8f, -16f, pulso);
                    cabezaPitch = 5f;
                    cabezaRoll = -4f * pulso;
                    break;

                case FaseTratoMercado.Elegir:
                    inclinacion = 7f + 3f * pulso;
                    giroPecho = -9f * pulso;
                    cabezaPitch = 8f * pulso;
                    cabezaYaw = -12f * pulso;
                    caderaY = -0.032f - def.PesoMercancia * 0.25f * pulso;
                    break;

                case FaseTratoMercado.PrepararOPesar:
                    if (def.EsRegateo)
                    {
                        if (uFase < 0.48f)
                        {
                            float uNeg = uFase / 0.48f;
                            cabezaYaw = Mathf.Sin(uNeg * Mathf.PI * 2.5f) * 20f;
                            cabezaPitch = -3f;
                            inclinacion = 4f;
                            giroPecho = -6f * Mathf.Sin(uNeg * Mathf.PI);
                        }
                        else if (uFase < 0.78f)
                        {
                            float uAc = (uFase - 0.48f) / 0.30f;
                            cabezaPitch = Mathf.Sin(uAc * Mathf.PI * 2f) * 12f;
                            inclinacion = 7f;
                        }
                        else
                        {
                            inclinacion = 8f;
                            cabezaPitch = 9f;
                        }
                    }
                    else if (def.EsReparto)
                    {
                        inclinacion = 7f + 3f * pulso;
                        cabezaPitch = 6f + Mathf.Sin(uFase * Mathf.PI * 2f) * 7f;
                        cabezaRoll = 4f * pulso;
                    }
                    else if (def.UsaRomana)
                    {
                        float rebote = Mathf.Sin(uFase * Mathf.PI * 3f) * Mathf.Exp(-uFase * 1.4f);
                        inclinacion = 6f;
                        giroPecho = 5f;
                        cabezaPitch = 5f + rebote * 5f;
                        cabezaRoll = -6f;
                        caderaY = -0.030f - Mathf.Abs(rebote) * 0.015f;
                    }
                    else
                    {
                        float mov = Mathf.Sin(uFase * Mathf.PI * 2f);
                        inclinacion = 8f + 2f * pulso;
                        cabezaPitch = 10f;
                        giroPecho = mov * 5f;
                        caderaY = -0.032f - def.PesoMercancia * 0.25f * pulso;
                    }
                    break;

                case FaseTratoMercado.PasarMercancia:
                    inclinacion = 13f + 2f * pulso;
                    giroPecho = 5f * pulso;
                    cabezaPitch = 5f;
                    caderaY = -0.040f - def.PesoMercancia * 0.30f * pulso;
                    caderaZ = 0.095f;
                    break;

                case FaseTratoMercado.DarACambio:
                    inclinacion = 12f;
                    giroPecho = def.TipoPago == TipoPagoTrato.PromesaMano ? 6f * pulso : -5f * pulso;
                    cabezaPitch = 4f + Mathf.Sin(Mathf.Clamp01((uFase - 0.35f) / 0.65f) * Mathf.PI) * 11f;
                    caderaY = -0.038f;
                    caderaZ = 0.092f;
                    break;

                case FaseTratoMercado.Despedida:
                    inclinacion = Mathf.Lerp(7f, 3f, suave);
                    cabezaPitch = Mathf.Sin(uFase * Mathf.PI) * 10f;
                    caderaY = Mathf.Lerp(-0.028f, -0.015f, suave);
                    caderaZ = Mathf.Lerp(0.050f, 0.012f, suave);
                    break;
            }

            return ConstruirPoseBase(caderaY, caderaZ, inclinacion, giroPecho, cabezaPitch, cabezaYaw, cabezaRoll);
        }

        public static PoseArticulada EvaluarComprador(
            in DefinicionTratoMercado def,
            FaseTratoMercado fase,
            float uFase,
            bool reducirMovimiento,
            int composicionReducida)
        {
            if (reducirMovimiento)
                return ComposicionComprador(def, composicionReducida);

            float suave = Mathf.SmoothStep(0f, 1f, uFase);
            float pulso = Mathf.Sin(uFase * Mathf.PI);

            float inclinacion = 5f;
            float giroPecho = 0f;
            float cabezaPitch = 2f;
            float cabezaYaw = 0f;
            float cabezaRoll = 0f;
            float caderaY = -0.020f;
            float caderaZ = 0.030f;

            switch (fase)
            {
                case FaseTratoMercado.Senalar:
                    inclinacion = 7f + 2f * pulso;
                    giroPecho = 7f * pulso;
                    cabezaYaw = 9f * pulso;
                    cabezaPitch = 3f;
                    caderaZ = 0.048f;
                    break;

                case FaseTratoMercado.Elegir:
                    inclinacion = 5f;
                    cabezaYaw = 8f * pulso;
                    cabezaPitch = 4f;
                    cabezaRoll = 3f * pulso;
                    break;

                case FaseTratoMercado.PrepararOPesar:
                    if (def.EsRegateo)
                    {
                        float paso = Mathf.Sin(uFase * Mathf.PI * 2f);
                        inclinacion = 6f + 3f * pulso;
                        cabezaPitch = uFase > 0.55f ? Mathf.Sin((uFase - 0.55f) / 0.45f * Mathf.PI) * 11f : -2f;
                        cabezaRoll = paso * 6f;
                        caderaZ = 0.045f;
                    }
                    else if (def.EsReparto)
                    {
                        inclinacion = 6f + 2f * pulso;
                        cabezaPitch = Mathf.Sin(uFase * Mathf.PI) * 10f;
                    }
                    else
                    {
                        inclinacion = 5f;
                        cabezaPitch = 4f * pulso;
                    }
                    break;

                case FaseTratoMercado.PasarMercancia:
                    inclinacion = 13f + 2f * pulso;
                    giroPecho = -5f * pulso;
                    cabezaPitch = 4f;
                    caderaY = -0.038f - def.PesoMercancia * 0.30f * pulso;
                    caderaZ = 0.095f;
                    break;

                case FaseTratoMercado.DarACambio:
                    inclinacion = 12f;
                    giroPecho = 6f * pulso;
                    cabezaPitch = 4f + Mathf.Sin(Mathf.Clamp01((uFase - 0.30f) / 0.70f) * Mathf.PI) * 11f;
                    caderaY = -0.036f;
                    caderaZ = 0.092f;
                    break;

                case FaseTratoMercado.Despedida:
                    inclinacion = Mathf.Lerp(7f, 3f, suave);
                    cabezaPitch = Mathf.Sin(uFase * Mathf.PI) * 10f;
                    caderaY = Mathf.Lerp(-0.025f, -0.012f, suave);
                    caderaZ = Mathf.Lerp(0.048f, 0.012f, suave);
                    break;
            }

            return ConstruirPoseBase(caderaY, caderaZ, inclinacion, giroPecho, cabezaPitch, cabezaYaw, cabezaRoll);
        }

        static PoseArticulada ComposicionVendedor(in DefinicionTratoMercado def, int comp)
        {
            if (comp == 1)
                return ConstruirPoseBase(-0.040f, 0.095f, 13f, 5f, 5f, 0f, -2f);
            return ConstruirPoseBase(-0.038f, 0.092f, 12f, def.TipoPago == TipoPagoTrato.PromesaMano ? 6f : -5f, 7f, 0f, 2f);
        }

        static PoseArticulada ComposicionComprador(in DefinicionTratoMercado def, int comp)
        {
            if (comp == 1)
                return ConstruirPoseBase(-0.038f, 0.095f, 13f, -5f, 4f, 0f, 2f);
            return ConstruirPoseBase(-0.036f, 0.092f, 12f, 6f, 7f, 0f, -2f);
        }

        static PoseArticulada ConstruirPoseBase(
            float caderaY, float caderaZ,
            float inclinacion, float giroPecho,
            float cabezaPitch, float cabezaYaw, float cabezaRoll)
        {
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, caderaY, caderaZ),
                Cadera = new Vector3(inclinacion * 0.25f, -giroPecho * 0.25f, 0f),
                Columna = new Vector3(inclinacion * 0.40f, giroPecho * 0.45f, 0f),
                Pecho = new Vector3(inclinacion * 0.35f, giroPecho * 0.55f, 0f),
                Cuello = new Vector3(-inclinacion * 0.35f + cabezaPitch * 0.35f, cabezaYaw * 0.35f, cabezaRoll * 0.35f),
                Cabeza = new Vector3(-inclinacion * 0.40f + cabezaPitch * 0.65f, cabezaYaw * 0.65f, cabezaRoll * 0.65f),

                // Hombros relajados y pies bien plantados sin agacharse ni zancada forzada.
                HombroD = Vector3.zero,
                BrazoD = Vector3.zero,
                AntebrazoD = Vector3.zero,
                ManoD = Vector3.zero,

                HombroI = Vector3.zero,
                BrazoI = Vector3.zero,
                AntebrazoI = Vector3.zero,
                ManoI = Vector3.zero,

                MusloD = new Vector3(-7f, 6f, 4f),
                PiernaD = new Vector3(11f, 0f, 0f),
                PieD = new Vector3(-4f, 6f, 0f),
                MusloI = new Vector3(-5f, -6f, -4f),
                PiernaI = new Vector3(8f, 0f, 0f),
                PieI = new Vector3(-3f, -6f, 0f),
            };
        }
    }
}
