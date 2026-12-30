// Cristal transparente del ventanal de la oficina vacía de Le Catalogue.
// Deja ver la ciudad tendida y el cielo detrás cuando se despegan las copias impresas.
Shader "PortSemblant/Mundo4/VidrioOficina"
{
    Properties
    {
        _Color ("Tinte del cristal", Color) = (0.86, 0.85, 0.80, 0.13)
        _Brillo ("Fuerza del reflejo diagonal", Range(0, 0.4)) = 0.11
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "VidrioOficina"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Brillo;
            CBUFFER_END

            struct Entrada
            {
                float4 posOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Paso
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
            };

            Paso Vert(Entrada e)
            {
                Paso s;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.posCS = TransformWorldToHClip(s.posWS);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                // Bandas diagonales suaves de cristal antiguo para que el vidrio siga existiendo sin tapar la ciudad.
                float diag = frac((s.posWS.x * 0.22 + s.posWS.y * 0.34));
                float franjaA = smoothstep(0.16, 0.20, diag) * (1.0 - smoothstep(0.24, 0.28, diag));
                float franjaB = smoothstep(0.32, 0.34, diag) * (1.0 - smoothstep(0.36, 0.38, diag)) * 0.6;
                half brillo = (half)(franjaA + franjaB) * _Brillo;
                half3 col = lerp(_Color.rgb, half3(0.96, 0.94, 0.88), saturate(brillo * 3.0));
                half alfa = saturate(_Color.a + brillo);
                return half4(col, alfa);
            }
            ENDHLSL
        }
    }
}
