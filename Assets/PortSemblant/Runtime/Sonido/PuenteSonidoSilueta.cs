using PortSemblant.Silueta;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Escucha el bus estático <see cref="EventosSilueta.AlEmitirSonido"/> y dispara automáticamente
    /// el sonido impreso correspondiente al barrio (2 a 5) en la posición de la Silueta, respetando
    /// <see cref="MezcladorDeVolumen.Simulacro"/>, <see cref="AvisoVisualSimulacro"/> y el bloqueo en Regreso.
    /// </summary>
    public sealed class PuenteSonidoSilueta : MonoBehaviour
    {
        [SerializeField] SonidoSilueta sonidoSilueta;
        [SerializeField] AvisoSimulacro avisoSimulacro;

        public SonidoSilueta Sonido => sonidoSilueta;
        public int EventosRecibidos { get; private set; }
        public EventoSonidoSilueta UltimoEvento { get; private set; }

        public static PuenteSonidoSilueta AsegurarEn(GameObject objetivo, AvisoSimulacro aviso = null)
        {
            if (!objetivo) return null;
            PuenteSonidoSilueta puente = objetivo.GetComponent<PuenteSonidoSilueta>();
            if (!puente) puente = objetivo.AddComponent<PuenteSonidoSilueta>();
            if (aviso) puente.AsignarAviso(aviso);
            return puente;
        }

        public static float EscalaParaEvento(TipoEventoSonidoSilueta tipo) => tipo switch
        {
            TipoEventoSonidoSilueta.HuellaImpresa => 1f,
            TipoEventoSonidoSilueta.RecorteMarco => 1f,
            TipoEventoSonidoSilueta.FirmaImpresa => 1f,
            TipoEventoSonidoSilueta.EcoGesto => 1f,
            TipoEventoSonidoSilueta.ChoqueConCopia => 1f,
            TipoEventoSonidoSilueta.Despegar => 0.68f,
            TipoEventoSonidoSilueta.Retirada => 0.68f,
            TipoEventoSonidoSilueta.Paso => 0.45f,
            TipoEventoSonidoSilueta.EcoPaso => 0.45f,
            _ => 0.75f,
        };

        public void AsignarAviso(AvisoSimulacro aviso)
        {
            avisoSimulacro = aviso;
            AsegurarSonido();
            if (sonidoSilueta && aviso) sonidoSilueta.AsignarAviso(aviso);
        }

        public void ReiniciarEstado()
        {
            EventosRecibidos = 0;
            UltimoEvento = default;
            if (sonidoSilueta) sonidoSilueta.ReiniciarEstado();
        }

        public void Conectar()
        {
            AsegurarSonido();
            EventosSilueta.AlEmitirSonido -= AlEmitirSonido;
            EventosSilueta.AlEmitirSonido += AlEmitirSonido;
        }

        public void Desconectar()
        {
            EventosSilueta.AlEmitirSonido -= AlEmitirSonido;
        }

        void Awake() => AsegurarSonido();

        void OnEnable() => Conectar();

        void OnDisable() => Desconectar();

        void OnDestroy() => Desconectar();

        void AlEmitirSonido(EventoSonidoSilueta evento) => ProcesarEvento(evento);

        public bool ProcesarEvento(EventoSonidoSilueta evento)
        {
            if (evento.OrdenMundo < 2 || evento.OrdenMundo > 5) return false;
            if (BancoSonidoMecanicas.EsEscenaRegresoActiva()) return false;
            if (!BancoSonidoMecanicas.ModoSiluetaParaMundo(evento.OrdenMundo, out ModoSiluetaSonido modo))
                return false;

            AsegurarSonido();
            if (!sonidoSilueta) return false;

            float escala = Mathf.Clamp01(evento.Intensidad * EscalaParaEvento(evento.Tipo));
            if (escala <= 0.001f) return false;

            bool reproducido = sonidoSilueta.ReproducirEnPosicion(evento.Posicion, modo, escala);
            if (reproducido)
            {
                EventosRecibidos++;
                UltimoEvento = evento;
            }
            return reproducido;
        }

        void AsegurarSonido()
        {
            if (!sonidoSilueta)
                sonidoSilueta = SonidoSilueta.AsegurarEn(gameObject);
            if (!avisoSimulacro)
                avisoSimulacro = GetComponent<AvisoSimulacro>();
            if (sonidoSilueta && avisoSimulacro)
                sonidoSilueta.AsignarAviso(avisoSimulacro);
        }
    }
}
