// Reflejo pintado sobre el agua: copia invertida de la figura rota en franjas horizontales de tinta.
// Nunca es un espejo: las franjas se deslizan despacio, tiemblan al caminar, se aquietan al detenerse
// y se deshacen al abrirse el anillo de tinta. El circulo de la cabeza permanece siempre abierto.
Shader "PortSemblant/Muelle/ReflejoAguaPintado"
{
    Properties
    {
        _Apertura ("Apertura del circulo", Range(0.16, 0.42)) = 0.27
        _Temblor ("Temblor al caminar", Range(0, 1)) = 0
        _Deshacer ("Deshacer por anillo de tinta", Range(0, 1)) = 0
        _Opacidad ("Opacidad global", Range(0, 1)) = 0.96
        _Aspecto ("Relacion ancho/largo compensada", Float) = 0.85
        _Franjas ("Cantidad de franjas horizontales", Float) = 32
        _GiroApertura ("Angulo del hueco del circulo (rad)", Float) = 2.29
        _Fase ("Fase temporal controlada", Float) = 0
        _CentroOnda ("Centro local de onda (uv)", Vector) = (0.5, 0.5, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+2" "RenderType" = "Transparent" }
        Pass
        {
            Name "ReflejoPintado"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../../Shaders/Tinta.hlsl"
            #include "../../../Shaders/Pintura.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Apertura;
                float _Temblor;
                float _Deshacer;
                float _Opacidad;
                float _Aspecto;
                float _Franjas;
                float _GiroApertura;
                float _Fase;
                float4 _CentroOnda;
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
                if (_Opacidad <= 0.004) discard;

                float calma = 1.0 - _PSReducirMovimiento;
                float t = (_Fase > 0.0001 ? _Fase : _Time.y) * calma;
                float temblor = saturate(_Temblor) * calma;
                float deshacer = saturate(_Deshacer);

                // Franjas horizontales de pintura sobre el agua: rompen la silueta en pinceladas horizontales lentas.
                float nFranjas = max(_Franjas, 10.0);
                float yEsc = s.uv.y * nFranjas;
                float idx = floor(yEsc);
                float fFranja = frac(yEsc);

                float azarF = Azar(float3(idx, 3.7, 11.3));
                float azarF2 = Azar(float3(idx * 1.7 + 5.1, 9.2, 2.4));

                float derivaQuieta = sin(t * 0.90 + idx * 1.35 + azarF * 6.28) * 0.018
                                   + cos(t * 0.52 - idx * 0.72) * 0.010;
                float agitacion = (sin(t * 5.2 + idx * 2.9 + azarF * 6.28) * 0.085
                                 + cos(t * 7.8 - idx * 4.1) * 0.048) * temblor;

                float quiebreFijo = (azarF - 0.5) * 0.032;
                float2 haciaOnda = s.uv - _CentroOnda.xy;
                float distOnda = length(haciaOnda) + 0.001;
                float empuje = deshacer * (0.24 + 0.26 * (azarF2 - 0.5));
                float deslX = quiebreFijo + derivaQuieta + agitacion
                            + ((haciaOnda.x / distOnda) * 0.16 + sin(idx * 2.7 + t * 2.5) * 0.24) * empuje;
                float deslY = ((haciaOnda.y / distOnda) * 0.05 + (azarF2 - 0.5) * 0.07) * deshacer;

                float2 uv = float2(s.uv.x - deslX, s.uv.y - deslY);
                float bordePlano = smoothstep(0.02, 0.09, s.uv.x) * (1.0 - smoothstep(0.91, 0.98, s.uv.x))
                                 * smoothstep(0.02, 0.08, s.uv.y) * (1.0 - smoothstep(0.92, 0.98, s.uv.y));

                // Separacion limpia entre franjas horizontales (fino en reposo para leer el aro abierto incluso a 320 px).
                float huecoFranja = lerp(0.11, 0.30, temblor) + deshacer * 0.40;
                float ondaBorde = (Ruido(float3(uv.x * 14.0, idx * 2.3, 4.1)) - 0.5) * 0.14;
                float mascaraFranja = smoothstep(huecoFranja * 0.5, huecoFranja * 0.5 + 0.12, fFranja + ondaBorde)
                                    * (1.0 - smoothstep(1.0 - huecoFranja * 0.5 - 0.12, 1.0 - huecoFranja * 0.5, fFranja + ondaBorde));
                float roturaAgua = Ruido(float3(uv.x * 8.0 + idx * 0.7, idx * 1.9, t * 0.25 + 2.0));
                mascaraFranja *= smoothstep(deshacer * 0.66, deshacer * 0.66 + 0.24, roturaAgua);

                // Coordenadas compensadas para que el circulo abierto se lea redondo desde la vista rasante del embarcadero.
                float asp = max(_Aspecto, 0.35);
                float2 p = float2((uv.x - 0.5) * 2.0 * asp, (uv.y - 0.5) * 2.0);
                float grano = Ruido(float3(uv * 24.0, 5.3));
                float pincel = Ruido(float3(uv.x * 12.0, uv.y * 5.0, 1.9));

                // ---- 1. CABEZA INVERTIDA DE CIRCULO ABIERTO (aro luminoso con borde de tinta y boca lateral inconfundible) ----
                // Deja el centro transparente al agua y corta un hueco ancho (~97 grados) hacia el costado libre
                // para contrastar a simple vista con el circulo cerrado del cartel incluso a 320 px.
                float2 centroCab = float2(0.0, 0.52);
                float2 dCab = p - centroCab;
                // Compensa el escorzo de la vista rasante sobre el agua para que el aro abierto se lea circular.
                float2 dCabCirc = float2(dCab.x, dCab.y * 0.66);
                float rCab = length(dCabCirc);
                float angCab = atan2(dCabCirc.y, dCabCirc.x);

                float aperturaSegura = max(_Apertura, 0.20);
                float largoArco = 1.0 - aperturaSegura;
                float aNorm = frac((angCab + _GiroApertura) / TWO_PI + 1.0);
                float sv = aNorm / largoArco;

                float radioAro = 0.275 + (pincel - 0.5) * 0.015;
                float puntasArco = smoothstep(0.0, 0.07, sv) * (1.0 - smoothstep(0.91, 1.0, sv));
                float dentroArco = step(aNorm, largoArco) * puntasArco;

                // Aro principal ancho en papel claro envuelto por un filo de tinta oscura (se lee nitido sobre agua oscura).
                float grosorPapelAro = 0.070 * (0.55 + 0.58 * sin(saturate(sv) * PI));
                float grosorTintaAro = 0.036 * (0.52 + 0.62 * sin(saturate(sv) * PI));
                float aroPapel = (1.0 - smoothstep(grosorPapelAro * 0.48, grosorPapelAro * 1.18, abs(rCab - radioAro))) * dentroArco;
                // Reborde oscuro interior y exterior que dibuja el trazo de tinta abierto sobre el papel.
                float aroTintaExt = (1.0 - smoothstep(grosorTintaAro * 0.35, grosorTintaAro * 1.15, abs(rCab - (radioAro + grosorPapelAro * 0.66)))) * dentroArco;
                float aroTintaInt = (1.0 - smoothstep(grosorTintaAro * 0.35, grosorTintaAro * 1.15, abs(rCab - (radioAro - grosorPapelAro * 0.62)))) * dentroArco * 0.72;
                float aroTinta = saturate(max(aroTintaExt, aroTintaInt));

                // Ligero resplandor interior solo pegado al arco (el centro queda hueco y abierto al agua).
                float centroHueco = 1.0 - aperturaSegura * 0.5;
                float distHueco = abs(aNorm - centroHueco);
                distHueco = min(distHueco, 1.0 - distHueco);
                float bocaLibre = 1.0 - smoothstep(aperturaSegura * 0.36, aperturaSegura * 0.64, distHueco);
                float veloInterior = (1.0 - smoothstep(radioAro * 0.42, radioAro * 0.86, rCab)) * 0.24 * (1.0 - bocaLibre);

                // ---- 2. CUELLO Y MANTO INVERTIDOS (p.y de -0.84 a +0.20) ----
                float hCuerpo = saturate((0.20 - p.y) / 1.02);
                float enCuerpoY = smoothstep(0.25, 0.15, p.y) * smoothstep(-0.86, -0.62, p.y);
                float anchoManto = lerp(0.088, 0.220, smoothstep(0.0, 0.22, hCuerpo))
                                 * lerp(1.0, 1.36, smoothstep(0.26, 0.95, hCuerpo));
                anchoManto += (pincel - 0.5) * 0.04;
                float distMantoX = abs(p.x) / max(anchoManto, 0.02);
                float formaManto = (1.0 - smoothstep(0.70, 1.10, distMantoX)) * enCuerpoY;

                float jirones = smoothstep(0.54, 0.98, hCuerpo);
                float cerdas = Ruido(float3(p.x * 24.0, hCuerpo * 3.0, 7.1));
                formaManto *= (1.0 - jirones * smoothstep(0.28, 0.76, 1.0 - cerdas) * 0.85);

                float bordeManto = smoothstep(0.56, 0.94, distMantoX) * (1.0 - smoothstep(0.94, 1.18, distMantoX)) * enCuerpoY;
                float bajoTinta = formaManto * smoothstep(0.50, 0.94, hCuerpo) * 0.90;

                // ---- 3. UNICO BRAZO EXTENDIDO E HILO SUELTO ----
                float2 aBrazo = float2(0.15, 0.10);
                float2 bBrazo = float2(0.37, -0.15);
                float2 ba = bBrazo - aBrazo;
                float tB = saturate(dot(p - aBrazo, ba) / max(dot(ba, ba), 1e-4));
                float dBrazo = length(p - (aBrazo + ba * tB));
                float brazoMask = 1.0 - smoothstep(0.028, 0.058, dBrazo);

                float2 aHilo = bBrazo;
                float2 bHilo = float2(0.52, -0.58);
                float2 bh = bHilo - aHilo;
                float tH = saturate(dot(p - aHilo, bh) / max(dot(bh, bh), 1e-4));
                float curvaHilo = sin(tH * PI) * 0.05;
                float dHilo = length(p - (aHilo + bh * tH + float2(curvaHilo, 0.0)));
                float hiloMask = (1.0 - smoothstep(0.010, 0.026, dHilo)) * (1.0 - tH * 0.40);

                // Composicion en dos tintas (papel claro y tinta profunda) sobre las franjas de agua.
                float papelMask = saturate(max(max(aroPapel, veloInterior), max(formaManto * (1.0 - bajoTinta * 0.80), brazoMask * 0.78)));
                float tintaMask = saturate(max(aroTinta * 1.15, max(bordeManto * 0.95, max(bajoTinta, max(brazoMask * 0.45, hiloMask * 0.95)))));

                float presencia = saturate(max(papelMask * 0.96, tintaMask)) * mascaraFranja * bordePlano;
                presencia *= lerp(1.0, 0.14, smoothstep(0.25, 0.95, deshacer)) * _Opacidad;
                if (presencia < 0.01) discard;

                float valorPapel = lerp(0.97, 0.88, grano * 0.30);
                float valorTinta = 0.03;
                float pesoTinta = saturate(tintaMask / max(tintaMask + papelMask * 0.72, 0.001));
                float valorFinal = lerp(valorPapel, valorTinta, pesoTinta);

                half3 col = ValorAColor(valorFinal);
                return half4(MixFog(col, s.niebla), saturate(presencia));
            }
            ENDHLSL
        }
    }
}
