// Luz pintada de quien madruga (ventanas encendidas, cristales de farol y charcos de luz sobre la calzada).
// Puro valor de papel en grisalla sin color cromatico ni luces por pixel extra.
Shader "PortSemblant/Muelle/LuzPapelMadrugada"
{
    Properties
    {
        _Valor ("Valor de papel luminoso", Range(0.6, 1.0)) = 0.98
        _Opacidad ("Opacidad", Range(0, 1)) = 0.72
        _SuavidadBorde ("Suavidad radial (0 cuadro ventana, 1 halo)", Range(0, 1)) = 0.85
        _Semilla ("Semilla de pincelada", Float) = 2.1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+1" "RenderType" = "Transparent" }
        Pass
        {
            Name "LuzPapel"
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
                float _Valor;
                float _Opacidad;
                float _SuavidadBorde;
                float _Semilla;
            CBUFFER_END

            struct Entrada { float4 posOS : POSITION; float2 uv : TEXCOORD0; };
            struct Paso { float4 posCS : SV_POSITION; float2 uv : TEXCOORD0; float niebla : TEXCOORD1; };

            Paso Vert(Entrada e)
            {
                Paso s;
                s.posCS = TransformObjectToHClip(e.posOS.xyz);
                s.uv = e.uv;
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float2 p = s.uv * 2.0 - 1.0;
                float r = length(p);
                float grano = Ruido(float3(s.uv * 11.0, _Semilla));

                // Modo ventana (suavidad baja) o halo suave pintado sobre suelo/aire (suavidad alta).
                float caja = (1.0 - smoothstep(0.84, 0.98, max(abs(p.x), abs(p.y)) + (grano - 0.5) * 0.08));
                float halo = (1.0 - smoothstep(0.12, 0.96, r + (grano - 0.5) * 0.16));
                float forma = lerp(caja, halo * halo, _SuavidadBorde);

                float alfa = forma * _Opacidad;
                if (alfa < 0.008) discard;

                float valor = saturate(_Valor - (1.0 - grano) * 0.06);
                half3 col = ValorAColor(valor);
                return half4(MixFog(col, s.niebla), saturate(alfa));
            }
            ENDHLSL
        }
    }
}
