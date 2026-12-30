using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PortSemblant.Marco
{
    /// <summary>
    /// «Cómo se juega»: cuatro viñetas a tinta con una frase cada una y los controles vigentes.
    /// Se abre desde el título y desde la pausa, y permite repetir la guía de la partida.
    /// </summary>
    public sealed class PantallaAyuda
    {
        const int Vinetas = 4;

        readonly GameObject raiz;
        readonly UnityEngine.UI.Image hoja;
        readonly UnityEngine.UI.Text titulo;
        readonly UnityEngine.UI.Text[] frases = new UnityEngine.UI.Text[Vinetas];
        readonly UnityEngine.UI.RawImage[] dibujos = new UnityEngine.UI.RawImage[Vinetas];
        readonly UnityEngine.UI.Text controles;
        readonly UnityEngine.UI.Button btnVerInicio;
        readonly UnityEngine.UI.Text textoVerInicio;
        readonly UnityEngine.UI.Button btnGuia;
        readonly UnityEngine.UI.Text textoGuia;
        readonly UnityEngine.UI.Button btnVolver;
        readonly UnityEngine.UI.Text textoVolver;
        bool usaMando;

        public RectTransform Hoja => hoja ? hoja.rectTransform : null;
        public UnityEngine.UI.Button BotonVerInicio => btnVerInicio;
        public UnityEngine.UI.Button BotonRepetirGuia => btnGuia;
        public UnityEngine.UI.Button BotonVolver => btnVolver;

        public PantallaAyuda(Transform padre, Action volver, Action verInicio = null)
        {
            raiz = new GameObject("PantallaAyuda");
            raiz.transform.SetParent(padre, false);
            var rtRaiz = raiz.AddComponent<RectTransform>();
            rtRaiz.anchorMin = Vector2.zero;
            rtRaiz.anchorMax = Vector2.one;
            rtRaiz.offsetMin = Vector2.zero;
            rtRaiz.offsetMax = Vector2.zero;

            GameObject hojaGo = EstiloPapelTinta.CrearHoja(raiz.transform, "HojaAyuda", new Vector2(1240f, 864f));
            hoja = hojaGo.GetComponent<UnityEngine.UI.Image>();
            hoja.rectTransform.anchorMin = hoja.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            hoja.rectTransform.anchoredPosition = Vector2.zero;

            var vl = hojaGo.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(48, 48, 22, 20);
            vl.spacing = 6f;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            titulo = EstiloPapelTinta.CrearTexto(hojaGo.transform, "TituloAyuda", string.Empty, 34, RolTexto.Cabecera, FontStyle.Bold, TextAnchor.MiddleLeft, 44f);
            EstiloPapelTinta.CrearSeparador(hojaGo.transform);

            for (int i = 0; i < Vinetas; i++)
            {
                var fila = new GameObject("Vineta_" + (i + 1));
                fila.transform.SetParent(hojaGo.transform, false);
                fila.AddComponent<RectTransform>();
                var leFila = fila.AddComponent<UnityEngine.UI.LayoutElement>();
                leFila.minHeight = leFila.preferredHeight = 122f;
                var hl = fila.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                hl.spacing = 28f;
                hl.childAlignment = TextAnchor.MiddleLeft;
                hl.childControlWidth = true;
                hl.childControlHeight = true;
                hl.childForceExpandWidth = false;
                hl.childForceExpandHeight = true;

                var dibujo = new GameObject("Dibujo").AddComponent<UnityEngine.UI.RawImage>();
                dibujo.transform.SetParent(fila.transform, false);
                dibujos[i] = dibujo;
                dibujo.raycastTarget = false;
                var leDibujo = dibujo.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                leDibujo.minWidth = leDibujo.preferredWidth = 224f;

                frases[i] = EstiloPapelTinta.CrearTexto(fila.transform, "Frase", string.Empty, 25, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleLeft, 116f);
                frases[i].GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            }

            EstiloPapelTinta.CrearSeparador(hojaGo.transform);
            controles = EstiloPapelTinta.CrearTexto(hojaGo.transform, "ControlesAyuda", string.Empty, 24, RolTexto.Secundario, FontStyle.Normal, TextAnchor.MiddleLeft, 120f);

            var pie = new GameObject("PieAyuda");
            pie.transform.SetParent(hojaGo.transform, false);
            pie.AddComponent<RectTransform>();
            var lePie = pie.AddComponent<UnityEngine.UI.LayoutElement>();
            lePie.minHeight = lePie.preferredHeight = 62f;
            var hlPie = pie.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlPie.spacing = 20f;
            hlPie.childControlWidth = true;
            hlPie.childControlHeight = true;
            hlPie.childForceExpandWidth = true;
            hlPie.childForceExpandHeight = true;

            btnVerInicio = EstiloPapelTinta.CrearBoton(pie.transform, "BotonVerInicio", string.Empty, out textoVerInicio,
                () => verInicio?.Invoke(), alto: 54f, tamanoBase: 25, alineacion: TextAnchor.MiddleCenter);
            btnVerInicio.gameObject.SetActive(verInicio != null);

            btnGuia = EstiloPapelTinta.CrearBoton(pie.transform, "BotonRepetirGuia", string.Empty, out textoGuia, () =>
            {
                OpcionesDelJuego.FijarGuia(true);
                volver?.Invoke();
            }, alto: 54f, tamanoBase: 25, alineacion: TextAnchor.MiddleCenter);
            btnVolver = EstiloPapelTinta.CrearBoton(pie.transform, "BotonVolverAyuda", string.Empty, out textoVolver,
                () => volver?.Invoke(), alto: 54f, tamanoBase: 25, alineacion: TextAnchor.MiddleCenter);

            raiz.SetActive(false);
        }

        public void Mostrar()
        {
            raiz.SetActive(true);
            Refrescar();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(btnVolver.gameObject);
            EstiloPapelTinta.RefrescarTodoEn(raiz.transform);
        }

        public void Ocultar() => raiz.SetActive(false);

        public UnityEngine.UI.Selectable ObtenerControlInicial() => btnVolver;

        public void Refrescar()
        {
            if (hoja) hoja.color = EstiloPapelTinta.PapelBase(OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto);
            titulo.text = TextosDelJuego.Obtener("ayuda.titulo");
            for (int i = 0; i < Vinetas; i++)
            {
                dibujos[i].texture = LaminasDeCiudad.CargarDibujo("Ayuda", "ayuda_" + (i + 1));
                frases[i].text = TextosDelJuego.Obtener("ayuda.paso." + (i + 1));
            }

            usaMando = EtiquetasDeGuia.DetectarMando(usaMando);
            controles.text = TextosDelJuego.Formatear(
                usaMando ? "ayuda.controles.mando" : "ayuda.controles",
                EtiquetasDeGuia.Mover(usaMando),
                EtiquetasDeGuia.De(AccionControl.Encuadrar, usaMando),
                EtiquetasDeGuia.De(AccionControl.CancelarTrazo, usaMando),
                EtiquetasDeGuia.De(AccionControl.Pausa, usaMando),
                EtiquetasDeGuia.De(AccionControl.Saltar, usaMando),
                EtiquetasDeGuia.De(AccionControl.HacerseMancha, usaMando),
                EtiquetasDeGuia.De(AccionControl.SoltarDibujo, usaMando),
                EtiquetasDeGuia.CamaraTeclado(),
                EtiquetasDeGuia.De(AccionControl.Trazar, usaMando),
                EtiquetasDeGuia.De(AccionControl.SalirCuadro, usaMando));
            textoVerInicio.text = TextosDelJuego.Obtener("ayuda.ver_inicio");
            textoGuia.text = TextosDelJuego.Obtener("ayuda.repetir_guia");
            textoVolver.text = TextosDelJuego.Obtener("comun.volver");

            var activos = new System.Collections.Generic.List<UnityEngine.UI.Button>(3);
            if (btnVerInicio && btnVerInicio.gameObject.activeSelf) activos.Add(btnVerInicio);
            activos.Add(btnGuia);
            activos.Add(btnVolver);
            for (int i = 0; i < activos.Count; i++)
            {
                UnityEngine.UI.Navigation nav = activos[i].navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnLeft = nav.selectOnUp = activos[(i - 1 + activos.Count) % activos.Count];
                nav.selectOnRight = nav.selectOnDown = activos[(i + 1) % activos.Count];
                activos[i].navigation = nav;
            }
        }
    }

    /// <summary>Nombres de los controles vigentes, con las reasignaciones del jugador.</summary>
    public static class EtiquetasDeGuia
    {
        public static string De(AccionControl accion, bool mando) =>
            MapaDeControles.EtiquetaControl(OpcionesDelJuego.Controles.ObtenerRuta(
                accion, mando ? DispositivoControl.Mando : DispositivoControl.Teclado));

        public static string Mover(bool mando) => mando
            ? TextosDelJuego.Obtener("guia.palanca")
            : string.Join(" ",
                De(AccionControl.MoverArriba, false), De(AccionControl.MoverIzquierda, false),
                De(AccionControl.MoverAbajo, false), De(AccionControl.MoverDerecha, false));

        /// <summary>Teclas vigentes de cámara libre en teclado (H-19).</summary>
        public static string CamaraTeclado() => string.Join(" ",
            De(AccionControl.CamaraIzquierda, false), De(AccionControl.CamaraDerecha, false),
            De(AccionControl.CamaraArriba, false), De(AccionControl.CamaraAbajo, false));

        public static string Tecla(string etiqueta)
        {
            string hex = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto ? "#050508" : "#8A2036";
            return $"<b><color={hex}>{etiqueta}</color></b>";
        }

        /// <summary>Si quien juega usa el mando ahora mismo; sin señales nuevas conserva lo anterior.</summary>
        static bool ultimoUsoFueMando;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarUltimoUso() => ultimoUsoFueMando = false;

        /// <summary>
        /// Dice si lo último que se usó de verdad fue el mando. No mira la hora de la última lectura: un mando
        /// conectado envía datos sin que nadie lo toque y cambiaría las etiquetas de quien juega con teclado.
        /// </summary>
        public static bool DetectarMando(bool _ = false)
        {
            bool? uso = UsoDeEsteFotograma();
            if (uso.HasValue) ultimoUsoFueMando = uso.Value;
            return ultimoUsoFueMando;
        }

        static bool? UsoDeEsteFotograma()
        {
            UnityEngine.InputSystem.Gamepad mando = UnityEngine.InputSystem.Gamepad.current;
            if (mando == null) return false;
            if (mando.leftStick.ReadValue().sqrMagnitude > 0.15f || mando.rightStick.ReadValue().sqrMagnitude > 0.15f ||
                mando.dpad.ReadValue().sqrMagnitude > 0.1f ||
                mando.buttonSouth.isPressed || mando.buttonSouth.wasPressedThisFrame ||
                mando.buttonEast.isPressed || mando.buttonEast.wasPressedThisFrame ||
                mando.buttonWest.isPressed || mando.buttonWest.wasPressedThisFrame ||
                mando.buttonNorth.isPressed || mando.buttonNorth.wasPressedThisFrame ||
                mando.startButton.isPressed || mando.startButton.wasPressedThisFrame ||
                mando.selectButton.isPressed || mando.selectButton.wasPressedThisFrame ||
                mando.leftShoulder.isPressed || mando.leftShoulder.wasPressedThisFrame ||
                mando.rightShoulder.isPressed || mando.rightShoulder.wasPressedThisFrame ||
                mando.leftTrigger.ReadValue() > 0.25f || mando.rightTrigger.ReadValue() > 0.25f)
                return true;
            UnityEngine.InputSystem.Keyboard teclado = UnityEngine.InputSystem.Keyboard.current;
            UnityEngine.InputSystem.Mouse raton = UnityEngine.InputSystem.Mouse.current;
            if ((teclado != null && (teclado.anyKey.isPressed || teclado.anyKey.wasPressedThisFrame)) ||
                (raton != null && (raton.leftButton.isPressed || raton.rightButton.isPressed || raton.delta.ReadValue().sqrMagnitude > 4f)))
                return false;
            return null;
        }
    }
}
