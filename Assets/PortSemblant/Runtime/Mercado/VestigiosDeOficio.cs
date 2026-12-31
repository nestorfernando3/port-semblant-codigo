using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Grietas, rasgados y siluetas en grisalla bajo el afiche impreso de cada puesto pendiente.
    /// Se construye en ejecución con mallas planas generadas por código (2 o 3 renderers compartiendo
    /// materiales de PortSemblant/Grisalla), delante del afiche a pocos milímetros y sin tapar el texto.
    /// </summary>
    public sealed class VestigiosDeOficio : MonoBehaviour
    {
        public const string NombreObjeto = "VestigiosDeOficio";

        const float ZHueco = 0.004f;
        const float ZOscuro = 0.008f;
        const float ZAcento = 0.0105f;

        const float ValorClaroNormal = 0.86f;
        const float ValorMedioNormal = 0.50f;
        const float ValorOscuroNormal = 0.07f;

        const float ValorClaroAlto = 0.95f;
        const float ValorMedioAlto = 0.36f;
        const float ValorOscuroAlto = 0.02f;

        static readonly int IdValor = Shader.PropertyToID("_Valor");
        static readonly int IdPigmento = Shader.PropertyToID("_Pigmento");
        static readonly int IdColorPropio = Shader.PropertyToID("_ColorPropio");
        static readonly int IdSoloConColor = Shader.PropertyToID("_SoloConColor");
        static readonly int IdResalteTinta = Shader.PropertyToID("_ResalteTinta");

        // Materiales compartidos por todos los puestos; se destruyen al liberarse el último vestigio.
        static Material matClaroCompartido;
        static Material matMedioCompartido;
        static Material matOscuroCompartido;
        static int usuariosMateriales;
        static bool suscritoOpciones;

        readonly List<MeshRenderer> renderers = new(3);
        readonly List<Mesh> mallas = new(3);
        MaterialPropertyBlock bloquePropiedades;

        TipoOficioVisual tipo = TipoOficioVisual.Ninguno;
        int cantidadGrietas;
        int cantidadPiezas;
        string firmaDeForma = string.Empty;
        bool visibles;
        float resalteTintaActual;
        bool tieneReservaMateriales;

        public bool Visibles => visibles && renderers.Count > 0 && gameObject.activeInHierarchy && AlgunRendererActivo();
        public TipoOficioVisual Tipo => tipo;
        public int CantidadGrietas => cantidadGrietas;
        public int CantidadPiezas => cantidadPiezas;
        public string FirmaDeForma => firmaDeForma;
        public int CantidadRenderers => renderers.Count;
        public float ResalteTintaActual => resalteTintaActual;

        void OnDestroy() => LiberarRecursos();

        /// <summary>
        /// Construye o reconstruye las mallas planas para el oficio y tamaño de afiche indicados.
        /// Arranca oculto hasta que <see cref="FijarVisibles"/> lo active.
        /// </summary>
        public void Configurar(TipoOficioVisual tipoOficio, Vector2 tamanoAfiche)
        {
            LimpiarGeometria();

            tipo = tipoOficio;
            cantidadGrietas = 0;
            cantidadPiezas = 0;
            firmaDeForma = string.Empty;
            visibles = false;
            resalteTintaActual = 0f;

            if (tipoOficio == TipoOficioVisual.Ninguno)
            {
                LiberarMaterialesCompartidos();
                return;
            }

            float w = Mathf.Max(0.35f, Mathf.Abs(tamanoAfiche.x));
            float h = Mathf.Max(0.20f, Mathf.Abs(tamanoAfiche.y));

            ReservarMaterialesCompartidos();

            var bClaro = new ConstructorMallaPlana(w, h);
            var bMedio = new ConstructorMallaPlana(w, h);
            var bOscuro = new ConstructorMallaPlana(w, h);

            string etiqueta;
            switch (tipoOficio)
            {
                case TipoOficioVisual.Frito:
                    etiqueta = "frito-chamusco-sarten";
                    ConstruirFrito(bClaro, bMedio, bOscuro, w, h, out cantidadGrietas, out cantidadPiezas);
                    break;
                case TipoOficioVisual.Hielo:
                    etiqueta = "hielo-estrella-bloque";
                    ConstruirHielo(bClaro, bMedio, bOscuro, w, h, out cantidadGrietas, out cantidadPiezas);
                    break;
                case TipoOficioVisual.Vivo:
                    etiqueta = "vivo-ondas-pez";
                    ConstruirVivo(bClaro, bMedio, bOscuro, w, h, out cantidadGrietas, out cantidadPiezas);
                    break;
                case TipoOficioVisual.Seco:
                    etiqueta = "seco-rajas-cuerda";
                    ConstruirSeco(bClaro, bMedio, bOscuro, w, h, out cantidadGrietas, out cantidadPiezas);
                    break;
                case TipoOficioVisual.Umbral:
                    etiqueta = "umbral-mimbre-gaviota";
                    ConstruirUmbral(bClaro, bMedio, bOscuro, w, h, out cantidadGrietas, out cantidadPiezas);
                    break;
                default:
                    LiberarMaterialesCompartidos();
                    return;
            }

            CrearCapa("VestigioHueco", bClaro, matClaroCompartido, ZHueco);
            CrearCapa("VestigioGrietasYSiluetas", bOscuro, matOscuroCompartido, ZOscuro);
            CrearCapa("VestigioAcento", bMedio, matMedioCompartido, ZAcento);

            firmaDeForma = CalcularFirmaDeForma(etiqueta, cantidadGrietas, cantidadPiezas, bClaro, bOscuro, bMedio);
            FijarVisibles(false);
        }

        /// <summary>Muestra u oculta las capas del vestigio sin destruir sus mallas.</summary>
        public void FijarVisibles(bool mostrar)
        {
            bool efectivo = mostrar && tipo != TipoOficioVisual.Ninguno && renderers.Count > 0;
            visibles = efectivo;
            for (int i = 0; i < renderers.Count; i++)
            {
                MeshRenderer mr = renderers[i];
                if (!mr) continue;
                mr.enabled = efectivo;
                if (mr.gameObject.activeSelf != efectivo)
                    mr.gameObject.SetActive(efectivo);
            }
        }

        bool resalteTintaInicializado;

        /// <summary>Aplica _ResalteTinta mediante MaterialPropertyBlock (0 al terminar la pista).</summary>
        public void AplicarResalteTinta(float intensidad)
        {
            float valor = Mathf.Clamp01(intensidad);
            if (resalteTintaInicializado && Mathf.Approximately(valor, resalteTintaActual))
                return;
            resalteTintaInicializado = true;
            resalteTintaActual = valor;
            if (renderers.Count == 0) return;
            if (bloquePropiedades == null) bloquePropiedades = new MaterialPropertyBlock();

            for (int i = 0; i < renderers.Count; i++)
            {
                MeshRenderer mr = renderers[i];
                if (!mr) continue;
                mr.GetPropertyBlock(bloquePropiedades);
                bloquePropiedades.SetFloat(IdResalteTinta, valor);
                mr.SetPropertyBlock(bloquePropiedades);
            }
        }

        /// <summary>Destruye mallas propias y libera la referencia a los materiales compartidos.</summary>
        public void LiberarRecursos()
        {
            LimpiarGeometria();
            LiberarMaterialesCompartidos();
            visibles = false;
            resalteTintaActual = 0f;
            tipo = TipoOficioVisual.Ninguno;
            cantidadGrietas = 0;
            cantidadPiezas = 0;
            firmaDeForma = string.Empty;
        }

        bool AlgunRendererActivo()
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr && mr.enabled && mr.gameObject.activeInHierarchy)
                    return true;
            }
            return false;
        }

        void CrearCapa(string nombre, ConstructorMallaPlana constructor, Material material, float zLocal)
        {
            Mesh malla = constructor.ConstruirMalla(nombre + "_" + tipo);
            if (!malla) return;

            var go = new GameObject(nombre);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, zLocal);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = malla;

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.enabled = false;
            go.SetActive(false);

            mallas.Add(malla);
            renderers.Add(mr);
        }

        void LimpiarGeometria()
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr && mr.gameObject)
                    DestruirObjeto(mr.gameObject);
            }
            renderers.Clear();

            for (int i = 0; i < mallas.Count; i++)
            {
                if (mallas[i])
                    DestruirObjeto(mallas[i]);
            }
            mallas.Clear();
        }

        void ReservarMaterialesCompartidos()
        {
            if (!tieneReservaMateriales)
            {
                tieneReservaMateriales = true;
                usuariosMateriales++;
            }

            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) sh = Shader.Find("Universal Render Pipeline/Unlit");

            if (!matClaroCompartido) matClaroCompartido = CrearMaterialGrisalla(sh, "Mat_Vestigios_Claro", ValorClaroNormal);
            if (!matMedioCompartido) matMedioCompartido = CrearMaterialGrisalla(sh, "Mat_Vestigios_Medio", ValorMedioNormal);
            if (!matOscuroCompartido) matOscuroCompartido = CrearMaterialGrisalla(sh, "Mat_Vestigios_Oscuro", ValorOscuroNormal);

            if (!suscritoOpciones)
            {
                OpcionesDelJuego.AlCambiar += AplicarContrasteEnMateriales;
                suscritoOpciones = true;
            }
            AplicarContrasteEnMateriales();
        }

        void LiberarMaterialesCompartidos()
        {
            if (!tieneReservaMateriales) return;
            tieneReservaMateriales = false;
            usuariosMateriales = Mathf.Max(0, usuariosMateriales - 1);

            if (usuariosMateriales > 0) return;

            if (suscritoOpciones)
            {
                OpcionesDelJuego.AlCambiar -= AplicarContrasteEnMateriales;
                suscritoOpciones = false;
            }
            if (matClaroCompartido) { DestruirObjeto(matClaroCompartido); matClaroCompartido = null; }
            if (matMedioCompartido) { DestruirObjeto(matMedioCompartido); matMedioCompartido = null; }
            if (matOscuroCompartido) { DestruirObjeto(matOscuroCompartido); matOscuroCompartido = null; }
        }

        static Material CrearMaterialGrisalla(Shader sh, string nombre, float valor)
        {
            var mat = new Material(sh)
            {
                name = nombre,
                hideFlags = HideFlags.HideAndDontSave,
                enableInstancing = true,
            };
            if (mat.HasProperty(IdValor)) mat.SetFloat(IdValor, valor);
            if (mat.HasProperty(IdPigmento)) mat.SetFloat(IdPigmento, 3f);
            if (mat.HasProperty(IdColorPropio)) mat.SetColor(IdColorPropio, new Color(1f, 1f, 1f, 0f));
            if (mat.HasProperty(IdSoloConColor)) mat.SetFloat(IdSoloConColor, 0f);
            mat.DisableKeyword("_SOLOCONCOLOR_ON");
            mat.DisableKeyword("_TRAZOTEXTO_ON");
            return mat;
        }

        static void AplicarContrasteEnMateriales()
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            if (matClaroCompartido && matClaroCompartido.HasProperty(IdValor))
                matClaroCompartido.SetFloat(IdValor, alto ? ValorClaroAlto : ValorClaroNormal);
            if (matMedioCompartido && matMedioCompartido.HasProperty(IdValor))
                matMedioCompartido.SetFloat(IdValor, alto ? ValorMedioAlto : ValorMedioNormal);
            if (matOscuroCompartido && matOscuroCompartido.HasProperty(IdValor))
                matOscuroCompartido.SetFloat(IdValor, alto ? ValorOscuroAlto : ValorOscuroNormal);
        }

        static void DestruirObjeto(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        // =========================================================================
        // 1. FRITO: roturas chamuscadas de borde curvo + sartén con mango y dos gotas
        // =========================================================================

        static void ConstruirFrito(
            ConstructorMallaPlana claro, ConstructorMallaPlana medio, ConstructorMallaPlana oscuro,
            float w, float h, out int grietas, out int piezas)
        {
            grietas = 0;
            piezas = 0;

            float minX = UVaX(0.722f, w);
            float maxX = UVaX(0.992f, w);
            float minY = UVaY(0.225f, h);
            float maxY = UVaY(0.992f, h);
            Vector2 centro = new((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            float rx = (maxX - minX) * 0.485f;
            float ry = (maxY - minY) * 0.485f;
            float u = Mathf.Min(maxX - minX, maxY - minY);

            // Hueco chamuscado con bordes curvos ondulados.
            const int nBorde = 28;
            var borde = new List<Vector2>(nBorde);
            var bordeMedio = new List<Vector2>(nBorde);
            for (int i = 0; i < nBorde; i++)
            {
                float ang = i * Mathf.PI * 2f / nBorde;
                float lobulo = 0.87f + 0.08f * Mathf.Sin(ang * 5f + 0.35f) + 0.045f * Mathf.Cos(ang * 3f - 0.8f);
                float px = Mathf.Clamp(centro.x + Mathf.Cos(ang) * rx * lobulo, minX, maxX);
                float py = Mathf.Clamp(centro.y + Mathf.Sin(ang) * ry * lobulo, minY, maxY);
                borde.Add(new Vector2(px, py));
                bordeMedio.Add(Vector2.Lerp(centro, new Vector2(px, py), 0.94f));
            }
            claro.AgregarPoligonoEstrella(centro, borde);
            piezas++;

            // Halo chamuscado medio y borde quemado oscuro curvo.
            medio.AgregarPolilinea(bordeMedio, u * 0.055f, u * 0.055f, cerrada: true);
            oscuro.AgregarPolilinea(borde, u * 0.040f, u * 0.040f, cerrada: true);
            piezas += 2;

            // Tres pequeñas roturas curvas irradiando del borde chamuscado.
            float[] angsGrieta = { 2.35f, 3.05f, 3.85f };
            for (int g = 0; g < angsGrieta.Length; g++)
            {
                float a0 = angsGrieta[g];
                Vector2 p0 = new(
                    Mathf.Clamp(centro.x + Mathf.Cos(a0) * rx * 0.86f, minX, maxX),
                    Mathf.Clamp(centro.y + Mathf.Sin(a0) * ry * 0.86f, minY, maxY));
                Vector2 p1 = p0 + new Vector2(Mathf.Cos(a0 + 0.18f), Mathf.Sin(a0 + 0.18f)) * (u * 0.09f);
                Vector2 p2 = p1 + new Vector2(Mathf.Cos(a0 - 0.25f), Mathf.Sin(a0 - 0.25f)) * (u * 0.07f);
                p1.x = Mathf.Clamp(p1.x, UVaX(0.71f, w), maxX);
                p2.x = Mathf.Clamp(p2.x, UVaX(0.708f, w), maxX);
                p1.y = Mathf.Clamp(p1.y, UVaY(0.18f, h), maxY);
                p2.y = Mathf.Clamp(p2.y, UVaY(0.18f, h), maxY);
                oscuro.AgregarPolilinea(new[] { p0, p1, p2 }, u * 0.024f, u * 0.007f, cerrada: false);
                grietas++;
                piezas++;
            }

            // Silueta central: sartén redonda con mango largo y anilla.
            Vector2 cSarten = centro + new Vector2(-rx * 0.24f, -ry * 0.22f);
            float rSarten = u * 0.235f;
            oscuro.AgregarElipse(cSarten, rSarten, rSarten * 0.92f, 20, 0f);
            // Brillo interior en media luna para que se lea como cuenco de sartén.
            AgregarArco(medio, cSarten + new Vector2(-rSarten * 0.10f, rSarten * 0.06f),
                rSarten * 0.62f, rSarten * 0.56f, 0.55f, 2.35f, u * 0.036f, 10);
            piezas++;

            float angMango = 0.34f;
            Vector2 dirMango = new(Mathf.Cos(angMango), Mathf.Sin(angMango));
            Vector2 mIni = cSarten + dirMango * (rSarten * 0.82f);
            Vector2 mFin = mIni + dirMango * (u * 0.40f);
            oscuro.AgregarSegmento(mIni, mFin, u * 0.068f, u * 0.054f);
            oscuro.AgregarAnillo(mFin + dirMango * (u * 0.042f), u * 0.056f, u * 0.056f, u * 0.024f, u * 0.024f, 12, 0f);
            piezas++;

            // Dos gotas de aceite encima de la sartén, holgadas dentro del hueco claro.
            Vector2 gota1 = cSarten + new Vector2(-rSarten * 0.32f, rSarten * 1.48f);
            Vector2 gota2 = cSarten + new Vector2(rSarten * 0.50f, rSarten * 1.62f);
            oscuro.AgregarGota(gota1, u * 0.098f, u * 0.155f, 0.08f);
            oscuro.AgregarGota(gota2, u * 0.086f, u * 0.135f, -0.10f);
            piezas += 2;

            // Borde inferior: tres mordidas curvas chamuscadas (por debajo del subtítulo).
            float[] usInf = { 0.14f, 0.49f, 0.84f };
            float[] altosInf = { 0.145f, 0.115f, 0.150f };
            float[] anchosInf = { 0.068f, 0.056f, 0.074f };
            float yBase = UVaY(0.005f, h);

            for (int k = 0; k < usInf.Length; k++)
            {
                float cx = UVaX(usInf[k], w);
                float halfW = anchosInf[k] * w;
                float alto = altosInf[k] * h;
                const int seg = 12;
                var arco = new List<Vector2>(seg + 1);
                for (int s = 0; s <= seg; s++)
                {
                    float t = (float)s / seg;
                    float ang = Mathf.Lerp(Mathf.PI, 0f, t);
                    float ond = 1f + 0.09f * Mathf.Sin(t * Mathf.PI * 3f);
                    arco.Add(new Vector2(cx + Mathf.Cos(ang) * halfW, yBase + Mathf.Sin(ang) * alto * ond));
                }
                Vector2 piv = new(cx, yBase + alto * 0.08f);
                claro.AgregarPoligonoEstrella(piv, arco);
                oscuro.AgregarPolilinea(arco, u * 0.032f, u * 0.032f, cerrada: false);
                grietas++;
                piezas++;
            }
        }

        // =========================================================================
        // 2. HIELO: grietas rectas y angulosas en estrella + bloque facetado
        // =========================================================================

        static void ConstruirHielo(
            ConstructorMallaPlana claro, ConstructorMallaPlana medio, ConstructorMallaPlana oscuro,
            float w, float h, out int grietas, out int piezas)
        {
            grietas = 0;
            piezas = 0;

            float minX = UVaX(0.722f, w);
            float maxX = UVaX(0.992f, w);
            float minY = UVaY(0.225f, h);
            float maxY = UVaY(0.992f, h);
            Vector2 centro = new((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            float rx = (maxX - minX) * 0.485f;
            float ry = (maxY - minY) * 0.485f;
            float u = Mathf.Min(maxX - minX, maxY - minY);

            // Hueco poligonal anguloso de fractura cristalina (puntas rectas, sin curvas).
            const int nPuntas = 12;
            var contorno = new List<Vector2>(nPuntas);
            for (int i = 0; i < nPuntas; i++)
            {
                float ang = i * Mathf.PI * 2f / nPuntas + 0.14f;
                float rMul = i % 2 == 0 ? 0.99f : 0.78f;
                float px = Mathf.Clamp(centro.x + Mathf.Cos(ang) * rx * rMul, minX, maxX);
                float py = Mathf.Clamp(centro.y + Mathf.Sin(ang) * ry * rMul, minY, maxY);
                contorno.Add(new Vector2(px, py));
            }
            claro.AgregarPoligonoEstrella(centro, contorno);
            oscuro.AgregarPolilinea(contorno, u * 0.028f, u * 0.028f, cerrada: true);
            piezas += 2;

            // Seis grietas rectas angulosas en estrella irradiando desde las puntas.
            for (int i = 0; i < nPuntas; i += 2)
            {
                Vector2 vExt = contorno[i];
                Vector2 dir = (vExt - centro).normalized;
                Vector2 pIni = Vector2.Lerp(centro, vExt, 0.76f);
                Vector2 pMid = vExt + dir * (u * 0.055f);
                Vector2 perp = new(-dir.y, dir.x);
                Vector2 pFin = pMid + (dir * 0.8f + perp * (i % 4 == 0 ? 0.45f : -0.45f)).normalized * (u * 0.085f);

                pMid.x = Mathf.Clamp(pMid.x, UVaX(0.708f, w), maxX);
                pFin.x = Mathf.Clamp(pFin.x, UVaX(0.706f, w), maxX);
                pMid.y = Mathf.Clamp(pMid.y, UVaY(0.18f, h), maxY);
                pFin.y = Mathf.Clamp(pFin.y, UVaY(0.18f, h), maxY);

                oscuro.AgregarPolilinea(new[] { pIni, vExt, pMid, pFin }, u * 0.024f, u * 0.006f, cerrada: false);
                grietas++;
                piezas++;
            }

            // Silueta central: bloque de hielo isométrico facetado (3 caras con valores distintos).
            float s = u * 0.30f;
            float dx = s * 0.88f;
            float dy = s * 0.44f;
            Vector2 c = centro + new Vector2(0f, -ry * 0.02f);

            Vector2 vTop = c + new Vector2(0f, s * 0.96f);
            Vector2 vSupDer = c + new Vector2(dx, dy);
            Vector2 vInfDer = c + new Vector2(dx, -dy * 1.15f);
            Vector2 vInf = c + new Vector2(0f, -s * 0.98f);
            Vector2 vInfIzq = c + new Vector2(-dx, -dy * 1.15f);
            Vector2 vSupIzq = c + new Vector2(-dx, dy);
            Vector2 vCentro = c + new Vector2(0f, dy * 0.06f);

            // Cara izquierda: valor medio (faceta iluminada lateral).
            medio.AgregarTriangulo(vSupIzq, vCentro, vInf);
            medio.AgregarTriangulo(vSupIzq, vInf, vInfIzq);
            // Cara derecha: valor oscuro con aristas limpias (faceta en sombra).
            oscuro.AgregarTriangulo(vCentro, vSupDer, vInfDer);
            oscuro.AgregarTriangulo(vCentro, vInfDer, vInf);
            // Dos destellos rectos sobre la cara superior clara.
            medio.AgregarSegmento(c + new Vector2(-dx * 0.34f, dy * 0.92f), c + new Vector2(dx * 0.14f, dy * 1.44f), u * 0.028f, u * 0.022f);
            medio.AgregarSegmento(c + new Vector2(dx * 0.02f, dy * 0.62f), c + new Vector2(dx * 0.40f, dy * 1.04f), u * 0.022f, u * 0.018f);

            // Aristas firmes del bloque (hexágono exterior + Y interior).
            float gArista = u * 0.032f;
            oscuro.AgregarPolilinea(new[] { vTop, vSupDer, vInfDer, vInf, vInfIzq, vSupIzq }, gArista, gArista, cerrada: true);
            oscuro.AgregarSegmento(vSupIzq, vCentro, gArista * 0.9f, gArista * 0.9f);
            oscuro.AgregarSegmento(vSupDer, vCentro, gArista * 0.9f, gArista * 0.9f);
            oscuro.AgregarSegmento(vCentro, vInf, gArista * 0.9f, gArista * 0.9f);
            piezas += 3;

            // Borde inferior: tres cuñas angulosas de hielo con ramificaciones rectas.
            float[] usInf = { 0.17f, 0.52f, 0.82f };
            float[] altosInf = { 0.145f, 0.115f, 0.148f };
            float yBase = UVaY(0.005f, h);

            for (int k = 0; k < usInf.Length; k++)
            {
                float cx = UVaX(usInf[k], w);
                float hw = w * 0.048f;
                float al = altosInf[k] * h;
                Vector2 pIzq = new(cx - hw, yBase);
                Vector2 pDer = new(cx + hw, yBase);
                Vector2 pPico = new(cx + hw * 0.18f, yBase + al);
                claro.AgregarTriangulo(pIzq, pPico, pDer);
                oscuro.AgregarPolilinea(new[] { pIzq, pPico, pDer }, u * 0.024f, u * 0.024f, cerrada: false);
                // Grieta recta adicional saliendo del pico en ángulo.
                Vector2 pRama = pPico + new Vector2((k % 2 == 0 ? 1f : -1f) * hw * 0.85f, al * 0.18f);
                pRama.y = Mathf.Min(pRama.y, UVaY(0.165f, h));
                oscuro.AgregarSegmento(pPico, pRama, u * 0.018f, u * 0.006f);
                grietas++;
                piezas++;
            }
            // Una grieta extra en estrella en la esquina inferior izquierda.
            Vector2 origEsq = new(UVaX(0.08f, w), yBase);
            oscuro.AgregarPolilinea(new[]
            {
                origEsq,
                origEsq + new Vector2(w * 0.032f, h * 0.085f),
                origEsq + new Vector2(w * 0.056f, h * 0.145f),
            }, u * 0.022f, u * 0.006f, cerrada: false);
            grietas++;
            piezas++;
        }

        // =========================================================================
        // 3. VIVO: papel ondulado por el agua, ondas y pez curvado que salta
        // =========================================================================

        static void ConstruirVivo(
            ConstructorMallaPlana claro, ConstructorMallaPlana medio, ConstructorMallaPlana oscuro,
            float w, float h, out int grietas, out int piezas)
        {
            grietas = 0;
            piezas = 0;

            float minX = UVaX(0.720f, w);
            float maxX = UVaX(0.992f, w);
            float minY = UVaY(0.225f, h);
            float maxY = UVaY(0.992f, h);
            Vector2 centro = new((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            float rx = (maxX - minX) * 0.49f;
            float ry = (maxY - minY) * 0.485f;
            float u = Mathf.Min(maxX - minX, maxY - minY);

            // Hueco de papel abombado y ondulado por el agua.
            const int nBorde = 32;
            var contorno = new List<Vector2>(nBorde);
            for (int i = 0; i < nBorde; i++)
            {
                float ang = i * Mathf.PI * 2f / nBorde;
                float ola = 0.89f + 0.085f * Mathf.Sin(ang * 4f + 0.6f) + 0.045f * Mathf.Sin(ang * 7f);
                float px = Mathf.Clamp(centro.x + Mathf.Cos(ang) * rx * ola, minX, maxX);
                float py = Mathf.Clamp(centro.y + Mathf.Sin(ang) * ry * ola, minY, maxY);
                contorno.Add(new Vector2(px, py));
            }
            claro.AgregarPoligonoEstrella(centro, contorno);
            oscuro.AgregarPolilinea(contorno, u * 0.026f, u * 0.026f, cerrada: true);
            piezas += 2;

            // Tres ondas horizontales de agua ajustadas al interior inferior del hueco.
            float[] nivelesOnda = { 0.32f, 0.39f, 0.46f };
            float[] margenesOnda = { 0.068f, 0.044f, 0.032f };
            for (int o = 0; o < nivelesOnda.Length; o++)
            {
                float yBaseOnda = UVaY(nivelesOnda[o], h);
                float x0 = UVaX(0.720f + margenesOnda[o], w);
                float x1 = UVaX(0.992f - margenesOnda[o], w);
                var ptsOnda = ConstruirCurvaOndulada(x0, x1, yBaseOnda, u * 0.034f, 2.2f + o * 0.35f, o * 1.3f, 16);
                ConstructorMallaPlana capa = o == 1 ? medio : oscuro;
                capa.AgregarPolilinea(ptsOnda, u * 0.025f, u * 0.021f, cerrada: false);
                grietas++;
                piezas++;
            }

            // Silueta principal: pez curvado que salta sobre las ondas.
            Vector2 cPez = centro + new Vector2(rx * 0.03f, ry * 0.06f);
            float escalaPez = u * 0.66f;
            AgregarPezCurvado(oscuro, medio, cPez, escalaPez);
            piezas += 2;

            // Dos pequeñas gotas de salpicadura junto a la cola del pez.
            oscuro.AgregarElipse(cPez + new Vector2(-escalaPez * 0.42f, -escalaPez * 0.04f), u * 0.028f, u * 0.022f, 8, 0.5f);
            oscuro.AgregarElipse(cPez + new Vector2(-escalaPez * 0.34f, -escalaPez * 0.14f), u * 0.022f, u * 0.018f, 8, -0.3f);
            piezas++;

            // Borde inferior: banda continua de papel ondulado por el agua + doble onda.
            float xInf0 = UVaX(0.055f, w);
            float xInf1 = UVaX(0.950f, w);
            float yInfBase = UVaY(0.005f, h);
            const int nStrip = 28;
            var bordeInf = new List<Vector2>(nStrip + 1);
            var bordeSup = new List<Vector2>(nStrip + 1);
            var ondaMedia = new List<Vector2>(nStrip + 1);
            for (int i = 0; i <= nStrip; i++)
            {
                float t = (float)i / nStrip;
                float x = Mathf.Lerp(xInf0, xInf1, t);
                float env = Mathf.Sin(t * Mathf.PI);
                float cresta = (0.068f + 0.052f * Mathf.Sin(t * Mathf.PI * 7.5f)) * h * (0.45f + 0.55f * env);
                bordeInf.Add(new Vector2(x, yInfBase));
                bordeSup.Add(new Vector2(x, yInfBase + cresta));
                ondaMedia.Add(new Vector2(x, yInfBase + cresta * 0.55f));
            }
            claro.AgregarFranja(bordeInf, bordeSup);
            oscuro.AgregarPolilinea(bordeSup, u * 0.024f, u * 0.024f, cerrada: false);
            medio.AgregarPolilinea(ondaMedia, u * 0.020f, u * 0.020f, cerrada: false);
            grietas += 3;
            piezas += 2;
        }

        // =========================================================================
        // 4. SECO: rajas verticales por el sol + cuerda con dos peces colgados
        // =========================================================================

        static void ConstruirSeco(
            ConstructorMallaPlana claro, ConstructorMallaPlana medio, ConstructorMallaPlana oscuro,
            float w, float h, out int grietas, out int piezas)
        {
            grietas = 0;
            piezas = 0;

            float minX = UVaX(0.730f, w);
            float maxX = UVaX(0.988f, w);
            float minY = UVaY(0.230f, h);
            float maxY = UVaY(0.988f, h);
            float anchoHueco = maxX - minX;
            float altoHueco = maxY - minY;
            float u = Mathf.Min(anchoHueco, altoHueco);

            // Hueco rectangular rasgado en franjas verticales por el sol (construido por tiras verticales limpias).
            const int cols = 8;
            var sup = new List<Vector2>(cols + 1);
            var inf = new List<Vector2>(cols + 1);
            float[] dientesTop = { -0.05f, 0.0f, -0.09f, 0.0f, -0.04f, -0.10f, 0.0f, -0.06f, -0.02f };
            float[] dientesBot = { 0.06f, 0.0f, 0.09f, 0.02f, 0.11f, 0.0f, 0.07f, 0.01f, 0.05f };
            for (int i = 0; i <= cols; i++)
            {
                float t = (float)i / cols;
                float x = Mathf.Lerp(minX, maxX, t);
                sup.Add(new Vector2(x, maxY + dientesTop[i] * altoHueco));
                inf.Add(new Vector2(x, minY + dientesBot[i] * altoHueco));
            }
            claro.AgregarFranja(inf, sup);
            piezas++;

            // Vetas verticales tenues de madera reseca en el fondo del hueco.
            float[] tsVeta = { 0.18f, 0.50f, 0.82f };
            for (int i = 0; i < tsVeta.Length; i++)
            {
                float xv = Mathf.Lerp(minX, maxX, tsVeta[i]);
                medio.AgregarSegmento(
                    new Vector2(xv, minY + altoHueco * 0.12f),
                    new Vector2(xv, maxY - altoHueco * 0.10f),
                    u * 0.018f, u * 0.014f);
            }
            piezas++;

            // Cinco rajas verticales oscuras por el sol recorriendo el entorno y bordes del hueco.
            (float uf, float v0, float v1)[] rajasAltas =
            {
                (0.726f, 0.25f, 0.96f),
                (0.755f, 0.72f, 0.99f),
                (0.860f, 0.22f, 0.44f),
                (0.955f, 0.70f, 0.99f),
                (0.986f, 0.24f, 0.97f),
            };
            for (int i = 0; i < rajasAltas.Length; i++)
            {
                var r = rajasAltas[i];
                float xr = UVaX(r.uf, w);
                float y0 = UVaY(r.v0, h);
                float y1 = UVaY(r.v1, h);
                float ym = (y0 + y1) * 0.5f;
                oscuro.AgregarPolilinea(new[]
                {
                    new Vector2(xr, y0),
                    new Vector2(xr + (i % 2 == 0 ? 1f : -1f) * u * 0.010f, ym),
                    new Vector2(xr, y1),
                }, u * 0.022f, u * 0.010f, cerrada: false);
                grietas++;
                piezas++;
            }

            // Cuerda combada en catenaria en la parte superior del hueco.
            Vector2 cIzq = new(minX + anchoHueco * 0.05f, maxY - altoHueco * 0.12f);
            Vector2 cDer = new(maxX - anchoHueco * 0.05f, maxY - altoHueco * 0.10f);
            float flecha = altoHueco * 0.12f;
            const int segCuerda = 12;
            var ptsCuerda = new List<Vector2>(segCuerda + 1);
            for (int i = 0; i <= segCuerda; i++)
            {
                float t = (float)i / segCuerda;
                Vector2 p = Vector2.Lerp(cIzq, cDer, t);
                p.y -= flecha * (4f * t * (1f - t));
                ptsCuerda.Add(p);
            }
            oscuro.AgregarPolilinea(ptsCuerda, u * 0.034f, u * 0.034f, cerrada: false);
            piezas++;

            // Dos peces secos colgados verticalmente por la cola desde la cuerda.
            float[] tsPez = { 0.33f, 0.71f };
            float[] girosPez = { -0.07f, 0.08f };
            float largoPez = altoHueco * 0.54f;
            float anchoPez = Mathf.Min(anchoHueco * 0.24f, largoPez * 0.44f);
            for (int i = 0; i < tsPez.Length; i++)
            {
                float t = tsPez[i];
                Vector2 ancla = Vector2.Lerp(cIzq, cDer, t);
                ancla.y -= flecha * (4f * t * (1f - t));
                AgregarPezColgado(oscuro, medio, ancla, largoPez, anchoPez, girosPez[i]);
                piezas++;
            }

            // Borde inferior: cinco rajas verticales resecas subiendo desde la base.
            float[] usRajaInf = { 0.11f, 0.24f, 0.43f, 0.62f, 0.85f };
            float[] altosRajaInf = { 0.155f, 0.130f, 0.118f, 0.128f, 0.158f };
            float yBase = UVaY(0.005f, h);

            for (int k = 0; k < usRajaInf.Length; k++)
            {
                float xr = UVaX(usRajaInf[k], w);
                float al = altosRajaInf[k] * h;
                float hw = u * 0.032f;
                Vector2 bIzq = new(xr - hw, yBase);
                Vector2 bDer = new(xr + hw, yBase);
                Vector2 punta = new(xr + (k % 2 == 0 ? 1f : -1f) * hw * 0.25f, yBase + al);
                claro.AgregarTriangulo(bIzq, punta, bDer);
                oscuro.AgregarSegmento(new Vector2(xr, yBase), punta, u * 0.022f, u * 0.006f);
                grietas++;
                piezas++;
            }
        }

        // =========================================================================
        // 5. UMBRAL: rasgado en trama de mimbre con gaviota simple
        // =========================================================================

        static void ConstruirUmbral(
            ConstructorMallaPlana claro, ConstructorMallaPlana medio, ConstructorMallaPlana oscuro,
            float w, float h, out int grietas, out int piezas)
        {
            grietas = 0;
            piezas = 0;

            float u = Mathf.Min(w, h);

            // Hueco rasgado en esquina superior derecha sin tapar el rótulo PANIER/CESTA/BASKET:
            // franja superior (u 0,71..0,992; v 0,76..0,992) + lengua derecha (u 0,91..0,992; v 0,44..0,76).
            float xTop0 = UVaX(0.71f, w);
            float xTop1 = UVaX(0.992f, w);
            float yTop0 = UVaY(0.76f, h);
            float yTop1 = UVaY(0.992f, h);
            claro.AgregarRectangulo(new Vector2((xTop0 + xTop1) * 0.5f, (yTop0 + yTop1) * 0.5f), xTop1 - xTop0, yTop1 - yTop0);

            float xDer0 = UVaX(0.91f, w);
            float yDer0 = UVaY(0.44f, h);
            claro.AgregarRectangulo(new Vector2((xDer0 + xTop1) * 0.5f, (yDer0 + yTop0) * 0.5f), xTop1 - xDer0, yTop0 - yDer0);
            piezas += 2;

            // Contorno escalonado del rasgado en esquina.
            oscuro.AgregarPolilinea(new[]
            {
                new Vector2(xTop0, yTop1),
                new Vector2(xTop0, yTop0),
                new Vector2(xDer0, yTop0),
                new Vector2(xDer0, yDer0),
                new Vector2(xTop1, yDer0),
            }, u * 0.032f, u * 0.032f, cerrada: false);
            grietas += 2;
            piezas++;

            // Trama de mimbre entrelazada en la lengua derecha del rasgado.
            int filasDer = 4;
            int colsDer = 2;
            float pasoYDer = (yTop0 - yDer0) / filasDer;
            float pasoXDer = (xTop1 - xDer0) / colsDer;
            for (int f = 0; f < filasDer; f++)
            {
                for (int c = 0; c < colsDer; c++)
                {
                    float cx = xDer0 + (c + 0.5f) * pasoXDer;
                    float cy = yDer0 + (f + 0.5f) * pasoYDer;
                    bool par = (f + c) % 2 == 0;
                    ConstructorMallaPlana capa = par ? medio : oscuro;
                    capa.AgregarRectangulo(new Vector2(cx, cy), pasoXDer * 0.78f, pasoYDer * 0.62f);
                }
            }
            grietas += 2;
            piezas++;

            // Silueta de gaviota simple planeando en el claro superior derecho.
            Vector2 cGaviota = new(Mathf.Lerp(xTop0, xTop1, 0.48f), Mathf.Lerp(yTop0, yTop1, 0.36f));
            float envergadura = Mathf.Min((xTop1 - xTop0) * 0.76f, (yTop1 - yTop0) * 2.20f);
            float altoAlas = (yTop1 - yTop0) * 0.48f;
            AgregarGaviotaSimple(oscuro, cGaviota, envergadura, altoAlas, u * 0.040f);
            piezas++;

            // Borde inferior: banda horizontal rasgada dejando ver trama de mimbre entrelazada.
            float xInf0 = UVaX(0.06f, w);
            float xInf1 = UVaX(0.94f, w);
            float yInf0 = UVaY(0.006f, h);
            float yInf1 = UVaY(0.155f, h);
            claro.AgregarRectangulo(new Vector2((xInf0 + xInf1) * 0.5f, (yInf0 + yInf1) * 0.5f), xInf1 - xInf0, yInf1 - yInf0);
            oscuro.AgregarSegmento(new Vector2(xInf0, yInf1), new Vector2(xInf1, yInf1), u * 0.028f, u * 0.028f);

            const int celdasH = 10;
            const int celdasV = 2;
            float pasoX = (xInf1 - xInf0) / celdasH;
            float pasoY = (yInf1 - yInf0) / celdasV;
            for (int f = 0; f < celdasV; f++)
            {
                for (int c = 0; c < celdasH; c++)
                {
                    float cx = xInf0 + (c + 0.5f) * pasoX;
                    float cy = yInf0 + (f + 0.5f) * pasoY;
                    ConstructorMallaPlana capa = (f + c) % 2 == 0 ? medio : oscuro;
                    capa.AgregarRectangulo(new Vector2(cx, cy), pasoX * 0.76f, pasoY * 0.62f);
                }
            }
            grietas += 3;
            piezas += 2;
        }

        // =========================================================================
        // SILUETAS COMPUESTAS (PEZ CURVADO, PEZ COLGADO, GAVIOTA, ONDAS, ARCOS)
        // =========================================================================

        static void AgregarPezCurvado(ConstructorMallaPlana oscuro, ConstructorMallaPlana medio, Vector2 centro, float largo)
        {
            // Espina arqueada hacia arriba (salto vivo de izquierda a derecha).
            const int n = 14;
            var bordeSup = new List<Vector2>(n + 1);
            var bordeInf = new List<Vector2>(n + 1);
            var espina = new List<Vector2>(n + 1);

            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n; // 0 = arranque de cola, 1 = hocico
                float x = Mathf.Lerp(-largo * 0.36f, largo * 0.44f, t);
                float arco = Mathf.Sin(t * Mathf.PI) * largo * 0.22f - t * largo * 0.04f;
                espina.Add(centro + new Vector2(x, arco));
            }

            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                Vector2 tang = i == 0
                    ? (espina[1] - espina[0]).normalized
                    : (i == n ? (espina[n] - espina[n - 1]).normalized : (espina[i + 1] - espina[i - 1]).normalized);
                Vector2 norm = new(-tang.y, tang.x);

                float semiAncho;
                if (t < 0.14f)
                    semiAncho = Mathf.Lerp(0.032f, 0.055f, t / 0.14f) * largo;
                else if (t < 0.68f)
                    semiAncho = (0.055f + 0.125f * Mathf.Sin(((t - 0.14f) / 0.54f) * Mathf.PI)) * largo;
                else
                    semiAncho = Mathf.Lerp(0.115f, 0.012f, Mathf.Pow((t - 0.68f) / 0.32f, 1.25f)) * largo;

                bordeSup.Add(espina[i] + norm * semiAncho);
                bordeInf.Add(espina[i] - norm * (semiAncho * 0.85f));
            }

            oscuro.AgregarFranja(bordeInf, bordeSup);

            // Aleta caudal ahorquillada en la cola (izquierda).
            Vector2 colaBase = espina[0];
            Vector2 lobaSup = colaBase + new Vector2(-largo * 0.19f, largo * 0.11f);
            Vector2 lobaInf = colaBase + new Vector2(-largo * 0.16f, -largo * 0.15f);
            Vector2 escotadura = colaBase + new Vector2(-largo * 0.08f, -largo * 0.02f);
            oscuro.AgregarTriangulo(colaBase, lobaSup, escotadura);
            oscuro.AgregarTriangulo(colaBase, escotadura, lobaInf);

            // Aleta dorsal arqueada sobre el lomo y aleta ventral pequeña.
            Vector2 d0 = bordeSup[5];
            Vector2 d1 = bordeSup[9];
            Vector2 dPico = (d0 + d1) * 0.5f + new Vector2(-largo * 0.03f, largo * 0.11f);
            oscuro.AgregarTriangulo(d0, dPico, d1);

            Vector2 v0 = bordeInf[7];
            Vector2 v1 = bordeInf[10];
            Vector2 vPico = (v0 + v1) * 0.5f + new Vector2(-largo * 0.04f, -largo * 0.085f);
            oscuro.AgregarTriangulo(v0, v1, vPico);

            // Ojo y arco de branquia en tono medio para máxima lectura.
            Vector2 posOjo = Vector2.Lerp(espina[n - 2], bordeSup[n - 2], 0.25f);
            medio.AgregarElipse(posOjo, largo * 0.032f, largo * 0.032f, 8, 0f);
            medio.AgregarSegmento(
                Vector2.Lerp(espina[n - 4], bordeSup[n - 4], 0.55f),
                Vector2.Lerp(espina[n - 4], bordeInf[n - 4], 0.55f),
                largo * 0.022f, largo * 0.018f);
        }

        static void AgregarPezColgado(
            ConstructorMallaPlana oscuro, ConstructorMallaPlana medio,
            Vector2 puntoCuerda, float largo, float anchoMax, float inclinacionRad)
        {
            float cos = Mathf.Cos(inclinacionRad);
            float sin = Mathf.Sin(inclinacionRad);
            Vector2 ejeAbajo = new(sin, -cos);
            Vector2 ejeDer = new(cos, sin);

            const int n = 12;
            var izq = new List<Vector2>(n + 1);
            var der = new List<Vector2>(n + 1);

            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n; // 0 = cola arriba, 1 = cabeza abajo
                float semiAncho;
                if (t < 0.16f)
                    semiAncho = Mathf.Lerp(0.42f, 0.13f, t / 0.16f) * anchoMax;
                else if (t < 0.25f)
                    semiAncho = Mathf.Lerp(0.13f, 0.44f, (t - 0.16f) / 0.09f) * anchoMax;
                else if (t < 0.78f)
                    semiAncho = (0.44f + 0.12f * Mathf.Sin(((t - 0.25f) / 0.53f) * Mathf.PI)) * anchoMax;
                else
                    semiAncho = Mathf.Lerp(0.44f, 0.04f, Mathf.Pow((t - 0.78f) / 0.22f, 1.3f)) * anchoMax;

                Vector2 c = puntoCuerda + ejeAbajo * (t * largo);
                izq.Add(c - ejeDer * semiAncho);
                der.Add(c + ejeDer * semiAncho);
            }

            oscuro.AgregarFranja(izq, der);

            // Línea central de pescado abierto al sol.
            medio.AgregarSegmento(
                puntoCuerda + ejeAbajo * (largo * 0.26f),
                puntoCuerda + ejeAbajo * (largo * 0.84f),
                anchoMax * 0.14f, anchoMax * 0.08f);
        }

        static void AgregarGaviotaSimple(
            ConstructorMallaPlana oscuro, Vector2 centro, float envergadura, float alto, float grosorCentro)
        {
            // Dos alas suavemente arqueadas (curvas orgánicas, nunca ángulos de flecha).
            float medioAncho = envergadura * 0.5f;
            const int segAla = 7;

            var alaIzq = new List<Vector2>(segAla + 1);
            var alaDer = new List<Vector2>(segAla + 1);
            for (int i = 0; i <= segAla; i++)
            {
                float t = (float)i / segAla; // 0 = centro cuerpo, 1 = punta del ala
                float x = t * medioAncho;
                float y = Mathf.Sin(t * Mathf.PI * 0.88f) * alto - t * t * alto * 0.34f;
                alaIzq.Add(centro + new Vector2(-x, y));
                alaDer.Add(centro + new Vector2(x, y * 0.94f));
            }

            oscuro.AgregarPolilinea(alaIzq, grosorCentro, grosorCentro * 0.26f, cerrada: false);
            oscuro.AgregarPolilinea(alaDer, grosorCentro, grosorCentro * 0.26f, cerrada: false);
            oscuro.AgregarElipse(centro + new Vector2(0f, -grosorCentro * 0.25f), grosorCentro * 0.85f, grosorCentro * 0.58f, 8, 0f);
        }

        static void AgregarArco(
            ConstructorMallaPlana malla, Vector2 centro, float rx, float ry,
            float angInicio, float angFin, float grosor, int pasos)
        {
            var pts = new List<Vector2>(pasos + 1);
            for (int i = 0; i <= pasos; i++)
            {
                float a = Mathf.Lerp(angInicio, angFin, (float)i / pasos);
                pts.Add(centro + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry));
            }
            malla.AgregarPolilinea(pts, grosor, grosor * 0.55f, cerrada: false);
        }

        static List<Vector2> ConstruirCurvaOndulada(
            float x0, float x1, float yCentro, float amplitud, float ciclos, float fase, int pasos)
        {
            var pts = new List<Vector2>(pasos + 1);
            for (int i = 0; i <= pasos; i++)
            {
                float t = (float)i / pasos;
                float x = Mathf.Lerp(x0, x1, t);
                float y = yCentro + Mathf.Sin(t * Mathf.PI * 2f * ciclos + fase) * amplitud;
                pts.Add(new Vector2(x, y));
            }
            return pts;
        }

        static float UVaX(float u, float ancho) => (u - 0.5f) * ancho;
        static float UVaY(float v, float alto) => (v - 0.5f) * alto;

        static string CalcularFirmaDeForma(
            string etiqueta, int grietas, int piezas,
            ConstructorMallaPlana claro, ConstructorMallaPlana oscuro, ConstructorMallaPlana medio)
        {
            uint hash = 2166136261u;
            MezclarHashMalla(ref hash, 1u, claro);
            MezclarHashMalla(ref hash, 2u, oscuro);
            MezclarHashMalla(ref hash, 3u, medio);

            int totalVerts = claro.CuentaVertices + oscuro.CuentaVertices + medio.CuentaVertices;
            int totalTris = claro.CuentaTriangulos + oscuro.CuentaTriangulos + medio.CuentaTriangulos;
            return $"{etiqueta}|g={grietas}|p={piezas}|v={totalVerts}|t={totalTris}|h={hash:X8}";
        }

        static void MezclarHashMalla(ref uint hash, uint idCapa, ConstructorMallaPlana m)
        {
            hash = (hash ^ idCapa) * 16777619u;
            int n = m.CuentaVertices;
            hash = (hash ^ (uint)n) * 16777619u;
            for (int i = 0; i < n; i++)
            {
                Vector3 v = m.Vertice(i);
                uint qx = (uint)Mathf.RoundToInt(v.x * 2000f);
                uint qy = (uint)Mathf.RoundToInt(v.y * 2000f);
                hash = (hash ^ qx) * 16777619u;
                hash = (hash ^ qy) * 16777619u;
            }
        }

        // =========================================================================
        // CONSTRUCTOR DE MALLAS PLANAS ORIENTADAS A +Z (EN COORDENADAS DE VISTA)
        // =========================================================================

        sealed class ConstructorMallaPlana
        {
            readonly List<Vector3> verts = new(128);
            readonly List<Vector3> norms = new(128);
            readonly List<Vector2> uvs = new(128);
            readonly List<int> tris = new(256);
            readonly float invAncho;
            readonly float invAlto;

            public int CuentaVertices => verts.Count;
            public int CuentaTriangulos => tris.Count / 3;
            public Vector3 Vertice(int indice) => verts[indice];

            public ConstructorMallaPlana(float ancho, float alto)
            {
                invAncho = 1f / Mathf.Max(0.001f, ancho);
                invAlto = 1f / Mathf.Max(0.001f, alto);
            }

            /// <summary>
            /// Añade un triángulo desde coordenadas de vista (sx = derecha vista, sy = arriba)
            /// a coordenadas locales del afiche (-sx, sy, 0) con sentido de giro visible desde +Z.
            /// </summary>
            public void AgregarTriangulo(Vector2 a, Vector2 b, Vector2 c)
            {
                float cruz = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (Mathf.Abs(cruz) < 1e-8f) return;

                // En coordenadas locales (-sx, sy, 0), el giro horario en vista (cruz < 0) da normal +Z.
                if (cruz > 0f)
                {
                    Vector2 tmp = b;
                    b = c;
                    c = tmp;
                }

                int i0 = AnadirVertice(a);
                int i1 = AnadirVertice(b);
                int i2 = AnadirVertice(c);
                tris.Add(i0);
                tris.Add(i1);
                tris.Add(i2);
            }

            public void AgregarPoligonoEstrella(Vector2 centro, IReadOnlyList<Vector2> contorno)
            {
                if (contorno == null || contorno.Count < 3) return;
                int n = contorno.Count;
                for (int i = 0; i < n; i++)
                    AgregarTriangulo(centro, contorno[i], contorno[(i + 1) % n]);
            }

            public void AgregarFranja(IReadOnlyList<Vector2> bordeA, IReadOnlyList<Vector2> bordeB)
            {
                if (bordeA == null || bordeB == null) return;
                int n = Mathf.Min(bordeA.Count, bordeB.Count);
                for (int i = 0; i < n - 1; i++)
                {
                    AgregarTriangulo(bordeA[i], bordeB[i], bordeB[i + 1]);
                    AgregarTriangulo(bordeA[i], bordeB[i + 1], bordeA[i + 1]);
                }
            }

            public void AgregarRectangulo(Vector2 centro, float ancho, float alto, float anguloRad = 0f)
            {
                float hw = ancho * 0.5f;
                float hh = alto * 0.5f;
                float cos = Mathf.Cos(anguloRad);
                float sin = Mathf.Sin(anguloRad);
                Vector2 ex = new(cos * hw, sin * hw);
                Vector2 ey = new(-sin * hh, cos * hh);

                Vector2 p0 = centro - ex - ey;
                Vector2 p1 = centro - ex + ey;
                Vector2 p2 = centro + ex + ey;
                Vector2 p3 = centro + ex - ey;
                AgregarTriangulo(p0, p1, p2);
                AgregarTriangulo(p0, p2, p3);
            }

            public void AgregarSegmento(Vector2 a, Vector2 b, float grosorA, float grosorB)
            {
                Vector2 d = b - a;
                float len = d.magnitude;
                if (len < 1e-5f) return;
                Vector2 perp = new(-d.y / len, d.x / len);
                float ha = grosorA * 0.5f;
                float hb = grosorB * 0.5f;

                Vector2 a0 = a - perp * ha;
                Vector2 a1 = a + perp * ha;
                Vector2 b1 = b + perp * hb;
                Vector2 b0 = b - perp * hb;
                AgregarTriangulo(a0, a1, b1);
                AgregarTriangulo(a0, b1, b0);
            }

            public void AgregarPolilinea(IReadOnlyList<Vector2> puntos, float grosorInicio, float grosorFin, bool cerrada)
            {
                if (puntos == null || puntos.Count < 2) return;
                int n = puntos.Count;
                int totalTramos = cerrada ? n : n - 1;
                if (totalTramos < 1) return;

                var izq = new Vector2[n];
                var der = new Vector2[n];

                for (int i = 0; i < n; i++)
                {
                    float t = n > 1 ? (float)i / (n - 1) : 0f;
                    float medioGrosor = Mathf.Lerp(grosorInicio, grosorFin, cerrada ? 0f : t) * 0.5f;

                    Vector2 dirAnt = Vector2.zero;
                    Vector2 dirSig = Vector2.zero;
                    bool tieneAnt = cerrada || i > 0;
                    bool tieneSig = cerrada || i < n - 1;

                    if (tieneAnt)
                    {
                        Vector2 pAnt = puntos[(i - 1 + n) % n];
                        Vector2 d = puntos[i] - pAnt;
                        if (d.sqrMagnitude > 1e-10f) dirAnt = d.normalized;
                    }
                    if (tieneSig)
                    {
                        Vector2 pSig = puntos[(i + 1) % n];
                        Vector2 d = pSig - puntos[i];
                        if (d.sqrMagnitude > 1e-10f) dirSig = d.normalized;
                    }

                    Vector2 nAnt = new(-dirAnt.y, dirAnt.x);
                    Vector2 nSig = new(-dirSig.y, dirSig.x);
                    Vector2 offset;

                    if (dirAnt.sqrMagnitude < 0.5f)
                    {
                        offset = nSig * medioGrosor;
                    }
                    else if (dirSig.sqrMagnitude < 0.5f)
                    {
                        offset = nAnt * medioGrosor;
                    }
                    else
                    {
                        Vector2 bis = nAnt + nSig;
                        if (bis.sqrMagnitude < 1e-5f)
                        {
                            offset = nSig * medioGrosor;
                        }
                        else
                        {
                            bis.Normalize();
                            float denom = Mathf.Max(0.45f, Vector2.Dot(bis, nSig));
                            offset = bis * Mathf.Min(medioGrosor / denom, medioGrosor * 2.1f);
                        }
                    }

                    izq[i] = puntos[i] + offset;
                    der[i] = puntos[i] - offset;
                }

                for (int i = 0; i < totalTramos; i++)
                {
                    int sig = (i + 1) % n;
                    AgregarTriangulo(der[i], izq[i], izq[sig]);
                    AgregarTriangulo(der[i], izq[sig], der[sig]);
                }
            }

            public void AgregarElipse(Vector2 centro, float rx, float ry, int segmentos, float anguloRad)
            {
                int n = Mathf.Max(6, segmentos);
                float cos = Mathf.Cos(anguloRad);
                float sin = Mathf.Sin(anguloRad);
                var contorno = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    float lx = Mathf.Cos(a) * rx;
                    float ly = Mathf.Sin(a) * ry;
                    contorno[i] = centro + new Vector2(lx * cos - ly * sin, lx * sin + ly * cos);
                }
                AgregarPoligonoEstrella(centro, contorno);
            }

            public void AgregarAnillo(Vector2 centro, float rxExt, float ryExt, float rxInt, float ryInt, int segmentos, float anguloRad)
            {
                int n = Mathf.Max(6, segmentos);
                float cos = Mathf.Cos(anguloRad);
                float sin = Mathf.Sin(anguloRad);
                var ext = new Vector2[n + 1];
                var intr = new Vector2[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float a = (i % n) * Mathf.PI * 2f / n;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float ex = ca * rxExt, ey = sa * ryExt;
                    float ix = ca * rxInt, iy = sa * ryInt;
                    ext[i] = centro + new Vector2(ex * cos - ey * sin, ex * sin + ey * cos);
                    intr[i] = centro + new Vector2(ix * cos - iy * sin, ix * sin + iy * cos);
                }
                AgregarFranja(intr, ext);
            }

            public void AgregarGota(Vector2 centro, float ancho, float alto, float inclinacionRad)
            {
                // Gota redondeada abajo y apuntada arriba (sin aspecto de flecha).
                const int n = 16;
                float cos = Mathf.Cos(inclinacionRad);
                float sin = Mathf.Sin(inclinacionRad);
                var contorno = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    float s = Mathf.Sin(a);
                    float c = Mathf.Cos(a);
                    // Curva de gota: estrecha arriba (s > 0), redonda abajo (s < 0).
                    float factorX = 0.5f * (1f - 0.58f * s) * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Max(0f, s) * 0.35f), 0.7f);
                    float lx = c * ancho * factorX;
                    float ly = s * alto * 0.5f;
                    contorno[i] = centro + new Vector2(lx * cos - ly * sin, lx * sin + ly * cos);
                }
                AgregarPoligonoEstrella(centro, contorno);
            }

            public Mesh ConstruirMalla(string nombre)
            {
                if (tris.Count == 0) return null;
                var malla = new Mesh
                {
                    name = nombre,
                    hideFlags = HideFlags.DontSave,
                };
                malla.SetVertices(verts);
                malla.SetNormals(norms);
                malla.SetUVs(0, uvs);
                malla.SetTriangles(tris, 0);
                malla.RecalculateBounds();
                return malla;
            }

            int AnadirVertice(Vector2 vista)
            {
                int idx = verts.Count;
                verts.Add(new Vector3(-vista.x, vista.y, 0f));
                norms.Add(Vector3.forward);
                uvs.Add(new Vector2(vista.x * invAncho + 0.5f, vista.y * invAlto + 0.5f));
                return idx;
            }
        }
    }
}
