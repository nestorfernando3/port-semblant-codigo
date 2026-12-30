// Cuerpo continuo de la figura (manto, piernas y brazo único): papel limpio, un solo gris
// de aguada y negros profundos de tinta con grosor de pincelada variable y unión sin costuras
// entre cuello, torso, hombro, brazo y faldón.
// Conserva las 7 reglas de la tinta, dilución Beer-Lambert con orilla oscura y lectura nocturna.
Shader "PortSemblant/FiguraPincelada"
{
    Properties
    {
        _Definicion ("Definición", Range(0, 1)) = 0
        _Modo ("Modo (0 manto, 1 piernas, 2 brazo)", Range(0, 2)) = 0
        _CargaTinta ("Carga de tinta (0 seco, 1 lleno)", Range(0, 1)) = 0.85
        _Dibujo ("Avance del trazo de aparición", Range(0, 1)) = 1
        _FlujoHilo ("Tinta hacia la mano (0 reposo, 1 hilo lanzado)", Range(0, 1)) = 0
        _PulsoFlujo ("Frente del recorrido de tinta por el brazo", Range(-0.3, 1.3)) = -0.3
        _FuerzaPulso ("Intensidad del pulso de tinta en brazo", Range(0, 1)) = 0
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
        #include "../Shaders/Tinta.hlsl"
        #include "../Shaders/Pintura.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Definicion, _Modo, _CargaTinta, _Dibujo, _CantidadMancha, _CantidadManchas;
            float _FlujoHilo, _PulsoFlujo, _FuerzaPulso;
            half4 _PigmentoMancha, _PigmentoMancha2, _PigmentoMancha3, _PigmentoMancha4, _PigmentoMancha5;
        CBUFFER_END

        struct Entrada
        {
            float4 posOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float3 reposo : TEXCOORD1;
        };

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

        // Pincelada orgánica del bajo: mechones amplios y colas finas de pincel, sin dientes de sierra.
        float CerdasFluida(float2 uv)
        {
            float mechon = Ruido(float3(uv.x * 13.0, uv.y * 1.4, 2.7)) * 0.54;
            float hebraMedia = Ruido(float3(uv.x * 32.0, uv.y * 2.0, 6.1)) * 0.30;
            float cerdaFina = Ruido(float3(uv.x * 76.0, uv.y * 2.8, 9.4)) * 0.16;
            return mechon + hebraMedia + cerdaFina;
        }

        void RecortarPincel(Paso s, out float puntaDibujo)
        {
            puntaDibujo = 0.0;
            bool esPierna = _Modo > 0.5 && _Modo < 1.5;
            bool esBrazo = _Modo >= 1.5;
            float cerdas = CerdasFluida(s.uv);

            // Regla 7: aparición continua en 1,2 s (manto 0..0,44, piernas 0,28..0,62, brazo 0,45..0,74).
            if (_Dibujo < 0.999)
            {
                float avance = esBrazo
                    ? saturate((_Dibujo - 0.45) / 0.29)
                    : (esPierna ? saturate((_Dibujo - 0.28) / 0.34) : saturate(_Dibujo / 0.44));
                float frente = avance * 1.12 - 0.05 + (cerdas - 0.5) * 0.09;
                clip(frente - s.uv.y);
                puntaDibujo = smoothstep(0.11, 0.0, frente - s.uv.y) * step(avance, 0.99);
            }

            float carga = saturate(_CargaTinta);
            if (esBrazo)
            {
                clip(s.uv.y - 0.015);
                return;
            }
            if (esPierna)
            {
                float cortePie = lerp(0.08, 0.03, carga);
                clip(1.03 - s.uv.y - cerdas * cortePie);
                return;
            }

            // Bajo del manto: colas fluidas de pincel que se leen limpias a 320 px.
            float inicio = lerp(0.82, 0.91, _Definicion) + lerp(-0.05, 0.03, carga);
            float falta = saturate((s.uv.y - inicio) / max(1.0 - inicio, 0.05));
            float perfilPunta = pow(falta, 1.22);
            clip(cerdas - perfilPunta * lerp(0.90, 0.68, carga) + lerp(0.06, 0.17, carga));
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
                RecortarPincel(s, puntaDibujo);

                bool esPierna = _Modo > 0.5 && _Modo < 1.5;
                bool esBrazo = _Modo >= 1.5;
                bool fuera = IS_FRONT_VFACE(cara, true, false);
                float3 n = normalize(s.normalWS) * (fuera ? 1.0 : -1.0);
                float3 v = normalize(GetWorldSpaceViewDir(s.posWS));
                float ndv = saturate(dot(n, v));
                float carga = saturate(_CargaTinta);

                float mancha = Mancha(s.reposo * float3(4.5, 2.5, 4.5));
                float3 nReposo = esBrazo
                    ? normalize(float3(s.reposo.x - 0.14, 0.22, s.reposo.z) + float3(0.0, 0.0, 1e-4))
                    : normalize(float3(s.reposo.x, 0.14, s.reposo.z) + float3(0.0, 0.0, 1e-4));
                float grano = Triplanar(s.reposo, PesosTriplanares(nReposo), 0.9, ddx(s.reposo), ddy(s.reposo)).b - 0.5;
                float trazo = Ruido(float3(s.uv.x * 30.0, s.uv.y * 1.7, 1.7)) * 0.60
                            + Ruido(float3(s.uv.x * 80.0, s.uv.y * 2.6, 5.2)) * 0.40;
                // Hebras secas para carga baja (regla 1): vetas de papel dentro del negro sin perder la silueta.
                float hebraSeca = smoothstep(0.46, 0.72, trazo);
                float sequedad = (1.0 - carga) * hebraSeca;

                Light sol = GetMainLight(TransformWorldToShadowCoord(s.posWS));
                float luz = dot(n, sol.direction) * 0.5 + 0.5;
                luz *= lerp(0.70, 1.0, sol.shadowAttenuation);
                luz += (mancha - 0.5) * 0.16 + (trazo - 0.5) * 0.08;
                // Un solo gris intermedio suave entre el papel limpio y la tinta profunda.
                float enLuz = smoothstep(0.38, 0.50, luz);

                float noche = saturate((0.76 - _PSNiebla) / 0.30);

                // Presión caligráfica variable: engrosa el trazo en curvas suaves y lo afina en zonas luminosas.
                float presionPincel = Ruido(s.reposo * float3(2.6, 2.0, 2.6) + float3(4.1, 1.3, 7.7));
                float fresnel = 1.0 - ndv;

                float valor;
                if (esPierna)
                {
                    float bordePie = smoothstep(0.56, 0.84, fresnel);
                    valor = lerp(0.036, 0.11, enLuz);
                    valor = lerp(valor, 0.56, sequedad * 0.48 * (1.0 - bordePie * 0.65));
                    valor = lerp(valor, valor + 0.24 * (1.0 - bordePie * 0.5), noche * 0.55);
                }
                else if (esBrazo)
                {
                    // Toda la manga superior (uv.y < 0,44) se funde en papel y gris con el manto sin línea interior.
                    float enHombro = 1.0 - smoothstep(0.14, 0.44, s.uv.y);
                    float sombraBrazo = lerp(0.60, 0.97, enLuz);
                    valor = lerp(sombraBrazo, lerp(0.74, 0.97, enLuz), enHombro * 0.42);

                    // Contorno caligráfico de grosor variable: nace limpio desde el codo y gana tinta hacia la mano.
                    float anchoContorno = lerp(0.62, 0.45, presionPincel) + lerp(0.05, -0.04, carga);
                    float contornoBrazo = smoothstep(anchoContorno, anchoContorno + 0.19, fresnel + (mancha - 0.5) * 0.13);
                    contornoBrazo *= (1.0 - enHombro) * (1.0 - noche * 0.46);

                    // Mano y muñeca mojadas en tinta profunda (palma y dedos expresivos que sostienen el hilo).
                    float manoTinta = smoothstep(0.72, 0.94, s.uv.y + (mancha - 0.5) * 0.11);

                    // Regla 5: tinta corriendo visiblemente por el brazo al lanzar y al recoger el hilo.
                    float hebraB = Ruido(float3(s.uv.x * 26.0, s.uv.y * 4.5, 2.3));
                    float frentePulso = smoothstep(0.22, 0.0, abs(s.uv.y - _PulsoFlujo) + (hebraB - 0.5) * 0.08) * _FuerzaPulso;
                    float brazoLleno = smoothstep(0.14, 0.50, s.uv.y + (hebraB - 0.5) * 0.12) * _FlujoHilo;
                    float tintaFlujo = saturate(frentePulso * 0.96 + brazoLleno * 0.86);

                    float fuerzaTinta = saturate(max(contornoBrazo * lerp(0.74, 0.95, carga), max(manoTinta * 0.93, tintaFlujo)));
                    fuerzaTinta *= lerp(1.0 - smoothstep(0.52, 0.78, hebraB) * 0.45, 1.0, carga);
                    valor = lerp(valor, 0.036, fuerzaTinta);
                    valor = lerp(valor, max(valor, 0.90), noche * smoothstep(0.15, 0.75, 1.0 - s.uv.y) * 0.34);
                }
                else if (!fuera)
                {
                    // Interior del manto: tinta profunda aterciopelada (se abre en hebras al correr con carga baja).
                    valor = lerp(0.04, 0.125, enLuz * 0.35);
                    valor = lerp(valor, 0.54, sequedad * 0.40);
                }
                else
                {
                    // Exterior del manto: papel limpio (0,97) y un gris aguado (0,60) que modela pliegues fluidos.
                    valor = lerp(0.60, 0.97, enLuz);

                    // Suave caída vertical de aguada en los pliegues largos del abrigo (da volumen pintado en grises y 320 px).
                    float vetaPliegue = smoothstep(0.58, 0.84, Ruido(float3(s.uv.x * 11.0, s.uv.y * 1.1, 3.3))) * smoothstep(0.22, 0.74, s.uv.y);
                    valor = lerp(valor, min(valor, 0.58), vetaPliegue * 0.36);

                    // Bajo mojado en tinta: transición húmeda de aguada con orilla capilar hacia negro profundo.
                    float alturaTinta = lerp(0.58, 0.42, carga);
                    float ruidoSubida = (mancha - 0.5) * lerp(0.28, 0.19, carga) + (trazo - 0.5) * lerp(0.28, 0.13, carga);
                    float campoBajo = s.uv.y + ruidoSubida;
                    float sube = smoothstep(alturaTinta, 0.88, campoBajo);
                    float orillaHumeda = smoothstep(alturaTinta - 0.06, alturaTinta + 0.02, campoBajo)
                                        * (1.0 - smoothstep(alturaTinta + 0.02, alturaTinta + 0.14, campoBajo));
                    float tintaBajo = sube * lerp(1.0 - hebraSeca * 0.55, 1.0, carga);
                    valor = lerp(valor, 0.44, orillaHumeda * 0.32 * carga);
                    valor = lerp(valor, 0.036, saturate(tintaBajo));

                    // Cuello fundido en aguada suave y hebras verticales que enlazan con el círculo abierto sin corte.
                    float hebrasCuello = Ruido(float3(s.uv.x * 42.0, s.uv.y * 3.0, 6.3)) * 0.56
                                       + Ruido(float3(s.uv.x * 96.0, s.uv.y * 4.8, 2.1)) * 0.44;
                    float subeCuello = 1.0 - smoothstep(0.004, 0.115, s.uv.y + (mancha - 0.5) * 0.045);
                    float aguadaCuello = subeCuello * lerp(0.36, 0.58, carga) * (0.62 + 0.54 * mancha);
                    float trazoHebras = (1.0 - smoothstep(0.002, 0.105, s.uv.y + (hebrasCuello - 0.5) * 0.070))
                                      * smoothstep(lerp(0.42, 0.24, carga), lerp(0.72, 0.54, carga), hebrasCuello);
                    float tintaCuello = saturate(max(aguadaCuello * 0.68, trazoHebras * lerp(0.74, 0.90, carga)));
                    valor = lerp(valor, 0.042, tintaCuello);

                    // Canto de la abertura asimétrica del abrigo: pincelada continua de grosor variable.
                    float canto = min(s.uv.x, 1.0 - s.uv.x);
                    float anchoCanto = lerp(0.015, 0.030, presionPincel * 0.65 + carga * 0.35);
                    float filo = (1.0 - smoothstep(0.005, anchoCanto, canto + (trazo - 0.5) * 0.006)) * smoothstep(0.38, 0.48, s.uv.y);
                    valor = lerp(valor, 0.038, filo * lerp(0.76, 0.96, carga));

                    // Contorno caligráfico de silueta con grosor variable (más lleno en curvas y caída, más ligero en luz).
                    // Se suaviza en todo el encaje del hombro derecho (x > 0,07, y en 1,24..1,54) para borrar la costura.
                    float mascaraHombroDer = smoothstep(0.06, 0.135, s.reposo.x)
                                           * smoothstep(1.22, 1.33, s.reposo.y)
                                           * (1.0 - smoothstep(1.48, 1.56, s.reposo.y));
                    float umbralIni = lerp(0.62, 0.44, presionPincel) + lerp(0.05, -0.04, carga);
                    float contorno = smoothstep(umbralIni, umbralIni + 0.19, fresnel + (mancha - 0.5) * 0.14);
                    float fuerzaContorno = lerp(0.76 * (1.0 - hebraSeca * 0.32), 0.95, carga);
                    fuerzaContorno *= (1.0 - mascaraHombroDer * 0.85) * (1.0 - noche * 0.50);
                    valor = lerp(valor, 0.036, contorno * fuerzaContorno);

                    // De noche conserva claridad de papel en torso y hombros para destacarse en el Barrio Viejo.
                    valor = lerp(valor, max(valor, 0.92), noche * smoothstep(0.45, 0.85, 1.0 - s.uv.y) * 0.40);
                }

                // Punta húmeda del trazo de aparición (regla 7).
                valor = lerp(valor, 0.03, puntaDibujo * 0.95);

                half3 color = ValorAColor(saturate(valor + grano * _PSPincel.z * 0.75));

                // Regla 6: manchas de los mundos como aguada de acuarela sobre papel con orilla oscura.
                if (_CantidadMancha > 0.001 && fuera && !esPierna && !esBrazo)
                {
                    float alto = 1.0 - s.uv.y;
                    float campo = s.uv.y + (mancha - 0.5) * 0.36;
                    float zona = smoothstep(0.32, 0.58, campo) * (1.0 - smoothstep(0.84, 0.96, s.uv.y));
                    float orillaAcuarela = smoothstep(0.28, 0.40, campo) * (1.0 - smoothstep(0.40, 0.54, campo));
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
            half4 FragSombra(Paso s) : SV_Target { float p; RecortarPincel(s, p); return 0; }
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
            float4 Frag(Paso s) : SV_Target { float p; RecortarPincel(s, p); return s.posCS.z; }
            ENDHLSL
        }

        Pass
        {
            // Manto y brazo comparten el mismo identificador (0,43) y alinean su normal en el hombro
            // para que PasadaDeTinta funda cuerpo y manga en una sola silueta continua sin costura.
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(Paso s, FRONT_FACE_TYPE cara : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float p;
                RecortarPincel(s, p);
                float3 n = normalize(s.normalWS) * (IS_FRONT_VFACE(cara, 1.0, -1.0));
                bool esPierna = _Modo > 0.5 && _Modo < 1.5;
                bool esBrazo = _Modo >= 1.5;
                if (esBrazo)
                {
                    float fusion = 1.0 - smoothstep(0.08, 0.34, s.uv.y);
                    float3 ejeHombro = normalize(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20) + float3(1e-4, 0, 0));
                    n = normalize(lerp(n, ejeHombro, fusion * 0.68));
                }
                return float4(n, esPierna ? 0.37 : 0.43);
            }
            ENDHLSL
        }
    }
}
