using System.Linq;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Mundo2;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Construye los cuatro signos interactivos del Mundo 2 (Umbral, Desarrollo, Clave monumental en centro de nave
    /// y Relectura del hielo). Cada rastro usa modelos FBX reconocibles y migas visuales continuas para seguirlos
    /// a simple vista; cada placa cuelga de un soporte real; cada habitante tiene postura, profundidad y escala
    /// diferenciadas; cada letrero rehecho es un dibujo a trazo de pincel; y la figura queda siempre fuera de lo
    /// que hay que leer en el cuadro.
    /// </summary>
    public sealed partial class ConstruirMundo2
    {
        // ---- 1. UMBRAL: Pisadas de pintura fresca que salen del letrero y terminan en unos zapatos ----
        static void ConstruirUmbralHuellas(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform u = MaterialesBase.Contenedor("Umbral: Huellas de pintura fresca", raiz);
            u.SetPositionAndRotation(new Vector3(2.0f, 0f, 33.2f), Quaternion.Euler(0f, 180f, 0f));

            Material madera = MaterialM2("madera") ?? m.Mostrador;
            Material maderaOsc = MaterialM2("madera_oscura") ?? m.Oscuro;
            Material hierro = MaterialM2("hierro") ?? m.Tinta;
            Material pintura = MaterialM2("pintura") ?? m.Tinta;

            // Bastidor de madera con travesaño superior y escarpias de hierro sujetando el letrero (nada flota).
            MaterialesBase.Caja("PosteUmbralIzq", u, -1.35f, 1.48f, 0.80f, 0.14f, 2.96f, 0.14f, maderaOsc);
            MaterialesBase.Caja("PosteUmbralDer", u, 1.35f, 1.48f, 0.80f, 0.14f, 2.96f, 0.14f, maderaOsc);
            MaterialesBase.Caja("TravesanoUmbral", u, 0f, 2.86f, 0.80f, 2.92f, 0.14f, 0.16f, maderaOsc, false);
            MaterialesBase.Caja("RespaldoUmbral", u, 0f, 1.85f, 0.72f, 2.95f, 1.45f, 0.12f, madera, false);
            MaterialesBase.Caja("CadenaUmbralIzq", u, -0.95f, 2.60f, 0.86f, 0.045f, 0.46f, 0.045f, hierro, false);
            MaterialesBase.Caja("CadenaUmbralDer", u, 0.95f, 2.60f, 0.86f, 0.045f, 0.46f, 0.045f, hierro, false);

            Transform letrero = MaterialesBase.Contenedor("LetreroRecienPintado", u);
            letrero.localPosition = new Vector3(0f, 2.02f, 0.88f);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaImpresaUmbral", letrero, 0f, 0f, 0f, 2.45f, 0.82f, 0.06f, m.Impreso, false), "entrepot");
            for (int i = 0; i < 4; i++)
                MaterialesBase.Caja("GotaLetrero_" + i, letrero, -0.82f + i * 0.54f, -0.58f - (i % 2) * 0.14f, 0.02f,
                    0.065f, 0.36f + (i % 2) * 0.22f, 0.03f, pintura, false);

            // Huella 1 (pisadas de bota grandes dentro del cuadro) y Huella 2 (fuera del primer cuadro) apuntando hacia -X local (+X mundo).
            Transform h1 = InstanciarM2("Almacen_HuellaPintura", u, new Vector3(-1.75f, 0.01f, 1.25f), 176f, "HuellaPintura_1", conColision: false, proyectarSombra: false);
            Transform h2 = InstanciarM2("Almacen_HuellaPintura", u, new Vector3(-4.95f, 0.01f, 1.20f), 184f, "HuellaPintura_2", conColision: false, proyectarSombra: false);
            MontarManchaEnHuellaSigno(h1, TipoTintaAlmacenes.Pintura, MaterialM2("saco_claro") ?? m.Papel);
            AnadirVolumenHuella(h1);
            AnadirVolumenHuella(h2);
            h2.gameObject.SetActive(false);

            // Migas visuales discretas de goteo entre huella 1, huella 2 y los zapatos para guiar la vista sin ayuda.
            CrearMigasDeRastro(u, "MigasPintura", new Vector3(-2.65f, 0.012f, 1.22f), new Vector3(-5.80f, 0.012f, 1.10f), 6, pintura, 0.13f);

            // Cosa al final del rastro: botas manchadas de pintura fresca junto al bote y la brocha.
            Transform zapatos = InstanciarM2("Almacen_ZapatosPintura", u, new Vector3(-6.60f, 0f, 1.05f), 16f, "ZapatosConPintura");

            // Persona en perfil agachado junto a un cajón de pintura (no rígida mirando de frente).
            MaterialesBase.Caja("CajonPintor", u, 1.98f, 0.28f, 1.02f, 0.56f, 0.56f, 0.48f, maderaOsc, false);
            HabitanteEnEscena repintador = MontarPersonajes.CrearHabitante(
                u, "Quien repinta letreros", "quien-repinta",
                new Vector3(1.68f, 0f, 1.08f), -76f,
                new Vector3(1.36f, 0f, 0.92f), -36f, m);
            repintador.transform.localScale = new Vector3(0.96f, 0.88f, 0.96f);

            // Dibujo rehecho a trazo de pincel (_SoloConColor = 1): pisadas pintadas y brochazo goteando.
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: umbral pintura", u);
            DibujarRehechoUmbral(rehecho, new Vector3(0f, 2.02f, 0.92f), m);

            ZonaDeColor zona = MaterialesBase.Zona(
                u, "umbral-huellas", new Vector3(0.4f, 1.3f, 0.8f), 4.6f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(letrero), PaletaUmbralPintura);
            zona.Tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;

            (Transform sopFormas, Transform sopAbs) = CrearSoportesM2(u, new Vector3(0f, 3.04f, 1.08f), new Vector3(2.40f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto(letrero.gameObject, "umbral-huellas", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.14f), 0.18f);
            PuntoDeElemento pH1 = AnadirPunto(h1.gameObject, "huella-pintura-1", TipoElementoSigno.Huella, new Vector3(0f, 0.34f, 0f), 0.18f);
            PuntoDeElemento pH2 = AnadirPunto(h2.gameObject, "huella-pintura-2", TipoElementoSigno.Huella, new Vector3(0f, 0.34f, 0f), 0.18f);
            PuntoDeElemento pCosa = AnadirPunto(zapatos.gameObject, "zapatos-con-pintura", TipoElementoSigno.Cosa, new Vector3(0f, 0.62f, 0.15f), 0.18f);
            PuntoDeElemento pPersona = AnadirPunto(repintador.gameObject, "quien-repinta", TipoElementoSigno.Persona, new Vector3(0f, 1.35f, 0f), 0.18f);

            // CentroActivacionMundo desplazado al frente-flanco (+3.2, 0, 5.2) para que la silueta de la figura jamás tape nada del cuadro.
            var enc = u.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, h1, repintador.transform, sopFormas },
                new Vector3(3.1f, 0f, 5.2f), 6.2f, new Vector3(0f, 0.22f, 1f), 40f, 0.08f);

            var enEscena = u.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pH1, pH2, pCosa, pPersona },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-repinta",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = repintador,
                    },
                },
                sopFormas, sopAbs, letrero: letrero);
            enEscena.PrepararRastrear(new[]
            {
                new HuellaEnEscena { idHuella = "huella-pintura-1", visual = h1.gameObject, punto = pH1, objetivoCuadro = h1 },
                new HuellaEnEscena { idHuella = "huella-pintura-2", visual = h2.gameObject, punto = pH2, objetivoCuadro = h2 },
            });
        }

        // ---- 2. DESARROLLO: Tres cajas selladas «Produit de France» (melaza, sal y tierra roja reconocibles) ----
        static void ConstruirDesarrolloCajas(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform d = MaterialesBase.Contenedor("Desarrollo: Tres cajas selladas", raiz);
            d.SetPositionAndRotation(new Vector3(28.0f, 0f, 33.2f), Quaternion.Euler(0f, 180f, 0f));

            Material melaza = MaterialM2("melaza") ?? m.Tinta;
            Material sal = MaterialM2("sal") ?? m.Papel;
            Material tierra = MaterialM2("tierra_roja") ?? m.Oscuro;
            Material maderaOsc = MaterialM2("madera_oscura") ?? m.Oscuro;
            Material hierro = MaterialM2("hierro") ?? m.Tinta;

            // Trío de cajas portuarias + herrajes de hierro que cuelgan la placa del sello (nada flota).
            InstanciarM2("Almacen_CajasSello", d, new Vector3(0f, 0f, 0.42f), 0f, "CajasSelladas_Modelo");
            MaterialesBase.Caja("EscuadraSelloIzq", d, -1.10f, 1.72f, 1.08f, 0.08f, 0.32f, 0.36f, hierro, false);
            MaterialesBase.Caja("EscuadraSelloDer", d, 0.14f, 1.72f, 1.08f, 0.08f, 0.32f, 0.36f, hierro, false);

            Transform letrero = MaterialesBase.Contenedor("SelloProduitDeFrance", d);
            letrero.localPosition = new Vector3(-0.48f, 1.62f, 1.26f);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaSelloFrancia", letrero, 0f, 0f, 0f, 1.98f, 0.72f, 0.05f, m.Impreso, false), "produit");

            // Sello gemelo en poste aduanero con brazo horizontal largo para que siga colgado incluso al inclinarse con Distinguir.
            MaterialesBase.Caja("PosteGemelo", d, 2.45f, 1.12f, 1.04f, 0.12f, 2.24f, 0.12f, maderaOsc, false);
            MaterialesBase.Caja("BrazoGemelo", d, 2.25f, 2.18f, 1.08f, 0.92f, 0.10f, 0.10f, hierro, false);
            Transform gemelo = MaterialesBase.Contenedor("SelloGemeloAduana", d);
            gemelo.localPosition = new Vector3(2.25f, 1.88f, 1.15f);
            MaterialesBase.Caja("AnillaGemeloIzq", gemelo, -0.28f, 0.26f, -0.02f, 0.04f, 0.16f, 0.04f, hierro, false);
            MaterialesBase.Caja("AnillaGemeloDer", gemelo, 0.28f, 0.26f, -0.02f, 0.04f, 0.16f, 0.04f, hierro, false);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaGemelaFrancia", gemelo, 0f, 0f, 0f, 0.86f, 0.46f, 0.05f, m.Impreso, false), "produit_gemelo");

            // Tres rastros FBX inconfundibles (derrame de melaza con barrilillo, reguero blanco de sal, terrones de tierra roja).
            Transform hMelaza = InstanciarM2("Almacen_DerrameMelaza", d, new Vector3(-1.95f, 0.01f, 1.25f), 180f, "Huella_Melaza", conColision: false, proyectarSombra: false);
            MontarManchaEnHuellaSigno(hMelaza, TipoTintaAlmacenes.Melaza, MaterialM2("saco_claro") ?? m.Papel);
            Transform hSal = InstanciarM2("Almacen_RastroSal", d, new Vector3(-5.25f, 0.01f, 1.22f), 180f, "Huella_Sal", conColision: false, proyectarSombra: false);
            Transform hTierra = InstanciarM2("Almacen_RastroTierra", d, new Vector3(-8.45f, 0.01f, 1.20f), 180f, "Huella_TierraRoja", conColision: false, proyectarSombra: false);
            AnadirVolumenHuella(hMelaza);
            AnadirVolumenHuella(hSal);
            AnadirVolumenHuella(hTierra);
            hSal.gameObject.SetActive(false);
            hTierra.gameObject.SetActive(false);

            // Migas visuales que conectan la melaza, la sal y la tierra hacia la caja abierta al final del rastro.
            CrearMigasDeRastro(d, "MigasMelazaSal", new Vector3(-2.85f, 0.012f, 1.24f), new Vector3(-4.35f, 0.012f, 1.22f), 4, melaza, 0.14f);
            CrearMigasDeRastro(d, "MigasSalTierra", new Vector3(-6.10f, 0.012f, 1.21f), new Vector3(-7.60f, 0.012f, 1.20f), 4, sal, 0.14f);

            // Cosa al final del rastro: carga real (melaza, sal y tierra roja al descubierto).
            Transform cosa = MaterialesBase.Contenedor("CargaLocalDesmentida", d);
            cosa.localPosition = new Vector3(-10.15f, 0f, 0.95f);
            InstanciarM2("Almacen_CajasSello", cosa, Vector3.zero, -18f, "CajaAbiertaOrigen", conColision: true);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "BarrilMelaza", cosa, new Vector3(-0.78f, 0.42f, 0.72f), new Vector3(0.46f, 0.42f, 0.46f), melaza, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "CristalSal", cosa, new Vector3(0.05f, 0.24f, 0.82f), new Vector3(0.62f, 0.36f, 0.50f), sal, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "BultoTierraRoja", cosa, new Vector3(0.75f, 0.34f, 0.72f), new Vector3(0.56f, 0.46f, 0.48f), tierra, false);

            // Habitante a distinta profundidad (retrasado junto a la esquina de carga, de perfil sobre una caja baja).
            MaterialesBase.Caja("CajaEstibador", d, 1.72f, 0.36f, -0.05f, 0.64f, 0.72f, 0.58f, maderaOsc, false);
            HabitanteEnEscena estibador = MontarPersonajes.CrearHabitante(
                d, "Quien estiba cajas", "quien-estiba-cajas",
                new Vector3(1.56f, 0f, 0.42f), -68f,
                new Vector3(1.26f, 0f, 0.82f), -32f, m);
            estibador.transform.localScale = new Vector3(1.04f, 0.98f, 1.04f);

            // Dibujo rehecho a trazo de pincel (_SoloConColor = 1): melaza cayendo, picos de sal, ladera roja y ola.
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: cajas origen local", d);
            DibujarRehechoCajas(rehecho, new Vector3(-0.48f, 1.62f, 1.28f), m);

            ZonaDeColor zona = MaterialesBase.Zona(
                d, "desarrollo-cajas", new Vector3(0.2f, 1.3f, 0.8f), 4.8f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(letrero), PaletaCajasEstiba);
            zona.Tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;

            (Transform sopFormas, Transform sopAbs) = CrearSoportesM2(d, new Vector3(0f, 2.95f, 1.35f), new Vector3(3.10f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto(letrero.gameObject, "desarrollo-cajas", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.14f), 0.18f);
            PuntoDeElemento pGemelo = AnadirPunto(gemelo.gameObject, "caja-sello-gemelo", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.12f), 0.16f);
            PuntoDeElemento pH1 = AnadirPunto(hMelaza.gameObject, "huella-melaza", TipoElementoSigno.Huella, new Vector3(0f, 0.42f, 0f), 0.18f);
            PuntoDeElemento pH2 = AnadirPunto(hSal.gameObject, "huella-sal", TipoElementoSigno.Huella, new Vector3(0f, 0.36f, 0f), 0.18f);
            PuntoDeElemento pH3 = AnadirPunto(hTierra.gameObject, "huella-tierra", TipoElementoSigno.Huella, new Vector3(0f, 0.36f, 0f), 0.18f);
            PuntoDeElemento pCosa = AnadirPunto(cosa.gameObject, "carga-local-cajas", TipoElementoSigno.Cosa, new Vector3(0f, 1.25f, 0.45f), 0.18f);
            PuntoDeElemento pPersona = AnadirPunto(estibador.gameObject, "quien-estiba-cajas", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f), 0.18f);

            var enc = d.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, gemelo, hMelaza, estibador.transform, sopFormas },
                new Vector3(3.6f, 0f, 5.4f), 6.5f, new Vector3(0f, 0.22f, 1f), 42f, 0.08f);

            var enEscena = d.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pGemelo, pH1, pH2, pH3, pCosa, pPersona },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-estiba-cajas",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = estibador,
                    },
                },
                sopFormas, sopAbs, gemelo, letrero: letrero);
            enEscena.PrepararRastrear(new[]
            {
                new HuellaEnEscena { idHuella = "huella-melaza", visual = hMelaza.gameObject, punto = pH1, objetivoCuadro = hMelaza },
                new HuellaEnEscena { idHuella = "huella-sal", visual = hSal.gameObject, punto = pH2, objetivoCuadro = hSal },
                new HuellaEnEscena { idHuella = "huella-tierra", visual = hTierra.gameObject, punto = pH3, objetivoCuadro = hTierra },
            });
        }

        // ---- 3. CLAVE: El saco de café monumental en el CENTRO de su nave bajo luz directa ----
        struct NucleoSacoCafe
        {
            public Transform sacoModelo;
            public Transform letrero;
            public Transform hMano;
            public HabitanteEnEscena quienCultiva;
            public HabitanteEnEscena quienCarga;
            public Transform companeroCarga;
            public Transform tarimaCargaInicial;
            public Transform tarimaDescarga;
            public Transform sacoMovible;
            public Transform sacoAbierto;
            public Transform puntoCosturaD;
            public Transform puntoCosturaI;
            public Transform puntoInteriorGranos;
            public Transform puntoBordeSacoI;
            public Transform puntoAgarreCargaD;
            public Transform puntoAgarreCargaI;
            public Transform puntoAgarreAyudanteD;
            public Transform puntoAgarreAyudanteI;
            public Transform puntoApoyoSacoD;
            public Transform puntoApoyoSacoI;
            public Transform chorreoGranos;
            public Transform punadoGranosMano;
            public Transform nubePolvoImpacto;
            public Transform marcasArrastreDescarga;
            public GameObject raizCultiva;
            public GameObject formaSacoMano;
            public GameObject formaRastroCultiva;
            public GameObject raizCarga;
        }

        static NucleoSacoCafe ConstruirNucleoSacoCafe(Transform c, MaterialesBase m, bool paraRegreso = false)
        {
            if (prefabsM2.Count == 0 || materialesM2.Count == 0)
                PrepararModelosMundo2();

            Material cafe = MaterialM2("cafe") ?? m.Tinta;
            Material madera = MaterialM2("madera") ?? m.Mostrador;
            Material maderaOsc = MaterialM2("madera_oscura") ?? m.Oscuro;
            Material hierro = MaterialM2("hierro") ?? m.Tinta;
            Material polvoClaro = MaterialM2("polvo_claro") ?? m.Papel;
            Material sacoClaro = MaterialM2("saco_claro") ?? m.Papel;

            // Saco de café monumental (~2,36 x 2,38 x 1,75 m) con gran marca de mano al frente (+Z local).
            Transform sacoModelo = InstanciarM2("Almacen_SacoCafe", c, new Vector3(-0.20f, 0f, 0.72f), 0f, "SacoDeCafe_Modelo");

            // Pórtico de carga de madera y hierro con dos cadenas colgando físicamente la placa sobre el saco (nada flota).
            MaterialesBase.Caja("PosteCafeIzq", c, -1.62f, 1.88f, 0.92f, 0.13f, 3.76f, 0.13f, maderaOsc, false);
            MaterialesBase.Caja("PosteCafeDer", c, 1.22f, 1.88f, 0.92f, 0.13f, 3.76f, 0.13f, maderaOsc, false);
            MaterialesBase.Caja("VigaPorticoCafe", c, -0.20f, 3.68f, 1.18f, 3.06f, 0.14f, 0.66f, maderaOsc, false);
            MaterialesBase.Caja("CadenaCafeIzq", c, -1.06f, 3.36f, 1.56f, 0.045f, 0.56f, 0.045f, hierro, false);
            MaterialesBase.Caja("CadenaCafeDer", c, 0.66f, 3.36f, 1.56f, 0.045f, 0.56f, 0.045f, hierro, false);

            Transform letrero = MaterialesBase.Contenedor("EtiquetaOrigenCafe", c);
            letrero.localPosition = new Vector3(-0.20f, 2.74f, 1.62f);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaCafeImpresa", letrero, 0f, 0f, 0f, 2.48f, 0.80f, 0.06f, m.Impreso, false), "cafe");

            // Rastro de polvo de café con la marca de mano junto al saco.
            Transform hMano = InstanciarM2("Almacen_RastroCafe", c, new Vector3(-2.15f, 0.01f, 1.25f), 180f, "Huella_MarcaDeMano", conColision: false, proyectarSombra: false);

            // Tarima inicial de carga, tarima de descarga y saco real (~65 kg) + versión abierta para costura y granos.
            Transform tarimaIni = ConstruirTarimaCarga(c, "TarimaCargaInicial", new Vector3(1.18f, 0f, 1.85f), madera, maderaOsc);
            Transform tarimaFin = ConstruirTarimaCarga(c, "TarimaDescarga", new Vector3(-0.92f, 0f, 2.15f), madera, maderaOsc);

            Transform sacoMov = InstanciarM2("Almacen_SacoMovible", c, new Vector3(1.18f, 0.16f, 1.85f), 0f, "SacoMovibleCafe", conColision: false);
            Transform pAgCargaD = CrearAnclaLocal("PuntoAgarreCargaD", sacoMov, new Vector3(0.32f, 0.34f, 0.15f));
            Transform pAgCargaI = CrearAnclaLocal("PuntoAgarreCargaI", sacoMov, new Vector3(0.32f, 0.34f, -0.15f));
            Transform pAgAyudD = CrearAnclaLocal("PuntoAgarreAyudanteD", sacoMov, new Vector3(-0.32f, 0.30f, -0.15f));
            Transform pAgAyudI = CrearAnclaLocal("PuntoAgarreAyudanteI", sacoMov, new Vector3(-0.32f, 0.30f, 0.15f));
            Transform pApoyoD = CrearAnclaLocal("PuntoApoyoSacoD", sacoMov, new Vector3(0.24f, 0.45f, 0.13f));
            Transform pApoyoI = CrearAnclaLocal("PuntoApoyoSacoI", sacoMov, new Vector3(0.24f, 0.45f, -0.13f));

            Transform sacoAbr = InstanciarM2("Almacen_SacoAbierto", c, new Vector3(1.18f, 0.16f, 1.85f), 0f, "SacoAbiertoCafe", conColision: false);
            // Leve inclinación hacia la cámara para ver con claridad los granos oscuros dentro de la costura abierta.
            sacoAbr.localRotation = Quaternion.Euler(12f, -10f, 0f);
            Transform pCostD = CrearAnclaLocal("PuntoCosturaD", sacoAbr, new Vector3(0.22f, 0.78f, 0.14f));
            Transform pCostI = CrearAnclaLocal("PuntoCosturaI", sacoAbr, new Vector3(0.18f, 0.78f, -0.14f));
            Transform pIntGranos = CrearAnclaLocal("PuntoInteriorGranos", sacoAbr, new Vector3(0.08f, 0.72f, 0.02f));
            Transform pBordeI = CrearAnclaLocal("PuntoBordeSacoI", sacoAbr, new Vector3(0.22f, 0.80f, -0.14f));
            sacoAbr.gameObject.SetActive(false);

            // Puñado de granos en la mano derecha y chorreo denso y legible (hasta a 320 px) cayendo sobre la boca abierta.
            Transform punado = MaterialesBase.Contenedor("PunadoGranosMano", c);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                Transform gr = MaterialesBase.Pieza(PrimitiveType.Sphere, $"GranoMano_{i}", punado,
                    new Vector3(Mathf.Cos(a) * 0.036f, (i % 2) * 0.018f, Mathf.Sin(a) * 0.036f),
                    new Vector3(0.056f, 0.038f, 0.044f), cafe, false);
                gr.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            punado.gameObject.SetActive(false);

            Transform chorreo = MaterialesBase.Contenedor("ChorreoGranos", c);
            for (int i = 0; i < 16; i++)
            {
                float y = -0.020f - i * 0.024f;
                float ox = Mathf.Sin(i * 1.9f) * 0.032f;
                float oz = Mathf.Cos(i * 2.3f) * 0.028f;
                Transform gr = MaterialesBase.Pieza(PrimitiveType.Sphere, $"GranoChorreo_{i:D2}", chorreo,
                    new Vector3(ox, y, oz), new Vector3(0.052f, 0.068f, 0.042f), cafe, false);
                gr.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            chorreo.gameObject.SetActive(false);

            // Nube pintada de polvo blando (planos de aguada translúcida sin contorno de tinta, nunca piedras sólidas).
            Transform nubePolvo = MaterialesBase.Contenedor("NubePolvoImpacto", c);
            nubePolvo.localPosition = new Vector3(-0.92f, 0.16f, 2.15f);
            Material matPolvo = AsegurarMaterialPolvoBlando();
            for (int i = 0; i < 9; i++)
            {
                float a = (i / 9f) * Mathf.PI * 2f;
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"PolvoImpacto_{i}";
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(nubePolvo, false);
                q.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.56f, 0.24f, Mathf.Sin(a) * 0.38f);
                q.transform.localRotation = Quaternion.Euler(0f, 180f + (i % 3 - 1) * 18f, (i % 2 == 0 ? 1f : -1f) * 10f);
                q.transform.localScale = new Vector3(0.95f, 0.60f, 1f);
                Renderer r = q.GetComponent<Renderer>();
                r.sharedMaterial = matPolvo;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            nubePolvo.gameObject.SetActive(false);

            // Huellas frescas de pisada cargada entre la tarima inicial y la tarima de descarga.
            Transform arrastre = MaterialesBase.Contenedor("MarcasArrastreDescarga", c);
            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Lerp(1.52f, -0.36f, i / 3f);
                float z = Mathf.Lerp(1.88f, 2.04f, i / 3f) + (i % 2 == 0 ? 0.12f : -0.12f);
                Transform huellaPaso = MaterialesBase.Caja($"PasoCargadoMarca_{i}", arrastre,
                    x, 0.008f, z, 0.30f, 0.008f, 0.14f, cafe, false);
                huellaPaso.localRotation = Quaternion.Euler(0f, -8f + (i % 2) * 14f, 0f);
                huellaPaso.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            arrastre.gameObject.SetActive(false);

            // Dos habitantes en profundidades, perfiles y gestos bien distintos (cero fila de cuerpos iguales):
            // 1) Quien lo cultivó: más al fondo junto al saco, inclinada de perfil sobre una cesta baja de granos.
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "CestaGranosCultiva", c, new Vector3(2.02f, 0.24f, -0.02f), new Vector3(0.72f, 0.24f, 0.72f), madera, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "GranosEnCesta", c, new Vector3(2.02f, 0.44f, -0.02f), new Vector3(0.58f, 0.16f, 0.58f), cafe, false);
            HabitanteEnEscena quienCultiva = MontarPersonajes.CrearHabitante(
                c, "Quien lo cultivó", "quien-cultiva",
                new Vector3(2.05f, 0f, -0.58f), -84f,
                new Vector3(1.80f, 0f, 0.35f), -48f, m);
            quienCultiva.transform.localScale = new Vector3(0.93f, 0.90f, 0.93f);

            // 2) Quien lo carga en el puerto: más adelantado en primer plano izquierdo (+X local), apoyado en una baranda de carga, de perfil hacia el saco.
            MaterialesBase.Caja("PosteBarandaCargaA", c, 3.68f, 0.52f, 1.65f, 0.10f, 1.04f, 0.10f, hierro, false);
            MaterialesBase.Caja("PosteBarandaCargaB", c, 3.68f, 0.52f, 2.55f, 0.10f, 1.04f, 0.10f, hierro, false);
            MaterialesBase.Caja("BarraBarandaCarga", c, 3.68f, 1.00f, 2.10f, 0.11f, 0.09f, 1.02f, maderaOsc, false);
            HabitanteEnEscena quienCarga = MontarPersonajes.CrearHabitante(
                c, "Quien lo carga en el puerto", "quien-carga",
                new Vector3(3.32f, 0f, 1.98f), -106f,
                new Vector3(2.75f, 0f, 1.50f), -62f, m);
            quienCarga.transform.localScale = new Vector3(1.06f, 1.04f, 1.06f);

            // 3) Compañero de carga (visual articulado sin HabitanteEnEscena ni idPersona) que ayuda a subir el saco al hombro entre dos.
            Transform companero = CrearCompaneroCargaVisual(c, new Vector3(2.28f, 0f, 2.52f), -126f);

            // Dibujos rehechos a trazo de pincel (_SoloConColor = 1):
            // Uso 1 (quien lo cultivó): mano abierta con ramas de cafeto (forma 1) o ladera y sendero de granos (forma 2).
            Transform raizCultiva = MaterialesBase.Contenedor("Rehecho: quien lo cultivó", c);
            Transform fSacoMano = MaterialesBase.Contenedor("Forma: saco mano", raizCultiva);
            DibujarRehechoCafeCultivaMano(fSacoMano, new Vector3(-0.20f, 2.74f, 1.65f), m);

            Transform fRastroCultiva = MaterialesBase.Contenedor("Forma: rastro cafe", raizCultiva);
            DibujarRehechoCafeCultivaRastro(fRastroCultiva, new Vector3(-0.20f, 2.74f, 1.65f), m);
            fRastroCultiva.gameObject.SetActive(false);

            // Uso 2 (quien lo carga en el puerto): saco atado, cabo tenso y gancho de grúa a pincel.
            Transform raizCarga = MaterialesBase.Contenedor("Rehecho: quien lo carga", c);
            DibujarRehechoCafeCarga(raizCarga, new Vector3(-0.20f, 2.74f, 1.65f), m);

            if (paraRegreso)
            {
                var escenaRegreso = c.gameObject.AddComponent<EscenaSacoCafe>();
                escenaRegreso.Preparar(
                    null, true, quienCultiva, quienCarga, companero,
                    tarimaIni, tarimaFin, sacoMov, sacoAbr,
                    pCostD, pCostI, pIntGranos, pBordeI,
                    pAgCargaD, pAgCargaI, pAgAyudD, pAgAyudI, pApoyoD, pApoyoI,
                    chorreo, punado, nubePolvo, arrastre, null, null);
            }

            return new NucleoSacoCafe
            {
                sacoModelo = sacoModelo,
                letrero = letrero,
                hMano = hMano,
                quienCultiva = quienCultiva,
                quienCarga = quienCarga,
                companeroCarga = companero,
                tarimaCargaInicial = tarimaIni,
                tarimaDescarga = tarimaFin,
                sacoMovible = sacoMov,
                sacoAbierto = sacoAbr,
                puntoCosturaD = pCostD,
                puntoCosturaI = pCostI,
                puntoInteriorGranos = pIntGranos,
                puntoBordeSacoI = pBordeI,
                puntoAgarreCargaD = pAgCargaD,
                puntoAgarreCargaI = pAgCargaI,
                puntoAgarreAyudanteD = pAgAyudD,
                puntoAgarreAyudanteI = pAgAyudI,
                puntoApoyoSacoD = pApoyoD,
                puntoApoyoSacoI = pApoyoI,
                chorreoGranos = chorreo,
                punadoGranosMano = punado,
                nubePolvoImpacto = nubePolvo,
                marcasArrastreDescarga = arrastre,
                raizCultiva = raizCultiva.gameObject,
                formaSacoMano = fSacoMano.gameObject,
                formaRastroCultiva = fRastroCultiva.gameObject,
                raizCarga = raizCarga.gameObject,
            };
        }

        internal static ResultadoSignoDeRegreso ConstruirSignoClaveParaRegreso(Transform padre, MaterialesBase m)
        {
            NucleoSacoCafe n = ConstruirNucleoSacoCafe(padre, m, paraRegreso: true);
            return new ResultadoSignoDeRegreso
            {
                UsoA = n.raizCultiva,
                UsoB = n.raizCarga,
                FormasUsoA = new[]
                {
                    new FormaVisualOpcional { idForma = "saco-mano", visual = n.formaSacoMano },
                    new FormaVisualOpcional { idForma = "rastro-cafe", visual = n.formaRastroCultiva },
                },
                ImpresosBase = MaterialesBase.ImpresosDe(n.letrero),
                HabitantesUsoA = new[] { n.quienCultiva },
                HabitantesUsoB = new[] { n.quienCarga },
                AlcanceZona = 4.5f,
                CentroZonaLocal = new Vector3(0.8f, 1.5f, 0.7f),
            };
        }

        static Transform ConstruirTarimaCarga(Transform padre, string nombre, Vector3 pos, Material madera, Material maderaOsc)
        {
            Transform t = MaterialesBase.Contenedor(nombre, padre);
            t.localPosition = pos;
            MaterialesBase.Caja("LargueroA", t, 0f, 0.055f, -0.34f, 1.24f, 0.11f, 0.11f, maderaOsc, false);
            MaterialesBase.Caja("LargueroB", t, 0f, 0.055f, 0.34f, 1.24f, 0.11f, 0.11f, maderaOsc, false);
            for (int i = 0; i < 4; i++)
                MaterialesBase.Caja($"TablaTarima_{i}", t, -0.45f + i * 0.30f, 0.135f, 0f, 0.25f, 0.05f, 0.84f, madera, false);
            return t;
        }

        static Transform CrearAnclaLocal(string nombre, Transform padre, Vector3 posLocal)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            return go.transform;
        }

        static Transform CrearCompaneroCargaVisual(Transform padre, Vector3 posLocal, float yawLocal)
        {
            string ruta = ConstruirPersonajesMundo2.RutaPrefab(RolMundo2.QuienEstibaCajas);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (!prefab)
            {
                ConstruirPersonajesMundo2.Ejecutar();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            }
            if (!prefab) return MaterialesBase.Contenedor("CompaneroCargaCafe", padre);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = "CompaneroCargaCafe";
            inst.transform.SetParent(padre, false);
            inst.transform.localPosition = posLocal;
            inst.transform.localRotation = Quaternion.Euler(0f, yawLocal, 0f);
            inst.transform.localScale = Vector3.one;

            foreach (ComportamientoMundo2 comp in inst.GetComponentsInChildren<ComportamientoMundo2>(true))
                Object.DestroyImmediate(comp);
            foreach (Collider col in inst.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
            foreach (SkinnedMeshRenderer smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                OptimizadorEscenas46.OptimizarSkinnedPersonaje(smr);
            return inst.transform;
        }

        static void ConstruirClaveSacoCafe(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            // Colocado en el centro real del vano principal de la Nave Alta del Café (Z = 70,0 -> saco en Z = 69,3),
            // donde la luz de media mañana entra directa bajo el alero sur y el lucernario sobre el saco y la mano.
            Transform c = MaterialesBase.Contenedor("Clave: El saco de café", raiz);
            c.SetPositionAndRotation(new Vector3(41.2f, 0f, 70.0f), Quaternion.Euler(0f, 180f, 0f));

            Material cafe = MaterialM2("cafe") ?? m.Tinta;
            NucleoSacoCafe n = ConstruirNucleoSacoCafe(c, m, paraRegreso: false);
            MontarManchaEnHuellaSigno(n.hMano, TipoTintaAlmacenes.Cafe, MaterialM2("saco_claro") ?? m.Papel);

            // Rastros adicionales de polvo de café rumbo a la báscula.
            Transform hPolvo1 = InstanciarM2("Almacen_RastroCafe", c, new Vector3(-5.80f, 0.01f, 1.22f), 178f, "Huella_PolvoSuelo_1", conColision: false, proyectarSombra: false);
            Transform hPolvo2 = InstanciarM2("Almacen_RastroCafe", c, new Vector3(-9.15f, 0.01f, 1.20f), 182f, "Huella_PolvoSuelo_2", conColision: false, proyectarSombra: false);
            AnadirVolumenHuella(n.hMano);
            AnadirVolumenHuella(hPolvo1);
            AnadirVolumenHuella(hPolvo2);
            hPolvo1.gameObject.SetActive(false);
            hPolvo2.gameObject.SetActive(false);

            // Reguero continuo de granos tostados sobre el entarimado conectando todo el rastro hasta la báscula.
            CrearMigasDeRastro(c, "MigasGranosCafe", new Vector3(-3.05f, 0.014f, 1.24f), new Vector3(-10.10f, 0.014f, 1.15f), 11, cafe, 0.11f);

            // Cosa al final del rastro: la báscula portuaria sobrecargada, con la etiqueta de tarifa colgada del gancho de hierro.
            Transform bascula = InstanciarM2("Almacen_Bascula", c, new Vector3(-11.10f, 0f, 0.95f), 0f, "BasculaDelCafe");
            MaterialesBase.Lamina(MaterialesBase.Caja("BordeTarifaBascula", bascula, 0.98f, 1.62f, 0.20f, 0.48f, 0.30f, 0.02f, m.Impreso, false), "tarif");

            Renderer[] impresosCafe = MaterialesBase.ImpresosDe(n.letrero).Concat(MaterialesBase.ImpresosDe(bascula)).ToArray();
            ZonaDeColor zonaCultiva = MaterialesBase.Zona(c, "quien lo cultivó", new Vector3(0.8f, 1.5f, 0.7f), 5.6f, n.raizCultiva, impresosCafe, PaletaCafeCultiva);
            zonaCultiva.Tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;

            ZonaDeColor zonaCarga = MaterialesBase.Zona(c, "quien lo carga", new Vector3(1.8f, 1.5f, 1.2f), 5.8f, n.raizCarga, impresosCafe, PaletaCafeCarga);
            zonaCarga.Tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;

            (Transform sopFormas, Transform sopAbs) = CrearSoportesM2(c, new Vector3(-0.20f, 3.84f, 1.66f), new Vector3(3.15f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto(n.letrero.gameObject, "clave-saco-cafe", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.14f), 0.18f);
            PuntoDeElemento pH1 = AnadirPunto(n.hMano.gameObject, "huella-mano", TipoElementoSigno.Huella, new Vector3(0f, 0.40f, 0f), 0.18f);
            PuntoDeElemento pH2 = AnadirPunto(hPolvo1.gameObject, "huella-polvo-1", TipoElementoSigno.Huella, new Vector3(0f, 0.36f, 0f), 0.18f);
            PuntoDeElemento pH3 = AnadirPunto(hPolvo2.gameObject, "huella-polvo-2", TipoElementoSigno.Huella, new Vector3(0f, 0.36f, 0f), 0.18f);
            PuntoDeElemento pCosa = AnadirPunto(bascula.gameObject, "bascula-cafe", TipoElementoSigno.Cosa, new Vector3(0f, 1.45f, 0.25f), 0.18f);
            PuntoDeElemento pCultiva = AnadirPunto(n.quienCultiva.gameObject, "quien-cultiva", TipoElementoSigno.Persona, new Vector3(0f, 1.38f, 0f), 0.18f);
            PuntoDeElemento pCarga = AnadirPunto(n.quienCarga.gameObject, "quien-carga", TipoElementoSigno.Persona, new Vector3(0f, 1.48f, 0f), 0.18f);

            // CentroActivacionMundo al flanco oeste (+X local) para que la figura jamás tape el saco, las huellas ni el recorrido de Rastrear.
            var enc = c.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { n.letrero, n.sacoModelo, n.hMano, n.quienCultiva.transform, n.quienCarga.transform, sopFormas },
                new Vector3(4.6f, 0f, 6.4f), 8.4f, new Vector3(0f, 0.22f, 1f), 42f, 0.08f);

            var enEscena = c.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pH1, pH2, pH3, pCosa, pCultiva, pCarga },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-cultiva",
                        zona = zonaCultiva,
                        visualRehecho = n.raizCultiva,
                        habitante = n.quienCultiva,
                        formasOpcionales = new[]
                        {
                            new FormaVisualOpcional { idForma = "saco-mano", visual = n.formaSacoMano },
                            new FormaVisualOpcional { idForma = "rastro-cafe", visual = n.formaRastroCultiva },
                        },
                    },
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-carga",
                        zona = zonaCarga,
                        visualRehecho = n.raizCarga,
                        habitante = n.quienCarga,
                    },
                },
                sopFormas, sopAbs, letrero: n.letrero);
            enEscena.PrepararRastrear(new[]
            {
                new HuellaEnEscena { idHuella = "huella-mano", visual = n.hMano.gameObject, punto = pH1, objetivoCuadro = n.hMano },
                new HuellaEnEscena { idHuella = "huella-polvo-1", visual = hPolvo1.gameObject, punto = pH2, objetivoCuadro = hPolvo1 },
                new HuellaEnEscena { idHuella = "huella-polvo-2", visual = hPolvo2.gameObject, punto = pH3, objetivoCuadro = hPolvo2 },
            });
            enEscena.RetrasarInicioVisualDelColor = true;

            // Coreografía física y sonora del saco real (~65 kg) para ambos usos (orden fijo: 0 cultiva, 1 carga).
            var escenaCafe = c.gameObject.AddComponent<EscenaSacoCafe>();
            escenaCafe.Preparar(
                enEscena, false, n.quienCultiva, n.quienCarga, n.companeroCarga,
                n.tarimaCargaInicial, n.tarimaDescarga, n.sacoMovible, n.sacoAbierto,
                n.puntoCosturaD, n.puntoCosturaI, n.puntoInteriorGranos, n.puntoBordeSacoI,
                n.puntoAgarreCargaD, n.puntoAgarreCargaI, n.puntoAgarreAyudanteD, n.puntoAgarreAyudanteI,
                n.puntoApoyoSacoD, n.puntoApoyoSacoI,
                n.chorreoGranos, n.punadoGranosMano, n.nubePolvoImpacto, n.marcasArrastreDescarga,
                zonaCultiva, zonaCarga);
            escenaCafe.PrepararSonidos(
                CargarClipCarga("carga_costura_abrir"),
                CargarClipCarga("carga_granos_mano"),
                CargarClipCarga("carga_granos_caer"),
                CargarClipCarga("carga_saco_agarrar"),
                CargarClipCarga("carga_saco_hombro"),
                CargarClipCarga("carga_paso_pesado_01"),
                CargarClipCarga("carga_paso_pesado_02"),
                CargarClipCarga("carga_paso_pesado_03"),
                CargarClipCarga("carga_cambiar_hombro"),
                CargarClipCarga("carga_saco_golpe"),
                CargarClipCarga("carga_polvo_nube"));
        }

        // ---- 4. RELECTURA OPCIONAL: El letrero del hielo rastreado hasta la cámara frigorífica ----
        static void ConstruirRelecturaHielo(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform r = MaterialesBase.Contenedor("Relectura: El letrero del hielo", raiz);
            r.SetPositionAndRotation(new Vector3(8.0f, 0f, 64.0f), Quaternion.Euler(0f, 180f, 0f));

            Material madera = MaterialM2("madera") ?? m.Mostrador;
            Material maderaOsc = MaterialM2("madera_oscura") ?? m.Oscuro;
            Material hierro = MaterialM2("hierro") ?? m.Tinta;
            Material hielo = MaterialM2("hielo") ?? m.Papel;

            // Arcón de hielo del callejón con postes, barra superior y tirantes de hierro sujetando el letrero (nada flota).
            MaterialesBase.Caja("ArconHielo", r, 0f, 0.56f, 0.65f, 1.95f, 1.12f, 1.05f, madera);
            MaterialesBase.Caja("BloqueSobreArconA", r, -0.35f, 1.32f, 0.65f, 0.48f, 0.42f, 0.42f, hielo, false).localRotation = Quaternion.Euler(0f, 14f, 0f);
            MaterialesBase.Caja("BloqueSobreArconB", r, 0.30f, 1.28f, 0.68f, 0.42f, 0.34f, 0.38f, hielo, false).localRotation = Quaternion.Euler(0f, -18f, 0f);
            MaterialesBase.Caja("PosteHieloIzq", r, -1.04f, 1.42f, 1.02f, 0.11f, 2.84f, 0.11f, maderaOsc, false);
            MaterialesBase.Caja("PosteHieloDer", r, 1.04f, 1.42f, 1.02f, 0.11f, 2.84f, 0.11f, maderaOsc, false);
            MaterialesBase.Caja("TravesanoHielo", r, 0f, 2.78f, 1.10f, 2.30f, 0.11f, 0.24f, maderaOsc, false);
            MaterialesBase.Caja("TiranteHieloIzq", r, -0.72f, 2.62f, 1.18f, 0.045f, 0.26f, 0.045f, hierro, false);
            MaterialesBase.Caja("TiranteHieloDer", r, 0.72f, 2.62f, 1.18f, 0.045f, 0.26f, 0.045f, hierro, false);

            Transform letrero = MaterialesBase.Contenedor("LetreroHieloAlmacen", r);
            letrero.localPosition = new Vector3(0f, 2.18f, 1.20f);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaHieloImpresa", letrero, 0f, 0f, 0f, 2.15f, 0.72f, 0.06f, m.Impreso, false), "glace");

            // Elemento entre mundos («hielo-del-mercado» en mundo-1 / hielo) colgado de un poste con brazo horizontal.
            MaterialesBase.Caja("PosteRefMercado", r, 2.48f, 1.18f, 1.04f, 0.11f, 2.36f, 0.11f, maderaOsc, false);
            MaterialesBase.Caja("BrazoRefMercado", r, 2.25f, 2.30f, 1.10f, 0.92f, 0.10f, 0.10f, hierro, false);
            Transform refMercado = MaterialesBase.Contenedor("ReferenciaHieloMercado", r);
            refMercado.localPosition = new Vector3(2.25f, 2.02f, 1.16f);
            MaterialesBase.Caja("AnillaRefIzq", refMercado, -0.26f, 0.24f, -0.02f, 0.04f, 0.16f, 0.04f, hierro, false);
            MaterialesBase.Caja("AnillaRefDer", refMercado, 0.26f, 0.24f, -0.02f, 0.04f, 0.16f, 0.04f, hierro, false);

            Transform visGrisalla = MaterialesBase.Contenedor("HieloMercado_Grisalla", refMercado);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaRefGris", visGrisalla, 0f, 0f, 0f, 0.86f, 0.46f, 0.05f, m.Impreso, false), "poisson_gemelo");

            Transform visRehecho = MaterialesBase.Contenedor("HieloMercado_Rehecho", refMercado);
            MaterialesBase.Caja("TablaRefPintada", visRehecho, 0f, 0f, 0f, 0.92f, 0.52f, 0.05f, madera, false)
                .localRotation = Quaternion.Euler(0f, 0f, 2.5f);
            for (int i = 0; i < 3; i++)
                MaterialesBase.Caja("CuboRef_" + i, visRehecho, -0.26f + i * 0.26f, 0f, 0.04f, 0.18f, 0.18f, 0.03f, hielo, false)
                    .localRotation = Quaternion.Euler(0f, 0f, -8f + i * 9f);
            visRehecho.gameObject.SetActive(false);

            Color[] paletaHieloOrigen =
            {
                new(0.26f, 0.52f, 0.78f), new(0.54f, 0.78f, 0.86f), new(0.20f, 0.34f, 0.58f), new(0.82f, 0.90f, 0.94f),
            };
            ZonaDeColor zonaOrigenHielo = MaterialesBase.Zona(
                refMercado, "origen-hielo-mundo-1", Vector3.zero, 0.90f,
                visRehecho.gameObject, System.Array.Empty<Renderer>(), paletaHieloOrigen);
            zonaOrigenHielo.Tecnica = TecnicaDeColor.Acuarela;

            // Tres rastros FBX de bloques partidos de hielo y escarcha rumbo a la cámara frigorífica.
            Transform hFrio1 = InstanciarM2("Almacen_RastroEscarcha", r, new Vector3(-1.90f, 0.01f, 1.25f), 180f, "Huella_Frio_1", conColision: false, proyectarSombra: false);
            MontarManchaEnHuellaSigno(hFrio1, TipoTintaAlmacenes.Escarcha, MaterialM2("saco_claro") ?? m.Papel);
            Transform hFrio2 = InstanciarM2("Almacen_RastroEscarcha", r, new Vector3(-5.25f, 0.01f, 1.22f), 178f, "Huella_Frio_2", conColision: false, proyectarSombra: false);
            Transform hFrio3 = InstanciarM2("Almacen_RastroEscarcha", r, new Vector3(-8.45f, 0.01f, 1.20f), 182f, "Huella_Frio_3", conColision: false, proyectarSombra: false);
            AnadirVolumenHuella(hFrio1);
            AnadirVolumenHuella(hFrio2);
            AnadirVolumenHuella(hFrio3);
            hFrio2.gameObject.SetActive(false);
            hFrio3.gameObject.SetActive(false);

            CrearMigasDeRastro(r, "MigasEscarcha", new Vector3(-2.85f, 0.012f, 1.24f), new Vector3(-9.50f, 0.012f, 1.15f), 9, hielo, 0.12f);

            // Cosa al final del rastro: la cámara frigorífica portuaria.
            Transform frigorifico = InstanciarM2("Almacen_CamaraFrigorifica", r, new Vector3(-10.65f, 0f, 0.55f), 0f, "CamaraFrigorifica");

            // Habitante de perfil junto a una válvula de tubería de salmuera (profundidad y escala propias).
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "ValvulaFrio", r, new Vector3(1.88f, 0.96f, 0.15f), new Vector3(0.32f, 0.04f, 0.32f), hierro, false)
                .localRotation = Quaternion.Euler(90f, 0f, 0f);
            HabitanteEnEscena encargadoFrio = MontarPersonajes.CrearHabitante(
                r, "Quien cuida la cámara frigorífica", "quien-cuida-frigorifico",
                new Vector3(1.56f, 0f, 0.32f), -74f,
                new Vector3(1.24f, 0f, 0.80f), -34f, m);
            encargadoFrio.transform.localScale = new Vector3(1.05f, 0.95f, 1.05f);

            // Dibujo rehecho a trazo de pincel (_SoloConColor = 1): picos de escarcha y corrientes frías.
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: hielo frigorífico", r);
            DibujarRehechoHielo(rehecho, new Vector3(0f, 2.18f, 1.24f), m);

            ZonaDeColor zona = MaterialesBase.Zona(
                r, "relectura-hielo", new Vector3(0.3f, 1.3f, 0.8f), 4.6f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(letrero), PaletaFrigorifico);
            zona.Tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;

            (Transform sopFormas, Transform sopAbs) = CrearSoportesM2(r, new Vector3(0f, 3.08f, 1.26f), new Vector3(2.40f, 0.90f, 0.40f));

            PuntoDeElemento pSigno = AnadirPunto(letrero.gameObject, "relectura-hielo", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.14f), 0.18f);
            PuntoDeElemento pRefMercado = AnadirPunto(refMercado.gameObject, "hielo-del-mercado", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.12f), 0.16f);
            pRefMercado.ConfigurarOrigenOtroMundo("mundo-1", "hielo", visRehecho.gameObject, visGrisalla.gameObject, zonaOrigenHielo);

            PuntoDeElemento pH1 = AnadirPunto(hFrio1.gameObject, "huella-frio-1", TipoElementoSigno.Huella, new Vector3(0f, 0.36f, 0f), 0.18f);
            PuntoDeElemento pH2 = AnadirPunto(hFrio2.gameObject, "huella-frio-2", TipoElementoSigno.Huella, new Vector3(0f, 0.36f, 0f), 0.18f);
            PuntoDeElemento pH3 = AnadirPunto(hFrio3.gameObject, "huella-frio-3", TipoElementoSigno.Huella, new Vector3(0f, 0.36f, 0f), 0.18f);
            PuntoDeElemento pCosa = AnadirPunto(frigorifico.gameObject, "camara-frigorifica", TipoElementoSigno.Cosa, new Vector3(0f, 1.55f, 1.25f), 0.18f);
            PuntoDeElemento pPersona = AnadirPunto(encargadoFrio.gameObject, "quien-cuida-frigorifico", TipoElementoSigno.Persona, new Vector3(0f, 1.42f, 0f), 0.18f);

            var enc = r.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, refMercado, hFrio1, encargadoFrio.transform, sopFormas },
                new Vector3(3.6f, 0f, 5.4f), 6.5f, new Vector3(0f, 0.22f, 1f), 42f, 0.08f);

            var enEscena = r.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pRefMercado, pH1, pH2, pH3, pCosa, pPersona },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quien-cuida-frigorifico",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = encargadoFrio,
                    },
                },
                sopFormas, sopAbs, refMercado, letrero: letrero);
            enEscena.PrepararRastrear(new[]
            {
                new HuellaEnEscena { idHuella = "huella-frio-1", visual = hFrio1.gameObject, punto = pH1, objetivoCuadro = hFrio1 },
                new HuellaEnEscena { idHuella = "huella-frio-2", visual = hFrio2.gameObject, punto = pH2, objetivoCuadro = hFrio2 },
                new HuellaEnEscena { idHuella = "huella-frio-3", visual = hFrio3.gameObject, punto = pH3, objetivoCuadro = hFrio3 },
            });
        }

        // ---- Utilidades compartidas de signos del Mundo 2 ----

        static void CrearMigasDeRastro(Transform padre, string nombre, Vector3 inicio, Vector3 fin, int cantidad, Material mat, float tam)
        {
            Transform cont = MaterialesBase.Contenedor(nombre, padre);
            for (int i = 0; i < cantidad; i++)
            {
                float t = (i + 0.5f) / cantidad;
                Vector3 p = Vector3.Lerp(inicio, fin, t);
                p.z += Mathf.Sin(i * 2.1f) * 0.16f;
                float esc = tam * (0.78f + (i % 3) * 0.16f);
                Transform m = MaterialesBase.Pieza(PrimitiveType.Sphere, $"Miga_{i}", cont, p, new Vector3(esc * 1.4f, esc * 0.24f, esc), mat, false);
                m.localRotation = Quaternion.Euler(0f, (i * 37f) % 180f, 0f);
                m.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            string sufijoSeguro = nombre.Replace(" ", "_").Replace(":", "");
            OptimizadorEscenas46.CombinarPorZonas(
                "Almacenes", "Migas_" + sufijoSeguro, cont,
                cont.GetComponentsInChildren<MeshFilter>(false),
                _ => "M", contenedorLotes: cont, limpiarSobrantes: true);
        }

        static void AnadirVolumenHuella(Transform huella) =>
            huella.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(1.50f, 0.85f, 0.85f), new Vector3(0f, 0.42f, 0f));

        static (Transform sopFormas, Transform sopAbs) CrearSoportesM2(Transform padre, Vector3 posFormas, Vector3 tamVolumen)
        {
            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", padre);
            sopFormas.localPosition = posFormas;
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(tamVolumen, new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", padre);
            sopAbs.localPosition = posFormas + new Vector3(0f, -0.52f, 0.08f);
            return (sopFormas, sopAbs);
        }
    }
}
