using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PortSemblant.Mundo2
{
    /// <summary>
    /// Gesto pequeño y reversible propio de los Almacenes: al mojar el hilo en una mancha (teclado,
    /// ratón o mando), un componente encima de <see cref="HiloDeTinta"/> tiñe visualmente el hilo de
    /// ese color y durante unos segundos hace visibles por igual TODAS las manchas cercanas de la misma
    /// tinta, verdaderas y falsas, para que quien juega decida qué tramo seguir.
    /// No modifica <c>HiloDeTinta.cs</c>, no sustituye Rastrear, no resuelve signos y no se guarda.
    /// </summary>
    [DefaultExecutionOrder(16)]
    public sealed class GestoTinteHiloAlmacenes : MonoBehaviour
    {
        [Header("Alcance y tiempos")]
        [SerializeField] float radioMojar = 2.85f;
        [SerializeField] float radioRespuesta = 22f;
        [SerializeField] float duracionTinte = 6.5f;
        [SerializeField] float duracionInmersion = 0.28f;

        [Header("Sonidos")]
        [SerializeField] AudioClip clipMojar;
        [SerializeField] AudioClip clipEcoManchas;

        readonly List<ManchaDeTintaAlmacenes> manchasRespondiendo = new();
        readonly List<ManchaDeTintaAlmacenes> manchasPrevias = new();
        Vector3[] puntosBuffer = new Vector3[32];

        InputAction accionMojarRaton;
        InputAction accionEncuadrarAlterno;
        InputAction accionLimpiar;

        GestorDeMundo gestorCache;
        CamaraCompuesta camaraCache;
        FiguraEterea figuraCache;
        HiloDeTinta hiloCache;
        LineRenderer lineaBaseCache;
        MenuDePartida menuCache;
        AudioSource fuente;

        // Velo propio sobre el hilo de tinta (nunca modifica HiloDeTinta.cs ni shaders comunes).
        LineRenderer veloTinte;
        Material matVelo;
        Transform gotaPunta;
        MeshRenderer rendererGota;
        Material matGota;

        TipoTintaAlmacenes tintaActiva = TipoTintaAlmacenes.Ninguna;
        Color colorActivo = Color.clear;
        float tiempoRestante;
        float tiempoInmersion;
        Vector3 puntoInmersionMundo;
        Vector3 origenRespuestaMundo;
        bool anclandoHiloPorInmersion;
        bool atrayendoHiloCercania;
        ManchaDeTintaAlmacenes ultimaManchaCercana;
        int vecesMojado;

        public TipoTintaAlmacenes TintaActiva => tintaActiva;
        public bool EstaTenido => tintaActiva != TipoTintaAlmacenes.Ninguna && tiempoRestante > 0.01f;
        public float TiempoRestante => tiempoRestante;
        public float DuracionTinte => duracionTinte;
        public Color ColorActivo => colorActivo;
        public int VecesMojado => vecesMojado;
        public ManchaDeTintaAlmacenes ManchaCercana => ultimaManchaCercana;
        public IReadOnlyList<ManchaDeTintaAlmacenes> ManchasRespondiendo => manchasRespondiendo;
        public bool VeloTinteVisible => veloTinte && veloTinte.enabled && veloTinte.positionCount >= 2;
        public bool TodosLosClipsSonValidos => clipMojar && clipMojar.length > 0.01f && clipEcoManchas && clipEcoManchas.length > 0.01f;

        public void PrepararSonidos(AudioClip mojar, AudioClip eco)
        {
            clipMojar = mojar;
            clipEcoManchas = eco;
        }

        void Awake()
        {
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAcciones;
            ReconstruirAcciones();
            HabilitarAcciones(true);
            if (clipMojar) MemoriaSonido.Retener(clipMojar);
            if (clipEcoManchas) MemoriaSonido.Retener(clipEcoManchas);
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            HabilitarAcciones(false);
            LimpiarTinte();
            SoltarHiloSiPropio();
            if (clipMojar) MemoriaSonido.Liberar(clipMojar);
            if (clipEcoManchas) MemoriaSonido.Liberar(clipEcoManchas);
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            DesecharAcciones();
            if (matVelo) Destroy(matVelo);
            if (matGota) Destroy(matGota);
            if (veloTinte) Destroy(veloTinte.gameObject);
            if (gotaPunta) Destroy(gotaPunta.gameObject);
        }

        void ReconstruirAcciones()
        {
            bool activo = isActiveAndEnabled;
            DesecharAcciones();

            OpcionesDelJuego.AsegurarInicializado();
            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string encTec = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado);
            string encMan = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Mando);
            string canTec = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Teclado);
            string canMan = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Mando);
            string solTec = mapa.ObtenerRuta(AccionControl.SoltarDibujo, DispositivoControl.Teclado);
            string solMan = mapa.ObtenerRuta(AccionControl.SoltarDibujo, DispositivoControl.Mando);
            string salMan = mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Mando);

            // La tecla de trazar es también la de saltar fuera de un cuadro: mojar usa la de actuar, que es reasignable.
            accionMojarRaton = new InputAction("MojarHiloRaton", InputActionType.Button, "<Mouse>/leftButton");

            accionEncuadrarAlterno = new InputAction("MojarHiloEncuadrarLibre", InputActionType.Button);
            accionEncuadrarAlterno.AddBinding(string.IsNullOrEmpty(encTec) ? "<Keyboard>/e" : encTec);
            accionEncuadrarAlterno.AddBinding(string.IsNullOrEmpty(encMan) ? "<Gamepad>/buttonSouth" : encMan);

            accionLimpiar = new InputAction("LimpiarTinteHilo", InputActionType.Button);
            var rutasLimpiar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AgregarBindingUnico(accionLimpiar, rutasLimpiar, string.IsNullOrEmpty(canTec) ? "<Keyboard>/backspace" : canTec);
            AgregarBindingUnico(accionLimpiar, rutasLimpiar, string.IsNullOrEmpty(solTec) ? "<Keyboard>/q" : solTec);
            AgregarBindingUnico(accionLimpiar, rutasLimpiar, canMan);
            AgregarBindingUnico(accionLimpiar, rutasLimpiar, solMan);
            AgregarBindingUnico(accionLimpiar, rutasLimpiar, salMan);

            if (activo) HabilitarAcciones(true);
        }

        static void AgregarBindingUnico(InputAction accion, HashSet<string> existentes, string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta) || !existentes.Add(ruta)) return;
            accion.AddBinding(ruta);
        }

        void HabilitarAcciones(bool on)
        {
            if (on)
            {
                accionMojarRaton?.Enable();
                accionEncuadrarAlterno?.Enable();
                accionLimpiar?.Enable();
            }
            else
            {
                accionMojarRaton?.Disable();
                accionEncuadrarAlterno?.Disable();
                accionLimpiar?.Disable();
            }
        }

        void DesecharAcciones()
        {
            accionMojarRaton?.Disable(); accionMojarRaton?.Dispose(); accionMojarRaton = null;
            accionEncuadrarAlterno?.Disable(); accionEncuadrarAlterno?.Dispose(); accionEncuadrarAlterno = null;
            accionLimpiar?.Disable(); accionLimpiar?.Dispose(); accionLimpiar = null;
        }

        void Update()
        {
            if (!Application.isPlaying) return;

            GestorDeMundo gestor = ObtenerGestor();
            MenuDePartida menu = ObtenerMenu();
            CamaraCompuesta cam = ObtenerCamara();
            MovimientoFigura mov = ObtenerMovimiento();
            bool bloqueado = (gestor && !gestor.PuedeUsarGestoEnPaseoLibre(exigirSinSignoCercano: false))
                             || (menu && (menu.Abierto || menu.EnSecuenciaFinal || menu.CerroEnEsteFotograma))
                             || (cam && (cam.EstaEncuadrando || cam.EnPlanoBreve || cam.SaltoPlanoBreveEnEsteFotograma || cam.BloquearInteraccionExterna))
                             || (mov && (mov.Bloqueado || mov.EstaEnElAire || mov.EstaEnMancha || mov.SuprimirMovimientoPorRescate));

            if (bloqueado)
            {
                if (cam && cam.EstaEncuadrando && EstaTenido)
                    LimpiarTinte();
                SoltarHiloSiPropio();
                ultimaManchaCercana = null;
                return;
            }

            ultimaManchaCercana = BuscarManchaMojableCercana();

            bool pulsoRaton = accionMojarRaton != null && accionMojarRaton.WasPressedThisFrame()
                              && PuedeUsarRatonAqui(cam);
            bool pulsoEncLibre = accionEncuadrarAlterno != null && accionEncuadrarAlterno.WasPressedThisFrame()
                                 && (!cam || cam.SignoCercano == null);
            bool pulsoLimpiar = accionLimpiar != null && accionLimpiar.WasPressedThisFrame();

            if (ultimaManchaCercana && (pulsoRaton || pulsoEncLibre))
            {
                MojarEnMancha(ultimaManchaCercana, reproducirSonido: true);
            }
            else if (EstaTenido && pulsoLimpiar)
            {
                LimpiarTinte();
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (tiempoInmersion > 0f)
            {
                tiempoInmersion = Mathf.Max(0f, tiempoInmersion - dt);
                if (tiempoInmersion <= 0f)
                    SoltarAnclaInmersion();
            }

            if (EstaTenido)
            {
                tiempoRestante = Mathf.Max(0f, tiempoRestante - dt);
                if (tiempoRestante <= 0.001f)
                    LimpiarTinte();
                else
                    ActualizarRespuestaDeManchas();
            }
            else
            {
                ActualizarAtraccionCercania();
            }
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            ActualizarVeloSobreHilo();
        }

        /// <summary>Moja el hilo en la mancha indicada y despierta por igual todas las manchas cercanas de esa tinta.</summary>
        public bool MojarEnMancha(ManchaDeTintaAlmacenes mancha, bool reproducirSonido = true)
        {
            if (!mancha || mancha.TipoTinta == TipoTintaAlmacenes.Ninguna) return false;

            tintaActiva = mancha.TipoTinta;
            colorActivo = mancha.ColorTinta;
            tiempoRestante = duracionTinte;
            puntoInmersionMundo = mancha.PuntoMojarMundo;
            FiguraEterea fig = ObtenerFigura();
            origenRespuestaMundo = fig ? fig.transform.position : puntoInmersionMundo;
            vecesMojado++;

            if (!OpcionesDelJuego.ReducirMovimiento)
            {
                tiempoInmersion = duracionInmersion;
                HiloDeTinta hilo = ObtenerHilo();
                if (hilo)
                {
                    hilo.AnclaExterna = puntoInmersionMundo;
                    anclandoHiloPorInmersion = true;
                }
            }
            else
            {
                tiempoInmersion = 0f;
                SoltarAnclaInmersion();
            }

            ActualizarRespuestaDeManchas();
            ActualizarVeloSobreHilo();

            if (reproducirSonido)
            {
                ReproducirClip(clipMojar, 0.56f);
                if (manchasRespondiendo.Count > 0)
                    ReproducirClip(clipEcoManchas, 0.42f);
            }
            return true;
        }

        /// <summary>Limpia el tinte del hilo y devuelve todas las manchas a su estado de reposo.</summary>
        public void LimpiarTinte()
        {
            tintaActiva = TipoTintaAlmacenes.Ninguna;
            colorActivo = Color.clear;
            tiempoRestante = 0f;
            tiempoInmersion = 0f;
            SoltarAnclaInmersion();

            for (int i = 0; i < manchasRespondiendo.Count; i++)
                if (manchasRespondiendo[i]) manchasRespondiendo[i].FijarRespuesta(0f, Color.clear, 0f);
            manchasRespondiendo.Clear();

            for (int i = 0; i < manchasPrevias.Count; i++)
                if (manchasPrevias[i]) manchasPrevias[i].FijarRespuesta(0f, Color.clear, 0f);
            manchasPrevias.Clear();

            if (veloTinte) veloTinte.enabled = false;
            if (gotaPunta) gotaPunta.gameObject.SetActive(false);
        }

        /// <summary>Fija el estado del tinte y las respuestas para capturas deterministas sin esperar entrada.</summary>
        public void FijarTinteParaCaptura(ManchaDeTintaAlmacenes mancha, float restante = 4.5f)
        {
            if (!mancha) { LimpiarTinte(); return; }
            MojarEnMancha(mancha, reproducirSonido: false);
            tiempoInmersion = 0f;
            SoltarAnclaInmersion();
            tiempoRestante = Mathf.Clamp(restante, 0.2f, duracionTinte);
            ActualizarRespuestaDeManchas();
            ActualizarVeloSobreHilo();
        }

        void ActualizarRespuestaDeManchas()
        {
            manchasPrevias.Clear();
            manchasPrevias.AddRange(manchasRespondiendo);
            manchasRespondiendo.Clear();

            FiguraEterea fig = ObtenerFigura();
            Vector3 centro = fig ? fig.transform.position : origenRespuestaMundo;
            float factorTiempo = tiempoRestante < 1.2f ? Mathf.Clamp01(tiempoRestante / 1.2f) : 1f;
            float pulso = OpcionesDelJuego.ReducirMovimiento ? 0f : 0.5f + 0.5f * Mathf.Sin(Time.time * 4.2f);
            float intensidadComun = Mathf.SmoothStep(0f, 1f, factorTiempo);

            // Regla de dirección: TODAS las manchas cercanas de la misma tinta (verdaderas y falsas)
            // responden con idéntica intensidad; nunca se favorece ni señala la correcta.
            IReadOnlyList<ManchaDeTintaAlmacenes> todas = ManchaDeTintaAlmacenes.Activas;
            float r2 = radioRespuesta * radioRespuesta;
            for (int i = 0; i < todas.Count; i++)
            {
                ManchaDeTintaAlmacenes m = todas[i];
                if (!m || !m.isActiveAndEnabled) continue;
                if (m.TipoTinta != tintaActiva) continue;

                Vector3 d = m.PuntoMojarMundo - centro;
                d.y = 0f;
                if (d.sqrMagnitude > r2) continue;

                m.FijarRespuesta(intensidadComun, colorActivo, pulso);
                manchasRespondiendo.Add(m);
            }

            for (int i = 0; i < manchasPrevias.Count; i++)
            {
                ManchaDeTintaAlmacenes prev = manchasPrevias[i];
                if (prev && !manchasRespondiendo.Contains(prev))
                    prev.FijarRespuesta(0f, Color.clear, 0f);
            }
        }

        void ActualizarAtraccionCercania()
        {
            HiloDeTinta hilo = ObtenerHilo();
            if (!hilo) return;
            if (ultimaManchaCercana && (!ObtenerCamara() || ObtenerCamara().SignoCercano == null))
            {
                hilo.AtraccionPunta = ultimaManchaCercana.PuntoMojarMundo;
                atrayendoHiloCercania = true;
            }
            else if (atrayendoHiloCercania)
            {
                hilo.AtraccionPunta = null;
                atrayendoHiloCercania = false;
            }
        }

        readonly Gradient gradVelo = new();
        readonly GradientColorKey[] coloresVelo = new GradientColorKey[3];
        readonly GradientAlphaKey[] alfasVelo = new GradientAlphaKey[4];

        void ActualizarVeloSobreHilo()
        {
            if (!EstaTenido)
            {
                if (veloTinte && veloTinte.enabled) veloTinte.enabled = false;
                if (gotaPunta && gotaPunta.gameObject.activeSelf) gotaPunta.gameObject.SetActive(false);
                return;
            }

            HiloDeTinta hilo = ObtenerHilo();
            if (!hilo) return;
            if (!lineaBaseCache) lineaBaseCache = hilo.GetComponent<LineRenderer>();
            if (!lineaBaseCache || lineaBaseCache.positionCount < 2) return;

            AsegurarVeloTinte();
            int n = lineaBaseCache.positionCount;
            if (puntosBuffer.Length < n) puntosBuffer = new Vector3[n];
            lineaBaseCache.GetPositions(puntosBuffer);

            float intensidad = tiempoRestante < 1.2f ? Mathf.Clamp01(tiempoRestante / 1.2f) : 1f;
            Color cBase = new(colorActivo.r, colorActivo.g, colorActivo.b, 0.55f * intensidad);
            Color cMedio = new(
                Mathf.Clamp01(colorActivo.r * 1.15f),
                Mathf.Clamp01(colorActivo.g * 1.15f),
                Mathf.Clamp01(colorActivo.b * 1.15f),
                0.98f * intensidad);
            Color cPunta = new(
                Mathf.Clamp01(colorActivo.r * 1.32f),
                Mathf.Clamp01(colorActivo.g * 1.32f),
                Mathf.Clamp01(colorActivo.b * 1.32f),
                1.0f * intensidad);

            coloresVelo[0] = new GradientColorKey(cBase, 0f);
            coloresVelo[1] = new GradientColorKey(cMedio, 0.30f);
            coloresVelo[2] = new GradientColorKey(cPunta, 1f);
            alfasVelo[0] = new GradientAlphaKey(cBase.a, 0f);
            alfasVelo[1] = new GradientAlphaKey(cMedio.a, 0.22f);
            alfasVelo[2] = new GradientAlphaKey(cPunta.a, 0.90f);
            alfasVelo[3] = new GradientAlphaKey(0.85f * intensidad, 1f);
            gradVelo.SetKeys(coloresVelo, alfasVelo);

            veloTinte.colorGradient = gradVelo;
            veloTinte.positionCount = n;
            for (int i = 0; i < n; i++)
                puntosBuffer[i].y += 0.032f;
            veloTinte.SetPositions(puntosBuffer);
            if (!veloTinte.enabled) veloTinte.enabled = true;

            if (gotaPunta && rendererGota && matGota)
            {
                if (!gotaPunta.gameObject.activeSelf) gotaPunta.gameObject.SetActive(true);
                Vector3 punta = puntosBuffer[n - 1];
                punta.y -= 0.007f;
                gotaPunta.position = punta;
                float esc = Mathf.Lerp(0.085f, 0.135f, intensidad);
                gotaPunta.localScale = Vector3.one * esc;
                matGota.color = cPunta;
            }
        }

        void AsegurarVeloTinte()
        {
            if (veloTinte) return;
            Shader sh = Shader.Find("Sprites/Default");
            if (!sh) sh = Shader.Find("Universal Render Pipeline/Unlit");

            var go = new GameObject("VeloTinteHilo");
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);
            veloTinte = go.AddComponent<LineRenderer>();
            veloTinte.useWorldSpace = true;
            veloTinte.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            veloTinte.receiveShadows = false;
            veloTinte.numCornerVertices = 4;
            veloTinte.numCapVertices = 4;
            veloTinte.sortingOrder = 12;
            veloTinte.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.065f),
                new Keyframe(0.28f, 0.145f),
                new Keyframe(0.76f, 0.118f),
                new Keyframe(1f, 0.065f));
            matVelo = new Material(sh) { hideFlags = HideFlags.DontSave, renderQueue = 3100 };
            veloTinte.sharedMaterial = matVelo;

            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = "GotaPuntaTinte";
            g.hideFlags = HideFlags.DontSave;
            Collider col = g.GetComponent<Collider>();
            if (col) Destroy(col);
            g.transform.SetParent(transform, false);
            gotaPunta = g.transform;
            rendererGota = g.GetComponent<MeshRenderer>();
            rendererGota.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendererGota.receiveShadows = false;
            matGota = new Material(sh) { hideFlags = HideFlags.DontSave };
            rendererGota.sharedMaterial = matGota;
            g.SetActive(false);
        }

        ManchaDeTintaAlmacenes BuscarManchaMojableCercana()
        {
            FiguraEterea fig = ObtenerFigura();
            if (!fig) return null;
            Vector3 pos = fig.transform.position;
            float mejorDistSq = radioMojar * radioMojar;
            ManchaDeTintaAlmacenes mejor = null;

            IReadOnlyList<ManchaDeTintaAlmacenes> todas = ManchaDeTintaAlmacenes.Activas;
            for (int i = 0; i < todas.Count; i++)
            {
                ManchaDeTintaAlmacenes m = todas[i];
                if (!m || !m.isActiveAndEnabled || !m.PermiteMojar) continue;
                Vector3 d = m.PuntoMojarMundo - pos;
                d.y = 0f;
                if (d.sqrMagnitude < mejorDistSq)
                {
                    mejorDistSq = d.sqrMagnitude;
                    mejor = m;
                }
            }
            return mejor;
        }

        bool PuedeUsarRatonAqui(CamaraCompuesta cam)
        {
            if (EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return false;
            return !cam || !cam.SignoCercano;
        }

        void SoltarAnclaInmersion()
        {
            if (!anclandoHiloPorInmersion) return;
            anclandoHiloPorInmersion = false;
            HiloDeTinta hilo = ObtenerHilo();
            if (hilo) hilo.AnclaExterna = null;
        }

        void SoltarHiloSiPropio()
        {
            SoltarAnclaInmersion();
            if (atrayendoHiloCercania)
            {
                atrayendoHiloCercania = false;
                HiloDeTinta hilo = ObtenerHilo();
                if (hilo) hilo.AtraccionPunta = null;
            }
        }

        void ReproducirClip(AudioClip clip, float vol)
        {
            if (!clip || clip.length <= 0.01f || !Application.isPlaying) return;
            if (!fuente)
            {
                fuente = gameObject.AddComponent<AudioSource>();
                fuente.playOnAwake = false;
                fuente.loop = false;
                fuente.spatialBlend = 0.45f;
                fuente.minDistance = 2f;
                fuente.maxDistance = 14f;
            }
            MemoriaSonido.AsegurarCargado(clip);
            fuente.PlayOneShot(clip, Mathf.Clamp01(vol) * MezcladorDeVolumen.Voces);
        }

        MovimientoFigura movCache;
        GestorDeMundo ObtenerGestor() => gestorCache ? gestorCache : gestorCache = FindAnyObjectByType<GestorDeMundo>();
        CamaraCompuesta ObtenerCamara() => camaraCache ? camaraCache : camaraCache = FindAnyObjectByType<CamaraCompuesta>();
        MovimientoFigura ObtenerMovimiento() => movCache ? movCache : movCache = FindAnyObjectByType<MovimientoFigura>();
        FiguraEterea ObtenerFigura() => figuraCache ? figuraCache : figuraCache = FindAnyObjectByType<FiguraEterea>();
        MenuDePartida ObtenerMenu() => menuCache ? menuCache : menuCache = FindAnyObjectByType<MenuDePartida>();
        HiloDeTinta ObtenerHilo()
        {
            if (hiloCache) return hiloCache;
            FiguraEterea f = ObtenerFigura();
            return hiloCache = f ? f.GetComponentInChildren<HiloDeTinta>(true) : null;
        }
    }
}
