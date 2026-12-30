using UnityEngine;

namespace PortSemblant.Mercado
{
    /// <summary>
    /// Grupo de dos personas que conversan en un recoveco del Mercado y devuelven un toque de acuarela
    /// (ZonaDeColor, radio 2,2 m) cuando quien juega oye su charla entera.
    /// </summary>
    public sealed class ConversacionRecoveco : MonoBehaviour
    {
        public const float RadioColorRecoveco = 5.2f;

        [SerializeField] string idCharla;
        [SerializeField] FiguranteConversacion figuranteA;
        [SerializeField] FiguranteConversacion figuranteB;
        [SerializeField] ZonaDeColor zonaDeColor;

        LogicaConversacion logica;
        bool preparada;

        public string IdCharla => idCharla;
        public FiguranteConversacion FiguranteA => figuranteA;
        public FiguranteConversacion FiguranteB => figuranteB;
        public ZonaDeColor ZonaDeColor => zonaDeColor;
        public LogicaConversacion Logica => logica;
        public bool YaOidaEntera => logica != null && logica.YaOidaEntera;
        public bool Hablando => logica != null && logica.EstaActiva;

        public Vector3 CentroMundo
        {
            get
            {
                if (figuranteA && figuranteB)
                    return (figuranteA.transform.position + figuranteB.transform.position) * 0.5f;
                return transform.position;
            }
        }

        public Transform AnclaHablanteActual
        {
            get
            {
                if (logica == null) return transform;
                FiguranteConversacion f = logica.HablanteActualEsB ? figuranteB : figuranteA;
                return f ? f.transform : transform;
            }
        }

        public float AlturaGloboActual
        {
            get
            {
                if (logica == null) return 1.94f;
                FiguranteConversacion f = logica.HablanteActualEsB ? figuranteB : figuranteA;
                return f ? f.AlturaGlobo : 1.94f;
            }
        }

        public void ConfigurarEnEditor(
            string id,
            FiguranteConversacion a,
            FiguranteConversacion b,
            ZonaDeColor zona)
        {
            idCharla = id;
            figuranteA = a;
            figuranteB = b;
            zonaDeColor = zona;
        }

        public void AsegurarPreparada()
        {
            if (preparada) return;
            preparada = true;

            DefinicionConversacion def = DatosConversacionesMercado.Buscar(idCharla)
                ?? DatosConversacionesMercado.Todas[0];
            logica = new LogicaConversacion(def);

            if (figuranteA) figuranteA.Preparar(figuranteB ? figuranteB.transform : null);
            if (figuranteB) figuranteB.Preparar(figuranteA ? figuranteA.transform : null);

            if (zonaDeColor)
                zonaDeColor.ConfigurarTiempos(4.5f, 3.0f);
        }

        public float DistanciaHorizontalA(Vector3 pos)
        {
            Vector3 c = CentroMundo;
            return Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(c.x, c.z));
        }

        static readonly RaycastHit[] impactosLinea = new RaycastHit[32];

        /// <summary>Comprueba si hay línea de paso real entre la figura y el grupo (muros y puestos la cortan).</summary>
        public bool HayLineaDePaso(Transform figura)
        {
            if (!figura) return false;
            Vector3 origen = figura.position + Vector3.up * 1.25f;
            Vector3 destino = CentroMundo + Vector3.up * 1.25f;
            Vector3 delta = destino - origen;
            float dist = delta.magnitude;
            if (dist <= 0.35f) return true;

            int n = Physics.RaycastNonAlloc(
                origen, delta / dist, impactosLinea, dist - 0.15f,
                OclusionCamara.MascaraPorDefecto,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < n; i++)
            {
                Collider col = impactosLinea[i].collider;
                if (!col) continue;
                Transform t = col.transform;
                if (t == figura || t.IsChildOf(figura)) continue;
                if (figuranteA && (t == figuranteA.transform || t.IsChildOf(figuranteA.transform))) continue;
                if (figuranteB && (t == figuranteB.transform || t.IsChildOf(figuranteB.transform))) continue;
                // Los muebles bajos (< 1,25 m, como sillas, cajas o barriles dentro del recoveco) no cortan la vista.
                if (col.bounds.max.y < 1.32f) continue;
                return false;
            }
            return true;
        }

        public void AplicarGestosDeTurno()
        {
            if (logica == null) return;
            bool activo = logica.EstaActiva;
            bool hablaB = logica.HablanteActualEsB;
            if (figuranteA) figuranteA.FijarTurno(activo && !hablaB, activo && hablaB);
            if (figuranteB) figuranteB.FijarTurno(activo && hablaB, activo && !hablaB);
        }

        public void SilenciarVisualYAudio()
        {
            if (figuranteA) figuranteA.FijarTurno(false, false);
            if (figuranteB) figuranteB.FijarTurno(false, false);
        }

        public void ActivarColor(bool inmediatoSeco)
        {
            if (!zonaDeColor) return;
            if (inmediatoSeco) zonaDeColor.Fijar(zonaDeColor.Total);
            else if (!zonaDeColor.Activa) zonaDeColor.Comenzar();
        }

        public void RetirarColor()
        {
            if (zonaDeColor) zonaDeColor.Retirar();
        }
    }
}
