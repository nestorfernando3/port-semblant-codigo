// Nube de pensamiento de tinta (sin hoja ni rectángulo de papel) con cola de burbujas hacia la cabeza.
// Al defraudarse, dos trazos en cruz tachan el icono y la nube se deshace en gotas de tinta.
Shader "PortSemblant/NubePensamiento"
{
    Properties
    {
        _MainTex ("Icono (R tinta, G aguada)", 2D) = "black" {}
        _Tachado ("Tachado al defraudarse", Range(0, 1)) = 0
        _Deshacer ("Deshacerse en tinta", Range(0, 1)) = 0
        _Opacidad ("Opacidad", Range(0, 1)) = 1
        _TinteAcuarela ("Tinte al alegrarse", Color) = (1, 1, 1, 0)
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
                float _Tachado;
                float _Deshacer;
                float _Opacidad;
                half4 _TinteAcuarela;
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

            // Distancia firmada (< 0 dentro) de un óvalo suave.
            float SdOvalo(float2 p, float2 c, float2 r)
            {
                float2 q = (p - c) / r;
                return (length(q) - 1.0) * min(r.x, r.y);
            }

            // Distancia a un segmento para dibujar los trazos de tachado.
            float SdSegmento(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                float h = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-5));
                return length(pa - ba * h);
            }

            half4 Frag(Paso s) : SV_Target
            {
                float paso = floor(_Time.y * 4.0) * 1.17 * (1.0 - _PSReducirMovimiento);
                float2 uv = s.uv;
                float2 temblor = float2(
                    Ruido(float3(uv * 9.0, paso)) - 0.5,
                    Ruido(float3(uv * 9.0 + 6.3, paso)) - 0.5) * 0.011;
                float2 p = uv + temblor;

                // Silueta de nube orgánica formada por 6 lóbulos en la zona superior (y en [0.28, 0.94]).
                float dNube = SdOvalo(p, float2(0.50, 0.61), float2(0.32, 0.22));
                dNube = min(dNube, SdOvalo(p, float2(0.25, 0.57), float2(0.18, 0.18)));
                dNube = min(dNube, SdOvalo(p, float2(0.75, 0.57), float2(0.18, 0.18)));
                dNube = min(dNube, SdOvalo(p, float2(0.37, 0.75), float2(0.19, 0.16)));
                dNube = min(dNube, SdOvalo(p, float2(0.64, 0.75), float2(0.19, 0.16)));
                dNube = min(dNube, SdOvalo(p, float2(0.50, 0.45), float2(0.27, 0.14)));

                // Cola de dos burbujas pequeñas hacia la cabeza de la persona.
                float dBurbuja1 = SdOvalo(p, float2(0.45, 0.20), float2(0.068, 0.062));
                float dBurbuja2 = SdOvalo(p, float2(0.50, 0.08), float2(0.042, 0.038));
                float dForma = min(dNube, min(dBurbuja1, dBurbuja2));

                float interior = 1.0 - smoothstep(-0.015, 0.012, dForma);
                float borde = smoothstep(-0.042, -0.014, dForma) * (1.0 - smoothstep(0.004, 0.026, dForma));

                // Icono centrado dentro de los lóbulos de la nube.
                float2 uvIcono = (uv - float2(0.16, 0.34)) / float2(0.68, 0.54);
                float dentroIcono = step(0.0, uvIcono.x) * step(uvIcono.x, 1.0) * step(0.0, uvIcono.y) * step(uvIcono.y, 1.0);
                float4 dibujo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uvIcono)) * dentroIcono;

                // Dos trazos en cruz al defraudarse.
                float tacha = 0.0;
                if (_Tachado > 0.01)
                {
                    float t1 = saturate(_Tachado * 2.0);
                    float t2 = saturate((_Tachado - 0.35) * 2.0);
                    float2 a1 = float2(0.24, 0.80);
                    float2 b1 = lerp(a1, float2(0.76, 0.42), t1);
                    float2 a2 = float2(0.76, 0.80);
                    float2 b2 = lerp(a2, float2(0.24, 0.42), t2);
                    float s1 = 1.0 - smoothstep(0.016, 0.032, SdSegmento(p, a1, b1));
                    float s2 = t2 > 0.01 ? (1.0 - smoothstep(0.016, 0.032, SdSegmento(p, a2, b2))) : 0.0;
                    tacha = saturate(max(s1, s2)) * interior;
                }

                // Disolución orgánica en motas de tinta al deshacerse.
                float disolucion = 1.0;
                if (_Deshacer > 0.01)
                {
                    float r = Ruido(float3(uv * 16.0, 4.2));
                    disolucion = smoothstep(_Deshacer * 1.15 - 0.18, _Deshacer * 1.15 + 0.14, r);
                }

                // Interior translúcido de vaho/aguada (no hoja opaca) y contorno + icono en tinta oscura.
                half3 vaho = ValorAColor(0.95);
                vaho = lerp(vaho, _TinteAcuarela.rgb, _TinteAcuarela.a * 0.40);
                half3 aguada = ValorAColor(0.56);
                half3 tinta = ValorAColor(0.02);

                float trazoIcono = saturate(dibujo.r * 1.15);
                float tintaTotal = saturate(max(max(borde * 0.92, trazoIcono), tacha));
                half3 color = lerp(vaho, aguada, dibujo.g * 0.72 * interior);
                color = lerp(color, tinta, tintaTotal);

                // Alfa suave en el relleno (0,64) y casi opaco en los trazos de tinta (0,96): nunca parece un rectángulo de papel.
                float alfaBase = max(interior * 0.64, tintaTotal * 0.96);
                float alfa = alfaBase * disolucion * _Opacidad;
                clip(alfa - 0.02);
                return half4(color, alfa);
            }
            ENDHLSL
        }
    }
}
