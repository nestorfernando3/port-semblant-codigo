// Mancha viva de la figura pegada a la pared o cornisa: aguada de tinta profunda con cerdas que siguen
// el avance, orilla húmeda irregular de tinta sobre papel y el círculo abierto de la cabeza como anillo interior.
// Con movimiento reducido usa dos poses fijas sin ondulación ni temblor.
Shader "PortSemblant/ManchaDeTinta"
{
    Properties
    {
        _Presencia ("Presencia", Range(0, 1)) = 1
        _Estiramiento ("Estiramiento en dirección de viaje", Range(-1, 1)) = 0
        _Rapidez ("Rapidez normalizada", Range(0, 1)) = 0
        _Apertura ("Apertura del círculo abierto", Range(0.08, 0.45)) = 0.22
        _CargaTinta ("Carga de tinta", Range(0, 1)) = 0.85
        _PoseReducida ("Pose en movimiento reducido (0 quieta, 1 viajando)", Range(0, 1)) = 0
        _PigmentoMancha ("Pigmento de la figura", Color) = (0.14, 0.56, 0.68, 1)
        _CantidadMancha ("Intensidad del pigmento", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+2" "RenderType" = "Transparent" }
        Pass
        {
            Name "ManchaDeTinta"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Offset -2, -4
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../../../Shaders/Tinta.hlsl"
            #include "../../../Shaders/Pintura.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Presencia, _Estiramiento, _Rapidez, _Apertura, _CargaTinta, _PoseReducida, _CantidadMancha;
                half4 _PigmentoMancha;
            CBUFFER_END

            struct Entrada
            {
                float4 posOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0; // x: transversal (0..1), y: longitudinal a lo largo del camino (0..1)
            };

            struct Paso
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float niebla : TEXCOORD3;
            };

            Paso Vert(Entrada e)
            {
                Paso s;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.posCS = TransformWorldToHClip(s.posWS);
                s.uv = e.uv;
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                if (_Presencia <= 0.002) discard;

                float calma = 1.0 - _PSReducirMovimiento;
                float t = _Time.y * calma;
                float carga = saturate(_CargaTinta);
                float estira = _PSReducirMovimiento > 0.5 ? (_PoseReducida * 0.62 * sign(_Estiramiento + 0.0001)) : _Estiramiento;
                float rapidez = _PSReducirMovimiento > 0.5 ? _PoseReducida : saturate(_Rapidez);
                float magEstira = abs(estira);

                // Coordenadas centradas (-1..1). El eje Y sigue el sentido de viaje (cola atrás, frente adelante).
                float2 p = s.uv * 2.0 - 1.0;
                float dir = estira >= 0.0 ? 1.0 : -1.0;
                float yViaje = p.y * dir;

                // Deformación en gota y pincelada al correr; margen amplio dentro del cuadro UV para nunca recortar recto.
                float escalaX = lerp(1.36, 1.66, magEstira) * lerp(1.0, 1.28, smoothstep(0.05, -0.82, yViaje) * magEstira);
                float escalaY = lerp(1.26, 1.08, magEstira);
                float2 q = float2(p.x * escalaX + 0.03 * yViaje, (yViaje - magEstira * 0.09) * escalaY);

                float r = length(q);

                // Ruido cartesiano asimétrico de aguada sobre papel (evita lóbulos repetidos en círculo).
                float pulso = calma * 0.16;
                float nForma = (Mancha(float3(q * 2.4 + float2(3.7, 1.9), t * 0.9 * pulso + 2.3)) - 0.5) * 0.32;
                float nFino = (Ruido(float3(q * 7.5 + float2(8.1, 4.3), t * 1.1 * pulso + 6.1)) - 0.5) * 0.15;
                float cerdasCola = Ruido(float3(p.x * 24.0, yViaje * 3.2, 3.7)) * 0.62
                                 + Ruido(float3(p.x * 54.0, yViaje * 5.0, 9.1)) * 0.38;

                // Cola de cerdas de pincel seco detrás del avance.
                float zonaCola = smoothstep(-0.04, -0.80, yViaje) * magEstira;
                float bordeCola = zonaCola * (1.0 - cerdasCola) * 0.68;
                float radioPresencia = lerp(0.18, 0.86, smoothstep(0.0, 1.0, _Presencia));
                float borde = r / max(radioPresencia, 0.05) + nForma + nFino + bordeCola;

                // Guarda suave contra los límites del parche UV para que la silueta nunca muestre un corte recto.
                float guarda = (1.0 - smoothstep(0.78, 0.98, abs(p.x))) * (1.0 - smoothstep(0.80, 0.98, abs(p.y)));
                float haloExt = smoothstep(0.84, 0.98, borde) * (1.0 - smoothstep(0.98, 1.22, borde)) * _Presencia * guarda;
                float cuerpo = (1.0 - smoothstep(0.68, 0.98, borde)) * smoothstep(0.0, 0.25, _Presencia) * guarda;
                float orillaOscura = smoothstep(0.56, 0.78, borde) * (1.0 - smoothstep(0.78, 0.98, borde)) * _Presencia * guarda;

                // Círculo abierto caligráfico de la cabeza dentro de la mancha (vientre ancho, hueco abierto claro, igual que TrazoAbierto).
                float2 cAnillo = float2(p.x * 2.55, (yViaje - magEstira * 0.10) * 2.55);
                float rAnillo = length(cAnillo);
                float nAnillo = (Ruido(float3(cAnillo * 4.8, 4.1)) - 0.5) * 0.06;
                float aperturaSegura = max(_Apertura, 0.18);
                float aCirc = frac((atan2(cAnillo.y, cAnillo.x) + 2.35) / TWO_PI + 1.0);
                float largoArco = 1.0 - aperturaSegura;
                float sv = aCirc / largoArco;
                float enArco = smoothstep(0.0, 0.07, sv) * (1.0 - smoothstep(0.88, 1.0, sv));
                float vientre = smoothstep(0.0, 0.28, sv) * (1.0 - smoothstep(0.42, 1.0, sv));
                float grosorPapel = 0.095 + 0.090 * vientre;

                // Solo el trazo abierto de papel: el interior es la misma tinta del cuerpo, para que nunca parezca un ojo.
                float aroPapel = (1.0 - smoothstep(grosorPapel * 0.45, grosorPapel * 1.35, abs(rAnillo - 0.56 + nAnillo)))
                               * enArco * smoothstep(0.18, 0.65, _Presencia);

                float mascaraTotal = saturate(cuerpo + haloExt * 0.55 + aroPapel * 0.75);
                clip(mascaraTotal - 0.015);

                float grano = SAMPLE_TEXTURE2D(_PSPigmento, sampler_PSPigmento, s.posWS.xy * 1.3 + s.posWS.zy * 1.3).b;
                float noche = saturate((0.76 - _PSNiebla) / 0.30);

                half3 papel = SRGBToLinear(_PSPapel.rgb);
                half3 tintaProfunda = ValorAColor(lerp(0.032, 0.080, noche * 0.45));
                half3 tintaMedia = ValorAColor(lerp(0.13, 0.21, noche * 0.45));

                // Cuerpo negro aterciopelado con ligero grano de papel y acumulación capilar en la orilla.
                half3 color = lerp(tintaMedia, tintaProfunda, saturate(0.58 + orillaOscura * 0.55 + (1.0 - r) * 0.25));

                // Pigmento acumulado por la figura velado como acuarela en el borde húmedo.
                if (_CantidadMancha > 0.01)
                {
                    half3 pigVivo = max(_PigmentoMancha.rgb, half3(0.02, 0.02, 0.02));
                    half3 veladura = papel * pow(pigVivo, 0.95);
                    float zonaPig = smoothstep(0.36, 0.80, borde) * cuerpo * _CantidadMancha * 0.62;
                    color = lerp(color, veladura * 0.65 + color * 0.35, zonaPig);
                }

                // Brillo húmedo sobre la tinta viva.
                float3 n = normalize(s.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(s.posWS));
                Light sol = GetMainLight();
                float3 h = normalize(sol.direction + v);
                float spec = pow(saturate(dot(n, h)), 26.0) * (0.50 + 0.35 * rapidez) * cuerpo;
                color += papel * spec * 0.52;

                // Círculo abierto de la cabeza dentro de la mancha: anillo abierto luminoso sobre negro aterciopelado.
                half3 papelCabeza = ValorAColor(0.96);
                color = lerp(color, papelCabeza, saturate(aroPapel * 0.95));

                // Halo fino exterior de papel.
                color = lerp(color, ValorAColor(0.95), haloExt * 0.52 * (1.0 - cuerpo));

                float alfa = saturate(cuerpo * lerp(0.90, 0.98, carga) + orillaOscura * 0.35 + haloExt * 0.34)
                           * lerp(0.90, 1.10, grano) * saturate(_Presencia * 1.15);
                return half4(MixFog(color, s.niebla), saturate(alfa));
            }
            ENDHLSL
        }
    }
}
