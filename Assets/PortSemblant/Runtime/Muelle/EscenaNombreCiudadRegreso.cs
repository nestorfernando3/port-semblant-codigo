using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Mercado.Intercambio;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Muelle
{
    /// <summary>
    /// Escena autónoma modular del Tramo 4 (Ciudad Alta: el nombre de la ciudad) en el Regreso:
    /// reúne voces distintas sin la línea del jugador según el uso elegido:
    /// - Uso 0 (<c>quien-cuida-biblioteca</c>): dos vecinos leen y anotan juntos ambos nombres en el atril
    ///   con mano apoyada en el libro abierto, manteniendo intacta la placa oficial.
    /// - Uso 1 (<c>quien-canta-plaza</c>): dos vecinos distintos rodean el mural de nombres pintado en el suelo
    ///   cantando y señalándolo junto a quien canta en la plaza, sin pisar las letras.
    /// Preparado para ajustarse en cuanto Ciudad Alta cierre su juego definitivo de Disputar.
    /// </summary>
    [DefaultExecutionOrder(30)]
    public sealed class EscenaNombreCiudadRegreso : MonoBehaviour, ISincronizadorDeTramoRegreso
    {
        public const string IdBiblioteca = "quien-cuida-biblioteca";
        public const string IdPlaza = "quien-canta-plaza";

        static readonly int IdPigmentoFondo = Shader.PropertyToID("_PigmentoFondo");
        static readonly int IdPigmentoTrazo = Shader.PropertyToID("_PigmentoTrazo");
        static readonly int IdPigmentoAcento = Shader.PropertyToID("_PigmentoAcento");

        [SerializeField] HabitanteEnEscena quienBiblioteca;
        [SerializeField] HabitanteEnEscena quienPlaza;
        [SerializeField] Transform vozAuxiliarA;
        [SerializeField] Transform vozAuxiliarB;
        [SerializeField] Transform atrilReferencia;
        [SerializeField] Renderer placaPortSemblantRehecha;
        [SerializeField] Renderer placaLaOtraOrillaRehecha;

        bool baseGuardada;
        Vector3 posBaseA, posBaseB;
        Quaternion rotBaseA, rotBaseB;

        EsqueletoPersonaje esqA;
        EsqueletoPersonaje esqB;
        MenuDePartida menuCache;
        float siguienteBusquedaMenu;
        Camera camCache;
        MaterialPropertyBlock bloqueContrastePlacas;

        bool activo;
        int indiceUsoActual = -1;
        float tiempoInterno;
        float distanciaManoAtril = -1f;
        bool poseReducidaAplicada;
        const float DistanciaDormirTramoCuad = 38f * 38f;

        public bool EstadoActivoRegreso => activo;
        public int IndiceUsoRegreso => indiceUsoActual;
        public HabitanteEnEscena QuienBiblioteca => quienBiblioteca;
        public HabitanteEnEscena QuienPlaza => quienPlaza;
        public Transform VozAuxiliarA => vozAuxiliarA;
        public Transform VozAuxiliarB => vozAuxiliarB;
        public Transform AtrilReferencia => atrilReferencia;
        public Renderer PlacaPortSemblantRehecha => placaPortSemblantRehecha;
        public Renderer PlacaLaOtraOrillaRehecha => placaLaOtraOrillaRehecha;
        public float DistanciaManoLecturaAtril => distanciaManoAtril;

        public void Preparar(
            HabitanteEnEscena habBib,
            HabitanteEnEscena habPlaza,
            Transform auxA,
            Transform auxB,
            Transform atril,
            Renderer placaPort = null,
            Renderer placaOrilla = null)
        {
            quienBiblioteca = habBib;
            quienPlaza = habPlaza;
            vozAuxiliarA = auxA;
            vozAuxiliarB = auxB;
            atrilReferencia = atril;
            placaPortSemblantRehecha = placaPort;
            placaLaOtraOrillaRehecha = placaOrilla;
            OcultarVoces();
        }

        void Awake()
        {
            AsegurarEstadoBaseRegreso();
            if (vozAuxiliarA) OrigenEstable.Fijar(vozAuxiliarA.gameObject);
            if (vozAuxiliarB) OrigenEstable.Fijar(vozAuxiliarB.gameObject);
            OcultarVoces();
        }

        void OnEnable() => AsegurarEstadoBaseRegreso();

        void OnDisable()
        {
            if (activo) RestaurarEstadoBaseRegreso();
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || !activo) return;
            if (EstaPausado()) return;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            if (reducir)
            {
                if (!poseReducidaAplicada)
                {
                    AplicarComposicionActual(0f);
                    poseReducidaAplicada = true;
                }
                return;
            }
            poseReducidaAplicada = false;

            if (!camCache || !camCache.isActiveAndEnabled) camCache = Camera.main;
            if (camCache && (camCache.transform.position - transform.position).sqrMagnitude > DistanciaDormirTramoCuad)
                return;

            tiempoInterno += Mathf.Min(Time.deltaTime, 0.1f);
            AplicarComposicionActual(tiempoInterno);
        }

        public void AsegurarEstadoBaseRegreso()
        {
            if (baseGuardada) return;
            baseGuardada = true;
            if (vozAuxiliarA)
            {
                posBaseA = vozAuxiliarA.localPosition;
                rotBaseA = vozAuxiliarA.localRotation;
            }
            if (vozAuxiliarB)
            {
                posBaseB = vozAuxiliarB.localPosition;
                rotBaseB = vozAuxiliarB.localRotation;
            }
        }

        public void AplicarUsoRegreso(int indiceUso, string idPersona, string forma)
        {
            AsegurarEstadoBaseRegreso();
            RestaurarEstadoBaseRegreso();

            int usoResuelto = indiceUso == 1 || (!string.IsNullOrEmpty(idPersona) && idPersona.Contains("plaza", StringComparison.OrdinalIgnoreCase))
                ? 1
                : 0;

            activo = true;
            indiceUsoActual = usoResuelto;
            tiempoInterno = 0f;
            poseReducidaAplicada = false;

            AplicarContrastePlacas(usoResuelto == 1);
            AplicarComposicionActual(0f);
            poseReducidaAplicada = OpcionesDelJuego.ReducirMovimiento;
        }

        public void RestaurarEstadoBaseRegreso()
        {
            AsegurarEstadoBaseRegreso();
            activo = false;
            indiceUsoActual = -1;
            tiempoInterno = 0f;
            poseReducidaAplicada = false;
            distanciaManoAtril = -1f;

            if (esqA != null) IkManosIntercambio.FijarEscalaObjetosPropios(esqA, 1f, 1f);
            if (esqB != null) IkManosIntercambio.FijarEscalaObjetosPropios(esqB, 1f, 1f);

            if (vozAuxiliarA)
            {
                vozAuxiliarA.SetLocalPositionAndRotation(posBaseA, rotBaseA);
                vozAuxiliarA.gameObject.SetActive(false);
            }
            if (vozAuxiliarB)
            {
                vozAuxiliarB.SetLocalPositionAndRotation(posBaseB, rotBaseB);
                vozAuxiliarB.gameObject.SetActive(false);
            }
            RestaurarContrastePlacas();
        }

        void AplicarComposicionActual(float t)
        {
            if (!vozAuxiliarA || !vozAuxiliarB) return;

            bool esPlaza = indiceUsoActual == 1;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float pulso = reducir ? 0f : Mathf.Sin(t * 1.15f);
            float pulsoB = reducir ? 0f : Mathf.Sin(t * 1.35f + 1.4f);

            if (!vozAuxiliarA.gameObject.activeSelf) vozAuxiliarA.gameObject.SetActive(true);
            if (!vozAuxiliarB.gameObject.activeSelf) vozAuxiliarB.gameObject.SetActive(true);

            esqA ??= new EsqueletoPersonaje(vozAuxiliarA);
            esqB ??= new EsqueletoPersonaje(vozAuxiliarB);

            if (!esPlaza)
            {
                // Uso 0 (Biblioteca): voz A inclinada junto al atril tocando el libro abierto;
                // voz B al borde derecho de la escena mirando los dos nombres colgados.
                Vector3 posAW = transform.TransformPoint(new Vector3(2.98f, 0f, 1.62f));
                Vector3 focoAtrilW = atrilReferencia
                    ? atrilReferencia.TransformPoint(new Vector3(0.0f, 1.24f, 0.04f))
                    : transform.TransformPoint(new Vector3(2.25f, 1.24f, 1.38f));
                Vector3 dirA = focoAtrilW - posAW;
                dirA.y = 0f;
                dirA = dirA.sqrMagnitude > 1e-4f ? dirA.normalized : -transform.right;
                vozAuxiliarA.SetPositionAndRotation(posAW, Quaternion.LookRotation(dirA, Vector3.up));

                Vector3 posBW = transform.TransformPoint(new Vector3(1.18f, 0f, 2.38f));
                Vector3 focoEstelaW = transform.TransformPoint(new Vector3(0.35f, 2.25f, 0.25f));
                Vector3 dirB = focoEstelaW - posBW;
                dirB.y = 0f;
                dirB = dirB.sqrMagnitude > 1e-4f ? dirB.normalized : -transform.forward;
                vozAuxiliarB.SetPositionAndRotation(posBW, Quaternion.LookRotation(dirB, Vector3.up));

                PoseArticulada poseA = CrearPoseVoz(
                    caderaY: -0.030f, caderaZ: 0.065f,
                    inclinacion: 13f + pulso * 1.2f, giroPecho: -6f,
                    cabezaPitch: 14f + pulso * 2.0f, cabezaYaw: -4f);
                PoseArticulada poseB = CrearPoseVoz(
                    caderaY: -0.018f, caderaZ: 0.030f,
                    inclinacion: 4f, giroPecho: 8f + pulsoB * 2.5f,
                    cabezaPitch: -10f + pulsoB * 2.0f, cabezaYaw: -12f);

                esqA.Aplicar(poseA, Vector3.zero, Vector3.zero, 0f, 0f);
                esqB.Aplicar(poseB, Vector3.zero, Vector3.zero, 0f, 0f);

                IkManosIntercambio.LimpiarArticulacionesBrazos(esqA, vozAuxiliarA);
                IkManosIntercambio.LimpiarArticulacionesBrazos(esqB, vozAuxiliarB);
                IkManosIntercambio.FijarEscalaObjetosPropios(esqA, 0.001f, 0.001f);
                IkManosIntercambio.FijarEscalaObjetosPropios(esqB, 0.001f, 0.001f);

                // Mano derecha de voz A apoyada sobre el borde del libro abierto en el atril (< 4 cm).
                Vector3 bordeLibroW = atrilReferencia
                    ? atrilReferencia.TransformPoint(new Vector3(0.18f, 1.22f, 0.06f))
                    : transform.TransformPoint(new Vector3(2.38f, 1.22f, 1.46f));
                Vector3 objAtril = IkManosIntercambio.AcotarEnAlcancePropio(esqA, true, bordeLibroW);
                Vector3 poloAD = IkManosIntercambio.CalcularPoloNatural(esqA, vozAuxiliarA, derecha: true);
                Vector3 poloAI = IkManosIntercambio.CalcularPoloNatural(esqA, vozAuxiliarA, derecha: false);
                IkManosIntercambio.ResolverBrazo(esqA, true, objAtril, poloAD, 1f);
                Vector3 reposoAI = posAW - vozAuxiliarA.right * 0.24f + vozAuxiliarA.forward * 0.20f + Vector3.up * 1.02f;
                IkManosIntercambio.ResolverBrazo(esqA, false, IkManosIntercambio.AcotarEnAlcancePropio(esqA, false, reposoAI), poloAI, 1f);

                Vector3 manoAD = IkManosIntercambio.PosicionManoMundo(esqA, true, objAtril);
                distanciaManoAtril = Vector3.Distance(manoAD, objAtril);

                // Voz B señala con la mano derecha hacia los dos nombres pintados en los bastidores de hierro.
                Vector3 poloBD = IkManosIntercambio.CalcularPoloNatural(esqB, vozAuxiliarB, derecha: true);
                Vector3 poloBI = IkManosIntercambio.CalcularPoloNatural(esqB, vozAuxiliarB, derecha: false);
                Vector3 apuntaPlaca = posBW + vozAuxiliarB.forward * 0.42f + vozAuxiliarB.right * 0.16f + Vector3.up * (1.56f + pulsoB * 0.025f);
                Vector3 reposoBI = posBW - vozAuxiliarB.right * 0.24f + vozAuxiliarB.forward * 0.16f + Vector3.up * 1.00f;
                IkManosIntercambio.ResolverBrazo(esqB, true, IkManosIntercambio.AcotarEnAlcancePropio(esqB, true, apuntaPlaca), poloBD, 1f);
                IkManosIntercambio.ResolverBrazo(esqB, false, IkManosIntercambio.AcotarEnAlcancePropio(esqB, false, reposoBI), poloBI, 1f);
            }
            else
            {
                // Uso 1 (Plaza): ambas voces rodean el mural pintado en el suelo (sin pisar las letras)
                // en dos posturas claramente distintas: una canta con el brazo abierto, otra señala el nombre en el suelo.
                distanciaManoAtril = -1f;

                Vector3 posAW = transform.TransformPoint(new Vector3(-2.35f, 0f, 2.55f));
                Vector3 focoMuralW = transform.TransformPoint(new Vector3(0.0f, 0.35f, 1.85f));
                Vector3 dirA = focoMuralW - posAW;
                dirA.y = 0f;
                dirA = dirA.sqrMagnitude > 1e-4f ? dirA.normalized : transform.right;
                vozAuxiliarA.SetPositionAndRotation(posAW, Quaternion.LookRotation(dirA, Vector3.up));

                Vector3 posBW = transform.TransformPoint(new Vector3(2.20f, 0f, 2.42f));
                Vector3 dirB = focoMuralW - posBW;
                dirB.y = 0f;
                dirB = dirB.sqrMagnitude > 1e-4f ? dirB.normalized : -transform.right;
                vozAuxiliarB.SetPositionAndRotation(posBW, Quaternion.LookRotation(dirB, Vector3.up));

                PoseArticulada poseA = CrearPoseVoz(
                    caderaY: -0.022f, caderaZ: 0.040f,
                    inclinacion: 6f, giroPecho: 10f + pulso * 4f,
                    cabezaPitch: -6f + pulso * 4f, cabezaYaw: 8f);
                PoseArticulada poseB = CrearPoseVoz(
                    caderaY: -0.032f, caderaZ: 0.068f,
                    inclinacion: 12f + pulsoB * 1.5f, giroPecho: -8f,
                    cabezaPitch: 15f + pulsoB * 2.5f, cabezaYaw: -6f);

                esqA.Aplicar(poseA, Vector3.zero, Vector3.zero, 0f, 0f);
                esqB.Aplicar(poseB, Vector3.zero, Vector3.zero, 0f, 0f);

                IkManosIntercambio.LimpiarArticulacionesBrazos(esqA, vozAuxiliarA);
                IkManosIntercambio.LimpiarArticulacionesBrazos(esqB, vozAuxiliarB);
                IkManosIntercambio.FijarEscalaObjetosPropios(esqA, 0.001f, 0.001f);
                IkManosIntercambio.FijarEscalaObjetosPropios(esqB, 0.001f, 0.001f);

                Vector3 poloAD = IkManosIntercambio.CalcularPoloNatural(esqA, vozAuxiliarA, derecha: true);
                Vector3 poloAI = IkManosIntercambio.CalcularPoloNatural(esqA, vozAuxiliarA, derecha: false);
                Vector3 cantoAD = posAW + vozAuxiliarA.forward * 0.36f + vozAuxiliarA.right * 0.28f + Vector3.up * (1.62f + pulso * 0.04f);
                Vector3 pechoAI = posAW - vozAuxiliarA.right * 0.16f + vozAuxiliarA.forward * 0.26f + Vector3.up * 1.16f;
                IkManosIntercambio.ResolverBrazo(esqA, true, IkManosIntercambio.AcotarEnAlcancePropio(esqA, true, cantoAD), poloAD, 1f);
                IkManosIntercambio.ResolverBrazo(esqA, false, IkManosIntercambio.AcotarEnAlcancePropio(esqA, false, pechoAI), poloAI, 1f);

                Vector3 poloBD = IkManosIntercambio.CalcularPoloNatural(esqB, vozAuxiliarB, derecha: true);
                Vector3 poloBI = IkManosIntercambio.CalcularPoloNatural(esqB, vozAuxiliarB, derecha: false);
                Vector3 senalaSuelo = posBW + vozAuxiliarB.forward * 0.44f + vozAuxiliarB.right * 0.12f + Vector3.up * (0.94f + pulsoB * 0.025f);
                Vector3 apoyoBI = posBW - vozAuxiliarB.right * 0.26f + vozAuxiliarB.forward * 0.18f + Vector3.up * 1.04f;
                IkManosIntercambio.ResolverBrazo(esqB, true, IkManosIntercambio.AcotarEnAlcancePropio(esqB, true, senalaSuelo), poloBD, 1f);
                IkManosIntercambio.ResolverBrazo(esqB, false, IkManosIntercambio.AcotarEnAlcancePropio(esqB, false, apoyoBI), poloBI, 1f);
            }
        }

        void AplicarContrastePlacas(bool esPlaza)
        {
            // En M4PintadoTextura.shader el trazo de las placas siempre se oscurece a tinta (× 0,14),
            // por lo que la legibilidad en color, grises Rec.709 y 320 px exige fondo de alta luminancia:
            // - Uso A (Biblioteca): PORT-SEMBLANT amarillo claro + tinta carmín; LA OTRA ORILLA crema luminosa (3) + tinta y ola azul cobalto (2).
            // - Uso B (Plaza): PORT-SEMBLANT crema luminosa (3) + tinta y marco magenta (1); LA OTRA ORILLA turquesa claro (2) + tinta magenta (1).
            // Se aplica por MaterialPropertyBlock solo en Regreso y se limpia al volver a gris.
            bloqueContrastePlacas ??= new MaterialPropertyBlock();
            if (placaLaOtraOrillaRehecha)
            {
                placaLaOtraOrillaRehecha.GetPropertyBlock(bloqueContrastePlacas);
                bloqueContrastePlacas.SetFloat(IdPigmentoFondo, esPlaza ? 2f : 3f);
                bloqueContrastePlacas.SetFloat(IdPigmentoTrazo, esPlaza ? 1f : 2f);
                bloqueContrastePlacas.SetFloat(IdPigmentoAcento, esPlaza ? 3f : 2f);
                placaLaOtraOrillaRehecha.SetPropertyBlock(bloqueContrastePlacas);
            }
            if (placaPortSemblantRehecha)
            {
                if (esPlaza)
                {
                    placaPortSemblantRehecha.GetPropertyBlock(bloqueContrastePlacas);
                    bloqueContrastePlacas.SetFloat(IdPigmentoFondo, 3f);
                    bloqueContrastePlacas.SetFloat(IdPigmentoTrazo, 1f);
                    bloqueContrastePlacas.SetFloat(IdPigmentoAcento, 1f);
                    placaPortSemblantRehecha.SetPropertyBlock(bloqueContrastePlacas);
                }
                else
                {
                    placaPortSemblantRehecha.SetPropertyBlock(null);
                }
            }
        }

        void RestaurarContrastePlacas()
        {
            if (placaPortSemblantRehecha) placaPortSemblantRehecha.SetPropertyBlock(null);
            if (placaLaOtraOrillaRehecha) placaLaOtraOrillaRehecha.SetPropertyBlock(null);
        }

        void OcultarVoces()
        {
            if (vozAuxiliarA) vozAuxiliarA.gameObject.SetActive(false);
            if (vozAuxiliarB) vozAuxiliarB.gameObject.SetActive(false);
        }

        bool EstaPausado()
        {
            if (!menuCache && Time.unscaledTime >= siguienteBusquedaMenu)
            {
                siguienteBusquedaMenu = Time.unscaledTime + 0.5f;
                menuCache = FindAnyObjectByType<MenuDePartida>();
            }
            return menuCache && menuCache.Abierto;
        }

        static PoseArticulada CrearPoseVoz(
            float caderaY, float caderaZ,
            float inclinacion, float giroPecho,
            float cabezaPitch, float cabezaYaw)
        {
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, caderaY, caderaZ),
                Cadera = new Vector3(inclinacion * 0.24f, -giroPecho * 0.25f, 0f),
                Columna = new Vector3(inclinacion * 0.40f, giroPecho * 0.45f, 0f),
                Pecho = new Vector3(inclinacion * 0.36f, giroPecho * 0.55f, 0f),
                Cuello = new Vector3(-inclinacion * 0.35f + cabezaPitch * 0.35f, cabezaYaw * 0.35f, 0f),
                Cabeza = new Vector3(-inclinacion * 0.40f + cabezaPitch * 0.65f, cabezaYaw * 0.65f, 0f),
                HombroD = Vector3.zero, BrazoD = Vector3.zero, AntebrazoD = Vector3.zero, ManoD = Vector3.zero,
                HombroI = Vector3.zero, BrazoI = Vector3.zero, AntebrazoI = Vector3.zero, ManoI = Vector3.zero,
                MusloD = new Vector3(-6f, 5f, 3f), PiernaD = new Vector3(10f, 0f, 0f), PieD = new Vector3(-4f, 5f, 0f),
                MusloI = new Vector3(-5f, -5f, -3f), PiernaI = new Vector3(8f, 0f, 0f), PieI = new Vector3(-3f, -5f, 0f),
            };
        }
    }
}
