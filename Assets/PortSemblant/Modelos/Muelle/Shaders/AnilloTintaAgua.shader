// Anillo abierto de tinta sobre el agua al mojar la punta del hilo.
// Nunca se cierra del todo: conserva siempre una apertura angular visible y puntas a pincel seco.
Shader "PortSemblant/Muelle/AnilloTintaAgua"
{
    Properties
    {
        _Progreso ("Avance de apertura (0..1)", Range(0, 1)) = 0
        _Apertura ("Apertura angular (fraccion 0..1)", Range(0.16, 0.45)) = 0.24
        _Giro ("Orientacion de la apertura (rad)", Float) = 0.92
        _Opacidad ("Opacidad", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+3" "RenderType" = "Transparent" }
        Pass
        {
            Name "AnilloTinta"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../../Shaders/Tinta.hlsl"
            #include "../../../Shaders/Pintura.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Progreso;
                float _Apertura;
                float _Giro;
                float _Opacidad;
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
                if (_Opacidad <= 0.004) discard;

                float2 p = s.uv * 2.0 - 1.0;
                float r = length(p);
                if (r > 0.98) discard;

                float ang = atan2(p.y, p.x);
                float aperturaSegura = max(_Apertura, 0.18); // nunca se cierra del todo (>= 64 grados abiertos)
                float largo = 1.0 - aperturaSegura;
                float aNorm = frac((ang + _Giro) / TWO_PI + 1.0);
                if (aNorm > largo) discard;

                float sv = aNorm / largo;
                float calma = 1.0 - _PSReducirMovimiento;
                float pulso = sin(ang * 5.0 + _Time.y * 1.4 * calma) * 0.012 * calma;
                float nTrazo = Ruido(float3(cos(ang) * 4.5, sin(ang) * 4.5, 2.3 + _Progreso * 1.5)) - 0.5;
                float radioActual = lerp(0.16, 0.84, smoothstep(0.0, 1.0, _Progreso)) + pulso + nTrazo * 0.038;

                float puntas = smoothstep(0.0, 0.09, sv) * (1.0 - smoothstep(0.89, 1.0, sv));
                float ancho = lerp(0.068, 0.042, _Progreso) * (0.48 + 0.68 * puntas);

                float d = abs(r - radioActual);
                float tinta = (1.0 - smoothstep(ancho * 0.40, ancho * 1.20, d)) * puntas;
                // Filo claro de papel a ambos lados del trazo oscuro para leerse nitido sobre el agua a 320 px.
                float filo = (1.0 - smoothstep(ancho * 0.95, ancho * 2.35, d)) * puntas * 0.78;

                // Segunda onda interior mas fina, tambien abierta en el mismo hueco.
                float r2 = max(0.09, radioActual - 0.17);
                float tinta2 = (1.0 - smoothstep(0.012, 0.036, abs(r - r2))) * puntas * 0.58 * smoothstep(0.15, 0.45, _Progreso);
                float filo2 = (1.0 - smoothstep(0.025, 0.065, abs(r - r2))) * puntas * 0.42 * smoothstep(0.15, 0.45, _Progreso);

                float maskTinta = saturate(max(tinta, tinta2));
                float maskFilo = saturate(max(filo, filo2));
                float alfa = saturate(max(maskTinta, maskFilo)) * _Opacidad;
                if (alfa < 0.01) discard;

                float pesoTinta = saturate(maskTinta / max(maskTinta + maskFilo * 0.52, 0.001));
                float valor = lerp(0.95, 0.02, pesoTinta);
                half3 col = ValorAColor(valor);
                return half4(MixFog(col, s.niebla), alfa);
            }
            ENDHLSL
        }
    }
}
