using System;
using UnityEngine;

namespace PortSemblant.Comun
{
    /// <summary>
    /// Coloca avisos de acción y globos de papel dentro del lienzo de referencia (1600 x 900)
    /// evitando solapar tanto la tarjeta de objetivo (arriba a la izquierda, incluso en letra Muy grande)
    /// como el círculo abierto de la cabeza de la figura.
    /// </summary>
    public static class PosicionadorDeAvisoEnPantalla
    {
        public const float MargenBordePorDefecto = 24f;
        public const float RadioCabezaPorDefecto = 76f;
        public const float MargenTarjetaPorDefecto = 16f;

        /// <summary>Calcula el rectángulo ocupado por la tarjeta de objetivo en coordenadas del lienzo.</summary>
        public static Rect RectanguloTarjetaObjetivo(
            RectTransform rectTarjetaObjetivo,
            Rect rectLienzo,
            float margen = MargenTarjetaPorDefecto)
        {
            if (!rectTarjetaObjetivo || !rectTarjetaObjetivo.gameObject.activeInHierarchy)
                return Rect.zero;

            float ancho = rectTarjetaObjetivo.rect.width;
            float alto = rectTarjetaObjetivo.rect.height;
            if (ancho <= 1f || alto <= 1f) return Rect.zero;

            // La tarjeta está anclada arriba a la izquierda (anchor 0,1; pivot 0,1; pos 24, -22).
            float izq = Mathf.Max(0f, rectTarjetaObjetivo.anchoredPosition.x - margen);
            float arriba = Mathf.Min(rectLienzo.height, rectLienzo.height + rectTarjetaObjetivo.anchoredPosition.y + margen);
            float abajo = Mathf.Max(0f, rectLienzo.height + rectTarjetaObjetivo.anchoredPosition.y - alto - margen);
            float der = Mathf.Min(rectLienzo.width, rectTarjetaObjetivo.anchoredPosition.x + ancho + margen);
            return Rect.MinMaxRect(izq, abajo, der, arriba);
        }

        /// <summary>Calcula el rectángulo de resguardo alrededor del círculo abierto de la cabeza de la figura.</summary>
        public static Rect RectanguloCabezaFigura(Vector2 centroCabezaLienzo, float radio = RadioCabezaPorDefecto)
        {
            float r = Mathf.Max(12f, radio);
            return new Rect(centroCabezaLienzo.x - r, centroCabezaLienzo.y - r, r * 2f, r * 2f);
        }

        /// <summary>Proyecta la cabeza de la figura al lienzo si queda delante de la cámara.</summary>
        public static bool TryObtenerRectanguloCabeza(
            Transform transformFigura,
            Camera camara,
            Rect rectLienzo,
            out Rect rectCabeza,
            float radio = RadioCabezaPorDefecto)
        {
            rectCabeza = Rect.zero;
            if (!transformFigura || !camara) return false;
            Vector3 vp = camara.WorldToViewportPoint(transformFigura.position + Vector3.up * 1.78f);
            if (vp.z <= 0.05f) return false;
            Vector2 centro = new(vp.x * rectLienzo.width, vp.y * rectLienzo.height);
            rectCabeza = RectanguloCabezaFigura(centro, radio);
            return true;
        }

        /// <summary>Comprueba si un elemento centrado en <paramref name="centro"/> con tamaño <paramref name="tamano"/> toca un rectángulo prohibido.</summary>
        public static bool SeSolapaCon(Vector2 centro, Vector2 tamano, Rect prohibido)
        {
            if (prohibido.width <= 0.01f || prohibido.height <= 0.01f) return false;
            var actual = new Rect(centro.x - tamano.x * 0.5f, centro.y - tamano.y * 0.5f, tamano.x, tamano.y);
            return actual.xMin < prohibido.xMax &&
                   actual.xMax > prohibido.xMin &&
                   actual.yMin < prohibido.yMax &&
                   actual.yMax > prohibido.yMin;
        }

