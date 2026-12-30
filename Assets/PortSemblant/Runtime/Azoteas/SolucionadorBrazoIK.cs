using UnityEngine;

namespace PortSemblant.Azoteas
{
    /// <summary>
    /// Solucionador analítico de cinemática inversa de dos huesos (brazo -> antebrazo -> mano)
    /// para garantizar contacto real de las manos con objetos y personas por debajo de 4 cm.
    /// </summary>
    public static class SolucionadorBrazoIK
    {
        /// <summary>
        /// Orienta <paramref name="brazo"/> y <paramref name="antebrazo"/> para llevar <paramref name="mano"/>
        /// exactamente a <paramref name="objetivoMundo"/> doblando el codo hacia <paramref name="poloCodoMundo"/>.
        /// </summary>
        public static void Resolver(
            Transform brazo,
            Transform antebrazo,
            Transform mano,
            Vector3 objetivoMundo,
            Vector3 poloCodoMundo,
            float peso = 1f)
        {
            if (!brazo || !antebrazo || !mano || peso <= 0.001f) return;
            peso = Mathf.Clamp01(peso);

            Vector3 pHombro = brazo.position;
            Vector3 pCodoActual = antebrazo.position;
            Vector3 pManoActual = mano.position;

            float l1 = Vector3.Distance(pHombro, pCodoActual);
            float l2 = Vector3.Distance(pCodoActual, pManoActual);
            if (l1 < 0.02f || l2 < 0.02f) return;

            Vector3 haciaObj = objetivoMundo - pHombro;
            float distRaw = haciaObj.magnitude;
            if (distRaw < 0.001f) return;

            float minDist = Mathf.Abs(l1 - l2) + 0.015f;
            float maxDist = (l1 + l2) - 0.004f;
            float dist = Mathf.Clamp(distRaw, minDist, maxDist);
            Vector3 dirObj = haciaObj / distRaw;

            // Plano del brazo definido por el eje hombro->objetivo y la referencia del codo.
            Vector3 haciaPolo = poloCodoMundo - pHombro;
            Vector3 perpPolo = haciaPolo - dirObj * Vector3.Dot(haciaPolo, dirObj);
            if (perpPolo.sqrMagnitude < 1e-5f)
            {
                perpPolo = Vector3.Cross(dirObj, Vector3.up);
                if (perpPolo.sqrMagnitude < 1e-5f)
                    perpPolo = Vector3.Cross(dirObj, Vector3.right);
            }
            perpPolo.Normalize();

            // Ley de cosenos para la posición exacta del codo.
            float cosAng = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinAng = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAng * cosAng));
            Vector3 pCodoDeseado = pHombro + dirObj * (l1 * cosAng) + perpPolo * (l1 * sinAng);
            Vector3 pManoDeseado = pHombro + dirObj * dist;

            // 1. Gira el brazo hacia el codo deseado.
            Vector3 v1Actual = (antebrazo.position - brazo.position).normalized;
            Vector3 v1Deseado = (pCodoDeseado - brazo.position).normalized;
            if (v1Actual.sqrMagnitude > 0.5f && v1Deseado.sqrMagnitude > 0.5f)
            {
                Quaternion rotBrazo = Quaternion.FromToRotation(v1Actual, v1Deseado) * brazo.rotation;
                brazo.rotation = peso >= 0.999f ? rotBrazo : Quaternion.Slerp(brazo.rotation, rotBrazo, peso);
            }

            // 2. Gira el antebrazo para llevar la mano al objetivo real.
            Vector3 v2Actual = (mano.position - antebrazo.position).normalized;
            Vector3 v2Deseado = (pManoDeseado - antebrazo.position).normalized;
            if (v2Actual.sqrMagnitude > 0.5f && v2Deseado.sqrMagnitude > 0.5f)
            {
                Quaternion rotAntebrazo = Quaternion.FromToRotation(v2Actual, v2Deseado) * antebrazo.rotation;
                antebrazo.rotation = peso >= 0.999f ? rotAntebrazo : Quaternion.Slerp(antebrazo.rotation, rotAntebrazo, peso);
            }
        }
    }
}
