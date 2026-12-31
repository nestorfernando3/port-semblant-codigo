using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Política reproducible de importación de recursos de Port-Semblant (equipo 43).
    /// Aplica compresión, tamaño máximo, mipmaps, escalado NPOT y Read/Write según el uso
    /// real de cada textura, evitando bandas en papel, pigmento, óleo, máscaras y láminas.
    /// </summary>
    public sealed class ImportadorDePeso43 : AssetPostprocessor
    {
        public readonly struct PerfilTextura
        {
            public readonly string Categoria;
            public readonly TextureImporterCompression Compresion;
            public readonly TextureImporterNPOTScale EscalaNpot;
            public readonly int TamanoMaximo;
            public readonly bool Mipmaps;
            public readonly bool ForzarFiltroYEnvolturaUi;
            public readonly FilterMode Filtro;
            public readonly TextureWrapMode Envoltura;
            public readonly int Aniso;

            public PerfilTextura(
                string categoria,
                TextureImporterCompression compresion,
                TextureImporterNPOTScale escalaNpot,
                int tamanoMaximo,
                bool mipmaps,
                bool forzarFiltroYEnvolturaUi = false,
                FilterMode filtro = FilterMode.Bilinear,
                TextureWrapMode envoltura = TextureWrapMode.Clamp,
                int aniso = 1)
            {
                Categoria = categoria;
                Compresion = compresion;
                EscalaNpot = escalaNpot;
                TamanoMaximo = tamanoMaximo;
                Mipmaps = mipmaps;
                ForzarFiltroYEnvolturaUi = forzarFiltroYEnvolturaUi;
                Filtro = filtro;
                Envoltura = envoltura;
                Aniso = aniso;
            }
        }

        // Rutas de texturas importadas que algún código necesite leer en CPU (GetPixel/GetPixels).
        static readonly HashSet<string> TexturasLeidasPorCodigo = new(StringComparer.OrdinalIgnoreCase);

        public readonly struct PerfilModelo
        {
            public readonly string Categoria;
            public readonly ModelImporterMeshCompression Compresion;
            public readonly bool QuitarTangentes;
            public readonly bool OptimizarMalla;

            public PerfilModelo(
                string categoria,
                ModelImporterMeshCompression compresion,
                bool quitarTangentes = true,
                bool optimizarMalla = true)
            {
                Categoria = categoria;
                Compresion = compresion;
                QuitarTangentes = quitarTangentes;
                OptimizarMalla = optimizarMalla;
            }
        }

        public static bool TryObtenerPerfilModelo(string ruta, out PerfilModelo perfil)
        {
            perfil = default;
            if (string.IsNullOrEmpty(ruta)) return false;
            string r = ruta.Replace('\\', '/');
            if (!r.StartsWith("Assets/PortSemblant/", StringComparison.Ordinal)) return false;
            string ext = Path.GetExtension(r);
            if (!ext.Equals(".fbx", StringComparison.OrdinalIgnoreCase)
                && !ext.Equals(".obj", StringComparison.OrdinalIgnoreCase))
                return false;

            // Personajes articulados (SkinnedMeshRenderer): compresión Low (16 bits efectivos, <0,03 mm)
            // para evitar cualquier grieta en piel o articulaciones; se conserva isReadable (leído en runtime).
            if (r.StartsWith("Assets/PortSemblant/Personajes/", StringComparison.Ordinal))
            {
                perfil = new PerfilModelo("Personajes", ModelImporterMeshCompression.Low);
                return true;
            }

            // Máscaras y modelos rígidos de arquitectura y utilería: compresión Medium sin tangentes.
            if (r.StartsWith("Assets/PortSemblant/Mascaras/", StringComparison.Ordinal))
            {
                perfil = new PerfilModelo("Mascaras", ModelImporterMeshCompression.Medium);
                return true;
            }

            if (r.StartsWith("Assets/PortSemblant/Modelos/", StringComparison.Ordinal))
            {
                perfil = new PerfilModelo("Modelos", ModelImporterMeshCompression.Medium);
                return true;
            }

            perfil = new PerfilModelo("ModelosGeneral", ModelImporterMeshCompression.Low);
            return true;
        }

        void OnPreprocessModel()
        {
            var imp = assetImporter as ModelImporter;
            if (!imp) return;
            if (!TryObtenerPerfilModelo(assetPath, out PerfilModelo perfil)) return;
            AplicarPerfilModelo(imp, perfil);
        }

        public static bool AplicarPerfilModelo(ModelImporter imp, PerfilModelo perfil)
        {
            bool cambia = false;
            if (imp.meshCompression != perfil.Compresion)
            {
                imp.meshCompression = perfil.Compresion;
                cambia = true;
            }
            if (perfil.QuitarTangentes && imp.importTangents != ModelImporterTangents.None)
            {
                imp.importTangents = ModelImporterTangents.None;
                cambia = true;
            }
            if (imp.importCameras)
            {
                imp.importCameras = false;
                cambia = true;
            }
            if (imp.importLights)
            {
                imp.importLights = false;
                cambia = true;
            }
            if (perfil.OptimizarMalla && imp.meshOptimizationFlags != MeshOptimizationFlags.Everything)
            {
                imp.meshOptimizationFlags = MeshOptimizationFlags.Everything;
                cambia = true;
            }
            return cambia;
        }

        [MenuItem("Port-Semblant/Optimización 43/Reimportar modelos FBX con compresión")]
        public static void ReimportarModelos()
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/PortSemblant" });
            int revisados = 0;
            int actualizados = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string ruta = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(ruta)) continue;
                    var imp = AssetImporter.GetAtPath(ruta) as ModelImporter;
                    if (!imp) continue;
                    if (!TryObtenerPerfilModelo(ruta, out PerfilModelo perfil)) continue;

                    revisados++;
                    if (AplicarPerfilModelo(imp, perfil))
                    {
                        imp.SaveAndReimport();
                        actualizados++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
            }

            Debug.Log($"[Port-Semblant][43] Modelos FBX revisados: {revisados}, reimportados: {actualizados}.");
        }

        public readonly struct PerfilAudio
        {
            public readonly string Categoria;
            public readonly bool ForzarMono;
            public readonly AudioClipLoadType TipoCarga;
            public readonly AudioCompressionFormat Formato;
            public readonly float Calidad;
            public readonly AudioSampleRateSetting ModoFrecuencia;
            public readonly bool Precargar;
            public readonly bool CargarEnFondo;

            public PerfilAudio(
                string categoria,
                bool forzarMono,
                AudioClipLoadType tipoCarga,
                AudioCompressionFormat formato,
                float calidad,
                AudioSampleRateSetting modoFrecuencia,
                bool precargar,
                bool cargarEnFondo = false)
            {
                Categoria = categoria;
                ForzarMono = forzarMono;
                TipoCarga = tipoCarga;
                Formato = formato;
                Calidad = calidad;
                ModoFrecuencia = modoFrecuencia;
                Precargar = precargar;
                CargarEnFondo = cargarEnFondo;
            }
        }

        public static bool TryObtenerPerfilAudio(string ruta, out PerfilAudio perfil)
        {
            perfil = default;
            if (string.IsNullOrEmpty(ruta)) return false;
            string r = ruta.Replace('\\', '/');
            if (!r.StartsWith("Assets/PortSemblant/", StringComparison.Ordinal)) return false;

            string ext = Path.GetExtension(r);
            if (!ext.Equals(".wav", StringComparison.OrdinalIgnoreCase)
                && !ext.Equals(".ogg", StringComparison.OrdinalIgnoreCase))
                return false;

            // 1. Música aprobada (.ogg): se mantiene intacta (estéreo, Streaming, Vorbis q=0,80).
            if (r.StartsWith("Assets/PortSemblant/Musica/", StringComparison.Ordinal))
            {
                perfil = new PerfilAudio(
                    "MusicaAprobada",
                    forzarMono: false,
                    tipoCarga: AudioClipLoadType.Streaming,
                    formato: AudioCompressionFormat.Vorbis,
                    calidad: 0.80f,
                    modoFrecuencia: AudioSampleRateSetting.PreserveSampleRate,
                    precargar: false,
                    cargarEnFondo: false);
                return true;
            }

            if (!r.StartsWith("Assets/PortSemblant/Sonido/", StringComparison.Ordinal))
                return false;

            // 2. Los 8 clips de mecánicas y Silueta (450 KB en total): contrato explícito de PruebasSonidoMecanicasYTextos (PCM + DecompressOnLoad).
            if (r.StartsWith("Assets/PortSemblant/Sonido/Resources/Sonido/", StringComparison.Ordinal))
            {
                perfil = new PerfilAudio(
                    "SonidoMecanicasYSilueta",
                    forzarMono: true,
                    tipoCarga: AudioClipLoadType.DecompressOnLoad,
                    formato: AudioCompressionFormat.PCM,
                    calidad: 1.0f,
                    modoFrecuencia: AudioSampleRateSetting.PreserveSampleRate,
                    precargar: true,
                    cargarEnFondo: false);
                return true;
            }

            string nombre = Path.GetFileName(r);
            double duracion = LeerDuracionWavSegundos(r);

            // 3a. Ambientes continuos (12..14 s): Vorbis 0,95 conserva el cierre exacto sin clic en el bucle (< 0,025).
            if (nombre.StartsWith("ambiente_", StringComparison.OrdinalIgnoreCase))
            {
                perfil = new PerfilAudio(
                    "AmbientesBucle",
                    forzarMono: true,
                    tipoCarga: AudioClipLoadType.DecompressOnLoad,
                    formato: AudioCompressionFormat.Vorbis,
                    calidad: 0.95f,
                    modoFrecuencia: AudioSampleRateSetting.PreserveSampleRate,
                    precargar: false,
                    cargarEnFondo: false);
                return true;
            }

            // 3b. Bucles de simulacro (4..14,4 s) y trazo largo (9 s): Vorbis 0,85 (~8x menor en disco, cierre < 0,005)
            // con preloadAudioData = false para que MemoriaSonido mantenga en RAM solo el mundo y candidata activos.
            if (nombre.StartsWith("simulacro_", StringComparison.OrdinalIgnoreCase)
                || duracion >= 4.0)
            {
                perfil = new PerfilAudio(
                    "BuclesYLargos",
                    forzarMono: true,
                    tipoCarga: AudioClipLoadType.DecompressOnLoad,
                    formato: AudioCompressionFormat.Vorbis,
                    calidad: 0.85f,
                    modoFrecuencia: AudioSampleRateSetting.PreserveSampleRate,
                    precargar: false,
                    cargarEnFondo: false);
                return true;
            }

            // 4. Efectos muy breves y frecuentes (< 0,5 s, pasos y toques): ADPCM sin latencia de decodificación.
            if (nombre.StartsWith("paso_", StringComparison.OrdinalIgnoreCase) || (duracion > 0.0 && duracion < 0.50))
            {
                perfil = new PerfilAudio(
                    "EfectosCortosFrecuentes",
                    forzarMono: true,
                    tipoCarga: AudioClipLoadType.DecompressOnLoad,
                    formato: AudioCompressionFormat.ADPCM,
                    calidad: 1.0f,
                    modoFrecuencia: AudioSampleRateSetting.PreserveSampleRate,
                    precargar: false,
                    cargarEnFondo: false);
                return true;
            }

            // 5. Efectos medianos (0,5..4 s: sonido vivo, mercado, azoteas, oficios y gestos): Vorbis transparente q=0,75.
            perfil = new PerfilAudio(
                "EfectosMedianos",
                forzarMono: true,
                tipoCarga: AudioClipLoadType.DecompressOnLoad,
                formato: AudioCompressionFormat.Vorbis,
                calidad: 0.75f,
                modoFrecuencia: AudioSampleRateSetting.PreserveSampleRate,
                precargar: false,
                cargarEnFondo: false);
            return true;
        }

        void OnPreprocessAudio()
        {
            var imp = assetImporter as AudioImporter;
            if (!imp) return;
            if (!TryObtenerPerfilAudio(assetPath, out PerfilAudio perfil)) return;
            AplicarPerfilAudio(imp, perfil);
        }

        public static bool AplicarPerfilAudio(AudioImporter imp, PerfilAudio perfil)
        {
            AudioImporterSampleSettings a = imp.defaultSampleSettings;
            bool esVorbis = perfil.Formato == AudioCompressionFormat.Vorbis;
            bool calidadDistinta = esVorbis && !Mathf.Approximately(a.quality, perfil.Calidad);

            bool cambia = imp.forceToMono != perfil.ForzarMono
                || imp.loadInBackground != perfil.CargarEnFondo
                || a.loadType != perfil.TipoCarga
                || a.compressionFormat != perfil.Formato
                || a.sampleRateSetting != perfil.ModoFrecuencia
                || a.preloadAudioData != perfil.Precargar
                || calidadDistinta
                || imp.ContainsSampleSettingsOverride("Standalone");

            if (!cambia) return false;

            imp.forceToMono = perfil.ForzarMono;
            imp.loadInBackground = perfil.CargarEnFondo;
            a.loadType = perfil.TipoCarga;
            a.compressionFormat = perfil.Formato;
            a.sampleRateSetting = perfil.ModoFrecuencia;
            a.preloadAudioData = perfil.Precargar;
            if (esVorbis) a.quality = perfil.Calidad;
            imp.defaultSampleSettings = a;
            if (imp.ContainsSampleSettingsOverride("Standalone"))
                imp.ClearSampleSettingOverride("Standalone");
            return true;
        }

        [MenuItem("Port-Semblant/Optimización 43/Reimportar audio según duración y uso")]
        public static void ReimportarAudio()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/PortSemblant/Sonido", "Assets/PortSemblant/Musica" });
            int revisados = 0;
            int actualizados = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string ruta = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(ruta)) continue;
                    var imp = AssetImporter.GetAtPath(ruta) as AudioImporter;
                    if (!imp) continue;
                    if (!TryObtenerPerfilAudio(ruta, out PerfilAudio perfil)) continue;

                    revisados++;
                    if (AplicarPerfilAudio(imp, perfil))
                    {
                        imp.SaveAndReimport();
                        actualizados++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
            }

            Debug.Log($"[Port-Semblant][43] Audio revisado: {revisados}, reimportado: {actualizados}.");
        }

        public static double LeerDuracionWavSegundos(string ruta)
        {
            if (!File.Exists(ruta) || !ruta.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                return 0.0;
            try
            {
                using var fs = File.OpenRead(ruta);
                using var br = new BinaryReader(fs);
                if (fs.Length < 44) return 0.0;
                if (new string(br.ReadChars(4)) != "RIFF") return 0.0;
                br.ReadInt32();
                if (new string(br.ReadChars(4)) != "WAVE") return 0.0;

                int byteRate = 0;
                int dataBytes = 0;
                while (fs.Position + 8 <= fs.Length)
                {
                    string id = new string(br.ReadChars(4));
                    int tam = br.ReadInt32();
                    if (id == "fmt " && tam >= 16)
                    {
                        long posFmt = fs.Position;
                        br.ReadInt16(); // audioFormat
                        br.ReadInt16(); // channels
                        br.ReadInt32(); // sampleRate
                        byteRate = br.ReadInt32();
                        fs.Position = posFmt + tam + (tam & 1);
                    }
                    else if (id == "data")
                    {
                        dataBytes = tam;
                        break;
                    }
                    else
                    {
                        fs.Position += tam + (tam & 1);
                    }
                }
                return byteRate > 0 && dataBytes > 0 ? (double)dataBytes / byteRate : 0.0;
            }
            catch
            {
                return 0.0;
            }
        }

        public override int GetPostprocessOrder() => 50;

        public static bool DebeConservarLecturaTextura(string ruta, TextureImporter imp)
        {
            if (string.IsNullOrEmpty(ruta)) return false;
            if (TexturasLeidasPorCodigo.Contains(ruta)) return true;
            if (imp != null && !string.IsNullOrEmpty(imp.userData)
                && imp.userData.IndexOf("ps:readable", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return false;
        }

        public static bool TryObtenerPerfilTextura(string ruta, out PerfilTextura perfil)
        {
            perfil = default;
            if (string.IsNullOrEmpty(ruta)) return false;
            string r = ruta.Replace('\\', '/');
            if (!r.StartsWith("Assets/PortSemblant/", StringComparison.Ordinal)) return false;

            string ext = Path.GetExtension(r);
            if (!ext.Equals(".png", StringComparison.OrdinalIgnoreCase)
                && !ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                && !ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
                && !ext.Equals(".tga", StringComparison.OrdinalIgnoreCase))
                return false;

            string nombre = Path.GetFileName(r);

            // 1. Papel, pigmento y óleo: 4 canales lineales no correlacionados; sin compresión evita bandas y curvas de nivel.
            if (r.Equals("Assets/PortSemblant/Texturas/Pigmento.png", StringComparison.Ordinal)
                || r.Equals("Assets/PortSemblant/Texturas/OleoPinceladas.png", StringComparison.Ordinal))
            {
                perfil = new PerfilTextura(
                    "PigmentoYOleo",
                    TextureImporterCompression.Uncompressed,
                    TextureImporterNPOTScale.ToNearest,
                    1024,
                    mipmaps: true);
                return true;
            }

            // 2. Icono de la aplicación macOS (.icns): sin compresión y sin mipmaps.
            if (r.Equals(ConstruirIcono.RutaIcono, StringComparison.Ordinal))
            {
                perfil = new PerfilTextura(
                    "IconoAplicacion",
                    TextureImporterCompression.Uncompressed,
                    TextureImporterNPOTScale.None,
                    1024,
                    mipmaps: false);
                return true;
            }

            // 3. Viñetas de inicio (1600x900 UI 2D): nativo sin reescalar a 2048x1024, sin mipmaps y BC7 (PSNR ~52 dB).
            if (r.StartsWith("Assets/PortSemblant/Resources/Sentido/", StringComparison.Ordinal))
            {
                perfil = new PerfilTextura(
                    "VinetasInicio",
                    TextureImporterCompression.CompressedHQ,
                    TextureImporterNPOTScale.None,
                    2048,
                    mipmaps: false,
                    forzarFiltroYEnvolturaUi: true,
                    filtro: FilterMode.Bilinear,
                    envoltura: TextureWrapMode.Clamp,
                    aniso: 1);
                return true;
            }

            // 4. Viñetas de ayuda (1024x512 UI 2D): exacto 1024x512, sin mipmaps y BC7 (PSNR ~51 dB).
            if (r.StartsWith("Assets/PortSemblant/Resources/Ayuda/", StringComparison.Ordinal))
            {
                perfil = new PerfilTextura(
                    "VinetasAyuda",
                    TextureImporterCompression.CompressedHQ,
                    TextureImporterNPOTScale.None,
                    1024,
                    mipmaps: false,
                    forzarFiltroYEnvolturaUi: true,
                    filtro: FilterMode.Bilinear,
                    envoltura: TextureWrapMode.Clamp,
                    aniso: 1);
                return true;
            }

            // 5. Hallazgos (dibujos originales de Néstor en muros 3D, 512x512): BC7 con mipmaps y trilineal.
            if (r.StartsWith("Assets/PortSemblant/Resources/Hallazgos/", StringComparison.Ordinal))
            {
                perfil = new PerfilTextura(
                    "Hallazgos",
                    TextureImporterCompression.CompressedHQ,
                    TextureImporterNPOTScale.None,
                    512,
                    mipmaps: true,
                    forzarFiltroYEnvolturaUi: true,
                    filtro: FilterMode.Trilinear,
                    envoltura: TextureWrapMode.Clamp,
                    aniso: 4);
                return true;
            }

            // 6. Placas y murales pintados de Mundo 4 (4 canales lineales) y sus copias por idioma.
            if (r.StartsWith("Assets/PortSemblant/Modelos/Mundo4/Texturas/", StringComparison.Ordinal)
                || (r.StartsWith("Assets/PortSemblant/Resources/Laminas/", StringComparison.Ordinal)
                    && nombre.StartsWith("M4_Pint_", StringComparison.Ordinal)))
            {
                perfil = new PerfilTextura(
                    "PintadoMundo4",
                    TextureImporterCompression.CompressedHQ,
                    TextureImporterNPOTScale.ToLarger,
                    1024,
                    mipmaps: true);
                return true;
            }

            // 7. Texturas pintadas 2D de Mundo 5 (512x512 y 1024x768, múltiplo de 4 sin mipmaps -> BC7 nativo).
            if (r.StartsWith("Assets/PortSemblant/Modelos/Mundo5/Texturas/", StringComparison.Ordinal))
            {
                perfil = new PerfilTextura(
                    "PintadoMundo5",
                    TextureImporterCompression.CompressedHQ,
                    TextureImporterNPOTScale.None,
                    1024,
                    mipmaps: false);
                return true;
            }

            // 8. Láminas impresas de Le Catalogue, pizarras/letreros de Mercado y sus traducciones en Resources/Laminas.
            // ToLarger + mipmaps + BC7 evita la caída a RGBA32 en texturas NPOT sin perder resolución: el juego se lee en los letreros.
            if (r.StartsWith("Assets/PortSemblant/Texturas/Laminas/", StringComparison.Ordinal)
                || r.StartsWith("Assets/PortSemblant/Texturas/Mercado/", StringComparison.Ordinal)
                || r.StartsWith("Assets/PortSemblant/Resources/Laminas/", StringComparison.Ordinal))
            {
                perfil = new PerfilTextura(
                    "LaminasYMercado",
                    TextureImporterCompression.CompressedHQ,
                    TextureImporterNPOTScale.ToLarger,
                    2048,
                    mipmaps: true);
                return true;
            }

            // 9. Texturas pequeñas de IntercambioMercado (256..512).
            if (r.StartsWith("Assets/PortSemblant/Modelos/IntercambioMercado/Texturas/", StringComparison.Ordinal))
            {
                perfil = new PerfilTextura(
                    "IntercambioMercado",
                    TextureImporterCompression.CompressedHQ,
                    TextureImporterNPOTScale.ToNearest,
                    512,
                    mipmaps: true);
                return true;
            }

            // 10. Efectos suaves de Almacenes (64x128 y 128x128, sin mipmaps).
            if (r.StartsWith("Assets/PortSemblant/Datos/Mundo2/Texturas/", StringComparison.Ordinal))
            {
                perfil = new PerfilTextura(
                    "EfectosMundo2",
                    TextureImporterCompression.CompressedHQ,
                    TextureImporterNPOTScale.None,
                    256,
                    mipmaps: false);
                return true;
            }

            // Respaldo seguro para cualquier textura nueva dentro de Assets/PortSemblant/.
            perfil = new PerfilTextura(
                "General",
                TextureImporterCompression.CompressedHQ,
                TextureImporterNPOTScale.ToNearest,
                1024,
                mipmaps: true);
            return true;
        }

        void OnPreprocessTexture()
        {
            var imp = assetImporter as TextureImporter;
            if (!imp) return;
            if (!TryObtenerPerfilTextura(assetPath, out PerfilTextura perfil)) return;
            AplicarPerfilTextura(imp, assetPath, perfil);
        }

        public static bool AplicarPerfilTextura(TextureImporter imp, string ruta, PerfilTextura perfil)
        {
            bool cambia = false;
            bool lectura = DebeConservarLecturaTextura(ruta, imp);

            if (imp.textureCompression != perfil.Compresion)
            {
                imp.textureCompression = perfil.Compresion;
                cambia = true;
            }
            if (imp.npotScale != perfil.EscalaNpot)
            {
                imp.npotScale = perfil.EscalaNpot;
                cambia = true;
            }
            if (imp.maxTextureSize != perfil.TamanoMaximo)
            {
                imp.maxTextureSize = perfil.TamanoMaximo;
                cambia = true;
            }
            if (imp.mipmapEnabled != perfil.Mipmaps)
            {
                imp.mipmapEnabled = perfil.Mipmaps;
                cambia = true;
            }
            if (imp.isReadable != lectura)
            {
                imp.isReadable = lectura;
                cambia = true;
            }
            if (imp.crunchedCompression)
            {
                imp.crunchedCompression = false;
                cambia = true;
            }

            if (perfil.ForzarFiltroYEnvolturaUi)
            {
                if (imp.filterMode != perfil.Filtro) { imp.filterMode = perfil.Filtro; cambia = true; }
                if (imp.wrapMode != perfil.Envoltura) { imp.wrapMode = perfil.Envoltura; cambia = true; }
                if (imp.anisoLevel != perfil.Aniso) { imp.anisoLevel = perfil.Aniso; cambia = true; }
            }

            // Limpia sobreescrituras antiguas de Standalone para que impere siempre el perfil principal.
            TextureImporterPlatformSettings plat = imp.GetPlatformTextureSettings("Standalone");
            if (plat.overridden)
            {
                plat.overridden = false;
                imp.SetPlatformTextureSettings(plat);
                cambia = true;
            }

            return cambia;
        }

        [MenuItem("Port-Semblant/Optimización 43/Reimportar texturas con perfil de peso")]
        public static void ReimportarTexturas()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PortSemblant" });
            int revisadas = 0;
            int actualizadas = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string ruta = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(ruta)) continue;
                    var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
                    if (!imp) continue;
                    if (!TryObtenerPerfilTextura(ruta, out PerfilTextura perfil)) continue;

                    revisadas++;
                    if (AplicarPerfilTextura(imp, ruta, perfil))
                    {
                        imp.SaveAndReimport();
                        actualizadas++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
            }

            Debug.Log($"[Port-Semblant][43] Texturas revisadas: {revisadas}, reimportadas: {actualizadas}.");
        }
    }
}
