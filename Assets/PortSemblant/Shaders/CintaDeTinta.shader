// Cinta de pincel que arrastra la figura: aguada transparente en el centro, más densa en bordes y remate,
// con grano de papel y pigmentos de la paleta del juego (nunca primarios planos ni más saturados que el Mercado).
Shader "PortSemblant/CintaDeTinta"
{
    Properties
    {
        _Pigmento ("Pigmento", Color) = (0, 0, 0, 0)
        _Carga ("Cuánto se ha teñido", Range(0, 1)) = 0
        _CargaTinta ("Carga de tinta (0 seco, 1 lleno)", Range(0, 1)) = 0.85
        _Dibujo ("Avance del trazo de aparición", Range(0, 1)) = 1
        _EsCabeza ("Es la cinta del círculo", Range(0, 1)) = 0
        _Semilla ("Semilla", Float) = 0
        _CabezaDisco ("Disco de cabeza (xyz centro mundo, w radio)", Vector) = (0, -999, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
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
                half4 _Pigmento;
                float4 _CabezaDisco;
                float _Carga, _CargaTinta, _Dibujo, _EsCabeza, _Semilla;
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
                float hebra = Ruido(float3(s.uv.y * 16.0, s.uv.x * 2.5, _Semilla)) * 0.62
                            + Ruido(float3(s.uv.y * 38.0, s.uv.x * 4.2, _Semilla + 4.0)) * 0.38;

                // Grano real de papel de _PSPigmento anclado a la pincelada de la cinta.
                float4 texPapel = SAMPLE_TEXTURE2D(_PSPigmento, sampler_PSPigmento, float2(s.uv.x * 2.8 + _Semilla * 0.13, s.uv.y * 0.9 + _Semilla * 0.07));
                float grano = texPapel.b;
                float manchaPapel = texPapel.r - 0.5;

                // Regla 7: al aparecer la cinta 0 sigue justo al terminar el círculo (0,77..0,98); las otras en 0,81..1,00.
                float puntaDibujo = 0.0;
                if (_Dibujo < 0.999)
                {
                    float inicioD = lerp(0.81, 0.77, _EsCabeza);
                    float av = saturate((_Dibujo - inicioD) / (1.0 - inicioD));
                    float frenteD = av * 1.08 - 0.04 + (hebra - 0.5) * 0.08;
                    if (s.uv.x > frenteD) discard;
                    puntaDibujo = smoothstep(0.10, 0.0, frenteD - s.uv.x) * step(av, 0.99);
                }

                float cargaTinta = saturate(_CargaTinta);
                float orilla = abs(s.uv.y - 0.5) * 2.0;
                float ruidoBorde = (Ruido(float3(s.uv.x * 22.0, s.uv.y * 2.0, _Semilla + 9.0)) - 0.5) * lerp(0.36, 0.22, cargaTinta);
                float borde = 1.0 - smoothstep(lerp(0.58, 0.72, cargaTinta), 0.98, orilla + ruidoBorde);

                // Regla 1: con carga baja se abre en cerdas secas antes; con carga alta corre llena casi hasta la punta.
                float avanceSeco = s.uv.x * lerp(1.04, 0.66, cargaTinta);
                float seco = smoothstep(avanceSeco - lerp(0.16, 0.34, cargaTinta), avanceSeco + 0.08, hebra);
                float punta = 1.0 - smoothstep(0.85, 1.0, s.uv.x);
                // La cinta 0 nace fundida en hebras desde la cola de la cabeza sin escalón de arranque.
                float entradaCabeza = _EsCabeza > 0.5 ? smoothstep(0.0, 0.08, s.uv.x + (hebra - 0.5) * 0.07) : 1.0;
                float forma = borde * seco * punta * entradaCabeza;

                // Ninguna cinta se dibuja jamás sobre el disco de papel de la cabeza desde ningún ángulo de cámara.
                if (_CabezaDisco.w > 0.001)
                {
                    float3 vFrag = TransformWorldToView(s.posWS);
                    float3 vCab = TransformWorldToView(_CabezaDisco.xyz);
                    float rDisco = length(vFrag.xy - vCab.xy) / _CabezaDisco.w;
                    forma *= smoothstep(0.84, 1.06, rDisco);
                }

                // Acumulación capilar de aguada: más densa en las orillas laterales y al final de la pincelada, más transparente en el centro.
                float bordeLateral = smoothstep(0.42, 0.86, orilla + ruidoBorde * 0.5);
                float rematePincel = smoothstep(0.52, 0.88, s.uv.x) * (1.0 - smoothstep(0.88, 1.0, s.uv.x));
                float acumulacion = saturate(bordeLateral * 0.78 + rematePincel * 0.68);

                float noche = saturate((0.76 - _PSNiebla) / 0.30);
                half3 papel = SRGBToLinear(_PSPapel.rgb);
                float baseTinta = _EsCabeza > 0.5
                    ? lerp(lerp(0.042, 0.095, noche * 0.45), lerp(0.05, 0.16, noche * 0.45), smoothstep(0.08, 0.34, s.uv.x))
                    : lerp(0.05, 0.16, noche * 0.45);
                half3 tinta = ValorAColor(saturate(baseTinta + (1.0 - hebra) * 0.07));

                // Regla 6 + Encargo 46 (2): aguada de acuarela fiel al Mercado (Beer-Lambert sobre papel con grano, nunca primario plano).
                float frenteColor = _Carga * 1.18 + (hebra - 0.5) * 0.14 + manchaPapel * 0.12;
                float dentroColor = smoothstep(0.0, 0.16, frenteColor - s.uv.x) * step(0.005, _Carga);
                // En la cinta 0 el arranque conserva exactamente el tono de tinta de las hebras de la cola antes de teñirse.
                if (_EsCabeza > 0.5)
                    dentroColor *= smoothstep(0.24, 0.56, s.uv.x + (hebra - 0.5) * 0.10);
                float orillaFrente = smoothstep(0.15, 0.0, abs(s.uv.x - frenteColor)) * step(0.02, _Carga) * (1.0 - smoothstep(0.92, 1.0, _Carga));

                // Suaviza levemente la saturación extrema para que nunca rebase una zona de acuarela del Mercado.
                float lum = dot(_Pigmento.rgb, half3(0.2126, 0.7152, 0.0722));
                half3 pigAcuarela = lerp(half3(lum, lum, lum), _Pigmento.rgb, 0.76);
                // Centro ligero (densidad ~0,38), borde y remate más cargados (densidad ~1,25), modulado por el grano del papel.
                float densidad = lerp(0.36, 1.28, saturate(acumulacion + orillaFrente * 0.85));
                densidad *= max(0.35, 1.0 + manchaPapel * 0.9 - (grano - 0.5) * 0.75);
                half3 aguada = papel * pow(max(pigAcuarela, half3(0.03, 0.03, 0.03)), max(densidad, 0.08));

                // Mezcla húmeda con la tinta en el frente que avanza y en la orilla oscura.
                half3 mezclaOrilla = lerp(tinta, aguada * 0.55, 0.55);
                half3 colorTenido = lerp(aguada, mezclaOrilla, saturate(orillaFrente * 0.85 + bordeLateral * 0.35));
                half3 color = lerp(tinta, colorTenido, dentroColor);
                color = lerp(color, tinta, puntaDibujo * 0.85);

                // Transparencia real de aguada: centro respirando (0,46..0,62 en color, 0,74 en tinta), bordes más densos (0,88).
                float alfaCentro = lerp(lerp(0.68, 0.84, cargaTinta), lerp(0.46, 0.60, cargaTinta), dentroColor);
                float alfaBorde = lerp(0.84, 0.94, cargaTinta);
                float alfa = forma * lerp(alfaCentro, alfaBorde, saturate(acumulacion + orillaFrente * 0.7)) * lerp(0.86, 1.12, grano);

                return half4(MixFog(color, s.niebla), saturate(alfa));
            }
            ENDHLSL
        }
    }
}
