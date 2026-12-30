// Manto y piernas de la figura: papel limpio, un solo gris y negros profundos de tinta.
// Responde a _CargaTinta (regla 1: pincel seco al correr, lleno al reposar),
// mezcla el pigmento como acuarela con orilla oscura (regla 6) y se dibuja en 1,2 s al aparecer (regla 7).
Shader "PortSemblant/FiguraManto"
{
    Properties
    {
        _Definicion ("Definición", Range(0, 1)) = 0
        _EsPierna ("Es pierna (todo tinta)", Range(0, 1)) = 0
        _CargaTinta ("Carga de tinta (0 seco, 1 lleno)", Range(0, 1)) = 0.85
        _Dibujo ("Avance del trazo de aparición", Range(0, 1)) = 1
        _PigmentoMancha ("Pigmento mundo 1", Color) = (0, 0, 0, 0)
        _CantidadMancha ("Intensidad de la mancha", Range(0, 1)) = 0
        _PigmentoMancha2 ("Pigmento mundo 2", Color) = (0, 0, 0, 0)
        _PigmentoMancha3 ("Pigmento mundo 3", Color) = (0, 0, 0, 0)
        _PigmentoMancha4 ("Pigmento mundo 4", Color) = (0, 0, 0, 0)
        _PigmentoMancha5 ("Pigmento mundo 5", Color) = (0, 0, 0, 0)
        _CantidadManchas ("Cantidad de manchas", Range(0, 5)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Tinta.hlsl"
        #include "Pintura.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Definicion, _EsPierna, _CargaTinta, _Dibujo, _CantidadMancha, _CantidadManchas;
            half4 _PigmentoMancha, _PigmentoMancha2, _PigmentoMancha3, _PigmentoMancha4, _PigmentoMancha5;
        CBUFFER_END

        struct Entrada { float4 posOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float3 reposo : TEXCOORD1; };
        struct Paso
        {
            float4 posCS : SV_POSITION;
            float3 reposo : TEXCOORD0;
            float3 posWS : TEXCOORD1;
            float3 normalWS : TEXCOORD2;
            float niebla : TEXCOORD3;
            float2 uv : TEXCOORD4;
        };

        Paso Vert(Entrada e)
        {
            Paso s;
            s.reposo = e.reposo;
            s.posWS = TransformObjectToWorld(e.posOS.xyz);
            s.normalWS = TransformObjectToWorldNormal(e.normalOS);
            s.posCS = TransformWorldToHClip(s.posWS);
            s.niebla = ComputeFogFactor(s.posCS.z);
            s.uv = e.uv;
            return s;
        }

        // Cerdas de pincel seco: hebras a lo largo de la caída que terminan a alturas distintas.
        float Cerdas(float2 uv) { return Ruido(float3(uv.x * 78.0, uv.y * 2.8, 3.1)) * 0.62 + Ruido(float3(uv.x * 25.0, uv.y * 1.7, 8.4)) * 0.38; }

        void Deshilachar(Paso s, out float puntaDibujo)
        {
            puntaDibujo = 0.0;
            float cerdas = Cerdas(s.uv);

            // Regla 7: al aparecer se dibuja de arriba abajo (manto 0..0.44, piernas 0.30..0.64).
            if (_Dibujo < 0.999)
            {
                float avance = _EsPierna > 0.5
                    ? saturate((_Dibujo - 0.28) / 0.34)
                    : saturate(_Dibujo / 0.44);
                float frente = avance * 1.12 - 0.06 + (cerdas - 0.5) * 0.10;
                clip(frente - s.uv.y);
                puntaDibujo = smoothstep(0.11, 0.0, frente - s.uv.y) * step(avance, 0.99);
            }

            float carga = saturate(_CargaTinta);
            if (_EsPierna > 0.5)
            {
                float cortePie = lerp(0.12, 0.05, carga);
                clip(1.04 - s.uv.y - cerdas * cortePie);
                return;
            }
            // Con carga baja las cerdas del bajo se abren antes; con carga alta el borde es más lleno y redondeado.
            float inicio = lerp(0.75, 0.88, _Definicion) + lerp(-0.07, 0.04, carga);
            float falta = saturate((s.uv.y - inicio) / max(1.0 - inicio, 0.05));
            clip(cerdas - falta * lerp(0.96, 0.72, carga) + lerp(0.03, 0.14, carga));
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half3 PigmentoEnAltura(float h)
            {
                half3 c = _PigmentoMancha.rgb;
                float n = max(_CantidadManchas - 1.0, 0.0);
                float x = saturate(h) * n;
                c = lerp(c, _PigmentoMancha2.rgb, smoothstep(0.2, 0.8, x) * step(0.5, n));
                c = lerp(c, _PigmentoMancha3.rgb, smoothstep(1.2, 1.8, x));
                c = lerp(c, _PigmentoMancha4.rgb, smoothstep(2.2, 2.8, x));
                return lerp(c, _PigmentoMancha5.rgb, smoothstep(3.2, 3.8, x));
            }

            half4 Frag(Paso s, FRONT_FACE_TYPE cara : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float puntaDibujo;
                Deshilachar(s, puntaDibujo);

                bool fuera = IS_FRONT_VFACE(cara, true, false);
                float3 n = normalize(s.normalWS) * (fuera ? 1.0 : -1.0);
                float3 v = normalize(GetWorldSpaceViewDir(s.posWS));
                float carga = saturate(_CargaTinta);

                float mancha = Mancha(s.reposo * float3(4.8, 2.6, 4.8));
                // Pesos triplanares según la normal radial en reposo: evita cualquier raya horizontal al mirar el manto de lado.
                float3 nReposo = normalize(float3(s.reposo.x, 0.14, s.reposo.z) + float3(0.0, 0.0, 1e-4));
                float grano = Triplanar(s.reposo, PesosTriplanares(nReposo), 0.9, ddx(s.reposo), ddy(s.reposo)).b - 0.5;
                float trazo = Ruido(float3(s.uv.x * 36.0, s.uv.y * 1.6, 1.7)) * 0.62 + Ruido(float3(s.uv.x * 96.0, s.uv.y * 2.5, 5.2)) * 0.38;
                // Hebras secas para carga baja (regla 1): abren vetas de papel dentro del negro sin perder la silueta.
                float hebraSeca = smoothstep(0.46, 0.72, trazo);
                float sequedad = (1.0 - carga) * hebraSeca;

                Light sol = GetMainLight(TransformWorldToShadowCoord(s.posWS));
                float luz = dot(n, sol.direction) * 0.5 + 0.5;
                luz *= lerp(0.66, 1.0, sol.shadowAttenuation);
                luz += (mancha - 0.5) * 0.18 + (trazo - 0.5) * 0.10;
                // Un solo gris limpio entre el papel y el negro profundo.
                float enLuz = smoothstep(0.42, 0.49, luz);

                float noche = saturate((0.76 - _PSNiebla) / 0.30);
                float valor;
                if (_EsPierna > 0.5)
                {
                    // Piernas de tinta profunda; con carga baja dejan ver hebras secas de papel; de noche un fino brillo de lectura.
                    float bordePie = smoothstep(0.58, 0.85, 1.0 - saturate(dot(n, v)));
                    valor = lerp(0.04, 0.12, enLuz);
                    valor = lerp(valor, 0.58, sequedad * 0.52 * (1.0 - bordePie * 0.65));
                    valor = lerp(valor, valor + 0.24 * (1.0 - bordePie * 0.5), noche * 0.55);
                }
                else if (!fuera)
                {
                    // Interior del manto: tinta profunda (un solo valor oscuro, más rasgado en pincel seco).
                    valor = lerp(0.05, 0.14, enLuz * 0.4);
                    valor = lerp(valor, 0.56, sequedad * 0.42);
                }
                else
                {
                    // Exterior del manto: papel limpio (0,97) y un solo gris intermedio (0,58) en sombra.
                    valor = lerp(0.58, 0.97, enLuz);

                    // El bajo mojado en tinta sube más y más redondo con carga alta; con carga baja se seca en hebras.
                    float alturaTinta = lerp(0.58, 0.44, carga);
                    float ruidoSubida = (mancha - 0.5) * lerp(0.32, 0.22, carga) + (trazo - 0.5) * lerp(0.34, 0.14, carga);
                    float sube = smoothstep(alturaTinta, 0.92, s.uv.y + ruidoSubida);
                    float tintaBajo = sube * lerp(1.0 - hebraSeca * 0.62, 1.0, carga);
                    valor = lerp(valor, 0.04, saturate(tintaBajo));

                    // Cuello pintado en aguada suave y hebras verticales desiguales que tocan siempre la cabeza (sin bloque ni dientes recortados).
                    float hebrasCuello = Ruido(float3(s.uv.x * 46.0, s.uv.y * 3.0, 6.3)) * 0.56
                                       + Ruido(float3(s.uv.x * 104.0, s.uv.y * 4.8, 2.1)) * 0.44;
                    float subeCuello = 1.0 - smoothstep(0.005, 0.145, s.uv.y + (mancha - 0.5) * 0.055);
                    float aguadaCuello = subeCuello * lerp(0.38, 0.62, carga) * (0.62 + 0.58 * mancha);
                    float trazoHebras = (1.0 - smoothstep(0.002, 0.125, s.uv.y + (hebrasCuello - 0.5) * 0.082))
                                      * smoothstep(lerp(0.42, 0.24, carga), lerp(0.72, 0.54, carga), hebrasCuello);
                    float tintaCuello = saturate(max(aguadaCuello * 0.72, trazoHebras * lerp(0.76, 0.92, carga)));
                    valor = lerp(valor, 0.05, tintaCuello);

                    // Canto de la abertura delantera: trazo limpio de tinta.
                    float canto = min(s.uv.x, 1.0 - s.uv.x);
                    float filo = (1.0 - smoothstep(0.006, lerp(0.018, 0.024, carga), canto + (trazo - 0.5) * 0.007)) * smoothstep(0.30, 0.39, s.uv.y);
                    valor = lerp(valor, 0.05, filo * lerp(0.72, 0.96, carga));
                }

                // Contorno de silueta: más grueso y redondo con carga alta, rasgado pero legible con carga baja.
                float fresnel = 1.0 - saturate(dot(n, v));
                float contorno = smoothstep(lerp(0.66, 0.58, carga), lerp(0.84, 0.74, carga), fresnel + (mancha - 0.5) * 0.16);
                if (fuera && _EsPierna < 0.5)
                {
                    float fuerzaContorno = lerp(0.72 * (1.0 - hebraSeca * 0.35), 0.92, carga);
                    valor = lerp(valor, 0.04, contorno * fuerzaContorno * (1.0 - noche * 0.55));
                    // De noche la silueta conserva su claridad de papel para destacarse sobre el Barrio Viejo.
                    valor = lerp(valor, max(valor, 0.92), noche * smoothstep(0.45, 0.85, 1.0 - s.uv.y) * 0.38);
                }

                // Punta húmeda del trazo de aparición (regla 7).
                valor = lerp(valor, 0.03, puntaDibujo * 0.95);

                half3 color = ValorAColor(saturate(valor + grano * _PSPincel.z * 0.75));

                // Regla 6: manchas de los mundos como aguada de acuarela sobre papel con orilla oscura.
                if (_CantidadMancha > 0.001 && fuera && _EsPierna < 0.5)
                {
                    float alto = 1.0 - s.uv.y;
                    float campo = s.uv.y + (mancha - 0.5) * 0.38;
                    float zona = smoothstep(0.30, 0.56, campo) * (1.0 - smoothstep(0.84, 0.96, s.uv.y));
                    float orillaAcuarela = smoothstep(0.26, 0.38, campo) * (1.0 - smoothstep(0.38, 0.52, campo));
                    half3 pigBruto = PigmentoEnAltura(saturate(alto * 1.45 + (s.uv.x - 0.5) * 0.35));
                    float lumP = dot(pigBruto, half3(0.2126, 0.7152, 0.0722));
                    half3 pig = lerp(half3(lumP, lumP, lumP), pigBruto, 0.76);
                    float dens = lerp(0.55, 1.35, orillaAcuarela) * saturate(1.0 - grano * 0.6);
                    half3 veladura = color * pow(max(pig, half3(0.03, 0.03, 0.03)), dens);
                    half3 mezcladoTinta = lerp(veladura, veladura * 0.55 + color * 0.45, smoothstep(0.62, 0.86, s.uv.y));
                    color = lerp(color, mezcladoTinta, saturate((zona + orillaAcuarela * 0.55) * _CantidadMancha * 0.85));
                }

                return half4(MixFog(color, s.niebla), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertSombra
            #pragma fragment FragSombra
            Paso VertSombra(Entrada e)
            {
                Paso s = Vert(e);
                #if UNITY_REVERSED_Z
                s.posCS.z = min(s.posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                s.posCS.z = max(s.posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return s;
            }
            half4 FragSombra(Paso s) : SV_Target { float p; Deshilachar(s, p); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Off ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(Paso s) : SV_Target { float p; Deshilachar(s, p); return s.posCS.z; }
            ENDHLSL
        }

        Pass
        {
            // Identificador propio para que la pasada de tinta recorte a la figura del fondo como al resto de la gente.
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(Paso s, FRONT_FACE_TYPE cara : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float p;
                Deshilachar(s, p);
                float3 n = normalize(s.normalWS) * (IS_FRONT_VFACE(cara, 1.0, -1.0));
                return float4(n, _EsPierna > 0.5 ? 0.37 : 0.43);
            }
            ENDHLSL
        }
    }
}
