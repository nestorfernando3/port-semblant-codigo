using System;
using System.Collections.Generic;

namespace PortSemblant.Mercado
{
    public readonly struct EstadoBusquedaAbierta
    {
        public readonly string IdBusqueda;
        public readonly bool Abierta;
        public readonly bool Resuelta;

        public EstadoBusquedaAbierta(string idBusqueda, bool abierta, bool resuelta)
        {
            IdBusqueda = idBusqueda;
            Abierta = abierta;
            Resuelta = resuelta;
        }
    }

    /// <summary>
    /// Lleva el tiempo sin avance de cada búsqueda abierta del Mercado y elige qué frase de ayuda
    /// verdadera conviene decir al cerrar las conversaciones de los recovecos, sin repetir la misma
    /// en dos grupos seguidos ni apuntar a una búsqueda ya resuelta.
    /// La ayuda progresiva por tiempo en la calle la lleva <see cref="EscaleraAyudaMercado"/>;
    /// <see cref="ConsultarAyudaGlobal"/> se conserva solo por compatibilidad con pruebas existentes.
    /// </summary>
    public sealed class SelectorAyudaMercado
    {
        public const float SegundosAyudaGlobal = 150.0f;
        public const float IntervaloRepeticionGlobal = 90.0f;

        readonly Dictionary<string, float> tiempoSinAvancePorBusqueda = new(StringComparer.Ordinal);
        string ultimoIdEnConversacion = string.Empty;
        string ultimoGrupoConversacion = string.Empty;
        string ultimoIdAyudaGlobal = string.Empty;
        float relojRepeticionGlobal;

        public string UltimoIdEnConversacion => ultimoIdEnConversacion;
        public string UltimoIdAyudaGlobal => ultimoIdAyudaGlobal;
        public float RelojRepeticionGlobal => relojRepeticionGlobal;

        public void Reiniciar()
        {
            tiempoSinAvancePorBusqueda.Clear();
            ultimoIdEnConversacion = string.Empty;
            ultimoGrupoConversacion = string.Empty;
            ultimoIdAyudaGlobal = string.Empty;
            relojRepeticionGlobal = 0f;
        }

        public float TiempoAbiertaSinAvance(string idBusqueda) =>
            !string.IsNullOrEmpty(idBusqueda) && tiempoSinAvancePorBusqueda.TryGetValue(idBusqueda, out float t) ? t : 0f;

        public void RegistrarAvance(string idBusqueda = null)
        {
            if (string.IsNullOrEmpty(idBusqueda))
            {
                var claves = new List<string>(tiempoSinAvancePorBusqueda.Keys);
                for (int i = 0; i < claves.Count; i++)
                    tiempoSinAvancePorBusqueda[claves[i]] = 0f;
            }
            else if (tiempoSinAvancePorBusqueda.ContainsKey(idBusqueda))
            {
                tiempoSinAvancePorBusqueda[idBusqueda] = 0f;
            }
            relojRepeticionGlobal = 0f;
        }

        public void Actualizar(float dt, IReadOnlyList<EstadoBusquedaAbierta> estados)
        {
            if (dt < 0f) dt = 0f;
            if (relojRepeticionGlobal > 0f)
                relojRepeticionGlobal = Math.Max(0f, relojRepeticionGlobal - dt);

            if (estados == null) return;
            for (int i = 0; i < estados.Count; i++)
            {
                EstadoBusquedaAbierta e = estados[i];
                if (string.IsNullOrEmpty(e.IdBusqueda)) continue;
                if (e.Abierta && !e.Resuelta)
                {
                    float prev = tiempoSinAvancePorBusqueda.TryGetValue(e.IdBusqueda, out float t) ? t : 0f;
                    tiempoSinAvancePorBusqueda[e.IdBusqueda] = prev + dt;
                }
                else
                {
                    tiempoSinAvancePorBusqueda[e.IdBusqueda] = 0f;
                }
            }
        }

