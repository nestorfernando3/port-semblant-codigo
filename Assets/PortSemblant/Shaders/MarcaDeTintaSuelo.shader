// Huellas de tinta, mancha quieta en papel húmedo y gotas de gesto de la figura.
// Todas comparten una única malla con piscina fija: UV2.x distingue el tipo (0 huella, 0.5 mancha, 1 gota),
// UV2.y guarda la carga de tinta al estampar y UV2.z la edad normalizada (0 a 1).
Shader "PortSemblant/MarcaDeTintaSuelo"
{
    Properties
    {
        _Opacidad ("Opacidad global", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Name "Marcas"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Tinta.hlsl"
            #include "Pintura.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Opacidad;
            CBUFFER_END

            struct Entrada
            {
                float4 posOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 datos : TEXCOORD1; // x: tipo (0 huella, 0.5 mancha, 1 gota), y: carga (0..1), z: edad (0..1), w: semilla
                float4 color : COLOR;     // rgb: pigmento lineal si hay tinte, a: intensidad de tinte (0..1)
            };

            struct Paso
            {
                float4 posCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 datos : TEXCOORD1;
                float4 color : COLOR;
                float niebla : TEXCOORD2;
                float3 posWS : TEXCOORD3;
            };

            Paso Vert(Entrada e)
            {
                Paso s;
                float3 ws = TransformObjectToWorld(e.posOS.xyz);
                s.posWS = ws;
                s.posCS = TransformWorldToHClip(ws);
                s.uv = e.uv;
                s.datos = e.datos;
                s.color = e.color;
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            // Acuarela diluida como en Zonas.hlsl: pigmento velado sobre papel con orilla más densa, nunca plano ni neón.
            half3 AguadaPigmento(half3 pigmento, float densidad, float grano)
            {
                half3 papel = SRGBToLinear(_PSPapel.rgb);
                // Suaviza primarios extremos para que nunca superen la saturación de una zona recuperada del Mercado.
                float lum = dot(pigmento, half3(0.2126, 0.7152, 0.0722));
                half3 pigSuave = lerp(half3(lum, lum, lum), pigmento, 0.78);
                float d = max(0.08, densidad * lerp(0.82, 1.18, grano));
                return papel * pow(max(pigSuave, half3(0.035, 0.035, 0.035)), d);
            }

            half4 Frag(Paso s) : SV_Target
            {
                float tipo = s.datos.x;
                float carga = saturate(s.datos.y);
                float edad = saturate(s.datos.z);
                float semilla = s.datos.w;
                float2 p = s.uv * 2.0 - 1.0;

                float noche = saturate((0.76 - _PSNiebla) / 0.30);
                float grano = SAMPLE_TEXTURE2D(_PSPigmento, sampler_PSPigmento, s.posWS.xz * 1.4).b;
                half3 tintaNegra = ValorAColor(lerp(0.05, 0.16, noche * 0.5));
                half3 tintaGris = ValorAColor(lerp(0.46, 0.56, noche * 0.4));

                // --- Gota en vuelo (tipo >= 0.75) ---
                if (tipo >= 0.75)
                {
                    float2 g = p * float2(1.45, 0.95);
                    g.x *= lerp(1.35, 0.85, saturate(p.y * 0.5 + 0.5));
                    float r = length(g);
                    float nGota = (Ruido(float3(p * 4.5, semilla)) - 0.5) * 0.18;
                    float cuerpo = 1.0 - smoothstep(0.68, 0.96, r + nGota);
                    float desvanecer = 1.0 - smoothstep(0.65, 1.0, edad);
                    float alfa = cuerpo * desvanecer * 0.85 * _Opacidad;
                    clip(alfa - 0.02);
                    half3 col = lerp(tintaNegra, AguadaPigmento(s.color.rgb, 1.25, grano), s.color.a * 0.55);
                    return half4(MixFog(col, s.niebla), alfa);
                }

                // --- Mancha de papel húmedo al quedarse quieta (0.25 <= tipo < 0.75) ---
                if (tipo >= 0.25)
                {
                    float r = length(p);
                    float ang = atan2(p.y, p.x);
                    float flor = (Ruido(float3(cos(ang) * 2.4 + semilla, sin(ang) * 2.4, semilla * 0.3)) - 0.5) * 0.34
                               + (Ruido(float3(p * 5.2, semilla + 5.1)) - 0.5) * 0.24;
                    float borde = r + flor;
                    float cuerpo = 1.0 - smoothstep(0.62, 0.96, borde);
                    // Orilla oscura de acuarela donde el agua se detiene sobre el papel.
                    float orilla = smoothstep(0.50, 0.78, borde) * (1.0 - smoothstep(0.78, 0.98, borde));
                    float seca = 1.0 - smoothstep(0.18, 1.0, edad);
                    float entrada = smoothstep(0.0, 0.08, edad + 0.02);
                    float alfa = saturate(cuerpo * lerp(0.24, 0.36, carga) + orilla * 0.28) * lerp(0.84, 1.12, grano) * seca * entrada * _Opacidad;
                    alfa = min(alfa, 0.46);
                    clip(alfa - 0.015);

                    half3 baseTinta = lerp(tintaGris, tintaNegra, saturate(0.40 + orilla * 0.65));
                    half3 veladura = AguadaPigmento(s.color.rgb, lerp(0.45, 1.35, orilla), grano);
                    half3 mezclado = lerp(veladura, tintaNegra, orilla * 0.45 + 0.15);
                    half3 col = lerp(baseTinta, mezclado, s.color.a * 0.68);
                    return half4(MixFog(col, s.niebla), saturate(alfa));
                }

                // --- Huella de paso (tipo < 0.25): tamaño de pie (~24 cm), borde irregular de gota, alfa <= 0,45 ---
                float2 q = float2(p.x * lerp(1.55, 1.28, carga), p.y * 0.95);
                float puente = exp(-pow((q.y + 0.08) * 3.0, 2.0)) * 0.24;
                q.x *= 1.0 + puente;
                float rPie = length(q);
                float angH = atan2(q.y, q.x);

                // Borde irregular de gota sobre papel absorbente.
                float gotaIrregular = (Ruido(float3(cos(angH) * 2.8 + semilla, sin(angH) * 2.8, semilla * 0.4)) - 0.5) * 0.36
                                    + (Ruido(float3(p * 6.5, semilla + 3.1)) - 0.5) * 0.24;
                float expande = lerp(0.84, 1.0, smoothstep(0.0, 0.06, edad));
                float d = rPie / expande + gotaIrregular;

                // Hebras rasgadas cuando la carga está baja (pincel seco).
                float hebras = Ruido(float3(p.x * 18.0, p.y * 3.2, semilla + 7.3)) * 0.62
                             + Ruido(float3(p.x * 36.0, p.y * 5.0, semilla + 13.1)) * 0.38;
                float seco = smoothstep(lerp(0.56, 0.06, carga), lerp(0.84, 0.24, carga), hebras + (1.0 - rPie) * 0.26);

                float cuerpoHuella = (1.0 - smoothstep(0.64, 0.92, d)) * lerp(seco, 1.0, carga * 0.72);
                float orillaHuella = smoothstep(0.50, 0.74, d) * (1.0 - smoothstep(0.74, 0.94, d)) * lerp(0.28, 0.82, carga);

                float vida = 1.0 - smoothstep(0.20, 1.0, edad);
                // Centro translúcido y orilla oscura legible sobre tablas del muelle; techo estricto en 0,45.
                float formaAlfa = saturate(cuerpoHuella * lerp(0.62, 0.92, carga) + orillaHuella * 0.95) * lerp(0.86, 1.14, grano);
                float alfaFinal = min(formaAlfa * vida * 0.45 * _Opacidad, 0.45);
                clip(alfaFinal - 0.015);

                half3 baseHuella = lerp(tintaGris, tintaNegra, saturate(0.62 + carga * 0.28 + orillaHuella * 0.55));
                half3 aguada = AguadaPigmento(s.color.rgb, lerp(0.38, 1.35, orillaHuella), grano);
                half3 tinteMezclado = lerp(aguada, lerp(tintaNegra, aguada * 0.55, 0.5), orillaHuella * 0.72);
                half3 colorFinal = lerp(baseHuella, tinteMezclado, s.color.a * 0.78);
                return half4(MixFog(colorFinal, s.niebla), saturate(alfaFinal));
            }
            ENDHLSL
        }
    }
}
