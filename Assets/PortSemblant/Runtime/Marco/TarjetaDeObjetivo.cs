using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Tira de papel arriba a la izquierda que muestra siempre el objetivo del barrio, el avance con marcas
    /// de tinta y números, la ayuda inmediata debajo y un aro abierto de tinta sobre el lugar señalado
    /// (o en el borde de la pantalla si queda fuera). Lee <see cref="IObjetivoDeBarrio"/>, se encoge a los 6 s
    /// sin cambios y vuelve al cambiar algo o al pausar.
    /// </summary>
    public sealed class TarjetaDeObjetivo : MonoBehaviour
    {
        public const float TiempoParaEncoger = 6f;
        const int MaximoMarcas = 12;

        GestorDeMundo gestor;
        ObjetivoDeRespaldo respaldo;
        IObjetivoDeBarrio objetivoActivo;
        bool objetivoPropioEnEscena;
        bool anuladoPorPruebas;
        bool reescaneoPendiente;
        bool usaMando;
        string claveAyudaPintada, ayudaPintada = string.Empty;

        Canvas lienzo;
        GameObject panelTarjeta;
        RectTransform rectTarjeta;
        UnityEngine.UI.Image hojaTarjeta;
        CanvasGroup grupoTarjeta;
        UnityEngine.UI.Text textoObjetivo;
        GameObject filaProgreso;
        RectTransform contenedorMarcas;
        UnityEngine.UI.Text textoAvance;
        UnityEngine.UI.LayoutElement layoutElementoAvance;
        UnityEngine.UI.Image separadorAhora;
        UnityEngine.UI.Text textoAhora;
        readonly List<UnityEngine.UI.Image> marcas = new();
        readonly TextGenerator generadorTexto = new();

        RectTransform aroTransform;
        UnityEngine.UI.Image imagenAro;
        RectTransform puntaBorde;
        UnityEngine.UI.Image imagenPunta;
        Camera camCacheada;

        float tiempoSinCambios;
        bool encogida;
        bool aroEnBorde;
        int marcasActivas;
        int marcasCompletadas;
        bool tieneHuella;
        string huellaIdMundo;
        string huellaClaveObj;
        string huellaClaveAhora;
        int huellaHechos;
        int huellaTotal;
        bool huellaTerminado;

        bool layoutSucio = true;
        bool pintadoCompacta;
        bool pintadoAlto;
        float pintadaEscala;
        IdiomaJuego pintadoIdioma;
        string pintadaClaveObj;
        string pintadoTextoAyuda;
        int pintadoHechos;
        int pintadoTotal;

        public bool Visible => panelTarjeta && panelTarjeta.activeSelf;
        public bool EstaEncogida => encogida;
        public bool AroVisible => aroTransform && aroTransform.gameObject.activeSelf;
        public bool AroEnBorde => aroEnBorde;
        public IObjetivoDeBarrio ObjetivoActual => objetivoActivo;
        public bool HayObjetivoPropioEnEscena => objetivoPropioEnEscena;
        public RectTransform RectTarjeta => rectTarjeta;
        public Canvas Lienzo => lienzo;
        public string TextoObjetivoActual => textoObjetivo && textoObjetivo.gameObject.activeInHierarchy ? textoObjetivo.text : string.Empty;
        public string TextoAvanceActual => textoAvance && textoAvance.gameObject.activeInHierarchy ? textoAvance.text : string.Empty;
        public string TextoAhoraActual => textoAhora && textoAhora.gameObject.activeInHierarchy ? textoAhora.text : string.Empty;
        public int CantidadMarcas => marcasActivas;
        public int MarcasCompletadas => marcasCompletadas;

        public void Preparar(GestorDeMundo g)
        {
            DesconectarTodo();
            gestor = g;
            respaldo = new ObjetivoDeRespaldo(gestor);
            ConstruirInterfaz();

            if (gestor)
            {
                gestor.AlCambiarDeMundo += AlCambiarDeMundo;
                gestor.AlCambiarJuegoDeBarrio += AlCambiarJuegoDeBarrio;
                if (gestor.Menu)
                    gestor.Menu.AlCambiarPantalla += AlCambiarPantallaMenu;
            }
            SceneManager.sceneLoaded += AlCargarEscena;
            OpcionesDelJuego.AlCambiar += RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;

            RefrescarFuenteObjetivo();
            Expandir();
            RefrescarAhora();
        }

        void OnDestroy() => DesconectarTodo();

        void DesconectarTodo()
        {
            DesconectarObjetivoActual();
            respaldo?.Desconectar();
            if (gestor)
            {
                gestor.AlCambiarDeMundo -= AlCambiarDeMundo;
                gestor.AlCambiarJuegoDeBarrio -= AlCambiarJuegoDeBarrio;
                if (gestor.Menu)
                    gestor.Menu.AlCambiarPantalla -= AlCambiarPantallaMenu;
            }
            SceneManager.sceneLoaded -= AlCargarEscena;
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
        }

        public void RefrescarFuenteObjetivo()
        {
            if (anuladoPorPruebas) return;
            IObjetivoDeBarrio propio = BuscarObjetivoPropioEnEscena();
            if (propio != null)
            {
                objetivoPropioEnEscena = true;
                ConectarObjetivo(propio);
            }
            else
            {
                objetivoPropioEnEscena = false;
                bool hayMundo = gestor && gestor.MundoActivo != null && respaldo != null && !string.IsNullOrEmpty(respaldo.ClaveObjetivo);
                ConectarObjetivo(hayMundo ? respaldo : null);
            }
            Expandir();
        }

        /// <summary>Permite a las pruebas fijar un objetivo falso o nulo (sin objetivo) sin modificar escenas.</summary>
        public void FijarObjetivoParaPruebas(IObjetivoDeBarrio objetivo, bool esPropio = true)
        {
            anuladoPorPruebas = true;
            objetivoPropioEnEscena = objetivo != null && esPropio;
            ConectarObjetivo(objetivo);
            Expandir();
            RefrescarAhora();
        }

        public void RestablecerObjetivoAutomatico()
        {
            anuladoPorPruebas = false;
            RefrescarFuenteObjetivo();
            RefrescarAhora();
        }

        public void Expandir()
        {
            claveAyudaPintada = null;
            tiempoSinCambios = 0f;
            encogida = false;
            layoutSucio = true;
        }

        public void AvanzarTiempoSinCambiosParaPruebas(float segundos)
        {
            tiempoSinCambios += Mathf.Max(0f, segundos);
            if (tiempoSinCambios >= TiempoParaEncoger && !EstaEnPausa() && PuedeEncoger())
                encogida = true;
            RefrescarAhora();
        }

        public void RefrescarAhora()
        {
            if (!lienzo) return;
            layoutSucio = true;
            ActualizarEstadoYVisuales(0f);
        }

        void LateUpdate()
        {
            if (!gestor || !lienzo) return;
            if (reescaneoPendiente)
            {
                reescaneoPendiente = false;
                RefrescarFuenteObjetivo();
            }
            else if (!anuladoPorPruebas && objetivoPropioEnEscena && objetivoActivo is MonoBehaviour mb && !mb)
            {
                RefrescarFuenteObjetivo();
            }
            ActualizarEstadoYVisuales(Mathf.Min(Mathf.Max(Time.unscaledDeltaTime, Time.deltaTime), 0.05f));
        }

        void ActualizarEstadoYVisuales(float dt)
        {
            bool mostrar = DebeMostrarse();
            if (panelTarjeta && panelTarjeta.activeSelf != mostrar)
                panelTarjeta.SetActive(mostrar);

            if (!mostrar)
            {
                OcultarAro();
                return;
            }

            string claveObj = objetivoActivo.ClaveObjetivo ?? string.Empty;
            string claveAhora = objetivoActivo.ClaveAhora ?? string.Empty;
            int total = Mathf.Max(0, objetivoActivo.Total);
            int hechos = total > 0 ? Mathf.Clamp(objetivoActivo.Hechos, 0, total) : 0;
            bool terminado = objetivoActivo.Terminado;
            string idMundo = objetivoActivo.IdMundo ?? string.Empty;

            bool mismaHuella = tieneHuella
                && hechos == huellaHechos
                && total == huellaTotal
                && terminado == huellaTerminado
                && string.Equals(idMundo, huellaIdMundo, StringComparison.Ordinal)
                && string.Equals(claveObj, huellaClaveObj, StringComparison.Ordinal)
                && string.Equals(claveAhora, huellaClaveAhora, StringComparison.Ordinal);
            if (!mismaHuella)
            {
                tieneHuella = true;
                huellaIdMundo = idMundo;
                huellaClaveObj = claveObj;
                huellaClaveAhora = claveAhora;
                huellaHechos = hechos;
                huellaTotal = total;
                huellaTerminado = terminado;
                Expandir();
            }
            else if (!EstaEnPausa() && dt > 0f)
            {
                tiempoSinCambios += dt;
                if (tiempoSinCambios >= TiempoParaEncoger && PuedeEncoger())
                    encogida = true;
            }

            PintarTarjeta(claveObj, claveAhora, hechos, total);
            PintarAro(objetivoActivo.LugarSenalado);
        }

        bool DebeMostrarse()
        {
            if (!OpcionesDelJuego.TarjetaObjetivo) return false;
            if (MedirAplicacion.EstaActivo) return false;
            if (!gestor || !gestor.Listo || gestor.EnTransicionDeMundo) return false;
            if (gestor.Vinetas && gestor.Vinetas.Activa) return false;
            if (gestor.CierreDeBarrio && gestor.CierreDeBarrio.Visible) return false;
            if (gestor.Menu)
            {
                if (gestor.Menu.EnSecuenciaFinal) return false;
                if (gestor.Menu.PantallaActual != PantallaMenu.Ninguna &&
                    gestor.Menu.PantallaActual != PantallaMenu.Pausa)
                    return false;
            }
            return objetivoActivo != null && !string.IsNullOrEmpty(objetivoActivo.ClaveObjetivo);
        }

        /// <summary>Hasta el primer logro la ayuda se queda a la vista: es donde se aprende el botón.</summary>
        bool PuedeEncoger() => objetivoActivo == null || objetivoActivo.Hechos > 0 || objetivoActivo.Total <= 0 ||
                               string.IsNullOrEmpty(objetivoActivo.ClaveAhora);

        bool EstaEnPausa() => gestor && gestor.Menu && gestor.Menu.PantallaActual == PantallaMenu.Pausa;

        void PintarTarjeta(string claveObj, string claveAhora, int hechos, int total)
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            float escala = OpcionesDelJuego.EscalaTexto;
            bool compacta = encogida && !EstaEnPausa();

            if (grupoTarjeta)
            {
                float alfaObjetivo = compacta ? (alto ? 0.94f : 0.84f) : 1f;
                if (!Mathf.Approximately(grupoTarjeta.alpha, alfaObjetivo))
                {
                    grupoTarjeta.alpha = OpcionesDelJuego.ReducirMovimiento
                        ? alfaObjetivo
                        : Mathf.MoveTowards(grupoTarjeta.alpha, alfaObjetivo, Time.unscaledDeltaTime * 5f);
                }
            }

            string textoAyuda = TextoDeAyuda(claveAhora);
            IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
            bool cambioContenido = layoutSucio
                || compacta != pintadoCompacta
                || alto != pintadoAlto
                || !Mathf.Approximately(escala, pintadaEscala)
                || idioma != pintadoIdioma
                || hechos != pintadoHechos
                || total != pintadoTotal
                || !string.Equals(claveObj, pintadaClaveObj, StringComparison.Ordinal)
                || !string.Equals(textoAyuda, pintadoTextoAyuda, StringComparison.Ordinal);
            if (!cambioContenido) return;

            layoutSucio = false;
            pintadoCompacta = compacta;
            pintadoAlto = alto;
            pintadaEscala = escala;
            pintadoIdioma = idioma;
            pintadoHechos = hechos;
            pintadoTotal = total;
            pintadaClaveObj = claveObj;
            pintadoTextoAyuda = textoAyuda;

            if (hojaTarjeta)
                hojaTarjeta.color = EstiloPapelTinta.PapelBase(alto);

            // En estado encogido con contador numérico, muestra solo las marcas de tinta y el número.
            bool mostrarObjetivo = !compacta || total <= 0;
            bool mostrarProgreso = total > 0;
            bool mostrarAhora = !compacta && !string.IsNullOrEmpty(textoAyuda);

            if (textoObjetivo)
            {
                textoObjetivo.gameObject.SetActive(mostrarObjetivo);
                if (mostrarObjetivo)
                    textoObjetivo.text = TextosDelJuego.Obtener(claveObj);
            }

            if (filaProgreso) filaProgreso.SetActive(mostrarProgreso);
            marcasActivas = mostrarProgreso ? Mathf.Min(total, MaximoMarcas) : 0;
            marcasCompletadas = mostrarProgreso ? Mathf.Min(hechos, marcasActivas) : 0;
            if (mostrarProgreso)
            {
                AsegurarMarcas(marcasActivas);
                for (int i = 0; i < marcas.Count; i++)
                {
                    bool activa = i < marcasActivas;
                    marcas[i].gameObject.SetActive(activa);
                    if (!activa) continue;
                    marcas[i].sprite = DibujanteDeMiniaturas.SpriteMarcaTinta(i < marcasCompletadas, alto);
                    marcas[i].color = Color.white;
                }
                if (textoAvance)
                    textoAvance.text = TextosDelJuego.Formatear("sentido.avance", hechos, total);
            }

            if (separadorAhora)
            {
                separadorAhora.gameObject.SetActive(mostrarAhora);
                separadorAhora.color = new Color(0.08f, 0.08f, 0.10f, alto ? 0.72f : 0.34f);
            }
            if (textoAhora)
            {
                textoAhora.gameObject.SetActive(mostrarAhora);
                if (mostrarAhora) textoAhora.text = textoAyuda;
            }

            float anchoCompacto = Mathf.Round(268f * Mathf.Lerp(1f, escala, 0.45f));
            if (total > 0)
            {
                float anchoAvance = 96f;
                if (textoAvance && !string.IsNullOrEmpty(textoAvance.text))
                {
                    float pref = generadorTexto.GetPreferredWidth(textoAvance.text, textoAvance.GetGenerationSettings(Vector2.zero))
                                 / Mathf.Max(0.01f, textoAvance.pixelsPerUnit);
                    anchoAvance = Mathf.Max(96f, Mathf.Ceil(pref) + 8f);
                    if (layoutElementoAvance) layoutElementoAvance.minWidth = anchoAvance;
                }
                float anchoMarcas = marcasActivas > 0 ? marcasActivas * 22f + (marcasActivas - 1) * 10f : 0f;
                float anchoFilaNecesario = anchoMarcas + 14f + anchoAvance + 58f;
                anchoCompacto = Mathf.Max(anchoCompacto, Mathf.Ceil(anchoFilaNecesario));
            }

            float anchoObjetivo = compacta
                ? (total > 0 ? anchoCompacto : Mathf.Round(390f * Mathf.Lerp(1f, escala, 0.50f)))
                : Mathf.Max(Mathf.Round(464f * Mathf.Lerp(1f, escala, 0.65f)), anchoCompacto);
            rectTarjeta.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, anchoObjetivo);
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rectTarjeta);
        }

        /// <summary>La ayuda nombra los controles vigentes: {0} actuar, {1} caminar y {2} soltar.</summary>
        string TextoDeAyuda(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return string.Empty;
            bool mando = EtiquetasDeGuia.DetectarMando(usaMando);
            if (mando == usaMando && clave == claveAyudaPintada && !EstaEnPausa()) return ayudaPintada;
            usaMando = mando;
            claveAyudaPintada = clave;
            return ayudaPintada = TextosDelJuego.Formatear(clave,
                EtiquetasDeGuia.Tecla(EtiquetasDeGuia.De(AccionControl.Encuadrar, mando)),
                EtiquetasDeGuia.Tecla(EtiquetasDeGuia.Mover(mando)),
                EtiquetasDeGuia.Tecla(EtiquetasDeGuia.De(AccionControl.SoltarDibujo, mando)));
        }

        void PintarAro(Transform lugar)
        {
            if (!lugar || EstaEnPausa() || (gestor.Camara && gestor.Camara.EstaEncuadrando))
            {
                OcultarAro();
                return;
            }

            if (!camCacheada)
                camCacheada = gestor.Camara ? gestor.Camara.GetComponent<Camera>() : Camera.main;
            Camera cam = camCacheada;
            if (!cam)
            {
                OcultarAro();
                return;
            }

            Vector3 vp = cam.WorldToViewportPoint(lugar.position);
            bool dentro = vp.z > 0.05f && vp.x >= 0.045f && vp.x <= 0.955f && vp.y >= 0.06f && vp.y <= 0.94f;
            aroEnBorde = !dentro;
            if (!aroTransform.gameObject.activeSelf)
                aroTransform.gameObject.SetActive(true);

            Rect rectLienzo = ((RectTransform)lienzo.transform).rect;
            Vector2 puntoVp;
            float anguloGrados = 0f;
            if (dentro)
            {
                puntoVp = new Vector2(vp.x, vp.y);
            }
            else
            {
                Vector2 dir = vp.z > 0f
                    ? new Vector2(vp.x - 0.5f, vp.y - 0.5f)
                    : new Vector2(0.5f - vp.x, 0.5f - vp.y);
                if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
                dir.Normalize();

                float maxX = 0.45f;
                float maxY = 0.42f;
                float tx = Mathf.Abs(dir.x) > 0.0001f ? maxX / Mathf.Abs(dir.x) : float.PositiveInfinity;
                float ty = Mathf.Abs(dir.y) > 0.0001f ? maxY / Mathf.Abs(dir.y) : float.PositiveInfinity;
                float t = Mathf.Min(tx, ty);
                puntoVp = new Vector2(0.5f + dir.x * t, 0.5f + dir.y * t);

                // Evita que el aro en el borde se superponga con la tarjeta de arriba a la izquierda (también en letra Muy grande).
                float anchoTarVp = rectTarjeta && rectLienzo.width > 1f
                    ? Mathf.Clamp((rectTarjeta.anchoredPosition.x + rectTarjeta.rect.width + 48f) / rectLienzo.width, 0.34f, 0.62f)
                    : 0.34f;
                float fondoTarVp = rectTarjeta && rectLienzo.height > 1f
                    ? Mathf.Clamp(1f - (-rectTarjeta.anchoredPosition.y + rectTarjeta.rect.height + 46f) / rectLienzo.height, 0.38f, 0.72f)
                    : 0.72f;
                if (puntoVp.x < anchoTarVp && puntoVp.y > fondoTarVp)
                    puntoVp.y = Mathf.Max(0.12f, fondoTarVp - 0.04f);
                anguloGrados = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            }

            Vector2 posAro = new(puntoVp.x * rectLienzo.width, puntoVp.y * rectLienzo.height);
            if ((aroTransform.anchoredPosition - posAro).sqrMagnitude > 0.01f)
                aroTransform.anchoredPosition = posAro;
            float respira = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Sin(Time.unscaledTime * 3.1f);
            float tamBase = aroEnBorde ? 58f : 76f;
            Vector2 tamAro = Vector2.one * (tamBase + respira * 5f);
            if ((aroTransform.sizeDelta - tamAro).sqrMagnitude > 0.01f)
                aroTransform.sizeDelta = tamAro;

            if (puntaBorde)
            {
                if (puntaBorde.gameObject.activeSelf != aroEnBorde)
                    puntaBorde.gameObject.SetActive(aroEnBorde);
                if (aroEnBorde)
                {
                    float rad = anguloGrados * Mathf.Deg2Rad;
                    float radio = tamBase * 0.58f;
                    puntaBorde.anchoredPosition = new Vector2(Mathf.Cos(rad) * radio, Mathf.Sin(rad) * radio);
                    puntaBorde.localRotation = Quaternion.Euler(0f, 0f, anguloGrados);
                }
            }
        }

        void OcultarAro()
        {
            aroEnBorde = false;
            if (aroTransform && aroTransform.gameObject.activeSelf) aroTransform.gameObject.SetActive(false);
        }

        IObjetivoDeBarrio BuscarObjetivoPropioEnEscena()
        {
            string idActivo = gestor && gestor.MundoActivo ? gestor.MundoActivo.idMundo : string.Empty;
            if (gestor && gestor.JuegoDeBarrioActivo != null && gestor.JuegoDeBarrioActivo.Activo &&
                (string.IsNullOrEmpty(idActivo) || string.Equals(gestor.JuegoDeBarrioActivo.IdMundo, idActivo, StringComparison.Ordinal)))
            {
                return gestor.JuegoDeBarrioActivo;
            }

            IObjetivoDeBarrio sinId = null;
            MonoBehaviour[] todos = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < todos.Length; i++)
            {
                MonoBehaviour mb = todos[i];
                if (!mb || !mb.isActiveAndEnabled || mb is not IObjetivoDeBarrio obj) continue;
                if (!string.IsNullOrEmpty(idActivo) && string.Equals(obj.IdMundo, idActivo, StringComparison.Ordinal))
                    return obj;
                if (string.IsNullOrEmpty(obj.IdMundo) || string.IsNullOrEmpty(idActivo))
                    sinId ??= obj;
            }
            return sinId;
        }

        void ConectarObjetivo(IObjetivoDeBarrio nuevo)
        {
            if (ReferenceEquals(objetivoActivo, nuevo)) return;
            DesconectarObjetivoActual();
            objetivoActivo = nuevo;
            if (objetivoActivo != null)
                objetivoActivo.AlCambiar += AlCambiarObjetivo;
            tieneHuella = false;
            layoutSucio = true;
        }

        void DesconectarObjetivoActual()
        {
            if (objetivoActivo != null)
                objetivoActivo.AlCambiar -= AlCambiarObjetivo;
            objetivoActivo = null;
        }

        void AlCambiarObjetivo()
        {
            Expandir();
            RefrescarAhora();
        }

        void AlCambiarDeMundo(DatosDeMundo _)
        {
            if (anuladoPorPruebas) return;
            RefrescarFuenteObjetivo();
            reescaneoPendiente = true;
            Expandir();
            RefrescarAhora();
        }

        void AlCambiarJuegoDeBarrio(PortSemblant.Comun.IJuegoDeBarrio _)
        {
            if (anuladoPorPruebas) return;
            RefrescarFuenteObjetivo();
            Expandir();
            RefrescarAhora();
        }

        void AlCargarEscena(Scene _, LoadSceneMode __)
        {
            if (!anuladoPorPruebas) reescaneoPendiente = true;
        }

        void AlCambiarPantallaMenu(PantallaMenu pantalla)
        {
            if (pantalla == PantallaMenu.Pausa || pantalla == PantallaMenu.Ninguna)
                Expandir();
            RefrescarAhora();
        }

        void AlCambiarIdioma(IdiomaJuego _) => RefrescarEstilo();

        void RefrescarEstilo()
        {
            if (!lienzo) return;
            claveAyudaPintada = null;
            EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
            RefrescarAhora();
        }

        void AsegurarMarcas(int necesarias)
        {
            while (marcas.Count < necesarias)
            {
                var go = new GameObject("MarcaTinta_" + (marcas.Count + 1));
                go.transform.SetParent(contenedorMarcas, false);
                var rt = go.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(22f, 22f);
                var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
                le.minWidth = le.preferredWidth = 22f;
                le.minHeight = le.preferredHeight = 22f;
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.raycastTarget = false;
                marcas.Add(img);
            }
        }

        void ConstruirInterfaz()
        {
            if (lienzo) return;

            var go = new GameObject("TarjetaDeObjetivo");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 42;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            // Aro de tinta para LugarSenalado (detrás de la hoja).
            var aroGo = new GameObject("AroDeObjetivo");
            aroGo.transform.SetParent(go.transform, false);
            aroTransform = aroGo.AddComponent<RectTransform>();
            aroTransform.anchorMin = aroTransform.anchorMax = Vector2.zero;
            aroTransform.sizeDelta = new Vector2(76f, 76f);
            imagenAro = aroGo.AddComponent<UnityEngine.UI.Image>();
            imagenAro.sprite = DibujanteDeMiniaturas.SpriteAroAbierto();
            imagenAro.raycastTarget = false;

            var puntaGo = new GameObject("PuntaBordeObjetivo");
            puntaGo.transform.SetParent(aroGo.transform, false);
            puntaBorde = puntaGo.AddComponent<RectTransform>();
            puntaBorde.anchorMin = puntaBorde.anchorMax = new Vector2(0.5f, 0.5f);
            puntaBorde.sizeDelta = new Vector2(26f, 26f);
            imagenPunta = puntaGo.AddComponent<UnityEngine.UI.Image>();
            imagenPunta.sprite = DibujanteDeMiniaturas.SpritePuntaBorde();
            imagenPunta.raycastTarget = false;
            aroGo.SetActive(false);

            // Tira de papel arriba a la izquierda con ajuste automático de alto.
            panelTarjeta = EstiloPapelTinta.CrearHoja(go.transform, "HojaObjetivo", new Vector2(464f, 120f));
            rectTarjeta = panelTarjeta.GetComponent<RectTransform>();
            rectTarjeta.anchorMin = rectTarjeta.anchorMax = rectTarjeta.pivot = new Vector2(0f, 1f);
            rectTarjeta.anchoredPosition = new Vector2(24f, -22f);

            hojaTarjeta = panelTarjeta.GetComponent<UnityEngine.UI.Image>();
            hojaTarjeta.raycastTarget = false;
            grupoTarjeta = panelTarjeta.AddComponent<CanvasGroup>();
            grupoTarjeta.blocksRaycasts = false;
            grupoTarjeta.interactable = false;

            var vl = panelTarjeta.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(26, 26, 18, 18);
            vl.spacing = 8f;
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            var fitter = panelTarjeta.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            textoObjetivo = CrearTextoAutoAlto(panelTarjeta.transform, "TextoObjetivo", 24, RolTexto.Cuerpo, FontStyle.Bold);

            // Fila de progreso: marcas de tinta a la izquierda + número ("1 de 4") a la derecha.
            filaProgreso = new GameObject("FilaProgreso");
            filaProgreso.transform.SetParent(panelTarjeta.transform, false);
            var hlProg = filaProgreso.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlProg.spacing = 14f;
            hlProg.childAlignment = TextAnchor.MiddleLeft;
            hlProg.childControlWidth = true;
            hlProg.childControlHeight = true;
            hlProg.childForceExpandWidth = false;
            hlProg.childForceExpandHeight = false;

            var contMarcasGo = new GameObject("MarcasDeTinta");
            contMarcasGo.transform.SetParent(filaProgreso.transform, false);
            contenedorMarcas = contMarcasGo.AddComponent<RectTransform>();
            var leMarcas = contMarcasGo.AddComponent<UnityEngine.UI.LayoutElement>();
            leMarcas.flexibleWidth = 1f;
            leMarcas.minHeight = 28f;
            var hlMarcas = contMarcasGo.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlMarcas.spacing = 10f;
            hlMarcas.childAlignment = TextAnchor.MiddleLeft;
            hlMarcas.childControlWidth = false;
            hlMarcas.childControlHeight = false;
            hlMarcas.childForceExpandWidth = false;
            hlMarcas.childForceExpandHeight = false;

            textoAvance = CrearTextoAutoAlto(filaProgreso.transform, "TextoAvance", 24, RolTexto.Secundario, FontStyle.Bold, TextAnchor.MiddleRight);
            layoutElementoAvance = textoAvance.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            layoutElementoAvance.minWidth = 96f;

            separadorAhora = EstiloPapelTinta.CrearSeparador(panelTarjeta.transform, "SeparadorObjetivo");
            textoAhora = CrearTextoAutoAlto(panelTarjeta.transform, "TextoAhora", 24, RolTexto.Secundario, FontStyle.Normal);

            panelTarjeta.SetActive(false);
        }

        static UnityEngine.UI.Text CrearTextoAutoAlto(
            Transform padre, string nombre, int tamanoBase, RolTexto rol,
            FontStyle estilo, TextAnchor alineacion = TextAnchor.MiddleLeft)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<RectTransform>();
            var txt = go.AddComponent<UnityEngine.UI.Text>();
            txt.font = EstiloPapelTinta.Fuente;
            txt.fontStyle = estilo;
            txt.alignment = alineacion;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            go.AddComponent<TextoAdaptable>().Configurar(txt, tamanoBase, rol, colorPropio: false, altoBase: 0f);
            return txt;
        }
    }
}
