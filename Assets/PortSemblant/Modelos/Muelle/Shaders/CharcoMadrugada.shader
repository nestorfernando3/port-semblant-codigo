// Charco de madrugada en el suelo del Regreso: aguada clara que devuelve el cielo palido
// en franjas pintadas con borde humedo de tinta nitido. Sin color propio ni luces extra.
Shader "PortSemblant/Muelle/CharcoMadrugada"
{
    Properties
    {
        _Opacidad ("Opacidad del charco", Range(0, 1)) = 0.86
        _ValorReflejo ("Claridad del cielo reflejado", Range(0.5, 1.0)) = 0.93
        _Semilla ("Semilla de forma", Float) = 1.7
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Name "CharcoPintado"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../../Shaders/Tinta.hlsl"
            #include "../../../Shaders/Pintura.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Opacidad;
                float _ValorReflejo;
                float _Semilla;
            CBUFFER_END

            struct Entrada { float4 posOS : POSITION; float2 uv : TEXCOORD0; };
            struct Paso { float4 posCS : SV_POSITION; float2 uv : TEXCOORD0; float niebla : TEXCOORD1; float3 posWS : TEXCOORD2; };

            Paso Vert(Entrada e)
            {
                Paso s;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.posCS = TransformWorldToHClip(s.posWS);
                s.uv = e.uv;
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float2 p = s.uv * 2.0 - 1.0;
                float ang = atan2(p.y, p.x);
                float r = length(p);
                float bordeOrg = (Ruido(float3(cos(ang) * 2.2 + _Semilla, sin(ang) * 2.2, _Semilla * 0.7)) - 0.5) * 0.34
                               + (Ruido(float3(p * 4.5, _Semilla + 3.1)) - 0.5) * 0.14;
                float d = r + bordeOrg;
                float cuerpo = 1.0 - smoothstep(0.70, 0.86, d);
                if (cuerpo <= 0.01) discard;

                float calma = 1.0 - _PSReducirMovimiento;
                float t = floor(_Time.y * 3.0) / 3.0 * 0.12 * calma;
                float franja = Ruido(float3(s.posWS.x * 1.4 + t, s.posWS.z * 9.5, _Semilla)) * 0.65
                             + Ruido(float3(s.posWS.x * 2.8 - t, s.posWS.z * 18.0, _Semilla + 5.0)) * 0.35;
                float brilloCielo = smoothstep(0.36, 0.68, franja);

                // Orilla oscura de tinta dibujada a mano alrededor del charco para distinguirlo como agua real.
                float orilla = smoothstep(0.58, 0.72, d) * (1.0 - smoothstep(0.75, 0.87, d));
                float valor = lerp(0.50, _ValorReflejo, brilloCielo);
                valor = lerp(valor, 0.08, orilla * 0.90);

                float alfa = cuerpo * lerp(0.74, 0.96, max(brilloCielo * 0.55, orilla)) * _Opacidad;
                half3 col = ValorAColor(saturate(valor));
                return half4(MixFog(col, s.niebla), saturate(alfa));
            }
            ENDHLSL
        }
    }
}