        /// <summary>
        /// Elige la clave <c>charla.ayuda.*</c> para el cierre de una conversación de recoveco.
        /// Nunca apunta a una búsqueda resuelta ni repite la misma en dos grupos seguidos si existe otra pendiente.
        /// </summary>
        public string ElegirClaveParaConversacion(IReadOnlyList<EstadoBusquedaAbierta> estados, string idGrupo)
        {
            string elegida = ElegirMejorPendiente(estados, evitarId: ultimoIdEnConversacion, umbralMinimo: -1f);
            if (string.IsNullOrEmpty(elegida)) return string.Empty;

            if (!string.Equals(ultimoGrupoConversacion, idGrupo, StringComparison.Ordinal) ||
                string.IsNullOrEmpty(ultimoIdEnConversacion))
            {
                ultimoIdEnConversacion = elegida;
                ultimoGrupoConversacion = idGrupo ?? string.Empty;
            }
            else
            {
                ultimoIdEnConversacion = elegida;
            }

            return DatosConversacionesMercado.ClaveAyudaDeBusqueda(elegida);
        }

        /// <summary>
        /// Comprueba si alguna búsqueda abierta lleva >= 150 s sin avance y toca decir ayuda global
        /// (y después cada 90 s rotando a otra búsqueda pendiente cuando hay más de una).
        /// </summary>
        public bool ConsultarAyudaGlobal(IReadOnlyList<EstadoBusquedaAbierta> estados, out string idBusqueda, out string claveAyuda)
        {
            idBusqueda = string.Empty;
            claveAyuda = string.Empty;
            if (relojRepeticionGlobal > 0f || estados == null) return false;

            // Comprueba primero si alguna abierta sin resolver superó los 150 s.
            bool hayAtascada = false;
            for (int i = 0; i < estados.Count; i++)
            {
                EstadoBusquedaAbierta e = estados[i];
                if (e.Abierta && !e.Resuelta && TiempoAbiertaSinAvance(e.IdBusqueda) >= SegundosAyudaGlobal)
                {
                    hayAtascada = true;
                    break;
                }
            }
            if (!hayAtascada) return false;

            // En la primera ayuda elige la más antigua (>= 150 s); en las repeticiones cada 90 s rota a otra pendiente.
            string candidata = ElegirMejorPendiente(estados, evitarId: ultimoIdAyudaGlobal, umbralMinimo: -1f);
            if (string.IsNullOrEmpty(candidata)) return false;

            ultimoIdAyudaGlobal = candidata;
            relojRepeticionGlobal = IntervaloRepeticionGlobal;
            idBusqueda = candidata;
            claveAyuda = DatosConversacionesMercado.ClaveAyudaDeBusqueda(candidata);
            return !string.IsNullOrEmpty(claveAyuda);
        }

        string ElegirMejorPendiente(IReadOnlyList<EstadoBusquedaAbierta> estados, string evitarId, float umbralMinimo)
        {
            if (estados == null) return string.Empty;

            string mejorSinRepetir = string.Empty;
            float tiempoSinRepetir = -1f;
            string mejorCualquiera = string.Empty;
            float tiempoCualquiera = -1f;

            for (int i = 0; i < estados.Count; i++)
            {
                EstadoBusquedaAbierta e = estados[i];
                if (!e.Abierta || e.Resuelta || string.IsNullOrEmpty(e.IdBusqueda)) continue;
                float t = TiempoAbiertaSinAvance(e.IdBusqueda);
                if (t < umbralMinimo) continue;

                if (t > tiempoCualquiera)
                {
                    tiempoCualquiera = t;
                    mejorCualquiera = e.IdBusqueda;
                }
                if (!string.Equals(e.IdBusqueda, evitarId, StringComparison.Ordinal) && t > tiempoSinRepetir)
                {
                    tiempoSinRepetir = t;
                    mejorSinRepetir = e.IdBusqueda;
                }
            }

            return !string.IsNullOrEmpty(mejorSinRepetir) ? mejorSinRepetir : mejorCualquiera;
        }
    }
}
