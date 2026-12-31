using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Constructor idempotente de las cuatro azoteas que conservan el color:
    /// dos en Mercado (sábana entre dos y trenzar el pelo), una en Almacenes (cocinar y probar
    /// de la misma cuchara) y una en Barrio Viejo (afinar un instrumento de noche).
    /// Se aplica sobre escenas ya construidas mediante <see cref="AplicarA(Scene)"/> sin modificar
    /// los constructores de otros equipos ni nada de la calle.
    /// </summary>
    public static partial class ConstruirAzoteas
    {
        public const string NombreRaiz = "Azoteas del barrio";
        public const string CarpetaModelos = "Assets/PortSemblant/Modelos/Azoteas/";
        public const string CarpetaMateriales = CarpetaModelos + "Materiales/";
        public const string CarpetaMallas = CarpetaModelos + "Mallas/";
        public const string CarpetaSonido = "Assets/PortSemblant/Sonido/Azoteas/";

        /// <summary>
        /// Aplica las azoteas correspondientes a <paramref name="escena"/> si es Mercado, Almacenes o BarrioViejo.
        /// Idempotente: borra cualquier montaje previo de <see cref="NombreRaiz"/> antes de reconstruir.
        /// Localiza cada edificio de apoyo por nombre y falla con un mensaje claro si falta.
        /// </summary>
        public static void AplicarA(Scene escena)
        {
            if (!escena.IsValid() || !escena.isLoaded)
                throw new InvalidOperationException("[ConstruirAzoteas] La escena debe estar cargada antes de aplicar azoteas.");

            EliminarMontajePrevio(escena);

            string nombre = escena.name;
            if (nombre != "Mercado" && nombre != "Almacenes" && nombre != "BarrioViejo")
                return;

            PrepararRecursosAzoteas();

            var raizGo = new GameObject(NombreRaiz);
            SceneManager.MoveGameObjectToScene(raizGo, escena);
            Transform raiz = raizGo.transform;

            switch (nombre)
            {
                case "Mercado":
                    ConstruirAzoteaMercadoSabana(escena, raiz);
                    ConstruirAzoteaMercadoTrenzar(escena, raiz);
                    break;
                case "Almacenes":
                    ConstruirAzoteaAlmacenesCocinar(escena, raiz);
                    break;
                case "BarrioViejo":
                    ConstruirAzoteaBarrioViejoAfinar(escena, raiz);
                    break;
            }

            OptimizadorEscenas46.AplicarHigieneDeEscena(escena);
            EditorSceneManager.MarkSceneDirty(escena);
        }

        /// <summary>
        /// Modo rápido: importa modelos y sonidos de azoteas y aplica únicamente sobre Mercado, Almacenes y BarrioViejo,
        /// sin reconstruir Base, Muelle, Pasaje, CiudadAlta ni Regreso.
        /// </summary>
        [MenuItem("Port-Semblant/Reconstruir solo azoteas")]
        public static void ReconstruirSoloAzoteas()
        {
            AssetDatabase.Refresh();
            PrepararRecursosAzoteas();

            string[] escenasObjetivo = { "Mercado", "Almacenes", "BarrioViejo" };
            foreach (string nombre in escenasObjetivo)
            {
                string ruta = MaterialesBase.CarpetaEscenas + nombre + ".unity";
                Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
                AplicarA(escena);
                if (!EditorSceneManager.SaveScene(escena, ruta))
                    throw new InvalidOperationException($"[ConstruirAzoteas] No se pudo guardar la escena '{ruta}'.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Azoteas reconstruidas y guardadas en Mercado, Almacenes y BarrioViejo.");
        }

        static void EliminarMontajePrevio(Scene escena)
        {
            foreach (GameObject go in escena.GetRootGameObjects())
            {
                if (go && go.name == NombreRaiz)
                    Object.DestroyImmediate(go);
            }
        }

        /// <summary>
        /// Busca un edificio de apoyo existente por nombre en la escena; falla con mensaje claro si falta.
        /// </summary>
        static Transform BuscarEdificioSoporte(Scene escena, string nombreEdificio)
        {
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                if (!raiz || raiz.name == NombreRaiz) continue;
                foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    if (t && t.name == nombreEdificio)
                        return t;
                }
            }

            throw new InvalidOperationException(
                $"[ConstruirAzoteas] No se encontró el edificio de apoyo '{nombreEdificio}' en la escena '{escena.name}'. " +
                "Comprueba si el nombre del cuerpo cambió al integrar otros barrios.");
        }
    }
}
