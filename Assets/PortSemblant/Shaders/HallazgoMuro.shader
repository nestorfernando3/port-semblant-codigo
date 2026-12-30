// Hoja de papel con borde rasgado y un fragmento a color de los dibujos de Néstor pegado en el muro del mercado.
Shader "PortSemblant/HallazgoMuro"
{
    Properties
    {
        _MainTex ("Fragmento a color", 2D) = "white" {}
        _Opacidad ("Opacidad", Range(0, 1)) = 1
        _Semilla ("Semilla de rasgado", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        #include "Tinta.hlsl"

        float4 _PSPapel;
        float4 _PSTinta;
        float  _PSNiebla;

        sampler2D _MainTex;
        float _Opacidad;
        float _Semilla;

        struct Entrada { float4 posOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Paso { float4 posCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; float niebla : TEXCOORD2; };

        Paso Vert(Entrada e)
        {
            Paso s;
            float3 ws = TransformObjectToWorld(e.posOS.xyz);
            s.posCS = TransformWorldToHClip(ws);
            s.normalWS = TransformObjectToWorldNormal(e.normalOS);
            s.uv = e.uv;
            s.niebla = ComputeFogFactor(s.posCS.z);
            return s;
        }

        float MascaraHoja(float2 uv, out float distBorde)
        {
            float rasgado = (Ruido(float3(uv * 18.0, 3.7 + _Semilla * 1.9)) - 0.5) * 0.042
                          + (Ruido(float3(uv * 42.0, 7.1 + _Semilla * 2.3)) - 0.5) * 0.016;
            distBorde = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y)) + rasgado;
            float hoja = smoothstep(0.015, 0.036, distBorde);
            clip(hoja * _Opacidad - 0.02);
            return hoja;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            half4 Frag(Paso s) : SV_Target
            {
                float distBorde;
                float hoja = MascaraHoja(s.uv, distBorde);

                float grano = (Ruido(float3(s.uv * 54.0, 1.9 + _Semilla)) - 0.5) * 0.045;
                half3 papel = SRGBToLinear(_PSPapel.rgb) * (0.97 + grano);
                half3 tinta = SRGBToLinear(lerp(_PSTinta.rgb, _PSPapel.rgb, 0.05));

                float2 uvImg = (s.uv - 0.085) / 0.83;
                float dentroImg = step(0.0, uvImg.x) * step(uvImg.x, 1.0) * step(0.0, uvImg.y) * step(uvImg.y, 1.0);
                half3 img = tex2D(_MainTex, saturate(uvImg)).rgb;
                img = lerp(img, img * (0.98 + grano * 0.5), 0.30);

                float borde = (1.0 - smoothstep(0.036, 0.056, distBorde)) * hoja;
                float distTachuela = length(s.uv - float2(0.50, 0.945));
                float tachuela = 1.0 - smoothstep(0.022, 0.034, distTachuela);

                half3 col = lerp(papel, img, dentroImg);
                col = lerp(col, tinta, saturate(borde * 0.52 + tachuela * 0.85));

                float cercania = ComputeFogIntensity(s.niebla);
                half3 nieblaCol = SRGBToLinear(_PSPapel.rgb) * _PSNiebla;
                col = lerp(nieblaCol, col, cercania);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            Cull Off ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half Frag(Paso s) : SV_Target { float d; MascaraHoja(s.uv, d); return s.posCS.z; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(Paso s) : SV_Target { float d; MascaraHoja(s.uv, d); return float4(normalize(s.normalWS), 0); }
            ENDHLSL
        }
    }
}
