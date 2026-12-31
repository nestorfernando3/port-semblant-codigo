using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Compila la aplicación de medida en <c>Builds/Medida/Port-Semblant.app</c> activando de forma temporal
    /// <c>enableFrameTimingStats</c> para que <see cref="FrameTimingManager"/> mida CPU y GPU en compilación normal,
    /// y restaura el ajuste y <c>ProjectSettings/ProjectSettings.asset</c> pase lo que pase.
    /// </summary>
    public static class CompilarMedida
    {
        public const string RutaDestinoPorDefecto = "Builds/Medida/Port-Semblant.app";
        const string RutaProjectSettingsRelativa = "ProjectSettings/ProjectSettings.asset";
        const string PropiedadFrameTiming = "enableFrameTimingStats";

        [MenuItem("Port-Semblant/Compilar para medida (Mac)")]
        public static void Mac() => CompilarEn(RutaDestinoPorDefecto);

        public static void CompilarEn(string rutaApp)
        {
            if (string.IsNullOrWhiteSpace(rutaApp))
                throw new ArgumentException("La ruta de destino no puede estar vacía.", nameof(rutaApp));

            string carpeta = Path.GetDirectoryName(rutaApp);
            if (!string.IsNullOrEmpty(carpeta))
                Directory.CreateDirectory(carpeta);

            EjecutarConFrameTimingTemporal(() =>
            {
                if (!File.Exists(ConstruirIcono.RutaIcono))
                    ConstruirIcono.Aplicar();
                Compilar.IncluirShadersBuscadosPorNombre();

                BuildReport informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(e => e.enabled).Select(e => e.path).ToArray(),
                    locationPathName = rutaApp,
                    target = BuildTarget.StandaloneOSX,
                    options = BuildOptions.None,
                });
                if (informe.summary.result != BuildResult.Succeeded)
                    throw new Exception($"Compilación de medida fallida: {informe.summary.totalErrors} errores.");
            });
        }

        /// <summary>
        /// Activa <c>enableFrameTimingStats</c> solo durante <paramref name="accion"/> y restaura el estado previo
        /// en memoria y en disco aunque se lance una excepción.
        /// </summary>
        public static void EjecutarConFrameTimingTemporal(Action accion)
        {
            if (accion == null) throw new ArgumentNullException(nameof(accion));

            string rutaSettings = Path.GetFullPath(RutaProjectSettingsRelativa);
            byte[] respaldoDisk = File.Exists(rutaSettings) ? File.ReadAllBytes(rutaSettings) : null;
            bool previo = LeerFrameTimingStats();

            try
            {
                FijarFrameTimingStats(true);
                accion();
            }
            finally
            {
                FijarFrameTimingStats(previo);
                if (respaldoDisk != null && File.Exists(rutaSettings))
                {
                    byte[] actualDisk = File.ReadAllBytes(rutaSettings);
                    if (!BytesIguales(respaldoDisk, actualDisk))
                        File.WriteAllBytes(rutaSettings, respaldoDisk);
                }
            }
        }

        public static bool LeerFrameTimingStats()
        {
            PlayerSettings ps = Resources.FindObjectsOfTypeAll<PlayerSettings>().FirstOrDefault();
            if (!ps) return false;
            var so = new SerializedObject(ps);
            SerializedProperty prop = so.FindProperty(PropiedadFrameTiming);
            return prop != null && prop.boolValue;
        }

        static void FijarFrameTimingStats(bool activo)
        {
            PlayerSettings ps = Resources.FindObjectsOfTypeAll<PlayerSettings>().FirstOrDefault();
            if (!ps) return;
            var so = new SerializedObject(ps);
            SerializedProperty prop = so.FindProperty(PropiedadFrameTiming);
            if (prop == null)
                throw new InvalidOperationException($"No se encontró la propiedad '{PropiedadFrameTiming}' en PlayerSettings.");
            prop.boolValue = activo;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool BytesIguales(byte[] a, byte[] b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }
    }
}
