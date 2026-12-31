using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PortSemblant.Edicion
{
    /// <summary>Ajustes de proyecto reproducibles. Se ejecuta una vez al crear el proyecto o para restaurarlos.</summary>
    public static class ConfigurarProyecto
    {
        public const string RutaRender = "Assets/PortSemblant/Settings/PortSemblant_Renderer.asset";
        public const string RutaUrp = "Assets/PortSemblant/Settings/PortSemblant_URP.asset";

        // Ajustes gráficos verificados para Port-Semblant (deben coincidir exactamente con Settings/*.asset).
        public const RenderingMode ModoRenderizado = RenderingMode.Forward;
        public const IntermediateTextureMode ModoTexturaIntermedia = IntermediateTextureMode.Auto;
        public const bool RecibirSombraTransparentes = false;
        public const bool UsarTexturaProfundidad = true;
        public const bool UsarHdr = false;
        public const int MuestrasMsaa = 2;
        public const int ResolucionSombraPrincipal = 2048;
        public const int CascadasSombra = 2;
        public const float DistanciaSombra = 65f;
        public const float CorteDosCascadas = 0.28f;
        public const bool SoportarSombrasSuaves = false;
        public const LightRenderingMode ModoLucesAdicionales = LightRenderingMode.Disabled;
        public const int LimiteLucesAdicionales = 0;
        public const bool SoportarCookiesLuz = false;
        public const bool AtlasSondasReflexion = false;
        public const bool SoportarHuecosTerreno = false;
        public const bool FundidoLod = false;
        public const bool SoportarIluminacionMixta = false;
        public const bool DestellosDatos = false;
        public const bool DestellosPantalla = false;
        public const bool RendimientoAdaptativo = false;

        [MenuItem("Port-Semblant/1. Configurar proyecto")]
        public static void Ejecutar()
        {
            PlayerSettings.companyName = ConstruirIcono.NombreAplicacion;
            PlayerSettings.productName = ConstruirIcono.NombreAplicacion;
            PlayerSettings.bundleVersion = ConstruirIcono.VersionAplicacion;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.portsemblant.juego");
            ConstruirIcono.Aplicar();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";

            // 1 = Input System; el cambio surte efecto al reiniciar el editor.
            var ajustes = new SerializedObject(Resources.FindObjectsOfTypeAll<PlayerSettings>().First());
            ajustes.FindProperty("activeInputHandler").intValue = 1;
            ajustes.ApplyModifiedPropertiesWithoutUndo();

            UniversalRenderPipelineAsset urp = AplicarAjustesGraficos();

            GraphicsSettings.defaultRenderPipeline = urp;
            int nivel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(nivel, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Proyecto configurado.");
        }

        /// <summary>Aplica únicamente los ajustes de URP y del renderizador en Settings/, sin tocar ProjectSettings/.</summary>
        public static UniversalRenderPipelineAsset AplicarAjustesGraficos()
        {
            var datos = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RutaRender);
            if (!datos)
            {
                datos = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(datos, RutaRender);
            }
            datos.renderingMode = ModoRenderizado;
            datos.intermediateTextureMode = ModoTexturaIntermedia;
            datos.shadowTransparentReceive = RecibirSombraTransparentes;
            EditorUtility.SetDirty(datos);

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RutaUrp);
            if (!urp)
            {
                urp = UniversalRenderPipelineAsset.Create(datos);
                AssetDatabase.CreateAsset(urp, RutaUrp);
            }
            urp.supportsCameraDepthTexture = UsarTexturaProfundidad;
            urp.supportsHDR = UsarHdr;
            urp.msaaSampleCount = MuestrasMsaa;
            urp.shadowDistance = DistanciaSombra;
            urp.shadowCascadeCount = CascadasSombra;
            urp.cascade2Split = CorteDosCascadas;
            urp.mainLightShadowmapResolution = ResolucionSombraPrincipal;
            urp.maxAdditionalLightsCount = LimiteLucesAdicionales;
            urp.useAdaptivePerformance = RendimientoAdaptativo;

            var soUrp = new SerializedObject(urp);
            FijarBool(soUrp, "m_SoftShadowsSupported", SoportarSombrasSuaves);
            FijarInt(soUrp, "m_AdditionalLightsRenderingMode", (int)ModoLucesAdicionales);
            FijarInt(soUrp, "m_AdditionalLightsPerObjectLimit", LimiteLucesAdicionales);
            FijarBool(soUrp, "m_SupportsLightCookies", SoportarCookiesLuz);
            FijarBool(soUrp, "m_ReflectionProbeAtlas", AtlasSondasReflexion);
            FijarBool(soUrp, "m_SupportsTerrainHoles", SoportarHuecosTerreno);
            FijarBool(soUrp, "m_EnableLODCrossFade", FundidoLod);
            FijarBool(soUrp, "m_MixedLightingSupported", SoportarIluminacionMixta);
            FijarBool(soUrp, "m_SupportDataDrivenLensFlare", DestellosDatos);
            FijarBool(soUrp, "m_SupportScreenSpaceLensFlare", DestellosPantalla);
            FijarBool(soUrp, "m_UseAdaptivePerformance", RendimientoAdaptativo);
            soUrp.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(urp);
            AssetDatabase.SaveAssets();
            return urp;
        }

        static void FijarBool(SerializedObject so, string prop, bool valor)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.boolValue = valor;
        }

        static void FijarInt(SerializedObject so, string prop, int valor)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.intValue = valor;
        }

        /// <summary>Comprueba que Settings/*.asset coincide exactamente con las constantes de ConfigurarProyecto.</summary>
        public static bool AjustesGraficosCoinciden(out string diferencia)
        {
            diferencia = null;
            var datos = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RutaRender);
            if (!datos) { diferencia = "Falta PortSemblant_Renderer.asset"; return false; }
            if (datos.renderingMode != ModoRenderizado) { diferencia = $"renderingMode={datos.renderingMode} != {ModoRenderizado}"; return false; }
            if (datos.intermediateTextureMode != ModoTexturaIntermedia) { diferencia = $"intermediateTextureMode={datos.intermediateTextureMode} != {ModoTexturaIntermedia}"; return false; }
            if (datos.shadowTransparentReceive != RecibirSombraTransparentes) { diferencia = $"shadowTransparentReceive={datos.shadowTransparentReceive} != {RecibirSombraTransparentes}"; return false; }

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RutaUrp);
            if (!urp) { diferencia = "Falta PortSemblant_URP.asset"; return false; }
            if (urp.supportsCameraDepthTexture != UsarTexturaProfundidad) { diferencia = $"supportsCameraDepthTexture={urp.supportsCameraDepthTexture}"; return false; }
            if (urp.supportsHDR != UsarHdr) { diferencia = $"supportsHDR={urp.supportsHDR}"; return false; }
            if (urp.msaaSampleCount != MuestrasMsaa) { diferencia = $"msaaSampleCount={urp.msaaSampleCount}"; return false; }
            if (urp.mainLightShadowmapResolution != ResolucionSombraPrincipal) { diferencia = $"mainLightShadowmapResolution={urp.mainLightShadowmapResolution}"; return false; }
            if (urp.shadowCascadeCount != CascadasSombra) { diferencia = $"shadowCascadeCount={urp.shadowCascadeCount}"; return false; }
            if (!Mathf.Approximately(urp.cascade2Split, CorteDosCascadas)) { diferencia = $"cascade2Split={urp.cascade2Split}"; return false; }
            if (!Mathf.Approximately(urp.shadowDistance, DistanciaSombra)) { diferencia = $"shadowDistance={urp.shadowDistance}"; return false; }
            if (urp.additionalLightsRenderingMode != ModoLucesAdicionales) { diferencia = $"additionalLightsRenderingMode={urp.additionalLightsRenderingMode}"; return false; }
            if (urp.maxAdditionalLightsCount != LimiteLucesAdicionales) { diferencia = $"maxAdditionalLightsCount={urp.maxAdditionalLightsCount}"; return false; }
            if (urp.supportsLightCookies != SoportarCookiesLuz) { diferencia = $"supportsLightCookies={urp.supportsLightCookies}"; return false; }
            if (urp.reflectionProbeAtlas != AtlasSondasReflexion) { diferencia = $"reflectionProbeAtlas={urp.reflectionProbeAtlas}"; return false; }
            if (urp.supportsTerrainHoles != SoportarHuecosTerreno) { diferencia = $"supportsTerrainHoles={urp.supportsTerrainHoles}"; return false; }
            if (urp.enableLODCrossFade != FundidoLod) { diferencia = $"enableLODCrossFade={urp.enableLODCrossFade}"; return false; }
            if (urp.supportsMixedLighting != SoportarIluminacionMixta) { diferencia = $"supportsMixedLighting={urp.supportsMixedLighting}"; return false; }
            if (urp.supportDataDrivenLensFlare != DestellosDatos) { diferencia = $"supportDataDrivenLensFlare={urp.supportDataDrivenLensFlare}"; return false; }
            if (urp.supportScreenSpaceLensFlare != DestellosPantalla) { diferencia = $"supportScreenSpaceLensFlare={urp.supportScreenSpaceLensFlare}"; return false; }
            if (urp.useAdaptivePerformance != RendimientoAdaptativo) { diferencia = $"useAdaptivePerformance={urp.useAdaptivePerformance}"; return false; }

            var soUrp = new SerializedObject(urp);
            SerializedProperty propSuaves = soUrp.FindProperty("m_SoftShadowsSupported");
            if (propSuaves == null || propSuaves.boolValue != SoportarSombrasSuaves)
            {
                diferencia = $"m_SoftShadowsSupported={(propSuaves != null ? propSuaves.boolValue.ToString() : "nulo")}";
                return false;
            }
            return true;
        }

        /// <summary>Lee el estado de las variantes activas de PasadaDeTinta en el renderizador del proyecto.</summary>
        public static bool LeerEstadoPasadaDeTinta(out bool resalte, out bool tintaCorrida)
        {
            resalte = false;
            tintaCorrida = false;
            var datos = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RutaRender);
            if (!datos) return false;
            foreach (ScriptableRendererFeature f in datos.rendererFeatures)
            {
                if (f is PasadaDeTinta p && p.isActive)
                {
                    resalte = p.ResalteActivo;
                    tintaCorrida = p.TintaCorridaActiva;
                    return true;
                }
            }
            return false;
        }
    }
}
