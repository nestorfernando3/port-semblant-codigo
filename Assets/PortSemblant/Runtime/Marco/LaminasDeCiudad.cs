using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Pone las láminas impresas y las placas de la ciudad en el idioma del jugador. Las escenas guardan la versión
    /// francesa; la española y la inglesa están en <c>Resources/Laminas/{es,en}</c> con el mismo nombre de textura.
    /// Nunca modifica los materiales del proyecto: crea una copia por material traducible e idioma y la libera al
    /// descargarse escenas o al cerrar la aplicación.
    /// </summary>
    public static class LaminasDeCiudad
    {
        static readonly int IdLamina = Shader.PropertyToID("_MainTex");

        static readonly Dictionary<(Material original, IdiomaJuego idioma), Material> copias = new();
        static readonly Dictionary<Material, Material> originales = new();
        static readonly HashSet<(string nombreTextura, IdiomaJuego idioma)> sinTraduccion = new();
        static readonly List<(Material original, IdiomaJuego idioma)> clavesMuertas = new();

        public static int CantidadCopiasActivas => copias.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Conectar()
        {
            LimpiarCopias();
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneLoaded += AlCargarEscena;
            SceneManager.sceneUnloaded -= AlDescargarEscena;
            SceneManager.sceneUnloaded += AlDescargarEscena;
            TextosDelJuego.AlCambiarIdioma -= Aplicar;
            TextosDelJuego.AlCambiarIdioma += Aplicar;
            Application.quitting -= LimpiarCopias;
            Application.quitting += LimpiarCopias;
        }

        /// <summary>Destruye todas las copias de materiales generadas en runtime y vacía la caché.</summary>
        public static void LimpiarCopias()
        {
            foreach (Material copia in copias.Values)
            {
                if (!copia) continue;
                if (Application.isPlaying) Object.Destroy(copia);
                else Object.DestroyImmediate(copia);
            }
            copias.Clear();
            originales.Clear();
            sinTraduccion.Clear();
            clavesMuertas.Clear();
        }

        /// <summary>Aplica el idioma vigente a los renderers de escena (incluidos carteles creados en runtime por un barrio).</summary>
        public static void AplicarIdiomaActual() => Aplicar(TextosDelJuego.IdiomaActual);

        /// <summary>Dibujo de <c>Resources/carpeta</c> en el idioma actual, o el común si no lleva texto.</summary>
        public static Texture2D CargarDibujo(string carpeta, string nombre)
        {
            var propio = Resources.Load<Texture2D>($"{carpeta}/{TextosDelJuego.Codigo(TextosDelJuego.IdiomaActual)}/{nombre}");
            return propio ? propio : Resources.Load<Texture2D>($"{carpeta}/{nombre}");
        }

        static void AlCargarEscena(Scene escena, LoadSceneMode _)
        {
            foreach (GameObject raiz in escena.GetRootGameObjects())
                foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
                    Traducir(r, TextosDelJuego.IdiomaActual);
        }

        static void AlDescargarEscena(Scene _) => PodarCopiasMuertas();

        static void PodarCopiasMuertas()
        {
            clavesMuertas.Clear();
            foreach (var par in copias)
            {
                if (!par.Key.original || !par.Value)
                    clavesMuertas.Add(par.Key);
            }
            for (int i = 0; i < clavesMuertas.Count; i++)
            {
                var clave = clavesMuertas[i];
                if (copias.TryGetValue(clave, out Material copia))
                {
                    if (copia)
                    {
                        originales.Remove(copia);
                        if (Application.isPlaying) Object.Destroy(copia);
                        else Object.DestroyImmediate(copia);
                    }
                    copias.Remove(clave);
                }
            }
            clavesMuertas.Clear();
        }

        static void Aplicar(IdiomaJuego idioma)
        {
            PodarCopiasMuertas();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Traducir(r, idioma);
        }

        static void Traducir(Renderer r, IdiomaJuego idioma)
        {
            Material[] materiales = r.sharedMaterials;
            bool cambia = false;
            for (int i = 0; i < materiales.Length; i++)
            {
                Material actual = materiales[i];
                if (!actual) continue;
                Material original = originales.TryGetValue(actual, out Material o) ? o : actual;
                Material traducido = EnIdioma(original, idioma);
                if (traducido == actual) continue;
                materiales[i] = traducido;
                cambia = true;
            }
            if (cambia) r.sharedMaterials = materiales;
        }

        static Material EnIdioma(Material original, IdiomaJuego idioma)
        {
            if (idioma == IdiomaJuego.Frances || !original) return original;
            if (copias.TryGetValue((original, idioma), out Material copia) && copia) return copia;

            Texture lamina = original.HasProperty(IdLamina) ? original.GetTexture(IdLamina) : null;
            if (!lamina || string.IsNullOrEmpty(lamina.name)) return original;

            var claveTex = (lamina.name, idioma);
            if (sinTraduccion.Contains(claveTex)) return original;

            Texture2D traducida = Resources.Load<Texture2D>($"Laminas/{TextosDelJuego.Codigo(idioma)}/{lamina.name}");
            if (!traducida)
            {
                sinTraduccion.Add(claveTex);
                return original;
            }

            copia = new Material(original) { name = original.name, hideFlags = HideFlags.DontSave };
            copia.SetTexture(IdLamina, traducida);
            originales[copia] = original;
            copias[(original, idioma)] = copia;
            return copia;
        }
    }
}
