using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Edicion.Mundos
{
    public static partial class ConstruirAzoteas
    {
        struct PuntoCaminoDef
        {
            public Vector3 PosMundo;
            public Vector3 NormalMundo;
        }

        /// <summary>
        /// Crea un <see cref="CaminoDeTinta"/> real con sus puntos orientados hacia fuera
        /// de la superficie, sus extremos firmes (<c>llegadaAbajo</c> y <c>llegadaArriba</c>),
        /// la veta oficial de <c>PortSemblant/VetaDeTinta</c> teñida con el pigmento de la azotea
        /// y charcos sutiles de pigmento y tinta en los arranques del suelo para guiar la mirada caminando.
        /// </summary>
        static (CaminoDeTinta camino, Transform llegadaAbajo, Transform llegadaArriba) CrearCaminoDeTinta(
            Transform padre,
            string idCamino,
            Vector3 posAbajoMundo,
            Vector3 dirHaciaParedMundo,
            Vector3 posArribaMundo,
            Vector3 dirHaciaInteriorMundo,
            PuntoCaminoDef[] puntosDef,
            float ancho,
            PaletaAzotea paleta)
        {
            Transform cont = MaterialesBase.Contenedor("CaminoDeTinta · " + idCamino, padre);
            cont.position = Vector3.zero;
            cont.rotation = Quaternion.identity;

            // Extremo inferior en suelo firme de la calle.
            Transform abajo = new GameObject("LlegadaAbajo").transform;
            abajo.SetParent(cont, false);
            abajo.position = posAbajoMundo;
            Vector3 fwdAbajo = new Vector3(dirHaciaParedMundo.x, 0f, dirHaciaParedMundo.z).normalized;
            abajo.rotation = fwdAbajo.sqrMagnitude > 0.01f ? Quaternion.LookRotation(fwdAbajo, Vector3.up) : Quaternion.identity;

            // Extremo superior en suelo firme y despejado de la azotea.
            Transform arriba = new GameObject("LlegadaArriba").transform;
            arriba.SetParent(cont, false);
            arriba.position = posArribaMundo;
            Vector3 fwdArriba = new Vector3(dirHaciaInteriorMundo.x, 0f, dirHaciaInteriorMundo.z).normalized;
            arriba.rotation = fwdArriba.sqrMagnitude > 0.01f ? Quaternion.LookRotation(fwdArriba, Vector3.up) : Quaternion.identity;

            // Puntos a lo largo de la superficie (forward mirando siempre hacia fuera de suelo/pared/cornisa).
            Transform grpPuntos = MaterialesBase.Contenedor("Puntos", cont);
            var puntos = new Transform[puntosDef.Length];
            for (int i = 0; i < puntosDef.Length; i++)
            {
                var pGo = new GameObject($"Punto_{i:00}");
                Transform pt = pGo.transform;
                pt.SetParent(grpPuntos, false);
                pt.position = puntosDef[i].PosMundo;

                Vector3 normal = puntosDef[i].NormalMundo.normalized;
                Vector3 upRef = Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.90f
                    ? (i == 0 ? fwdAbajo : fwdArriba)
                    : Vector3.up;
                if (upRef.sqrMagnitude < 0.01f) upRef = Vector3.forward;
                pt.rotation = Quaternion.LookRotation(normal, upRef);
                puntos[i] = pt;
            }

            // Monta el CaminoDeTinta real y tiñe su veta viva oficial con el color de la azotea.
            var camino = cont.gameObject.AddComponent<CaminoDeTinta>();
            camino.Configurar(idCamino, puntos, abajo, arriba, ancho);
            camino.FijarPigmento(paleta.Veta);

            // Charcos discretos de pigmento y tinta en suelo firme en ambos extremos (complementan la veta oficial sin Z-fighting).
            Material matOrillaTinta = MaterialPintado(
                $"Az_{paleta.Clave}_VetaTinta",
                valor: 0.14f,
                colorSrgb: Color.Lerp(new Color(0.10f, 0.14f, 0.24f), paleta.Secundario, 0.35f),
                fuerza: 0.85f);
            Material matNucleoPigmento = MaterialPintado(
                $"Az_{paleta.Clave}_VetaPigmento",
                valor: paleta.EsNoche ? 0.86f : 0.66f,
                colorSrgb: paleta.Veta,
                fuerza: 1.0f);

            CrearCharcoExtremo(cont, "Charco_Abajo", posAbajoMundo + fwdAbajo * 0.28f, fwdAbajo, matOrillaTinta, matNucleoPigmento);
            CrearCharcoExtremo(cont, "Charco_Arriba", posArribaMundo - fwdArriba * 0.26f, fwdArriba, matOrillaTinta, matNucleoPigmento);

            return (camino, abajo, arriba);
        }

        static void CrearCharcoExtremo(
            Transform padre, string nombre, Vector3 centroSuelo, Vector3 dir,
            Material matTinta, Material matPigmento)
        {
            Transform grp = MaterialesBase.Contenedor(nombre, padre);
            grp.position = new Vector3(centroSuelo.x, centroSuelo.y + 0.006f, centroSuelo.z);
            grp.rotation = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir, Vector3.up) : Quaternion.identity;

            Transform baseT = MaterialesBase.Pieza(PrimitiveType.Cylinder, "Orilla", grp,
                Vector3.zero, new Vector3(0.48f, 0.006f, 0.58f), matTinta, false);
            baseT.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform alma = MaterialesBase.Pieza(PrimitiveType.Cylinder, "Pigmento", grp,
                new Vector3(0.02f, 0.005f, 0.03f), new Vector3(0.30f, 0.006f, 0.38f), matPigmento, false);
            alma.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform gotaA = MaterialesBase.Pieza(PrimitiveType.Cylinder, "GotaA", grp,
                new Vector3(-0.18f, 0.004f, 0.28f), new Vector3(0.11f, 0.005f, 0.15f), matPigmento, false);
            gotaA.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Transform gotaB = MaterialesBase.Pieza(PrimitiveType.Cylinder, "GotaB", grp,
                new Vector3(0.17f, 0.004f, 0.36f), new Vector3(0.09f, 0.005f, 0.12f), matTinta, false);
            gotaB.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
