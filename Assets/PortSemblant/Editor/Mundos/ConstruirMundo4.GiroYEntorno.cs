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
        const string CarpetaMallasMundo4 = CarpetaModelos + "Mallas/";
        const string ShaderVidrioOficina = "PortSemblant/Mundo4/VidrioOficina";

        // Paletas de respaldo de los cinco mundos para la vista panorámica del Balcón sobre la ciudad tendida.
        static readonly Color[] PaletaMiniMundo1 =
        {
            new(0.87f, 0.25f, 0.17f), new(0.95f, 0.68f, 0.20f), new(0.05f, 0.50f, 0.54f), new(0.90f, 0.72f, 0.50f),
        };
        static readonly Color[] PaletaMiniMundo2 =
        {
            new(0.76f, 0.28f, 0.16f), new(0.22f, 0.50f, 0.58f), new(0.92f, 0.66f, 0.20f), new(0.88f, 0.80f, 0.68f),
        };
        static readonly Color[] PaletaMiniMundo3 =
        {
            new(0.84f, 0.16f, 0.34f), new(0.18f, 0.58f, 0.72f), new(0.96f, 0.72f, 0.18f), new(0.92f, 0.86f, 0.76f),
        };
        static readonly Color[] PaletaMiniMundo5 =
        {
            new(0.90f, 0.54f, 0.14f), new(0.18f, 0.34f, 0.72f), new(0.84f, 0.20f, 0.24f), new(0.90f, 0.82f, 0.66f),
        };

        // ---- CARTEL DE LA FIGURA DE CÍRCULO CERRADO (POSE: ESTATUA) Y GESTO/DIBUJO «LA QUE MANDA» ----

        static void ConstruirCartelEstatuaYLaQueManda(Transform raiz, MaterialesBase m)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Medio;
            Material piedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;

            // Colocado en el flanco este de la Terraza de la Grúa, mirando hacia -X (quien sube por la escalinata).
            Transform grupo = MaterialesBase.Contenedor("Cartel: Figura estatua", raiz);
            grupo.SetPositionAndRotation(new Vector3(11.6f, YTerrazaGrua, 75.5f), Quaternion.Euler(0f, -90f, 0f));

            MaterialesBase.Caja("PedestalCartelBase", grupo, 0f, 0.35f, 0f, 2.80f, 0.70f, 1.15f, piedra);
            MaterialesBase.Caja("MuroSoporteCartel", grupo, 0f, 2.40f, -0.18f, 2.55f, 3.60f, 0.32f, piedraClara);
            MaterialesBase.Caja("MarcoCartelIzq", grupo, -1.32f, 2.40f, -0.14f, 0.16f, 3.76f, 0.42f, hierro, false);
            MaterialesBase.Caja("MarcoCartelDer", grupo, 1.32f, 2.40f, -0.14f, 0.16f, 3.76f, 0.42f, hierro, false);
            MaterialesBase.Caja("CornisaCartel", grupo, 0f, 4.28f, -0.02f, 2.95f, 0.20f, 0.78f, hierro, false);

            Transform cartel = MaterialesBase.Contenedor("CartelImpresoEstatua", grupo);
            cartel.localPosition = new Vector3(0f, 2.42f, 0.04f);
            PlacaImpresaLegible(cartel, "M4_Imp_CartelEstatua", 2.04f, 2.92f, hierro);

            Transform dibujo = MaterialesBase.Contenedor("Dibujo: La que manda", raiz);
            dibujo.SetPositionAndRotation(new Vector3(13.52f, YTerrazaGrua + 1.50f, 70.6f), Quaternion.Euler(0f, -90f, 0f));
            QuadroPintado(dibujo, "TrazoCallejeroLaQueManda", new Vector3(0f, 0f, 0.03f), Quaternion.Euler(0f, 180f, 0f),
                2.25f, 1.70f, "M4_Pint_LaQueManda");

            CrearHabitanteConEscala(
                raiz, "Habitante: Gesto la que manda A", "ambiente-manda-a",
                new Vector3(10.8f, YTerrazaGrua, 72.1f), 42f,
                new Vector3(10.6f, YTerrazaGrua, 71.8f), 28f,
                new Vector3(0.95f, 0.95f, 0.95f), m);
            CrearHabitanteConEscala(
                raiz, "Habitante: Gesto la que manda B", "ambiente-manda-b",
                new Vector3(11.6f, YTerrazaGrua, 68.9f), 118f,
                new Vector3(11.4f, YTerrazaGrua, 69.2f), 96f,
                new Vector3(1.04f, 1.06f, 1.04f), m);
        }

        // ---- BIBLIOTECA DE HIERRO, QUIOSCO DE MÚSICA Y AMBIENTACIÓN DE LA PLAZA ----

        static void ConstruirBibliotecaYPlaza(Transform raiz, MaterialesBase m)
        {
            Transform plaza = MaterialesBase.Contenedor("Biblioteca de Hierro y Plaza", raiz);

            InstanciarPrefabMundo4("Biblioteca_Hierro", plaza, new Vector3(-17.8f, YPlazaAlta, 110.5f), 90f, "Biblioteca de Hierro");
            InstanciarPrefabMundo4("Quiosco_Musica", plaza, new Vector3(13.8f, YPlazaAlta, 115.2f), -22f, "Quiosco de Música");

            InstanciarPrefabMundo4("Atril_Biblioteca", plaza, new Vector3(-10.4f, YPlazaAlta, 106.5f), 78f, "AtrilPorticoSur");
            InstanciarPrefabMundo4("Atril_Biblioteca", plaza, new Vector3(-10.4f, YPlazaAlta, 114.5f), 102f, "AtrilPorticoNorte");
            InstanciarPrefabMundo4("Banco_Terraza", plaza, new Vector3(9.5f, YPlazaAlta, 102.2f), 0f, "BancoPlazaSur");

            CrearHabitanteConEscala(
                plaza, "Lector del pórtico", "ambiente-lector-bib",
                new Vector3(-9.4f, YPlazaAlta, 107.6f), -68f,
                new Vector3(-9.4f, YPlazaAlta, 107.6f), -52f,
                new Vector3(0.96f, 0.98f, 0.96f), m);
            CrearHabitanteConEscala(
                plaza, "Vecino del quiosco", "ambiente-vecino-quiosco",
                new Vector3(11.4f, YPlazaAlta, 111.2f), 34f,
                new Vector3(11.4f, YPlazaAlta, 111.2f), 18f,
                new Vector3(1.03f, 1.04f, 1.03f), m);

            FabricaDeModelos.Farol(plaza, new Vector3(-8.8f, YPlazaAlta, 99.0f), 45f);
            FabricaDeModelos.Farol(plaza, new Vector3(16.2f, YPlazaAlta, 99.0f), -45f);
            FabricaDeModelos.Farol(plaza, new Vector3(-8.8f, YPlazaAlta, 121.8f), 135f);
            FabricaDeModelos.Farol(plaza, new Vector3(18.6f, YPlazaAlta, 121.8f), -135f);

            FabricaDeModelos.Cajas(plaza, new Vector3(30.6f, YPlazaAlta, 116.8f), -18f);
            FabricaDeModelos.RolloDeSoga(plaza, new Vector3(29.2f, YPlazaAlta, 114.6f), 25f, m);
        }

        // ---- EL GIRO: OFICINA VACÍA DE LE CATALOGUE ----

        static void ConstruirOficinaVaciaGiro(Transform raiz, MaterialesBase m)
        {
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material matBaseImpreso = ObtenerMaterialTexturaMundo4("M4_Imp_PrimerCuadro");
            Texture2D laminaPrimerCuadroFr = MaterialesBase.TexturaLamina("ville_primer_cuadro");
            Mesh mallaHoja = AsegurarMallaHojaImpresa();

            Transform oficina = MaterialesBase.Contenedor("Oficina vacía de Le Catalogue", raiz);
            oficina.localPosition = new Vector3(4.5f, YCumbre, 148.5f);

            // Pabellón de hierro y vidrio abierto al sur y al este; los cristales del norte son transparentes
            // para que al despegar las copias aparezca detrás la ciudad tendida.
            Transform pabellon = InstanciarPrefabMundo4("Oficina_Pabellon", oficina, new Vector3(-0.5f, 0f, 0f), 0f, "PabellonOficina");
            AplicarVidrioTransparenteAOficina(pabellon);

            // Escritorio principal en primer término con el catálogo abierto legible mirando a quien entra.
            Vector3 posEscritorio = new(0.65f, 0f, -0.85f);
            InstanciarPrefabMundo4("Escritorio_Catalogo", oficina, posEscritorio, 0f, "EscritorioCatalogo");

            // 1. PÁGINAS IMPRESAS DEL CATÁLOGO ABIERTO: en primer término y legibles (oficina vacía a la izq, cuadro a la der).
            //    Elevado ligeramente sobre el atril de madera para que el lomo nunca atraviese las páginas.
            Transform paginas = MaterialesBase.Contenedor("CatalogoAbiertoOficina", oficina);
            paginas.localPosition = posEscritorio + new Vector3(0f, 1.152f, -0.015f);
            Quaternion rotLibro = Quaternion.Euler(74f, 0f, 0f);
            QuadroConMaterial(paginas, "DoblePaginaCatalogo", Vector3.zero, rotLibro,
                1.32f, 0.76f, ObtenerMaterialTexturaMundo4("M4_Imp_CatalogoAbierto"));

            var listaCopias = new List<CopiaImpresaDeOficina>(44);
            var listaDespegables = new List<HojaDespegableOficina>(16);

            // Mini copia del primer cuadro ajustada exactamente dentro del marco interior de la página derecha.
            Vector3 normalLibro = rotLibro * Vector3.back;
            Vector3 derechaLibro = rotLibro * Vector3.right;
            Vector3 arribaLibro = rotLibro * Vector3.up;
            Renderer rCatalogoDer = CrearHojaImpresa(
                paginas, "CopiaEnCatalogoAbierto",
                derechaLibro * 0.326f - arribaLibro * 0.004f + normalLibro * 0.005f, rotLibro,
                new Vector2(0.555f, 0.455f), mallaHoja, matBaseImpreso, conColision: false);
            listaCopias.Add(new CopiaImpresaDeOficina
            {
                etiqueta = "catalogo-pagina-derecha",
                renderer = rCatalogoDer,
                recorte = new Vector4(1f, 1f, 0f, 0f),
                borde = new Vector4(0.014f, 0.014f, 0.014f, 0.014f),
                trama = new Vector4(56f, 36f, 0.85f, 0.38f),
            });

            // 2. PARED DEL FONDO CUBIERTA CON COPIAS IMPRESAS DEL PRIMER CUADRO DEL JUGADOR (14 hojas 1,28..1,62 m + 1 central de 3,16 m).
            //    Solapadas en cuadrícula irregular para tapar de verdad el cristal y la vista al llegar.
            Transform paredCopias = MaterialesBase.Contenedor("PrimerCuadroEnVenta", oficina);
            paredCopias.localPosition = Vector3.zero;

            // 2A. COPIA CENTRAL GRANDE (~3,16 m de ancho): lleva el nombre «LienzoCuadroVenta» para las pruebas existentes.
            const float zCristal = 3.44f;
            Vector3 posHero = new(-0.35f, 2.56f, zCristal - 0.045f);
            Quaternion rotHero = Quaternion.Euler(0f, 0f, -0.7f);
            Renderer rHero = CrearHojaImpresa(
                paredCopias, "LienzoCuadroVenta",
                posHero, rotHero, new Vector2(3.16f, 1.88f), mallaHoja, matBaseImpreso, conColision: true);
            listaCopias.Add(new CopiaImpresaDeOficina
            {
                etiqueta = "entera-grande",
                renderer = rHero,
                recorte = new Vector4(1f, 1f, 0f, 0f),
                borde = new Vector4(0.036f, 0.036f, 0.046f, 0.036f),
                trama = new Vector4(104f, 60f, 1f, 0.46f),
                doblezBase = new Vector4(0.06f, 0.42f, 0.14f, 1f),
            });
            listaDespegables.Add(new HojaDespegableOficina
            {
                etiqueta = "entera-grande",
                transformHoja = rHero.transform,
                renderer = rHero,
                colisionador = rHero.GetComponent<Collider>(),
                grupoTiron = 3,
                esCopiaGrande = true,
                posParedLocal = posHero,
                rotParedLocal = rotHero,
                posCaidaLocal = new Vector3(-0.30f, 0.042f, 2.25f),
                rotCaidaLocal = Quaternion.Euler(90f, 6f, 0f),
                doblezInicial = new Vector4(0.06f, 0.42f, 0.14f, 1f),
            });

            // 2B. CATORCE HOJAS EN CUADRÍCULA IRREGULAR (1,28 a 1,62 m) tapando casi todo el ventanal:
            //     enteras, detalles muy cerrados del centro, la figura sola, dos con precio (480 F), mal registrada y medio despegada.
            var fichasPared = new (
                string nombre, string etiqueta, int grupo,
                Vector3 pos, Vector3 rotEuler, Vector2 tam,
                Vector4 recorte, Vector4 desfase, bool conPrecio, Vector4 doblez,
                Vector3 posCaida, float yawCaida)[]
            {
                // Grupo 1 (mitad derecha + fila inferior derecha: cae en el primer tirón abriendo la vista hacia la ciudad)
                ("CopiaPared_01_PrecioDer", "precio-derecha", 1,
                    new(3.74f, 2.66f, zCristal - 0.025f), new(0f, 0f, 1.8f), new(1.62f, 1.15f),
                    new(1f, 1f, 0f, 0f), Vector4.zero, true, new(0.10f, 0.45f, 0.16f, 1f),
                    new(3.35f, 0.030f, 2.35f), 24f),
                ("CopiaPared_02_EnteraSupDer", "entera-sup-der", 1,
                    new(2.18f, 3.88f, zCristal + 0.010f), new(0f, 0f, -2.4f), new(1.60f, 1.00f),
                    new(1f, 1f, 0f, 0f), Vector4.zero, false, new(0.04f, 0.44f, 0.14f, -1f),
                    new(2.15f, 0.026f, 2.55f), -18f),
                ("CopiaPared_03_DetalleSupExtDer", "detalle-sup-der", 1,
                    new(3.86f, 3.92f, zCristal + 0.020f), new(0f, 0f, 2.8f), new(1.58f, 1.00f),
                    new(0.48f, 0.48f, 0.44f, 0.28f), Vector4.zero, false, new(0.08f, 0.44f, 0.14f, 1f),
                    new(3.85f, 0.036f, 2.00f), 41f),
                ("CopiaPared_04_MedioDespegada", "medio-despegada", 1,
                    new(2.04f, 2.48f, zCristal - 0.015f), new(-8f, 5f, -7.5f), new(1.56f, 0.98f),
                    new(0.56f, 0.56f, 0.22f, 0.22f), Vector4.zero, false, new(1.00f, 0.68f, 0.64f, 1f),
                    new(1.85f, 0.032f, 1.95f), -32f),
                ("CopiaPared_05_DetalleInfDer", "detalle-inf-der", 1,
                    new(3.64f, 1.38f, zCristal + 0.010f), new(0f, 0f, -1.9f), new(1.56f, 0.98f),
                    new(0.44f, 0.44f, 0.28f, 0.28f), Vector4.zero, false, new(0.14f, 0.48f, 0.18f, -1f),
                    new(3.10f, 0.024f, 2.75f), 14f),
                ("CopiaPared_06_EnteraInfCentroDer", "entera-inf-centro", 1,
                    new(1.94f, 1.28f, zCristal + 0.020f), new(0f, 0f, 2.2f), new(1.56f, 0.96f),
                    new(1f, 1f, 0f, 0f), Vector4.zero, false, new(0.06f, 0.46f, 0.14f, 1f),
                    new(1.25f, 0.028f, 2.65f), -26f),
                ("CopiaPared_13_DetalleInfCentro", "detalle-inf-centro", 1,
                    new(0.24f, 1.22f, zCristal + 0.025f), new(0f, 0f, -1.5f), new(1.54f, 0.94f),
                    new(0.46f, 0.46f, 0.27f, 0.27f), Vector4.zero, false, new(0.08f, 0.44f, 0.14f, 1f),
                    new(0.35f, 0.026f, 2.48f), 19f),

                // Grupo 2 (mitad izquierda + borde superior central: cae en el segundo tirón dejando sola la grande)
                ("CopiaPared_07_MalRegistrada", "mal-registrada", 2,
                    new(-2.88f, 3.88f, zCristal - 0.015f), new(0f, 0f, 2.5f), new(1.62f, 1.00f),
                    new(1f, 1f, 0f, 0f), new(0.042f, -0.024f, -0.036f, 0.020f), false, new(0.05f, 0.44f, 0.14f, 1f),
                    new(-2.45f, 0.032f, 2.40f), 28f),
                ("CopiaPared_08_PrecioIzq", "precio-izquierda", 2,
                    new(-4.58f, 2.66f, zCristal - 0.025f), new(0f, 0f, -1.6f), new(1.62f, 1.15f),
                    new(1f, 1f, 0f, 0f), Vector4.zero, true, new(0.08f, 0.46f, 0.15f, -1f),
                    new(-4.10f, 0.028f, 2.15f), -19f),
                ("CopiaPared_09_FiguraSola", "figura-sola", 2,
                    new(-2.86f, 2.46f, zCristal + 0.010f), new(0f, 0f, -2.5f), new(1.52f, 1.06f),
                    new(0.42f, 0.72f, 0.12f, 0.06f), Vector4.zero, false, new(0.10f, 0.48f, 0.16f, 1f),
                    new(-2.60f, 0.024f, 2.05f), 36f),
                ("CopiaPared_10_DetalleCentroSup", "detalle-centro-sup", 2,
                    new(-0.34f, 3.92f, zCristal + 0.020f), new(0f, 0f, 1.4f), new(1.62f, 0.98f),
                    new(0.42f, 0.42f, 0.29f, 0.29f), Vector4.zero, false, new(0.05f, 0.45f, 0.14f, -1f),
                    new(-0.65f, 0.034f, 2.55f), -12f),
                ("CopiaPared_11_EnteraSupExtIzq", "entera-sup-izq", 2,
                    new(-4.62f, 3.92f, zCristal + 0.010f), new(0f, 0f, -2.8f), new(1.58f, 1.00f),
                    new(1f, 1f, 0f, 0f), Vector4.zero, false, new(0.04f, 0.45f, 0.14f, 1f),
                    new(-4.35f, 0.036f, 2.65f), 17f),
                ("CopiaPared_12_DetalleInfIzq", "detalle-inf-izq", 2,
                    new(-1.58f, 1.24f, zCristal + 0.015f), new(0f, 0f, 2.1f), new(1.54f, 0.94f),
                    new(0.50f, 0.50f, 0.24f, 0.22f), Vector4.zero, false, new(0.12f, 0.46f, 0.16f, 1f),
                    new(-1.85f, 0.024f, 2.60f), -34f),
                ("CopiaPared_14_EnteraSupCentroIzq", "entera-sup-centro-izq", 2,
                    new(-1.62f, 3.86f, zCristal + 0.025f), new(0f, 0f, -1.8f), new(1.48f, 0.96f),
                    new(0.62f, 0.62f, 0.14f, 0.24f), Vector4.zero, false, new(0.06f, 0.44f, 0.14f, 1f),
                    new(-1.35f, 0.030f, 2.30f), 12f),
            };

            for (int i = 0; i < fichasPared.Length; i++)
            {
                var f = fichasPared[i];
                Quaternion rot = Quaternion.Euler(f.rotEuler);
                Renderer r = CrearHojaImpresa(
                    paredCopias, f.nombre, f.pos, rot, f.tam, mallaHoja, matBaseImpreso, conColision: true);

                float freqX = Mathf.Round(Mathf.Lerp(62f, 84f, Mathf.InverseLerp(1.1f, 1.6f, f.tam.x)));
                float freqY = Mathf.Round(freqX * (f.tam.y / f.tam.x));
                listaCopias.Add(new CopiaImpresaDeOficina
                {
                    etiqueta = f.etiqueta,
                    renderer = r,
                    recorte = f.recorte,
                    borde = f.conPrecio ? new Vector4(0f, 0f, 0f, 0f) : new Vector4(0.044f, 0.044f, 0.054f, 0.044f),
                    desfaseTintas = f.desfase,
                    trama = new Vector4(freqX, freqY, 1f, 0.42f),
                    conMarcoPrecio = f.conPrecio,
                    doblezBase = f.doblez,
                });

                listaDespegables.Add(new HojaDespegableOficina
                {
                    etiqueta = f.etiqueta,
                    transformHoja = r.transform,
                    renderer = r,
                    colisionador = r.GetComponent<Collider>(),
                    grupoTiron = f.grupo,
                    esCopiaGrande = false,
                    posParedLocal = f.pos,
                    rotParedLocal = rot,
                    posCaidaLocal = f.posCaida,
                    rotCaidaLocal = Quaternion.Euler(90f, f.yawCaida, 0f),
                    doblezInicial = f.doblez,
                });
            }

            // Copia de muestra con precio apoyada sobre el caballete junto al escritorio (para que el caballete no quede vacío).
            Transform caballeteSoporte = MaterialesBase.Contenedor("MuestraEnCaballete", paredCopias);
            caballeteSoporte.localPosition = posEscritorio + new Vector3(2.38f, 1.54f, -0.10f);
            caballeteSoporte.localRotation = Quaternion.Euler(10f, 0f, 0f);
            MaterialesBase.Caja("SoporteCuadroVenta", caballeteSoporte, 0f, 0f, 0.025f, 1.46f, 1.04f, 0.04f, hierro, false);
            Renderer rCaballete = CrearHojaImpresa(
                caballeteSoporte, "CopiaCaballetePrecio",
                new Vector3(0f, 0f, -0.008f), Quaternion.identity,
                new Vector2(1.42f, 1.00f), mallaHoja, matBaseImpreso, conColision: false);
            listaCopias.Add(new CopiaImpresaDeOficina
            {
                etiqueta = "caballete-precio",
                renderer = rCaballete,
                recorte = new Vector4(1f, 1f, 0f, 0f),
                borde = Vector4.zero,
                trama = new Vector4(74f, 52f, 1f, 0.42f),
                conMarcoPrecio = true,
            });

            // 3. MÁQUINA QUE IMPRIME SOLA ESA MISMA IMAGEN + EL MOLDE DEL CARTEL DEL PRÓLOGO.
            Transform prensa = MaterialesBase.Contenedor("PrensaAutomaticaCatalogo", oficina);
            prensa.localPosition = new Vector3(-3.35f, 0f, 0.45f);
            prensa.localRotation = Quaternion.Euler(0f, 22f, 0f);
            InstanciarPrefabMundo4("Prensa_Catalogo", prensa, Vector3.zero, 0f, "PrensaMalla");

            Transform rodSup = MaterialesBase.Pieza(PrimitiveType.Cylinder, "RodilloImpresionSup", prensa,
                new Vector3(0f, 1.24f, 0.02f), new Vector3(0.30f, 0.70f, 0.30f), hierro, false);
            rodSup.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Transform rodInf = MaterialesBase.Pieza(PrimitiveType.Cylinder, "RodilloImpresionInf", prensa,
                new Vector3(0f, 0.92f, 0.02f), new Vector3(0.28f, 0.70f, 0.28f), m.Oscuro, false);
            rodInf.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Transform volante = MaterialesBase.Pieza(PrimitiveType.Cylinder, "VolanteMotorizado", prensa,
                new Vector3(0.92f, 1.08f, 0.04f), new Vector3(0.54f, 0.06f, 0.54f), hierro, false);
            volante.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Tres hojas del primer cuadro recién impresas bajando por la rampa y cayendo en el montón.
            var hojasEnRampa = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                Renderer rHoja = CrearHojaImpresa(
                    prensa, "HojaImpresaPrensa_" + i,
                    Vector3.zero, Quaternion.Euler(68f, 0f, 0f),
                    new Vector2(0.84f, 0.52f), mallaHoja, matBaseImpreso, conColision: false);
                hojasEnRampa[i] = rHoja.transform;
                listaCopias.Add(new CopiaImpresaDeOficina
                {
                    etiqueta = "prensa-rampa-" + i,
                    renderer = rHoja,
                    recorte = i == 1 ? new Vector4(0.62f, 0.62f, 0.19f, 0.19f) : new Vector4(1f, 1f, 0f, 0f),
                    borde = new Vector4(0.05f, 0.05f, 0.06f, 0.05f),
                    trama = new Vector4(62f, 38f, 1f, 0.40f),
                });
            }

            // Montón de hojas recién caídas apilado en la bandeja de recogida de la prensa.
            Transform montonPrensa = MaterialesBase.Contenedor("MontonHojasPrensa", prensa);
            for (int i = 0; i < 6; i++)
            {
                float yPila = 0.575f + i * 0.011f;
                float dx = ((i % 3) - 1) * 0.045f;
                float dz = ((i % 2) == 0 ? -0.03f : 0.04f);
                float yaw = -14f + i * 5.6f;
                Renderer rPila = CrearHojaImpresa(
                    montonPrensa, "HojaMontonPrensa_" + i,
                    new Vector3(dx, yPila, -1.36f + dz), Quaternion.Euler(90f, yaw, 0f),
                    new Vector2(0.86f, 0.54f), mallaHoja, matBaseImpreso, conColision: false);
                listaCopias.Add(new CopiaImpresaDeOficina
                {
                    etiqueta = "prensa-monton-" + i,
                    renderer = rPila,
                    recorte = (i == 3) ? new Vector4(0.55f, 0.55f, 0.22f, 0.22f) : new Vector4(1f, 1f, 0f, 0f),
                    borde = new Vector4(0.05f, 0.05f, 0.06f, 0.05f),
                    trama = new Vector4(60f, 36f, 1f, 0.40f),
                    doblezBase = new Vector4(i == 5 ? 0.22f : 0.06f, 0.46f, 0.14f, i % 2 == 0 ? 1f : -1f),
                });
            }

            // El molde grabado del cartel del prólogo descansando inclinado en la mesa lateral de la prensa.
            Transform molde = MaterialesBase.Contenedor("MoldeCartelPrologo", prensa);
            molde.localPosition = new Vector3(1.62f, 1.16f, -0.21f);
            molde.localRotation = Quaternion.Euler(26f, 0f, 0f);
            QuadroConMaterial(molde, "PlanchaMoldePrologo", new Vector3(0f, 0f, -0.046f), Quaternion.identity,
                0.86f, 0.78f, ObtenerMaterialTexturaMundo4("M4_Imp_MoldePrologo"));

            // 4. CAJÓN CON HOJAS DESBORDANDO (conserva el nombre PilaDePlacasSinColocar para pruebas existentes).
            Transform pila = MaterialesBase.Contenedor("PilaDePlacasSinColocar", oficina);
            pila.localPosition = new Vector3(-2.15f, 0f, -2.25f);
            MaterialesBase.Caja("CajonPlacas", pila, 0f, 0.32f, 0f, 1.40f, 0.64f, 0.96f, m.Mostrador);
            for (int i = 0; i < 5; i++)
            {
                float yC = 0.655f + i * 0.014f;
                Vector3 posC = new(-0.18f + i * 0.09f, yC, -0.06f + (i % 2) * 0.11f);
                Quaternion rotC = Quaternion.Euler(90f, -18f + i * 11f, 0f);
                Renderer rC = CrearHojaImpresa(
                    pila, "HojaEnCajon_" + i, posC, rotC, new Vector2(0.88f, 0.56f), mallaHoja, matBaseImpreso, conColision: false);
                listaCopias.Add(new CopiaImpresaDeOficina
                {
                    etiqueta = "cajon-" + i,
                    renderer = rC,
                    recorte = i == 4 ? new Vector4(1f, 1f, 0f, 0f) : new Vector4(0.65f, 0.65f, 0.17f, 0.17f),
                    borde = new Vector4(0.045f, 0.045f, 0.055f, 0.045f),
                    trama = new Vector4(64f, 40f, 1f, 0.40f),
                    conMarcoPrecio = i == 4,
                    doblezBase = new Vector4(i == 4 ? 0.32f : 0.08f, 0.48f, 0.18f, 1f),
                });
            }

            // 5. HOJAS CAÍDAS EN EL SUELO Y SOBRE LAS SILLAS VACÍAS.
            Transform dispersas = MaterialesBase.Contenedor("HojasSueloYSillaOficina", oficina);
            var hojasSuelo = new (string nombre, Vector3 pos, float yaw, Vector2 tam, Vector4 rec, Vector4 desf, bool precio, Vector4 dob)[]
            {
                ("HojaSuelo_01", new(-1.95f, 0.025f, -0.75f), 28f, new(0.92f, 0.58f), new(1f, 1f, 0f, 0f), Vector4.zero, false, new(0.26f, 0.50f, 0.16f, 1f)),
                ("HojaSuelo_02", new(-1.12f, 0.032f, -1.65f), -34f, new(0.84f, 0.54f), new(0.58f, 0.58f, 0.21f, 0.21f), Vector4.zero, false, new(0.18f, 0.48f, 0.14f, -1f)),
                ("HojaSuelo_03", new(-3.15f, 0.026f, -1.35f), 64f, new(0.96f, 0.64f), new(1f, 1f, 0f, 0f), Vector4.zero, true, new(0.22f, 0.48f, 0.16f, 1f)),
                ("HojaSuelo_04", new(-0.52f, 0.028f, 1.35f), -19f, new(0.88f, 0.55f), new(0.48f, 0.72f, 0.06f, 0.08f), Vector4.zero, false, new(0.30f, 0.50f, 0.18f, 1f)),
                ("HojaSuelo_05", new(1.75f, 0.026f, -2.05f), 42f, new(0.90f, 0.56f), new(1f, 1f, 0f, 0f), new(0.020f, -0.012f, -0.016f, 0.011f), false, new(0.20f, 0.46f, 0.14f, -1f)),
                ("HojaSuelo_06", new(2.45f, 0.025f, 0.95f), -52f, new(0.86f, 0.54f), new(1f, 1f, 0f, 0f), Vector4.zero, false, new(0.24f, 0.48f, 0.16f, 1f)),
                ("HojaSuelo_07", new(-2.85f, 0.028f, 1.85f), 15f, new(0.88f, 0.56f), new(0.64f, 0.64f, 0.18f, 0.18f), Vector4.zero, false, new(0.16f, 0.46f, 0.14f, 1f)),
            };
            for (int i = 0; i < hojasSuelo.Length; i++)
            {
                var hs = hojasSuelo[i];
                Renderer rs = CrearHojaImpresa(
                    dispersas, hs.nombre, hs.pos, Quaternion.Euler(90f, hs.yaw, 0f),
                    hs.tam, mallaHoja, matBaseImpreso, conColision: false);
                listaCopias.Add(new CopiaImpresaDeOficina
                {
                    etiqueta = "suelo-" + i,
                    renderer = rs,
                    recorte = hs.rec,
                    borde = hs.precio ? Vector4.zero : new Vector4(0.045f, 0.045f, 0.055f, 0.045f),
                    desfaseTintas = hs.desf,
                    trama = new Vector4(64f, 40f, 1f, 0.40f),
                    conMarcoPrecio = hs.precio,
                    doblezBase = hs.dob,
                });
            }

            // Hojas sobre la silla vacía girada detrás del escritorio (Principal en EscritorioCatalogo) y la silla auxiliar derecha.
            Vector3 asientoSillaPrincipal = posEscritorio + new Vector3(-0.32f, 0.548f, 1.18f);
            Renderer rSilla1 = CrearHojaImpresa(
                dispersas, "HojaSillaVacia_01",
                asientoSillaPrincipal, Quaternion.Euler(88f, -34f, 4f),
                new Vector2(0.56f, 0.36f), mallaHoja, matBaseImpreso, conColision: false);
            listaCopias.Add(new CopiaImpresaDeOficina
            {
                etiqueta = "silla-vacia-1",
                renderer = rSilla1,
                recorte = new Vector4(1f, 1f, 0f, 0f),
                borde = new Vector4(0.048f, 0.048f, 0.058f, 0.048f),
                trama = new Vector4(56f, 36f, 1f, 0.40f),
                doblezBase = new Vector4(0.36f, 0.52f, 0.18f, 1f),
            });

            Renderer rSilla2 = CrearHojaImpresa(
                dispersas, "HojaSillaVacia_02",
                asientoSillaPrincipal + new Vector3(0.06f, 0.014f, -0.05f), Quaternion.Euler(90f, -62f, 0f),
                new Vector2(0.52f, 0.34f), mallaHoja, matBaseImpreso, conColision: false);
            listaCopias.Add(new CopiaImpresaDeOficina
            {
                etiqueta = "silla-vacia-2",
                renderer = rSilla2,
                recorte = new Vector4(0.56f, 0.56f, 0.22f, 0.22f),
                borde = new Vector4(0.048f, 0.048f, 0.058f, 0.048f),
                trama = new Vector4(54f, 34f, 1f, 0.40f),
                doblezBase = new Vector4(0.24f, 0.48f, 0.14f, -1f),
            });

            Renderer rSillaDer = CrearHojaImpresa(
                dispersas, "HojaSillaVacia_03",
                new Vector3(3.35f, 0.548f, 2.35f), Quaternion.Euler(88f, -48f, -3f),
                new Vector2(0.56f, 0.38f), mallaHoja, matBaseImpreso, conColision: false);
            listaCopias.Add(new CopiaImpresaDeOficina
            {
                etiqueta = "silla-vacia-3",
                renderer = rSillaDer,
                recorte = new Vector4(1f, 1f, 0f, 0f),
                borde = new Vector4(0.048f, 0.048f, 0.058f, 0.048f),
                trama = new Vector4(56f, 36f, 1f, 0.40f),
                doblezBase = new Vector4(0.30f, 0.50f, 0.16f, 1f),
            });

            // Conecta el único componente CuadroDelJugadorEnVenta a TODAS las copias con una sola textura y material.
            var visorCuadro = paredCopias.gameObject.AddComponent<CuadroDelJugadorEnVenta>();
            visorCuadro.PrepararOficina(rHero, laminaPrimerCuadroFr, listaCopias.ToArray());

            var animPrensa = prensa.gameObject.AddComponent<PrensaCatalogoAnimada>();
            animPrensa.PrepararConMonton(
                rodSup, rodInf, volante, hojasEnRampa,
                new Vector3(0f, 1.08f, -0.28f),
                new Vector3(0f, 0.72f, -1.12f),
                new Vector3(0f, 0.65f, -1.36f),
                visorCuadro);

            // Conecta el gesto opcional y no persistente de despegar copias en 3 tirones.
            Transform centroPared = MaterialesBase.Contenedor("CentroParedCopias", paredCopias);
            centroPared.localPosition = new Vector3(-0.35f, 1.4f, 2.95f);
            AudioClip[] clipsPapel =
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PortSemblant/Sonido/Mundo4/vivo_caja_etiqueta_01.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PortSemblant/Sonido/Mundo4/vivo_caja_etiqueta_02.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PortSemblant/Sonido/Mundo4/vivo_caja_etiqueta_03.wav"),
            };
            var gesto = paredCopias.gameObject.AddComponent<GestoDespegarCopias>();
            gesto.Preparar(visorCuadro, centroPared, listaDespegables.ToArray(), clipsPapel);

            // 6. POLVO EN EL SUELO Y UN ÚNICO CAMINO DE PISADAS entrando del sur, rodeando el escritorio y saliendo al balcón.
            Transform rastro = MaterialesBase.Contenedor("CaminoDePisadasOficina", oficina);
            OptimizadorEscenas46.ApagarSombraEn(MaterialesBase.Caja("MantoPolvoSuelo", rastro, 0.0f, 0.008f, 0.10f, 10.2f, 0.012f, 6.6f, matPolvoOficina, false));

            Transform pisadas = MaterialesBase.Contenedor("PisadasPolvo", rastro);
            Vector2[] puntosCamino =
            {
                new(0.2f, -3.2f), new(0.1f, -2.5f), new(-0.4f, -2.1f), new(-0.9f, -1.6f),
                new(-0.9f, -0.8f), new(-0.4f, 0.2f), new(0.3f, 0.6f), new(1.2f, 0.7f),
                new(2.2f, 0.5f), new(3.2f, 0.3f), new(4.2f, 0.1f), new(5.2f, -0.1f),
                new(6.0f, -0.2f), new(6.8f, 0.0f),
            };
            for (int i = 0; i < puntosCamino.Length; i++)
            {
                Vector2 p = puntosCamino[i];
                Vector2 dir = i < puntosCamino.Length - 1 ? (puntosCamino[i + 1] - p) : (p - puntosCamino[i - 1]);
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
                float lado = (i % 2 == 0) ? -0.15f : 0.15f;
                Vector2 posP = p + perp * lado;
                Transform huella = MaterialesBase.Caja("PisadaPolvo_" + i, pisadas,
                    posP.x, 0.017f, posP.y, 0.14f, 0.01f, 0.28f, m.Oscuro, false);
                huella.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
            OptimizadorEscenas46.ApagarSombraEn(pisadas);
            OptimizadorEscenas46.CombinarPorZonas("CiudadAlta", "PisadasOficinaM4", pisadas, pisadas.GetComponentsInChildren<MeshFilter>(false), _ => "P", contenedorLotes: pisadas, limpiarSobrantes: true);
        }

        // (ConstruirBalconYCiudadTendida está en ConstruirMundo4.CiudadTendida.cs.)

        /// <summary>
        /// Instancia el modelo <c>Zepelin_Ciudad</c> con los materiales impresos de Le Catalogue
        /// (silueta negra, barquilla magenta), sin colisión ni sombra. Compartido con el Muelle.
        /// </summary>
        public static Transform CrearZepelinImpreso(
            Transform padre, Vector3 posLocal, float giroY, string nombre, MaterialesBase m, float inclinacionZ = 0f)
        {
            Transform zepelin = InstanciarPrefabMundo4(
                "Zepelin_Ciudad", padre, posLocal, giroY, nombre, conColision: false, proyectarSombra: false);
            if (Mathf.Abs(inclinacionZ) > 0.001f)
                zepelin.localRotation = Quaternion.Euler(0f, giroY, inclinacionZ);
            AplicarMaterialesCatalogoAZepelin(zepelin, m);
            return zepelin;
        }

        static void AplicarMaterialesCatalogoAZepelin(Transform zepelin, MaterialesBase m)
        {
            if (!zepelin) return;
            foreach (Renderer r in zepelin.GetComponentsInChildren<Renderer>(true))
            {
                Material[] originales = r.sharedMaterials;
                var impresos = new Material[originales.Length];
                for (int i = 0; i < originales.Length; i++)
                {
                    string nombre = originales[i] ? originales[i].name : string.Empty;
                    impresos[i] = nombre.IndexOf("Madera", StringComparison.OrdinalIgnoreCase) >= 0
                        ? m.Impreso : m.ImpresoNegro;
                }
                r.sharedMaterials = impresos;
            }
        }

        static DistritoCiudadTendida CrearDistritoVista(
            Transform padre, string idMundo, string[] signosClave,
            Vector3 posLocal, float alcance, TecnicaDeColor tecnica, Color[] paletaDefecto)
        {
            ZonaDeColor z = MaterialesBase.Zona(padre, "Vista " + idMundo, posLocal, alcance, null, Array.Empty<Renderer>(), paletaDefecto);
            z.Tecnica = tecnica;
            z.ConfigurarTiempos(0.01f, 0f);
            return new DistritoCiudadTendida
            {
                idMundo = idMundo,
                signosClave = signosClave,
                zona = z,
                tecnica = tecnica,
                paletaPorDefecto = paletaDefecto,
            };
        }

        // Perfil anatómico clásico (7,6 cabezas) aprobado en Parte 1: no se modifica la silueta del cuerpo.
        // pie -> tobillo fino -> pantorrilla -> rodilla suave -> muslo -> CADERA plena y redondeada (sin punta) ->
        // CINTURA cóncava clara -> costillas -> HOMBRO redondo -> CUELLO estrecho -> CABEZA compacta y esférica.
        static readonly (float x, float h, float z, float rFrente, float rDorso)[] EspinaCuerpo =
        {
            (-114f,  0.0f,  0f,  5.5f,  5.5f), // punta del pie en el mar
            (-109f,  9.4f,  1f,  7.5f,  7.5f), // empeine / pie reposado
            (-102f,  5.0f,  2f,  7.0f,  6.5f), // tobillo fino y claro
            ( -93f,  9.5f,  4f,  9.5f,  9.0f), // pierna baja
            ( -82f, 15.0f,  6f, 12.0f, 11.0f), // pantorrilla
            ( -68f, 21.8f,  8f, 14.5f, 13.0f), // rodilla suavemente flexionada
            ( -55f, 20.6f, 10f, 15.0f, 13.5f), // descenso sobre el muslo
            ( -41f, 26.8f, 12f, 18.0f, 15.5f), // muslo alto
            ( -31f, 34.4f, 13f, 21.0f, 17.5f), // arco posterior de la cadera
            ( -22f, 36.2f, 14f, 22.0f, 18.0f), // CADERA alta, ancha y redondeada (Almacenes)
            ( -13f, 33.4f, 15f, 20.5f, 17.0f), // arco delantero de la cadera
            (  -4f, 25.0f, 16f, 16.5f, 15.0f), // descenso hacia la cintura
            (   9f, 17.6f, 17f, 14.0f, 13.5f), // CINTURA cóncava inconfundible (Pasaje)
            (  22f, 24.4f, 16f, 17.0f, 15.0f), // costillas / espalda subiendo
            (  34f, 29.8f, 15f, 19.8f, 16.8f), // arco de espalda alta
            (  42f, 31.6f, 14f, 20.5f, 17.0f), // HOMBRO redondeado (Ciudad Alta)
            (  49f, 28.4f, 14f, 17.5f, 15.5f), // redondez exterior del deltoides
            (  55f, 20.0f, 15f, 13.5f, 12.5f), // caída suave al cuello
            (  61f, 10.6f, 15f,  9.5f,  9.5f), // CUELLO estrecho, bajo y limpio
            (  69f, 18.2f, 14f, 12.2f, 11.8f), // mandíbula / base de la cabeza
            (  76f, 23.0f, 13f, 13.6f, 12.8f), // mejilla / sien
            (  82f, 24.5f, 13f, 14.0f, 13.0f), // CABEZA compacta y esférica (Barrio Viejo)
            (  88f, 22.0f, 12f, 12.2f, 11.6f), // coronilla redondeada
            (  93f, 12.5f, 11f,  8.2f,  8.0f), // caída limpia del cráneo
            (  96f,  0.0f, 10f,  5.0f,  5.0f), // orilla este
        };

        static void EvaluarEspinaCuerpo(float x, out float h, out float z, out float rFrente, out float rDorso)
        {
            int n = EspinaCuerpo.Length;
            if (x <= EspinaCuerpo[0].x)
            {
                h = 0f; z = EspinaCuerpo[0].z; rFrente = EspinaCuerpo[0].rFrente; rDorso = EspinaCuerpo[0].rDorso;
                return;
            }
            if (x >= EspinaCuerpo[n - 1].x)
            {
                h = 0f; z = EspinaCuerpo[n - 1].z; rFrente = EspinaCuerpo[n - 1].rFrente; rDorso = EspinaCuerpo[n - 1].rDorso;
                return;
            }

            int i = 0;
            while (i < n - 2 && EspinaCuerpo[i + 1].x < x) i++;

            var p0 = EspinaCuerpo[Mathf.Max(0, i - 1)];
            var p1 = EspinaCuerpo[i];
            var p2 = EspinaCuerpo[i + 1];
            var p3 = EspinaCuerpo[Mathf.Min(n - 1, i + 2)];

            float t = Mathf.Clamp01((x - p1.x) / Mathf.Max(1e-4f, p2.x - p1.x));
            static float Catmull(float a, float b, float c, float d, float u)
            {
                float u2 = u * u, u3 = u2 * u;
                return 0.5f * ((2f * b) + (-a + c) * u + (2f * a - 5f * b + 4f * c - d) * u2 + (-a + 3f * b - 3f * c + d) * u3);
            }

            h = Mathf.Max(0f, Catmull(p0.h, p1.h, p2.h, p3.h, t));
            z = Catmull(p0.z, p1.z, p2.z, p3.z, t);
            rFrente = Mathf.Max(4f, Catmull(p0.rFrente, p1.rFrente, p2.rFrente, p3.rFrente, t));
            rDorso = Mathf.Max(4f, Catmull(p0.rDorso, p1.rDorso, p2.rDorso, p3.rDorso, t));
        }

        // (AlturaCuerpoTendido está en ConstruirMundo4.CiudadTendida.cs.)

        // ---- MALLAS Y MATERIALES AUXILIARES DE LA OFICINA Y LA CIUDAD TENDIDA ----

        static void AplicarVidrioTransparenteAOficina(Transform pabellon)
        {
            if (!pabellon) return;
            Shader shVidrio = Shader.Find(ShaderVidrioOficina);
            if (!shVidrio) return;

            string rutaMat = CarpetaMateriales + "M4_Vidrio_Oficina.mat";
            Material matVidrio = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
            if (!matVidrio)
            {
                matVidrio = new Material(shVidrio);
                AssetDatabase.CreateAsset(matVidrio, rutaMat);
                matVidrio.shader = shVidrio;
                matVidrio.SetColor("_Color", new Color(0.86f, 0.85f, 0.80f, 0.12f));
                matVidrio.SetFloat("_Brillo", 0.11f);
                EditorUtility.SetDirty(matVidrio);
            }

            foreach (Renderer r in pabellon.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool cambia = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    if (mats[i].name.IndexOf("Vidrio", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        mats[i] = matVidrio;
                        cambia = true;
                    }
                }
                if (cambia) r.sharedMaterials = mats;
            }
        }

        static Renderer CrearHojaImpresa(
            Transform padre, string nombre, Vector3 posLocal, Quaternion rotLocal,
            Vector2 tamano, Mesh mallaHoja, Material materialInicial, bool conColision)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(posLocal, rotLocal);
            go.transform.localScale = new Vector3(tamano.x, tamano.y, 1f);

            go.AddComponent<MeshFilter>().sharedMesh = mallaHoja;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = materialInicial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            if (conColision)
            {
                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(1f, 1f, 0.08f);
                col.isTrigger = true;
            }
            return mr;
        }

        static Mesh AsegurarMallaHojaImpresa()
        {
            Directory.CreateDirectory(CarpetaMallasMundo4);
            string ruta = CarpetaMallasMundo4 + "Malla_HojaImpresa.asset";
            Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (malla && malla.vertexCount > 0) return malla;
            bool crear = !malla;
            if (crear) malla = new Mesh { name = "Malla_HojaImpresa" };
            else malla.Clear();

            const int segX = 6;
            const int segY = 6;
            var verts = new Vector3[(segX + 1) * (segY + 1)];
            var norms = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segX * segY * 6];

            int v = 0;
            for (int iy = 0; iy <= segY; iy++)
            {
                float ty = (float)iy / segY;
                for (int ix = 0; ix <= segX; ix++)
                {
                    float tx = (float)ix / segX;
                    verts[v] = new Vector3(tx - 0.5f, ty - 0.5f, 0f);
                    norms[v] = Vector3.back;
                    uvs[v] = new Vector2(tx, ty);
                    v++;
                }
            }

            int t = 0;
            int stride = segX + 1;
            for (int iy = 0; iy < segY; iy++)
            {
                for (int ix = 0; ix < segX; ix++)
                {
                    int i0 = iy * stride + ix;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    tris[t++] = i0; tris[t++] = i2; tris[t++] = i1;
                    tris[t++] = i1; tris[t++] = i2; tris[t++] = i3;
                }
            }

            malla.vertices = verts;
            malla.normals = norms;
            malla.uv = uvs;
            malla.triangles = tris;
            malla.RecalculateBounds();

            if (crear) AssetDatabase.CreateAsset(malla, ruta);
            else EditorUtility.SetDirty(malla);
            return malla;
        }

        // (AsegurarMallaCuerpoTendido y utilidades de la ciudad tendida están en ConstruirMundo4.CiudadTendida.cs.)

        // ---- SALIDA HACIA BARRIO VIEJO (MUNDO 5) ----

        static void ConstruirSalidaBarrioViejo(Transform raiz, MaterialesBase m)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Medio;
            Material piedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;

            Transform salida = MaterialesBase.Contenedor("Salida: Hacia Barrio Viejo", raiz);
            salida.SetPositionAndRotation(new Vector3(41.0f, YCumbre, 146.5f), Quaternion.Euler(0f, 90f, 0f));

            MaterialesBase.Caja("PilastraSalidaPrevIzq", salida, -4.6f, 0.72f, -6.2f, 0.56f, 1.44f, 0.56f, piedra, false);
            MaterialesBase.Caja("PilastraSalidaPrevDer", salida, 4.6f, 0.72f, -6.2f, 0.56f, 1.44f, 0.56f, piedra, false);
            FabricaDeModelos.Farol(salida, new Vector3(-4.6f, 0f, -5.0f), 25f, conColision: false);
            FabricaDeModelos.Farol(salida, new Vector3(4.6f, 0f, -5.0f), -25f, conColision: false);

            MaterialesBase.Caja("PilarSalidaIzq", salida, -3.4f, 2.8f, 0f, 0.58f, 5.6f, 0.58f, piedra);
            MaterialesBase.Caja("PilarSalidaDer", salida, 3.4f, 2.8f, 0f, 0.58f, 5.6f, 0.58f, piedra);
            MaterialesBase.Caja("CornisaSalida", salida, 0f, 5.98f, 0f, 8.2f, 0.24f, 0.76f, piedraClara, false);
            MaterialesBase.Caja("DintelSalida", salida, 0f, 5.5f, 0f, 7.6f, 0.78f, 0.52f, hierro);

            Transform hojaIzq = MaterialesBase.Contenedor("HojaIzquierda", salida);
            hojaIzq.localPosition = new Vector3(-3.15f, 0f, 0f);
            ConstruirHojaRejaSalida(hojaIzq, 1f, hierro, "Izq");

            Transform hojaDer = MaterialesBase.Contenedor("HojaDerecha", salida);
            hojaDer.localPosition = new Vector3(3.15f, 0f, 0f);
            ConstruirHojaRejaSalida(hojaDer, -1f, hierro, "Der");

            var bloqueoGo = new GameObject("BloqueoSalida");
            bloqueoGo.layer = OclusionCamara.CapaIgnorarRayos;
            bloqueoGo.transform.SetParent(salida, false);
            bloqueoGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            var bloqueoCol = bloqueoGo.AddComponent<BoxCollider>();
            bloqueoCol.size = new Vector3(6.6f, 4.4f, 0.45f);

            Transform cinta = MaterialesBase.Contenedor("CintaImpresaSalida", salida);
            MaterialesBase.Lamina(MaterialesBase.Caja("BandaCierre", cinta, 0f, 1.85f, -0.20f, 6.2f, 0.46f, 0.05f, m.Impreso, false), "cinta", haciaAtras: true);

            GameObject impUmbral = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_umbral-banco", salida, -1.15f, 5.5f, -0.28f, 0.86f, 0.59f, 0.06f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
            Transform pintUmbral = MaterialesBase.Contenedor("MedallonPintado_umbral-banco", salida);
            pintUmbral.localPosition = new Vector3(-1.15f, 5.5f, -0.28f);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonFondoBanco", pintUmbral, Vector3.zero, new Vector3(1.18f, 0.60f, 0.14f), m.Papel, false);
            MaterialesBase.Caja("MedallonPlacaBancoI", pintUmbral, -0.22f, 0f, -0.08f, 0.30f, 0.20f, 0.03f, m.Tinta, false);
            MaterialesBase.Caja("MedallonPlacaBancoD", pintUmbral, 0.22f, 0f, -0.08f, 0.30f, 0.20f, 0.03f, m.Tinta, false);
            OptimizadorEscenas46.ApagarSombraEn(pintUmbral);
            OptimizadorEscenas46.CombinarPorZonas("CiudadAlta", "MedallonM4_Umbral", pintUmbral, pintUmbral.GetComponentsInChildren<MeshFilter>(false), _ => "M", contenedorLotes: pintUmbral, limpiarSobrantes: true);
            pintUmbral.gameObject.SetActive(false);

            GameObject imp = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_nombre-ciudad", salida, 1.15f, 5.5f, -0.28f, 0.86f, 0.59f, 0.06f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
            Transform pintClave = MaterialesBase.Contenedor("MedallonPintado_nombre-ciudad", salida);
            pintClave.localPosition = new Vector3(1.15f, 5.5f, -0.28f);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonFondoCiudad", pintClave, Vector3.zero, new Vector3(1.25f, 0.62f, 0.16f), m.Papel, false);
            MaterialesBase.Caja("MedallonNombreA", pintClave, -0.06f, 0.10f, -0.09f, 0.62f, 0.09f, 0.03f, m.Tinta, false)
                .localRotation = Quaternion.Euler(0f, 0f, 5f);
            MaterialesBase.Caja("MedallonNombreB", pintClave, 0.06f, -0.10f, -0.09f, 0.62f, 0.09f, 0.03f, m.Tinta, false)
                .localRotation = Quaternion.Euler(0f, 0f, -5f);
            OptimizadorEscenas46.ApagarSombraEn(pintClave);
            OptimizadorEscenas46.CombinarPorZonas("CiudadAlta", "MedallonM4_Clave", pintClave, pintClave.GetComponentsInChildren<MeshFilter>(false), _ => "M", contenedorLotes: pintClave, limpiarSobrantes: true);
            GameObject pint = pintClave.gameObject;
            pint.SetActive(false);

            var medallones = new[]
            {
                new MedallonDeSalida { idSigno = "umbral-banco", impreso = impUmbral, pintado = pintUmbral.gameObject },
                new MedallonDeSalida { idSigno = "nombre-ciudad", impreso = imp, pintado = pint },
            };

            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", salida, new Vector3(-6.2f, -0.35f, 8.2f), 90f, "FachadaSalidaIzq", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", salida, new Vector3(6.2f, -0.35f, 8.6f), -90f, "FachadaSalidaDer", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", salida, new Vector3(-5.8f, -1.6f, 16.5f), 82f, "FachadaFondoBarrioIzq", conColision: false, proyectarSombra: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", salida, new Vector3(5.8f, -1.6f, 16.8f), -82f, "FachadaFondoBarrioDer", conColision: false, proyectarSombra: false);
            InstanciarPrefabMundo4("Escalinata_Tramo", salida, new Vector3(0f, -1.5f, 12.6f), 180f, "BajadaBarrioViejo", conColision: false, proyectarSombra: false);
            FabricaDeModelos.Farol(salida, new Vector3(-3.6f, 0f, 4.2f), 110f, conColision: false);
            FabricaDeModelos.Farol(salida, new Vector3(3.6f, 0f, 4.4f), -110f, conColision: false);

            var compSalida = salida.gameObject.AddComponent<SalidaDeMundo>();
            compSalida.Preparar(IdMundo4, hojaIzq, hojaDer, bloqueoCol, cinta.gameObject, medallones);
            compSalida.ConfigurarDestino("BarrioViejo", enDireccionLocal: true, distLocal: 1.4f, anchoLocal: 4.0f);
        }

        static void ConstruirHojaRejaSalida(Transform pivote, float direccion, Material hierro, string sufijo)
        {
            const float ancho = 3.05f;
            MaterialesBase.Caja("BarraSup", pivote, direccion * ancho * 0.5f, 3.6f, 0f, ancho, 0.12f, 0.10f, hierro, false);
            MaterialesBase.Caja("BarraMed", pivote, direccion * ancho * 0.5f, 1.9f, 0f, ancho, 0.10f, 0.10f, hierro, false);
            MaterialesBase.Caja("BarraInf", pivote, direccion * ancho * 0.5f, 0.25f, 0f, ancho, 0.12f, 0.10f, hierro, false);
            for (int i = 0; i <= 5; i++)
                MaterialesBase.Caja("Barrote_" + i, pivote, direccion * (0.2f + i * 0.53f), 1.95f, 0f, 0.08f, 3.6f, 0.08f, hierro, false);
            OptimizadorEscenas46.CombinarPorZonas("CiudadAlta", "HojaRejaM4_" + sufijo, pivote, pivote.GetComponentsInChildren<MeshFilter>(false), _ => sufijo, contenedorLotes: pivote, limpiarSobrantes: true);
        }
    }
}
