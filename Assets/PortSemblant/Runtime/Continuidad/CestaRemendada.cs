using System;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Continuidad
{
    /// <summary>
    /// Cesta de palma con el asa rota y torcida hacia un lado, remendada con vueltas de hilo de tinta
    /// y un nudo de dos puntas desiguales. Comparte una misma pieza entre tres estados de uso
    /// (vacía, con carga y con un remiendo más) y usa únicamente <c>PortSemblant/Grisalla</c>.
    /// </summary>
    public sealed class CestaRemendada : MonoBehaviour
    {
        public const string RutaRecursoPrefab = "Continuidad/CestaRemendada";

        [SerializeField] EstadoCestaRemendada estado = EstadoCestaRemendada.Vacia;
        [SerializeField] Transform puntoCadera;
        [SerializeField] Transform puntoAsa;
        [SerializeField] Transform puntoNudo;
        [SerializeField] Transform grupoNudo;
        [SerializeField] GameObject grupoCarga;
        [SerializeField] GameObject grupoRemiendoExtra;
        [SerializeField] AudioClip[] clipsNudo = Array.Empty<AudioClip>();
        [SerializeField] AudioClip[] clipsNudoUnTiron = Array.Empty<AudioClip>();

        Vector3 posBaseGrupoNudo;
        Quaternion rotBaseGrupoNudo = Quaternion.identity;
        Vector3 posBasePuntoNudo;
        bool baseNudoGuardada;
        float tensionActual;

        public event Action<EstadoCestaRemendada, EstadoCestaRemendada> AlCambiarEstado;

        public EstadoCestaRemendada Estado => estado;
        public Transform PuntoCadera => puntoCadera;
        public Transform PuntoAsa => puntoAsa;
        public Transform PuntoNudo => puntoNudo;
        public Transform GrupoNudo => grupoNudo;
        public GameObject GrupoCarga => grupoCarga;
        public GameObject GrupoRemiendoExtra => grupoRemiendoExtra;
        public AudioClip[] ClipsNudo => clipsNudo;
        public AudioClip[] ClipsNudoUnTiron => clipsNudoUnTiron;
        public float TensionActual => tensionActual;

        /// <summary>
        /// Peso relativo de la cesta según su estado de uso; regula cuánto afloja el nudo al caminar
        /// y si el momento pide uno o dos tirones cortos.
        /// </summary>
        public float PesoRelativo => estado switch
        {
            EstadoCestaRemendada.Vacia => 0.55f,
            EstadoCestaRemendada.ConCarga => 1.35f,
            EstadoCestaRemendada.ConRemiendoExtra => 1.15f,
            _ => 0.85f,
        };

        public Vector3 PuntoCaderaMundo => puntoCadera ? puntoCadera.position : transform.position;
        public Vector3 PuntoAsaMundo => puntoAsa ? puntoAsa.position : transform.position + transform.up * 0.24f;
        public Vector3 PuntoNudoMundo => puntoNudo ? puntoNudo.position : transform.position + transform.up * 0.42f;

        /// <summary>Punto de apoyo en el borde exterior al girar la cesta sobre la cadera derecha (+86° en Y).</summary>
        public Vector3 PuntoAsaOpuestoMundo =>
            transform.TransformPoint(new Vector3(0.015f, PuntoAsaLocal.y, 0.185f));

        public Vector3 PuntoCaderaLocal => puntoCadera ? puntoCadera.localPosition : new Vector3(0.138f, 0.135f, 0f);
        public Vector3 PuntoAsaLocal => puntoAsa ? puntoAsa.localPosition : new Vector3(-0.125f, 0.240f, -0.055f);
        public Vector3 PuntoNudoLocal => puntoNudo ? puntoNudo.localPosition : new Vector3(-0.108f, 0.422f, 0.118f);

        /// <summary>
        /// Crea una instancia de la cesta remendada bajo <paramref name="padre"/> en el estado indicado.
        /// </summary>
        public static CestaRemendada Crear(Transform padre, EstadoCestaRemendada estado = EstadoCestaRemendada.Vacia)
        {
            GameObject prefab = Resources.Load<GameObject>(RutaRecursoPrefab);
            if (!prefab)
                throw new InvalidOperationException(
                    $"Falta el prefab de cesta remendada en Resources/{RutaRecursoPrefab}.prefab. Ejecuta ConstruirCestaRemendada.ReconstruirSoloCestaRemendada.");

            GameObject instancia = Instantiate(prefab, padre, false);
            instancia.name = "CestaRemendada";
            instancia.transform.localPosition = Vector3.zero;
            instancia.transform.localRotation = Quaternion.identity;
            instancia.transform.localScale = Vector3.one;

            var cesta = instancia.GetComponent<CestaRemendada>() ?? instancia.AddComponent<CestaRemendada>();
            cesta.AplicarEstado(estado, notificar: false);
            OrigenEstable.Fijar(instancia);
            return cesta;
        }

        /// <summary>
        /// Enlaza subobjetos, anclas y variantes de sonido desde el constructor del prefab.
        /// </summary>
        public void ConfigurarReferencias(
            Transform anclaCadera,
            Transform anclaAsa,
            Transform anclaNudo,
            Transform mallaNudo,
            GameObject carga,
            GameObject remiendoExtra,
            AudioClip[] clipsDobles,
            AudioClip[] clipsUnicos = null)
        {
            puntoCadera = anclaCadera;
            puntoAsa = anclaAsa;
            puntoNudo = anclaNudo;
            grupoNudo = mallaNudo;
            grupoCarga = carga;
            grupoRemiendoExtra = remiendoExtra;
            clipsNudo = clipsDobles ?? Array.Empty<AudioClip>();
            clipsNudoUnTiron = clipsUnicos ?? Array.Empty<AudioClip>();
            baseNudoGuardada = false;
            GuardarBaseNudo();
            AplicarEstado(estado, notificar: false);
        }

        public void AplicarEstado(EstadoCestaRemendada nuevoEstado) => AplicarEstado(nuevoEstado, notificar: true);

        /// <summary>Cambia el estado visual de la cesta sin disparar eventos espontáneos de peso.</summary>
        public void AplicarEstadoSinNotificar(EstadoCestaRemendada nuevoEstado) => AplicarEstado(nuevoEstado, notificar: false);

        void AplicarEstado(EstadoCestaRemendada nuevoEstado, bool notificar)
        {
            EstadoCestaRemendada anterior = estado;
            estado = nuevoEstado;
            if (grupoCarga)
                grupoCarga.SetActive(estado == EstadoCestaRemendada.ConCarga);
            if (grupoRemiendoExtra)
                grupoRemiendoExtra.SetActive(estado == EstadoCestaRemendada.ConRemiendoExtra);
            if (notificar && anterior != nuevoEstado)
                AlCambiarEstado?.Invoke(anterior, nuevoEstado);
        }

        bool tironAplicado;

        /// <summary>
        /// Tensa y afloja el nudo con sus dos puntas desiguales durante uno o dos tirones cortos,
        /// desplazando también <see cref="PuntoNudo"/> para conservar el contacto real del pulgar.
        /// </summary>
        public void AplicarTiron(float tension)
        {
            GuardarBaseNudo();
            float nueva = Mathf.Clamp01(tension);
            if (tironAplicado && Mathf.Abs(nueva - tensionActual) < 0.0002f)
                return;
            tironAplicado = true;
            tensionActual = nueva;

            // Tirón corto hacia fuera-delante-arriba, en la dirección natural de apretar el lazo.
            Vector3 despLocal = new Vector3(-0.018f, 0.010f, 0.015f) * tensionActual;
            Quaternion giroLocal = Quaternion.Euler(tensionActual * 9f, -tensionActual * 13f, tensionActual * 8f);

            if (grupoNudo)
            {
                grupoNudo.localPosition = posBaseGrupoNudo + despLocal;
                grupoNudo.localRotation = rotBaseGrupoNudo * giroLocal;
            }
            if (puntoNudo)
            {
                if (puntoNudo.parent == grupoNudo)
                    puntoNudo.localPosition = posBasePuntoNudo;
                else
                    puntoNudo.localPosition = posBasePuntoNudo + despLocal;
            }
        }

        void Awake()
        {
            GuardarBaseNudo();
            AplicarEstado(estado, notificar: false);
            OrigenEstable.Fijar(gameObject);
        }

        void GuardarBaseNudo()
        {
            if (baseNudoGuardada) return;
            if (grupoNudo)
            {
                posBaseGrupoNudo = grupoNudo.localPosition;
                rotBaseGrupoNudo = grupoNudo.localRotation;
            }
            if (puntoNudo)
                posBasePuntoNudo = puntoNudo.localPosition;
            baseNudoGuardada = grupoNudo != null || puntoNudo != null;
        }
    }
}
