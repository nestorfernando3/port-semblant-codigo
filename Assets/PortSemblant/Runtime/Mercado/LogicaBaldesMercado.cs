using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Lógica pura del problema de los seis baldes (rejilla 2 x 3 con vecindades claras):
    /// el pez salta a un balde vecino abierto cuando alguien se acerca o intenta tapar su balde;
    /// tirar de un balde lo tapa y tirar otra vez lo destapa; sin vecinos abiertos, queda atrapado.
    /// Permite verificar por código que siempre tiene solución y que tapando al azar no sale a la primera.
    /// </summary>
    public sealed class LogicaBaldesMercado
    {
        public const int TotalBaldes = 6;

        // Rejilla 2 x 3:
        //   0 - 1 - 2
        //   |   |   |
        //   3 - 4 - 5
        public static readonly int[][] Vecinos =
        {
            new[] { 1, 3 },    // 0
            new[] { 0, 2, 4 }, // 1
            new[] { 1, 5 },    // 2
            new[] { 0, 4 },    // 3
            new[] { 1, 3, 5 }, // 4
            new[] { 2, 4 },    // 5
        };

        readonly bool[] tapado = new bool[TotalBaldes];
        int baldeDelPez;
        bool atrapado;

        public int BaldeDelPez => baldeDelPez;
        public bool Atrapado => atrapado;
        public bool EstaTapado(int indice) => indice >= 0 && indice < TotalBaldes && tapado[indice];

        public void Reiniciar(int indiceInicialPez)
        {
            Array.Clear(tapado, 0, tapado.Length);
            baldeDelPez = ((indiceInicialPez % TotalBaldes) + TotalBaldes) % TotalBaldes;
            atrapado = false;
        }

        public int ContarVecinosAbiertos(int indice)
        {
            if (indice < 0 || indice >= TotalBaldes) return 0;
            int[] v = Vecinos[indice];
            int n = 0;
            for (int i = 0; i < v.Length; i++)
                if (!tapado[v[i]]) n++;
            return n;
        }

        public bool IntentarSaltarPorCercania(Vector3 posFigura, Vector3[] posBaldes, out int destino)
        {
            destino = baldeDelPez;
            if (atrapado) return false;
            int mejor = ElegirVecinoAbiertoMasLejano(baldeDelPez, posFigura, posBaldes);
            if (mejor < 0)
            {
                atrapado = true;
                return false;
            }
            baldeDelPez = mejor;
            destino = mejor;
            return true;
        }

        /// <summary>
        /// Tira de un balde: si está tapado lo destapa; si está abierto lo tapa.
        /// Si el pez estaba justo en ese balde y tiene un vecino abierto, salta primero a ese vecino antes de cerrarse.
        /// Si tras tapar el pez queda sin vecinos abiertos, queda atrapado.
        /// </summary>
        public bool AlternarBalde(
            int indice,
            Vector3? posFigura,
            Vector3[] posBaldes,
            out bool pezSalto,
            out int baldeDestinoPez,
            out bool quedoAtrapadoAhora)
        {
            pezSalto = false;
            baldeDestinoPez = baldeDelPez;
            quedoAtrapadoAhora = false;
            if (indice < 0 || indice >= TotalBaldes || atrapado) return false;

            if (tapado[indice])
            {
                tapado[indice] = false;
                return true;
            }

            if (indice == baldeDelPez)
            {
                int escape = ElegirVecinoAbiertoMasLejano(baldeDelPez, posFigura, posBaldes);
                if (escape < 0)
                {
                    atrapado = true;
                    quedoAtrapadoAhora = true;
                    return true;
                }
                baldeDelPez = escape;
                baldeDestinoPez = escape;
                pezSalto = true;
            }

            tapado[indice] = true;
            if (ContarVecinosAbiertos(baldeDelPez) == 0)
            {
                atrapado = true;
                quedoAtrapadoAhora = true;
            }
            return true;
        }

        int ElegirVecinoAbiertoMasLejano(int origen, Vector3? posFigura, Vector3[] posBaldes)
        {
            int[] v = Vecinos[origen];
            int mejor = -1;
            float mejorDist = -1f;
            for (int i = 0; i < v.Length; i++)
            {
                int cand = v[i];
                if (tapado[cand]) continue;
                float d = 0f;
                if (posFigura.HasValue && posBaldes != null && cand < posBaldes.Length)
                {
                    Vector3 delta = posBaldes[cand] - posFigura.Value;
                    delta.y = 0f;
                    d = delta.sqrMagnitude;
                }
                else
                {
                    // Sin geometría, prefiere el vecino con más salidas abiertas (más escurridizo).
                    d = ContarVecinosAbiertos(cand) * 10f + cand * 0.01f;
                }
                if (d > mejorDist)
                {
                    mejorDist = d;
                    mejor = cand;
                }
            }
            return mejor;
        }

        /// <summary>
        /// Búsqueda en anchura sobre el espacio de estados (6 posiciones x 64 máscaras de tapas):
        /// demuestra que desde cualquier estado válido existe una secuencia corta para atrapar al pez.
        /// </summary>
        public static bool TieneSolucion(int baldeInicial, int mascaraTapasInicial, out List<int> secuenciaPasos)
        {
            secuenciaPasos = new List<int>();
            baldeInicial = ((baldeInicial % TotalBaldes) + TotalBaldes) % TotalBaldes;
            mascaraTapasInicial &= ~(1 << baldeInicial); // el balde del pez siempre está abierto

            int estadoInicial = Codificar(baldeInicial, mascaraTapasInicial);
            if (VecinosAbiertosEnMascara(baldeInicial, mascaraTapasInicial) == 0)
                return true;

            var visitado = new bool[TotalBaldes * 64];
            var padre = new int[TotalBaldes * 64];
            var accion = new int[TotalBaldes * 64];
            var cola = new Queue<int>();

            visitado[estadoInicial] = true;
            padre[estadoInicial] = -1;
            cola.Enqueue(estadoInicial);

            while (cola.Count > 0)
            {
                int cur = cola.Dequeue();
                int pez = cur >> 6;
                int masc = cur & 63;

                for (int b = 0; b < TotalBaldes; b++)
                {
                    int sigPez = pez;
                    int sigMasc = masc;
                    bool tapadoB = (masc & (1 << b)) != 0;

                    if (tapadoB)
                    {
                        sigMasc &= ~(1 << b);
                    }
                    else
                    {
                        if (b == pez)
                        {
                            int esc = PrimerVecinoMasLibre(pez, masc);
                            if (esc < 0) continue;
                            sigPez = esc;
                        }
                        sigMasc |= 1 << b;
                    }

                    if (VecinosAbiertosEnMascara(sigPez, sigMasc) == 0)
                    {
                        // Reconstruye la secuencia mínima.
                        secuenciaPasos.Add(b);
                        int p = cur;
                        while (padre[p] >= 0)
                        {
                            secuenciaPasos.Add(accion[p]);
                            p = padre[p];
                        }
                        secuenciaPasos.Reverse();
                        return true;
                    }

                    int sigEstado = Codificar(sigPez, sigMasc);
                    if (!visitado[sigEstado])
                    {
                        visitado[sigEstado] = true;
                        padre[sigEstado] = cur;
                        accion[sigEstado] = b;
                        cola.Enqueue(sigEstado);
                    }
                }
            }
            return false;
        }

        /// <summary>Comprueba si tapando un único balde al azar puede atraparse al pez a la primera.</summary>
        public static bool PuedeSalirALaPrimera(int baldeInicial)
        {
            var sim = new LogicaBaldesMercado();
            for (int b = 0; b < TotalBaldes; b++)
            {
                sim.Reiniciar(baldeInicial);
                sim.AlternarBalde(b, null, null, out _, out _, out bool atrapadoAhora);
                if (atrapadoAhora || sim.Atrapado) return true;
            }
            return false;
        }

        static int Codificar(int pez, int masc) => (pez << 6) | (masc & 63);

        static int VecinosAbiertosEnMascara(int pez, int masc)
        {
            int[] v = Vecinos[pez];
            int n = 0;
            for (int i = 0; i < v.Length; i++)
                if ((masc & (1 << v[i])) == 0) n++;
            return n;
        }

        static int PrimerVecinoMasLibre(int pez, int masc)
        {
            int[] v = Vecinos[pez];
            int mejor = -1;
            int mejorGrado = -1;
            for (int i = 0; i < v.Length; i++)
            {
                int c = v[i];
                if ((masc & (1 << c)) != 0) continue;
                int g = VecinosAbiertosEnMascara(c, masc);
                if (g > mejorGrado) { mejorGrado = g; mejor = c; }
            }
            return mejor;
        }
    }
}
