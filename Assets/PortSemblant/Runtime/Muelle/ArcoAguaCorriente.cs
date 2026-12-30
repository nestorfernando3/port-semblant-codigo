using UnityEngine;

namespace PortSemblant.Muelle
{
    public readonly struct MedidaArcoAgua
    {
        public readonly float AnguloBarridoGrados;
        public readonly float BrechaAperturaGrados;
        public readonly float DistanciaExtremos;
        public readonly float LongitudTotal;
        public readonly float RadioMedio;
        public readonly float FlechaCurvatura;
        public readonly int CantidadPuntosAgua;

        public bool EsArcoAbiertoYCurvo =>
            CantidadPuntosAgua >= 8
            && FlechaCurvatura >= 0.65f
            && RadioMedio >= 0.8f
            && RadioMedio <= 12f
            && AnguloBarridoGrados >= 150f
            && BrechaAperturaGrados >= 55f
            && DistanciaExtremos >= 1.1f;

        public MedidaArcoAgua(
            float barrido, float brecha, float distExtremos, float longitud, float radioMedio, float flecha, int nAgua)
        {
            AnguloBarridoGrados = barrido;
            BrechaAperturaGrados = brecha;
            DistanciaExtremos = distExtremos;
            LongitudTotal = longitud;
            RadioMedio = radioMedio;
            FlechaCurvatura = flecha;
            CantidadPuntosAgua = nAgua;
        }
    }

    /// <summary>
    /// Calcula la caida del hilo atado al bolardo hacia el mar y el arco sutil abierto que la corriente
    /// dibuja en el extremo libre sobre el agua (nunca cerrado, ni rigido ni gigantesco).
    /// Tambien mide directamente la geometria real de los vertices del arco para pruebas.
    /// </summary>
    public static class ArcoAguaCorriente
    {
        public const int TotalSegmentos = 56;
        public const int IndiceInicioAgua = 14;
        public const float BarridoMaximoGrados = 245f;

        /// <summary>
        /// Rellena <paramref name="destino"/> con la trayectoria completa:
        /// tramo 0..IndiceInicioAgua cayendo del bolardo al agua, y el resto curvado suavemente
        /// por la corriente sobre la superficie del mar formando un arco abierto que nunca se cierra.
        /// </summary>
        public static void EvaluarTrayectoria(
            Vector3 origenBolardo,
            Vector3 destinoAgua,
            float alturaAgua,
            float tiempo,
            bool reducirMovimiento,
            Vector3[] destino)
        {
            int n = destino.Length;
            float yAgua = alturaAgua + 0.045f;

            // Direccion horizontal desde el bolardo hacia el punto sobre el agua.
            Vector3 horizontal = destinoAgua - origenBolardo;
            horizontal.y = 0f;
            float distAgua = Mathf.Max(2.8f, horizontal.magnitude);
            Vector3 dir = horizontal.sqrMagnitude > 0.001f ? horizontal.normalized : Vector3.left;
            Vector3 perp = new(-dir.z, 0f, dir.x); // lado hacia el que empuja la corriente costera

            // Punto donde el hilo toca la lamina de agua a ~1,75 m del bolardo, ya despejado de los tablones.
            Vector3 entradaAgua = new(
                origenBolardo.x + dir.x * Mathf.Min(1.75f, distAgua * 0.28f),
                yAgua,
                origenBolardo.z + dir.z * Mathf.Min(1.75f, distAgua * 0.28f));

            // Tramo 1: sale limpio por encima del borde del tablon y cae en curva suave hasta posarse tangente en el agua.
            for (int i = 0; i <= IndiceInicioAgua; i++)
            {
                float u = (float)i / IndiceInicioAgua;
                Vector3 p = Vector3.Lerp(origenBolardo, entradaAgua, u);
                // Mantiene altura sobre el labio del muelle al despegar (u < 0,25) y luego cae tangente al agua.
                float caida = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 1.0f, u));
                p.y = Mathf.Lerp(origenBolardo.y, yAgua, caida);
                destino[i] = p;
            }

            // Tramo 2: la corriente curva el extremo libre sobre el agua en un arco abierto organico (~210 grados)
            // con continuidad exacta de tangente en la entrada al agua (sin codo ni quiebre brusco).
            // El radio es contenido (~2,0 m) para que el arco completo y su punta libre quepan dentro del cuadro desde el muelle.
            float radio = Mathf.Clamp(distAgua * 0.30f, 1.88f, 2.15f);
            float barridoRad = Mathf.Deg2Rad * Mathf.Min(210f, BarridoMaximoGrados);

            // Centro en entradaAgua + perp * radio: vInicio = -perp * radio, cuya tangente al crecer el angulo es +dir exacto.
            Vector3 centroArco = entradaAgua + perp * radio;
            Vector3 vInicio = entradaAgua - centroArco;
            vInicio.y = 0f;
            float angInicio = Mathf.Atan2(vInicio.z, vInicio.x);
            float radioBase = vInicio.magnitude;

            float escalaOnda = reducirMovimiento ? 0f : 1f;
            int nAgua = n - 1 - IndiceInicioAgua;

