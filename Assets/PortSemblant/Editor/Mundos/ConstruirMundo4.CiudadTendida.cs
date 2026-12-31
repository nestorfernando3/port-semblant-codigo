using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo4
    {
        const string ShaderHumoCiudad = "PortSemblant/Mundo4/HumoCiudad";
        const string ShaderVentanaTarde = "PortSemblant/Mundo4/VentanaTarde";
        const string ShaderMarBalcon = "PortSemblant/Mundo4/MarBalcon";

        // ---- EL BALCÓN SOBRE LA CIUDAD TENDIDA (PERFIL APROBADO + LÓGICA URBANA, BARRIOS, COSTA Y VIDA) ----

        static void ConstruirBalconYCiudadTendida(Transform raiz, MaterialesBase m)
        {
            Transform balcon = MaterialesBase.Contenedor("Balcón sobre la ciudad tendida", raiz);

            for (int i = 0; i < 4; i++)
                InstanciarPrefabMundo4("Balcon_Barandilla", balcon, new Vector3(16.0f + i * 6.0f, YCumbre, 155.55f), 0f, "BarandillaBalcon_" + i);

            FabricaDeModelos.Farol(balcon, new Vector3(12.6f, YCumbre, 154.6f), 160f);
            FabricaDeModelos.Farol(balcon, new Vector3(38.4f, YCumbre, 154.6f), -160f);
            InstanciarPrefabMundo4("Banco_Terraza", balcon, new Vector3(24.5f, YCumbre, 141.0f), 0f, "BancoBalcon");

            // Silencio del balcón: retira la tarjeta de objetivo y baja la música sin forzar ningún plano.
            var silencio = balcon.gameObject.AddComponent<SilencioDelBalcon>();
            silencio.Preparar(new Bounds(new Vector3(24.25f, YCumbre + 1.0f, 149.2f), new Vector3(21.5f, 4.0f, 15.0f)), 0.14f);

            // Contenedor de la ciudad tendida y mar del horizonte.
            Transform vista = MaterialesBase.Contenedor("Ciudad: Cuerpo tendido", raiz);
            vista.localPosition = new Vector3(25.0f, -11.5f, 320.0f);

            // Mar de atardecer pintado con oleaje continuo sin manchas circulares de ZonaDeColor.
            Material matMarBalcon = AsegurarMaterialPersonalizado("M4_Mar_Balcon", ShaderMarBalcon, mat =>
            {
                mat.SetFloat("_Valor", 0.85f);
                mat.SetFloat("_Deriva", 0.08f);
                mat.SetColor("_TinteAgua", new Color(0.84f, 0.89f, 0.92f, 1f));
                mat.SetFloat("_FuerzaTinte", 0.22f);
            });

            // Punto 5: el suelo queda en tierra natural sobria (sin teñir el monte en rojo/verde y manteniendo
            // contraste nítido en grises a 320 px), mientras el color de ZonaDeColor vive en tejados, toldos, calles y árboles.
            Material matTerrenoCuerpo = MaterialGrisallaMundo4("M4_Terreno_Cuerpo", 0.38f, 3, solo: false);
            matTerrenoCuerpo.SetColor("_ColorPropio", new Color(0.47f, 0.43f, 0.36f, 0.92f));
            EditorUtility.SetDirty(matTerrenoCuerpo);

            // Calles claras de piedra/tierra batida que recorren el costado como pliegues luminosos.
            Material matCalleCuerpo = MaterialGrisallaMundo4("M4_Calle_Cuerpo", 0.86f, 3, solo: false);
            matCalleCuerpo.SetColor("_ColorPropio", new Color(0.90f, 0.85f, 0.74f, 0.56f));
            EditorUtility.SetDirty(matCalleCuerpo);

            Material matCupulaCuerpo = MaterialGrisallaMundo4("M4_Cupula_Cuerpo", 0.22f, 0, solo: false);
            matCupulaCuerpo.SetColor("_ColorPropio", new Color(0.22f, 0.25f, 0.29f, 0.58f));
            EditorUtility.SetDirty(matCupulaCuerpo);

            // Costa lejana difuminada en la bruma del horizonte para unir la península a tierra sin robar silueta.
            Material matCostaLejana = MaterialGrisallaMundo4("M4_Costa_Lejana", 0.84f, 3, solo: false);
            matCostaLejana.SetColor("_ColorPropio", new Color(0.82f, 0.81f, 0.78f, 0.96f));
            EditorUtility.SetDirty(matCostaLejana);

            Material matArbolTronco = MaterialGrisallaMundo4("M4_Arbol_Tronco", 0.20f, 0, solo: false);
            matArbolTronco.SetColor("_ColorPropio", new Color(0.30f, 0.22f, 0.17f, 0.82f));
            EditorUtility.SetDirty(matArbolTronco);

            Material matArbolCopa = MaterialGrisallaMundo4("M4_Arbol_Copa", 0.48f, 2, solo: false);
            matArbolCopa.SetColor("_ColorPropio", new Color(0.25f, 0.54f, 0.28f, 0.62f));
            EditorUtility.SetDirty(matArbolCopa);

            Material matBarcaCasco = MaterialGrisallaMundo4("M4_Barca_Casco", 0.18f, 0, solo: false);
            matBarcaCasco.SetColor("_ColorPropio", new Color(0.28f, 0.20f, 0.15f, 0.55f));
            EditorUtility.SetDirty(matBarcaCasco);

            Material matBarcaVela = MaterialGrisallaMundo4("M4_Barca_Vela", 0.96f, 3, solo: false);
            matBarcaVela.SetColor("_ColorPropio", new Color(0.98f, 0.95f, 0.88f, 0.55f));
            EditorUtility.SetDirty(matBarcaVela);

            Material matToldoPrimario = MaterialGrisallaMundo4("M4_Toldo_Primario", 0.76f, 0, solo: false);
            matToldoPrimario.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            EditorUtility.SetDirty(matToldoPrimario);

            Material matToldoSecundario = MaterialGrisallaMundo4("M4_Toldo_Secundario", 0.82f, 1, solo: false);
            matToldoSecundario.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            EditorUtility.SetDirty(matToldoSecundario);

            Material matRopaTendida = MaterialGrisallaMundo4("M4_Ropa_Tendida", 0.94f, 1, solo: false);
            matRopaTendida.SetColor("_ColorPropio", new Color(0.98f, 0.95f, 0.88f, 0.45f));
            EditorUtility.SetDirty(matRopaTendida);

            Material matHierroPuerto = MaterialGrisallaMundo4("M4_Hierro_Puerto", 0.16f, 0, solo: false);
            matHierroPuerto.SetColor("_ColorPropio", new Color(0.18f, 0.18f, 0.22f, 0.85f));
            EditorUtility.SetDirty(matHierroPuerto);

            Material matVidrioPasaje = MaterialGrisallaMundo4("M4_Vidrio_Pasaje", 0.92f, 3, solo: false);
            matVidrioPasaje.SetColor("_ColorPropio", new Color(0.93f, 0.95f, 0.96f, 0.65f));
            EditorUtility.SetDirty(matVidrioPasaje);

            Material matHumo = AsegurarMaterialPersonalizado("M4_Humo_Ciudad", ShaderHumoCiudad, mat =>
            {
                mat.SetColor("_Color", new Color(0.92f, 0.90f, 0.85f, 0.66f));
                mat.SetColor("_Oscuro", new Color(0.32f, 0.31f, 0.33f, 0.76f));
                mat.SetFloat("_Brisa", 0.75f);
            });

            Material matVentanas = AsegurarMaterialPersonalizado("M4_Ventanas_Tarde", ShaderVentanaTarde, mat =>
            {
                mat.SetColor("_ColorCalido", new Color(1.00f, 0.86f, 0.44f, 1f));
                mat.SetColor("_ColorSuave", new Color(0.98f, 0.68f, 0.28f, 1f));
                mat.SetFloat("_Brillo", 1.48f);
            });

            OptimizadorEscenas46.ApagarSombraEn(MaterialesBase.Caja("MarHorizonte", vista, 0f, -0.55f, 320f, 2600f, 1.1f, 1500f, matMarBalcon, colision: false));

            // Punto 3: costa baja y difuminada unida por detrás de los pies y de la cabeza hasta los bordes del cuadro.
            Mesh mallaCostaFondo = AsegurarMallaCostaFondo();
            CrearMallaSimple("CostaContinuaFondo", vista, mallaCostaFondo, new[] { matCostaLejana });

            // Punto 1 y 6: península con el perfil aprobado, orilla suave con muro de muelle curvo en el brazo,
            // cuatro calles sinuosas claras (tres pliegues en el costado + avenida por el brazo), solares y ciudadela/cúpula en el hombro.
            Transform peninsula = InstanciarPrefabMundo4("Ciudad_Cuerpo_Tendido", vista, Vector3.zero, 0f,
                "PeninsulaCuerpoTendido", conColision: false, proyectarSombra: false);
            Mesh mallaCuerpo = AsegurarMallaCuerpoTendido();
            MeshFilter mfPen = peninsula.GetComponentInChildren<MeshFilter>(true);
            MeshRenderer mrPen = peninsula.GetComponentInChildren<MeshRenderer>(true);
            if (mfPen && mallaCuerpo) mfPen.sharedMesh = mallaCuerpo;
            if (mrPen) mrPen.sharedMaterials = new[] { matTerrenoCuerpo, matCalleCuerpo, matCupulaCuerpo };

            // Punto 2: los cinco barrios reconocibles reutilizando las piezas existentes, asentados en su ladera sin romper el contorno.
            // 1. Mundo 1 (Mercado y Muelle): cubierta abovedada de hierro y embarcadero junto a la mano (-34, -58).
            float yMano = AlturaCuerpoTendido(-34f, -58f);
            Transform hitoM1 = InstanciarPrefabMundo4("Mini_Mercado_Muelle", vista, new Vector3(-34f, Mathf.Max(0.25f, yMano - 0.35f), -58f), -18f,
                "HitoMini_Mundo1_MercadoMuelle", conColision: false, proyectarSombra: false);
            hitoM1.localScale = new Vector3(0.78f, 0.58f, 0.78f);

            // Muelle y espigones portuarios proyectándose desde la palma hacia el agua abierta (repite el gesto de la mano).
            Material maderaMuelle = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro;
            Transform espigones = MaterialesBase.Contenedor("EspigonesMano", vista);
            Transform muelleCentro = MaterialesBase.Caja("MuelleManoCentral", espigones, -52.5f, 0.44f, -64.2f, 23.0f, 0.72f, 2.1f, maderaMuelle, false);
            muelleCentro.localRotation = Quaternion.Euler(0f, -12f, 0f);
            Transform espigonA = MaterialesBase.Caja("EspigonManoNorte", espigones, -50.2f, 0.40f, -58.4f, 17.5f, 0.64f, 1.6f, maderaMuelle, false);
            espigonA.localRotation = Quaternion.Euler(0f, -28f, 0f);
            Transform espigonB = MaterialesBase.Caja("EspigonManoSur", espigones, -48.0f, 0.38f, -69.0f, 15.5f, 0.60f, 1.5f, maderaMuelle, false);
            espigonB.localRotation = Quaternion.Euler(0f, 6f, 0f);
            OptimizadorEscenas46.ApagarSombraEn(espigones);
            OptimizadorEscenas46.CombinarPorZonas("CiudadAlta", "EspigonesManoM4", espigones, espigones.GetComponentsInChildren<MeshFilter>(false), _ => "E", contenedorLotes: espigones, limpiarSobrantes: true);

            // 2. Mundo 2 (Almacenes): naves portuarias y grúas integradas en la terraza alta de la cadera.
            float yM2 = AlturaCuerpoTendido(-22f, -1f);
            Transform hitoM2 = InstanciarPrefabMundo4("Mini_Almacenes_Puerto", vista, new Vector3(-22f, Mathf.Max(0.8f, yM2 - 2.3f), -1f), 6f,
                "HitoMini_Mundo2_Almacenes", conColision: false, proyectarSombra: false);
            hitoM2.localScale = new Vector3(0.86f, 0.76f, 0.86f);

            // 3. Mundo 3 (Galería del Pasaje): arcada acristalada luminosa con costillas de hierro tendida en la cintura.
            float yM3 = AlturaCuerpoTendido(9f, 3.5f);
            Transform hitoM3 = InstanciarPrefabMundo4("Mini_Galeria_Pasaje", vista, new Vector3(9f, Mathf.Max(0.8f, yM3 - 0.65f), 3.5f), -10f,
                "HitoMini_Mundo3_GaleriaPasaje", conColision: false, proyectarSombra: false);
            hitoM3.localScale = new Vector3(0.98f, 0.80f, 0.98f);
            ResaltarVidrioPasaje(hitoM3, matVidrioPasaje);

            // 4. Mundo 5 (Barrio Viejo): núcleo de tejados bajos, arco y linterna hacia las piernas (-66, 0).
            float yM5 = AlturaCuerpoTendido(-66f, 0f);
            Transform hitoM5 = InstanciarPrefabMundo4("Mini_Barrio_Viejo", vista, new Vector3(-66f, Mathf.Max(0.8f, yM5 - 1.55f), 0f), 10f,
                "HitoMini_Mundo5_BarrioViejo", conColision: false, proyectarSombra: false);
            hitoM5.localScale = new Vector3(0.70f, 0.42f, 0.70f);

            // Instancia de referencia de Mini_Casa_Ciudad (para el inventario de prefabs de CiudadAlta).
            float yRef = AlturaCuerpoTendido(34f, 4f);
            Transform casaRef = InstanciarPrefabMundo4("Mini_Casa_Ciudad", vista, new Vector3(34f, Mathf.Max(0.8f, yRef - 0.35f), 4f), 10f,
                "CasaMiniReferencia", conColision: false, proyectarSombra: false);
            casaRef.localScale = Vector3.one * 0.72f;

            // Cinco zonas de color (mundos 1 a 5) con borde aguado de ZonaDeColor cubriendo tejados, toldos, calles y árboles.
            Transform zonasVista = MaterialesBase.Contenedor("ZonasDeColorCiudadTendida", vista);
            var distritos = new[]
            {
                CrearDistritoVista(zonasVista, "mundo-1", new[] { "seco", "vivo", "frito", "hielo" },
                    new Vector3(-6f, 12f, -38f), 44f, TecnicaDeColor.Acuarela, PaletaMiniMundo1),
                CrearDistritoVista(zonasVista, "mundo-2", new[] { "clave-saco-cafe" },
                    new Vector3(-22f, AlturaCuerpoTendido(-22f, 2f) - 4f, 0f), 30f, TecnicaDeColor.AcuarelaConTintaCorrida, PaletaMiniMundo2),
                CrearDistritoVista(zonasVista, "mundo-3", new[] { "postal-vendedora" },
                    new Vector3(11f, AlturaCuerpoTendido(11f, 3f) - 2f, 3f), 25f, TecnicaDeColor.Acuarela, PaletaMiniMundo3),
                CrearDistritoVista(zonasVista, "mundo-4", new[] { "nombre-ciudad" },
                    new Vector3(54f, AlturaCuerpoTendido(42f, 6f) - 6f, 8f), 40f, TecnicaDeColor.Acuarela, PaletaBiblioteca),
                CrearDistritoVista(zonasVista, "mundo-5", new[] { "casa-postal" },
                    new Vector3(-74f, AlturaCuerpoTendido(-74f, 2f) - 2f, 2f), 40f, TecnicaDeColor.Acuarela, PaletaMiniMundo5),
            };

            // Punto 1, 2 y 4: casas apretadas pared con pared siguiendo las calles, árboles en solares, barcas con velas claras,
            // toldos, ropa tendida entre tejados, mástiles marineros, ventanas encendidas y columnas de humo finas.
            GenerarUrbanismoCiudadTendida(
                out Vector4[] posCasas, out Vector3[] escCasas,
                out Vector4[] posArboles, out Vector3[] escArboles,
                out Vector4[] posBarcas, out Vector3[] escBarcas,
                out List<(Vector3 pos, float yaw, float ancho, float alto, float tono)> ventanas);

            Mesh mallaCasa = ObtenerMallaPrefabMundo4("Mini_Casa_Ciudad");
            Mesh mallaArbol = AsegurarMallaArbolCiudad();
            Mesh mallaBarca = AsegurarMallaBarcaCiudad();
            Mesh mallaDetalles = AsegurarMallaDetallesCiudad(posCasas, escCasas);
            Mesh mallaVentanas = AsegurarMallaVentanasCiudad(ventanas);
            Mesh mallaHumos = AsegurarMallaHumosCiudad();

            CrearMallaSimple("DetallesUrbanosCiudadTendida", vista, mallaDetalles,
                new[] { matToldoPrimario, matToldoSecundario, matRopaTendida, matHierroPuerto });
            CrearMallaSimple("VentanasTardeCiudad", vista, mallaVentanas, new[] { matVentanas });
            CrearMallaSimple("HumosCiudadTendida", vista, mallaHumos, new[] { matHumo });

            var vistaComp = vista.gameObject.AddComponent<VistaCiudadTendida>();
            vistaComp.Preparar(
                mallaCasa,
                new[] { matMiniCasaMuro, matMiniCasaTecho, matMiniCasaPiedra },
                posCasas, escCasas, distritos);
            vistaComp.PrepararVidaInstanciada(
                mallaArbol, new[] { matArbolTronco, matArbolCopa }, posArboles, escArboles,
                mallaBarca, new[] { matBarcaCasco, matBarcaVela }, posBarcas, escBarcas);

            // Dos dirigibles de Le Catalogue en las esquinas altas del cielo: nunca cruzan la silueta del cuerpo.
            Transform cielo = MaterialesBase.Contenedor("ZepelinesAtardecer", raiz);
            Transform zep0 = CrearZepelinImpreso(cielo, new Vector3(-126f, 76f, 385f), -18f, "ZepelinAtardecer_0", m);
            zep0.localScale = Vector3.one * 0.62f;
            Transform zep1 = CrearZepelinImpreso(cielo, new Vector3(168f, 80f, 405f), 16f, "ZepelinAtardecer_1", m);
            zep1.localScale = Vector3.one * 0.58f;
        }

        static void ResaltarVidrioPasaje(Transform pasaje, Material matVidrioPasaje)
        {
            if (!pasaje || !matVidrioPasaje) return;
            foreach (Renderer r in pasaje.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool cambia = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] && mats[i].name.IndexOf("Vidrio", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        mats[i] = matVidrioPasaje;
                        cambia = true;
                    }
                }
                if (cambia) r.sharedMaterials = mats;
            }
        }

        // ---- CURVAS DE CALLES SINUOSAS (PLIEGUES DEL CUERPO + AVENIDA DEL BRAZO) ----

        static Vector2[] MuestrearCalleCostado(float xInicio, float xFin, int pasos, float fracPendiente, float ondaAmp, float ondaFase)
        {
            var pts = new List<Vector2>(pasos + 1);
            for (int i = 0; i <= pasos; i++)
            {
                float t = (float)i / pasos;
                float x = Mathf.Lerp(xInicio, xFin, t);
                EvaluarEspinaCuerpo(x, out float hEsp, out float zEsp, out float rFrente, out _);
                if (hEsp < 1.2f) continue;
                float z = zEsp - rFrente * fracPendiente + Mathf.Sin(x * 0.068f + ondaFase) * ondaAmp;
                float zMinSegura = zEsp - rFrente * 0.85f;
                float zMaxSegura = zEsp - 2.6f;
                z = Mathf.Clamp(z, zMinSegura, zMaxSegura);
                if (AlturaCuerpoTendido(x, z) >= 1.2f)
                    pts.Add(new Vector2(x, z));
            }
            return pts.ToArray();
        }

        static readonly Vector2[] PuntosAvenidaBrazo =
        {
            new(38f,   6.0f),
            new(33f,  -4.0f),
            new(26f, -15.5f),
            new(16f, -26.5f),
            new( 4f, -36.5f),
            new(-9f, -45.0f),
            new(-21f, -52.5f),
            new(-32f, -58.0f),
            new(-37f, -60.5f),
        };

        // Contorno suave (Catmull-Rom) de ambas orillas del brazo tendido para el muro de muelle sin escalera.
        static Vector2[] CurvaOrillaBrazoSur()
        {
            Vector2[] control =
            {
                new( 42f,  -8.0f),
                new( 34f, -18.5f),
                new( 24f, -28.0f),
                new( 12f, -38.5f),
                new( -3f, -48.0f),
                new(-18f, -56.5f),
                new(-30f, -62.5f),
                new(-40f, -65.5f),
                new(-43f, -61.5f),
            };
            return SubdividirCatmull2D(control, 7);
        }

        static Vector2[] CurvaOrillaBrazoNorte()
        {
            Vector2[] control =
            {
                new( 23f, -10.5f),
                new( 12f, -22.5f),
                new( -1f, -33.5f),
                new(-14f, -42.5f),
                new(-26f, -49.5f),
                new(-37f, -54.2f),
                new(-42f, -57.5f),
            };
            return SubdividirCatmull2D(control, 7);
        }

        static Vector2[] SubdividirCatmull2D(Vector2[] pts, int subdiv)
        {
            int n = pts.Length;
            var res = new List<Vector2>((n - 1) * subdiv + 1);
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 p0 = pts[Mathf.Max(0, i - 1)];
                Vector2 p1 = pts[i];
                Vector2 p2 = pts[i + 1];
                Vector2 p3 = pts[Mathf.Min(n - 1, i + 2)];
                int lim = i == n - 2 ? subdiv : subdiv - 1;
                for (int s = 0; s <= lim; s++)
                {
                    float u = (float)s / subdiv;
                    float u2 = u * u, u3 = u2 * u;
                    Vector2 q = 0.5f * ((2f * p1) + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
                    res.Add(q);
                }
            }
            return res.ToArray();
        }

        // ---- GENERACIÓN DE CASAS APRETADAS POR CALLES, ÁRBOLES, BARCAS Y VENTANAS ----

        static void GenerarUrbanismoCiudadTendida(
            out Vector4[] posCasas, out Vector3[] escCasas,
            out Vector4[] posArboles, out Vector3[] escArboles,
            out Vector4[] posBarcas, out Vector3[] escBarcas,
            out List<(Vector3 pos, float yaw, float ancho, float alto, float tono)> ventanas)
        {
            var listaPos = new List<Vector4>(4200);
            var listaEsc = new List<Vector3>(4200);
            var listaArbPos = new List<Vector4>(650);
            var listaArbEsc = new List<Vector3>(650);
            var listaBarPos = new List<Vector4>(24);
            var listaBarEsc = new List<Vector3>(24);
            var listaVentanas = new List<(Vector3, float, float, float, float)>(620);

            var azar = new System.Random(491);

            Vector2[] calleRibera = MuestrearCalleCostado(-98f, 89f, 52, 0.77f, 0.65f, 0.4f);
            Vector2[] calleMedia = MuestrearCalleCostado(-90f, 87f, 52, 0.50f, 0.85f, 1.8f);
            Vector2[] calleAlta = MuestrearCalleCostado(-76f, 84f, 48, 0.24f, 0.65f, 3.1f);
            Vector2[] avBrazo = SubdividirCatmull2D(PuntosAvenidaBrazo, 5);

            Vector2[][] todasCalles = { calleRibera, calleMedia, calleAlta, avBrazo };
            float[] anchosCalles = { 2.2f, 2.3f, 2.0f, 2.35f };

            bool CercaDeHito(float x, float z)
            {
                if (Vector2.Distance(new(x, z), new(-34f, -58f)) < 5.2f) return true; // Mercado
                if (Vector2.Distance(new(x, z), new(-22f, 1.0f)) < 4.4f) return true; // Almacenes (casas trepan hasta su pie)
                if (Vector2.Distance(new(x, z), new(9f, 3.5f)) < 4.8f) return true;   // Pasaje
                if (Vector2.Distance(new(x, z), new(41f, 8f)) < 4.8f) return true;    // Ciudadela / cúpula
                if (Vector2.Distance(new(x, z), new(-66f, 0f)) < 4.0f) return true;   // Barrio Viejo núcleo
                if (Vector2.Distance(new(x, z), new(34f, 4f)) < 2.2f) return true;    // Casa referencia
                return false;
            }

            bool EnZonaVerdeOSolar(float x, float z)
            {
                // Solares y arboledas claras entre barrios (cuello, entre cadera y piernas, mirador de la ensenada, pie).
                if (x > 58f && x < 65f && z > -4f) return true;
                if (x > -44f && x < -39f && z > -3f && z < 5f) return true;
                if (x > -1f && x < 4f && z < -4f && z > -12f) return true;
                if (x < -101f) return true;
                return false;
            }

            float DistMinCalle(float x, float z)
            {
                float mejor = 999f;
                var p = new Vector2(x, z);
                for (int c = 0; c < todasCalles.Length; c++)
                {
                    Vector2[] pts = todasCalles[c];
                    float medioAncho = anchosCalles[c] * 0.5f;
                    for (int i = 0; i < pts.Length - 1; i++)
                    {
                        float d = DistPuntoSegmento2D(p, pts[i], pts[i + 1]) - medioAncho;
                        if (d < mejor) mejor = d;
                    }
                }
                return mejor;
            }

            var ocupacion = new HashSet<long>();
            bool IntentarColocarCasa(float x, float z, float yaw, float sx, float sy, float sz, bool permitirApretada, bool generarVentana)
            {
                float y = AlturaCuerpoTendido(x, z);
                if (y < 1.10f) return false;
                if (CercaDeHito(x, z)) return false;

                EvaluarEspinaCuerpo(x, out float hEsp, out float zEsp, out _, out _);
                // Mantiene limpia la arista superior contra el cielo para preservar la silueta aprobada.
                if (z > zEsp - 1.85f && z > -8f) return false;

                float pasoCelda = permitirApretada ? 1.18f : 1.35f;
                int cx = Mathf.RoundToInt(x / pasoCelda);
                int cz = Mathf.RoundToInt(z / pasoCelda);
                long clave = ((long)cx << 32) ^ (uint)cz;
                if (!ocupacion.Add(clave)) return false;

                if (z > zEsp - 4.4f && z > -6f && hEsp > 8f)
                    sy = Mathf.Min(sy, 0.44f);

                float baseY = y - 0.22f;
                listaPos.Add(new Vector4(x, baseY, z, yaw));
                listaEsc.Add(new Vector3(sx, sy, sz));

                // Punto 4: ~26 % de fachadas mirando al mar encienden ventanas cálidas de tarde.
                if (generarVentana && azar.NextDouble() < 0.26)
                {
                    float rad = yaw * Mathf.Deg2Rad;
                    Vector3 frente = new(-Mathf.Sin(rad), 0f, -Mathf.Cos(rad));
                    if (frente.z > 0.12f) frente = -frente;
                    Vector3 lado = new(-frente.z, 0f, frente.x);
                    float distFrente = 1.32f * sz + 0.16f;
                    float altVent = baseY + (1.08f + (float)azar.NextDouble() * 0.96f) * sy;
                    float yawVent = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
                    float tono = (float)azar.NextDouble();
                    Vector3 pVent = new Vector3(x, altVent, z) + frente * distFrente + lado * ((float)(azar.NextDouble() - 0.5) * 1.0f * sx);
                    listaVentanas.Add((pVent, yawVent, 0.58f + (float)azar.NextDouble() * 0.26f, 0.54f + (float)azar.NextDouble() * 0.24f, tono));
                }
                return true;
            }

            // 1. HILERAS APRETADAS PARED CON PARED BORDANDO LAS CUATRO CALLES SINUOSAS.
            for (int c = 0; c < todasCalles.Length; c++)
            {
                Vector2[] pts = todasCalles[c];
                bool esBrazo = c == 3;
                float semiAncho = anchosCalles[c] * 0.5f;
                int contador = 0;

                for (int i = 0; i < pts.Length - 1; i++)
                {
                    Vector2 a = pts[i];
                    Vector2 b = pts[i + 1];
                    float largo = Vector2.Distance(a, b);
                    if (largo < 0.16f) continue;
                    Vector2 dir = (b - a) / largo;
                    Vector2 perp = new(-dir.y, dir.x);
                    float yawCalle = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;

                    float paso = esBrazo ? 1.45f : 1.48f;
                    int pasosSeg = Mathf.Max(1, Mathf.FloorToInt(largo / paso));
                    for (int s = 0; s < pasosSeg; s++)
                    {
                        contador++;
                        if (contador % 12 == 0) continue;

                        Vector2 centro = Vector2.Lerp(a, b, (s + 0.5f) / pasosSeg);
                        if (EnZonaVerdeOSolar(centro.x, centro.y)) continue;

                        for (int lado = -1; lado <= 1; lado += 2)
                        {
                            // Pegadas justo al bordillo de la calzada para enmarcar cada calle como un pliegue nítido.
                            float sep = semiAncho + (esBrazo ? 1.05f : 1.12f);
                            Vector2 pos = centro + perp * (lado * sep);
                            if (EnZonaVerdeOSolar(pos.x, pos.y)) continue;
                            if (DistMinCalle(pos.x, pos.y) < 0.08f) continue;

                            EstiloCasaPorBarrio(pos.x, pos.y, esBrazo, azar, out float sx, out float sy, out float sz);
                            float yawCasa = yawCalle + (lado > 0 ? 0f : 180f) + (float)(azar.NextDouble() - 0.5) * 5f;
                            IntentarColocarCasa(pos.x, pos.y, yawCasa, sx, sy, sz, permitirApretada: true, generarVentana: true);
                        }
                    }
                }
            }

            // 2. TEJIDO URBANO MUY TUPIDO EN TODAS LAS MANZANAS ENTRE CALLES (sin laderas peladas en cadera, hombro ni cabeza).
            for (float gx = -104f; gx <= 92f; gx += 1.45f)
            {
                for (float gz = -66f; gz <= 22f; gz += 1.48f)
                {
                    float x = gx + (float)(azar.NextDouble() - 0.5) * 0.45f;
                    float z = gz + (float)(azar.NextDouble() - 0.5) * 0.45f;
                    float y = AlturaCuerpoTendido(x, z);
                    if (y < 1.15f) continue;

                    // Deja solo la cinta nítida de las cuatro calles (sin zonas muertas alrededor).
                    if (DistMinCalle(x, z) < 0.14f) continue;

                    if (EnZonaVerdeOSolar(x, z))
                    {
                        if (azar.NextDouble() < 0.65 && !CercaDeHito(x, z))
                        {
                            EvaluarEspinaCuerpo(x, out _, out float zEspA, out _, out _);
                            if (z < zEspA - 1.5f)
                            {
                                float escA = 0.82f + (float)azar.NextDouble() * 0.68f;
                                listaArbPos.Add(new Vector4(x, y - 0.24f, z, (float)azar.NextDouble() * 360f));
                                listaArbEsc.Add(new Vector3(escA, escA * (0.88f + (float)azar.NextDouble() * 0.35f), escA));
                            }
                        }
                        continue;
                    }

                    bool esBrazo = z < -15f;
                    EvaluarEspinaCuerpo(x, out _, out float zEsp, out _, out _);
                    if (z > zEsp - 1.90f && !esBrazo) continue;

                    // Arboledas intercaladas entre bloques y solares (~12 %).
                    if (azar.NextDouble() < 0.12 && !CercaDeHito(x, z))
                    {
                        float escA = 0.72f + (float)azar.NextDouble() * 0.52f;
                        listaArbPos.Add(new Vector4(x, y - 0.22f, z, (float)azar.NextDouble() * 360f));
                        listaArbEsc.Add(new Vector3(escA, escA * (0.90f + (float)azar.NextDouble() * 0.30f), escA));
                        continue;
                    }

                    float dyDx = AlturaCuerpoTendido(x + 1.5f, z) - AlturaCuerpoTendido(x - 1.5f, z);
                    float dyDz = AlturaCuerpoTendido(x, z + 1.5f) - AlturaCuerpoTendido(x, z - 1.5f);
                    float yawNivel = Mathf.Atan2(-dyDz, dyDx) * Mathf.Rad2Deg + (float)(azar.NextDouble() - 0.5) * 9f;

                    EstiloCasaPorBarrio(x, z, esBrazo, azar, out float sx, out float sy, out float sz);
                    IntentarColocarCasa(x, z, yawNivel, sx, sy, sz, permitirApretada: false, generarVentana: true);
                }
            }

            // 3. ARBOLEDAS COSTERAS EN PARQUES, CUELLO, SOLARES Y BORDES DE BARRIO.
            Vector2[] arboledas =
            {
                new(60f, 3f), new(62f, 6f), new(58f, 8f), new(64f, 4f), new(56f, 2f), new(63f, 9f),
                new(-42f, 1f), new(-44f, 4f), new(-40f, 5f), new(-39f, -2f), new(-45f, -1f),
                new(1f, -6f), new(5f, -5f), new(-2f, -4f), new(14f, -3f), new(18f, -5f),
                new(-101f, -2f), new(-105f, -1f), new(-97f, -3f), new(-107f, 0f),
                new(31f, -14f), new(23f, -24f), new(5f, -38f), new(-14f, -47f),
                new(75f, 4f), new(85f, 5f), new(71f, 2f), new(88f, 3f),
                new(-14f, -5f), new(-30f, -6f), new(-56f, -4f), new(-76f, -3f),
                new(26f, 9f), new(30f, 10f), new(-24f, 6f), new(-16f, 5f),
            };
            foreach (Vector2 a in arboledas)
            {
                for (int k = 0; k < 4; k++)
                {
                    float tx = a.x + (float)(azar.NextDouble() - 0.5) * 4.8f;
                    float tz = a.y + (float)(azar.NextDouble() - 0.5) * 4.0f;
                    float ty = AlturaCuerpoTendido(tx, tz);
                    if (ty < 1.0f || CercaDeHito(tx, tz)) continue;
                    EvaluarEspinaCuerpo(tx, out _, out float zEspT, out _, out _);
                    if (tz > zEspT - 1.8f && tz > -8f) continue;
                    if (DistMinCalle(tx, tz) < 0.22f) continue;
                    float sc = 0.80f + (float)azar.NextDouble() * 0.65f;
                    listaArbPos.Add(new Vector4(tx, ty - 0.22f, tz, (float)azar.NextDouble() * 360f));
                    listaArbEsc.Add(new Vector3(sc, sc * (0.90f + (float)azar.NextDouble() * 0.35f), sc));
                }
            }

            // 4. BARCAS CON VELAS LUMINOSAS EN LA ENSENADA Y JUNTO AL MUELLE-MANO (instanciadas en GPU).
            (float x, float z, float yaw, float esc)[] barcas =
            {
                (-16f, -25f,  22f, 1.15f),
                ( -7f, -20f, -34f, 1.05f),
                (  3f, -17f,  14f, 1.08f),
                ( 11f, -20f, -18f, 0.96f),
                (-28f, -31f,  40f, 1.18f),
                (-40f, -37f, -12f, 1.12f),
                (-18f, -34f,  65f, 0.96f),
                ( -3f, -27f, -52f, 1.04f),
                (-48f, -49f,  18f, 1.24f),
                (-56f, -55f, -26f, 1.16f),
                (-45f, -72f,  12f, 1.12f),
                (-30f, -68f, -40f, 1.05f),
                (-64f, -62f,  30f, 1.20f),
                (-74f, -22f,  -8f, 1.02f),
                (-54f, -26f,  28f, 1.04f),
                (-24f, -19f, -16f, 1.00f),
            };
            foreach (var b in barcas)
            {
                if (AlturaCuerpoTendido(b.x, b.z) > 0.25f) continue;
                listaBarPos.Add(new Vector4(b.x, 0.08f, b.z, b.yaw));
                listaBarEsc.Add(Vector3.one * b.esc);
            }

            posCasas = listaPos.ToArray();
            escCasas = listaEsc.ToArray();
            posArboles = listaArbPos.ToArray();
            escArboles = listaArbEsc.ToArray();
            posBarcas = listaBarPos.ToArray();
            escBarcas = listaBarEsc.ToArray();
            ventanas = listaVentanas;
        }

        static void EstiloCasaPorBarrio(float x, float z, bool esBrazo, System.Random azar, out float sx, out float sy, out float sz)
        {
            if (esBrazo)
            {
                sx = 0.66f + (float)azar.NextDouble() * 0.24f;
                sy = 0.42f + (float)azar.NextDouble() * 0.22f;
                sz = 0.60f + (float)azar.NextDouble() * 0.22f;
                return;
            }
            if (x < -42f)
            {
                // Barrio Viejo hacia las piernas: tejados bajos, anchos y apretados pared con pared.
                sx = 0.82f + (float)azar.NextDouble() * 0.28f;
                sy = 0.45f + (float)azar.NextDouble() * 0.18f;
                sz = 0.74f + (float)azar.NextDouble() * 0.24f;
                return;
            }
            if (x < -4f)
            {
                // Cadera / Almacenes: manzanas portuarias densas.
                sx = 0.84f + (float)azar.NextDouble() * 0.28f;
                sy = 0.56f + (float)azar.NextDouble() * 0.26f;
                sz = 0.76f + (float)azar.NextDouble() * 0.24f;
                return;
            }
            if (x < 24f)
            {
                // Cintura / Pasaje: casas escalonadas apretadas en torno a la arcada.
                sx = 0.78f + (float)azar.NextDouble() * 0.26f;
                sy = 0.52f + (float)azar.NextDouble() * 0.26f;
                sz = 0.70f + (float)azar.NextDouble() * 0.24f;
                return;
            }
            if (x < 56f)
            {
                // Hombro / Ciudad Alta: casas esbeltas y compactas rodeando la ciudadela y cúpula.
                sx = 0.82f + (float)azar.NextDouble() * 0.28f;
                sy = 0.62f + (float)azar.NextDouble() * 0.30f;
                sz = 0.74f + (float)azar.NextDouble() * 0.24f;
                return;
            }
            // Cabeza: caserío compacto costero.
            sx = 0.74f + (float)azar.NextDouble() * 0.26f;
            sy = 0.48f + (float)azar.NextDouble() * 0.24f;
            sz = 0.68f + (float)azar.NextDouble() * 0.22f;
        }

        static float DistPuntoSegmento2D(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float l2 = ab.sqrMagnitude;
            if (l2 < 1e-6f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
            return Vector2.Distance(p, a + ab * t);
        }

        // ---- MALLA DEL CUERPO TENDIDO (ORILLA SUAVE + MURO DE MUELLE + CALLES COMO PLIEGUES + CIUDADELA/CÚPULA) ----

        static float AlturaRawCuerpoTendido(float x, float z)
        {
            static (float d, float t) DistSeg(float px, float pz, float ax, float az, float bx, float bz)
            {
                float vx = bx - ax, vz = bz - az;
                float l2 = vx * vx + vz * vz;
                if (l2 < 1e-6f) return (Mathf.Sqrt((px - ax) * (px - ax) + (pz - az) * (pz - az)), 0f);
                float t = Mathf.Clamp01(((px - ax) * vx + (pz - az) * vz) / l2);
                float qx = ax + vx * t, qz = az + vz * t;
                return (Mathf.Sqrt((px - qx) * (px - qx) + (pz - qz) * (pz - qz)), t);
            }
            static float SmoothMax(float a, float b, float k)
            {
                float diff = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
                return Mathf.Max(a, b) + diff * diff * k * 0.25f;
            }

            EvaluarEspinaCuerpo(x, out float hEsp, out float zEsp, out float rFrente, out float rDorso);
            float hCuerpo = 0f;
            if (hEsp > 0.01f)
            {
                float rad = z < zEsp ? rFrente : rDorso;
                float u = Mathf.Abs(z - zEsp) / rad;
                if (u < 1f)
                    hCuerpo = hEsp * Mathf.Pow(1f - u * u, 0.56f);
            }

            var tramos = new (float ax, float az, float bx, float bz, float h0, float h1, float rad)[]
            {
                ( 41f,   8f,  25f, -17f, 21.0f, 10.0f,  8.8f),
                ( 25f, -17f,  -2f, -41f, 10.0f,  5.6f,  6.2f),
                ( -2f, -41f, -26f, -55f,  5.6f,  3.5f,  4.3f),
                (-26f, -55f, -36f, -60f,  3.5f,  3.7f,  5.2f),
            };
            float hBrazo = 0f;
            for (int i = 0; i < tramos.Length; i++)
            {
                var tr = tramos[i];
                var (d, t) = DistSeg(x, z, tr.ax, tr.az, tr.bx, tr.bz);
                float hm = Mathf.Lerp(tr.h0, tr.h1, t);
                float u = d / tr.rad;
                if (u < 1.35f)
                {
                    float hs = hm * Mathf.Exp(-Mathf.Pow(u, 2.35f));
                    if (hs > hBrazo) hBrazo = hs;
                }
            }

            float kEff = Mathf.Min(5.2f, Mathf.Min(hCuerpo, hBrazo) * 3.5f);
            float h = kEff > 0.001f ? SmoothMax(hCuerpo, hBrazo, kEff) : Mathf.Max(hCuerpo, hBrazo);

            float ond = (Mathf.Sin(x * 0.07f + z * 0.055f) * 0.55f + Mathf.Cos(x * 0.042f - z * 0.08f) * 0.45f) * 0.30f;
            if (h > 2.5f) h += ond * Mathf.Min(1f, (h - 2.5f) / 10.0f);
            return h;
        }

        static float AlturaCuerpoTendido(float x, float z)
        {
            float h = AlturaRawCuerpoTendido(x, z);
            return h <= 0.35f ? 0f : Mathf.Max(0f, h - 0.35f);
        }

        static Mesh AsegurarMallaCuerpoTendido()
        {
            Directory.CreateDirectory(CarpetaMallasMundo4);
            string ruta = CarpetaMallasMundo4 + "Malla_CuerpoTendido.asset";
            Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            bool crear = !malla;
            if (crear) malla = new Mesh { name = "Malla_CuerpoTendido" };
            else malla.Clear();

            const int nx = 160;
            const int nz = 92;
            const float xMin = -124f, xMax = 106f;
            const float zMin = -82f, zMax = 40f;

            var verts = new List<Vector3>((nx + 1) * (nz + 1) + 3400);
            var uvs = new List<Vector2>((nx + 1) * (nz + 1) + 3400);
            var trisTerreno = new List<int>(nx * nz * 6);
            var trisCallesYMuros = new List<int>(6000);
            var trisCiudadelaHierro = new List<int>(900);

            for (int iz = 0; iz <= nz; iz++)
            {
                float vz = (float)iz / nz;
                float z = Mathf.Lerp(zMin, zMax, vz);
                float envZ = Mathf.Min(1f, Mathf.Min(iz / 2.5f, (nz - iz) / 2.5f));
                for (int ix = 0; ix <= nx; ix++)
                {
                    float vx = (float)ix / nx;
                    float x = Mathf.Lerp(xMin, xMax, vx);
                    float envX = Mathf.Min(1f, Mathf.Min(ix / 2.5f, (nx - ix) / 2.5f));
                    float hRaw = AlturaRawCuerpoTendido(x, z) * Mathf.Min(envX, envZ);
                    float y = hRaw <= 0.35f
                        ? Mathf.Lerp(-3.0f, -0.05f, Mathf.Pow(Mathf.Clamp01(hRaw / 0.35f), 0.72f))
                        : (hRaw - 0.35f);
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(vx, vz));
                }
            }

            int stride = nx + 1;
            for (int iz = 0; iz < nz; iz++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    int i0 = iz * stride + ix;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    trisTerreno.Add(i0); trisTerreno.Add(i2); trisTerreno.Add(i1);
                    trisTerreno.Add(i1); trisTerreno.Add(i2); trisTerreno.Add(i3);
                }
            }

            // Submalla 1: tres calles sinuosas claras con murete de terraza que recorren todo el costado como pliegues
            // de tela, más la avenida bajando por el brazo hasta el Mercado y el muelle.
            AnadirCintaCalleConMuro(verts, uvs, trisCallesYMuros, MuestrearCalleCostado(-98f, 89f, 52, 0.77f, 0.65f, 0.4f), 2.50f, 0.62f, 2.3f);
            AnadirCintaCalleConMuro(verts, uvs, trisCallesYMuros, MuestrearCalleCostado(-90f, 87f, 52, 0.50f, 0.85f, 1.8f), 2.70f, 0.70f, 2.5f);
            AnadirCintaCalleConMuro(verts, uvs, trisCallesYMuros, MuestrearCalleCostado(-76f, 84f, 48, 0.24f, 0.65f, 3.1f), 2.30f, 0.64f, 2.1f);
            AnadirCintaCalleConMuro(verts, uvs, trisCallesYMuros, SubdividirCatmull2D(PuntosAvenidaBrazo, 5), 2.55f, 0.44f, 1.5f);

            // Punto 6: muro de muelle continuo y curvo suavizando ambas orillas del brazo (cero escalera).
            AnadirMuroMuelleCurvo(verts, uvs, trisCallesYMuros, CurvaOrillaBrazoSur(), anchoPaseo: 2.2f, alturaMuro: 1.65f, profundidadAgua: -2.2f, haciaAfueraDerecha: false);
            AnadirMuroMuelleCurvo(verts, uvs, trisCallesYMuros, CurvaOrillaBrazoNorte(), anchoPaseo: 1.8f, alturaMuro: 1.45f, profundidadAgua: -2.0f, haciaAfueraDerecha: true);

            // Solares aterrazados entre barrios (cuello, cintura baja, pliegue cadera-piernas).
            AnadirSolarTerrazado(verts, uvs, trisCallesYMuros, 60f, 5f, 7.5f, 4.5f, 8f);
            AnadirSolarTerrazado(verts, uvs, trisCallesYMuros, -42f, 2f, 7.0f, 4.2f, -10f);
            AnadirSolarTerrazado(verts, uvs, trisCallesYMuros, 4f, -4f, 8.2f, 4.4f, -6f);

            // Punto 2: Ciudadela y cúpula de la Ciudad Alta en el hombro (x = 41, z = 8).
            AnadirCiudadelaYCupulaHombro(verts, uvs, trisCallesYMuros, trisCiudadelaHierro, 41f, 8f);

            malla.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            malla.subMeshCount = 3;
            malla.SetVertices(verts);
            malla.SetUVs(0, uvs);
            malla.SetTriangles(trisTerreno, 0);
            malla.SetTriangles(trisCallesYMuros, 1);
            malla.SetTriangles(trisCiudadelaHierro, 2);
            malla.RecalculateNormals();
            malla.RecalculateBounds();

            if (crear) AssetDatabase.CreateAsset(malla, ruta);
            else EditorUtility.SetDirty(malla);
            return malla;
        }

        static void AnadirCintaCalleConMuro(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector2[] puntos, float ancho, float extraY, float alturaMuro)
        {
            if (puntos == null || puntos.Length < 2) return;
            int baseIdx = verts.Count;
            // Calzada inclinada levemente hacia la cámara + murete de contención claro para leerse como cinta continua.
            for (int i = 0; i < puntos.Length; i++)
            {
                Vector2 dir = i == 0 ? (puntos[1] - puntos[0])
                    : (i == puntos.Length - 1 ? (puntos[i] - puntos[i - 1]) : (puntos[i + 1] - puntos[i - 1]));
                if (dir.sqrMagnitude < 1e-5f) dir = Vector2.right;
                dir.Normalize();
                Vector2 perp = new(-dir.y, dir.x);
                if (perp.y < 0f) perp = -perp;

                Vector2 arriba = puntos[i] + perp * (ancho * 0.5f);
                Vector2 abajo = puntos[i] - perp * (ancho * 0.5f);
                float yC = AlturaCuerpoTendido(puntos[i].x, puntos[i].y) + extraY;
                float yArr = Mathf.Max(yC + 0.45f, AlturaCuerpoTendido(arriba.x, arriba.y) + extraY * 0.9f);
                float yAbj = Mathf.Max(yC - 0.15f, AlturaCuerpoTendido(abajo.x, abajo.y) + extraY * 1.05f);
                float yPie = Mathf.Min(yAbj - alturaMuro, AlturaCuerpoTendido(abajo.x, abajo.y) - 1.0f);

                float u = (float)i / (puntos.Length - 1);
                verts.Add(new Vector3(arriba.x, yArr, arriba.y));
                uvs.Add(new Vector2(u, 0f));
                verts.Add(new Vector3(abajo.x, yAbj, abajo.y));
                uvs.Add(new Vector2(u, 0.55f));
                verts.Add(new Vector3(abajo.x - perp.x * 0.26f, yPie, abajo.y - perp.y * 0.26f));
                uvs.Add(new Vector2(u, 1f));
            }

            for (int i = 0; i < puntos.Length - 1; i++)
            {
                int r0 = baseIdx + i * 3;
                int r1 = baseIdx + (i + 1) * 3;
                tris.Add(r0); tris.Add(r0 + 1); tris.Add(r1);
                tris.Add(r1); tris.Add(r0 + 1); tris.Add(r1 + 1);
                tris.Add(r0 + 1); tris.Add(r0 + 2); tris.Add(r1 + 1);
                tris.Add(r1 + 1); tris.Add(r0 + 2); tris.Add(r1 + 2);
            }
        }

        static void AnadirMuroMuelleCurvo(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector2[] curva, float anchoPaseo, float alturaMuro, float profundidadAgua, bool haciaAfueraDerecha)
        {
            if (curva == null || curva.Length < 2) return;
            int baseIdx = verts.Count;
            for (int i = 0; i < curva.Length; i++)
            {
                Vector2 dir = i == 0 ? (curva[1] - curva[0])
                    : (i == curva.Length - 1 ? (curva[i] - curva[i - 1]) : (curva[i + 1] - curva[i - 1]));
                if (dir.sqrMagnitude < 1e-5f) dir = Vector2.left;
                dir.Normalize();
                Vector2 fuera = haciaAfueraDerecha ? new Vector2(dir.y, -dir.x) : new Vector2(-dir.y, dir.x);

                Vector2 bordeMar = curva[i] + fuera * 0.75f;
                Vector2 bordeTierra = curva[i] - fuera * anchoPaseo;
                float yTierra = Mathf.Max(alturaMuro + 0.12f, AlturaCuerpoTendido(bordeTierra.x, bordeTierra.y) + 0.22f);
                float yCorona = alturaMuro;

                float u = (float)i / (curva.Length - 1);
                verts.Add(new Vector3(bordeTierra.x, yTierra, bordeTierra.y));
                uvs.Add(new Vector2(u, 0f));
                verts.Add(new Vector3(bordeMar.x, yCorona, bordeMar.y));
                uvs.Add(new Vector2(u, 0.55f));
                verts.Add(new Vector3(bordeMar.x + fuera.x * 0.35f, profundidadAgua, bordeMar.y + fuera.y * 0.35f));
                uvs.Add(new Vector2(u, 1f));
            }

            for (int i = 0; i < curva.Length - 1; i++)
            {
                int r0 = baseIdx + i * 3;
                int r1 = baseIdx + (i + 1) * 3;
                if (haciaAfueraDerecha)
                {
                    tris.Add(r0); tris.Add(r1); tris.Add(r0 + 1);
                    tris.Add(r1); tris.Add(r1 + 1); tris.Add(r0 + 1);
                    tris.Add(r0 + 1); tris.Add(r1 + 1); tris.Add(r0 + 2);
                    tris.Add(r1 + 1); tris.Add(r1 + 2); tris.Add(r0 + 2);
                }
                else
                {
                    tris.Add(r0); tris.Add(r0 + 1); tris.Add(r1);
                    tris.Add(r1); tris.Add(r0 + 1); tris.Add(r1 + 1);
                    tris.Add(r0 + 1); tris.Add(r0 + 2); tris.Add(r1 + 1);
                    tris.Add(r1 + 1); tris.Add(r0 + 2); tris.Add(r1 + 2);
                }
            }
        }

        static void AnadirSolarTerrazado(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            float cx, float cz, float ancho, float fondo, float rotGrados)
        {
            float y = AlturaCuerpoTendido(cx, cz) + 0.30f;
            if (y < 1.2f) return;
            AnadirCajaEnMalla(verts, uvs, tris, new Vector3(cx, y - 0.9f, cz), new Vector3(ancho, 2.0f, fondo), rotGrados);
            AnadirCajaEnMalla(verts, uvs, tris, new Vector3(cx, y + 0.25f, cz - fondo * 0.45f), new Vector3(ancho, 0.55f, 0.45f), rotGrados);
        }

        static void AnadirCiudadelaYCupulaHombro(
            List<Vector3> verts, List<Vector2> uvs, List<int> trisPiedra, List<int> trisHierro,
            float cx, float cz)
        {
            float yBase = AlturaCuerpoTendido(cx, cz) - 2.0f;
            AnadirCajaEnMalla(verts, uvs, trisPiedra, new Vector3(cx, yBase + 1.0f, cz - 1.0f), new Vector3(13.2f, 5.4f, 7.6f), -8f);
            AnadirCajaEnMalla(verts, uvs, trisPiedra, new Vector3(cx - 5.0f, yBase + 2.4f, cz - 2.2f), new Vector3(4.0f, 4.4f, 3.6f), -8f);
            AnadirCajaEnMalla(verts, uvs, trisPiedra, new Vector3(cx + 5.0f, yBase + 2.2f, cz - 2.0f), new Vector3(4.0f, 4.2f, 3.6f), -8f);
            for (int k = -2; k <= 2; k++)
                AnadirCajaEnMalla(verts, uvs, trisPiedra, new Vector3(cx + k * 2.8f, yBase + 0.9f, cz - 4.9f), new Vector3(0.85f, 4.8f, 1.2f), -8f);

            float yCup = yBase + 3.4f;
            const int lados = 12;
            (float r, float dy)[] anillos =
            {
                (3.4f, 0.0f), (3.35f, 1.5f), (3.1f, 2.7f), (2.4f, 3.9f), (1.3f, 4.9f), (0.65f, 5.4f), (0.62f, 6.2f), (0.14f, 7.1f),
            };
            int baseIdx = verts.Count;
            for (int a = 0; a < anillos.Length; a++)
            {
                float r = anillos[a].r;
                float y = yCup + anillos[a].dy;
                for (int k = 0; k < lados; k++)
                {
                    float ang = (float)k / lados * Mathf.PI * 2f;
                    verts.Add(new Vector3(cx + Mathf.Cos(ang) * r, y, cz + Mathf.Sin(ang) * r));
                    uvs.Add(new Vector2((float)k / lados, (float)a / (anillos.Length - 1)));
                }
            }
            for (int a = 0; a < anillos.Length - 1; a++)
            {
                int r0 = baseIdx + a * lados;
                int r1 = baseIdx + (a + 1) * lados;
                for (int k = 0; k < lados; k++)
                {
                    int kn = (k + 1) % lados;
                    trisHierro.Add(r0 + k); trisHierro.Add(r1 + k); trisHierro.Add(r0 + kn);
                    trisHierro.Add(r0 + kn); trisHierro.Add(r1 + k); trisHierro.Add(r1 + kn);
                }
            }
        }

        // ---- PUNTO 3: COSTA BAJA Y DIFUMINADA DETRÁS DE LA CABEZA Y DE LOS PIES HASTA LOS BORDES DEL CUADRO ----

        static Mesh AsegurarMallaCostaFondo()
        {
            Directory.CreateDirectory(CarpetaMallasMundo4);
            string ruta = CarpetaMallasMundo4 + "Malla_CostaFondo.asset";
            Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            bool crear = !malla;
            if (crear) malla = new Mesh { name = "Malla_CostaFondo" };
            else malla.Clear();

            var verts = new List<Vector3>(3600);
            var uvs = new List<Vector2>(3600);
            var tris = new List<int>(18000);

            AnadirTramoCostaFondo(verts, uvs, tris, xMin: -360f, xMax: -78f, zMin: 24f, zMax: 165f, semilla: 1.2f, esEste: false);
            AnadirTramoCostaFondo(verts, uvs, tris, xMin: 68f, xMax: 360f, zMin: 24f, zMax: 165f, semilla: 4.7f, esEste: true);

            malla.SetVertices(verts);
            malla.SetUVs(0, uvs);
            malla.SetTriangles(tris, 0);
            malla.RecalculateNormals();
            malla.RecalculateBounds();

            if (crear) AssetDatabase.CreateAsset(malla, ruta);
            else EditorUtility.SetDirty(malla);
            return malla;
        }

        static void AnadirTramoCostaFondo(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            float xMin, float xMax, float zMin, float zMax, float semilla, bool esEste)
        {
            const int nx = 46;
            const int nz = 18;
            int baseIdx = verts.Count;

            for (int iz = 0; iz <= nz; iz++)
            {
                float vz = (float)iz / nz;
                float z = Mathf.Lerp(zMin, zMax, vz);
                float perfilZ = Mathf.Sin(vz * Mathf.PI);
                perfilZ = Mathf.Pow(Mathf.Max(0f, perfilZ), 0.65f);

                for (int ix = 0; ix <= nx; ix++)
                {
                    float vx = (float)ix / nx;
                    float x = Mathf.Lerp(xMin, xMax, vx);

                    float bordeCuerpo = esEste ? Mathf.Clamp01((x - xMin) / 42f) : Mathf.Clamp01((xMax - x) / 42f);
                    float bordeExt = esEste ? Mathf.Clamp01((xMax - x) / 10f) : Mathf.Clamp01((x - xMin) / 10f);

                    float colinas = 11.2f
                        + Mathf.Sin(x * 0.024f + semilla) * 3.6f
                        + Mathf.Cos(x * 0.055f + z * 0.022f + semilla * 2f) * 2.0f
                        + Mathf.Sin(x * 0.095f - z * 0.035f) * 0.80f;

                    float h = colinas * perfilZ * Mathf.SmoothStep(0.08f, 1f, bordeCuerpo) * bordeExt;
                    float y = h <= 0.30f ? -2.8f : (h - 0.30f);
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(vx, vz));
                }
            }

            int stride = nx + 1;
            for (int iz = 0; iz < nz; iz++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    int i0 = baseIdx + iz * stride + ix;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }
        }

        // ---- MALLAS COMPACTAS INSTANCIADAS Y COMBINADAS (ÁRBOLES, BARCAS, TOLDOS, ROPA, MÁSTILES, VENTANAS, HUMOS) ----

        static Mesh AsegurarMallaArbolCiudad()
        {
            Directory.CreateDirectory(CarpetaMallasMundo4);
            string ruta = CarpetaMallasMundo4 + "Malla_ArbolCiudad.asset";
            Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            bool crear = !malla;
            if (crear) malla = new Mesh { name = "Malla_ArbolCiudad" };
            else malla.Clear();

            var verts = new List<Vector3>(80);
            var uvs = new List<Vector2>(80);
            var trisTronco = new List<int>(48);
            var trisCopa = new List<int>(180);

            AnadirCajaEnMalla(verts, uvs, trisTronco, new Vector3(0f, 0.7f, 0f), new Vector3(0.32f, 1.45f, 0.32f), 15f);
            AnadirOctaedroCopa(verts, uvs, trisCopa, new Vector3(0f, 2.05f, 0f), new Vector3(1.55f, 1.22f, 1.45f));
            AnadirOctaedroCopa(verts, uvs, trisCopa, new Vector3(0.58f, 1.85f, -0.25f), new Vector3(1.02f, 0.90f, 1.00f));

            malla.subMeshCount = 2;
            malla.SetVertices(verts);
            malla.SetUVs(0, uvs);
            malla.SetTriangles(trisTronco, 0);
            malla.SetTriangles(trisCopa, 1);
            malla.RecalculateNormals();
            malla.RecalculateBounds();

            if (crear) AssetDatabase.CreateAsset(malla, ruta);
            else EditorUtility.SetDirty(malla);
            return malla;
        }

        static void AnadirOctaedroCopa(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 c, Vector3 r)
        {
            Vector3[] p =
            {
                c + new Vector3(0f, r.y, 0f),
                c + new Vector3(r.x, 0f, 0f),
                c + new Vector3(0f, 0f, r.z),
                c + new Vector3(-r.x, 0f, 0f),
                c + new Vector3(0f, 0f, -r.z),
                c + new Vector3(0f, -r.y * 0.72f, 0f),
            };
            int[,] caras =
            {
                { 0, 2, 1 }, { 0, 3, 2 }, { 0, 4, 3 }, { 0, 1, 4 },
                { 5, 1, 2 }, { 5, 2, 3 }, { 5, 3, 4 }, { 5, 4, 1 },
            };
            for (int f = 0; f < 8; f++)
            {
                int idx = verts.Count;
                verts.Add(p[caras[f, 0]]); uvs.Add(new Vector2(0.5f, 1f));
                verts.Add(p[caras[f, 1]]); uvs.Add(new Vector2(0f, 0f));
                verts.Add(p[caras[f, 2]]); uvs.Add(new Vector2(1f, 0f));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }
        }

        static Mesh AsegurarMallaBarcaCiudad()
        {
            Directory.CreateDirectory(CarpetaMallasMundo4);
            string ruta = CarpetaMallasMundo4 + "Malla_BarcaCiudad.asset";
            Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            bool crear = !malla;
            if (crear) malla = new Mesh { name = "Malla_BarcaCiudad" };
            else malla.Clear();

            var verts = new List<Vector3>(96);
            var uvs = new List<Vector2>(96);
            var trisCasco = new List<int>(108);
            var trisVela = new List<int>(72);

            // Casco oscuro y mástil fino (submalla 0)
            AnadirCajaEnMalla(verts, uvs, trisCasco, new Vector3(0f, 0.38f, 0f), new Vector3(4.2f, 0.80f, 1.48f), 0f);
            AnadirCajaEnMalla(verts, uvs, trisCasco, new Vector3(2.35f, 0.48f, 0f), new Vector3(1.25f, 0.68f, 0.76f), 0f);
            AnadirCajaEnMalla(verts, uvs, trisCasco, new Vector3(0.15f, 2.25f, 0f), new Vector3(0.13f, 3.6f, 0.13f), 0f);

            // Cabina clara + vela latina abombada con vértices separados por cara para recibir luz del atardecer (nunca negra).
            AnadirCajaEnMalla(verts, uvs, trisVela, new Vector3(-0.75f, 1.00f, 0f), new Vector3(1.45f, 0.60f, 1.00f), 0f);
            Vector3 vTop = new(0.22f, 3.85f, 0f);
            Vector3 vProa = new(2.05f, 1.15f, 0.28f);
            Vector3 vPopa = new(-0.95f, 1.25f, -0.22f);
            // Cara 1
            int iv1 = verts.Count;
            verts.Add(vTop); uvs.Add(new Vector2(0.5f, 1f));
            verts.Add(vProa); uvs.Add(new Vector2(1f, 0f));
            verts.Add(vPopa); uvs.Add(new Vector2(0f, 0f));
            trisVela.Add(iv1); trisVela.Add(iv1 + 1); trisVela.Add(iv1 + 2);
            // Cara 2 (vértices propios con leve desplazamiento para normales independientes no nulas)
            int iv2 = verts.Count;
            verts.Add(vTop + new Vector3(0f, 0f, -0.08f)); uvs.Add(new Vector2(0.5f, 1f));
            verts.Add(vPopa + new Vector3(0f, 0f, -0.08f)); uvs.Add(new Vector2(0f, 0f));
            verts.Add(vProa + new Vector3(0f, 0f, -0.08f)); uvs.Add(new Vector2(1f, 0f));
            trisVela.Add(iv2); trisVela.Add(iv2 + 1); trisVela.Add(iv2 + 2);

            malla.subMeshCount = 2;
            malla.SetVertices(verts);
            malla.SetUVs(0, uvs);
            malla.SetTriangles(trisCasco, 0);
            malla.SetTriangles(trisVela, 1);
            malla.RecalculateNormals();
            // Orientación ligeramente ascendente en las normales de la vela para que atrape siempre la luz rasante.
            Vector3[] norms = malla.normals;
            for (int i = iv1; i < iv2 + 3; i++)
                norms[i] = (norms[i] + Vector3.up * 0.75f).normalized;
            malla.normals = norms;
            malla.RecalculateBounds();

            if (crear) AssetDatabase.CreateAsset(malla, ruta);
            else EditorUtility.SetDirty(malla);
            return malla;
        }

        static Mesh AsegurarMallaDetallesCiudad(Vector4[] posCasas, Vector3[] escCasas)
        {
            Directory.CreateDirectory(CarpetaMallasMundo4);
            string ruta = CarpetaMallasMundo4 + "Malla_DetallesCiudad.asset";
            Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            bool crear = !malla;
            if (crear) malla = new Mesh { name = "Malla_DetallesCiudad" };
            else malla.Clear();

            var verts = new List<Vector3>(5200);
            var uvs = new List<Vector2>(5200);
            var trisToldoA = new List<int>(3000);
            var trisToldoB = new List<int>(3000);
            var trisRopa = new List<int>(1600);
            var trisHierro = new List<int>(1800);

            var azar = new System.Random(517);

            // 1. Toldos pintados en fachadas comerciales a lo largo de calles, brazo y plazas.
            for (int i = 0; i < posCasas.Length; i++)
            {
                if (azar.NextDouble() > 0.25) continue;
                Vector4 p = posCasas[i];
                Vector3 e = escCasas[i];
                float rad = p.w * Mathf.Deg2Rad;
                Vector3 frente = new(-Mathf.Sin(rad), 0f, -Mathf.Cos(rad));
                if (frente.z > 0.1f) frente = -frente;

                Vector3 cToldo = new Vector3(p.x, p.y + 1.15f * e.y, p.z) + frente * (1.42f * e.z);
                float yaw = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
                var lista = (i % 2 == 0) ? trisToldoA : trisToldoB;
                AnadirCajaEnMalla(verts, uvs, lista, cToldo, new Vector3(2.35f * e.x, 0.28f, 1.05f * e.z), yaw);
            }

            // 2. Ropa tendida clara y pintada entre tejados bajos del Barrio Viejo (en mitad de la ladera, nunca en el perfil).
            for (int r = 0; r < 18; r++)
            {
                float x0 = Mathf.Lerp(-86f, -46f, (float)r / 17f) + (float)(azar.NextDouble() - 0.5) * 1.8f;
                EvaluarEspinaCuerpo(x0, out _, out float zEsp, out float rF, out _);
                float z0 = zEsp - rF * (0.44f + (float)azar.NextDouble() * 0.34f);
                float largo = 3.2f + (float)azar.NextDouble() * 2.2f;
                float ang = ((float)azar.NextDouble() - 0.5f) * 0.35f;
                float x1 = x0 + Mathf.Cos(ang) * largo;
                float z1 = z0 + Mathf.Sin(ang) * largo;
                float y0 = AlturaCuerpoTendido(x0, z0) + 1.85f;
                float y1 = AlturaCuerpoTendido(x1, z1) + 1.85f;
                if (y0 < 2.2f || y1 < 2.2f) continue;

                AnadirListon3D(verts, uvs, trisHierro, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), 0.035f);
                for (int k = 0; k < 4; k++)
                {
                    float t = 0.16f + k * 0.22f;
                    Vector3 pc = Vector3.Lerp(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), t);
                    pc.y -= Mathf.Sin(t * Mathf.PI) * 0.22f + 0.28f;
                    var dest = (k % 3 == 2) ? trisToldoB : trisRopa;
                    AnadirQuadLuminoso(verts, uvs, dest, pc, new Vector3(x1 - x0, 0f, z1 - z0).normalized, 0.52f, 0.52f);
                }
            }

            // 3. Mástiles inclinados de veleros y barcos amarrados junto al muelle de la mano.
            (float x, float z, float alto, float inclinX, float inclinVela)[] mastiles =
            {
                (-41.5f, -57.5f, 6.8f, -0.35f,  0.45f),
                (-44.8f, -60.2f, 6.0f,  0.25f, -0.35f),
                (-47.6f, -62.4f, 7.2f, -0.20f,  0.50f),
                (-51.8f, -63.8f, 5.8f,  0.30f, -0.40f),
                (-55.4f, -65.0f, 6.4f, -0.25f,  0.42f),
                (-46.5f, -67.5f, 6.1f,  0.18f, -0.38f),
                (-39.6f, -64.0f, 6.5f, -0.28f,  0.48f),
                (-49.8f, -57.6f, 5.4f,  0.22f, -0.32f),
                (-43.2f, -54.8f, 5.8f, -0.18f,  0.36f),
            };
            foreach (var ms in mastiles)
            {
                float yBase = Mathf.Max(0.45f, AlturaCuerpoTendido(ms.x, ms.z));
                AnadirCajaEnMalla(verts, uvs, trisHierro, new Vector3(ms.x, yBase + 0.35f, ms.z), new Vector3(3.4f, 0.7f, 1.15f), -14f);
                Vector3 a = new(ms.x, yBase + 0.5f, ms.z);
                Vector3 b = new(ms.x + ms.inclinX, yBase + ms.alto, ms.z - 0.12f);
                AnadirListon3D(verts, uvs, trisHierro, a, b, 0.13f);
                Vector3 v0 = Vector3.Lerp(a, b, 0.38f) + new Vector3(-1.45f, -0.55f, 0.18f);
                Vector3 v1 = Vector3.Lerp(a, b, 0.88f) + new Vector3(1.65f, 0.85f * Mathf.Sign(ms.inclinVela), -0.18f);
                AnadirListon3D(verts, uvs, trisHierro, v0, v1, 0.09f);
            }

            // 4. Chimeneas donde nacen las cuatro columnas de humo.
            foreach (var ch in PuntosHumoCiudad)
            {
                float yb = AlturaCuerpoTendido(ch.x, ch.z);
                AnadirCajaEnMalla(verts, uvs, trisHierro, new Vector3(ch.x, yb + 1.5f, ch.z), new Vector3(0.75f, 3.4f, 0.75f), 0f);
            }

            malla.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            malla.subMeshCount = 4;
            malla.SetVertices(verts);
            malla.SetUVs(0, uvs);
            malla.SetTriangles(trisToldoA, 0);
            malla.SetTriangles(trisToldoB, 1);
            malla.SetTriangles(trisRopa, 2);
            malla.SetTriangles(trisHierro, 3);
            malla.RecalculateNormals();
            malla.RecalculateBounds();

            if (crear) AssetDatabase.CreateAsset(malla, ruta);
            else EditorUtility.SetDirty(malla);
            return malla;
        }

        static Mesh AsegurarMallaVentanasCiudad(List<(Vector3 pos, float yaw, float ancho, float alto, float tono)> ventanas)
        {
            Directory.CreateDirectory(CarpetaMallasMundo4);
            string ruta = CarpetaMallasMundo4 + "Malla_VentanasCiudad.asset";
            Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            bool crear = !malla;
            if (crear) malla = new Mesh { name = "Malla_VentanasCiudad" };
            else malla.Clear();

            var verts = new List<Vector3>(ventanas.Count * 4);
            var uvs = new List<Vector2>(ventanas.Count * 4);
            var cols = new List<Color>(ventanas.Count * 4);
            var tris = new List<int>(ventanas.Count * 6);

            foreach (var v in ventanas)
            {
                float rad = v.yaw * Mathf.Deg2Rad;
                Vector3 normal = new(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                Vector3 der = new(normal.z, 0f, -normal.x);
                Vector3 hw = der * (v.ancho * 0.5f);
                Vector3 hh = Vector3.up * (v.alto * 0.5f);

                int b = verts.Count;
                verts.Add(v.pos - hw - hh); uvs.Add(new Vector2(0f, 0f)); cols.Add(new Color(v.tono, 0f, 0f, 1f));
                verts.Add(v.pos + hw - hh); uvs.Add(new Vector2(1f, 0f)); cols.Add(new Color(v.tono, 0f, 0f, 1f));
                verts.Add(v.pos + hw + hh); uvs.Add(new Vector2(1f, 1f)); cols.Add(new Color(v.tono, 0f, 0f, 1f));
                verts.Add(v.pos - hw + hh); uvs.Add(new Vector2(0f, 1f)); cols.Add(new Color(v.tono, 0f, 0f, 1f));
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
            }

            malla.SetVertices(verts);
            malla.SetUVs(0, uvs);
            malla.SetColors(cols);
            malla.SetTriangles(tris, 0);
            malla.RecalculateNormals();
            malla.RecalculateBounds();

            if (crear) AssetDatabase.CreateAsset(malla, ruta);
            else EditorUtility.SetDirty(malla);
            return malla;
        }

        static readonly (float x, float z, float alto, float derivaX, float sem)[] PuntosHumoCiudad =
        {
            (-26f, -52f, 16.5f,  7.5f, 0.15f), // junto al Mercado / brazo
            (-16f,  -1f, 20.0f,  9.5f, 0.42f), // chimenea de los Almacenes en la cadera
            ( 16f,   1f, 17.5f,  8.0f, 0.71f), // humo fino sobre la cintura / Pasaje
            (-62f,  -2f, 16.5f,  7.8f, 0.93f), // hogar del Barrio Viejo en las piernas
        };

        static Mesh AsegurarMallaHumosCiudad()
        {
            Directory.CreateDirectory(CarpetaMallasMundo4);
            string ruta = CarpetaMallasMundo4 + "Malla_HumosCiudad.asset";
            Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            bool crear = !malla;
            if (crear) malla = new Mesh { name = "Malla_HumosCiudad" };
            else malla.Clear();

            const int segs = 14;
            var verts = new List<Vector3>(PuntosHumoCiudad.Length * (segs + 1) * 2);
            var uvs = new List<Vector2>(PuntosHumoCiudad.Length * (segs + 1) * 2);
            var cols = new List<Color>(PuntosHumoCiudad.Length * (segs + 1) * 2);
            var tris = new List<int>(PuntosHumoCiudad.Length * segs * 6);

            foreach (var h in PuntosHumoCiudad)
            {
                float yBase = AlturaCuerpoTendido(h.x, h.z) + 2.8f;
                int b = verts.Count;
                for (int i = 0; i <= segs; i++)
                {
                    float v = (float)i / segs;
                    float y = yBase + v * h.alto;
                    float cx = h.x + Mathf.Pow(v, 1.35f) * h.derivaX + Mathf.Sin(v * 5.2f + h.sem * 6f) * 0.55f * v;
                    float cz = h.z - v * 1.4f;
                    float ancho = Mathf.Lerp(0.55f, 2.75f, Mathf.Pow(v, 0.75f));

                    verts.Add(new Vector3(cx - ancho * 0.5f, y, cz));
                    uvs.Add(new Vector2(0f, v));
                    cols.Add(new Color(h.sem, 0f, 0f, 1f));

                    verts.Add(new Vector3(cx + ancho * 0.5f, y, cz));
                    uvs.Add(new Vector2(1f, v));
                    cols.Add(new Color(h.sem, 0f, 0f, 1f));
                }

                for (int i = 0; i < segs; i++)
                {
                    int r0 = b + i * 2;
                    int r1 = r0 + 2;
                    tris.Add(r0); tris.Add(r1); tris.Add(r0 + 1);
                    tris.Add(r0 + 1); tris.Add(r1); tris.Add(r1 + 1);
                }
            }

            malla.SetVertices(verts);
            malla.SetUVs(0, uvs);
            malla.SetColors(cols);
            malla.SetTriangles(tris, 0);
            malla.RecalculateNormals();
            malla.RecalculateBounds();

            if (crear) AssetDatabase.CreateAsset(malla, ruta);
            else EditorUtility.SetDirty(malla);
            return malla;
        }

        // ---- UTILIDADES GEOMÉTRICAS PARA MALLAS COMBINADAS ----

        static void CrearMallaSimple(string nombre, Transform padre, Mesh malla, Material[] materiales)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materiales;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        static Material AsegurarMaterialPersonalizado(string nombre, string nombreShader, Action<Material> configurar)
        {
            Shader sh = Shader.Find(nombreShader);
            if (!sh) throw new InvalidOperationException("No se encontró el shader: " + nombreShader);
            string ruta = CarpetaMateriales + nombre + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat) return mat;
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, ruta);
            mat.shader = sh;
            configurar?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void AnadirCajaEnMalla(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector3 centro, Vector3 tamano, float yawGrados)
        {
            Quaternion rot = Quaternion.Euler(0f, yawGrados, 0f);
            Vector3 h = tamano * 0.5f;
            Vector3[] esq =
            {
                new(-h.x, -h.y, -h.z), new( h.x, -h.y, -h.z), new( h.x,  h.y, -h.z), new(-h.x,  h.y, -h.z),
                new(-h.x, -h.y,  h.z), new( h.x, -h.y,  h.z), new( h.x,  h.y,  h.z), new(-h.x,  h.y,  h.z),
            };
            for (int i = 0; i < 8; i++) esq[i] = centro + rot * esq[i];

            int[,] caras =
            {
                { 0, 3, 2, 1 },
                { 5, 6, 7, 4 },
                { 4, 7, 3, 0 },
                { 1, 2, 6, 5 },
                { 3, 7, 6, 2 },
                { 4, 0, 1, 5 },
            };
            for (int f = 0; f < 6; f++)
            {
                int b = verts.Count;
                verts.Add(esq[caras[f, 0]]); uvs.Add(new Vector2(0f, 0f));
                verts.Add(esq[caras[f, 1]]); uvs.Add(new Vector2(0f, 1f));
                verts.Add(esq[caras[f, 2]]); uvs.Add(new Vector2(1f, 1f));
                verts.Add(esq[caras[f, 3]]); uvs.Add(new Vector2(1f, 0f));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }
        }

        static void AnadirListon3D(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector3 a, Vector3 b, float grosor)
        {
            Vector3 dir = b - a;
            float largo = dir.magnitude;
            if (largo < 1e-4f) return;
            dir /= largo;
            Vector3 refUp = Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 u = Vector3.Cross(dir, refUp).normalized * (grosor * 0.5f);
            Vector3 v = Vector3.Cross(dir, u).normalized * (grosor * 0.5f);

            Vector3[] p =
            {
                a - u - v, a + u - v, a + u + v, a - u + v,
                b - u - v, b + u - v, b + u + v, b - u + v,
            };
            int[,] caras =
            {
                { 0, 1, 5, 4 }, { 1, 2, 6, 5 }, { 2, 3, 7, 6 }, { 3, 0, 4, 7 },
            };
            for (int f = 0; f < 4; f++)
            {
                int idx = verts.Count;
                verts.Add(p[caras[f, 0]]); uvs.Add(new Vector2(0f, 0f));
                verts.Add(p[caras[f, 1]]); uvs.Add(new Vector2(1f, 0f));
                verts.Add(p[caras[f, 2]]); uvs.Add(new Vector2(1f, 1f));
                verts.Add(p[caras[f, 3]]); uvs.Add(new Vector2(0f, 1f));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
            }
        }

        // Prenda de ropa colgada con dos caras de vértices independientes (normales nunca nulas) levemente inclinada hacia arriba/sur.
        static void AnadirQuadLuminoso(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector3 centro, Vector3 ejeHorizontal, float ancho, float alto)
        {
            Vector3 hw = ejeHorizontal.normalized * (ancho * 0.5f);
            Vector3 hh = (Vector3.up * 0.88f + Vector3.forward * 0.45f).normalized * (alto * 0.5f);
            int b1 = verts.Count;
            verts.Add(centro - hw - hh); uvs.Add(new Vector2(0f, 0f));
            verts.Add(centro + hw - hh); uvs.Add(new Vector2(1f, 0f));
            verts.Add(centro + hw + hh); uvs.Add(new Vector2(1f, 1f));
            verts.Add(centro - hw + hh); uvs.Add(new Vector2(0f, 1f));
            tris.Add(b1); tris.Add(b1 + 2); tris.Add(b1 + 1);
            tris.Add(b1); tris.Add(b1 + 3); tris.Add(b1 + 2);
        }
    }
}
