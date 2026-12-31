// Línea de tinta a partir de profundidad, normales e identificador de objeto.
// Tiembla porque alguien la trazó: el desvío está anclado al mundo y se redibuja unas pocas veces por segundo.
// En zonas de acuarela con tinta corrida (mundo 2), la línea sangra en halos y escurridos hacia el agua.
Shader "Hidden/PortSemblant/PasadaDeTinta"
{
    Properties
    {
        _PSEscalaUv ("Escala UV", Vector) = (1, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Tinta"
            ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ _PS_RESALTE
            #pragma multi_compile_local_fragment _ _PS_TINTA_CORRIDA
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #ifdef _PS_TINTA_CORRIDA
            #include "Zonas.hlsl"
            #else
            #include "Pintura.hlsl"
            #endif
            #include "Tinta.hlsl"

            TEXTURE2D_X(_CameraNormalsTexture);
            float4 _PSLinea;    // x grosor (px a 1080), y desvío (px a 1080), z rotura, w opacidad
            float4 _PSLinea2;   // x redibujos por segundo, y desfase fijo (px), z alcance (m)
            float _PSHayResalteTinta;
            float _PSPulsoResalte;   // 0..1: escalón de redibujo del objeto enfocado (1 fijo en movimiento reducido)
            float _PSVibraResalte;   // 1 si vibra el desvío del contorno resaltado, 0 en reducido o sin foco
            float4 _PSEscalaUv;      // (1, 1, 0, 0) normal; (1, -1, 0, 1) al dibujar directo al backbuffer

            struct Paso
            {
                float4 posCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 ray : TEXCOORD1;
                nointerpolation float3 dRayPxU : TEXCOORD2;
                nointerpolation float3 dRayPxV : TEXCOORD3;
                nointerpolation float2 px : TEXCOORD4;
                nointerpolation half3 colorTinta : TEXCOORD5;
            };

            Paso Vert(uint id : SV_VertexID)
            {
                Paso s;
                s.posCS = GetFullScreenTriangleVertexPosition(id);
                float2 uvBruto = GetFullScreenTriangleTexCoord(id);
                s.uv = uvBruto * _PSEscalaUv.xy + _PSEscalaUv.zw;
                float2 px = (_ScreenParams.zw - 1.0) * (_ScreenParams.y / 1080.0);
                s.px = px;

                float farEye = LinearEyeDepth(UNITY_RAW_FAR_CLIP_VALUE, _ZBufferParams);
                float invFar = rcp(max(farEye, 1e-4));
                float v0 = _PSEscalaUv.w;
                float v1 = 1.0 - _PSEscalaUv.w;
                float3 r00 = (ComputeWorldSpacePosition(float2(0.0, v0), UNITY_RAW_FAR_CLIP_VALUE, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos) * invFar;
                float3 r10 = (ComputeWorldSpacePosition(float2(1.0, v0), UNITY_RAW_FAR_CLIP_VALUE, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos) * invFar;
                float3 r01 = (ComputeWorldSpacePosition(float2(0.0, v1), UNITY_RAW_FAR_CLIP_VALUE, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos) * invFar;
                float3 du = r10 - r00;
                float3 dv = r01 - r00;
                s.ray = r00 + s.uv.x * du + s.uv.y * dv;
                s.dRayPxU = du * px.x;
                s.dRayPxV = dv * px.y;
                s.colorTinta = SRGBToLinear(_PSTinta.rgb * 0.7);
                return s;
            }

            float Prof(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, uv, 0).r; }
            float4 Normal(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraNormalsTexture, sampler_PointClamp, uv, 0); }

            #if UNITY_REVERSED_Z
            #define MAS_CERCA max
            #define ES_CIELO(z) ((z) <= 0.0)
            #else
            #define MAS_CERCA min
            #define ES_CIELO(z) ((z) >= 1.0)
            #endif

            static const float2 Anillo[8] =
            {
                float2(1, 0), float2(0.7071, 0.7071), float2(0, 1), float2(-0.7071, 0.7071),
                float2(-1, 0), float2(-0.7071, -0.7071), float2(0, -1), float2(0.7071, -0.7071)
            };

            void EvaluarTap(
                float2 uv, float2 off, float2 px, float3 rayC, float3 dRayPxU, float3 dRayPxV,
                float rayLenC, float4 nc, float3 relC, float dc,
                inout float borde, inout float impreso)
            {
                float2 uvi = uv + off * px;
                float zi = Prof(uvi);
                if (ES_CIELO(zi))
                {
                    borde += 1.0;
                    impreso = max(impreso, step(nc.a, 0.05));
                    return;
                }
                float4 ni = Normal(uvi);
                float eyeZi = LinearEyeDepth(zi, _ZBufferParams);
                float3 relI = (rayC + off.x * dRayPxU + off.y * dRayPxV) * eyeZi;
                float di = eyeZi * rayLenC;
                float dMin = min(dc, di);
                float3 diff = relI - relC;
                float plano = max(abs(dot(nc.xyz, diff)), abs(dot(ni.xyz, diff)));
                float e = step(0.06 + 0.012 * dMin, plano);
                e = max(e, step(dot(nc.xyz, ni.xyz), 0.72));
                e = max(e, step(0.004, abs(nc.a - ni.a)) * step(dMin, 90.0));
                float idCerca = (di < dc) ? ni.a : nc.a;
                impreso = max(impreso, step(idCerca, 0.05) * e);
                borde += e;
            }

            #ifdef _PS_TINTA_CORRIDA
            float EsBordePintado(
                float2 uv, float2 off, float2 px, float3 rayC, float3 dRayPxU, float3 dRayPxV,
                float rayLenC, float4 nc, float3 relC, float dc)
            {
                float2 uvi = uv + off * px;
                float zi = Prof(uvi);
                if (ES_CIELO(zi)) return 1.0;
                float4 ni = Normal(uvi);
                if (ni.a <= 0.05) return 0.0;
                float eyeZi = LinearEyeDepth(zi, _ZBufferParams);
                float3 relI = (rayC + off.x * dRayPxU + off.y * dRayPxV) * eyeZi;
                float di = eyeZi * rayLenC;
                float dMin = min(dc, di);
                float3 diff = relI - relC;
                float plano = max(abs(dot(nc.xyz, diff)), abs(dot(ni.xyz, diff)));
                float e = step(0.06 + 0.012 * dMin, plano);
                e = max(e, step(dot(nc.xyz, ni.xyz), 0.72));
                return max(e, step(0.004, abs(nc.a - ni.a)) * step(dMin, 90.0));
            }

            float BordePar(float za, float4 na, float3 relA, float zb, float4 nb, float3 relB, float dc)
            {
                bool ca = ES_CIELO(za), cb = ES_CIELO(zb);
                if ((!ca && na.a <= 0.05) || (!cb && nb.a <= 0.05)) return 0.0;
                if (ca || cb) return ca != cb ? 1.0 : 0.0;
                float3 diff = relB - relA;
                float plano = max(abs(dot(na.xyz, diff)), abs(dot(nb.xyz, diff)));
                float e = step(0.08 + 0.012 * dc, plano);
                e = max(e, step(dot(na.xyz, nb.xyz), 0.72));
                return max(e, step(0.004, abs(na.a - nb.a)) * step(dc, 90.0));
            }
            #endif

            half4 Frag(Paso s) : SV_Target
            {
                float2 px = s.px;

                // La superficie más cercana manda, para que el ruido no salte a cada lado de una silueta.
                float z = Prof(s.uv);
                z = MAS_CERCA(z, Prof(s.uv + float2( 4.0,  0.0) * px));
                z = MAS_CERCA(z, Prof(s.uv + float2( 0.0,  4.0) * px));
                z = MAS_CERCA(z, Prof(s.uv + float2(-4.0,  0.0) * px));
                z = MAS_CERCA(z, Prof(s.uv + float2( 0.0, -4.0) * px));
                if (ES_CIELO(z)) discard;

                float eyeZA = LinearEyeDepth(z, _ZBufferParams);
                float3 relA = s.ray * eyeZA;
                float3 ancla = _WorldSpaceCameraPos + relA;
                float dist = length(relA);

                float nivel = exp2(-floor(max(0.0, log2(dist * 0.2))));
                float turno = floor(_Time.y * _PSLinea2.x);
                float3 q = ancla * (2.6 * nivel);
                float2 lento = Ruido2(q * 0.45 + 3.1) - 0.5;
                float2 rapido = Ruido2(q * 2.3 + turno * 7.7) - 0.5;
                float2 desvio = (lento * 2.0 + rapido * 0.7) * _PSLinea.y + float2(0.8, -0.6) * _PSLinea2.y;
                float2 uv = s.uv + desvio * px;

                float carga = Ruido(q * 0.9 + 19.0);                                  // presión de la mano
                float lejania = saturate(1.0 - dist / _PSLinea2.z);
                float radio = _PSLinea.x * lerp(0.45, 1.5, carga) * lerp(0.45, 1.0, lejania);

                float zc = Prof(uv);
                bool esCieloC = ES_CIELO(zc);
                float4 nc = esCieloC ? float4(0, 0, 0, 0) : Normal(uv);

                #ifdef _PS_RESALTE
                float resalte = 0.0;
                if (_PSHayResalteTinta > 0.5)
                {
                    float vibra = saturate(_PSVibraResalte);
                    if (!esCieloC && nc.a > 0.89)
                    {
                        resalte = 1.0;
                    }
                    else
                    {
                        float rBusca = max(radio * 2.4, _PSLinea.x * 2.5) + vibra * 2.2;
                        for (int r = 0; r < 8; r += 2)
                        {
                            float4 nr = Normal(uv + Anillo[r] * px * rBusca);
                            if (nr.a > 0.89) { resalte = 1.0; break; }
                        }
                    }
                    if (resalte > 0.5)
                    {
                        float pulso = saturate(_PSPulsoResalte);
                        radio = max(radio * lerp(2.05, 2.75, pulso), _PSLinea.x * lerp(2.20, 2.95, pulso));
                        if (vibra > 0.001)
                        {
                            float2 temblor = Ruido2(q * 3.1 + float3(pulso * 17.3, pulso * 9.7, 3.1)) - 0.5;
                            float amp = clamp(_PSLinea.y, 1.4, 3.2) * (0.55 + 0.85 * pulso) * vibra;
                            float2 dTemblor = temblor * amp;
                            desvio += dTemblor;
                            uv += dTemblor * px;
                            zc = Prof(uv);
                            esCieloC = ES_CIELO(zc);
                            nc = esCieloC ? float4(0, 0, 0, 0) : Normal(uv);
                        }
                    }
                }
                #endif

                float borde = 0.0, impreso = 0.0;
                float3 rayC = 0;
                float rayLenC = 0;
                float3 relC = 0;
                float dc = 0;

                if (esCieloC)
                {
                    // Centro en cielo: solo cuenta si un vecino toca geometría pintada (sin reconstruir posición ni leer normal del cielo).
                    for (int k = 0; k < 8; k += 2)
                    {
                        float2 uvi = uv + Anillo[k] * px * radio;
                        float zi = Prof(uvi);
                        if (!ES_CIELO(zi))
                        {
                            if (Normal(uvi).a <= 0.05) discard;
                            borde += 1.0;
                        }
                    }
                    if (borde <= 0.0) discard;
                    for (int j = 1; j < 8; j += 2)
                    {
                        float2 uvi = uv + Anillo[j] * px * radio;
                        float zi = Prof(uvi);
                        if (!ES_CIELO(zi))
                        {
                            if (Normal(uvi).a <= 0.05) discard;
                            borde += 1.0;
                        }
                    }
                }
                else
                {
                    float eyeZC = LinearEyeDepth(zc, _ZBufferParams);
                    rayC = s.ray + desvio.x * s.dRayPxU + desvio.y * s.dRayPxV;
                    rayLenC = length(rayC);
                    relC = rayC * eyeZC;
                    dc = eyeZC * rayLenC;

                    // Salida temprana en píxeles interiores: prueba primero las 4 direcciones cardinales.
                    EvaluarTap(uv, float2( radio,  0.0), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc, borde, impreso);
                    EvaluarTap(uv, float2( 0.0,  radio), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc, borde, impreso);
                    EvaluarTap(uv, float2(-radio,  0.0), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc, borde, impreso);
                    EvaluarTap(uv, float2( 0.0, -radio), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc, borde, impreso);
                    if (impreso > 0.0) discard;

                    if (borde > 0.0)
                    {
                        float diag = radio * 0.7071;
                        EvaluarTap(uv, float2( diag,  diag), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc, borde, impreso);
                        EvaluarTap(uv, float2(-diag,  diag), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc, borde, impreso);
                        EvaluarTap(uv, float2(-diag, -diag), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc, borde, impreso);
                        EvaluarTap(uv, float2( diag, -diag), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc, borde, impreso);
                        if (impreso > 0.0) discard;
                    }
                    #ifndef _PS_TINTA_CORRIDA
                    else
                    {
                        discard;
                    }
                    #endif
                }

                float linea = 0.0;
                if (borde > 0.0)
                {
                    linea = smoothstep(0.06, 0.42, borde * 0.125);
                    float seco = Ruido(q * 7.0 + 5.0) * 0.6 + Ruido(q * 1.4 + 71.0) * 0.4; // donde la pluma se queda sin tinta
                    float rotura = smoothstep(_PSLinea.z - 0.12, _PSLinea.z + 0.06, seco);
                    #ifdef _PS_RESALTE
                    linea *= lerp(rotura, 1.0, resalte * 0.85);
                    linea *= lerp(_PSLinea.w * lerp(0.35, 1.0, lejania), max(_PSLinea.w, 0.96), resalte);
                    #else
                    linea *= rotura * (_PSLinea.w * lerp(0.35, 1.0, lejania));
                    #endif
                }

                #ifndef _PS_TINTA_CORRIDA
                return half4(s.colorTinta, linea);
                #else
                if (esCieloC || nc.a <= 0.05)
                {
                    if (linea <= 0.0) discard;
                    return half4(s.colorTinta, linea);
                }

                float3 pc = _WorldSpaceCameraPos + relC;
                float2 tc = CoberturaTintaCorrida(pc, nc.xyz);
                if (tc.x <= 0.01)
                {
                    if (linea <= 0.0) discard;
                    return half4(s.colorTinta, linea);
                }

                // Si ya hay línea plena aquí, no hace falta muestrear halos ni escurridos vecinos.
                float sangrado = 0.0, escurrido = 0.0;
                if (linea < 0.82)
                {
                    // Halo capilar plumoso (4 lecturas rotadas orgánicamente por el ruido del agua).
                    float granoAgua = Ruido(q * 1.9 + 13.0) * 0.58 + Ruido(q * 5.2 + 3.0) * 0.42;
                    float pesoHalo = smoothstep(0.16, 0.74, granoAgua);
                    if (pesoHalo > 0.01)
                    {
                        float jitter = (granoAgua - 0.5) * 2.2;
                        float haloCerca = max(
                            EsBordePintado(uv, Anillo[1] * (radio * 2.8 + jitter), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc),
                            EsBordePintado(uv, Anillo[5] * (radio * 2.8 - jitter), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc));
                        float haloLejos = max(
                            EsBordePintado(uv, Anillo[3] * (radio * 5.6 + jitter * 1.8), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc),
                            EsBordePintado(uv, Anillo[7] * (radio * 5.6 - jitter * 1.8), px, rayC, s.dRayPxU, s.dRayPxV, rayLenC, nc, relC, dc));
                        sangrado = saturate(haloCerca * 0.72 + haloLejos * 0.46) * pesoHalo;
                    }

                    // Escurridos verticales: 3 puntos sobre el píxel actual (reutiliza zc, nc, relC).
                    float veta = smoothstep(0.42, 0.72, Ruido(float3((pc.x + pc.z) * 4.2, pc.y * 0.24, 17.3))) * (1.0 - abs(nc.y));
                    if (veta > 0.04)
                    {
                        float2 uvArriba = ComputeNormalizedDeviceCoordinates(pc + float3(0, 0.25, 0), UNITY_MATRIX_VP);
                        uvArriba = uvArriba * _PSEscalaUv.xy + _PSEscalaUv.zw;
                        float2 dirArriba = normalize(uvArriba - uv + float2(1e-6, 0.0));
                        float2 perp = float2(-dirArriba.y, dirArriba.x);
                        float vaiven = (Ruido(q * 1.6 + 29.0) - 0.5) * 2.4;

                        float2 o1 = dirArriba * 5.5 + perp * vaiven;
                        float2 o2 = dirArriba * 13.5 + perp * vaiven * 1.5;
                        float2 o3 = dirArriba * 24.5 + perp * vaiven * 2.0;

                        float2 u1 = uv + o1 * px, u2 = uv + o2 * px, u3 = uv + o3 * px;
                        float z1 = Prof(u1), z2 = Prof(u2), z3 = Prof(u3);
                        float4 n1 = Normal(u1), n2 = Normal(u2), n3 = Normal(u3);
                        float3 rel1 = (rayC + o1.x * s.dRayPxU + o1.y * s.dRayPxV) * LinearEyeDepth(z1, _ZBufferParams);
                        float3 rel2 = (rayC + o2.x * s.dRayPxU + o2.y * s.dRayPxV) * LinearEyeDepth(z2, _ZBufferParams);
                        float3 rel3 = (rayC + o3.x * s.dRayPxU + o3.y * s.dRayPxV) * LinearEyeDepth(z3, _ZBufferParams);

                        float e1 = BordePar(zc, nc, relC, z1, n1, rel1, dc);
                        float e2 = BordePar(z1, n1, rel1, z2, n2, rel2, dc);
                        float e3 = BordePar(z2, n2, rel2, z3, n3, rel3, dc);
                        escurrido = saturate(e1 * 0.68 + e2 * 0.48 + e3 * 0.30) * veta;
                    }
                }

                float lineaMojada = linea * lerp(1.0, 0.92, tc.x);
                float corrida = saturate(sangrado * 0.58 + escurrido * 0.72) * tc.x * lerp(0.86, 1.12, tc.y) * lerp(0.30, 1.0, lejania);
                float alfaFinal = max(lineaMojada, corrida);
                if (alfaFinal <= 0.0) discard;
                half3 colorCorrido = SRGBToLinear(_PSTinta.rgb * float3(0.78, 0.86, 1.18) + float3(0.015, 0.02, 0.05));
                half3 colorFinal = lerp(colorCorrido, s.colorTinta, saturate(lineaMojada / max(alfaFinal, 1e-4)));
                return half4(colorFinal, alfaFinal);
                #endif
            }
            ENDHLSL
        }
    }
}
