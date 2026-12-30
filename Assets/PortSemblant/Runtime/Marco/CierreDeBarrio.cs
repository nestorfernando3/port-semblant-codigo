using System;
using System.Collections;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Marco
{
    public readonly struct MiniaturaDeLetrero
    {
        public readonly string Icono;
        public readonly Color[] Paleta;

        public MiniaturaDeLetrero(string icono, Color[] paleta)
        {
            Icono = icono;
            Paleta = paleta;
        }
    }

    /// <summary>
    /// Hoja breve al cruzar la salida de un barrio: muestra la frase «Se dice al salir» de ese barrio
    /// y las miniaturas de los letreros rehechos. Dura dos segundos y medio y se puede pasar antes.
    /// </summary>
    public sealed class CierreDeBarrio : MonoBehaviour
    {
        public const float DuracionSegundos = 2.5f;
        const int MaximoMiniaturas = 6;

        /// <summary>Las pruebas automatizadas omiten el cierre automático al cruzar salidas salvo cuando lo prueban.</summary>
        public static bool ActivarEnPruebas { get; set; }

        GestorDeMundo gestor;
        Canvas lienzo;
        CanvasGroup grupo;
        UnityEngine.UI.Image veloFondo;
        UnityEngine.UI.Image hoja;
        RectTransform rectHoja;
        UnityEngine.UI.Text textoBarrio;
        UnityEngine.UI.Text textoFrase;
        GameObject filaMiniaturas;
        UnityEngine.UI.Text textoHallazgos;
        UnityEngine.UI.Text textoAviso;
        readonly List<UnityEngine.UI.Image> tarjetasMiniatura = new();

        public const int TotalHallazgosMercado = 6;

        bool activa;
        bool persistenteCaptura;
        bool pasadaSolicitada;
        string idMundoActual;
        int cantidadMiniaturas;
        float tiempoTranscurrido;
        int fotogramaApertura = -1;
        readonly List<MiniaturaDeLetrero> miniaturasActuales = new();

        public bool Visible => activa;
        public string IdMundoMostrado => idMundoActual ?? string.Empty;
        public string FraseActual => textoFrase ? textoFrase.text : string.Empty;
        public string TextoHallazgosActual => textoHallazgos && textoHallazgos.gameObject.activeSelf ? textoHallazgos.text : string.Empty;
        public int CantidadMiniaturas => cantidadMiniaturas;
        public float TiempoRestante => Mathf.Max(0f, DuracionSegundos - tiempoTranscurrido);
        public RectTransform Hoja => rectHoja;
        public Canvas Lienzo => lienzo;

        public static bool DebeMostrarAlSalir() =>
            !MedirAplicacion.EstaActivo &&
            (ActivarEnPruebas || !MenuDePartida.EsEjecucionDePruebasAutomatizadas());

        public static string ClaveFraseDeMundo(string idMundo) => idMundo switch
        {
            "mundo-1" => "sentido.cierre.mundo1",
            "mundo-2" => "sentido.cierre.mundo2",
            "mundo-3" => "sentido.cierre.mundo3",
            "mundo-4" => "sentido.cierre.mundo4",
            "mundo-5" => "sentido.cierre.mundo5",
            _ => string.Empty,
        };

        public static string ClaveNombreDeMundo(string idMundo) => idMundo switch
        {
            "mundo-1" => "mundo.1",
            "mundo-2" => "mundo.2",
            "mundo-3" => "mundo.3",
            "mundo-4" => "mundo.4",
            "mundo-5" => "mundo.5",
            _ => string.Empty,
        };

        /// <summary>Recoge los letreros rehechos del mundo activo con su icono y paleta elegida.</summary>
        public static List<MiniaturaDeLetrero> RecogerMiniaturas(GestorDeMundo g, DatosDeMundo mundo)
        {
            var lista = new List<MiniaturaDeLetrero>();
            if (!g || !mundo || mundo.signos == null) return lista;

            for (int i = 0; i < mundo.signos.Length && lista.Count < MaximoMiniaturas; i++)
            {
                DatosDeSigno ds = mundo.signos[i];
                if (!ds || string.IsNullOrWhiteSpace(ds.idSigno)) continue;

                SignoGuardado guardado = g.BuscarSignoGuardadoEnPartida(mundo.idMundo, ds.idSigno);
                if (guardado == null) continue;

                string icono = ResolverIcono(ds, guardado.forma);
                Color[] paleta = guardado.paletaColores;
                if (paleta == null || paleta.Length < 2)
                {
                    UsoDato uso = ds.BuscarUso(guardado.idPersona);
                    if (uso != null && uso.paleta is { Length: >= 2 })
                        paleta = uso.paleta;
                }
                lista.Add(new MiniaturaDeLetrero(icono, paleta));
            }
            return lista;
        }

        public void Preparar(GestorDeMundo g)
        {
            gestor = g;
            ConstruirInterfaz();
            OcultarInmediato();
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiar += RefrescarEstiloYTextos;
            TextosDelJuego.AlCambiarIdioma += AlCambiarIdioma;
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= RefrescarEstiloYTextos;
            TextosDelJuego.AlCambiarIdioma -= AlCambiarIdioma;
        }

        public IEnumerator MostrarYEsperar(string idMundo, IReadOnlyList<MiniaturaDeLetrero> miniaturas)
        {
            string claveFrase = ClaveFraseDeMundo(idMundo);
            if (string.IsNullOrEmpty(claveFrase)) yield break;

            Abrir(idMundo, miniaturas, persistente: false);
            while (activa)
            {
                float dt = Mathf.Min(Mathf.Max(Time.unscaledDeltaTime, Time.deltaTime), 0.05f);
                tiempoTranscurrido += dt;
                if (grupo) grupo.alpha = Mathf.Clamp01(tiempoTranscurrido / 0.22f);

                if (Time.frameCount > fotogramaApertura && (pasadaSolicitada || SePulsoParaPasar()))
                    break;
                if (tiempoTranscurrido >= DuracionSegundos)
                    break;
                yield return null;
            }

            // Fundido corto de salida hacia el siguiente barrio.
            float salida = 0f;
            while (salida < 0.18f && !pasadaSolicitada)
            {
                salida += Mathf.Min(Mathf.Max(Time.unscaledDeltaTime, Time.deltaTime), 0.05f);
                if (grupo) grupo.alpha = 1f - Mathf.Clamp01(salida / 0.18f);
                yield return null;
            }
            OcultarInmediato();
        }

        public void MostrarPersistenteParaCaptura(string idMundo, IReadOnlyList<MiniaturaDeLetrero> miniaturas)
        {
            Abrir(idMundo, miniaturas, persistente: true);
            if (grupo) grupo.alpha = 1f;
        }

        public void Pasar()
        {
            if (!activa) return;
            pasadaSolicitada = true;
            if (persistenteCaptura) OcultarInmediato();
        }

        public void OcultarInmediato()
        {
            activa = false;
            persistenteCaptura = false;
            pasadaSolicitada = false;
            tiempoTranscurrido = 0f;
            if (lienzo) lienzo.gameObject.SetActive(false);
        }

        void Abrir(string idMundo, IReadOnlyList<MiniaturaDeLetrero> miniaturas, bool persistente)
        {
            ConstruirInterfaz();
            idMundoActual = idMundo;
            persistenteCaptura = persistente;
            pasadaSolicitada = false;
            tiempoTranscurrido = 0f;
            fotogramaApertura = Time.frameCount;
            activa = true;

            miniaturasActuales.Clear();
            if (miniaturas != null)
            {
                for (int i = 0; i < miniaturas.Count && i < MaximoMiniaturas; i++)
                    miniaturasActuales.Add(miniaturas[i]);
            }
            cantidadMiniaturas = miniaturasActuales.Count;

            lienzo.gameObject.SetActive(true);
            if (grupo) grupo.alpha = persistente ? 1f : 0f;
            RefrescarEstiloYTextos();
            gestor?.AvisoVisual?.RefrescarAhora();
        }

        void AlCambiarIdioma(IdiomaJuego _) => RefrescarEstiloYTextos();

        public void RefrescarEstiloYTextos()
        {
            if (!lienzo || !activa) return;
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            if (veloFondo) veloFondo.color = EstiloPapelTinta.VeloFondo(alto);
            if (hoja) hoja.color = EstiloPapelTinta.PapelBase(alto);

            string claveNombre = ClaveNombreDeMundo(idMundoActual);
            if (textoBarrio) textoBarrio.text = string.IsNullOrEmpty(claveNombre) ? string.Empty : TextosDelJuego.Obtener(claveNombre);
            string claveFrase = ClaveFraseDeMundo(idMundoActual);
            if (textoFrase) textoFrase.text = string.IsNullOrEmpty(claveFrase) ? string.Empty : TextosDelJuego.Obtener(claveFrase);
            if (textoHallazgos)
            {
                bool esMercado = string.Equals(idMundoActual, "mundo-1", StringComparison.Ordinal);
                textoHallazgos.gameObject.SetActive(esMercado);
                if (esMercado)
                {
                    int hallados = gestor && gestor.EstadoPartida != null ? gestor.EstadoPartida.ContarHallazgosMercado() : 0;
                    textoHallazgos.text = string.Format(TextosDelJuego.Obtener("sentido.cierre.hallazgos"), hallados, TotalHallazgosMercado);
                }
            }
            if (textoAviso) textoAviso.text = TextosDelJuego.Obtener("sentido.cierre.aviso");

            bool hayMiniaturas = miniaturasActuales.Count > 0;
            if (filaMiniaturas) filaMiniaturas.SetActive(hayMiniaturas);
            if (hayMiniaturas)
            {
                AsegurarTarjetas(miniaturasActuales.Count);
                for (int i = 0; i < tarjetasMiniatura.Count; i++)
                {
                    bool mostrar = i < miniaturasActuales.Count;
                    tarjetasMiniatura[i].gameObject.SetActive(mostrar);
                    if (!mostrar) continue;
                    MiniaturaDeLetrero m = miniaturasActuales[i];
                    tarjetasMiniatura[i].sprite = DibujanteDeMiniaturas.CrearMiniatura(m.Icono, m.Paleta, alto);
                    tarjetasMiniatura[i].color = Color.white;
                }
            }

            EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
            Canvas.ForceUpdateCanvases();
            if (rectHoja) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rectHoja);
        }

        /// <summary>Solo acepta acciones explícitas de pasar, nunca las teclas de caminar con las que se cruzó la salida.</summary>
        static bool SePulsoParaPasar()
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                return true;
            Keyboard kb = Keyboard.current;
            if (kb != null && (
                kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                kb.numpadEnterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame ||
                kb.eKey.wasPressedThisFrame))
            {
                return true;
            }
            Gamepad pad = Gamepad.current;
            if (pad != null && (
                pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                pad.startButton.wasPressedThisFrame))
            {
                return true;
            }
            return false;
        }

        static string ResolverIcono(DatosDeSigno ds, string idForma)
        {
            if (ds && ds.formas != null)
            {
                for (int i = 0; i < ds.formas.Length; i++)
                {
                    if (ds.formas[i] != null && string.Equals(ds.formas[i].id, idForma, StringComparison.Ordinal) &&
                        !string.IsNullOrWhiteSpace(ds.formas[i].icono))
                        return ds.formas[i].icono;
                }
                if (ds.formas.Length > 0 && ds.formas[0] != null && !string.IsNullOrWhiteSpace(ds.formas[0].icono))
                    return ds.formas[0].icono;
            }
            return string.IsNullOrWhiteSpace(idForma) ? "vela" : idForma;
        }

        void AsegurarTarjetas(int necesarias)
        {
            while (tarjetasMiniatura.Count < necesarias)
            {
                var go = new GameObject("Miniatura_" + (tarjetasMiniatura.Count + 1));
                go.transform.SetParent(filaMiniaturas.transform, false);
                var rt = go.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(138f, 104f);
                var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
                le.minWidth = le.preferredWidth = 138f;
                le.minHeight = le.preferredHeight = 104f;
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                tarjetasMiniatura.Add(img);
            }
        }

        void ConstruirInterfaz()
        {
            if (lienzo) return;

            var go = new GameObject("CierreDeBarrio");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 65;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            grupo = go.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = true;
            grupo.interactable = true;

            var veloGo = new GameObject("VeloCierre");
            veloGo.transform.SetParent(go.transform, false);
            var rtVelo = veloGo.AddComponent<RectTransform>();
            rtVelo.anchorMin = Vector2.zero;
            rtVelo.anchorMax = Vector2.one;
            rtVelo.offsetMin = Vector2.zero;
            rtVelo.offsetMax = Vector2.zero;
            veloFondo = veloGo.AddComponent<UnityEngine.UI.Image>();
            veloFondo.raycastTarget = true;

            GameObject hojaGo = EstiloPapelTinta.CrearHoja(go.transform, "HojaCierre", new Vector2(1080f, 480f));
            hoja = hojaGo.GetComponent<UnityEngine.UI.Image>();
            rectHoja = hojaGo.GetComponent<RectTransform>();
            rectHoja.anchorMin = rectHoja.anchorMax = new Vector2(0.5f, 0.5f);
            rectHoja.anchoredPosition = Vector2.zero;

            var vl = hojaGo.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(64, 64, 42, 36);
            vl.spacing = 20f;
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            var fitter = hojaGo.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            textoBarrio = CrearTextoAutoAlto(hojaGo.transform, "NombreBarrioCierre", 24, RolTexto.Secundario, FontStyle.Bold);
            EstiloPapelTinta.CrearSeparador(hojaGo.transform);
            textoFrase = CrearTextoAutoAlto(hojaGo.transform, "FraseCierre", 32, RolTexto.Cabecera, FontStyle.Bold);

            filaMiniaturas = new GameObject("MiniaturasCierre");
            filaMiniaturas.transform.SetParent(hojaGo.transform, false);
            var leMinis = filaMiniaturas.AddComponent<UnityEngine.UI.LayoutElement>();
            leMinis.minHeight = leMinis.preferredHeight = 112f;
            var hlMinis = filaMiniaturas.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlMinis.spacing = 24f;
            hlMinis.childAlignment = TextAnchor.MiddleCenter;
            hlMinis.childControlWidth = false;
            hlMinis.childControlHeight = false;
            hlMinis.childForceExpandWidth = false;
            hlMinis.childForceExpandHeight = false;

            textoHallazgos = CrearTextoAutoAlto(hojaGo.transform, "HallazgosCierre", 24, RolTexto.Secundario, FontStyle.Normal);
            textoHallazgos.gameObject.SetActive(false);

            EstiloPapelTinta.CrearSeparador(hojaGo.transform);
            textoAviso = CrearTextoAutoAlto(hojaGo.transform, "AvisoCierre", 24, RolTexto.Secundario, FontStyle.Normal);

            go.SetActive(false);
        }

        static UnityEngine.UI.Text CrearTextoAutoAlto(
            Transform padre, string nombre, int tamanoBase, RolTexto rol, FontStyle estilo)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<RectTransform>();
            var txt = go.AddComponent<UnityEngine.UI.Text>();
            txt.font = EstiloPapelTinta.Fuente;
            txt.fontStyle = estilo;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            go.AddComponent<TextoAdaptable>().Configurar(txt, tamanoBase, rol, colorPropio: false, altoBase: 0f);
            return txt;
        }
    }
}
