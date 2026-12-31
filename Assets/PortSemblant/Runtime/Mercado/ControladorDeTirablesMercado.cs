using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Gestiona todas las cosas tirables del Mercado: selecciona la más cercana hacia la que mira la figura,
    /// engrosa y hace vibrar su contorno de tinta, inclina la punta del hilo hacia ella y hace que la gente cercana vuelva
    /// la cabeza algunas veces (no todas).
    /// </summary>
    public sealed class ControladorDeTirablesMercado
    {
        static readonly int IdHayResalteTinta = Shader.PropertyToID("_PSHayResalteTinta");
        static readonly int IdPulsoResalte = Shader.PropertyToID("_PSPulsoResalte");
        static readonly int IdVibraResalte = Shader.PropertyToID("_PSVibraResalte");

        const float RedibujosPorSegundo = 8f;
        const float PasoRedibujo = 1f / RedibujosPorSegundo;
        const float RadioEncima = 0.22f;
        const float RadioTransicionEncima = 0.30f;

        // Escalones irregulares de redibujo (no es un seno continuo): saltos claros entre pasos seguidos.
        static readonly float[] EscalonesPulso =
        {
            0.32f, 0.94f, 0.52f, 0.18f, 0.86f, 0.41f,
            1.00f, 0.24f, 0.78f, 0.36f, 0.91f, 0.58f,
        };

        readonly List<CosaTirable> tirables = new(48);
        readonly Dictionary<string, CosaTirable> porId = new(StringComparer.Ordinal);
        CosaTirable enfocada;
        float relojVibracion;
        int indiceEscalon;
        int semillaReaccion = 4219;
        bool globalesResalteAplicados;
        float ultimoHayGlobal = -1f;
        float ultimoPulsoGlobal = -1f;
        float ultimoVibraGlobal = -1f;

        public IReadOnlyList<CosaTirable> Tirables => tirables;
        public CosaTirable Enfocada => enfocada;
        public Func<CosaTirable, float> AjusteContextual { get; set; }
        public float PulsoVibracion { get; private set; }
        public int TotalTirones { get; private set; }
        public int VecesGenteMiro { get; private set; }
        public int VecesGenteIgnoro { get; private set; }

        public event Action<CosaTirable, bool> AlTirarDeAlgo;

        public void RecogerDeEscena(Transform raizBusqueda = null)
        {
            LimpiarResalte();
            tirables.Clear();
            porId.Clear();

            CosaTirable[] encontrados = raizBusqueda
                ? raizBusqueda.GetComponentsInChildren<CosaTirable>(true)
                : UnityEngine.Object.FindObjectsByType<CosaTirable>(FindObjectsSortMode.None);

            for (int i = 0; i < encontrados.Length; i++)
            {
                CosaTirable t = encontrados[i];
                if (!t) continue;
                t.AsegurarPreparada();
                tirables.Add(t);
                if (!string.IsNullOrEmpty(t.IdTirable))
                    porId[t.IdTirable] = t;
            }
        }

        public CosaTirable BuscarPorId(string id) =>
            !string.IsNullOrEmpty(id) && porId.TryGetValue(id, out CosaTirable c) ? c : null;

        public void LimpiarResalte()
        {
            if (enfocada)
            {
                enfocada.FijarResalte(false);
                enfocada = null;
            }
            PulsoVibracion = 0f;
            relojVibracion = 0f;
            AplicarGlobalesResalte(0f, 0f, 0f);
        }

        void AplicarGlobalesResalte(float hay, float pulso, float vibra)
        {
            if (globalesResalteAplicados &&
                Mathf.Approximately(hay, ultimoHayGlobal) &&
                Mathf.Approximately(pulso, ultimoPulsoGlobal) &&
                Mathf.Approximately(vibra, ultimoVibraGlobal))
                return;

            globalesResalteAplicados = true;
            ultimoHayGlobal = hay;
            ultimoPulsoGlobal = pulso;
            ultimoVibraGlobal = vibra;
            Shader.SetGlobalFloat(IdHayResalteTinta, hay);
            Shader.SetGlobalFloat(IdPulsoResalte, pulso);
            Shader.SetGlobalFloat(IdVibraResalte, vibra);
        }

        public CosaTirable BuscarMejorAlAlcance(Transform figura) =>
            BuscarMejorAlAlcance(figura, null, 0f, out _, out _, out _);

        public CosaTirable BuscarMejorAlAlcance(
            Transform figura,
            CosaTirable preferidaHisteresis,
            float margenHisteresis,
            out float distanciaElegida,
            out float puntajeElegido) =>
            BuscarMejorAlAlcance(figura, preferidaHisteresis, margenHisteresis, out distanciaElegida, out puntajeElegido, out _);

        public CosaTirable BuscarMejorAlAlcance(
            Transform figura,
            CosaTirable preferidaHisteresis,
            float margenHisteresis,
            out float distanciaElegida,
            out float puntajeElegido,
            out float puntajeSinAjuste)
        {
            distanciaElegida = float.PositiveInfinity;
            puntajeElegido = float.PositiveInfinity;
            puntajeSinAjuste = float.PositiveInfinity;
            if (!figura) return null;
            Vector3 pos = figura.position;
            Vector3 frente = figura.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.001f) frente = Vector3.forward;
            frente.Normalize();

            CosaTirable sartenEncima = null;
            float distEncima = float.PositiveInfinity;
            CosaTirable mejor = null;
            float mejorPuntaje = float.PositiveInfinity;
            float mejorPuntajeBase = float.PositiveInfinity;
            float ajusteMejor = 0f, alineacionMejor = 0f;
            // Lo que ganaría solo por cercanía y mirada, sin preferencia contextual.
            CosaTirable mirada = null;
            float puntajeMirada = float.PositiveInfinity, distMirada = 0f, ajusteMirada = 0f;
            bool miraOtraCosa = false;
            Func<CosaTirable, float> ajusteFn = AjusteContextual;

            for (int i = 0; i < tirables.Count; i++)
            {
                CosaTirable t = tirables[i];
                if (!t || !t.gameObject.activeInHierarchy || !t.HabilitadaParaTirar || t.EnVuelo) continue;

                Vector3 ancla = t.PuntoAnclaMundo;
                Vector3 delta = ancla - pos;
                delta.y = 0f;
                float dist = delta.magnitude;
                if (dist > t.Alcance) continue;

                float alineacion = dist > 0.05f ? Vector3.Dot(frente, delta / dist) : 1f;
                float radioEncima = t == preferidaHisteresis ? RadioTransicionEncima : RadioEncima;
                if (EsSarten(t) && dist <= radioEncima && dist < distEncima)
                {
                    sartenEncima = t;
                    distEncima = dist;
                }
                // Da clara preferencia a lo que mira la figura; solo acepta algo a la espalda si está pegado.
                if (alineacion < 0.05f && dist > 1.15f) continue;

                float ajuste = ajusteFn != null ? ajusteFn(t) : 0f;
                // Con decorado penalizado en el último puesto, una caja periférica de lado no roba el foco al mirar el puesto.
                if (ajuste > 0f && alineacion < 0.55f && dist > 1.35f) continue;

                float puntajeBase = dist - alineacion * 1.65f;
                if (t == preferidaHisteresis && margenHisteresis > 0f)
                    puntajeBase -= margenHisteresis;

                float puntaje = puntajeBase + ajuste;

                miraOtraCosa |= LogicaPrioridadMercado.EsAjenoYDeFrente(alineacion, ajuste);
                if (puntajeBase < puntajeMirada)
                {
                    puntajeMirada = puntajeBase;
                    mirada = t;
                    distMirada = dist;
                    ajusteMirada = ajuste;
                }

                if (puntaje < mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejorPuntajeBase = puntajeBase;
                    mejor = t;
                    distanciaElegida = dist;
                    ajusteMejor = ajuste;
                    alineacionMejor = alineacion;
                }
            }

            if (mirada != mejor && LogicaPrioridadMercado.MandaLaMirada(miraOtraCosa, alineacionMejor, ajusteMejor))
            {
                mejor = mirada;
                distanciaElegida = distMirada;
                mejorPuntaje = puntajeMirada + ajusteMirada;
                mejorPuntajeBase = puntajeMirada;
            }

            // Bajo una sartén, ella gana a su vecina más lejana. No le quita el foco a la cuerda ni a otra cosa que se esté mirando.
            if (sartenEncima && mejor && mejor != sartenEncima && EsSarten(mejor) && distEncima < distanciaElegida)
            {
                mejor = sartenEncima;
                distanciaElegida = distEncima;
            }

            puntajeElegido = mejorPuntaje;
            puntajeSinAjuste = mejorPuntajeBase;
            return mejor;
        }

        static bool EsSarten(CosaTirable t) =>
            t.IdTirable != null && t.IdTirable.StartsWith("sarten_", StringComparison.Ordinal);

        public CosaTirable BuscarMejorFueraDeAlcance(
            Transform figura,
            Camera cam,
            float margenExtra,
            CosaTirable preferidaHisteresis,
            float margenHisteresis,
            out float distanciaElegida)
        {
            distanciaElegida = float.PositiveInfinity;
            if (!figura || margenExtra <= 0.01f) return null;

            Vector3 pos = figura.position;
            Vector3 frente = figura.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.001f) frente = Vector3.forward;
            frente.Normalize();

            CosaTirable mejor = null;
            float mejorPuntaje = float.PositiveInfinity;
            Func<CosaTirable, float> ajusteFn = AjusteContextual;

            for (int i = 0; i < tirables.Count; i++)
            {
                CosaTirable t = tirables[i];
                if (!t || !t.gameObject.activeInHierarchy || !t.HabilitadaParaTirar || t.EnVuelo) continue;

                Vector3 ancla = t.PuntoAnclaMundo;
                Vector3 delta = ancla - pos;
                delta.y = 0f;
                float dist = delta.magnitude;
                if (dist <= t.Alcance || dist > t.Alcance + margenExtra) continue;

                float alineacion = dist > 0.05f ? Vector3.Dot(frente, delta / dist) : 1f;
                if (alineacion < 0.35f) continue;

                if (cam)
                {
                    Vector3 vp = cam.WorldToViewportPoint(ancla);
                    if (vp.z <= 0.25f || vp.x < 0.06f || vp.x > 0.94f || vp.y < 0.06f || vp.y > 0.94f)
                        continue;
                }

                float puntaje = dist - alineacion * 1.45f;
                if (t == preferidaHisteresis && margenHisteresis > 0f)
                    puntaje -= margenHisteresis;
                if (ajusteFn != null)
                    puntaje += ajusteFn(t);

                if (puntaje < mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejor = t;
                    distanciaElegida = dist;
                }
            }

            return mejor;
        }

        public void Actualizar(float dt, Transform figura, HiloDeTinta hilo, bool puedeResaltar)
        {
            CosaTirable nueva = puedeResaltar ? BuscarMejorAlAlcance(figura) : null;
            ActualizarConEnfocadaExterna(dt, figura, nueva);
            if (hilo)
                hilo.AtraccionPunta = enfocada ? enfocada.PuntoAnclaMundo : (Vector3?)null;
        }

        /// <summary>
        /// Aplica exactamente la decisión única de <see cref="AccionSenalada"/> sobre los tirables
        /// sin recalcular ni divergir de lo que muestra el aviso.
        /// </summary>
        public void ActualizarConEnfocadaExterna(float dt, Transform figura, CosaTirable enfocadaExterna)
        {
            for (int i = 0; i < tirables.Count; i++)
                if (tirables[i]) tirables[i].Actualizar(dt);

            if (enfocadaExterna != enfocada)
            {
                if (enfocada) enfocada.FijarResalte(false);
                enfocada = enfocadaExterna;
                relojVibracion = 0f;
            }

            if (enfocada)
            {
                enfocada.FijarEnfoque(true, figura ? figura.position : enfocada.transform.position);
                ActualizarVibracionDeEnfocada(dt);
            }
            else
            {
                PulsoVibracion = 0f;
                relojVibracion = 0f;
                AplicarGlobalesResalte(0f, 0f, 0f);
            }
        }

        void ActualizarVibracionDeEnfocada(float dt)
        {
            if (OpcionesDelJuego.ReducirMovimiento)
            {
                PulsoVibracion = 1f;
                enfocada.FijarPulsoResalte(1f);
                AplicarGlobalesResalte(1f, 1f, 0f);
                return;
            }

            if (dt > 0f)
            {
                relojVibracion += dt;
                if (relojVibracion >= PasoRedibujo)
                {
                    int pasos = (int)(relojVibracion / PasoRedibujo);
                    relojVibracion -= pasos * PasoRedibujo;
                    indiceEscalon = (indiceEscalon + pasos) % EscalonesPulso.Length;
                }
            }

            PulsoVibracion = EscalonesPulso[indiceEscalon];
            enfocada.FijarPulsoResalte(PulsoVibracion);
            AplicarGlobalesResalte(1f, PulsoVibracion, 1f);
        }

        public bool IntentarTirar(
            Transform figura,
            AudioSource fuenteSfx,
            BancoSonidoMercado banco,
            IReadOnlyList<CompradorDelMercado> gente,
            out CosaTirable tirada,
            out bool disparoSorpresa)
        {
            tirada = BuscarMejorAlAlcance(figura);
            return EjecutarTirarSobre(tirada, figura, fuenteSfx, banco, gente, out disparoSorpresa);
        }

        /// <summary>Ejecuta el tirón exactamente sobre el objeto señalado, sin reelegir entre vecinos cercanos.</summary>
        public bool EjecutarTirarSobre(
            CosaTirable objetivo,
            Transform figura,
            AudioSource fuenteSfx,
            BancoSonidoMercado banco,
            IReadOnlyList<CompradorDelMercado> gente,
            out bool disparoSorpresa)
        {
            disparoSorpresa = false;
            if (!objetivo || !figura) return false;

            if (!objetivo.Tirar(figura.position, fuenteSfx, banco, out disparoSorpresa))
                return false;

            TotalTirones++;
            NotificarGenteCercana(objetivo.PuntoAnclaMundo, disparoSorpresa, gente);
            AlTirarDeAlgo?.Invoke(objetivo, disparoSorpresa);
            return true;
        }

        void NotificarGenteCercana(Vector3 punto, bool huboSorpresa, IReadOnlyList<CompradorDelMercado> gente)
        {
            if (gente == null) return;
            float radio = huboSorpresa ? 8.5f : 6.8f;

            for (int i = 0; i < gente.Count; i++)
            {
                CompradorDelMercado persona = gente[i];
                if (!persona || !persona.gameObject.activeInHierarchy) continue;
                float dist = Vector2.Distance(
                    new Vector2(persona.transform.position.x, persona.transform.position.z),
                    new Vector2(punto.x, punto.z));
                if (dist > radio) continue;

                // Vuelven la cabeza con frecuencia, pero NO todas las veces (~55 %, un poco más si hubo sorpresa).
                semillaReaccion = unchecked(semillaReaccion * 1103515245 + 12345) & 0x7fffffff;
                int roll = semillaReaccion % 100;
                int umbral = huboSorpresa ? 68 : 52;
                if (roll < umbral)
                {
                    if (persona.ReaccionarATiron(punto, huboSorpresa ? 2.0f : 1.45f))
                        VecesGenteMiro++;
                }
                else
                {
                    VecesGenteIgnoro++;
                }
            }
        }
    }
}
