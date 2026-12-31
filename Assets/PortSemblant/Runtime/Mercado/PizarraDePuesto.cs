using System;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Pizarra de tiza colgada en un costado del mostrador de cada puesto, vuelta de cara a la madera por Le Catalogue.
    /// Es una CosaTirable más: con E / clic se da la vuelta 180°, enseña con letra de tiza y dibujo qué se hace en ese puesto,
    /// se queda vuelta y se guarda con la partida.
    /// </summary>
    public sealed class PizarraDePuesto : MonoBehaviour
    {
        [SerializeField] string idSigno;
        [SerializeField] Transform pivoteTablero;
        [SerializeField] float anguloCerrada = 180f;
        [SerializeField] float anguloAbierta = 0f;

        CosaTirable tirable;
        JuegoDelMercado juegoCache;
        bool volteada;
        float progresoGiro;
        float relojRebote;

        public string IdSigno => idSigno;
        public bool Volteada => volteada;
        public CosaTirable Tirable => tirable;

        public event Action<PizarraDePuesto> AlVoltear;

        public void ConfigurarEnEditor(string signo, Transform pivote, float cerrada = 180f, float abierta = 0f)
        {
            idSigno = signo;
            pivoteTablero = pivote;
            anguloCerrada = cerrada;
            anguloAbierta = abierta;
        }

        void Awake()
        {
            tirable = GetComponent<CosaTirable>();
            if (tirable)
                tirable.AlTirarPersonalizado = AlTirarDePizarra;
            AplicarRotacion(volteada ? anguloAbierta : anguloCerrada);
            enabled = false;
        }

        public void Restaurar(bool estaVolteada)
        {
            volteada = estaVolteada;
            progresoGiro = estaVolteada ? 1f : 0f;
            relojRebote = 0f;
            AplicarRotacion(estaVolteada ? anguloAbierta : anguloCerrada);
            enabled = false;
        }

        bool AlTirarDePizarra(CosaTirable cosa, Vector3 origenFigura)
        {
            bool primeraVez = !volteada;
            volteada = true;
            if (primeraVez)
                progresoGiro = 0f;
            else
                relojRebote = 0.55f;
            enabled = true;

            // Aplica un pulso de muelle suave y el sonido de madera al voltear.
            Vector3 dir = (cosa.PuntoAnclaMundo - origenFigura).normalized;
            if (!juegoCache) juegoCache = FindAnyObjectByType<JuegoDelMercado>();
            AudioSource sfx = juegoCache ? juegoCache.FuenteSfx : null;
            BancoSonidoMercado banco = juegoCache ? juegoCache.BancoSonido : null;
            cosa.AplicarImpulsoDeFamilia(dir, sfx, banco, reproducirSonido: true);

            if (primeraVez)
                AlVoltear?.Invoke(this);
            return true;
        }

        void Update()
        {
            if (!pivoteTablero)
            {
                enabled = false;
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;

            if (volteada && progresoGiro < 1f)
            {
                progresoGiro = Mathf.Min(1f, progresoGiro + dt * (reducir ? 4.5f : 3.2f));
                float k = reducir
                    ? progresoGiro * progresoGiro * (3f - 2f * progresoGiro)
                    : CurvaSobreimpulso(progresoGiro);
                AplicarRotacion(Mathf.LerpUnclamped(anguloCerrada, anguloAbierta, k));
            }
            else if (relojRebote > 0f)
            {
                relojRebote = Mathf.Max(0f, relojRebote - dt);
                float osc = reducir ? 0f : Mathf.Sin(relojRebote * 26f) * 9f * (relojRebote / 0.55f);
                AplicarRotacion(anguloAbierta + osc);
            }
            else
            {
                enabled = false;
            }
        }

        void AplicarRotacion(float angY)
        {
            if (pivoteTablero)
                pivoteTablero.localRotation = Quaternion.Euler(0f, angY, 0f);
        }

        static float CurvaSobreimpulso(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.75f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
