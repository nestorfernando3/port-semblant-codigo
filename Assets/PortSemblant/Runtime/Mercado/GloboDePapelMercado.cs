using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.UI;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Globos de papel breves (máximo 2 simultáneos) para las reacciones habladas de compradoras y vendedores del Mercado.
    /// Usa papel y tinta (<see cref="EstiloPapelTinta"/>), escala con el tamaño de letra elegido (incluso MuyGrande a 1440p),
    /// se traduce en vivo y nunca intercepta el puntero.
    /// </summary>
    public sealed class GloboDePapelMercado : MonoBehaviour
    {
        public const int MaximoGlobos = 2;

        sealed class RanuraGlobo
        {
            public GameObject Raiz;
            public RectTransform Rect;
            public Image Fondo;
            public Text Texto;
            public string ClaveTexto;
            public Transform Ancla;
            public Vector3 OffsetMundo;
            public Vector3 PosicionRespaldo;
            public float TiempoRestante;
            public float DuracionTotal;
            public bool Activo;
        }

        Canvas lienzo;
        RectTransform rectLienzo;
        readonly RanuraGlobo[] ranuras = new RanuraGlobo[MaximoGlobos];
        bool ocultoPorInterfaz;

        public int GlobosActivos
        {
            get
            {
                int n = 0;
                for (int i = 0; i < ranuras.Length; i++)
                    if (ranuras[i] != null && ranuras[i].Activo && ranuras[i].Raiz.activeSelf) n++;
                return n;
            }
        }

        public bool TieneGloboPara(Transform ancla)
        {
            if (!ancla) return false;
            for (int i = 0; i < ranuras.Length; i++)
                if (ranuras[i] != null && ranuras[i].Activo && ranuras[i].Ancla == ancla)
                    return true;
            return false;
        }

        public void Configurar()
        {
            ConstruirLienzo();
            TextosDelJuego.AlCambiarIdioma += AlCambiarEstiloOIdioma;
            OpcionesDelJuego.AlCambiar += AlCambiarEstilo;
            AplicarEstilo();
        }

        void OnDestroy()
        {
            TextosDelJuego.AlCambiarIdioma -= AlCambiarEstiloOIdioma;
            OpcionesDelJuego.AlCambiar -= AlCambiarEstilo;
        }

        void ConstruirLienzo()
        {
            var goLienzo = new GameObject("LienzoGlobosMercado");
            goLienzo.transform.SetParent(transform, false);

            lienzo = goLienzo.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 25;

            var scaler = goLienzo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            rectLienzo = goLienzo.GetComponent<RectTransform>();

            for (int i = 0; i < MaximoGlobos; i++)
            {
                var hoja = EstiloPapelTinta.CrearHoja(goLienzo.transform, "GloboMercado_" + i, new Vector2(320f, 72f));
                var img = hoja.GetComponent<Image>();
                img.raycastTarget = false;

                var rt = hoja.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);

                var txtGo = new GameObject("Texto");
                txtGo.transform.SetParent(hoja.transform, false);
                var rtTxt = txtGo.AddComponent<RectTransform>();
                rtTxt.anchorMin = Vector2.zero;
                rtTxt.anchorMax = Vector2.one;
                rtTxt.offsetMin = new Vector2(26f, 16f);
                rtTxt.offsetMax = new Vector2(-26f, -16f);

                var txt = txtGo.AddComponent<Text>();
                txt.font = EstiloPapelTinta.Fuente;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                txt.verticalOverflow = VerticalWrapMode.Overflow;
                txt.raycastTarget = false;

                hoja.SetActive(false);

                ranuras[i] = new RanuraGlobo
                {
                    Raiz = hoja,
                    Rect = rt,
                    Fondo = img,
                    Texto = txt,
                };
            }
        }

        public void Mostrar(string claveTexto, Transform ancla, Vector3 offsetMundo, float duracion = 2.6f)
        {
            if (string.IsNullOrWhiteSpace(claveTexto)) return;

            // Evita duplicar exactamente la misma frase a la vez en pantalla.
            for (int i = 0; i < ranuras.Length; i++)
            {
                RanuraGlobo r = ranuras[i];
                if (r != null && r.Activo && r.ClaveTexto == claveTexto)
                {
                    r.TiempoRestante = Mathf.Max(r.TiempoRestante, duracion);
                    if (ancla) r.Ancla = ancla;
                    return;
                }
            }

            // Elige ranura libre o sustituye la más antigua (nunca supera 2 globos).
            int indice = -1;
            float menorRestante = float.PositiveInfinity;
            for (int i = 0; i < ranuras.Length; i++)
            {
                RanuraGlobo r = ranuras[i];
                if (!r.Activo) { indice = i; break; }
                if (r.TiempoRestante < menorRestante)
                {
                    menorRestante = r.TiempoRestante;
                    indice = i;
                }
            }
            if (indice < 0) return;

            RanuraGlobo destino = ranuras[indice];
            destino.ClaveTexto = claveTexto;
            destino.Ancla = ancla;
            destino.OffsetMundo = offsetMundo;
            destino.PosicionRespaldo = ancla ? ancla.position + offsetMundo : offsetMundo;
            destino.DuracionTotal = Mathf.Max(0.8f, duracion);
            destino.TiempoRestante = destino.DuracionTotal;
            destino.Activo = true;

            ActualizarTextoYTamano(destino);
            destino.Raiz.SetActive(!ocultoPorInterfaz);
        }

        public void LimpiarTodo()
        {
            for (int i = 0; i < ranuras.Length; i++)
            {
                if (ranuras[i] == null) continue;
                ranuras[i].Activo = false;
                ranuras[i].TiempoRestante = 0f;
                if (ranuras[i].Raiz) ranuras[i].Raiz.SetActive(false);
            }
        }

        public void ObtenerTextosActivos(List<string> destino)
        {
            destino.Clear();
            for (int i = 0; i < ranuras.Length; i++)
            {
                RanuraGlobo r = ranuras[i];
                if (r != null && r.Activo && r.Raiz.activeSelf && r.Texto)
                    destino.Add(r.Texto.text);
            }
        }

        static readonly Vector3[] esquinas = new Vector3[4];

        Vector2 EsquinaInferiorDerecha(RectTransform tarjeta)
        {
            if (!tarjeta) return Vector2.zero;
            tarjeta.GetWorldCorners(esquinas);
            return rectLienzo.InverseTransformPoint(esquinas[3]);
        }

        /// <summary>Expone el rectángulo de una ranura activa en el lienzo de globos (para pruebas de no solapamiento).</summary>
        public bool IntentarObtenerRectEnLienzo(int indice, out Rect rect)
        {
            rect = default;
            if (indice < 0 || indice >= ranuras.Length || ranuras[indice] == null ||
                !ranuras[indice].Activo || !ranuras[indice].Raiz.activeSelf)
                return false;
            Vector2 p = ranuras[indice].Rect.anchoredPosition;
            Vector2 s = ranuras[indice].Rect.sizeDelta;
            rect = new Rect(p.x - s.x * 0.5f, p.y - s.y * 0.5f, s.x, s.y);
            return true;
        }

        /// <summary>Calcula la zona reservada por la tarjeta en coordenadas del lienzo de globos.</summary>
        public bool IntentarObtenerRectTarjetaEnLienzo(RectTransform tarjeta, out Rect rect)
        {
            rect = default;
            if (!tarjeta || !rectLienzo) return false;
            tarjeta.GetWorldCorners(esquinas);
            Vector2 min = rectLienzo.InverseTransformPoint(esquinas[0]);
            Vector2 max = rectLienzo.InverseTransformPoint(esquinas[2]);
            rect = Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
            return true;
        }

        /// <summary>Una voz se oye de cerca: más allá, el globo taparía el paisaje sin decir de quién es.</summary>
        const float DistanciaMaxima = 26f;

        public void Actualizar(float dt, Camera camara, bool ocultarPorMenuOCuadro, RectTransform tarjeta = null)
        {
            ocultoPorInterfaz = ocultarPorMenuOCuadro;
            if (!rectLienzo) return;

            bool hayActivo = false;
            for (int i = 0; i < ranuras.Length; i++)
                if (ranuras[i] != null && ranuras[i].Activo) { hayActivo = true; break; }
            if (!hayActivo) return;

            Vector2 tamLienzo = rectLienzo.rect.size;
            if (tamLienzo.x < 10f || tamLienzo.y < 10f) tamLienzo = new Vector2(1920f, 1080f);
            float medioAncho = tamLienzo.x * 0.5f;
            float medioAlto = tamLienzo.y * 0.5f;

            Vector2 esquinaTarjeta = EsquinaInferiorDerecha(tarjeta);

            for (int i = 0; i < ranuras.Length; i++)
            {
                RanuraGlobo r = ranuras[i];
                if (r == null || !r.Activo) continue;

                if (ocultoPorInterfaz || !camara)
                {
                    if (r.Raiz.activeSelf) r.Raiz.SetActive(false);
                    continue;
                }

                r.TiempoRestante -= dt;
                if (r.TiempoRestante <= 0f)
                {
                    r.Activo = false;
                    r.Raiz.SetActive(false);
                    continue;
                }

                Vector3 mundo = r.Ancla ? r.Ancla.position + r.OffsetMundo : r.PosicionRespaldo;
                Vector3 vp = camara.WorldToViewportPoint(mundo);
                if (vp.z <= 0.1f || vp.z > DistanciaMaxima)
                {
                    if (r.Raiz.activeSelf) r.Raiz.SetActive(false);
                    continue;
                }

                if (!r.Raiz.activeSelf) r.Raiz.SetActive(true);

                float px = (vp.x - 0.5f) * tamLienzo.x;
                float py = (vp.y - 0.5f) * tamLienzo.y + 24f;
                Vector2 tam = r.Rect.sizeDelta;
                float margenX = tam.x * 0.5f + 24f;
                float margenY = tam.y * 0.5f + 24f;
                px = Mathf.Clamp(px, -medioAncho + margenX, medioAncho - margenX);
                py = Mathf.Clamp(py, -medioAlto + margenY, medioAlto - margenY);
                r.Rect.anchoredPosition = ApartarDeTarjeta(new Vector2(px, py), tam, tarjeta, esquinaTarjeta, medioAncho, medioAlto);
            }

            // Si hay 2 globos visibles, los separa y después garantiza de nuevo que ninguno invada la tarjeta.
            if (ranuras[0] != null && ranuras[1] != null &&
                ranuras[0].Activo && ranuras[1].Activo &&
                ranuras[0].Raiz.activeSelf && ranuras[1].Raiz.activeSelf)
            {
                Vector2 p0 = ranuras[0].Rect.anchoredPosition;
                Vector2 p1 = ranuras[1].Rect.anchoredPosition;
                Vector2 s0 = ranuras[0].Rect.sizeDelta;
                Vector2 s1 = ranuras[1].Rect.sizeDelta;
                SepararDosGlobosSinInvadirTarjeta(ref p0, s0, ref p1, s1, tarjeta, esquinaTarjeta, medioAncho, medioAlto);
                ranuras[0].Rect.anchoredPosition = p0;
                ranuras[1].Rect.anchoredPosition = p1;
            }
        }

        static Vector2 ApartarDeTarjeta(
            Vector2 p, Vector2 tam, RectTransform tarjeta, Vector2 esquinaTarjeta, float medioAncho, float medioAlto)
        {
            float mX = tam.x * 0.5f + 24f;
            float mY = tam.y * 0.5f + 24f;
            p.x = Mathf.Clamp(p.x, -medioAncho + mX, medioAncho - mX);
            p.y = Mathf.Clamp(p.y, -medioAlto + mY, medioAlto - mY);

            if (!tarjeta) return p;

            const float MargenTarjeta = 14f;
            bool invadeX = p.x - tam.x * 0.5f < esquinaTarjeta.x + MargenTarjeta;
            bool invadeY = p.y + tam.y * 0.5f > esquinaTarjeta.y - MargenTarjeta;
            if (invadeX && invadeY)
            {
                float pyBajo = esquinaTarjeta.y - MargenTarjeta - tam.y * 0.5f;
                if (pyBajo >= -medioAlto + mY)
                    p.y = pyBajo;
                else
                    p.x = Mathf.Clamp(esquinaTarjeta.x + MargenTarjeta + tam.x * 0.5f, -medioAncho + mX, medioAncho - mX);
            }
            return p;
        }

        static void SepararDosGlobosSinInvadirTarjeta(
            ref Vector2 p0, Vector2 s0, ref Vector2 p1, Vector2 s1,
            RectTransform tarjeta, Vector2 esquinaTarjeta, float medioAncho, float medioAlto)
        {
            const float MargenX = 14f;
            const float MargenY = 12f;

            float solapeX = (s0.x + s1.x) * 0.5f + MargenX - Mathf.Abs(p0.x - p1.x);
            float solapeY = (s0.y + s1.y) * 0.5f + MargenY - Mathf.Abs(p0.y - p1.y);
            if (solapeX <= 0f || solapeY <= 0f) return;

            bool ceroArriba = p0.y >= p1.y;
            Vector2 sup = ceroArriba ? p0 : p1;
            Vector2 sSup = ceroArriba ? s0 : s1;
            Vector2 inf = ceroArriba ? p1 : p0;
            Vector2 sInf = ceroArriba ? s1 : s0;

            float sep = solapeY * 0.55f;
            sup.y += sep;
            inf.y -= sep;

            // Vuelve a apartar el superior de la tarjeta (nunca puede subir a taparla tras separarse).
            sup = ApartarDeTarjeta(sup, sSup, tarjeta, esquinaTarjeta, medioAncho, medioAlto);

            // Si al bajar el superior vuelve a solapar al inferior, empuja el inferior hacia abajo (o a la derecha).
            float nuevoSolapeX = (sSup.x + sInf.x) * 0.5f + MargenX - Mathf.Abs(sup.x - inf.x);
            float nuevoSolapeY = (sSup.y + sInf.y) * 0.5f + MargenY - Mathf.Abs(sup.y - inf.y);
            if (nuevoSolapeX > 0f && nuevoSolapeY > 0f)
            {
                float mInfY = sInf.y * 0.5f + 24f;
                float pyInf = sup.y - (sSup.y + sInf.y) * 0.5f - MargenY;
                if (pyInf >= -medioAlto + mInfY)
                {
                    inf.y = pyInf;
                }
                else
                {
                    float mInfX = sInf.x * 0.5f + 24f;
                    inf.x = Mathf.Clamp(sup.x + (sSup.x + sInf.x) * 0.5f + MargenX, -medioAncho + mInfX, medioAncho - mInfX);
                }
            }
            inf = ApartarDeTarjeta(inf, sInf, tarjeta, esquinaTarjeta, medioAncho, medioAlto);

            if (ceroArriba) { p0 = sup; p1 = inf; }
            else { p1 = sup; p0 = inf; }
        }

        void AlCambiarEstiloOIdioma(IdiomaJuego _) => AplicarEstilo();
        void AlCambiarEstilo() => AplicarEstilo();

        void AplicarEstilo()
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            Color papel = EstiloPapelTinta.PapelBase(alto);
            Color tinta = EstiloPapelTinta.TintaPrincipal(alto);

            for (int i = 0; i < ranuras.Length; i++)
            {
                RanuraGlobo r = ranuras[i];
                if (r == null) continue;
                if (r.Fondo) r.Fondo.color = papel;
                if (r.Texto) r.Texto.color = tinta;
                if (r.Activo) ActualizarTextoYTamano(r);
            }
        }

        void ActualizarTextoYTamano(RanuraGlobo r)
        {
            if (r == null || !r.Texto || !r.Rect) return;
            float escala = OpcionesDelJuego.EscalaTexto;
            int tamFuente = Mathf.RoundToInt(23f * escala);
            r.Texto.fontSize = Mathf.Max(20, tamFuente);
            r.Texto.text = TextosDelJuego.Obtener(r.ClaveTexto);

            float anchoMax = Mathf.Clamp(380f * escala, 320f, 580f);
            var gen = new TextGenerator();
            float ppu = Mathf.Max(0.01f, r.Texto.pixelsPerUnit);
            float anchoTexto = gen.GetPreferredWidth(r.Texto.text, r.Texto.GetGenerationSettings(Vector2.zero)) / ppu;
            float prefW = Mathf.Clamp(Mathf.Ceil(anchoTexto) + 62f, 200f, anchoMax);
            float anchoInterior = Mathf.Max(80f, prefW - 52f);
            float altoTexto = gen.GetPreferredHeight(r.Texto.text, r.Texto.GetGenerationSettings(new Vector2(anchoInterior, 0f))) / ppu;
            float prefH = Mathf.Clamp(Mathf.Ceil(altoTexto) + 44f, 66f, Mathf.Round(280f * escala));
            r.Rect.sizeDelta = new Vector2(prefW, prefH);
        }
    }
}
