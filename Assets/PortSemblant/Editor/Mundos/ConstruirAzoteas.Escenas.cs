using System.Collections.Generic;
using PortSemblant.Azoteas;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion.Mundos
{
    public static partial class ConstruirAzoteas
    {
        struct PerfilPretil
        {
            public float Altura;
            public float Grosor;
            public float GrosorAlbarda;
            public float ExtraEsquinas;
        }

        // =========================================================================
        // 1. MERCADO · AZOTEA 1: TENDER Y DOBLAR UNA SÁBANA ENTRE DOS (CasaCallejon_1)
        // =========================================================================

        static void ConstruirAzoteaMercadoSabana(Scene escena, Transform raiz)
        {
            const string nombreSoporte = "CasaCallejon_1";
            Transform soporte = BuscarEdificioSoporte(escena, nombreSoporte);

            // Centro de CasaCallejon_1 en (-24, 0, 20.6), cuerpo 5.6 x 7.6 x 7.05, TejadoCasa culmina en y=9.11 -> techoY=9.25 libre.
            Vector3 baseEdificio = soporte.position;
            const float techoY = 9.25f;
            const float anchoX = 5.45f;
            const float fondoZ = 6.65f;
            Vector3 centroTecho = new(baseEdificio.x, techoY, baseEdificio.z);

            Transform az = MaterialesBase.Contenedor("Azotea_Mercado_Sabana", raiz);
            az.position = centroTecho;
            ProtegerAzoteaDeDespejarVista(az);

            PaletaAzotea pal = PaletaSabana;
            var perfil = new PerfilPretil { Altura = 0.94f, Grosor = 0.24f, GrosorAlbarda = 0.075f, ExtraEsquinas = 0.16f };
            ConstruirCajaArquitectonica(
                az, anchoX, fondoZ,
                alturaCuelloGris: 2.05f,
                perfil: perfil,
                pal: pal,
                valorGrisExterior: 0.60f,
                valorGrisBajo: 0.62f,
                ladoEntrada: LadoPretil.Este,
                desplazamientoEntrada: 2.45f);

            // Suelo despejado de lavadero: agua derramada y ropa caída junto al barreño (sin alfombra circular).
            InstanciarProp("azotea_charco_agua", az, new Vector3(-0.08f, 0.0f, -0.35f), new Vector3(0f, 14f, 0f), "AguaDerramada", pal, proyectarSombra: false);
            InstanciarProp("azotea_ropa_suelo", az, new Vector3(-1.35f, 0.0f, -0.82f), new Vector3(0f, 28f, 0f), "RopaYBarreno", pal, conColision: true);
            InstanciarProp("azotea_cesta_ropa", az, new Vector3(-1.42f, 0.0f, -1.92f), new Vector3(0f, 36f, 0f), "CestaRopaDoblada", pal, conColision: true);
            InstanciarProp("azotea_taburete", az, new Vector3(1.52f, 0.0f, -1.95f), new Vector3(0f, -22f, 0f), "TabureteLibre", pal, conColision: true);

            // Macetas variadas y asimétricas (tinaja alta de agave, jardinera de hierbas y colgante en cornisa).
            InstanciarProp("azotea_maceta_alta_agave", az, new Vector3(2.08f, 0.0f, -2.58f), new Vector3(0f, 22f, 0f), "AgaveSE", pal);
            InstanciarProp("azotea_jardinera_hierbas", az, new Vector3(-0.42f, 0.0f, -2.88f), new Vector3(0f, 4f, 0f), "JardineraSur", pal);
            InstanciarProp("azotea_maceta_planta", az, new Vector3(-2.02f, 0.0f, 2.38f), new Vector3(0f, 145f, 0f), "MacetaNO", pal, escala: Vector3.one * 0.84f);
            InstanciarProp("azotea_maceta_colgante", az, new Vector3(2.54f, perfil.Altura, -1.95f), new Vector3(0f, 90f, 0f), "ColganteCornisa", pal, proyectarSombra: false, escala: Vector3.one * 0.82f);

            // Tendedero de cuerda en el costado oeste con tres prendas plegadas.
            Material matMadera = MaterialRanuraProp("madera", pal);
            Material matCuerda = MaterialRanuraProp("cuerda", pal);
            Material matTelaA = MaterialRanuraProp("tela_a", pal);
            Material matTelaB = MaterialRanuraProp("tela_b", pal);
            Material matAcento = MaterialRanuraProp("acento", pal);

            Caja("PosteTendederoSur", az, -2.25f, 1.25f, -2.60f, 0.11f, 2.50f, 0.11f, matMadera, false, sombra: false);
            Caja("PosteTendederoNorte", az, -2.25f, 1.25f, 1.65f, 0.11f, 2.50f, 0.11f, matMadera, false, sombra: false);
            Caja("CuerdaTendedero", az, -2.25f, 2.32f, -0.48f, 0.03f, 0.03f, 4.30f, matCuerda, false, sombra: false);

            var telasPista = new List<Transform>();
            Transform prendaA = InstanciarProp("azotea_prenda_tendida", az, new Vector3(-2.25f, 2.32f, -1.55f), new Vector3(0f, 90f, 0f),
                "PrendaColgadaA", pal, proyectarSombra: false, escala: new Vector3(0.95f, 0.92f, 1f), matTelaAOverride: matTelaB);
            Transform prendaB = InstanciarProp("azotea_prenda_tendida", az, new Vector3(-2.25f, 2.32f, -0.35f), new Vector3(0f, 90f, 0f),
                "PrendaColgadaB", pal, proyectarSombra: false, escala: new Vector3(1.08f, 1.02f, 1f), matTelaAOverride: matAcento);
            Transform prendaC = InstanciarProp("azotea_prenda_tendida", az, new Vector3(-2.25f, 2.32f, 0.78f), new Vector3(0f, 90f, 0f),
                "PrendaColgadaC", pal, proyectarSombra: false, escala: new Vector3(0.84f, 0.84f, 1f), matTelaAOverride: matTelaA);
            telasPista.Add(prendaA);
            telasPista.Add(prendaB);
            telasPista.Add(prendaC);

            // PISTA DESDE LA CALLE: paño con pliegues pintados colgando suavemente del pretil este.
            Transform pistaTela = InstanciarProp("azotea_tela_cornisa", az,
                new Vector3(anchoX * 0.5f + 0.02f, perfil.Altura, -0.35f), new Vector3(0f, 90f, 0f),
                "PistaCalle_TelaCornisa", pal, proyectarSombra: false);
            telasPista.Add(pistaTela);

            // Dos personas dignas frente a frente sosteniendo y doblando la sábana pintada (1,84 m entre sí).
            Transform escAccion = MaterialesBase.Contenedor("Accion_Sabana", az);
            escAccion.localPosition = new Vector3(-0.08f, 0.0f, -0.38f);

            Transform pA = InstanciarPersonaAzotea(
                "Assets/PortSemblant/Personajes/Mundo3/LaVendedora.prefab",
                escAccion, new Vector3(0f, 0f, -0.92f), 0f, "PersonaA_Sabana", pal,
                colorPrenda: pal.Secundario,
                colorSecundaria: pal.Acento,
                colorCuerpo: new Color(0.66f, 0.44f, 0.30f),
                valorCuerpo: 0.46f,
                colorOscuro: new Color(0.18f, 0.14f, 0.16f),
                rostroFbx: "azotea_rostro_a",
                centroCabezaRaiz: new Vector3(0f, 1.67f, 0.03f),
                radiosCabeza: new Vector3(0.114f, 0.132f, 0.126f));

            Transform pB = InstanciarPersonaAzotea(
                "Assets/PortSemblant/Personajes/Mundo3/QuienCoseToldo.prefab",
                escAccion, new Vector3(0f, 0f, 0.92f), 180f, "PersonaB_Sabana", pal,
                colorPrenda: pal.Primario,
                colorSecundaria: new Color(0.95f, 0.89f, 0.76f),
                colorCuerpo: new Color(0.84f, 0.64f, 0.46f),
                valorCuerpo: 0.60f,
                colorOscuro: new Color(0.22f, 0.16f, 0.14f),
                rostroFbx: "azotea_rostro_c",
                centroCabezaRaiz: new Vector3(0f, 1.54f, 0.03f),
                radiosCabeza: new Vector3(0.116f, 0.128f, 0.124f));

            Transform cAI = CrearAncla("Contacto_A_Izq", escAccion, new Vector3(-0.34f, 1.12f, -0.54f));
            Transform cAD = CrearAncla("Contacto_A_Der", escAccion, new Vector3(0.34f, 1.12f, -0.54f));
            Transform cBI = CrearAncla("Contacto_B_Izq", escAccion, new Vector3(0.34f, 1.08f, 0.58f));
            Transform cBD = CrearAncla("Contacto_B_Der", escAccion, new Vector3(-0.34f, 1.08f, 0.58f));

            var sabanaGo = new GameObject("SabanaPintada");
            sabanaGo.transform.SetParent(escAccion, false);
            sabanaGo.AddComponent<MeshFilter>();
            var mrSab = sabanaGo.AddComponent<MeshRenderer>();
            mrSab.sharedMaterial = MaterialPintado("Az_Sabana_Lienzo", 0.86f, new Color(0.98f, 0.86f, 0.48f), 0.92f);
            var compSabana = sabanaGo.AddComponent<SabanaEntreDos>();

            // Camino de tinta arrancando en el pavimento de la calle y subiendo por la fachada este limpia (z = 23.05).
            float xCara = baseEdificio.x + 2.80f;
            float zCam = baseEdificio.z + 2.45f;
            var puntosDef = new[]
            {
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.88f, 0.04f, zCam), NormalMundo = Vector3.up },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.05f, 0.28f, zCam), NormalMundo = Vector3.right },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.05f, 2.55f, zCam), NormalMundo = Vector3.right },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.05f, 5.10f, zCam), NormalMundo = Vector3.right },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.20f, 7.55f, zCam), NormalMundo = Vector3.right },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.12f, techoY + 0.68f, zCam), NormalMundo = (Vector3.right + Vector3.up).normalized },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara - 0.36f, techoY + 0.62f, zCam), NormalMundo = Vector3.up },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara - 0.90f, techoY + 0.04f, zCam), NormalMundo = Vector3.up },
            };

            var (camino, abajo, arriba) = CrearCaminoDeTinta(
                az, "azotea-mercado-sabana",
                posAbajoMundo: new Vector3(xCara + 1.32f, 0.02f, zCam),
                dirHaciaParedMundo: Vector3.left,
                posArribaMundo: new Vector3(xCara - 1.38f, techoY + 0.02f, zCam - 0.12f),
                dirHaciaInteriorMundo: new Vector3(-0.6f, 0f, -0.8f),
                puntosDef: puntosDef,
                ancho: 0.56f,
                paleta: pal);

            var pareja = escAccion.gameObject.AddComponent<ParejaAzotea>();
            pareja.ConfigurarEnEditor(AccionAzotea.Sabana, pA, pB, cAI, cAD, cBI, cBD, arriba, compSabana, null, 2.3f);

            var sonido = az.gameObject.AddComponent<SonidoAzotea>();
            sonido.ConfigurarEnEditor(
                CargarClips("azotea_sabana_ondeo_01", "azotea_sabana_ondeo_02", "azotea_sabana_pliegue_01"),
                5801, 0.42f);

            var refugio = az.gameObject.AddComponent<RefugioAzotea>();
            refugio.ConfigurarEnEditor(
                "azotea-mercado-sabana", nombreSoporte, camino, abajo, arriba, pareja, sonido,
                centroInterior: new Vector3(0f, 1.4f, 0f),
                tamanoInterior: new Vector3(anchoX - 0.3f, 3.2f, fondoZ - 0.3f),
                telasPista: telasPista.ToArray());
        }

        // =========================================================================
        // 2. MERCADO · AZOTEA 2: TRENZAR EL PELO (CasaCallejon_3)
        // =========================================================================

        static void ConstruirAzoteaMercadoTrenzar(Scene escena, Transform raiz)
        {
            const string nombreSoporte = "CasaCallejon_3";
            Transform soporte = BuscarEdificioSoporte(escena, nombreSoporte);

            Vector3 baseEdificio = soporte.position;
            const float techoY = 9.65f;
            const float anchoX = 5.45f;
            const float fondoZ = 6.75f;
            Vector3 centroTecho = new(baseEdificio.x, techoY, baseEdificio.z);

            Transform az = MaterialesBase.Contenedor("Azotea_Mercado_Trenzar", raiz);
            az.position = centroTecho;
            ProtegerAzoteaDeDespejarVista(az);

            PaletaAzotea pal = PaletaTrenzar;
            // Pretil algo más alto e íntimo, con albarda fina y banco de obra en el costado oeste.
            var perfil = new PerfilPretil { Altura = 1.08f, Grosor = 0.24f, GrosorAlbarda = 0.045f, ExtraEsquinas = 0f };
            ConstruirCajaArquitectonica(
                az, anchoX, fondoZ,
                alturaCuelloGris: 2.05f,
                perfil: perfil,
                pal: pal,
                valorGrisExterior: 0.54f,
                valorGrisBajo: 0.56f,
                ladoEntrada: LadoPretil.Este,
                desplazamientoEntrada: 2.65f);

            Material matTelaB = MaterialRanuraProp("tela_b", pal);
            Material matAcento = MaterialRanuraProp("acento", pal);
            Material matMadera = MaterialRanuraProp("madera", pal);
            Material matBanco = MaterialPintado($"Az_{pal.Clave}_BancoObra", 0.80f, pal.PretilInt);

            // Banco corrido pintado junto al pretil oeste (da carácter propio a este patio de trenzado).
            Caja("BancoObraOeste", az, -2.26f, 0.21f, 0.25f, 0.46f, 0.42f, 2.35f, matBanco, true, sombra: false);
            Caja("CojinBancoOeste", az, -2.26f, 0.44f, 0.45f, 0.42f, 0.06f, 0.92f, matTelaB, false, sombra: false);

            // ÚNICA azotea con la alfombra circular tejida.
            InstanciarProp("azotea_alfombra", az, new Vector3(-0.20f, 0.0f, -0.35f), new Vector3(0f, -18f, 0f), "Alfombra", pal, proyectarSombra: false);

            // Agrupación variada de macetas (dos juntas de distinto tamaño en SO, jardinera al norte, colgante en cornisa).
            InstanciarProp("azotea_maceta_alta_agave", az, new Vector3(-2.05f, 0.0f, -2.42f), new Vector3(0f, 35f, 0f), "AgaveSO", pal, escala: Vector3.one * 0.92f);
            InstanciarProp("azotea_maceta_planta", az, new Vector3(-1.42f, 0.0f, -2.65f), new Vector3(0f, -25f, 0f), "MacetaBajaSO", pal, escala: Vector3.one * 0.66f);
            InstanciarProp("azotea_jardinera_hierbas", az, new Vector3(-0.68f, 0.0f, 2.94f), new Vector3(0f, 178f, 0f), "JardineraNorte", pal);
            InstanciarProp("azotea_maceta_colgante", az, new Vector3(2.54f, perfil.Altura, -1.05f), new Vector3(0f, 90f, 0f), "ColganteCornisa", pal, proyectarSombra: false, escala: Vector3.one * 0.86f);

            // PISTA DESDE LA CALLE: paño buganvilla con pliegues + cinta turquesa colgando sobre la cornisa este.
            var telasPista = new List<Transform>();
            Transform pistaCornisa = InstanciarProp("azotea_tela_cornisa", az,
                new Vector3(anchoX * 0.5f + 0.02f, perfil.Altura, 0.45f), new Vector3(0f, 90f, 0f),
                "PistaCalle_CintasCornisa", pal, proyectarSombra: false, escala: new Vector3(0.88f, 0.94f, 1f));
            Transform cintaTurq = InstanciarProp("azotea_tela_cornisa", az,
                new Vector3(anchoX * 0.5f + 0.03f, perfil.Altura, 0.96f), new Vector3(0f, 90f, 0f),
                "PistaCalle_CintaTurquesa", pal, proyectarSombra: false, escala: new Vector3(0.22f, 1.08f, 1f), matTelaAOverride: matTelaB);
            telasPista.Add(pistaCornisa);
            telasPista.Add(cintaTurq);

            Transform escAccion = MaterialesBase.Contenedor("Accion_Trenzar", az);
            escAccion.localPosition = new Vector3(-0.20f, 0.0f, -0.45f);
            escAccion.localRotation = Quaternion.Euler(0f, 52f, 0f);

            Caja("TarimaTrenza", escAccion, 0f, 0.07f, -0.38f, 0.68f, 0.14f, 0.62f, matMadera, true);
            InstanciarProp("azotea_taburete", escAccion, new Vector3(0f, 0.14f, -0.38f), new Vector3(0f, 12f, 0f), "TabureteA", pal);
            InstanciarProp("azotea_taburete", escAccion, new Vector3(0f, 0.0f, 0.28f), new Vector3(0f, -15f, 0f), "TabureteB", pal);
            InstanciarProp("azotea_taburete", escAccion, new Vector3(0.95f, 0.0f, 0.55f), new Vector3(0f, 28f, 0f), "TabureteSitioLibre", pal, conColision: true);

            Caja("MesitaPeine", escAccion, -0.78f, 0.22f, 0.18f, 0.64f, 0.44f, 0.48f, matMadera, true);
            InstanciarProp("azotea_peine_cuenco", escAccion, new Vector3(-0.78f, 0.44f, 0.18f), new Vector3(0f, 24f, 0f), "BandejaPeineCuencos", pal);

            Transform pA = InstanciarPersonaAzotea(
                "Assets/PortSemblant/Personajes/Mundo5/QuienesHabitan.prefab",
                escAccion, new Vector3(0f, 0.14f, -0.38f), 0f, "PersonaA_Trenza", pal,
                colorPrenda: pal.Secundario,
                colorSecundaria: new Color(0.95f, 0.88f, 0.72f),
                colorCuerpo: new Color(0.58f, 0.38f, 0.26f),
                valorCuerpo: 0.42f,
                colorOscuro: new Color(0.16f, 0.13f, 0.15f),
                rostroFbx: "azotea_rostro_b",
                centroCabezaRaiz: new Vector3(0f, 1.65f, 0.03f),
                radiosCabeza: new Vector3(0.096f, 0.116f, 0.108f));

            Transform pB = InstanciarPersonaAzotea(
                "Assets/PortSemblant/Personajes/Mundo5/VendedoraBarrio.prefab",
                escAccion, new Vector3(0f, 0.0f, 0.28f), 0f, "PersonaB_Trenzada", pal,
                colorPrenda: pal.Primario,
                colorSecundaria: pal.Acento,
                colorCuerpo: new Color(0.64f, 0.42f, 0.28f),
                valorCuerpo: 0.46f,
                colorOscuro: new Color(0.15f, 0.12f, 0.14f),
                rostroFbx: "azotea_rostro_a",
                centroCabezaRaiz: new Vector3(0f, 1.61f, 0.03f),
                radiosCabeza: new Vector3(0.095f, 0.114f, 0.108f));

            Transform trenza = InstanciarProp("azotea_trenza_pelo", escAccion, new Vector3(0f, 1.12f, 0.12f), Vector3.zero, "TrenzaEsculpida", pal, escala: Vector3.one * 1.15f);
            Caja("PanoRegazo", escAccion, 0f, 0.56f, 0.48f, 0.46f, 0.06f, 0.28f, matAcento, false, sombra: false);

            Transform cAI = CrearAncla("Contacto_Trenza_I", escAccion, new Vector3(-0.05f, 0.96f, 0.12f));
            Transform cAD = CrearAncla("Contacto_Trenza_D", escAccion, new Vector3(0.05f, 0.92f, 0.12f));
            Transform cBI = CrearAncla("Contacto_Regazo_I", escAccion, new Vector3(-0.18f, 0.62f, 0.50f));
            Transform cBD = CrearAncla("Contacto_Regazo_D", escAccion, new Vector3(0.20f, 0.62f, 0.50f));

            // Camino de tinta arrancando en suelo de calle y subiendo por el paño norte despejado de CasaCallejon_3.
            float xCara = baseEdificio.x + 2.80f;
            float zCam = baseEdificio.z + 2.65f;
            var puntosDef = new[]
            {
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.88f, 0.04f, zCam), NormalMundo = Vector3.up },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.05f, 0.28f, zCam), NormalMundo = Vector3.right },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.05f, 2.75f, zCam), NormalMundo = Vector3.right },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.05f, 5.45f, zCam), NormalMundo = Vector3.right },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.24f, 7.95f, zCam), NormalMundo = Vector3.right },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara + 0.12f, techoY + 0.68f, zCam), NormalMundo = (Vector3.right + Vector3.up).normalized },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara - 0.36f, techoY + 0.62f, zCam), NormalMundo = Vector3.up },
                new PuntoCaminoDef { PosMundo = new Vector3(xCara - 0.90f, techoY + 0.04f, zCam), NormalMundo = Vector3.up },
            };

            var (camino, abajo, arriba) = CrearCaminoDeTinta(
                az, "azotea-mercado-trenzar",
                posAbajoMundo: new Vector3(xCara + 1.32f, 0.02f, zCam),
                dirHaciaParedMundo: Vector3.left,
                posArribaMundo: new Vector3(xCara - 1.38f, techoY + 0.02f, zCam - 0.15f),
                dirHaciaInteriorMundo: new Vector3(-0.6f, 0f, -0.8f),
                puntosDef: puntosDef,
                ancho: 0.56f,
                paleta: pal);

            var pareja = escAccion.gameObject.AddComponent<ParejaAzotea>();
            pareja.ConfigurarEnEditor(AccionAzotea.Trenzar, pA, pB, cAI, cAD, cBI, cBD, arriba, null, trenza, 5.7f);

            var sonido = az.gameObject.AddComponent<SonidoAzotea>();
            sonido.ConfigurarEnEditor(
                CargarClips("azotea_trenzar_peine_01", "azotea_trenzar_peine_02", "azotea_trenzar_calma_01"),
                5811, 0.40f);

            var refugio = az.gameObject.AddComponent<RefugioAzotea>();
            refugio.ConfigurarEnEditor(
                "azotea-mercado-trenzar", nombreSoporte, camino, abajo, arriba, pareja, sonido,
                centroInterior: new Vector3(0f, 1.4f, 0f),
                tamanoInterior: new Vector3(anchoX - 0.3f, 3.2f, fondoZ - 0.3f),
                telasPista: telasPista.ToArray());
        }

        // =========================================================================
        // 3. ALMACENES · AZOTEA 3: COCINAR Y PROBAR DE LA MISMA CUCHARA (MuroEstePaso)
        // =========================================================================

        static void ConstruirAzoteaAlmacenesCocinar(Scene escena, Transform raiz)
        {
            const string nombreSoporte = "MuroEstePaso";
            Transform soporte = BuscarEdificioSoporte(escena, nombreSoporte);

            float xCaraOeste = soporte.position.x - soporte.lossyScale.x * 0.5f;
            float techoY = soporte.position.y + soporte.lossyScale.y * 0.5f + 0.05f; // ~7.65
            const float anchoX = 6.20f;
            const float fondoZ = 8.40f;
            float centroZ = soporte.position.z + 0.2f; // 47.2
            Vector3 centroTecho = new(xCaraOeste + anchoX * 0.5f + 0.05f, techoY, centroZ);

            Transform az = MaterialesBase.Contenedor("Azotea_Almacenes_Cocinar", raiz);
            az.position = centroTecho;
            ProtegerAzoteaDeDespejarVista(az);

            PaletaAzotea pal = PaletaCocinar;

            Material matPiedraGris = MaterialGris("Az_Almacenes_MuroGris", 0.62f);
            Material matPiedraOscGris = MaterialGris("Az_Almacenes_ZocaloGris", 0.44f);
            Caja("CuerpoAlmacenAtras", az, 0.45f, -(techoY + 0.22f) * 0.5f, 0f, anchoX - 0.70f, techoY - 0.22f, fondoZ - 0.04f, matPiedraGris, true);
            Caja("ZocaloAlmacenAtras", az, 0.45f, -techoY + 0.45f, 0f, anchoX - 0.62f, 0.90f, fondoZ + 0.04f, matPiedraOscGris, false);

            // Pretil de almacén portuario: más grueso y recio (1,14 m x 0,34 m), con pilares esquineros sobrios.
            var perfil = new PerfilPretil { Altura = 1.14f, Grosor = 0.34f, GrosorAlbarda = 0.08f, ExtraEsquinas = 0.14f };
            ConstruirCajaArquitectonica(
                az, anchoX, fondoZ,
                alturaCuelloGris: 0.28f,
                perfil: perfil,
                pal: pal,
                valorGrisExterior: 0.62f,
                valorGrisBajo: 0.48f,
                ladoEntrada: LadoPretil.Oeste,
                desplazamientoEntrada: -2.40f);

            Material matMadera = MaterialRanuraProp("madera", pal);
            Material matBarro = MaterialRanuraProp("barro", pal);
            Material matAcento = MaterialRanuraProp("acento", pal);

            // Estera rectangular tejida sobre tablones (sin alfombra circular).
            InstanciarProp("azotea_estera_cocina", az, new Vector3(0.25f, 0.0f, 0.55f), new Vector3(0f, -18f, 0f), "EsteraCocina", pal, proyectarSombra: false);

            // Macetas de cocina variadas: dos jardineras largas de hierbas aromáticas, un agave y una pequeña en el pretil.
            InstanciarProp("azotea_jardinera_hierbas", az, new Vector3(2.15f, 0.0f, -2.85f), new Vector3(0f, -12f, 0f), "JardineraHierbasSE", pal);
            InstanciarProp("azotea_jardinera_hierbas", az, new Vector3(-2.15f, 0.0f, 2.78f), new Vector3(0f, 88f, 0f), "JardineraHierbasNO", pal);
            InstanciarProp("azotea_maceta_alta_agave", az, new Vector3(2.22f, 0.0f, 3.10f), new Vector3(0f, -55f, 0f), "AgaveNE", pal, escala: Vector3.one * 0.94f);
            InstanciarProp("azotea_taburete", az, new Vector3(-0.35f, 0.0f, -1.35f), new Vector3(0f, 15f, 0f), "TabureteSitioLibre", pal, conColision: true);

            // PISTA DESDE LA CALLE: trapo azafrán con pliegues en el pretil oeste + briznas pálidas de vapor.
            var telasPista = new List<Transform>();
            Transform pistaTrapo = InstanciarProp("azotea_tela_cornisa", az,
                new Vector3(-anchoX * 0.5f - 0.02f, perfil.Altura, 0.85f), new Vector3(0f, -90f, 0f),
                "PistaCalle_TrapoPretil", pal, proyectarSombra: false, escala: new Vector3(0.84f, 0.88f, 1f), matTelaAOverride: matAcento);
            telasPista.Add(pistaTrapo);
            InstanciarProp("azotea_maceta_planta", az, new Vector3(-anchoX * 0.5f + 0.26f, perfil.Altura, 2.25f), new Vector3(0f, -20f, 0f), "MacetaPretilOeste", pal, escala: Vector3.one * 0.68f);

            Transform escAccion = MaterialesBase.Contenedor("Accion_Cocinar", az);
            escAccion.localPosition = new Vector3(0.25f, 0.0f, 0.65f);
            escAccion.localRotation = Quaternion.Euler(0f, -18f, 0f);

            Caja("HogarLadrillo", escAccion, 0f, 0.10f, 0f, 0.78f, 0.20f, 0.74f, matBarro, true);
            InstanciarProp("azotea_anafe_olla", escAccion, new Vector3(0f, 0.20f, 0f), new Vector3(0f, 30f, 0f), "AnafeYOlla", pal, conColision: true);

            var humos = new Transform[3];
            Vector3 origenHumo = escAccion.localPosition + new Vector3(0f, 1.48f, 0f);
            for (int i = 0; i < humos.Length; i++)
            {
                Transform brizna = InstanciarProp("azotea_vapor", az,
                    origenHumo + Vector3.up * (i * 0.42f),
                    new Vector3(0f, i * 110f, 0f),
                    $"HumoColor_{i}", pal, proyectarSombra: false,
                    escala: new Vector3(0.82f, 0.78f, 0.82f));
                humos[i] = brizna;
            }

            Caja("MesaEspecias", escAccion, 0.48f, 0.34f, 0.44f, 0.56f, 0.68f, 0.48f, matMadera, true);
            InstanciarProp("azotea_tabla_cuencos", escAccion, new Vector3(0.48f, 0.68f, 0.44f), new Vector3(0f, -40f, 0f), "CuencosEspecias", pal);
            InstanciarProp("azotea_taburete", escAccion, new Vector3(0.76f, 0.0f, -0.02f), new Vector3(0f, -20f, 0f), "TabureteProbador", pal);

            Transform pA = InstanciarPersonaAzotea(
                "Assets/PortSemblant/Personajes/Mundo3/QuienPusoNombre.prefab",
                escAccion, new Vector3(-0.56f, 0.0f, -0.02f), 84f, "PersonaA_Cocina", pal,
                colorPrenda: pal.Primario,
                colorSecundaria: pal.Acento,
                colorCuerpo: new Color(0.76f, 0.54f, 0.38f),
                valorCuerpo: 0.54f,
                colorOscuro: new Color(0.18f, 0.14f, 0.14f),
                rostroFbx: "azotea_rostro_c",
                centroCabezaRaiz: new Vector3(0f, 1.81f, 0.03f),
                radiosCabeza: new Vector3(0.106f, 0.138f, 0.124f));

            Transform pB = InstanciarPersonaAzotea(
                "Assets/PortSemblant/Personajes/Mundo2/AmbCanal.prefab",
                escAccion, new Vector3(0.76f, 0.0f, -0.02f), -92f, "PersonaB_Prueba", pal,
                colorPrenda: pal.Secundario,
                colorSecundaria: new Color(0.94f, 0.86f, 0.70f),
                colorCuerpo: new Color(0.56f, 0.36f, 0.25f),
                valorCuerpo: 0.40f,
                colorOscuro: new Color(0.16f, 0.14f, 0.16f),
                rostroFbx: "azotea_rostro_b",
                centroCabezaRaiz: new Vector3(0f, 1.81f, 0.03f),
                radiosCabeza: new Vector3(0.114f, 0.136f, 0.126f));

            Transform cuchara = InstanciarProp("azotea_cuchara_madera", escAccion,
                new Vector3(-0.20f, 1.14f, -0.04f), new Vector3(0f, 86f, 0f), "CucharaCompartida", pal);

            Transform cAI = CrearAncla("Contacto_AsaOlla", escAccion, new Vector3(-0.27f, 0.88f, 0.16f));
            Transform cAD = CrearAncla("Contacto_MangoCuchara", cuchara, new Vector3(0f, 0f, 0f));
            Transform cBI = CrearAncla("Contacto_BajoCuchara", cuchara, new Vector3(0f, -0.045f, 0.50f));
            Transform cBD = CrearAncla("Contacto_CuencoMesa", escAccion, new Vector3(0.46f, 0.74f, 0.36f));

            // Camino de tinta arrancando en el paso entre naves y subiendo por el paño liso de MuroEstePaso (z = 44.8).
            float zCam = centroZ - 2.40f;
            var puntosDef = new[]
            {
                new PuntoCaminoDef { PosMundo = new Vector3(xCaraOeste - 0.96f, 0.04f, zCam), NormalMundo = Vector3.up },
                new PuntoCaminoDef { PosMundo = new Vector3(xCaraOeste - 0.22f, 0.26f, zCam), NormalMundo = Vector3.left },
                new PuntoCaminoDef { PosMundo = new Vector3(xCaraOeste - 0.06f, 2.55f, zCam), NormalMundo = Vector3.left },
                new PuntoCaminoDef { PosMundo = new Vector3(xCaraOeste - 0.06f, 5.15f, zCam), NormalMundo = Vector3.left },
                new PuntoCaminoDef { PosMundo = new Vector3(xCaraOeste - 0.06f, 7.15f, zCam), NormalMundo = Vector3.left },
                new PuntoCaminoDef { PosMundo = new Vector3(xCaraOeste - 0.04f, techoY + 0.68f, zCam), NormalMundo = (Vector3.left + Vector3.up).normalized },
                new PuntoCaminoDef { PosMundo = new Vector3(xCaraOeste + 0.44f, techoY + 0.62f, zCam), NormalMundo = Vector3.up },
                new PuntoCaminoDef { PosMundo = new Vector3(xCaraOeste + 0.98f, techoY + 0.04f, zCam), NormalMundo = Vector3.up },
            };

            var (camino, abajo, arriba) = CrearCaminoDeTinta(
                az, "azotea-almacenes-cocinar",
                posAbajoMundo: new Vector3(xCaraOeste - 1.44f, 0.02f, zCam),
                dirHaciaParedMundo: Vector3.right,
                posArribaMundo: new Vector3(xCaraOeste + 1.48f, techoY + 0.02f, zCam + 0.12f),
                dirHaciaInteriorMundo: new Vector3(0.7f, 0f, 0.7f),
                puntosDef: puntosDef,
                ancho: 0.58f,
                paleta: pal);

            var pareja = escAccion.gameObject.AddComponent<ParejaAzotea>();
            pareja.ConfigurarEnEditor(AccionAzotea.Cocinar, pA, pB, cAI, cAD, cBI, cBD, arriba, null, cuchara, 8.4f);

            var sonido = az.gameObject.AddComponent<SonidoAzotea>();
            sonido.ConfigurarEnEditor(
                CargarClips("azotea_cocinar_hervor_01", "azotea_cocinar_hervor_02", "azotea_cocinar_cuchara_01"),
                5821, 0.42f);

            var refugio = az.gameObject.AddComponent<RefugioAzotea>();
            refugio.ConfigurarEnEditor(
                "azotea-almacenes-cocinar", nombreSoporte, camino, abajo, arriba, pareja, sonido,
                centroInterior: new Vector3(0f, 1.4f, 0f),
                tamanoInterior: new Vector3(anchoX - 0.3f, 3.2f, fondoZ - 0.3f),
                telasPista: telasPista.ToArray(),
                humosPista: humos,
                origenHumo: origenHumo);
        }

        // =========================================================================
        // 4. BARRIO VIEJO · AZOTEA 4: AFINAR UN INSTRUMENTO DE NOCHE (EsquinaCurva_CentroOeste)
        // =========================================================================

        static void ConstruirAzoteaBarrioViejoAfinar(Scene escena, Transform raiz)
        {
            const string nombreSoporte = "EsquinaCurva_CentroOeste";
            Transform soporte = BuscarEdificioSoporte(escena, nombreSoporte);

            // Construida en el sistema local de EsquinaCurva_CentroOeste (techoY=7.12, centro z=-0.85, frente +Z en +1.80).
            const float techoY = 7.12f;
            const float anchoX = 7.30f;
            const float fondoZ = 5.30f;
            const float offsetZSoporte = -0.85f;

            Transform az = MaterialesBase.Contenedor("Azotea_BarrioViejo_Afinar", raiz);
            az.SetPositionAndRotation(
                soporte.TransformPoint(new Vector3(0f, techoY, offsetZSoporte)),
                soporte.rotation);
            ProtegerAzoteaDeDespejarVista(az);

            PaletaAzotea pal = PaletaAfinar;

            Material matEstucoNoche = MaterialGris("Az_BarrioViejo_EstucoGris", 0.40f);
            Material matPiedraNoche = MaterialGris("Az_BarrioViejo_PiedraGris", 0.30f);
            Caja("AnexoTraseroSolido", az, 0f, -(techoY + 0.22f) * 0.5f, -1.15f, anchoX - 0.06f, techoY - 0.22f, 2.95f, matEstucoNoche, true);
            Caja("ZocaloTraseroSolido", az, 0f, -techoY + 0.38f, -1.15f, anchoX + 0.02f, 0.76f, 3.02f, matPiedraNoche, false);

            // Pretil nocturno más bajo y abierto (0,88 m) con pilastras esquineras finas; entrada abierta por el frente (+Z) hacia la calle transitada.
            var perfil = new PerfilPretil { Altura = 0.88f, Grosor = 0.22f, GrosorAlbarda = 0.055f, ExtraEsquinas = 0.22f };
            ConstruirCajaArquitectonica(
                az, anchoX, fondoZ,
                alturaCuelloGris: 1.75f,
                perfil: perfil,
                pal: pal,
                valorGrisExterior: 0.40f,
                valorGrisBajo: 0.32f,
                ladoEntrada: LadoPretil.Norte,
                desplazamientoEntrada: -2.55f);

            Material matMadera = MaterialRanuraProp("madera", pal);
            Material matAcento = MaterialRanuraProp("acento", pal);
            Material matTelaA = MaterialRanuraProp("tela_a", pal);
            Material matTelaB = MaterialRanuraProp("tela_b", pal);

            // Manta nocturna de retazos irregulares (sin alfombra circular).
            InstanciarProp("azotea_manta_retazos", az, new Vector3(0.32f, 0.0f, -0.35f), new Vector3(0f, -12f, 0f), "MantaRetazos", pal, proyectarSombra: false);

            // Vegetación nocturna variada y asimétrica (agave alto, jardinera trasera y colgante sobre caja).
            InstanciarProp("azotea_maceta_alta_agave", az, new Vector3(2.68f, 0.0f, -1.88f), new Vector3(0f, 30f, 0f), "AgaveNocheSE", pal, escala: Vector3.one * 0.96f);
            InstanciarProp("azotea_jardinera_hierbas", az, new Vector3(-2.10f, 0.0f, -2.02f), new Vector3(0f, 12f, 0f), "JardineraNocheSO", pal);
            Caja("CajonMacetaNE", az, 2.52f, 0.19f, 1.78f, 0.48f, 0.38f, 0.46f, matMadera, true);
            InstanciarProp("azotea_maceta_colgante", az, new Vector3(2.52f, 0.38f, 1.78f), new Vector3(0f, -135f, 0f), "ColganteNocheNE", pal, proyectarSombra: false, escala: Vector3.one * 0.85f);
            InstanciarProp("azotea_taburete", az, new Vector3(-1.35f, 0.0f, 0.35f), new Vector3(0f, 20f, 0f), "TabureteSitioLibre", pal, conColision: true);

            // PISTA DESDE LA CALLE: chal pintado con pliegues y linterna cálida en el pretil frontal (+Z), despejando el paso de entrada (-2.55).
            var telasPista = new List<Transform>();
            Transform pistaChal = InstanciarProp("azotea_tela_cornisa", az,
                new Vector3(0.55f, perfil.Altura, fondoZ * 0.5f + 0.02f), Vector3.zero,
                "PistaCalle_ChalNoche", pal, proyectarSombra: false, escala: new Vector3(1.02f, 0.96f, 1f), matTelaAOverride: matAcento);
            telasPista.Add(pistaChal);

            Caja("ReflejoCornisaAmbar", az, -0.75f, perfil.Altura + 0.02f, fondoZ * 0.5f - 0.04f, 1.95f, 0.07f, 0.28f, matTelaA, false, sombra: false);
            InstanciarProp("azotea_linterna", az, new Vector3(-0.75f, perfil.Altura + 0.04f, fondoZ * 0.5f - 0.14f), new Vector3(0f, 18f, 0f), "LinternaPretil", pal);

            Transform escAccion = MaterialesBase.Contenedor("Accion_Afinar", az);
            escAccion.localPosition = new Vector3(0.32f, 0.0f, -0.38f);
            escAccion.localRotation = Quaternion.Euler(0f, -12f, 0f);

            InstanciarProp("azotea_taburete", escAccion, new Vector3(-0.48f, 0.0f, -0.18f), new Vector3(0f, 24f, 0f), "TabureteMusico", pal);
            InstanciarProp("azotea_taburete", escAccion, new Vector3(0.56f, 0.0f, -0.06f), new Vector3(0f, -34f, 0f), "TabureteCompanera", pal);
            Caja("TarimaCajon", escAccion, 0.64f, 0.07f, 0.32f, 0.44f, 0.14f, 0.42f, matMadera, true);
            InstanciarProp("azotea_cajon", escAccion, new Vector3(0.64f, 0.14f, 0.32f), new Vector3(0f, -38f, 0f), "CajonPercusion", pal, conColision: true);

            Caja("CajaLinterna", escAccion, -0.05f, 0.19f, 0.62f, 0.44f, 0.38f, 0.40f, matMadera, true);
            InstanciarProp("azotea_linterna", escAccion, new Vector3(-0.05f, 0.38f, 0.62f), new Vector3(0f, -15f, 0f), "LinternaCentral", pal);

            Transform pA = InstanciarPersonaAzotea(
                "Assets/PortSemblant/Personajes/Mundo5/HabitanteVecino.prefab",
                escAccion, new Vector3(-0.48f, 0.0f, -0.18f), 24f, "PersonaA_Afinador", pal,
                colorPrenda: pal.Secundario,
                colorSecundaria: new Color(0.78f, 0.74f, 0.68f),
                colorCuerpo: new Color(0.76f, 0.54f, 0.38f),
                valorCuerpo: 0.56f,
                colorOscuro: new Color(0.20f, 0.16f, 0.18f),
                rostroFbx: "azotea_rostro_d",
                centroCabezaRaiz: new Vector3(0f, 1.51f, 0.03f),
                radiosCabeza: new Vector3(0.098f, 0.112f, 0.108f));

            Transform pB = InstanciarPersonaAzotea(
                "Assets/PortSemblant/Personajes/Mundo5/VecinaYaViviaAqui.prefab",
                escAccion, new Vector3(0.56f, 0.0f, -0.06f), -34f, "PersonaB_Escucha", pal,
                colorPrenda: pal.Acento,
                colorSecundaria: pal.Primario,
                colorCuerpo: new Color(0.62f, 0.42f, 0.30f),
                valorCuerpo: 0.48f,
                colorOscuro: new Color(0.18f, 0.14f, 0.16f),
                rostroFbx: "azotea_rostro_a",
                centroCabezaRaiz: new Vector3(0f, 1.55f, 0.03f),
                radiosCabeza: new Vector3(0.098f, 0.112f, 0.108f));

            Transform cuatro = InstanciarProp("azotea_cuatro", pA,
                new Vector3(-0.04f, 0.78f, 0.30f), new Vector3(-8f, 0f, -18f), "CuatroPintado", pal);

            Transform cuaderno = Caja("CuadernoAcordes", pB, -0.15f, 0.74f, 0.26f, 0.28f, 0.03f, 0.22f, matTelaB, false, sombra: false);
            cuaderno.localRotation = Quaternion.Euler(14f, -12f, 4f);

            Transform cAI = CrearAncla("Contacto_Clavija", cuatro, new Vector3(-0.50f, 0.03f, 0.02f));
            Transform cAD = CrearAncla("Contacto_Cuerdas", cuatro, new Vector3(0.10f, 0.0f, 0.075f));
            Transform cBI = CrearAncla("Contacto_Cuaderno", cuaderno, new Vector3(0f, 0.025f, 0f));
            Transform cBD = CrearAncla("Contacto_Cajon", escAccion, new Vector3(0.62f, 0.675f, 0.29f));

            // CAMINO DE TINTA EN LA CALLE TRANSITADA: arranca en los adoquines frente a la fachada principal (+Z)
            // y sube por el paño luminoso exterior de ala_izq (rotY=+24°, completamente libre de ventanas y marcos).
            float s24 = Mathf.Sin(24f * Mathf.Deg2Rad);
            float c24 = Mathf.Cos(24f * Mathf.Deg2Rad);
            Vector3 rightAlaLoc = new(c24, 0f, -s24);
            Vector3 fwdAlaLoc = new(s24, 0f, c24);
            Vector3 pieAlaLoc = new Vector3(-2.35f, 0f, 0.58f) + rightAlaLoc * (-0.88f) + fwdAlaLoc * 1.24f;

            Vector3 normalAlaMundo = soporte.TransformDirection(fwdAlaLoc).normalized;
            Vector3 normalFrenteMundo = soporte.TransformDirection(Vector3.forward).normalized;
            float zFrenteSoporte = offsetZSoporte + fondoZ * 0.5f; // +1.80

            Vector3 Sop(Vector3 p) => soporte.TransformPoint(p);

            var puntosDef = new[]
            {
                new PuntoCaminoDef { PosMundo = Sop(pieAlaLoc + fwdAlaLoc * 1.45f + Vector3.up * 0.04f), NormalMundo = Vector3.up },
                new PuntoCaminoDef { PosMundo = Sop(pieAlaLoc + fwdAlaLoc * 0.22f + Vector3.up * 0.04f), NormalMundo = Vector3.up },
                new PuntoCaminoDef { PosMundo = Sop(pieAlaLoc + fwdAlaLoc * 0.05f + Vector3.up * 0.34f), NormalMundo = normalAlaMundo },
                new PuntoCaminoDef { PosMundo = Sop(pieAlaLoc + fwdAlaLoc * 0.05f + Vector3.up * 2.90f), NormalMundo = normalAlaMundo },
                new PuntoCaminoDef { PosMundo = Sop(pieAlaLoc + fwdAlaLoc * 0.34f + Vector3.up * 5.65f), NormalMundo = normalAlaMundo },
                new PuntoCaminoDef { PosMundo = Sop(new Vector3(-2.55f, techoY + 0.64f, zFrenteSoporte + 0.10f)), NormalMundo = (normalFrenteMundo + Vector3.up).normalized },
                new PuntoCaminoDef { PosMundo = Sop(new Vector3(-2.55f, techoY + 0.60f, zFrenteSoporte - 0.36f)), NormalMundo = Vector3.up },
                new PuntoCaminoDef { PosMundo = Sop(new Vector3(-2.55f, techoY + 0.04f, zFrenteSoporte - 0.88f)), NormalMundo = Vector3.up },
            };

            var (camino, abajo, arriba) = CrearCaminoDeTinta(
                az, "azotea-barrio-viejo-afinar",
                posAbajoMundo: Sop(pieAlaLoc + fwdAlaLoc * 1.92f + Vector3.up * 0.02f),
                dirHaciaParedMundo: -normalAlaMundo,
                posArribaMundo: Sop(new Vector3(-2.45f, techoY + 0.02f, zFrenteSoporte - 1.32f)),
                dirHaciaInteriorMundo: soporte.TransformDirection(new Vector3(0.65f, 0f, -0.76f)),
                puntosDef: puntosDef,
                ancho: 0.58f,
                paleta: pal);

            var pareja = escAccion.gameObject.AddComponent<ParejaAzotea>();
            pareja.ConfigurarEnEditor(AccionAzotea.Afinar, pA, pB, cAI, cAD, cBI, cBD, arriba, null, cuatro, 11.2f);

            var sonido = az.gameObject.AddComponent<SonidoAzotea>();
            sonido.ConfigurarEnEditor(
                CargarClips("azotea_afinar_cuerda_01", "azotea_afinar_cuerda_02", "azotea_afinar_cuerda_03", "azotea_afinar_cajon_01"),
                5831, 0.40f);

            var refugio = az.gameObject.AddComponent<RefugioAzotea>();
            refugio.ConfigurarEnEditor(
                "azotea-barrio-viejo-afinar", nombreSoporte, camino, abajo, arriba, pareja, sonido,
                centroInterior: new Vector3(0f, 1.4f, 0f),
                tamanoInterior: new Vector3(anchoX - 0.3f, 3.2f, fondoZ - 0.3f),
                telasPista: telasPista.ToArray());
        }

        // =========================================================================
        // ARQUITECTURA DE AZOTEA: SUELO CON COLISIÓN, PRETILES VARIADOS Y CONTENCIÓN
        // =========================================================================

        enum LadoPretil { Este, Oeste, Norte, Sur }

        static void ConstruirCajaArquitectonica(
            Transform az,
            float anchoX,
            float fondoZ,
            float alturaCuelloGris,
            PerfilPretil perfil,
            PaletaAzotea pal,
            float valorGrisExterior,
            float valorGrisBajo,
            LadoPretil ladoEntrada,
            float desplazamientoEntrada)
        {
            Transform arq = MaterialesBase.Contenedor("Arquitectura", az);

            float hx = anchoX * 0.5f;
            float hz = fondoZ * 0.5f;
            float grosorPretil = perfil.Grosor;
            float alturaPretil = perfil.Altura;

            Material matGrisExt = MaterialGris($"Az_{pal.Clave}_GrisExt", valorGrisExterior);
            Material matGrisBajo = MaterialGris($"Az_{pal.Clave}_GrisBajo", valorGrisBajo);
            Material matSuelo = MaterialPintado($"Az_{pal.Clave}_Suelo", pal.EsNoche ? 0.80f : 0.88f, pal.Suelo);
            Material matPretilInt = MaterialPintado($"Az_{pal.Clave}_PretilInt", pal.EsNoche ? 0.78f : 0.82f, pal.PretilInt);
            Material matAlbarda = MaterialPintado($"Az_{pal.Clave}_Albarda", pal.EsNoche ? 0.68f : 0.62f, pal.Barro);
            Material matZocaloInt = MaterialPintado($"Az_{pal.Clave}_ZocaloInt", pal.EsNoche ? 0.62f : 0.56f, pal.Secundario);

            if (alturaCuelloGris > 0.05f)
            {
                Caja("CuelloGrisEdificio", arq, 0f, -alturaCuelloGris * 0.5f - 0.20f, 0f,
                    anchoX + 0.04f, alturaCuelloGris, fondoZ + 0.04f, matGrisBajo, colision: false, sombra: false);
            }

            // Losa firme del suelo con colisión (y = 0 exacto en cara superior; sin sombra propia ni fugas).
            Caja("SueloAzotea", arq, 0f, -0.14f, 0f, anchoX - 0.14f, 0.28f, fondoZ - 0.14f, matSuelo, colision: true, sombra: false);

            // Cenefa pintada en el perímetro interior del suelo.
            float margenCenefa = grosorPretil + 0.08f;
            Caja("CenefaSueloN", arq, 0f, 0.008f, hz - margenCenefa, anchoX - margenCenefa * 2f + 0.10f, 0.016f, 0.18f, matZocaloInt, false, false);
            Caja("CenefaSueloS", arq, 0f, 0.008f, -hz + margenCenefa, anchoX - margenCenefa * 2f + 0.10f, 0.016f, 0.18f, matZocaloInt, false, false);
            Caja("CenefaSueloE", arq, hx - margenCenefa, 0.008f, 0f, 0.18f, 0.016f, fondoZ - margenCenefa * 2f + 0.10f, matZocaloInt, false, false);
            Caja("CenefaSueloO", arq, -hx + margenCenefa, 0.008f, 0f, 0.18f, 0.016f, fondoZ - margenCenefa * 2f + 0.10f, matZocaloInt, false, false);

            // Cuatro pretiles sellados en esquinas con proporciones propias de cada edificio.
            float gExt = grosorPretil * 0.54f;
            float gInt = grosorPretil * 0.46f;
            ConstruirPretilLado(arq, "PretilNorte", true, hz - grosorPretil * 0.5f, anchoX, alturaPretil, grosorPretil, perfil.GrosorAlbarda, gExt, +1f,
                matGrisExt, matPretilInt, matAlbarda, ladoEntrada == LadoPretil.Norte, desplazamientoEntrada);
            ConstruirPretilLado(arq, "PretilSur", true, -hz + grosorPretil * 0.5f, anchoX, alturaPretil, grosorPretil, perfil.GrosorAlbarda, gExt, -1f,
                matGrisExt, matPretilInt, matAlbarda, ladoEntrada == LadoPretil.Sur, desplazamientoEntrada);
            ConstruirPretilLado(arq, "PretilEste", false, hx - grosorPretil * 0.5f, fondoZ - gExt * 2f, alturaPretil, grosorPretil, perfil.GrosorAlbarda, gInt, +1f,
                matGrisExt, matPretilInt, matAlbarda, ladoEntrada == LadoPretil.Este, desplazamientoEntrada);
            ConstruirPretilLado(arq, "PretilOeste", false, -hx + grosorPretil * 0.5f, fondoZ - gExt * 2f, alturaPretil, grosorPretil, perfil.GrosorAlbarda, gInt, -1f,
                matGrisExt, matPretilInt, matAlbarda, ladoEntrada == LadoPretil.Oeste, desplazamientoEntrada);

            // Pilastras de remate en esquinas si el perfil arquitectónico del edificio las lleva.
            if (perfil.ExtraEsquinas > 0.02f)
            {
                float hPilar = alturaPretil + perfil.ExtraEsquinas;
                float anchoP = grosorPretil + 0.06f;
                float ox = hx - anchoP * 0.5f + 0.01f;
                float oz = hz - anchoP * 0.5f + 0.01f;
                int idxP = 0;
                foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    Caja($"PilarEsquina_{idxP++}", arq, sx * ox, hPilar * 0.5f, sz * oz,
                        anchoP, hPilar, anchoP, matGrisExt, colision: false, sombra: false);
                }
            }

            // Barreras invisibles continuas de seguridad desde y=0.35 hasta y=3.55 (cubren también el rebaje de entrada al saltar,
            // mientras la mancha de tinta con CharacterController desactivado pasa sin obstáculos).
            Transform seg = MaterialesBase.Contenedor("LimitesSeguridadAzotea", az);
            float bordeX = hx - grosorPretil * 0.45f;
            float bordeZ = hz - grosorPretil * 0.45f;
            CrearBarreraSeguridad(seg, "SeguridadNorte", new Vector3(0f, 1.95f, bordeZ), new Vector3(anchoX + 0.25f, 3.20f, 0.30f));
            CrearBarreraSeguridad(seg, "SeguridadSur", new Vector3(0f, 1.95f, -bordeZ), new Vector3(anchoX + 0.25f, 3.20f, 0.30f));
            CrearBarreraSeguridad(seg, "SeguridadEste", new Vector3(bordeX, 1.95f, 0f), new Vector3(0.30f, 3.20f, fondoZ + 0.25f));
            CrearBarreraSeguridad(seg, "SeguridadOeste", new Vector3(-bordeX, 1.95f, 0f), new Vector3(0.30f, 3.20f, fondoZ + 0.25f));

            // Combina molduras estáticas sin colisión (cenefas, interior de pretiles, albardas, pilares de esquina)
            // dejando intactos SueloAzotea y los colisionadores exteriores Pretil*_Ext.
            var protegidosArq = new HashSet<Transform>();
            Transform sueloAz = arq.Find("SueloAzotea");
            if (sueloAz) protegidosArq.Add(sueloAz);
            string escenaAz = az.gameObject.scene.IsValid() ? az.gameObject.scene.name : "Azoteas";
            OptimizadorEscenas46.CombinarPorZonas(
                escenaAz,
                "AzoteaArq_" + pal.Clave,
                arq,
                arq.GetComponentsInChildren<MeshFilter>(false),
                _ => pal.Clave,
                contenedorLotes: arq,
                protegidos: protegidosArq,
                separarColisionador: false,
                limpiarSobrantes: true);
        }

        static void ConstruirPretilLado(
            Transform padre,
            string nombre,
            bool ejeX,
            float coordFija,
            float largoTotal,
            float alto,
            float grosor,
            float grosorAlbarda,
            float recorteIntEsquinas,
            float signoExterior,
            Material matExtGris,
            Material matIntPint,
            Material matAlbarda,
            bool tienePaso,
            float centroPaso)
        {
            const float anchoPaso = 1.06f;
            float mitad = largoTotal * 0.5f;

            void Tramo(string suf, float a, float b, float h)
            {
                float len = b - a;
                if (len < 0.08f) return;
                float mid = (a + b) * 0.5f;
                float gExt = grosor * 0.54f;
                float gInt = grosor * 0.46f;
                float offExt = signoExterior * (grosor * 0.5f - gExt * 0.5f);
                float offInt = -signoExterior * (grosor * 0.5f - gInt * 0.5f);

                float aInt = Mathf.Max(a, -mitad + recorteIntEsquinas);
                float bInt = Mathf.Min(b, mitad - recorteIntEsquinas);
                float lenInt = bInt - aInt;
                float midInt = (aInt + bInt) * 0.5f;

                float aAlb = Mathf.Max(a, -mitad + 0.04f);
                float bAlb = Mathf.Min(b, mitad - 0.04f);
                float lenAlb = bAlb - aAlb;
                float midAlb = (aAlb + bAlb) * 0.5f;

                const float faldilla = 0.24f;
                float altoExt = h + faldilla;
                float yCentroExt = (h - faldilla) * 0.5f;

                if (ejeX)
                {
                    Caja($"{nombre}_{suf}_Ext", padre, mid, yCentroExt, coordFija + offExt, len, altoExt, gExt, matExtGris, colision: true, sombra: false);
                    if (lenInt > 0.04f)
                        Caja($"{nombre}_{suf}_Int", padre, midInt, h * 0.5f, coordFija + offInt, lenInt, h, gInt, matIntPint, colision: false, sombra: false);
                    if (lenAlb > 0.04f)
                        Caja($"{nombre}_{suf}_Alb", padre, midAlb, h + grosorAlbarda * 0.5f, coordFija - signoExterior * 0.03f, lenAlb, grosorAlbarda, grosor * 0.68f, matAlbarda, colision: false, sombra: false);
                }
                else
                {
                    Caja($"{nombre}_{suf}_Ext", padre, coordFija + offExt, yCentroExt, mid, gExt, altoExt, len, matExtGris, colision: true, sombra: false);
                    if (lenInt > 0.04f)
                        Caja($"{nombre}_{suf}_Int", padre, coordFija + offInt, h * 0.5f, midInt, gInt, h, lenInt, matIntPint, colision: false, sombra: false);
                    if (lenAlb > 0.04f)
                        Caja($"{nombre}_{suf}_Alb", padre, coordFija - signoExterior * 0.03f, h + grosorAlbarda * 0.5f, midAlb, grosor * 0.68f, grosorAlbarda, lenAlb, matAlbarda, colision: false, sombra: false);
                }
            }

            if (!tienePaso)
            {
                Tramo("Completo", -mitad, mitad, alto);
                return;
            }

            float p0 = Mathf.Clamp(centroPaso - anchoPaso * 0.5f, -mitad + 0.25f, mitad - 0.25f);
            float p1 = Mathf.Clamp(centroPaso + anchoPaso * 0.5f, p0 + 0.4f, mitad - 0.15f);
            Tramo("A", -mitad, p0, alto);
            Tramo("Umbral", p0, p1, 0.56f);
            Tramo("B", p1, mitad, alto);
        }

        static void CrearBarreraSeguridad(Transform padre, string nombre, Vector3 centroLocal, Vector3 tamano)
        {
            var go = new GameObject(nombre);
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = centroLocal;
            go.AddComponent<BoxCollider>().size = tamano;
        }

        static void ProtegerAzoteaDeDespejarVista(Transform az)
        {
            // DespejarVista ignora jerarquías con Animator: protege suelo, pretiles, muebles y RasgosRostro al acercar la cámara libre.
            var anim = az.gameObject.AddComponent<Animator>();
            anim.enabled = false;
        }

        static Transform CrearAncla(string nombre, Transform padre, Vector3 posLocal)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            return go.transform;
        }
    }
}
