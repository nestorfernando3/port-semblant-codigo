using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Juego
{
    [Serializable]
    public sealed class CopiaImpresaDeOficina
    {
        public string etiqueta;
        public Renderer renderer;
        public Vector4 recorte = new(1f, 1f, 0f, 0f);
        public Vector4 borde = new(0.042f, 0.042f, 0.052f, 0.042f);
        public Vector4 desfaseTintas;
        public Vector4 trama = new(84f, 48f, 1f, 0.42f);
        public bool conMarcoPrecio;
        public Vector4 doblezBase = new(0f, 0.52f, 0.34f, 1f);
        [NonSerialized] public Vector4 doblezActual;
        [NonSerialized] public float opacidadActual = 1f;
        [NonSerialized] public bool doblezSobrescrito;
    }

    /// <summary>
    /// Proyecta el primer cuadro real que encuadró quien juega en el Mundo 1 sobre todas las copias
    /// impresas de la oficina vacía de Le Catalogue (pared acristalada, prensa, suelo, cajón, silla y
    /// catálogo abierto) usando una sola textura compartida y un único material con recorte por instancia.
    /// Si la imagen falta o está dañada, todas las copias muestran la lámina fija en el idioma activo.
    /// </summary>
    public sealed class CuadroDelJugadorEnVenta : MonoBehaviour
    {
        const string ShaderImpresoMundo4 = "PortSemblant/Mundo4/ImpresoTextura";
        const string ShaderImpresoRespaldo = "PortSemblant/ImpresoTextura";
        const string NombreLaminaRespaldo = "ville_primer_cuadro";

        static readonly int IdMainTex = Shader.PropertyToID("_MainTex");
        static readonly int IdLaminaMarco = Shader.PropertyToID("_LaminaMarco");
        static readonly int IdCede = Shader.PropertyToID("_Cede");
        static readonly int IdEstiloImpreso = Shader.PropertyToID("_EstiloImpreso");
        static readonly int IdRecorte = Shader.PropertyToID("_Recorte");
        static readonly int IdBorde = Shader.PropertyToID("_Borde");
        static readonly int IdDesfaseTintas = Shader.PropertyToID("_DesfaseTintas");
        static readonly int IdTrama = Shader.PropertyToID("_Trama");
        static readonly int IdConMarcoPrecio = Shader.PropertyToID("_ConMarcoPrecio");
        static readonly int IdUsarRespaldo = Shader.PropertyToID("_UsarRespaldo");
        static readonly int IdDoblez = Shader.PropertyToID("_Doblez");
        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");

        [SerializeField] Renderer lienzoBase;
        [SerializeField] Vector3 posicionFotoLocal = new(0f, 0.086f, -0.009f);
        [SerializeField] Vector2 tamanoFotoLocal = new(1.344f, 0.756f);
        [SerializeField] Texture2D laminaFijaFrances;
        [SerializeField] CopiaImpresaDeOficina[] copias = Array.Empty<CopiaImpresaDeOficina>();

        GameObject fotoGo;
        MeshRenderer rendererFoto;
        Mesh mallaFoto;
        Material materialFoto;
        Texture2D texturaFoto;
        bool texturaPropia;

        MaterialPropertyBlock bloquePropiedades;
        readonly Dictionary<Renderer, CopiaImpresaDeOficina> indicePorRenderer = new();

        GestorDeMundo gestor;
        CapturadorPrimerCuadro capturador;
        bool suscrito;

        public bool MuestraCuadroDelJugador =>
            copias is { Length: > 0 }
                ? (texturaFoto != null && materialFoto != null)
                : (fotoGo && fotoGo.activeSelf && texturaFoto != null);

        public bool UsaLaminaFija => !MuestraCuadroDelJugador;
        public Material MaterialCuadroJugador => materialFoto;
        public Texture2D TexturaCargada => texturaFoto;
        public Renderer RendererFoto => copias is { Length: > 0 } ? lienzoBase : rendererFoto;
        public Renderer LienzoBase => lienzoBase;
        public int CantidadCopias => copias != null ? copias.Length : 0;
        public IReadOnlyList<CopiaImpresaDeOficina> Copias => copias;
        public Texture2D LaminaRespaldoActiva => ResolverLaminaEnIdioma(TextosDelJuego.IdiomaActual);

        public void Preparar(Renderer baseRenderer, Vector3 posLocal, Vector2 tamLocal)
        {
            lienzoBase = baseRenderer;
            posicionFotoLocal = posLocal;
            tamanoFotoLocal = tamLocal;
        }

        public void PrepararOficina(Renderer lienzoPrincipal, Texture2D laminaFr, CopiaImpresaDeOficina[] listaCopias)
        {
            lienzoBase = lienzoPrincipal;
            laminaFijaFrances = laminaFr;
            copias = listaCopias ?? Array.Empty<CopiaImpresaDeOficina>();
            ReconstruirIndice();
        }

        void OnEnable()
        {
            ReconstruirIndice();
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;

            if (!Application.isPlaying) return;
            IntentarConectarGestor();
            if (gestor != null)
                ActualizarDesde(gestor.Progreso);
            else
                ActualizarDesde(new ProgresoDePartida());
        }

        void OnDisable()
        {
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            DesconectarGestor();
        }

        void OnDestroy()
        {
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
            DesconectarGestor();
            LimpiarRecursosFoto();
        }

        /// <summary>
        /// Carga el primer cuadro desde el almacenamiento de la partida y actualiza todas las copias.
        /// Devuelve verdadero si se muestra la captura del jugador y falso si se muestra la lámina fija.
        /// </summary>
        public bool ActualizarDesde(ProgresoDePartida progreso)
        {
            if (progreso == null || !progreso.IntentarCargarPrimerCuadro(out Texture2D nuevaTextura))
            {
                MostrarLaminaFija();
                return false;
            }
            return AplicarTexturaInterna(nuevaTextura, esPropia: true);
        }

        /// <summary>Permite a las pruebas y capturas inyectar una imagen concreta sin tocar el guardado en disco.</summary>
        public bool AplicarTexturaParaPruebas(Texture2D tex)
        {
            if (!tex)
            {
                MostrarLaminaFija();
                return false;
            }
            return AplicarTexturaInterna(tex, esPropia: false);
        }

        public void MostrarLaminaFija()
        {
            LiberarTexturaFoto();

            if (copias is { Length: > 0 })
            {
                AsegurarMaterialCompartido();
                if (!materialFoto) return;
                Texture2D lam = ResolverLaminaEnIdioma(TextosDelJuego.IdiomaActual);
                materialFoto.SetTexture(IdMainTex, lam);
                materialFoto.SetTexture(IdLaminaMarco, lam);
                materialFoto.SetFloat(IdCede, 0f);
                materialFoto.SetFloat(IdEstiloImpreso, 1f);
                materialFoto.SetFloat(IdUsarRespaldo, 1f);
                AplicarATodasLasCopias();
                return;
            }

            if (fotoGo) fotoGo.SetActive(false);
        }

        public void FijarDoblezYOpacidad(Renderer r, Vector4 doblez, float opacidad)
        {
            if (!r) return;
            if (indicePorRenderer.Count == 0 && copias is { Length: > 0 })
                ReconstruirIndice();

            float op = Mathf.Clamp01(opacidad);
            if (indicePorRenderer.TryGetValue(r, out CopiaImpresaDeOficina copia))
            {
                if (copia.doblezSobrescrito &&
                    Mathf.Abs(copia.opacidadActual - op) < 0.001f &&
                    (copia.doblezActual - doblez).sqrMagnitude < 1e-6f)
                    return;
                copia.doblezActual = doblez;
                copia.doblezSobrescrito = true;
                copia.opacidadActual = op;
                AplicarPropiedadesACopia(copia);
            }
            else
            {
                bloquePropiedades ??= new MaterialPropertyBlock();
                r.GetPropertyBlock(bloquePropiedades);
                bloquePropiedades.SetVector(IdDoblez, doblez);
                bloquePropiedades.SetFloat(IdOpacidad, op);
                r.SetPropertyBlock(bloquePropiedades);
            }
        }

        public void RestablecerDoblezYOpacidad(Renderer r)
        {
            if (!r) return;
            if (indicePorRenderer.TryGetValue(r, out CopiaImpresaDeOficina copia))
            {
                copia.doblezSobrescrito = false;
                copia.doblezActual = copia.doblezBase;
                copia.opacidadActual = 1f;
                AplicarPropiedadesACopia(copia);
            }
        }

        bool AplicarTexturaInterna(Texture2D nuevaTextura, bool esPropia)
        {
            if (copias is { Length: > 0 })
            {
                AsegurarMaterialCompartido();
                if (!materialFoto)
                {
                    if (esPropia) DestruirObjeto(nuevaTextura);
                    MostrarLaminaFija();
                    return false;
                }

                if (texturaFoto && texturaFoto != nuevaTextura && texturaPropia)
                    DestruirObjeto(texturaFoto);

                texturaFoto = nuevaTextura;
                texturaPropia = esPropia;
                texturaFoto.wrapMode = TextureWrapMode.Clamp;

                Texture2D lam = ResolverLaminaEnIdioma(TextosDelJuego.IdiomaActual);
                materialFoto.SetTexture(IdMainTex, texturaFoto);
                if (lam) materialFoto.SetTexture(IdLaminaMarco, lam);
                materialFoto.SetFloat(IdCede, 0f);
                materialFoto.SetFloat(IdEstiloImpreso, 1f);
                materialFoto.SetFloat(IdUsarRespaldo, 0f);
                AplicarATodasLasCopias();
                return true;
            }

            // Modo autónomo (pruebas unitarias sin escena de oficina).
            AsegurarSoporteFotoAutonomo();
            if (!rendererFoto || !materialFoto)
            {
                if (esPropia) DestruirObjeto(nuevaTextura);
                MostrarLaminaFija();
                return false;
            }

            if (texturaFoto && texturaFoto != nuevaTextura && texturaPropia)
                DestruirObjeto(texturaFoto);

            texturaFoto = nuevaTextura;
            texturaPropia = esPropia;
            materialFoto.SetTexture(IdMainTex, texturaFoto);
            materialFoto.SetFloat(IdCede, 0f);
            materialFoto.SetFloat(IdEstiloImpreso, 1f);
            materialFoto.SetFloat(IdUsarRespaldo, 0f);

            fotoGo.transform.localPosition = posicionFotoLocal;
            fotoGo.transform.localRotation = Quaternion.identity;
            fotoGo.transform.localScale = new Vector3(tamanoFotoLocal.x, tamanoFotoLocal.y, 1f);
            fotoGo.SetActive(true);
            return true;
        }

        void AplicarATodasLasCopias()
        {
            if (copias == null || !materialFoto) return;
            for (int i = 0; i < copias.Length; i++)
            {
                CopiaImpresaDeOficina c = copias[i];
                if (c == null || !c.renderer) continue;
                if (c.renderer.sharedMaterial != materialFoto)
                    c.renderer.sharedMaterial = materialFoto;
                AplicarPropiedadesACopia(c);
            }
        }

        void AplicarPropiedadesACopia(CopiaImpresaDeOficina c)
        {
            if (c == null || !c.renderer) return;
            bloquePropiedades ??= new MaterialPropertyBlock();
            bloquePropiedades.Clear();
            bloquePropiedades.SetVector(IdRecorte, c.recorte);
            bloquePropiedades.SetVector(IdBorde, c.borde);
            bloquePropiedades.SetVector(IdDesfaseTintas, c.desfaseTintas);
            bloquePropiedades.SetVector(IdTrama, c.trama);
            bloquePropiedades.SetFloat(IdConMarcoPrecio, c.conMarcoPrecio ? 1f : 0f);
            bloquePropiedades.SetVector(IdDoblez, c.doblezSobrescrito ? c.doblezActual : c.doblezBase);
            bloquePropiedades.SetFloat(IdOpacidad, Mathf.Clamp01(c.opacidadActual));
            c.renderer.SetPropertyBlock(bloquePropiedades);
        }

        void ReconstruirIndice()
        {
            indicePorRenderer.Clear();
            if (copias == null) return;
            for (int i = 0; i < copias.Length; i++)
            {
                CopiaImpresaDeOficina c = copias[i];
                if (c == null || !c.renderer) continue;
                if (!c.doblezSobrescrito) c.doblezActual = c.doblezBase;
                if (c.opacidadActual <= 0f) c.opacidadActual = 1f;
                indicePorRenderer[c.renderer] = c;
            }
        }

        Texture2D ResolverLaminaEnIdioma(IdiomaJuego idioma)
        {
            if (idioma != IdiomaJuego.Frances)
            {
                string codigo = TextosDelJuego.Codigo(idioma);
                Texture2D trad = Resources.Load<Texture2D>($"Laminas/{codigo}/{NombreLaminaRespaldo}");
                if (trad) return trad;
            }
            if (laminaFijaFrances) return laminaFijaFrances;
            if (lienzoBase && lienzoBase.sharedMaterial && lienzoBase.sharedMaterial.HasProperty(IdMainTex))
            {
                if (lienzoBase.sharedMaterial.GetTexture(IdMainTex) is Texture2D tex)
                    return tex;
            }
            return Resources.Load<Texture2D>($"Laminas/es/{NombreLaminaRespaldo}");
        }

        void AlCambiarIdioma(IdiomaJuego idioma)
        {
            if (copias == null || copias.Length == 0 || !materialFoto) return;
            Texture2D lam = ResolverLaminaEnIdioma(idioma);
            if (!lam) return;
            materialFoto.SetTexture(IdLaminaMarco, lam);
            if (UsaLaminaFija)
                materialFoto.SetTexture(IdMainTex, lam);
            AplicarATodasLasCopias();
        }

        void IntentarConectarGestor()
        {
            if (suscrito && gestor) return;
            gestor = FindAnyObjectByType<GestorDeMundo>();
            if (!gestor) return;

            gestor.AlCambiarDeMundo -= AlCambiarMundo;
            gestor.AlCambiarDeMundo += AlCambiarMundo;
            gestor.AlRestaurarEstado -= AlRestaurarEstado;
            gestor.AlRestaurarEstado += AlRestaurarEstado;
            capturador = gestor.CapturadorPrimerCuadro;
            if (capturador)
            {
                capturador.AlGuardarPrimerCuadro -= AlGuardarNuevaCaptura;
                capturador.AlGuardarPrimerCuadro += AlGuardarNuevaCaptura;
            }
            suscrito = true;
        }

        void DesconectarGestor()
        {
            if (gestor)
            {
                gestor.AlCambiarDeMundo -= AlCambiarMundo;
                gestor.AlRestaurarEstado -= AlRestaurarEstado;
            }
            if (capturador) capturador.AlGuardarPrimerCuadro -= AlGuardarNuevaCaptura;
            suscrito = false;
        }

        void AlCambiarMundo(Datos.DatosDeMundo _)
        {
            if (gestor) ActualizarDesde(gestor.Progreso);
        }

        void AlRestaurarEstado()
        {
            if (gestor) ActualizarDesde(gestor.Progreso);
        }

        void AlGuardarNuevaCaptura()
        {
            if (gestor) ActualizarDesde(gestor.Progreso);
        }

        void AsegurarMaterialCompartido()
        {
            if (materialFoto) return;
            Shader shader = Shader.Find(ShaderImpresoMundo4);
            if (!shader) shader = Shader.Find(ShaderImpresoRespaldo);
            if (!shader) return;
            materialFoto = new Material(shader)
            {
                name = "Mat_PrimerCuadroJugador_Impreso",
                hideFlags = HideFlags.DontSave,
            };
            materialFoto.SetFloat(IdCede, 0f);
            materialFoto.SetFloat(IdEstiloImpreso, 1f);
            Texture2D lam = ResolverLaminaEnIdioma(TextosDelJuego.IdiomaActual);
            if (lam) materialFoto.SetTexture(IdLaminaMarco, lam);
        }

        void AsegurarSoporteFotoAutonomo()
        {
            if (!fotoGo)
            {
                fotoGo = new GameObject("FotoPrimerCuadro") { hideFlags = HideFlags.DontSave };
                fotoGo.layer = gameObject.layer;
                fotoGo.transform.SetParent(transform, false);

                mallaFoto = CrearMallaCuadroImpreso();
                fotoGo.AddComponent<MeshFilter>().sharedMesh = mallaFoto;
                rendererFoto = fotoGo.AddComponent<MeshRenderer>();
                rendererFoto.shadowCastingMode = ShadowCastingMode.Off;
                rendererFoto.receiveShadows = false;
            }

            AsegurarMaterialCompartido();
            if (materialFoto && rendererFoto)
                rendererFoto.sharedMaterial = materialFoto;
        }

        void LiberarTexturaFoto()
        {
            if (texturaFoto && texturaPropia)
                DestruirObjeto(texturaFoto);
            texturaFoto = null;
            texturaPropia = false;
        }

        void LimpiarRecursosFoto()
        {
            LiberarTexturaFoto();
            if (fotoGo) DestruirObjeto(fotoGo);
            if (materialFoto) DestruirObjeto(materialFoto);
            if (mallaFoto) DestruirObjeto(mallaFoto);
            fotoGo = null;
            rendererFoto = null;
            materialFoto = null;
            mallaFoto = null;
        }

        static Mesh CrearMallaCuadroImpreso()
        {
            var malla = new Mesh
            {
                name = "CuadroPrimerCuadroImpreso",
                hideFlags = HideFlags.DontSave,
                vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f),
                },
                normals = new[]
                {
                    Vector3.back, Vector3.back, Vector3.back, Vector3.back,
                },
                uv = new[]
                {
                    Vector2.zero, Vector2.right, Vector2.up, Vector2.one,
                },
                triangles = new[] { 0, 2, 1, 1, 2, 3 },
            };
            malla.RecalculateBounds();
            return malla;
        }

        static void DestruirObjeto(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
