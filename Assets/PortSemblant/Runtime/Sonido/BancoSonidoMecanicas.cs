using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Resuelve y carga bajo demanda desde <c>Resources/Sonido/</c> los 4 sonidos propios de las
    /// acciones nuevas de la línea (beber, enmarcar, invitar, soltar) y los 4 sonidos de la Silueta
    /// por barrio (2 a 5).
    /// </summary>
    public static class BancoSonidoMecanicas
    {
        public const string CarpetaAssets = "Assets/PortSemblant/Sonido/Resources/Sonido/";

        static readonly Dictionary<string, AudioClip> cache = new();
        static bool regresoCacheInicializado;
        static bool regresoActivoCache;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarAlArrancar()
        {
            cache.Clear();
            if (regresoCacheInicializado)
            {
                SceneManager.sceneLoaded -= AlCargarEscena;
                SceneManager.sceneUnloaded -= AlDescargarEscena;
                regresoCacheInicializado = false;
            }
            regresoActivoCache = false;
        }

        static void AlCargarEscena(Scene escena, LoadSceneMode _)
        {
            if (escena.name == "Regreso") regresoActivoCache = true;
        }

        static void AlDescargarEscena(Scene escena)
        {
            if (escena.name == "Regreso") regresoActivoCache = false;
        }

        public static void LimpiarCache() => cache.Clear();

        public static string RutaRecurso(AccionLineaSonido accion) => accion switch
        {
            AccionLineaSonido.Beber => "Sonido/Mecanicas/linea_beber",
            AccionLineaSonido.Enmarcar => "Sonido/Mecanicas/linea_enmarcar",
            AccionLineaSonido.Invitar => "Sonido/Mecanicas/linea_invitar",
            AccionLineaSonido.Soltar => "Sonido/Mecanicas/linea_soltar",
            _ => string.Empty,
        };

        public static string RutaRecurso(ModoSiluetaSonido modo) => modo switch
        {
            ModoSiluetaSonido.HuellasAlmacenes => "Sonido/Silueta/silueta_m2_huellas",
            ModoSiluetaSonido.RecortePasaje => "Sonido/Silueta/silueta_m3_recorte",
            ModoSiluetaSonido.FirmasCiudadAlta => "Sonido/Silueta/silueta_m4_firmas",
            ModoSiluetaSonido.EcoBarrioViejo => "Sonido/Silueta/silueta_m5_eco",
            _ => string.Empty,
        };

        public static string RutaAsset(AccionLineaSonido accion)
        {
            string rel = RutaRecurso(accion);
            return string.IsNullOrEmpty(rel)
                ? string.Empty
                : "Assets/PortSemblant/Sonido/Resources/" + rel + ".wav";
        }

        public static string RutaAsset(ModoSiluetaSonido modo)
        {
            string rel = RutaRecurso(modo);
            return string.IsNullOrEmpty(rel)
                ? string.Empty
                : "Assets/PortSemblant/Sonido/Resources/" + rel + ".wav";
        }

        public static AudioClip Cargar(AccionLineaSonido accion) => CargarRuta(RutaRecurso(accion));

        public static AudioClip Cargar(ModoSiluetaSonido modo) => CargarRuta(RutaRecurso(modo));

        public static bool AccionLineaParaMundo(int ordenMundo, out AccionLineaSonido accion)
        {
            switch (ordenMundo)
            {
                case 2: accion = AccionLineaSonido.Beber; return true;
                case 3: accion = AccionLineaSonido.Enmarcar; return true;
                case 4: accion = AccionLineaSonido.Invitar; return true;
                case 5: accion = AccionLineaSonido.Soltar; return true;
                default: accion = AccionLineaSonido.Beber; return false;
            }
        }

        /// <summary>
        /// Devuelve el modo sonoro de la Silueta para los barrios 2 a 5.
        /// En Mercado (1) sigue aplazada y en Regreso (6) nunca existe simulacro ni Silueta.
        /// </summary>
        public static bool ModoSiluetaParaMundo(int ordenMundo, out ModoSiluetaSonido modo)
        {
            switch (ordenMundo)
            {
                case 2: modo = ModoSiluetaSonido.HuellasAlmacenes; return true;
                case 3: modo = ModoSiluetaSonido.RecortePasaje; return true;
                case 4: modo = ModoSiluetaSonido.FirmasCiudadAlta; return true;
                case 5: modo = ModoSiluetaSonido.EcoBarrioViejo; return true;
                default: modo = ModoSiluetaSonido.HuellasAlmacenes; return false;
            }
        }

        /// <summary>True cuando la escena Regreso está cargada (prohíbe emitir sonido o aviso de Silueta).</summary>
        public static bool EsEscenaRegresoActiva()
        {
            if (!Application.isPlaying)
            {
                Scene regreso = SceneManager.GetSceneByName("Regreso");
                return regreso.IsValid() && regreso.isLoaded;
            }
            if (!regresoCacheInicializado)
            {
                regresoCacheInicializado = true;
                SceneManager.sceneLoaded += AlCargarEscena;
                SceneManager.sceneUnloaded += AlDescargarEscena;
                Scene regreso = SceneManager.GetSceneByName("Regreso");
                regresoActivoCache = regreso.IsValid() && regreso.isLoaded;
            }
            return regresoActivoCache;
        }

        static AudioClip CargarRuta(string rutaRecurso)
        {
            if (string.IsNullOrEmpty(rutaRecurso)) return null;
            if (cache.TryGetValue(rutaRecurso, out AudioClip guardado) && guardado)
            {
                MemoriaSonido.AsegurarCargado(guardado);
                return guardado;
            }

            AudioClip clip = Resources.Load<AudioClip>(rutaRecurso);
            if (clip)
            {
                cache[rutaRecurso] = clip;
                MemoriaSonido.AsegurarCargado(clip);
            }
            return clip;
        }
    }
}
