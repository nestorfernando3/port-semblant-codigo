using System;
using System.Collections.Generic;
using PortSemblant.Comun;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mundo2
{
    /// <summary>
    /// Primera bifurcación caminable de los Almacenes del muelle (piloto P4):
    /// - Rama oeste (<see cref="RamaDeBifurcacion.Prensa"/>): nudo reproducido por la prensa, idéntico,
    ///   repetido hasta el borde de la plancha y sin peso. Aporta información y nunca castiga.
    /// - Rama este (<see cref="RamaDeBifurcacion.Transporte"/>): marca material dejada por la carga según
    ///   la última decisión guardada en el Mercado (cuerda del atado entre dos superficies para quien-seca,
    ///   borde mojado de cesta para quien-pesca o huella neutra irregular sin inventar decisión).
    /// - Gota en el cruce para volver entre ambas ramas y refrescar el hilo sin repetir la nave.
    /// Se suma al seguimiento de huellas del barrio sin sustituirlo, sin texto explicativo, sin contador,
    /// sin certificar origen y sin modificar nunca el guardado.
    /// </summary>
    [DefaultExecutionOrder(17)]
    public sealed class BifurcacionRastroAlmacenes : MonoBehaviour
    {
        public static readonly Vector3 PosicionCruceMundo = new(-1.15f, 0f, 22.15f);
        public static readonly Vector3 PosicionRamaPrensaMundo = new(-3.15f, 0f, 24.45f);
        public static readonly Vector3 PosicionRamaTransporteMundo = new(0.85f, 0f, 24.45f);

        public const float RadioContactoRama = 1.85f;
        public const float RadioCruce = 1.45f;
        public const float RadioRetornoAutomaticoCruce = 1.18f;
        public const float RadioAbandonoCruce = 4.65f;

        static readonly int IdColor = Shader.PropertyToID("_Color");
        static readonly int IdBaseColor = Shader.PropertyToID("_BaseColor");

        static Texture2D texGotaCruce;
        static Texture2D texGotaCruceActiva;
        static Texture2D texPisadaTinta;
        static Texture2D texRecortePapelA;
        static Texture2D texRecortePapelB;
        static Texture2D texManchaTransporte;
        static Texture2D texHojaPlanchaPrensa;
        static Texture2D texEcoPlanchaPrensa;
        static Texture2D texCuerdaPlancha;
        static Texture2D texCuerdaVertical;
        static Texture2D texCuerdaTapa;
        static Texture2D texCuerdaActivaPlancha;
        static Texture2D texCuerdaActivaVertical;
        static Texture2D texCuerdaActivaTapa;
        static Texture2D texBordeCesta;
        static Texture2D texBordeCestaActivo;
        static Texture2D texGotasCestaCamino;
        static Texture2D texGotasCestaCaminoActivo;
        static Texture2D texArrastreNeutral;
        static Texture2D texArrastreNeutralActivo;

        [SerializeField] AudioClip clipContactoRama;
        [SerializeField] AudioClip clipVolverCruce;

        readonly PruebaDeRastro prueba = new();
        readonly List<Material> materialesInstancia = new();

        Transform raizVisual;
        Transform raizPrensa;
        Transform raizTransporte;
        Transform puntoContactoCruce;
        Transform puntoContactoPrensa;
        Transform puntoContactoTransporte;

        // Prensa (rama oeste)
        Transform bloquePrensaAnimado;
        Vector3 posBaseBloquePrensa;
        GameObject grupoEfectoPrensa;
        MeshRenderer rendererEcoPlancha;
        MeshRenderer rendererEcoVertical;
        GameObject marcoAnticipacionPrensa;

        // Transporte (rama este: tres variantes excluyentes)
        GameObject varianteSeca;
        GameObject variantePesca;
        GameObject varianteNeutral;

        GameObject efectoSeca;
        GameObject efectoPesca;
        GameObject efectoNeutral;
        MeshRenderer[] renderersEfectoSeca = Array.Empty<MeshRenderer>();
        MeshRenderer[] renderersEfectoPesca = Array.Empty<MeshRenderer>();
        MeshRenderer rendererEfectoNeutral;

        // Cruce con materia del lugar: tablas, gota orgánica y pisadas húmedas de vuelta (sin aros ni iconos de interfaz)
        MeshRenderer rendererGotaCruce;
        MeshRenderer rendererGotaRetorno;
        MeshRenderer[] renderersPisadasPrensa = Array.Empty<MeshRenderer>();
        MeshRenderer[] renderersPisadasTransporte = Array.Empty<MeshRenderer>();

        Material matGrisallaMaderaClara;
        Material matGrisallaMaderaMedia;
        Material matGrisallaTablaCruceClara;
        Material matGrisallaTablaCruceMedia;
        Material matGrisallaOscura;
        Material matImpresoCarmin;
        Material matImpresoCrema;
        Material matImpresoNegro;
        MaterialPropertyBlock bloquePropiedades;

        AudioSource fuenteAudio;
        HiloDeTinta ultimoHiloAtraido;
        bool atrayendoHilo;
        bool visualesConstruidos;
        float tiempoEfecto;
        float intensidadEfecto;
        float tiempoInmersionContacto;

        public event Action<EfectoEnCruce> AlCambiarEfectoEnCruce;

        public PruebaDeRastro Prueba => prueba;
        public MarcaMaterialEnCruce MarcaVisible => prueba.MarcaEnCruce;
        public RamaDeBifurcacion RamaActiva => prueba.RamaActiva;
        public EfectoEnCruce EfectoActual => prueba.EfectoActual;
        public RamaDeBifurcacion RamaEnAlcance { get; private set; }
        public bool EnZonaCruce { get; private set; }
        public bool EstaAtrayendoHilo => atrayendoHilo;
        public bool EstaMostrandoInmersionDeContacto => tiempoInmersionContacto > 0.01f;
        public float IntensidadEfectoActual => intensidadEfecto;
        public bool ComposicionReducidaActiva => OpcionesDelJuego.ReducirMovimiento;

        public Vector3 PosicionCruce => transform.position;
        public Vector3 PosicionPrensa => raizPrensa ? raizPrensa.position : PosicionRamaPrensaMundo;
        public Vector3 PosicionTransporte => raizTransporte ? raizTransporte.position : PosicionRamaTransporteMundo;

        public bool VisualPrensaPresente => raizPrensa && raizPrensa.gameObject.activeInHierarchy;
        public bool VisualTransporteSecaActivo => varianteSeca && varianteSeca.activeSelf;
        public bool VisualTransportePescaActivo => variantePesca && variantePesca.activeSelf;
        public bool VisualTransporteNeutralActivo => varianteNeutral && varianteNeutral.activeSelf;
        public bool EfectoPrensaVisible => grupoEfectoPrensa && grupoEfectoPrensa.activeSelf && intensidadEfecto > 0.05f;
        public bool EfectoTransporteVisible =>
            ((efectoSeca && efectoSeca.activeSelf) ||
             (efectoPesca && efectoPesca.activeSelf) ||
             (efectoNeutral && efectoNeutral.activeSelf)) &&
            intensidadEfecto > 0.05f;

        public void PrepararSonidos(AudioClip contacto, AudioClip volver)
        {
            clipContactoRama = contacto;
            clipVolverCruce = volver;
        }

        void Awake()
        {
            transform.position = PosicionCruceMundo;
            transform.rotation = Quaternion.identity;
            AsegurarConstruida();
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            OpcionesDelJuego.AlCambiar += AlCambiarOpciones;
            AsegurarConstruida();
            AplicarEstadoVisual(inmediato: true);
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            SoltarAtraccionHilo();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiar -= AlCambiarOpciones;
            SoltarAtraccionHilo();
            for (int i = 0; i < materialesInstancia.Count; i++)
                if (materialesInstancia[i]) Destroy(materialesInstancia[i]);
            materialesInstancia.Clear();
        }

        /// <summary>
        /// Consulta de solo lectura de la última decisión de secado guardada en <paramref name="partida"/>.
        /// Jamás modifica <paramref name="partida"/>, tampoco en visita de prueba.
        /// </summary>
        public EfectoEnCruce SincronizarDesdePartida(DatosDeProgreso partida)
        {
            AsegurarConstruida();
            EfectoEnCruce efecto = prueba.LeerPartida(partida);
            AplicarEstadoVisual(inmediato: true);
            return efecto;
        }

        /// <summary>Actualiza la marca material del cruce desde <see cref="UsoDeSecado"/> en memoria.</summary>
        public EfectoEnCruce SincronizarConUso(UsoDeSecado uso)
        {
            AsegurarConstruida();
            EfectoEnCruce efecto = prueba.ConfigurarUsoDeSecado(uso);
            AplicarEstadoVisual(inmediato: true);
            return efecto;
        }

        /// <summary>Devuelve el cruce a reposo sin sonido (reinicio de semilla o recarga).</summary>
        public void RestablecerEnCruceSilencioso()
        {
            AsegurarConstruida();
            prueba.VolverAlCruce();
            tiempoEfecto = 0f;
            intensidadEfecto = 0f;
            tiempoInmersionContacto = 0f;
            SoltarAtraccionHilo();
            AplicarEstadoVisual(inmediato: true);
        }

        /// <summary>
        /// Actualiza proximidad, retorno natural al cruce, pausa, atracción suave del hilo y efectos visuales.
        /// </summary>
        public void ActualizarEnBarrio(
            float dt,
            bool bloqueado,
            FiguraEterea figura,
            HiloDeTinta hilo,
            LogicaSecadoYSeguimiento seguimiento,
            bool permitirAtraccionHilo = true)
        {
            AsegurarConstruida();

            if (bloqueado)
            {
                if (!prueba.EnCruce)
                {
                    EfectoEnCruce cancelado = prueba.Aplicar(SucesoDeRastro.Cancelar());
                    tiempoEfecto = 0f;
                    intensidadEfecto = 0f;
                    AlCambiarEfectoEnCruce?.Invoke(cancelado);
                }
                tiempoInmersionContacto = 0f;
                SoltarAtraccionHilo(hilo);
                AplicarEstadoVisual(inmediato: true);
                return;
            }

            if (tiempoInmersionContacto > 0f)
                tiempoInmersionContacto = Mathf.Max(0f, tiempoInmersionContacto - dt);

            if (!figura)
            {
                RamaEnAlcance = RamaDeBifurcacion.Ninguna;
                EnZonaCruce = false;
                SoltarAtraccionHilo(hilo);
                ActualizarAnimacionVisual(dt);
                return;
            }

            Vector3 posFig = figura.transform.position;
            EvaluarProximidad(posFig, out RamaDeBifurcacion ramaCerca, out bool enCruce);
            RamaEnAlcance = ramaCerca;
            EnZonaCruce = enCruce;

            // Al caminar de vuelta sobre la gota del cruce o alejarse hacia otra zona, vuelve limpiamente al cruce.
            if (!prueba.EnCruce)
            {
                float distCruce = DistanciaXZ(posFig, PosicionCruce);
                Vector3 posRamaActiva = prueba.RamaActiva == RamaDeBifurcacion.Prensa ? PosicionPrensa : PosicionTransporte;
                float distActiva = DistanciaXZ(posFig, posRamaActiva);

                bool pisoGotaDeVuelta = distCruce <= RadioRetornoAutomaticoCruce && distCruce + 0.35f < distActiva;
                bool salioDeBifurcacion = distActiva > RadioAbandonoCruce && distCruce > RadioAbandonoCruce;

                if (pisoGotaDeVuelta || salioDeBifurcacion)
                {
                    EfectoEnCruce retorno = prueba.Aplicar(SucesoDeRastro.VolverAlCruce());
                    tiempoEfecto = 0f;
                    AlCambiarEfectoEnCruce?.Invoke(retorno);
                }
            }

            ActualizarAtraccionHilo(hilo, seguimiento, permitirAtraccionHilo);
            ActualizarAnimacionVisual(dt);
        }

        /// <summary>
        /// Ejecuta el contacto con la línea si la figura está junto a Prensa, Transporte o la gota del cruce.
        /// Nunca resuelve signos, nunca escribe progreso y nunca corta un rastro húmedo en curso.
        /// </summary>
        public bool IntentarTocarEnPosicion(
            Vector3 posFigura,
            HiloDeTinta hilo,
            LogicaSecadoYSeguimiento seguimiento,
            out EfectoEnCruce efecto)
        {
            AsegurarConstruida();
            EvaluarProximidad(posFigura, out RamaDeBifurcacion ramaCerca, out bool enCruce);
            RamaEnAlcance = ramaCerca;
            EnZonaCruce = enCruce;

            if (ramaCerca != RamaDeBifurcacion.Ninguna)
            {
                efecto = prueba.Aplicar(SucesoDeRastro.Probar(ramaCerca));
                tiempoEfecto = 0f;
                intensidadEfecto = OpcionesDelJuego.ReducirMovimiento ? 1f : 0.35f;

                Vector3 punto = ramaCerca == RamaDeBifurcacion.Prensa
                    ? (puntoContactoPrensa ? puntoContactoPrensa.position : PosicionPrensa + Vector3.up * 0.12f)
                    : (puntoContactoTransporte ? puntoContactoTransporte.position : PosicionTransporte + Vector3.up * 0.16f);

                AplicarContactoEnHilo(hilo, punto, seguimiento);
                ReproducirClip(clipContactoRama, 0.42f);
                AplicarEstadoVisual(inmediato: OpcionesDelJuego.ReducirMovimiento);
                AlCambiarEfectoEnCruce?.Invoke(efecto);
                return true;
            }

            if (enCruce)
            {
                bool refresco = seguimiento != null && seguimiento.EstaMojada && seguimiento.RefrescarConGota();
                bool veniaDeRama = !prueba.EnCruce;
                efecto = prueba.Aplicar(SucesoDeRastro.VolverAlCruce());
                tiempoEfecto = 0f;
                intensidadEfecto = 0f;

                Vector3 punto = puntoContactoCruce ? puntoContactoCruce.position : PosicionCruce + Vector3.up * 0.06f;
                AplicarContactoEnHilo(hilo, punto, seguimiento);
                if (veniaDeRama || refresco)
                    ReproducirClip(clipVolverCruce ? clipVolverCruce : clipContactoRama, 0.34f);

                AplicarEstadoVisual(inmediato: true);
                AlCambiarEfectoEnCruce?.Invoke(efecto);
                return true;
            }

            efecto = prueba.EfectoActual;
            return false;
        }

        /// <summary>Descarta la prueba de contacto activa sin alterar la marca material ni bloquear el cruce.</summary>
        public bool CancelarPruebaActiva(out EfectoEnCruce efecto)
        {
            AsegurarConstruida();
            efecto = prueba.Aplicar(SucesoDeRastro.Cancelar());
            tiempoEfecto = 0f;
            intensidadEfecto = 0f;
            tiempoInmersionContacto = 0f;
            AplicarEstadoVisual(inmediato: true);
            if (efecto.FueCancelado)
                AlCambiarEfectoEnCruce?.Invoke(efecto);
            return efecto.FueCancelado;
        }

        void EvaluarProximidad(Vector3 posFigura, out RamaDeBifurcacion ramaCerca, out bool enCruce)
        {
            float dPrensa = DistanciaXZ(posFigura, PosicionPrensa);
            float dTransp = DistanciaXZ(posFigura, PosicionTransporte);
            float dCruce = DistanciaXZ(posFigura, PosicionCruce);

            ramaCerca = RamaDeBifurcacion.Ninguna;
            if (dPrensa <= RadioContactoRama && dPrensa <= dTransp)
                ramaCerca = RamaDeBifurcacion.Prensa;
            else if (dTransp <= RadioContactoRama)
                ramaCerca = RamaDeBifurcacion.Transporte;

            enCruce = dCruce <= RadioCruce;
        }

        void AplicarContactoEnHilo(HiloDeTinta hilo, Vector3 puntoMundo, LogicaSecadoYSeguimiento seguimiento)
        {
            if (!hilo) return;
            if (seguimiento != null && seguimiento.EstaMojada)
            {
                Color colRastro = DatosRastroAlmacenes.ColorDeRastro(seguimiento.RastroActivo);
                hilo.EjecutarBeber(puntoMundo, colRastro, 0.18f);
            }
            else
            {
                Color tintaOscura = new(0.14f, 0.13f, 0.16f, 1f);
                hilo.EjecutarBeber(puntoMundo, tintaOscura, 0.22f);
                tiempoInmersionContacto = 0.34f;
            }
        }

        void ActualizarAtraccionHilo(HiloDeTinta hilo, LogicaSecadoYSeguimiento seguimiento, bool permitir)
        {
            if (!hilo || !permitir)
            {
                SoltarAtraccionHilo(hilo);
                return;
            }

            Vector3? objetivo = null;
            if (RamaEnAlcance == RamaDeBifurcacion.Prensa)
                objetivo = puntoContactoPrensa ? puntoContactoPrensa.position : PosicionPrensa + Vector3.up * 0.12f;
            else if (RamaEnAlcance == RamaDeBifurcacion.Transporte)
                objetivo = puntoContactoTransporte ? puntoContactoTransporte.position : PosicionTransporte + Vector3.up * 0.16f;
            else if (EnZonaCruce && (!prueba.EnCruce || (seguimiento != null && seguimiento.EstaMojada)))
                objetivo = puntoContactoCruce ? puntoContactoCruce.position : PosicionCruce + Vector3.up * 0.06f;

            if (objetivo.HasValue)
            {
                hilo.SolicitarAtraccionPunta(this, objetivo.Value);
                hilo.TemblorCercania = OpcionesDelJuego.ReducirMovimiento ? 0f : 0.48f;
                ultimoHiloAtraido = hilo;
                atrayendoHilo = true;
            }
            else
            {
                SoltarAtraccionHilo(hilo);
            }
        }

        void SoltarAtraccionHilo(HiloDeTinta hilo = null)
        {
            HiloDeTinta objetivo = hilo ? hilo : ultimoHiloAtraido;
            if (atrayendoHilo && objetivo)
            {
                objetivo.SoltarAtraccionPunta(this);
                objetivo.TemblorCercania = 0f;
            }
            atrayendoHilo = false;
            ultimoHiloAtraido = null;
        }

        void AlCambiarOpciones()
        {
            AplicarEstadoVisual(inmediato: true);
        }

        void ActualizarAnimacionVisual(float dt)
        {
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            bool hayEfecto = !prueba.EnCruce;

            if (reducir)
            {
                tiempoEfecto = 0f;
                intensidadEfecto = hayEfecto ? 1f : 0f;
            }
            else
            {
                float objetivo = hayEfecto ? 1f : 0f;
                float vel = hayEfecto ? 5.2f : 6.0f;
                intensidadEfecto = Mathf.MoveTowards(intensidadEfecto, objetivo, Mathf.Max(0f, dt) * vel);
                if (hayEfecto) tiempoEfecto += Mathf.Max(0f, dt);
                else tiempoEfecto = 0f;
            }

            AplicarEstadoVisual(inmediato: false);
        }

        void AplicarEstadoVisual(bool inmediato)
        {
            if (!visualesConstruidos) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            bool altoContraste = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            EfectoEnCruce ef = prueba.EfectoActual;

            if (inmediato)
                intensidadEfecto = ef.EnCruce ? 0f : 1f;

            // 1. Mostrar únicamente la variante de transporte que corresponde al uso guardado de secado.
            bool esSeca = ef.MarcaEnCruce == MarcaMaterialEnCruce.ImpresionDeCuerdaEntreSuperficies;
            bool esPesca = ef.MarcaEnCruce == MarcaMaterialEnCruce.BordeMojadoDeCesta;
            bool esNeutral = ef.MarcaEnCruce == MarcaMaterialEnCruce.Neutral;

            if (varianteSeca && varianteSeca.activeSelf != esSeca) varianteSeca.SetActive(esSeca);
            if (variantePesca && variantePesca.activeSelf != esPesca) variantePesca.SetActive(esPesca);
            if (varianteNeutral && varianteNeutral.activeSelf != esNeutral) varianteNeutral.SetActive(esNeutral);

            // 2. Efecto activo en Prensa: repetición mecánica hasta el borde de la plancha (sin castigo).
            bool activoPrensa = ef.EfectoVisual == EfectoVisualEnCruce.RepeticionHastaBordeDePlancha && intensidadEfecto > 0.02f;
            if (grupoEfectoPrensa && grupoEfectoPrensa.activeSelf != activoPrensa)
                grupoEfectoPrensa.SetActive(activoPrensa);
            if (marcoAnticipacionPrensa && marcoAnticipacionPrensa.activeSelf != activoPrensa)
                marcoAnticipacionPrensa.SetActive(activoPrensa);

            if (activoPrensa)
            {
                float cadencia = reducir ? 1f : (0.78f + 0.22f * Mathf.Floor(Mathf.Repeat(tiempoEfecto * 2.4f, 3f)) / 2f);
                Color colPrensa = altoContraste
                    ? new Color(0.05f, 0.05f, 0.06f, Mathf.Clamp01(intensidadEfecto))
                    : new Color(0.14f, 0.11f, 0.12f, Mathf.Clamp01(intensidadEfecto * cadencia));
                AplicarColorPropiedad(rendererEcoPlancha, colPrensa);
                AplicarColorPropiedad(rendererEcoVertical, colPrensa);
            }

            if (bloquePrensaAnimado)
            {
                if (activoPrensa)
                {
                    float descenso = reducir ? -0.055f : -Mathf.Abs(Mathf.Sin(tiempoEfecto * 3.2f)) * 0.065f;
                    bloquePrensaAnimado.localPosition = posBaseBloquePrensa + new Vector3(0f, descenso, 0f);
                }
                else
                {
                    bloquePrensaAnimado.localPosition = posBaseBloquePrensa;
                }
            }

            // 3. Efecto activo en Transporte: puente de tinta en cuerda, borde húmedo de cesta o arrastre neutro.
            bool activoSeca = ef.EfectoVisual == EfectoVisualEnCruce.ImpresionDeCuerdaEntreSuperficies && intensidadEfecto > 0.02f;
            bool activoPesca = ef.EfectoVisual == EfectoVisualEnCruce.BordeMojadoDeCesta && intensidadEfecto > 0.02f;
            bool activoNeutral = ef.EfectoVisual == EfectoVisualEnCruce.ContactoDeCargaNeutral && intensidadEfecto > 0.02f;

            if (efectoSeca && efectoSeca.activeSelf != activoSeca) efectoSeca.SetActive(activoSeca);
            if (efectoPesca && efectoPesca.activeSelf != activoPesca) efectoPesca.SetActive(activoPesca);
            if (efectoNeutral && efectoNeutral.activeSelf != activoNeutral) efectoNeutral.SetActive(activoNeutral);

            float pulsoOrganico = reducir ? 1f : (0.86f + 0.14f * Mathf.Sin(tiempoEfecto * 2.8f));
            Color colTintaActiva = altoContraste
                ? new Color(0.04f, 0.04f, 0.06f, Mathf.Clamp01(intensidadEfecto))
                : new Color(0.11f, 0.10f, 0.13f, Mathf.Clamp01(intensidadEfecto * pulsoOrganico));

            if (activoSeca)
            {
                for (int i = 0; i < renderersEfectoSeca.Length; i++)
                    AplicarColorPropiedad(renderersEfectoSeca[i], colTintaActiva);
            }
            if (activoPesca)
            {
                Color colMojado = altoContraste
                    ? new Color(0.04f, 0.06f, 0.09f, Mathf.Clamp01(intensidadEfecto))
                    : new Color(0.07f, 0.14f, 0.20f, Mathf.Clamp01(intensidadEfecto * pulsoOrganico));
                for (int i = 0; i < renderersEfectoPesca.Length; i++)
                    AplicarColorPropiedad(renderersEfectoPesca[i], colMojado);
            }
            if (activoNeutral)
            {
                AplicarColorPropiedad(rendererEfectoNeutral, colTintaActiva);
            }

            // 4. Vuelta al cruce resuelta solo con materia del lugar: gota más húmeda sobre las tablas y pisadas de vuelta.
            bool mostrarRetorno = !ef.EnCruce;
            if (rendererGotaRetorno)
            {
                if (rendererGotaRetorno.gameObject.activeSelf != mostrarRetorno)
                    rendererGotaRetorno.gameObject.SetActive(mostrarRetorno);
                if (mostrarRetorno)
                {
                    float esc = reducir ? 1.0f : 1.0f + Mathf.Sin(tiempoEfecto * 2.2f) * 0.04f;
                    rendererGotaRetorno.transform.localScale = new Vector3(1.56f * esc, 1.38f * esc, 1f);
                    Color colHalo = altoContraste
                        ? new Color(0.05f, 0.05f, 0.07f, 0.72f)
                        : new Color(0.11f, 0.11f, 0.14f, 0.54f * pulsoOrganico);
                    AplicarColorPropiedad(rendererGotaRetorno, colHalo);
                }
            }

            float alfaPisadasPrensa = ef.RamaActiva == RamaDeBifurcacion.Prensa
                ? (altoContraste ? 0.90f : 0.76f)
                : 0.24f;
            float alfaPisadasTransp = ef.RamaActiva == RamaDeBifurcacion.Transporte
                ? (altoContraste ? 0.90f : 0.76f)
                : 0.24f;
            Color colPisPrensa = new(0.11f, 0.10f, 0.12f, alfaPisadasPrensa);
            Color colPisTransp = new(0.11f, 0.10f, 0.12f, alfaPisadasTransp);
            for (int i = 0; i < renderersPisadasPrensa.Length; i++)
                AplicarColorPropiedad(renderersPisadasPrensa[i], colPisPrensa);
            for (int i = 0; i < renderersPisadasTransporte.Length; i++)
                AplicarColorPropiedad(renderersPisadasTransporte[i], colPisTransp);

            if (rendererGotaCruce)
            {
                Color colGota = altoContraste
                    ? new Color(0.05f, 0.05f, 0.07f, 0.98f)
                    : new Color(0.12f, 0.12f, 0.15f, mostrarRetorno ? 0.98f : 0.93f);
                AplicarColorPropiedad(rendererGotaCruce, colGota);
            }
        }

        void AplicarColorPropiedad(MeshRenderer r, Color color)
        {
            if (!r) return;
            bloquePropiedades ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(bloquePropiedades);
            bloquePropiedades.SetColor(IdColor, color);
            bloquePropiedades.SetColor(IdBaseColor, color);
            r.SetPropertyBlock(bloquePropiedades);
        }

        void AsegurarConstruida()
        {
            if (visualesConstruidos && raizVisual) return;

            fuenteAudio = GetComponent<AudioSource>();
            if (!fuenteAudio) fuenteAudio = gameObject.AddComponent<AudioSource>();
            fuenteAudio.playOnAwake = false;
            fuenteAudio.spatialBlend = 0.25f;

            AsegurarTexturasYMateriales();

            var goRaiz = new GameObject("VisualesBifurcacionP4");
            goRaiz.hideFlags = HideFlags.DontSave;
            goRaiz.transform.SetParent(transform, false);
            raizVisual = goRaiz.transform;

            ConstruirHubCruce();
            ConstruirRamaPrensa();
            ConstruirRamaTransporte();

            visualesConstruidos = true;
            AplicarEstadoVisual(inmediato: true);
        }

        void ConstruirHubCruce()
        {
            // Tablas bajas desgastadas del muelle asentadas en el cruce (materia del lugar en vez de aros de interfaz).
            Transform tablas = new GameObject("TablasCruce").transform;
            tablas.SetParent(raizVisual, false);
            tablas.localRotation = Quaternion.Euler(0f, -3.5f, 0f);
            CrearCajaSinColision(tablas, "TablaCruceNorte", new Vector3(-0.08f, 0.008f, 0.36f),
                new Vector3(1.56f, 0.016f, 0.31f), matGrisallaTablaCruceClara);
            CrearCajaSinColision(tablas, "TablaCruceCentro", new Vector3(0.06f, 0.009f, 0.01f),
                new Vector3(1.72f, 0.018f, 0.34f), matGrisallaTablaCruceMedia);
            CrearCajaSinColision(tablas, "TablaCruceSur", new Vector3(-0.14f, 0.008f, -0.35f),
                new Vector3(1.42f, 0.016f, 0.30f), matGrisallaTablaCruceClara);
            // Clavos oscuros sutiles en los extremos de las tablas.
            CrearCajaSinColision(tablas, "ClavoCruceA", new Vector3(-0.74f, 0.018f, 0.05f), new Vector3(0.045f, 0.006f, 0.045f), matGrisallaOscura);
            CrearCajaSinColision(tablas, "ClavoCruceB", new Vector3(0.84f, 0.018f, -0.02f), new Vector3(0.045f, 0.006f, 0.045f), matGrisallaOscura);

            // Gota pintada de tinta embebida en la junta de las tablas del cruce (sirve para volver y refrescar el hilo).
            GameObject gota = CrearQuadSuelo("GotaDelCruce", raizVisual, new Vector3(0f, 0.025f, 0.02f), 8f,
                new Vector2(1.24f, 1.08f), CrearMaterialUnlit(texGotaCruce, 3023));
            rendererGotaCruce = gota.GetComponent<MeshRenderer>();

            // Corrimiento capilar orgánico alrededor de la gota cuando una rama está activa (sin aro punteado).
            GameObject gotaRet = CrearQuadSuelo("GotaCruceRetorno", raizVisual, new Vector3(0.02f, 0.023f, 0.02f), -6f,
                new Vector2(1.56f, 1.38f), CrearMaterialUnlit(texGotaCruceActiva, 3022));
            rendererGotaRetorno = gotaRet.GetComponent<MeshRenderer>();
            gotaRet.SetActive(false);

            puntoContactoCruce = new GameObject("PuntoContactoCruce").transform;
            puntoContactoCruce.SetParent(raizVisual, false);
            puntoContactoCruce.localPosition = new Vector3(0f, 0.08f, 0.02f);

            // Restos de papel impreso recortado y rasgado hacia la prensa (materia de imprenta, no iconos ni rombos).
            Material matRecorteA = CrearMaterialUnlit(texRecortePapelA, 3024);
            Material matRecorteB = CrearMaterialUnlit(texRecortePapelB, 3024);
            Vector3 dirPrensa = PosicionRamaPrensaMundo - PosicionCruceMundo;
            Vector3 perpPrensa = new Vector3(-dirPrensa.z, 0f, dirPrensa.x).normalized;
            (float u, float lat, float yaw, Vector2 tam, bool esB)[] recortes =
            {
                (0.27f, -0.18f, -24f, new Vector2(0.46f, 0.24f), false),
                (0.46f,  0.14f,  19f, new Vector2(0.36f, 0.26f), true),
                (0.62f, -0.06f, -11f, new Vector2(0.54f, 0.18f), false),
                (0.74f,  0.22f,  46f, new Vector2(0.30f, 0.23f), true),
            };
            for (int i = 0; i < recortes.Length; i++)
            {
                var r = recortes[i];
                Vector3 p = dirPrensa * r.u + perpPrensa * r.lat;
                p.y = 0.024f + i * 0.0005f;
                CrearQuadSuelo($"RecortePapelPrensa_{i}", raizVisual, p, r.yaw, r.tam, r.esB ? matRecorteB : matRecorteA);
            }

            // Pisadas húmedas de tinta en el suelo volviendo desde Prensa hacia las tablas del cruce.
            Material matPisada = CrearMaterialUnlit(texPisadaTinta, 3022);
            float yawVolverPrensa = Mathf.Atan2(-dirPrensa.x, -dirPrensa.z) * Mathf.Rad2Deg;
            float[] uPisP = { 0.66f, 0.46f, 0.27f };
            float[] latPisP = { 0.26f, 0.10f, 0.24f };
            renderersPisadasPrensa = new MeshRenderer[uPisP.Length];
            for (int i = 0; i < uPisP.Length; i++)
            {
                Vector3 p = dirPrensa * uPisP[i] + perpPrensa * latPisP[i];
                p.y = 0.023f;
                float flipX = (i % 2 == 0) ? 1f : -1f;
                GameObject pis = CrearQuadSuelo($"PisadaVueltaPrensa_{i}", raizVisual, p,
                    yawVolverPrensa + ((i % 2 == 0) ? -9f : 11f), new Vector2(0.32f * flipX, 0.52f), matPisada);
                renderersPisadasPrensa[i] = pis.GetComponent<MeshRenderer>();
            }

            // Derecha (Transporte): manchas orgánicas desiguales y pisadas húmedas volviendo a la gota del cruce.
            Material matMancha = CrearMaterialUnlit(texManchaTransporte, 3022);
            Vector3 dirTransp = PosicionRamaTransporteMundo - PosicionCruceMundo;
            Vector3 perpTransp = new Vector3(-dirTransp.z, 0f, dirTransp.x).normalized;
            float[] us = { 0.28f, 0.54f, 0.74f };
            float[] lats = { -0.18f, 0.14f, -0.10f };
            float[] escs = { 0.46f, 0.54f, 0.40f };
            float[] yaws = { 28f, 64f, 38f };
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = dirTransp * us[i] + perpTransp * lats[i];
                p.y = 0.024f;
                CrearQuadSuelo($"GuiaTransporte_{i}", raizVisual, p, yaws[i], new Vector2(escs[i], escs[i] * 1.24f), matMancha);
            }

            float yawVolverTransp = Mathf.Atan2(-dirTransp.x, -dirTransp.z) * Mathf.Rad2Deg;
            float[] uPisT = { 0.66f, 0.44f, 0.24f };
            float[] latPisT = { -0.22f, -0.05f, -0.20f };
            renderersPisadasTransporte = new MeshRenderer[uPisT.Length];
            for (int i = 0; i < uPisT.Length; i++)
            {
                Vector3 p = dirTransp * uPisT[i] + perpTransp * latPisT[i];
                p.y = 0.023f;
                float flipX = (i % 2 == 0) ? 1f : -1f;
                GameObject pis = CrearQuadSuelo($"PisadaVueltaTransporte_{i}", raizVisual, p,
                    yawVolverTransp + ((i % 2 == 0) ? 8f : -10f), new Vector2(0.32f * flipX, 0.52f), matPisada);
                renderersPisadasTransporte[i] = pis.GetComponent<MeshRenderer>();
            }
        }

        void ConstruirRamaPrensa()
        {
            var goPrensa = new GameObject("RamaPrensa_NudoImpreso");
            goPrensa.transform.SetParent(raizVisual, false);
            goPrensa.transform.localPosition = PosicionRamaPrensaMundo - PosicionCruceMundo;
            raizPrensa = goPrensa.transform;

            puntoContactoPrensa = new GameObject("PuntoContactoPrensa").transform;
            puntoContactoPrensa.SetParent(raizPrensa, false);
            puntoContactoPrensa.localPosition = new Vector3(0f, 0.16f, 0f);

            // 1. Plancha impresa horizontal plana en el suelo: tres nudos idénticos en fila rígida con marco de plancha.
            CrearCajaSinColision(raizPrensa, "PlanchaBaseImpresa", new Vector3(0f, 0.014f, 0f),
                new Vector3(2.26f, 0.028f, 1.48f), matImpresoNegro);
            CrearQuadSuelo("HojaPlanchaSuelo", raizPrensa, new Vector3(0f, 0.032f, 0f), 0f,
                new Vector2(2.14f, 1.36f), CrearMaterialUnlit(texHojaPlanchaPrensa, 3024));

            // 2. Pliego vertical de prueba impresa (cara al jugador, -Z) para lectura inequívoca desde la cámara del juego a 320 px.
            Transform atril = new GameObject("RespaldoPlanchaPrensa").transform;
            atril.SetParent(raizPrensa, false);
            atril.localPosition = new Vector3(0f, 0f, 0.78f);
            CrearCajaSinColision(atril, "PostePrensaIzq", new Vector3(-0.96f, 0.56f, 0.04f), new Vector3(0.08f, 1.12f, 0.08f), matGrisallaOscura);
            CrearCajaSinColision(atril, "PostePrensaDer", new Vector3(0.96f, 0.56f, 0.04f), new Vector3(0.08f, 1.12f, 0.08f), matGrisallaOscura);
            CrearCajaSinColision(atril, "TableroPrensa", new Vector3(0f, 0.62f, 0.04f), new Vector3(2.04f, 0.94f, 0.05f), matImpresoNegro);
            CrearQuadVertical("PliegoVerticalPrensa", atril, new Vector3(0f, 0.62f, -0.005f),
                new Vector2(1.92f, 0.84f), CrearMaterialUnlit(texHojaPlanchaPrensa, 3025));

            // 3. Bloque mecánico de prensa / tampón rígido de catálogo sobre el borde trasero (idéntico, plano, sin peso).
            Transform prensa = new GameObject("BloqueSelloPrensa").transform;
            prensa.SetParent(raizPrensa, false);
            posBaseBloquePrensa = new Vector3(-0.62f, 0.24f, 0.36f);
            prensa.localPosition = posBaseBloquePrensa;
            bloquePrensaAnimado = prensa;
            CrearCajaSinColision(prensa, "BasePlanchaMetal", new Vector3(0f, -0.10f, 0f), new Vector3(0.72f, 0.12f, 0.44f), matImpresoNegro);
            CrearCajaSinColision(prensa, "CuerpoTampónImpreso", new Vector3(0f, 0.04f, 0f), new Vector3(0.56f, 0.18f, 0.34f), matImpresoCarmin);
            CrearCajaSinColision(prensa, "PosteMangoIzq", new Vector3(-0.18f, 0.20f, 0f), new Vector3(0.07f, 0.18f, 0.07f), matGrisallaOscura);
            CrearCajaSinColision(prensa, "PosteMangoDer", new Vector3(0.18f, 0.20f, 0f), new Vector3(0.07f, 0.18f, 0.07f), matGrisallaOscura);
            CrearCajaSinColision(prensa, "BarraMangoPrensa", new Vector3(0f, 0.30f, 0f), new Vector3(0.50f, 0.08f, 0.08f), matGrisallaOscura);

            // 4. Efecto al probar Prensa: segunda tira mecánica idéntica estampada hasta el borde de plancha + marco de anticipación.
            grupoEfectoPrensa = new GameObject("EfectoRepeticionPlancha");
            grupoEfectoPrensa.transform.SetParent(raizPrensa, false);
            GameObject ecoSuelo = CrearQuadSuelo("EcoPlanchaSuelo", grupoEfectoPrensa.transform,
                new Vector3(0f, 0.038f, 0f), 0f, new Vector2(2.38f, 1.58f), CrearMaterialUnlit(texEcoPlanchaPrensa, 3028));
            rendererEcoPlancha = ecoSuelo.GetComponent<MeshRenderer>();

            GameObject ecoVert = CrearQuadVertical("EcoPlanchaVertical", grupoEfectoPrensa.transform,
                new Vector3(0f, 0.62f, 0.76f), new Vector2(2.12f, 0.98f), CrearMaterialUnlit(texEcoPlanchaPrensa, 3029));
            rendererEcoVertical = ecoVert.GetComponent<MeshRenderer>();

            // Tira repetida adicional estampada al frente hasta el borde recto de la plancha (clara a 320 px en grises).
            CrearCajaSinColision(grupoEfectoPrensa.transform, "BaseTiraRepetida", new Vector3(0f, 0.015f, -1.04f),
                new Vector3(2.26f, 0.026f, 0.62f), matImpresoNegro);
            CrearQuadSuelo("TiraRepetidaImpresa", grupoEfectoPrensa.transform, new Vector3(0f, 0.034f, -1.04f), 0f,
                new Vector2(2.14f, 0.52f), CrearMaterialUnlit(texHojaPlanchaPrensa, 3027));
            grupoEfectoPrensa.SetActive(false);

            // Marco geométrico anticipando cómo reconocer la repetición impresa hacia delante (sin castigo).
            marcoAnticipacionPrensa = new GameObject("MarcoAnticipacionRepeticion");
            marcoAnticipacionPrensa.transform.SetParent(raizPrensa, false);
            marcoAnticipacionPrensa.transform.localPosition = new Vector3(0f, 0.030f, -1.48f);
            CrearMarcoRectangular(marcoAnticipacionPrensa.transform, 1.88f, 0.24f, 0.065f, matImpresoNegro);
            marcoAnticipacionPrensa.SetActive(false);
        }

        void ConstruirRamaTransporte()
        {
            var goTransp = new GameObject("RamaTransporte_MarcaCarga");
            goTransp.transform.SetParent(raizVisual, false);
            goTransp.transform.localPosition = PosicionRamaTransporteMundo - PosicionCruceMundo;
            raizTransporte = goTransp.transform;

            puntoContactoTransporte = new GameObject("PuntoContactoTransporte").transform;
            puntoContactoTransporte.SetParent(raizTransporte, false);
            puntoContactoTransporte.localPosition = new Vector3(0f, 0.22f, 0f);

            ConstruirVarianteQuienSeca();
            ConstruirVarianteQuienPesca();
            ConstruirVarianteNeutral();
        }

        void ConstruirVarianteQuienSeca()
        {
            // Dos superficies reales en contacto (tablón inferior + cajón de madera escalonado) con el MISMO nudo
            // que la prensa pero deformado por el peso real: lado izquierdo hundido, cabos de distinto largo,
            // una hebra corrida y la cuerda continuando tensa sobre la arista y la tapa del cajón.
            varianteSeca = new GameObject("Variante_QuienSeca_CuerdaDosSuperficies");
            varianteSeca.transform.SetParent(raizTransporte, false);

            Transform grupo = new GameObject("SuperficiesEnContacto").transform;
            grupo.SetParent(varianteSeca.transform, false);
            grupo.localRotation = Quaternion.Euler(0f, -11f, 0f);

            // Superficie 1: tablón de carga bajo claro-medio para contrastar el nudo deformado y despegarse del suelo.
            CrearCajaSinColision(grupo, "TablonInferiorSecado", new Vector3(-0.08f, 0.06f, -0.05f),
                new Vector3(2.04f, 0.12f, 1.56f), matGrisallaTablaCruceClara);
            // Superficie 2: cajón de secado más claro apoyado encima, marcando un escalón nítido entre dos superficies.
            CrearCajaSinColision(grupo, "CajonSuperiorSecado", new Vector3(0.18f, 0.42f, 0.34f),
                new Vector3(1.34f, 0.60f, 0.78f), matGrisallaMaderaClara);
            // Listones de esquina para marcar el volumen físico con peso.
            CrearCajaSinColision(grupo, "ListonCajonIzq", new Vector3(-0.46f, 0.42f, -0.05f),
                new Vector3(0.08f, 0.62f, 0.06f), matGrisallaOscura);
            CrearCajaSinColision(grupo, "ListonCajonDer", new Vector3(0.82f, 0.42f, -0.05f),
                new Vector3(0.08f, 0.62f, 0.06f), matGrisallaOscura);

            // Impresión continua del nudo real apretado sobre el tablón delantero y de la cuerda subiendo al cajón:
            // Las coordenadas de empalme coinciden al centímetro en las tres caras (tablón, cara vertical y tapa).
            Material matCuerdaPlana = CrearMaterialUnlit(texCuerdaPlancha, 3024);
            Material matCuerdaVert = CrearMaterialUnlit(texCuerdaVertical, 3025);
            Material matCuerdaTapa = CrearMaterialUnlit(texCuerdaTapa, 3024);
            CrearQuadSuelo("ImpresionCuerda_Tablon", grupo, new Vector3(-0.06f, 0.128f, -0.43f), 0f,
                new Vector2(1.90f, 0.78f), matCuerdaPlana);
            CrearQuadVertical("ImpresionCuerda_CaraVertical", grupo, new Vector3(0.18f, 0.42f, -0.058f),
                new Vector2(1.30f, 0.60f), matCuerdaVert);
            CrearQuadSuelo("ImpresionCuerda_TapaSuperior", grupo, new Vector3(0.18f, 0.728f, 0.34f), 0f,
                new Vector2(1.30f, 0.76f), matCuerdaTapa);

            // Efecto activo al tocar con la línea: refuerzo capilar exacto sobre el mismo nudo, la hebra corrida y la cuerda.
            efectoSeca = new GameObject("EfectoActivo_CuerdaDosSuperficies");
            efectoSeca.transform.SetParent(grupo, false);
            GameObject a1 = CrearQuadSuelo("PuenteTinta_Tablon", efectoSeca.transform, new Vector3(-0.06f, 0.134f, -0.43f), 0f,
                new Vector2(1.90f, 0.78f), CrearMaterialUnlit(texCuerdaActivaPlancha, 3029));
            GameObject a2 = CrearQuadVertical("PuenteTinta_Vertical", efectoSeca.transform, new Vector3(0.18f, 0.42f, -0.066f),
                new Vector2(1.30f, 0.60f), CrearMaterialUnlit(texCuerdaActivaVertical, 3029));
            GameObject a3 = CrearQuadSuelo("PuenteTinta_Superior", efectoSeca.transform, new Vector3(0.18f, 0.735f, 0.34f), 0f,
                new Vector2(1.30f, 0.76f), CrearMaterialUnlit(texCuerdaActivaTapa, 3029));
            renderersEfectoSeca = new[]
            {
                a1.GetComponent<MeshRenderer>(),
                a2.GetComponent<MeshRenderer>(),
                a3.GetComponent<MeshRenderer>(),
            };
            efectoSeca.SetActive(false);
        }

        void ConstruirVarianteQuienPesca()
        {
            // Borde mojado de la cesta remendada del 12: trama ovalada de mimbre, tramo roto con puntadas de remiendo,
            // cabo del nudo mojado colgando hacia el tablón, escamas y gotas que se alejan en la dirección en que
            // se la llevaron (más juntas donde se detuvo).
            variantePesca = new GameObject("Variante_QuienPesca_BordeMojadoCesta");
            variantePesca.transform.SetParent(raizTransporte, false);

            Transform planoMojado = new GameObject("TarimaEscurridoCesta").transform;
            planoMojado.SetParent(variantePesca.transform, false);
            planoMojado.localPosition = new Vector3(0f, 0.17f, 0.10f);
            planoMojado.localRotation = Quaternion.Euler(-11f, 6f, 0f);

            CrearCajaSinColision(planoMojado, "TablonEscurridoIzq", new Vector3(-0.68f, -0.04f, -0.05f),
                new Vector3(0.60f, 0.08f, 1.62f), matGrisallaMaderaClara);
            CrearCajaSinColision(planoMojado, "TablonEscurridoCentro", new Vector3(0.00f, -0.04f, 0.04f),
                new Vector3(0.62f, 0.08f, 1.76f), matGrisallaTablaCruceClara);
            CrearCajaSinColision(planoMojado, "TablonEscurridoDer", new Vector3(0.68f, -0.04f, -0.02f),
                new Vector3(0.58f, 0.08f, 1.56f), matGrisallaMaderaClara);
            Transform cuna = CrearCajaSinColision(variantePesca.transform, "CunaTraseraEscurrido",
                new Vector3(0.06f, 0.12f, 0.72f), new Vector3(1.86f, 0.24f, 0.24f), matGrisallaOscura);
            cuna.localRotation = Quaternion.Euler(0f, 6f, 0f);

            // Impresión del borde ovalado de mimbre con tramo roto remendado, cabo del nudo mojado y escamas.
            CrearQuadSuelo("MarcaBordeMojadoCesta", planoMojado, new Vector3(0f, 0.012f, -0.02f), 0f,
                new Vector2(2.02f, 1.70f), CrearMaterialUnlit(texBordeCesta, 3024));

            // Rastro de gotas en el suelo alejándose hacia el almacén (+X, +Z), más juntas en las paradas.
            CrearQuadSuelo("RastroGotasCesta", variantePesca.transform, new Vector3(1.66f, 0.030f, 0.28f), 64f,
                new Vector2(1.36f, 2.55f), CrearMaterialUnlit(texGotasCestaCamino, 3024));

            // Efecto activo al tocar con la línea: aviva el borde de mimbre, el remiendo, el cabo del nudo y las gotas.
            efectoPesca = new GameObject("EfectoActivo_BordeMojadoCesta");
            efectoPesca.transform.SetParent(variantePesca.transform, false);
            GameObject ePesca = CrearQuadSuelo("CapilaridadCestaActiva", efectoPesca.transform,
                new Vector3(0f, 0.188f, 0.08f), 0f, new Vector2(2.04f, 1.72f), CrearMaterialUnlit(texBordeCestaActivo, 3029));
            ePesca.transform.SetParent(planoMojado, false);
            ePesca.transform.localPosition = new Vector3(0f, 0.019f, -0.02f);
            ePesca.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ePesca.transform.SetParent(efectoPesca.transform, true);

            GameObject eGotas = CrearQuadSuelo("GotasActivasCestaSuelo", efectoPesca.transform,
                new Vector3(1.66f, 0.036f, 0.28f), 64f, new Vector2(1.38f, 2.58f), CrearMaterialUnlit(texGotasCestaCaminoActivo, 3028));
            renderersEfectoPesca = new[]
            {
                ePesca.GetComponent<MeshRenderer>(),
                eGotas.GetComponent<MeshRenderer>(),
            };
            efectoPesca.SetActive(false);
        }

        void ConstruirVarianteNeutral()
        {
            // Sin decisión previa del Mercado: marca neutra de apoyo y arrastre de carga irregular y direccional,
            // claramente distinta de la prensa y sin atribuir cuerda de secado ni borde mojado de cesta.
            varianteNeutral = new GameObject("Variante_Neutral_ContactoCarga");
            varianteNeutral.transform.SetParent(raizTransporte, false);

            // Dos calzos bajos irregulares de muelle en ángulos distintos (ni cajón escalonado ni tarima de cesta).
            Transform calzoA = CrearCajaSinColision(varianteNeutral.transform, "CalzoApoyoNeutral",
                new Vector3(0.28f, 0.09f, 0.62f), new Vector3(1.32f, 0.18f, 0.34f), matGrisallaMaderaMedia);
            calzoA.localRotation = Quaternion.Euler(0f, -21f, 0f);
            Transform calzoB = CrearCajaSinColision(varianteNeutral.transform, "TacoArrastreNeutral",
                new Vector3(-0.46f, 0.06f, 0.24f), new Vector3(0.46f, 0.12f, 0.26f), matGrisallaOscura);
            calzoB.localRotation = Quaternion.Euler(0f, 16f, 0f);

            // Mancha irregular ancha y oscura de arrastre con dirección y peso desigual (por encima de las juntas del suelo).
            CrearQuadSuelo("MarcaArrastreNeutral", varianteNeutral.transform,
                new Vector3(-0.04f, 0.032f, -0.14f), -16f, new Vector2(2.26f, 1.88f),
                CrearMaterialUnlit(texArrastreNeutral, 3025));

            efectoNeutral = new GameObject("EfectoActivo_ContactoNeutral");
            efectoNeutral.transform.SetParent(varianteNeutral.transform, false);
            GameObject eNeut = CrearQuadSuelo("TintaArrastreNeutralActivo", efectoNeutral.transform,
                new Vector3(-0.06f, 0.038f, -0.22f), -16f, new Vector2(2.42f, 2.04f),
                CrearMaterialUnlit(texArrastreNeutralActivo, 3029));
            rendererEfectoNeutral = eNeut.GetComponent<MeshRenderer>();
            efectoNeutral.SetActive(false);
        }

        void AsegurarTexturasYMateriales()
        {
            if (!texGotaCruce) texGotaCruce = CrearTexturaGotaOrganica(halo: false);
            if (!texGotaCruceActiva) texGotaCruceActiva = CrearTexturaGotaOrganica(halo: true);
            if (!texPisadaTinta) texPisadaTinta = CrearTexturaPisadaTinta();
            if (!texRecortePapelA) texRecortePapelA = CrearTexturaRecortePapel(conNudoCortado: false);
            if (!texRecortePapelB) texRecortePapelB = CrearTexturaRecortePapel(conNudoCortado: true);
            if (!texManchaTransporte) texManchaTransporte = CrearTexturaManchaOrganica();
            if (!texHojaPlanchaPrensa) texHojaPlanchaPrensa = CrearTexturaHojaPlanchaPrensa();
            if (!texEcoPlanchaPrensa) texEcoPlanchaPrensa = CrearTexturaEcoPlanchaPrensa();
            if (!texCuerdaPlancha) texCuerdaPlancha = CrearTexturaCuerdaTablon(soloActivo: false);
            if (!texCuerdaVertical) texCuerdaVertical = CrearTexturaCuerdaVertical(soloActivo: false);
            if (!texCuerdaTapa) texCuerdaTapa = CrearTexturaCuerdaTapa(soloActivo: false);
            if (!texCuerdaActivaPlancha) texCuerdaActivaPlancha = CrearTexturaCuerdaTablon(soloActivo: true);
            if (!texCuerdaActivaVertical) texCuerdaActivaVertical = CrearTexturaCuerdaVertical(soloActivo: true);
            if (!texCuerdaActivaTapa) texCuerdaActivaTapa = CrearTexturaCuerdaTapa(soloActivo: true);
            if (!texBordeCesta) texBordeCesta = CrearTexturaBordeMojadoCesta(soloActivo: false);
            if (!texBordeCestaActivo) texBordeCestaActivo = CrearTexturaBordeMojadoCesta(soloActivo: true);
            if (!texGotasCestaCamino) texGotasCestaCamino = CrearTexturaGotasCestaCamino(soloActivo: false);
            if (!texGotasCestaCaminoActivo) texGotasCestaCaminoActivo = CrearTexturaGotasCestaCamino(soloActivo: true);
            if (!texArrastreNeutral) texArrastreNeutral = CrearTexturaArrastreNeutral(soloActivo: false);
            if (!texArrastreNeutralActivo) texArrastreNeutralActivo = CrearTexturaArrastreNeutral(soloActivo: true);

            if (!matGrisallaMaderaClara) matGrisallaMaderaClara = CrearMaterialGrisalla(0.86f, 1);
            if (!matGrisallaMaderaMedia) matGrisallaMaderaMedia = CrearMaterialGrisalla(0.64f, 1);
            if (!matGrisallaTablaCruceClara) matGrisallaTablaCruceClara = CrearMaterialGrisalla(0.77f, 1);
            if (!matGrisallaTablaCruceMedia) matGrisallaTablaCruceMedia = CrearMaterialGrisalla(0.68f, 1);
            if (!matGrisallaOscura) matGrisallaOscura = CrearMaterialGrisalla(0.24f, 2);
            if (!matImpresoCarmin) matImpresoCarmin = CrearMaterialImpreso(PaletaImpresa.Carmin);
            if (!matImpresoCrema) matImpresoCrema = CrearMaterialImpreso(PaletaImpresa.Crema);
            if (!matImpresoNegro) matImpresoNegro = CrearMaterialImpreso(PaletaImpresa.Negro);
        }

        Material CrearMaterialUnlit(Texture2D tex, int cola)
        {
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(sh) { hideFlags = HideFlags.DontSave, mainTexture = tex, renderQueue = cola };
            materialesInstancia.Add(m);
            return m;
        }

        Material CrearMaterialGrisalla(float valor, int pigmento)
        {
            Shader sh = Shader.Find("PortSemblant/Grisalla") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(sh) { hideFlags = HideFlags.DontSave };
            if (m.HasProperty("_Valor")) m.SetFloat("_Valor", valor);
            if (m.HasProperty("_Pigmento")) m.SetFloat("_Pigmento", pigmento);
            m.enableInstancing = true;
            materialesInstancia.Add(m);
            return m;
        }

        Material CrearMaterialImpreso(Color color)
        {
            Shader sh = Shader.Find("PortSemblant/Impreso") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(sh) { hideFlags = HideFlags.DontSave };
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            materialesInstancia.Add(m);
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

        static GameObject CrearQuadVertical(string nombre, Transform padre, Vector3 pos, Vector2 tam, Material mat)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = nombre;
            DestruirColision(q);
            q.transform.SetParent(padre, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.identity; // Mira hacia -Z (hacia el jugador llegando al cruce).
            q.transform.localScale = new Vector3(tam.x, tam.y, 1f);
            MeshRenderer r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q;
        }

        static Transform CrearCajaSinColision(Transform padre, string nombre, Vector3 pos, Vector3 esc, Material mat)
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

        static void CrearMarcoRectangular(Transform padre, float ancho, float fondo, float grosor, Material mat)
        {
            CrearCajaSinColision(padre, "MarcoN", new Vector3(0f, 0f, fondo * 0.5f), new Vector3(ancho, 0.014f, grosor), mat);
            CrearCajaSinColision(padre, "MarcoS", new Vector3(0f, 0f, -fondo * 0.5f), new Vector3(ancho, 0.014f, grosor), mat);
            CrearCajaSinColision(padre, "MarcoO", new Vector3(-ancho * 0.5f, 0f, 0f), new Vector3(grosor, 0.014f, fondo), mat);
            CrearCajaSinColision(padre, "MarcoE", new Vector3(ancho * 0.5f, 0f, 0f), new Vector3(grosor, 0.014f, fondo), mat);
        }

        static void DestruirColision(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (!c) return;
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }

        void ReproducirClip(AudioClip clip, float volumen)
        {
            if (!clip || clip.length <= 0.01f || !fuenteAudio || !Application.isPlaying) return;
            MemoriaSonido.AsegurarCargado(clip);
            fuenteAudio.PlayOneShot(clip, Mathf.Clamp01(volumen) * MezcladorDeVolumen.Voces);
        }

        static float DistanciaXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // ---- Texturas procedurales de alto contraste (diseñadas para leerse en gris a 320x180 px y de cerca sin texto) ----

        /// <summary>Equivalente exacto a smoothstep(edge0, edge1, x) de GLSL (evita la firma distinta de Mathf.SmoothStep).</summary>
        static float PasoSuave(float edge0, float edge1, float x)
        {
            float den = edge1 - edge0;
            if (Mathf.Abs(den) <= 1e-7f) return x >= edge1 ? 1f : 0f;
            float t = Mathf.Clamp01((x - edge0) / den);
            return t * t * (3f - 2f * t);
        }

        static float DistSegmento(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 <= 1e-8f)
            {
                t = 0f;
                return Vector2.Distance(p, a);
            }
            t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            Vector2 proy = a + ab * t;
            return Vector2.Distance(p, proy);
        }

        static Vector2[] MuestrearBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int pasos)
        {
            var pts = new Vector2[pasos + 1];
            for (int i = 0; i <= pasos; i++)
            {
                float u = i / (float)pasos;
                float m = 1f - u;
                pts[i] = m * m * m * p0
                       + 3f * m * m * u * p1
                       + 3f * m * u * u * p2
                       + u * u * u * p3;
            }
            return pts;
        }

        static float DistPolilinea(Vector2 p, Vector2[] pts, out float tGlobal)
        {
            float mejor = float.MaxValue;
            tGlobal = 0f;
            int segs = pts.Length - 1;
            if (segs <= 0) return mejor;
            for (int i = 0; i < segs; i++)
            {
                float d = DistSegmento(p, pts[i], pts[i + 1], out float tLoc);
                if (d < mejor)
                {
                    mejor = d;
                    tGlobal = (i + tLoc) / segs;
                }
            }
            return mejor;
        }

        static float TrazoPolilinea(Vector2 p, Vector2[] pts, float radioInicio, float radioFin, float suavizado, out float tGlobal, out float distReal)
        {
            distReal = DistPolilinea(p, pts, out tGlobal);
            float rad = Mathf.Lerp(radioInicio, radioFin, tGlobal);
            return PasoSuave(rad + suavizado, Mathf.Max(0.001f, rad - suavizado * 0.65f), distReal);
        }

        static float BandaOvalo(Vector2 p, Vector2 centro, float rx, float ry, float giroRad, float semiancho, float suavizado, out float anguloLocal)
        {
            Vector2 d = p - centro;
            float c = Mathf.Cos(-giroRad);
            float s = Mathf.Sin(-giroRad);
            Vector2 l = new(d.x * c - d.y * s, d.x * s + d.y * c);
            anguloLocal = Mathf.Atan2(l.y / Mathf.Max(0.001f, ry), l.x / Mathf.Max(0.001f, rx));
            Vector2 q = new(l.x / Mathf.Max(0.001f, rx), l.y / Mathf.Max(0.001f, ry));
            float r = q.magnitude;
            float distAprox = Mathf.Abs(r - 1f) * Mathf.Min(rx, ry);
            return PasoSuave(semiancho + suavizado, Mathf.Max(0.001f, semiancho - suavizado * 0.6f), distAprox);
        }

        static float GotaElongada(Vector2 p, Vector2 centro, Vector2 dir, float largo, float ancho)
        {
            Vector2 dn = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.up;
            Vector2 perp = new(-dn.y, dn.x);
            Vector2 rel = p - centro;
            float along = Vector2.Dot(rel, dn) / Mathf.Max(0.001f, largo);
            float across = Vector2.Dot(rel, perp) / Mathf.Max(0.001f, ancho);
            // Más redonda delante (+along) y ligeramente afilada atrás (-along).
            float factorAncho = Mathf.Lerp(0.62f, 1.08f, Mathf.Clamp01((along + 1f) * 0.5f));
            float d = Mathf.Sqrt(along * along + Mathf.Pow(across / Mathf.Max(0.25f, factorAncho), 2f));
            return PasoSuave(1.06f, 0.52f, d);
        }

        static Texture2D CrearTexturaGotaOrganica(bool halo)
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float ang = Mathf.Atan2(ny, nx);
                    float lob = (halo ? 0.80f : 0.66f)
                              + 0.14f * Mathf.Sin(ang * 3f + 0.5f)
                              + 0.08f * Mathf.Cos(ang * 5f - 1.1f)
                              + (halo ? 0.06f * Mathf.Sin(ang * 2f - 0.3f) : 0f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny) / lob;
                    float a;
                    if (halo)
                    {
                        float ext = PasoSuave(1.04f, 0.72f, r);
                        float centro = PasoSuave(0.46f, 0.78f, r);
                        // Corrimiento irregular por la veta horizontal de la tabla.
                        float veta = 0.76f + 0.24f * Mathf.Sin(ny * 26f + nx * 3f);
                        a = ext * Mathf.Lerp(0.35f, 1.0f, centro) * veta;
                    }
                    else
                    {
                        a = PasoSuave(1.02f, 0.66f, r);
                        float g1 = Mathf.Sqrt(Mathf.Pow((nx - 0.66f) / 0.16f, 2f) + Mathf.Pow((ny - 0.34f) / 0.15f, 2f));
                        float g2 = Mathf.Sqrt(Mathf.Pow((nx + 0.60f) / 0.14f, 2f) + Mathf.Pow((ny + 0.42f) / 0.18f, 2f));
                        float g3 = Mathf.Sqrt(Mathf.Pow((nx - 0.22f) / 0.11f, 2f) + Mathf.Pow((ny + 0.72f) / 0.12f, 2f));
                        a = Mathf.Max(a, PasoSuave(1f, 0.5f, g1));
                        a = Mathf.Max(a, PasoSuave(1f, 0.5f, g2));
                        a = Mathf.Max(a, PasoSuave(1f, 0.5f, g3) * 0.85f);
                    }

                    float lum = Mathf.Lerp(0.84f, 1.0f, PasoSuave(0.3f, 0.85f, r));
                    tex.SetPixel(x, y, new Color(lum, lum, lum, Mathf.Clamp01(a)));
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>Pisada húmeda de suela y tacón en tinta gastada para resolver la vuelta con materia del suelo.</summary>
        static Texture2D CrearTexturaPisadaTinta()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;

                    // Planta delantera (+Y) ligeramente arqueada hacia el interior (+X).
                    float xPlanta = nx - 0.08f * Mathf.Sin((ny - 0.15f) * 2.6f);
                    float dPlanta = Mathf.Sqrt(Mathf.Pow(xPlanta / 0.44f, 2f) + Mathf.Pow((ny - 0.30f) / 0.52f, 2f));
                    float aPlanta = PasoSuave(1.06f, 0.60f, dPlanta);
                    // Recorte natural del puente interior del zapato.
                    float dPuente = Mathf.Sqrt(Mathf.Pow((nx - 0.38f) / 0.34f, 2f) + Mathf.Pow((ny + 0.12f) / 0.24f, 2f));
                    aPlanta *= PasoSuave(0.45f, 1.02f, dPuente);

                    // Tacón (-Y) separado del antepié.
                    float dTacon = Mathf.Sqrt(Mathf.Pow((nx + 0.04f) / 0.34f, 2f) + Mathf.Pow((ny + 0.58f) / 0.25f, 2f));
                    float aTacon = PasoSuave(1.05f, 0.56f, dTacon);

                    // Borde ligeramente aguado (sin rejilla de cuadros).
                    float aguada = 0.86f + 0.14f * Mathf.Sin(nx * 9f + ny * 7f + Mathf.Sin(ny * 4f));
                    float a = Mathf.Clamp01(Mathf.Max(aPlanta, aTacon * 0.90f) * aguada);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Resto de papel impreso de Le Catalogue tirado en el suelo del muelle: corte recto de guillotina en un lado,
        /// borde rasgado irregular en el opuesto, restos de filete negro/carmín y opcionalmente medio nudo cortado.
        /// </summary>
        static Texture2D CrearTexturaRecortePapel(bool conNudoCortado)
        {
            const int w = 192, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;

                    float bordeDer = 0.74f + 0.08f * Mathf.Sin(ny * 9.5f + 0.7f) + 0.045f * Mathf.Cos(ny * 21f - 1.2f)
                                     - (conNudoCortado ? 0.14f * Mathf.Max(0f, ny) : 0.08f * Mathf.Max(0f, -ny));
                    float bordeSup = 0.72f + 0.07f * Mathf.Sin(nx * 8.2f - 0.5f) + 0.04f * Mathf.Sin(nx * 19f + 0.9f);
                    float bordeIzq = -0.82f;
                    float bordeInf = -0.76f;

                    bool dentro = nx >= bordeIzq && nx <= bordeDer && ny >= bordeInf && ny <= bordeSup;
                    if (!dentro)
                    {
                        // Sombra de contacto sutil bajo el borde del papel para separarlo del suelo claro en 320 px grises.
                        float nxS = nx - 0.07f;
                        float nyS = ny + 0.09f;
                        float bordeDerS = 0.74f + 0.08f * Mathf.Sin(nyS * 9.5f + 0.7f) + 0.045f * Mathf.Cos(nyS * 21f - 1.2f)
                                          - (conNudoCortado ? 0.14f * Mathf.Max(0f, nyS) : 0.08f * Mathf.Max(0f, -nyS));
                        float bordeSupS = 0.72f + 0.07f * Mathf.Sin(nxS * 8.2f - 0.5f) + 0.04f * Mathf.Sin(nxS * 19f + 0.9f);
                        bool enSombra = nxS >= bordeIzq && nxS <= bordeDerS && nyS >= bordeInf && nyS <= bordeSupS;
                        tex.SetPixel(x, y, enSombra ? new Color(0.14f, 0.13f, 0.14f, 0.42f) : Color.clear);
                        continue;
                    }

                    float sombraDoblez = 0.95f - 0.10f * PasoSuave(0.28f, 0f, Mathf.Abs(nx + 0.18f - ny * 0.25f));
                    Color c = new(PaletaImpresa.Crema.r * sombraDoblez, PaletaImpresa.Crema.g * sombraDoblez, PaletaImpresa.Crema.b * sombraDoblez, 1f);

                    bool bordeImpreso = (nx < bordeIzq + 0.11f) || (ny < bordeInf + 0.12f);
                    bool lineaFina = (nx >= bordeIzq + 0.17f && nx < bordeIzq + 0.21f) || (ny >= bordeInf + 0.19f && ny < bordeInf + 0.23f);
                    bool bandaCarmin = !conNudoCortado && Mathf.Abs(ny + 0.40f) < 0.09f && nx > bordeIzq + 0.18f;
                    bool marcasCorte = !conNudoCortado && Mathf.Abs(ny - 0.12f) < 0.055f && ((int)((nx + 1f) * 10f) % 2 == 0) && nx > -0.45f;

                    bool nudo = false;
                    bool centroCarmin = false;
                    if (conNudoCortado)
                    {
                        float lx = (nx - 0.30f) / 0.54f;
                        float ly = (ny - 0.08f) / 0.62f;
                        nudo = EstaEnNudoImpresoIdentico(lx, ly, out centroCarmin);
                    }

                    bool cantoRasgado = (bordeDer - nx < 0.055f) || (bordeSup - ny < 0.055f);
                    if (bordeImpreso || lineaFina || marcasCorte) c = PaletaImpresa.Negro;
                    else if (bandaCarmin) c = PaletaImpresa.Carmin;
                    else if (nudo) c = centroCarmin ? PaletaImpresa.Carmin : PaletaImpresa.Negro;
                    else if (cantoRasgado) c = Color.Lerp(c, PaletaImpresa.Negro, 0.34f);

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D CrearTexturaManchaOrganica()
        {
            const int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float curvo = nx - 0.16f * Mathf.Sin(ny * 2.4f);
                    float ancho = Mathf.Lerp(0.62f, 0.24f, (ny + 1f) * 0.5f);
                    float d = Mathf.Sqrt(Mathf.Pow(curvo / Mathf.Max(0.14f, ancho), 2f) + Mathf.Pow(ny / 0.88f, 2f));
                    float ruido = 0.11f * Mathf.Sin(nx * 13f + ny * 9f);
                    float a = PasoSuave(1.06f, 0.58f, d + ruido);
                    float g1 = Mathf.Sqrt(Mathf.Pow((nx + 0.52f) / 0.20f, 2f) + Mathf.Pow((ny - 0.22f) / 0.22f, 2f));
                    a = Mathf.Max(a, PasoSuave(1f, 0.45f, g1) * 0.90f);
                    tex.SetPixel(x, y, new Color(0.10f, 0.09f, 0.11f, Mathf.Clamp01(a * 0.95f)));
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Hoja de prensa impresa de Le Catalogue: tres nudos exactamente idénticos en fila rígida,
        /// borde de plancha recto con marcas de registro en las esquinas, sin variación ni peso.
        /// </summary>
        static Texture2D CrearTexturaHojaPlanchaPrensa()
        {
            const int w = 512, h = 320;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    Color c = PaletaImpresa.Crema;

                    bool marcoExt = x < 16 || x >= w - 16 || y < 16 || y >= h - 16;
                    bool marcoInt = (x >= 28 && x < 35 && y >= 28 && y < h - 28) ||
                                    (x >= w - 35 && x < w - 28 && y >= 28 && y < h - 28) ||
                                    (y >= 28 && y < 35 && x >= 28 && x < w - 28) ||
                                    (y >= h - 35 && y < h - 28 && x >= 28 && x < w - 28);
                    bool guiaRegla = Mathf.Abs(ny + 0.58f) < 0.042f && Mathf.Abs(nx) < 0.86f;

                    float[] centrosX = { -0.56f, 0.0f, 0.56f };
                    bool trazoNudo = false;
                    bool separador = Mathf.Abs(Mathf.Abs(nx) - 0.28f) < 0.014f && Mathf.Abs(ny) < 0.72f;
                    bool selloCarmin = false;

                    for (int k = 0; k < centrosX.Length; k++)
                    {
                        float lx = (nx - centrosX[k]) / 0.23f;
                        float ly = (ny - 0.06f) / 0.48f;
                        if (EstaEnNudoImpresoIdentico(lx, ly, out bool centroCarmin))
                        {
                            trazoNudo = true;
                            if (centroCarmin) selloCarmin = true;
                        }
                    }

                    if (marcoExt) c = PaletaImpresa.Negro;
                    else if (marcoInt || separador) c = PaletaImpresa.Negro;
                    else if (guiaRegla) c = PaletaImpresa.Carmin;
                    else if (trazoNudo) c = selloCarmin ? PaletaImpresa.Carmin : PaletaImpresa.Negro;

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Silueta canónica del nudo impreso de Le Catalogue: dos lazadas simétricas huecas,
        /// vuelta central apretada en vertical con núcleo carmín y dos cabos idénticos rectos de igual largo.
        /// La misma familia de silueta aparece deformada por peso en quien-seca y en el cabo mojado de quien-pesca.
        /// </summary>
        static bool EstaEnNudoImpresoIdentico(float lx, float ly, out bool esCentroCarmin)
        {
            esCentroCarmin = false;
            if (Mathf.Abs(lx) > 1.05f || Mathf.Abs(ly) > 0.92f) return false;

            float dOjalIzq = Mathf.Sqrt(Mathf.Pow((lx + 0.36f) / 0.32f, 2f) + Mathf.Pow((ly - 0.08f) / 0.42f, 2f));
            float dOjalDer = Mathf.Sqrt(Mathf.Pow((lx - 0.36f) / 0.32f, 2f) + Mathf.Pow((ly - 0.08f) / 0.42f, 2f));
            bool ojalIzq = dOjalIzq >= 0.50f && dOjalIzq <= 1.04f;
            bool ojalDer = dOjalDer >= 0.50f && dOjalDer <= 1.04f;

            Vector2 p = new(lx, ly);
            float dCaboIzq = DistSegmento(p, new Vector2(-0.14f, -0.14f), new Vector2(-0.88f, -0.58f), out _);
            float dCaboDer = DistSegmento(p, new Vector2(0.14f, -0.14f), new Vector2(0.88f, -0.58f), out _);
            bool cabos = dCaboIzq <= 0.115f || dCaboDer <= 0.115f;

            float dVuelta = Mathf.Sqrt(Mathf.Pow(lx / 0.19f, 2f) + Mathf.Pow((ly + 0.02f) / 0.30f, 2f));
            bool vueltaCentro = dVuelta <= 1.0f;
            bool ojoCarmin = Mathf.Sqrt(Mathf.Pow(lx / 0.105f, 2f) + Mathf.Pow((ly + 0.02f) / 0.15f, 2f)) <= 1.0f;

            if (ojoCarmin)
            {
                esCentroCarmin = true;
                return true;
            }
            return ojalIzq || ojalDer || cabos || vueltaCentro;
        }

        static Texture2D CrearTexturaEcoPlanchaPrensa()
        {
            const int w = 256, h = 160;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    bool borde = x < 12 || x >= w - 12 || y < 12 || y >= h - 12;
                    bool lineaRepeticion = Mathf.Abs(ny + 0.72f) < 0.07f && ((x / 16) % 2 == 0);
                    bool marcaBordeLateral = (Mathf.Abs(nx) > 0.80f) && Mathf.Abs(ny) < 0.56f && ((y / 14) % 2 == 0);
                    float a = (borde || lineaRepeticion || marcaBordeLateral) ? 0.96f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Cuerda de quien-seca sobre el tablón delantero: el MISMO nudo de dos lazadas y dos cabos de la prensa,
        /// pero apretado y deformado por peso real: lazada izquierda más hundida y ancha (con centro hueco limpio),
        /// lazada derecha tirante y estrecha, cabo izquierdo corto saliendo por debajo sin tapar el hueco de la lazada,
        /// cabo derecho largo subiendo tenso hacia la junta del cajón (nx=+0.34, ny=+1.0) y una hebra corrida suelta (nx=+0.19).
        /// </summary>
        static Texture2D CrearTexturaCuerdaTablon(bool soloActivo)
        {
            const int w = 512, h = 320;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };

            // Cabo izquierdo corto: nace por debajo de la vuelta central y sale despejado bajo la lazada izquierda.
            Vector2[] caboCortoIzq = MuestrearBezier(
                new Vector2(-0.12f, -0.18f),
                new Vector2(-0.22f, -0.52f),
                new Vector2(-0.42f, -0.62f),
                new Vector2(-0.62f, -0.76f), 14);
            Vector2[] flecoCortoA = MuestrearBezier(
                new Vector2(-0.56f, -0.72f),
                new Vector2(-0.62f, -0.76f),
                new Vector2(-0.67f, -0.77f),
                new Vector2(-0.72f, -0.80f), 8);
            Vector2[] flecoCortoB = MuestrearBezier(
                new Vector2(-0.56f, -0.72f),
                new Vector2(-0.59f, -0.79f),
                new Vector2(-0.61f, -0.85f),
                new Vector2(-0.64f, -0.90f), 8);

            // Cabo derecho largo: sale por debajo-derecha de la vuelta central, rodea la lazada derecha y sube tenso al cajón.
            Vector2[] caboLargoCajon = MuestrearBezier(
                new Vector2(0.05f, -0.16f),
                new Vector2(0.32f, -0.44f),
                new Vector2(0.46f, 0.20f),
                new Vector2(0.34f, 1.04f), 22);

            // Hebra corrida fina escapada del nudo que se separa en arco libre hacia la junta del cajón (nx=+0.19).
            Vector2[] hebraCorrida = MuestrearBezier(
                new Vector2(-0.07f, 0.24f),
                new Vector2(-0.02f, 0.58f),
                new Vector2(0.11f, 0.72f),
                new Vector2(0.19f, 1.04f), 18);

            // Vuelta central torcida por el tirón (dos vueltas apretadas ladeadas, no simétricas).
            Vector2[] vueltaCentralA = MuestrearBezier(
                new Vector2(-0.15f, 0.30f),
                new Vector2(-0.09f, 0.08f),
                new Vector2(-0.04f, -0.06f),
                new Vector2(0.02f, -0.22f), 10);
            Vector2[] vueltaCentralB = MuestrearBezier(
                new Vector2(-0.03f, 0.32f),
                new Vector2(0.02f, 0.12f),
                new Vector2(0.06f, -0.04f),
                new Vector2(0.11f, -0.19f), 10);

            float multActivo = soloActivo ? 1.18f : 1.0f;

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    Vector2 p = new(nx, ny);
                    Vector2 pIso = new(nx * 1.45f, ny);

                    // 1. Lazada izquierda: MÁS HUNDIDA, aplastada y pesada hacia abajo-izquierda, con centro hueco bien abierto.
                    float aOjalIzq = BandaOvalo(pIso, new Vector2(-0.56f, 0.06f), 0.37f, 0.44f, 0.24f,
                        0.092f * multActivo, 0.024f, out float angIzq);
                    // Sombra profunda de hundimiento bajo el lado cargado de la lazada izquierda.
                    float aHundidoIzq = BandaOvalo(pIso, new Vector2(-0.62f, -0.02f), 0.42f, 0.47f, 0.24f,
                        0.138f * multActivo, 0.058f, out _) * (0.44f + 0.38f * Mathf.Clamp01(-Mathf.Sin(angIzq + 0.35f)));

                    // 2. Lazada derecha: ESTIRADA y más estrecha bajo tensión hacia el cajón.
                    float aOjalDer = BandaOvalo(pIso, new Vector2(0.28f, 0.22f), 0.30f, 0.27f, 0.52f,
                        0.066f * multActivo, 0.022f, out _);

                    // 3. Vuelta central apretada y ladeada.
                    float aVueltaA = TrazoPolilinea(p, vueltaCentralA, 0.050f * multActivo, 0.046f * multActivo, 0.016f, out _, out _);
                    float aVueltaB = TrazoPolilinea(p, vueltaCentralB, 0.044f * multActivo, 0.042f * multActivo, 0.016f, out _, out _);
                    float aNucleo = PasoSuave(0.15f, 0.05f, Vector2.Distance(pIso, new Vector2(-0.08f, 0.08f)));

                    // 4. Cabo izquierdo corto + punta deshilachada.
                    float aCaboCorto = TrazoPolilinea(p, caboCortoIzq, 0.046f * multActivo, 0.032f * multActivo, 0.014f, out _, out _);
                    float aFlecoA = TrazoPolilinea(p, flecoCortoA, 0.018f * multActivo, 0.009f * multActivo, 0.009f, out _, out _);
                    float aFlecoB = TrazoPolilinea(p, flecoCortoB, 0.017f * multActivo, 0.009f * multActivo, 0.009f, out _, out _);

                    // 5. Cabo derecho largo tenso hasta morder la junta del cajón.
                    float aCaboLargo = TrazoPolilinea(p, caboLargoCajon, 0.046f * multActivo, 0.040f * multActivo, 0.014f, out _, out float dLargo);
                    float aMordida = PasoSuave(0.74f, 0.98f, ny) * PasoSuave(0.15f, 0.02f, Mathf.Abs(nx - 0.34f)) * 0.88f;

                    // 6. Hebra corrida fina y suelta desprendiéndose hacia el cajón.
                    float aHebra = TrazoPolilinea(p, hebraCorrida, 0.017f * multActivo, 0.014f * multActivo, 0.009f, out _, out _);

                    // Sombra longitudinal suave de presión (cero bandas transversales).
                    float brilloLon = 1f - 0.08f * PasoSuave(0.032f, 0.004f, dLargo);

                    float cuerpo = Mathf.Max(
                        Mathf.Max(aOjalIzq, aOjalDer * 0.92f),
                        Mathf.Max(Mathf.Max(aVueltaA, aVueltaB), aNucleo * 0.92f));
                    cuerpo = Mathf.Max(cuerpo, Mathf.Max(aCaboCorto, Mathf.Max(aFlecoA, aFlecoB)));
                    cuerpo = Mathf.Max(cuerpo, Mathf.Max(aCaboLargo, Mathf.Max(aHebra * 0.94f, aMordida)));

                    float a = Mathf.Clamp01(Mathf.Max(cuerpo, aHundidoIzq * (soloActivo ? 0.38f : 0.44f)));
                    if (soloActivo)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.56f));
                    }
                    else
                    {
                        float pesoOscuro = Mathf.Clamp01(cuerpo + aHundidoIzq * 0.32f);
                        float lum = Mathf.Lerp(0.32f, 0.06f, pesoOscuro) * brilloLon;
                        tex.SetPixel(x, y, new Color(lum, lum * 0.93f, lum * 0.86f, a));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Continuación tensa de la cuerda y su hebra corrida subiendo por la cara vertical del cajón:
        /// entra exactamente en nx=+0.128 (cuerda) y nx=-0.092 (hebra) desde la junta del tablón y muerde
        /// la arista superior en nx=+0.04 y nx=-0.04 con trazo continuo de cuerda (cero rayado transversal).
        /// </summary>
        static Texture2D CrearTexturaCuerdaVertical(bool soloActivo)
        {
            const int w = 384, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };

            Vector2[] cuerdaSube = MuestrearBezier(
                new Vector2(0.128f, -1.04f),
                new Vector2(0.112f, -0.30f),
                new Vector2(0.068f, 0.36f),
                new Vector2(0.040f, 1.04f), 18);

            Vector2[] hebraSube = MuestrearBezier(
                new Vector2(-0.092f, -1.04f),
                new Vector2(-0.185f, -0.25f),
                new Vector2(-0.135f, 0.42f),
                new Vector2(-0.040f, 1.04f), 18);

            float mult = soloActivo ? 1.18f : 1.0f;

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    Vector2 p = new(nx, ny);

                    float aCuerda = TrazoPolilinea(p, cuerdaSube, 0.052f * mult, 0.048f * mult, 0.015f, out _, out float dC);
                    float aHebra = TrazoPolilinea(p, hebraSube, 0.019f * mult, 0.016f * mult, 0.009f, out _, out _);

                    float mordInf = PasoSuave(-0.74f, -0.98f, ny) * PasoSuave(0.17f, 0.02f, Mathf.Abs(nx - 0.128f)) * 0.90f;
                    float mordSup = PasoSuave(0.76f, 0.98f, ny) * PasoSuave(0.18f, 0.02f, Mathf.Abs(nx - 0.040f)) * 0.94f;
                    float sombraPresion = PasoSuave(0.13f, 0.045f, dC) * 0.24f;

                    float a = Mathf.Clamp01(Mathf.Max(
                        Mathf.Max(aCuerda, aHebra * 0.92f),
                        Mathf.Max(Mathf.Max(mordInf, mordSup), sombraPresion)));

                    if (soloActivo)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.56f));
                    }
                    else
                    {
                        float lum = Mathf.Lerp(0.28f, 0.06f, a);
                        tex.SetPixel(x, y, new Color(lum, lum * 0.93f, lum * 0.86f, a));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Continuación de la cuerda sobre la tapa superior del cajón: entra en nx=+0.04, ny=-1.0 y
        /// cruza tensa hasta el borde trasero (nx=+0.12, ny=+1.0) con la hebra corrida descansando al costado.
        /// </summary>
        static Texture2D CrearTexturaCuerdaTapa(bool soloActivo)
        {
            const int w = 384, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };

            Vector2[] cuerdaTapa = MuestrearBezier(
                new Vector2(0.040f, -1.04f),
                new Vector2(0.055f, -0.32f),
                new Vector2(0.095f, 0.38f),
                new Vector2(0.120f, 1.04f), 16);

            Vector2[] hebraTapa = MuestrearBezier(
                new Vector2(-0.040f, -1.04f),
                new Vector2(-0.095f, -0.45f),
                new Vector2(-0.030f, 0.12f),
                new Vector2(0.035f, 0.56f), 14);

            float mult = soloActivo ? 1.18f : 1.0f;

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    Vector2 p = new(nx, ny);

                    float aCuerda = TrazoPolilinea(p, cuerdaTapa, 0.050f * mult, 0.046f * mult, 0.015f, out _, out float dC);
                    float aHebra = TrazoPolilinea(p, hebraTapa, 0.018f * mult, 0.011f * mult, 0.009f, out _, out _);
                    float mordFrente = PasoSuave(-0.76f, -0.98f, ny) * PasoSuave(0.17f, 0.02f, Mathf.Abs(nx - 0.040f)) * 0.92f;
                    float sombra = PasoSuave(0.12f, 0.045f, dC) * 0.22f;

                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(aCuerda, aHebra * 0.90f), Mathf.Max(mordFrente, sombra)));
                    if (soloActivo)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.54f));
                    }
                    else
                    {
                        float lum = Mathf.Lerp(0.28f, 0.065f, a);
                        tex.SetPixel(x, y, new Color(lum, lum * 0.93f, lum * 0.86f, a));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Borde mojado de la cesta remendada del 12 (quien-pesca):
        /// - contorno ovalado con trama tejida de mimbre (dos cordones trenzados + espigas oblicuas, no aro liso de barril),
        /// - tramo frontal-izquierdo roto con puntas abiertas y puntadas oscuras de zurcido del remiendo,
        /// - cabo del nudo mojado (misma familia de nudo que la prensa, pesado y caído con dos puntas desiguales),
        /// - gotas apretadas donde se detuvo al apoyarla y algunas escamas nacaradas junto al borde húmedo.
        /// </summary>
        static Texture2D CrearTexturaBordeMojadoCesta(bool soloActivo)
        {
            const int s = 512;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };

            // Puntadas oscuras de hilo de tinta cruzando EXACTAMENTE el tramo roto del borde ovalado
            // (de (-0.54, -0.08) a (-0.22, -0.28)).
            Vector2[] remiendoP1 = { new(-0.56f, -0.05f), new(-0.43f, -0.23f) };
            Vector2[] remiendoP2 = { new(-0.51f, -0.24f), new(-0.37f, -0.10f) };
            Vector2[] remiendoP3 = { new(-0.41f, -0.32f), new(-0.27f, -0.16f) };
            Vector2[] remiendoP4 = { new(-0.34f, -0.17f), new(-0.20f, -0.34f) };
            // Puntas rotas del mimbre ligeramente torcidas hacia fuera (eco del asa/borde torcido de la cesta del 12).
            Vector2[] mimbreRotoA = MuestrearBezier(new(-0.54f, 0.02f), new(-0.58f, -0.09f), new(-0.64f, -0.15f), new(-0.71f, -0.18f), 8);
            Vector2[] mimbreRotoB = MuestrearBezier(new(-0.18f, -0.28f), new(-0.24f, -0.33f), new(-0.30f, -0.39f), new(-0.35f, -0.46f), 8);

            // Cabo del nudo mojado atado al remiendo y colgando sobre el tablón delantero-izquierdo (eco directo del nudo de prensa).
            Vector2[] caboCortoMojado = MuestrearBezier(new(-0.54f, -0.38f), new(-0.65f, -0.37f), new(-0.74f, -0.40f), new(-0.81f, -0.46f), 10);
            Vector2[] caboLargoMojado = MuestrearBezier(new(-0.48f, -0.43f), new(-0.57f, -0.58f), new(-0.66f, -0.69f), new(-0.57f, -0.86f), 14);
            Vector2[] vueltaNudoMojado = { new(-0.54f, -0.32f), new(-0.48f, -0.46f) };

            // Escamas sutiles cerca de la zona más húmeda (posición, ángulo, radio).
            (Vector2 pos, float ang, float rad)[] escamas =
            {
                (new Vector2(-0.12f, -0.06f), 0.5f, 0.044f),
                (new Vector2(0.08f, -0.14f), -0.9f, 0.040f),
                (new Vector2(0.32f, -0.04f), 1.4f, 0.042f),
                (new Vector2(0.58f, -0.16f), 0.2f, 0.038f),
                (new Vector2(-0.34f, -0.62f), -0.4f, 0.036f),
            };

            // Gotas juntas en el costado derecho donde la cesta se detuvo antes de llevársela hacia +X/+Z.
            (Vector2 pos, Vector2 dir, float largo, float ancho)[] gotasParada =
            {
                (new Vector2(0.60f, 0.08f), new Vector2(0.9f, 0.3f), 0.086f, 0.058f),
                (new Vector2(0.70f, -0.04f), new Vector2(0.8f, 0.2f), 0.074f, 0.050f),
                (new Vector2(0.77f, 0.15f), new Vector2(0.9f, 0.35f), 0.082f, 0.054f),
                (new Vector2(0.85f, 0.03f), new Vector2(0.95f, 0.25f), 0.064f, 0.044f),
                (new Vector2(0.66f, 0.25f), new Vector2(0.85f, 0.4f), 0.068f, 0.048f),
                (new Vector2(0.89f, 0.23f), new Vector2(0.9f, 0.35f), 0.056f, 0.038f),
                (new Vector2(0.54f, -0.24f), new Vector2(0.6f, -0.5f), 0.072f, 0.048f),
                (new Vector2(0.76f, -0.20f), new Vector2(0.8f, -0.2f), 0.058f, 0.040f),
                // Gota desprendida de la punta del cabo largo mojado.
                (new Vector2(-0.55f, -0.92f), new Vector2(0.15f, -1f), 0.050f, 0.040f),
            };

            const float rotOvalo = -0.22f;
            float cosR = Mathf.Cos(-rotOvalo);
            float sinR = Mathf.Sin(-rotOvalo);
            float multAct = soloActivo ? 1.16f : 1.0f;

            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    Vector2 p = new(nx, ny);

                    // Coordenadas locales del borde ovalado de la cesta (ratio 1.18 : 0.90, nunca barril circular).
                    Vector2 rel = p - new Vector2(-0.02f, 0.14f);
                    Vector2 loc = new(rel.x * cosR - rel.y * sinR, rel.x * sinR + rel.y * cosR);
                    const float rx = 0.56f, ry = 0.44f;
                    float qx = loc.x / rx;
                    float qy = loc.y / ry;
                    float rNorm = Mathf.Sqrt(qx * qx + qy * qy);
                    float ang = Mathf.Atan2(qy, qx); // [-pi, pi]
                    float distRadial = (rNorm - 1f) * 0.50f;

                    // Tramo roto del remiendo en el arco delantero-izquierdo: ang en [-2.44, -1.76].
                    float rotura = PasoSuave(-2.52f, -2.36f, ang) * PasoSuave(-1.68f, -1.84f, ang);
                    float intacto = 1f - rotura;

                    // Trama de mimbre: dos cordones ondulados trenzados + 24 espigas oblicuas de palma tejida
                    // con claros pequeños entre fibras para que se lea tejido de cesta y jamás aro sólido de barril.
                    float pesoLado = 0.5f + 0.5f * Mathf.Cos(ang - 2.35f);
                    float ampTrenza = 0.028f;
                    float dCordonA = Mathf.Abs(distRadial - ampTrenza * Mathf.Sin(ang * 12f));
                    float dCordonB = Mathf.Abs(distRadial + ampTrenza * Mathf.Sin(ang * 12f));
                    float groCordon = Mathf.Lerp(0.017f, 0.027f, pesoLado) * multAct;

                    float aCordonA = PasoSuave(groCordon + 0.011f, groCordon * 0.35f, dCordonA);
                    float aCordonB = PasoSuave(groCordon + 0.011f, groCordon * 0.35f, dCordonB);

                    float faseEspiga = Mathf.Sin(ang * 24f + distRadial * 46f);
                    float envBorde = PasoSuave(0.078f * multAct, 0.044f * multAct, Mathf.Abs(distRadial));
                    float aEspigas = envBorde * PasoSuave(0.24f, 0.78f, faseEspiga) * 0.94f;

                    // Humedad capilar discreta bajo el tejido sin rellenar los huecos del mimbre.
                    float aHumedadBase = PasoSuave(0.095f * multAct, 0.032f * multAct, Mathf.Abs(distRadial))
                                       * Mathf.Lerp(0.22f, 0.36f, pesoLado);

                    float aMimbre = Mathf.Clamp01(Mathf.Max(Mathf.Max(aCordonA, aCordonB), Mathf.Max(aEspigas, aHumedadBase))) * intacto;

                    // Segundo roce húmedo de mimbre al desplazar la cesta hacia la derecha (+X, +Y).
                    Vector2 rel2 = p - new Vector2(0.14f, 0.21f);
                    Vector2 loc2 = new(rel2.x * cosR - rel2.y * sinR, rel2.x * sinR + rel2.y * cosR);
                    float r2 = Mathf.Sqrt(Mathf.Pow(loc2.x / 0.54f, 2f) + Mathf.Pow(loc2.y / 0.42f, 2f));
                    float ang2 = Mathf.Atan2(loc2.y / 0.42f, loc2.x / 0.54f);
                    float aRoce = PasoSuave(0.036f, 0.010f, Mathf.Abs(r2 - 1f) * 0.50f)
                                * (0.45f + 0.55f * PasoSuave(-0.2f, 0.6f, Mathf.Sin(ang2 * 22f)))
                                * PasoSuave(-0.10f, 0.55f, loc2.x + loc2.y * 0.5f) * 0.64f;

                    // Tramo roto + puntadas oscuras de remiendo + puntas abiertas de mimbre.
                    float aRem = 0f;
                    aRem = Mathf.Max(aRem, TrazoPolilinea(p, remiendoP1, 0.018f * multAct, 0.016f * multAct, 0.008f, out _, out _));
                    aRem = Mathf.Max(aRem, TrazoPolilinea(p, remiendoP2, 0.018f * multAct, 0.016f * multAct, 0.008f, out _, out _));
                    aRem = Mathf.Max(aRem, TrazoPolilinea(p, remiendoP3, 0.018f * multAct, 0.016f * multAct, 0.008f, out _, out _));
                    aRem = Mathf.Max(aRem, TrazoPolilinea(p, remiendoP4, 0.017f * multAct, 0.015f * multAct, 0.008f, out _, out _));
                    aRem = Mathf.Max(aRem, TrazoPolilinea(p, mimbreRotoA, 0.020f * multAct, 0.011f * multAct, 0.008f, out _, out _) * 0.92f);
                    aRem = Mathf.Max(aRem, TrazoPolilinea(p, mimbreRotoB, 0.020f * multAct, 0.011f * multAct, 0.008f, out _, out _) * 0.92f);

                    // Cabo del nudo mojado (misma familia de dos lazadas y dos cabos desiguales, húmedo y caído).
                    float aLazoMojA = BandaOvalo(p, new Vector2(-0.59f, -0.31f), 0.088f, 0.066f, -0.42f, 0.020f * multAct, 0.008f, out _);
                    float aLazoMojB = BandaOvalo(p, new Vector2(-0.43f, -0.42f), 0.078f, 0.058f, -0.52f, 0.019f * multAct, 0.008f, out _);
                    float aVueltaMoj = TrazoPolilinea(p, vueltaNudoMojado, 0.028f * multAct, 0.026f * multAct, 0.009f, out _, out _);
                    float aCaboC = TrazoPolilinea(p, caboCortoMojado, 0.020f * multAct, 0.013f * multAct, 0.008f, out _, out _);
                    float aCaboL = TrazoPolilinea(p, caboLargoMojado, 0.022f * multAct, 0.014f * multAct, 0.008f, out _, out _);
                    float aNudoMoj = Mathf.Max(Mathf.Max(aLazoMojA, aLazoMojB), Mathf.Max(aVueltaMoj, Mathf.Max(aCaboC, aCaboL)));

                    // Escurrimientos cortos y naturales hacia abajo por la inclinación de las tablas (con gota al final).
                    float aReg = 0f;
                    (float x0, float yFin)[] regueros = { (-0.08f, -0.58f), (0.26f, -0.66f) };
                    for (int k = 0; k < regueros.Length; k++)
                    {
                        float yIni = -0.32f;
                        float yFin = regueros[k].yFin;
                        if (ny <= yIni && ny >= yFin - 0.06f)
                        {
                            float cx = regueros[k].x0 + 0.015f * Mathf.Sin(ny * 12f + k * 2.1f);
                            float uReg = Mathf.InverseLerp(yIni, yFin, ny);
                            float wReg = Mathf.Lerp(0.022f, 0.008f, uReg) * multAct;
                            float trazo = PasoSuave(wReg + 0.008f, wReg * 0.25f, Mathf.Abs(nx - cx))
                                        * PasoSuave(yFin - 0.02f, yFin + 0.05f, ny) * 0.62f;
                            float gotitaFin = GotaElongada(p, new Vector2(cx, yFin - 0.02f), Vector2.down, 0.042f * multAct, 0.028f * multAct) * 0.80f;
                            aReg = Mathf.Max(aReg, Mathf.Max(trazo, gotitaFin));
                        }
                    }

                    // Gotas juntas en el borde donde se detuvo la cesta.
                    float aGotas = 0f;
                    for (int k = 0; k < gotasParada.Length; k++)
                    {
                        var g = gotasParada[k];
                        aGotas = Mathf.Max(aGotas, GotaElongada(p, g.pos, g.dir, g.largo * multAct, g.ancho * multAct) * 0.94f);
                    }

                    // Charquito interior húmedo muy ligero.
                    float aCharco = PasoSuave(0.92f, 0.38f, rNorm) * pesoLado * 0.14f;

                    // Escamas (solo en la textura base; en el efecto activo no se tapan).
                    float aEscamaBorde = 0f;
                    float aEscamaBrillo = 0f;
                    if (!soloActivo)
                    {
                        for (int k = 0; k < escamas.Length; k++)
                        {
                            var es = escamas[k];
                            Vector2 de = p - es.pos;
                            float ce = Mathf.Cos(-es.ang);
                            float se = Mathf.Sin(-es.ang);
                            Vector2 le = new(de.x * ce - de.y * se, de.x * se + de.y * ce);
                            float re = Mathf.Sqrt(Mathf.Pow(le.x / (es.rad * 1.18f), 2f) + Mathf.Pow(le.y / (es.rad * 0.84f), 2f));
                            if (re < 1.35f)
                            {
                                float interior = PasoSuave(0.92f, 0.45f, re);
                                float contorno = PasoSuave(1.24f, 0.86f, re) * PasoSuave(0.45f, 0.78f, re)
                                               * PasoSuave(-0.40f, 0.45f, le.x / es.rad);
                                aEscamaBrillo = Mathf.Max(aEscamaBrillo, interior);
                                aEscamaBorde = Mathf.Max(aEscamaBorde, contorno);
                            }
                        }
                    }

                    float aBase = Mathf.Clamp01(Mathf.Max(
                        Mathf.Max(aMimbre, aRoce),
                        Mathf.Max(Mathf.Max(aRem, aNudoMoj), Mathf.Max(aGotas, Mathf.Max(aReg, aCharco)))));

                    if (soloActivo)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, aBase * 0.52f));
                    }
                    else if (aEscamaBrillo > 0.22f || aEscamaBorde > 0.22f)
                    {
                        float lumEsc = Mathf.Lerp(0.08f, 0.96f, aEscamaBrillo * (1f - aEscamaBorde * 0.86f));
                        float aEsc = Mathf.Clamp01(Mathf.Max(aBase, Mathf.Max(aEscamaBrillo, aEscamaBorde)));
                        tex.SetPixel(x, y, new Color(lumEsc * 0.95f, lumEsc * 0.98f, lumEsc, aEsc));
                    }
                    else
                    {
                        float esHiloTinta = Mathf.Max(aRem, aNudoMoj);
                        float lum = Mathf.Lerp(0.24f, 0.06f, Mathf.Max(aBase, esHiloTinta));
                        Color colBase = new(lum * 0.82f, lum * 0.96f, lum * 1.18f, aBase);
                        Color colHilo = new(lum * 0.95f, lum * 0.95f, lum * 1.00f, aBase);
                        tex.SetPixel(x, y, Color.Lerp(colBase, colHilo, esHiloTinta));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Rastro de gotas de la cesta alejándose por el suelo del muelle en la dirección en que se la llevaron (+Y):
        /// muy juntas al levantarla (ny ~ -0.80), segundo grupo apretado donde se detuvo (ny ~ -0.05) y gotas más
        /// espaciadas, pequeñas y alargadas al alejarse hacia el almacén (ny hasta +0.92), con dos escamas al inicio.
        /// </summary>
        static Texture2D CrearTexturaGotasCestaCamino(bool soloActivo)
        {
            const int w = 256, h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };

            (Vector2 pos, Vector2 dir, float largo, float ancho)[] gotas =
            {
                // Racimo inicial pegado al borde de las tablas (al levantar la cesta mojada).
                (new Vector2(-0.18f, -0.84f), new Vector2(0.15f, 1f), 0.105f, 0.135f),
                (new Vector2( 0.08f, -0.80f), new Vector2(0.10f, 1f), 0.095f, 0.120f),
                (new Vector2(-0.34f, -0.74f), new Vector2(0.20f, 1f), 0.072f, 0.092f),
                (new Vector2( 0.24f, -0.71f), new Vector2(0.08f, 1f), 0.080f, 0.098f),
                (new Vector2(-0.06f, -0.66f), new Vector2(0.12f, 1f), 0.085f, 0.106f),
                (new Vector2( 0.14f, -0.58f), new Vector2(0.05f, 1f), 0.062f, 0.078f),
                (new Vector2(-0.16f, -0.54f), new Vector2(0.10f, 1f), 0.058f, 0.072f),

                // Primer paso hacia el almacén.
                (new Vector2(-0.04f, -0.38f), new Vector2(0.06f, 1f), 0.066f, 0.074f),
                (new Vector2( 0.09f, -0.24f), new Vector2(0.04f, 1f), 0.060f, 0.068f),

                // Parada breve a medio paso: gotas notablemente más juntas donde se detuvo a reacomodar la cesta.
                (new Vector2(-0.08f, -0.07f), new Vector2(0.05f, 1f), 0.088f, 0.112f),
                (new Vector2( 0.12f, -0.04f), new Vector2(0.02f, 1f), 0.078f, 0.098f),
                (new Vector2(-0.22f,  0.02f), new Vector2(0.10f, 1f), 0.062f, 0.078f),
                (new Vector2( 0.02f,  0.05f), new Vector2(0.03f, 1f), 0.074f, 0.094f),
                (new Vector2( 0.22f,  0.08f), new Vector2(-0.04f, 1f), 0.056f, 0.070f),
                (new Vector2(-0.06f,  0.13f), new Vector2(0.06f, 1f), 0.054f, 0.066f),

                // Alejándose con paso sostenido: cada vez más separadas, pequeñas y alargadas en dirección +Y.
                (new Vector2( 0.05f,  0.32f), new Vector2(0.05f, 1f), 0.068f, 0.066f),
                (new Vector2(-0.06f,  0.51f), new Vector2(0.08f, 1f), 0.062f, 0.058f),
                (new Vector2( 0.08f,  0.71f), new Vector2(0.04f, 1f), 0.055f, 0.050f),
                (new Vector2( 0.00f,  0.89f), new Vector2(0.06f, 1f), 0.046f, 0.042f),
            };

            (Vector2 pos, float ang, float rad)[] escamasInicio =
            {
                (new Vector2(-0.12f, -0.73f), 0.4f, 0.056f),
                (new Vector2( 0.16f, -0.02f), -0.6f, 0.048f),
            };

            float mult = soloActivo ? 1.18f : 1.0f;

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    Vector2 p = new(nx, ny);

                    float a = 0f;
                    for (int k = 0; k < gotas.Length; k++)
                    {
                        var g = gotas[k];
                        Vector2 pCorr = new(p.x * 0.68f, p.y);
                        Vector2 cCorr = new(g.pos.x * 0.68f, g.pos.y);
                        a = Mathf.Max(a, GotaElongada(pCorr, cCorr, g.dir, g.largo * mult, g.ancho * 0.68f * mult));
                    }

                    float aEscBrillo = 0f;
                    float aEscBorde = 0f;
                    if (!soloActivo)
                    {
                        for (int k = 0; k < escamasInicio.Length; k++)
                        {
                            var es = escamasInicio[k];
                            Vector2 de = new((p.x - es.pos.x) * 0.68f, p.y - es.pos.y);
                            float ce = Mathf.Cos(-es.ang);
                            float se = Mathf.Sin(-es.ang);
                            Vector2 le = new(de.x * ce - de.y * se, de.x * se + de.y * ce);
                            float re = Mathf.Sqrt(Mathf.Pow(le.x / (es.rad * 1.15f), 2f) + Mathf.Pow(le.y / (es.rad * 0.80f), 2f));
                            if (re < 1.30f)
                            {
                                aEscBrillo = Mathf.Max(aEscBrillo, PasoSuave(0.92f, 0.45f, re));
                                aEscBorde = Mathf.Max(aEscBorde, PasoSuave(1.24f, 0.86f, re) * PasoSuave(0.45f, 0.78f, re));
                            }
                        }
                    }

                    a = Mathf.Clamp01(a * 0.94f);
                    if (soloActivo)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.56f));
                    }
                    else if (aEscBrillo > 0.22f || aEscBorde > 0.22f)
                    {
                        float lumEsc = Mathf.Lerp(0.08f, 0.96f, aEscBrillo * (1f - aEscBorde * 0.86f));
                        tex.SetPixel(x, y, new Color(lumEsc * 0.95f, lumEsc * 0.98f, lumEsc, Mathf.Clamp01(Mathf.Max(a, Mathf.Max(aEscBrillo, aEscBorde)))));
                    }
                    else
                    {
                        float lum = Mathf.Lerp(0.24f, 0.07f, a);
                        tex.SetPixel(x, y, new Color(lum * 0.82f, lum * 0.96f, lum * 1.18f, a));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Marca neutra de carga (sin decisión de secado): arrastre irregular ancho, oscuro y direccional
        /// con presión desigual y surcos de roce orgánicos (claro a 320 px en grises, sin cuerda ni aro de cesta).
        /// </summary>
        static Texture2D CrearTexturaArrastreNeutral(bool soloActivo)
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    // Arrastre ancho e irregular que nace apoyado atrás (+Y) y se estira en abanico desigual hacia delante (-Y).
                    float centroX = -0.14f * ny + 0.15f * Mathf.Sin(ny * 2.2f + 0.5f);
                    float semiancho = Mathf.Lerp(0.32f, 0.66f, Mathf.SmoothStep(-0.90f, 0.55f, ny)) * (soloActivo ? 1.15f : 1.0f);
                    float d = Mathf.Abs(nx - centroX) / Mathf.Max(0.14f, semiancho);
                    float envY = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.96f, -0.58f, ny)) *
                                 Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.94f, 0.52f, ny));
                    float veta = 0.72f + 0.28f * Mathf.Sin(nx * 20f + Mathf.Sin(ny * 6f) * 2.0f);
                    float borde = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.06f, 0.52f, d + 0.13f * Mathf.Sin(ny * 10f)));

                    // Tres estrías oscuras de arrastre direccional y un apoyo más cargado en la parte trasera.
                    float estr1 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.14f, 0.04f, Mathf.Abs(nx - (centroX - 0.28f))))
                                  * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.92f, -0.10f, ny))
                                  * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 0.25f, ny));
                    float estr2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.13f, 0.03f, Mathf.Abs(nx - (centroX + 0.36f))))
                                  * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.84f, 0.05f, ny))
                                  * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 0.30f, ny));
                    float apoyo = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.18f,
                        Mathf.Sqrt(Mathf.Pow((nx - 0.10f) / 0.56f, 2f) + Mathf.Pow((ny - 0.38f) / 0.34f, 2f))));

                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(borde * envY * veta, apoyo * 0.96f), Mathf.Max(estr1 * 0.92f, estr2 * 0.88f)));
                    if (soloActivo)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                    else
                    {
                        float lum = Mathf.Lerp(0.22f, 0.06f, a);
                        tex.SetPixel(x, y, new Color(lum, lum * 0.95f, lum * 0.90f, a * 0.96f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
