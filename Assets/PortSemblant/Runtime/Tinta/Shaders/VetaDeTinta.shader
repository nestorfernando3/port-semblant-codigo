// Veta de pigmento vivo y tinta húmeda que marca un camino escalable por fachada y cornisa.
// Legible tanto en color como en grises y a 320 px: pigmento vivo de acuarela con espina capilar de tinta,
// charcos redondos con marca abierta en los extremos y brillo húmedo direccional (sin luz extra por píxel).
Shader "PortSemblant/VetaDeTinta"
{
    Properties
    {
        _PigmentoVeta ("Pigmento vivo", Color) = (0.14, 0.56, 0.68, 1)
        _Cercania ("Cercanía de la figura", Range(0, 1)) = 0
        _Opacidad ("Opacidad", Range(0, 1)) = 0.94
        _Semilla ("Semilla", Float) = 1.7
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-1" "RenderType" = "Transparent" }
        Pass
        {
            Name "VetaDeTinta"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../../../Shaders/Tinta.hlsl"
            #include "../../../Shaders/Pintura.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _PigmentoVeta;
                float _Cercania, _Opacidad, _Semilla;
            CBUFFER_END

            struct Entrada
            {
                float4 posOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;   // x: lateral (0..1), y: metros a lo largo del camino
                float2 uv2 : TEXCOORD1;  // x: avance normalizado (0..1), y: longitud total en metros
            };

            struct Paso
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float2 uv2 : TEXCOORD3;
                float niebla : TEXCOORD4;
            };

            Paso Vert(Entrada e)
            {
                Paso s;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.posCS = TransformWorldToHClip(s.posWS);
                s.uv = e.uv;
                s.uv2 = e.uv2;
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float calma = 1.0 - _PSReducirMovimiento;
                float t = _Time.y * calma;
                float u = s.uv.x * 2.0 - 1.0; // -1..1 transversal (~±0,30 m)
                float metros = s.uv.y;
                float largoTotal = max(s.uv2.y, 1.0);
                float distAbajo = metros;
                float distArriba = max(0.0, largoTotal - metros);
                float distExtremo = min(distAbajo, distArriba);

                // Charcos circulares en metros reales (0..0,48 m) en ambos extremos.
                float enExtremo = 1.0 - smoothstep(0.14, 0.56, distExtremo);
                float remate = smoothstep(0.0, 0.08, distExtremo);

                // Meandro orgánico de pincel cargado y borde capilar irregular.
                float meandro = (Ruido(float3(metros * 1.15 + _Semilla, 1.4, 3.1)) - 0.5) * 0.36
                              + sin(metros * 2.3 + _Semilla) * 0.09;
                float nBorde = (Mancha(float3(metros * 2.9 + _Semilla, u * 2.6, 4.7)) - 0.5) * 0.54;
                float hebra = Ruido(float3(u * 15.0, metros * 4.2 + _Semilla, 7.2)) * 0.60
                            + Ruido(float3(u * 34.0, metros * 7.1, 2.9)) * 0.40;

                float anchoBase = lerp(0.44, 0.80, enExtremo) + sin(metros * 3.7 + _Semilla * 2.0) * 0.07;
                float distCentro = abs(u - meandro * (1.0 - enExtremo * 0.75));
                float campo = distCentro / max(anchoBase, 0.14) + nBorde * 0.52;

                // Cuerpo de pigmento vivo + espina fina de tinta húmeda + orilla capilar de acuarela + halo claro sutil.
                float cuerpo = (1.0 - smoothstep(0.56, 0.96, campo)) * remate;
                float espinaTinta = (1.0 - smoothstep(0.08, 0.34, campo + (hebra - 0.5) * 0.24)) * remate;
                float orillaCapilar = smoothstep(0.50, 0.78, campo) * (1.0 - smoothstep(0.78, 0.99, campo)) * remate;
                float haloPapel = smoothstep(0.80, 0.98, campo) * (1.0 - smoothstep(0.98, 1.24, campo)) * remate;

                // Vetas capilares laterales que delatan tinta viva (forma distinta de cualquier sombra arquitectónica).
                float grieta = (1.0 - smoothstep(0.04, 0.15, abs(abs(u - meandro * 0.65) - 0.46 + (hebra - 0.5) * 0.18)))
                             * smoothstep(0.50, 0.80, hebra) * remate;

                // Marca circular abierta (en metros reales, siempre redonda) dentro de los charcos de entrada y salida.
                float anillo = 0.0;
                if (enExtremo > 0.05)
                {
                    float yRel = distAbajo <= distArriba ? (distAbajo - 0.24) : (0.24 - distArriba);
                    float2 q = float2(u * 0.30, yRel) / 0.17; // radio ~17 cm en metros reales
                    float rq = length(q);
                    float ang = frac((atan2(q.y, q.x) + 2.0) / TWO_PI + 1.0);
                    float abertura = smoothstep(0.08, 0.16, ang) * (1.0 - smoothstep(0.80, 0.90, ang));
                    anillo = (1.0 - smoothstep(0.10, 0.24, abs(rq - 0.68))) * abertura * enExtremo;
                }

                float mascara = saturate(cuerpo + grieta * 0.62 + haloPapel * 0.42);
                clip(mascara - 0.02);

                float grano = SAMPLE_TEXTURE2D(_PSPigmento, sampler_PSPigmento, s.posWS.xy * 1.15 + s.posWS.zy * 1.15).b;
                float noche = saturate((0.76 - _PSNiebla) / 0.30);

                half3 papel = SRGBToLinear(_PSPapel.rgb);
                half3 tinta = ValorAColor(lerp(0.05, 0.11, noche * 0.45));

                // Pigmento vivo de acuarela (azul-petróleo pintado): visible con claridad en color y con cuerpo en grises.
                half3 pigVivo = max(_PigmentoVeta.rgb, half3(0.02, 0.02, 0.02));
                float dens = lerp(0.58, 1.08, saturate(orillaCapilar * 0.9 + espinaTinta * 0.35)) * lerp(0.88, 1.14, grano);
                half3 aguadaPigmento = papel * pow(pigVivo, dens);
                half3 orillaOscura = aguadaPigmento * 0.58 + tinta * 0.42;

                half3 color = lerp(aguadaPigmento, orillaOscura, saturate(orillaCapilar * 0.72 + grieta * 0.45));
                // Espina central oscura de tinta húmeda: da contraste fuerte en grises y 320 px sin ahogar el pigmento.
                color = lerp(color, tinta, saturate(espinaTinta * 0.58));
                color = lerp(color, ValorAColor(0.95), saturate(haloPapel * 0.50 * (1.0 - cuerpo) + anillo * 0.86));

                // Brillo de tinta húmeda: reflejo especular suave sobre la veta mojada (estático en movimiento reducido).
                float3 n = normalize(s.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(s.posWS));
                Light sol = GetMainLight();
                float3 h = normalize(sol.direction + v);
                float ondaHumeda = sin(metros * 4.2 - t * 2.4) * 0.5 + 0.5;
                float spec = pow(saturate(dot(n, h)), 20.0);
                float brillo = (spec * 0.72 + pow(saturate(dot(n, v)), 3.0) * 0.15)
                             * lerp(0.75, 1.30, ondaHumeda * calma + 0.5 * (1.0 - calma))
                             * lerp(1.0, 1.70, _Cercania)
                             * saturate(espinaTinta + orillaCapilar * 0.65);
                color += papel * brillo * lerp(0.50, 0.78, _Cercania);

                float alfa = saturate(cuerpo * 0.92 + grieta * 0.55 + haloPapel * 0.34 + anillo * 0.62)
                           * lerp(0.88, 1.12, grano) * _Opacidad;
                return half4(MixFog(color, s.niebla), saturate(alfa));
            }
            ENDHLSL
        }
    }
}
