// Columnas finas de humo de atardecer sobre la ciudad tendida (una sola malla, 1 draw call).
// Oscila con suavidad en la brisa marina y se detiene al activar reducción de movimiento.
Shader "PortSemblant/Mundo4/HumoCiudad"
{
    Properties
    {
        _Color ("Tinte del humo", Color) = (0.86, 0.84, 0.79, 0.58)
        _Oscuro ("Tinte de base", Color) = (0.48, 0.47, 0.45, 0.65)
        _Brisa ("Amplitud de brisa", Range(0, 2)) = 0.65
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Name "HumoCiudad"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _Oscuro;
                float _Brisa;
            CBUFFER_END

            float _PSReducirMovimiento;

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
                float semilla : TEXCOORD1;
                float niebla : TEXCOORD2;
            };

            Paso Vert(Entrada e)
            {
                Paso s;
                float calma = 1.0 - saturate(_PSReducirMovimiento);
                float t = _Time.y * 0.55 * calma;
                float sem = e.color.r * 13.7;
                float3 pos = e.posOS.xyz;
                float h = saturate(e.uv.y);
                float onda = sin(t + h * 4.2 + sem) * 0.65 + sin(t * 1.7 + h * 7.5 + sem * 2.1) * 0.35;
                pos.x += onda * _Brisa * h * h;
                pos.z += cos(t * 0.8 + h * 3.4 + sem) * _Brisa * 0.35 * h * h;

                float3 ws = TransformObjectToWorld(pos);
                s.posCS = TransformWorldToHClip(ws);
                s.uv = e.uv;
                s.semilla = sem;
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float calma = 1.0 - saturate(_PSReducirMovimiento);
                float t = _Time.y * 0.28 * calma;
                float u = s.uv.x;
                float v = s.uv.y;

                // Desplaza el eje ligeramente para romper la rigidez del listón.
                float desv = sin(v * 7.0 - t * 2.0 + s.semilla) * 0.14 * v;
                float dist = abs(u - 0.5 + desv) * 2.0;
                float borde = 1.0 - smoothstep(0.15, 1.0, dist);
                float altura = smoothstep(0.0, 0.12, v) * (1.0 - smoothstep(0.55, 1.0, v));

                // Vetas sutiles ascendentes de humo aguado.
                float wisp = 0.72 + 0.28 * sin(v * 18.0 - t * 3.6 + s.semilla + u * 5.0);
                float alfa = borde * altura * wisp * lerp(_Oscuro.a, _Color.a, smoothstep(0.0, 0.6, v));
                if (alfa < 0.01) discard;

                half3 col = lerp(_Oscuro.rgb, _Color.rgb, smoothstep(0.0, 0.55, v));
                col = MixFog(col, s.niebla);
                return half4(col, alfa);
            }
            ENDHLSL
        }
    }
}
