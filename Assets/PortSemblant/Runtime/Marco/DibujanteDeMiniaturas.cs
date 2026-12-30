using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Sprites por procedimiento de papel y tinta para la tarjeta de objetivo y el cierre de barrio:
    /// aro abierto de la figura, marcas de avance y miniaturas de letreros rehechos.
    /// </summary>
    public static class DibujanteDeMiniaturas
    {
        static Sprite spriteAroAbierto;
        static Sprite spritePuntaBorde;
        static Sprite spriteMarcaVaciaNormal;
        static Sprite spriteMarcaVaciaAlto;
        static Sprite spriteMarcaLlenaNormal;
        static Sprite spriteMarcaLlenaAlto;
        static readonly Dictionary<string, Sprite> cacheMiniaturas = new();

        public static Sprite SpriteAroAbierto()
        {
            if (spriteAroAbierto) return spriteAroAbierto;
            const int N = 256;
            var pix = new Color[N * N];
            Color tinta = new(0.08f, 0.08f, 0.10f, 1f);
            Color papel = new(0.96f, 0.95f, 0.92f, 1f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    Vector2 d = new Vector2(x - N * 0.5f + 0.5f, y - N * 0.5f + 0.5f) / (N * 0.5f);
                    float ang = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 30f, 360f);
                    float apertura = Mathf.Clamp01(Mathf.Min(ang - 12f, 348f - ang) / 12f);
                    float grosor = Mathf.Lerp(0.090f, 0.038f, ang / 360f) * apertura;
                    float dist = Mathf.Abs(d.magnitude - 0.78f + 0.014f * Mathf.Sin(ang * 0.07f));
                    float aTinta = apertura <= 0f ? 0f : Mathf.Clamp01((grosor - dist) * 85f);
                    float aPapel = apertura <= 0f ? 0f : Mathf.Clamp01((grosor + 0.060f - dist) * 55f) * 0.94f;
                    Color c = Color.Lerp(papel, tinta, aTinta);
                    c.a = Mathf.Max(aTinta, aPapel);
                    pix[y * N + x] = c;
                }
            }
            spriteAroAbierto = CrearSprite("UI_AroObjetivo", N, N, pix);
            return spriteAroAbierto;
        }

        /// <summary>Gota de pincel orientada a la derecha (+X) para señalar un lugar fuera del encuadre.</summary>
        public static Sprite SpritePuntaBorde()
        {
            if (spritePuntaBorde) return spritePuntaBorde;
            const int N = 64;
            var pix = new Color[N * N];
            Color tinta = new(0.08f, 0.08f, 0.10f, 1f);
            Color papel = new(0.96f, 0.95f, 0.92f, 1f);
            for (int y = 0; y < N; y++)
            {
                float ny = (y - N * 0.5f + 0.5f) / (N * 0.5f);
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - N * 0.5f + 0.5f) / (N * 0.5f);
                    // Gota suave apuntando hacia +X.
                    float ancho = Mathf.Clamp01((0.78f - nx) * 0.62f) * Mathf.Clamp01((nx + 0.55f) * 2.2f);
                    float d = Mathf.Abs(ny) - ancho;
                    float aTinta = Mathf.Clamp01((-d) * 14f);
                    float aPapel = Mathf.Clamp01((0.14f - d) * 10f) * 0.92f;
                    Color c = Color.Lerp(papel, tinta, aTinta);
                    c.a = Mathf.Max(aTinta, aPapel);
                    pix[y * N + x] = c;
                }
            }
            spritePuntaBorde = CrearSprite("UI_PuntaObjetivo", N, N, pix);
            return spritePuntaBorde;
        }

        /// <summary>Marca de tinta para cada punto de avance en la tarjeta: aro abierto vacío o mancha llena.</summary>
        public static Sprite SpriteMarcaTinta(bool llena, bool altoContraste)
        {
            if (llena && altoContraste && spriteMarcaLlenaAlto) return spriteMarcaLlenaAlto;
            if (llena && !altoContraste && spriteMarcaLlenaNormal) return spriteMarcaLlenaNormal;
            if (!llena && altoContraste && spriteMarcaVaciaAlto) return spriteMarcaVaciaAlto;
            if (!llena && !altoContraste && spriteMarcaVaciaNormal) return spriteMarcaVaciaNormal;

            const int N = 64;
            var pix = new Color[N * N];
            Color tinta = EstiloPapelTinta.TintaPrincipal(altoContraste);
            Color relleno = altoContraste
                ? new Color(0.06f, 0.06f, 0.08f, 1f)
                : new Color(0.14f, 0.34f, 0.38f, 0.96f);

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    Vector2 d = new Vector2(x - N * 0.5f + 0.5f, y - N * 0.5f + 0.5f) / (N * 0.5f);
                    float r = d.magnitude;
                    float ang = Mathf.Atan2(d.y, d.x);
                    float pulso = 0.04f * Mathf.Sin(ang * 3f + 0.8f);
                    if (llena)
                    {
                        float a = Mathf.Clamp01((0.76f + pulso - r) * 18f);
                        float borde = Mathf.Clamp01((0.82f + pulso - r) * 18f) * Mathf.Clamp01((r - 0.56f) * 16f);
                        Color c = Color.Lerp(relleno, tinta, borde * 0.65f);
                        c.a = a;
                        pix[y * N + x] = c;
                    }
                    else
                    {
                        float deg = Mathf.Repeat(ang * Mathf.Rad2Deg - 35f, 360f);
                        float ap = Mathf.Clamp01(Mathf.Min(deg - 10f, 350f - deg) / 14f);
                        float dist = Mathf.Abs(r - (0.68f + pulso * 0.5f));
                        float a = ap * Mathf.Clamp01((0.12f - dist) * 24f) * (altoContraste ? 0.92f : 0.68f);
                        pix[y * N + x] = new Color(tinta.r, tinta.g, tinta.b, a);
                    }
                }
            }

            Sprite sp = CrearSprite($"UI_MarcaTinta_{(llena ? "Llena" : "Vacia")}_{(altoContraste ? "Alto" : "Norm")}", N, N, pix);
            if (llena && altoContraste) spriteMarcaLlenaAlto = sp;
            else if (llena) spriteMarcaLlenaNormal = sp;
            else if (altoContraste) spriteMarcaVaciaAlto = sp;
            else spriteMarcaVaciaNormal = sp;
            return sp;
        }

        /// <summary>Dibuja una miniatura de letrero rehecho con veladura de su paleta elegida e icono a tinta.</summary>
        public static Sprite CrearMiniatura(string icono, Color[] paleta, bool altoContraste)
        {
            Color tintA = paleta is { Length: >= 1 } ? paleta[0] : new Color(0.84f, 0.62f, 0.28f, 1f);
            Color tintB = paleta is { Length: >= 2 } ? paleta[1] : new Color(0.24f, 0.58f, 0.56f, 1f);
            string clave = $"{icono ?? "vela"}|{ColorUtility.ToHtmlStringRGB(tintA)}|{ColorUtility.ToHtmlStringRGB(tintB)}|{(altoContraste ? 1 : 0)}";
            if (cacheMiniaturas.TryGetValue(clave, out Sprite existente) && existente)
                return existente;

            const int W = 208, H = 156;
            var lienzo = new LienzoMiniatura(W, H);
            DibujarMotivo(lienzo, icono);

            Color papel = EstiloPapelTinta.PapelBase(altoContraste);
            Color tinta = EstiloPapelTinta.TintaPrincipal(altoContraste);
            var pix = new Color[W * H];

            for (int y = 0; y < H; y++)
            {
                float ny = (float)y / (H - 1);
                for (int x = 0; x < W; x++)
                {
                    float nx = (float)x / (W - 1);
                    int borde = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y));
                    float grano = (Mathf.PerlinNoise(x * 0.09f + 2.3f, y * 0.09f + 5.1f) - 0.5f) * 0.05f;
                    float rasgado = (Mathf.PerlinNoise(x * 0.07f + 11f, y * 0.07f + 3f) - 0.5f) * 4.5f;
                    float alfaHoja = Mathf.SmoothStep(0f, 1f, (borde + rasgado - 2.2f) / 2.8f);

                    // Veladura de acuarela con los pigmentos elegidos para este letrero.
                    float mancha = Mathf.Clamp01(1.1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.48f, 0.50f)) * 1.35f);
                    float mezclaPig = Mathf.Clamp01(nx * 0.7f + (Mathf.PerlinNoise(nx * 4.5f, ny * 4.5f) - 0.5f) * 0.55f);
                    Color pigmento = Color.Lerp(tintA, tintB, mezclaPig);
                    float fuerzaColor = (altoContraste ? 0.24f : 0.34f) * mancha;
                    Color baseCol = Color.Lerp(papel, pigmento, fuerzaColor);
                    baseCol.r = Mathf.Clamp01(baseCol.r + grano);
                    baseCol.g = Mathf.Clamp01(baseCol.g + grano);
                    baseCol.b = Mathf.Clamp01(baseCol.b + grano);

                    // Marco fino a tinta alrededor del letrero.
                    bool enMarco = borde >= 5 && borde <= 8;
                    float aMarco = enMarco ? (altoContraste ? 0.72f : 0.45f) : 0f;

                    int idx = y * W + x;
                    float aAguada = lienzo.Aguada[idx] * (altoContraste ? 0.55f : 0.48f);
                    float aTinta = Mathf.Clamp01(lienzo.Tinta[idx]);

                    Color col = Color.Lerp(baseCol, tintB * 0.55f + tinta * 0.45f, aAguada);
                    col = Color.Lerp(col, tinta, Mathf.Max(aTinta, aMarco));
                    col.a = alfaHoja;
                    pix[idx] = col;
                }
            }

            Sprite sp = CrearSprite("UI_Miniatura_" + (icono ?? "vela"), W, H, pix);
            cacheMiniaturas[clave] = sp;
            return sp;
        }

        static Sprite CrearSprite(string nombre, int w, int h, Color[] pix)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = nombre,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels(pix);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            sp.hideFlags = HideFlags.HideAndDontSave;
            return sp;
        }

        static void DibujarMotivo(LienzoMiniatura l, string icono)
        {
            switch (icono)
            {
                case "gaviota":
                    l.Onda(0.14f, 0.86f, 0.24f, 0.035f, 2.2f, 2.8f, true);
                    l.Curva(new(0.16f, 0.62f), new(0.34f, 0.82f), new(0.50f, 0.56f), 4.0f);
                    l.Curva(new(0.50f, 0.56f), new(0.66f, 0.82f), new(0.84f, 0.62f), 4.0f);
                    l.Linea(new(0.56f, 0.54f), new(0.66f, 0.52f), 2.5f);
                    break;
                case "ola-cesta":
                    l.Onda(0.14f, 0.86f, 0.18f, 0.03f, 2.2f, 2.6f, true);
                    l.Curva(new(0.24f, 0.58f), new(0.28f, 0.26f), new(0.50f, 0.26f), 3.6f);
                    l.Curva(new(0.76f, 0.58f), new(0.72f, 0.26f), new(0.50f, 0.26f), 3.6f);
                    l.Curva(new(0.22f, 0.58f), new(0.50f, 0.64f), new(0.78f, 0.58f), 3.8f);
                    l.Pez(new(0.42f, 0.72f), 0.12f, 0.055f, 28f);
                    l.Pez(new(0.60f, 0.72f), 0.12f, 0.055f, -24f);
                    break;
                case "pescado-tendido":
                    l.Curva(new(0.12f, 0.78f), new(0.50f, 0.73f), new(0.88f, 0.78f), 3.2f);
                    for (int k = 0; k < 3; k++)
                    {
                        float cx = 0.27f + k * 0.23f;
                        l.Linea(new(cx, 0.75f), new(cx, 0.64f), 2.0f);
                        l.Pez(new(cx, 0.44f), 0.18f, 0.065f, 90f);
                    }
                    break;
                case "espina":
                    l.Curva(new(0.18f, 0.50f), new(0.50f, 0.56f), new(0.78f, 0.50f), 3.8f);
                    for (int k = 0; k < 5; k++)
                    {
                        float x = 0.34f + k * 0.09f;
                        l.Linea(new(x, 0.32f), new(x, 0.68f), 2.4f);
                    }
                    l.Linea(new(0.76f, 0.50f), new(0.88f, 0.66f), 3.2f);
                    l.Linea(new(0.76f, 0.50f), new(0.88f, 0.34f), 3.2f);
                    break;
                case "pez-salto":
                case "pez":
                    l.Onda(0.12f, 0.88f, 0.26f, 0.04f, 2.4f, 3.0f, true);
                    l.Pez(new(0.48f, 0.60f), 0.26f, 0.105f, -15f);
                    break;
                case "cola":
                    l.Onda(0.14f, 0.86f, 0.28f, 0.035f, 2.2f, 2.8f, true);
                    l.Curva(new(0.44f, 0.30f), new(0.46f, 0.56f), new(0.24f, 0.78f), 3.8f);
                    l.Curva(new(0.56f, 0.30f), new(0.54f, 0.56f), new(0.76f, 0.78f), 3.8f);
                    l.Curva(new(0.24f, 0.78f), new(0.50f, 0.60f), new(0.76f, 0.78f), 3.4f);
                    break;
                case "pescado-en-agua":
                    l.Curva(new(0.18f, 0.44f), new(0.22f, 0.20f), new(0.50f, 0.20f), 3.4f);
                    l.Curva(new(0.82f, 0.44f), new(0.78f, 0.20f), new(0.50f, 0.20f), 3.4f);
                    l.Onda(0.18f, 0.82f, 0.44f, 0.025f, 2.8f, 2.8f, true);
                    l.Pez(new(0.48f, 0.64f), 0.22f, 0.09f, 8f);
                    break;
                case "sarten":
                    l.Curva(new(0.18f, 0.44f), new(0.22f, 0.24f), new(0.42f, 0.24f), 3.8f);
                    l.Curva(new(0.66f, 0.44f), new(0.62f, 0.24f), new(0.42f, 0.24f), 3.8f);
                    l.Linea(new(0.18f, 0.44f), new(0.66f, 0.44f), 3.6f);
                    l.Linea(new(0.65f, 0.42f), new(0.88f, 0.56f), 4.4f);
                    for (int k = 0; k < 3; k++)
                    {
                        float x = 0.28f + k * 0.13f;
                        l.Curva(new(x, 0.52f), new(x - 0.04f, 0.66f), new(x + 0.03f, 0.80f), 2.4f, true);
                    }
                    break;
                case "pescado-en-aceite":
                    l.Pez(new(0.48f, 0.38f), 0.24f, 0.095f, 0f);
                    for (int k = 0; k < 3; k++)
                    {
                        float x = 0.30f + k * 0.18f;
                        l.Curva(new(x, 0.56f), new(x + 0.04f, 0.68f), new(x - 0.03f, 0.82f), 2.6f, true);
                    }
                    break;
                case "bloque":
                    l.Poligono(new Vector2[] { new(0.50f, 0.82f), new(0.76f, 0.66f), new(0.50f, 0.50f), new(0.24f, 0.66f) }, 3.4f);
                    l.Linea(new(0.24f, 0.66f), new(0.24f, 0.32f), 3.4f);
                    l.Linea(new(0.50f, 0.50f), new(0.50f, 0.18f), 3.4f);
                    l.Linea(new(0.76f, 0.66f), new(0.76f, 0.32f), 3.4f);
                    l.Linea(new(0.24f, 0.32f), new(0.50f, 0.18f), 3.4f);
                    l.Linea(new(0.76f, 0.32f), new(0.50f, 0.18f), 3.4f);
                    break;
                case "hielo-partido":
                    l.Poligono(new Vector2[] { new(0.20f, 0.72f), new(0.44f, 0.76f), new(0.46f, 0.24f), new(0.22f, 0.26f) }, 3.4f);
                    l.Poligono(new Vector2[] { new(0.56f, 0.76f), new(0.80f, 0.70f), new(0.78f, 0.24f), new(0.54f, 0.22f) }, 3.4f);
                    break;
                case "franjas":
                    l.Linea(new(0.16f, 0.76f), new(0.84f, 0.76f), 3.8f);
                    for (int k = 0; k <= 4; k++)
                    {
                        float x = 0.18f + k * 0.16f;
                        l.Linea(new(x, 0.76f), new(x, 0.32f), 3.0f);
                        if (k < 4) l.Curva(new(x, 0.32f), new(x + 0.08f, 0.20f), new(x + 0.16f, 0.32f), 3.0f);
                    }
                    break;
                case "huella":
                    l.Curva(new(0.16f, 0.24f), new(0.46f, 0.54f), new(0.82f, 0.74f), 2.4f, true);
                    l.Punto(new(0.26f, 0.30f), 8.5f);
                    l.Punto(new(0.50f, 0.50f), 8.5f);
                    l.Punto(new(0.74f, 0.68f), 9.0f);
                    break;
                case "saco":
                    l.Curva(new(0.28f, 0.22f), new(0.18f, 0.48f), new(0.36f, 0.72f), 3.6f);
                    l.Curva(new(0.72f, 0.22f), new(0.82f, 0.48f), new(0.64f, 0.72f), 3.6f);
                    l.Curva(new(0.28f, 0.22f), new(0.50f, 0.16f), new(0.72f, 0.22f), 3.6f);
                    l.Linea(new(0.36f, 0.72f), new(0.64f, 0.72f), 3.8f);
                    l.Punto(new(0.50f, 0.46f), 8f, true);
                    break;
                case "marco-ampliado":
                    l.Poligono(new Vector2[] { new(0.16f, 0.22f), new(0.84f, 0.22f), new(0.84f, 0.78f), new(0.16f, 0.78f) }, 3.6f);
                    l.Poligono(new Vector2[] { new(0.36f, 0.36f), new(0.64f, 0.36f), new(0.64f, 0.64f), new(0.36f, 0.64f) }, 3.0f);
                    break;
                case "telon":
                    l.Linea(new(0.20f, 0.18f), new(0.20f, 0.82f), 3.6f);
                    l.Linea(new(0.80f, 0.18f), new(0.80f, 0.82f), 3.6f);
                    l.Linea(new(0.16f, 0.78f), new(0.84f, 0.78f), 3.4f);
                    l.Onda(0.22f, 0.78f, 0.48f, 0.06f, 1.8f, 2.8f, true);
                    break;
                case "dos-nombres":
                    l.Poligono(new Vector2[] { new(0.16f, 0.56f), new(0.48f, 0.56f), new(0.48f, 0.80f), new(0.16f, 0.80f) }, 3.4f);
                    l.Poligono(new Vector2[] { new(0.52f, 0.56f), new(0.84f, 0.56f), new(0.84f, 0.80f), new(0.52f, 0.80f) }, 3.4f);
                    l.Poligono(new Vector2[] { new(0.30f, 0.22f), new(0.70f, 0.22f), new(0.70f, 0.42f), new(0.30f, 0.42f) }, 2.4f);
                    break;
                case "plaza-canto":
                    l.Linea(new(0.16f, 0.24f), new(0.84f, 0.24f), 3.4f);
                    l.Curva(new(0.24f, 0.28f), new(0.50f, 0.64f), new(0.76f, 0.28f), 3.6f);
                    l.Curva(new(0.18f, 0.42f), new(0.50f, 0.84f), new(0.82f, 0.42f), 2.8f, true);
                    break;
                case "casa-abierta":
                    l.Linea(new(0.24f, 0.22f), new(0.24f, 0.56f), 3.6f);
                    l.Linea(new(0.24f, 0.56f), new(0.50f, 0.80f), 3.6f);
                    l.Linea(new(0.50f, 0.80f), new(0.76f, 0.56f), 3.6f);
                    l.Linea(new(0.76f, 0.56f), new(0.76f, 0.22f), 3.6f);
                    l.Curva(new(0.44f, 0.22f), new(0.54f, 0.46f), new(0.86f, 0.30f), 3.0f, true);
                    break;
                case "hilo-abierto":
                    l.Punto(new(0.20f, 0.48f), 7.5f);
                    l.Curva(new(0.20f, 0.48f), new(0.42f, 0.76f), new(0.56f, 0.48f), 3.8f);
                    l.Curva(new(0.56f, 0.48f), new(0.72f, 0.22f), new(0.86f, 0.56f), 3.4f);
                    break;
                default:
                    l.Linea(new(0.24f, 0.18f), new(0.24f, 0.82f), 3.8f);
                    l.Curva(new(0.24f, 0.78f), new(0.68f, 0.64f), new(0.80f, 0.28f), 3.6f);
                    l.Curva(new(0.24f, 0.28f), new(0.52f, 0.36f), new(0.80f, 0.28f), 3.4f);
                    break;
            }
        }

        sealed class LienzoMiniatura
        {
            readonly int w, h;
            public readonly float[] Tinta;
            public readonly float[] Aguada;

            public LienzoMiniatura(int ancho, int alto)
            {
                w = ancho;
                h = alto;
                Tinta = new float[w * h];
                Aguada = new float[w * h];
            }

            public void Punto(Vector2 uv, float radio, bool esAguada = false)
            {
                float cx = uv.x * (w - 1);
                float cy = uv.y * (h - 1);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radio - 2));
                int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radio + 2));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radio - 2));
                int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radio + 2));
                float[] destino = esAguada ? Aguada : Tinta;
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        float a = 1f - Mathf.Clamp01((d - radio + 1.0f) / 1.6f);
                        int idx = y * w + x;
                        if (a > destino[idx]) destino[idx] = a;
                    }
                }
            }

            public void Linea(Vector2 a, Vector2 b, float grosor, bool aguada = false)
            {
                int pasos = Mathf.Max(10, Mathf.CeilToInt(Vector2.Distance(a, b) * w * 1.2f));
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    Punto(Vector2.Lerp(a, b, t), grosor * (0.86f + 0.16f * Mathf.Sin(t * Mathf.PI)), aguada);
                }
            }

            public void Curva(Vector2 a, Vector2 ctrl, Vector2 b, float grosor, bool aguada = false)
            {
                const int pasos = 40;
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    float u = 1f - t;
                    Vector2 p = u * u * a + 2f * u * t * ctrl + t * t * b;
                    Punto(p, grosor * (0.84f + 0.18f * Mathf.Sin(t * Mathf.PI)), aguada);
                }
            }

            public void Onda(float x0, float x1, float yBase, float amp, float ciclos, float grosor, bool aguada = false)
            {
                const int pasos = 50;
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    Punto(new Vector2(Mathf.Lerp(x0, x1, t), yBase + Mathf.Sin(t * Mathf.PI * 2f * ciclos) * amp), grosor, aguada);
                }
            }

            public void Poligono(Vector2[] pts, float grosor)
            {
                for (int i = 0; i < pts.Length; i++)
                    Linea(pts[i], pts[(i + 1) % pts.Length], grosor);
            }

            public void Pez(Vector2 centro, float rx, float ry, float giro)
            {
                float rad = giro * Mathf.Deg2Rad;
                float co = Mathf.Cos(rad), se = Mathf.Sin(rad);
                Vector2 R(float lx, float ly) => centro + new Vector2(lx * co - ly * se, (lx * se + ly * co) * ((float)w / h));
                Curva(R(-rx, 0f), R(-rx * 0.1f, ry * 1.4f), R(rx * 0.72f, 0f), 3.2f);
                Curva(R(-rx, 0f), R(-rx * 0.1f, -ry * 1.3f), R(rx * 0.72f, 0f), 3.2f);
                Linea(R(rx * 0.70f, 0f), R(rx * 1.06f, ry * 0.82f), 2.8f);
                Linea(R(rx * 0.70f, 0f), R(rx * 1.06f, -ry * 0.82f), 2.8f);
                Punto(R(-rx * 0.54f, ry * 0.16f), 2.8f);
            }
        }
    }
}
