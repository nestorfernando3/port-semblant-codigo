using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Recorta variantes y shaders no usados durante la compilación (equipo 43) y aplica
    /// los ajustes reproducibles de <c>GraphicsSettings</c> y <c>ProjectSettings</c> para
    /// reducir tamaño del paquete, memoria de shaders y ensamblados gestionados sin alterar
    /// ninguna escena ni efecto visual del juego.
    /// </summary>
    public sealed class RecorteDeCompilacion43 : IPreprocessShaders, IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;

        // Shaders de URP/Unity nunca usados por Port-Semblant (sin Terrain, sin VideoPlayer, sin VR, sin Physics2D ni debug runtime).
        static readonly HashSet<string> ShadersRecortadosExactos = new(StringComparer.Ordinal)
        {
            "Hidden/TerrainEngine/Details/UniversalPipeline/WavingDoublePass",
            "Hidden/TerrainEngine/Details/UniversalPipeline/BillboardWavingDoublePass",
            "Hidden/TerrainEngine/Details/UniversalPipeline/Vertexlit",
            "Universal Render Pipeline/Terrain/Detail Lit",
            "Hidden/Universal/HDRDebugView",
            "Hidden/Universal Render Pipeline/HDRDebugView",
            "Hidden/Universal Render Pipeline/Debug/DebugReplacement",
            "Hidden/Universal Render Pipeline/DebugReplacement",
            "Hidden/Core/VrsVisualization",
            "Hidden/Internal-ODSWorldTexture",
            "Hidden/Internal-DebugPattern",
            "Hidden/Internal-DeferredShading",
            "Hidden/Internal-DeferredReflections",
            "Hidden/Internal-ScreenSpaceShadows",
            "Hidden/Internal-DepthNormalsTexture",
            "Hidden/Internal-MotionVectors",
            "Hidden/Internal-Halo",
            "Hidden/Internal-Flare",
        };

        static readonly string[] PrefijosShadersRecortados =
        {
            "Hidden/TerrainEngine/",
            "Universal Render Pipeline/Terrain/",
            "Hidden/Universal Render Pipeline/Terrain/",
            "Hidden/VideoDecode",
            "Hidden/ProbeVolume",
            "Hidden/VR/",
            "Hidden/Physics2D/",
        };

        // Palabras clave inactivas en todo Port-Semblant:
        // - Sin lightmaps horneados ni Probe Volumes
        // - Solo niebla lineal (FOG_LINEAR) o sin niebla; nunca FOG_EXP ni FOG_EXP2
        // - Sin XR/estéreo, sin DOTS instancing, sin debug en runtime, sin screen-space shadows ni cookies
        static readonly HashSet<string> KeywordsSiempreRecortadas = new(StringComparer.Ordinal)
        {
            "LIGHTMAP_ON",
            "DIRLIGHTMAP_COMBINED",
            "DYNAMICLIGHTMAP_ON",
            "LIGHTMAP_SHADOW_MIXING",
            "SHADOWS_SHADOWMASK",
            "LIGHTMAP_BICUBIC_SAMPLING",
            "PROBE_VOLUMES_L1",
            "PROBE_VOLUMES_L2",
            "FOG_EXP",
            "FOG_EXP2",
            "STEREO_INSTANCING_ON",
            "STEREO_MULTIVIEW_ON",
            "STEREO_CUBEMAP_RENDER_ON",
            "UNITY_SINGLE_PASS_STEREO",
            "DEBUG_DISPLAY",
            "DOTS_INSTANCING_ON",
            "EDITOR_VISUALIZATION",
            "_MAIN_LIGHT_SHADOWS_SCREEN",
            "_SCREEN_SPACE_OCCLUSION",
            "_WRITE_RENDERING_LAYERS",
            "_LIGHT_LAYERS",
            "_LIGHT_COOKIES",
            "_ADDITIONAL_LIGHT_SHADOWS",
            "_REFLECTION_PROBE_BLENDING",
            "_REFLECTION_PROBE_BOX_PROJECTION",
        };

        // Palabras clave de sombras suaves: solo se recortan si ningún activo URP activo habilita sombras suaves.
        static readonly HashSet<string> KeywordsSombrasSuaves = new(StringComparer.Ordinal)
        {
            "_SHADOWS_SOFT",
            "_SHADOWS_SOFT_LOW",
            "_SHADOWS_SOFT_MEDIUM",
            "_SHADOWS_SOFT_HIGH",
        };

        static readonly object Candado = new();
        static bool soportaSombrasSuavesCache;
        static bool cacheInicializada;
        static long totalEntradas;
        static long totalRecortadas;
        static long totalConservadas;
        static readonly Dictionary<string, (long entradas, long recortadas)> porShader = new(StringComparer.Ordinal);
        static readonly Dictionary<string, long> porMotivo = new(StringComparer.Ordinal);

        public static bool AlgunUrpSoportaSombrasSuaves()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset urpDefault && urpDefault.supportsSoftShadows)
                return true;

            int niveles = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            for (int i = 0; i < niveles; i++)
            {
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset urp && urp.supportsSoftShadows)
                    return true;
            }
            return false;
        }

        public static bool EsShaderRecortado(string nombreShader)
        {
            if (string.IsNullOrEmpty(nombreShader)) return false;
            if (ShadersRecortadosExactos.Contains(nombreShader)) return true;
            for (int i = 0; i < PrefijosShadersRecortados.Length; i++)
                if (nombreShader.StartsWith(PrefijosShadersRecortados[i], StringComparison.Ordinal))
                    return true;
            return false;
        }

        public static bool DebeRecortarVariante(
            string nombreShader,
            IReadOnlyCollection<string> keywords,
            bool soportaSombrasSuaves,
            out string motivo)
        {
            if (EsShaderRecortado(nombreShader))
            {
                motivo = "shader:" + nombreShader;
                return true;
            }

            if (keywords != null)
            {
                foreach (string kw in keywords)
                {
                    if (string.IsNullOrEmpty(kw)) continue;
                    if (KeywordsSiempreRecortadas.Contains(kw))
                    {
                        motivo = "keyword:" + kw;
                        return true;
                    }
                    if (!soportaSombrasSuaves && KeywordsSombrasSuaves.Contains(kw))
                    {
                        motivo = "keyword:" + kw;
                        return true;
                    }
                }
            }

            motivo = string.Empty;
            return false;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            lock (Candado)
            {
                soportaSombrasSuavesCache = AlgunUrpSoportaSombrasSuaves();
                cacheInicializada = true;
                totalEntradas = 0;
                totalRecortadas = 0;
                totalConservadas = 0;
                porShader.Clear();
                porMotivo.Clear();
            }
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (shader == null || data == null || data.Count == 0) return;

            bool soportaSuaves;
            lock (Candado)
            {
                if (!cacheInicializada)
                {
                    soportaSombrasSuavesCache = AlgunUrpSoportaSombrasSuaves();
                    cacheInicializada = true;
                }
                soportaSuaves = soportaSombrasSuavesCache;
            }

            string nombre = shader.name ?? "(sin nombre)";
            int entradas = data.Count;
            int recortadas = 0;
            var motivosLocales = new Dictionary<string, int>(StringComparer.Ordinal);

            if (EsShaderRecortado(nombre))
            {
                recortadas = entradas;
                motivosLocales["shader:" + nombre] = entradas;
                data.Clear();
            }
            else
            {
                for (int i = data.Count - 1; i >= 0; i--)
                {
                    ShaderKeyword[] kws = data[i].shaderKeywordSet.GetShaderKeywords();
                    string motivo = null;
                    for (int k = 0; k < kws.Length; k++)
                    {
                        string nombreKw = kws[k].name;
                        if (string.IsNullOrEmpty(nombreKw)) continue;
                        if (KeywordsSiempreRecortadas.Contains(nombreKw))
                        {
                            motivo = "keyword:" + nombreKw;
                            break;
                        }
                        if (!soportaSuaves && KeywordsSombrasSuaves.Contains(nombreKw))
                        {
                            motivo = "keyword:" + nombreKw;
                            break;
                        }
                    }

                    if (motivo != null)
                    {
                        data.RemoveAt(i);
                        recortadas++;
                        motivosLocales[motivo] = motivosLocales.TryGetValue(motivo, out int prev) ? prev + 1 : 1;
                    }
                }
            }

            lock (Candado)
            {
                totalEntradas += entradas;
                totalRecortadas += recortadas;
                totalConservadas += (entradas - recortadas);

                if (porShader.TryGetValue(nombre, out var cur))
                    porShader[nombre] = (cur.entradas + entradas, cur.recortadas + recortadas);
                else
                    porShader[nombre] = (entradas, recortadas);

                foreach (var kv in motivosLocales)
                    porMotivo[kv.Key] = porMotivo.TryGetValue(kv.Key, out long prevM) ? prevM + kv.Value : kv.Value;
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            try
            {
                Directory.CreateDirectory("Logs");
                var sb = new StringBuilder(4096);
                lock (Candado)
                {
                    sb.AppendLine("=== RECORTE DE SHADERS EN COMPILACION (EQUIPO 43) ===");
                    sb.AppendLine($"Fecha UTC: {DateTime.UtcNow:O}");
                    sb.AppendLine($"URP soporta sombras suaves: {soportaSombrasSuavesCache}");
                    sb.AppendLine($"Variantes recibidas: {totalEntradas}");
                    sb.AppendLine($"Variantes recortadas: {totalRecortadas}");
                    sb.AppendLine($"Variantes conservadas: {totalConservadas}");
                    sb.AppendLine();
                    sb.AppendLine("--- TOP MOTIVOS DE RECORTE ---");
                    foreach (var kv in porMotivo.OrderByDescending(x => x.Value).Take(30))
                        sb.AppendLine($"  {kv.Value,8}  {kv.Key}");
                    sb.AppendLine();
                    sb.AppendLine("--- RESUMEN POR SHADER (recortadas / recibidas) ---");
                    foreach (var kv in porShader.OrderByDescending(x => x.Value.recortadas).ThenByDescending(x => x.Value.entradas))
                        sb.AppendLine($"  {kv.Value.recortadas,6} / {kv.Value.entradas,-6} (quedan {kv.Value.entradas - kv.Value.recortadas,5})  {kv.Key}");
                }
                File.WriteAllText("Logs/recorte-shaders-43.txt", sb.ToString(), new UTF8Encoding(false));
                Debug.Log($"[Port-Semblant][43] Recorte de shaders: {totalRecortadas} recortadas de {totalEntradas} (quedan {totalConservadas}).");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant][43] No se pudo escribir Logs/recorte-shaders-43.txt: " + e);
            }
        }

        [MenuItem("Port-Semblant/Optimización 43/Aplicar ajustes de recorte de compilación")]
        public static void AplicarAjustesDeCompilacion()
        {
            // 1. GraphicsSettings: sin shaders Built-in RP no usados (el proyecto usa URP),
            //    sin shaders de video, sin lightmaps horneados y solo niebla lineal.
            var gs = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            FijarInt(gs, "m_Deferred.m_Mode", 0);
            FijarInt(gs, "m_DeferredReflections.m_Mode", 0);
            FijarInt(gs, "m_ScreenSpaceShadows.m_Mode", 0);
            FijarInt(gs, "m_DepthNormals.m_Mode", 0);
            FijarInt(gs, "m_MotionVectors.m_Mode", 0);
            FijarInt(gs, "m_LightHalo.m_Mode", 0);
            FijarInt(gs, "m_LensFlare.m_Mode", 0);
            FijarInt(gs, "m_VideoShadersIncludeMode", 0);
            FijarInt(gs, "m_LightmapStripping", 1);
            FijarBool(gs, "m_LightmapKeepPlain", false);
            FijarBool(gs, "m_LightmapKeepDirCombined", false);
            FijarBool(gs, "m_LightmapKeepDynamicPlain", false);
            FijarBool(gs, "m_LightmapKeepDynamicDirCombined", false);
            FijarBool(gs, "m_LightmapKeepShadowMask", false);
            FijarBool(gs, "m_LightmapKeepSubtractive", false);
            FijarInt(gs, "m_FogStripping", 1);
            FijarBool(gs, "m_FogKeepLinear", true);
            FijarBool(gs, "m_FogKeepExp", false);
            FijarBool(gs, "m_FogKeepExp2", false);
            gs.ApplyModifiedPropertiesWithoutUndo();

            // 2. PlayerSettings: recorte medio de código gestionado (con Assets/PortSemblant/link.xml). Los canales de malla
            //    no se recortan: el juego cambia materiales durante la partida.
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.stripUnusedMeshComponents = false;

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant][43] Ajustes de recorte de compilación aplicados (GraphicsSettings + ManagedStrippingLevel.Medium).");
        }

        public static void AplicarYCompilarConDetalle()
        {
            AplicarAjustesDeCompilacion();
            InformeDeCompilacion43.CompilarConDetalle();
        }

        static void FijarInt(SerializedObject so, string prop, int valor)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null && p.intValue != valor) p.intValue = valor;
        }

        static void FijarBool(SerializedObject so, string prop, bool valor)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null && p.boolValue != valor) p.boolValue = valor;
        }
    }
}
