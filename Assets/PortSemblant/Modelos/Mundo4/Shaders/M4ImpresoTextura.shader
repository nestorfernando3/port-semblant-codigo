// Superficie impresa del Mundo 4 (Le Catalogue) integrada en el mundo 3D con prueba de profundidad:
// plana, sin luz, sin grano, sin niebla y sin contorno de tinta (DepthNormals.a = 0).
// Cuando _EstiloImpreso > 0.5 reproduce una sola textura compartida con recorte por instancia (_Recorte),
// trama de puntos y las cuatro tintas de PaletaImpresa (carmín, mostaza, crema y negro), desfase de
// registro (_DesfaseTintas), marco con precio desde _LaminaMarco, doblez de esquina (_Doblez) y fundido (_Opacidad).
Shader "PortSemblant/Mundo4/ImpresoTextura"
{
    Properties
    {
        _MainTex ("Placa o cartel impreso", 2D) = "white" {}
        _LaminaMarco ("Lámina fija de respaldo / marco de precio", 2D) = "white" {}
        _Cede ("Cede ante el agua", Float) = 0
        _EstiloImpreso ("Tratamiento de lámina impresa", Float) = 0
        _Recorte ("Recorte UV (escalaX, escalaY, offX, offY)", Vector) = (1, 1, 0, 0)
        _Borde ("Margen papel (izq, der, inf, sup)", Vector) = (0.042, 0.042, 0.052, 0.042)
        _DesfaseTintas ("Desfase tintas (carminX, carminY, mostazaX, mostazaY)", Vector) = (0, 0, 0, 0)
        _Trama ("Trama (freqX, freqY, fuerza, nitidez)", Vector) = (84, 48, 1, 0.42)
        _ConMarcoPrecio ("Usa marco y precio de _LaminaMarco", Float) = 0
        _UsarRespaldo ("Muestra _LaminaMarco en vez de _MainTex", Float) = 0
        _Doblez ("Esquina despegada (cantidad, radio, curvaZ, signoX)", Vector) = (0, 0.52, 0.34, 1)
        _Opacidad ("Visibilidad por trama (0..1)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "../../../Shaders/Zonas.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        TEXTURE2D(_LaminaMarco);
        SAMPLER(sampler_LaminaMarco);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            float4 _LaminaMarco_ST;
            float _Cede;
            float _EstiloImpreso;
            float4 _Recorte;
            float4 _Borde;
            float4 _DesfaseTintas;
            float4 _Trama;
            float _ConMarcoPrecio;
            float _UsarRespaldo;
            float4 _Doblez;
            float _Opacidad;
        CBUFFER_END

        struct Entrada
        {
            float4 posOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct Paso
        {
            float4 posCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float3 posWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
            float doblezSombra : TEXCOORD3;
        };

        float3 AplicarDoblez(float3 posOS, float2 uv, out float sombra)
        {
            sombra = 0.0;
            float cant = saturate(_Doblez.x);
            if (cant <= 0.001) return posOS;

            float radio = max(0.15, _Doblez.y);
            float signoX = _Doblez.w >= 0.0 ? 1.0 : -1.0;
            float ux = signoX > 0.0 ? uv.x : (1.0 - uv.x);
            // Esquina superior (o lateral) despegándose hacia delante (-Z local en los quads del Mundo 4).
            float diag = (ux * 0.68 + uv.y * 0.52) - (1.0 - radio);
            float t = saturate(diag / radio);
            float curva = t * t * cant;

            float3 p = posOS;
            p.z -= curva * _Doblez.z;
            p.x -= signoX * curva * _Doblez.z * 0.22;
            p.y -= curva * _Doblez.z * 0.16;
            sombra = curva;
            return p;
        }

        Paso Vert(Entrada e)
        {
            Paso s;
            float sombraDoblez;
            float3 posCurva = AplicarDoblez(e.posOS.xyz, e.uv, sombraDoblez);
            s.posWS = TransformObjectToWorld(posCurva);
            s.posCS = TransformWorldToHClip(s.posWS);
            s.normalWS = TransformObjectToWorldNormal(e.normalOS);
            s.uv = e.uv * _MainTex_ST.xy + _MainTex_ST.zw;
            s.doblezSombra = sombraDoblez;
            return s;
        }

        void RecortarOpacidad(float2 posPx)
        {
            if (_Opacidad >= 0.995) return;
            if (_Opacidad <= 0.005) clip(-1.0);
            int2 p = int2(floor(posPx)) & 3;
            int idx = p.y * 4 + p.x;
            static const float Bayer[16] =
            {
                 0.0 / 16.0,  8.0 / 16.0,  2.0 / 16.0, 10.0 / 16.0,
                12.0 / 16.0,  4.0 / 16.0, 14.0 / 16.0,  6.0 / 16.0,
                 3.0 / 16.0, 11.0 / 16.0,  1.0 / 16.0,  9.0 / 16.0,
                15.0 / 16.0,  7.0 / 16.0, 13.0 / 16.0,  5.0 / 16.0
            };
            clip(_Opacidad - Bayer[idx] - 0.001);
        }

        void Disolver(Paso s)
        {
            if (_Cede > 0.5) clip(0.5 - CoberturaEn(s.posWS, s.normalWS));
            RecortarOpacidad(s.posCS.xy);
        }

        float3 MuestrearSRGBNitido(float2 uv, float nitidez)
        {
            uv = saturate(uv);
            float3 c = LinearToSRGB(saturate(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb));
            if (nitidez <= 0.01) return c;
            float2 tx = max(_MainTex_TexelSize.xy, float2(1.0 / 512.0, 1.0 / 288.0));
            float3 n0 = LinearToSRGB(saturate(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv + float2( tx.x, 0.0))).rgb));
            float3 n1 = LinearToSRGB(saturate(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv + float2(-tx.x, 0.0))).rgb));
            float3 n2 = LinearToSRGB(saturate(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv + float2(0.0,  tx.y))).rgb));
            float3 n3 = LinearToSRGB(saturate(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv + float2(0.0, -tx.y))).rgb));
            float3 media = 0.25 * (n0 + n1 + n2 + n3);
            return saturate(c + (c - media) * nitidez);
        }

        // Separación de cuatro tintas en espacio perceptual sRGB:
        // x = negro (dibujo y sombra), y = carmín (rojos/calidez), z = mostaza (medios tonos cálidos/amarillos).
        float3 SepararCuatroTintas(float3 srgb)
        {
            float luma = dot(srgb, float3(0.299, 0.587, 0.114));
            // Levanta las sombras profundas sin lavar el negro, para que cualquier primer cuadro se lea desde la puerta.
            float lumaClara = saturate(pow(max(luma, 0.0001), 0.84) * 1.05);

            float cRojo = saturate((srgb.r - max(srgb.g, srgb.b)) * 2.5);
            float cAmarillo = saturate((min(srgb.r, srgb.g) - srgb.b) * 2.3);
            float cFrio = saturate((max(srgb.g, srgb.b) - srgb.r) * 2.0);
            float cMagenta = saturate((min(srgb.r, srgb.b) - srgb.g) * 2.1);

            float tintaC = saturate(cRojo * 1.45 + cMagenta * 0.95 + smoothstep(0.66, 0.26, lumaClara) * (1.0 - cFrio) * 0.14);
            float tintaM = saturate(cAmarillo * 1.35 + cRojo * 0.30 + smoothstep(0.92, 0.34, lumaClara) * (1.0 - smoothstep(0.20, 0.04, lumaClara)) * 0.62);
            float tintaK = saturate(pow(max(1.0 - smoothstep(0.06, 0.88, lumaClara), 0.0), 1.15));
            // Deja respirar el carmín y la mostaza donde el rojo/amarillo son vivos; acentúa el negro en fríos oscuros.
            tintaK *= (1.0 - saturate(cRojo * 0.58 + cAmarillo * 0.22));
            tintaK = saturate(tintaK + cFrio * smoothstep(0.75, 0.22, lumaClara) * 0.24);
            return float3(tintaK, tintaC, tintaM);
        }

        float PuntoTrama(float2 uvMetrica, float angRad, float densidad, float fuerzaTrama)
        {
            float d = saturate(densidad);
            if (d <= 0.025) return 0.0;
            if (d >= 0.86) return 1.0;

            float s, c;
            sincos(angRad, s, c);
            float2 rot = float2(c * uvMetrica.x - s * uvMetrica.y, s * uvMetrica.x + c * uvMetrica.y);
            float2 f = frac(rot) - 0.5;
            float dist = length(f);
            float radio = sqrt(d) * 0.68;
            float aa = max(fwidth(dist) * 1.15, 0.045);
            float punto = smoothstep(radio + aa, radio - aa, dist);
            return lerp(d, punto, saturate(fuerzaTrama));
        }

        half3 ComponerCuatroTintas(float2 uvHoja, float2 uvImagen, float2 recorteEscala, float2 recorteOff)
        {
            static const float3 PapelCrema   = float3(0.929, 0.878, 0.769); // #EDE0C4
            static const float3 TintaMostaza = float3(0.871, 0.690, 0.322); // #DEB052
            static const float3 TintaCarmin  = float3(0.659, 0.169, 0.271); // #A82B45
            static const float3 TintaNegro   = float3(0.110, 0.102, 0.129); // #1C1A21

            float2 uvFoto = uvImagen * recorteEscala + recorteOff;
            float nitidez = _Trama.w;
            float3 srgbBase = MuestrearSRGBNitido(uvFoto, nitidez);
            float3 tintasBase = SepararCuatroTintas(srgbBase);

            float tintaK = tintasBase.x;
            float tintaC = tintasBase.y;
            float tintaM = tintasBase.z;

            // Desfase de registro de planchas (una copia mal registrada con las tintas corridas).
            if (dot(_DesfaseTintas, _DesfaseTintas) > 1e-7)
            {
                float3 srgbC = MuestrearSRGBNitido(uvFoto + _DesfaseTintas.xy, nitidez * 0.6);
                float3 srgbM = MuestrearSRGBNitido(uvFoto + _DesfaseTintas.zw, nitidez * 0.6);
                float3 tC = SepararCuatroTintas(srgbC);
                float3 tM = SepararCuatroTintas(srgbM);
                // En la copia mal registrada las tres planchas se separan con claridad: carmín y mostaza
                // también llevan parte de la estructura desplazada para que el fallo de registro sea obvio.
                tintaC = saturate(max(tC.y, tC.x * 0.58));
                tintaM = saturate(max(tM.z, tM.x * 0.52));
            }

            float2 freq = max(_Trama.xy, float2(24.0, 14.0));
            float2 uvTrama = uvHoja * freq;
            float fuerza = saturate(_Trama.z);

            float dM = PuntoTrama(uvTrama, 1.309, tintaM, fuerza); // 75°
            float dC = PuntoTrama(uvTrama, 0.262, tintaC, fuerza); // 15°
            // La plancha negra conserva sólidos los contornos fuertes para que la foto nunca pierda legibilidad.
            float dK = tintaK > 0.72
                ? smoothstep(0.66, 0.80, tintaK)
                : PuntoTrama(uvTrama, 0.785, tintaK, fuerza * 0.92); // 45°

            float3 col = PapelCrema;
            col = lerp(col, TintaMostaza, dM);
            float3 carminSobre = lerp(TintaCarmin, TintaCarmin * float3(0.92, 0.82, 0.72), dM);
            col = lerp(col, carminSobre, dC);
            col = lerp(col, TintaNegro, dK);
            return (half3)SRGBToLinear(saturate(col));
        }
        ENDHLSL

        Pass
        {
            Name "ImpresoTexturaMundo4"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Paso s) : SV_Target
            {
                Disolver(s);

                if (_EstiloImpreso <= 0.5)
                {
                    half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv);
                    return half4(c.rgb, 1.0);
                }

                static const float3 PapelCrema = float3(0.929, 0.878, 0.769);
                static const float3 TintaNegro = float3(0.110, 0.102, 0.129);
                static const float3 TintaCarmin = float3(0.659, 0.169, 0.271);

                float2 uv = s.uv;
                float2 esc = (_Recorte.x > 0.001 && _Recorte.y > 0.001) ? _Recorte.xy : float2(1.0, 1.0);
                float2 off = _Recorte.zw;

                // Modo respaldo: falta la imagen del jugador o está dañada -> muestra la lámina fija en el idioma activo.
                if (_UsarRespaldo > 0.5)
                {
                    if (_ConMarcoPrecio > 0.5)
                    {
                        // Conserva íntegros la orla y el pie «LE CATALOGUE · N° 01 · 480 F» en el idioma del juego.
                        half3 lam = SAMPLE_TEXTURE2D(_LaminaMarco, sampler_LaminaMarco, uv).rgb;
                        return half4(lam, 1.0);
                    }
                    // Encuadra el recorte con margen de papel crema y filete negro.
                    bool dentro = uv.x >= _Borde.x && uv.x <= 1.0 - _Borde.y && uv.y >= _Borde.z && uv.y <= 1.0 - _Borde.w;
                    if (!dentro)
                    {
                        float distBorde = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
                        float3 colB = distBorde < 0.008 ? TintaNegro : PapelCrema;
                        colB = lerp(colB, PapelCrema * 0.78, saturate(s.doblezSombra * 0.85));
                        return half4(SRGBToLinear(colB), 1.0);
                    }
                    float2 uvIn = float2(
                        (uv.x - _Borde.x) / max(0.001, 1.0 - _Borde.x - _Borde.y),
                        (uv.y - _Borde.z) / max(0.001, 1.0 - _Borde.z - _Borde.w));
                    // Ventana artística interior de ville_primer_cuadro: u [0.068..0.932], v [0.240..0.916].
                    float2 uvArte = float2(lerp(0.068, 0.932, uvIn.x * esc.x + off.x), lerp(0.240, 0.916, uvIn.y * esc.y + off.y));
                    if (dot(_DesfaseTintas, _DesfaseTintas) > 1e-7)
                    {
                        float3 baseS = LinearToSRGB(saturate(SAMPLE_TEXTURE2D(_LaminaMarco, sampler_LaminaMarco, saturate(uvArte)).rgb));
                        float3 desS = LinearToSRGB(saturate(SAMPLE_TEXTURE2D(_LaminaMarco, sampler_LaminaMarco, saturate(uvArte + _DesfaseTintas.xy * 0.65)).rgb));
                        float lDes = 1.0 - dot(desS, float3(0.299, 0.587, 0.114));
                        float3 mez = lerp(baseS, TintaCarmin, saturate(lDes * 0.42));
                        return half4(SRGBToLinear(saturate(mez)), 1.0);
                    }
                    half3 cRes = SAMPLE_TEXTURE2D(_LaminaMarco, sampler_LaminaMarco, saturate(uvArte)).rgb;
                    return half4(cRes, 1.0);
                }

                // Modo con marco y precio: la ventana exacta de ville_primer_cuadro contiene el primer cuadro del jugador.
                if (_ConMarcoPrecio > 0.5)
                {
                    const float u0 = 0.0636, u1 = 0.9364, v0 = 0.2345, v1 = 0.9220;
                    if (uv.x >= u0 && uv.x <= u1 && uv.y >= v0 && uv.y <= v1)
                    {
                        float2 uvVent = float2((uv.x - u0) / (u1 - u0), (uv.y - v0) / (v1 - v0));
                        half3 foto = ComponerCuatroTintas(uv, uvVent, esc, off);
                        return half4(foto, 1.0);
                    }
                    half3 marco = SAMPLE_TEXTURE2D(_LaminaMarco, sampler_LaminaMarco, uv).rgb;
                    return half4(marco, 1.0);
                }

                // Copia impresa en hoja suelta: margen crema, filete fino negro e imagen en trama de 4 tintas.
                float bx0 = _Borde.x, bx1 = 1.0 - _Borde.y;
                float by0 = _Borde.z, by1 = 1.0 - _Borde.w;
                bool enImagen = uv.x >= bx0 && uv.x <= bx1 && uv.y >= by0 && uv.y <= by1;
                if (!enImagen)
                {
                    float dExt = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
                    float dMarco = min(
                        min(abs(uv.x - bx0), abs(uv.x - bx1)),
                        min(abs(uv.y - by0), abs(uv.y - by1)));
                    bool cercaMarco = (uv.x >= bx0 - 0.008 && uv.x <= bx1 + 0.008 && uv.y >= by0 - 0.008 && uv.y <= by1 + 0.008)
                                      && dMarco < 0.007;
                    float3 bordeCol = (dExt < 0.007 || cercaMarco) ? TintaNegro : PapelCrema;
                    // Pliegue oscuro marcado en la esquina levantada de la hoja medio despegada.
                    bordeCol = lerp(bordeCol, PapelCrema * 0.72, saturate(s.doblezSombra * 0.92));
                    return half4(SRGBToLinear(bordeCol), 1.0);
                }

                float2 uvInFoto = float2((uv.x - bx0) / max(0.001, bx1 - bx0), (uv.y - by0) / max(0.001, by1 - by0));
                half3 resultado = ComponerCuatroTintas(uv, uvInFoto, esc, off);
                resultado *= (half)(1.0 - saturate(s.doblezSombra * 0.24));
                return half4(resultado, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Off
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half Frag(Paso s) : SV_Target { Disolver(s); return s.posCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(Paso s) : SV_Target
            {
                Disolver(s);
                return float4(normalize(s.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
