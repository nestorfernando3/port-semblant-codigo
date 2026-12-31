using System.Collections.Generic;
using PortSemblant.Comun;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Enseña a jugar dentro de la partida con una tira de papel, un círculo de tinta que señala adónde ir
    /// y una línea de muestra sobre el primer letrero. Lee el estado real del juego en cada fotograma: si el jugador
    /// se adelanta o deshace algo, la guía cambia con él. Explica cada verbo hasta que se rehace un signo con ese verbo.
    /// </summary>
    public sealed class GuiaInicial : MonoBehaviour
    {
        public enum Paso
        {
            Ninguno, Caminar, Acercarse, Encuadrar, Cosa, Persona, Forma, Soltar,
            Rastro, Partes, Nombres, Dudar, Apartarse, Debil, Absorcion, Aviso,
            Saltar, Mancha, AccionBarrio,
        }

        const int PasosDelPrimerSigno = 7;
        const float EsperaSiHayAtasco = 25f;
        public const int BitGuiaSalto = 1 << 5;
        public const int BitGuiaMancha = 1 << 6;
        public const int BitAccionBeber = 1 << 7;
        public const int BitAccionEnmarcar = 1 << 8;
        public const int BitAccionInvitar = 1 << 9;
        public const int BitAccionSoltar = 1 << 10;

        /// <summary>Las pruebas automatizadas la dejan apagada salvo cuando comprueban la propia guía.</summary>
        public static bool ActivarEnPruebas { get; set; }

        GestorDeMundo gestor;
        Canvas lienzo;
        CanvasGroup grupoTira;
        RectTransform tira;
        UnityEngine.UI.Image hojaTira;
        UnityEngine.UI.Text textoPrincipal;
        UnityEngine.UI.Text textoSecundario;
        RectTransform circulo;
        RectTransform lineaPapel;
        RectTransform lineaTinta;
        RectTransform punta;
        readonly List<RectTransform> aros = new();
        readonly HashSet<object> ocultarPorAyudaExterna = new();

        bool usaMando;
        bool tiraArriba;
        Vector3 origenCaminar;
        bool origenFijado;
        string claveAviso;
        float finAviso;
        string claveAvisoAccionBarrio;
        float finAvisoAccionBarrio;
        int huellaDeEstado;
        float instanteCambio;
        SignoEnEscena signoPrevio;
        readonly RaycastHit[] impactosSalto = new RaycastHit[8];
        int revisionControles;
        bool textoCacheValido;
        Paso cachePaso;
        bool cacheUsaMando;
        bool cacheAltoContraste;
        float cacheEscalaTexto;
        IdiomaJuego cacheIdioma;
        bool cacheAlternarTrazado;
        bool cacheManchaUnToque;
        bool cachePrimeraVez;
        Falta cacheFaltas;
        string cacheClaveAviso;
        string cacheClaveAvisoAccion;
        int cacheRevisionControles;

        Camera camCache;
        SignoEncuadrable ultimoEncuadrableGuia;
        SignoEnEscena ultimoSignoCercanoGuia;
        SignoEnEscena destinoFrame;
        int fotogramaDestino = -1;
        bool saltoCacheValido;
        bool ultimoObstaculoSaltable;
        float proxComprobacionSalto;
        Vector3 ultimaPosSalto;
        Vector3 ultimoFrenteSalto;
        bool tiraPosicionAplicada;
        bool ultimaTiraArriba;
        Vector2 ultimaPosCirculo = new(float.NaN, float.NaN);
        float ultimoTamCirculo = -1f;

        public Paso PasoActual { get; private set; }
        public bool Visible => lienzo && lienzo.gameObject.activeSelf;
        public string TextoVisible => Visible ? textoPrincipal.text : string.Empty;
        public UnityEngine.UI.Text TextoPrincipal => textoPrincipal;
        public UnityEngine.UI.Text TextoSecundario => textoSecundario;
        public RectTransform Tira => tira;

        public void Preparar(GestorDeMundo g)
        {
            Desconectar();
            gestor = g;
            camCache = g && g.Camara ? g.Camara.GetComponent<Camera>() : null;
            gestor.AlSignoRehecho += AlRehacer;
            gestor.AlAbrirSalida += AlAbrirSalida;
            gestor.AlCambiarDeMundo += AlCambiarDeMundo;
            gestor.AlEjecutarAccionDeLinea += AlEjecutarAccionDeLinea;
            if (gestor.Movimiento)
            {
                gestor.Movimiento.AlSaltar += AlSaltarFigura;
                if (gestor.Movimiento.Mancha) gestor.Movimiento.Mancha.AlEntrarEnMancha += AlEntrarEnMancha;
            }
            ConstruirInterfaz();
            lienzo.gameObject.SetActive(false);
        }

        void OnDestroy() => Desconectar();

        void Desconectar()
        {
            if (!gestor) return;
            gestor.AlSignoRehecho -= AlRehacer;
            gestor.AlAbrirSalida -= AlAbrirSalida;
            gestor.AlCambiarDeMundo -= AlCambiarDeMundo;
            gestor.AlEjecutarAccionDeLinea -= AlEjecutarAccionDeLinea;
            if (gestor.Movimiento)
            {
                gestor.Movimiento.AlSaltar -= AlSaltarFigura;
                if (gestor.Movimiento.Mancha) gestor.Movimiento.Mancha.AlEntrarEnMancha -= AlEntrarEnMancha;
            }
        }

        public static int BitDeAccionDeLinea(AccionDeLinea accion) => accion switch
        {
            AccionDeLinea.Beber => BitAccionBeber,
            AccionDeLinea.Enmarcar => BitAccionEnmarcar,
            AccionDeLinea.Invitar => BitAccionInvitar,
            AccionDeLinea.Soltar => BitAccionSoltar,
            _ => 0,
        };

        public static string ClaveAvisoAccionDeLinea(AccionDeLinea accion) => accion switch
        {
            AccionDeLinea.Beber => "barrio.aviso.accion_aprendida.2",
            AccionDeLinea.Enmarcar => "barrio.aviso.accion_aprendida.3",
            AccionDeLinea.Invitar => "barrio.aviso.accion_aprendida.4",
            AccionDeLinea.Soltar => "barrio.aviso.accion_aprendida.5",
            _ => string.Empty,
        };

        /// <summary>
        /// Muestra una sola vez el aviso discreto de papel cuando el jugador descubre la acción nueva de un barrio (2 a 5).
        /// No aparece si la guía está apagada, si la acción ya se ejecutó antes o si la clave aún no existe en los textos.
        /// </summary>
        public bool MostrarAvisoAccionDeBarrio(AccionDeLinea accion, float segundos = 7f)
        {
            if (!OpcionesDelJuego.Guia) return false;
            int bit = BitDeAccionDeLinea(accion);
            if (bit == 0 || (OpcionesDelJuego.GuiaAprendido & bit) != 0) return false;
            string clave = ClaveAvisoAccionDeLinea(accion);
            if (string.IsNullOrEmpty(clave) || TextosDelJuego.Obtener(clave) == clave) return false;

            claveAvisoAccionBarrio = clave;
            finAvisoAccionBarrio = Time.time + Mathf.Clamp(segundos, 1.5f, 12f);
            textoCacheValido = false;
            return true;
        }

        /// <summary>Permite a una hoja de ayuda externa (como InterfazAyudaMercado) silenciar temporalmente la tira inferior para evitar solapamientos.</summary>
        public void SolicitarOcultarPorAyudaExterna(object dueno, bool ocultar)
        {
            if (dueno == null) return;
            if (ocultar) ocultarPorAyudaExterna.Add(dueno);
            else ocultarPorAyudaExterna.Remove(dueno);
        }

        void AlEjecutarAccionDeLinea(AccionDeLinea accion, Vector3 _)
        {
            int bit = BitDeAccionDeLinea(accion);
            if (bit == 0) return;
            OpcionesDelJuego.FijarGuiaAprendido(OpcionesDelJuego.GuiaAprendido | bit);
            if (string.Equals(claveAvisoAccionBarrio, ClaveAvisoAccionDeLinea(accion), System.StringComparison.Ordinal))
            {
                claveAvisoAccionBarrio = null;
                finAvisoAccionBarrio = 0f;
            }
        }

        void AlSaltarFigura() =>
            OpcionesDelJuego.FijarGuiaAprendido(OpcionesDelJuego.GuiaAprendido | BitGuiaSalto);

        void AlEntrarEnMancha(CaminoDeTinta _) =>
            OpcionesDelJuego.FijarGuiaAprendido(OpcionesDelJuego.GuiaAprendido | BitGuiaMancha);

        void AlRehacer(SignoEnEscena signo, ResultadoDeSoltar _)
        {
            if (!signo || !signo.Datos) return;
            // Si el signo se resolvió desde la calle en un barrio con objetivo propio (sin pasar por cuadro quieto),
            // no marcar aprendido el encuadre/trazado para que un barrio posterior con cuadro quieto siga enseñándolo.
            bool resueltoFueraDeCuadroEnBarrio = SilenciadaPorTarjetaDeBarrio
                && (!gestor.Camara || !gestor.Camara.EstaEncuadrando);
            if (resueltoFueraDeCuadroEnBarrio) return;

            bool primero = (OpcionesDelJuego.GuiaAprendido & 1) == 0;
            // Si el archivo de opciones nace aquí, conserva el modo de trazar que ya tenía la partida.
            if (!OpcionesDelJuego.Almacen.ExisteArchivo)
                OpcionesDelJuego.FijarAlternarTrazado(gestor.Controlador.AlternarTrazado, guardar: false);
            OpcionesDelJuego.FijarGuiaAprendido(OpcionesDelJuego.GuiaAprendido | MascaraDeVerbos(signo.Datos) | 1);
            // Si este mismo signo abre la puerta, ese aviso llega antes y vale más que el del letrero.
            if (primero && Time.time >= finAviso) MostrarAviso("guia.rehecho", 10f);
        }

        void AlAbrirSalida()
        {
            if (SilenciadaPorTarjetaDeBarrio) return;
            MostrarAviso("guia.salida", 9f);
        }

        void AlCambiarDeMundo(DatosDeMundo _)
        {
            claveAviso = null;
            finAviso = 0f;
            origenFijado = false;
            signoPrevio = null;
            ultimoEncuadrableGuia = null;
            ultimoSignoCercanoGuia = null;
            destinoFrame = null;
            fotogramaDestino = -1;
            saltoCacheValido = false;
        }

        void MostrarAviso(string clave, float segundos)
        {
            claveAviso = clave;
            finAviso = Time.time + segundos;
        }

        static int MascaraDeVerbos(DatosDeSigno datos)
        {
            int mascara = 0;
            for (int v = 0; v <= (int)VerboDelSigno.Dudar; v++)
                if (datos.PideVerbo((VerboDelSigno)v)) mascara |= 1 << v;
            return mascara;
        }

        void LateUpdate()
        {
            if (!gestor || !lienzo) return;
            if (!PuedeMostrarse())
            {
                PasoActual = Paso.Ninguno;
                if (lienzo.gameObject.activeSelf) lienzo.gameObject.SetActive(false);
                return;
            }
            usaMando = EtiquetasDeGuia.DetectarMando(usaMando);
            PasoActual = CalcularPaso();
            bool visible = PasoActual != Paso.Ninguno;
            if (lienzo.gameObject.activeSelf != visible) lienzo.gameObject.SetActive(visible);
            if (!visible) return;
            Pintar();
        }

        bool PuedeMostrarse()
        {
            if (!OpcionesDelJuego.Guia || !gestor.Listo || gestor.EnTransicionDeMundo) return false;
            if (MedirAplicacion.EstaActivo) return false;
            if (!ActivarEnPruebas && MenuDePartida.EsEjecucionDePruebasAutomatizadas()) return false;
            if (gestor.Vinetas && gestor.Vinetas.Activa) return false;
            if (gestor.CierreDeBarrio && gestor.CierreDeBarrio.Visible) return false;
            if (gestor.SueloSeguro && gestor.SueloSeguro.EstaRescatando) return false;
            if (gestor.Camara && gestor.Camara.EnPlanoBreve) return false;
            if (gestor.AyudaDeBarrio && gestor.AyudaDeBarrio.Visible) return false;
            if (ocultarPorAyudaExterna.Count > 0) return false;
            if (gestor.Menu && (gestor.Menu.Abierto || gestor.Menu.EnSecuenciaFinal))
            {
                origenFijado = false;
                return false;
            }
            return true;
        }

        bool SilenciadaPorTarjetaDeBarrio =>
            gestor.TarjetaObjetivo && gestor.TarjetaObjetivo.HayObjetivoPropioEnEscena;

        Paso CalcularPaso()
        {
            ControladorDeGramatica ctrl = gestor.Controlador;
            if (!ctrl || !gestor.Camara) return Paso.Ninguno;

            // Avisos breves de salto, mancha y acción nueva de barrio (una sola vez, también en barrios con tarjeta propia).
            if (!gestor.Camara.EstaEncuadrando && !ctrl.EstaEsperandoApartarse && gestor.Movimiento)
            {
                ManchaDeTinta m = gestor.Movimiento.Mancha;
                if (m && !m.EstaActiva && m.CaminoCercano && (OpcionesDelJuego.GuiaAprendido & BitGuiaMancha) == 0)
                    return Paso.Mancha;
                if ((OpcionesDelJuego.GuiaAprendido & BitGuiaSalto) == 0 && HayObstaculoSaltableDelante())
                    return Paso.Saltar;
                if (Time.time < finAvisoAccionBarrio && !string.IsNullOrEmpty(claveAvisoAccionBarrio))
                    return Paso.AccionBarrio;
            }

            if (SilenciadaPorTarjetaDeBarrio) return Paso.Ninguno;

            if (ctrl.EstaEsperandoApartarse) return Paso.Apartarse;
            if (gestor.Camara.EstaEncuadrando) return ctrl.SignoActivo ? PasoEnElCuadro(ctrl) : Paso.Ninguno;

            signoPrevio = null;
            if (Time.time < finAviso) return Paso.Aviso;
            if ((OpcionesDelJuego.GuiaAprendido & 1) != 0) return Paso.Ninguno;

            // En barrios 2 a 5 que aún conserven encuadre quieto, muestra cómo encuadrar al acercarse si aún no se encuadró nunca.
            if (gestor.IndiceMundoActivo != 0)
            {
                if (gestor.Camara.EntradaManualEncuadreDesactivada) return Paso.Ninguno;
                SignoEnEscena cercanoBarrio = ObtenerSignoCercano();
                if (cercanoBarrio && !cercanoBarrio.EstaRehecho)
                    return Paso.Encuadrar;
                return Paso.Ninguno;
            }

            SignoEnEscena destino = SignoDestino();
            destinoFrame = destino;
            fotogramaDestino = Time.frameCount;
            if (!destino || !gestor.Figura) return Paso.Ninguno;
            Vector3 figura = gestor.Figura.transform.position;
            if (!origenFijado)
            {
                origenFijado = true;
                origenCaminar = figura;
            }
            SignoEnEscena cercano = ObtenerSignoCercano();
            if (cercano && !cercano.EstaRehecho)
                return Paso.Encuadrar;
            return (figura - origenCaminar).sqrMagnitude < 9f && figura.z < -48f ? Paso.Caminar : Paso.Acercarse;
        }

        Paso PasoEnElCuadro(ControladorDeGramatica ctrl)
        {
            if (ctrl.AbsorcionVisible) return ctrl.UltimasFaltas == Falta.Ninguna ? Paso.Ninguno : Paso.Absorcion;

            SignoEnEscena signo = ctrl.SignoActivo;
            DatosDeSigno datos = signo.Datos;
            GramaticaDelSigno gramatica = gestor.Gramatica;

            // Los verbos ya aprendidos no se repiten, salvo que pase un rato sin que nada cambie en el cuadro.
            int estado = gramatica.Vinculos.Count * 31 + (int)gramatica.Paso * 7 + (gramatica.TieneExtremoAbierto ? 3 : 0);
            if (signo != signoPrevio || estado != huellaDeEstado)
            {
                signoPrevio = signo;
                huellaDeEstado = estado;
                instanteCambio = Time.time;
            }
            bool aprendido = (MascaraDeVerbos(datos) & ~OpcionesDelJuego.GuiaAprendido) == 0;
            if (aprendido && Time.time - instanteCambio < EsperaSiHayAtasco) return Paso.Ninguno;

            bool dudar = datos.PideVerbo(VerboDelSigno.Dudar);
            if (datos.PideVerbo(VerboDelSigno.Rastrear) && datos.ordenHuellas.Length > 0 && !gramatica.RastroCompleto)
                return Paso.Rastro;
            if (datos.PideVerbo(VerboDelSigno.Desmontar) && gramatica.PartesUnidasActuales().Count < datos.minimoPartes)
                return Paso.Partes;
            if (datos.PideVerbo(VerboDelSigno.Disputar) && gramatica.NombresRespaldadosActuales().Count < datos.minimoNombresRespaldados)
                return Paso.Nombres;

            gramatica.EvaluarVinculosActuales(out Cosa cosa, out Persona persona);
            bool soloDistinguir = MascaraDeVerbos(datos) == 1;
            if (cosa == null && (soloDistinguir || datos.requiereCosa)) return Paso.Cosa;
            if (dudar)
            {
                if (!gramatica.TieneExtremoAbierto || gramatica.TienePersonaAtadaEnDudarActual()) return Paso.Dudar;
            }
            else if (persona == null) return Paso.Persona;

            if (gramatica.Firmeza == FirmezaDelVinculo.Debil) return Paso.Debil;
            return gramatica.Paso == PasoDelSigno.Proponer ? Paso.Soltar : Paso.Forma;
        }

        /// <summary>Detecta un obstáculo bajo (caja o bordillo de 0,25 a 0,85 m) justo delante y con hueco arriba.</summary>
        bool HayObstaculoSaltableDelante()
        {
            if (!gestor.Figura || !gestor.Movimiento || gestor.Movimiento.EstaEnElAire)
            {
                saltoCacheValido = false;
                return false;
            }
            Transform tf = gestor.Figura.transform;
            Vector3 pos = tf.position;
            Vector3 frente = tf.forward;
            if (saltoCacheValido && Time.time < proxComprobacionSalto &&
                (pos - ultimaPosSalto).sqrMagnitude <= 0.0025f &&
                Vector3.Dot(frente, ultimoFrenteSalto) >= 0.996f)
            {
                return ultimoObstaculoSaltable;
            }

            ultimaPosSalto = pos;
            ultimoFrenteSalto = frente;
            proxComprobacionSalto = Time.time + 0.12f;
            saltoCacheValido = true;

            Vector3 origenBajo = pos + Vector3.up * 0.36f;
            int n = Physics.RaycastNonAlloc(origenBajo, frente, impactosSalto, 1.35f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore);
            Collider obstaculo = null;
            float menor = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = impactosSalto[i];
                if (h.distance >= menor) continue;
                if (!h.collider || h.collider.isTrigger) continue;
                if (h.collider.transform.IsChildOf(tf)) continue;
                if (h.collider.GetComponentInParent<HabitanteEnEscena>()) continue;
                if (h.collider.GetComponentInParent<SignoEnEscena>()) continue;
                menor = h.distance;
                obstaculo = h.collider;
            }
            if (!obstaculo)
            {
                ultimoObstaculoSaltable = false;
                return false;
            }

            float alturaRel = obstaculo.bounds.max.y - pos.y;
            if (alturaRel < 0.24f || alturaRel > 0.86f)
            {
                ultimoObstaculoSaltable = false;
                return false;
            }
            // Comprueba que por encima del obstáculo está despejado para poder saltarlo.
            Vector3 origenAlto = pos + Vector3.up * (alturaRel + 0.55f);
            ultimoObstaculoSaltable = !Physics.Raycast(origenAlto, frente, menor + 0.65f, OclusionCamara.MascaraPorDefecto, QueryTriggerInteraction.Ignore);
            return ultimoObstaculoSaltable;
        }

        Camera ObtenerCamara()
        {
            if (camCache) return camCache;
            if (gestor && gestor.Camara) camCache = gestor.Camara.GetComponent<Camera>();
            return camCache;
        }

        SignoEnEscena ObtenerSignoCercano()
        {
            SignoEncuadrable enc = gestor && gestor.Camara ? gestor.Camara.SignoCercano : null;
            if (enc != ultimoEncuadrableGuia)
            {
                ultimoEncuadrableGuia = enc;
                ultimoSignoCercanoGuia = enc ? enc.GetComponent<SignoEnEscena>() : null;
            }
            return ultimoSignoCercanoGuia;
        }

        /// <summary>El umbral del mundo es la primera lección; después, el letrero sin rehacer más cercano.</summary>
        SignoEnEscena SignoDestino()
        {
            SignoEnEscena mejor = null;
            float menor = float.PositiveInfinity;
            Vector3 figura = gestor.Figura ? gestor.Figura.transform.position : Vector3.zero;
            foreach (SignoEnEscena s in gestor.SignosEnEscena.Values)
            {
                if (!s || s.EstaRehecho || !s.Datos || !s.Encuadrable) continue;
                if (s.Datos.esUmbral) return s;
                float d = s.Encuadrable.DistanciaHorizontal(figura);
                if (d < menor) { menor = d; mejor = s; }
            }
            return mejor;
        }

        void Pintar()
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            float escala = OpcionesDelJuego.EscalaTexto;
            IdiomaJuego idioma = TextosDelJuego.IdiomaActual;
            bool alternar = OpcionesDelJuego.AlternarTrazado;
            bool manchaUnToque = OpcionesDelJuego.SubirManchaUnToque;
            bool primeraVez = (OpcionesDelJuego.GuiaAprendido & 1) == 0;
            Falta faltas = gestor.Controlador ? gestor.Controlador.UltimasFaltas : Falta.Ninguna;

            bool cambioTexto = !textoCacheValido
                || PasoActual != cachePaso
                || usaMando != cacheUsaMando
                || alto != cacheAltoContraste
                || !Mathf.Approximately(escala, cacheEscalaTexto)
                || idioma != cacheIdioma
                || alternar != cacheAlternarTrazado
                || manchaUnToque != cacheManchaUnToque
                || primeraVez != cachePrimeraVez
                || faltas != cacheFaltas
                || revisionControles != cacheRevisionControles
                || (PasoActual == Paso.Aviso && !string.Equals(claveAviso, cacheClaveAviso, System.StringComparison.Ordinal))
                || (PasoActual == Paso.AccionBarrio && !string.Equals(claveAvisoAccionBarrio, cacheClaveAvisoAccion, System.StringComparison.Ordinal));

            if (cambioTexto)
            {
                textoCacheValido = true;
                cachePaso = PasoActual;
                cacheUsaMando = usaMando;
                cacheAltoContraste = alto;
                cacheEscalaTexto = escala;
                cacheIdioma = idioma;
                cacheAlternarTrazado = alternar;
                cacheManchaUnToque = manchaUnToque;
                cachePrimeraVez = primeraVez;
                cacheFaltas = faltas;
                cacheClaveAviso = claveAviso;
                cacheClaveAvisoAccion = claveAvisoAccionBarrio;
                cacheRevisionControles = revisionControles;

                hojaTira.color = EstiloPapelTinta.PapelBase(alto);

                string mover = Tecla(EtiquetasDeGuia.Mover(usaMando));
                string encuadrar = Tecla(EtiquetasDeGuia.De(AccionControl.Encuadrar, usaMando));
                string trazarMando = Tecla(EtiquetasDeGuia.De(AccionControl.Trazar, true));
                string trazarTeclado = Tecla(EtiquetasDeGuia.De(AccionControl.Trazar, false));
                string saltar = Tecla(EtiquetasDeGuia.De(AccionControl.Saltar, usaMando));
                string mancha = Tecla(EtiquetasDeGuia.De(AccionControl.HacerseMancha, usaMando));
                textoPrincipal.text = PasoActual switch
                {
                    Paso.Caminar => TextosDelJuego.Formatear("guia.caminar", mover),
                    Paso.Acercarse => TextosDelJuego.Obtener("guia.acercarse"),
                    Paso.Encuadrar => TextosDelJuego.Formatear(usaMando ? "guia.encuadrar.mando" : "guia.encuadrar", encuadrar),
                    Paso.Cosa => ResolverTextoCosa(usaMando, alternar, trazarTeclado, trazarMando),
                    Paso.Persona => TextosDelJuego.Obtener("guia.persona"),
                    Paso.Forma => TextosDelJuego.Obtener("guia.forma"),
                    Paso.Soltar => TextosDelJuego.Formatear("guia.soltar", mover),
                    Paso.Rastro => TextosDelJuego.Obtener("guia.rastro"),
                    Paso.Partes => TextosDelJuego.Obtener("guia.partes"),
                    Paso.Nombres => TextosDelJuego.Obtener("guia.nombres"),
                    Paso.Dudar => TextosDelJuego.Obtener("guia.dudar"),
                    Paso.Apartarse => TextosDelJuego.Formatear("guia.apartarse", mover),
                    Paso.Debil => TextosDelJuego.Obtener("guia.debil"),
                    Paso.Absorcion => TextosDelJuego.Obtener(ClaveDeFalta(faltas)),
                    Paso.Saltar => TextosDelJuego.Formatear("guia.saltar", saltar),
                    Paso.Mancha => TextosDelJuego.Formatear(
                        manchaUnToque ? "guia.mancha.un_toque" : "guia.mancha", mancha),
                    Paso.AccionBarrio => TextosDelJuego.Obtener(claveAvisoAccionBarrio),
                    _ => TextosDelJuego.Obtener(claveAviso),
                };

                bool primeraVezMercado = primeraVez && gestor.IndiceMundoActivo == 0;
                int numero = (int)PasoActual;
                string pausa = EtiquetasDeGuia.De(AccionControl.Pausa, usaMando);
                textoSecundario.text = primeraVezMercado && numero <= PasosDelPrimerSigno
                    ? TextosDelJuego.Formatear("guia.paso", numero, PasosDelPrimerSigno, pausa)
                    : TextosDelJuego.Formatear("guia.aviso", pausa);

                float altoTira = Mathf.Round(112f * Mathf.Lerp(1f, escala, 1f));
                tira.sizeDelta = new Vector2(980f, altoTira);
            }

            ColocarTira();
            if (grupoTira.alpha < 1f)
                grupoTira.alpha = Mathf.MoveTowards(grupoTira.alpha, 1f, Time.unscaledDeltaTime * 4f);

            PintarCirculo();
            PintarMuestra(primeraVez);
        }

        static string ResolverTextoCosa(bool mando, bool alternar, string trazarTeclado, string trazarMando)
        {
            if (alternar)
            {
                string claveAlt = mando ? "guia.cosa.alternar.mando" : "guia.cosa.alternar";
                if (TextosDelJuego.Obtener(claveAlt) != claveAlt)
                    return TextosDelJuego.Formatear(claveAlt, mando ? trazarMando : trazarTeclado);
            }
            return mando
                ? TextosDelJuego.Formatear("guia.cosa.mando", trazarMando)
                : TextosDelJuego.Obtener("guia.cosa");
        }

        static string Tecla(string etiqueta) => EtiquetasDeGuia.Tecla(etiqueta);

        public static string ClaveDeFalta(Falta faltas) => faltas.FaltaPrincipal() switch
        {
            Falta.ExtremoAtado => "guia.falta.extremo",
            Falta.Huella => "guia.falta.huella",
            Falta.Parte => "guia.falta.parte",
            Falta.Respaldo => "guia.falta.respaldo",
            Falta.Cosa => "guia.falta.cosa",
            Falta.QuienLaUsa => "guia.falta.persona",
            _ => "guia.falta.forma",
        };

        /// <summary>La tira baja al pie y sube solo si allí taparía más puntos del cuadro que arriba.</summary>
        void ColocarTira()
        {
            SignoEnEscena signo = gestor.Camara.EstaEncuadrando ? gestor.Controlador.SignoActivo : null;
            int abajo = 0, arriba = 0;
            if (signo)
            {
                Camera cam = ObtenerCamara();
                if (cam)
                {
                    float franja = (tira.sizeDelta.y + 44f) * lienzo.scaleFactor;
                    float altoPantalla = cam.pixelHeight;
                    for (int i = 0; i < signo.Puntos.Count; i++)
                    {
                        PuntoDeElemento p = signo.Puntos[i];
                        if (!p || !gestor.Controlador.ObtenerPosicionEnPantalla(p.IdElemento, false, out Vector2 pos)) continue;
                        if (pos.y < franja) abajo++;
                        else if (pos.y > altoPantalla - franja) arriba++;
                    }
                }
            }
            tiraArriba = tiraArriba ? arriba <= abajo && abajo > 0 : arriba < abajo;
            if (!tiraPosicionAplicada || tiraArriba != ultimaTiraArriba)
            {
                tiraPosicionAplicada = true;
                ultimaTiraArriba = tiraArriba;
                float y = tiraArriba ? 1f : 0f;
                tira.anchorMin = tira.anchorMax = tira.pivot = new Vector2(0.5f, y);
                tira.anchoredPosition = new Vector2(0f, tiraArriba ? -24f : 24f);
            }
        }

        void PintarCirculo()
        {
            SignoEnEscena destino = null;
            if (PasoActual == Paso.Encuadrar && gestor.Camara.SignoCercano)
                destino = ObtenerSignoCercano();
            else if (PasoActual is Paso.Caminar or Paso.Acercarse or Paso.Encuadrar)
                destino = fotogramaDestino == Time.frameCount ? destinoFrame : SignoDestino();

            Camera cam = ObtenerCamara();
            PuntoDeElemento punto = destino && destino.Datos ? destino.BuscarPunto(destino.Datos.idSigno) : null;
            bool visible = punto && cam;
            if (circulo.gameObject.activeSelf != visible) circulo.gameObject.SetActive(visible);
            if (!visible) return;

            Vector3 v = cam.WorldToViewportPoint(punto.PosicionAnclaMundo);
            if (v.z < 0f) v = new Vector3(1f - v.x, 0f, 0f);
            Vector2 centro = new(Mathf.Clamp(v.x, 0.05f, 0.95f), Mathf.Clamp(v.y, 0.22f, 0.92f));
            Vector2 nuevaPos = EnLienzo(new Vector2(centro.x * cam.pixelWidth, centro.y * cam.pixelHeight));
            if ((nuevaPos - ultimaPosCirculo).sqrMagnitude > 0.01f)
            {
                ultimaPosCirculo = nuevaPos;
                circulo.anchoredPosition = nuevaPos;
            }
            float respira = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Sin(Time.unscaledTime * 3f);
            float tam = 92f + 10f * respira;
            if (!Mathf.Approximately(tam, ultimoTamCirculo))
            {
                ultimoTamCirculo = tam;
                circulo.sizeDelta = new Vector2(tam, tam);
            }
        }

        void PintarMuestra(bool primeraVez)
        {
            ControladorDeGramatica ctrl = gestor.Controlador;
            Vector2 a = default, b = default;
            bool hayLinea = primeraVez && !ctrl.EstaTrazando && (PasoActual is Paso.Cosa or Paso.Persona or Paso.Rastro) &&
                            ExtremosDeMuestra(ctrl, out a, out b);
            if (lineaPapel.gameObject.activeSelf != hayLinea) lineaPapel.gameObject.SetActive(hayLinea);
            if (lineaTinta.gameObject.activeSelf != hayLinea) lineaTinta.gameObject.SetActive(hayLinea);
            if (punta.gameObject.activeSelf != hayLinea) punta.gameObject.SetActive(hayLinea);
            if (hayLinea)
            {
                a = EnLienzo(a);
                b = EnLienzo(b);
                float t = OpcionesDelJuego.ReducirMovimiento
                    ? 1f
                    : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Time.unscaledTime % 2.4f / 1.5f));
                Vector2 fin = Vector2.Lerp(a, b, t);
                Tender(lineaPapel, a, fin, 13f);
                Tender(lineaTinta, a, fin, 6f);
                punta.anchoredPosition = fin;
            }

            // Un aro al pie de cada dibujo que se puede elegir, sin taparlo.
            int usados = 0;
            if (PasoActual == Paso.Forma && ctrl.SignoActivo.Datos.formas != null)
            {
                float respira = OpcionesDelJuego.ReducirMovimiento ? 0f : Mathf.Sin(Time.unscaledTime * 3f);
                FormaDato[] formas = ctrl.SignoActivo.Datos.formas;
                for (int i = 0; i < formas.Length; i++)
                {
                    if (!ctrl.ObtenerPosicionEnPantalla(formas[i].id, true, out Vector2 pos)) continue;
                    if (usados == aros.Count) aros.Add(CrearImagen("AroDeDibujo", SpriteAro()));
                    if (!aros[usados].gameObject.activeSelf) aros[usados].gameObject.SetActive(true);
                    aros[usados].anchoredPosition = EnLienzo(pos) + new Vector2(0f, -66f);
                    float tamAro = 50f + 6f * respira;
                    aros[usados].sizeDelta = new Vector2(tamAro, tamAro);
                    usados++;
                }
            }
            for (int i = usados; i < aros.Count; i++)
                if (aros[i].gameObject.activeSelf) aros[i].gameObject.SetActive(false);
        }

        /// <summary>Muestra un uso verdadero del primer signo (o la primera huella en Rastrear); si ya hay una cosa unida, sigue desde ella.</summary>
        bool ExtremosDeMuestra(ControladorDeGramatica ctrl, out Vector2 a, out Vector2 b)
        {
            a = b = default;
            DatosDeSigno datos = ctrl.SignoActivo.Datos;
            if (PasoActual == Paso.Rastro && datos.ordenHuellas is { Length: > 0 })
                return ctrl.ObtenerPosicionEnPantalla(datos.idSigno, false, out a) &&
                       ctrl.ObtenerPosicionEnPantalla(datos.ordenHuellas[0], false, out b);
            if (datos.usos.Length == 0) return false;
            UsoDato uso = datos.usos[0];
            gestor.Gramatica.EvaluarVinculosActuales(out Cosa cosa, out _);
            if (cosa != null)
                foreach (UsoDato u in datos.usos)
                    if (u.idCosa == cosa.Id) { uso = u; break; }

            string desde = PasoActual == Paso.Cosa ? datos.idSigno : uso.idCosa;
            string hasta = PasoActual == Paso.Cosa ? uso.idCosa : uso.idPersona;
            return ctrl.ObtenerPosicionEnPantalla(desde, false, out a) && ctrl.ObtenerPosicionEnPantalla(hasta, false, out b);
        }

        Vector2 EnLienzo(Vector2 pixeles) => pixeles / Mathf.Max(0.01f, lienzo.scaleFactor);

        static void Tender(RectTransform rt, Vector2 a, Vector2 b, float grosor)
        {
            Vector2 d = b - a;
            rt.anchoredPosition = (a + b) * 0.5f;
            rt.sizeDelta = new Vector2(d.magnitude + grosor, grosor);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        void ConstruirInterfaz()
        {
            if (lienzo) return;
            var go = new GameObject("GuiaInicial");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 45;
            var escala = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            escala.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1600f, 900f);
            escala.matchWidthOrHeight = 0.5f;

            lineaPapel = CrearImagen("MuestraPapel", null, new Color(0.96f, 0.95f, 0.92f, 0.92f));
            lineaTinta = CrearImagen("MuestraTinta", null, new Color(0.09f, 0.09f, 0.11f, 1f));
            punta = CrearImagen("MuestraPunta", SpriteAro());
            punta.sizeDelta = new Vector2(46f, 46f);
            circulo = CrearImagen("CirculoDeDestino", SpriteAro());

            GameObject hoja = EstiloPapelTinta.CrearHoja(go.transform, "TiraDeGuia", new Vector2(980f, 112f));
            tira = hoja.GetComponent<RectTransform>();
            hojaTira = hoja.GetComponent<UnityEngine.UI.Image>();
            hojaTira.raycastTarget = false;
            grupoTira = hoja.AddComponent<CanvasGroup>();
            grupoTira.blocksRaycasts = false;
            grupoTira.interactable = false;

            textoPrincipal = EstiloPapelTinta.CrearTexto(hoja.transform, "TextoGuia", string.Empty, 27, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 64f);
            Anclar(textoPrincipal.rectTransform, 0.36f, 0.95f);
            textoSecundario = EstiloPapelTinta.CrearTexto(hoja.transform, "PasoGuia", string.Empty, 20, RolTexto.Secundario, FontStyle.Normal, TextAnchor.MiddleCenter, 28f);
            Anclar(textoSecundario.rectTransform, 0.08f, 0.36f);
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            OpcionesDelJuego.AlCambiar += RefrescarEstilo;
            OpcionesDelJuego.AlCambiarControles -= AlCambiarControles;
            OpcionesDelJuego.AlCambiarControles += AlCambiarControles;
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiar -= RefrescarEstilo;
            OpcionesDelJuego.AlCambiarControles -= AlCambiarControles;
        }

        void OnEnable()
        {
            if (lienzo)
            {
                OpcionesDelJuego.AlCambiar += RefrescarEstilo;
                OpcionesDelJuego.AlCambiarControles += AlCambiarControles;
            }
        }

        void AlCambiarControles()
        {
            revisionControles++;
            textoCacheValido = false;
        }

        void RefrescarEstilo()
        {
            textoCacheValido = false;
            if (lienzo) EstiloPapelTinta.RefrescarTodoEn(lienzo.transform);
        }

        static void Anclar(RectTransform rt, float abajo, float arriba)
        {
            rt.anchorMin = new Vector2(0f, abajo);
            rt.anchorMax = new Vector2(1f, arriba);
            rt.offsetMin = new Vector2(36f, 0f);
            rt.offsetMax = new Vector2(-36f, 0f);
        }

        RectTransform CrearImagen(string nombre, Sprite sprite, Color? color = null)
        {
            var img = new GameObject(nombre).AddComponent<UnityEngine.UI.Image>();
            img.transform.SetParent(lienzo.transform, false);
            img.sprite = sprite;
            img.color = color ?? Color.white;
            img.raycastTarget = false;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            return rt;
        }

        static Sprite spriteAro;

        /// <summary>Círculo abierto de tinta con halo de papel: la marca de la figura, nunca el aro cerrado del simulacro.</summary>
        static Sprite SpriteAro()
        {
            if (spriteAro) return spriteAro;
            const int N = 256;
            var pix = new Color[N * N];
            Color tinta = new(0.09f, 0.09f, 0.11f, 1f);
            Color papel = new(0.96f, 0.95f, 0.92f, 1f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    Vector2 d = new Vector2(x - N * 0.5f + 0.5f, y - N * 0.5f + 0.5f) / (N * 0.5f);
                    float ang = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 28f, 360f);
                    float apertura = Mathf.Clamp01(Mathf.Min(ang - 8f, 352f - ang) / 10f);
                    // El pincel carga más tinta al empezar que al acabar.
                    float grosor = Mathf.Lerp(0.085f, 0.035f, ang / 360f) * apertura;
                    float dist = Mathf.Abs(d.magnitude - 0.80f + 0.012f * Mathf.Sin(ang * 0.07f));
                    float aTinta = apertura <= 0f ? 0f : Mathf.Clamp01((grosor - dist) * 90f);
                    float aPapel = apertura <= 0f ? 0f : Mathf.Clamp01((grosor + 0.055f - dist) * 60f) * 0.92f;
                    Color c = Color.Lerp(papel, tinta, aTinta);
                    c.a = Mathf.Max(aTinta, aPapel);
                    pix[y * N + x] = c;
                }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true)
            {
                name = "UI_AroDeGuia", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels(pix);
            tex.Apply();
            spriteAro = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            spriteAro.hideFlags = HideFlags.HideAndDontSave;
            return spriteAro;
        }
    }
}
