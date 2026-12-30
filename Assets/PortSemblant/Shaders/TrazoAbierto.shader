// Círculo de pincel abierto con aguada húmeda y trece hebras (modelo-trazo/trazo.py).
// Mira siempre a la cámara: sin rostro ni espalda, con antialias por fwidth a distancia de juego.
Shader "PortSemblant/TrazoAbierto"
{
    Properties
    {
        _Apertura ("Apertura", Range(0.06, 0.6)) = 0.20
        _Giro ("Giro", Float) = 0.95
        _Espejo ("Espejo horizontal", Float) = 1
        _Movimiento ("Movimiento", Range(0, 1)) = 0
        _CargaTinta ("Carga de tinta", Range(0, 1)) = 0.85
        _Dibujo ("Avance del trazo de aparición", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+2" "RenderType" = "Transparent" "DisableBatching" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Tinta.hlsl"
            #include "Pintura.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Apertura, _Giro, _Espejo, _Movimiento, _CargaTinta, _Dibujo;
            CBUFFER_END

            // Trece hebras fijas tomadas de modelo-trazo/trazo.py (semilla 4): (u, k, k2, k3).
            static const float4 HEBRAS[13] =
            {
                float4(-0.478324, 0.174528, 0.641171, 0.588865),
                float4(-0.452242, 0.767731, 0.533134, 0.310064),
                float4(-0.383544, 0.196569, 0.605779, 0.603825),
                float4(-0.246719, 0.520234, 0.122450, 0.209661),
                float4(-0.175533, 0.121879, 0.595545, 0.089522),
                float4(-0.118446, 0.321105, 0.324777, 0.883687),
                float4(-0.002827, 0.468008, 0.418942, 0.080521),
                float4( 0.098985, 0.267416, 0.496090, 0.472296),
                float4( 0.122500, 0.856660, 0.256446, 0.324291),
                float4( 0.201724, 0.052367, 0.454954, 0.358197),
                float4( 0.378351, 0.840065, 0.859936, 0.651845),
                float4( 0.408297, 0.876829, 0.875338, 0.609960),
                float4( 0.531970, 0.660693, 0.926622, 0.660417)
            };

            struct Entrada { float4 posOS : POSITION; float2 uv : TEXCOORD0; };
            struct Paso { float4 posCS : SV_POSITION; float2 p : TEXCOORD0; float niebla : TEXCOORD1; };

            float Hash2D(float2 q)
            {
                q = frac(q * float2(123.34, 456.21));
                q += dot(q, q + 45.32);
                return frac(q.x * q.y);
            }

            float Ruido2D(float2 q)
            {
                float2 i = floor(q);
                float2 f = frac(q);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash2D(i);
                float b = Hash2D(i + float2(1.0, 0.0));
                float c = Hash2D(i + float2(0.0, 1.0));
                float d = Hash2D(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm2D(float2 q)
            {
                return 0.55 * Ruido2D(q)
                     + 0.30 * Ruido2D(q * 2.1 + float2(9.0, 0.0))
                     + 0.15 * Ruido2D(q * 4.3 + float2(0.0, 5.0));
            }

            Paso Vert(Entrada e)
            {
                Paso s;
                float escala = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float3 centro = TransformObjectToWorld(float3(0, 0, 0));
                // Billboard puro en espacio de vista con margen amplio ([-1,24..+1,24]) para que la cola no se corte.
                float3 vista = TransformWorldToView(centro) + float3((e.uv - 0.5) * escala, 0);
                s.posCS = TransformWViewToHClip(vista);
                s.p = (e.uv - 0.5) * 2.48;
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float calma = 1.0 - _PSReducirMovimiento;
                float mov = saturate(_Movimiento) * calma;
                float carga = saturate(_CargaTinta);
                // Pulso muy sutil a 4 fps, detenido al reducir movimiento.
                float turno = floor(_Time.y * 4.0) * 0.06 * calma;

                float2 p = s.p;
                p.x *= (_Espejo < 0.0) ? -1.0 : 1.0;
                float x0 = p.x;
                p.x += 0.018 * sin(p.y * 3.1 + 1.0 + turno) + 0.012 * sin(p.y * 5.3 + p.x * 2.0);
                p.y += 0.020 * sin(x0 * 2.7 + 2.0 - turno * 0.8) + 0.010 * sin(x0 * 6.1);

                float r = length(p);
                // Tamaño de píxel en espacio del trazo para ensanchar hebras finas y evitar parpadeo a ~50 px.
                float px = max(length(float2(ddx(r), ddy(r))), 0.0012);
                // Mantiene las 13 hebras hasta distancia de juego (~50 px) y reduce a 7 solo muy lejos (20 m).
                bool muyLejos = px > 0.068;

                float aperturaSegura = max(_Apertura, 0.08);
                float largo = 1.0 - aperturaSegura;
                float a = frac((atan2(p.y, p.x) + _Giro) / TWO_PI + 1.0);

                // Regla 7: aparición continua del círculo (0,58..0,86) enlazada con la cinta 0.
                float avDib = saturate((_Dibujo - 0.58) / 0.28);
                bool dibujando = _Dibujo < 0.999;
                if (dibujando && avDib <= 0.001) discard;

                float g = Fbm2D(p * 5.0 + float2(11.0, 3.0));
                float outTinta = 0.0;

                // Se evalúa en a y en a+1 para que la cola de hebras pueda abrirse y pasar del hueco sin cortes.
                [unroll]
                for (int vuelta = 0; vuelta < 2; vuelta++)
                {
                    float vAng = a + (float)vuelta;
                    float sv = vAng / largo;
                    if (sv > 1.38) continue;

                    float maskDib = dibujando ? (1.0 - smoothstep(avDib * 1.18 - 0.04, avDib * 1.18 + 0.03, sv)) : 1.0;
                    if (maskDib <= 0.001) continue;

                    // Cuerpo de aguada: ancho y negro aterciopelado en el vientre, afilado en ambas puntas, borde húmedo.
                    float vientre = smoothstep(-0.02, 0.30, sv) * (1.0 - smoothstep(0.45, 1.0, sv));
                    float eje = 0.60 + 0.045 * sv + (0.05 + 0.035 * mov) * smoothstep(0.75, 1.15, sv);
                    float w = (0.024 + 0.122 * vientre) * (0.72 + 0.36 * carga);
                    float wAA = max(w, px * 0.58);
                    float d = (r - eje) / wAA;

                    float cuerpo = (1.0 - smoothstep(0.15, 1.45, abs(d) + (g - 0.5) * 0.85))
                                 * smoothstep(0.0, 0.10, sv)
                                 * (1.0 - smoothstep(0.55, 0.92, sv));
                    float bordeDiff = (abs(d) - 0.85) / 0.22;
                    float borde = exp(-(bordeDiff * bordeDiff)) * cuerpo;
                    // Al encogerse a ~50 px el cuerpo de aguada conserva su densidad para leerse igual que el modelo.
                    float refuerzoDist = lerp(1.0, 1.24, smoothstep(0.018, 0.055, px));
                    float lav = (cuerpo * (0.74 + 0.32 * carga) * (0.62 + 0.82 * g) + borde * 0.12) * refuerzoDist * maskDib;
                    outTinta = 1.0 - (1.0 - outTinta) * (1.0 - saturate(min(lav, 0.96)));

                    // Trece hebras independientes (muy lejos se usan 7 pares con compensación para ahorrar ALU sin parpadeo).
                    float abre = 0.10 + 0.10 * smoothstep(0.0, 0.35, sv) + (0.10 + 0.15 * mov) * smoothstep(0.65, 1.15, sv);
                    float colaExtra = smoothstep(0.80, 1.20, sv);
                    float secoBase = 0.18 + 0.42 * smoothstep(0.40, 1.0, sv) * (1.2 - carga);

                    for (int h = 0; h < 13; h++)
                    {
                        if (muyLejos && (h & 1) == 1) continue;
                        float4 par = HEBRAS[h];
                        float u = par.x;
                        float k = par.y;
                        float k2 = par.z;
                        float k3 = par.w;

                        float ini = -0.01 + 0.10 * k2 * abs(u) * 2.0;
                        float fin = 0.80 + 0.33 * k + 0.13 * mov * k - 0.10 * (1.0 - carga);
                        if (sv <= ini || sv >= fin) continue;

                        float e = eje + u * abre * 1.25
                                + 0.010 * sin(sv * 7.0 + (float)h * 2.4)
                                + 0.006 * sin(sv * 15.0 + (float)h * 4.1)
                                + (0.03 + 0.025 * mov) * colaExtra * (k - 0.4);

                        float gw = (0.006 + 0.022 * k2 * k2)
                                 * smoothstep(ini, ini + 0.25, sv)
                                 * (1.0 - smoothstep(fin - 0.42, fin, sv)) + 0.0004;
                        // Ensancha con fwidth y atenúa en proporción perceptual (gamma) para no parpadear ni lavarse a ~50 px.
                        float gwAA = max(gw, px * 0.52);
                        float factorAA = pow(saturate(gw / gwAA), 0.52);
                        float compensacionLejos = muyLejos ? 1.42 : 1.0;

                        float nSeco = Ruido2D(float2(sv * 26.0 + (float)h * 5.0, (float)h * 9.0));
                        float seco = smoothstep(secoBase, 0.75, nSeco + 0.35 * carga);
                        float perfil = 1.0 - smoothstep(0.0, 1.9, abs(r - e) / gwAA);
                        float hb = perfil * (0.24 + 0.68 * seco * (0.35 + 0.65 * k3)) * factorAA * compensacionLejos * maskDib;
                        outTinta = 1.0 - (1.0 - outTinta) * (1.0 - saturate(min(hb, 0.94)));
                    }
                }

                // Papel claro interior (firme en el centro como el modelo, borde húmedo suave) y lectura de noche.
                float noche = saturate((0.76 - _PSNiebla) / 0.30);
                float gDisc = Fbm2D(p * 3.0);
                float disc = (1.0 - smoothstep(0.42, 0.72, r + (gDisc - 0.5) * 0.20)) * lerp(0.86, 0.93, noche);
                if (dibujando) disc *= smoothstep(0.12, 0.85, avDib);

                float limiteCuadro = 1.0 - smoothstep(1.08, 1.22, length(s.p));
                disc *= limiteCuadro;
                outTinta *= limiteCuadro;

                // Composición exacta de trazo.py: primero el velo de papel (0,95), encima la tinta (0,045).
                float alfa = saturate(disc + outTinta * (1.0 - disc));
                if (alfa < 0.004) discard;
                float valorPapel = lerp(0.955, 0.94, noche);
                float valorTinta = lerp(0.040, 0.075, noche * 0.45);
                // Sombra de tinta ligeramente reforzada en espacio lineal para igualar la densidad perceptual del modelo en sRGB.
                float tComp = saturate(pow(saturate(outTinta), 0.86));
                float valorFinal = (valorPapel * disc * (1.0 - tComp) + valorTinta * tComp) / max(alfa, 0.001);
                half3 color = ValorAColor(saturate(valorFinal));
                return half4(MixFog(color, s.niebla), alfa);
            }
            ENDHLSL
        }
    }
}
