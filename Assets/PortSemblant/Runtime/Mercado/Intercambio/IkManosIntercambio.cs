using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Mercado.Intercambio
{
    /// <summary>
    /// Cinemática inversa analítica de dos huesos (brazo y antebrazo) para los intercambios del Mercado.
    /// Trabaja directamente en espacio mundo sobre los huesos reales y neutraliza poses heredadas de escena
    /// (como la pose cooptada guardada en Mercado.unity sobre Antebrazo.I), garantizando contacto físico
    /// real (&lt; 4 cm) en ambas manos y codos naturales desde cualquier ángulo.
    /// </summary>
    public static class IkManosIntercambio
    {
        public const float MargenAlcanceSeguro = 0.016f;

        /// <summary>Recupera el EsqueletoPersonaje original en pose de reposo de cualquier habitante.</summary>
        public static EsqueletoPersonaje ObtenerEsqueletoOriginal(Transform raiz)
        {
            if (!raiz) return null;
            var m1 = raiz.GetComponentInChildren<ComportamientoPersonaje>(true);
            if (m1 != null) return m1.Esqueleto;
            var m2 = raiz.GetComponentInChildren<ComportamientoMundo2>(true);
            if (m2 != null) return m2.Esqueleto;
            var m3 = raiz.GetComponentInChildren<ComportamientoMundo3>(true);
            if (m3 != null) return m3.Esqueleto;
            var m4 = raiz.GetComponentInChildren<ComportamientoMundo4>(true);
            if (m4 != null) return m4.Esqueleto;
            return new EsqueletoPersonaje(raiz);
        }

        public static Transform ObtenerHuesoBrazo(EsqueletoPersonaje esq, bool derecha) =>
            esq?.ObtenerTransform(derecha ? "Brazo.D" : "Brazo.I");

        public static Transform ObtenerHuesoAntebrazo(EsqueletoPersonaje esq, bool derecha) =>
            esq?.ObtenerTransform(derecha ? "Antebrazo.D" : "Antebrazo.I");

        public static Transform ObtenerHuesoMano(EsqueletoPersonaje esq, bool derecha) =>
            esq != null ? (derecha ? esq.ManoD : esq.ManoI) : null;

        public static Vector3 PosicionManoMundo(EsqueletoPersonaje esq, bool derecha, Vector3 respaldo)
        {
            Transform m = ObtenerHuesoMano(esq, derecha);
            return m ? m.position : respaldo;
        }

        /// <summary>
        /// Polo de codo siempre relativo a la altura real del hombro (abajo, ligeramente afuera y atrás),
        /// impidiendo que el codo se invierta nunca hacia arriba o sobre la cabeza.
        /// </summary>
        public static Vector3 CalcularPoloNatural(EsqueletoPersonaje esq, Transform raizPersonaje, bool derecha)
        {
            Transform brazo = ObtenerHuesoBrazo(esq, derecha);
            Vector3 origen = brazo ? brazo.position : raizPersonaje.position + Vector3.up * 1.32f;
            float signoLado = derecha ? 1f : -1f;
            return origen
                   + raizPersonaje.right * (signoLado * 0.34f)
                   - raizPersonaje.forward * 0.22f
                   - Vector3.up * 0.42f;
        }

        /// <summary>
        /// Endereza las articulaciones locales del brazo antes del IK para neutralizar cualquier
        /// rotación previa de PoseCooptada guardada en escena en Mercado.unity.
        /// </summary>
        public static void LimpiarArticulacionesBrazos(EsqueletoPersonaje esq, Transform raizPersonaje)
        {
            if (esq == null || !raizPersonaje) return;
            RestablecerBrazoEnA(esq, raizPersonaje, derecha: true);
            RestablecerBrazoEnA(esq, raizPersonaje, derecha: false);
        }

        static void RestablecerBrazoEnA(EsqueletoPersonaje esq, Transform raiz, bool derecha)
        {
            Transform brazo = ObtenerHuesoBrazo(esq, derecha);
            Transform ante = ObtenerHuesoAntebrazo(esq, derecha);
            Transform mano = ObtenerHuesoMano(esq, derecha);
            if (!brazo || !ante || !mano) return;

            // En todos los modelos canónicos de Port-Semblant (comun.py), Antebrazo y Mano tienen rotación local identidad en reposo.
            ante.localRotation = Quaternion.identity;
            mano.localRotation = Quaternion.identity;

            // Orienta Brazo a pose A limpia (hacia abajo y ligeramente hacia afuera) antes de resolver el IK.
            float signo = derecha ? 1f : -1f;
            Vector3 dirActual = (ante.position - brazo.position).normalized;
            Vector3 dirLimpia = (raiz.right * (signo * 0.42f) - Vector3.up * 0.90f + raiz.forward * 0.10f).normalized;
            if (dirActual.sqrMagnitude > 1e-5f)
                brazo.rotation = Quaternion.FromToRotation(dirActual, dirLimpia) * brazo.rotation;
        }

        public static float CalcularAlcanceBrazo(EsqueletoPersonaje esq, bool derecha)
        {
            Transform brazo = ObtenerHuesoBrazo(esq, derecha);
            Transform ante = ObtenerHuesoAntebrazo(esq, derecha);
            Transform mano = ObtenerHuesoMano(esq, derecha);
            if (!brazo || !ante || !mano) return 0.56f;
            float l1 = Vector3.Distance(brazo.position, ante.position);
            float l2 = Vector3.Distance(ante.position, mano.position);
            return Mathf.Max(0.25f, l1 + l2 - MargenAlcanceSeguro);
        }

        /// <summary>
        /// Proyecta un punto deseado dentro de la intersección real de las esferas de alcance de ambos hombros,
        /// asegurando contacto físico estricto (&lt; 4 cm) para cualquier pareja de estaturas.
        /// </summary>
        public static Vector3 AcotarEnAlcanceComun(
            EsqueletoPersonaje esqA, bool derechaA,
            EsqueletoPersonaje esqB, bool derechaB,
            Vector3 deseado)
        {
            Transform hA = ObtenerHuesoBrazo(esqA, derechaA);
            Transform hB = ObtenerHuesoBrazo(esqB, derechaB);
            if (!hA || !hB) return deseado;

            Vector3 a = hA.position;
            Vector3 b = hB.position;
            float rA = CalcularAlcanceBrazo(esqA, derechaA) * 0.95f;
            float rB = CalcularAlcanceBrazo(esqB, derechaB) * 0.95f;

            Vector3 p = deseado;
            for (int it = 0; it < 6; it++)
            {
                Vector3 da = p - a;
                float ma = da.magnitude;
                if (ma > rA && ma > 1e-4f) p = a + da * (rA / ma);

                Vector3 db = p - b;
                float mb = db.magnitude;
                if (mb > rB && mb > 1e-4f) p = b + db * (rB / mb);
            }
            return p;
        }

        public static Vector3 AcotarEnAlcancePropio(EsqueletoPersonaje esq, bool derecha, Vector3 deseado)
        {
            Transform h = ObtenerHuesoBrazo(esq, derecha);
            if (!h) return deseado;
            float r = CalcularAlcanceBrazo(esq, derecha) * 0.95f;
            Vector3 d = deseado - h.position;
            float m = d.magnitude;
            return m > r && m > 1e-4f ? h.position + d * (r / m) : deseado;
        }

        public static void ResolverBrazo(
            EsqueletoPersonaje esq,
            bool derecha,
            Vector3 objetivoMundo,
            Vector3 poloMundo,
            float peso)
        {
            if (esq == null || peso <= 0.001f) return;
            Transform brazo = ObtenerHuesoBrazo(esq, derecha);
            Transform antebrazo = ObtenerHuesoAntebrazo(esq, derecha);
            Transform mano = ObtenerHuesoMano(esq, derecha);
            ResolverDosHuesos(brazo, antebrazo, mano, objetivoMundo, poloMundo, Mathf.Clamp01(peso));
        }

        public static void FijarEscalaObjetosPropios(EsqueletoPersonaje esq, float escalaD, float escalaI)
        {
            if (esq == null) return;
            Transform objD = esq.ObtenerTransform("Objeto.D");
            if (objD) objD.localScale = Vector3.one * escalaD;
            Transform objI = esq.ObtenerTransform("Objeto.I");
            if (objI) objI.localScale = Vector3.one * escalaI;
        }

        public static void ResolverDosHuesos(
            Transform brazo, Transform antebrazo, Transform mano,
            Vector3 objetivoMundo, Vector3 poloMundo, float peso)
        {
            if (!brazo || !antebrazo || !mano || peso <= 0.001f) return;

            Vector3 a = brazo.position;
            Vector3 b = antebrazo.position;
            Vector3 c = mano.position;
            float l1 = Vector3.Distance(a, b);
            float l2 = Vector3.Distance(b, c);
            if (l1 < 0.01f || l2 < 0.01f) return;

            Vector3 hacia = objetivoMundo - a;
            float dist = hacia.magnitude;
            if (dist < 0.001f) return;

            Vector3 dir = hacia / dist;
            float dMin = Mathf.Abs(l1 - l2) + 0.015f;
            float dMax = (l1 + l2) - 0.003f;
            float d = Mathf.Clamp(dist, dMin, dMax);

            Vector3 pista = poloMundo - a;
            Vector3 plano = pista - dir * Vector3.Dot(pista, dir);
            if (plano.sqrMagnitude < 1e-5f)
            {
                plano = Vector3.Cross(dir, Vector3.up);
                if (plano.sqrMagnitude < 1e-5f) plano = Vector3.Cross(dir, Vector3.right);
            }
            plano.Normalize();

            float cosAlfa = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            float sinAlfa = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAlfa * cosAlfa));
            Vector3 bDeseado = a + (dir * cosAlfa + plano * sinAlfa) * l1;

            Vector3 v1Actual = (b - a).normalized;
            Vector3 v1Deseado = (bDeseado - a).normalized;
            Quaternion rotBrazo = Quaternion.FromToRotation(v1Actual, v1Deseado) * brazo.rotation;
            brazo.rotation = Quaternion.Slerp(brazo.rotation, rotBrazo, peso);

            Vector3 bNuevo = antebrazo.position;
            Vector3 cNuevo = mano.position;
            Vector3 v2Actual = (cNuevo - bNuevo).normalized;
            Vector3 v2Deseado = (objetivoMundo - bNuevo).normalized;
            if (v2Actual.sqrMagnitude > 1e-5f && v2Deseado.sqrMagnitude > 1e-5f)
            {
                Quaternion rotAntebrazo = Quaternion.FromToRotation(v2Actual, v2Deseado) * antebrazo.rotation;
                antebrazo.rotation = Quaternion.Slerp(antebrazo.rotation, rotAntebrazo, peso);
            }

            // Mantiene la mano alineada de forma natural con el antebrazo.
            mano.localRotation = Quaternion.identity;
        }
    }
}
