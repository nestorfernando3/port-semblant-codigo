using PortSemblant.Comun;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Escucha <see cref="GestorDeMundo.AlEjecutarAccionDeLinea"/> y <see cref="HiloDeTinta.AlCambiarAccion"/>
    /// para reproducir automáticamente los 4 sonidos nuevos de la línea (beber, enmarcar, invitar, soltar)
    /// en la posición de la acción, respetando <see cref="MezcladorDeVolumen.Voces"/>.
    /// </summary>
    public sealed class PuenteSonidoAccionesLinea : MonoBehaviour
    {
        [SerializeField] SonidoAccionesLinea sonidoLinea;

        GestorDeMundo gestorEnlazado;
        HiloDeTinta hiloEnlazado;

        public SonidoAccionesLinea Sonido => sonidoLinea;
        public int AccionesRecibidas { get; private set; }
        public AccionDeLinea UltimaAccionDeLinea { get; private set; }

        public static PuenteSonidoAccionesLinea AsegurarEn(GameObject objetivo)
        {
            if (!objetivo) return null;
            PuenteSonidoAccionesLinea puente = objetivo.GetComponent<PuenteSonidoAccionesLinea>();
            if (!puente) puente = objetivo.AddComponent<PuenteSonidoAccionesLinea>();
            return puente;
        }

        public static bool IntentarConvertir(AccionDeLinea accion, out AccionLineaSonido destino)
        {
            switch (accion)
            {
                case AccionDeLinea.Beber: destino = AccionLineaSonido.Beber; return true;
                case AccionDeLinea.Enmarcar: destino = AccionLineaSonido.Enmarcar; return true;
                case AccionDeLinea.Invitar: destino = AccionLineaSonido.Invitar; return true;
                case AccionDeLinea.Soltar: destino = AccionLineaSonido.Soltar; return true;
                default: destino = AccionLineaSonido.Beber; return false;
            }
        }

        public void Conectar(GestorDeMundo gestor = null, HiloDeTinta hilo = null)
        {
            AsegurarSonido();
            EnlazarGestor(gestor ? gestor : FindAnyObjectByType<GestorDeMundo>());
            EnlazarHilo(hilo ? hilo : FindAnyObjectByType<HiloDeTinta>());
        }

        public void Desconectar()
        {
            if (gestorEnlazado) gestorEnlazado.AlEjecutarAccionDeLinea -= AlAccion;
            gestorEnlazado = null;
            if (hiloEnlazado) hiloEnlazado.AlCambiarAccion -= AlAccion;
            hiloEnlazado = null;
        }

        public void ReiniciarEstado()
        {
            AccionesRecibidas = 0;
            UltimaAccionDeLinea = AccionDeLinea.Ninguna;
            if (sonidoLinea) sonidoLinea.ReiniciarEstado();
        }

        public bool ProcesarAccion(AccionDeLinea accion, Vector3 posicionMundo, float escala = 1f)
        {
            if (!IntentarConvertir(accion, out AccionLineaSonido sonidoAccion))
                return false;

            AsegurarSonido();
            if (!sonidoLinea) return false;

            bool reproducido = sonidoLinea.ReproducirEnPosicion(posicionMundo, sonidoAccion, escala);
            if (reproducido)
            {
                AccionesRecibidas++;
                UltimaAccionDeLinea = accion;
            }
            return reproducido;
        }

        void Awake() => AsegurarSonido();

        void OnEnable()
        {
            AsegurarSonido();
            if (Application.isPlaying) Conectar();
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            if (!gestorEnlazado) EnlazarGestor(FindAnyObjectByType<GestorDeMundo>());
            if (!hiloEnlazado) EnlazarHilo(FindAnyObjectByType<HiloDeTinta>());
        }

        void OnDisable() => Desconectar();

        void OnDestroy() => Desconectar();

        void AlAccion(AccionDeLinea accion, Vector3 posicionMundo) => ProcesarAccion(accion, posicionMundo);

        void EnlazarGestor(GestorDeMundo gestor)
        {
            if (gestorEnlazado == gestor) return;
            if (gestorEnlazado) gestorEnlazado.AlEjecutarAccionDeLinea -= AlAccion;
            gestorEnlazado = gestor;
            if (gestorEnlazado) gestorEnlazado.AlEjecutarAccionDeLinea += AlAccion;
        }

        void EnlazarHilo(HiloDeTinta hilo)
        {
            if (hiloEnlazado == hilo) return;
            if (hiloEnlazado) hiloEnlazado.AlCambiarAccion -= AlAccion;
            hiloEnlazado = hilo;
            if (hiloEnlazado) hiloEnlazado.AlCambiarAccion += AlAccion;
        }

        void AsegurarSonido()
        {
            if (!sonidoLinea)
                sonidoLinea = SonidoAccionesLinea.AsegurarEn(gameObject);
        }
    }
}
