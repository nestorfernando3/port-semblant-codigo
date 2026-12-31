using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.UI;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Globo de papel dedicado para la respuesta inmediata de quien vende al colgar una hoja equivocada.
    /// Comparte resolución de referencia con <see cref="TarjetaDeObjetivo"/> (1600x900) y garantiza tamaño de letra
    /// al menos igual al de la tarjeta en Normal (>= 24 px), rabillo hacia la cabeza de quien habla, cercanía
    /// (< 25 % de la altura de pantalla) en la mitad central y cero solapamientos con quien habla, el oficio
    /// señalado, la tarjeta de objetivo o los bordes de pantalla en los tres tamaños de letra.
    /// </summary>
    [DefaultExecutionOrder(655)]
    public sealed class GloboRespuestaVendedor : MonoBehaviour
    {
        public const int TamanoFuenteBase = 26; // >= 24 px del título de TarjetaDeObjetivo a 1600x900 en Normal
        public const float MargenBordeX = 18f;
        public const float MargenBordeY = 20f;
        public const float MargenObstaculo = 12f;

        static readonly Vector3[] Esquinas = new Vector3[4];
        static readonly Vector2[] Candidatos = new Vector2[20];
        static Sprite spriteRabillo;
        static Sprite spriteBordePapel;
        static bool ganchoSalidaRegistrado;

        readonly Vector3[] bufferPuntos4 = new Vector3[4];
        readonly TextGenerator generadorTexto = new();

        Canvas lienzo;
        RectTransform rectLienzo;
        GameObject hoja;
        RectTransform rectHoja;
        Image bordeTinta;
        Image fondo;
        Image rabillo;
        RectTransform rectRabillo;
        Text texto;

        string claveActual = string.Empty;
        Transform anclaCabeza;
        Vector3 offsetCabeza;
        RespuestaVendedorMercado vendedorActual;
        Transform puntoOficioActual;
        float radioOficioActual = 0.65f;
        bool activo;
        bool ocultoPorInterfaz;

        Camera ultimaCamara;
        RectTransform ultimaTarjeta;
        RectTransform ultimoAvisoAccion;
        Transform ultimaFigura;

        string claveMedida;
        float anchoLienzoMedido;
        float escalaMedida;
        IdiomaJuego idiomaMedido;
        bool medidaValida;

        Vector2 ultimaPosCabezaLienzo;
        bool tieneCabezaEnPantalla;
        float ultimaDistanciaCabezaNorm = 1f;

        public bool Visible => activo && hoja && hoja.activeSelf;
        public string ClaveActual => activo ? claveActual : string.Empty;
        public string TextoActual => Visible && texto ? texto.text : string.Empty;
        public int TamanoFuenteActual => texto ? texto.fontSize : 0;
        public bool RabilloVisible => Visible && rabillo && rabillo.gameObject.activeSelf;
        public float DistanciaACabezaNormalizada => ultimaDistanciaCabezaNorm;
        public Vector2 PosicionCabezaLienzo => ultimaPosCabezaLienzo;

        public void Configurar()
        {
            if (lienzo) return;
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
            var goLienzo = new GameObject("LienzoGloboRespuestaVendedor");
            goLienzo.transform.SetParent(transform, false);

            lienzo = goLienzo.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 41;

            var scaler = goLienzo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            rectLienzo = goLienzo.GetComponent<RectTransform>();

            hoja = new GameObject("GloboRespuesta", typeof(RectTransform));
            hoja.transform.SetParent(goLienzo.transform, false);
            rectHoja = hoja.GetComponent<RectTransform>();
            rectHoja.anchorMin = rectHoja.anchorMax = rectHoja.pivot = new Vector2(0.5f, 0.5f);
            rectHoja.sizeDelta = new Vector2(460f, 96f);

            var bordeGo = new GameObject("BordeTinta");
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

            var rabGo = new GameObject("Rabillo");
            rabGo.transform.SetParent(hoja.transform, false);
            rectRabillo = rabGo.AddComponent<RectTransform>();
            rectRabillo.anchorMin = rectRabillo.anchorMax = new Vector2(0.5f, 0.5f);
            rectRabillo.pivot = new Vector2(0.5f, 0.85f);
            rectRabillo.sizeDelta = new Vector2(34f, 32f);
            rabillo = rabGo.AddComponent<Image>();
            rabillo.sprite = SpriteRabillo();
            rabillo.raycastTarget = false;

            GameObject papelGo = EstiloPapelTinta.CrearHoja(hoja.transform, "PapelFondo", new Vector2(460f, 96f));
            var rtPapel = papelGo.GetComponent<RectTransform>();
            rtPapel.anchorMin = Vector2.zero;
            rtPapel.anchorMax = Vector2.one;
            rtPapel.offsetMin = Vector2.zero;
            rtPapel.offsetMax = Vector2.zero;
            fondo = papelGo.GetComponent<Image>();
            fondo.raycastTarget = false;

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
        }

        public void Mostrar(
            string claveTexto,
            RespuestaVendedorMercado vendedor,
            Transform cabezaRespaldo,
            Transform puntoOficio,
            float radioOficio = 0.65f)
        {
            Configurar();
            if (string.IsNullOrWhiteSpace(claveTexto))
            {
                Ocultar();
                return;
            }

            claveActual = claveTexto;
            vendedorActual = vendedor;
            anclaCabeza = vendedor && vendedor.CabezaTransform ? vendedor.CabezaTransform : cabezaRespaldo;
            offsetCabeza = vendedor && vendedor.CabezaTransform ? Vector3.up * 0.14f : Vector3.up * 1.66f;
            puntoOficioActual = puntoOficio;
            radioOficioActual = Mathf.Clamp(radioOficio, 0.30f, 1.30f);
            activo = true;
            enabled = true;
            medidaValida = false;

            ActualizarTextoYTamano(ObtenerTamanoLienzo().x);
            Posicionar();
        }

        public void Ocultar()
        {
            activo = false;
            enabled = false;
            claveActual = string.Empty;
            vendedorActual = null;
            anclaCabeza = null;
            puntoOficioActual = null;
            medidaValida = false;
            tieneCabezaEnPantalla = false;
            ultimaDistanciaCabezaNorm = 1f;
            if (hoja && hoja.activeSelf) hoja.SetActive(false);
        }

        public void FijarContexto(
            Camera camara,
            bool ocultarPorInterfaz,
            RectTransform tarjeta = null,
            RectTransform avisoAccion = null,
            Transform figura = null)
        {
            ultimaCamara = camara;
            ultimaTarjeta = tarjeta;
            ultimoAvisoAccion = avisoAccion;
            ultimaFigura = figura;
            ocultoPorInterfaz = ocultarPorInterfaz;
            if (ocultoPorInterfaz && hoja && hoja.activeSelf)
                hoja.SetActive(false);
        }

        public void Actualizar(
            Camera camara,
            bool ocultarPorInterfaz,
            RectTransform tarjeta = null,
            RectTransform avisoAccion = null,
            Transform figura = null)
        {
            ultimaCamara = camara;
            ultimaTarjeta = tarjeta;
            ultimoAvisoAccion = avisoAccion;
            ultimaFigura = figura;
            ocultoPorInterfaz = ocultarPorInterfaz;
            Posicionar();
        }

        void LateUpdate()
        {
            if (!activo)
            {
                enabled = false;
                return;
            }
            Posicionar();
        }

        public bool IntentarObtenerRectEnLienzo(out Rect rect)
        {
            rect = default;
            if (!Visible || !rectHoja) return false;
            Posicionar();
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
            Vector2 tam = ObtenerTamanoLienzo();
            rect = new Rect(-tam.x * 0.5f, -tam.y * 0.5f, tam.x, tam.y);
            return true;
        }

        public bool IntentarObtenerRectEnViewport(out Rect rectVp)
        {
            rectVp = default;
            if (!IntentarObtenerRectEnLienzo(out Rect r) || !IntentarObtenerRectLienzoTotal(out Rect tot))
                return false;
            float invW = 1f / Mathf.Max(1f, tot.width);
            float invH = 1f / Mathf.Max(1f, tot.height);
            rectVp = Rect.MinMaxRect(
                (r.xMin - tot.xMin) * invW,
                (r.yMin - tot.yMin) * invH,
                (r.xMax - tot.xMin) * invW,
                (r.yMax - tot.yMin) * invH);
            return true;
        }

        public bool IntentarObtenerRectTarjetaEnLienzo(RectTransform tarjeta, out Rect rect)
        {
            rect = default;
            if (!tarjeta || !rectLienzo || !tarjeta.gameObject.activeInHierarchy) return false;
            tarjeta.GetWorldCorners(Esquinas);
            Vector2 min = rectLienzo.InverseTransformPoint(Esquinas[0]);
            Vector2 max = rectLienzo.InverseTransformPoint(Esquinas[2]);
            rect = Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
            return true;
        }

        Vector2 ObtenerTamanoLienzo()
        {
            if (!rectLienzo) return new Vector2(1600f, 900f);
            Vector2 tam = rectLienzo.rect.size;
            return (tam.x >= 10f && tam.y >= 10f) ? tam : new Vector2(1600f, 900f);
        }

        void Posicionar()
        {
            if (!hoja || !rectLienzo) return;
            Camera cam = ultimaCamara ? ultimaCamara : Camera.main;
            if (!activo || ocultoPorInterfaz || !cam)
            {
                if (hoja.activeSelf) hoja.SetActive(false);
                return;
            }

            Vector3 cabezaMundo = ObtenerCabezaMundo();
            Vector3 vpCab = cam.WorldToViewportPoint(cabezaMundo);
            if (vpCab.z <= 0.1f || vpCab.z > 28f)
            {
                tieneCabezaEnPantalla = false;
                if (hoja.activeSelf) hoja.SetActive(false);
                return;
            }

            if (!hoja.activeSelf) hoja.SetActive(true);

            Vector2 tamLienzo = ObtenerTamanoLienzo();
            float medioAncho = tamLienzo.x * 0.5f;
            float medioAlto = tamLienzo.y * 0.5f;

            ActualizarTextoYTamano(tamLienzo.x);
            Vector2 tam = rectHoja.sizeDelta;

            Vector2 posCabeza = new((vpCab.x - 0.5f) * tamLienzo.x, (vpCab.y - 0.5f) * tamLienzo.y);
            ultimaPosCabezaLienzo = posCabeza;
            tieneCabezaEnPantalla = true;

            bool tieneTarjeta = IntentarObtenerRectTarjetaEnLienzo(ultimaTarjeta, out Rect rectTarjeta);
            bool tieneAviso = IntentarObtenerRectTarjetaEnLienzo(ultimoAvisoAccion, out Rect rectAviso);
            bool tieneVendedor = IntentarProyectarRectVendedor(cam, tamLienzo, out Rect rectVendedor);
            if (tieneVendedor)
                rectVendedor.yMax = Mathf.Min(rectVendedor.yMax, posCabeza.y + 30f);
            bool tieneOficio = IntentarProyectarRectOficio(cam, tamLienzo, out Rect rectOficio);
            bool tieneFigura = IntentarProyectarRectFigura(cam, tamLienzo, out Rect rectFigura);

            Vector2 posElegida = ElegirMejorPosicion(
                posCabeza, tam, tamLienzo, medioAncho, medioAlto,
                tieneTarjeta, rectTarjeta,
                tieneAviso, rectAviso,
                tieneVendedor, rectVendedor,
                tieneOficio, rectOficio,
                tieneFigura, rectFigura);

            rectHoja.anchoredPosition = posElegida;
            OrientarRabilloHacia(posElegida, tam, posCabeza);

            // Mide la distancia vertical y euclidiana normalizada a la altura de pantalla (desde el centro del globo a la cabeza).
            ultimaDistanciaCabezaNorm = Vector2.Distance(posElegida, posCabeza) / Mathf.Max(1f, tamLienzo.y);
        }

        Vector3 ObtenerCabezaMundo()
        {
            if (vendedorActual && vendedorActual.CabezaTransform)
                return vendedorActual.CabezaTransform.position + Vector3.up * 0.14f;
            if (anclaCabeza)
                return anclaCabeza.position + offsetCabeza;
            return Vector3.zero;
        }

        bool IntentarProyectarRectVendedor(Camera cam, Vector2 tamLienzo, out Rect rect)
        {
            rect = default;
            if (!vendedorActual) return false;
            return vendedorActual.IntentarProyectarRectEnLienzo(cam, tamLienzo, out rect);
        }

        bool IntentarProyectarRectOficio(Camera cam, Vector2 tamLienzo, out Rect rect)
        {
            rect = default;
            if (!puntoOficioActual) return false;
            Vector3 c = puntoOficioActual.position;
            Vector3 der = cam.transform.right * radioOficioActual;
            Vector3 arr = Vector3.up * (radioOficioActual * 0.85f);
            bufferPuntos4[0] = c - der - arr;
            bufferPuntos4[1] = c + der - arr;
            bufferPuntos4[2] = c - der + arr;
            bufferPuntos4[3] = c + der + arr;

            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            bool ok = false;
            for (int i = 0; i < 4; i++)
            {
                Vector3 vp = cam.WorldToViewportPoint(bufferPuntos4[i]);
                if (vp.z <= 0.1f) continue;
                ok = true;
                float lx = (vp.x - 0.5f) * tamLienzo.x;
                float ly = (vp.y - 0.5f) * tamLienzo.y;
                if (lx < minX) minX = lx;
                if (lx > maxX) maxX = lx;
                if (ly < minY) minY = ly;
                if (ly > maxY) maxY = ly;
            }
            if (!ok) return false;
            rect = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        bool IntentarProyectarRectFigura(Camera cam, Vector2 tamLienzo, out Rect rect)
        {
            rect = default;
            if (!ultimaFigura || !cam) return false;
            Vector3 pies = ultimaFigura.position;
            Vector3 cab = pies + Vector3.up * 1.82f;
            Vector3 der = cam.transform.right * 0.28f;
            bufferPuntos4[0] = pies + Vector3.up * 0.65f - der;
            bufferPuntos4[1] = pies + Vector3.up * 0.65f + der;
            bufferPuntos4[2] = cab - der;
            bufferPuntos4[3] = cab + der;

            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            bool ok = false;
            for (int i = 0; i < 4; i++)
            {
                Vector3 vp = cam.WorldToViewportPoint(bufferPuntos4[i]);
                if (vp.z <= 0.1f) continue;
                ok = true;
                float lx = (vp.x - 0.5f) * tamLienzo.x;
                float ly = (vp.y - 0.5f) * tamLienzo.y;
                if (lx < minX) minX = lx;
                if (lx > maxX) maxX = lx;
                if (ly < minY) minY = ly;
                if (ly > maxY) maxY = ly;
            }
            if (!ok) return false;
            rect = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        static Vector2 ElegirMejorPosicion(
            Vector2 posCabeza,
            Vector2 tam,
            Vector2 tamLienzo,
            float medioAncho,
            float medioAlto,
            bool tieneTarjeta, Rect rectTarjeta,
            bool tieneAviso, Rect rectAviso,
            bool tieneVendedor, Rect rectVendedor,
            bool tieneOficio, Rect rectOficio,
            bool tieneFigura, Rect rectFigura)
        {
            float hw = tam.x * 0.5f;
            float hh = tam.y * 0.5f;
            float ladoCentro = posCabeza.x <= 0f ? 1f : -1f;
            float vendDer = tieneVendedor ? rectVendedor.xMax : posCabeza.x + 42f;
            float vendIzq = tieneVendedor ? rectVendedor.xMin : posCabeza.x - 42f;
            // Ancla la altura superior sobre la cabeza real (sin dejar que la mano alzada al negar empuje el globo fuera del margen < 25 %).
            float vendSup = tieneVendedor ? Mathf.Min(rectVendedor.yMax, posCabeza.y + 38f) : posCabeza.y + 24f;

            // Genera candidatos compactos justo encima y al lado de la cabeza, evitando avisos, figura y oficio.
            int n = 0;
            // 1. Justo encima de la cabeza (despejado de la cabeza y dentro del 23 % vertical).
            Candidatos[n++] = new Vector2(posCabeza.x + ladoCentro * 36f, vendSup + hh + 24f);
            Candidatos[n++] = new Vector2(posCabeza.x, vendSup + hh + 24f);
            Candidatos[n++] = new Vector2(posCabeza.x + ladoCentro * 120f, vendSup + hh + 22f);
            Candidatos[n++] = new Vector2(posCabeza.x - ladoCentro * 100f, vendSup + hh + 24f);

            // 2. Candidatos despejados justo encima o al lado del aviso de acción (E · ...).
            if (tieneAviso)
            {
                float ySobreAviso = Mathf.Max(vendSup, rectAviso.yMax) + hh + 14f;
                Candidatos[n++] = new Vector2(posCabeza.x + ladoCentro * 30f, ySobreAviso);
                Candidatos[n++] = new Vector2(posCabeza.x, ySobreAviso);
                Candidatos[n++] = new Vector2(posCabeza.x - ladoCentro * 80f, ySobreAviso);
                Candidatos[n++] = new Vector2(rectAviso.xMin - hw - 18f, posCabeza.y + 42f);
                Candidatos[n++] = new Vector2(rectAviso.xMax + hw + 18f, posCabeza.y + 42f);
            }

            // 3. Justo al lado de la cabeza hacia el centro de pantalla.
            float xLadoCentro = ladoCentro > 0f ? (vendDer + hw + 24f) : (vendIzq - hw - 24f);
            float xLadoOpuesto = ladoCentro > 0f ? (vendIzq - hw - 24f) : (vendDer + hw + 24f);
            Candidatos[n++] = new Vector2(xLadoCentro, posCabeza.y + 48f);
            Candidatos[n++] = new Vector2(xLadoCentro, posCabeza.y + 12f);

            // 4. Lado opuesto de la cabeza.
            Candidatos[n++] = new Vector2(xLadoOpuesto, posCabeza.y + 48f);
            Candidatos[n++] = new Vector2(xLadoOpuesto, posCabeza.y + 12f);

            // 5. Si el oficio o la figura están al lado de la cabeza, prueba encima de ellos.
            if (tieneOficio && n < Candidatos.Length - 2)
            {
                Candidatos[n++] = new Vector2(posCabeza.x + ladoCentro * 50f, Mathf.Max(vendSup, rectOficio.yMax) + hh + 20f);
                Candidatos[n++] = new Vector2(rectOficio.xMin - hw - 20f, posCabeza.y + 42f);
            }

            if (tieneFigura && n < Candidatos.Length - 1)
                Candidatos[n++] = new Vector2(posCabeza.x + ladoCentro * 30f, Mathf.Max(vendSup, rectFigura.yMax) + hh + 18f);

            // 6. Respaldos en caso de letra MuyGrande y tarjeta expandida.
            if (tieneTarjeta && n < Candidatos.Length - 2)
            {
                Candidatos[n++] = new Vector2(rectTarjeta.xMax + hw + 20f, vendSup + hh + 20f);
                Candidatos[n++] = new Vector2(posCabeza.x + ladoCentro * 90f, rectTarjeta.yMin - hh - 18f);
            }

            float limiteDistMax = tamLienzo.y * 0.24f;
            float bandaInf = -tamLienzo.y * 0.26f;
            float bandaSup = tamLienzo.y * 0.30f;

            Vector2 mejor = AcotarEnPantalla(Candidatos[0], tam, medioAncho, medioAlto);
            float mejorCoste = float.PositiveInfinity;

            for (int i = 0; i < n; i++)
            {
                Vector2 cand = AcotarEnPantalla(Candidatos[i], tam, medioAncho, medioAlto);
                Rect rCand = new(cand.x - hw, cand.y - hh, tam.x, tam.y);
                float coste = 0f;

                if (tieneTarjeta)
                    coste += AreaSolape(rCand, Expandir(rectTarjeta, MargenObstaculo)) * 9.0f;
                if (tieneVendedor)
                    coste += AreaSolape(rCand, Expandir(rectVendedor, 10f)) * 8.5f;
                if (tieneAviso)
                    coste += AreaSolape(rCand, Expandir(rectAviso, MargenObstaculo)) * 6.0f;
                if (tieneFigura)
                    coste += AreaSolape(rCand, Expandir(rectFigura, 14f)) * 5.2f;
                if (tieneOficio)
                    coste += AreaSolape(rCand, Expandir(rectOficio, 8f)) * 2.2f;

                float distX = Mathf.Abs(cand.x - posCabeza.x);
                float distY = Mathf.Abs(cand.y - posCabeza.y);
                float distTot = Vector2.Distance(cand, posCabeza);
                coste += distY * 0.65f + distTot * 0.35f + distX * 0.45f;
                if (distY > limiteDistMax) coste += (distY - limiteDistMax) * 65f;
                if (distTot > tamLienzo.y * 0.44f) coste += (distTot - tamLienzo.y * 0.44f) * 20f;

                if (cand.y < bandaInf) coste += (bandaInf - cand.y) * 18f;
                if (cand.y > bandaSup) coste += (cand.y - bandaSup) * 28f;

                coste += Mathf.Abs(cand.x) * 0.08f;

                if (coste < mejorCoste)
                {
                    mejorCoste = coste;
                    mejor = cand;
                }
            }

            return mejor;
        }

        static Rect Expandir(Rect r, float margen) =>
            Rect.MinMaxRect(r.xMin - margen, r.yMin - margen, r.xMax + margen, r.yMax + margen);

        static float AreaSolape(Rect a, Rect b)
        {
            float x = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            if (x <= 0f) return 0f;
            float y = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return y > 0f ? x * y : 0f;
        }

        static Vector2 AcotarEnPantalla(Vector2 p, Vector2 tam, float medioAncho, float medioAlto)
        {
            float mX = tam.x * 0.5f + MargenBordeX;
            float mY = tam.y * 0.5f + MargenBordeY;
            return new Vector2(
                Mathf.Clamp(p.x, -medioAncho + mX, medioAncho - mX),
                Mathf.Clamp(p.y, -medioAlto + mY, medioAlto - mY));
        }

        void OrientarRabilloHacia(Vector2 posGlobo, Vector2 tam, Vector2 posCabeza)
        {
            if (!rectRabillo || !rabillo) return;
            Vector2 rel = posCabeza - posGlobo;
            if (rel.sqrMagnitude < 4f) rel = Vector2.down * 40f;

            float hw = Mathf.Max(22f, tam.x * 0.5f - 26f);
            float hh = Mathf.Max(16f, tam.y * 0.5f - 5f);

            Vector2 anclaLocal;
            float anguloPunta;
            if (Mathf.Abs(rel.y) * hw >= Mathf.Abs(rel.x) * hh * 0.55f)
            {
                bool abajo = rel.y <= 0f;
                float bx = Mathf.Clamp(rel.x * 0.55f, -hw * 0.72f, hw * 0.72f);
                anclaLocal = new Vector2(bx, abajo ? -hh : hh);
                Vector2 dir = (rel - anclaLocal).normalized;
                anguloPunta = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
                anguloPunta = abajo
                    ? Mathf.Clamp(Mathf.DeltaAngle(0f, anguloPunta), -42f, 42f)
                    : 180f + Mathf.Clamp(Mathf.DeltaAngle(180f, anguloPunta), -42f, 42f);
            }
            else
            {
                bool derecha = rel.x >= 0f;
                float by = Mathf.Clamp(rel.y * 0.45f, -hh * 0.55f, hh * 0.55f);
                anclaLocal = new Vector2(derecha ? (tam.x * 0.5f - 5f) : -(tam.x * 0.5f - 5f), by);
                anguloPunta = derecha ? 90f : -90f;
            }

            rectRabillo.anchoredPosition = anclaLocal;
            rectRabillo.localRotation = Quaternion.Euler(0f, 0f, anguloPunta);
            rabillo.gameObject.SetActive(true);
        }

        void AlCambiarIdioma(IdiomaJuego _)
        {
            medidaValida = false;
            AplicarEstilo();
        }

        void AplicarEstilo()
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            Color papel = EstiloPapelTinta.PapelBase(alto);
            Color tinta = EstiloPapelTinta.TintaPrincipal(alto);

            if (fondo) fondo.color = papel;
            if (bordeTinta) bordeTinta.color = alto ? tinta : new Color(tinta.r, tinta.g, tinta.b, 0.72f);
            if (rabillo) rabillo.color = papel;
            if (texto) texto.color = tinta;

            medidaValida = false;
            if (activo) ActualizarTextoYTamano(ObtenerTamanoLienzo().x);
        }

        void ActualizarTextoYTamano(float anchoLienzo)
        {
            if (!texto || !rectHoja) return;
            float escala = OpcionesDelJuego.EscalaTexto;
            IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
            if (medidaValida &&
                string.Equals(claveMedida, claveActual, System.StringComparison.Ordinal) &&
                Mathf.Abs(anchoLienzoMedido - anchoLienzo) < 2f &&
                Mathf.Approximately(escalaMedida, escala) &&
                idiomaMedido == idioma)
            {
                return;
            }

            int tamFuente = Mathf.RoundToInt(TamanoFuenteBase * escala);
            texto.fontSize = Mathf.Max(24, tamFuente);
            texto.text = TextosDelJuego.Obtener(claveActual);

            // Ancho compacto (2..3 renglones cómodos) que jamás se sale de pantalla ni siquiera en MuyGrande.
            float anchoMax = Mathf.Min(anchoLienzo * 0.44f, Mathf.Round(520f * Mathf.Lerp(1f, escala, 0.70f)));
            float ppu = Mathf.Max(0.01f, texto.pixelsPerUnit);
            float anchoLibre = generadorTexto.GetPreferredWidth(texto.text, texto.GetGenerationSettings(Vector2.zero)) / ppu;
            float prefW = Mathf.Clamp(Mathf.Ceil(anchoLibre) + 56f, 240f, anchoMax);
            float anchoInt = Mathf.Max(140f, prefW - 48f);
            float altoTexto = generadorTexto.GetPreferredHeight(texto.text, texto.GetGenerationSettings(new Vector2(anchoInt, 0f))) / ppu;
            float prefH = Mathf.Clamp(Mathf.Ceil(altoTexto) + 34f, 68f, Mathf.Round(240f * escala));

            rectHoja.sizeDelta = new Vector2(prefW, prefH);

            claveMedida = claveActual;
            anchoLienzoMedido = anchoLienzo;
            escalaMedida = escala;
            idiomaMedido = idioma;
            medidaValida = true;
        }

        static void AsegurarGanchoSalida()
        {
            if (ganchoSalidaRegistrado) return;
            ganchoSalidaRegistrado = true;
            Application.quitting += LiberarCacheEstatica;
        }

        public static void LiberarCacheEstatica()
        {
            DestruirSpriteConTextura(ref spriteRabillo);
            DestruirSpriteConTextura(ref spriteBordePapel);
        }

        static void DestruirSpriteConTextura(ref Sprite sprite)
        {
            if (!sprite) return;
            Texture2D tex = sprite.texture;
            if (Application.isPlaying)
            {
                Destroy(sprite);
                if (tex) Destroy(tex);
            }
            else
            {
                DestroyImmediate(sprite);
                if (tex) DestroyImmediate(tex);
            }
            sprite = null;
        }

        static Sprite SpriteBordePapel()
        {
            if (spriteBordePapel) return spriteBordePapel;
            AsegurarGanchoSalida();
            const int N = 32;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "BordeGloboRespuesta",
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    int distBorde = Mathf.Min(Mathf.Min(x, N - 1 - x), Mathf.Min(y, N - 1 - y));
                    byte a = distBorde <= 3 ? (byte)230 : (byte)0;
                    pix[y * N + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pix);
            tex.Apply();
            spriteBordePapel = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
            spriteBordePapel.hideFlags = HideFlags.HideAndDontSave;
            return spriteBordePapel;
        }

        static Sprite SpriteRabillo()
        {
            if (spriteRabillo) return spriteRabillo;
            AsegurarGanchoSalida();
            const int W = 36, H = 34;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "RabilloGloboRespuesta",
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pix = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float ty = (float)y / (H - 1); // 0 abajo (punta), 1 arriba (base)
                float medio = Mathf.Lerp(1.5f, W * 0.44f, ty);
                float cx = W * 0.5f;
                for (int x = 0; x < W; x++)
                {
                    float dx = Mathf.Abs(x - cx);
                    if (dx <= medio)
                    {
                        bool borde = dx >= medio - 2.4f || y <= 2;
                        pix[y * W + x] = borde ? new Color32(34, 30, 26, 240) : new Color32(255, 255, 255, 255);
                    }
                    else
                    {
                        pix[y * W + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }
            tex.SetPixels32(pix);
            tex.Apply();
            spriteRabillo = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.85f), 100f);
            spriteRabillo.hideFlags = HideFlags.HideAndDontSave;
            return spriteRabillo;
        }
    }
}
