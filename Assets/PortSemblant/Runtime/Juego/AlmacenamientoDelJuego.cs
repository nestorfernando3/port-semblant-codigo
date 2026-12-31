using System;
using System.IO;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Punto único de resolución de la carpeta de guardado de Port-Semblant
    /// (<c>progreso-port-semblant.json</c>, <c>primer-cuadro-port-semblant.jpg</c> y <c>opciones-port-semblant.json</c>).
    /// En la aplicación normal apunta siempre a <see cref="Application.persistentDataPath"/>.
    /// Las pruebas, películas y <c>-ps-medir</c> fijan aquí una carpeta temporal antes de que arranque el gestor
    /// para no leer, escribir ni borrar nunca la carpeta real de quien juega.
    /// </summary>
    public static class AlmacenamientoDelJuego
    {
        static string carpetaTemporal;

        public static event Action AlCambiarCarpeta;

        /// <summary>Carpeta real de guardado del sistema para la aplicación normal.</summary>
        public static string CarpetaReal => Application.persistentDataPath;

        /// <summary>Verdadero cuando progreso, primer cuadro y opciones están aislados en una carpeta temporal.</summary>
        public static bool EstaAislado => !string.IsNullOrWhiteSpace(carpetaTemporal);

        /// <summary>Carpeta activa usada por <see cref="ProgresoDePartida"/> y <see cref="PortSemblant.Marco.AlmacenDeOpciones"/>.</summary>
        public static string CarpetaActiva => EstaAislado ? carpetaTemporal : CarpetaReal;

        const string IdentificadorActual = "com.portsemblant.juego";
        const string IdentificadorDeLaPrimeraEntrega = "com.portsemblant.piloto40b";
        const string ArchivoDeProgreso = "progreso-port-semblant.json";
        static readonly string[] ArchivosDeQuienJuega =
        {
            "primer-cuadro-port-semblant.jpg", "opciones-port-semblant.json", ArchivoDeProgreso,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RecuperarPartidaDeLaPrimeraEntrega()
        {
            if (Application.isEditor) return;
            string real = NormalizarRuta(CarpetaReal);
            if (Path.GetFileName(real) != IdentificadorActual) return;
            RecuperarPartidaAnterior(Path.Combine(Path.GetDirectoryName(real) ?? string.Empty, IdentificadorDeLaPrimeraEntrega), real);
        }

        /// <summary>
        /// La entrega 1.0.0 guardaba en otra carpeta. Si aquí todavía no hay partida, copia la suya.
        /// Nunca sobrescribe ni borra: cada archivo que ya exista en <paramref name="destino"/> se conserva.
        /// </summary>
        public static bool RecuperarPartidaAnterior(string origen, string destino)
        {
            try
            {
                if (!File.Exists(Path.Combine(origen, ArchivoDeProgreso))) return false;
                if (File.Exists(Path.Combine(destino, ArchivoDeProgreso))) return false;
                Directory.CreateDirectory(destino);
                foreach (string nombre in ArchivosDeQuienJuega)
                {
                    string desde = Path.Combine(origen, nombre), hasta = Path.Combine(destino, nombre);
                    if (File.Exists(desde) && !File.Exists(hasta)) File.Copy(desde, hasta);
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo recuperar la partida anterior: " + e.Message);
                return false;
            }
        }

        /// <summary>Fija una carpeta temporal ya elegida como punto único de guardado.</summary>
        public static string FijarCarpetaTemporal(string rutaCarpeta)
        {
            if (string.IsNullOrWhiteSpace(rutaCarpeta))
                throw new ArgumentException("La carpeta temporal no puede estar vacía.", nameof(rutaCarpeta));

            string normalizada = NormalizarRuta(rutaCarpeta);
            if (EsRutaEnCarpetaReal(normalizada))
                throw new InvalidOperationException("La carpeta temporal de aislamiento no puede coincidir con la carpeta real ni estar dentro de ella.");

            Directory.CreateDirectory(normalizada);
            carpetaTemporal = normalizada;
            AlCambiarCarpeta?.Invoke();
            return carpetaTemporal;
        }

        /// <summary>Crea una carpeta temporal nueva bajo <see cref="Path.GetTempPath"/> y la fija como carpeta activa.</summary>
        public static string ActivarCarpetaTemporal(string prefijo = "port-semblant-aislado")
        {
            string limpio = string.IsNullOrWhiteSpace(prefijo) ? "port-semblant-aislado" : prefijo.Trim();
            string carpeta = Path.Combine(Path.GetTempPath(), $"{limpio}-{Guid.NewGuid():N}");
            return FijarCarpetaTemporal(carpeta);
        }

        /// <summary>Restaura la carpeta real y, si se solicita, borra la carpeta temporal que estaba activa.</summary>
        public static void Restablecer(bool borrarTemporal = false)
        {
            string anterior = carpetaTemporal;
            carpetaTemporal = null;
            AlCambiarCarpeta?.Invoke();

            if (borrarTemporal)
                BorrarCarpetaTemporal(anterior);
        }

        /// <summary>Comprueba si una ruta de archivo o carpeta coincide con la carpeta real de quien juega o cae dentro de ella.</summary>
        public static bool EsRutaEnCarpetaReal(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta)) return false;
            string real = NormalizarRuta(CarpetaReal);
            if (string.IsNullOrWhiteSpace(real)) return false;
            string objetivo = NormalizarRuta(ruta);
            if (string.Equals(objetivo, real, ComparacionRutas)) return true;

            string prefijo = real.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? real
                : real + Path.DirectorySeparatorChar;
            return objetivo.StartsWith(prefijo, ComparacionRutas);
        }

        /// <summary>Borra de forma segura una carpeta temporal, verificando antes que no pertenece a la carpeta real.</summary>
        public static void BorrarCarpetaTemporal(string rutaCarpeta)
        {
            if (string.IsNullOrWhiteSpace(rutaCarpeta) || EsRutaEnCarpetaReal(rutaCarpeta)) return;
            if (!Directory.Exists(rutaCarpeta)) return;

            try
            {
                Directory.Delete(rutaCarpeta, recursive: true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo borrar la carpeta temporal de aislamiento: " + e.Message);
            }
        }

        static StringComparison ComparacionRutas =>
            Application.platform is RuntimePlatform.WindowsEditor or RuntimePlatform.WindowsPlayer
                or RuntimePlatform.OSXEditor or RuntimePlatform.OSXPlayer
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

        static string NormalizarRuta(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta)) return string.Empty;
            try
            {
                return Path.GetFullPath(ruta).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch
            {
                return ruta.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
        }
    }
}
