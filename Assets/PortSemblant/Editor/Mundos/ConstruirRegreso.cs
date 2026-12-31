using System;
using PortSemblant.Continuidad;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Muelle;
using PortSemblant.Personajes;
using PortSemblant.Semiotica;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Constructor del Regreso al muelle (orden 6): el muelle a la hora del prologo, un dia despues.
    /// Ordena los cinco signos clave con aire entre los tramos, suelo claro, primer termino y huellas
    /// de madrugada (agua, serrin, sillas y luces de quien madruga en grisalla pura, sin color propio),
    /// y cierra en el extremo del muelle rimando con la llegada: la misma pared con el cartel en blanco,
    /// el hilo atado curvado por la corriente en un arco abierto y la figura que llega apareciendo
    /// primero como reflejo sobre el agua y despues como figura de circulo abierto.
    /// </summary>
    public sealed class ConstruirRegreso : IConstructorDeMundo
    {
        const string CarpetaDatos = "Assets/PortSemblant/Datos/Regreso/";

        public int Orden => 6;
        public string NombreEscena => "Regreso";

        public static readonly Vector3 EntradaRegreso = new(0f, 0.05f, 34f);

        public DatosDeMundo Construir(MaterialesBase m)
        {
            ConstruirMuelle.PrepararRecursosMuelle();

            DatosDeMundo datos = MaterialesBase.GuardarDatos<DatosDeMundo>(CarpetaDatos + "Mundo6_Regreso.asset", dm =>
            {
                dm.idMundo = "regreso";
                dm.nombreEscena = NombreEscena;
                dm.orden = Orden;
                dm.tecnica = TecnicaDeColor.Acuarela;
                dm.signos = Array.Empty<DatosDeSigno>();
                dm.signosClaveRequeridos = Array.Empty<string>();
                dm.idSignoPigmento = string.Empty;
                dm.nombreSiguienteMundo = string.Empty;
                dm.posicionEntrada = EntradaRegreso;
            });

            Scene escena = MaterialesBase.NuevaEscena();
            Transform raiz = new GameObject("Regreso al muelle").transform;

            ConstruirBasePortuaria(raiz, m, out Transform[] almacenesOeste, out Transform[] almacenesEste);
            VestirProfundidadYHuellasDeMadrugada(raiz, m, almacenesOeste, almacenesEste);

            // Cinco tramos escalonados con aire generoso entre ellos (14 m de separacion en Z, ~17,5 m entre centros),
            // sin depender de la geometria interna de ningun tramo ni tapar los cinco signos.
            var tramos = new TramoDeRegreso[5];
            tramos[0] = ConstruirTramo(raiz, 1, "mundo-1", "Tramo 1: Letreros de pescado", new Vector3(-5.3f, 0f, 22.0f), 74f, TecnicaDeColor.Acuarela, m);
            tramos[1] = ConstruirTramo(raiz, 2, "mundo-2", "Tramo 2: Saco de café", new Vector3(5.3f, 0f, 8.0f), -74f, TecnicaDeColor.AcuarelaConTintaCorrida, m);
            tramos[2] = ConstruirTramo(raiz, 3, "mundo-3", "Tramo 3: Postal de la vendedora", new Vector3(-5.3f, 0f, -6.0f), 74f, TecnicaDeColor.Acrilico, m);
            tramos[3] = ConstruirTramo(raiz, 4, "mundo-4", "Tramo 4: Nombre de la ciudad", new Vector3(5.3f, 0f, -20.0f), -74f, TecnicaDeColor.AcrilicoDenso, m);
            tramos[4] = ConstruirTramoSobrePilotes(raiz, 5, "mundo-5", "Tramo 5: Casa de la postal", new Vector3(-5.4f, 0f, -35.5f), 82f, TecnicaDeColor.Oleo, m);

            ActoFinalMuelle actoFinal = ConstruirImagenFinal(raiz, escena, m);

            ConstruirEncuadresRegreso(raiz);

            var controlador = raiz.gameObject.AddComponent<ControladorDeRegreso>();
            controlador.PrepararEstructura(tramos, actoFinal);

            // Monta y compensa escala y accesorios en los prefabs de los mundos 2 a 5.
            ConstruirPersonajesMundo2.MontarMundo2();
            ConstruirPersonajesMundo3.MontarMundo3();
            ConstruirPersonajesMundo4.MontarMundo4();
            ConstruirPersonajesMundo5.MontarMundo5();

            MaterialesBase.GuardarEscena(escena, NombreEscena);
            return datos;
        }

        static void ConstruirBasePortuaria(Transform raiz, MaterialesBase m, out Transform[] almacenesOeste, out Transform[] almacenesEste)
        {
            Material sueloClaro = ConstruirMuelle.CargarMaterialMuelle("Muelle_SueloClaro") ?? m.Papel;
            Material losaClara = ConstruirMuelle.CargarMaterialMuelle("Muelle_LosaClara") ?? m.Papel;
            Material madera = ConstruirMuelle.CargarMaterialMuelle("Muelle_MaderaClara") ?? FabricaDeModelos.MaterialModelo("Modelo_Madera") ?? m.Mostrador;
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Oscuro;

            // Marea alta previa al amanecer (superficie en y = -0,78, igual que Muelle.unity).
            OptimizadorEscenas46.ApagarSombraEn(MaterialesBase.Caja("Mar", raiz, 0f, ConstruirMuelle.AlturaAguaPreAmanecer - 0.5f, -60f, 460f, 1f, 460f, m.Mar));
            // Explanada ampliada hacia el norte (z = -26..+44) en suelo claro de grisalla para no oscurecer la calle.
            OptimizadorEscenas46.ApagarSombraEn(MaterialesBase.Caja("Explanada", raiz, 0f, -1.5f, 9f, 64f, 3f, 70f, sueloClaro));
            OptimizadorEscenas46.ApagarSombraEn(MaterialesBase.Caja("Terreno", raiz, 0f, -1.6f, 162f, 420f, 3f, 212f, sueloClaro, colision: false));

            // Paseo adoquinado luminoso, aceras laterales y traviesas que guian la mirada hacia el embarcadero.
            // Los bordillos dejan pasos francos a ras de suelo frente a cada tramo (1 a 4) para que ni el mural
            // pintado del suelo en Ciudad Alta ni los compradores del Mercado tropiecen con un resalte.
            Transform camino = MaterialesBase.Contenedor("CaminoAlEmbarcadero", raiz);
            OptimizadorEscenas46.ApagarSombraEn(MaterialesBase.Caja("CalzadaCentral", camino, 0f, -0.02f, 8.5f, 6.4f, 0.06f, 67f, losaClara, false));
            OptimizadorEscenas46.ApagarSombraEn(MaterialesBase.Caja("AceraOeste", camino, -11.5f, -0.015f, 8.5f, 9.5f, 0.05f, 67f, sueloClaro, false));
            OptimizadorEscenas46.ApagarSombraEn(MaterialesBase.Caja("AceraEste", camino, 11.5f, -0.015f, 8.5f, 9.5f, 0.05f, 67f, sueloClaro, false));
            AgregarBordilloConPasos(camino, "BordilloOeste", -3.35f, piedra, new[] { (-25.0f, -9.2f), (-2.6f, 18.6f), (25.6f, 42.0f) });
            AgregarBordilloConPasos(camino, "BordilloEste", 3.35f, piedra, new[] { (-25.0f, -23.2f), (-16.6f, 4.8f), (11.4f, 42.0f) });
            Transform traviesas = MaterialesBase.Contenedor("Traviesas", camino);
            for (int i = 0; i < 11; i++)
            {
                float zTab = -22.5f + i * 6.0f;
                MaterialesBase.Caja("Traviesa_" + i, traviesas, 0f, 0.012f, zTab, 5.8f, 0.014f, 0.20f, madera, false)
                    .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            OptimizadorEscenas46.CombinarPorZonas(
                "Regreso", "TraviesasRegreso", traviesas,
                traviesas.GetComponentsInChildren<MeshFilter>(false),
                mf => mf.transform.position.z >= 10f ? "Norte" : "Sur",
                contenedorLotes: traviesas, limpiarSobrantes: true);

            // Embarcadero de madera en 9 modulos (z = -61..-25), cara superior exacta en y = 0.
            Transform embarcadero = MaterialesBase.Contenedor("Embarcadero", raiz);
            for (int i = 0; i < 9; i++)
            {
                float z = -59f + i * 4f;
                FabricaDeModelos.TablonesEmbarcadero(embarcadero, new Vector3(0f, -0.6f, z), $"Embarcadero_Tablones_{i}");
                FabricaDeModelos.Pilote(embarcadero, new Vector3(-2.42f, -2.62f, z), i * 47f, conColision: false);
                FabricaDeModelos.Pilote(embarcadero, new Vector3(2.42f, -2.62f, z), -i * 53f + 30f, conColision: false);
            }

            // Limites invisibles del recorrido (en CapaIgnorarRayos para no estorbar la camara).
            MaterialesBase.Limite("Límite izquierdo", raiz, -2.6f, -43.5f, 0.2f, 35f);
            MaterialesBase.Limite("Límite derecho", raiz, 2.6f, -43.5f, 0.2f, 35f);
            MaterialesBase.Limite("Límite del mar", raiz, 0f, -61f, 5.4f, 0.2f);
            MaterialesBase.Limite("Límite explanada izq.", raiz, -17.4f, -26f, 29.6f, 0.2f);
            MaterialesBase.Limite("Límite explanada der.", raiz, 17.4f, -26f, 29.6f, 0.2f);
            MaterialesBase.Limite("Límite oeste", raiz, -16f, 9f, 0.2f, 70f);
            MaterialesBase.Limite("Límite este", raiz, 16f, 9f, 0.2f, 70f);
            MaterialesBase.Limite("Límite norte", raiz, 0f, 38.5f, 34f, 0.2f);

            Transform bolardos = MaterialesBase.Contenedor("Bolardos", raiz);
            for (int i = 0; i < 6; i++)
                FabricaDeModelos.Bolardo(bolardos, new Vector3(-15f + i * 6f, 0f, -24.6f), i * 27f - 15f);

            // Faroles portuarios alineados en los intervalos entre tramos, nunca delante de un signo.
            Transform faroles = MaterialesBase.Contenedor("Faroles", raiz);
            FabricaDeModelos.Farol(faroles, new Vector3(-9.2f, 0f, 29.0f), 90f);
            FabricaDeModelos.Farol(faroles, new Vector3(9.2f, 0f, 15.0f), -90f);
            FabricaDeModelos.Farol(faroles, new Vector3(-9.2f, 0f, 1.0f), 90f);
            FabricaDeModelos.Farol(faroles, new Vector3(9.2f, 0f, -13.0f), -90f);
            FabricaDeModelos.Farol(faroles, new Vector3(-9.6f, 0f, -24.2f), 180f);
            FabricaDeModelos.Farol(faroles, new Vector3(9.6f, 0f, -24.2f), 180f);

            // Barcos apartados del horizonte oeste del acto final para dejar limpio el mar ante la figura que llega.
            Transform flota = MaterialesBase.Contenedor("Barcos", raiz);
            FabricaDeModelos.Barco(flota, new Vector3(-44f, -1.6f, -14f), 14f, proyectarSombra: false);
            FabricaDeModelos.Barco(flota, new Vector3(44f, -1.6f, -68f), -162f, proyectarSombra: false);

            // Cinco almacenes portuarios por lado flanqueando toda la calle (z = -18..+28).
            Transform almacenes = MaterialesBase.Contenedor("Almacenes", raiz);
            almacenesOeste = new Transform[5];
            almacenesEste = new Transform[5];
            for (int i = 0; i < 5; i++)
            {
                float z = -18f + i * 11.5f;
                almacenesOeste[i] = FabricaDeModelos.Almacen(almacenes, new Vector3(-19.5f, 0f, z), 90f);
                almacenesEste[i] = FabricaDeModelos.Almacen(almacenes, new Vector3(19.5f, 0f, z), -90f);
            }

            FabricaDeModelos.ColinasDeFondo(raiz, new Vector3(0f, 0f, 274f));
        }

        /// <summary>
        /// Profundidad de la calle del Regreso: primer termino en la entrada, aire entre los tramos,
        /// charcos de agua, montones de serrin barrido, sillas de madrugada, mesas, baldes con escoba
        /// y luces pintadas de quien madruga (ventanas encendidas y charcos de luz en papel neutro).
        /// Todo en grisalla pura y fuera de las huellas de los cinco tramos: nunca da color a un tramo sin rehacer.
        /// </summary>
        static void VestirProfundidadYHuellasDeMadrugada(
            Transform raiz, MaterialesBase m, Transform[] almacenesOeste, Transform[] almacenesEste)
        {
            Transform entorno = MaterialesBase.Contenedor("Profundidad y madrugada del Regreso", raiz);
            Mesh mallaPlano = ConstruirMuelle.CargarMallaPlanoAgua();
            Material matCharco = ConstruirMuelle.CargarMaterialMuelle("Muelle_CharcoAgua");
            Material matVentana = ConstruirMuelle.CargarMaterialMuelle("Muelle_LuzVentana");
            Material matHalo = ConstruirMuelle.CargarMaterialMuelle("Muelle_LuzHalo");
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;

            // ---- 1. PRIMER TERMINO EN LA ENTRADA (z = 27..36, flanqueando sin tapar el corredor x = -3..+3) ----
            Transform primerTermino = MaterialesBase.Contenedor("PrimerTerminoEntrada", entorno);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_carreta_mano", primerTermino, new Vector3(4.85f, 0f, 30.8f), -152f);
            FabricaDeModelos.Cajas(primerTermino, new Vector3(-5.8f, 0f, 31.6f), 24f, conColision: false);
            FabricaDeModelos.CestaDeOficio(primerTermino, new Vector3(-4.35f, 0f, 30.2f), -18f, m);
            FabricaDeModelos.RolloDeSoga(primerTermino, new Vector3(4.15f, 0f, 33.2f), 20f, m);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_balde_escoba", primerTermino, new Vector3(-4.2f, 0f, 28.4f), 32f);

            // Cables portuarios altos cruzando entre almacenes (y = 6,6..7,4 m) para enmarcar el aire y dar profundidad.
            Transform cables = MaterialesBase.Contenedor("CablesPortuarios", entorno);
            AgregarCableCalle(cables, 27.5f, 7.1f, hierro);
            AgregarCableCalle(cables, 14.5f, 6.8f, hierro);
            AgregarCableCalle(cables, 0.8f, 7.0f, hierro);
            AgregarCableCalle(cables, -13.0f, 6.7f, hierro);
            OptimizadorEscenas46.CombinarPorZonas(
                "Regreso", "CablesRegreso", cables,
                cables.GetComponentsInChildren<MeshFilter>(false),
                mf => mf.transform.position.z >= 10f ? "Norte" : "Sur",
                contenedorLotes: cables, limpiarSobrantes: true);

            // ---- 2. HUELLAS DE AGUA (charcos pintados de madrugada que devuelven cielo palido entre tramos) ----
            Transform charcos = MaterialesBase.Contenedor("CharcosDeMadrugada", entorno);
            CrearCharco(charcos, mallaPlano, matCharco, "Charco_Entrada", new Vector3(-1.35f, 0.018f, 29.2f), new Vector2(2.7f, 1.85f), 14f, 1.3f);
            CrearCharco(charcos, mallaPlano, matCharco, "Charco_Intervalo1", new Vector3(1.55f, 0.018f, 15.6f), new Vector2(3.1f, 2.0f), -18f, 2.7f);
            CrearCharco(charcos, mallaPlano, matCharco, "Charco_Intervalo2", new Vector3(-1.45f, 0.018f, 1.6f), new Vector2(2.9f, 1.9f), 22f, 4.1f);
            CrearCharco(charcos, mallaPlano, matCharco, "Charco_Intervalo3", new Vector3(1.40f, 0.018f, -12.6f), new Vector2(3.2f, 2.1f), -12f, 5.5f);
            CrearCharco(charcos, mallaPlano, matCharco, "Charco_Cantil", new Vector3(-0.90f, 0.018f, -24.0f), new Vector2(2.5f, 1.65f), 8f, 6.9f);

            // ---- 3. SERRIN BARRIDO Y BALDES CON ESCOBA EN LOS INTERVALOS ENTRE TRAMOS ----
            Transform serrin = MaterialesBase.Contenedor("SerrinYLimpieza", entorno);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_serrin_monton", serrin, new Vector3(-3.70f, 0f, 27.6f), 26f, escala: 1.55f, proyectarSombra: false);

            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_serrin_monton", serrin, new Vector3(3.85f, 0f, 16.4f), -14f, escala: 1.60f, proyectarSombra: false);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_balde_escoba", serrin, new Vector3(5.05f, 0f, 15.2f), -122f);

            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_serrin_monton", serrin, new Vector3(-3.85f, 0f, 2.4f), 22f, escala: 1.55f, proyectarSombra: false);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_balde_escoba", serrin, new Vector3(-5.15f, 0f, 1.3f), 58f);

            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_serrin_monton", serrin, new Vector3(3.85f, 0f, -12.2f), -26f, escala: 1.60f, proyectarSombra: false);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_balde_escoba", serrin, new Vector3(5.05f, 0f, -13.1f), -140f);

            // ---- 4. SILLAS Y MESAS DE MADRUGADA (algunas boca abajo sobre mesa, otras junto a puertas) ----
            Transform sillas = MaterialesBase.Contenedor("SillasDeMadrugada", entorno);

            // Intervalo 1 (flanco este, mesa y silla invertida visibles entre Tramo 1 y Tramo 2).
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_mesa_madrugada", sillas, new Vector3(7.4f, 0f, 16.4f), 12f);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_silla", sillas, new Vector3(7.42f, 1.24f, 16.42f), 0f,
                rotacionEuler: new Vector3(174f, 28f, 4f));
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_silla", sillas, new Vector3(6.45f, 0f, 15.8f), 118f);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_silla", sillas, new Vector3(8.25f, 0f, 17.2f), -42f);

            // Intervalo 2 (flanco oeste, mesa y sillas recogidas visibles en el paseo medio).
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_mesa_madrugada", sillas, new Vector3(-7.6f, 0f, 2.2f), -22f);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_silla", sillas, new Vector3(-7.58f, 1.24f, 2.18f), 0f,
                rotacionEuler: new Vector3(175f, -38f, -3f));
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_silla", sillas, new Vector3(-6.65f, 0f, 1.4f), -72f);

            // Intervalo 3 (flanco este, dos sillas junto al umbral y una carreta descargada al oeste).
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_silla", sillas, new Vector3(8.2f, 0f, -12.4f), -106f);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_silla", sillas, new Vector3(9.0f, 0f, -13.3f), -64f);
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_carreta_mano", sillas, new Vector3(-8.8f, 0f, -12.6f), 42f);

            // Carga portuaria discreta en los bordes exteriores para dar ritmo sin tapar ningun signo.
            Transform carga = MaterialesBase.Contenedor("CargaPortuaria", entorno);
            FabricaDeModelos.Cajas(carga, new Vector3(12.2f, 0f, 25.2f), -18f, conColision: false);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(10.6f, 0f, 24.0f), 20f, m);
            FabricaDeModelos.Cajas(carga, new Vector3(-12.2f, 0f, 12.2f), 16f, conColision: false);
            FabricaDeModelos.Red(carga, new Vector3(-10.8f, 0f, 10.2f), 12f);
            FabricaDeModelos.CestaDeOficio(carga, new Vector3(11.6f, 0f, -1.8f), -22f, m);
            FabricaDeModelos.RolloDeSoga(carga, new Vector3(-11.2f, 0f, -21.8f), 32f, m);

            // ---- 5. LUCES DE QUIEN MADRUGA (faroles colgantes, ventanas de papel claro y charcos de luz sin luces por pixel) ----
            Transform luces = MaterialesBase.Contenedor("LucesDeQuienMadruga", entorno);

            // Faroles colgantes en fachadas de almacenes y charcos de luz clara pintada en el suelo bajo faroles de calle.
            AgregarFarolColganteConLuz(luces, mallaPlano, matHalo, new Vector3(-14.9f, 3.6f, 16.5f), 0f, new Vector3(-12.5f, 0.022f, 16.5f));
            AgregarFarolColganteConLuz(luces, mallaPlano, matHalo, new Vector3(14.9f, 3.6f, 16.5f), 180f, new Vector3(12.2f, 0.022f, 16.5f));
            AgregarFarolColganteConLuz(luces, mallaPlano, matHalo, new Vector3(-14.9f, 3.6f, 2.2f), 0f, new Vector3(-12.0f, 0.022f, 2.2f));
            AgregarFarolColganteConLuz(luces, mallaPlano, matHalo, new Vector3(14.9f, 3.6f, -12.6f), 180f, new Vector3(12.0f, 0.022f, -12.6f));

            // Charcos de luz pintada bajo los faroles de acera entre tramos (guian el paseo sin costar luz por pixel).
            CrearHaloSuelo(luces, mallaPlano, matHalo, "LuzFarol_Entrada", new Vector3(-8.4f, 0.022f, 29.0f), 4.4f);
            CrearHaloSuelo(luces, mallaPlano, matHalo, "LuzFarol_Int1", new Vector3(8.4f, 0.022f, 15.0f), 4.6f);
            CrearHaloSuelo(luces, mallaPlano, matHalo, "LuzFarol_Int2", new Vector3(-8.4f, 0.022f, 1.0f), 4.6f);
            CrearHaloSuelo(luces, mallaPlano, matHalo, "LuzFarol_Int3", new Vector3(8.4f, 0.022f, -13.0f), 4.6f);
            CrearHaloSuelo(luces, mallaPlano, matHalo, "LuzFarol_CantilO", new Vector3(-9.0f, 0.022f, -24.0f), 4.2f);
            CrearHaloSuelo(luces, mallaPlano, matHalo, "LuzFarol_CantilE", new Vector3(9.0f, 0.022f, -24.0f), 4.2f);

            // Ventanas encendidas de papel luminoso montadas exactamente a ras dentro de los vanos reales de cada almacen
            // (calculadas desde la geometria real de muelle_almacen.fbx para cero flotado ni sobresalto desde cualquier angulo).
            CrearVentanaEnAlmacen(luces, almacenesEste[3], mallaPlano, matVentana, "VentanaMadruga_E3", compuertaAlta: true);
            CrearVentanaEnAlmacen(luces, almacenesEste[2], mallaPlano, matVentana, "VentanaMadruga_E2", compuertaAlta: false);
            CrearVentanaEnAlmacen(luces, almacenesEste[1], mallaPlano, matVentana, "VentanaMadruga_E1", compuertaAlta: true);
            CrearVentanaEnAlmacen(luces, almacenesOeste[3], mallaPlano, matVentana, "VentanaMadruga_O3", compuertaAlta: false);
            CrearVentanaEnAlmacen(luces, almacenesOeste[1], mallaPlano, matVentana, "VentanaMadruga_O1", compuertaAlta: true);
        }

        static void AgregarCableCalle(Transform padre, float z, float yCentro, Material hierro)
        {
            const int tramos = 7;
            float xIni = -14.8f;
            float xFin = 14.8f;
            for (int i = 0; i < tramos; i++)
            {
                float u0 = (float)i / tramos;
                float u1 = (float)(i + 1) / tramos;
                Vector3 a = new(Mathf.Lerp(xIni, xFin, u0), yCentro - Mathf.Sin(u0 * Mathf.PI) * 0.65f, z);
                Vector3 b = new(Mathf.Lerp(xIni, xFin, u1), yCentro - Mathf.Sin(u1 * Mathf.PI) * 0.65f, z);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dif = b - a;
                Transform seg = MaterialesBase.Caja($"Cable_{z:0}_{i}", padre, mid.x, mid.y, mid.z, dif.magnitude, 0.032f, 0.032f, hierro, false);
                seg.localRotation = Quaternion.FromToRotation(Vector3.right, dif.normalized);
                seg.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static void CrearCharco(Transform padre, Mesh malla, Material mat, string nombre, Vector3 pos, Vector2 tamano, float giroY, float semilla)
        {
            var go = new GameObject(nombre);
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(padre, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            go.transform.localScale = new Vector3(tamano.x, 1f, tamano.y);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var pb = new MaterialPropertyBlock();
            pb.SetFloat("_Semilla", semilla);
            mr.SetPropertyBlock(pb);
        }

        static void AgregarFarolColganteConLuz(Transform padre, Mesh malla, Material matHalo, Vector3 posPared, float giroY, Vector3 posCharcoLuz)
        {
            ConstruirMuelle.InstanciarPiezaMadrugada("muelle_farol_colgante", padre, posPared, giroY, proyectarSombra: false);
            CrearHaloSuelo(padre, malla, matHalo, "LuzColgante_" + posPared.z.ToString("0"), posCharcoLuz, 4.2f);
        }

        static void CrearHaloSuelo(Transform padre, Mesh malla, Material matHalo, string nombre, Vector3 pos, float diametro)
        {
            var go = new GameObject(nombre);
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(padre, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(diametro, 1f, diametro);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = matHalo;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        static void CrearVentanaEnAlmacen(
            Transform padre, Transform almacen, Mesh malla, Material matVentana, string nombre, bool compuertaAlta)
        {
            if (!almacen) return;
            // Coordenadas exactas de la fachada frontal (+Z local) en Tools/blender/muelle.py (construir_almacen).
            Vector3 p00, p10, p11, p01;
            float tx, ty, ancho, alto, tiltGrados;
            if (compuertaAlta)
            {
                p00 = new Vector3(-4.25f, 0f, 4.42f);
                p10 = new Vector3(-1.10f, 0f, 4.56f);
                p11 = new Vector3(-1.36f, 9.72f, 4.96f);
                p01 = new Vector3(-4.78f, 10.05f, 4.72f);
                tx = 0.48f; ty = 0.68f; ancho = 1.18f; alto = 2.06f; tiltGrados = -2.0f;
            }
            else
            {
                p00 = new Vector3(-1.10f, 0f, 4.56f);
                p10 = new Vector3(4.25f, 0f, 4.32f);
                p11 = new Vector3(3.84f, 9.10f, 4.68f);
                p01 = new Vector3(-1.36f, 9.72f, 4.96f);
                tx = 0.56f; ty = 0.80f; ancho = 0.48f; alto = 0.64f; tiltGrados = 5.0f;
            }

            Vector3 Bilerp(float u, float v) => Vector3.Lerp(Vector3.Lerp(p00, p10, u), Vector3.Lerp(p01, p11, u), v);
            Vector3 cLoc = Bilerp(tx, ty);
            Vector3 th = (Bilerp(Mathf.Min(1f, tx + 0.05f), ty) - Bilerp(Mathf.Max(0f, tx - 0.05f), ty)).normalized;
            Vector3 tvRaw = (Bilerp(tx, Mathf.Min(1f, ty + 0.05f)) - Bilerp(tx, Mathf.Max(0f, ty - 0.05f))).normalized;
            Vector3 no = Vector3.Cross(th, tvRaw);
            if (Vector3.Dot(no, Vector3.forward) < 0f) no = -no;
            no.Normalize();
            Vector3 tv = Vector3.Cross(no, th).normalized;
            if (tv.y < 0f) tv = -tv;

            float rad = tiltGrados * Mathf.Deg2Rad;
            Vector3 tvR = (-th * Mathf.Sin(rad) + tv * Mathf.Cos(rad)).normalized;

            Vector3 posMundo = almacen.TransformPoint(cLoc + no * 0.055f);
            Vector3 noMundo = almacen.TransformDirection(no).normalized;
            Vector3 tvMundo = almacen.TransformDirection(tvR).normalized;

            var go = new GameObject(nombre);
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(padre, false);
            // MallaReflejoAgua tiene normal en +Y y eje vertical en +Z.
            go.transform.SetPositionAndRotation(posMundo, Quaternion.LookRotation(tvMundo, noMundo));
            go.transform.localScale = new Vector3(ancho, 1f, alto);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = matVentana;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        static TramoDeRegreso ConstruirTramo(
            Transform raiz, int orden, string idMundo, string nombre,
            Vector3 posicion, float giroY, TecnicaDeColor tecnica, MaterialesBase m)
        {
            Transform t = MaterialesBase.Contenedor(nombre, raiz);
            t.SetPositionAndRotation(posicion, Quaternion.Euler(0f, giroY, 0f));

            bool avisoPrevio = MontarPersonajes.AvisarSiFaltaPrefab;
            MontarPersonajes.AvisarSiFaltaPrefab = true;
            ResultadoSignoDeRegreso res;
            HabitanteEnEscena habPrincipal;
            HabitanteEnEscena[] habsA;
            HabitanteEnEscena[] habsB;
            try
            {
                res = FabricaDeSignosDeRegreso.ConstruirCompleto(orden, t, m);

                habPrincipal = res.HabitantesUsoA is { Length: > 0 } && res.HabitantesUsoA[0]
                    ? res.HabitantesUsoA[0]
                    : (res.HabitantesUsoB is { Length: > 0 } ? res.HabitantesUsoB[0] : null);

                habsA = res.HabitantesUsoA ?? Array.Empty<HabitanteEnEscena>();
                habsB = res.HabitantesUsoB ?? Array.Empty<HabitanteEnEscena>();
                if (!habPrincipal)
                {
                    habPrincipal = MontarPersonajes.CrearHabitante(
                        t, "Habitante_" + idMundo, "habitante-" + idMundo,
                        new Vector3(1.38f, 0f, 0.58f), -26f,
                        new Vector3(1.18f, 0f, 0.78f), -44f, m);
                    habsA = new[] { habPrincipal };
                    habsB = new[] { habPrincipal };
                }
            }
            finally
            {
                MontarPersonajes.AvisarSiFaltaPrefab = avisoPrevio;
            }

            Color[] paletaBase = PaletasDeRegreso.ObtenerDefinicion(orden).PaletaUsoA;
            ZonaDeColor zona = MaterialesBase.Zona(
                t, idMundo, res.CentroZonaLocal, res.AlcanceZona,
                res.UsoA, res.ImpresosBase ?? Array.Empty<Renderer>(), paletaBase);
            zona.Tecnica = tecnica;

            var tramo = t.gameObject.AddComponent<TramoDeRegreso>();
            tramo.PrepararCompleto(
                orden, idMundo, tecnica, zona,
                res.UsoA, res.UsoB,
                res.FormasUsoA, res.FormasUsoB,
                res.VisualesComunesAlColor, res.ImpresosBase,
                habPrincipal, habsA, habsB);

            if (orden == 1)
            {
                MontarEscenaMercadoRegreso(t, habsA, habsB);
                MontarRelevoMercadoRegreso(t);
            }
            else if (orden == 4) MontarEscenaNombreCiudadRegreso(t, habsA, habsB);

            return tramo;
        }

        static void AgregarBordilloConPasos(
            Transform padre, string prefijo, float x, Material piedra, (float zMin, float zMax)[] segmentos)
        {
            for (int i = 0; i < segmentos.Length; i++)
            {
                float z0 = segmentos[i].zMin;
                float z1 = segmentos[i].zMax;
                float largo = z1 - z0;
                if (largo <= 0.1f) continue;
                MaterialesBase.Caja($"{prefijo}_{i}", padre, x, 0.04f, (z0 + z1) * 0.5f, 0.28f, 0.12f, largo, piedra, false)
                    .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static void MontarEscenaMercadoRegreso(
            Transform tramoRaiz, HabitanteEnEscena[] habsA, HabitanteEnEscena[] habsB)
        {
            Transform cont = MaterialesBase.Contenedor("EscenaMercadoRegreso_Aux", tramoRaiz);
            Transform comprador = InstanciarFiguraAuxiliarSinId(
                "Assets/PortSemblant/Personajes/TranseunteMochila.prefab",
                cont, "CompradorRegresoMercado", new Vector3(0.14f, 0f, 1.40f), 180f, Vector3.one);

            GameObject atadoSeco = InstanciarPropRegreso(
                "Assets/PortSemblant/Modelos/IntercambioMercado/Prefabs/trato_atado_seco.prefab",
                cont, "PropRegreso_AtadoSeco", Vector3.one * 1.26f);
            GameObject moneda = InstanciarPropRegreso(
                "Assets/PortSemblant/Modelos/IntercambioMercado/Prefabs/trato_moneda.prefab",
                cont, "PropRegreso_Moneda", Vector3.one * 1.95f);
            GameObject pescaFresca = InstanciarPropRegreso(
                "Assets/PortSemblant/Modelos/IntercambioMercado/Prefabs/trato_pesca_fresca.prefab",
                cont, "PropRegreso_PescaFresca", Vector3.one * 1.24f);

            HabitanteEnEscena habSeca = habsA is { Length: > 0 } ? habsA[0] : null;
            HabitanteEnEscena habPesca = habsB is { Length: > 0 } ? habsB[0] : null;

            var escena = tramoRaiz.gameObject.AddComponent<EscenaMercadoRegreso>();
            escena.Preparar(habSeca, habPesca, comprador, atadoSeco, moneda, pescaFresca);
        }

        static void MontarRelevoMercadoRegreso(Transform tramoRaiz)
        {
            Transform cont = MaterialesBase.Contenedor("RelevoMercadoRegreso_Aux", tramoRaiz);

            // Pareja del muelle en el borde norte-este del Tramo 1 (interior de la ZonaDeColor y despejada
            // tanto del mostrador y de EscenaMercadoRegreso como del paso central de la calle).
            // Ambas figuras miran en tres cuartos hacia quien llega desde el norte y se pasan la cesta
            // por el costado interior (ladoOrigen = +1 en origen, ladoDestino = -1 en destino).
            Transform personaOrigen = InstanciarFiguraAuxiliarSinId(
                "Assets/PortSemblant/Personajes/Mundo2/AmbMuelleEste.prefab",
                cont, "RelevoRegreso_PersonaOrigen", new Vector3(-2.95f, 0f, 2.25f), -26f, Vector3.one);
            Transform personaDestino = InstanciarFiguraAuxiliarSinId(
                "Assets/PortSemblant/Personajes/Mundo2/AmbCanal.prefab",
                cont, "RelevoRegreso_PersonaDestino", new Vector3(-1.95f, 0f, 3.80f), -92f, Vector3.one);

            CestaRemendada cesta = InstanciarCestaSinColision(cont, "RelevoRegreso_Cesta", new Vector3(-2.45f, 0f, 3.02f));
            if (cesta) cesta.gameObject.SetActive(false);

            Transform sueloRef = MaterialesBase.Contenedor("ReferenciaSueloRelevo", cont);
            sueloRef.localPosition = new Vector3(-2.45f, 0f, 3.02f);

            var relevo = cont.gameObject.AddComponent<RelevoDeCesta>();
            var controlador = tramoRaiz.gameObject.AddComponent<RelevoMercadoRegreso>();
            controlador.Preparar(personaOrigen, personaDestino, cesta, relevo, sueloRef, ladoCestaOrigen: 1, ladoCestaDestino: -1);
        }

        static CestaRemendada InstanciarCestaSinColision(Transform padre, string nombre, Vector3 posLocal)
        {
            const string rutaPrefab = "Assets/PortSemblant/Modelos/Continuidad/Resources/Continuidad/CestaRemendada.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab)
            {
                Debug.LogWarning($"[ConstruirRegreso] No se encontró prefab de cesta '{rutaPrefab}'.");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(posLocal, Quaternion.identity);
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
            var cesta = go.GetComponent<CestaRemendada>() ?? go.AddComponent<CestaRemendada>();
            cesta.AplicarEstadoSinNotificar(EstadoCestaRemendada.Vacia);
            return cesta;
        }

        static void MontarEscenaNombreCiudadRegreso(
            Transform tramoRaiz, HabitanteEnEscena[] habsA, HabitanteEnEscena[] habsB)
        {
            Transform cont = MaterialesBase.Contenedor("EscenaNombreCiudadRegreso_Aux", tramoRaiz);
            Transform vozA = InstanciarFiguraAuxiliarSinId(
                "Assets/PortSemblant/Personajes/Mundo4/AmbienteLectorBib.prefab",
                cont, "VozRegreso_LectorBib", new Vector3(2.98f, 0f, 1.62f), -90f, Vector3.one * 0.95f);
            Transform vozB = InstanciarFiguraAuxiliarSinId(
                "Assets/PortSemblant/Personajes/Mundo4/RespaldoLaOtraOrilla.prefab",
                cont, "VozRegreso_Plaza", new Vector3(2.20f, 0f, 2.42f), -135f, Vector3.one * 0.97f);

            Transform atril = tramoRaiz.Find("AtrilClave");
            Renderer placaPort = BuscarRendererEnRuta(tramoRaiz, "Nombre: Port-Semblant/NombreRehecho/TextoPintadoRehecho");
            Renderer placaOrilla = BuscarRendererEnRuta(tramoRaiz, "Nombre: La Otra Orilla/NombreRehecho/TextoPintadoRehecho");

            HabitanteEnEscena habBib = habsA is { Length: > 0 } ? habsA[0] : null;
            HabitanteEnEscena habPlaza = habsB is { Length: > 0 } ? habsB[0] : null;

            var escena = tramoRaiz.gameObject.AddComponent<EscenaNombreCiudadRegreso>();
            escena.Preparar(habBib, habPlaza, vozA, vozB, atril, placaPort, placaOrilla);
        }

        static Transform InstanciarFiguraAuxiliarSinId(
            string rutaPrefab, Transform padre, string nombre, Vector3 posLocal, float giroY, Vector3 escala)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab)
            {
                Debug.LogWarning($"[ConstruirRegreso] No se encontró prefab auxiliar '{rutaPrefab}'.");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(posLocal, Quaternion.Euler(0f, giroY, 0f));
            go.transform.localScale = escala;

            // Nunca lleva HabitanteEnEscena, idPersona ni comportamiento automático propio: es figura visual auxiliar.
            foreach (HabitanteEnEscena h in go.GetComponentsInChildren<HabitanteEnEscena>(true))
                Object.DestroyImmediate(h);
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb is IComportamientoHabitante)
                    Object.DestroyImmediate(mb);
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
            foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                OptimizadorEscenas46.OptimizarSkinnedPersonaje(smr);

            go.SetActive(false);
            return go.transform;
        }

        static GameObject InstanciarPropRegreso(string rutaPrefab, Transform padre, string nombre, Vector3 escala)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
            if (!prefab)
            {
                Debug.LogWarning($"[ConstruirRegreso] No se encontró prop auxiliar '{rutaPrefab}'.");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = escala;
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
            go.SetActive(false);
            return go;
        }

        static Renderer BuscarRendererEnRuta(Transform raiz, string ruta)
        {
            Transform t = raiz ? raiz.Find(ruta) : null;
            return t ? t.GetComponent<Renderer>() : null;
        }

        static TramoDeRegreso ConstruirTramoSobrePilotes(
            Transform raiz, int orden, string idMundo, string nombre,
            Vector3 posicion, float giroY, TecnicaDeColor tecnica, MaterialesBase m)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Oscuro;
            Transform soporte = MaterialesBase.Contenedor("Plataforma_" + idMundo, raiz);
            soporte.SetPositionAndRotation(posicion, Quaternion.Euler(0f, giroY, 0f));
            OptimizadorEscenas46.ApagarSombraEn(MaterialesBase.Caja("BasePantalan", soporte, 0f, -0.55f, -1.8f, 9.6f, 1.1f, 8.8f, piedra, false));
            foreach (float px in new[] { -4.2f, 0f, 4.2f })
                foreach (float pz in new[] { -5.4f, -1.8f, 1.8f })
                    FabricaDeModelos.Pilote(soporte, new Vector3(px, -2.55f, pz), (px + pz) * 11f, conColision: false);

            return ConstruirTramo(raiz, orden, idMundo, nombre, posicion, giroY, tecnica, m);
        }

        static ActoFinalMuelle ConstruirImagenFinal(Transform raiz, Scene escena, MaterialesBase m)
        {
            Transform finalRaiz = MaterialesBase.Contenedor("Imagen final: Muelle y agua", raiz);
            finalRaiz.position = new Vector3(0f, 0f, -59.5f);

            // 1. La misma pared iluminada del prologo ahora con el cartel en blanco a la IZQUIERDA en plano medio
            // (misma proporcion aparente que el cartel del principio en la llegada, sin tapar nunca el agua ni la figura que llega).
            // Orientada a 298 grados para recibir de lleno el sol previo al amanecer (dot ≈ 0,976 >= 0,82) sin sombras.
            Transform paredBlanca = ConstruirCartelEnBlanco(
                finalRaiz, new Vector3(-10.2f, 0f, -5.3f), 298f, m,
                out Transform cuadroCartelBlanco, out Renderer hojaBlanca);

            // 2. Bolardo en la esquina oeste-sur del embarcadero: ancla real del hilo atado.
            Transform bolardo = FabricaDeModelos.Bolardo(finalRaiz, new Vector3(-2.12f, 0f, -1.12f), 14f);
            bolardo.name = "BolardoFinalMuelle";
            var pMuelle = bolardo.gameObject.AddComponent<PuntoDeElemento>();
            float altoBolardo = SignoEncuadrable.LimitesDeElemento(bolardo).max.y - bolardo.position.y;
            pMuelle.Preparar(ActoFinalMuelle.IdAnclaMuelle, TipoElementoSigno.Cosa, new Vector3(0f, altoBolardo * 0.72f, 0f), 0.18f);

            // 3. Extremo libre sobre el mar abierto donde la corriente curva el hilo en un arco abierto sutil (~6,6 m desde el bolardo).
            Transform extremoAgua = MaterialesBase.Contenedor("ExtremoAbiertoSobreAgua", finalRaiz);
            extremoAgua.localPosition = new Vector3(-8.4f, -0.68f, 0.35f);
            extremoAgua.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(1.2f, 0.9f, 1.2f));
            var pAgua = extremoAgua.gameObject.AddComponent<PuntoDeElemento>();
            pAgua.Preparar(ActoFinalMuelle.IdExtremoAgua, TipoElementoSigno.Parte, Vector3.zero, 0.18f);

            // 4. Figura que llega desde el mar abierto, centrada entre la pared en blanco y el embarcadero.
            Vector3 origenOtra = new(-21.8f, ConstruirMuelle.AlturaAguaPreAmanecer, -54.0f);
            Vector3 destinoOtra = new(-11.2f, ConstruirMuelle.AlturaAguaPreAmanecer, -57.8f);
            Transform otraFig = ConstruirOtraFigura(finalRaiz, escena, origenOtra, out FiguraEterea otraEt);

            // Reflejo pintado de la figura que llega (copia invertida rota en franjas horizontales con circulo abierto).
            var goRefLlegada = new GameObject("ReflejoPintadoOtraFigura");
            goRefLlegada.layer = OclusionCamara.CapaIgnorarRayos;
            goRefLlegada.transform.SetParent(finalRaiz, false);
            goRefLlegada.transform.position = new Vector3(origenOtra.x, ConstruirMuelle.AlturaAguaPreAmanecer + 0.04f, origenOtra.z);
            goRefLlegada.AddComponent<MeshFilter>().sharedMesh = ConstruirMuelle.CargarMallaPlanoAgua();
            var mrRef = goRefLlegada.AddComponent<MeshRenderer>();
            mrRef.sharedMaterial = ConstruirMuelle.CargarMaterialMuelle("Muelle_ReflejoAgua");
            mrRef.shadowCastingMode = ShadowCastingMode.Off;
            mrRef.receiveShadows = false;
            var reflejoLlegada = goRefLlegada.AddComponent<ReflejoDeAguaMuelle>();
            Vector3 vistaFinal = new Vector3(0.93f, 0.13f, -0.34f).normalized;
            reflejoLlegada.ConfigurarLlegadaFinal(
                mrRef,
                otraFig,
                new Vector3(vistaFinal.x, 0f, vistaFinal.z),
                yAgua: ConstruirMuelle.AlturaAguaPreAmanecer,
                ancho: 3.45f,
                largo: 7.80f,
                apertura: 0.27f);
            goRefLlegada.SetActive(false);

            // Protagonista de espaldas en el borde derecho del cuadro sobre las tablas del embarcadero (vp.x en 0,80..0,90).
            Vector3 posProtagonista = new(-0.85f, 0.05f, -59.35f);

            // Volumen de encuadre ligero para garantizar que la silueta de la protagonista cabe integra en 16:9 y 16:10.
            Transform margenProtag = MaterialesBase.Contenedor("MargenProtagonistaFinal", finalRaiz);
            margenProtag.localPosition = new Vector3(-0.65f, 1.05f, 0.45f);
            margenProtag.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(0.90f, 2.0f, 0.90f));

            var enc = finalRaiz.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(
                new[] { cuadroCartelBlanco, bolardo, extremoAgua, margenProtag },
                new Vector3(0f, 0f, 2.5f),
                6.4f,
                vistaFinal,
                44f,
                0.07f);

            AudioClip sonidoAtar = ConstruirMuelle.CargarSonidoMuelle("muelle_atar_hilo_final");
            AudioClip sonidoReflejo = ConstruirMuelle.CargarSonidoMuelle("muelle_reflejo_llega");

            var acto = finalRaiz.gameObject.AddComponent<ActoFinalMuelle>();
            acto.PrepararEstructura(
                enc, paredBlanca, hojaBlanca, pMuelle, pAgua,
                otraFig, otraEt, posProtagonista, origenOtra, destinoOtra,
                reflejoLlegada, ConstruirMuelle.AlturaAguaPreAmanecer,
                sonidoAtar, sonidoReflejo);
            return acto;
        }

        static Transform ConstruirCartelEnBlanco(
            Transform padre, Vector3 posLocal, float giroY, MaterialesBase m,
            out Transform laminaEnBlanco, out Renderer hojaBlancaRenderer)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Oscuro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;
            Material papelCartelBlanco = MaterialCartelEnBlanco();

            Transform raiz = MaterialesBase.Contenedor("Cartel en blanco", padre);
            raiz.localPosition = posLocal;
            raiz.localRotation = Quaternion.Euler(0f, giroY, 0f);

            // Misma arquitectura de pared, pilotes, marco y farol del prologo, sin sombras proyectadas sobre la lamina blanca.
            DesactivarSombras(MaterialesBase.Caja("BaseParedFinal", raiz, 0f, -0.55f, 0f, 3.6f, 1.1f, 1.4f, piedra, false).transform);
            FabricaDeModelos.Pilote(raiz, new Vector3(-1.55f, -2.55f, 0.25f), 14f, conColision: false);
            FabricaDeModelos.Pilote(raiz, new Vector3(1.55f, -2.55f, 0.25f), -22f, conColision: false);

            Transform pared = MaterialesBase.Caja("ParedIluminadaFinal", raiz, 0f, 2.0f, 0.25f, 3.4f, 4.0f, 0.35f, papelCartelBlanco, false);
            Transform marcoIzq = MaterialesBase.Caja("MarcoIzqFinal", raiz, -1.75f, 2.0f, 0.20f, 0.18f, 4.2f, 0.48f, hierro, false);
            Transform marcoDer = MaterialesBase.Caja("MarcoDerFinal", raiz, 1.75f, 2.0f, 0.20f, 0.18f, 4.2f, 0.48f, hierro, false);
            Transform alero = MaterialesBase.Caja("AleroFinal", raiz, 0f, 4.08f, -0.15f, 3.7f, 0.18f, 1.15f, hierro, false);
            Transform farolAlero = MaterialesBase.Pieza(PrimitiveType.Sphere, "FarolFinalAlero", raiz, new Vector3(0f, 3.82f, -0.45f), new Vector3(0.32f, 0.36f, 0.32f), papelCartelBlanco, false);
            Transform farolPie = FabricaDeModelos.Farol(raiz, new Vector3(-2.18f, 0f, -0.35f), 58f, conColision: false);

            // Cartel en blanco: papel vacio luminoso de grisalla (_Valor = 1), nunca impreso.
            Transform cartel = MaterialesBase.Contenedor("LaminaEnBlanco", raiz);
            cartel.localPosition = new Vector3(0f, 2.05f, 0.02f);
            Transform marcoPapel = MaterialesBase.Caja("MarcoPapelBlanco", cartel, 0f, 0f, 0f, 1.98f, 2.78f, 0.04f, m.Claro, false);
            Transform hoja = MaterialesBase.Caja("HojaBlanca", cartel, 0f, 0.02f, -0.025f, 1.80f, 2.56f, 0.02f, papelCartelBlanco, false);

            DesactivarSombras(pared, marcoIzq, marcoDer, alero, farolAlero, farolPie, marcoPapel, hoja);

            laminaEnBlanco = cartel;
            hojaBlancaRenderer = hoja.GetComponent<Renderer>();
            return raiz;
        }

        static Material MaterialCartelEnBlanco()
        {
            const string ruta = "Assets/PortSemblant/Materiales/CartelEnBlanco.mat";
            Shader s = Shader.Find("PortSemblant/Grisalla");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = s;
            mat.SetFloat("_Valor", 1.0f);
            mat.SetFloat("_Deriva", 0f);
            mat.SetFloat("_Pigmento", 3f);
            mat.SetColor("_ColorPropio", new Color(1f, 1f, 1f, 0f));
            mat.SetFloat("_SoloConColor", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void DesactivarSombras(params Transform[] piezas)
        {
            for (int i = 0; i < piezas.Length; i++)
            {
                if (!piezas[i]) continue;
                foreach (Renderer r in piezas[i].GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static Transform ConstruirOtraFigura(Transform padre, Scene escena, Vector3 posicionMundo, out FiguraEterea eterea)
        {
            GameObject prefabFigura = ConstruirFigura.Ejecutar();
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabFigura, escena);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "OtraFiguraCirculoAbierto";
            go.transform.SetParent(padre, true);
            go.transform.position = posicionMundo;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 1.24f;

            // Retira control del jugador y el hilo de tinta (evita que HiloDeTinta se alce hacia y = 0 sobre su cabeza).
            var mov = go.GetComponent<MovimientoFigura>();
            if (mov) Object.DestroyImmediate(mov);
            var cc = go.GetComponent<CharacterController>();
            if (cc) Object.DestroyImmediate(cc);
            foreach (HiloDeTinta hilo in go.GetComponentsInChildren<HiloDeTinta>(true))
                Object.DestroyImmediate(hilo.gameObject);
            foreach (MarcasDeTinta m in go.GetComponentsInChildren<MarcasDeTinta>(true))
                Object.DestroyImmediate(m.gameObject);

            eterea = go.GetComponent<FiguraEterea>();
            if (eterea)
            {
                eterea.LimpiarMancha();
                eterea.Definicion = 0.25f;
            }

            go.SetActive(false);
            return go.transform;
        }

        static void ConstruirEncuadresRegreso(Transform raiz)
        {
            Transform encuadres = MaterialesBase.Contenedor("Encuadres", raiz);

            MaterialesBase.CrearEncuadre("Encuadre Regreso: Inicio del camino", encuadres,
                new Vector3(0f, 3f, 26.0f), new Vector3(32f, 8f, 22f),
                new Vector3(0f, 0f, 26.0f),
                new Vector3(2.8f, 2.7f, 36.2f),
                new Vector3(-1.1f, 1.55f, 14.0f),
                45f, new Vector2(16f, 9f), 10);

            MaterialesBase.CrearEncuadre("Encuadre Regreso: Paseo medio", encuadres,
                new Vector3(0f, 3f, 6.0f), new Vector3(32f, 8f, 20f),
                new Vector3(0f, 0f, 6.0f),
                new Vector3(-2.7f, 2.8f, 16.5f),
                new Vector3(1.0f, 1.6f, -6.0f),
                45f, new Vector2(16f, 9f), 11);

            MaterialesBase.CrearEncuadre("Encuadre Regreso: Llegada al muelle", encuadres,
                new Vector3(0f, 3f, -15.0f), new Vector3(32f, 8f, 22f),
                new Vector3(0f, 0f, -15.0f),
                new Vector3(2.6f, 2.9f, -4.0f),
                new Vector3(-0.6f, 1.6f, -29.0f),
                45f, new Vector2(16f, 9f), 12);

            MaterialesBase.CrearEncuadre("Encuadre Regreso: Embarcadero", encuadres,
                new Vector3(0f, 3f, -36.5f), new Vector3(14f, 8f, 22f),
                new Vector3(0f, 0f, -35.0f),
                new Vector3(2.8f, 2.8f, -25.0f),
                new Vector3(-1.0f, 1.6f, -49.0f),
                45f, new Vector2(15f, 8f), 13);

            MaterialesBase.CrearEncuadre("Encuadre Regreso: Extremo del muelle", encuadres,
                new Vector3(0f, 3f, -54.0f), new Vector3(14f, 8f, 18f),
                new Vector3(0f, 0f, -55.0f),
                new Vector3(1.6f, 2.6f, -46.0f),
                new Vector3(-0.8f, 1.6f, -64.0f),
                44f, new Vector2(14f, 8f), 14);
        }
    }
}
