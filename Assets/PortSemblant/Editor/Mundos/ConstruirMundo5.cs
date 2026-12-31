using System.Collections.Generic;
using PortSemblant.Datos;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Constructor del Mundo 5: Barrio Viejo (Dudar · Noche · Óleo con Grisalla_Empaste).
    /// La luz y la variante de grisalla se configuran declarativamente en <see cref="DatosDeMundo.luz"/>,
    /// sin luz direccional ni componente Grisalla propios en la escena.
    /// </summary>
    public sealed partial class ConstruirMundo5 : IConstructorDeMundo
    {
        public const string IdMundo5 = "mundo-5";
        public const string EscenaMundo5 = "BarrioViejo";
        public const string CarpetaDatos = "Assets/PortSemblant/Datos/Mundo5/";
        public const string CarpetaModelosM5 = "Assets/PortSemblant/Modelos/Mundo5/";
        public const string CarpetaPrefabsM5 = CarpetaModelosM5 + "Prefabs/";
        public const string CarpetaMaterialesM5 = CarpetaModelosM5 + "Materiales/";
        public const string CarpetaMallasM5 = CarpetaModelosM5 + "Mallas/";
        public const string CarpetaTexturasM5 = CarpetaModelosM5 + "Texturas/";
        public const string CarpetaSonidoCasaM5 = "Assets/PortSemblant/Sonido/CasaMundo5/";

        // Llegada en el mirador alto al inicio de la calle nocturna que desciende hacia el barrio y el mar.
        public static readonly Vector3 PosicionEntradaBarrio = new(0f, 2.05f, 6.0f);

        public int Orden => 5;
        public string NombreEscena => EscenaMundo5;

        /// <summary>
        /// Reconstruye únicamente la escena BarrioViejo (con sus prefabs, texturas, personajes y sonido)
        /// sin tocar Base, Regreso ni el resto de mundos.
        /// </summary>
        [MenuItem("Port-Semblant/Reconstruir solo Barrio Viejo")]
        public static void ReconstruirSoloBarrioViejo()
        {
            AssetDatabase.Refresh();
            ConfigurarImportacionSonidoCasaM5();
            var constructor = new ConstruirMundo5();
            var m = new MaterialesBase();
            constructor.Construir(m);

            Scene escena = SceneManager.GetActiveScene();
            int signosConSonido = ConstruirSonidoMundos.MontarMundoEnEscena(escena);
            ConstruirAzoteas.AplicarA(escena);
            MaterialesBase.GuardarEscena(escena, EscenaMundo5);
            Debug.Log($"[Port-Semblant] Solo BarrioViejo reconstruido ({signosConSonido} signos con sonido).");
        }

        public DatosDeMundo Construir(MaterialesBase m)
        {
            ConfigurarImportacionSonidoCasaM5();
            PrepararPrefabsMundo5();
            ConstruirPersonajesMundo5.Ejecutar();
            OptimizadorEscenas46.OptimizarPrefabsDePersonajes("Assets/PortSemblant/Personajes/Mundo5");
            PrepararMallasDibujosM5();
            var datos = ConstruirDatos();

            Scene escena = MaterialesBase.NuevaEscena();
            Transform raiz = new GameObject("Barrio Viejo").transform;

            ConstruirTerrenoYCallesCurvas(raiz, m);
            ConstruirCartelFachadaYNombrar(raiz, m);

            // 1. Umbral: fachada copiada de una postal que copia otra postal (Dudar + Rastrear).
            ConstruirUmbralFachada(raiz, datos.umbral, m);

            // 2. Desarrollo: folleto del carnaval; música parada en la tarima y cada cual improvisa (Dudar + Desmontar).
            ConstruirDesarrolloCarnaval(raiz, datos.carnaval, m);

            // 3. Relectura opcional: la postal del Pasaje en el taller nocturno de la vendedora (Dudar + origen mundo-3).
            ConstruirRelecturaPostal(raiz, datos.relectura, m);

            // 4. Clave: la casa de la postal por fuera y por dentro, dos usos y dos paletas luminosas al óleo (Dudar).
            ConstruirCasaPostalClave(raiz, datos.clave, m);

            // 5. Salida hacia el regreso al muelle y mirador final sobre el mar nocturno.
            ConstruirSalidaRegreso(raiz, m);

            // 6. Encuadres compuestos: llegada, bajada, curva, umbral y su costado de tramoya, carnaval, relectura, casa y salida.
            ConstruirEncuadresBarrio(raiz);

            // 7. Sustituye los volúmenes provisionales de los diez habitantes por sus figuras articuladas.
            var montadosM5 = ConstruirPersonajesMundo5.MontarMundo5();
            var portadorCesta = montadosM5.Find(c => c && c.IdPersona == "vecina-ya-vivia-aqui");
            ConstruirCestaRemendada.MontarEnHabitanteDeBarrio(
                portadorCesta ? portadorCesta.transform : null,
                PortSemblant.Continuidad.EstadoCestaRemendada.ConRemiendoExtra, 5405);

            // 8. Monta el juego callejero del Barrio Viejo («La que me copia») con sus materiales y sonidos.
            ConstruirJuegoBarrioViejo(raiz, m);

            // 9. Combina los 28 brochazos cálidos a ras de suelo en cuatro bandas en Z (conservando todos los CharcoLuz_*).
            CombinarBrochazosBarrioViejo(raiz);

            MaterialesBase.GuardarEscena(escena, NombreEscena);
            return datos.mundo;
        }

        static void CombinarBrochazosBarrioViejo(Transform raiz)
        {
            var brochazos = new List<MeshFilter>(32);
            foreach (MeshFilter mf in raiz.GetComponentsInChildren<MeshFilter>(false))
            {
                if (!mf || !mf.name.StartsWith("BrochazoCalido_")) continue;
                brochazos.Add(mf);
            }
            if (brochazos.Count < 2) return;

            Transform contenedor = MaterialesBase.Contenedor("Lotes_BrochazosM5", raiz);
            OptimizadorEscenas46.CombinarPorZonas(
                "BarrioViejo",
                "BrochazosM5",
                raiz,
                brochazos,
                mf =>
                {
                    Vector3 p = mf.transform.position;
                    if (p.y > 0.5f) return "Alto";
                    if (p.z < 45f) return "Z0";
                    if (p.z < 85f) return "Z1";
                    if (p.z < 120f) return "Z2";
                    return "Z3";
                },
                contenedorLotes: contenedor,
                limpiarSobrantes: true,
                limpiarContenedoresVacios: false);
        }

        static void ConstruirJuegoBarrioViejo(Transform raiz, MaterialesBase m)
        {
            var go = new GameObject("JuegoDelBarrioViejo");
            go.transform.SetParent(raiz, false);

            var esceno = go.AddComponent<PortSemblant.Mundos.EscenografiaJuegoBarrioViejo>();
            esceno.PrepararMateriales(
                papel: m.Papel,
                claro: m.Claro,
                medio: m.Medio,
                tinta: m.Tinta,
                luzFiesta: MaterialM5("luz_fiesta"),
                impCarmin: m.Impreso,
                impMostaza: m.ImpresoClaro,
                impCrema: m.ImpresoBlanco,
                impNegro: m.ImpresoNegro,
                lamDanse: MaterialesBase.MaterialLamina("danse"),
                lamPassage: MaterialesBase.MaterialLamina("passage"),
                lamCarteMaison: MaterialesBase.MaterialLamina("carte_maison"),
                lamMaison: MaterialesBase.MaterialLamina("maison"));

            var juego = go.AddComponent<PortSemblant.Mundos.JuegoDelBarrioViejo>();
            juego.PrepararEnEditor(
                escenaVisual: esceno,
                soltar: CargarSonidoCasaM5("casa_gesto_soltar"),
                papel: CargarSonidoCasaM5("casa_papel_pegar"),
                tambor: CargarSonidoCasaM5("casa_gesto_var_0"),
                choque: CargarSonidoCasaM5("casa_silla_arrimar"),
                patioAbre: CargarSonidoCasaM5("casa_puerta_abrir"),
                respuesta: CargarSonidoCasaM5("casa_gesto_var_2"));
        }

        static void ConfigurarImportacionSonidoCasaM5()
        {
            string carpeta = CarpetaSonidoCasaM5.TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(carpeta))
                AssetDatabase.Refresh();
            if (!AssetDatabase.IsValidFolder(carpeta)) return;

            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { carpeta });
            foreach (string guid in guids)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(ruta) is not AudioImporter imp) continue;
                if (ImportadorDePeso43.TryObtenerPerfilAudio(ruta, out ImportadorDePeso43.PerfilAudio perfil)
                    && ImportadorDePeso43.AplicarPerfilAudio(imp, perfil))
                    imp.SaveAndReimport();
            }
        }
    }
}