        /// <summary>
        /// Devuelve una posición válida dentro de <paramref name="rectLienzo"/> lo más cercana posible a
        /// <paramref name="deseada"/> que no solape ni <paramref name="rectTarjeta"/> ni <paramref name="rectCabeza"/>.
        /// </summary>
        public static Vector2 Resolver(
            Vector2 deseada,
            Vector2 tamano,
            Rect rectLienzo,
            Rect rectTarjeta,
            Rect rectCabeza,
            float margenBorde = MargenBordePorDefecto)
        {
            Vector2 baseClamped = Acotar(deseada, tamano, rectLienzo, margenBorde);
            bool tieneTarjeta = rectTarjeta.width > 0.01f && rectTarjeta.height > 0.01f;
            bool tieneCabeza = rectCabeza.width > 0.01f && rectCabeza.height > 0.01f;

            if ((!tieneTarjeta || !SeSolapaCon(baseClamped, tamano, rectTarjeta)) &&
                (!tieneCabeza || !SeSolapaCon(baseClamped, tamano, rectCabeza)))
            {
                return baseClamped;
            }

            float mitadW = tamano.x * 0.5f;
            float mitadH = tamano.y * 0.5f;
            const float separacion = 12f;

            Span<Vector2> candidatas = stackalloc Vector2[10];
            int n = 0;

            if (tieneCabeza)
            {
                candidatas[n++] = new Vector2(baseClamped.x, rectCabeza.yMax + mitadH + separacion);
                candidatas[n++] = new Vector2(rectCabeza.xMax + mitadW + separacion, baseClamped.y);
                candidatas[n++] = new Vector2(rectCabeza.xMin - mitadW - separacion, baseClamped.y);
                candidatas[n++] = new Vector2(baseClamped.x, rectCabeza.yMin - mitadH - separacion);
            }

            if (tieneTarjeta)
            {
                candidatas[n++] = new Vector2(baseClamped.x, rectTarjeta.yMin - mitadH - separacion);
                candidatas[n++] = new Vector2(rectTarjeta.xMax + mitadW + separacion, baseClamped.y);
                candidatas[n++] = new Vector2(rectTarjeta.xMax + mitadW + separacion, rectTarjeta.yMin - mitadH - separacion);
            }

            if (tieneCabeza && tieneTarjeta)
            {
                candidatas[n++] = new Vector2(rectCabeza.xMax + mitadW + separacion, rectCabeza.yMax + mitadH + separacion);
                candidatas[n++] = new Vector2(rectTarjeta.xMax + mitadW + separacion, rectCabeza.yMax + mitadH + separacion);
                candidatas[n++] = new Vector2(rectCabeza.xMax + mitadW + separacion, rectTarjeta.yMin - mitadH - separacion);
            }

            bool encontroLimpia = false;
            Vector2 mejorLimpia = baseClamped;
            float mejorDistSqr = float.PositiveInfinity;

            for (int i = 0; i < n; i++)
            {
                Vector2 c = Acotar(candidatas[i], tamano, rectLienzo, margenBorde);
                if (tieneTarjeta && SeSolapaCon(c, tamano, rectTarjeta)) continue;
                if (tieneCabeza && SeSolapaCon(c, tamano, rectCabeza)) continue;

                float d2 = (c - baseClamped).sqrMagnitude;
                if (!encontroLimpia || d2 < mejorDistSqr)
                {
                    encontroLimpia = true;
                    mejorLimpia = c;
                    mejorDistSqr = d2;
                }
            }

            if (encontroLimpia) return mejorLimpia;

            // Respaldo extremo: elige el punto acotado de la esquina inferior derecha o derecha libre.
            Span<Vector2> esquinas = stackalloc Vector2[3];
            esquinas[0] = Acotar(new Vector2(rectLienzo.width - mitadW - margenBorde, rectLienzo.height * 0.5f), tamano, rectLienzo, margenBorde);
            esquinas[1] = Acotar(new Vector2(rectLienzo.width - mitadW - margenBorde, mitadH + margenBorde), tamano, rectLienzo, margenBorde);
            esquinas[2] = Acotar(new Vector2(rectLienzo.width * 0.5f, mitadH + margenBorde), tamano, rectLienzo, margenBorde);
            for (int i = 0; i < esquinas.Length; i++)
            {
                if ((!tieneTarjeta || !SeSolapaCon(esquinas[i], tamano, rectTarjeta)) &&
                    (!tieneCabeza || !SeSolapaCon(esquinas[i], tamano, rectCabeza)))
                    return esquinas[i];
            }

            return baseClamped;
        }

        static Vector2 Acotar(Vector2 pos, Vector2 tamano, Rect rectLienzo, float margen)
        {
            float mitadW = tamano.x * 0.5f + margen;
            float mitadH = tamano.y * 0.5f + margen;
            float x = Mathf.Clamp(pos.x, mitadW, Mathf.Max(mitadW, rectLienzo.width - mitadW));
            float y = Mathf.Clamp(pos.y, mitadH, Mathf.Max(mitadH, rectLienzo.height - mitadH));
            return new Vector2(x, y);
        }
    }
}
