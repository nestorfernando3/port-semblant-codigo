// Mar pintado de atardecer bajo el balcón de Ciudad Alta:
// conserva exactamente el oleaje de grisalla y papel sin manchas circulares de ZonaDeColor sobre el agua.
Shader "PortSemblant/Mundo4/MarBalcon"
{
    Properties
    {
        _Valor ("Valor (0 tinta, 1 papel)", Range(0, 1)) = 0.84
        _Deriva ("Deriva del oleaje", Float) = 0.08
        _TinteAgua ("Tinte suave de agua", Color) = (0.86, 0.89, 0.90, 1)
        _FuerzaTinte ("Fuerza del tinte", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "MarBalcon"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../../../Shaders/Zonas.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Valor;
                float _Deriva;
                float4 _TinteAgua;
                float _FuerzaTinte;
            CBUFFER_END

            struct Entrada { float4 posOS : POSITION; float3 normalOS : NORMAL; };
            struct Paso { float4 posCS : SV_POSITION; float3 posWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float niebla : TEXCOORD2; };

            Paso Vert(Entrada e)
            {
                Paso s;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.posCS = TransformWorldToHClip(s.posWS);
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float3 n = normalize(s.normalWS);
                float3 w = PesosTriplanares(n);
                float3 dx = ddx(s.posWS), dy = ddy(s.posWS);
                float distancia = distance(s.posWS, _WorldSpaceCameraPos);

                float3 p = s.posWS;
                p.xz += floor(_Time.y * 3.0) / 3.0 * _Deriva * (1.0 - _PSReducirMovimiento);

                float4 pincel = Octavas(p, w, _PSEscala.x, distancia, dx, dy) - 0.5;
                float4 papel = Octavas(s.posWS, w, _PSEscala.y, distancia, dx, dy) - 0.5;
                float4 amplio = Triplanar(p, w, _PSEscala.x * 0.13, dx, dy) - 0.5;

                Light sol = GetMainLight();
                float luz = saturate(dot(n, sol.direction)) + (pincel.r * 0.6 + pincel.g * 0.6 + pincel.a * 0.3) * _PSBandas.w;
                float media = smoothstep(_PSBandas.x - _PSBandas.z, _PSBandas.x + _PSBandas.z, luz);
                float plena = smoothstep(_PSBandas.y - _PSBandas.z, _PSBandas.y + _PSBandas.z, luz);
                float tono = lerp(lerp(_PSTonos.x, _PSTonos.y, media), 1.0, plena);
                float charco = 4.0 * (media * (1.0 - media) + plena * (1.0 - plena));
                tono *= 1.0 - charco * _PSTonos.z;

                float valor = saturate(_Valor) * tono;
                float cuerpo = 0.35 + valor;
                valor += (pincel.r * 1.2 + amplio.r * 1.8) * _PSPincel.x * cuerpo;
                valor += pincel.g * _PSPincel.y * cuerpo;
                valor += smoothstep(0.17, 0.36, pincel.g + papel.b * 0.35) * _PSPincel.w * (1.0 - valor);
                valor += papel.b * _PSPincel.z * cuerpo;

                float cercania = ComputeFogIntensity(s.niebla);
                float lejos = _PSNiebla + papel.b * _PSPincel.z + amplio.r * _PSPincel.x;
                half3 gris = ValorAColor(lerp(lejos, valor, cercania));
                half3 tintado = gris * lerp(half3(1, 1, 1), (half3)_TinteAgua.rgb, _FuerzaTinte);
                return half4(tintado, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertDepth
            #pragma fragment FragDepth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct EntradaD { float4 posOS : POSITION; };
            float4 VertDepth(EntradaD e) : SV_POSITION { return TransformObjectToHClip(e.posOS.xyz); }
            half4 FragDepth() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertDN
            #pragma fragment FragDN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct EntradaDN { float4 posOS : POSITION; float3 normalOS : NORMAL; };
            struct PasoDN { float4 posCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            PasoDN VertDN(EntradaDN e)
            {
                PasoDN s;
                s.posCS = TransformObjectToHClip(e.posOS.xyz);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                return s;
            }
            float4 FragDN(PasoDN s) : SV_Target
            {
                float3 n = normalize(s.normalWS);
                return float4(n, 0.0);
            }
            ENDHLSL
        }
    }
}
