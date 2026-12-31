// Superficie del mundo sin color: sombra por bandas con borde roto, mancha, trazo y grano anclados al mundo.
// Al volver el color, un solo shader resuelve las cinco técnicas según el dato de ZonaDeColor.
Shader "PortSemblant/Grisalla"
{
    Properties
    {
        _Valor ("Valor (0 tinta, 1 papel)", Range(0, 1)) = 0.6
        _Deriva ("Deriva del pigmento", Float) = 0
        [IntRange] _Pigmento ("Pigmento de la paleta", Range(0, 3)) = 3
        _ColorPropio ("Color propio (alfa 1 ignora la paleta)", Color) = (1, 1, 1, 0)
        _Franjas ("Franjas que aparecen con el color (x, y)", Vector) = (0, 0, 0, 0)
        [Toggle] _SoloConColor ("Existe solo donde llegó el color", Float) = 0
        [HideInInspector] _OrigenFijo ("Origen de partida de lo que se mueve (w = 1)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _TinteDirecto ("Tinte directo de acuarela (w = fuerza)", Vector) = (1, 1, 1, 0)
        [HideInInspector] _Desvanecer ("Desvanecer a tinta transparente (0..1)", Range(0, 1)) = 0
        [HideInInspector] _ResalteTinta ("Contorno de tinta engrosado al alcance (0..1)", Range(0, 1)) = 0
        [HideInInspector] _Hueco ("Hueco hacia la figura cuando la tapa (0..1)", Range(0, 1)) = 0
        [HideInInspector] [NoScaleOffset] _MainTex ("Trazo pintado (R tinta/tiza, G acento)", 2D) = "black" {}
        [HideInInspector] _ValorTrazo ("Valor del trazo principal (0 tinta, 1 tiza)", Range(0, 1)) = 0.08
        [HideInInspector] _ValorAcento ("Valor del acento pintado", Range(0, 1)) = 0.38
        [HideInInspector] [IntRange] _PigmentoTrazo ("Pigmento del trazo", Range(0, 3)) = 0
        [HideInInspector] [IntRange] _PigmentoAcento ("Pigmento del acento", Range(0, 3)) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Zonas.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Valor;
            float _Deriva;
            float _Pigmento;
            float4 _ColorPropio;
            float4 _Franjas;
            float _SoloConColor;
            float4 _OrigenFijo;
            float4 _TinteDirecto;
            float _Desvanecer;
            float _ResalteTinta;
            float _Hueco;
            float _ValorTrazo;
            float _ValorAcento;
            float _PigmentoTrazo;
            float _PigmentoAcento;
        CBUFFER_END

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        float4 _PSFigura;   // pecho de la figura (xyz) y radio del hueco (w); lo escribe DespejarVista.cs

        // Lo que se mueve conserva la identidad de su posición de partida (OrigenEstable.cs).
        float AzarDeObjeto() { return Azar1(_OrigenFijo.w > 0.5 ? _OrigenFijo.xyz : OrigenObjeto()); }

        // Un puesto o un toldo delante de la figura se abre en un hueco de papel rasgado, solo donde la tapa.
        void AbrirHueco(float3 posWS)
        {
            float3 eje = _PSFigura.xyz - _WorldSpaceCameraPos;
            float3 q = posWS - _WorldSpaceCameraPos;
            float largo = length(eje);
            float t = dot(q, eje) / max(largo * largo, 1e-4);
            if (t <= 0.0 || t * largo > largo - 0.35) return;
            float3 lado = q - eje * t;
            float3 der = normalize(cross(float3(0, 1, 0), eje));
            float ang = atan2(lado.y, dot(lado, der));
            float rasgado = 1.0 + 0.045 * sin(ang * 5.0 + 0.7) + 0.03 * sin(ang * 11.0) + 0.018 * sin(ang * 23.0 + 2.0);
            clip(length(lado) - _PSFigura.w * _Hueco * t * rasgado);
        }

        // Cuando una persona se cruza entre la cámara y la figura, se deshace en trazos tenues de tinta.
        void RecortarDesvanecer(float2 posPx, float3 posWS, float3 normalWS)
        {
            if (_Hueco > 0.01) AbrirHueco(posWS);
            if (_Desvanecer <= 0.01) return;
            float3 vista = normalize(_WorldSpaceCameraPos - posWS);
            float borde = pow(saturate(1.0 - abs(dot(normalize(normalWS), vista))), 1.7);
            float umbral = lerp(0.08, 0.42, borde) * (1.0 - _Desvanecer * 0.72);
            float dither = frac(sin(dot(floor(posPx), float2(12.9898, 78.233))) * 43758.5453);
            clip(umbral - dither);
        }

        struct Entrada { float4 posOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

        #ifdef _SOLOCONCOLOR_ON
        void Recortar(float3 ws, float3 n) { if (_SoloConColor > 0.5) clip(CoberturaEn(ws, n) - 0.5); }
        #endif
        ENDHLSL

        Pass
        {
            Name "Pintura"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _SOLOCONCOLOR_ON
            #pragma shader_feature_local _TRAZOTEXTO_ON

            struct Paso
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float niebla : TEXCOORD2;
                float3 posOS : TEXCOORD3;
                float azar : TEXCOORD4;
                nointerpolation float3 origen : TEXCOORD5;
                float2 uv : TEXCOORD6;
                nointerpolation half3 papelLin : TEXCOORD7;
            };

            Paso Vert(Entrada e)
            {
                UNITY_SETUP_INSTANCE_ID(e);
                Paso s;
                s.posOS = e.posOS.xyz;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.posCS = TransformWorldToHClip(s.posWS);
                s.niebla = ComputeFogFactor(s.posCS.z);
                s.azar = AzarDeObjeto();
                s.origen = OrigenObjeto();
                s.uv = e.uv;
                s.papelLin = SRGBToLinear(_PSPapel.rgb);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                RecortarDesvanecer(s.posCS.xy, s.posWS, s.normalWS);
                float3 n = normalize(s.normalWS);
                float3 w = PesosTriplanares(n);
                float azar = s.azar;
                float3 dx = ddx(s.posWS), dy = ddy(s.posWS);
                float3 dndx = 0, dndy = 0;
                if (_PSTieneOtrasTecnicas > 0.5)
                {
                    dndx = ddx(s.normalWS);
                    dndy = ddy(s.normalWS);
                }

                #ifdef _SOLOCONCOLOR_ON
                // Recorta antes de muestrear las octavas de pintura y las sombras cuando el color aún no ha llegado.
                Frente f = BuscarFrenteConPesos(s.posWS, n, w, dx, dy);
                float color = Cobertura(f);
                if (_SoloConColor > 0.5) clip(color - 0.5);
                #endif

                float distancia = distance(s.posWS, _WorldSpaceCameraPos);
                float factorEscala, mezclaOct;
                CalcularNivelOctavas(distancia, factorEscala, mezclaOct);

                // Cada objeto se pinta aparte: el trazo no continúa de una casa a la siguiente.
                float3 p = s.posWS + azar * float3(17.3, 5.1, 29.7);
                // El grano viaja con lo que se mueve, en vez de resbalar sobre su cuerpo.
                if (_OrigenFijo.w > 0.5) p += _OrigenFijo.xyz - s.origen;
                p.xz += floor(_Time.y * 3.0) / 3.0 * _Deriva * (1.0 - _PSReducirMovimiento);

                float4 pincel = OctavasConNivel(p, w, _PSEscala.x, factorEscala, mezclaOct, dx, dy) - 0.5;
                float4 papel = OctavasConNivel(s.posWS, w, _PSEscala.y, factorEscala, mezclaOct, dx, dy) - 0.5;
                float4 amplio = Triplanar(p, w, _PSEscala.x * 0.13, dx, dy) - 0.5;

                // El borde de la sombra proyectada se desplaza sobre la superficie, no hacia dentro de ella.
                float3 quiebre = float3(pincel.r, pincel.a, pincel.g) * 2.0 * _PSTonos.w * max(1.0, distancia * 0.05);
                quiebre -= n * dot(quiebre, n);
                Light sol = GetMainLight(TransformWorldToShadowCoord(s.posWS + quiebre));

                float luz = saturate(dot(n, sol.direction)) * sol.shadowAttenuation;
                luz += (pincel.r * 0.6 + pincel.g * 0.6 + pincel.a * 0.3) * _PSBandas.w;
                float media = smoothstep(_PSBandas.x - _PSBandas.z, _PSBandas.x + _PSBandas.z, luz);
                float plena = smoothstep(_PSBandas.y - _PSBandas.z, _PSBandas.y + _PSBandas.z, luz);

                float tono = lerp(lerp(_PSTonos.x, _PSTonos.y, media), 1.0, plena);
                tono += (n.y * 0.5 + n.x * 0.35) * 0.09 * (1.0 - plena);              // separa las caras en sombra
                float charco = 4.0 * (media * (1.0 - media) + plena * (1.0 - plena));
                tono *= 1.0 - charco * _PSTonos.z;

                float valorBase = _Valor;
                #ifdef _TRAZOTEXTO_ON
                float4 trazoTex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv);
                float mTrazo = saturate(trazoTex.r);
                float mAcento = saturate(trazoTex.g) * (1.0 - mTrazo * 0.85);
                float mPintado = saturate(max(mTrazo, mAcento));
                valorBase = lerp(lerp(_Valor, _ValorAcento, mAcento), _ValorTrazo, mTrazo);
                float esTiza = step(0.65, _ValorTrazo) * mTrazo + step(0.65, _ValorAcento) * mAcento;
                tono = lerp(tono, max(tono, 0.88), saturate(esTiza));
                #endif

                float valor = saturate(valorBase + (azar - 0.5) * _PSEscala.w) * tono;
                float cuerpo = 0.35 + valor;                                          // los oscuros admiten menos variación
                #ifdef _TRAZOTEXTO_ON
                float ruidoEsc = 1.0 - mPintado * 0.72;
                valor += (pincel.r * 1.2 + amplio.r * 1.8) * _PSPincel.x * cuerpo * ruidoEsc;
                valor += pincel.g * _PSPincel.y * cuerpo * ruidoEsc;
                valor += smoothstep(0.17, 0.36, pincel.g + papel.b * 0.35) * _PSPincel.w * (1.0 - valor) * ruidoEsc;
                valor += papel.b * _PSPincel.z * cuerpo * (0.45 + 0.55 * ruidoEsc);
                #else
                valor += (pincel.r * 1.2 + amplio.r * 1.8) * _PSPincel.x * cuerpo;
                valor += pincel.g * _PSPincel.y * cuerpo;
                valor += smoothstep(0.17, 0.36, pincel.g + papel.b * 0.35) * _PSPincel.w * (1.0 - valor);
                valor += papel.b * _PSPincel.z * cuerpo;
                #endif

                #ifndef _SOLOCONCOLOR_ON
                Frente f = BuscarFrenteConPesos(s.posWS, n, w, dx, dy);
                float color = Cobertura(f);
                #endif

                float cercania = ComputeFogIntensity(s.niebla);
                float lejos = _PSNiebla + papel.b * _PSPincel.z + amplio.r * _PSPincel.x;
                float mojado = f.tecnica == 0
                    ? f.humedad * smoothstep(-0.45, 0.0, f.dentro) * 0.07
                    : (f.tecnica == 1 ? f.humedad * smoothstep(-0.55, 0.0, f.dentro) * 0.11 : 0.0);
                half3 final = ValorAColor(lerp(lejos, valor - mojado, cercania));
                half3 papelLin = s.papelLin;

                if (color > 0.0)
                {
                    int idxPig = (int)_Pigmento;
                    float3 tonoBase = ColorPaleta(f.zona, idxPig);
                    float3 vecino = ColorPaleta(f.zona, (int)(((uint)idxPig + 1u) & 3u));
                    #ifdef _TRAZOTEXTO_ON
                    float3 tonoTrazo = _ValorTrazo > 0.65 ? float3(0.95, 0.93, 0.88) : ColorPaleta(f.zona, (int)_PigmentoTrazo);
                    float3 tonoAcento = _ValorAcento > 0.65 ? float3(0.92, 0.89, 0.82) : ColorPaleta(f.zona, (int)_PigmentoAcento);
                    tonoBase = lerp(lerp(tonoBase, tonoAcento, mAcento), tonoTrazo, mTrazo);
                    vecino = lerp(vecino, tonoBase, mPintado * 0.85);
                    #endif
                    // Franjas a pulso: no están en la grisalla, las trae el color.
                    float2 fr = s.posOS.xy * _Franjas.xy;
                    float raya = _Franjas.x + _Franjas.y > 0.0 ? step(0.5, frac(fr.x + fr.y + pincel.a * 0.22)) : 0.0;

                    float3 pintado;
                    if (f.tecnica == 0)
                    {
                        // Acuarela del mundo 1: cálculo en precisión completa idéntico al original.
                        float3 tonoC = lerp(tonoBase, vecino, smoothstep(0.02, 0.34, amplio.r + pincel.r * 0.5) * (_Pigmento == 2 ? 0.0 : 0.35));
                        tonoC = lerp(tonoC, _ColorPropio.rgb, _ColorPropio.a);
                        float3 pigmento = lerp(tonoC, 0.86, raya * 0.92);
                        pintado = AcuarelaConPapel(f, pigmento, valor, valorBase, pincel.r, amplio.r, papel.b, papelLin);
                        #ifdef _TRAZOTEXTO_ON
                        float tiza = saturate((_ValorTrazo > 0.65 ? mTrazo : 0.0) + (_ValorAcento > 0.65 ? mAcento * 0.92 : 0.0));
                        tiza *= 1.0 - _ColorPropio.a;                              // con color propio, el pigmento tiñe la tiza
                        if (tiza > 0.04)
                            pintado = lerp(pintado, papelLin * 0.96, tiza * 0.92);
                        #endif
                    }
                    else if (f.tecnica == 1)
                    {
                        float3 tonoC = lerp(tonoBase, vecino, smoothstep(0.0, 0.36, amplio.r + pincel.r * 0.55) * (_Pigmento == 2 ? 0.06 : 0.42));
                        tonoC = lerp(tonoC, _ColorPropio.rgb, _ColorPropio.a);
                        float3 pigmento = lerp(tonoC, 0.86, raya * 0.92);
                        pintado = AcuarelaTintaCorridaConPapel(f, pigmento, valor, _Valor, charco, pincel, amplio.r, papel.b, n, papelLin);
                    }
                    else if (f.tecnica == 2 || f.tecnica == 3)
                    {
                        float3 pigBase = lerp(lerp(tonoBase, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        float3 pigVec = lerp(lerp(vecino, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        float3 baseGris = cercania >= 0.9999 ? (float3)final : (float3)ValorAColor(valor);
                        pintado = AcrilicoConBase(f, s.posWS, n, pigBase, pigVec, valor, _Valor, media, plena,
                                                  pincel, amplio, papel.b, f.tecnica == 3, _Pigmento == 2, baseGris);
                    }
                    else
                    {
                        float3 tercero = ColorPaleta(f.zona, (int)(((uint)idxPig + 2u) & 3u));
                        float3 pigBase = lerp(lerp(tonoBase, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        float3 pigVec = lerp(lerp(vecino, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        float3 pigTer = lerp(lerp(tercero, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        float3 pigZ2 = f.zona2 >= 0 ? ColorPaleta(f.zona2, idxPig) : vecino;
                        pigZ2 = lerp(lerp(pigZ2, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        float3 baseEmpaste = cercania >= 0.9999 ? (float3)final : (float3)ValorAColor(valor);
                        pintado = OleoConBase(f, s.posWS, n, dx, dy, dndx, dndy, azar, sol.direction, sol.shadowAttenuation,
                                              pigBase, pigVec, pigTer, pigZ2, valor, _Valor, media, plena, _Pigmento == 2,
                                              papelLin, baseEmpaste);
                    }
                    final = lerp(final, lerp(papelLin * _PSNiebla, (half3)pintado, cercania), color);
                }
                if (_TinteDirecto.w > 0.001 && color < 0.99)
                {
                    float densT = (0.18 + 1.15 * saturate(1.0 - valor)) * max(0.35, 1.0 + pincel.r * 1.3 + amplio.r * 1.4 - papel.b * 0.9);
                    float negT = lerp(0.16, 1.0, smoothstep(0.04, 0.40, _Valor));
                    float3 acuT = papelLin * pow(max(_TinteDirecto.rgb, 0.015), max(densT, 0.05)) * negT;
                    half3 pintT = lerp(papelLin * _PSNiebla, (half3)acuT, cercania);
                    final = lerp(final, pintT, saturate(_TinteDirecto.w) * (1.0 - color));
                }
                if (_Desvanecer > 0.01)
                    final = lerp(final, ValorAColor(0.14), saturate(_Desvanecer * 0.85));
                if (_ResalteTinta > 0.01)
                {
                    float3 vistaR = normalize(_WorldSpaceCameraPos - s.posWS);
                    float bordeR = pow(1.0 - saturate(abs(dot(n, vistaR))), 2.6);
                    final = lerp(final, ValorAColor(0.04), saturate(bordeR * _ResalteTinta * 0.72));
                }
                return half4(final, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(Entrada e) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(e);
                float3 ws = TransformObjectToWorld(e.posOS.xyz);
                float3 n = TransformObjectToWorldNormal(e.normalOS);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection)));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _SOLOCONCOLOR_ON
            struct Paso
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };
            Paso Vert(Entrada e)
            {
                UNITY_SETUP_INSTANCE_ID(e);
                Paso s;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.posCS = TransformWorldToHClip(s.posWS);
                return s;
            }
            half Frag(Paso s) : SV_Target
            {
                RecortarDesvanecer(s.posCS.xy, s.posWS, s.normalWS);
                #ifdef _SOLOCONCOLOR_ON
                Recortar(s.posWS, s.normalWS);
                #endif
                return s.posCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            // El canal alfa lleva un identificador por objeto para la pasada de tinta. Cero significa «sin tinta».
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _SOLOCONCOLOR_ON
            struct Paso
            {
                float4 posCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float idObj : TEXCOORD1;
                float3 posWS : TEXCOORD2;
            };
            Paso Vert(Entrada e)
            {
                UNITY_SETUP_INSTANCE_ID(e);
                Paso s;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.posCS = TransformWorldToHClip(s.posWS);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.idObj = _ResalteTinta > 0.5
                    ? (0.91 + 0.08 * AzarDeObjeto())
                    : (0.18 + 0.68 * AzarDeObjeto());
                return s;
            }
            float4 Frag(Paso s) : SV_Target
            {
                RecortarDesvanecer(s.posCS.xy, s.posWS, s.normalWS);
                #ifdef _SOLOCONCOLOR_ON
                Recortar(s.posWS, s.normalWS);
                #endif
                return float4(normalize(s.normalWS), s.idObj);
            }
            ENDHLSL
        }
    }
}
