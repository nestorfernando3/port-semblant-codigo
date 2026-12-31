using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Silueta
{
    /// <summary>
    /// Huella impresa dejada por la Silueta en los Almacenes (Mundo 2).
    /// A diferencia de una huella humana que varía en zancada, giro y apoyo, todas las huellas impresas
    /// conservan escala uniforme 1, paso exacto constante y cero desviación lateral.
    /// </summary>
    public readonly struct HuellaImpresaSilueta
    {
        public readonly int Indice;
        public readonly string IdMancha;
        public readonly Vector3 Posicion;
        public readonly Vector3 Direccion;
        public readonly float AnguloGrados;
        public readonly float EscalaUniforme;
        public readonly float DesvioLateral;
        public readonly float PasoEntreHuellas;
        public readonly float Edad;
        public readonly float DuracionSecado;

        public bool EsImpresa => true;
        public bool Seca => Edad >= DuracionSecado;
        public float Intensidad => DuracionSecado > 0.001f ? Mathf.Clamp01(1f - Edad / DuracionSecado) : 0f;

        public HuellaImpresaSilueta(
            int indice,
            string idMancha,
            Vector3 posicion,
            Vector3 direccion,
            float pasoEntreHuellas,
            float edad,
            float duracionSecado)
        {
            Indice = indice;
            IdMancha = idMancha ?? string.Empty;
            Posicion = posicion;
            Vector3 dirPlana = new Vector3(direccion.x, 0f, direccion.z);
            Direccion = dirPlana.sqrMagnitude > 0.0001f ? dirPlana.normalized : Vector3.forward;
            AnguloGrados = Mathf.Atan2(Direccion.x, Direccion.z) * Mathf.Rad2Deg;
            EscalaUniforme = 1f;
            DesvioLateral = 0f;
            PasoEntreHuellas = pasoEntreHuellas;
            Edad = Mathf.Max(0f, edad);
            DuracionSecado = Mathf.Max(0.1f, duracionSecado);
        }

        HuellaImpresaSilueta(
            int indice,
            string idMancha,
            Vector3 posicion,
            Vector3 direccionNormalizada,
            float anguloGrados,
            float pasoEntreHuellas,
            float edad,
            float duracionSecado)
        {
            Indice = indice;
            IdMancha = idMancha;
            Posicion = posicion;
            Direccion = direccionNormalizada;
            AnguloGrados = anguloGrados;
            EscalaUniforme = 1f;
            DesvioLateral = 0f;
            PasoEntreHuellas = pasoEntreHuellas;
            Edad = Mathf.Max(0f, edad);
            DuracionSecado = duracionSecado;
        }

        public HuellaImpresaSilueta ConEdad(float nuevaEdad) =>
            new(Indice, IdMancha, Posicion, Direccion, AnguloGrados, PasoEntreHuellas, nuevaEdad, DuracionSecado);
    }

    /// <summary>
    /// Comportamiento del Mundo 2 (Almacenes): la Silueta recorre una ruta fija dejando huellas impresas
    /// idénticas que se secan con el tiempo, para que quien juega las distinga de los rastros humanos que varían.
    /// </summary>
    public sealed class ComportamientoSiluetaAlmacenes : IComportamientoSilueta
    {
        public const float VelocidadPorDefecto = 1.65f;
        public const float PasoFijoPorDefecto = 0.85f;
        public const float DuracionSecadoPorDefecto = 18f;
        public const int MaximoHuellasSimultaneas = 32;

        readonly List<Vector3> ruta = new();
        readonly List<HuellaImpresaSilueta> huellas = new();

        string idMancha = "cafe";
        float velocidad = VelocidadPorDefecto;
        float pasoFijo = PasoFijoPorDefecto;
        float duracionSecado = DuracionSecadoPorDefecto;
        bool ciclica = true;

        int indicePuntoActual;
        int sentidoRuta = 1;
        float distanciaAcumuladaParaHuella;
        float pulsoEstampa;
        int totalHuellasEstampadas;

        public ModoSilueta Modo => ModoSilueta.HuellasAlmacenes;
        public EstadoActividadSilueta Estado { get; private set; } = EstadoActividadSilueta.EnCartel;
        public Vector3 Posicion { get; private set; }
        public Vector3 Direccion { get; private set; } = Vector3.forward;
        public bool EnAccion => pulsoEstampa > 0.01f;
        public float ProgresoAccion => Mathf.Clamp01(pulsoEstampa);
        public float VelocidadActual { get; private set; }

        public string IdManchaActual => idMancha;
        public float PasoFijo => pasoFijo;
        public float DuracionSecado => duracionSecado;
        public int TotalHuellasEstampadas => totalHuellasEstampadas;
        public IReadOnlyList<HuellaImpresaSilueta> HuellasActivas => huellas;
        public IReadOnlyList<Vector3> PuntosDeRuta => ruta;

        public event Action<HuellaImpresaSilueta> AlDejarHuella;

        public void ConfigurarRuta(
            string nuevaMancha,
            IReadOnlyList<Vector3> puntosRuta,
            float velocidadMetrosPorSegundo = VelocidadPorDefecto,
            float pasoFijoMetros = PasoFijoPorDefecto,
            float duracionSecadoSegundos = DuracionSecadoPorDefecto,
            bool rutaCiclica = true)
        {
            idMancha = string.IsNullOrWhiteSpace(nuevaMancha) ? "cafe" : nuevaMancha;
            velocidad = Mathf.Max(0.25f, velocidadMetrosPorSegundo);
            pasoFijo = Mathf.Max(0.35f, pasoFijoMetros);
            duracionSecado = Mathf.Max(1.0f, duracionSecadoSegundos);
            ciclica = rutaCiclica;

            ruta.Clear();
            if (puntosRuta != null)
            {
                for (int i = 0; i < puntosRuta.Count; i++)
                    ruta.Add(puntosRuta[i]);
            }

            indicePuntoActual = ruta.Count > 1 ? 1 : 0;
            sentidoRuta = 1;
            if (ruta.Count > 0)
            {
                Posicion = ruta[0];
                if (ruta.Count > 1)
                {
                    Vector3 d = ruta[1] - ruta[0];
                    d.y = 0f;
                    if (d.sqrMagnitude > 0.0001f) Direccion = d.normalized;
                }
            }
        }

        public void CambiarMancha(string nuevaMancha)
        {
            if (!string.IsNullOrWhiteSpace(nuevaMancha))
                idMancha = nuevaMancha;
        }

        public void LimpiarHuellas()
        {
            huellas.Clear();
            distanciaAcumuladaParaHuella = 0f;
        }

        public void Reiniciar(Vector3 posicionInicial, Vector3 direccionInicial)
        {
            Posicion = posicionInicial;
            Vector3 d = new Vector3(direccionInicial.x, 0f, direccionInicial.z);
            Direccion = d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
            Estado = EstadoActividadSilueta.Caminando;
            VelocidadActual = 0f;
            pulsoEstampa = 0f;
            distanciaAcumuladaParaHuella = 0f;
            totalHuellasEstampadas = 0;
            huellas.Clear();

            if (ruta.Count < 2)
            {
                ruta.Clear();
                ruta.Add(posicionInicial);
                ruta.Add(posicionInicial + Direccion * 6f);
            }
            indicePuntoActual = 1;
            sentidoRuta = 1;
        }

        public void SolicitarRetirada()
        {
            Estado = EstadoActividadSilueta.Retirandose;
            VelocidadActual = 0f;
            pulsoEstampa = 0f;
        }

        public void Avanzar(float dt, bool movimientoReducido, Action<EventoSonidoSilueta> emitirSonido)
        {
            dt = Mathf.Max(0f, dt);
            EnvejecerHuellas(dt);

            if (pulsoEstampa > 0f)
                pulsoEstampa = Mathf.Max(0f, pulsoEstampa - dt * 3.2f);

            if (Estado == EstadoActividadSilueta.EnCartel || Estado == EstadoActividadSilueta.Distraida)
            {
                VelocidadActual = 0f;
                return;
            }

            if (Estado == EstadoActividadSilueta.Retirandose)
            {
                VelocidadActual = 0f;
                if (huellas.Count == 0)
                    Estado = EstadoActividadSilueta.EnCartel;
                return;
            }

            if (ruta.Count < 2)
            {
                VelocidadActual = 0f;
                return;
            }

            float avanceRestante = velocidad * dt;
            float recorridoEnEstePaso = 0f;

            int guardia = 0;
            while (avanceRestante > 0.0001f && guardia++ < 8)
            {
                Vector3 destino = ruta[indicePuntoActual];
                Vector3 delta = destino - Posicion;
                delta.y = 0f;
                float dist = delta.magnitude;

                if (dist <= 0.001f)
                {
                    AvanzarIndiceRuta();
                    continue;
                }

                Vector3 dir = delta / dist;
                Direccion = dir;

                float paso = Mathf.Min(dist, avanceRestante);
                Posicion = new Vector3(Posicion.x + dir.x * paso, Posicion.y, Posicion.z + dir.z * paso);
                avanceRestante -= paso;
                recorridoEnEstePaso += paso;
                distanciaAcumuladaParaHuella += paso;

                while (distanciaAcumuladaParaHuella >= pasoFijo)
                {
                    distanciaAcumuladaParaHuella -= pasoFijo;
                    Vector3 posHuella = Posicion - dir * distanciaAcumuladaParaHuella;
                    EstamparHuella(posHuella, dir, movimientoReducido, emitirSonido);
                }

                if (dist - paso <= 0.001f)
                    AvanzarIndiceRuta();
            }

            VelocidadActual = dt > 0.0001f ? recorridoEnEstePaso / dt : 0f;
            Estado = pulsoEstampa > 0.01f ? EstadoActividadSilueta.Actuando : EstadoActividadSilueta.Caminando;
        }

        /// <summary>Comprueba que todas las huellas impresas activas comparten escala, paso y desviación idénticos.</summary>
        public bool TodasLasHuellasSonIdenticas()
        {
            if (huellas.Count < 2) return true;
            HuellaImpresaSilueta primera = huellas[0];
            for (int i = 1; i < huellas.Count; i++)
            {
                HuellaImpresaSilueta h = huellas[i];
                if (!h.EsImpresa) return false;
                if (Mathf.Abs(h.EscalaUniforme - primera.EscalaUniforme) > 0.0001f) return false;
                if (Mathf.Abs(h.DesvioLateral - primera.DesvioLateral) > 0.0001f) return false;
                if (Mathf.Abs(h.PasoEntreHuellas - primera.PasoEntreHuellas) > 0.0001f) return false;
            }
            return true;
        }

        void EstamparHuella(Vector3 posicionHuella, Vector3 dir, bool movimientoReducido, Action<EventoSonidoSilueta> emitirSonido)
        {
            totalHuellasEstampadas++;
            var huella = new HuellaImpresaSilueta(
                totalHuellasEstampadas,
                idMancha,
                posicionHuella,
                dir,
                pasoFijo,
                edad: 0f,
                duracionSecado);

            if (huellas.Count >= MaximoHuellasSimultaneas)
                huellas.RemoveAt(0);
            huellas.Add(huella);

            pulsoEstampa = 1f;
            AlDejarHuella?.Invoke(huella);

            emitirSonido?.Invoke(new EventoSonidoSilueta(
                ModoSilueta.HuellasAlmacenes,
                TipoEventoSonidoSilueta.HuellaImpresa,
                posicionHuella,
                intensidad: 1f,
                etiqueta: idMancha,
                movimientoReducido: movimientoReducido));
        }

        void EnvejecerHuellas(float dt)
        {
            if (dt <= 0f || huellas.Count == 0) return;
            for (int i = huellas.Count - 1; i >= 0; i--)
            {
                HuellaImpresaSilueta actualizada = huellas[i].ConEdad(huellas[i].Edad + dt);
                if (actualizada.Seca) huellas.RemoveAt(i);
                else huellas[i] = actualizada;
            }
        }

        void AvanzarIndiceRuta()
        {
            if (ruta.Count < 2) return;
            if (ciclica)
            {
                indicePuntoActual = (indicePuntoActual + 1) % ruta.Count;
                return;
            }

            int siguiente = indicePuntoActual + sentidoRuta;
            if (siguiente >= ruta.Count || siguiente < 0)
            {
                sentidoRuta = -sentidoRuta;
                siguiente = Mathf.Clamp(indicePuntoActual + sentidoRuta, 0, ruta.Count - 1);
            }
            indicePuntoActual = siguiente;
        }
    }
}
