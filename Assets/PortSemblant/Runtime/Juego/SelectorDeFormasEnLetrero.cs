using System.Collections.Generic;
using PortSemblant.Datos;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Dibuja dos o tres formas pintadas a línea de tinta directamente sobre la cara del letrero
    /// cuando existen vínculos. Sin menús ni dianas sobre las tarjetas: solo el borde pintado responde al foco.
    /// </summary>
    public sealed class SelectorDeFormasEnLetrero : MonoBehaviour
    {
        public sealed class OpcionEnLetrero
        {
            public string IdForma;
            public Transform Raiz;
            public Vector3 PosicionMundo => Raiz ? Raiz.position : Vector3.zero;
            internal Material Material;
            internal Texture2D Textura;
            internal Vector3 EscalaBase;
        }

        static readonly int IdFoco = Shader.PropertyToID("_Foco");
        static readonly int IdElegida = Shader.PropertyToID("_Elegida");
        static readonly int IdDebil = Shader.PropertyToID("_Debil");
        static readonly int IdPulso = Shader.PropertyToID("_Pulso");

        readonly List<OpcionEnLetrero> opciones = new();
        Shader shaderForma;
        Transform contenedor;
        SignoEnEscena signoMostrado;
        bool estadoAplicado;
        string ultimoFoco;
        string ultimaPropuesta;
        bool ultimaFirmezaDebil;
        float ultimoPulso = -1f;

        public IReadOnlyList<OpcionEnLetrero> Opciones => opciones;
        public bool Visible => contenedor && contenedor.gameObject.activeSelf && opciones.Count > 0;

        void Awake() => shaderForma = Shader.Find("PortSemblant/FormaPintada");

        public void MostrarPara(SignoEnEscena signo)
        {
            if (!signo || !signo.Datos || signo.Datos.formas == null || signo.Datos.formas.Length == 0)
            {
                Ocultar();
                return;
            }

            if (signoMostrado == signo && Visible) return;

            Ocultar();
            signoMostrado = signo;
            if (!shaderForma) shaderForma = Shader.Find("PortSemblant/FormaPintada");

            var go = new GameObject("FormasPintadasEnLetrero");
            go.hideFlags = HideFlags.DontSave;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(signo.SoporteFormas, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.08f);
            go.transform.localRotation = Quaternion.identity;
            contenedor = go.transform;

            FormaDato[] formas = signo.Datos.formas;
            int n = Mathf.Min(formas.Length, 3);
            float paso = n == 2 ? 1.12f : 0.96f;
            float inicioX = -(n - 1) * paso * 0.5f;

            for (int i = 0; i < n; i++)
            {
                FormaDato f = formas[i];
                var placa = new GameObject("Forma_" + f.id);
                placa.hideFlags = HideFlags.DontSave;
                placa.layer = OclusionCamara.CapaIgnorarRayos;
                placa.transform.SetParent(contenedor, false);
                placa.transform.localPosition = new Vector3(inicioX + i * paso, 0f, 0f);
                // Giro de 180° en Y para que u=0 quede a la izquierda de la cámara mirando hacia el puesto.
                placa.transform.localRotation = Quaternion.Euler(0f, 180f, (i - (n - 1) * 0.5f) * 1.8f);
                Vector3 escalaBase = new(0.88f, 0.66f, 1f);
                placa.transform.localScale = escalaBase;

                Texture2D tex = DibujanteDeIconosDeTinta.Dibujar(f.icono);
                var mat = new Material(shaderForma) { hideFlags = HideFlags.DontSave };
                mat.mainTexture = tex;

                placa.AddComponent<MeshFilter>().sharedMesh = PuntoDeElemento.ObtenerCuadro();
                var mr = placa.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                opciones.Add(new OpcionEnLetrero
                {
                    IdForma = f.id,
                    Raiz = placa.transform,
                    Material = mat,
                    Textura = tex,
                    EscalaBase = escalaBase,
                });
            }
        }

        public void ActualizarEstado(string formaEnfocada, string formaPropuesta, bool firmezaDebil, float pulso = 0f)
        {
            if (estadoAplicado
                && string.Equals(formaEnfocada, ultimoFoco, System.StringComparison.Ordinal)
                && string.Equals(formaPropuesta, ultimaPropuesta, System.StringComparison.Ordinal)
                && firmezaDebil == ultimaFirmezaDebil
                && Mathf.Abs(pulso - ultimoPulso) < 1e-4f)
            {
                return;
            }
            estadoAplicado = true;
            ultimoFoco = formaEnfocada;
            ultimaPropuesta = formaPropuesta;
            ultimaFirmezaDebil = firmezaDebil;
            ultimoPulso = pulso;

            for (int i = 0; i < opciones.Count; i++)
            {
                OpcionEnLetrero op = opciones[i];
                if (!op.Raiz) continue;
                bool foco = op.IdForma == formaEnfocada;
                bool elegida = op.IdForma == formaPropuesta;

                float escala = elegida ? 1.16f : foco ? 1.09f : 0.96f;
                op.Raiz.localScale = op.EscalaBase * escala;
                Vector3 pos = op.Raiz.localPosition;
                pos.z = elegida ? 0.12f : foco ? 0.06f : 0f;
                op.Raiz.localPosition = pos;

                if (op.Material)
                {
                    op.Material.SetFloat(IdFoco, foco ? 1f : 0f);
                    op.Material.SetFloat(IdElegida, elegida ? 1f : 0f);
                    op.Material.SetFloat(IdDebil, elegida && firmezaDebil ? 1f : 0f);
                    op.Material.SetFloat(IdPulso, pulso);
                }
            }
        }

        public void Ocultar()
        {
            for (int i = 0; i < opciones.Count; i++)
            {
                if (opciones[i].Material) Destroy(opciones[i].Material);
                if (opciones[i].Textura) Destroy(opciones[i].Textura);
            }
            opciones.Clear();
            if (contenedor) Destroy(contenedor.gameObject);
            contenedor = null;
            signoMostrado = null;
            estadoAplicado = false;
        }

        void OnDestroy() => Ocultar();
    }
}
