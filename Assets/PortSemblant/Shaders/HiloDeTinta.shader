// Hilo de tinta que nace de la mano de la figura: trazo vivo que tiembla ligeramente y se afina al extremo.
// Admite tinte opcional por bloque de propiedades (Almacenes / revelador) sin alterar el aspecto base sin teñir.
Shader "PortSemblant/HiloDeTinta"
{
    Properties
    {
        _Tinte ("Tinte", Color) = (0, 0, 0, 0)
        _IntensidadTinte ("Intensidad tinte", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+3" "RenderType" = "Transparent" }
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
                half4 _Tinte;
                float _IntensidadTinte;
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
                float turno = floor(_Time.y * 4.0) * 0.73 * (1.0 - _PSReducirMovimiento);
                float orilla = abs(s.uv.y - 0.5) * 2.0;
                float temblor = Ruido(float3(s.uv.x * 36.0, s.uv.y * 2.2, 2.0 + turno * 0.25)) * 0.48;
                float alfa = 1.0 - smoothstep(0.42, 0.94, orilla + temblor);
                float punta = 1.0 - smoothstep(0.56, 1.0, s.uv.x + (Ruido(float3(s.uv.x * 58.0, s.uv.y * 5.0, 9.0)) - 0.5) * 0.45);
                alfa *= punta;

                half3 tintaBase = ValorAColor(0.0);
                float carga = saturate(_IntensidadTinte) * smoothstep(0.08, 0.72, s.uv.x);
                half3 colorFinal = lerp(tintaBase, _Tinte.rgb, carga);
                return half4(MixFog(colorFinal, s.niebla), alfa * 0.96);
            }
            ENDHLSL
        }
    }
}
