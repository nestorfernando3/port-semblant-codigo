using System;
using UnityEngine;

namespace PortSemblant.Juego
{
    [Serializable]
    public sealed class MedallonDeSalida
    {
        public string idSigno;
        public GameObject impreso;
        public GameObject pintado;
    }

    /// <summary>
    /// Paso hacia otro mundo de la cadena de cinco mundos (o regreso a uno visitado).
    /// Se abre al rehacer los signos clave del mundo y muestra en el dintel cuáles siguen impresos.
    /// </summary>
    public sealed class SalidaDeMundo : MonoBehaviour
    {
        [SerializeField] string idMundo = "mundo-1";
        [SerializeField] string idMundoDestino;
        [SerializeField] Transform hojaIzquierda;
        [SerializeField] Transform hojaDerecha;
        [SerializeField] Collider bloqueo;
        [SerializeField] GameObject cintaImpresa;
        [SerializeField] MedallonDeSalida[] medallones = Array.Empty<MedallonDeSalida>();
        [SerializeField] float zPasoCompletado = 46.8f;
        [SerializeField] bool usarDireccionLocal;
        [SerializeField] float distanciaCruceLocal = 1.4f;
        [SerializeField] float anchoPasoLocal = 4.2f;
        [SerializeField] bool siempreAbierta;

        bool abierta;
        bool cruzada;
        float aperturaActual;

        public event Action AlCruzarSalida;
        public event Action<SalidaDeMundo> AlCruzarConSalida;

        public string IdMundo => idMundo;
        public string IdMundoDestino => idMundoDestino;
        public bool SiempreAbierta => siempreAbierta;
        public bool EstaAbierta => abierta;
        public bool HaSidoCruzada => cruzada;
        public float ZPasoCompletado => zPasoCompletado;
        public System.Collections.Generic.IReadOnlyList<MedallonDeSalida> Medallones => medallones;

        public MedallonDeSalida BuscarMedallon(string idSigno)
        {
            if (medallones == null || string.IsNullOrWhiteSpace(idSigno)) return null;
            for (int i = 0; i < medallones.Length; i++)
                if (medallones[i] != null && string.Equals(medallones[i].idSigno, idSigno, StringComparison.Ordinal))
                    return medallones[i];
            return null;
        }

        void Awake()
        {
            if (hojaIzquierda) OrigenEstable.Fijar(hojaIzquierda.gameObject);
            if (hojaDerecha) OrigenEstable.Fijar(hojaDerecha.gameObject);
            float objetivo = abierta ? 1f : 0f;
            if (Mathf.Abs(aperturaActual - objetivo) <= 0.001f) enabled = false;
        }

        public void Preparar(
            string mundo, Transform izq, Transform der, Collider colBloqueo,
            GameObject cinta, MedallonDeSalida[] meds, float zCompletado = 46.8f)
        {
            idMundo = mundo;
            hojaIzquierda = izq;
            hojaDerecha = der;
            bloqueo = colBloqueo;
            cintaImpresa = cinta;
            medallones = meds ?? Array.Empty<MedallonDeSalida>();
            zPasoCompletado = zCompletado;
            AplicarEstado(siempreAbierta, inmediato: true);
        }

        public void ConfigurarDestino(
            string destino,
            bool enDireccionLocal = false,
            float distLocal = 1.4f,
            float anchoLocal = 4.2f,
            bool abiertaSiempre = false)
        {
            idMundoDestino = destino;
            usarDireccionLocal = enDireccionLocal;
            distanciaCruceLocal = Mathf.Max(0.2f, distLocal);
            anchoPasoLocal = Mathf.Max(0.8f, anchoLocal);
            siempreAbierta = abiertaSiempre;
            if (siempreAbierta) AplicarEstado(true, inmediato: true);
        }

        public void ReiniciarCruce() => cruzada = false;

        /// <summary>Devuelve una posición segura justo antes del umbral de salida para guardar sin disparar reentrada.</summary>
        public Vector3 PosicionAntesDeCruce(Vector3 posicionActual)
        {
            if (usarDireccionLocal)
            {
                Vector3 local = transform.InverseTransformPoint(posicionActual);
                float limite = Mathf.Min(distanciaCruceLocal - 2.2f, -1.2f);
                if (local.z > limite) local.z = limite;
                return transform.TransformPoint(local);
            }
            float zSegura = Mathf.Min(posicionActual.z, zPasoCompletado - 2.6f);
            return new Vector3(posicionActual.x, posicionActual.y, zSegura);
        }

        public void ActualizarProgreso(Func<string, bool> estaRehecho, bool abrir, bool inmediato = false)
        {
            for (int i = 0; i < medallones.Length; i++)
            {
                MedallonDeSalida m = medallones[i];
                if (m == null) continue;
                bool hecho = estaRehecho != null && estaRehecho(m.idSigno);
                if (m.impreso) m.impreso.SetActive(!hecho);
                if (m.pintado) m.pintado.SetActive(hecho);
            }
            AplicarEstado(siempreAbierta || abrir, inmediato);
        }

        public void AplicarEstado(bool abrir, bool inmediato = false)
        {
            abierta = siempreAbierta || abrir;
            if (!abierta) cruzada = false;
            if (bloqueo) bloqueo.enabled = !abierta;
            if (cintaImpresa && cintaImpresa.activeSelf == abierta) cintaImpresa.SetActive(!abierta);

            float objetivo = abierta ? 1f : 0f;
            if (inmediato || Marco.OpcionesDelJuego.ReducirMovimiento || Mathf.Abs(aperturaActual - objetivo) <= 0.001f)
            {
                aperturaActual = objetivo;
                AplicarHojas();
                if (enabled) enabled = false;
            }
            else if (!enabled)
            {
                enabled = true;
            }
        }

        public void ComprobarCruce(Transform figura)
        {
            if (!abierta || cruzada || !figura) return;
            bool paso = usarDireccionLocal
                ? HaCruzadoEnLocal(figura.position)
                : figura.position.z >= zPasoCompletado;
            if (!paso) return;

            cruzada = true;
            AlCruzarSalida?.Invoke();
            AlCruzarConSalida?.Invoke(this);
        }

        bool HaCruzadoEnLocal(Vector3 posicionMundo)
        {
            Vector3 local = transform.InverseTransformPoint(posicionMundo);
            return local.z >= distanciaCruceLocal && Mathf.Abs(local.x) <= anchoPasoLocal;
        }

        void Update()
        {
            float objetivo = abierta ? 1f : 0f;
            if (Mathf.Abs(aperturaActual - objetivo) > 0.001f)
            {
                aperturaActual = Marco.OpcionesDelJuego.ReducirMovimiento
                    ? objetivo
                    : Mathf.MoveTowards(aperturaActual, objetivo, Time.deltaTime * 1.15f);
                AplicarHojas();
            }
            if (Mathf.Abs(aperturaActual - objetivo) <= 0.001f)
            {
                aperturaActual = objetivo;
                AplicarHojas();
                enabled = false;
            }
        }

        void AplicarHojas()
        {
            float ang = Mathf.SmoothStep(0f, 84f, aperturaActual);
            if (hojaIzquierda) hojaIzquierda.localRotation = Quaternion.Euler(0f, -ang, 0f);
            if (hojaDerecha) hojaDerecha.localRotation = Quaternion.Euler(0f, ang, 0f);
        }
    }
}
