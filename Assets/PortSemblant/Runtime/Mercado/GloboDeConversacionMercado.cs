using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.UI;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Globo de papel único (máximo 1 a la vez) para las conversaciones de los recovecos.
    /// Letra oscura y cuerpo igual o mayor al título de TarjetaDeObjetivo (1600x900), rabillo apuntando
    /// hacia quien habla, máximo tres renglones, distinción clara entre hablante A y B, siempre dentro
    /// de pantalla y sin tapar a la figura ni rebasar 9 m.
    /// </summary>
    [DefaultExecutionOrder(650)]
    public sealed class GloboDeConversacionMercado : MonoBehaviour
    {
        public const float DistanciaMaximaVisible = LogicaConversacion.DistanciaSilencio;
        public const int TamanoFuenteBase = 26; // >= 24 px del título de TarjetaDeObjetivo en la misma resolución 1600x900
        public const int MaximoRenglones = 3;

        static readonly Vector3[] Esquinas = new Vector3[4];
        static readonly Vector3[] PtsFiguraBuffer = new Vector3[4];
        static readonly Vector2[] CandidatosBuffer = new Vector2[16];
        static Sprite spriteRabillo;
        static Sprite spriteBordePapel;
        static bool ganchoSalidaRegistrado;

        static void AsegurarGanchoSalida()
        {
            if (ganchoSalidaRegistrado) return;
            ganchoSalidaRegistrado = true;
            Application.quitting += LiberarCacheEstatica;
        }

        public static void LiberarCacheEstatica()
        {
            if (spriteRabillo)
            {
                Texture2D tex = spriteRabillo.texture;
                if (Application.isPlaying)
                {
                    Destroy(spriteRabillo);
                    if (tex) Destroy(tex);
                }
                else
                {
                    DestroyImmediate(spriteRabillo);
                    if (tex) DestroyImmediate(tex);
                }
                spriteRabillo = null;
            }
            spriteBordePapel = null;
        }

        Canvas lienzo;
        RectTransform rectLienzo;
        GameObject hoja;
        RectTransform rectHoja;
        Image bordeTinta;
        Image fondo;
        Image marcaVoz;
        RectTransform rectMarcaVoz;
        Image rabillo;
        RectTransform rectRabillo;
        Text texto;

        string claveActual = string.Empty;
        Transform anclaActual;
        Vector3 offsetMundo = new(0f, 1.94f, 0f);
        bool hablanteEsB;
        bool activo;
        int renglonesActuales;

        Camera ultimaCamara;
        Transform ultimaFigura;
        RectTransform ultimaTarjeta;
        bool ocultoPorInterfaz;

        string claveMedida;
        float anchoLienzoMedido;
        float escalaMedida;
        IdiomaJuego idiomaMedido;
        int tamFuenteMedido;
        int renglonesMedidos;
        Vector2 tamanoBaseMedido;
        bool medidaValida;

        public bool Visible => activo && hoja && hoja.activeSelf;
        public string ClaveActual => activo ? claveActual : string.Empty;
        public string TextoActual => Visible && texto ? texto.text : string.Empty;
        public int TamanoFuenteActual => texto ? texto.fontSize : 0;
        public int RenglonesActuales => Visible ? renglonesActuales : 0;
        public bool RabilloVisible => Visible && rabillo && rabillo.gameObject.activeSelf;
        public bool HablanteActualEsB => hablanteEsB;
        public Color ColorTextoActual => texto ? texto.color : Color.clear;

        public void Configurar()
        {
            ConstruirLienzo();
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;
            OpcionesDelJuego.AlCambiar += AplicarEstilo;
            AplicarEstilo();
        }

        void OnDestroy()
        {
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            OpcionesDelJuego.AlCambiar -= AplicarEstilo;
        }

        void ConstruirLienzo()
        {
            var goLienzo = new GameObject("LienzoGloboConversacion");
            goLienzo.transform.SetParent(transform, false);

            lienzo = goLienzo.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 26;

            var scaler = goLienzo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            rectLienzo = goLienzo.GetComponent<RectTransform>();

            // Contenedor raíz del globo (sin Image propia para controlar el orden de capas: borde -> rabillo -> papel -> marca -> texto).
            hoja = new GameObject("GloboConversacion", typeof(RectTransform));
            hoja.transform.SetParent(goLienzo.transform, false);

            rectHoja = hoja.GetComponent<RectTransform>();
            rectHoja.anchorMin = new Vector2(0.5f, 0.5f);
            rectHoja.anchorMax = new Vector2(0.5f, 0.5f);
            rectHoja.pivot = new Vector2(0.5f, 0.5f);
            rectHoja.sizeDelta = new Vector2(440f, 92f);

            // Capa 0: halo fino de tinta bajo el borde rasgado para destacar sobre muros y cielos claros.
            var bordeGo = new GameObject("BordeTintaGlobo");
            bordeGo.transform.SetParent(hoja.transform, false);
            var rtBorde = bordeGo.AddComponent<RectTransform>();
            rtBorde.anchorMin = Vector2.zero;
            rtBorde.anchorMax = Vector2.one;
            rtBorde.offsetMin = new Vector2(-4f, -4f);
            rtBorde.offsetMax = new Vector2(4f, 4f);
            bordeTinta = bordeGo.AddComponent<Image>();
            bordeTinta.sprite = SpriteBordePapel();
            bordeTinta.type = Image.Type.Sliced;
            bordeTinta.raycastTarget = false;

            // Capa 1: rabillo de papel con contorno de tinta orientado hacia la cabeza de quien habla (base fundida bajo el papel).
            var rabGo = new GameObject("RabilloGlobo");
            rabGo.transform.SetParent(hoja.transform, false);
            rectRabillo = rabGo.AddComponent<RectTransform>();
            rectRabillo.anchorMin = rectRabillo.anchorMax = new Vector2(0.5f, 0.5f);
            rectRabillo.pivot = new Vector2(0.5f, 0.85f);
            rectRabillo.sizeDelta = new Vector2(32f, 30f);
            rabillo = rabGo.AddComponent<Image>();
            rabillo.sprite = SpriteRabillo();
            rabillo.raycastTarget = false;

            // Capa 2: hoja de papel rasgado principal (cubre el interior del borde y la costura del rabillo).
            GameObject papelGo = EstiloPapelTinta.CrearHoja(hoja.transform, "PapelFondo", new Vector2(440f, 92f));
            var rtPapel = papelGo.GetComponent<RectTransform>();
            rtPapel.anchorMin = Vector2.zero;
            rtPapel.anchorMax = Vector2.one;
            rtPapel.offsetMin = Vector2.zero;
            rtPapel.offsetMax = Vector2.zero;
            fondo = papelGo.GetComponent<Image>();
            fondo.raycastTarget = false;

            // Capa 3: trazo vertical de pincel en el borde izquierdo (voz A) o derecho (voz B) para distinguir al instante.
            var marcaGo = new GameObject("MarcaVoz");
            marcaGo.transform.SetParent(hoja.transform, false);
            rectMarcaVoz = marcaGo.AddComponent<RectTransform>();
            rectMarcaVoz.anchorMin = new Vector2(0f, 0.16f);
            rectMarcaVoz.anchorMax = new Vector2(0f, 0.84f);
            rectMarcaVoz.pivot = new Vector2(0f, 0.5f);
            rectMarcaVoz.anchoredPosition = new Vector2(12f, 0f);
            rectMarcaVoz.sizeDelta = new Vector2(7f, 0f);
            marcaVoz = marcaGo.AddComponent<Image>();
            marcaVoz.sprite = EstiloPapelTinta.SpriteTrazoFoco();
            marcaVoz.raycastTarget = false;

            var txtGo = new GameObject("Texto");
            txtGo.transform.SetParent(hoja.transform, false);
            var rtTxt = txtGo.AddComponent<RectTransform>();
            rtTxt.anchorMin = Vector2.zero;
            rtTxt.anchorMax = Vector2.one;
            rtTxt.offsetMin = new Vector2(24f, 14f);
            rtTxt.offsetMax = new Vector2(-24f, -14f);

            texto = txtGo.AddComponent<Text>();
            texto.font = EstiloPapelTinta.Fuente;
            texto.fontStyle = FontStyle.Bold;
            texto.lineSpacing = 1.06f;
            texto.alignment = TextAnchor.MiddleCenter;
            texto.horizontalOverflow = HorizontalWrapMode.Wrap;
            texto.verticalOverflow = VerticalWrapMode.Overflow;
            texto.raycastTarget = false;

            hoja.SetActive(false);
            enabled = false;
        }

        public void Mostrar(string claveTexto, Transform anclaHablante, Vector3 offset, bool esHablanteB = false)
        {
            if (string.IsNullOrWhiteSpace(claveTexto) || !anclaHablante)
            {
                Ocultar();
                return;
            }

            bool cambioTexto = !string.Equals(claveActual, claveTexto, System.StringComparison.Ordinal);
            bool cambioVoz = hablanteEsB != esHablanteB;
            claveActual = claveTexto;
            anclaActual = anclaHablante;
            offsetMundo = offset;
            hablanteEsB = esHablanteB;
            activo = true;
            enabled = true;

            if (cambioVoz) AplicarEstiloVoz();
            if (cambioTexto || cambioVoz) ActualizarTextoYTamano();
        }

        public void Ocultar()
        {
            activo = false;
            enabled = false;
            claveActual = string.Empty;
            anclaActual = null;
            renglonesActuales = 0;
            medidaValida = false;
            if (hoja && hoja.activeSelf) hoja.SetActive(false);
        }

        public bool IntentarObtenerRectEnLienzo(out Rect rect)
        {
            rect = default;
            if (!Visible || !rectHoja) return false;
            if (ultimaCamara && ultimaFigura) Posicionar();
            if (!Visible) return false;
            Vector2 p = rectHoja.anchoredPosition;
            Vector2 s = rectHoja.sizeDelta;
            rect = new Rect(p.x - s.x * 0.5f, p.y - s.y * 0.5f, s.x, s.y);
            return true;
        }

        public bool IntentarObtenerRectLienzoTotal(out Rect rect)
        {
            rect = default;
            if (!rectLienzo) return false;
            Vector2 tam = rectLienzo.rect.size;
            if (tam.x < 10f || tam.y < 10f) tam = new Vector2(1600f, 900f);
            rect = new Rect(-tam.x * 0.5f, -tam.y * 0.5f, tam.x, tam.y);
            return true;
        }

        public bool IntentarObtenerRectFiguraEnLienzo(Camera camara, Transform figura, out Rect rect)
        {
            rect = default;
            if (!camara || !figura || !rectLienzo) return false;
            Vector2 tamLienzo = rectLienzo.rect.size;
            if (tamLienzo.x < 10f || tamLienzo.y < 10f) tamLienzo = new Vector2(1600f, 900f);

            Vector3 pies = figura.position;
            Vector3 cabeza = pies + Vector3.up * 1.82f;
            Vector3 lado = camara.transform.right * 0.26f;
            PtsFiguraBuffer[0] = pies - lado;
            PtsFiguraBuffer[1] = pies + lado;
            PtsFiguraBuffer[2] = cabeza - lado;
            PtsFiguraBuffer[3] = cabeza + lado;

            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            bool algunoDelante = false;
            for (int i = 0; i < PtsFiguraBuffer.Length; i++)
            {
                Vector3 vp = camara.WorldToViewportPoint(PtsFiguraBuffer[i]);
                if (vp.z <= 0.1f) continue;
                algunoDelante = true;
                float lx = (vp.x - 0.5f) * tamLienzo.x;
                float ly = (vp.y - 0.5f) * tamLienzo.y;
                if (lx < minX) minX = lx;
                if (lx > maxX) maxX = lx;
                if (ly < minY) minY = ly;
                if (ly > maxY) maxY = ly;
            }
            if (!algunoDelante) return false;
            rect = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        int fotogramaPosicionado = -1;
        Vector3 ultimaCamPos;
        Quaternion ultimaCamRot;

        public void Actualizar(
            Camera camara,
            Transform figura,
            bool ocultarPorInterfazOJuego,
            RectTransform tarjeta = null)
        {
            ultimaCamara = camara;
            ultimaFigura = figura;
            ultimaTarjeta = tarjeta;
            ocultoPorInterfaz = ocultarPorInterfazOJuego;
            Posicionar();
            fotogramaPosicionado = Time.frameCount;
            if (camara)
            {
                ultimaCamPos = camara.transform.position;
                ultimaCamRot = camara.transform.rotation;
            }
        }

        void LateUpdate()
        {
            if (!activo)
            {
                enabled = false;
                return;
            }
            if (fotogramaPosicionado == Time.frameCount && ultimaCamara &&
                ultimaCamara.transform.position == ultimaCamPos &&
                ultimaCamara.transform.rotation == ultimaCamRot)
                return;
            Posicionar();
        }

        void Posicionar()
        {
            if (!hoja || !rectLienzo) return;

            Camera camara = ultimaCamara;
            Transform figura = ultimaFigura;
            RectTransform tarjeta = ultimaTarjeta;

            if (!activo || ocultoPorInterfaz || !camara || !anclaActual)
            {
                if (hoja.activeSelf) hoja.SetActive(false);
                return;
            }

            if (figura)
            {
                float distFig = Vector2.Distance(
                    new Vector2(figura.position.x, figura.position.z),
                    new Vector2(anclaActual.position.x, anclaActual.position.z));
                if (distFig > DistanciaMaximaVisible)
                {
                    if (hoja.activeSelf) hoja.SetActive(false);
                    return;
                }
            }

            Vector3 mundo = anclaActual.position + offsetMundo;
            Vector3 vp = camara.WorldToViewportPoint(mundo);
            if (vp.z <= 0.1f || vp.z > 24f)
            {
                if (hoja.activeSelf) hoja.SetActive(false);
                return;
            }

            if (!hoja.activeSelf) hoja.SetActive(true);

            Vector2 tamLienzo = rectLienzo.rect.size;
            if (tamLienzo.x < 10f || tamLienzo.y < 10f) tamLienzo = new Vector2(1600f, 900f);
            float medioAncho = tamLienzo.x * 0.5f;
            float medioAlto = tamLienzo.y * 0.5f;

            // Recalcula tamaño óptimo para 1..3 renglones dentro de la resolución real del lienzo.
            ActualizarTextoYTamano(tamLienzo.x);
            Vector2 tam = rectHoja.sizeDelta;

            Vector3 cabezaMundo = anclaActual.position + Vector3.up * Mathf.Max(1.15f, offsetMundo.y - 0.28f);
            Vector3 vpCab = camara.WorldToViewportPoint(cabezaMundo);
            Vector2 posCabeza = new((vpCab.x - 0.5f) * tamLienzo.x, (vpCab.y - 0.5f) * tamLienzo.y);

            float px = (vp.x - 0.5f) * tamLienzo.x + (hablanteEsB ? 18f : -18f);
            float py = (vp.y - 0.5f) * tamLienzo.y + tam.y * 0.5f + 22f;
            Vector2 pos = AcotarEnPantalla(new Vector2(px, py), tam, medioAncho, medioAlto);

            Vector2 esquinaTarjeta = EsquinaInferiorDerecha(tarjeta);
            pos = ApartarDeTarjeta(pos, tam, tarjeta, esquinaTarjeta, medioAncho, medioAlto);

            if (IntentarObtenerRectFiguraEnLienzo(camara, figura, out Rect rectFig))
                pos = ApartarDeFigura(pos, ref tam, rectFig, tarjeta, esquinaTarjeta, medioAncho, medioAlto);

            rectHoja.anchoredPosition = pos;
            OrientarRabilloHacia(pos, tam, posCabeza);
        }

        void OrientarRabilloHacia(Vector2 posGlobo, Vector2 tam, Vector2 posCabeza)
        {
            if (!rectRabillo || !rabillo) return;
            Vector2 rel = posCabeza - posGlobo;
            if (rel.sqrMagnitude < 4f) rel = Vector2.down * 40f;

            float hw = Mathf.Max(20f, tam.x * 0.5f - 28f);
            float hh = Mathf.Max(16f, tam.y * 0.5f - 6f);

            // Ancla el rabillo sobre el borde del globo más cercano al hablante.
            Vector2 anclaLocal;
            float anguloPunta;
            if (Mathf.Abs(rel.y) * hw >= Mathf.Abs(rel.x) * hh * 0.55f)
            {
                bool abajo = rel.y <= 0f;
                float bx = Mathf.Clamp(rel.x * 0.55f, -hw * 0.72f, hw * 0.72f);
                anclaLocal = new Vector2(bx, abajo ? -hh : hh);
                Vector2 dir = (rel - anclaLocal).normalized;
                // El sprite del rabillo apunta hacia abajo (-Y) en rotación 0.
                anguloPunta = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
                anguloPunta = abajo
                    ? Mathf.Clamp(Mathf.DeltaAngle(0f, anguloPunta), -42f, 42f)
                    : 180f + Mathf.Clamp(Mathf.DeltaAngle(180f, anguloPunta), -42f, 42f);
            }
            else
            {
                bool derecha = rel.x >= 0f;
                float by = Mathf.Clamp(rel.y * 0.45f, -hh * 0.55f, hh * 0.55f);
                anclaLocal = new Vector2(derecha ? (tam.x * 0.5f - 6f) : -(tam.x * 0.5f - 6f), by);
                anguloPunta = derecha ? 90f : -90f;
            }

            rectRabillo.anchoredPosition = anclaLocal;
            rectRabillo.localRotation = Quaternion.Euler(0f, 0f, anguloPunta);
            rabillo.gameObject.SetActive(true);
        }

        Vector2 EsquinaInferiorDerecha(RectTransform tarjeta)
        {
            if (!tarjeta) return Vector2.zero;
            tarjeta.GetWorldCorners(Esquinas);
            return rectLienzo.InverseTransformPoint(Esquinas[3]);
        }

        static Vector2 AcotarEnPantalla(Vector2 p, Vector2 tam, float medioAncho, float medioAlto)
        {
            float mX = tam.x * 0.5f + 18f;
            float mY = tam.y * 0.5f + 22f;
            return new Vector2(
                Mathf.Clamp(p.x, -medioAncho + mX, medioAncho - mX),
                Mathf.Clamp(p.y, -medioAlto + mY, medioAlto - mY));
        }

        static Vector2 ApartarDeTarjeta(
            Vector2 p, Vector2 tam, RectTransform tarjeta, Vector2 esquinaTarjeta, float medioAncho, float medioAlto)
        {
            p = AcotarEnPantalla(p, tam, medioAncho, medioAlto);
            if (!tarjeta) return p;

            const float Margen = 14f;
            bool invadeX = p.x - tam.x * 0.5f < esquinaTarjeta.x + Margen;
            bool invadeY = p.y + tam.y * 0.5f > esquinaTarjeta.y - Margen;
            if (invadeX && invadeY)
            {
                float pyBajo = esquinaTarjeta.y - Margen - tam.y * 0.5f;
                if (pyBajo >= -medioAlto + tam.y * 0.5f + 22f)
                    p.y = pyBajo;
                else
                    p.x = Mathf.Clamp(esquinaTarjeta.x + Margen + tam.x * 0.5f, -medioAncho + tam.x * 0.5f + 18f, medioAncho - tam.x * 0.5f - 18f);
            }
            return p;
        }

        Vector2 ApartarDeFigura(
            Vector2 p, ref Vector2 tam, Rect fig, RectTransform tarjeta, Vector2 esquinaTarjeta, float medioAncho, float medioAlto)
        {
            const float Margen = 14f;
            const float MargenRabillo = 28f;
            Rect figExp = Rect.MinMaxRect(fig.xMin - Margen, fig.yMin - Margen, fig.xMax + Margen, fig.yMax + Margen + MargenRabillo);
            Rect globo = new(p.x - tam.x * 0.5f, p.y - tam.y * 0.5f, tam.x, tam.y);
            if (!globo.Overlaps(figExp)) return p;

            if (IntentarPosicionarFuera(p, tam, figExp, tarjeta, esquinaTarjeta, medioAncho, medioAlto, out Vector2 libre))
                return libre;

            float libreDer = (medioAncho - 18f) - figExp.xMax - 10f;
            float libreIzq = figExp.xMin - (-medioAncho + 18f) - 10f;
            float anchoDisp = Mathf.Max(libreDer, libreIzq);
            if (anchoDisp >= 180f && anchoDisp < tam.x - 4f && texto && rectHoja)
            {
                float nuevoAncho = Mathf.Floor(anchoDisp);
                int tamPrev = texto.fontSize;
                int minPermitido = Mathf.Max(24, Mathf.RoundToInt(24f * OpcionesDelJuego.EscalaTexto));
                int lin = ContarRenglones(nuevoAncho - 48f);
                if (lin > MaximoRenglones && texto.fontSize > minPermitido)
                {
                    texto.fontSize = minPermitido;
                    lin = ContarRenglones(nuevoAncho - 48f);
                }
                if (lin <= MaximoRenglones)
                {
                    MedirYAjustarAlto(nuevoAncho);
                    tam = rectHoja.sizeDelta;
                    if (IntentarPosicionarFuera(p, tam, figExp, tarjeta, esquinaTarjeta, medioAncho, medioAlto, out Vector2 libreEstrecho))
                        return libreEstrecho;
                }
                texto.fontSize = tamPrev;
            }

            return MejorCandidatoMinimoSolape(p, tam, figExp, tarjeta, esquinaTarjeta, medioAncho, medioAlto);
        }

        static bool IntentarPosicionarFuera(
            Vector2 p, Vector2 tam, Rect figExp, RectTransform tarjeta, Vector2 esquinaTarjeta, float medioAncho, float medioAlto, out Vector2 resultado)
        {
            Vector2[] candidatos = ConstruirCandidatos(p, tam, figExp, medioAncho, medioAlto);
            for (int i = 0; i < candidatos.Length; i++)
            {
                Vector2 c = ApartarDeTarjeta(candidatos[i], tam, tarjeta, esquinaTarjeta, medioAncho, medioAlto);
                Rect rc = new(c.x - tam.x * 0.5f, c.y - tam.y * 0.5f, tam.x, tam.y);
                if (!rc.Overlaps(figExp))
                {
                    resultado = c;
                    return true;
                }
            }
            resultado = p;
            return false;
        }

        static Vector2 MejorCandidatoMinimoSolape(
            Vector2 p, Vector2 tam, Rect figExp, RectTransform tarjeta, Vector2 esquinaTarjeta, float medioAncho, float medioAlto)
        {
            Vector2[] candidatos = ConstruirCandidatos(p, tam, figExp, medioAncho, medioAlto);
            Vector2 mejor = p;
            float menorSolape = float.PositiveInfinity;
            for (int i = 0; i < candidatos.Length; i++)
            {
                Vector2 c = ApartarDeTarjeta(candidatos[i], tam, tarjeta, esquinaTarjeta, medioAncho, medioAlto);
                Rect rc = new(c.x - tam.x * 0.5f, c.y - tam.y * 0.5f, tam.x, tam.y);
                float ox = Mathf.Max(0f, Mathf.Min(rc.xMax, figExp.xMax) - Mathf.Max(rc.xMin, figExp.xMin));
                float oy = Mathf.Max(0f, Mathf.Min(rc.yMax, figExp.yMax) - Mathf.Max(rc.yMin, figExp.yMin));
                float area = ox * oy;
                if (area < menorSolape) { menorSolape = area; mejor = c; }
            }
            return mejor;
        }

        static Vector2[] ConstruirCandidatos(Vector2 p, Vector2 tam, Rect figExp, float medioAncho, float medioAlto)
        {
            float mX = tam.x * 0.5f + 18f;
            float mY = tam.y * 0.5f + 22f;
            CandidatosBuffer[0] = new Vector2(p.x, figExp.yMax + tam.y * 0.5f + 6f);
            CandidatosBuffer[1] = new Vector2(figExp.xMax + tam.x * 0.5f + 4f, p.y);
            CandidatosBuffer[2] = new Vector2(figExp.xMin - tam.x * 0.5f - 4f, p.y);
            CandidatosBuffer[3] = new Vector2(p.x, figExp.yMin - tam.y * 0.5f - 6f);
            CandidatosBuffer[4] = new Vector2(medioAncho - mX, figExp.yMax + tam.y * 0.5f + 6f);
            CandidatosBuffer[5] = new Vector2(-medioAncho + mX, figExp.yMax + tam.y * 0.5f + 6f);
            CandidatosBuffer[6] = new Vector2(0f, medioAlto - mY);
            CandidatosBuffer[7] = new Vector2(0f, -medioAlto + mY);
            CandidatosBuffer[8] = new Vector2(figExp.xMax + tam.x * 0.5f + 4f, medioAlto - mY);
            CandidatosBuffer[9] = new Vector2(figExp.xMax + tam.x * 0.5f + 4f, -medioAlto + mY);
            CandidatosBuffer[10] = new Vector2(figExp.xMin - tam.x * 0.5f - 4f, -medioAlto + mY);
            CandidatosBuffer[11] = new Vector2(medioAncho - mX, medioAlto - mY);
            CandidatosBuffer[12] = new Vector2(medioAncho - mX, 0f);
            CandidatosBuffer[13] = new Vector2(medioAncho - mX, -medioAlto + mY);
            CandidatosBuffer[14] = new Vector2(-medioAncho + mX, -medioAlto + mY);
            CandidatosBuffer[15] = new Vector2(-medioAncho + mX, 0f);
            return CandidatosBuffer;
        }

        void AlCambiarIdioma(IdiomaJuego _) => AplicarEstilo();

        void AplicarEstilo()
        {
            medidaValida = false;
            AplicarEstiloVoz();
            if (activo) ActualizarTextoYTamano();
        }

        void AplicarEstiloVoz()
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            Color papelA = alto ? new Color(0.99f, 0.985f, 0.965f, 0.99f) : new Color(0.982f, 0.968f, 0.932f, 0.985f);
            Color papelB = alto ? new Color(0.955f, 0.972f, 0.985f, 0.99f) : new Color(0.936f, 0.954f, 0.958f, 0.985f);
            Color papel = hablanteEsB ? papelB : papelA;

            if (fondo) fondo.color = papel;
            if (rabillo) rabillo.color = papel;
            if (bordeTinta) bordeTinta.color = alto
                ? new Color(0.02f, 0.02f, 0.03f, 0.90f)
                : new Color(0.09f, 0.085f, 0.095f, 0.62f);

            if (texto)
            {
                texto.color = alto
                    ? new Color(0.01f, 0.01f, 0.015f, 1f)
                    : new Color(0.045f, 0.045f, 0.06f, 1f);
                texto.fontStyle = FontStyle.Bold;
            }

            if (marcaVoz && rectMarcaVoz)
            {
                marcaVoz.color = hablanteEsB
                    ? (alto ? new Color(0.06f, 0.16f, 0.28f, 1f) : new Color(0.14f, 0.30f, 0.42f, 0.92f))
                    : (alto ? new Color(0.32f, 0.08f, 0.06f, 1f) : new Color(0.46f, 0.17f, 0.12f, 0.92f));
                if (hablanteEsB)
                {
                    rectMarcaVoz.anchorMin = new Vector2(1f, 0.16f);
                    rectMarcaVoz.anchorMax = new Vector2(1f, 0.84f);
                    rectMarcaVoz.pivot = new Vector2(1f, 0.5f);
                    rectMarcaVoz.anchoredPosition = new Vector2(-12f, 0f);
                }
                else
                {
                    rectMarcaVoz.anchorMin = new Vector2(0f, 0.16f);
                    rectMarcaVoz.anchorMax = new Vector2(0f, 0.84f);
                    rectMarcaVoz.pivot = new Vector2(0f, 0.5f);
                    rectMarcaVoz.anchoredPosition = new Vector2(12f, 0f);
                }
            }
        }

        void ActualizarTextoYTamano(float anchoLienzo = 1600f)
        {
            if (!texto || !rectHoja) return;
            float escala = OpcionesDelJuego.EscalaTexto;
            IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
            if (medidaValida
                && idioma == idiomaMedido
                && Mathf.Approximately(escala, escalaMedida)
                && Mathf.Abs(anchoLienzo - anchoLienzoMedido) < 1f
                && string.Equals(claveActual, claveMedida, System.StringComparison.Ordinal))
            {
                if (texto.fontSize != tamFuenteMedido) texto.fontSize = tamFuenteMedido;
                renglonesActuales = renglonesMedidos;
                rectHoja.sizeDelta = tamanoBaseMedido;
                return;
            }

            int tamFuente = Mathf.Max(24, Mathf.RoundToInt(TamanoFuenteBase * escala));
            texto.fontSize = tamFuente;
            texto.text = TextosDelJuego.Obtener(claveActual);

            float maxAnchoPermitido = Mathf.Clamp(anchoLienzo - 72f, 440f, 920f * escala);
            float anchoBase = Mathf.Clamp(texto.preferredWidth + 62f, 220f, Mathf.Min(540f * escala, maxAnchoPermitido));

            // Ensancha el globo lo necesario para garantizar un máximo de 3 renglones.
            float anchoElegido = anchoBase;
            int lineas = ContarRenglones(anchoElegido - 48f);
            while (lineas > MaximoRenglones && anchoElegido < maxAnchoPermitido - 2f)
            {
                anchoElegido = Mathf.Min(maxAnchoPermitido, anchoElegido + 48f);
                lineas = ContarRenglones(anchoElegido - 48f);
            }

            MedirYAjustarAlto(anchoElegido);
            claveMedida = claveActual;
            anchoLienzoMedido = anchoLienzo;
            escalaMedida = escala;
            idiomaMedido = idioma;
            tamFuenteMedido = tamFuente;
            renglonesMedidos = renglonesActuales;
            tamanoBaseMedido = rectHoja.sizeDelta;
            medidaValida = true;
        }

        void MedirYAjustarAlto(float anchoHoja)
        {
            if (!texto || !rectHoja) return;
            float anchoInterno = Mathf.Max(100f, anchoHoja - 48f);
            var settings = texto.GetGenerationSettings(new Vector2(anchoInterno, 0f));
            settings.scaleFactor = 1f;
            float altoTexto = texto.cachedTextGenerator.GetPreferredHeight(texto.text, settings);
            renglonesActuales = Mathf.Max(1, texto.cachedTextGenerator.lineCount);
            float prefH = Mathf.Clamp(altoTexto + 34f, 70f, 260f);
            rectHoja.sizeDelta = new Vector2(anchoHoja, prefH);
        }

        int ContarRenglones(float anchoInterno)
        {
            if (!texto) return 1;
            var settings = texto.GetGenerationSettings(new Vector2(Mathf.Max(100f, anchoInterno), 0f));
            settings.scaleFactor = 1f;
            texto.cachedTextGenerator.Populate(texto.text, settings);
            return Mathf.Max(1, texto.cachedTextGenerator.lineCount);
        }

        static Sprite SpriteRabillo()
        {
            if (spriteRabillo) return spriteRabillo;
            AsegurarGanchoSalida();
            const int W = 64, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "UI_RabilloGlobo",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color[W * H];
            // Triángulo rasgado con base arriba (y = H-1) y punta abajo (x = W/2, y = 4), con contorno de tinta en los lados.
            for (int y = 0; y < H; y++)
            {
                float ny = (float)y / (H - 1); // 0 abajo (punta), 1 arriba (base)
                float medio = Mathf.Lerp(0.02f, 0.44f, Mathf.Pow(ny, 0.92f));
                for (int x = 0; x < W; x++)
                {
                    float nx = (float)x / (W - 1) - 0.5f;
                    float pulso = (Mathf.PerlinNoise(ny * 8f + 2.1f, x * 0.12f) - 0.5f) * 0.045f;
                    float dist = medio - Mathf.Abs(nx) + pulso;
                    if (ny < 0.05f) dist -= (0.05f - ny) * 2.0f;
                    float alfa = Mathf.SmoothStep(0f, 1f, dist / 0.055f);
                    // Contorno oscuro en los dos filos del rabillo (no en la base superior que se funde con la hoja).
                    float esBorde = (1f - Mathf.SmoothStep(0.03f, 0.11f, dist)) * (1f - Mathf.SmoothStep(0.78f, 0.96f, ny));
                    float v = Mathf.Lerp(0.985f, 0.12f, esBorde * 0.85f);
                    pix[y * W + x] = new Color(v, v, v, alfa);
                }
            }
            tex.SetPixels(pix);
            tex.Apply();
            spriteRabillo = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.85f), 100f);
            spriteRabillo.hideFlags = HideFlags.HideAndDontSave;
            return spriteRabillo;
        }

        static Sprite SpriteBordePapel()
        {
            if (spriteBordePapel) return spriteBordePapel;
            spriteBordePapel = EstiloPapelTinta.SpriteHojaPapel();
            return spriteBordePapel;
        }
    }
}
