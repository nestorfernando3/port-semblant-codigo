// Sombra suave a contraluz sobre la cara inferior de los toldos del Mercado.
// Deja leer desde abajo las siluetas de lo que reposa encima de la lona (un gato, un zapato, una botella o un dibujo).
Shader "PortSemblant/SombraToldo"
{
    Properties
    {
        _MainTex ("Silueta (R tinta, G cuerpo)", 2D) = "white" {}
        _Opacidad ("Opacidad de sombra", Range(0, 1)) = 0.72
        _Blando ("Suavidad de borde", Range(0.05, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Tinta.hlsl"
            #include "Pintura.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _Opacidad;
                float _Blando;
            CBUFFER_END

            struct Entrada { float4 posOS : POSITION; float2 uv : TEXCOORD0; };
            struct Paso { float4 posCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Paso Vert(Entrada e)
            {
                Paso s;
                s.posCS = TransformObjectToHClip(e.posOS.xyz);
                s.uv = e.uv;
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float2 off = float2(0.018, 0.018) * _Blando;
                float4 c0 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv);
                float4 c1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv + float2(off.x, 0.0));
                float4 c2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv - float2(off.x, 0.0));
                float4 c3 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv + float2(0.0, off.y));
                float4 c4 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv - float2(0.0, off.y));

                float sil = (max(c0.r, c0.g * 0.85) * 0.40
                           + max(c1.r, c1.g * 0.85) * 0.15
                           + max(c2.r, c2.g * 0.85) * 0.15
                           + max(c3.r, c3.g * 0.85) * 0.15
                           + max(c4.r, c4.g * 0.85) * 0.15);

                float grano = 0.82 + 0.18 * Ruido(float3(s.uv * 22.0, 3.7));
                float alfa = smoothstep(0.08, 0.52, sil) * _Opacidad * grano;
                clip(alfa - 0.02);
                half3 tintaSombra = ValorAColor(0.07);
                return half4(tintaSombra, alfa);
            }
            ENDHLSL
        }
    }
}
