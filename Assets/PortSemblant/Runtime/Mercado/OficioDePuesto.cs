using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Lo que distingue el oficio de un puesto aunque su cartel diga lo mismo que los demás: el objeto donde se ve
    /// (redes al sol, sartén, bloque de hielo, baldes) y el letrero hecho a mano que aparece al distinguirlo.
    /// </summary>
    public sealed partial class OficioDePuesto : MonoBehaviour
    {
        [SerializeField] string idSigno;
        [SerializeField] Transform puntoPista;

        public string IdSigno => idSigno;

        /// <summary>Objeto del oficio que quien vende señala cuando alguien cuelga una hoja equivocada.</summary>
        public Transform PuntoPista => puntoPista ? puntoPista : transform;

        public bool Revelado { get; private set; }

        partial void MostrarPista(float segundos);
        partial void MostrarRevelado(bool revelado, bool inmediato);

        public void PrepararEnEditor(string id, Transform pista)
        {
            idSigno = id;
            puntoPista = pista;
        }

        /// <summary>Hace notar el indicio del oficio durante unos segundos, sin texto.</summary>
        public void SenalarPista(float segundos) => MostrarPista(segundos);

        /// <summary>Cambia el afiche impreso por el letrero hecho a mano. Con <paramref name="inmediato"/> no hay animación (carga de partida).</summary>
        public void FijarRevelado(bool revelado, bool inmediato)
        {
            if (Revelado == revelado && !inmediato) return;
            Revelado = revelado;
            MostrarRevelado(revelado, inmediato);
        }
    }
}
