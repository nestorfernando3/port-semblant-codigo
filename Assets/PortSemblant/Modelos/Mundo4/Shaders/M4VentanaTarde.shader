// Ventanas encendidas al atardecer en la ciudad tendida (una sola malla combinada).
// Brillo cálido contenido de lámpara interior integrado con la niebla del horizonte.
Shader "PortSemblant/Mundo4/VentanaTarde"
{
    Properties
    {
        _ColorCalido ("Color cálido principal", Color) = (0.98, 0.78, 0.36, 1)
        _ColorSuave ("Color suave secundario", Color) = (0.96, 0.62, 0.28, 1)
        _Brillo ("Intensidad", Range(0.5, 2.0)) = 1.15
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+1" "RenderType" = "Opaque" }
        Pass
        {
            Name "VentanaTarde"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorCalido;
                float4 _ColorSuave;
                float _Brillo;
            CBUFFER_END

            struct Entrada
            {
                float4 posOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Paso
            {
                float4 posCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float tono : TEXCOORD1;
                float niebla : TEXCOORD2;
            };

            Paso Vert(Entrada e)
            {
                Paso s;
                float3 ws = TransformObjectToWorld(e.posOS.xyz);
                s.posCS = TransformWorldToHClip(ws);
                s.uv = e.uv;
                s.tono = e.color.r;
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float2 d = abs(s.uv - 0.5) * 2.0;
                float centro = 1.0 - saturate(max(d.x, d.y) * 0.35);
                half3 baseCol = lerp(_ColorSuave.rgb, _ColorCalido.rgb, s.tono);
                half3 col = baseCol * (_Brillo * (0.88 + 0.16 * centro));
                // Atenúa ligeramente la niebla para que las ventanas sigan leyéndose como puntos tibios de vida.
                half3 conNiebla = MixFog(col, s.niebla);
                return half4(lerp(col, conNiebla, 0.55), 1.0);
            }
            ENDHLSL
        }
    }
}
