using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Silueta
{
    /// <summary>
    /// Cuerpo visual único y reutilizable de la Silueta: figura plana impresa recortada del cartel del muelle,
    /// con el círculo de la cabeza completamente cerrado, cuatro tintas exclusivas de <see cref="PaletaImpresa"/>
    /// sobre el shader <c>PortSemblant/Impreso</c>, orientación de perfil al caminar y respuesta directa
    /// a reducción de movimiento y contraste alto.
    /// </summary>
    public sealed class CuerpoImpresoSilueta : MonoBehaviour
    {
        static readonly int IdColor = Shader.PropertyToID("_Color");
        public const string NombreShaderImpreso = "PortSemblant/Impreso";

        [SerializeField] Transform raizVisual;
        [SerializeField] Transform cabezaCerrada;
        [SerializeField] Transform pivoteBrazo;
        [SerializeField] Transform pivotePiernaDelantera;
        [SerializeField] Transform pivotePiernaTrasera;
        [SerializeField] Transform grupoContornoAltoContraste;
        [SerializeField] MeshRenderer rendererDiscoCentro;
        [SerializeField] MeshRenderer rendererAroCerrado;

        [SerializeField] GameObject accesorioAlmacenes;
        [SerializeField] GameObject accesorioPasaje;
        [SerializeField] GameObject accesorioCiudadAlta;
        [SerializeField] GameObject accesorioBarrioViejo;

        [SerializeField] Material matNegro;
        [SerializeField] Material matCarmin;
        [SerializeField] Material matCrema;
        [SerializeField] Material matMostaza;
        [SerializeField] bool esPrefabPersistido;

        readonly List<Mesh> mallasTemporales = new();
        readonly List<Material> materialesTemporales = new();

        OrientacionVisualSilueta orientacion = OrientacionVisualSilueta.DePerfil;
        ModoSilueta modoAccesorio = ModoSilueta.Inactiva;
        bool visible = true;
        bool contrasteAltoActual;
        bool movimientoReducidoActual;
        float relojPaso;
        float desplazamientoPasoVertical;
        float inclinacionCaminarGrados;
        float anguloBrazoActual;
        float anguloPiernaActual = 16f;
        bool construidoListo;
        bool posturaAplicada;
        float ultDespVertical = float.NaN;
        float ultGiroY = float.NaN;
        float ultInclinacion = float.NaN;
        float ultAnguloBrazo = float.NaN;
        float ultAnguloPierna = float.NaN;
        Mesh mallaAroCache;
        float mayorHuecoCache = -1f;

        public bool CirculoCerrado => CalcularMayorHuecoAngularRadianes() < 0.35f;
        public float AperturaCirculo
        {
            get
            {
                float hueco = CalcularMayorHuecoAngularRadianes();
                return hueco < 0.35f ? 0f : hueco;
            }
        }
        public bool Visible => visible;
        public bool ContrasteAltoAplicado => contrasteAltoActual;
        public bool MovimientoReducidoAplicado => movimientoReducidoActual;
        public float DesplazamientoPasoVertical => desplazamientoPasoVertical;
        public float InclinacionCaminarGrados => inclinacionCaminarGrados;
        public float AnguloBrazoActual => anguloBrazoActual;
        public float AnguloPiernaActual => anguloPiernaActual;
        public OrientacionVisualSilueta Orientacion => orientacion;
        public Transform RaizVisual => raizVisual;
        public Transform CabezaCerrada => cabezaCerrada;
        public Transform PivoteBrazo => pivoteBrazo;
        public Transform PivotePiernaDelantera => pivotePiernaDelantera;
        public Transform PivotePiernaTrasera => pivotePiernaTrasera;

        public Material MaterialNegro => matNegro;
        public Material MaterialCarmin => matCarmin;
        public Material MaterialCrema => matCrema;
        public Material MaterialMostaza => matMostaza;

        public void ConfigurarDesdeEditor(
            Transform raiz,
            Transform cabeza,
            Transform brazo,
            Transform piernaDelantera,
            Transform piernaTrasera,
            Transform grupoAltoContraste,
            MeshRenderer discoCentro,
            MeshRenderer aroCerrado,
            GameObject accAlmacenes,
            GameObject accPasaje,
            GameObject accCiudadAlta,
            GameObject accBarrioViejo,
            Material negro,
            Material carmin,
            Material crema,
            Material mostaza)
        {
            raizVisual = raiz;
            cabezaCerrada = cabeza;
            pivoteBrazo = brazo;
            pivotePiernaDelantera = piernaDelantera;
            pivotePiernaTrasera = piernaTrasera;
            grupoContornoAltoContraste = grupoAltoContraste;
            rendererDiscoCentro = discoCentro;
            rendererAroCerrado = aroCerrado;
            accesorioAlmacenes = accAlmacenes;
            accesorioPasaje = accPasaje;
            accesorioCiudadAlta = accCiudadAlta;
            accesorioBarrioViejo = accBarrioViejo;
            matNegro = negro;
            matCarmin = carmin;
            matCrema = crema;
            matMostaza = mostaza;
            esPrefabPersistido = true;
            construidoListo = false;
            posturaAplicada = false;
            mallaAroCache = null;
            mayorHuecoCache = -1f;
            AplicarOrientacion();
            AplicarAccesorioPorModo(modoAccesorio);
        }

        /// <summary>Construye la geometría impresa plana si el componente se añadió en tiempo de ejecución o prueba.</summary>
        public void AsegurarConstruido()
        {
            if (construidoListo && raizVisual && matNegro && matCarmin && matCrema && matMostaza)
                return;

            if (raizVisual && matNegro && matCarmin && matCrema && matMostaza)
            {
                construidoListo = true;
                AplicarOrientacion();
                AplicarAccesorioPorModo(modoAccesorio);
                return;
            }

            esPrefabPersistido = false;
            Shader shader = Shader.Find(NombreShaderImpreso);
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");

            matNegro = CrearMaterialTemporal(shader, "Silueta_Impreso_Negro", PaletaImpresa.Negro);
            matCarmin = CrearMaterialTemporal(shader, "Silueta_Impreso_Carmin", PaletaImpresa.Carmin);
            matCrema = CrearMaterialTemporal(shader, "Silueta_Impreso_Crema", PaletaImpresa.Crema);
            matMostaza = CrearMaterialTemporal(shader, "Silueta_Impreso_Mostaza", PaletaImpresa.Mostaza);

            raizVisual = new GameObject("LaminaSilueta").transform;
            raizVisual.SetParent(transform, false);

            float grosor = ReglasSilueta.GrosorLaminaMetros;

            // Canto de cartón crema ligeramente retraído para que de perfil se lea como lámina impresa recortada.
            CrearParte("CantoCarton", raizVisual, RegistrarMalla(MallasSilueta.CrearMallaContornoTunica(0.014f, grosor * 0.62f)), matCrema, Vector3.zero);
            CrearParte("TorsoNegro", raizVisual, RegistrarMalla(MallasSilueta.CrearMallaTorso(grosor)), matNegro, Vector3.zero);
            CrearParte("FaldaBordeNegro", raizVisual, RegistrarMalla(MallasSilueta.CrearMallaBordeFalda(0.014f, grosor * 0.86f)), matNegro, Vector3.zero);
            CrearParte("FaldaCarmin", raizVisual, RegistrarMalla(MallasSilueta.CrearMallaFalda(grosor)), matCarmin, Vector3.zero);
            CrearParte("PlieguesCrema", raizVisual, RegistrarMalla(MallasSilueta.CrearMallaPliegues(grosor + 0.006f)), matCrema, Vector3.zero);
            CrearParte("FajaNegra", raizVisual, RegistrarMalla(MallasSilueta.CrearMallaFaja(grosor + 0.008f)), matNegro, Vector3.zero);
            CrearParte("Cuello", raizVisual, RegistrarMalla(MallasSilueta.CrearMallaCuello(grosor * 0.92f)), matNegro, Vector3.zero);

            // Dos piernas planas en zancada de perfil (referencia ayuda_4), con ligero desfase en Z para no solaparse.
            Mesh mallaPierna = RegistrarMalla(MallasSilueta.CrearMallaPierna(grosor * 0.72f));
            pivotePiernaDelantera = new GameObject("PiernaDelantera").transform;
            pivotePiernaDelantera.SetParent(raizVisual, false);
            pivotePiernaDelantera.localPosition = new Vector3(0.045f, 0.405f, 0.005f);
            CrearParte("LaminaPiernaD", pivotePiernaDelantera, mallaPierna, matNegro, Vector3.zero);

            pivotePiernaTrasera = new GameObject("PiernaTrasera").transform;
            pivotePiernaTrasera.SetParent(raizVisual, false);
            pivotePiernaTrasera.localPosition = new Vector3(-0.045f, 0.405f, -0.005f);
            CrearParte("LaminaPiernaT", pivotePiernaTrasera, mallaPierna, matNegro, Vector3.zero);

            // Cabeza: círculo 100 % cerrado (carmín, filetes negros y centro mostaza o crema en alto contraste).
            cabezaCerrada = new GameObject("CirculoCerrado").transform;
            cabezaCerrada.SetParent(raizVisual, false);
            cabezaCerrada.localPosition = new Vector3(0f, 1.735f, 0f);

            CrearParte("AroBordeExterior", cabezaCerrada, RegistrarMalla(MallasSilueta.CrearAroCerrado("Silueta_AroExt", 0.198f, 0.222f, grosor + 0.004f)), matNegro, Vector3.zero);
            rendererAroCerrado = CrearParte("AroCarminCerrado", cabezaCerrada, RegistrarMalla(MallasSilueta.CrearAroCerrado("Silueta_AroCarmin", 0.122f, 0.200f, grosor + 0.006f)), matCarmin, Vector3.zero);
            CrearParte("AroBordeInterior", cabezaCerrada, RegistrarMalla(MallasSilueta.CrearAroCerrado("Silueta_AroInt", 0.108f, 0.124f, grosor + 0.006f)), matNegro, Vector3.zero);
            rendererDiscoCentro = CrearParte("DiscoCentral", cabezaCerrada, RegistrarMalla(MallasSilueta.CrearDisco("Silueta_DiscoCentro", 0.110f, grosor, 36)), matMostaza, Vector3.zero);

            // Único brazo recortado con mano circular crema (igual que el cartel del muelle y ayuda_4).
            pivoteBrazo = new GameObject("BrazoImpreso").transform;
            pivoteBrazo.SetParent(raizVisual, false);
            pivoteBrazo.localPosition = new Vector3(0.115f, 1.32f, 0f);
            CrearParte("BrazoTinta", pivoteBrazo, RegistrarMalla(MallasSilueta.CrearMallaBrazo(grosor * 0.88f)), matNegro, Vector3.zero);
            CrearParte("ManoBorde", pivoteBrazo, RegistrarMalla(MallasSilueta.CrearDisco("Silueta_ManoBorde", 0.062f, grosor * 0.90f, 24)), matNegro, new Vector3(0.460f, -0.152f, 0f));
            CrearParte("ManoCrema", pivoteBrazo, RegistrarMalla(MallasSilueta.CrearDisco("Silueta_ManoCrema", 0.048f, grosor * 0.98f, 24)), matCrema, new Vector3(0.460f, -0.152f, 0f));

            // Contorno reforzado para ContrasteDeTinta.Alto (estrictamente en PaletaImpresa: crema + negro).
            grupoContornoAltoContraste = new GameObject("ContornoAltoContraste").transform;
            grupoContornoAltoContraste.SetParent(raizVisual, false);
            CrearParte("HaloTunicaCrema", grupoContornoAltoContraste, RegistrarMalla(MallasSilueta.CrearMallaContornoTunica(0.032f, grosor * 0.42f)), matCrema, Vector3.zero);
            CrearParte("HaloTunicaNegro", grupoContornoAltoContraste, RegistrarMalla(MallasSilueta.CrearMallaContornoTunica(0.048f, grosor * 0.24f)), matNegro, Vector3.zero);
            CrearParte("HaloCabezaCrema", grupoContornoAltoContraste, RegistrarMalla(MallasSilueta.CrearAroCerrado("Silueta_HaloCabCrema", 0.220f, 0.252f, grosor * 0.55f)), matCrema, new Vector3(0f, 1.735f, 0f));
            CrearParte("HaloCabezaNegro", grupoContornoAltoContraste, RegistrarMalla(MallasSilueta.CrearAroCerrado("Silueta_HaloCabNegro", 0.250f, 0.272f, grosor * 0.35f)), matNegro, new Vector3(0f, 1.735f, 0f));
            grupoContornoAltoContraste.gameObject.SetActive(false);

            // Accesorios planos por modo (sin flechas, exclusivamente en las cuatro tintas de PaletaImpresa).
            Vector3 posMano = new(0.490f, -0.175f, 0f);
            accesorioAlmacenes = CrearAccesorioAlmacenes(pivoteBrazo, posMano, grosor);
            accesorioPasaje = CrearAccesorioPasaje(pivoteBrazo, posMano, grosor);
            accesorioCiudadAlta = CrearAccesorioCiudadAlta(pivoteBrazo, posMano, grosor);
            accesorioBarrioViejo = CrearAccesorioBarrioViejo(pivoteBrazo, posMano, grosor);

            AplicarOrientacion();
            AplicarAccesorioPorModo(modoAccesorio);
            AplicarAccesibilidad(OpcionesDelJuego.ReducirMovimiento, OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto);
            construidoListo = true;
        }

        public void FijarVisible(bool mostrar)
        {
            visible = mostrar;
            if (raizVisual && raizVisual.gameObject.activeSelf != mostrar)
                raizVisual.gameObject.SetActive(mostrar);
        }

        public void FijarOrientacion(OrientacionVisualSilueta nuevaOrientacion)
        {
            orientacion = nuevaOrientacion;
            AplicarOrientacion();
        }

        public void AplicarAccesorioPorModo(ModoSilueta modo)
        {
            modoAccesorio = modo;
            EstablecerActivoSiCambia(accesorioAlmacenes, modo == ModoSilueta.HuellasAlmacenes);
            EstablecerActivoSiCambia(accesorioPasaje, modo == ModoSilueta.RecortePasaje);
            EstablecerActivoSiCambia(accesorioCiudadAlta, modo == ModoSilueta.FirmasCiudadAlta);
            EstablecerActivoSiCambia(accesorioBarrioViejo, modo == ModoSilueta.EcoBarrioViejo);
        }

        static void EstablecerActivoSiCambia(GameObject go, bool activo)
        {
            if (go && go.activeSelf != activo) go.SetActive(activo);
        }

        public void AplicarAccesibilidad(bool reducirMovimiento, bool contrasteAlto)
        {
            movimientoReducidoActual = reducirMovimiento;
            contrasteAltoActual = contrasteAlto;

            if (grupoContornoAltoContraste && grupoContornoAltoContraste.gameObject.activeSelf != contrasteAlto)
                grupoContornoAltoContraste.gameObject.SetActive(contrasteAlto);

            if (rendererDiscoCentro && matCrema && matMostaza)
            {
                Material objetivo = contrasteAlto ? matCrema : matMostaza;
                if (rendererDiscoCentro.sharedMaterial != objetivo)
                    rendererDiscoCentro.sharedMaterial = objetivo;
            }

            if (reducirMovimiento)
            {
                desplazamientoPasoVertical = 0f;
                inclinacionCaminarGrados = 0f;
                AplicarTransformacionesPostura();
            }
        }

        public void ActualizarAnimacion(float dt, EstadoActividadSilueta estado, float velocidad, float progresoAccion, bool reducirMovimiento)
        {
            movimientoReducidoActual = reducirMovimiento;
            if (!raizVisual) return;

            bool caminando = (estado == EstadoActividadSilueta.Caminando || estado == EstadoActividadSilueta.Actuando) && velocidad > 0.05f;
            if (reducirMovimiento)
            {
                desplazamientoPasoVertical = 0f;
                inclinacionCaminarGrados = 0f;
                anguloPiernaActual = 16f;
                anguloBrazoActual = CalcularAnguloBrazoObjetivo(estado, progresoAccion, reducido: true);
            }
            else
            {
                if (caminando)
                {
                    relojPaso += dt * Mathf.Clamp(velocidad * 4.4f, 4.5f, 9.5f);
                    desplazamientoPasoVertical = Mathf.Abs(Mathf.Sin(relojPaso)) * 0.052f;
                    inclinacionCaminarGrados = Mathf.Sin(relojPaso) * 3.2f;
                    anguloPiernaActual = Mathf.Sin(relojPaso) * 24f;
                }
                else
                {
                    desplazamientoPasoVertical = Mathf.MoveTowards(desplazamientoPasoVertical, 0f, dt * 0.35f);
                    inclinacionCaminarGrados = Mathf.MoveTowards(inclinacionCaminarGrados, 0f, dt * 24f);
                    anguloPiernaActual = Mathf.MoveTowards(anguloPiernaActual, 16f, dt * 80f);
                }

                float objetivoBrazo = CalcularAnguloBrazoObjetivo(estado, progresoAccion, reducido: false);
                anguloBrazoActual = Mathf.Lerp(anguloBrazoActual, objetivoBrazo, 1f - Mathf.Exp(-12f * Mathf.Max(dt, 0.001f)));
            }

            AplicarTransformacionesPostura();
        }

        /// <summary>Mide geométricamente el mayor hueco angular (radianes) del aro cerrado de la cabeza.</summary>
        public float CalcularMayorHuecoAngularRadianes()
        {
            if (!rendererAroCerrado) return Mathf.PI * 2f;
            var mf = rendererAroCerrado.GetComponent<MeshFilter>();
            if (!mf || !mf.sharedMesh) return Mathf.PI * 2f;
            if (mallaAroCache == mf.sharedMesh && mayorHuecoCache >= 0f)
                return mayorHuecoCache;

            Vector3[] verts = mf.sharedMesh.vertices;
            if (verts == null || verts.Length < 6) return Mathf.PI * 2f;

            var angulos = new List<float>(verts.Length);
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                if (v.x * v.x + v.y * v.y < 0.0001f) continue;
                float ang = Mathf.Atan2(v.y, v.x);
                if (ang < 0f) ang += Mathf.PI * 2f;
                angulos.Add(ang);
            }
            if (angulos.Count < 6) return Mathf.PI * 2f;

            angulos.Sort();
            float mayorHueco = 0f;
            for (int i = 1; i < angulos.Count; i++)
                mayorHueco = Mathf.Max(mayorHueco, angulos[i] - angulos[i - 1]);
            float cierre = (Mathf.PI * 2f - angulos[angulos.Count - 1]) + angulos[0];
            mayorHueco = Mathf.Max(mayorHueco, cierre);
            mallaAroCache = mf.sharedMesh;
            mayorHuecoCache = mayorHueco;
            return mayorHueco;
        }

        /// <summary>Comprueba que todos los renderers del cuerpo usan PortSemblant/Impreso y PaletaImpresa.</summary>
        public bool VerificarMaterialesImpresos(out string detalleError)
        {
            detalleError = null;
            if (!raizVisual)
            {
                detalleError = "Falta la raíz visual de la Silueta.";
                return false;
            }

            MeshRenderer[] renderers = raizVisual.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
            {
                detalleError = "La Silueta no tiene renderers visibles.";
                return false;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer r = renderers[i];
                if (!r.sharedMaterial)
                {
                    detalleError = $"Renderer '{r.name}' sin material.";
                    return false;
                }
                if (r.sharedMaterial.shader.name != NombreShaderImpreso)
                {
                    detalleError = $"Renderer '{r.name}' usa shader '{r.sharedMaterial.shader.name}' en lugar de '{NombreShaderImpreso}'.";
                    return false;
                }
                if (r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    detalleError = $"Renderer '{r.name}' proyecta sombras, pero lo impreso no debe proyectarlas.";
                    return false;
                }
                if (r.sharedMaterial.HasProperty(IdColor))
                {
                    Color c = r.sharedMaterial.GetColor(IdColor);
                    if (!ReglasSilueta.EsTintaImpresaValida(c))
                    {
                        detalleError = $"Renderer '{r.name}' usa color {c} fuera de PaletaImpresa.";
                        return false;
                    }
                }
            }
            return true;
        }

        void OnDestroy()
        {
            if (esPrefabPersistido) return;
            for (int i = 0; i < mallasTemporales.Count; i++)
                DestruirSeguro(mallasTemporales[i]);
            mallasTemporales.Clear();

            for (int i = 0; i < materialesTemporales.Count; i++)
                DestruirSeguro(materialesTemporales[i]);
            materialesTemporales.Clear();
        }

        static void DestruirSeguro(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        float CalcularAnguloBrazoObjetivo(EstadoActividadSilueta estado, float progresoAccion, bool reducido)
        {
            return estado switch
            {
                EstadoActividadSilueta.Actuando => Mathf.Lerp(14f, 36f, Mathf.Clamp01(progresoAccion)),
                EstadoActividadSilueta.Distraida => -16f,
                EstadoActividadSilueta.Caminando => reducido ? 4f : Mathf.Sin(relojPaso) * 8f + 4f,
                _ => 0f,
            };
        }

        void AplicarOrientacion()
        {
            if (!raizVisual) return;
            AplicarTransformacionesPostura();
        }

        void AplicarTransformacionesPostura()
        {
            if (!raizVisual) return;
            float giroY = orientacion switch
            {
                OrientacionVisualSilueta.DePerfil => -90f,
                OrientacionVisualSilueta.TresCuartos => -45f,
                _ => 0f,
            };

            if (!posturaAplicada || Mathf.Abs(desplazamientoPasoVertical - ultDespVertical) > 0.0001f)
            {
                raizVisual.localPosition = new Vector3(0f, desplazamientoPasoVertical, 0f);
                ultDespVertical = desplazamientoPasoVertical;
            }
            if (!posturaAplicada || giroY != ultGiroY || Mathf.Abs(inclinacionCaminarGrados - ultInclinacion) > 0.002f)
            {
                raizVisual.localRotation = Quaternion.Euler(0f, giroY, inclinacionCaminarGrados);
                ultGiroY = giroY;
                ultInclinacion = inclinacionCaminarGrados;
            }

            if (pivoteBrazo && (!posturaAplicada || Mathf.Abs(anguloBrazoActual - ultAnguloBrazo) > 0.005f))
            {
                pivoteBrazo.localRotation = Quaternion.Euler(0f, 0f, anguloBrazoActual);
                ultAnguloBrazo = anguloBrazoActual;
            }
            if (!posturaAplicada || Mathf.Abs(anguloPiernaActual - ultAnguloPierna) > 0.005f)
            {
                if (pivotePiernaDelantera)
                    pivotePiernaDelantera.localRotation = Quaternion.Euler(0f, 0f, anguloPiernaActual);
                if (pivotePiernaTrasera)
                    pivotePiernaTrasera.localRotation = Quaternion.Euler(0f, 0f, -anguloPiernaActual);
                ultAnguloPierna = anguloPiernaActual;
            }
            posturaAplicada = true;
        }

        GameObject CrearAccesorioAlmacenes(Transform padre, Vector3 pos, float grosor)
        {
            var go = new GameObject("Accesorio_Almacenes_Sello");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            CrearParte("SelloBase", go.transform, RegistrarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccSelloBase",
                new[] { new Vector2(-0.08f, -0.14f), new Vector2(0.08f, -0.14f), new Vector2(0.08f, -0.02f), new Vector2(-0.08f, -0.02f) }, grosor * 0.9f)), matNegro, Vector3.zero);
            CrearParte("SelloCarmin", go.transform, RegistrarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccSelloCarmin",
                new[] { new Vector2(-0.065f, -0.155f), new Vector2(0.065f, -0.155f), new Vector2(0.065f, -0.120f), new Vector2(-0.065f, -0.120f) }, grosor * 0.96f)), matCarmin, Vector3.zero);
            CrearParte("SelloMostaza", go.transform, RegistrarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccSelloMostaza",
                new[] { new Vector2(-0.045f, -0.09f), new Vector2(0.045f, -0.09f), new Vector2(0.045f, -0.045f), new Vector2(-0.045f, -0.045f) }, grosor * 0.98f)), matMostaza, Vector3.zero);
            go.SetActive(false);
            return go;
        }

        GameObject CrearAccesorioPasaje(Transform padre, Vector3 pos, float grosor)
        {
            var go = new GameObject("Accesorio_Pasaje_Regla");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            // Escuadra plana de recorte editorial colgando desde la mano (sin flechas ni solape con el torso).
            CrearParte("ReglaVertical", go.transform, RegistrarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccReglaV",
                new[] { new Vector2(-0.020f, -0.52f), new Vector2(0.048f, -0.52f), new Vector2(0.048f, 0.08f), new Vector2(-0.020f, 0.08f) }, grosor * 0.85f)), matCarmin, Vector3.zero);
            CrearParte("ReglaBorde", go.transform, RegistrarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccReglaB",
                new[] { new Vector2(0.036f, -0.52f), new Vector2(0.060f, -0.52f), new Vector2(0.060f, 0.08f), new Vector2(0.036f, 0.08f) }, grosor * 0.92f)), matNegro, Vector3.zero);
            CrearParte("ReglaEscuadra", go.transform, RegistrarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccReglaH",
                new[] { new Vector2(-0.14f, 0.02f), new Vector2(0.060f, 0.02f), new Vector2(0.060f, 0.08f), new Vector2(-0.14f, 0.08f) }, grosor * 0.92f)), matCrema, Vector3.zero);
            go.SetActive(false);
            return go;
        }

        GameObject CrearAccesorioCiudadAlta(Transform padre, Vector3 pos, float grosor)
        {
            var go = new GameObject("Accesorio_CiudadAlta_Pliego");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            CrearParte("PliegoBorde", go.transform, RegistrarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccPliegoBorde",
                new[] { new Vector2(-0.11f, -0.22f), new Vector2(0.11f, -0.22f), new Vector2(0.11f, 0.08f), new Vector2(-0.11f, 0.08f) }, grosor * 0.78f)), matNegro, Vector3.zero);
            CrearParte("PliegoHoja", go.transform, RegistrarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccPliegoHoja",
                new[] { new Vector2(-0.092f, -0.20f), new Vector2(0.092f, -0.20f), new Vector2(0.092f, 0.06f), new Vector2(-0.092f, 0.06f) }, grosor * 0.88f)), matCrema, Vector3.zero);
            CrearParte("PliegoSello", go.transform, RegistrarMalla(MallasSilueta.CrearDisco("Silueta_AccPliegoSello", 0.042f, grosor * 0.96f, 20)), matCarmin, new Vector3(0.02f, -0.11f, 0f));
            go.SetActive(false);
            return go;
        }

        GameObject CrearAccesorioBarrioViejo(Transform padre, Vector3 pos, float grosor)
        {
            var go = new GameObject("Accesorio_BarrioViejo_HiloImpreso");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            // Hilo recto y rígido impreso (contrasta con la línea orgánica de tinta del jugador).
            CrearParte("HiloRectoCarmin", go.transform, RegistrarMalla(MallasSilueta.CrearLaminaPoligono("Silueta_AccHiloRecto",
                new[] { new Vector2(-0.016f, -0.58f), new Vector2(0.016f, -0.58f), new Vector2(0.016f, 0.01f), new Vector2(-0.016f, 0.01f) }, grosor * 0.72f)), matCarmin, Vector3.zero);
            CrearParte("PlomoMostaza", go.transform, RegistrarMalla(MallasSilueta.CrearDisco("Silueta_AccPlomo", 0.040f, grosor * 0.88f, 20)), matMostaza, new Vector3(0f, -0.59f, 0f));
            CrearParte("PlomoBorde", go.transform, RegistrarMalla(MallasSilueta.CrearAroCerrado("Silueta_AccPlomoBorde", 0.036f, 0.050f, grosor * 0.94f, 20)), matNegro, new Vector3(0f, -0.59f, 0f));
            go.SetActive(false);
            return go;
        }

        Mesh RegistrarMalla(Mesh m)
        {
            m.hideFlags = HideFlags.HideAndDontSave;
            mallasTemporales.Add(m);
            return m;
        }

        Material CrearMaterialTemporal(Shader shader, string nombre, Color color)
        {
            var m = new Material(shader) { name = nombre, hideFlags = HideFlags.HideAndDontSave };
            m.SetColor(IdColor, color);
            materialesTemporales.Add(m);
            return m;
        }

        static MeshRenderer CrearParte(string nombre, Transform padre, Mesh malla, Material mat, Vector3 posLocal)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }
    }
}
