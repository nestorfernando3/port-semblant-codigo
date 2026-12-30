using System;
using PortSemblant.Juego;

namespace PortSemblant.Semiotica
{
    public enum RespuestaAlSoltar { FaltaEvidencia, Contradice, UsoAceptado, Rehusa }

    /// <summary>Una lectura puntual del progreso en memoria, incluso si el barrio ya se descargó.</summary>
    public readonly struct UsoVigente
    {
        public readonly string IdPersona;
        public readonly string Forma;
        public bool Existe => !string.IsNullOrWhiteSpace(IdPersona);

        UsoVigente(SignoGuardado signo)
        {
            IdPersona = signo.idPersona;
            Forma = signo.forma;
        }

        public static UsoVigente Leer(DatosDeProgreso partida, string idMundo, string idSigno)
        {
            // BuscarSignoRehecho normaliza los datos antiguos. Una consulta visual debe dejarlos intactos.
            if (partida?.signosRehechos == null || string.IsNullOrWhiteSpace(idMundo) ||
                string.IsNullOrWhiteSpace(idSigno)) return default;

            // Mismo criterio que DatosDeProgreso al quitar duplicados: vale la última decisión con persona.
            SignoGuardado esbozo = null;
            for (int i = partida.signosRehechos.Count - 1; i >= 0; i--)
            {
                SignoGuardado signo = partida.signosRehechos[i];
                if (signo == null || signo.idMundo != idMundo || signo.idSigno != idSigno) continue;
                if (!string.IsNullOrWhiteSpace(signo.idPersona)) return new UsoVigente(signo);
                esbozo ??= signo;
            }
            return esbozo != null ? new UsoVigente(esbozo) : default;
        }
    }

    /// <summary>Anticipación reversible del gesto. Solo la gramática puede rehacer el signo.</summary>
    public sealed class EnsayoDeUso
    {
        public string IdSigno { get; private set; }
        public string IdForma { get; private set; }
        public string IdPersona { get; private set; }
        public bool Activo => IdSigno != null;
        public event Action AlCambiar;

        public void Proponer(string idSigno, string idForma, string idPersona)
        {
            if (string.IsNullOrWhiteSpace(idSigno) || string.IsNullOrWhiteSpace(idForma) ||
                string.IsNullOrWhiteSpace(idPersona))
            {
                Cancelar();
                return;
            }
            if (IdSigno == idSigno && IdForma == idForma && IdPersona == idPersona) return;
            IdSigno = idSigno;
            IdForma = idForma;
            IdPersona = idPersona;
            AlCambiar?.Invoke();
        }

        public void Cancelar()
        {
            if (!Activo) return;
            IdSigno = IdForma = IdPersona = null;
            AlCambiar?.Invoke();
        }

        /// <summary>Una respuesta tardía de otro puesto no puede cerrar el ensayo actual.</summary>
        public bool Confirmar(string idSigno, string idForma, string idPersona, RespuestaAlSoltar respuesta)
        {
            if (!Activo || IdSigno != idSigno || IdForma != idForma || IdPersona != idPersona)
                return false;
            Cancelar();
            return respuesta == RespuestaAlSoltar.UsoAceptado;
        }
    }
}
