#ifndef PORTSEMBLANT_PINTURA
#define PORTSEMBLANT_PINTURA

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// Parámetros globales: los escribe EstiloGrisalla.Aplicar(). «Valor» es claridad percibida, de 0 (tinta) a 1 (papel).
TEXTURE2D(_PSPigmento);   // R mancha, G trazo de pincel, B grano de papel, A borde
SAMPLER(sampler_PSPigmento);

float4 _PSBandas;    // x umbral sombra, y umbral luz, z suavidad, w irregularidad del borde
float4 _PSTonos;     // x sombra, y medio, z charco en el borde, w quiebre de la sombra proyectada (m)
float4 _PSPincel;    // x mancha, y trazo, z grano, w trazo seco
float4 _PSEscala;    // x pincel, y grano, z distancia de referencia, w variación por objeto
float4 _PSPapel;
float4 _PSTinta;
float  _PSNiebla;    // valor hacia el que se aclara la lejanía
float  _PSNocheCielo; // oscurece el cielo y sus nubes en mundos nocturnos sin alterar la lectura de los signos
float  _PSReducirMovimiento; // 1 reduce ondeos y temblores fuertes

float Azar1(float3 p)
{
    p = frac(p * float3(0.1031, 0.1130, 0.0973) + 0.217);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float3 OrigenObjeto() { return float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23); }

float3 PesosTriplanares(float3 n)
{
    float3 a = abs(n);
    float3 a2 = a * a;
    float3 w = a2 * a2 * a2;
    return w * rcp(w.x + w.y + w.z);
}

float4 Triplanar(float3 p, float3 w, float e, float3 dx, float3 dy)
{
    float4 r = 0;
    if (w.x > 0.01) r += w.x * SAMPLE_TEXTURE2D_GRAD(_PSPigmento, sampler_PSPigmento, p.zy * e, dx.zy * e, dy.zy * e);
    if (w.y > 0.01) r += w.y * SAMPLE_TEXTURE2D_GRAD(_PSPigmento, sampler_PSPigmento, p.xz * e, dx.xz * e, dy.xz * e);
    if (w.z > 0.01) r += w.z * SAMPLE_TEXTURE2D_GRAD(_PSPigmento, sampler_PSPigmento, p.xy * e, dx.xy * e, dy.xy * e);
    return r;
}

// Precalcula una sola vez el factor de escala y mezcla de octava para la distancia actual.
void CalcularNivelOctavas(float distancia, out float factorEscala, out float mezcla)
{
    float nivel = max(0.0, log2(max(distancia, 0.01) / _PSEscala.z));
    factorEscala = exp2(-floor(nivel));
    mezcla = smoothstep(0.2, 0.8, frac(nivel));
}

float4 OctavasConNivel(float3 p, float3 w, float escala, float factorEscala, float mezcla, float3 dx, float3 dy)
{
    float e = escala * factorEscala;
    float4 resultado;
    if (mezcla <= 0.001)
    {
        resultado = Triplanar(p, w, e, dx, dy);
    }
    else if (mezcla >= 0.999)
    {
        resultado = Triplanar(p, w, e * 0.5, dx, dy);
    }
    else
    {
        float4 a = Triplanar(p, w, e, dx, dy);
        float4 b = Triplanar(p, w, e * 0.5, dx, dy);
        resultado = lerp(a, b, mezcla);
    }
    return resultado;
}

// Dos octavas que se funden con la distancia: el trazo queda pegado al mundo y conserva su tamaño aparente.
float4 Octavas(float3 p, float3 w, float escala, float distancia, float3 dx, float3 dy)
{
    float factorEscala, mezcla;
    CalcularNivelOctavas(distancia, factorEscala, mezcla);
    return OctavasConNivel(p, w, escala, factorEscala, mezcla, dx, dy);
}

half3 ValorAColor(float valor)
{
    float3 c = lerp(_PSTinta.rgb, _PSPapel.rgb, saturate(valor));
    return SRGBToLinear(c);
}

#endif
