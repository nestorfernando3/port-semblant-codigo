using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Juego;
using PortSemblant.Mercado;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Construye el encargo 63 en <c>Mercado.unity</c> (con las correcciones de la dirección):
    /// - Cuatro oficios de lectura inmediata a 320 px con una forma principal rotunda y alto contraste de luminancia,
    ///   sin duplicar el humo transparente del freidor ni el vapor frío del hielo (sistema único en ConstruirMercadoVida).
    /// - Hueco despejado de al menos 80 cm en cada mostrador (<c>HuecoVendedor</c>) para que quien vende se asome.
    /// - Reverso acabado a 360° de los tableros, afiche despegable por esquina y letreros manuales en 3 idiomas.
    /// - Barandilla baja de hierro forjado con anillos huecos cerrando el hueco del río (x 12,6..21, z 43,52..45,30).
    /// </summary>
    public static class ConstruirMercadoOficios
    {
        public const string NombreBarandillaHuecoRio = "BarandillaHuecoRio";
        public const string NombreHuecoVendedor = "HuecoVendedor";
        const string CarpetaTexturas = "Assets/PortSemblant/Texturas/Mercado/";
        const string CarpetaMateriales = "Assets/PortSemblant/Materiales/Mercado/";
        const string CarpetaMallas = "Assets/PortSemblant/Mallas/";
        const string CarpetaSonido = "Assets/PortSemblant/Sonido/Mercado/";

        static int indiceLoteGlobal;

        struct MaterialesOficios
        {
            public Material Madera;
            public Material MaderaOsc;
            public Material MaderaMuyOscura;
            public Material Hierro;
            public Material HierroNegro;
            public Material FondoOscuro;
            public Material Piedra;
            public Material PiedraClara;
            public Material PiedraFogonClara;
            public Material Cuerda;
            public Material Tela;
            public Material SalBlanca;
            public Material PezClaro;
            public Material BaldeClaro;
            public Material RedOscura;
            public Material CharcoBrillo;
            public Material CharcoBorde;
            public Material AceiteOscuro;
            public Material BrasaFuego;
            public Material HieloBrillante;
            public Material LonaHielo;
            public Material ReversoPapel;
        }

        struct MallasEsculpidas
        {
            public Mesh Afiche;
            public Mesh PescadoSeco;
            public Mesh PescadoVivo;
            public Mesh RedPesca;
            public Mesh MontonSal;
            public Mesh BolsaSalabre;
            public Mesh CharcoOrganico;
            public Mesh ArcoSalpicadura;
            public Mesh LlamasFogon;
            public Mesh BloqueHielo;
            public Mesh LonaDoblada;
            public Mesh TenazaHielo;
            public Mesh GanchoForjado;
            public Mesh AnilloForjado;
        }

        public static void ConstruirEnMercado(Transform raizMercado, MaterialesBase m)
        {
            Directory.CreateDirectory(CarpetaMateriales);
            Directory.CreateDirectory(CarpetaMallas);
            ImportarTexturasOficios();

            indiceLoteGlobal = 0;

            var mallas = new MallasEsculpidas
            {
                Afiche = AsegurarMallaAficheCuadricula(),
                PescadoSeco = MallasOficiosMercado.PescadoSecoAbierto(),
                PescadoVivo = MallasOficiosMercado.PescadoVivoSaltando(),
                RedPesca = MallasOficiosMercado.RedPescaColgada(),
                MontonSal = MallasOficiosMercado.MontonSal(),
                BolsaSalabre = MallasOficiosMercado.BolsaSalabre(),
                CharcoOrganico = MallasOficiosMercado.CharcoOrganico(),
                ArcoSalpicadura = MallasOficiosMercado.ArcoSalpicadura(),
                LlamasFogon = MallasOficiosMercado.LlamasFogon(),
                BloqueHielo = MallasOficiosMercado.BloqueHieloFacetado(),
                LonaDoblada = MallasOficiosMercado.LonaDobladaHielo(),
                TenazaHielo = MallasOficiosMercado.TenazaDeHielo(),
                GanchoForjado = MallasOficiosMercado.GanchoForjadoJ(),
                AnilloForjado = MallasOficiosMercado.AnilloForjadoHueco(),
            };

            MaterialesOficios mo = PrepararMateriales(m);
            AudioClip clipDespegar = CargarSfx("oficio_afiche_despegar");

            MontarPuestoSeco(raizMercado, mo, mallas, clipDespegar);
            MontarPuestoVivo(raizMercado, mo, mallas, clipDespegar);
            MontarPuestoFrito(raizMercado, mo, mallas, clipDespegar);
            MontarPuestoHielo(raizMercado, mo, mallas, clipDespegar);
            MontarUmbralCestas(raizMercado, mo, mallas, clipDespegar);
            AsegurarHuecoVendedorEnToldos(raizMercado);

            ConstruirBarandillaHuecoRio(raizMercado, mo, mallas);
            OptimizadorEscenas46.LimpiarLotesSobrantes(OptimizadorEscenas46.CarpetaLotes + "Mercado/", "Oficio_Lote", indiceLoteGlobal);
        }

        // =========================================================================
        // 1. PUESTO SECO: hilera clara de peces abiertos sobre el toldo + redes + sal
        // =========================================================================

        static void MontarPuestoSeco(
            Transform raizMercado, MaterialesOficios mo, MallasEsculpidas ml, AudioClip clipDespegar)
        {
            Transform puesto = raizMercado.Find("Puesto: Seca el pescado");
            if (!puesto) return;

            var tab = ReconstruirTableroYReverso(
                puesto, "Letrero", "poisson",
                new Vector3(0f, 2.55f, 1.75f), new Vector2(3.20f, 0.80f),
                ml.Afiche, mo,
                MaterialLetreroManual("seco"),
                MaterialLetreroManual("pesca"));

            // Hueco despejado >= 80 cm en el costado derecho del mostrador (x = +0,55..+1,55) ante el vendedor.
            Transform hueco = CrearHuecoVendedor(puesto, new Vector3(1.05f, 1.00f, 0.72f));

            Transform oficio = MaterialesBase.Contenedor("Oficio_seco", puesto);
            var colgantes = new List<Transform>(10);
            var formaPrincipal = new List<Renderer>(6);

            // A. Mástiles altos oscuros de secadero que rebasan el toldo (enmarcan la hilera de peces claros).
            SinSombra(MaterialesBase.Caja("MastilSecoIzq", oficio, -2.36f, 2.30f, 1.06f, 0.11f, 4.60f, 0.11f, mo.MaderaMuyOscura, false));
            SinSombra(MaterialesBase.Caja("MastilSecoDer", oficio,  2.14f, 2.30f, 1.06f, 0.11f, 4.60f, 0.11f, mo.MaderaMuyOscura, false));
            SinSombra(MaterialesBase.Caja("CrucetaAltaIzq", oficio, -2.36f, 4.44f, 1.24f, 0.08f, 0.08f, 0.84f, mo.MaderaMuyOscura, false));
            SinSombra(MaterialesBase.Caja("CrucetaAltaDer", oficio,  2.14f, 4.44f, 1.24f, 0.08f, 0.08f, 0.84f, mo.MaderaMuyOscura, false));

            // B. Cuerda alta por ENCIMA del toldo y el letrero (y = 4,42 m) con la HILERA DE 5 PECES ABIERTOS CLAROS
            //    (forma principal: silueta clara _Valor=0,98 recortada contra la cubierta y las redes oscuras).
            Transform pivCuerdaAlta = MaterialesBase.Contenedor("CuerdaSecaderoAlta", oficio);
            pivCuerdaAlta.localPosition = new Vector3(-0.11f, 4.42f, 1.44f);
            CrearCuerdaCatenaria(pivCuerdaAlta, "CaboAlto", 4.48f, 0.22f, 0.038f, mo.HierroNegro);
            CombinarHijosEstaticos(pivCuerdaAlta, null, "LoteCuerdaSeco");

            float[] xsAltos = { -1.68f, -0.88f, -0.06f, 0.74f, 1.48f };
            float[] largosAltos = { 0.96f, 1.06f, 1.00f, 1.04f, 0.94f };
            for (int i = 0; i < xsAltos.Length; i++)
            {
                float xRel = xsAltos[i] + 0.11f;
                float flecha = -0.22f * (1f - Mathf.Pow(xRel / 2.24f, 2f));
                Transform piv = MaterialesBase.Contenedor("PezAltoSol_" + i, pivCuerdaAlta);
                piv.localPosition = new Vector3(xRel, flecha - 0.02f, 0f);
                Transform pez = CrearObjetoMalla("PezAbierto_" + i, piv, ml.PescadoSeco, mo.PezClaro,
                    Vector3.zero, Quaternion.Euler(0f, i % 2 == 0 ? 10f : -10f, 0f),
                    new Vector3(largosAltos[i] * 1.24f, largosAltos[i], largosAltos[i]));
                colgantes.Add(piv);
                if (pez.TryGetComponent(out Renderer rPez)) formaPrincipal.Add(rPez);
            }

            // C. Redes de pesca en rombos y toldillo oscuro trasero de secadero (recorta con nitidez los 5 peces claros
            //    frente a las claraboyas del techo, sin invadir jamás Letrero ni SoporteFormas: y=3,32..4,40, z=1,10).
            SinSombra(MaterialesBase.Caja("TelonOscuroSecadero", oficio, -0.10f, 3.86f, 1.08f, 4.35f, 1.12f, 0.04f, mo.FondoOscuro, false));

            Transform redAlta = MaterialesBase.Contenedor("RedSecaderoAlta", oficio);
            redAlta.localPosition = new Vector3(-2.32f, 4.30f, 1.26f);
            CrearObjetoMalla("MallaRedAlta", redAlta, ml.RedPesca, mo.RedOscura,
                Vector3.zero, Quaternion.Euler(0f, 18f, 0f), new Vector3(1.18f, 2.45f, 1.0f));
            SinSombra(MaterialesBase.Caja("PaloRedAlta", redAlta, 0f, 0.02f, 0f, 1.24f, 0.045f, 0.045f, mo.MaderaMuyOscura, false));
            colgantes.Add(redAlta);

            Transform redTecho = MaterialesBase.Contenedor("RedColgadaCima", oficio);
            redTecho.localPosition = new Vector3(0.15f, 4.36f, 1.18f);
            CrearObjetoMalla("MallaRedCima", redTecho, ml.RedPesca, mo.RedOscura,
                Vector3.zero, Quaternion.Euler(0f, -6f, 0f), new Vector3(3.60f, 1.15f, 0.85f));
            colgantes.Add(redTecho);

            // D. Artesa oscura de sal gruesa con pirámide blanca en el flanco izquierdo (deja despejado el lado derecho).
            Transform artesaSal = MaterialesBase.Contenedor("SalPrimerTermino", oficio);
            artesaSal.localPosition = new Vector3(-1.12f, 0f, 1.48f);
            MaterialesBase.Caja("CajonSal", artesaSal, 0f, 0.24f, 0f, 1.24f, 0.48f, 0.64f, mo.MaderaMuyOscura, true);
            SinSombra(MaterialesBase.Caja("BordeSalF", artesaSal, 0f, 0.50f, 0.30f, 1.28f, 0.06f, 0.06f, mo.MaderaOsc, false));
            CrearObjetoMalla("PiramideSalA", artesaSal, ml.MontonSal, mo.SalBlanca,
                new Vector3(-0.08f, 0.44f, 0.02f), Quaternion.Euler(0f, 18f, 0f), new Vector3(1.18f, 1.14f, 0.96f));
            Transform pala = SinSombra(MaterialesBase.Caja("PalaSal", artesaSal, 0.20f, 0.82f, 0.04f, 0.05f, 0.72f, 0.05f, mo.MaderaMuyOscura, false));
            pala.localRotation = Quaternion.Euler(14f, 0f, -26f);

            var protegidos = new HashSet<Transform>(colgantes) { pivCuerdaAlta };
            foreach (Renderer r in formaPrincipal) if (r) protegidos.Add(r.transform);
            CombinarHijosEstaticos(oficio, protegidos, "LoteSeco");

            var rendsPista = RecogerRenderersDe(oficio);
            Transform puntoPista = CrearPuntoPista(oficio, new Vector3(-0.10f, 3.65f, 1.44f));
            AudioSource fuente = CrearFuenteSonidoOficio(puntoPista, "SonidoOficio_seco");

            MontarComponenteOficio(
                puesto, "seco", TipoOficioVisual.Seco, puntoPista, oficio, tab,
                colgantes.ToArray(), Array.Empty<Transform>(), Array.Empty<Vector3>(), Array.Empty<Vector3>(), Array.Empty<Vector3>(),
                Array.Empty<Transform>(), rendsPista, formaPrincipal.ToArray(), hueco,
                new Color(0.96f, 0.72f, 0.22f, 1f),
                fuente, CargarSerieOficio("oficio_seco_", 3), clipDespegar,
                2.2f, 4.1f, 0.34f, 6311);
        }

        // =========================================================================
        // 2. PUESTO VIVO: baldes claros grandes con agua brillante y pez entero saltando
        // =========================================================================

        static void MontarPuestoVivo(
            Transform raizMercado, MaterialesOficios mo, MallasEsculpidas ml, AudioClip clipDespegar)
        {
            Transform puesto = raizMercado.Find("Puesto: Lo trae vivo");
            if (!puesto) return;

            var tab = ReconstruirTableroYReverso(
                puesto, "Letrero", "poisson",
                new Vector3(0f, 2.55f, 1.75f), new Vector2(3.20f, 0.80f),
                ml.Afiche, mo,
                MaterialLetreroManual("vivo"),
                null);

            // Hueco despejado >= 80 cm en el costado derecho del mostrador (x = +0,55..+1,55) ante el vendedor.
            Transform hueco = CrearHuecoVendedor(puesto, new Vector3(1.05f, 1.00f, 0.72f));

            Transform oficio = MaterialesBase.Contenedor("Oficio_vivo", puesto);
            var colgantes = new List<Transform>(4);
            var flujo = new List<Transform>(6);
            var origFlujo = new List<Vector3>(6);
            var despFlujo = new List<Vector3>(6);
            var escFlujo = new List<Vector3>(6);
            var secundarios = new List<Transform>(6);
            var formaPrincipal = new List<Renderer>(12);

            // A. Fondo oscuro húmedo (tarima, frente y respaldo de madera mojada oscura) para que los baldes CLAROS
            //    y el pez entero saltando recorten con nitidez inmediata a 320 px!
            Transform grpBaldes = MaterialesBase.Contenedor("BaldesVivosFrente", oficio);
            SinSombra(MaterialesBase.Caja("TarimaMojadaVivo", grpBaldes, -0.82f, 0.04f, 1.78f, 2.60f, 0.08f, 1.56f, mo.FondoOscuro, false));
            SinSombra(MaterialesBase.Caja("FrenteOscuroVivo", grpBaldes, -0.82f, 0.50f, 1.18f, 2.38f, 0.96f, 0.06f, mo.FondoOscuro, false));
            SinSombra(MaterialesBase.Caja("RespaldoOscuroVivo", grpBaldes, -0.82f, 1.48f, 0.42f, 2.20f, 1.12f, 0.06f, mo.FondoOscuro, false));

            // Tres BALDES GRANDES Y CLAROS (_Valor=0,97 con zunchos negros finos y agua brillante) en izquierda/centro.
            var specsBaldes = new (Vector3 pos, float radio, float alto, bool conPez)[]
            {
                (new Vector3(-1.58f, 0.08f, 1.62f), 0.36f, 0.66f, false),
                (new Vector3(-0.78f, 0.08f, 1.68f), 0.38f, 0.62f, true),
                (new Vector3(-0.02f, 0.08f, 1.60f), 0.34f, 0.56f, false),
            };
            for (int i = 0; i < specsBaldes.Length; i++)
            {
                var sp = specsBaldes[i];
                CrearBaldeClaroConAgua(grpBaldes, "BaldeVivo_" + i, sp.pos, sp.radio, sp.alto, sp.conPez,
                    mo, ml.PescadoVivo, formaPrincipal, out Transform pezSalto);
                if (pezSalto) secundarios.Add(pezSalto);
            }

            // B. Charco orgánico oscuro en el borde delantero de la tarima mojada (sin blanquear el entorno inmediato de los baldes).
            Transform charcos = MaterialesBase.Contenedor("CharcosSalpicados", oficio);
            CrearObjetoMalla("BordeMojadoCharco", charcos, ml.CharcoOrganico, mo.CharcoBorde,
                new Vector3(-0.78f, 0.011f, 2.48f), Quaternion.Euler(0f, 8f, 0f), new Vector3(2.95f, 1f, 1.25f));
            Transform espejoA = CrearObjetoMalla("EspejoAguaPrincipal", charcos, ml.CharcoOrganico, mo.CharcoBrillo,
                new Vector3(-0.78f, 0.017f, 2.86f), Quaternion.Euler(0f, 8f, 0f), new Vector3(1.55f, 1f, 0.62f));
            secundarios.Add(espejoA);

            // C. Salabre esbelto apoyado en el costado izquierdo (sin competir con la silueta central).
            Transform salabre = MaterialesBase.Contenedor("SalabreAltoVivo", oficio);
            salabre.localPosition = new Vector3(-2.30f, 0f, 1.22f);
            Transform paloS = SinSombra(MaterialesBase.Caja("PaloSalabre", salabre, 0f, 1.68f, 0f, 0.055f, 3.36f, 0.055f, mo.MaderaOsc, false));
            paloS.localRotation = Quaternion.Euler(0f, 0f, -9f);
            Transform aroPiv = MaterialesBase.Contenedor("AroSalabrePiv", salabre);
            aroPiv.localPosition = new Vector3(0.26f, 3.32f, 0.06f);
            aroPiv.localRotation = Quaternion.Euler(14f, 18f, -12f);
            CrearAroSalabre(aroPiv, 0.34f, mo, ml.BolsaSalabre);
            CombinarHijosEstaticos(aroPiv, null, "LoteSalabre");
            colgantes.Add(aroPiv);

            // D. Tres arcos claros de agua saltando desde la tina y los baldes.
            Transform grpSalp = MaterialesBase.Contenedor("SalpicadurasVivas", oficio);
            var arcos = new (Vector3 orig, Vector3 desp, Vector3 rot, Vector3 esc)[]
            {
                (new(-1.12f, 1.50f, 0.90f), new(-0.22f, 0.40f, 0.54f), new(-12f, -24f,  10f), new(1.22f, 1.22f, 1.22f)),
                (new(-0.74f, 1.54f, 0.92f), new( 0.06f, 0.46f, 0.58f), new(-16f,   4f,  -4f), new(1.32f, 1.32f, 1.32f)),
                (new(-0.34f, 1.50f, 0.88f), new( 0.24f, 0.38f, 0.52f), new(-12f,  26f, -12f), new(1.18f, 1.18f, 1.18f)),
            };
            for (int i = 0; i < arcos.Length; i++)
            {
                var a = arcos[i];
                float uIni = (i + 0.35f) / arcos.Length;
                Vector3 posIni = a.orig + new Vector3(a.desp.x * uIni, 4f * uIni * (1f - uIni) * a.desp.y, a.desp.z * uIni);
                Transform arco = CrearObjetoMalla("ArcoSalpicadura_" + i, grpSalp, ml.ArcoSalpicadura, mo.CharcoBrillo,
                    posIni, Quaternion.Euler(a.rot), a.esc);
                flujo.Add(arco);
                origFlujo.Add(a.orig);
                despFlujo.Add(a.desp);
                escFlujo.Add(a.esc);
            }

            // E. GRAN PEZ ENTERO CLARO SALTANDO sobre la tina oscura (despejado bajo el letrero, silueta rotunda!).
            Transform pezAlto = CrearObjetoMalla("PezVivoBrillante", oficio, ml.PescadoVivo, mo.PezClaro,
                new Vector3(-0.76f, 1.56f, 0.98f), Quaternion.Euler(0f, -10f, -18f), new Vector3(1.82f, 1.82f, 1.82f));
            secundarios.Add(pezAlto);
            if (pezAlto.TryGetComponent(out Renderer rPezAlto)) formaPrincipal.Add(rPezAlto);

            var protegidos = new HashSet<Transform>(colgantes);
            foreach (Transform t in flujo) protegidos.Add(t);
            foreach (Transform t in secundarios) protegidos.Add(t);
            foreach (Renderer r in formaPrincipal) if (r) protegidos.Add(r.transform);
            CombinarHijosEstaticos(grpBaldes, protegidos, "LoteBaldesVivo");
            CombinarHijosEstaticos(oficio, new HashSet<Transform>(protegidos) { grpBaldes, charcos, grpSalp, salabre }, "LoteVivo");

            var rendsPista = RecogerRenderersDe(oficio);
            Transform puntoPista = CrearPuntoPista(oficio, new Vector3(-0.78f, 1.24f, 1.56f));
            AudioSource fuente = CrearFuenteSonidoOficio(puntoPista, "SonidoOficio_vivo");

            MontarComponenteOficio(
                puesto, "vivo", TipoOficioVisual.Vivo, puntoPista, oficio, tab,
                colgantes.ToArray(), flujo.ToArray(), origFlujo.ToArray(), despFlujo.ToArray(), escFlujo.ToArray(),
                secundarios.ToArray(), rendsPista, formaPrincipal.ToArray(), hueco,
                new Color(0.14f, 0.62f, 0.60f, 1f),
                fuente, CargarSerieOficio("oficio_vivo_", 3), clipDespegar,
                1.35f, 2.95f, 0.36f, 6322);
        }

        // =========================================================================
        // 3. PUESTO FRITO: sartén oscura enorme con peces claros, fuego y humo único (en Vida)
        // =========================================================================

        static void MontarPuestoFrito(
            Transform raizMercado, MaterialesOficios mo, MallasEsculpidas ml, AudioClip clipDespegar)
        {
            Transform puesto = raizMercado.Find("Puesto: Lo fríe");
            if (!puesto) return;

            var tab = ReconstruirTableroYReverso(
                puesto, "Letrero", "poisson",
                new Vector3(0f, 2.55f, 1.75f), new Vector2(3.20f, 0.80f),
                ml.Afiche, mo,
                MaterialLetreroManual("frito"),
                null);

            // Quita la masa opaca de humo preexistente del prefab Puesto_Fogon para dejar un ÚNICO humo transparente.
            EliminarHumoOpacoDelPrefabFogon(puesto);

            // Hueco despejado >= 80 cm en el costado derecho del mostrador (x = +0,55..+1,55) ante el vendedor.
            Transform hueco = CrearHuecoVendedor(puesto, new Vector3(1.05f, 1.00f, 0.72f));

            Transform oficio = MaterialesBase.Contenedor("Oficio_frito", puesto);
            var secundarios = new List<Transform>(6);
            var formaPrincipal = new List<Renderer>(6);

            // A. Fogón frontal de piedra CLARA (_Valor=0,90) para enmarcar con máximo contraste la boca negra con llamas
            //    y la SARTÉN OSCURA ENORME arriba!
            Transform fogonFrente = MaterialesBase.Contenedor("SartenGrandeYFogon", oficio);
            fogonFrente.localPosition = new Vector3(-0.84f, 0f, 1.38f);

            MaterialesBase.Caja("BaseFogonFrente", fogonFrente, 0f, 0.48f, 0f, 1.42f, 0.96f, 0.78f, mo.PiedraFogonClara, true);
            SinSombra(MaterialesBase.Caja("LosaFogonFrente", fogonFrente, 0f, 0.99f, 0f, 1.50f, 0.08f, 0.84f, mo.SalBlanca, false));
            Transform boca = SinSombra(MaterialesBase.Caja("BocaFogonOscura", fogonFrente, 0f, 0.42f, 0.36f, 0.76f, 0.54f, 0.08f, mo.HierroNegro, false));
            if (boca.TryGetComponent(out Renderer rBoca)) formaPrincipal.Add(rBoca);

            Transform lenoA = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "LenoA", fogonFrente,
                new Vector3(-0.04f, 0.22f, 0.41f), new Vector3(0.09f, 0.28f, 0.09f), mo.MaderaOsc, false));
            lenoA.localRotation = Quaternion.Euler(0f, 18f, 78f);
            Transform lenoB = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "LenoB", fogonFrente,
                new Vector3(0.06f, 0.24f, 0.40f), new Vector3(0.085f, 0.26f, 0.085f), mo.MaderaOsc, false));
            lenoB.localRotation = Quaternion.Euler(0f, -24f, -74f);
            Transform llamas = CrearObjetoMalla("LlamasFogon", fogonFrente, ml.LlamasFogon, mo.BrasaFuego,
                new Vector3(0f, 0.22f, 0.42f), Quaternion.identity, new Vector3(1.12f, 1.15f, 1.0f));
            secundarios.Add(llamas);

            // B. SARTÉN OSCURA ENORME (1,74 m de diámetro, inclinada 35° hacia el pasillo para leerse redonda entera a 320 px!)
            //    con DOS PECES CLAROS BRILLANTES dentro y mango largo negro (llegando a x <= +0,44 para no tocar HuecoVendedor).
            Transform sarten = MaterialesBase.Contenedor("SartenGrande", fogonFrente);
            sarten.localPosition = new Vector3(0f, 1.24f, 0.08f);
            sarten.localRotation = Quaternion.Euler(35f, 0f, 0f);
            Transform cuerpoS = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "CuerpoSarten", sarten,
                Vector3.zero, new Vector3(1.74f, 0.10f, 1.74f), mo.HierroNegro, false));
            Transform aceiteS = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "AceiteSarten", sarten,
                new Vector3(0f, 0.070f, 0f), new Vector3(1.54f, 0.03f, 1.54f), mo.AceiteOscuro, false));
            Transform mango = SinSombra(MaterialesBase.Caja("MangoLargoSarten", sarten, 0.94f, 0.14f, 0.16f, 0.84f, 0.09f, 0.11f, mo.HierroNegro, false));
            mango.localRotation = Quaternion.Euler(0f, -10f, 11f);
            Transform anilla = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "AnillaMango", sarten,
                new Vector3(1.30f, 0.22f, 0.24f), new Vector3(0.16f, 0.05f, 0.16f), mo.HierroNegro, false));

            if (cuerpoS.TryGetComponent(out Renderer rCuerpo)) formaPrincipal.Add(rCuerpo);
            if (aceiteS.TryGetComponent(out Renderer rAceite)) formaPrincipal.Add(rAceite);
            if (mango.TryGetComponent(out Renderer rMango)) formaPrincipal.Add(rMango);
            if (anilla.TryGetComponent(out Renderer rAnilla)) formaPrincipal.Add(rAnilla);

            // Dos peces GRANDES Y CLAROS (_Valor=0,98) friéndose sobre la sartén negra (máximo contraste figura-fondo).
            CrearObjetoMalla("PezFritoEnSartenA", sarten, ml.PescadoVivo, mo.PezClaro,
                new Vector3(-0.24f, 0.12f, 0.20f), Quaternion.Euler(90f, 20f, 0f), new Vector3(1.12f, 1.05f, 0.72f));
            CrearObjetoMalla("PezFritoEnSartenB", sarten, ml.PescadoVivo, mo.PezClaro,
                new Vector3(0.22f, 0.12f, -0.18f), Quaternion.Euler(90f, -155f, 0f), new Vector3(1.06f, 0.98f, 0.72f));

            for (int b = 0; b < 3; b++)
            {
                float ang = b * 2.1f + 0.4f;
                Transform burb = SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "BurbujaAceite_" + b, sarten,
                    new Vector3(Mathf.Cos(ang) * 0.36f, 0.12f, Mathf.Sin(ang) * 0.28f), new Vector3(0.055f, 0.045f, 0.055f), mo.BrasaFuego, false));
                secundarios.Add(burb);
            }

            // Garrafa única de aceite a la izquierda del fogón (deja despejado todo el lado derecho y el hueco del vendedor).
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "GarrafaAceitePan", oficio,
                new Vector3(-1.82f, 0.32f, 1.38f), new Vector3(0.42f, 0.50f, 0.42f), mo.PiedraFogonClara, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "CuelloGarrafa", oficio,
                new Vector3(-1.82f, 0.62f, 1.38f), new Vector3(0.14f, 0.14f, 0.14f), mo.HierroNegro, false));

            // NOTA: el humo del freidor vive en un ÚNICO sistema transparente de volutas en ConstruirMercadoVida («Vapor del freidor»).

            var protegidos = new HashSet<Transform>(secundarios);
            foreach (Renderer r in formaPrincipal) if (r) protegidos.Add(r.transform);
            CombinarHijosEstaticos(oficio, protegidos, "LoteFrito");

            var rendsPista = RecogerRenderersDe(oficio);
            Transform puntoPista = CrearPuntoPista(oficio, new Vector3(-0.84f, 1.34f, 1.44f));
            AudioSource fuente = CrearFuenteSonidoOficio(puntoPista, "SonidoOficio_frito");

            MontarComponenteOficio(
                puesto, "frito", TipoOficioVisual.Frito, puntoPista, oficio, tab,
                Array.Empty<Transform>(), Array.Empty<Transform>(), Array.Empty<Vector3>(), Array.Empty<Vector3>(), Array.Empty<Vector3>(),
                secundarios.ToArray(), rendsPista, formaPrincipal.ToArray(), hueco,
                new Color(0.92f, 0.42f, 0.14f, 1f),
                fuente, CargarSerieOficio("oficio_frito_", 3), clipDespegar,
                0.95f, 1.65f, 0.35f, 6333);
        }

        // =========================================================================
        // 4. PUESTO HIELO: 3 bloques CÚBICOS limpios casi blancos, tenazas negras y vapor único sobre madera oscura
        // =========================================================================

        static void MontarPuestoHielo(
            Transform raizMercado, MaterialesOficios mo, MallasEsculpidas ml, AudioClip clipDespegar)
        {
            Transform puesto = raizMercado.Find("Puesto: Solo vende hielo");
            if (!puesto) return;

            var tab = ReconstruirTableroYReverso(
                puesto, "Letrero", "poisson",
                new Vector3(0f, 2.55f, 1.75f), new Vector2(3.20f, 0.80f),
                ml.Afiche, mo,
                MaterialLetreroManual("hielo"),
                null);

            // Hueco despejado >= 80 cm en el costado derecho del mostrador (x = +0,55..+1,55) ante el vendedor.
            Transform hueco = CrearHuecoVendedor(puesto, new Vector3(1.05f, 1.00f, 0.72f));

            Transform oficio = MaterialesBase.Contenedor("Oficio_hielo", puesto);
            var colgantes = new List<Transform>(6);
            var secundarios = new List<Transform>(4);
            var formaPrincipal = new List<Renderer>(6);

            // A. Cajón frigorífico, tarima y respaldo de MADERA MUY OSCURA (_Valor=0,06) para recortar con nitidez
            //    tanto los 3 enormes bloques cúbicos casi blancos como el velo pálido único de vapor frío!
            Transform tarimaHielo = MaterialesBase.Contenedor("BloquesHieloPrimerTermino", oficio);
            tarimaHielo.localPosition = new Vector3(-0.76f, 0f, 1.22f);
            MaterialesBase.Caja("TarimaOscuraHielo", tarimaHielo, 0f, 0.02f, 0.68f, 2.32f, 0.04f, 1.38f, mo.FondoOscuro, false);
            SinSombra(MaterialesBase.Caja("FrenteOscuroHielo", tarimaHielo, 0f, 0.39f, 0.32f, 2.26f, 0.78f, 0.08f, mo.FondoOscuro, false));
            SinSombra(MaterialesBase.Caja("BaseOscuraBloquesHielo", tarimaHielo, 0f, 0.79f, -0.02f, 2.26f, 0.08f, 0.86f, mo.FondoOscuro, false));
            SinSombra(MaterialesBase.Caja("RespaldoOscuroHielo", tarimaHielo, 0f, 1.44f, -0.46f, 2.52f, 1.32f, 0.08f, mo.FondoOscuro, false));

            // B. TRES ENORMES BLOQUES CÚBICOS CASI BLANCOS (_Valor=0,98) con aristas rectas y limpias
            //    asentados en el cajón oscuro (y = 0,83..2,06 m, 100 % debajo de POISSON sin tocar el rótulo).
            var bloques = new (Vector3 pos, Vector3 tam, float giroY)[]
            {
                (new(-0.48f, 1.20f,  0.02f), new(0.94f, 0.78f, 0.74f),  3f),
                (new( 0.48f, 1.19f,  0.02f), new(0.90f, 0.76f, 0.72f), -4f),
                (new( 0.00f, 1.79f, -0.06f), new(0.80f, 0.52f, 0.66f),  2f),
            };
            for (int i = 0; i < bloques.Length; i++)
            {
                var bl = bloques[i];
                Transform b = CrearObjetoMalla("BloqueHieloFrente_" + i, tarimaHielo, ml.BloqueHielo, mo.HieloBrillante,
                    bl.pos, Quaternion.Euler(0f, bl.giroY, 0f), bl.tam);
                if (b.TryGetComponent(out Renderer rBl)) formaPrincipal.Add(rBl);
            }

            // Lona oscura doblada en el costado izquierdo del primer bloque (enmarca sin tapar las aristas limpias).
            CrearObjetoMalla("LonaHieloCorrida", tarimaHielo, ml.LonaDoblada, mo.LonaHielo,
                new Vector3(-1.04f, 1.24f, 0.02f), Quaternion.Euler(0f, 168f, 0f), new Vector3(0.76f, 0.80f, 0.76f));

            // C. Pórtico superior de hierro negro con 2 TENAZAS DE HIELO y 2 GANCHOS FORJADOS sobre el toldo.
            Transform rackGanchos = MaterialesBase.Contenedor("GanchosHieloAltos", oficio);
            rackGanchos.localPosition = new Vector3(0f, 0f, 1.18f);
            SinSombra(MaterialesBase.Caja("PosteGanchosIzq", rackGanchos, -1.96f, 2.02f, 0f, 0.085f, 4.04f, 0.085f, mo.HierroNegro, false));
            SinSombra(MaterialesBase.Caja("PosteGanchosDer", rackGanchos,  1.96f, 2.02f, 0f, 0.085f, 4.04f, 0.085f, mo.HierroNegro, false));
            SinSombra(MaterialesBase.Caja("VigaGanchosHielo", rackGanchos, 0f, 4.00f, 0.06f, 4.08f, 0.08f, 0.08f, mo.HierroNegro, false));

            var colgGanchos = new (float x, bool tenaza, float esc)[]
            {
                (-1.26f, true,  1.15f),
                (-0.40f, false, 1.18f),
                ( 0.44f, true,  1.24f),
                ( 1.24f, false, 1.12f),
            };
            for (int g = 0; g < colgGanchos.Length; g++)
            {
                var cg = colgGanchos[g];
                Transform pivG = MaterialesBase.Contenedor((cg.tenaza ? "TenazaHielo_" : "GanchoHielo_") + g, rackGanchos);
                pivG.localPosition = new Vector3(cg.x, 3.96f, 0.06f);
                CrearObjetoMalla("Herraje_" + g, pivG, cg.tenaza ? ml.TenazaHielo : ml.GanchoForjado, mo.HierroNegro,
                    Vector3.zero, Quaternion.Euler(0f, g % 2 == 0 ? 10f : -10f, 0f), Vector3.one * cg.esc);
                colgantes.Add(pivG);
            }

            // D. Gotas frías cayendo desde el mostrador hacia la tarima oscura.
            //    (El vapor frío pálido vive en un ÚNICO sistema transparente en ConstruirMercadoVida: «Vapor del hielo».)
            Vector3[] origGotas = { new(-1.12f, 0.98f, 1.30f), new(-0.76f, 1.00f, 1.30f), new(-0.34f, 0.96f, 1.30f) };
            for (int i = 0; i < origGotas.Length; i++)
            {
                Transform gota = SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "GotaHielo_" + i, oficio,
                    origGotas[i], new Vector3(0.048f, 0.105f, 0.048f), mo.CharcoBrillo, false));
                secundarios.Add(gota);
            }

            var protegidos = new HashSet<Transform>(colgantes);
            foreach (Transform t in secundarios) protegidos.Add(t);
            foreach (Renderer r in formaPrincipal) if (r) protegidos.Add(r.transform);
            CombinarHijosEstaticos(oficio, protegidos, "LoteHielo");

            var rendsPista = RecogerRenderersDe(oficio);
            Transform puntoPista = CrearPuntoPista(oficio, new Vector3(-0.76f, 1.38f, 1.24f));
            AudioSource fuente = CrearFuenteSonidoOficio(puntoPista, "SonidoOficio_hielo");

            MontarComponenteOficio(
                puesto, "hielo", TipoOficioVisual.Hielo, puntoPista, oficio, tab,
                colgantes.ToArray(), Array.Empty<Transform>(), Array.Empty<Vector3>(), Array.Empty<Vector3>(), Array.Empty<Vector3>(),
                secundarios.ToArray(), rendsPista, formaPrincipal.ToArray(), hueco,
                new Color(0.28f, 0.62f, 0.88f, 1f),
                fuente, CargarSerieOficio("oficio_hielo_", 3), clipDespegar,
                1.85f, 3.65f, 0.34f, 6344);
        }

        // =========================================================================
        // 5. UMBRAL DE LAS CESTAS Y HUECO DE VENDEDOR EN TOLDOS
        // =========================================================================

        static void MontarUmbralCestas(
            Transform raizMercado, MaterialesOficios mo, MallasEsculpidas ml, AudioClip clipDespegar)
        {
            Transform umbral = raizMercado.Find("Umbral: Dos cestas");
            if (!umbral) return;

            var tab = ReconstruirTableroYReverso(
                umbral, "Etiqueta mar", "panier",
                Vector3.zero, new Vector2(1.15f, 0.42f),
                ml.Afiche, mo,
                MaterialLetreroManual("umbral"),
                null,
                esMiniatura: true);

            ReconstruirSoloReversoDeEtiqueta(umbral, "Etiqueta vacía", "panier", new Vector2(1.15f, 0.42f), ml.Afiche, mo);

            Transform hueco = CrearHuecoVendedor(umbral, new Vector3(0.05f, 1.00f, 0.65f));
            Transform cestaMar = umbral.Find("Cesta del mar");
            Transform oficio = MaterialesBase.Contenedor("Oficio_umbral", umbral);

            var rendsPista = new List<Renderer>(16);
            var colgantes = new List<Transform>(4);
            if (cestaMar)
            {
                rendsPista.AddRange(cestaMar.GetComponentsInChildren<Renderer>());
                foreach (Transform h in cestaMar)
                    if (h.name == "Gaviota") colgantes.Add(h);
            }

            Vector3 posPista = cestaMar ? cestaMar.localPosition + new Vector3(0f, 1.35f, 0f) : new Vector3(-1.05f, 1.35f, 0.65f);
            Transform puntoPista = CrearPuntoPista(oficio, posPista);
            AudioSource fuente = CrearFuenteSonidoOficio(puntoPista, "SonidoOficio_umbral");

            MontarComponenteOficio(
                umbral, "umbral-cestas", TipoOficioVisual.Umbral, puntoPista, oficio, tab,
                colgantes.ToArray(), Array.Empty<Transform>(), Array.Empty<Vector3>(), Array.Empty<Vector3>(), Array.Empty<Vector3>(),
                Array.Empty<Transform>(), rendsPista.ToArray(), rendsPista.ToArray(), hueco,
                new Color(0.24f, 0.56f, 0.74f, 1f),
                fuente, CargarSerieOficio("oficio_umbral_", 2), clipDespegar,
                3.2f, 5.4f, 0.28f, 6355);
        }

        static void AsegurarHuecoVendedorEnToldos(Transform raizMercado)
        {
            Transform toldos = raizMercado.Find("Desarrollo: Los toldos");
            if (toldos)
                CrearHuecoVendedor(toldos, new Vector3(1.05f, 1.00f, 0.72f));
        }

        static Transform CrearHuecoVendedor(Transform puesto, Vector3 posLocal)
        {
            Transform previo = puesto.Find(NombreHuecoVendedor);
            if (previo) Object.DestroyImmediate(previo.gameObject);
            Transform h = new GameObject(NombreHuecoVendedor).transform;
            h.SetParent(puesto, false);
            h.localPosition = posLocal;
            h.localRotation = Quaternion.identity;
            return h;
        }

        // =========================================================================
        // 6. REVERSO ACABADO DEL TABLERO (360°) + AFICHE DESPEGABLE + LETRERO MANUAL (APROBADO)
        // =========================================================================

        struct ResultadoTablero
        {
            public Transform reverso;
            public MeshFilter filtroAfiche;
            public MeshRenderer rendererAfiche;
            public Vector2 tamano;
            public GameObject manualPrincipal;
            public GameObject manualAlterno;
            public Renderer[] solapadosRehecho;
        }

        static ResultadoTablero ReconstruirTableroYReverso(
            Transform signoRaiz,
            string nombreContenedorLetrero,
            string laminaImpresa,
            Vector3 centroLocal,
            Vector2 tamano,
            Mesh mallaAfiche,
            MaterialesOficios mo,
            Material matManualPrincipal,
            Material matManualAlterno,
            bool esMiniatura = false)
        {
            Transform letrero = signoRaiz.Find(nombreContenedorLetrero);
            if (!letrero)
                throw new InvalidOperationException($"No se encontró '{nombreContenedorLetrero}' en '{signoRaiz.name}'.");

            for (int i = letrero.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(letrero.GetChild(i).gameObject);

            float w = tamano.x;
            float h = tamano.y;
            float grosorMarco = esMiniatura ? 0.048f : 0.075f;
            float fondoBastidor = esMiniatura ? 0.045f : 0.064f;

            Transform bastidor = MaterialesBase.Contenedor("BastidorLetrero", letrero);
            bastidor.localPosition = centroLocal;

            if (!esMiniatura)
            {
                var bc = bastidor.gameObject.AddComponent<BoxCollider>();
                bc.size = new Vector3(w + grosorMarco, h + grosorMarco, fondoBastidor + 0.02f);
            }

            MaterialesBase.Caja("TableroBaseMadera", bastidor, 0f, 0f, 0f, w, h, fondoBastidor * 0.52f, mo.Madera, false);
            float mw = w + grosorMarco * 1.15f;
            float mh = h + grosorMarco * 1.15f;
            MaterialesBase.Caja("MarcoSup", bastidor, 0f,  (h + grosorMarco * 0.25f) * 0.5f, -0.004f, mw, grosorMarco, fondoBastidor, mo.MaderaOsc, false);
            MaterialesBase.Caja("MarcoInf", bastidor, 0f, -(h + grosorMarco * 0.25f) * 0.5f, -0.004f, mw, grosorMarco, fondoBastidor, mo.MaderaOsc, false);
            MaterialesBase.Caja("MarcoIzq", bastidor, -(w + grosorMarco * 0.25f) * 0.5f, 0f, -0.004f, grosorMarco, mh, fondoBastidor, mo.MaderaOsc, false);
            MaterialesBase.Caja("MarcoDer", bastidor,  (w + grosorMarco * 0.25f) * 0.5f, 0f, -0.004f, grosorMarco, mh, fondoBastidor, mo.MaderaOsc, false);

            Transform papelAtras = SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "PapelTensadoReverso", bastidor,
                new Vector3(0f, 0f, -(fondoBastidor * 0.28f + 0.004f)),
                new Vector3(w - grosorMarco * 0.7f, h - grosorMarco * 0.7f, 1f), mo.ReversoPapel, false));
            papelAtras.localRotation = Quaternion.identity;

            float zTrav = -(fondoBastidor * 0.52f + 0.006f);
            float gTrav = esMiniatura ? 0.032f : 0.048f;
            float pTrav = esMiniatura ? 0.018f : 0.028f;
            float[] xsV = { -w * 0.28f, w * 0.28f };
            for (int i = 0; i < xsV.Length; i++)
                SinSombra(MaterialesBase.Caja("TravesanoV_" + i, bastidor, xsV[i], 0f, zTrav, gTrav, h - grosorMarco * 0.4f, pTrav, mo.MaderaOsc, false));

            if (esMiniatura)
            {
                SinSombra(MaterialesBase.Caja("TravesanoSupH", bastidor, 0f,  h * 0.30f, zTrav, w - grosorMarco * 0.4f, gTrav * 0.75f, pTrav, mo.Madera, false));
                SinSombra(MaterialesBase.Caja("TravesanoInfH", bastidor, 0f, -h * 0.30f, zTrav, w - grosorMarco * 0.4f, gTrav * 0.75f, pTrav, mo.Madera, false));
            }
            else
            {
                SinSombra(MaterialesBase.Caja("TravesanoSupH", bastidor, 0f,  h * 0.36f, zTrav, w - grosorMarco * 0.4f, gTrav * 0.80f, pTrav, mo.Madera, false));
                SinSombra(MaterialesBase.Caja("TravesanoInfH", bastidor, 0f, -h * 0.36f, zTrav, w - grosorMarco * 0.4f, gTrav * 0.80f, pTrav, mo.Madera, false));

                for (int s = -1; s <= 1; s += 2)
                {
                    Transform diag = SinSombra(MaterialesBase.Caja(s < 0 ? "RiostraIzq" : "RiostraDer", bastidor,
                        s * w * 0.385f, 0f, zTrav + 0.006f, w * 0.24f, gTrav * 0.65f, pTrav * 0.75f, mo.Madera, false));
                    diag.localRotation = Quaternion.Euler(0f, 0f, s * 42f);

                    string lado = s < 0 ? "Izq" : "Der";
                    SinSombra(MaterialesBase.Caja("AnclajeHierro_" + lado, bastidor,
                        s * (w * 0.5f + 0.11f), 0.03f, -0.04f, 0.26f, 0.048f, 0.032f, mo.Hierro, false));
                    SinSombra(MaterialesBase.Caja("BrazoTraseroHierro_" + lado, bastidor,
                        s * (w * 0.5f + 0.22f), 0.03f, -0.10f, 0.038f, 0.052f, 0.14f, mo.Hierro, false));
                }
            }

            float zClavo = zTrav - pTrav * 0.55f;
            float tamClavo = esMiniatura ? 0.022f : 0.032f;
            var posClavos = new List<Vector2>
            {
                new(-w * 0.47f,  h * 0.43f), new( w * 0.47f,  h * 0.43f),
                new(-w * 0.47f, -h * 0.43f), new( w * 0.47f, -h * 0.43f),
            };
            foreach (float xv in xsV)
            {
                posClavos.Add(new Vector2(xv,  h * 0.36f));
                posClavos.Add(new Vector2(xv, -h * 0.36f));
            }
            for (int c = 0; c < posClavos.Count; c++)
                SinSombra(MaterialesBase.Caja("Clavo_" + c, bastidor, posClavos[c].x, posClavos[c].y, zClavo,
                    tamClavo, tamClavo, tamClavo * 0.65f, mo.Hierro, false));

            float zManual = fondoBastidor * 0.36f + 0.006f;
            GameObject manualPrin = CrearCaraLetreroManual("LetreroManualOficio", bastidor, new Vector3(0f, 0f, zManual),
                new Vector2(w - 0.04f, h - 0.04f), matManualPrincipal);
            manualPrin.SetActive(false);

            GameObject manualAlt = null;
            if (matManualAlterno)
            {
                manualAlt = CrearCaraLetreroManual("LetreroManualOficio_Pesca", bastidor, new Vector3(0f, 0f, zManual),
                    new Vector2(w - 0.04f, h - 0.04f), matManualAlterno);
                manualAlt.SetActive(false);
            }

            var protBastidor = new HashSet<Transform> { papelAtras, manualPrin.transform };
            if (manualAlt) protBastidor.Add(manualAlt.transform);
            CombinarHijosEstaticos(bastidor, protBastidor, "LoteBastidor");

            float zAfiche = zManual + 0.014f;
            var goAfiche = new GameObject("Lamina_" + laminaImpresa);
            goAfiche.transform.SetParent(letrero, false);
            goAfiche.transform.localPosition = centroLocal + new Vector3(0f, 0f, zAfiche);
            goAfiche.transform.localRotation = Quaternion.identity;
            goAfiche.transform.localScale = new Vector3(w, h, 1f);
            var mfAfiche = goAfiche.AddComponent<MeshFilter>();
            mfAfiche.sharedMesh = mallaAfiche;
            var mrAfiche = goAfiche.AddComponent<MeshRenderer>();
            mrAfiche.sharedMaterial = MaterialesBase.MaterialLamina(laminaImpresa);
            mrAfiche.shadowCastingMode = ShadowCastingMode.Off;
            mrAfiche.receiveShadows = false;

            ActualizarImpresosDeZonas(signoRaiz, new Renderer[] { mrAfiche });
            Renderer[] solapados = RecogerRenderersRehechoSolapados(signoRaiz);

            return new ResultadoTablero
            {
                reverso = bastidor,
                filtroAfiche = mfAfiche,
                rendererAfiche = mrAfiche,
                tamano = tamano,
                manualPrincipal = manualPrin,
                manualAlterno = manualAlt,
                solapadosRehecho = solapados,
            };
        }

        static void ReconstruirSoloReversoDeEtiqueta(
            Transform signoRaiz, string nombreContenedor, string lamina, Vector2 tamano, Mesh mallaAfiche, MaterialesOficios mo)
        {
            Transform cont = signoRaiz.Find(nombreContenedor);
            if (!cont) return;
            for (int i = cont.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(cont.GetChild(i).gameObject);

            float w = tamano.x, h = tamano.y, gm = 0.048f, fb = 0.045f;
            Transform bast = MaterialesBase.Contenedor("BastidorEtiquetaGemela", cont);
            MaterialesBase.Caja("TableroMadera", bast, 0f, 0f, 0f, w, h, fb * 0.52f, mo.Madera, false);
            MaterialesBase.Caja("MarcoSup", bast, 0f,  (h + gm * 0.25f) * 0.5f, -0.004f, w + gm * 1.15f, gm, fb, mo.MaderaOsc, false);
            MaterialesBase.Caja("MarcoInf", bast, 0f, -(h + gm * 0.25f) * 0.5f, -0.004f, w + gm * 1.15f, gm, fb, mo.MaderaOsc, false);
            MaterialesBase.Caja("MarcoIzq", bast, -(w + gm * 0.25f) * 0.5f, 0f, -0.004f, gm, h + gm * 1.15f, fb, mo.MaderaOsc, false);
            MaterialesBase.Caja("MarcoDer", bast,  (w + gm * 0.25f) * 0.5f, 0f, -0.004f, gm, h + gm * 1.15f, fb, mo.MaderaOsc, false);

            Transform papel = SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "PapelTensadoReverso", bast,
                new Vector3(0f, 0f, -(fb * 0.28f + 0.004f)), new Vector3(w - gm * 0.7f, h - gm * 0.7f, 1f), mo.ReversoPapel, false));
            papel.localRotation = Quaternion.identity;
            SinSombra(MaterialesBase.Caja("TravesanoH", bast, 0f, 0f, -(fb * 0.52f + 0.006f), w - gm * 0.4f, 0.03f, 0.018f, mo.MaderaOsc, false));
            CombinarHijosEstaticos(bast, new HashSet<Transform> { papel }, "LoteBastidorGemela");

            var goAf = new GameObject("Lamina_" + lamina);
            goAf.transform.SetParent(cont, false);
            goAf.transform.localPosition = new Vector3(0f, 0f, fb * 0.36f + 0.016f);
            goAf.transform.localScale = new Vector3(w, h, 1f);
            goAf.AddComponent<MeshFilter>().sharedMesh = mallaAfiche;
            var mr = goAf.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialesBase.MaterialLamina(lamina);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        static GameObject CrearCaraLetreroManual(string nombre, Transform padre, Vector3 posLocal, Vector2 tam, Material mat)
        {
            Transform cara = SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, nombre, padre,
                posLocal, new Vector3(tam.x, tam.y, 1f), mat, false));
            cara.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return cara.gameObject;
        }

        static void ActualizarImpresosDeZonas(Transform signoRaiz, Renderer[] impresos)
        {
            foreach (ZonaDeColor zona in signoRaiz.GetComponentsInChildren<ZonaDeColor>(true))
            {
                var so = new SerializedObject(zona);
                SerializedProperty prop = so.FindProperty("impresos");
                if (prop == null) continue;
                prop.arraySize = impresos.Length;
                for (int i = 0; i < impresos.Length; i++)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = impresos[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(zona);
            }
        }

        static Renderer[] RecogerRenderersRehechoSolapados(Transform signoRaiz)
        {
            var lista = new List<Renderer>(16);
            foreach (Transform h in signoRaiz)
            {
                if (!h.name.StartsWith("Rehecho:", StringComparison.Ordinal)) continue;
                foreach (Renderer r in h.GetComponentsInChildren<Renderer>(true))
                    if (r) lista.Add(r);
            }
            return lista.ToArray();
        }

        // =========================================================================
        // 7. BARANDILLA BAJA DE HIERRO FORJADO EN EL HUECO DEL RÍO (APROBADA)
        // =========================================================================

        static void ConstruirBarandillaHuecoRio(Transform raizMercado, MaterialesOficios mo, MallasEsculpidas ml)
        {
            Transform previa = raizMercado.Find(NombreBarandillaHuecoRio);
            if (previa) Object.DestroyImmediate(previa.gameObject);

            Transform bar = MaterialesBase.Contenedor(NombreBarandillaHuecoRio, raizMercado);
            bar.localPosition = new Vector3(12.56f, 0f, 44.41f);

            float largo = 1.96f;
            MaterialesBase.Caja("SardinelRio", bar, 0f, 0.07f, 0f, 0.24f, 0.14f, largo, mo.Piedra, true);

            float[] zsPoste = { -0.88f, 0f, 0.88f };
            for (int i = 0; i < zsPoste.Length; i++)
            {
                SinSombra(MaterialesBase.Caja("PosteRio_" + i, bar, 0f, 0.58f, zsPoste[i], 0.075f, 0.96f, 0.075f, mo.Hierro, false));
                SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "RematePosteRio_" + i, bar,
                    new Vector3(0f, 1.09f, zsPoste[i]), Vector3.one * 0.115f, mo.Hierro, false));
            }

            SinSombra(MaterialesBase.Caja("PasamanosRio", bar, 0f, 1.02f, 0f, 0.07f, 0.055f, largo, mo.Hierro, false));
            SinSombra(MaterialesBase.Caja("BarraAltaRio", bar, 0f, 0.84f, 0f, 0.042f, 0.036f, largo - 0.12f, mo.Hierro, false));
            SinSombra(MaterialesBase.Caja("BarraBajaRio", bar, 0f, 0.24f, 0f, 0.045f, 0.038f, largo - 0.12f, mo.Hierro, false));

            for (int k = 0; k < 8; k++)
            {
                float bz = Mathf.Lerp(-0.74f, 0.74f, k / 7f);
                if (Mathf.Abs(bz) < 0.09f) continue;
                SinSombra(MaterialesBase.Caja("BarroteRio_" + k, bar, 0f, 0.55f, bz, 0.028f, 0.62f, 0.028f, mo.Hierro, false));
            }

            float[] zsAnillo = { -0.66f, -0.24f, 0.24f, 0.66f };
            for (int a = 0; a < zsAnillo.Length; a++)
                CrearObjetoMalla("AnilloRio_" + a, bar, ml.AnilloForjado, mo.Hierro,
                    new Vector3(0f, 0.93f, zsAnillo[a]), Quaternion.identity, Vector3.one);

            CombinarHijosEstaticos(bar, null, "LoteBarandilla");

            var limite = new GameObject("LimiteBarandillaHuecoRio");
            limite.layer = OclusionCamara.CapaIgnorarRayos;
            limite.transform.SetParent(bar, false);
            limite.transform.localPosition = new Vector3(0.06f, 1.85f, 0f);
            var colLim = limite.AddComponent<BoxCollider>();
            colLim.size = new Vector3(0.32f, 4.20f, 2.24f);
        }

        // =========================================================================
        // COMBINACIÓN DE LOTES ESTÁTICOS (REDUCE DRAW CALLS Y DELTA <= 0,5 MS)
        // =========================================================================

        static void CombinarHijosEstaticos(Transform raiz, HashSet<Transform> protegidos, string prefijo)
        {
            bool EstaProtegido(Transform t)
            {
                if (protegidos == null) return false;
                for (Transform cur = t; cur && cur != raiz; cur = cur.parent)
                    if (protegidos.Contains(cur)) return true;
                return false;
            }

            var grupos = new Dictionary<(Material mat, ShadowCastingMode sombra, int zona), List<MeshFilter>>();
            Matrix4x4 invRaiz = raiz.worldToLocalMatrix;
            foreach (MeshFilter mf in raiz.GetComponentsInChildren<MeshFilter>(false))
            {
                if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
                GameObject go = mf.gameObject;
                if (EstaProtegido(mf.transform)) continue;
                if (mf.transform.childCount > 0) continue;
                if (go.GetComponent<Collider>() != null) continue;
                if (go.GetComponent<MonoBehaviour>() != null) continue;

                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (!mr || !mr.enabled || mr.sharedMaterials.Length != 1 || !mr.sharedMaterial) continue;

                Vector3 posEnRaiz = invRaiz.MultiplyPoint3x4(mr.bounds.center);
                int zona = (posEnRaiz.y >= 2.05f ? 4 : 0)
                    + (posEnRaiz.z > 1.30f ? 2 : 0)
                    + (posEnRaiz.x >= 0f ? 1 : 0);

                var clave = (mr.sharedMaterial, mr.shadowCastingMode, zona);
                if (!grupos.TryGetValue(clave, out List<MeshFilter> lista))
                {
                    lista = new List<MeshFilter>(24);
                    grupos[clave] = lista;
                }
                lista.Add(mf);
            }

            if (grupos.Count == 0) return;

            var claves = new List<(Material mat, ShadowCastingMode sombra, int zona)>(grupos.Keys);
            claves.Sort((a, b) =>
            {
                int cmp = string.CompareOrdinal(a.mat.name, b.mat.name);
                if (cmp != 0) return cmp;
                cmp = a.sombra.CompareTo(b.sombra);
                return cmp != 0 ? cmp : a.zona.CompareTo(b.zona);
            });

            foreach (var clave in claves)
            {
                List<MeshFilter> lista = grupos[clave];
                if (lista.Count < 2) continue;

                var combines = new CombineInstance[lista.Count];
                int totalVerts = 0;
                for (int i = 0; i < lista.Count; i++)
                {
                    MeshFilter mf = lista[i];
                    totalVerts += mf.sharedMesh.vertexCount;
                    combines[i] = new CombineInstance
                    {
                        mesh = mf.sharedMesh,
                        transform = invRaiz * mf.transform.localToWorldMatrix,
                    };
                }

                string dirLotesOficio = OptimizadorEscenas46.CarpetaLotes + "Mercado/";
                Directory.CreateDirectory(dirLotesOficio);
                string nombreMalla = $"Oficio_Lote_{indiceLoteGlobal:D2}";
                indiceLoteGlobal++;
                string rutaMalla = dirLotesOficio + nombreMalla + ".asset";
                Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(rutaMalla);
                if (!malla)
                {
                    malla = new Mesh { name = nombreMalla };
                    AssetDatabase.CreateAsset(malla, rutaMalla);
                }
                else
                {
                    malla.Clear();
                }

                malla.indexFormat = totalVerts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                malla.CombineMeshes(combines, mergeSubMeshes: true, useMatrices: true, hasLightmapData: false);
                malla.tangents = null; // Ningún shader del juego las usa.
                malla.RecalculateBounds();
                EditorUtility.SetDirty(malla);

                var goLote = new GameObject($"{prefijo}_{clave.mat.name}");
                goLote.transform.SetParent(raiz, false);
                goLote.AddComponent<MeshFilter>().sharedMesh = malla;
                var mrLote = goLote.AddComponent<MeshRenderer>();
                mrLote.sharedMaterial = clave.mat;
                mrLote.shadowCastingMode = clave.sombra;
                mrLote.receiveShadows = true;

                for (int i = 0; i < lista.Count; i++)
                {
                    if (lista[i]) Object.DestroyImmediate(lista[i].gameObject);
                }
            }
        }

        static Renderer[] RecogerRenderersDe(Transform raiz)
        {
            var lista = new List<Renderer>(16);
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(false))
                if (r) lista.Add(r);
            return lista.ToArray();
        }

        // =========================================================================
        // AUXILIARES DE GEOMETRÍA PICTÓRICA Y MATERIALES
        // =========================================================================

        static Transform CrearObjetoMalla(
            string nombre, Transform padre, Mesh malla, Material mat,
            Vector3 posLocal, Quaternion rotLocal, Vector3 escLocal)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.transform.localRotation = rotLocal;
            go.transform.localScale = escLocal;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go.transform;
        }

        static void MontarComponenteOficio(
            Transform puesto,
            string idSigno,
            TipoOficioVisual tipo,
            Transform puntoPista,
            Transform raizOficio,
            ResultadoTablero tab,
            Transform[] colgantes,
            Transform[] flujo,
            Vector3[] origFlujo,
            Vector3[] despFlujo,
            Vector3[] escFlujo,
            Transform[] secundarios,
            Renderer[] rendsPista,
            Renderer[] rendsFormaPrincipal,
            Transform huecoVendedor,
            Color colorPista,
            AudioSource fuente,
            AudioClip[] clips,
            AudioClip clipDespegar,
            float intMin,
            float intMax,
            float volAmb,
            int semilla)
        {
            var comp = puesto.GetComponent<OficioDePuesto>();
            if (!comp) comp = puesto.gameObject.AddComponent<OficioDePuesto>();
            comp.PrepararEnEditor(idSigno, puntoPista);
            comp.ConfigurarVisualesEnEditor(
                tipo, raizOficio, tab.reverso,
                tab.filtroAfiche, tab.rendererAfiche, tab.tamano,
                tab.manualPrincipal, tab.manualAlterno, tab.solapadosRehecho,
                colgantes, flujo, origFlujo, despFlujo, escFlujo,
                secundarios, rendsPista, rendsFormaPrincipal, huecoVendedor, colorPista,
                fuente, clips, clipDespegar,
                intMin, intMax, volAmb, semilla);
            EditorUtility.SetDirty(comp);
        }

        static Transform CrearPuntoPista(Transform padre, Vector3 posLocal)
        {
            Transform p = new GameObject("PuntoPista").transform;
            p.SetParent(padre, false);
            p.localPosition = posLocal;
            return p;
        }

        static AudioSource CrearFuenteSonidoOficio(Transform puntoPista, string nombre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(puntoPista, false);
            go.transform.localPosition = Vector3.zero;
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.dopplerLevel = 0f;
            src.spatialBlend = 1f;
            src.minDistance = 1.6f;
            src.maxDistance = 11.5f;
            return src;
        }

        static void CrearCuerdaCatenaria(Transform padre, string prefijo, float ancho, float flecha, float grosor, Material mat)
        {
            const int segs = 10;
            for (int i = 0; i < segs; i++)
            {
                float t0 = (float)i / segs;
                float t1 = (float)(i + 1) / segs;
                float x0 = Mathf.Lerp(-ancho * 0.5f, ancho * 0.5f, t0);
                float x1 = Mathf.Lerp(-ancho * 0.5f, ancho * 0.5f, t1);
                float y0 = -flecha * (1f - Mathf.Pow(2f * t0 - 1f, 2f));
                float y1 = -flecha * (1f - Mathf.Pow(2f * t1 - 1f, 2f));
                Vector3 a = new(x0, y0, 0f);
                Vector3 b = new(x1, y1, 0f);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = b - a;
                Transform tr = SinSombra(MaterialesBase.Caja(prefijo + "_" + i, padre, mid.x, mid.y, 0f,
                    dir.magnitude + 0.01f, grosor, grosor, mat, false));
                tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            }
        }

        static Transform CrearBaldeClaroConAgua(
            Transform padre, string nombre, Vector3 pos, float radio, float alto, bool conPez,
            MaterialesOficios mo, Mesh mallaPezVivo, List<Renderer> formaPrincipal, out Transform pezSalto)
        {
            Transform b = MaterialesBase.Contenedor(nombre, padre);
            b.localPosition = pos;
            Transform cuerpo = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "CuerpoBalde", b,
                new Vector3(0f, alto * 0.5f, 0f), new Vector3(radio * 2f, alto * 0.5f, radio * 2f), mo.BaldeClaro, true));
            if (cuerpo.TryGetComponent(out Renderer rCuerpo)) formaPrincipal.Add(rCuerpo);

            // Zunchos negros finos que marcan el volumen del balde claro.
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "ZunchoInf", b,
                new Vector3(0f, alto * 0.26f, 0f), new Vector3(radio * 2.08f, 0.022f, radio * 2.08f), mo.HierroNegro, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "ZunchoSup", b,
                new Vector3(0f, alto * 0.84f, 0f), new Vector3(radio * 2.10f, 0.022f, radio * 2.10f), mo.HierroNegro, false));

            // Superficie brillante de agua casi a ras del borde.
            Transform agua = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "AguaBalde", b,
                new Vector3(0f, alto - 0.02f, 0f), new Vector3(radio * 1.88f, 0.022f, radio * 1.88f), mo.CharcoBrillo, false));
            if (agua.TryGetComponent(out Renderer rAgua)) formaPrincipal.Add(rAgua);

            Transform asa = SinSombra(MaterialesBase.Caja("AsaBalde", b, radio + 0.04f, alto * 0.78f, 0f, 0.028f, alto * 0.42f, 0.028f, mo.HierroNegro, false));
            asa.localRotation = Quaternion.Euler(0f, 0f, -26f);

            pezSalto = null;
            if (conPez)
            {
                pezSalto = CrearObjetoMalla("PezAsomaBalde", b, mallaPezVivo, mo.PezClaro,
                    new Vector3(0f, alto + 0.14f, 0.04f), Quaternion.Euler(0f, 16f, -26f), new Vector3(0.95f, 0.95f, 0.95f));
                if (pezSalto.TryGetComponent(out Renderer rPez)) formaPrincipal.Add(rPez);
            }
            return b;
        }

        static void CrearAroSalabre(Transform padre, float radio, MaterialesOficios mo, Mesh bolsaMalla)
        {
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n;
                float a1 = (i + 1) * Mathf.PI * 2f / n;
                Vector3 p0 = new(Mathf.Cos(a0) * radio, 0f, Mathf.Sin(a0) * radio);
                Vector3 p1 = new(Mathf.Cos(a1) * radio, 0f, Mathf.Sin(a1) * radio);
                Vector3 mid = (p0 + p1) * 0.5f;
                Vector3 d = p1 - p0;
                Transform seg = SinSombra(MaterialesBase.Caja("AroSeg_" + i, padre, mid.x, 0f, mid.z,
                    0.028f, 0.028f, d.magnitude + 0.008f, mo.HierroNegro, false));
                seg.localRotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            }
            CrearObjetoMalla("BolsaRedSalabre", padre, bolsaMalla, mo.RedOscura,
                Vector3.zero, Quaternion.identity, Vector3.one);
        }

        static void EliminarHumoOpacoDelPrefabFogon(Transform puesto)
        {
            if (!puesto) return;
            foreach (MeshRenderer mr in puesto.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] mats = mr.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;
                bool tieneHumo = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] && mats[i].name.IndexOf("Modelo_Humo", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        tieneHumo = true;
                        break;
                    }
                }
                if (!tieneHumo) continue;

                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh) continue;
                Mesh orig = mf.sharedMesh;

                var nuevasMats = new List<Material>(mats.Length);
                var nuevasTris = new List<int[]>(orig.subMeshCount);
                for (int s = 0; s < orig.subMeshCount; s++)
                {
                    Material matSub = s < mats.Length ? mats[s] : null;
                    if (matSub && matSub.name.IndexOf("Modelo_Humo", StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;
                    nuevasMats.Add(matSub);
                    nuevasTris.Add(orig.GetTriangles(s));
                }

                var limpia = new Mesh
                {
                    name = "Oficio_PuestoFogonSinHumo",
                    vertices = orig.vertices,
                    normals = orig.normals,
                    uv = orig.uv,
                };
                if (orig.uv2 != null && orig.uv2.Length == orig.vertexCount) limpia.uv2 = orig.uv2;
                if (orig.colors != null && orig.colors.Length == orig.vertexCount) limpia.colors = orig.colors;
                if (orig.tangents != null && orig.tangents.Length == orig.vertexCount) limpia.tangents = orig.tangents;
                limpia.subMeshCount = nuevasTris.Count;
                for (int s = 0; s < nuevasTris.Count; s++)
                    limpia.SetTriangles(nuevasTris[s], s);
                limpia.RecalculateBounds();

                const string ruta = CarpetaMallas + "Oficio_PuestoFogonSinHumo.asset";
                Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
                Mesh finalMesh;
                if (!existente)
                {
                    AssetDatabase.CreateAsset(limpia, ruta);
                    finalMesh = limpia;
                }
                else
                {
                    EditorUtility.CopySerialized(limpia, existente);
                    EditorUtility.SetDirty(existente);
                    Object.DestroyImmediate(limpia);
                    finalMesh = existente;
                }

                mf.sharedMesh = finalMesh;
                mr.sharedMaterials = nuevasMats.ToArray();
            }
        }

        static Mesh AsegurarMallaAficheCuadricula()
        {
            const string ruta = CarpetaMallas + "Afiche_Cuadricula.asset";
            Mesh existentePrevio = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existentePrevio && existentePrevio.vertexCount > 0) return existentePrevio;
            const int cols = 16;
            const int filas = 6;
            var verts = new Vector3[(cols + 1) * (filas + 1)];
            var norms = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[cols * filas * 6];

            int vi = 0;
            for (int y = 0; y <= filas; y++)
            {
                float v = (float)y / filas;
                float py = Mathf.Lerp(-0.5f, 0.5f, v);
                for (int x = 0; x <= cols; x++)
                {
                    float u = (float)x / cols;
                    float px = Mathf.Lerp(0.5f, -0.5f, u);
                    verts[vi] = new Vector3(px, py, 0f);
                    norms[vi] = Vector3.forward;
                    uvs[vi] = new Vector2(u, v);
                    vi++;
                }
            }

            int ti = 0;
            int stride = cols + 1;
            for (int y = 0; y < filas; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    int i00 = y * stride + x;
                    int i10 = i00 + 1;
                    int i01 = i00 + stride;
                    int i11 = i01 + 1;
                    tris[ti++] = i00; tris[ti++] = i01; tris[ti++] = i11;
                    tris[ti++] = i00; tris[ti++] = i11; tris[ti++] = i10;
                }
            }

            var nueva = new Mesh { name = "Afiche_Cuadricula", vertices = verts, normals = norms, uv = uvs, triangles = tris };
            nueva.RecalculateBounds();

            Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (!existente)
            {
                AssetDatabase.CreateAsset(nueva, ruta);
                return nueva;
            }
            EditorUtility.CopySerialized(nueva, existente);
            EditorUtility.SetDirty(existente);
            Object.DestroyImmediate(nueva);
            return existente;
        }

        static MaterialesOficios PrepararMateriales(MaterialesBase m)
        {
            return new MaterialesOficios
            {
                Madera = FabricaDeModelos.MaterialModelo("Modelo_Madera") ?? m.Mostrador,
                MaderaOsc = FabricaDeModelos.MaterialModelo("Modelo_Madera_Oscura") ?? m.Oscuro,
                MaderaMuyOscura = MaterialGrisalla("Mat_Oficio_MaderaMuyOscura", 0.16f, 3, colorPropio: new Color(0.18f, 0.15f, 0.13f, 0.85f)),
                Hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta,
                HierroNegro = MaterialGrisalla("Mat_Oficio_HierroNegro", 0.06f, 3, colorPropio: new Color(0.10f, 0.10f, 0.11f, 0.92f)),
                // Fondo de contraste: casi negro en grisalla y teñido con la paleta del puesto al volver el color.
                FondoOscuro = MaterialGrisalla("Mat_Oficio_FondoOscuro", 0.15f, 3),
                Piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Medio,
                PiedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro,
                PiedraFogonClara = MaterialGrisalla("Mat_Oficio_PiedraFogonClara", 0.90f, 3, colorPropio: new Color(0.92f, 0.87f, 0.78f, 0.80f)),
                Cuerda = FabricaDeModelos.MaterialModelo("Modelo_Cuerda") ?? m.Tinta,
                Tela = FabricaDeModelos.MaterialModelo("Modelo_Tela") ?? m.Toldo,
                SalBlanca = MaterialGrisalla("Mat_Oficio_SalBlanca", 0.98f, 3, colorPropio: new Color(0.96f, 0.95f, 0.92f, 0.88f)),
                PezClaro = MaterialGrisallaConBrillo("Mat_Oficio_PezClaro", 0.98f, 0.96f, 2, colorPropio: new Color(0.90f, 0.50f, 0.06f, 0.90f)),
                BaldeClaro = MaterialGrisallaConBrillo("Mat_Oficio_BaldeClaro", 0.97f, 0.96f, 3, colorPropio: new Color(0.86f, 0.64f, 0.14f, 0.90f)),
                RedOscura = MaterialGrisalla("Mat_Oficio_RedOscura", 0.22f, 1),
                CharcoBrillo = MaterialGrisalla("Mat_Oficio_CharcoBrillo", 0.97f, 0, deriva: 0.14f, colorPropio: new Color(0.68f, 0.90f, 0.94f, 0.76f)),
                CharcoBorde = m.Tinta,
                AceiteOscuro = MaterialGrisalla("Mat_Oficio_AceiteOscuro", 0.15f, 1, deriva: 0.18f, colorPropio: new Color(0.45f, 0.28f, 0.08f, 0.85f)),
                BrasaFuego = MaterialGrisalla("Mat_Oficio_BrasaFuego", 0.98f, 0, deriva: 0.16f, colorPropio: new Color(0.98f, 0.54f, 0.14f, 0.94f)),
                HieloBrillante = MaterialGrisallaConBrillo("Mat_Oficio_HieloBrillante", 0.98f, 0.98f, 3, colorPropio: new Color(0.42f, 0.75f, 0.97f, 0.90f)),
                LonaHielo = MaterialGrisalla("Mat_Oficio_LonaHielo", 0.18f, 2, colorPropio: new Color(0.18f, 0.26f, 0.42f, 0.88f)),
                ReversoPapel = ConstruirRecovecosMercado.MaterialGrisallaPintado(
                    "Mat_Oficio_ReversoPapel", "M1_Oficio_reverso_tablero",
                    valorFondo: 0.89f, valorTrazo: 0.12f, valorAcento: 0.60f,
                    pigFondo: 3, pigTrazo: 3, pigAcento: 1, soloConColor: false),
            };
        }

        static Material MaterialLetreroManual(string clave) =>
            ConstruirRecovecosMercado.MaterialGrisallaPintado(
                "Mat_Oficio_Letrero_" + clave,
                "M1_Oficio_letrero_" + clave,
                valorFondo: 0.93f,
                valorTrazo: 0.08f,
                valorAcento: 0.44f,
                pigFondo: 3,
                pigTrazo: 0,
                pigAcento: 2,
                soloConColor: false);

        static Material MaterialGrisallaConBrillo(
            string nombre, float valor, float valorBrillo, int pigmento, Color? colorPropio = null)
        {
            Material mat = MaterialGrisalla(nombre, valor, pigmento, 0f, colorPropio);
            const string rutaTex = "Assets/PortSemblant/Texturas/Mercado/M1_Oficio_brillo_tiza.png";
            if (AssetImporter.GetAtPath(rutaTex) is TextureImporter imp && imp.sRGBTexture)
            {
                imp.sRGBTexture = false;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.SaveAndReimport();
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTex);
            if (tex)
            {
                mat.SetTexture("_MainTex", tex);
                mat.SetFloat("_ValorTrazo", valorBrillo);
                mat.SetFloat("_ValorAcento", valor);
                mat.SetFloat("_PigmentoTrazo", pigmento);
                mat.SetFloat("_PigmentoAcento", pigmento);
                mat.EnableKeyword("_TRAZOTEXTO_ON");
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        static Material MaterialGrisalla(string nombre, float valor, int pigmento, float deriva = 0f, Color? colorPropio = null)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader sh = Shader.Find("PortSemblant/Grisalla");
            if (!sh) throw new InvalidOperationException("Falta el shader PortSemblant/Grisalla");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = sh;
            mat.SetFloat("_Valor", valor);
            mat.SetFloat("_Deriva", deriva);
            mat.SetFloat("_Pigmento", pigmento);
            mat.SetColor("_ColorPropio", colorPropio ?? new Color(1f, 1f, 1f, 0f));
            mat.SetFloat("_SoloConColor", 0f);
            mat.DisableKeyword("_SOLOCONCOLOR_ON");
            mat.DisableKeyword("_TRAZOTEXTO_ON");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void ImportarTexturasOficios()
        {
            string[] carpetas =
            {
                CarpetaTexturas,
                "Assets/PortSemblant/Resources/Laminas/es/",
                "Assets/PortSemblant/Resources/Laminas/en/",
            };
            foreach (string dir in carpetas)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (string ruta in Directory.GetFiles(dir, "M1_Oficio_*.png"))
                {
                    // Las texturas de humo/vapor transparente las importa ConstruirMercadoVida con alpha.
                    if (ruta.EndsWith("humo_voluta.png", StringComparison.Ordinal) ||
                        ruta.EndsWith("vapor_velo.png", StringComparison.Ordinal))
                        continue;
                    MaterialesBase.ImportarLamina(ruta.Replace('\\', '/'));
                }
            }
        }

        static AudioClip CargarSfx(string nombre) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>(CarpetaSonido + nombre + ".wav");

        static AudioClip[] CargarSerieOficio(string prefijo, int cantidad)
        {
            var lista = new List<AudioClip>(cantidad);
            for (int i = 1; i <= cantidad; i++)
            {
                AudioClip c = CargarSfx($"{prefijo}{i:00}");
                if (c) lista.Add(c);
            }
            return lista.ToArray();
        }

        static Transform SinSombra(Transform t)
        {
            if (t && t.TryGetComponent(out Renderer r))
                r.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }
    }
}
