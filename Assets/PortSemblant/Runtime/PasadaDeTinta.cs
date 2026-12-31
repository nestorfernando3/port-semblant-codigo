using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace PortSemblant
{
    /// <summary>Dibuja el contorno de tinta sobre los opacos y el cielo, antes de los transparentes.</summary>
    [DisallowMultipleRendererFeature("Pasada de tinta")]
    public sealed class PasadaDeTinta : ScriptableRendererFeature
    {
        public const string PalabraResalte = "_PS_RESALTE";
        public const string PalabraTintaCorrida = "_PS_TINTA_CORRIDA";

        static readonly int IdHayResalteTinta = Shader.PropertyToID("_PSHayResalteTinta");
        static readonly int IdTieneTintaCorrida = Shader.PropertyToID("_PSTieneTintaCorrida");
        static readonly int IdEscalaUv = Shader.PropertyToID("_PSEscalaUv");
        static readonly Vector4 EscalaNormal = new(1f, 1f, 0f, 0f);
        static readonly Vector4 EscalaInvertidaY = new(1f, -1f, 0f, 1f);

        [SerializeField] Shader shader;

        Material material;
        Shader shaderMaterial;
        LocalKeyword kwResalte;
        LocalKeyword kwTintaCorrida;
        bool resalteActivo;
        bool tintaCorridaActiva;
        Pasada pasada;

        public Shader Shader { set => shader = value; }
        public bool ResalteActivo => resalteActivo;
        public bool TintaCorridaActiva => tintaCorridaActiva;

        public override void Create() =>
            pasada = new Pasada { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData datos)
        {
            if (!shader || datos.cameraData.cameraType is CameraType.Preview or CameraType.Reflection) return;
            if (!material || shaderMaterial != shader)
            {
                if (material) CoreUtils.Destroy(material);
                material = CoreUtils.CreateEngineMaterial(shader);
                shaderMaterial = shader;
                kwResalte = new LocalKeyword(shader, PalabraResalte);
                kwTintaCorrida = new LocalKeyword(shader, PalabraTintaCorrida);
                resalteActivo = false;
                tintaCorridaActiva = false;
                material.SetKeyword(kwResalte, false);
                material.SetKeyword(kwTintaCorrida, false);
                material.SetVector(IdEscalaUv, EscalaNormal);
            }

            bool resalte = Shader.GetGlobalFloat(IdHayResalteTinta) > 0.5f;
            if (resalte != resalteActivo)
            {
                material.SetKeyword(kwResalte, resalte);
                resalteActivo = resalte;
            }

            bool tintaCorrida = Shader.GetGlobalFloat(IdTieneTintaCorrida) > 0.5f;
            if (tintaCorrida != tintaCorridaActiva)
            {
                material.SetKeyword(kwTintaCorrida, tintaCorrida);
                tintaCorridaActiva = tintaCorrida;
            }

            pasada.Material = material;
            renderer.EnqueuePass(pasada);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(material);
            material = null;
            shaderMaterial = null;
            resalteActivo = false;
            tintaCorridaActiva = false;
        }

        sealed class Pasada : ScriptableRenderPass
        {
            sealed class Datos
            {
                public Material Material;
                public MaterialPropertyBlock Bloque;
                public TextureHandle Profundidad;
                public TextureHandle Destino;
            }

            public Material Material;
            MaterialPropertyBlock bloque;

            public Pasada() => ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);

            public override void RecordRenderGraph(RenderGraph grafo, ContextContainer marco)
            {
                var recursos = marco.Get<UniversalResourceData>();
                if (!Material || !recursos.cameraDepthTexture.IsValid() || !recursos.cameraNormalsTexture.IsValid()) return;

                bloque ??= new MaterialPropertyBlock();

                using var paso = grafo.AddRasterRenderPass<Datos>("Port-Semblant: tinta", out var datos);
                datos.Material = Material;
                datos.Bloque = bloque;
                datos.Profundidad = recursos.cameraDepthTexture;
                datos.Destino = recursos.activeColorTexture;
                paso.UseTexture(recursos.cameraDepthTexture);
                paso.UseTexture(recursos.cameraNormalsTexture);
                paso.SetRenderAttachment(recursos.activeColorTexture, 0);
                if (recursos.activeDepthTexture.IsValid() && !recursos.activeDepthTexture.Equals(recursos.cameraDepthTexture))
                    paso.SetRenderAttachmentDepth(recursos.activeDepthTexture, AccessFlags.Read);
                paso.SetRenderFunc(static (Datos d, RasterGraphContext c) =>
                {
                    // Al dibujar directo al backbuffer sin textura intermedia (HDR apagado + Auto), el origen UV
                    // de la profundidad difiere del destino y hay que voltear Y para alinear muestreo y rayos.
                    bool invertirY = c.GetTextureUVOrigin(in d.Profundidad) != c.GetTextureUVOrigin(in d.Destino);
                    d.Bloque.SetVector(IdEscalaUv, invertirY ? EscalaInvertidaY : EscalaNormal);
                    c.cmd.DrawProcedural(Matrix4x4.identity, d.Material, 0, MeshTopology.Triangles, 3, 1, d.Bloque);
                });
            }
        }
    }
}
