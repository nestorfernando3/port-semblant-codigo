using System;
using System.Collections.Generic;
using PortSemblant.Comun;
using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Mundos
{
    /// <summary>
    /// Contrato mínimo del cuerpo visual de la Silueta en el Barrio Viejo.
    /// </summary>
    public interface ICuerpoEcoBarrio
    {
        Transform TransformCuerpo { get; }
        void ActualizarEstado(Vector3 posicion, float giroY, bool activa, bool chocada, bool copiando, float dt);
    }

    /// <summary>
    /// Escenografía viva en calle para el juego del Barrio Viejo («La que me copia»):
    /// placas del patio del Umbral, copias impresas de sobrecorrección (con láminas reales, nunca cajas sueltas),
    /// marca de pose del Taller, anillo de 4 tiempos del Carnaval con arcos autónomos de los vecinos,
    /// y el hilo abierto frente a la Casa de la Postal.
    /// Sin MeshColliders, sin luces puntuales Unity extra y sin asignaciones en caliente.
    /// </summary>
    public sealed class EscenografiaJuegoBarrioViejo : MonoBehaviour
    {
        // Coordenadas geográficas de las zonas en BarrioViejo.unity (coherentes con ConstruirMundo5.Signos.cs).
        public static readonly Vector3 EntradaRetornoPatio = new(-8.5f, 0.05f, 45.2f);
        public static readonly Vector3 CentroPatioUmbral = new(-13.5f, 0f, 49.5f);
        public static readonly Vector3 CentroPistaCarnaval = new(16.0f, 0.05f, 74.15f);
        public static readonly Vector3 CentroCartelCarnaval = new(16.0f, 2.42f, 75.60f);
        public static readonly Vector3 CentroPlazuelaTaller = new(-13.0f, 0f, 97.8f);
        public static readonly Vector3 CentroCartelTaller = new(-14.0f, 2.38f, 99.26f);
        public static readonly Vector3 CentroPortalCasa = new(8.0f, 0.05f, 121.8f);
        public static readonly Vector3 CentroCasaPostal = new(8.0f, 0f, 126.0f);

        static readonly (Vector3 a, Vector3 b)[] VariantesPatio =
        {
            (new Vector3(-16.2f, 0.05f, 48.2f), new Vector3(-11.4f, 0.05f, 50.2f)),
            (new Vector3(-10.2f, 0.05f, 47.4f), new Vector3(-15.4f, 0.05f, 50.2f)),
            (new Vector3(-13.8f, 0.05f, 46.2f), new Vector3(-11.0f, 0.05f, 50.6f)),
        };

        static readonly Vector3[] PosicionesPoseTaller =
        {
            new(-12.4f, 0.05f, 96.8f),
            new(-15.0f, 0.05f, 96.2f),
            new(-10.2f, 0.05f, 97.2f),
        };

        static readonly Vector3[] PosicionesPulsosCarnaval =
        {
            new(14.05f, 0.055f, 72.75f),
            new(15.30f, 0.055f, 71.90f),
            new(16.70f, 0.055f, 71.90f),
            new(17.95f, 0.055f, 72.75f),
        };

        [Header("Materiales pictóricos del barrio (inyectados por ConstruirMundo5)")]
        [SerializeField] Material matPapel;
        [SerializeField] Material matClaro;
        [SerializeField] Material matMedio;
        [SerializeField] Material matTinta;
        [SerializeField] Material matLuzFiesta;
        [SerializeField] Material matImpresoCarmin;
        [SerializeField] Material matImpresoMostaza;
        [SerializeField] Material matImpresoCrema;
        [SerializeField] Material matImpresoNegro;
        [SerializeField] Material matLaminaDanse;
        [SerializeField] Material matLaminaPassage;
        [SerializeField] Material matLaminaCarteMaison;
        [SerializeField] Material matLaminaMaison;

        Transform raizVisual;
        Material matLineaDinamica;
        readonly List<(MeshRenderer rend, Material original)> carasLaminaDinamicas = new();
        readonly Dictionary<(Material, IdiomaJuego), Material> copiasLaminaIdioma = new();
        static readonly int IdTexLamina = Shader.PropertyToID("_MainTex");

        // 1. Patio del Umbral.
        Transform placaA, placaB;
        MeshRenderer nucleoPlacaA, nucleoPlacaB;
        Transform barreraPostalB;
        LineRenderer lineaPatio;
        float pulsoBarreraPatio;

        // 2. Copias de sobrecorrección (Carnaval y Taller).
        readonly Transform[] copiasCarnaval = new Transform[LogicaJuegoBarrioViejo.MaximoCopiasSobrecorreccion];
        readonly Transform[] copiasTaller = new Transform[LogicaJuegoBarrioViejo.MaximoCopiasSobrecorreccion];

        // 3. Marco de pose del Taller.
        Transform marcoPoseTaller;
        float inclinacionMarcoPose;
        float relojTemblorChoque;

        // 4. Anillo de 4 tiempos del Carnaval y arcos autónomos de los 3 vecinos.
        readonly Transform[] discosPulso = new Transform[ConfiguracionSemillaBarrio.PulsosPorCompas];
        readonly MeshRenderer[] rendPulso = new MeshRenderer[ConfiguracionSemillaBarrio.PulsosPorCompas];
        readonly LineRenderer[] arcosPulsoFigura = new LineRenderer[ConfiguracionSemillaBarrio.PulsosPorCompas];
        readonly LineRenderer[] arcosAutonomosVecinos = new LineRenderer[3];
        float relojRespuestaCarnaval;
        bool ultimoCompasCopiado;
        readonly RespuestaAutonomaCarnaval[] ultimasRespuestasVecinos = new RespuestaAutonomaCarnaval[3];

        // 5. Plaza de la Casa de la Postal.
        Transform copiaInicialCasa;
        LineRenderer lineaAbiertaCasa;
        Transform marcaOesteCasa, marcaEsteCasa;
        float relojCopiaAbsorcionCasa;

        // 6. Habitantes de la escena (cacheados sin Find en Update).
        ComportamientoMundo5 compVecinaFachada;
        ComportamientoMundo5 compVendedoraTaller;
        readonly ComportamientoMundo5[] compsCarnaval = new ComportamientoMundo5[3];
        float relojReaccionFachada;
        float relojReaccionTaller;

        static readonly Dictionary<string, string> RespaldoTextosEs = new(StringComparer.Ordinal)
        {
            ["barrio.objetivo"] = "Dejar que el barrio continúe por su cuenta",
            ["barrio.ahora.patio_eco"] = "Una sola figura no sostiene el patio; alguien repite tus pasos",
            ["barrio.ahora.patio_cruzar"] = "El eco viene detrás hacia la primera marca",
            ["barrio.ahora.patio_abierto"] = "El eco sostiene la marca mientras cruzas el umbral",
            ["barrio.ahora.copias_soltar"] = "Cada corrección trae otra copia; suelta la línea con {0}",
            ["barrio.ahora.taller_pose"] = "Los carteles se duplican; una pose espera a quien la imita",
            ["barrio.ahora.taller_soltar"] = "La copia tropezó consigo misma; deja la línea libre con {0}",
            ["barrio.ahora.carnaval_folleto"] = "El folleto se repite si lo corriges; suelta la línea con {0}",
            ["barrio.ahora.carnaval_ritmo"] = "Marca un ritmo con {0} y deja huecos para que otros entren",
            ["barrio.ahora.carnaval_huecos"] = "Si llenas todo el compás, la copia lo repite entero",
            ["barrio.ahora.casa_espera_barrio"] = "Las copias siguen en la calle; el barrio aún no se suelta",
            ["barrio.ahora.casa_soltar"] = "Suelta la línea ante la casa con {0} sin elegir por nadie",
            ["barrio.ahora.casa_abierta_opcional"] = "La casa ya espera abierta; la otra visita del barrio es opcional",
            ["barrio.ahora.casa_apartarse"] = "Apártate caminando con {1} y deja sitio junto a la puerta",
            ["barrio.ahora.salida"] = "La puerta hacia el mar está abierta",
            ["barrio.ahora.salida_opcional"] = "La puerta hacia el mar está abierta; la otra visita del barrio es opcional",
            ["barrio.cierre.frase"] = "Un signo sigue vivo cuando otros lo continúan.",
            ["barrio.voz.patio_devuelto"] = "Uno solo no llega a los dos lados.",
            ["barrio.voz.copias_confusion"] = "Otra copia igual... ¿cuál miramos?",
            ["barrio.voz.pose_choca"] = "Que se quede ella en la postal.",
            ["barrio.voz.carnaval_copiado"] = "Eso es el folleto otra vez.",
            ["barrio.voz.carnaval_entra"] = "Ahora sí cabe mi paso.",
            ["barrio.voz.carnaval_otro_modo"] = "Yo sigo por otro compás.",
            ["barrio.voz.carnaval_niega"] = "Ese paso no es mío.",
            ["barrio.voz.casa_atada"] = "No nos digas cómo entrar.",
            ["barrio.rumor.patio_0"] = "El patio devuelve a quien pasa solo; dos marcas piden dos pasos",
            ["barrio.rumor.patio_1"] = "Alguien calca cada gesto tuyo unos segundos después",
            ["barrio.rumor.patio_2"] = "El decorado solo cede cuando dos marcas se pisan a la vez",
            ["barrio.rumor.taller_0"] = "Si insistes en el cartel, aparecen más copias iguales",
            ["barrio.rumor.taller_1"] = "La figura impresa solo repite lo que tú sostienes",
            ["barrio.rumor.taller_2"] = "Cuando ocupa su propia pose, deja de perseguir el cartel",
            ["barrio.rumor.carnaval_0"] = "La comparsa no obedece; solo entra donde queda sitio",
            ["barrio.rumor.carnaval_1"] = "Alguien espera, alguien se niega, alguien responde a su modo",
        };

        public Vector3 PosicionPlacaA { get; private set; }
        public Vector3 PosicionPlacaB { get; private set; }
        public Vector3 PosicionPoseTaller { get; private set; }
        public Vector3 PosicionCopiaCasa { get; private set; }
        public Transform TransformPlacaA => placaA;
        public Transform TransformPlacaB => placaB;
        public Transform TransformMarcoPoseTaller => marcoPoseTaller;
        public Transform TransformCopiaCasa => copiaInicialCasa;
        public Transform AnclaVecinaFachada => compVecinaFachada ? compVecinaFachada.transform : placaB;
        public Transform AnclaVendedoraTaller => compVendedoraTaller ? compVendedoraTaller.transform : marcoPoseTaller;
        public Transform AnclaCarnaval => compsCarnaval[0] ? compsCarnaval[0].transform : discosPulso[0];
        public int CopiasTallerActivas => ContarActivas(copiasTaller);
        public int CopiasCarnavalActivas => ContarActivas(copiasCarnaval);

        public void PrepararMateriales(
            Material papel, Material claro, Material medio, Material tinta, Material luzFiesta,
            Material impCarmin, Material impMostaza, Material impCrema, Material impNegro,
            Material lamDanse, Material lamPassage, Material lamCarteMaison, Material lamMaison)
        {
            matPapel = papel;
            matClaro = claro;
            matMedio = medio;
            matTinta = tinta;
            matLuzFiesta = luzFiesta;
            matImpresoCarmin = impCarmin;
            matImpresoMostaza = impMostaza;
            matImpresoCrema = impCrema;
            matImpresoNegro = impNegro;
            matLaminaDanse = lamDanse;
            matLaminaPassage = lamPassage;
            matLaminaCarteMaison = lamCarteMaison;
            matLaminaMaison = lamMaison;
        }

        public void Inicializar(ConfiguracionSemillaBarrio config, Transform raizBarrio)
        {
            AsegurarMaterialesRespaldo();
            LimpiarConstruido();

            raizVisual = new GameObject("EscenografiaJuegoBarrioViejo").transform;
            raizVisual.SetParent(transform, false);

            CachearHabitantes(raizBarrio);
            ConstruirPatio();
            ConstruirCopiasSobrecorreccion();
            ConstruirMarcoPoseTaller();
            ConstruirAnilloCarnaval();
            ConstruirPlazaCasa();

            AplicarConfiguracionSemilla(config);
            AplicarIdiomaALaminas(TextosDelJuego.IdiomaActual);
            TextosDelJuego.AlCambiarIdioma -= AplicarIdiomaALaminas;
            TextosDelJuego.AlCambiarIdioma += AplicarIdiomaALaminas;
        }

        public void AplicarConfiguracionSemilla(ConfiguracionSemillaBarrio config)
        {
            if (config == null) return;

            int vPatio = Mathf.Clamp(config.variantePatio, 0, VariantesPatio.Length - 1);
            PosicionPlacaA = VariantesPatio[vPatio].a;
            PosicionPlacaB = VariantesPatio[vPatio].b;
            if (placaA) placaA.position = PosicionPlacaA;
            if (placaB) placaB.position = PosicionPlacaB;

            int idxPose = Mathf.Clamp(config.indicePoseTaller, 0, PosicionesPoseTaller.Length - 1);
            PosicionPoseTaller = PosicionesPoseTaller[idxPose];
            if (marcoPoseTaller)
            {
                marcoPoseTaller.position = PosicionPoseTaller;
                marcoPoseTaller.rotation = Quaternion.Euler(0f, 165f + idxPose * 12f, 0f);
            }
            inclinacionMarcoPose = 0f;

            PosicionCopiaCasa = new Vector3(
                CentroPortalCasa.x + (config.ladoCopiaInicialCasa < 0 ? -1.65f : 1.65f),
                0.05f,
                CentroPortalCasa.z + 0.75f);
            if (copiaInicialCasa) copiaInicialCasa.position = PosicionCopiaCasa;
        }

        readonly List<Material> materialesRespaldoCreados = new();
        readonly bool[] arcosPulsoPosicionados = new bool[4];
        bool patioResueltoAplicado;
        bool marcoPoseAsentado;

        void OnDestroy()
        {
            TextosDelJuego.AlCambiarIdioma -= AplicarIdiomaALaminas;
            LimpiarCoreografias();
            LimpiarConstruido();
            foreach (Material copia in copiasLaminaIdioma.Values)
                if (copia) Destroy(copia);
            copiasLaminaIdioma.Clear();
            if (matLineaDinamica) Destroy(matLineaDinamica);
            for (int i = 0; i < materialesRespaldoCreados.Count; i++)
                if (materialesRespaldoCreados[i]) Destroy(materialesRespaldoCreados[i]);
            materialesRespaldoCreados.Clear();
        }

        public void LimpiarCoreografias()
        {
            if (compVecinaFachada) compVecinaFachada.LimpiarCoreografia();
            if (compVendedoraTaller) compVendedoraTaller.LimpiarCoreografia();
            for (int i = 0; i < compsCarnaval.Length; i++)
                if (compsCarnaval[i]) compsCarnaval[i].LimpiarCoreografia();
        }

        public void OcultarTodo()
        {
            if (raizVisual) raizVisual.gameObject.SetActive(false);
            LimpiarCoreografias();
        }

        public void MostrarTodo()
        {
            if (raizVisual) raizVisual.gameObject.SetActive(true);
        }

        /// <summary>Refleja el estado vivo completo en la escena (cero asignaciones en caliente).</summary>
        public void ActualizarVisuales(
            LogicaJuegoBarrioViejo logica,
            int pulsoActualCarnaval,
            bool enCompasCarnaval,
            float dt)
        {
            if (logica == null || !raizVisual) return;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            ActualizarVisualPatio(logica, reducir, dt);
            ActualizarVisualCopias(logica, reducir);
            ActualizarVisualMarcoPose(logica, reducir, dt);
            ActualizarVisualCarnaval(logica, pulsoActualCarnaval, enCompasCarnaval, reducir, dt);
            ActualizarVisualPlazaCasa(logica, reducir, dt);
            ActualizarReaccionesHabitantes(logica, reducir, dt);
        }

        /// <summary>Dispara la escena visual, corporal y de globo ante un evento o error del barrio.</summary>
        public void MostrarEventoEscena(ResultadoAccionBarrio res, GloboDePapelComun globos)
        {
            switch (res.Evento)
            {
                case TipoEventoBarrio.PatioDevuelveAlPrincipio:
                    pulsoBarreraPatio = 1.0f;
                    relojReaccionFachada = 2.4f;
                    MostrarGlobo(globos, "barrio.voz.patio_devuelto", AnclaVecinaFachada);
                    break;

                case TipoEventoBarrio.SobrecorreccionGeneraCopia:
                    if (res.Zona == ZonaJuegoBarrio.TallerPostal)
                    {
                        relojReaccionTaller = 2.4f;
                        MostrarGlobo(globos, "barrio.voz.copias_confusion", AnclaVendedoraTaller);
                    }
                    else
                    {
                        MostrarGlobo(globos, "barrio.voz.copias_confusion", AnclaCarnaval);
                    }
                    break;

                case TipoEventoBarrio.SiluetaOcupaPoseYChoca:
                    relojTemblorChoque = 1.2f;
                    MostrarGlobo(globos, "barrio.voz.pose_choca", AnclaVendedoraTaller);
                    break;

                case TipoEventoBarrio.CarnavalLlenoCopiadoPorSilueta:
                    ultimoCompasCopiado = true;
                    relojRespuestaCarnaval = 2.4f;
                    MostrarGlobo(globos, "barrio.voz.carnaval_copiado", AnclaCarnaval);
                    break;

                case TipoEventoBarrio.CarnavalHuecoConAutonomia:
                case TipoEventoBarrio.CarnavalResuelto:
                    ultimoCompasCopiado = false;
                    relojRespuestaCarnaval = 2.6f;
                    if (res.TieneCompas)
                    {
                        ultimasRespuestasVecinos[0] = res.Compas.RespuestaA;
                        ultimasRespuestasVecinos[1] = res.Compas.RespuestaB;
                        ultimasRespuestasVecinos[2] = res.Compas.RespuestaC;
                        MostrarGloboAutonomoCarnaval(globos, res.Compas);
                    }
                    break;

                case TipoEventoBarrio.CasaAtadaAbsorcion:
                    relojCopiaAbsorcionCasa = 2.8f;
                    MostrarGlobo(globos, "barrio.voz.casa_atada", copiaInicialCasa);
                    break;
            }
        }

        void MostrarGloboAutonomoCarnaval(GloboDePapelComun globos, ResultadoCompasCarnaval c)
        {
            if (c.RespuestaA == RespuestaAutonomaCarnaval.SeguirDeOtroModo ||
                c.RespuestaB == RespuestaAutonomaCarnaval.SeguirDeOtroModo ||
                c.RespuestaC == RespuestaAutonomaCarnaval.SeguirDeOtroModo)
            {
                int idx = c.RespuestaA == RespuestaAutonomaCarnaval.SeguirDeOtroModo ? 0
                    : (c.RespuestaB == RespuestaAutonomaCarnaval.SeguirDeOtroModo ? 1 : 2);
                MostrarGlobo(globos, "barrio.voz.carnaval_otro_modo", compsCarnaval[idx] ? compsCarnaval[idx].transform : AnclaCarnaval);
            }
            else if (c.CompasVivoAvanza)
            {
                MostrarGlobo(globos, "barrio.voz.carnaval_entra", AnclaCarnaval);
            }
            else if (c.RespuestaA == RespuestaAutonomaCarnaval.Negarse || c.RespuestaC == RespuestaAutonomaCarnaval.Negarse)
            {
                MostrarGlobo(globos, "barrio.voz.carnaval_niega", AnclaCarnaval);
            }
        }

        public static void MostrarGlobo(GloboDePapelComun globos, string clave, Transform ancla, float duracion = 3.0f)
        {
            if (!globos || string.IsNullOrEmpty(clave)) return;
            string deJson = TextosDelJuego.Obtener(clave);
            if (!string.IsNullOrEmpty(deJson) && !string.Equals(deJson, clave, StringComparison.Ordinal))
                globos.Mostrar(clave, ancla, Vector3.up * 2.45f, duracion);
            else
                globos.MostrarFormateado(ResolverTexto(clave), ancla, Vector3.up * 2.45f, duracion);
        }

        public static string ResolverTexto(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return string.Empty;
            string deJson = TextosDelJuego.Obtener(clave);
            if (!string.IsNullOrEmpty(deJson) && !string.Equals(deJson, clave, StringComparison.Ordinal))
                return deJson;
            return RespaldoTextosEs.TryGetValue(clave, out string esp) ? esp : clave;
        }

        /// <summary>
        /// Devuelve la clave canónica si existe en <c>Resources/Textos/{es,fr,en}.json</c>, o el texto
        /// de respaldo en español si la rama aún no unió el paquete de textos, evitando mostrar claves crudas.
        /// </summary>
        public static string ResolverClaveOTexto(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return string.Empty;
            string deJson = TextosDelJuego.Obtener(clave);
            if (!string.IsNullOrEmpty(deJson) && !string.Equals(deJson, clave, StringComparison.Ordinal))
                return clave;
            return RespaldoTextosEs.TryGetValue(clave, out string esp) ? esp : clave;
        }

        // ---- Actualizaciones por zona ----

        void ActualizarVisualPatio(LogicaJuegoBarrioViejo logica, bool reducir, float dt)
        {
            bool resuelto = logica.Estado.umbralResuelto;
            if (resuelto && patioResueltoAplicado && pulsoBarreraPatio <= 0f)
                return;

            if (placaA && placaA.gameObject.activeSelf != !resuelto) placaA.gameObject.SetActive(!resuelto);
            if (placaB && placaB.gameObject.activeSelf != !resuelto) placaB.gameObject.SetActive(!resuelto);

            if (pulsoBarreraPatio > 0f)
                pulsoBarreraPatio = Mathf.Max(0f, pulsoBarreraPatio - dt * 1.4f);

            if (nucleoPlacaA)
            {
                Material matA = logica.EcoSosteniendoPlacaA
                    ? matLuzFiesta
                    : (logica.PlacaAMarcadaPorFigura ? matPapel : matClaro);
                if (nucleoPlacaA.sharedMaterial != matA) nucleoPlacaA.sharedMaterial = matA;
            }
            if (nucleoPlacaB)
            {
                Material matB = logica.EcoSosteniendoPlacaA ? matLuzFiesta : matImpresoMostaza;
                if (nucleoPlacaB.sharedMaterial != matB) nucleoPlacaB.sharedMaterial = matB;
            }

            if (barreraPostalB)
            {
                float ang = resuelto
                    ? 86f
                    : (logica.EcoSosteniendoPlacaA ? 68f : (reducir ? 0f : Mathf.Sin(pulsoBarreraPatio * Mathf.PI * 3f) * 14f));
                barreraPostalB.localRotation = Quaternion.Euler(ang, 0f, 0f);
            }

            if (lineaPatio)
            {
                bool mostrarLinea = !resuelto && (logica.PlacaAMarcadaPorFigura || logica.EcoSosteniendoPlacaA);
                if (lineaPatio.enabled != mostrarLinea) lineaPatio.enabled = mostrarLinea;
                if (mostrarLinea)
                {
                    lineaPatio.widthMultiplier = logica.EcoSosteniendoPlacaA ? 0.14f : 0.075f;
                    for (int i = 0; i < 8; i++)
                    {
                        float u = i / 7f;
                        Vector3 p = Vector3.Lerp(PosicionPlacaA, PosicionPlacaB, u);
                        p.y = 0.12f + Mathf.Sin(u * Mathf.PI) * (logica.EcoSosteniendoPlacaA ? 0.28f : 0.10f);
                        lineaPatio.SetPosition(i, p);
                    }
                }
            }
            patioResueltoAplicado = resuelto && pulsoBarreraPatio <= 0f;
        }

        void ActualizarVisualCopias(LogicaJuegoBarrioViejo logica, bool reducir)
        {
            int nCarn = logica.Estado.carnavalResuelto || logica.Estado.folletoCarnavalDespejado ? 0 : logica.CopiasCarnaval;
            for (int i = 0; i < copiasCarnaval.Length; i++)
            {
                if (!copiasCarnaval[i]) continue;
                bool vis = i < nCarn;
                if (copiasCarnaval[i].gameObject.activeSelf != vis)
                    copiasCarnaval[i].gameObject.SetActive(vis);
                if (vis && !reducir)
                {
                    float s = Mathf.Sin(Time.time * 2.2f + i * 1.1f) * 2.5f;
                    copiasCarnaval[i].localRotation = Quaternion.Euler(0f, 180f + (i - 1.5f) * 10f, s);
                }
            }

            int nTall = logica.Estado.tallerResuelto ? 0 : logica.CopiasTaller;
            for (int i = 0; i < copiasTaller.Length; i++)
            {
                if (!copiasTaller[i]) continue;
                bool vis = i < nTall;
                if (copiasTaller[i].gameObject.activeSelf != vis)
                    copiasTaller[i].gameObject.SetActive(vis);
                if (vis && !reducir)
                {
                    float s = Mathf.Sin(Time.time * 2.4f + i * 1.3f) * 2.5f;
                    copiasTaller[i].localRotation = Quaternion.Euler(0f, 180f + (i - 1.5f) * 11f, s);
                }
            }
        }

        void ActualizarVisualMarcoPose(LogicaJuegoBarrioViejo logica, bool reducir, float dt)
        {
            if (!marcoPoseTaller) return;
            bool vis = !logica.Estado.tallerResuelto;
            if (marcoPoseTaller.gameObject.activeSelf != vis)
                marcoPoseTaller.gameObject.SetActive(vis);
            if (!vis) { marcoPoseAsentado = false; return; }

            float objetivoInc = logica.Estado.poseTallerChocada ? 16f : 0f;
            if (marcoPoseAsentado && Mathf.Abs(inclinacionMarcoPose - objetivoInc) < 0.001f && relojTemblorChoque <= 0f)
                return;

            inclinacionMarcoPose = reducir
                ? objetivoInc
                : Mathf.MoveTowards(inclinacionMarcoPose, objetivoInc, dt * 65f);
            float temblor = (!reducir && relojTemblorChoque > 0f) ? Mathf.Sin(Time.time * 32f) * 4f * relojTemblorChoque : 0f;
            if (relojTemblorChoque > 0f) relojTemblorChoque = Mathf.Max(0f, relojTemblorChoque - dt);

            Vector3 e = marcoPoseTaller.localEulerAngles;
            marcoPoseTaller.localRotation = Quaternion.Euler(inclinacionMarcoPose, e.y, temblor);
            marcoPoseAsentado = Mathf.Abs(inclinacionMarcoPose - objetivoInc) < 0.001f && relojTemblorChoque <= 0f;
        }

        void ActualizarVisualCarnaval(LogicaJuegoBarrioViejo logica, int pulsoActual, bool enCompas, bool reducir, float dt)
        {
            bool visible = logica.Estado.folletoCarnavalDespejado && !logica.Estado.carnavalResuelto;
            if (relojRespuestaCarnaval > 0f)
                relojRespuestaCarnaval = Mathf.Max(0f, relojRespuestaCarnaval - dt);

            for (int i = 0; i < discosPulso.Length; i++)
            {
                if (!discosPulso[i]) continue;
                if (discosPulso[i].gameObject.activeSelf != visible)
                    discosPulso[i].gameObject.SetActive(visible);
                if (!visible)
                {
                    if (arcosPulsoFigura[i] && arcosPulsoFigura[i].enabled)
                        arcosPulsoFigura[i].enabled = false;
                    continue;
                }

                bool marcado = (logica.MascaraPulsosCompasActual & (1 << i)) != 0;
                bool activo = enCompas && pulsoActual == i;

                if (rendPulso[i])
                {
                    Material matObj = (relojRespuestaCarnaval > 0f && ultimoCompasCopiado)
                        ? matImpresoCarmin
                        : (marcado ? matTinta : (activo ? matLuzFiesta : matPapel));
                    if (rendPulso[i].sharedMaterial != matObj)
                        rendPulso[i].sharedMaterial = matObj;
                }

                float esc = activo ? (reducir ? 1.18f : 1.14f + Mathf.Sin(Time.time * 10f) * 0.06f) : (marcado ? 1.08f : 0.96f);
                discosPulso[i].localScale = new Vector3(1.18f * esc, 0.022f, 1.18f * esc);

                LineRenderer arco = arcosPulsoFigura[i];
                if (arco)
                {
                    bool mostrarArco = visible && marcado;
                    if (arco.enabled != mostrarArco) arco.enabled = mostrarArco;
                    if (mostrarArco && !arcosPulsoPosicionados[i])
                    {
                        arcosPulsoPosicionados[i] = true;
                        Vector3 basePos = PosicionesPulsosCarnaval[i];
                        for (int k = 0; k < 7; k++)
                        {
                            float u = k / 6f;
                            Vector3 p = Vector3.Lerp(basePos, CentroPistaCarnaval, u * 0.55f);
                            p.y = 0.10f + Mathf.Sin(u * Mathf.PI) * 0.72f;
                            arco.SetPosition(k, p);
                        }
                    }
                }
            }

            // Arcos autónomos de los habitantes cuando responden a huecos abiertos (se ocultan al resolverse el Carnaval).
            for (int v = 0; v < arcosAutonomosVecinos.Length; v++)
            {
                LineRenderer lr = arcosAutonomosVecinos[v];
                if (!lr) continue;
                RespuestaAutonomaCarnaval resp = ultimasRespuestasVecinos[v];
                bool mostrarArco = !logica.Estado.carnavalResuelto && relojRespuestaCarnaval > 0f && !ultimoCompasCopiado
                    && (resp == RespuestaAutonomaCarnaval.CompletarASuManera || resp == RespuestaAutonomaCarnaval.SeguirDeOtroModo)
                    && compsCarnaval[v];
                if (lr.enabled != mostrarArco) lr.enabled = mostrarArco;
                if (!mostrarArco) continue;

                Vector3 origen = compsCarnaval[v].transform.position + Vector3.up * 1.15f;
                Vector3 destino = resp == RespuestaAutonomaCarnaval.CompletarASuManera
                    ? CentroPistaCarnaval + Vector3.up * 0.45f
                    : origen + compsCarnaval[v].transform.right * 1.25f + Vector3.up * 0.35f;
                for (int k = 0; k < 8; k++)
                {
                    float u = k / 7f;
                    Vector3 p = Vector3.Lerp(origen, destino, u);
                    p.y += Mathf.Sin(u * Mathf.PI) * (resp == RespuestaAutonomaCarnaval.SeguirDeOtroModo ? 0.42f : 0.25f);
                    lr.SetPosition(k, p);
                }
            }
        }

        void ActualizarVisualPlazaCasa(LogicaJuegoBarrioViejo logica, bool reducir, float dt)
        {
            if (relojCopiaAbsorcionCasa > 0f)
                relojCopiaAbsorcionCasa = Mathf.Max(0f, relojCopiaAbsorcionCasa - dt);

            bool mostrarCopia = (!logica.Estado.copiaCasaDespejada && !logica.Estado.casaResuelta)
                || relojCopiaAbsorcionCasa > 0f;
            if (copiaInicialCasa && copiaInicialCasa.gameObject.activeSelf != mostrarCopia)
                copiaInicialCasa.gameObject.SetActive(mostrarCopia);

            bool esperando = logica.LineaSueltaEsperandoEnCasa;
            if (marcaOesteCasa && marcaOesteCasa.gameObject.activeSelf != esperando)
                marcaOesteCasa.gameObject.SetActive(esperando);
            if (marcaEsteCasa && marcaEsteCasa.gameObject.activeSelf != esperando)
                marcaEsteCasa.gameObject.SetActive(esperando);

            if (lineaAbiertaCasa)
            {
                if (lineaAbiertaCasa.enabled != esperando) lineaAbiertaCasa.enabled = esperando;
                if (esperando)
                {
                    float onda = reducir ? 0f : 1f;
                    for (int i = 0; i < 10; i++)
                    {
                        float u = i / 9f;
                        Vector3 p = CentroPortalCasa + new Vector3(
                            Mathf.Sin(Time.time * 2.1f - u * 4f) * 0.22f * u * onda,
                            0.18f + u * 1.55f,
                            Mathf.Cos(Time.time * 1.7f - u * 3f) * 0.14f * u * onda);
                        lineaAbiertaCasa.SetPosition(i, p);
                    }
                }
            }
        }

        void ActualizarReaccionesHabitantes(LogicaJuegoBarrioViejo logica, bool reducir, float dt)
        {
            if (relojReaccionFachada > 0f)
            {
                relojReaccionFachada = Mathf.Max(0f, relojReaccionFachada - dt);
                if (compVecinaFachada)
                {
                    if (relojReaccionFachada > 0f)
                        compVecinaFachada.FijarCoreografia(GestosMundo5.EvaluarVecinoHiloSuelto(1, 1f, Time.time, reducir), 0.92f, PosicionPlacaA);
                    else
                        compVecinaFachada.LimpiarCoreografia();
                }
            }

            if (relojReaccionTaller > 0f)
            {
                relojReaccionTaller = Mathf.Max(0f, relojReaccionTaller - dt);
                if (compVendedoraTaller)
                {
                    if (relojReaccionTaller > 0f)
                        compVendedoraTaller.FijarCoreografia(GestosMundo5.EvaluarVecinoHiloSuelto(1, 1f, Time.time, reducir), 0.85f, CentroCartelTaller);
                    else
                        compVendedoraTaller.LimpiarCoreografia();
                }
            }

            // Reacciones autónomas diferenciadas de los 3 vecinos de la comparsa en el Carnaval.
            for (int i = 0; i < compsCarnaval.Length; i++)
            {
                ComportamientoMundo5 comp = compsCarnaval[i];
                if (!comp) continue;
                if (relojRespuestaCarnaval <= 0f || logica.Estado.carnavalResuelto)
                {
                    if (comp.CoreografiaActiva) comp.LimpiarCoreografia();
                    continue;
                }

                int idxPose = ultimoCompasCopiado
                    ? 3
                    : ultimasRespuestasVecinos[i] switch
                    {
                        RespuestaAutonomaCarnaval.CompletarASuManera => 0,
                        RespuestaAutonomaCarnaval.Negarse => 1,
                        RespuestaAutonomaCarnaval.Esperar => 3,
                        RespuestaAutonomaCarnaval.SeguirDeOtroModo => 4,
                        _ => 3,
                    };
                comp.FijarCoreografia(GestosMundo5.EvaluarVecinoHiloSuelto(idxPose, 1f, Time.time + i * 0.5f, reducir), 0.95f, CentroPistaCarnaval);
            }
        }

        // ---- Construcción inicial de piezas visuales (sin MeshColliders ni luces extra) ----

        void CachearHabitantes(Transform raizBarrio)
        {
            compVecinaFachada = null;
            compVendedoraTaller = null;
            Array.Clear(compsCarnaval, 0, compsCarnaval.Length);

            ComportamientoMundo5[] todos = raizBarrio
                ? raizBarrio.GetComponentsInChildren<ComportamientoMundo5>(true)
                : FindObjectsByType<ComportamientoMundo5>(FindObjectsSortMode.None);

            for (int i = 0; i < todos.Length; i++)
            {
                ComportamientoMundo5 c = todos[i];
                if (!c) continue;
                switch (c.IdPersona)
                {
                    case "vecina-fachada": compVecinaFachada = c; break;
                    case "vendedora-barrio": compVendedoraTaller = c; break;
                    case "comparsa-improvisa": compsCarnaval[0] = c; break;
                    case "comparsa-vecino-b": compsCarnaval[1] = c; break;
                    case "comparsa-vecino-c": compsCarnaval[2] = c; break;
                }
            }
        }

        void ConstruirPatio()
        {
            placaA = CrearPlacaSuelo("PlacaPatioA", out nucleoPlacaA, matPapel);
            placaB = CrearPlacaSuelo("PlacaPatioB", out nucleoPlacaB, matLuzFiesta);

            // Caballete abatible de postal apoyado en el suelo junto a la placa B (sin tapar el letrero FACHADA).
            barreraPostalB = new GameObject("BarreraPostalPatioB").transform;
            barreraPostalB.SetParent(placaB, false);
            barreraPostalB.localPosition = new Vector3(1.25f, 0.0f, -0.35f);
            CrearPrimitivaSinColision(PrimitiveType.Cube, "PataBarreraIzq", barreraPostalB, new Vector3(-0.46f, 0.36f, 0f), new Vector3(0.06f, 0.72f, 0.06f), matTinta);
            CrearPrimitivaSinColision(PrimitiveType.Cube, "PataBarreraDer", barreraPostalB, new Vector3(0.46f, 0.36f, 0f), new Vector3(0.06f, 0.72f, 0.06f), matTinta);
            CrearLaminaImpresa("PostalPuertaPatio", barreraPostalB, new Vector3(0f, 0.82f, 0f), new Vector3(1.12f, 0.76f, 0.04f), matLaminaCarteMaison);

            lineaPatio = CrearLinea("LineaPatioEco", 8, matLineaDinamica, 0.09f);
        }

        Transform CrearPlacaSuelo(string nombre, out MeshRenderer nucleo, Material matCentro)
        {
            var raiz = new GameObject(nombre).transform;
            raiz.SetParent(raizVisual, false);
            // Halo claro en el suelo para máxima legibilidad en noche de empaste y contraste de la Silueta.
            CrearPrimitivaSinColision(PrimitiveType.Cylinder, "HaloClaroPlaca", raiz, new Vector3(0f, 0.004f, 0f), new Vector3(2.55f, 0.012f, 2.55f), matPapel);
            CrearPrimitivaSinColision(PrimitiveType.Cylinder, "AroExterior", raiz, new Vector3(0f, 0.010f, 0f), new Vector3(2.15f, 0.015f, 2.15f), matTinta);
            Transform cen = CrearPrimitivaSinColision(PrimitiveType.Cylinder, "CentroPlaca", raiz, new Vector3(0f, 0.016f, 0f), new Vector3(1.68f, 0.018f, 1.68f), matCentro);
            nucleo = cen.GetComponent<MeshRenderer>();
            return raiz;
        }

        void ConstruirCopiasSobrecorreccion()
        {
            Vector3[] offsetsCarn =
            {
                new(-1.85f, 0.12f, 0.25f),
                new(1.85f, 0.14f, 0.28f),
                new(-2.95f, -0.35f, 0.42f),
                new(2.95f, -0.32f, 0.45f),
            };
            for (int i = 0; i < copiasCarnaval.Length; i++)
            {
                Transform t = CrearLaminaImpresa($"CopiaFolletoCarnaval_{i + 1}", raizVisual,
                    CentroCartelCarnaval + offsetsCarn[i], new Vector3(1.30f, 0.86f, 0.04f), matLaminaDanse);
                t.rotation = Quaternion.Euler(0f, 180f + (i - 1.5f) * 10f, (i % 2 == 0 ? -4f : 4f));
                t.gameObject.SetActive(false);
                copiasCarnaval[i] = t;
            }

            Vector3[] offsetsTall =
            {
                new(-1.95f, -0.10f, 0.26f),
                new(1.95f, -0.06f, 0.28f),
                new(-3.05f, -0.52f, 0.40f),
                new(3.05f, -0.48f, 0.44f),
            };
            for (int i = 0; i < copiasTaller.Length; i++)
            {
                Transform t = CrearLaminaImpresa($"CopiaCartelTaller_{i + 1}", raizVisual,
                    CentroCartelTaller + offsetsTall[i], new Vector3(1.75f, 0.62f, 0.04f), matLaminaPassage);
                t.rotation = Quaternion.Euler(0f, 180f + (i - 1.5f) * 11f, (i % 2 == 0 ? 3f : -3f));
                t.gameObject.SetActive(false);
                copiasTaller[i] = t;
            }
        }

        void ConstruirMarcoPoseTaller()
        {
            marcoPoseTaller = new GameObject("MarcoPoseTaller").transform;
            marcoPoseTaller.SetParent(raizVisual, false);
            // Peana pintada en papel y tinta (sin cajas planas de color suelto) + bastidor de hierro/tinta con lámina real.
            CrearPrimitivaSinColision(PrimitiveType.Cylinder, "AroPeanaPose", marcoPoseTaller, new Vector3(0f, 0.006f, 0f), new Vector3(1.88f, 0.012f, 1.88f), matTinta);
            CrearPrimitivaSinColision(PrimitiveType.Cylinder, "PeanaPose", marcoPoseTaller, new Vector3(0f, 0.012f, 0f), new Vector3(1.62f, 0.014f, 1.62f), matPapel);
            CrearPrimitivaSinColision(PrimitiveType.Cube, "PostePoseIzq", marcoPoseTaller, new Vector3(-0.62f, 1.05f, 0f), new Vector3(0.065f, 2.10f, 0.065f), matTinta);
            CrearPrimitivaSinColision(PrimitiveType.Cube, "PostePoseDer", marcoPoseTaller, new Vector3(0.62f, 1.05f, 0f), new Vector3(0.065f, 2.10f, 0.065f), matTinta);
            CrearPrimitivaSinColision(PrimitiveType.Cube, "DintelPose", marcoPoseTaller, new Vector3(0f, 2.08f, 0f), new Vector3(1.32f, 0.08f, 0.08f), matImpresoCarmin);
            CrearLaminaImpresa("LaminaPoseTaller", marcoPoseTaller, new Vector3(0f, 1.52f, -0.05f), new Vector3(1.06f, 0.74f, 0.03f), matLaminaCarteMaison);
        }

        void ConstruirAnilloCarnaval()
        {
            for (int i = 0; i < PosicionesPulsosCarnaval.Length; i++)
            {
                Transform d = CrearPrimitivaSinColision(PrimitiveType.Cylinder, $"PulsoCarnaval_{i}", raizVisual,
                    PosicionesPulsosCarnaval[i], new Vector3(1.18f, 0.022f, 1.18f), matPapel);
                discosPulso[i] = d;
                rendPulso[i] = d.GetComponent<MeshRenderer>();
                CrearPrimitivaSinColision(PrimitiveType.Cylinder, "AroPulso", d, new Vector3(0f, -0.35f, 0f), new Vector3(1.14f, 0.85f, 1.14f), matTinta);
                d.gameObject.SetActive(false);

                arcosPulsoFigura[i] = CrearLinea($"ArcoPulsoFigura_{i}", 7, matLineaDinamica, 0.10f);
            }

            for (int v = 0; v < arcosAutonomosVecinos.Length; v++)
                arcosAutonomosVecinos[v] = CrearLinea($"ArcoAutonomoVecino_{v}", 8, matLineaDinamica, 0.09f);
        }

        void ConstruirPlazaCasa()
        {
            copiaInicialCasa = new GameObject("CopiaInicialCasa").transform;
            copiaInicialCasa.SetParent(raizVisual, false);
            CrearPrimitivaSinColision(PrimitiveType.Cylinder, "AroPeanaCopiaCasa", copiaInicialCasa, new Vector3(0f, 0.006f, 0f), new Vector3(1.52f, 0.012f, 1.52f), matTinta);
            CrearPrimitivaSinColision(PrimitiveType.Cylinder, "PeanaCopiaCasa", copiaInicialCasa, new Vector3(0f, 0.012f, 0f), new Vector3(1.30f, 0.014f, 1.30f), matPapel);
            CrearPrimitivaSinColision(PrimitiveType.Cube, "PosteCopiaCasa", copiaInicialCasa, new Vector3(0f, 0.62f, 0f), new Vector3(0.06f, 1.24f, 0.06f), matTinta);
            CrearLaminaImpresa("LaminaCopiaCasa", copiaInicialCasa, new Vector3(0f, 1.24f, 0f), new Vector3(1.42f, 0.56f, 0.04f), matLaminaMaison);

            lineaAbiertaCasa = CrearLinea("LineaAbiertaCasa", 10, matLineaDinamica, 0.095f);

            marcaOesteCasa = CrearMarcaSueloCasa("MarcaSitioHabitantes", new Vector3(4.8f, 0.032f, 121.8f));
            marcaEsteCasa = CrearMarcaSueloCasa("MarcaSitioFiesta", new Vector3(11.2f, 0.032f, 121.8f));
            marcaOesteCasa.gameObject.SetActive(false);
            marcaEsteCasa.gameObject.SetActive(false);
        }

        Transform CrearMarcaSueloCasa(string nombre, Vector3 posMundo)
        {
            var raiz = new GameObject(nombre).transform;
            raiz.SetParent(raizVisual, false);
            raiz.position = posMundo;
            CrearPrimitivaSinColision(PrimitiveType.Cylinder, "AroMarca", raiz, new Vector3(0f, 0.004f, 0f), new Vector3(1.86f, 0.010f, 1.86f), matTinta);
            CrearPrimitivaSinColision(PrimitiveType.Cylinder, "CentroMarca", raiz, new Vector3(0f, 0.009f, 0f), new Vector3(1.56f, 0.012f, 1.56f), matLuzFiesta);
            return raiz;
        }

        Transform CrearLaminaImpresa(string nombre, Transform padre, Vector3 posLocal, Vector3 escalaPlaca, Material matLamina)
        {
            Transform placa = CrearPrimitivaSinColision(PrimitiveType.Cube, nombre, padre, posLocal, escalaPlaca, matImpresoCarmin);
            if (matLamina)
            {
                const float sep = 0.58f;
                Transform caraFrente = CrearPrimitivaSinColision(PrimitiveType.Quad, "CaraFrente", placa,
                    new Vector3(0f, 0f, sep), Vector3.one, matLamina);
                caraFrente.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Transform caraDorso = CrearPrimitivaSinColision(PrimitiveType.Quad, "CaraDorso", placa,
                    new Vector3(0f, 0f, -sep), Vector3.one, matLamina);
                RegistrarCaraLamina(caraFrente, matLamina);
                RegistrarCaraLamina(caraDorso, matLamina);
            }
            return placa;
        }

        void RegistrarCaraLamina(Transform cara, Material original)
        {
            if (!cara || !original) return;
            MeshRenderer mr = cara.GetComponent<MeshRenderer>();
            if (mr) carasLaminaDinamicas.Add((mr, original));
        }

        void AplicarIdiomaALaminas(IdiomaJuego idioma)
        {
            for (int i = 0; i < carasLaminaDinamicas.Count; i++)
            {
                (MeshRenderer rend, Material orig) = carasLaminaDinamicas[i];
                if (!rend || !orig) continue;
                rend.sharedMaterial = ObtenerMaterialLaminaEnIdioma(orig, idioma);
            }
        }

        Material ObtenerMaterialLaminaEnIdioma(Material original, IdiomaJuego idioma)
        {
            if (!original || idioma == IdiomaJuego.Frances) return original;
            if (copiasLaminaIdioma.TryGetValue((original, idioma), out Material existente) && existente)
                return existente;

            Material resultado = original;
            Texture tex = original.HasProperty(IdTexLamina) ? original.GetTexture(IdTexLamina) : null;
            Texture2D traducida = tex && !string.IsNullOrEmpty(tex.name)
                ? Resources.Load<Texture2D>($"Laminas/{TextosDelJuego.Codigo(idioma)}/{tex.name}")
                : null;
            if (traducida)
            {
                resultado = new Material(original) { name = original.name + "_" + TextosDelJuego.Codigo(idioma), hideFlags = HideFlags.DontSave };
                resultado.SetTexture(IdTexLamina, traducida);
                copiasLaminaIdioma[(original, idioma)] = resultado;
            }
            return resultado;
        }

        static Transform CrearPrimitivaSinColision(PrimitiveType tipo, string nombre, Transform padre, Vector3 posLocal, Vector3 escala, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            if (go.TryGetComponent(out Collider col))
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            var mr = go.GetComponent<MeshRenderer>();
            if (mr)
            {
                if (mat) mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.transform.localScale = escala;
            return go.transform;
        }

        LineRenderer CrearLinea(string nombre, int puntos, Material mat, float ancho)
        {
            var go = new GameObject(nombre);
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(raizVisual, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = puntos;
            lr.widthMultiplier = ancho;
            lr.numCornerVertices = 4;
            lr.numCapVertices = 4;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            if (mat) lr.sharedMaterial = mat;
            lr.enabled = false;
            return lr;
        }

        void AsegurarMaterialesRespaldo()
        {
            Shader sGris = Shader.Find("PortSemblant/Grisalla");
            Shader sImp = Shader.Find("PortSemblant/Impreso");
            Shader sLin = Shader.Find("PortSemblant/LineaDeVinculo");

            if (!matPapel && sGris) matPapel = CrearMatGris(sGris, 0.94f, 3);
            if (!matClaro && sGris) matClaro = CrearMatGris(sGris, 0.72f, 2);
            if (!matMedio && sGris) matMedio = CrearMatGris(sGris, 0.46f, 1);
            if (!matTinta && sGris) matTinta = CrearMatGris(sGris, 0.14f, 3);
            if (!matLuzFiesta && sGris)
            {
                matLuzFiesta = CrearMatGris(sGris, 0.98f, 2);
                matLuzFiesta.SetColor("_ColorPropio", new Color(1.0f, 0.88f, 0.48f, 0.82f));
            }
            if (!matImpresoCarmin && sImp) matImpresoCarmin = CrearMatImpreso(sImp, PaletaImpresa.Carmin);
            if (!matImpresoMostaza && sImp) matImpresoMostaza = CrearMatImpreso(sImp, PaletaImpresa.Mostaza);
            if (!matImpresoCrema && sImp) matImpresoCrema = CrearMatImpreso(sImp, PaletaImpresa.Crema);
            if (!matImpresoNegro && sImp) matImpresoNegro = CrearMatImpreso(sImp, PaletaImpresa.Negro);

            if (!matLineaDinamica && sLin)
            {
                matLineaDinamica = new Material(sLin) { hideFlags = HideFlags.DontSave };
                matLineaDinamica.SetFloat("_Impreso", 0f);
                matLineaDinamica.SetFloat("_Opacidad", 0.95f);
                matLineaDinamica.SetFloat("_FiloPapel", 1f);
            }
        }

        Material CrearMatGris(Shader s, float valor, int pigmento)
        {
            var m = new Material(s) { hideFlags = HideFlags.DontSave };
            m.SetFloat("_Valor", valor);
            m.SetFloat("_Pigmento", pigmento);
            materialesRespaldoCreados.Add(m);
            return m;
        }

        Material CrearMatImpreso(Shader s, Color c)
        {
            var m = new Material(s) { hideFlags = HideFlags.DontSave };
            m.SetColor("_Color", c);
            materialesRespaldoCreados.Add(m);
            return m;
        }

        void LimpiarConstruido()
        {
            patioResueltoAplicado = false;
            marcoPoseAsentado = false;
            Array.Clear(arcosPulsoPosicionados, 0, arcosPulsoPosicionados.Length);
            carasLaminaDinamicas.Clear();
            if (raizVisual)
            {
                if (Application.isPlaying) Destroy(raizVisual.gameObject);
                else DestroyImmediate(raizVisual.gameObject);
                raizVisual = null;
            }
        }

        static int ContarActivas(Transform[] arr)
        {
            int c = 0;
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] && arr[i].gameObject.activeSelf) c++;
            return c;
        }
    }
}
