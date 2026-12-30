using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Generador compartido de ilustraciones a línea de tinta sobre papel (canal R = tinta, canal G = aguada).
    /// Lo usan tanto <see cref="SelectorDeFormasEnLetrero"/> como los dibujos sueltos y papeles de los compradores
    /// del Mercado, conservando el trazado original sin cambios en los iconos existentes.
    /// </summary>
    public static class DibujanteDeIconosDeTinta
    {
        public static Texture2D Dibujar(string icono)
        {
            const int W = 256, H = 192;
            var lienzo = new LienzoTinta(W, H);

            switch (icono)
            {
                case "gaviota":
                    // Gaviota grande de alas gruesas y dos olas firmes al pie (legible a 64 px).
                    lienzo.Onda(0.10f, 0.90f, 0.22f, 0.045f, 2.0f, 5.2f, aguada: true);
                    lienzo.Onda(0.16f, 0.84f, 0.12f, 0.035f, 2.0f, 4.4f, aguada: true);
                    lienzo.Curva(new(0.08f, 0.66f), new(0.30f, 0.92f), new(0.50f, 0.54f), 6.8f);
                    lienzo.Curva(new(0.50f, 0.54f), new(0.70f, 0.92f), new(0.92f, 0.66f), 6.8f);
                    lienzo.Curva(new(0.36f, 0.49f), new(0.50f, 0.43f), new(0.64f, 0.51f), 5.2f);
                    lienzo.Linea(new(0.60f, 0.51f), new(0.74f, 0.48f), 4.6f); // pico
                    lienzo.Punto(new(0.55f, 0.53f), 5.2f);
                    break;

                case "ola-cesta":
                    // Cesta tejida con borde curvo, dos colas de pescado asomando y una ola debajo.
                    lienzo.Onda(0.12f, 0.88f, 0.16f, 0.03f, 2.4f, 3.0f, aguada: true);
                    // Cuerpo curvo de la cesta.
                    lienzo.Curva(new(0.22f, 0.58f), new(0.26f, 0.25f), new(0.50f, 0.25f), 4.2f);
                    lienzo.Curva(new(0.78f, 0.58f), new(0.74f, 0.25f), new(0.50f, 0.25f), 4.2f);
                    lienzo.Curva(new(0.20f, 0.58f), new(0.50f, 0.64f), new(0.80f, 0.58f), 4.5f);
                    lienzo.Curva(new(0.20f, 0.58f), new(0.50f, 0.52f), new(0.80f, 0.58f), 3.4f);
                    // Entramado de mimbre en líneas cruzadas.
                    for (int k = 0; k < 4; k++)
                    {
                        float x = 0.30f + k * 0.13f;
                        lienzo.Linea(new(x, 0.54f), new(x + 0.05f, 0.28f), 2.2f);
                        lienzo.Linea(new(x + 0.07f, 0.54f), new(x - 0.03f, 0.28f), 2.2f);
                    }
                    lienzo.Curva(new(0.26f, 0.42f), new(0.50f, 0.37f), new(0.74f, 0.42f), 2.4f);
                    // Dos peces asomando de la cesta.
                    lienzo.PezContorno(new(0.40f, 0.72f), 0.14f, 0.06f, 32f);
                    lienzo.PezContorno(new(0.61f, 0.73f), 0.14f, 0.06f, -26f);
                    break;

                case "pescado-tendido":
                    // Cuerda horizontal gruesa arriba y tres pescados colgados verticalmente (silueta de columnas).
                    lienzo.Linea(new(0.08f, 0.86f), new(0.92f, 0.84f), 6.8f);
                    lienzo.Linea(new(0.10f, 0.92f), new(0.10f, 0.78f), 5.2f);
                    lienzo.Linea(new(0.90f, 0.90f), new(0.90f, 0.76f), 5.2f);
                    for (int k = 0; k < 3; k++)
                    {
                        float cx = 0.24f + k * 0.26f;
                        float largo = k == 1 ? 0.25f : 0.22f;
                        lienzo.Linea(new(cx, 0.85f), new(cx, 0.68f), 4.4f);
                        lienzo.PezContorno(new(cx, 0.42f), largo, 0.082f, 90f, grosor: 5.4f);
                    }
                    break;

                case "espina":
                    // Espina de pescado reconocible: cabeza, columna, cinco costillas y cola abierta.
                    lienzo.Curva(new(0.18f, 0.50f), new(0.50f, 0.56f), new(0.78f, 0.50f), 4.4f);
                    // Cabeza triangular redondeada.
                    lienzo.Curva(new(0.14f, 0.50f), new(0.22f, 0.68f), new(0.30f, 0.52f), 4.0f);
                    lienzo.Curva(new(0.14f, 0.50f), new(0.22f, 0.32f), new(0.30f, 0.48f), 4.0f);
                    lienzo.Punto(new(0.22f, 0.54f), 3.5f);
                    // Costillas arqueadas.
                    for (int k = 0; k < 5; k++)
                    {
                        float x = 0.36f + k * 0.085f;
                        float h = 0.20f - Mathf.Abs(k - 1.8f) * 0.032f;
                        lienzo.Curva(new(x, 0.52f + h), new(x + 0.03f, 0.52f), new(x, 0.52f - h), 3.2f);
                    }
                    // Cola ahorquillada.
                    lienzo.Linea(new(0.76f, 0.50f), new(0.88f, 0.67f), 3.8f);
                    lienzo.Linea(new(0.76f, 0.50f), new(0.88f, 0.33f), 3.8f);
                    lienzo.Curva(new(0.88f, 0.67f), new(0.82f, 0.50f), new(0.88f, 0.33f), 3.0f);
                    break;

                case "pez":
                    // Un pez genérico grande y horizontal, sin nada más alrededor (verdadero en varios puestos, útil en ninguno).
                    lienzo.PezContorno(new(0.46f, 0.50f), 0.34f, 0.155f, 0f, grosor: 6.4f);
                    break;

                case "pez-salto":
                    // Salto marcado en arco diagonal alto + estela de salto + dos olas gruesas con salpicadura.
                    lienzo.Onda(0.08f, 0.92f, 0.22f, 0.055f, 2.2f, 6.0f);
                    lienzo.Onda(0.14f, 0.88f, 0.11f, 0.040f, 2.0f, 4.8f, aguada: true);
                    // Arco de salto en puntos gruesos que nace del agua a la izquierda y sube hacia el pez.
                    lienzo.Punto(new(0.18f, 0.34f), 6.2f);
                    lienzo.Punto(new(0.24f, 0.50f), 6.0f);
                    lienzo.Punto(new(0.32f, 0.64f), 5.8f);
                    // Gotas de salpicadura en la caída.
                    lienzo.Linea(new(0.72f, 0.30f), new(0.80f, 0.44f), 4.6f);
                    lienzo.Linea(new(0.78f, 0.26f), new(0.88f, 0.36f), 4.4f);
                    lienzo.PezContorno(new(0.58f, 0.70f), 0.26f, 0.105f, -38f, grosor: 5.8f);
                    break;

                case "cola":
                    // Cola de pez saliendo de ondas concéntricas en el agua.
                    lienzo.Onda(0.12f, 0.88f, 0.28f, 0.035f, 2.2f, 3.2f, aguada: true);
                    lienzo.Curva(new(0.44f, 0.30f), new(0.46f, 0.56f), new(0.24f, 0.78f), 4.4f);
                    lienzo.Curva(new(0.56f, 0.30f), new(0.54f, 0.56f), new(0.76f, 0.78f), 4.4f);
                    lienzo.Curva(new(0.24f, 0.78f), new(0.50f, 0.60f), new(0.76f, 0.78f), 3.8f);
                    break;

                case "pescado-en-agua":
                    // Tina / balde grande y hondo lleno de agua con asas, ondas gruesas y burbujas: se lee «agua y recipiente» a 64 px.
                    // Cuerpo del recipiente (trapecio ancho y rotundo).
                    lienzo.Linea(new(0.12f, 0.58f), new(0.20f, 0.14f), 6.8f);
                    lienzo.Linea(new(0.88f, 0.58f), new(0.80f, 0.14f), 6.8f);
                    lienzo.Linea(new(0.20f, 0.14f), new(0.80f, 0.14f), 6.8f);
                    lienzo.Linea(new(0.10f, 0.58f), new(0.90f, 0.58f), 6.4f);
                    // Dos asas laterales del balde.
                    lienzo.Curva(new(0.12f, 0.54f), new(0.03f, 0.44f), new(0.15f, 0.36f), 5.0f);
                    lienzo.Curva(new(0.88f, 0.54f), new(0.97f, 0.44f), new(0.85f, 0.36f), 5.0f);
                    // Agua espesa dentro del balde (dos bandas de ondas + aguada).
                    lienzo.Onda(0.18f, 0.82f, 0.46f, 0.042f, 2.5f, 5.4f);
                    lienzo.Onda(0.21f, 0.79f, 0.30f, 0.038f, 2.5f, 5.0f, aguada: true);
                    // Pez pequeño asomando del agua + tres burbujas arriba.
                    lienzo.PezContorno(new(0.46f, 0.74f), 0.19f, 0.082f, 6f, grosor: 5.0f);
                    lienzo.Punto(new(0.74f, 0.76f), 6.2f);
                    lienzo.Punto(new(0.80f, 0.86f), 5.0f);
                    lienzo.Punto(new(0.68f, 0.88f), 4.2f);
                    break;

                case "sarten":
                    // Sartén rotunda con mango largo y tres espirales gruesas de humo.
                    lienzo.Curva(new(0.12f, 0.46f), new(0.18f, 0.18f), new(0.42f, 0.18f), 6.8f);
                    lienzo.Curva(new(0.70f, 0.46f), new(0.64f, 0.18f), new(0.42f, 0.18f), 6.8f);
                    lienzo.Linea(new(0.12f, 0.46f), new(0.70f, 0.46f), 6.4f);
                    lienzo.Linea(new(0.68f, 0.43f), new(0.92f, 0.60f), 7.6f);
                    for (int k = 0; k < 3; k++)
                    {
                        float x = 0.26f + k * 0.15f;
                        lienzo.Curva(new(x, 0.54f), new(x - 0.06f, 0.68f), new(x + 0.04f, 0.86f), 4.6f);
                    }
                    break;

                case "pescado-en-aceite":
                    // Pez sobre ondas de calor y vapor.
                    lienzo.PezContorno(new(0.48f, 0.38f), 0.26f, 0.10f, 0f);
                    for (int k = 0; k < 3; k++)
                    {
                        float x = 0.30f + k * 0.19f;
                        lienzo.Curva(new(x, 0.56f), new(x + 0.05f, 0.69f), new(x - 0.03f, 0.84f), 3.0f, aguada: true);
                    }
                    break;

                case "bloque":
                    // Bloque de hielo isométrico de aristas gruesas y brillos diagonales claros.
                    lienzo.Poligono(new Vector2[] { new(0.50f, 0.88f), new(0.82f, 0.70f), new(0.50f, 0.52f), new(0.18f, 0.70f) }, 6.2f);
                    lienzo.Linea(new(0.18f, 0.70f), new(0.18f, 0.30f), 6.2f);
                    lienzo.Linea(new(0.50f, 0.52f), new(0.50f, 0.12f), 6.2f);
                    lienzo.Linea(new(0.82f, 0.70f), new(0.82f, 0.30f), 6.2f);
                    lienzo.Linea(new(0.18f, 0.30f), new(0.50f, 0.12f), 6.2f);
                    lienzo.Linea(new(0.82f, 0.30f), new(0.50f, 0.12f), 6.2f);
                    lienzo.Linea(new(0.28f, 0.54f), new(0.40f, 0.36f), 4.2f, aguada: true);
                    lienzo.Linea(new(0.60f, 0.50f), new(0.72f, 0.34f), 4.2f, aguada: true);
                    break;

                case "hielo-partido":
                    // Bloque partido en dos mitades con grieta en zigzag.
                    lienzo.Poligono(new Vector2[] { new(0.18f, 0.72f), new(0.44f, 0.76f), new(0.46f, 0.24f), new(0.20f, 0.26f) }, 3.8f);
                    lienzo.Poligono(new Vector2[] { new(0.56f, 0.76f), new(0.82f, 0.70f), new(0.80f, 0.24f), new(0.54f, 0.22f) }, 3.8f);
                    lienzo.Linea(new(0.50f, 0.84f), new(0.47f, 0.52f), 2.8f, aguada: true);
                    lienzo.Linea(new(0.47f, 0.52f), new(0.53f, 0.18f), 2.8f, aguada: true);
                    break;

                case "franjas":
                    // Toldo con festón inferior y franjas verticales dibujadas a pulso.
                    lienzo.Linea(new(0.14f, 0.78f), new(0.86f, 0.78f), 4.2f);
                    for (int k = 0; k <= 4; k++)
                    {
                        float x = 0.16f + k * 0.17f;
                        lienzo.Linea(new(x, 0.78f), new(x, 0.32f), k % 2 == 0 ? 4.0f : 2.6f);
                        if (k < 4)
                            lienzo.Curva(new(x, 0.32f), new(x + 0.085f, 0.18f), new(x + 0.17f, 0.32f), 3.6f);
                    }
                    break;

                case "huella":
                    // Tres huellas en arco que conducen hasta una marca de carga.
                    lienzo.Curva(new(0.14f, 0.24f), new(0.46f, 0.56f), new(0.84f, 0.74f), 2.8f, aguada: true);
                    lienzo.Punto(new(0.24f, 0.30f), 11f);
                    lienzo.Punto(new(0.49f, 0.50f), 11f);
                    lienzo.Punto(new(0.75f, 0.68f), 12f);
                    lienzo.Poligono(new Vector2[] { new(0.68f, 0.56f), new(0.86f, 0.56f), new(0.86f, 0.82f), new(0.68f, 0.82f) }, 3.4f);
                    break;

                case "saco":
                    // Saco atado en lo alto con marca de mano en el centro.
                    lienzo.Curva(new(0.26f, 0.20f), new(0.16f, 0.48f), new(0.36f, 0.72f), 4.2f);
                    lienzo.Curva(new(0.74f, 0.20f), new(0.84f, 0.48f), new(0.64f, 0.72f), 4.2f);
                    lienzo.Curva(new(0.26f, 0.20f), new(0.50f, 0.14f), new(0.74f, 0.20f), 4.2f);
                    lienzo.Linea(new(0.36f, 0.72f), new(0.64f, 0.72f), 4.4f);
                    lienzo.Curva(new(0.38f, 0.72f), new(0.50f, 0.88f), new(0.62f, 0.72f), 3.6f);
                    lienzo.Punto(new(0.50f, 0.46f), 9f, esAguada: true);
                    break;

                case "marco-ampliado":
                    // Cuadro interior conservado dentro de un marco exterior ampliado.
                    lienzo.Poligono(new Vector2[] { new(0.14f, 0.20f), new(0.86f, 0.20f), new(0.86f, 0.80f), new(0.14f, 0.80f) }, 4.2f);
                    lienzo.Poligono(new Vector2[] { new(0.34f, 0.34f), new(0.66f, 0.34f), new(0.66f, 0.66f), new(0.34f, 0.66f) }, 3.4f);
                    lienzo.Linea(new(0.18f, 0.50f), new(0.30f, 0.50f), 3.0f, aguada: true);
                    lienzo.Linea(new(0.70f, 0.50f), new(0.82f, 0.50f), 3.0f, aguada: true);
                    break;

                case "telon":
                    // Telón pintado sostenido por dos postes y un horizonte curvo detrás.
                    lienzo.Linea(new(0.18f, 0.16f), new(0.18f, 0.84f), 4.2f);
                    lienzo.Linea(new(0.82f, 0.16f), new(0.82f, 0.84f), 4.2f);
                    lienzo.Linea(new(0.14f, 0.80f), new(0.86f, 0.80f), 4.0f);
                    lienzo.Onda(0.20f, 0.80f, 0.48f, 0.07f, 1.8f, 3.2f, aguada: true);
                    lienzo.Curva(new(0.20f, 0.24f), new(0.50f, 0.36f), new(0.80f, 0.24f), 3.6f);
                    break;

                case "dos-nombres":
                    // Dos banderolas paralelas encima de la placa original sin tachar.
                    lienzo.Poligono(new Vector2[] { new(0.14f, 0.56f), new(0.48f, 0.56f), new(0.48f, 0.82f), new(0.14f, 0.82f) }, 4.0f);
                    lienzo.Poligono(new Vector2[] { new(0.52f, 0.56f), new(0.86f, 0.56f), new(0.86f, 0.82f), new(0.52f, 0.82f) }, 4.0f);
                    lienzo.Poligono(new Vector2[] { new(0.28f, 0.20f), new(0.72f, 0.20f), new(0.72f, 0.42f), new(0.28f, 0.42f) }, 2.8f);
                    lienzo.Linea(new(0.20f, 0.69f), new(0.42f, 0.69f), 3.0f, aguada: true);
                    lienzo.Linea(new(0.58f, 0.69f), new(0.80f, 0.69f), 3.0f, aguada: true);
                    break;

                case "plaza-canto":
                    // Arcos sonoros que brotan desde el suelo de la plaza hacia ambos lados.
                    lienzo.Linea(new(0.14f, 0.22f), new(0.86f, 0.22f), 4.0f);
                    lienzo.Curva(new(0.24f, 0.26f), new(0.50f, 0.64f), new(0.76f, 0.26f), 4.0f);
                    lienzo.Curva(new(0.16f, 0.40f), new(0.50f, 0.86f), new(0.84f, 0.40f), 3.2f, aguada: true);
                    lienzo.Punto(new(0.38f, 0.36f), 6f);
                    lienzo.Punto(new(0.62f, 0.36f), 6f);
                    break;

                case "casa-abierta":
                    // Casa de línea abierta con puerta sin cerrar y trazo que sigue en el aire.
                    lienzo.Linea(new(0.22f, 0.20f), new(0.22f, 0.56f), 4.2f);
                    lienzo.Linea(new(0.22f, 0.56f), new(0.50f, 0.82f), 4.2f);
                    lienzo.Linea(new(0.50f, 0.82f), new(0.78f, 0.56f), 4.2f);
                    lienzo.Linea(new(0.78f, 0.56f), new(0.78f, 0.20f), 4.2f);
                    lienzo.Curva(new(0.42f, 0.20f), new(0.50f, 0.50f), new(0.62f, 0.26f), 3.4f, aguada: true);
                    lienzo.Curva(new(0.62f, 0.26f), new(0.74f, 0.16f), new(0.88f, 0.30f), 3.2f);
                    break;

                case "hilo-abierto":
                    // Trazo ondulante que nace en un punto y queda suelto al viento sin cerrarse.
                    lienzo.Punto(new(0.18f, 0.48f), 9f);
                    lienzo.Curva(new(0.18f, 0.48f), new(0.42f, 0.78f), new(0.56f, 0.48f), 4.4f);
                    lienzo.Curva(new(0.56f, 0.48f), new(0.72f, 0.20f), new(0.86f, 0.56f), 4.0f);
                    lienzo.Onda(0.58f, 0.88f, 0.68f, 0.04f, 1.5f, 2.4f, aguada: true);
                    break;

                default: // "vela"
                    // Toldo en vela tensado por cuerdas al viento.
                    lienzo.Linea(new(0.22f, 0.16f), new(0.22f, 0.84f), 4.4f);
                    lienzo.Curva(new(0.22f, 0.80f), new(0.68f, 0.66f), new(0.82f, 0.28f), 4.2f);
                    lienzo.Curva(new(0.22f, 0.28f), new(0.52f, 0.36f), new(0.82f, 0.28f), 3.8f);
                    lienzo.Curva(new(0.32f, 0.64f), new(0.54f, 0.56f), new(0.68f, 0.42f), 2.6f, aguada: true);
                    break;
            }

            return lienzo.ATextura();
        }

        sealed class LienzoTinta
        {
            readonly int w, h;
            readonly float[] tinta, aguada;

            public LienzoTinta(int ancho, int alto)
            {
                w = ancho;
                h = alto;
                tinta = new float[w * h];
                aguada = new float[w * h];
            }

            public void Punto(Vector2 uv, float radio, bool esAguada = false)
            {
                float cx = uv.x * (w - 1);
                float cy = uv.y * (h - 1);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radio - 2));
                int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radio + 2));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radio - 2));
                int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radio + 2));
                float[] destino = esAguada ? aguada : tinta;

                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        float a = 1f - Mathf.Clamp01((d - radio + 1.1f) / 1.8f);
                        int idx = y * w + x;
                        if (a > destino[idx]) destino[idx] = a;
                    }
                }
            }

            public void Linea(Vector2 a, Vector2 b, float grosor, bool aguada = false)
            {
                int pasos = Mathf.Max(12, Mathf.CeilToInt(Vector2.Distance(a, b) * w * 1.4f));
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    float r = grosor * (0.88f + 0.16f * Mathf.Sin(t * Mathf.PI));
                    Punto(Vector2.Lerp(a, b, t), r, aguada);
                }
            }

            public void Curva(Vector2 a, Vector2 ctrl, Vector2 b, float grosor, bool aguada = false)
            {
                const int pasos = 48;
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    float u = 1f - t;
                    Vector2 p = u * u * a + 2f * u * t * ctrl + t * t * b;
                    float r = grosor * (0.84f + 0.20f * Mathf.Sin(t * Mathf.PI));
                    Punto(p, r, aguada);
                }
            }

            public void Onda(float x0, float x1, float yBase, float amp, float ciclos, float grosor, bool aguada = false)
            {
                const int pasos = 64;
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    float x = Mathf.Lerp(x0, x1, t);
                    float y = yBase + Mathf.Sin(t * Mathf.PI * 2f * ciclos) * amp;
                    Punto(new Vector2(x, y), grosor, aguada);
                }
            }

            public void Poligono(Vector2[] pts, float grosor)
            {
                for (int i = 0; i < pts.Length; i++)
                    Linea(pts[i], pts[(i + 1) % pts.Length], grosor);
            }

            public void PezContorno(Vector2 centro, float semiejeX, float semiejeY, float giroGrados, float grosor = 3.8f)
            {
                float rad = giroGrados * Mathf.Deg2Rad;
                float co = Mathf.Cos(rad), se = Mathf.Sin(rad);
                Vector2 Rotar(float lx, float ly) =>
                    centro + new Vector2((lx * co - ly * se), (lx * se + ly * co) * ((float)w / h));

                // Lomo y vientre del pez en tinta clara.
                Curva(Rotar(-semiejeX, 0f), Rotar(-semiejeX * 0.1f, semiejeY * 1.45f), Rotar(semiejeX * 0.72f, 0f), grosor);
                Curva(Rotar(-semiejeX, 0f), Rotar(-semiejeX * 0.1f, -semiejeY * 1.35f), Rotar(semiejeX * 0.72f, 0f), grosor);
                // Cola triangular abierta.
                Linea(Rotar(semiejeX * 0.70f, 0f), Rotar(semiejeX * 1.08f, semiejeY * 0.90f), grosor * 0.92f);
                Linea(Rotar(semiejeX * 0.70f, 0f), Rotar(semiejeX * 1.08f, -semiejeY * 0.90f), grosor * 0.92f);
                Curva(Rotar(semiejeX * 1.08f, semiejeY * 0.90f), Rotar(semiejeX * 0.90f, 0f), Rotar(semiejeX * 1.08f, -semiejeY * 0.90f), grosor * 0.78f);
                // Ojo y branquia.
                Punto(Rotar(-semiejeX * 0.56f, semiejeY * 0.18f), grosor * 1.05f);
                Curva(Rotar(-semiejeX * 0.34f, semiejeY * 0.45f), Rotar(-semiejeX * 0.24f, 0f), Rotar(-semiejeX * 0.34f, -semiejeY * 0.45f), grosor * 0.65f);
            }

            public Texture2D ATextura()
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.DontSave,
                };
                var pix = new Color[w * h];
                for (int i = 0; i < pix.Length; i++)
                    pix[i] = new Color(tinta[i], aguada[i], 0f, 1f);
                tex.SetPixels(pix);
                tex.Apply();
                return tex;
            }
        }
    }
}