            for (int k = 1; k <= nAgua; k++)
            {
                float s = (float)k / nAgua; // 0 en entrada al agua, 1 en la punta libre
                float ang = angInicio + s * barridoRad;

                // Irregularidad suave de corriente (no un compas rigido) que nace en 0 en s=0 para preservar la tangente.
                float su = s * s * (3f - 2f * s);
                float rOrganico = radioBase * (1f + 0.095f * su + 0.045f * Mathf.Sin(s * Mathf.PI) * s);
                float deriva = (Mathf.Sin(tiempo * 0.90f - s * 3.6f) * 0.11f
                              + Mathf.Cos(tiempo * 0.58f + s * 2.2f) * 0.06f) * su * escalaOnda;
                float r = rOrganico + deriva;

                Vector3 p = new(
                    centroArco.x + Mathf.Cos(ang) * r,
                    yAgua + Mathf.Sin(tiempo * 1.30f - s * 5.0f) * 0.022f * su * escalaOnda,
                    centroArco.z + Mathf.Sin(ang) * r);
                destino[IndiceInicioAgua + k] = p;
            }
        }

        /// <summary>Mide directamente la curvatura y apertura real del arco sobre los vertices dibujados.</summary>
        public static MedidaArcoAgua MedirArcoEnAgua(Vector3[] puntos, int inicioAgua = IndiceInicioAgua)
        {
            if (puntos == null || puntos.Length <= inicioAgua + 3)
                return new MedidaArcoAgua(0f, 360f, 0f, 0f, 0f, 0f, 0);

            int nAgua = puntos.Length - inicioAgua;
            Vector2 p0 = new(puntos[inicioAgua].x, puntos[inicioAgua].z);
            Vector2 pm = new(puntos[inicioAgua + nAgua / 2].x, puntos[inicioAgua + nAgua / 2].z);
            Vector2 p1 = new(puntos[puntos.Length - 1].x, puntos[puntos.Length - 1].z);

            // Mide la flecha (desviacion perpendicular maxima respecto a la cuerda p0..p1) para distinguir curva real de recta.
            Vector2 cuerda = p1 - p0;
            float largoCuerda = cuerda.magnitude;
            float flechaMax = 0f;
            for (int i = inicioAgua + 1; i < puntos.Length - 1; i++)
            {
                Vector2 pi = new(puntos[i].x, puntos[i].z);
                float dPerp = largoCuerda > 0.001f
                    ? Mathf.Abs((pi.x - p0.x) * cuerda.y - (pi.y - p0.y) * cuerda.x) / largoCuerda
                    : Vector2.Distance(pi, p0);
                if (dPerp > flechaMax) flechaMax = dPerp;
            }

            Vector2 centro;
            if (!IntentarCircuncentro(p0, pm, p1, out centro))
            {
                float longRecta = 0f;
                for (int i = inicioAgua + 1; i < puntos.Length; i++)
                    longRecta += Vector3.Distance(puntos[i - 1], puntos[i]);
                return new MedidaArcoAgua(0f, 360f, largoCuerda, longRecta, 0f, flechaMax, nAgua);
            }

            float barridoRad = 0f;
            float sumaRadio = 0f;
            float longitud = 0f;
            Vector2 prev = p0 - centro;
            sumaRadio += prev.magnitude;

            for (int i = inicioAgua + 1; i < puntos.Length; i++)
            {
                Vector2 actual = new Vector2(puntos[i].x, puntos[i].z) - centro;
                sumaRadio += actual.magnitude;
                longitud += Vector3.Distance(puntos[i - 1], puntos[i]);

                float det = prev.x * actual.y - prev.y * actual.x;
                float dot = prev.x * actual.x + prev.y * actual.y;
                barridoRad += Mathf.Atan2(det, dot);
                prev = actual;
            }

            float barridoGrados = Mathf.Abs(barridoRad) * Mathf.Rad2Deg;
            float brechaGrados = Mathf.Max(0f, 360f - barridoGrados);
            float distExtremos = Vector2.Distance(p0, p1);
            float radioMedio = sumaRadio / nAgua;

            return new MedidaArcoAgua(barridoGrados, brechaGrados, distExtremos, longitud, radioMedio, flechaMax, nAgua);
        }

        static bool IntentarCircuncentro(Vector2 a, Vector2 b, Vector2 c, out Vector2 centro)
        {
            float d = 2f * (a.x * (b.y - c.y) + b.x * (c.y - a.y) + c.x * (a.y - b.y));
            if (Mathf.Abs(d) < 0.001f)
            {
                centro = Vector2.zero;
                return false;
            }
            float a2 = a.sqrMagnitude;
            float b2 = b.sqrMagnitude;
            float c2 = c.sqrMagnitude;
            float ux = (a2 * (b.y - c.y) + b2 * (c.y - a.y) + c2 * (a.y - b.y)) / d;
            float uy = (a2 * (c.x - b.x) + b2 * (a.x - c.x) + c2 * (b.x - a.x)) / d;
            centro = new Vector2(ux, uy);
            return true;
        }
    }
}
