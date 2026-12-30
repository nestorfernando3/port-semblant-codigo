using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Mercado;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Importa los FBX de escondites y sorpresas de <c>Modelos/MercadoJuego/</c> con materiales compartidos
    /// de <c>PortSemblant/Grisalla</c> y construye los rincones, pasillos y cosas tirables de las ocho familias
    /// dentro de <c>Mercado.unity</c>, dejando despejadas todas las visuales de los seis signos y el paso.
    /// </summary>
    public static class ConstruirMercadoEscondites
    {
        public const string CarpetaFbx = "Assets/PortSemblant/Modelos/MercadoJuego/";
        public const string CarpetaPrefabs = CarpetaFbx + "Prefabs/";

        static readonly string[] NombresFbx =
        {
            "mercado_lona",
            "mercado_balde",
            "mercado_tapa_balde",
            "mercado_barril",
            "mercado_sarten",
            "mercado_gaviota",
            "mercado_toldo_marco",
            "mercado_toldo_lona",
            "mercado_gato",
            "mercado_zapato",
            "mercado_botella",
            "mercado_olla",
            "mercado_cangrejo",
        };

        public static Dictionary<string, GameObject> AsegurarPrefabs()
        {
            Directory.CreateDirectory(CarpetaPrefabs);
            FabricaDeModelos.PrepararMaterialesCompartidos();

            var prefabs = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            foreach (string nombre in NombresFbx)
            {
                string rutaFbx = CarpetaFbx + nombre + ".fbx";
                if (!File.Exists(rutaFbx))
                    throw new FileNotFoundException("Falta el FBX del Mercado: " + rutaFbx);

                ConfigurarImportador(rutaFbx);
                prefabs[nombre] = CrearOActualizarPrefab(nombre, rutaFbx);
            }

            AssetDatabase.SaveAssets();
            return prefabs;
        }

        public static void ConstruirEnMercado(Transform raizMercado, MaterialesBase m)
        {
            Dictionary<string, GameObject> prefabs = AsegurarPrefabs();
            Transform cont = MaterialesBase.Contenedor("Escondites y rincones del mercado", raizMercado);

            GameObject pLona = prefabs["mercado_lona"];
            GameObject pBalde = prefabs["mercado_balde"];
            GameObject pTapa = prefabs["mercado_tapa_balde"];
            GameObject pBarril = prefabs["mercado_barril"];
            GameObject pSarten = prefabs["mercado_sarten"];
            GameObject pGaviota = prefabs["mercado_gaviota"];
            GameObject pToldoMarco = prefabs["mercado_toldo_marco"];
            GameObject pToldoLona = prefabs["mercado_toldo_lona"];
            GameObject pGato = prefabs["mercado_gato"];
            GameObject pZapato = prefabs["mercado_zapato"];
            GameObject pBotella = prefabs["mercado_botella"];
            GameObject pOlla = prefabs["mercado_olla"];
            GameObject pCangrejo = prefabs["mercado_cangrejo"];
            GameObject pPezVivo = FabricaDeModelos.CargarPrefab("Pez_Vivo");

            Material matMadera = FabricaDeModelos.MaterialModelo("Modelo_Madera") ?? m.Mostrador;
            Material matMaderaOsc = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;
            Material matHierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material matCuerda = FabricaDeModelos.MaterialModelo("Modelo_Cuerda") ?? m.Tinta;
            Material matTela = FabricaDeModelos.MaterialModelo("Modelo_Tela") ?? m.Toldo;
            Material matAgua = FabricaDeModelos.MaterialModelo("Modelo_Agua") ?? m.Claro;

            // ---- 1. FAMILIA GAVIOTA (5 junto a las cestas para la búsqueda 1 + 1 extra en la nave) ----
            Transform grpGaviotas = MaterialesBase.Contenedor("Familia: Gaviotas", cont);
            var posasEntrada = new[]
            {
                new Vector3(-7.8f, 0.72f, 7.8f),
                new Vector3(-3.8f, 0.64f, 8.6f),
                new Vector3(-2.2f, 1.00f, 6.2f),
                new Vector3(-9.1f, 0.66f, 3.6f),
                new Vector3(-4.4f, 0.62f, 2.0f),
            };
            // Tres posas vacías reales en la entrada para que una gaviota espantada nunca flote ni se pose sobre la de papel.
            var posasEscape = new[]
            {
                new Vector3(-6.0f, 0.68f, 9.2f),
                new Vector3(-2.5f, 0.68f, 2.5f),
                new Vector3(-8.8f, 0.68f, 6.2f),
            };
            for (int e = 0; e < posasEscape.Length; e++)
                CrearPosaMadera(grpGaviotas, "PosaEscapeGaviota_" + e, new Vector3(posasEscape[e].x, 0f, posasEscape[e].z), posasEscape[e].y, matMadera, matMaderaOsc, e * 29f + 7f);

            float[] girosGav = { 135f, 195f, -130f, 65f, 25f };
            for (int i = 0; i < posasEntrada.Length; i++)
            {
                Vector3 posBase = new(posasEntrada[i].x, 0f, posasEntrada[i].z);
                float h = posasEntrada[i].y;
                if (i == 2)
                    InstanciarPrefab(pBarril, grpGaviotas, posBase, 12f, "PosaBarrilGaviota_" + i, conColision: true, colTam: new Vector3(0.76f, 1.0f, 0.76f));
                else
                    CrearPosaMadera(grpGaviotas, "PosaGaviota_" + i, posBase, h, matMadera, matMaderaOsc, i * 19f);

                var alternas = new[]
                {
                    posasEscape[i % posasEscape.Length],
                    posasEscape[(i + 1) % posasEscape.Length],
                    posasEntrada[i],
                };
                CrearGaviotaTirable(grpGaviotas, "gaviota_" + i, posasEntrada[i], girosGav[i], pGaviota, alternas);
            }

            // Gaviota extra en el rincón sur-este de la nave (despejada de toldo_2 y del pasillo central).
            CrearPosaMadera(grpGaviotas, "PosaGaviotaNave", new Vector3(8.2f, 0f, 10.4f), 0.72f, matMadera, matMaderaOsc, -22f);
            CrearPosaMadera(grpGaviotas, "PosaGaviotaNaveAlt", new Vector3(5.8f, 0f, 10.2f), 0.72f, matMadera, matMaderaOsc, 14f);
            CrearGaviotaTirable(grpGaviotas, "gaviota_5", new Vector3(8.2f, 0.72f, 10.4f), -125f, pGaviota, new[]
            {
                new Vector3(5.8f, 0.72f, 10.2f),
                new Vector3(8.2f, 0.72f, 10.4f),
            });

            // ---- 2. FAMILIA LONA (7 lonas: 5 en la nave y 2 en los recovecos W1 y E3) ----
            Transform grpLonas = MaterialesBase.Contenedor("Familia: Lonas", cont);
            var defsLonas = new (string id, Vector3 pos, float giro, TipoSorpresaMercado sorp, GameObject pref)[]
            {
                ("lona_0", new Vector3(3.4f, 0f, 15.8f), -18f, TipoSorpresaMercado.NaranjasRodando, null),
                ("lona_1", new Vector3(-18.6f, 0f, 12.6f), 26f, TipoSorpresaMercado.DurmienteBosteza, null),
                ("lona_2", new Vector3(-3.2f, 0f, 15.8f), 12f, TipoSorpresaMercado.GatoCorriendo, pGato),
                ("lona_3", new Vector3(15.6f, 0f, 26.2f), -34f, TipoSorpresaMercado.OllaRodando, pOlla),
                ("lona_4", new Vector3(-3.2f, 0f, 32.8f), 18f, TipoSorpresaMercado.PajarosAlVuelo, null),
                ("lona_5", new Vector3(3.6f, 0f, 24.4f), -14f, TipoSorpresaMercado.CangrejoLateral, pCangrejo),
                ("lona_6", new Vector3(-3.2f, 0f, 37.6f), 24f, TipoSorpresaMercado.NubeDeSal, null),
            };
            foreach (var d in defsLonas)
                CrearLonaTirable(grpLonas, d.id, d.pos, d.giro, pLona, d.sorp, d.pref, matMaderaOsc);

            // ---- 3. FAMILIA TAPA DE BALDE (6 en Patio de los Baldes en rejilla 2x3 + 1 extra) ----
            Transform grpBaldes = MaterialesBase.Contenedor("Familia: Baldes", cont);
            // Rejilla clara 2 x 3 en la bahía este-norte (x = 6,8 y 9,0; z = 33,2 / 35,2 / 37,2).
            var posBaldes = new[]
            {
                new Vector3(6.8f, 0f, 33.2f), // 0
                new Vector3(6.8f, 0f, 35.2f), // 1
                new Vector3(6.8f, 0f, 37.2f), // 2
                new Vector3(9.0f, 0f, 33.2f), // 3
                new Vector3(9.0f, 0f, 35.2f), // 4
                new Vector3(9.0f, 0f, 37.2f), // 5
            };
            // Tablones húmedos y regueros de agua entre baldes vecinos para leer el grafo de un vistazo.
            int[,] aristasBaldes = { { 0, 1 }, { 1, 2 }, { 3, 4 }, { 4, 5 }, { 0, 3 }, { 1, 4 }, { 2, 5 } };
            for (int e = 0; e < aristasBaldes.GetLength(0); e++)
            {
                Vector3 a = posBaldes[aristasBaldes[e, 0]];
                Vector3 b = posBaldes[aristasBaldes[e, 1]];
                Vector3 med = (a + b) * 0.5f;
                Vector3 dir = b - a;
                float largo = dir.magnitude - 0.52f;
                Transform enlace = MaterialesBase.Caja("EnlaceBaldes_" + e, grpBaldes, med.x, 0.015f, med.z, 0.24f, 0.025f, largo, matAgua, false);
                enlace.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                enlace.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            for (int i = 0; i < posBaldes.Length; i++)
                CrearBaldeTirable(grpBaldes, "balde_" + i, posBaldes[i], i * 37f, pBalde, pTapa, TipoSorpresaMercado.Ninguna, null);

            // Balde extra despejado en la esquina entre vivo y lona_3 con sorpresa de pez que salta.
            CrearBaldeTirable(grpBaldes, "balde_extra", new Vector3(8.8f, 0f, 21.8f), -25f, pBalde, pTapa, TipoSorpresaMercado.PezSalta, pPezVivo);

            // ---- 4. FAMILIA CUERDA CON COSAS COLGADAS (2 cuerdas separadas en zonas distintas de la nave + 2 tendederos) ----
            Transform grpCuerdas = MaterialesBase.Contenedor("Familia: Cuerdas", cont);
            CrearCuerdaConSartenes(grpCuerdas, "cuerda_sartenes_0", new Vector3(-3.2f, 0f, 24.4f), 90f, 4.6f, 0, pSarten, matMaderaOsc, matCuerda);
            CrearCuerdaConSartenes(grpCuerdas, "cuerda_sartenes_1", new Vector3(3.4f, 0f, 34.4f), 90f, 4.6f, 4, pSarten, matMaderaOsc, matCuerda);

            // Dos cuerdas auxiliares de tendedero en extremos despejados de la nave.
            CrearCuerdaDeMercado(grpCuerdas, "cuerda_trapos_0", new Vector3(-7.8f, 0f, 11.2f), 0f, 2.4f, pOlla, matMaderaOsc, matCuerda, matTela, TipoSorpresaMercado.PajarosAlVuelo, null);
            CrearCuerdaDeMercado(grpCuerdas, "cuerda_trapos_1", new Vector3(-3.2f, 0f, 42.2f), 0f, 2.2f, pOlla, matMaderaOsc, matCuerda, matTela, TipoSorpresaMercado.OllaRodando, pOlla);

            // ---- 5. FAMILIA TOLDO (5 toldos: 4 en la nave y toldo_3 en el recoveco E4 a cielo abierto) ----
            Transform grpToldos = MaterialesBase.Contenedor("Familia: Toldos", cont);
            var defsToldos = new (string id, Vector3 pos, float giro, TipoSorpresaMercado sorp, GameObject pref)[]
            {
                ("toldo_0", new Vector3(0.0f, 0f, 14.2f), 0f, TipoSorpresaMercado.GatoCorriendo, pGato),
                ("toldo_1", new Vector3(-7.8f, 0f, 24.2f), -90f, TipoSorpresaMercado.ZapatoViejo, pZapato),
                ("toldo_2", new Vector3(7.8f, 0f, 14.0f), 90f, TipoSorpresaMercado.BotellaRodando, pBotella),
                ("toldo_3", new Vector3(17.6f, 0f, 35.1f), 90f, TipoSorpresaMercado.OllaRodando, pOlla),
                ("toldo_4", new Vector3(0.0f, 0f, 39.2f), 180f, TipoSorpresaMercado.NaranjasRodando, null),
            };
            foreach (var d in defsToldos)
                CrearToldoTirable(grpToldos, d.id, d.pos, d.giro, pToldoMarco, pToldoLona, d.sorp, d.pref);

            // ---- 6. FAMILIA CESTA (5 cestas con al menos 2,2 m de despeje alrededor) ----
            Transform grpCestas = MaterialesBase.Contenedor("Familia: Cestas", cont);
            var defsCestas = new (string id, Vector3 pos, float giro, TipoSorpresaMercado sorp, GameObject pref)[]
            {
                ("cesta_0", new Vector3(-2.2f, 0f, 4.0f), 22f, TipoSorpresaMercado.CangrejoLateral, pCangrejo),
                ("cesta_1", new Vector3(-3.6f, 0f, 12.2f), -18f, TipoSorpresaMercado.NaranjasRodando, null),
                ("cesta_2", new Vector3(3.6f, 0f, 11.4f), 34f, TipoSorpresaMercado.PajarosAlVuelo, null),
                ("cesta_3", new Vector3(4.8f, 0f, 39.8f), -26f, TipoSorpresaMercado.ZapatoViejo, pZapato),
                ("cesta_4", new Vector3(-6.8f, 0f, 39.2f), 15f, TipoSorpresaMercado.NubeDeSal, null),
            };
            foreach (var d in defsCestas)
                CrearCestaTirable(grpCestas, d.id, d.pos, d.giro, m, d.sorp, d.pref);

            // ---- 7. FAMILIA PILA DE CAJAS (5 pilas fuera del pasillo central y despejando 2 m ante cada mostrador) ----
            Transform grpCajas = MaterialesBase.Contenedor("Familia: Pilas de cajas", cont);
            var defsCajas = new (string id, Vector3 pos, float giro, TipoSorpresaMercado sorp, GameObject pref)[]
            {
                ("cajas_0", new Vector3(5.8f, 0f, 16.4f), -14f, TipoSorpresaMercado.TorreCajasCae, null),
                ("cajas_1", new Vector3(-5.8f, 0f, 12.6f), 18f, TipoSorpresaMercado.GatoCorriendo, pGato),
                ("cajas_2", new Vector3(-5.8f, 0f, 32.0f), -22f, TipoSorpresaMercado.TorreCajasCae, null),
                ("cajas_3", new Vector3(5.8f, 0f, 27.0f), 28f, TipoSorpresaMercado.BotellaRodando, pBotella),
                ("cajas_4", new Vector3(7.6f, 0f, 41.2f), -16f, TipoSorpresaMercado.NubeDeSal, null),
            };
            foreach (var d in defsCajas)
                CrearPilaDeCajasTirable(grpCajas, d.id, d.pos, d.giro, matMadera, matMaderaOsc, d.sorp, d.pref);

            // ---- 8. FAMILIA BARRIL (4 barriles en esquinas despejadas) ----
            Transform grpBarriles = MaterialesBase.Contenedor("Familia: Barriles", cont);
            var defsBarriles = new (string id, Vector3 pos, float giro, TipoSorpresaMercado sorp, GameObject pref)[]
            {
                ("barril_0", new Vector3(-2.6f, 0f, 10.0f), 15f, TipoSorpresaMercado.ChorroBarril, null),
                ("barril_1", new Vector3(2.6f, 0f, 9.6f), -32f, TipoSorpresaMercado.DurmienteBosteza, null),
                ("barril_2", new Vector3(-8.4f, 0f, 31.8f), 44f, TipoSorpresaMercado.ChorroBarril, null),
                ("barril_3", new Vector3(8.2f, 0f, 27.0f), -18f, TipoSorpresaMercado.PezSalta, pPezVivo),
            };
            foreach (var d in defsBarriles)
                CrearBarrilTirable(grpBarriles, d.id, d.pos, d.giro, pBarril, d.sorp, d.pref);

            // ---- Mobiliario de rincones junto a pilares laterales (nunca en el pasillo central ni ante mostradores) ----
            Transform grpRincones = MaterialesBase.Contenedor("Rincones de nave", cont);
            FabricaDeModelos.RolloDeSoga(grpRincones, new Vector3(-4.6f, 0f, 16.4f), 22f, m);
            FabricaDeModelos.RolloDeSoga(grpRincones, new Vector3(4.6f, 0f, 16.4f), -34f, m);
            FabricaDeModelos.RolloDeSoga(grpRincones, new Vector3(-4.6f, 0f, 28.4f), 41f, m);
            FabricaDeModelos.RolloDeSoga(grpRincones, new Vector3(4.6f, 0f, 28.4f), -12f, m);
            FabricaDeModelos.CestaDeOficio(grpRincones, new Vector3(4.8f, 0f, 21.8f), 24f, m, "Pez_Sobre_Hielo");
            FabricaDeModelos.CestaDeOficio(grpRincones, new Vector3(-4.8f, 0f, 21.8f), -19f, m, "Pez_Frito");
        }

        static void CrearGaviotaTirable(
            Transform padre, string id, Vector3 pos, float giroY, GameObject prefabGaviota, Vector3[] posasAlternas)
        {
            Transform raiz = MaterialesBase.Contenedor("Tirable_" + id, padre);
            raiz.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            Transform visual = InstanciarPrefab(prefabGaviota, raiz, Vector3.zero, 0f, "ModeloGaviota", conColision: false);
            Transform ancla = CrearAncla(raiz, new Vector3(0f, 0.34f, 0f));

            var tirable = raiz.gameObject.AddComponent<CosaTirable>();
            tirable.ConfigurarEnEditor(id, FamiliaTirable.Gaviota, visual, ancla, 3.1f, posasGaviota: posasAlternas);
        }

        internal static void CrearLonaTirable(
            Transform padre, string id, Vector3 pos, float giroY, GameObject prefabLona,
            TipoSorpresaMercado tipoSorpresa, GameObject prefabSorpresa, Material matBase)
        {
            Transform raiz = MaterialesBase.Contenedor("Tirable_" + id, padre);
            raiz.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            // Tarima baja fija bajo la lona (colisión suave para rodearla sin atravesarla).
            MaterialesBase.Caja("TarimaLona", raiz, 0f, 0.08f, 0f, 1.04f, 0.16f, 0.86f, matBase, true);

            Transform pivoteLona = MaterialesBase.Contenedor("PivoteLona", raiz);
            pivoteLona.localPosition = new Vector3(0f, 0.06f, 0f);
            InstanciarPrefab(prefabLona, pivoteLona, Vector3.zero, 0f, "TelaLona", conColision: false);

            Transform ancla = CrearAncla(raiz, new Vector3(0.25f, 0.45f, 0.32f));
            SorpresaDeEscondite sorp = AgregarSorpresa(raiz.gameObject, tipoSorpresa, prefabSorpresa, new Vector3(0f, 0.28f, 0f));

            var tirable = raiz.gameObject.AddComponent<CosaTirable>();
            tirable.ConfigurarEnEditor(id, FamiliaTirable.Lona, pivoteLona, ancla, 3.15f, sorp);
        }

        static void CrearBaldeTirable(
            Transform padre, string id, Vector3 pos, float giroY, GameObject prefabBalde, GameObject prefabTapa,
            TipoSorpresaMercado tipoSorpresa, GameObject prefabSorpresa)
        {
            Transform raiz = MaterialesBase.Contenedor("Tirable_" + id, padre);
            raiz.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            InstanciarPrefab(prefabBalde, raiz, Vector3.zero, 0f, "CuerpoBalde", conColision: true, colTam: new Vector3(0.58f, 0.56f, 0.58f));

            Transform pivoteTapa = MaterialesBase.Contenedor("PivoteTapa", raiz);
            pivoteTapa.localPosition = new Vector3(0f, 0.55f, 0f);
            InstanciarPrefab(prefabTapa, pivoteTapa, Vector3.zero, 0f, "TapaBalde", conColision: false);

            Transform ancla = CrearAncla(raiz, new Vector3(0f, 0.62f, 0f));
            SorpresaDeEscondite sorp = AgregarSorpresa(raiz.gameObject, tipoSorpresa, prefabSorpresa, new Vector3(0f, 0.52f, 0f));

            var tirable = raiz.gameObject.AddComponent<CosaTirable>();
            tirable.ConfigurarEnEditor(id, FamiliaTirable.TapaDeBalde, pivoteTapa, ancla, 2.85f, sorp, visualTapa: pivoteTapa);
            // En Editor la tapa queda en su base cerrada; al arrancar Awake() la abre limpiamente al costado.
        }

        static void CrearCuerdaConSartenes(
            Transform padre, string idCuerda, Vector3 centro, float giroY, float ancho, int indiceInicioSarten,
            GameObject prefabSarten, Material matPoste, Material matCuerda)
        {
            Transform raiz = MaterialesBase.Contenedor("Tirable_" + idCuerda, padre);
            raiz.SetPositionAndRotation(centro, Quaternion.Euler(0f, giroY, 0f));

            float semi = ancho * 0.5f;
            MaterialesBase.Caja("PosteIzq", raiz, -semi, 1.32f, 0f, 0.11f, 2.64f, 0.11f, matPoste, true);
            MaterialesBase.Caja("PosteDer", raiz, semi, 1.32f, 0f, 0.11f, 2.64f, 0.11f, matPoste, true);

            Transform cuerdaAnim = MaterialesBase.Contenedor("CuerdaAnim", raiz);
            cuerdaAnim.localPosition = new Vector3(0f, 2.46f, 0f);
            MaterialesBase.Caja("TramoCuerda", cuerdaAnim, 0f, 0f, 0f, ancho + 0.70f, 0.04f, 0.04f, matCuerda, false);
            // Cabo colgante con asidero por fuera del poste (-semi - 0,36) para elegir la cuerda sin pelear con la primera sartén.
            MaterialesBase.Caja("CaboTirar", cuerdaAnim, -semi - 0.36f, -0.68f, 0f, 0.036f, 1.36f, 0.036f, matCuerda, false);
            MaterialesBase.Caja("AsideroCuerda", cuerdaAnim, -semi - 0.36f, -1.32f, 0f, 0.14f, 0.12f, 0.14f, matPoste, false);

            var colgantes = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float fx = Mathf.Lerp(-semi + 0.85f, semi - 0.55f, i / 3f);
                Transform piv = MaterialesBase.Contenedor("ColganteSarten_" + (indiceInicioSarten + i), cuerdaAnim);
                piv.localPosition = new Vector3(fx, -0.02f, 0f);
                MaterialesBase.Caja("Cordel", piv, 0f, -0.14f, 0f, 0.022f, 0.28f, 0.022f, matCuerda, false);

                Transform modelo = InstanciarPrefab(prefabSarten, piv, new Vector3(0f, -1.04f, 0f), 0f, "ModeloSarten", conColision: false);
                Transform anclaSarten = CrearAncla(piv, new Vector3(0f, -0.78f, 0f));

                // Cada sartén individual tiene alcance limpio (~2,15 m) y 1,07 m de separación con la vecina.
                var tSarten = piv.gameObject.AddComponent<CosaTirable>();
                tSarten.ConfigurarEnEditor(
                    "sarten_" + (indiceInicioSarten + i),
                    FamiliaTirable.CuerdaColgada,
                    piv,
                    anclaSarten,
                    2.15f,
                    piezasColgantes: new[] { modelo });

                colgantes[i] = piv;
            }

            Transform anclaCuerda = CrearAncla(raiz, new Vector3(-semi - 0.36f, 1.25f, 0f));
            var tCuerda = raiz.gameObject.AddComponent<CosaTirable>();
            tCuerda.ConfigurarEnEditor(idCuerda, FamiliaTirable.CuerdaColgada, cuerdaAnim, anclaCuerda, 2.55f, piezasColgantes: colgantes);
        }

        internal static void CrearCuerdaDeMercado(
            Transform padre, string id, Vector3 centro, float giroY, float ancho, GameObject prefabOlla,
            Material matPoste, Material matCuerda, Material matTela, TipoSorpresaMercado tipoSorpresa, GameObject prefabSorpresa)
        {
            Transform raiz = MaterialesBase.Contenedor("Tirable_" + id, padre);
            raiz.SetPositionAndRotation(centro, Quaternion.Euler(0f, giroY, 0f));

            float semi = ancho * 0.5f;
            MaterialesBase.Caja("PosteIzq", raiz, -semi, 1.28f, 0f, 0.10f, 2.56f, 0.10f, matPoste, true);
            MaterialesBase.Caja("PosteDer", raiz, semi, 1.28f, 0f, 0.10f, 2.56f, 0.10f, matPoste, true);

            Transform cuerdaAnim = MaterialesBase.Contenedor("CuerdaTrapos", raiz);
            cuerdaAnim.localPosition = new Vector3(0f, 2.38f, 0f);
            MaterialesBase.Caja("Cabo", cuerdaAnim, 0f, 0f, 0f, ancho, 0.036f, 0.036f, matCuerda, false);

            var colgantes = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                float fx = Mathf.Lerp(-semi + 0.45f, semi - 0.45f, i / 2f);
                Transform piv = MaterialesBase.Contenedor("Colgante_" + i, cuerdaAnim);
                piv.localPosition = new Vector3(fx, -0.02f, 0f);
                if (i == 1 && prefabOlla)
                    InstanciarPrefab(prefabOlla, piv, new Vector3(0f, -0.58f, 0f), 15f, "CacharroColgado", conColision: false);
                else
                    MaterialesBase.Caja("Trapo_" + i, piv, 0f, -0.34f, 0f, 0.42f, 0.62f, 0.04f, matTela, false);
                colgantes[i] = piv;
            }

            Transform ancla = CrearAncla(raiz, new Vector3(0f, 1.55f, 0f));
            SorpresaDeEscondite sorp = AgregarSorpresa(raiz.gameObject, tipoSorpresa, prefabSorpresa, new Vector3(0f, 1.45f, 0f));
            var t = raiz.gameObject.AddComponent<CosaTirable>();
            t.ConfigurarEnEditor(id, FamiliaTirable.CuerdaColgada, cuerdaAnim, ancla, 3.2f, sorp, piezasColgantes: colgantes);
        }

        static void CrearToldoTirable(
            Transform padre, string id, Vector3 pos, float giroY, GameObject prefabMarco, GameObject prefabLona,
            TipoSorpresaMercado tipoSorpresa, GameObject prefabSorpresa)
        {
            Transform raiz = MaterialesBase.Contenedor("Tirable_" + id, padre);
            raiz.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            Transform marco = InstanciarPrefab(prefabMarco, raiz, Vector3.zero, 0f, "MarcoToldo", conColision: false);
            // Solo los cuatro postes llevan colisiones delgadas en esquina para poder pasar libremente por debajo.
            foreach (float sx in new[] { -1.55f, 1.55f })
            {
                foreach (float sz in new[] { -1.15f, 1.15f })
                {
                    var col = marco.gameObject.AddComponent<BoxCollider>();
                    col.center = new Vector3(sx, 1.66f, sz);
                    col.size = new Vector3(0.18f, 3.32f, 0.18f);
                }
            }

            Transform lonaPivote = MaterialesBase.Contenedor("LonaToldo", raiz);
            lonaPivote.localPosition = new Vector3(0f, 3.26f, 0f);
            InstanciarPrefab(prefabLona, lonaPivote, Vector3.zero, 0f, "TelaToldo", conColision: false);

            // Ancla en la cuerda con borla que cuelga a la altura de la mano (~1,42 m).
            Transform ancla = CrearAncla(raiz, new Vector3(1.38f, 1.42f, -1.12f));
            SorpresaDeEscondite sorp = AgregarSorpresa(raiz.gameObject, tipoSorpresa, prefabSorpresa, new Vector3(0f, 3.35f, 0f), alturaExtra: 0.25f);

            var t = raiz.gameObject.AddComponent<CosaTirable>();
            t.ConfigurarEnEditor(id, FamiliaTirable.Toldo, lonaPivote, ancla, 3.55f, sorp);
        }

        internal static void CrearCestaTirable(
            Transform padre, string id, Vector3 pos, float giroY, MaterialesBase m,
            TipoSorpresaMercado tipoSorpresa, GameObject prefabSorpresa)
        {
            Transform raiz = MaterialesBase.Contenedor("Tirable_" + id, padre);
            raiz.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            Transform visual = FabricaDeModelos.CestaDeOficio(raiz, Vector3.zero, 0f, m, conColision: true);
            Transform ancla = CrearAncla(raiz, new Vector3(0f, 0.58f, 0f));
            SorpresaDeEscondite sorp = AgregarSorpresa(raiz.gameObject, tipoSorpresa, prefabSorpresa, new Vector3(0f, 0.42f, 0f));

            var t = raiz.gameObject.AddComponent<CosaTirable>();
            t.ConfigurarEnEditor(id, FamiliaTirable.Cesta, visual, ancla, 2.95f, sorp);
        }

        internal static void CrearPilaDeCajasTirable(
            Transform padre, string id, Vector3 pos, float giroY, Material matMadera, Material matMaderaOsc,
            TipoSorpresaMercado tipoSorpresa, GameObject prefabSorpresa)
        {
            Transform raiz = MaterialesBase.Contenedor("Tirable_" + id, padre);
            raiz.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            Transform pivote = MaterialesBase.Contenedor("PilaAnim", raiz);
            Transform c0 = MaterialesBase.Caja("CajaBase", pivote, 0f, 0.30f, 0f, 0.86f, 0.60f, 0.74f, matMadera, true);
            Transform c1 = MaterialesBase.Caja("CajaMedia", pivote, 0.04f, 0.84f, -0.02f, 0.72f, 0.48f, 0.62f, matMaderaOsc, false);
            c1.localRotation = Quaternion.Euler(0f, 11f, 0f);
            Transform c2 = MaterialesBase.Caja("CajaAlta", pivote, -0.03f, 1.28f, 0.03f, 0.56f, 0.40f, 0.50f, matMadera, false);
            c2.localRotation = Quaternion.Euler(0f, -14f, 0f);

            Transform ancla = CrearAncla(raiz, new Vector3(0f, 0.88f, 0f));
            SorpresaDeEscondite sorp = AgregarSorpresa(raiz.gameObject, tipoSorpresa, prefabSorpresa, new Vector3(0f, 0.55f, 0f));

            var t = raiz.gameObject.AddComponent<CosaTirable>();
            t.ConfigurarEnEditor(id, FamiliaTirable.PilaDeCajas, pivote, ancla, 3.1f, sorp, piezasCajas: new[] { c1, c2 });
        }

        internal static void CrearBarrilTirable(
            Transform padre, string id, Vector3 pos, float giroY, GameObject prefabBarril,
            TipoSorpresaMercado tipoSorpresa, GameObject prefabSorpresa)
        {
            Transform raiz = MaterialesBase.Contenedor("Tirable_" + id, padre);
            raiz.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            Transform visual = InstanciarPrefab(prefabBarril, raiz, Vector3.zero, 0f, "ModeloBarril", conColision: true, colTam: new Vector3(0.74f, 1.0f, 0.74f));
            Transform ancla = CrearAncla(raiz, new Vector3(0f, 0.96f, 0f));
            SorpresaDeEscondite sorp = AgregarSorpresa(raiz.gameObject, tipoSorpresa, prefabSorpresa, new Vector3(0f, 0.92f, 0f));

            var t = raiz.gameObject.AddComponent<CosaTirable>();
            t.ConfigurarEnEditor(id, FamiliaTirable.Barril, visual, ancla, 3.0f, sorp);
        }

        static void CrearPosaMadera(Transform padre, string nombre, Vector3 pos, float alto, Material madera, Material maderaOsc, float giroY)
        {
            Transform p = MaterialesBase.Contenedor(nombre, padre);
            p.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            MaterialesBase.Caja("CajaPosa", p, 0f, alto * 0.5f, 0f, 0.64f, alto, 0.56f, madera, true);
            MaterialesBase.Caja("TapaPosa", p, 0f, alto - 0.03f, 0f, 0.68f, 0.06f, 0.60f, maderaOsc, false);
        }

        static Transform CrearAncla(Transform padre, Vector3 posLocal)
        {
            Transform a = new GameObject("AnclaHilo").transform;
            a.SetParent(padre, false);
            a.localPosition = posLocal;
            return a;
        }

        static SorpresaDeEscondite AgregarSorpresa(GameObject go, TipoSorpresaMercado tipo, GameObject prefab, Vector3 origen, float alturaExtra = 0f)
        {
            if (tipo == TipoSorpresaMercado.Ninguna) return null;
            var s = go.AddComponent<SorpresaDeEscondite>();
            s.ConfigurarEnEditor(tipo, prefab, origen, alturaExtra);
            return s;
        }

        internal static Transform InstanciarPrefabAux(
            GameObject prefab, Transform padre, Vector3 posLocal, float giroY, string nombre,
            bool conColision, Vector3? colTam = null) =>
            InstanciarPrefab(prefab, padre, posLocal, giroY, nombre, conColision, colTam);

        static Transform InstanciarPrefab(
            GameObject prefab, Transform padre, Vector3 posLocal, float giroY, string nombre,
            bool conColision, Vector3? colTam = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(posLocal, Quaternion.Euler(0f, giroY, 0f));
            go.transform.localScale = Vector3.one;

            if (!conColision)
            {
                foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }
            else if (colTam.HasValue && !go.GetComponent<BoxCollider>())
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = colTam.Value;
                bc.center = new Vector3(0f, colTam.Value.y * 0.5f, 0f);
            }
            return go.transform;
        }

        static void ConfigurarImportador(string rutaFbx)
        {
            var imp = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
            if (!imp) return;

            bool cambio = false;
            void Fijar<T>(T actual, T deseado, Action aplicar)
            {
                if (!EqualityComparer<T>.Default.Equals(actual, deseado)) { aplicar(); cambio = true; }
            }

            Fijar(imp.globalScale, 1f, () => imp.globalScale = 1f);
            Fijar(imp.useFileScale, true, () => imp.useFileScale = true);
            Fijar(imp.importCameras, false, () => imp.importCameras = false);
            Fijar(imp.importLights, false, () => imp.importLights = false);
            Fijar(imp.importAnimation, false, () => imp.importAnimation = false);
            Fijar(imp.animationType, ModelImporterAnimationType.None, () => imp.animationType = ModelImporterAnimationType.None);
            Fijar(imp.importNormals, ModelImporterNormals.Import, () => imp.importNormals = ModelImporterNormals.Import);
            Fijar(imp.importTangents, ModelImporterTangents.None, () => imp.importTangents = ModelImporterTangents.None);
            Fijar(imp.addCollider, false, () => imp.addCollider = false);
            Fijar(imp.isReadable, true, () => imp.isReadable = true);
            Fijar(imp.materialImportMode, ModelImporterMaterialImportMode.ImportStandard, () => imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard);

            if (cambio) imp.SaveAndReimport();
        }

        static GameObject CrearOActualizarPrefab(string nombre, string rutaFbx)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(rutaFbx);
            if (!fbx) throw new InvalidOperationException("No se pudo cargar " + rutaFbx);

            MeshFilter[] filtros = fbx.GetComponentsInChildren<MeshFilter>(true);
            if (filtros.Length == 0)
                throw new InvalidOperationException("El FBX no tiene mallas: " + rutaFbx);

            var raiz = new GameObject(nombre);
            if (filtros.Length == 1)
            {
                MeshFilter mf = filtros[0];
                MeshRenderer mrOrigen = mf.GetComponent<MeshRenderer>();
                raiz.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                MeshRenderer mr = raiz.AddComponent<MeshRenderer>();
                mr.sharedMaterials = ResolverMateriales(mrOrigen ? mrOrigen.sharedMaterials : null);
            }
            else
            {
                foreach (MeshFilter mf in filtros)
                {
                    MeshRenderer mrOrigen = mf.GetComponent<MeshRenderer>();
                    var parte = new GameObject(mf.gameObject.name);
                    parte.transform.SetParent(raiz.transform, false);
                    parte.transform.SetLocalPositionAndRotation(mf.transform.localPosition, mf.transform.localRotation);
                    parte.transform.localScale = Vector3.one;
                    parte.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    MeshRenderer mr = parte.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = ResolverMateriales(mrOrigen ? mrOrigen.sharedMaterials : null);
                }
            }

            string rutaPrefab = CarpetaPrefabs + nombre + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, rutaPrefab);
            Object.DestroyImmediate(raiz);
            return prefab;
        }

        static Material[] ResolverMateriales(Material[] origen)
        {
            Material respaldo = FabricaDeModelos.MaterialModelo("Modelo_Piedra");
            if (origen == null || origen.Length == 0) return new[] { respaldo };

            var salida = new Material[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                string clave = origen[i] ? origen[i].name : "";
                int punto = clave.IndexOf('.');
                if (punto > 0) clave = clave.Substring(0, punto);
                clave = clave.Trim().ToLowerInvariant();

                string nombreMat = clave switch
                {
                    "madera" => "Modelo_Madera",
                    "madera_oscura" => "Modelo_Madera_Oscura",
                    "hierro" => "Modelo_Hierro",
                    "tela" => "Modelo_Tela",
                    "tela_toldo" => "Modelo_Tela_Toldo",
                    "piedra" => "Modelo_Piedra",
                    "piedra_clara" => "Modelo_Piedra_Clara",
                    "pescado" => "Modelo_Pescado",
                    "hielo" => "Modelo_Hielo",
                    "agua" => "Modelo_Agua",
                    "red" => "Modelo_Red",
                    "humo" => "Modelo_Humo",
                    "cuerda" => "Modelo_Cuerda",
                    "vidrio" => "Modelo_Vidrio",
                    _ => "Modelo_Piedra",
                };
                salida[i] = FabricaDeModelos.MaterialModelo(nombreMat) ?? respaldo;
            }
            return salida;
        }
    }
}
