using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mundo2
{
    /// <summary>
    /// Construye y anima en escena todos los elementos visuales del juego callejero de los Almacenes:
    /// - Fuentes de manchas (pintura, tres cajas Produit de France con melaza/sal/tierra roja, dos manchas del café, hielo).
    /// - Huellas humanas variadas (suela orgánica izquierda y derecha con gotas irregulares) frente a huellas impresas
    ///   idénticas de la Silueta (marco rectangular impreso de catálogo), ambas con visibilidad luminosa idéntica.
    /// - Destinos reales, señuelos de sello de catálogo con animación de error, carretillas y sombra de grúa móviles,
    ///   velo de tinte en la línea y hoja de dibujo llevada como cometa para colgar en el saco de café.
    /// Sin luces dinámicas nuevas y sin MeshCollider.
    /// </summary>
    /// <summary>
    /// Lectura estrictamente visual de una huella pintada en el suelo (solo geometría y opacidad visibles,
    /// nunca expone si pertenece a persona o a la Silueta).
    /// </summary>
    public readonly struct HuellaVisibleEnEscena
    {
        public readonly Vector3 Posicion;
        public readonly float AnguloGrados;
        public readonly float AnchoVisual;
        public readonly float LargoVisual;
        public readonly float OpacidadVisible;
        public readonly Texture TexturaVisible;

        public HuellaVisibleEnEscena(
            Vector3 posicion,
            float anguloGrados,
            float anchoVisual,
            float largoVisual,
            float opacidadVisible,
            Texture texturaVisible)
        {
            Posicion = posicion;
            AnguloGrados = anguloGrados;
            AnchoVisual = anchoVisual;
            LargoVisual = largoVisual;
            OpacidadVisible = opacidadVisible;
            TexturaVisible = texturaVisible;
        }
    }

    public sealed class VisualRastrosAlmacenes : MonoBehaviour
    {
        sealed class NodoHuella
        {
            public RamaDeRastro Rama;
            public int Indice;
            public GameObject Raiz;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock Bloque;
            public Vector3 EscalaBase;
            public GameObject GotaRefresco;
            public bool BloqueAplicado;
            public float UltimaVis = -1f;
            public bool UltimoContraste;
        }

        sealed class NodoDestino
        {
            public RamaDeRastro Rama;
            public GameObject Raiz;
            public Transform ParteAnimada;
            public float TiempoSacudida;
            public bool SacudidaPendienteLimpiar;
        }

        sealed class NodoFuente
        {
            public FuenteDeManchaAlmacenes Fuente;
            public GameObject Raiz;
            public MeshRenderer RendererCharco;
        }

        sealed class NodoObstaculo
        {
            public ObstaculoMovilAlmacenes Datos;
            public Transform Transform;
        }

        static readonly int IdColor = Shader.PropertyToID("_Color");
        static readonly int IdBaseColor = Shader.PropertyToID("_BaseColor");

        static Texture2D texHuellaHumanaIzq;
        static Texture2D texHuellaHumanaDer;
        static Texture2D texHuellaSiluetaImpresa;
        static Texture2D texCharcoMancha;
        static Texture2D texSombraGrua;
        static Texture2D texHojaCultiva;
        static Texture2D texHojaCarga;
        static Texture2D texHojaSelloFalso;
        static bool ganchoSalidaTexturasRegistrado;

        static void AsegurarGanchoSalidaTexturas()
        {
            if (ganchoSalidaTexturasRegistrado) return;
            ganchoSalidaTexturasRegistrado = true;
            Application.quitting += LiberarTexturasEstaticas;
        }

        public static void LiberarTexturasEstaticas()
        {
            DestruirTexturaEstatica(ref texHuellaHumanaIzq);
            DestruirTexturaEstatica(ref texHuellaHumanaDer);
            DestruirTexturaEstatica(ref texHuellaSiluetaImpresa);
            DestruirTexturaEstatica(ref texCharcoMancha);
            DestruirTexturaEstatica(ref texSombraGrua);
            DestruirTexturaEstatica(ref texHojaCultiva);
            DestruirTexturaEstatica(ref texHojaCarga);
            DestruirTexturaEstatica(ref texHojaSelloFalso);
        }

        static void DestruirTexturaEstatica(ref Texture2D tex)
        {
            if (!tex) return;
            if (Application.isPlaying) Destroy(tex);
            else DestroyImmediate(tex);
            tex = null;
        }

        readonly List<NodoFuente> nodosFuente = new();
        readonly List<NodoHuella> nodosHuella = new();
        readonly List<NodoDestino> nodosDestino = new();
        readonly List<NodoObstaculo> nodosObstaculo = new();
        readonly List<Material> materialesCreados = new();

        Transform raizDinamica;
        Material matHuellaHumanaIzq;
        Material matHuellaHumanaDer;
        Material matHuellaSilueta;
        Material matCharco;
        Material matGrisallaOscura;
        Material matGrisallaMadera;
        Material matHojaDestinoCultiva;
        Material matHojaDestinoCarga;
        Material matSombraGrua;

        // Velo de tinte sobre el hilo de tinta al beber una mancha.
        LineRenderer veloLinea;
        Material matVeloLinea;
        Transform gotaPunta;
        MeshRenderer rendererGotaPunta;
        Material matGotaPunta;
        Vector3[] bufferPuntosLinea = new Vector3[32];
        readonly Gradient gradienteVelo = new();
        readonly GradientColorKey[] coloresVelo = new GradientColorKey[2];
        readonly GradientAlphaKey[] alfasVelo = new GradientAlphaKey[3];
        HiloDeTinta hiloLineaCache;
        LineRenderer lrBaseCache;
        Camera camaraCometaCache;
        string ultimoIdDibujoCometa;
        int ultimaPersonaColgadaEstado = -1;
        bool obstaculosCongeladosReducido;

        // Hoja de dibujo llevada como cometa en Acto 3 (combinar con el Mercado) y colgada sobre el saco.
        Transform hojaCometa;
        MeshRenderer rendererHojaCometa;
        Material matHojaCometa;
        Transform hojaColgadaSaco;
        MeshRenderer rendererHojaColgada;
        Material matHojaColgada;
        Vector3 posCometaActual;
        bool cometaInicializada;

        public int CantidadHuellasVisuales => nodosHuella.Count;
        public int CantidadHuellasVisibles { get; private set; }
        public bool HojaCometaVisible => hojaCometa && hojaCometa.gameObject.activeSelf;
        public bool HojaColgadaEnSacoVisible => hojaColgadaSaco && hojaColgadaSaco.gameObject.activeSelf;
        public bool VeloLineaVisible => veloLinea && veloLinea.enabled && veloLinea.positionCount >= 2;

        public void ConstruirParaDistribucion(DistribucionPartidaAlmacenes dist)
        {
            LimpiarDinamicos();
            if (dist == null) return;

            AsegurarMaterialesYTexturas();

            var goRaiz = new GameObject("VisualesDinamicosAlmacenes");
            goRaiz.transform.SetParent(transform, false);
            raizDinamica = goRaiz.transform;

            ConstruirFuentes(dist);
            ConstruirRamasYDestinos(dist);
            ConstruirObstaculosMoviles(dist);
            AsegurarVeloYHoja(dist);
        }

        public void Actualizar(
            float dt,
            LogicaJuegoAlmacenes logica,
            FiguraEterea figura,
            HiloDeTinta hilo)
        {
            if (logica == null || logica.Distribucion == null) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            bool altoContraste = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;

            ActualizarHuellas(logica, altoContraste);
            ActualizarDestinos(dt, logica, reducir);
            ActualizarObstaculos(logica, reducir);
            ActualizarVeloDeLinea(logica, hilo);
            ActualizarHojaCometaYSaco(dt, logica, figura, hilo, reducir);
        }

        public void DispararAnimacionError(EscenaErrorAlmacenes error)
        {
            if (!error.Existe) return;
            for (int i = 0; i < nodosDestino.Count; i++)
            {
                NodoDestino nd = nodosDestino[i];
                if (!string.IsNullOrEmpty(error.IdRama) &&
                    string.Equals(nd.Rama.IdRama, error.IdRama, StringComparison.Ordinal))
                {
                    nd.TiempoSacudida = 1.15f;
                    return;
                }
            }
        }

        public Transform BuscarTransformDestino(string idRama)
        {
            for (int i = 0; i < nodosDestino.Count; i++)
                if (string.Equals(nodosDestino[i].Rama.IdRama, idRama, StringComparison.Ordinal))
                    return nodosDestino[i].Raiz ? nodosDestino[i].Raiz.transform : null;
            return null;
        }

        public Transform BuscarTransformFuente(TipoRastroAlmacenes tipo)
        {
            for (int i = 0; i < nodosFuente.Count; i++)
                if (nodosFuente[i].Fuente.TipoRastro == tipo)
                    return nodosFuente[i].Raiz ? nodosFuente[i].Raiz.transform : null;
            return null;
        }

        /// <summary>
        /// Devuelve únicamente la geometría visible de las huellas actualmente activas en escena
        /// (sin exponer su origen interno), para inspección visual y pruebas de piloto sin trampas.
        /// </summary>
        public void RecogerHuellasVisiblesParaPercepcion(List<HuellaVisibleEnEscena> destino)
        {
            destino.Clear();
            for (int i = 0; i < nodosHuella.Count; i++)
            {
                NodoHuella nh = nodosHuella[i];
                if (!nh.Raiz || !nh.Raiz.activeInHierarchy || !nh.Renderer) continue;
                Transform tr = nh.Raiz.transform;
                nh.Renderer.GetPropertyBlock(nh.Bloque);
                Color col = nh.Bloque.GetColor(IdColor);
                destino.Add(new HuellaVisibleEnEscena(
                    tr.position,
                    tr.eulerAngles.y,
                    tr.localScale.x,
                    tr.localScale.y,
                    col.a,
                    nh.Renderer.sharedMaterial ? nh.Renderer.sharedMaterial.mainTexture : null));
            }
        }

        void OnDestroy()
        {
            LimpiarDinamicos();
            for (int i = 0; i < materialesCreados.Count; i++)
                if (materialesCreados[i]) Destroy(materialesCreados[i]);
            materialesCreados.Clear();
            if (matVeloLinea) Destroy(matVeloLinea);
            if (matGotaPunta) Destroy(matGotaPunta);
            if (matHojaCometa) Destroy(matHojaCometa);
            if (matHojaColgada) Destroy(matHojaColgada);
        }

        void LimpiarDinamicos()
        {
            nodosFuente.Clear();
            nodosHuella.Clear();
            nodosDestino.Clear();
            nodosObstaculo.Clear();
            CantidadHuellasVisibles = 0;
            cometaInicializada = false;
            obstaculosCongeladosReducido = false;

            if (raizDinamica)
            {
                if (Application.isPlaying) Destroy(raizDinamica.gameObject);
                else DestroyImmediate(raizDinamica.gameObject);
                raizDinamica = null;
            }
        }

        void ConstruirFuentes(DistribucionPartidaAlmacenes dist)
        {
            var cont = new GameObject("FuentesDeMancha").transform;
            cont.SetParent(raizDinamica, false);

            for (int i = 0; i < dist.Fuentes.Count; i++)
            {
                FuenteDeManchaAlmacenes f = dist.Fuentes[i];
                var nodo = new GameObject("Fuente_" + f.IdFuente);
                nodo.transform.SetParent(cont, false);
                nodo.transform.position = f.Posicion;

                Color col = DatosRastroAlmacenes.ColorDeRastro(f.TipoRastro);

                // Charco pintado en el suelo con borde orgánico legible en grises y color (sin cajas de color sueltas).
                GameObject charco = CrearQuadSuelo("CharcoMancha", nodo.transform, new Vector3(0f, 0.020f, 0f), 0f,
                    new Vector2(1.36f, 1.22f), matCharco);
                MeshRenderer mr = charco.GetComponent<MeshRenderer>();
                var b = new MaterialPropertyBlock();
                Color tint = new(col.r, col.g, col.b, 0.94f);
                b.SetColor(IdColor, tint);
                b.SetColor(IdBaseColor, tint);
                mr.SetPropertyBlock(b);

                // Las tres cajas de Acto 2 usan solo una marca táctil de madera en grisalla junto al charco;
                // las cajas reales con láminas PRODUCTO DE FRANCIA ya están en desarrollo-cajas.
                if (f.IndiceRanuraCaja >= 0)
                {
                    CrearCajaVisual(nodo.transform, "TarimaManchaCaja", new Vector3(0f, 0.08f, 0.54f),
                        new Vector3(0.86f, 0.16f, 0.72f), matGrisallaMadera);
                    CrearCajaVisual(nodo.transform, "CajaEstibaGrisalla", new Vector3(0f, 0.48f, 0.54f),
                        new Vector3(0.76f, 0.66f, 0.64f), matGrisallaMadera);
                }

                nodosFuente.Add(new NodoFuente { Fuente = f, Raiz = nodo, RendererCharco = mr });
            }
        }

        void ConstruirRamasYDestinos(DistribucionPartidaAlmacenes dist)
        {
            var contRamas = new GameObject("RamasDeHuellas").transform;
            contRamas.SetParent(raizDinamica, false);
            var contDestinos = new GameObject("DestinosDeRastro").transform;
            contDestinos.SetParent(raizDinamica, false);

            for (int r = 0; r < dist.Ramas.Count; r++)
            {
                RamaDeRastro rama = dist.Ramas[r];
                var goRama = new GameObject("Rama_" + rama.IdRama);
                goRama.transform.SetParent(contRamas, false);

                var refrescos = new HashSet<int>(rama.IndicesRefresco);
                for (int i = 0; i < rama.Huellas.Length; i++)
                {
                    HuellaGenerada h = rama.Huellas[i];
                    Material mat = h.Origen == OrigenHuella.SiluetaImpresa
                        ? matHuellaSilueta
                        : (h.EsPieIzquierdo ? matHuellaHumanaIzq : matHuellaHumanaDer);

                    Vector2 tam = h.Origen == OrigenHuella.SiluetaImpresa
                        ? new Vector2(0.48f, 0.62f)
                        : new Vector2(0.36f * h.EscalaAncho, 0.56f * h.EscalaLargo);

                    GameObject quad = CrearQuadSuelo($"Huella_{i:D2}", goRama.transform,
                        new Vector3(h.Posicion.x, 0.024f, h.Posicion.z),
                        h.AnguloGrados, tam, mat);

                    GameObject gotaRef = null;
                    if (refrescos.Contains(i))
                    {
                        gotaRef = CrearQuadSuelo("GotaRefresco", quad.transform,
                            new Vector3(0.28f, 0.002f, 0f), 0f, new Vector2(0.44f, 0.44f), matCharco);
                    }

                    quad.SetActive(false);
                    nodosHuella.Add(new NodoHuella
                    {
                        Rama = rama,
                        Indice = i,
                        Raiz = quad,
                        Renderer = quad.GetComponent<MeshRenderer>(),
                        Bloque = new MaterialPropertyBlock(),
                        EscalaBase = quad.transform.localScale,
                        GotaRefresco = gotaRef,
                    });
                }

                ConstruirDestinoDeRama(contDestinos, rama);
            }
        }

        void ConstruirDestinoDeRama(Transform padre, RamaDeRastro rama)
        {
            var nodo = new GameObject("Destino_" + rama.IdRama);
            nodo.transform.SetParent(padre, false);
            nodo.transform.position = rama.PuntoDestino;

            Transform animada;
            if (rama.Origen == OrigenHuella.SiluetaImpresa)
            {
                // Señuelo impreso de la Silueta: prensa de rodillo de madera y hierro en grisalla con marca impresa en el suelo.
                CrearCajaVisual(nodo.transform, "BasePrensaSenuelo", new Vector3(0f, 0.32f, 0f),
                    new Vector3(0.84f, 0.64f, 0.66f), matGrisallaMadera);
                Transform sello = CrearCajaVisual(nodo.transform, "PrensaSelloMecanico", new Vector3(0f, 0.78f, 0f),
                    new Vector3(0.42f, 0.26f, 0.46f), matGrisallaOscura);
                CrearCajaVisual(sello, "MangoPrensa", new Vector3(0f, 0.22f, 0f),
                    new Vector3(0.10f, 0.24f, 0.10f), matGrisallaOscura);
                GameObject selloSuelo = CrearQuadSuelo("MarcaSelloDestino", nodo.transform,
                    new Vector3(0f, 0.026f, -0.58f), 0f, new Vector2(0.56f, 0.70f), matHuellaSilueta);
                var b = new MaterialPropertyBlock();
                Color c = PaletaImpresa.Carmin;
                b.SetColor(IdColor, c);
                b.SetColor(IdBaseColor, c);
                selloSuelo.GetComponent<MeshRenderer>().SetPropertyBlock(b);
                animada = sello;
            }
            else if (rama.TipoRastro == TipoRastroAlmacenes.PinturaFresca)
            {
                // Par de botas manchadas de pintura fresca y bote en grisalla en el punto elegido por la semilla.
                Transform grupo = new GameObject("BotasPinturaDestino").transform;
                grupo.SetParent(nodo.transform, false);
                CrearCajaVisual(grupo, "BotaIzq", new Vector3(-0.18f, 0.16f, 0.06f), new Vector3(0.18f, 0.32f, 0.38f), matGrisallaOscura);
                CrearCajaVisual(grupo, "BotaDer", new Vector3(0.18f, 0.16f, -0.04f), new Vector3(0.18f, 0.32f, 0.38f), matGrisallaOscura);
                CrearCajaVisual(grupo, "BotePintura", new Vector3(0.46f, 0.20f, 0.08f), new Vector3(0.28f, 0.40f, 0.28f), matGrisallaMadera);
                animada = grupo;
            }
            else if (rama.TipoRastro is TipoRastroAlmacenes.CafeCultiva or TipoRastroAlmacenes.CafeCarga)
            {
                // Atril pintado sosteniendo la hoja del dibujo que se llevará al saco de café (combinar con el Mercado).
                Transform atril = new GameObject("AtrilDibujoCafe").transform;
                atril.SetParent(nodo.transform, false);
                CrearCajaVisual(atril, "PataAtril", new Vector3(0f, 0.56f, 0f), new Vector3(0.12f, 1.12f, 0.12f), matGrisallaMadera);
                GameObject hoja = GameObject.CreatePrimitive(PrimitiveType.Quad);
                hoja.name = "HojaDibujoDestino";
                DestruirColision(hoja);
                hoja.transform.SetParent(atril, false);
                hoja.transform.localPosition = new Vector3(0f, 1.24f, -0.08f);
                hoja.transform.localScale = new Vector3(0.86f, 0.64f, 1f);
                var matHoja = rama.TipoRastro == TipoRastroAlmacenes.CafeCarga ? matHojaDestinoCarga : matHojaDestinoCultiva;
                hoja.GetComponent<MeshRenderer>().sharedMaterial = matHoja;
                hoja.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                animada = hoja.transform;
            }
            else
            {
                // Origen real de carga (barril de melaza, cesta de sal, bulto de tierra roja o cajón de hielo).
                Transform bulto = new GameObject("CargaOrigenReal").transform;
                bulto.SetParent(nodo.transform, false);
                CrearCajaVisual(bulto, "TarimaOrigen", new Vector3(0f, 0.09f, 0f), new Vector3(1.12f, 0.18f, 0.92f), matGrisallaMadera);
                CrearEsferaVisual(bulto, "BultoMercancia", new Vector3(0f, 0.52f, 0f), new Vector3(0.76f, 0.72f, 0.68f), matGrisallaOscura);
                animada = bulto;
            }

            nodosDestino.Add(new NodoDestino { Rama = rama, Raiz = nodo, ParteAnimada = animada });
        }

        void ConstruirObstaculosMoviles(DistribucionPartidaAlmacenes dist)
        {
            var cont = new GameObject("TransitoMuelle").transform;
            cont.SetParent(raizDinamica, false);

            for (int i = 0; i < dist.Obstaculos.Count; i++)
            {
                ObstaculoMovilAlmacenes obs = dist.Obstaculos[i];
                var go = new GameObject("Obstaculo_" + obs.IdObstaculo);
                go.transform.SetParent(cont, false);
                go.transform.position = obs.PuntoA;

                if (obs.EsGrua)
                {
                    // Sombra pintada de un fardo colgado de la grúa cruzando el patio (sin bloquear cámara).
                    CrearQuadSuelo("SombraFardoGrua", go.transform, new Vector3(0f, 0.028f, 0f), 0f,
                        new Vector2(obs.Radio * 2.1f, obs.Radio * 1.7f), matSombraGrua);
                }
                else
                {
                    // Carretilla portuaria ligera en tránsito (sin MeshCollider, visible en 320 px grises).
                    CrearCajaVisual(go.transform, "PlataformaCarretilla", new Vector3(0f, 0.34f, 0f),
                        new Vector3(0.94f, 0.12f, 1.38f), matGrisallaMadera);
                    CrearCajaVisual(go.transform, "CargaCarretilla", new Vector3(0f, 0.76f, -0.05f),
                        new Vector3(0.74f, 0.72f, 0.92f), matGrisallaOscura);
                    CrearCajaVisual(go.transform, "AsaCarretilla", new Vector3(0f, 0.88f, 0.68f),
                        new Vector3(0.84f, 0.10f, 0.10f), matGrisallaOscura);
                }

                nodosObstaculo.Add(new NodoObstaculo { Datos = obs, Transform = go.transform });
            }
        }

        void AsegurarVeloYHoja(DistribucionPartidaAlmacenes dist)
        {
            Shader shSprites = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");

            if (!veloLinea)
            {
                var goVelo = new GameObject("VeloTinteJuegoAlmacenes");
                goVelo.hideFlags = HideFlags.DontSave;
                goVelo.transform.SetParent(transform, false);
                veloLinea = goVelo.AddComponent<LineRenderer>();
                veloLinea.useWorldSpace = true;
                veloLinea.shadowCastingMode = ShadowCastingMode.Off;
                veloLinea.receiveShadows = false;
                veloLinea.numCornerVertices = 4;
                veloLinea.numCapVertices = 4;
                veloLinea.sortingOrder = 13;
                veloLinea.widthCurve = new AnimationCurve(
                    new Keyframe(0f, 0.06f),
                    new Keyframe(0.35f, 0.135f),
                    new Keyframe(0.82f, 0.11f),
                    new Keyframe(1f, 0.06f));
                matVeloLinea = new Material(shSprites) { hideFlags = HideFlags.DontSave, renderQueue = 3105 };
                veloLinea.sharedMaterial = matVeloLinea;
                veloLinea.enabled = false;

                GameObject gota = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                gota.name = "GotaTinteJuegoAlmacenes";
                gota.hideFlags = HideFlags.DontSave;
                DestruirColision(gota);
                gota.transform.SetParent(transform, false);
                gotaPunta = gota.transform;
                rendererGotaPunta = gota.GetComponent<MeshRenderer>();
                rendererGotaPunta.shadowCastingMode = ShadowCastingMode.Off;
                rendererGotaPunta.receiveShadows = false;
                matGotaPunta = new Material(shSprites) { hideFlags = HideFlags.DontSave };
                rendererGotaPunta.sharedMaterial = matGotaPunta;
                gota.SetActive(false);
            }

            if (!hojaCometa)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "HojaDibujoCometaAlmacenes";
                q.hideFlags = HideFlags.DontSave;
                DestruirColision(q);
                q.transform.SetParent(transform, false);
                q.transform.localScale = new Vector3(0.68f, 0.50f, 1f);
                hojaCometa = q.transform;
                rendererHojaCometa = q.GetComponent<MeshRenderer>();
                rendererHojaCometa.shadowCastingMode = ShadowCastingMode.Off;
                rendererHojaCometa.receiveShadows = false;
                matHojaCometa = new Material(shSprites) { hideFlags = HideFlags.DontSave, renderQueue = 3080 };
                rendererHojaCometa.sharedMaterial = matHojaCometa;
                q.SetActive(false);
            }

            if (!hojaColgadaSaco)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "HojaColgadaSacoCafe";
                q.hideFlags = HideFlags.DontSave;
                DestruirColision(q);
                q.transform.SetParent(transform, false);
                q.transform.position = dist.PosicionSacoCafe + new Vector3(0f, 2.74f, 0.14f);
                q.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                q.transform.localScale = new Vector3(1.18f, 0.84f, 1f);
                hojaColgadaSaco = q.transform;
                rendererHojaColgada = q.GetComponent<MeshRenderer>();
                rendererHojaColgada.shadowCastingMode = ShadowCastingMode.Off;
                rendererHojaColgada.receiveShadows = false;
                matHojaColgada = new Material(shSprites) { hideFlags = HideFlags.DontSave, renderQueue = 3070 };
                rendererHojaColgada.sharedMaterial = matHojaColgada;
                q.SetActive(false);
            }
        }

        void ActualizarHuellas(LogicaJuegoAlmacenes logica, bool altoContraste)
        {
            LogicaSecadoYSeguimiento seg = logica.Seguimiento;
            if (!seg.EstaMojada && CantidadHuellasVisibles == 0)
                return;

            int visibles = 0;

            for (int i = 0; i < nodosHuella.Count; i++)
            {
                NodoHuella nh = nodosHuella[i];
                if (!nh.Raiz || !nh.Renderer) continue;

                float vis = seg.CalcularVisibilidadHuella(nh.Rama, nh.Indice);
                bool activa = vis > 0.03f;
                if (nh.Raiz.activeSelf != activa) nh.Raiz.SetActive(activa);
                if (!activa) continue;

                visibles++;
                if (!nh.BloqueAplicado ||
                    nh.UltimoContraste != altoContraste ||
                    Mathf.Abs(vis - nh.UltimaVis) > 0.004f)
                {
                    nh.BloqueAplicado = true;
                    nh.UltimaVis = vis;
                    nh.UltimoContraste = altoContraste;

                    Color baseCol = DatosRastroAlmacenes.ColorDeRastro(nh.Rama.TipoRastro);
                    if (altoContraste)
                        baseCol = Color.Lerp(baseCol, new Color(0.05f, 0.05f, 0.07f, 1f), 0.35f);

                    // Regla estricta: exactamente la misma opacidad y brillo para huellas humanas e impresas.
                    Color finalCol = new(baseCol.r, baseCol.g, baseCol.b, Mathf.Clamp01(vis * 0.96f));
                    nh.Bloque.SetColor(IdColor, finalCol);
                    nh.Bloque.SetColor(IdBaseColor, finalCol);
                    nh.Renderer.SetPropertyBlock(nh.Bloque);
                }

                if (nh.GotaRefresco)
                {
                    bool mostrarGota = vis > 0.2f;
                    if (nh.GotaRefresco.activeSelf != mostrarGota)
                        nh.GotaRefresco.SetActive(mostrarGota);
                }
            }

            CantidadHuellasVisibles = visibles;
        }

        void ActualizarDestinos(float dt, LogicaJuegoAlmacenes logica, bool reducir)
        {
            ActoAlmacenes acto = logica.ActoActual;

            for (int i = 0; i < nodosDestino.Count; i++)
            {
                NodoDestino nd = nodosDestino[i];
                if (!nd.Raiz) continue;

                bool visible = nd.Rama.TipoRastro switch
                {
                    TipoRastroAlmacenes.PinturaFresca => !logica.Estado.umbralPinturaResuelto,
                    TipoRastroAlmacenes.Melaza => acto >= ActoAlmacenes.TorcerCajasYSilueta && !logica.Estado.melazaResuelta,
                    TipoRastroAlmacenes.Sal => acto >= ActoAlmacenes.TorcerCajasYSilueta && !logica.Estado.salResuelta,
                    TipoRastroAlmacenes.TierraRoja => acto >= ActoAlmacenes.TorcerCajasYSilueta && !logica.Estado.tierraRojaResuelta,
                    TipoRastroAlmacenes.CafeCultiva => acto >= ActoAlmacenes.CombinarSacoCafe,
                    TipoRastroAlmacenes.CafeCarga => acto >= ActoAlmacenes.CombinarSacoCafe,
                    TipoRastroAlmacenes.EscarchaHielo => !logica.Estado.hieloReleido,
                    _ => false,
                };

                if (nd.Raiz.activeSelf != visible) nd.Raiz.SetActive(visible);
                if (!visible || !nd.ParteAnimada) continue;

                if (nd.TiempoSacudida > 0f)
                {
                    nd.SacudidaPendienteLimpiar = true;
                    nd.TiempoSacudida = Mathf.Max(0f, nd.TiempoSacudida - dt);
                    if (!reducir)
                    {
                        float golpe = Mathf.Sin(nd.TiempoSacudida * 18f) * 0.14f * nd.TiempoSacudida;
                        nd.ParteAnimada.localPosition = new Vector3(0f, 0.84f + golpe, 0f);
                    }
                    else
                    {
                        nd.ParteAnimada.localPosition = new Vector3(0f, 0.76f, 0f);
                    }
                }
                else if (nd.SacudidaPendienteLimpiar && nd.Rama.Origen == OrigenHuella.SiluetaImpresa)
                {
                    nd.SacudidaPendienteLimpiar = false;
                    nd.ParteAnimada.localPosition = new Vector3(0f, 0.84f, 0f);
                }
            }
        }

        void ActualizarObstaculos(LogicaJuegoAlmacenes logica, bool reducir)
        {
            if (reducir)
            {
                if (obstaculosCongeladosReducido) return;
                obstaculosCongeladosReducido = true;
            }
            else
            {
                obstaculosCongeladosReducido = false;
            }

            float t = logica.TiempoJuego;
            for (int i = 0; i < nodosObstaculo.Count; i++)
            {
                NodoObstaculo no = nodosObstaculo[i];
                if (!no.Transform) continue;
                Vector3 pos = no.Datos.EvaluarPosicion(t, reducir);
                Vector3 prev = no.Transform.position;
                no.Transform.position = pos;
                if (!no.Datos.EsGrua)
                {
                    Vector3 delta = pos - prev;
                    delta.y = 0f;
                    if (delta.sqrMagnitude > 0.00001f)
                        no.Transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
                }
            }
        }

        void ActualizarVeloDeLinea(LogicaJuegoAlmacenes logica, HiloDeTinta hilo)
        {
            if (!veloLinea) return;
            if (!logica.Seguimiento.EstaMojada || !hilo)
            {
                if (veloLinea.enabled) veloLinea.enabled = false;
                if (gotaPunta && gotaPunta.gameObject.activeSelf) gotaPunta.gameObject.SetActive(false);
                return;
            }

            if (hiloLineaCache != hilo || !lrBaseCache)
            {
                hiloLineaCache = hilo;
                lrBaseCache = hilo.GetComponent<LineRenderer>();
            }
            if (!lrBaseCache || lrBaseCache.positionCount < 2)
            {
                if (veloLinea.enabled) veloLinea.enabled = false;
                return;
            }

            int n = lrBaseCache.positionCount;
            if (bufferPuntosLinea.Length < n) bufferPuntosLinea = new Vector3[n];
            lrBaseCache.GetPositions(bufferPuntosLinea);

            float hum = logica.Seguimiento.HumedadNormalizada;
            Color col = DatosRastroAlmacenes.ColorDeRastro(logica.Seguimiento.RastroActivo);
            Color cBase = new(col.r, col.g, col.b, 0.55f * hum);
            Color cPunta = new(Mathf.Clamp01(col.r * 1.25f), Mathf.Clamp01(col.g * 1.25f), Mathf.Clamp01(col.b * 1.25f), Mathf.Clamp01(hum + 0.15f));

            coloresVelo[0] = new GradientColorKey(cBase, 0f);
            coloresVelo[1] = new GradientColorKey(cPunta, 1f);
            alfasVelo[0] = new GradientAlphaKey(cBase.a, 0f);
            alfasVelo[1] = new GradientAlphaKey(cPunta.a, 0.9f);
            alfasVelo[2] = new GradientAlphaKey(cPunta.a * 0.85f, 1f);
            gradienteVelo.SetKeys(coloresVelo, alfasVelo);

            veloLinea.colorGradient = gradienteVelo;
            veloLinea.positionCount = n;
            for (int i = 0; i < n; i++)
                bufferPuntosLinea[i].y += 0.036f;
            veloLinea.SetPositions(bufferPuntosLinea);
            if (!veloLinea.enabled) veloLinea.enabled = true;

            if (gotaPunta && matGotaPunta)
            {
                if (!gotaPunta.gameObject.activeSelf) gotaPunta.gameObject.SetActive(true);
                Vector3 punta = bufferPuntosLinea[n - 1];
                punta.y -= 0.011f;
                gotaPunta.position = punta;
                gotaPunta.localScale = Vector3.one * Mathf.Lerp(0.07f, 0.135f, hum);
                matGotaPunta.color = cPunta;
            }
        }

        void ActualizarHojaCometaYSaco(
            float dt,
            LogicaJuegoAlmacenes logica,
            FiguraEterea figura,
            HiloDeTinta hilo,
            bool reducir)
        {
            if (hojaCometa && rendererHojaCometa && matHojaCometa)
            {
                bool lleva = logica.LlevandoDibujo && figura;
                if (hojaCometa.gameObject.activeSelf != lleva)
                    hojaCometa.gameObject.SetActive(lleva);

                if (lleva)
                {
                    if (!string.Equals(ultimoIdDibujoCometa, logica.IdDibujoLlevado, StringComparison.Ordinal))
                    {
                        ultimoIdDibujoCometa = logica.IdDibujoLlevado;
                        matHojaCometa.mainTexture = TexturaParaDibujo(ultimoIdDibujoCometa);
                        matHojaCometa.color = Color.white;
                    }

                    // Cometa baja a la espalda de la figura (nunca tapa la cabeza de círculo abierto).
                    Vector3 objetivo = hilo
                        ? hilo.PuntaMundo + Vector3.up * 0.28f
                        : figura.transform.position - figura.transform.forward * 0.95f + Vector3.up * 0.88f;
                    objetivo.y = Mathf.Clamp(objetivo.y, 0.55f, 1.08f);

                    if (!cometaInicializada || reducir)
                    {
                        posCometaActual = objetivo;
                        cometaInicializada = true;
                    }
                    else
                    {
                        posCometaActual = Vector3.Lerp(posCometaActual, objetivo, 1f - Mathf.Exp(-8f * Mathf.Max(dt, 0.001f)));
                    }

                    hojaCometa.position = posCometaActual;
                    if (!camaraCometaCache || !camaraCometaCache.isActiveAndEnabled)
                        camaraCometaCache = Camera.main;
                    if (camaraCometaCache)
                    {
                        Vector3 haciaCam = camaraCometaCache.transform.position - hojaCometa.position;
                        haciaCam.y = 0f;
                        if (haciaCam.sqrMagnitude > 0.01f)
                            hojaCometa.rotation = Quaternion.LookRotation(-haciaCam.normalized, Vector3.up);
                    }
                }
                else
                {
                    cometaInicializada = false;
                }
            }

            if (hojaColgadaSaco && matHojaColgada)
            {
                bool colgada = logica.Estado.cafeResuelto;
                if (hojaColgadaSaco.gameObject.activeSelf != colgada)
                    hojaColgadaSaco.gameObject.SetActive(colgada);
                if (colgada)
                {
                    int estadoPersona = string.Equals(logica.Estado.idPersonaCafeElegida, DatosRastroAlmacenes.IdPersonaCarga, StringComparison.Ordinal) ? 1 : 0;
                    if (ultimaPersonaColgadaEstado != estadoPersona)
                    {
                        ultimaPersonaColgadaEstado = estadoPersona;
                        matHojaColgada.mainTexture = estadoPersona == 1 ? texHojaCarga : texHojaCultiva;
                        matHojaColgada.color = Color.white;
                    }
                }
            }
        }

        Texture2D TexturaParaDibujo(string idDibujo) => idDibujo switch
        {
            DatosRastroAlmacenes.IdDibujoCarga => texHojaCarga,
            DatosRastroAlmacenes.IdDibujoSelloFalso => texHojaSelloFalso,
            _ => texHojaCultiva,
        };

        void AsegurarMaterialesYTexturas()
        {
            AsegurarGanchoSalidaTexturas();
            if (texHuellaHumanaIzq == null) texHuellaHumanaIzq = CrearTexturaHuellaHumana(esIzquierdo: true);
            if (texHuellaHumanaDer == null) texHuellaHumanaDer = CrearTexturaHuellaHumana(esIzquierdo: false);
            if (texHuellaSiluetaImpresa == null) texHuellaSiluetaImpresa = CrearTexturaHuellaSilueta();
            if (texCharcoMancha == null) texCharcoMancha = CrearTexturaCharco();
            if (texSombraGrua == null) texSombraGrua = CrearTexturaSombraGrua();
            if (texHojaCultiva == null) texHojaCultiva = CrearTexturaHojaDibujo("saco", esSelloFalso: false);
            if (texHojaCarga == null) texHojaCarga = CrearTexturaHojaDibujo("bloque", esSelloFalso: false);
            if (texHojaSelloFalso == null) texHojaSelloFalso = CrearTexturaHojaDibujo(null, esSelloFalso: true);

            if (!matHuellaHumanaIzq) matHuellaHumanaIzq = CrearMaterialUnlit(texHuellaHumanaIzq, 3020);
            if (!matHuellaHumanaDer) matHuellaHumanaDer = CrearMaterialUnlit(texHuellaHumanaDer, 3020);
            if (!matHuellaSilueta) matHuellaSilueta = CrearMaterialUnlit(texHuellaSiluetaImpresa, 3020);
            if (!matCharco) matCharco = CrearMaterialUnlit(texCharcoMancha, 3015);
            if (!matSombraGrua)
            {
                matSombraGrua = CrearMaterialUnlit(texSombraGrua, 3018);
                matSombraGrua.color = new Color(0.10f, 0.10f, 0.12f, 0.42f);
            }

            if (!matGrisallaOscura) matGrisallaOscura = CrearMaterialGrisalla(0.28f, 2);
            if (!matGrisallaMadera) matGrisallaMadera = CrearMaterialGrisalla(0.62f, 1);
            if (!matHojaDestinoCultiva) matHojaDestinoCultiva = CrearMaterialUnlit(texHojaCultiva);
            if (!matHojaDestinoCarga) matHojaDestinoCarga = CrearMaterialUnlit(texHojaCarga);
        }

        Material CrearMaterialUnlit(Texture2D tex, int cola = 3025)
        {
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(sh) { hideFlags = HideFlags.DontSave, mainTexture = tex, renderQueue = cola };
            materialesCreados.Add(m);
            return m;
        }

        Material CrearMaterialGrisalla(float valor, int pigmento)
        {
            Shader sh = Shader.Find("PortSemblant/Grisalla") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(sh) { hideFlags = HideFlags.DontSave };
            if (m.HasProperty("_Valor")) m.SetFloat("_Valor", valor);
            if (m.HasProperty("_Pigmento")) m.SetFloat("_Pigmento", pigmento);
            m.enableInstancing = true;
            materialesCreados.Add(m);
            return m;
        }

        Material CrearMaterialImpreso(Color color)
        {
            Shader sh = Shader.Find("PortSemblant/Impreso") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(sh) { hideFlags = HideFlags.DontSave };
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            materialesCreados.Add(m);
            return m;
        }

        static GameObject CrearQuadSuelo(string nombre, Transform padre, Vector3 pos, float yaw, Vector2 tam, Material mat)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = nombre;
            DestruirColision(q);
            q.transform.SetParent(padre, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.Euler(90f, yaw, 0f);
            q.transform.localScale = new Vector3(tam.x, tam.y, 1f);
            MeshRenderer r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q;
        }

        static Transform CrearCajaVisual(Transform padre, string nombre, Vector3 pos, Vector3 esc, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            DestruirColision(go);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = esc;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        static Transform CrearEsferaVisual(Transform padre, string nombre, Vector3 pos, Vector3 esc, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = nombre;
            DestruirColision(go);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = esc;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        static void DestruirColision(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (!c) return;
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }

        /// <summary>Suela orgánica pintada (talón + puente estrecho + antepié curvo + gotitas), distinta en pie izq. y der.</summary>
        static Texture2D CrearTexturaHuellaHumana(bool esIzquierdo)
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            float flip = esIzquierdo ? 1f : -1f;

            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x / (float)(s - 1)) * 2f - 1f) * flip;

                    // Antepié (arriba) levemente curvo hacia el dedo gordo + talón más estrecho abajo.
                    float dAnte = Mathf.Sqrt(Mathf.Pow((nx - 0.08f) / 0.42f, 2f) + Mathf.Pow((ny - 0.34f) / 0.44f, 2f));
                    float dTalon = Mathf.Sqrt(Mathf.Pow((nx + 0.04f) / 0.31f, 2f) + Mathf.Pow((ny + 0.48f) / 0.32f, 2f));
                    float dPuente = Mathf.Sqrt(Mathf.Pow((nx + 0.14f) / 0.22f, 2f) + Mathf.Pow((ny + 0.08f) / 0.28f, 2f));

                    float ruido = 0.06f * Mathf.Sin(nx * 14f + ny * 9f);
                    float d = Mathf.Min(Mathf.Min(dAnte, dTalon), dPuente) + ruido;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.04f, 0.78f, d));

                    // Gota orgánica junto al borde exterior.
                    float dGota = Mathf.Sqrt(Mathf.Pow((nx + 0.62f) / 0.14f, 2f) + Mathf.Pow((ny - 0.16f) / 0.16f, 2f));
                    a = Mathf.Max(a, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.0f, 0.55f, dGota)) * 0.88f);

                    float grano = 0.78f + 0.22f * Mathf.Sin(x * 0.9f + y * 0.6f);
                    tex.SetPixel(x, y, new Color(grano, grano, grano, Mathf.Clamp01(a)));
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>Sello impreso de la Silueta: marco rectangular plano y plantilla rígida simétrica sin variación humana.</summary>
        static Texture2D CrearTexturaHuellaSilueta()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };

            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float ax = Mathf.Abs(nx);
                    float ay = Mathf.Abs(ny);

                    bool bordeRect = ax <= 0.84f && ay <= 0.88f && (ax >= 0.70f || ay >= 0.76f);
                    bool bloqueInterior = ax <= 0.44f && ay <= 0.62f && !(ay < 0.08f && ax > 0.24f);
                    bool marcaEsquina = ax >= 0.56f && ax <= 0.64f && ay >= 0.62f && ay <= 0.70f;

                    float a = (bordeRect || bloqueInterior || marcaEsquina) ? 0.96f : 0f;
                    float tono = bordeRect ? 0.35f : 1.0f;
                    tex.SetPixel(x, y, new Color(tono, tono, tono, a));
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D CrearTexturaCharco()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float ang = Mathf.Atan2(ny, nx);
                    float lob = 0.72f + 0.14f * Mathf.Sin(ang * 3f + 0.6f) + 0.09f * Mathf.Cos(ang * 5f - 0.9f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny) / lob;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.02f, 0.62f, r));
                    float bordeOsc = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 0.92f, r));
                    float lum = Mathf.Lerp(0.95f, 0.58f, bordeOsc);
                    tex.SetPixel(x, y, new Color(lum, lum, lum, Mathf.Clamp01(a)));
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D CrearTexturaSombraGrua()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx * 0.9f + ny * ny * 1.15f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.98f, 0.25f, r));
                    tex.SetPixel(x, y, new Color(0.12f, 0.12f, 0.14f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D CrearTexturaHojaDibujo(string icono, bool esSelloFalso)
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };

            Color papel = esSelloFalso ? PaletaImpresa.Crema : new Color(0.94f, 0.90f, 0.82f, 1f);
            Color tinta = esSelloFalso ? PaletaImpresa.Carmin : new Color(0.14f, 0.13f, 0.15f, 1f);
            Color pigmento = icono == "bloque"
                ? new Color(0.24f, 0.36f, 0.56f, 1f)  // Añil de muelle (quien carga)
                : new Color(0.32f, 0.48f, 0.24f, 1f); // Hoja verde (quien cultiva)
            Color acento = icono == "bloque"
                ? new Color(0.68f, 0.34f, 0.20f, 1f)  // Óxido del fardo
                : new Color(0.64f, 0.28f, 0.16f, 1f); // Tierra roja del café

            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    bool borde = x < 6 || x >= s - 6 || y < 6 || y >= s - 6;
                    float granoPapel = 0.97f + 0.03f * Mathf.Sin(x * 0.5f + y * 0.7f);
                    Color c = borde ? tinta : new Color(papel.r * granoPapel, papel.g * granoPapel, papel.b * granoPapel, 1f);

                    if (!borde)
                    {
                        if (esSelloFalso)
                        {
                            float r = Mathf.Sqrt(nx * nx + ny * ny);
                            if (r > 0.42f && r < 0.62f) c = PaletaImpresa.Carmin;
                            else if (r <= 0.26f) c = PaletaImpresa.Mostaza;
                        }
                        else if (icono == "bloque")
                        {
                            // Dibujo de fardo cargado sobre el hombro (añil y óxido).
                            float dFardo = Mathf.Sqrt(Mathf.Pow((nx - 0.06f) / 0.46f, 2f) + Mathf.Pow((ny - 0.10f) / 0.34f, 2f));
                            float dCuerda = Mathf.Abs(nx - 0.06f);
                            float dBase = Mathf.Abs(ny + 0.42f);
                            if (dFardo < 0.95f) c = dCuerda < 0.06f ? tinta : acento;
                            else if (dFardo < 1.08f) c = tinta;
                            else if (dBase < 0.09f && Mathf.Abs(nx) < 0.62f) c = pigmento;
                        }
                        else
                        {
                            // Dibujo de grano/mano y hojas de café (verde y tierra roja).
                            float dSaco = Mathf.Sqrt(Mathf.Pow(nx / 0.36f, 2f) + Mathf.Pow((ny + 0.10f) / 0.44f, 2f));
                            float dHojaIzq = Mathf.Sqrt(Mathf.Pow((nx + 0.50f) / 0.20f, 2f) + Mathf.Pow((ny - 0.14f) / 0.11f, 2f));
                            float dHojaDer = Mathf.Sqrt(Mathf.Pow((nx - 0.50f) / 0.20f, 2f) + Mathf.Pow((ny - 0.14f) / 0.11f, 2f));
                            if (dSaco < 0.88f) c = Mathf.Abs(nx) < 0.04f ? tinta : acento;
                            else if (dSaco < 1.02f) c = tinta;
                            else if (dHojaIzq < 0.95f || dHojaDer < 0.95f) c = pigmento;
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
