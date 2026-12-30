// Hoja de papel con borde rasgado para dibujos sueltos, cometa, estampados y hueco guía en letreros.
// Cuando _HaloAlcance > 0 muestra un halo pulsante de tinta alrededor; cuando _ModoHueco > 0,5 dibuja solo
// el hueco punteado y el contorno guía del dibujo que se lleva.
Shader "PortSemblant/DibujoPapel"
{
    Properties
    {
        _MainTex ("Dibujo (R tinta, G aguada)", 2D) = "black" {}
        _Foco ("Destacado", Range(0, 1)) = 0
        _HaloAlcance ("Halo de tinta al alcance", Range(0, 1)) = 0
        _ModoHueco ("Modo hueco en letrero", Range(0, 1)) = 0
        _Arrugado ("Arrugado", Range(0, 1)) = 0
        _Estampado ("Golpe de tinta", Range(0, 1)) = 0
        _Opacidad ("Opacidad", Range(0, 1)) = 1
        _TintePapel ("Tinte cálido", Color) = (1, 1, 1, 0)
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
                float _Foco;
                float _HaloAlcance;
                float _ModoHueco;
                float _Arrugado;
                float _Estampado;
                float _Opacidad;
                half4 _TintePapel;
            CBUFFER_END

            struct Entrada { float4 posOS : POSITION; float2 uv : TEXCOORD0; };
            struct Paso { float4 posCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Paso Vert(Entrada e)
            {
                Paso s;
                float3 pos = e.posOS.xyz;
                if (_Arrugado > 0.01)
                {
                    float pliegue = sin(e.uv.x * 16.0 + e.uv.y * 11.0) * 0.045 * _Arrugado;
                    pos.z += pliegue;
                }
                s.posCS = TransformObjectToHClip(pos);
                s.uv = e.uv;
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float paso = floor(_Time.y * 4.0) * 1.17 * (1.0 - _PSReducirMovimiento);
                float2 temblor = float2(
                    Ruido(float3(s.uv * 10.0, paso)) - 0.5,
                    Ruido(float3(s.uv * 10.0 + 7.1, paso)) - 0.5) * 0.008;

                // Modo hueco en el letrero: velo de papel translúcido, marco punteado nítido y contorno guía del dibujo llevado.
                if (_ModoHueco > 0.5)
                {
                    float2 uvH = saturate(s.uv + temblor);
                    float distB = min(min(uvH.x, 1.0 - uvH.x), min(uvH.y, 1.0 - uvH.y));
                    float perim = (uvH.x + uvH.y) * 14.0 + _Time.y * 1.4 * (1.0 - _PSReducirMovimiento);
                    float guion = step(0.36, frac(perim));
                    float marcoPunteado = (1.0 - smoothstep(0.045, 0.085, distB)) * smoothstep(0.005, 0.022, distB) * guion;
                    float4 dibH = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate((uvH - 0.11) / 0.78));
                    float pulso = lerp(0.84, 1.0, 0.5 + 0.5 * sin(_Time.y * 4.8 * (1.0 - _PSReducirMovimiento)));
                    float contorno = max(marcoPunteado * 0.98, dibH.r * 0.86);
                    half3 tintaH = ValorAColor(0.02);
                    half3 veloPapel = ValorAColor(0.955);
                    half3 colH = lerp(veloPapel, tintaH, contorno);
                    float interior = smoothstep(0.015, 0.045, distB);
                    float alfaH = max(0.76 * interior, contorno * 0.96) * pulso * _Opacidad;
                    clip(alfaH - 0.02);
                    return half4(colH, alfaH);
                }

                // Reservamos un borde exterior (0,10) para que el halo de tinta lata por fuera de la hoja rasgada.
                float2 uvHoja = (s.uv - 0.10) / 0.80;
                float2 uv = uvHoja + temblor;
                if (_Arrugado > 0.01)
                {
                    float2 pliegueUv = float2(
                        sin(uvHoja.y * 19.0 + 1.3) * 0.035,
                        cos(uvHoja.x * 17.0 + 2.1) * 0.035) * _Arrugado;
                    uv += pliegueUv;
                }

                float rasgado = (Ruido(float3(s.uv * 16.0, 5.4)) - 0.5) * 0.055
                              + (Ruido(float3(s.uv * 38.0, 8.2)) - 0.5) * 0.022;
                float distBorde = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y)) + rasgado;

                // Esquina superior derecha doblada/rasgada a mano para leer de un vistazo la hoja suelta.
                float esquina = (uv.x + uv.y) - 1.84 + rasgado * 0.4;
                float recorte = smoothstep(-0.01, 0.024, distBorde) * (1.0 - smoothstep(0.0, 0.025, esquina));

                // Halo de tinta que late por fuera de la hoja cuando está al alcance para atraparse.
                float halo = 0.0;
                if (_HaloAlcance > 0.01)
                {
                    float latido = lerp(0.55, 1.0, 0.5 + 0.5 * sin(_Time.y * 6.5 * (1.0 - _PSReducirMovimiento)));
                    float onda = _HaloAlcance * latido;
                    float fuera = -distBorde;
                    float anillo = smoothstep(-0.015, 0.018, fuera) * (1.0 - smoothstep(0.035, 0.095 + onda * 0.035, fuera));
                    float granoHalo = 0.72 + 0.28 * Ruido(float3(s.uv * 24.0, paso));
                    halo = anillo * onda * granoHalo;
                }

                float2 uvMuestra = saturate((uv - 0.06) / 0.88);
                float4 dibujo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvMuestra);
                float grano = (Ruido(float3(s.uv * 48.0, 2.0)) - 0.5) * 0.06;

                float grosorMarco = lerp(0.036, 0.075, max(_Foco, _Estampado));
                float marco = (1.0 - smoothstep(grosorMarco * 0.45, grosorMarco, distBorde)) * recorte;

                half3 papel = ValorAColor(0.955 + grano);
                papel = lerp(papel, _TintePapel.rgb, _TintePapel.a * 0.35);
                half3 aguada = ValorAColor(0.62 + grano);
                half3 tinta = ValorAColor(0.02);

                float doblez = abs(sin((uv.x * 5.2 + uv.y * 3.8) * 3.14159)) * abs(cos((uv.x * 3.1 - uv.y * 4.7) * 3.14159));
                float sombraPliegue = smoothstep(0.55, 0.92, 1.0 - doblez) * _Arrugado * 0.42;
                papel *= 1.0 - sombraPliegue;

                half3 colorHoja = lerp(papel, aguada, dibujo.g * 0.78);
                float trazo = saturate(max(dibujo.r * 1.15, marco * lerp(0.75, 1.0, max(_Foco, _Estampado))));
                colorHoja = lerp(colorHoja, tinta, trazo);

                if (_Estampado > 0.01)
                {
                    float salpicadura = smoothstep(0.58, 0.85, Ruido(float3(s.uv * 28.0, 9.1))) * marco * _Estampado;
                    colorHoja = lerp(colorHoja, tinta, salpicadura * 0.85);
                }

                half3 colorFinal = lerp(tinta, colorHoja, recorte);
                float alfa = saturate(max(recorte * 0.98, halo * 0.90)) * _Opacidad;
                clip(alfa - 0.02);
                return half4(colorFinal, alfa);
            }
            ENDHLSL
        }
    }
}
