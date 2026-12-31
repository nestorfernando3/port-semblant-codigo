using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Profiling;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Genera un informe detallado por archivo y por recurso en cada compilación de macOS,
    /// sin modificar los activos ni la salida de la aplicación.
    /// </summary>
    public sealed class InformeDeCompilacion43 : IPostprocessBuildWithReport
    {
        public int callbackOrder => 1000;
        static bool reportadoEnLlamada;

        public static void CompilarConDetalle()
        {
            ConstruirIcono.Aplicar();
            Compilar.IncluirShadersBuscadosPorNombre();
            reportadoEnLlamada = true;
            try
            {
                BuildReport informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(e => e.enabled).Select(e => e.path).ToArray(),
                    locationPathName = "Builds/Mac/Port-Semblant.app",
                    target = BuildTarget.StandaloneOSX,
                    options = BuildOptions.CleanBuildCache | BuildOptions.DetailedBuildReport,
                });
                EscribirInforme(informe);
                if (informe.summary.result != BuildResult.Succeeded)
                    throw new Exception($"Compilación fallida: {informe.summary.totalErrors} errores.");
            }
            finally
            {
                reportadoEnLlamada = false;
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (reportadoEnLlamada) return;
            try
            {
                EscribirInforme(report);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant][43] No se pudo escribir el informe de compilación: " + e);
            }
        }

        public static void EscribirInforme(BuildReport report)
        {
            Directory.CreateDirectory("Logs");
            string etiqueta = Environment.GetEnvironmentVariable("PS_ETIQUETA_COMPILACION");
            string rutaSalida = report.summary.outputPath;

            var sb = new StringBuilder(32768);
            sb.AppendLine("=== INFORME DE COMPILACION ===");
            sb.AppendLine($"Fecha UTC: {DateTime.UtcNow:O}");
            sb.AppendLine($"Etiqueta: {(string.IsNullOrEmpty(etiqueta) ? "(sin etiqueta)" : etiqueta)}");
            sb.AppendLine($"Resultado: {report.summary.result}");
            sb.AppendLine($"Salida: {rutaSalida}");
            sb.AppendLine($"Duracion total: {report.summary.totalTime.TotalSeconds:F2} s");
            sb.AppendLine($"Tamano segun BuildReport: {FmtBytes((long)report.summary.totalSize)} ({report.summary.totalSize} bytes)");

            // 1. Tamano real en disco de la aplicacion compilada
            long totalDisco = 0;
            var archivosDisco = new List<(string rel, long bytes)>();
            if (Directory.Exists(rutaSalida))
            {
                foreach (string f in Directory.EnumerateFiles(rutaSalida, "*", SearchOption.AllDirectories))
                {
                    var fi = new FileInfo(f);
                    totalDisco += fi.Length;
                    archivosDisco.Add((Path.GetRelativePath(rutaSalida, f).Replace('\\', '/'), fi.Length));
                }
            }
            else if (File.Exists(rutaSalida))
            {
                var fi = new FileInfo(rutaSalida);
                totalDisco = fi.Length;
                archivosDisco.Add((Path.GetFileName(rutaSalida), fi.Length));
            }

            sb.AppendLine($"Tamano real en disco (.app): {FmtBytes(totalDisco)} ({totalDisco} bytes, {archivosDisco.Count} archivos)");
            sb.AppendLine();

            sb.AppendLine("--- ARCHIVOS MAS GRANDES EN EL PAQUETE .app (TOP 40) ---");
            foreach (var item in archivosDisco.OrderByDescending(x => x.bytes).Take(40))
                sb.AppendLine($"  {FmtBytes(item.bytes),10}  ({item.bytes,12} B)  {item.rel}");

            // Agrupacion por carpeta de primer/segundo nivel dentro de Contents/
            sb.AppendLine();
            sb.AppendLine("--- RESUMEN POR AREA DEL PAQUETE .app ---");
            var porArea = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in archivosDisco)
            {
                string area = ClasificarArchivoApp(item.rel);
                porArea[area] = porArea.TryGetValue(area, out long prev) ? prev + item.bytes : item.bytes;
            }
            foreach (var kv in porArea.OrderByDescending(x => x.Value))
                sb.AppendLine($"  {FmtBytes(kv.Value),10}  ({Pct(kv.Value, totalDisco),5:F1}%)  {kv.Key}");

            // 2. Desglose de PackedAssets (BuildReport)
            PackedAssets[] empaquetados = report.packedAssets;
            var globalPorTipo = new Dictionary<string, (int count, long bytes)>(StringComparer.Ordinal);
            var todosLosActivos = new List<(string paquete, string tipo, long bytes, string ruta)>();

            if (empaquetados != null && empaquetados.Length > 0)
            {
                sb.AppendLine();
                sb.AppendLine("--- ARCHIVOS EMPAQUETADOS (BuildReport.packedAssets) ---");
                var resumenPaquetes = new List<(string nombre, int count, long bytes, PackedAssets pa)>();
                foreach (PackedAssets pa in empaquetados)
                {
                    if (pa == null) continue;
                    PackedAssetInfo[] contenidos = pa.contents;
                    long suma = 0;
                    if (contenidos != null)
                    {
                        for (int i = 0; i < contenidos.Length; i++)
                        {
                            long b = (long)contenidos[i].packedSize;
                            suma += b;
                            string tipo = contenidos[i].type != null ? contenidos[i].type.Name : "Desconocido";
                            string ruta = contenidos[i].sourceAssetPath ?? "(sin ruta)";
                            if (globalPorTipo.TryGetValue(tipo, out var cur))
                                globalPorTipo[tipo] = (cur.count + 1, cur.bytes + b);
                            else
                                globalPorTipo[tipo] = (1, b);
                            todosLosActivos.Add((pa.shortPath, tipo, b, ruta));
                        }
                    }
                    resumenPaquetes.Add((pa.shortPath, contenidos?.Length ?? 0, suma, pa));
                }

                long totalPacked = resumenPaquetes.Sum(x => x.bytes);
                sb.AppendLine($"Total empaquetado (packedAssets): {FmtBytes(totalPacked)} ({totalPacked} bytes)");
                foreach (var p in resumenPaquetes.OrderByDescending(x => x.bytes))
                    sb.AppendLine($"  {FmtBytes(p.bytes),10}  ({p.count,5} activos)  {p.nombre}");

                sb.AppendLine();
                sb.AppendLine("--- TOTAL POR TIPO DE ACTIVO ---");
                foreach (var kv in globalPorTipo.OrderByDescending(x => x.Value.bytes))
                    sb.AppendLine($"  {FmtBytes(kv.Value.bytes),10}  ({Pct(kv.Value.bytes, totalPacked),5:F1}%)  {kv.Value.count,5}x  {kv.Key}");

                // Desglose por paquete para los 8 paquetes mas grandes (incluye resources.assets y sharedassets2.assets)
                foreach (var p in resumenPaquetes.OrderByDescending(x => x.bytes).Take(8))
                {
                    if (p.bytes < 1024 * 1024) continue;
                    sb.AppendLine();
                    sb.AppendLine($"=== DETALLE DE {p.nombre} ({FmtBytes(p.bytes)}, {p.count} activos) ===");
                    var porTipoLocal = new Dictionary<string, (int count, long bytes)>(StringComparer.Ordinal);
                    var porCarpetaLocal = new Dictionary<string, (int count, long bytes)>(StringComparer.Ordinal);
                    foreach (PackedAssetInfo c in p.pa.contents)
                    {
                        long b = (long)c.packedSize;
                        string tipo = c.type != null ? c.type.Name : "Desconocido";
                        porTipoLocal[tipo] = porTipoLocal.TryGetValue(tipo, out var cur) ? (cur.count + 1, cur.bytes + b) : (1, b);
                        string dir = string.IsNullOrEmpty(c.sourceAssetPath) ? "(interno)" : (Path.GetDirectoryName(c.sourceAssetPath)?.Replace('\\', '/') ?? "(raiz)");
                        porCarpetaLocal[dir] = porCarpetaLocal.TryGetValue(dir, out var curD) ? (curD.count + 1, curD.bytes + b) : (1, b);
                    }
                    sb.AppendLine("  Por tipo:");
                    foreach (var kv in porTipoLocal.OrderByDescending(x => x.Value.bytes).Take(12))
                        sb.AppendLine($"    {FmtBytes(kv.Value.bytes),10}  {kv.Value.count,5}x  {kv.Key}");
                    sb.AppendLine("  Por carpeta:");
                    foreach (var kv in porCarpetaLocal.OrderByDescending(x => x.Value.bytes).Take(15))
                        sb.AppendLine($"    {FmtBytes(kv.Value.bytes),10}  {kv.Value.count,5}x  {kv.Key}");
                    sb.AppendLine("  Mayores 25 activos:");
                    foreach (PackedAssetInfo c in p.pa.contents.OrderByDescending(x => x.packedSize).Take(25))
                    {
                        string extra = DescribirActivo(c.sourceAssetPath, c.type);
                        sb.AppendLine($"    {FmtBytes((long)c.packedSize),10}  [{(c.type != null ? c.type.Name : "?"),10}]  {c.sourceAssetPath}  {extra}");
                    }
                }

                // Mayores texturas, mallas, audio y shaders globalmente
                EscribirTopPorTipo(sb, todosLosActivos, "Texture2D", 40);
                EscribirTopPorTipo(sb, todosLosActivos, "Mesh", 30);
                EscribirTopPorTipo(sb, todosLosActivos, "AudioClip", 30);
                EscribirTopPorTipo(sb, todosLosActivos, "Shader", 30);
            }

            // 3. Modulos y stripping
            if (report.strippingInfo != null)
            {
                sb.AppendLine();
                sb.AppendLine("--- MODULOS INCLUIDOS (StrippingInfo) ---");
                foreach (string mod in report.strippingInfo.includedModules.OrderBy(x => x, StringComparer.Ordinal))
                    sb.AppendLine($"  {mod}");
            }

            string texto = sb.ToString();
            File.WriteAllText("Logs/informe-compilacion-ultimo.txt", texto, Encoding.UTF8);
            if (!string.IsNullOrEmpty(etiqueta))
                File.WriteAllText($"Logs/informe-compilacion-{etiqueta}.txt", texto, Encoding.UTF8);

            // Resumen JSON compactado para comparacion entre pasadas
            var json = new StringBuilder(4096);
            json.AppendLine("{");
            json.AppendLine($"  \"etiqueta\": \"{EscaparJson(etiqueta ?? "")}\",");
            json.AppendLine($"  \"fechaUtc\": \"{DateTime.UtcNow:O}\",");
            json.AppendLine($"  \"totalDiscoBytes\": {totalDisco},");
            json.AppendLine($"  \"totalDiscoMB\": {(totalDisco / (1024.0 * 1024.0)).ToString("F2", CultureInfo.InvariantCulture)},");
            json.AppendLine($"  \"duracionSegundos\": {report.summary.totalTime.TotalSeconds.ToString("F2", CultureInfo.InvariantCulture)},");
            long resS = archivosDisco.Where(x => x.rel.EndsWith("/resources.assets.resS", StringComparison.Ordinal)).Sum(x => x.bytes);
            long sh2S = archivosDisco.Where(x => x.rel.EndsWith("/sharedassets2.assets.resS", StringComparison.Ordinal)).Sum(x => x.bytes);
            long todosResS = archivosDisco.Where(x => x.rel.EndsWith(".resS", StringComparison.Ordinal)).Sum(x => x.bytes);
            long todosResource = archivosDisco.Where(x => x.rel.EndsWith(".resource", StringComparison.Ordinal)).Sum(x => x.bytes);
            long managedBytes = archivosDisco.Where(x => x.rel.Contains("/Managed/", StringComparison.Ordinal)).Sum(x => x.bytes);
            json.AppendLine($"  \"resourcesResSBytes\": {resS},");
            json.AppendLine($"  \"sharedassets2ResSBytes\": {sh2S},");
            json.AppendLine($"  \"todosResSBytes\": {todosResS},");
            json.AppendLine($"  \"todosResourceBytes\": {todosResource},");
            json.AppendLine($"  \"managedBytes\": {managedBytes},");
            json.AppendLine("  \"porTipoBytes\": {");
            var tiposOrd = globalPorTipo.OrderByDescending(x => x.Value.bytes).ToList();
            for (int i = 0; i < tiposOrd.Count; i++)
            {
                string coma = i + 1 < tiposOrd.Count ? "," : "";
                json.AppendLine($"    \"{EscaparJson(tiposOrd[i].Key)}\": {tiposOrd[i].Value.bytes}{coma}");
            }
            json.AppendLine("  }");
            json.AppendLine("}");
            File.WriteAllText("Logs/informe-compilacion-ultimo.json", json.ToString(), Encoding.UTF8);
            if (!string.IsNullOrEmpty(etiqueta))
                File.WriteAllText($"Logs/informe-compilacion-{etiqueta}.json", json.ToString(), Encoding.UTF8);

            Debug.Log($"[Port-Semblant][43] Informe guardado. Total .app: {FmtBytes(totalDisco)}, resources.assets.resS: {FmtBytes(resS)}, sharedassets2.assets.resS: {FmtBytes(sh2S)}.");
        }

        static void EscribirTopPorTipo(
            StringBuilder sb,
            List<(string paquete, string tipo, long bytes, string ruta)> activos,
            string tipoObjetivo,
            int max)
        {
            var filtrados = activos
                .Where(a => string.Equals(a.tipo, tipoObjetivo, StringComparison.Ordinal))
                .OrderByDescending(a => a.bytes)
                .ToList();
            if (filtrados.Count == 0) return;

            long suma = filtrados.Sum(a => a.bytes);
            sb.AppendLine();
            sb.AppendLine($"--- MAYORES {max} DE TIPO {tipoObjetivo} (total {FmtBytes(suma)}, {filtrados.Count} entradas) ---");
            foreach (var a in filtrados.Take(max))
            {
                string extra = DescribirActivo(a.ruta, null, tipoObjetivo);
                sb.AppendLine($"  {FmtBytes(a.bytes),10}  [{a.paquete,-22}]  {a.ruta}  {extra}");
            }
        }

        static string DescribirActivo(string ruta, Type tipo, string nombreTipo = null)
        {
            if (string.IsNullOrEmpty(ruta) || !ruta.StartsWith("Assets/", StringComparison.Ordinal))
                return string.Empty;
            string t = nombreTipo ?? tipo?.Name;
            if (t == "Texture2D")
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
                var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
                if (!tex) return string.Empty;
                long mem = Profiler.GetRuntimeMemorySizeLong(tex);
                string impTxt = imp != null
                    ? $"comp={imp.textureCompression} npot={imp.npotScale} max={imp.maxTextureSize} mip={imp.mipmapEnabled} rw={imp.isReadable}"
                    : "";
                return $"({tex.width}x{tex.height} fmt={tex.format} mips={tex.mipmapCount} mem={FmtBytes(mem)} {impTxt})";
            }
            if (t == "Mesh")
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
                if (!mesh) return string.Empty;
                long mem = Profiler.GetRuntimeMemorySizeLong(mesh);
                return $"(v={mesh.vertexCount} idx={mesh.indexFormat} comp={MeshUtility.GetMeshCompression(mesh)} rw={mesh.isReadable} mem={FmtBytes(mem)})";
            }
            if (t == "AudioClip")
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
                var imp = AssetImporter.GetAtPath(ruta) as AudioImporter;
                if (!clip) return string.Empty;
                string impTxt = imp != null
                    ? $"lt={imp.defaultSampleSettings.loadType} fmt={imp.defaultSampleSettings.compressionFormat} q={imp.defaultSampleSettings.quality:F2} mono={imp.forceToMono} pre={imp.defaultSampleSettings.preloadAudioData}"
                    : "";
                return $"({clip.length:F2}s {clip.channels}ch {clip.frequency}Hz {impTxt})";
            }
            return string.Empty;
        }

        static string ClasificarArchivoApp(string rel)
        {
            if (rel.StartsWith("Contents/Frameworks/", StringComparison.Ordinal)) return "Frameworks";
            if (rel.StartsWith("Contents/MacOS/", StringComparison.Ordinal)) return "Ejecutable MacOS";
            if (rel.StartsWith("Contents/PlugIns/", StringComparison.Ordinal)) return "PlugIns";
            if (rel.Contains("/Managed/", StringComparison.Ordinal)) return "Managed (ensamblados)";
            if (rel.EndsWith(".resS", StringComparison.Ordinal)) return "Datos .resS (texturas y mallas)";
            if (rel.EndsWith(".resource", StringComparison.Ordinal)) return "Datos .resource (audio)";
            if (rel.EndsWith(".assets", StringComparison.Ordinal)) return "Cabeceras .assets";
            if (rel.Contains("/level", StringComparison.Ordinal)) return "Escenas level*";
            return "Otros";
        }

        static string FmtBytes(long bytes)
        {
            if (bytes >= 1024L * 1024L)
                return string.Format(CultureInfo.InvariantCulture, "{0:F2} MB", bytes / (1024.0 * 1024.0));
            if (bytes >= 1024L)
                return string.Format(CultureInfo.InvariantCulture, "{0:F1} KB", bytes / 1024.0);
            return $"{bytes} B";
        }

        static double Pct(long parte, long total) => total > 0 ? (parte * 100.0) / total : 0.0;

        static string EscaparJson(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");

        /// <summary>
        /// Evalúa a tamaño real (1:1) compresión BC7 y DXT frente a RGBA32 en una muestra representativa
        /// de láminas, viñetas, máscaras pintadas, papel y óleo. No altera ningún activo del proyecto.
        /// </summary>
        public static void CompararCalidadTexturas()
        {
            const string carpetaTmp = "Assets/_TmpComparar43";
            const string carpetaOut = "Capturas/comparar-texturas";
            Directory.CreateDirectory(carpetaTmp);
            Directory.CreateDirectory(carpetaOut);

            (string nombre, string ruta, bool esUi, bool esLineal)[] muestras =
            {
                ("cartel_carte", "Assets/PortSemblant/Texturas/Laminas/cartel_carte.png", false, false),
                ("toile", "Assets/PortSemblant/Texturas/Laminas/toile.png", false, false),
                ("letrero_hielo", "Assets/PortSemblant/Texturas/Mercado/M1_Oficio_letrero_hielo.png", false, false),
                ("plano_mercado", "Assets/PortSemblant/Texturas/Mercado/M1_Arte_plano_mercado.png", false, false),
                ("vineta_2", "Assets/PortSemblant/Resources/Sentido/vineta_2.png", true, false),
                ("ayuda_1", "Assets/PortSemblant/Resources/Ayuda/ayuda_1.png", true, false),
                ("hallazgo_01", "Assets/PortSemblant/Resources/Hallazgos/hallazgo_01.png", false, false),
                ("M4_MuralPlaza", "Assets/PortSemblant/Modelos/Mundo4/Texturas/M4_Pint_MuralPlaza.png", false, true),
                ("M5_Mesa", "Assets/PortSemblant/Modelos/Mundo5/Texturas/M5_DibujoMesaInterior.png", true, false),
                ("Pigmento", "Assets/PortSemblant/Texturas/Pigmento.png", false, true),
                ("OleoPinceladas", "Assets/PortSemblant/Texturas/OleoPinceladas.png", false, true),
            };

            var sb = new StringBuilder();
            sb.AppendLine("muestra\tvariante\tdim\tfmt\tmem_KB\tpsnr_dB\tmae_255\tmaxErr_255");

            try
            {
                foreach (var m in muestras)
                {
                    if (!File.Exists(m.ruta)) continue;
                    byte[] rawPng = File.ReadAllBytes(m.ruta);
                    var refTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, m.esLineal);
                    ImageConversion.LoadImage(refTex, rawPng, markNonReadable: false);
                    Color32[] refPix = refTex.GetPixels32();
                    int refW = refTex.width, refH = refTex.height;
                    File.WriteAllBytes(Path.Combine(carpetaOut, $"{m.nombre}_0_orig.png"), rawPng);

                    (string etiq, TextureImporterCompression comp, TextureImporterNPOTScale npot, int maxs, bool mip)[] variantes = m.esUi
                        ? new[]
                        {
                            ("BC7_nativo", TextureImporterCompression.CompressedHQ, TextureImporterNPOTScale.None, 2048, false),
                            ("DXT_nativo", TextureImporterCompression.Compressed, TextureImporterNPOTScale.None, 2048, false),
                        }
                        : new[]
                        {
                            ("BC7_2048", TextureImporterCompression.CompressedHQ, TextureImporterNPOTScale.ToNearest, 2048, true),
                            ("BC7_1024", TextureImporterCompression.CompressedHQ, TextureImporterNPOTScale.ToNearest, 1024, true),
                            ("DXT_2048", TextureImporterCompression.Compressed, TextureImporterNPOTScale.ToNearest, 2048, true),
                        };

                    foreach (var v in variantes)
                    {
                        string tmpRuta = $"{carpetaTmp}/{m.nombre}_{v.etiq}.png";
                        File.WriteAllBytes(tmpRuta, rawPng);
                        AssetDatabase.ImportAsset(tmpRuta, ImportAssetOptions.ForceSynchronousImport);
                        var imp = AssetImporter.GetAtPath(tmpRuta) as TextureImporter;
                        imp.textureType = TextureImporterType.Default;
                        imp.sRGBTexture = !m.esLineal;
                        imp.mipmapEnabled = v.mip;
                        imp.npotScale = v.npot;
                        imp.maxTextureSize = v.maxs;
                        imp.textureCompression = v.comp;
                        imp.isReadable = false;
                        imp.filterMode = FilterMode.Bilinear;
                        imp.wrapMode = TextureWrapMode.Clamp;
                        imp.SaveAndReimport();

                        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tmpRuta);
                        long mem = Profiler.GetRuntimeMemorySizeLong(tex);

                        // Decodifica la textura comprimida en GPU al tamano exacto de referencia para medir y guardar PNG 1:1.
                        var rt = RenderTexture.GetTemporary(refW, refH, 0, RenderTextureFormat.ARGB32,
                            m.esLineal ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                        RenderTexture prev = RenderTexture.active;
                        Graphics.Blit(tex, rt);
                        RenderTexture.active = rt;
                        var dec = new Texture2D(refW, refH, TextureFormat.RGBA32, false, m.esLineal);
                        dec.ReadPixels(new Rect(0, 0, refW, refH), 0, 0);
                        dec.Apply(false, false);
                        RenderTexture.active = prev;
                        RenderTexture.ReleaseTemporary(rt);

                        Color32[] decPix = dec.GetPixels32();
                        double sumSq = 0.0, sumAbs = 0.0;
                        int maxErr = 0;
                        int canales = m.esLineal ? 4 : 3;
                        for (int i = 0; i < refPix.Length; i++)
                        {
                            int dr = Math.Abs(refPix[i].r - decPix[i].r);
                            int dg = Math.Abs(refPix[i].g - decPix[i].g);
                            int db = Math.Abs(refPix[i].b - decPix[i].b);
                            sumSq += dr * dr + dg * dg + db * db;
                            sumAbs += dr + dg + db;
                            if (dr > maxErr) maxErr = dr;
                            if (dg > maxErr) maxErr = dg;
                            if (db > maxErr) maxErr = db;
                            if (canales == 4)
                            {
                                int da = Math.Abs(refPix[i].a - decPix[i].a);
                                sumSq += da * da;
                                sumAbs += da;
                                if (da > maxErr) maxErr = da;
                            }
                        }
                        double n = (double)refPix.Length * canales;
                        double mse = sumSq / n;
                        double psnr = mse > 1e-9 ? 10.0 * Math.Log10((255.0 * 255.0) / mse) : 99.9;
                        double mae = sumAbs / n;

                        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                            "{0}\t{1}\t{2}x{3}\t{4}\t{5:F1}\t{6:F2}\t{7:F3}\t{8}",
                            m.nombre, v.etiq, tex.width, tex.height, tex.format, mem / 1024.0, psnr, mae, maxErr));

                        File.WriteAllBytes(Path.Combine(carpetaOut, $"{m.nombre}_{v.etiq}.png"), ImageConversion.EncodeToPNG(dec));
                        UnityEngine.Object.DestroyImmediate(dec);
                    }

                    UnityEngine.Object.DestroyImmediate(refTex);
                }
            }
            finally
            {
                AssetDatabase.DeleteAsset(carpetaTmp);
                AssetDatabase.Refresh();
            }

            File.WriteAllText("Logs/comparar-texturas-43.tsv", sb.ToString(), Encoding.UTF8);
            Debug.Log("[Port-Semblant][43] Comparación de texturas completada:\n" + sb);
        }
    }
}
