using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PortSemblant.Edicion.Mundos
{
    public static partial class ConstruirRecovecosMercado
    {
        // =========================================================================
        // LOS CINCO RECOVECOS DEL OESTE (15..18 OBJETOS AGRUPADOS A TRES ALTURAS)
        // =========================================================================

        static void PoblarRecovecoW1PezPintado(
            Transform oeste, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform w1 = MaterialesBase.Contenedor("Recoveco W1 · Pez pintado", oeste);

            // Suelo y cintura: caballete, modelo real en caja, 3 botes de pintura, paleta, tarro de pinceles, taburete, bastidores y trapo.
            Material matPezPintado = MaterialGrisallaPintado("Mat_Arte_PezPintado", "M1_Arte_pez_pintado", 0.94f, 0.08f, 0.45f, 3, 0, 2, false);
            CrearCaballeteConCuadro(w1, "CaballetePezPintado", new Vector3(-17.5f, 0f, 15.2f), -54f, 1.24f, 0.86f, matPezPintado, mr.Madera, mr.MaderaOsc);

            MaterialesBase.Caja("CajaModeloPez", w1, -18.8f, 0.28f, 14.1f, 0.78f, 0.56f, 0.62f, mr.Madera, true);
            FabricaDeModelos.Pescado(w1, "Pez_Vivo", new Vector3(-18.8f, 0.57f, 14.1f), 25f);
            CrearPaletaPintor(w1, new Vector3(-18.6f, 0.57f, 13.75f), 22f, mr);
            CrearBotePintura(w1, "BotePintura_1", new Vector3(-16.5f, 0f, 15.6f), mr.PiedraClara, mr.ManchaA, mr.MaderaOsc);
            CrearBotePintura(w1, "BotePintura_2", new Vector3(-16.9f, 0f, 15.85f), mr.Piedra, mr.ManchaB, mr.MaderaOsc);
            CrearBotePintura(w1, "BotePintura_3", new Vector3(-17.3f, 0f, 16.05f), mr.Barro, mr.Hoja, mr.MaderaOsc);
            CrearTaburete(w1, "TaburetePintor_W1", new Vector3(-15.5f, 0f, 12.7f), 12f, mr.Madera, mr.MaderaOsc, conColision: false);
            SinSombra(MaterialesBase.Caja("TrapoPinturaSuelo", w1, -17.0f, 0.02f, 14.2f, 0.44f, 0.03f, 0.34f, mr.Tela, false))
                .localRotation = Quaternion.Euler(0f, 34f, 0f);
            InstanciarPrefabOpcional("Assets/PortSemblant/Modelos/Mundo3/Prefabs/Pasaje_Trastienda_Bastidor.prefab",
                w1, new Vector3(-20.5f, 0f, 14.9f), 85f, "BastidoresApoyados_W1", conColision: false);
            if (prefJuego.TryGetValue("mercado_botella", out GameObject pBot))
                ConstruirMercadoEscondites.InstanciarPrefabAux(pBot, w1, new Vector3(-19.0f, 0.56f, 14.3f), 14f, "FrascoAceiteLinaza", conColision: false);

            // Pared y techo: 4 bocetos progresivos de peces clavados en el muro oeste (sin tapar la puerta de la casa) + estante + manchas + lámpara viva.
            float[] bzPeces = { 11.75f, 12.55f, 14.45f, 15.45f };
            for (int k = 1; k <= 4; k++)
            {
                Material matBoc = MaterialGrisallaPintado($"Mat_Arte_BocetoPez_{k}", $"M1_Arte_boceto_pez_{k}", 0.94f, 0.10f, 0.50f, 3, 0, k % 2 == 0 ? 2 : 1, false);
                float bz = bzPeces[k - 1];
                float by = 1.92f + (k % 2 == 0 ? 0.14f : -0.08f);
                CrearCuadroEnPared(w1, $"BocetoPezMuro_{k}", new Vector3(-21.14f, by, bz), 90f, 0.78f, 0.58f, matBoc, mr.Madera, giroZ: (k % 2 == 0 ? -3.5f : 3.0f), conMarco: false);
            }
            CrearEstanteConObjetos(w1, new Vector3(-20.95f, 1.18f, 15.15f), 90f, 1.55f, mr);
            CrearManchaPintura(w1, new Vector3(-21.12f, 0.82f, 12.3f), 90f, mr.ManchaA, 0.72f);
            CrearManchaPintura(w1, new Vector3(-17.8f, 1.62f, 16.98f), 0f, mr.ManchaB, 0.65f);
            anim.Lamparas.Add(CrearLamparaColgante(w1, "LamparaTaller_W1", new Vector3(-16.8f, 3.35f, 14.2f), mr));
        }

        static void PoblarRecovecoW2Palabra(
            Transform oeste, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform w2 = MaterialesBase.Contenedor("Recoveco W2 · Palabra", oeste);

            // Suelo y cintura: cajas asiento, mesa-caja con libreta y tintero, pila de tablillas, cesta, escalera, bastidores, botes.
            MaterialesBase.Caja("CajaAsientoA", w2, -18.0f, 0.24f, 20.6f, 0.64f, 0.48f, 0.56f, mr.Madera, false)
                .localRotation = Quaternion.Euler(0f, 16f, 0f);
            MaterialesBase.Caja("CajaAsientoB", w2, -16.1f, 0.24f, 19.9f, 0.64f, 0.48f, 0.56f, mr.MaderaOsc, false)
                .localRotation = Quaternion.Euler(0f, -22f, 0f);
            MaterialesBase.Caja("CajaMesaPalabra", w2, -17.1f, 0.24f, 21.3f, 0.68f, 0.48f, 0.54f, mr.Madera, false);
            CrearLibretaAbierta(w2, new Vector3(-17.15f, 0.49f, 21.3f), 14f, mr);
            CrearTinteroConPluma(w2, new Vector3(-16.88f, 0.49f, 21.42f), mr);
            for (int t = 0; t < 3; t++)
                SinSombra(MaterialesBase.Caja("TablillaSuelo_" + t, w2, -18.8f + t * 0.16f, 0.05f + t * 0.05f, 21.6f, 0.52f, 0.04f, 0.34f, mr.MaderaEst, false))
                    .localRotation = Quaternion.Euler(0f, -15f + t * 14f, 0f);

            CrearEscaleraDeMano(w2, "EscaleraCallejon", new Vector3(-20.65f, 0f, 21.5f), 90f, mr.Madera, mr.MaderaOsc);
            CrearBotePintura(w2, "BoteTiza_W2", new Vector3(-20.0f, 0f, 22.1f), mr.PiedraClara, mr.Base.Papel, mr.MaderaOsc);
            InstanciarPrefabOpcional("Assets/PortSemblant/Modelos/Mundo3/Prefabs/Pasaje_Trastienda_Bastidor.prefab",
                w2, new Vector3(-20.4f, 0f, 18.0f), 78f, "BastidoresApoyados_W2", conColision: false);
            FabricaDeModelos.CestaDeOficio(w2, new Vector3(-14.6f, 0f, 21.2f), 28f, mr.Base);

            // Pared y techo: 4 tablas con el MISMO pez rotulado con palabras distintas (todas visibles desde la entrada, sin tapar la puerta).
            var posTablas = new (Vector3 pos, float giroY, float giroZ)[]
            {
                (new(-21.14f, 1.96f, 18.65f),  90f, -2.5f),
                (new(-21.14f, 1.98f, 21.15f),  90f,  2.2f),
                (new(-16.85f, 1.96f, 23.12f), 180f, -2.0f),
                (new(-15.72f, 1.92f, 23.12f), 180f,  3.1f),
            };
            for (int k = 1; k <= 4; k++)
            {
                Material matTab = MaterialGrisallaPintado($"Mat_Arte_TablaPalabra_{k}", $"M1_Arte_tabla_palabra_{k}", 0.86f, 0.10f, 0.48f, 1, 0, 2, false);
                var pt = posTablas[k - 1];
                CrearCuadroEnPared(w2, $"TablaPalabra_{k}", pt.pos, pt.giroY, 0.90f, 0.58f, matTab, mr.MaderaOsc, pt.giroZ, conMarco: true);
            }

            // Cuerda de trapos propia arriba (sin chocar con los sentados) con movimiento de brisa + pájaro posado en la viga del tabique.
            CrearCuerdaTelasAnimada(w2, "TendederoAlto_W2", new Vector3(-20.6f, 2.95f, 18.4f), new Vector3(-13.8f, 2.95f, 19.1f), 4, mr.Tela, mr.Cuerda, anim);
            anim.Pajaros.Add(CrearPajaroPosado(w2, "PajaroTabique_W2", new Vector3(-14.15f, 2.60f, 23.2f), -145f, prefJuego, mr));
        }

        static void PoblarRecovecoW3Humo(
            Transform oeste, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform w3 = MaterialesBase.Contenedor("Recoveco W3 · Cocina de atrás", oeste);

            // Suelo y cintura: fogón, pila de leña, cubo agua, saco de arroz, ollas, cucharón, sartén, botellas, tabla de cortar.
            Vector3 posFogon = new(-14.6f, 0f, 27.6f);
            CrearCocinaTrasera(w3, posFogon, mr.Piedra, mr.PiedraClara, mr.Hierro, mr.MaderaOsc, prefJuego.GetValueOrDefault("mercado_olla"));
            CrearPilaDeLena(w3, new Vector3(-14.8f, 0f, 28.6f), 14f, mr.MaderaOsc, mr.Madera);
            InstanciarPrefabOpcional("Assets/PortSemblant/Modelos/Mundo2/Prefabs/Almacen_SacoCafe.prefab",
                w3, new Vector3(-16.1f, 0f, 28.6f), 24f, "SacoArrozCocina", conColision: false, escala: 0.34f);
            FabricaDeModelos.Cajas(w3, new Vector3(-17.4f, 0f, 28.8f), 10f);
            if (prefJuego.TryGetValue("mercado_balde", out GameObject pBalde))
                ConstruirMercadoEscondites.InstanciarPrefabAux(pBalde, w3, new Vector3(-15.6f, 0f, 28.1f), 18f, "CuboAguaCocina", conColision: false);
            if (prefJuego.TryGetValue("mercado_sarten", out GameObject pSar))
                ConstruirMercadoEscondites.InstanciarPrefabAux(pSar, w3, new Vector3(-17.4f, 0.85f, 28.7f), -35f, "SartenCocina", conColision: false);
            if (prefJuego.TryGetValue("mercado_botella", out GameObject pBot))
            {
                ConstruirMercadoEscondites.InstanciarPrefabAux(pBot, w3, new Vector3(-17.1f, 0.85f, 28.9f), 10f, "BotellaAceiteA", conColision: false);
                ConstruirMercadoEscondites.InstanciarPrefabAux(pBot, w3, new Vector3(-17.28f, 0.85f, 28.85f), -42f, "BotellaAceiteB", conColision: false);
            }
            if (prefJuego.TryGetValue("mercado_olla", out GameObject pOlla))
                ConstruirMercadoEscondites.InstanciarPrefabAux(pOlla, w3, new Vector3(-17.6f, 0.85f, 28.9f), 55f, "OllaExtraCocina", conColision: false);

            // Pared y techo: doble columna de humo real (chimenea + olla del arroz), ropa tiznada colgando, estante de especias y cartel ahumado.
            anim.OrigenHumoChimenea = posFogon + new Vector3(0.0f, 3.35f, 0.28f);
            anim.OrigenHumoOlla = posFogon + new Vector3(-0.02f, 1.18f, -0.36f);
            Material matHumo = FabricaDeModelos.MaterialModelo("Modelo_Humo") ?? mr.Base.Papel;
            for (int i = 0; i < 6; i++)
            {
                Transform nube = SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "HumoChimenea_" + i, w3,
                    anim.OrigenHumoChimenea + Vector3.up * (i * 0.48f), Vector3.one * 0.45f, matHumo, false));
                anim.HumosChimenea.Add(nube);
            }
            for (int i = 0; i < 5; i++)
            {
                Transform vapor = SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "HumoOllaArroz_" + i, w3,
                    anim.OrigenHumoOlla + Vector3.up * (i * 0.34f), Vector3.one * 0.22f, matHumo, false));
                anim.HumosOlla.Add(vapor);
            }

            // Ropa tiznada de hollín colgada en el callejón de W3 (oscurecida abajo) moviéndose con el aire caliente.
            CrearCuerdaRopaTiznada(w3, new Vector3(-20.8f, 2.75f, 26.8f), new Vector3(-15.4f, 2.75f, 26.3f), mr, anim);
            CrearEstanteConObjetos(w3, new Vector3(-20.95f, 1.55f, 28.45f), 90f, 1.55f, mr);
            CrearCartelRasgado(w3, new Vector3(-21.13f, 2.15f, 25.35f), 90f, 0.65f, 0.82f, mr.CartelRasgado, 4f);
            CrearManchaPintura(w3, new Vector3(-16.8f, 1.80f, 29.58f), 0f, mr.Hierro, 0.85f);
        }

        static void PoblarRecovecoW4Plano(
            Transform oeste, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform w4 = MaterialesBase.Contenedor("Recoveco W4 · Plano del mercado", oeste);

            // Pared: plano enorme del mercado + 2 croquis de arquitectura clavados a los lados + estante alto con rollos + lámpara viva.
            Material matPlano = MaterialGrisallaPintado("Mat_Arte_PlanoMercado", "M1_Arte_plano_mercado", 0.94f, 0.08f, 0.50f, 3, 0, 2, false);
            Transform marcoPlano = MaterialesBase.Contenedor("PlanoEnormeEnMuro", w4);
            marcoPlano.SetPositionAndRotation(new Vector3(-20.96f, 2.02f, 33.2f), Quaternion.Euler(0f, 90f, 0f));
            SinSombra(MaterialesBase.Caja("BastidorPlano", marcoPlano, 0f, 0f, -0.04f, 3.16f, 2.18f, 0.08f, mr.MaderaOsc, false));
            Transform quadPlano = SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "DibujoPlanoMercado", marcoPlano,
                new Vector3(0f, 0f, 0.02f), new Vector3(2.96f, 2.00f, 1f), matPlano, false));
            quadPlano.localRotation = Quaternion.Euler(0f, 180f, 0f);

            Material matArco = MaterialGrisallaPintado("Mat_Arte_CroquisArco", "M1_Arte_croquis_arco", 0.94f, 0.08f, 0.48f, 3, 0, 1, false);
            Material matMuelle = MaterialGrisallaPintado("Mat_Arte_CroquisMuelle", "M1_Arte_croquis_muelle", 0.94f, 0.08f, 0.48f, 3, 0, 1, false);
            CrearCuadroEnPared(w4, "CroquisArco_W4", new Vector3(-21.13f, 1.92f, 31.05f), 90f, 0.92f, 0.68f, matArco, mr.Madera, -3f, conMarco: false);
            CrearCuadroEnPared(w4, "CroquisMuelle_W4", new Vector3(-17.8f, 1.85f, 30.02f), 0f, 0.98f, 0.72f, matMuelle, mr.Madera, 2.5f, conMarco: false);

            // Mesa y cintura: mesa larga, MAQUETA DEL MERCADO DE HIERRO a escala real encima, regla T, escuadra, rollos y tintero.
            MaterialesBase.Caja("MesaPlanos", w4, -20.0f, 0.40f, 33.2f, 1.15f, 0.80f, 2.35f, mr.Madera, true);
            CrearMaquetaMercado(w4, new Vector3(-19.95f, 0.80f, 33.28f), 0f, mr);

            // Regla T y escuadra de madera apoyadas junto a la maqueta
            SinSombra(MaterialesBase.Caja("ReglaT_Hoja", w4, -19.85f, 0.82f, 32.35f, 0.08f, 0.02f, 0.82f, mr.MaderaOsc, false))
                .localRotation = Quaternion.Euler(0f, 18f, 0f);
            SinSombra(MaterialesBase.Caja("ReglaT_Cabeza", w4, -19.96f, 0.82f, 31.98f, 0.34f, 0.025f, 0.07f, mr.MaderaOsc, false))
                .localRotation = Quaternion.Euler(0f, 18f, 0f);
            SinSombra(MaterialesBase.Caja("EscuadraA", w4, -19.65f, 0.82f, 34.05f, 0.36f, 0.02f, 0.05f, mr.Base.Papel, false));
            SinSombra(MaterialesBase.Caja("EscuadraB", w4, -19.81f, 0.82f, 34.18f, 0.05f, 0.02f, 0.30f, mr.Base.Papel, false));
            CrearTinteroConPluma(w4, new Vector3(-19.62f, 0.81f, 32.80f), mr);

            for (int r = 0; r < 4; r++)
            {
                Transform tubo = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "RolloPlano_" + r, w4,
                    new Vector3(-20.22f + r * 0.11f, 0.85f, 32.35f + r * 0.20f), new Vector3(0.085f, 0.38f, 0.085f), mr.Base.Papel, false));
                tubo.localRotation = Quaternion.Euler(88f, 15f * r - 12f, 0f);
            }

            // Suelo: cesto vertical de planos enrollados, taburete de arquitecto y cajas con tubos.
            CrearCestoDeRollos(w4, new Vector3(-20.2f, 0f, 34.75f), mr);
            CrearTaburete(w4, "TabureteArquitecto_W4", new Vector3(-18.75f, 0f, 31.75f), -18f, mr.Madera, mr.MaderaOsc, conColision: false);
            CrearEstanteConRollos(w4, new Vector3(-20.92f, 3.28f, 33.2f), 90f, 2.8f, mr);
            anim.Lamparas.Add(CrearLamparaColgante(w4, "LamparaTaller_W4", new Vector3(-19.3f, 3.40f, 33.2f), mr));
            // Hoja de plano colgada en esquina del tabique ondeando levemente
            anim.Telas.Add(CrearHojaColganteAnimada(w4, "PlanoColgadoViento_W4", new Vector3(-16.1f, 2.20f, 35.82f), 0f, 0.56f, 0.72f, matMuelle));
        }

        static void PoblarRecovecoW5Retrato(
            Transform oeste, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform w5 = MaterialesBase.Contenedor("Recoveco W5 · Retrato de la abuela", oeste);

            // Suelo y cintura: silla con retrato principal, taburete donde se sienta A, caballete con estudio de la mano, caja de marcos, álbum.
            Material matRetrato = MaterialGrisallaPintado("Mat_Arte_RetratoAbuela", "M1_Arte_retrato_abuela", 0.94f, 0.10f, 0.56f, 3, 0, 1, false);
            Transform sillaRet = CrearSillaMadera(w5, "SillaDelRetrato", new Vector3(-18.4f, 0f, 40.7f), -52f, mr.Madera, mr.MaderaOsc);
            Transform cuadroRet = MaterialesBase.Contenedor("FotoAbuelaEnmarcada", sillaRet);
            cuadroRet.localPosition = new Vector3(0f, 0.84f, -0.04f);
            cuadroRet.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            SinSombra(MaterialesBase.Caja("MarcoFotoAbuela", cuadroRet, 0f, 0f, 0.03f, 0.62f, 0.74f, 0.05f, mr.MaderaOsc, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "LienzoFotoAbuela", cuadroRet,
                new Vector3(0f, 0f, -0.005f), new Vector3(0.52f, 0.64f, 1f), matRetrato, false)).localRotation = Quaternion.identity;

            CrearTaburete(w5, "TabureteAbuela_W5", new Vector3(-16.85f, 0f, 39.45f), 25f, mr.Madera, mr.MaderaOsc, conColision: false);
            Material matManoEst = MaterialGrisallaPintado("Mat_Arte_RetratoV4", "M1_Arte_retrato_v4", 0.94f, 0.08f, 0.46f, 3, 0, 2, false);
            CrearCaballeteConCuadro(w5, "CaballeteEstudioMano_W5", new Vector3(-20.0f, 0f, 41.7f), -42f, 0.76f, 0.94f, matManoEst, mr.Madera, mr.MaderaOsc);

            // Caja de marcos vacíos apoyados + álbum abierto en caja baja + bote de pintura
            MaterialesBase.Caja("CajaMarcos_W5", w5, -19.8f, 0.24f, 39.8f, 0.78f, 0.48f, 0.60f, mr.MaderaOsc, false);
            CrearLibretaAbierta(w5, new Vector3(-19.8f, 0.49f, 39.8f), -22f, mr);
            CrearMarcoVacioApoyado(w5, new Vector3(-20.4f, 0f, 39.0f), 78f, 0.56f, 0.70f, mr.Madera);
            CrearBotePintura(w5, "BotePintura_W5", new Vector3(-19.3f, 0f, 41.4f), mr.PiedraClara, mr.ManchaA, mr.MaderaOsc);

            // Pared y techo: 3 retratos DISTINTOS de la misma persona en el muro oeste y norte (sin tapar la puerta) + tendedero + GATO vivo!
            var retMuro = new (string nombre, string tex, Vector3 pos, float giroY, float w, float h, float gz)[]
            {
                ("RetratoPerfil_W5",  "M1_Arte_retrato_v1", new(-21.14f, 1.98f, 38.65f),  90f, 0.66f, 0.82f, -3.0f),
                ("RetratoAguada_W5",  "M1_Arte_retrato_v2", new(-19.55f, 2.02f, 43.14f), 180f, 0.72f, 0.90f,  2.4f),
                ("RetratoOvalo_W5",   "M1_Arte_retrato_v3", new(-18.05f, 2.05f, 43.14f), 180f, 0.66f, 0.84f, -2.2f),
            };
            for (int i = 0; i < retMuro.Length; i++)
            {
                var r = retMuro[i];
                Material mat = MaterialGrisallaPintado("Mat_Arte_" + r.nombre, r.tex, 0.93f, 0.10f, 0.50f, 3, 0, i % 2, false);
                CrearCuadroEnPared(w5, r.nombre, r.pos, r.giroY, r.w, r.h, mat, i == 2 ? mr.Hierro : mr.MaderaOsc, r.gz, conMarco: true);
            }

            // Tendedero alto de telas al viento + Gato vivo posado en la caja del rincón norte!
            CrearCuerdaTelasAnimada(w5, "TendederoAlto_W5", new Vector3(-20.7f, 2.95f, 38.0f), new Vector3(-13.8f, 2.95f, 38.4f), 4, mr.TelaToldo, mr.Cuerda, anim);
            MaterialesBase.Caja("PedestalGato_W5", w5, -16.1f, 0.40f, 42.65f, 0.72f, 0.80f, 0.62f, mr.Madera, false);
            anim.Gatos.Add(CrearGatoVivo(w5, "GatoRecoveco_W5", new Vector3(-16.1f, 0.80f, 42.65f), 165f, prefJuego, mr));
        }

        // =========================================================================
        // LOS CINCO RECOVECOS DEL ESTE (15..18 OBJETOS AGRUPADOS A TRES ALTURAS)
        // =========================================================================

        static void PoblarRecovecoE1Gusto(
            Transform este, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform e1 = MaterialesBase.Contenedor("Recoveco E1 · Gusto y calendario", este);

            // Pared principal (panel galería): 2 cuadros originales + 3 cuadros más (caros minimalistas y baratos populares) juntos!
            Material matFino1 = MaterialGrisallaPintado("Mat_Arte_CuadroFino", "M1_Arte_cuadro_fino", 0.95f, 0.12f, 0.62f, 3, 0, 1, false);
            Material matCal = MaterialGrisallaPintado("Mat_Arte_Calendario", "M1_Arte_calendario_paisaje", 0.93f, 0.10f, 0.44f, 3, 0, 2, false);
            Material matFino2 = MaterialGrisallaPintado("Mat_Arte_Fino2", "M1_Arte_fino_2", 0.96f, 0.10f, 0.56f, 3, 0, 1, false);
            Material matMarina = MaterialGrisallaPintado("Mat_Arte_BaratoMarina", "M1_Arte_barato_marina", 0.92f, 0.10f, 0.44f, 3, 0, 0, false);
            Material matFrutas = MaterialGrisallaPintado("Mat_Arte_BaratoFrutas", "M1_Arte_barato_frutas", 0.92f, 0.10f, 0.44f, 3, 0, 2, false);

            Transform panelGusto = MaterialesBase.Contenedor("PanelDosCuadros", e1);
            panelGusto.SetPositionAndRotation(new Vector3(13.25f, 0f, 15.2f), Quaternion.Euler(0f, -90f, 0f));
            MaterialesBase.Caja("TablonSoporteGusto", panelGusto, 0f, 1.48f, 0.06f, 3.45f, 2.56f, 0.12f, mr.MaderaOsc, true);

            // Fila mixta de cuadros caros (marcos gruesos sobrios) y populares (alegres, colgando de clavos):
            CrearCuadroLocal(panelGusto, "CuadroFino_1", -1.16f, 1.78f, 0.74f, 0.92f, matFino1, mr.Hierro, marcoGrueso: true, 0f);
            CrearCuadroLocal(panelGusto, "CalendarioPaisaje", -0.32f, 1.76f, 0.66f, 0.84f, matCal, mr.Base.Papel, marcoGrueso: false, -2.5f);
            CrearCuadroLocal(panelGusto, "CuadroFino_2", 0.48f, 1.94f, 0.54f, 0.68f, matFino2, mr.Hierro, marcoGrueso: true, 0f);
            CrearCuadroLocal(panelGusto, "CuadroBaratoMarina", 1.24f, 1.80f, 0.68f, 0.84f, matMarina, mr.Madera, marcoGrueso: false, 3.2f);
            CrearCuadroLocal(panelGusto, "CuadroBaratoFrutas", 0.48f, 1.12f, 0.54f, 0.66f, matFrutas, mr.Madera, marcoGrueso: false, -3.0f);

            // Suelo y cintura: 2 sillas para mirar cuadros (una ocupada por B, una libre), taburete, pedestal con catálogo, marcos apoyados, red.
            CrearSillaMadera(e1, "SillaGaleria_B", new Vector3(16.25f, 0f, 16.05f), 84f, mr.Madera, mr.MaderaOsc, conColision: false);
            CrearSillaMadera(e1, "SillaGaleria_Libre", new Vector3(16.65f, 0f, 13.75f), 112f, mr.Madera, mr.MaderaOsc, conColision: false);
            CrearTaburete(e1, "TabureteGaleria_E1", new Vector3(14.15f, 0f, 13.65f), 18f, mr.Madera, mr.MaderaOsc, conColision: false);
            MaterialesBase.Caja("PedestalCatalogo_E1", e1, 14.35f, 0.42f, 16.45f, 0.48f, 0.84f, 0.48f, mr.PiedraClara, false);
            CrearLibretaAbierta(e1, new Vector3(14.35f, 0.85f, 16.45f), 85f, mr);
            CrearMarcoVacioApoyado(e1, new Vector3(13.65f, 0f, 16.65f), -68f, 0.62f, 0.78f, mr.Hierro);
            FabricaDeModelos.Red(e1, new Vector3(19.6f, 0f, 15.2f), -135f);
            FabricaDeModelos.CestaDeOficio(e1, new Vector3(18.6f, 0f, 15.8f), -40f, mr.Base);

            // Techo y movimiento vivo: lámpara en brazo de hierro sobre el panel de cuadros + gaviota posada en el bolardo mirando el agua!
            anim.Lamparas.Add(CrearLamparaEnBrazo(e1, "LamparaGaleria_E1", new Vector3(13.28f, 2.95f, 15.2f), 1.15f, mr));
            anim.Pajaros.Add(CrearPajaroPosado(e1, "GaviotaBolardo_E1", new Vector3(20.65f, 0.68f, 13.4f), -110f, prefJuego, mr));
        }

        static void PoblarRecovecoE2Original(
            Transform este, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform e2 = MaterialesBase.Contenedor("Recoveco E2 · Seis jarrones y barca", este);

            Mesh mallaJarron = MallasRecovecosMercado.JarronTorneado();
            Mesh mallaMedio = MallasRecovecosMercado.JarronMedioHacer();
            Mesh mallaRoto = MallasRecovecosMercado.JarronRoto();
            Mesh mallaMolde = MallasRecovecosMercado.MoldeMitad();
            Mesh mallaBarca = MallasRecovecosMercado.BarcaVolcada();

            // Mesa alargada con los 6 jarrones idénticos y sus 6 papelitos de «original».
            MaterialesBase.Caja("BancoJarrones", e2, 16.95f, 0.34f, 20.4f, 0.76f, 0.68f, 3.30f, mr.Madera, true);
            for (int j = 0; j < 6; j++)
            {
                float jz = 19.05f + j * 0.54f;
                MaterialesBase.Malla("JarronIdentico_" + j, e2, mallaJarron,
                    new Vector3(16.95f, 0.68f, jz), 0f, Vector3.one * 0.85f, mr.Barro);
                Transform pap = SinSombra(MaterialesBase.Caja("PapelOriginal_" + j, e2, 16.64f, 0.76f, jz + 0.05f, 0.02f, 0.14f, 0.12f, mr.Base.Papel, false));
                pap.localRotation = Quaternion.Euler(0f, 12f, 18f);
                if (j % 2 == 0) anim.Telas.Add(pap);
            }

            // Mesa baja de taller alfarero con 2 jarrones a medio hacer + 2 mitades de molde abiertas + pila de papelitos.
            MaterialesBase.Caja("BancoAlfarero_E2", e2, 13.75f, 0.34f, 20.2f, 0.86f, 0.68f, 1.95f, mr.MaderaOsc, false);
            SinSombra(MaterialesBase.Malla("JarronMedio_1", e2, mallaMedio, new Vector3(13.75f, 0.68f, 19.65f), 15f, Vector3.one * 0.86f, mr.PiedraClara));
            SinSombra(MaterialesBase.Malla("JarronMedio_2", e2, mallaMedio, new Vector3(13.85f, 0.68f, 20.22f), -32f, Vector3.one * 0.74f, mr.Barro));
            SinSombra(MaterialesBase.Malla("MoldeYeso_1", e2, mallaMolde, new Vector3(13.68f, 0.68f, 20.78f), 38f, Vector3.one * 0.82f, mr.Base.Papel));
            SinSombra(MaterialesBase.Malla("MoldeYeso_2", e2, mallaMolde, new Vector3(13.92f, 0.68f, 20.92f), -132f, Vector3.one * 0.82f, mr.Base.Papel));

            // Jarrón ROTO en el suelo junto al banco + 5 añicos de barro esparcidos (justo donde se agacha A!).
            Transform roto = SinSombra(MaterialesBase.Malla("JarronRoto_E2", e2, mallaRoto, new Vector3(16.10f, 0.18f, 19.25f), 0f, Vector3.one * 0.84f, mr.Barro));
            roto.localRotation = Quaternion.Euler(76f, 34f, 12f);
            Vector3[] anicos = { new(15.85f, 0.03f, 19.05f), new(16.28f, 0.03f, 18.92f), new(15.96f, 0.03f, 19.52f), new(16.36f, 0.03f, 19.45f), new(15.72f, 0.03f, 19.32f) };
            for (int a = 0; a < anicos.Length; a++)
                SinSombra(MaterialesBase.Caja("AnicoBarro_" + a, e2, anicos[a].x, anicos[a].y, anicos[a].z, 0.14f, 0.035f, 0.11f, mr.Barro, false))
                    .localRotation = Quaternion.Euler(10f * a, 38f * a, -8f);

            // Suelo: barca volcada, saco de arcilla, cubo de agua, estante en el tabique norte con 3 jarrones secando.
            Transform barcaGo = MaterialesBase.Contenedor("BarcaVolcadaOrilla", e2);
            barcaGo.SetPositionAndRotation(new Vector3(19.70f, 0f, 19.3f), Quaternion.Euler(0f, -14f, 0f));
            MaterialesBase.Malla("CascoBarca", barcaGo, mallaBarca, Vector3.zero, 0f, Vector3.one, mr.Madera);
            SinSombra(MaterialesBase.Caja("QuillaBarca", barcaGo, 0f, 0.67f, 0f, 0.08f, 0.08f, 2.75f, mr.MaderaOsc, false));
            var colBarca = barcaGo.gameObject.AddComponent<BoxCollider>();
            colBarca.center = new Vector3(0f, 0.35f, 0f);
            colBarca.size = new Vector3(1.50f, 0.70f, 3.20f);

            InstanciarPrefabOpcional("Assets/PortSemblant/Modelos/Mundo2/Prefabs/Almacen_SacoCafe.prefab",
                e2, new Vector3(13.65f, 0f, 21.65f), -35f, "SacoArcilla_E2", conColision: false, escala: 0.34f);
            if (prefJuego.TryGetValue("mercado_balde", out GameObject pBalde))
                ConstruirMercadoEscondites.InstanciarPrefabAux(pBalde, e2, new Vector3(14.35f, 0f, 18.85f), 22f, "CuboAguaAlfarero_E2", conColision: false);

            // Estante alto con 3 jarrones en secado sobre el tabique norte de E2 + boya flotando en el agua al este!
            Transform estE2 = MaterialesBase.Contenedor("EstanteJarrones_E2", e2);
            estE2.SetPositionAndRotation(new Vector3(15.2f, 1.50f, 22.92f), Quaternion.identity);
            SinSombra(MaterialesBase.Caja("TablaEstante", estE2, 0f, 0f, 0f, 2.2f, 0.07f, 0.36f, mr.Madera, false));
            for (int s = 0; s < 3; s++)
                SinSombra(MaterialesBase.Malla("JarronSecado_" + s, estE2, s == 1 ? mallaMedio : mallaJarron,
                    new Vector3(-0.72f + s * 0.72f, 0.04f, 0f), s * 25f, Vector3.one * 0.62f, mr.PiedraClara));

            anim.FlotantesAgua.Add(CrearFlotanteAgua(e2, "BoyaFlotante_E2", new Vector3(22.4f, -0.92f, 20.6f), mr));
        }

        static void PoblarRecovecoE3Gesto(
            Transform este, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform e3 = MaterialesBase.Contenedor("Recoveco E3 · Muelle corto y dos sillas", este);

            // Muelle corto sobre el agua + 2 sillas (donde se sientan A y B gesticulando!) + pila de hielo.
            MaterialesBase.Caja("MuelleCortoExt", e3, 22.6f, -0.05f, 27.9f, 3.2f, 0.14f, 3.6f, mr.Madera, false);
            FabricaDeModelos.Pilote(e3, new Vector3(23.9f, -2.55f, 26.3f), 14f);
            FabricaDeModelos.Pilote(e3, new Vector3(23.9f, -2.55f, 29.5f), -22f);
            CrearSillaMadera(e3, "SillaMuelleA", new Vector3(19.35f, 0f, 27.10f), -64f, mr.Madera, mr.MaderaOsc, conColision: false);
            CrearSillaMadera(e3, "SillaMuelleB", new Vector3(19.35f, 0f, 28.70f), -116f, mr.Madera, mr.MaderaOsc, conColision: false);
            FabricaDeModelos.PilaDeHielo(e3, new Vector3(14.1f, 0f, 26.2f), 18f, mr.Base);

            // Bastidor con RED A MEDIO TEJER, taburete, bobinas de cuerda, flotadores de corcho, cesta y cubo de brea.
            Transform bastRed = MaterialesBase.Contenedor("BastidorRedMedioTejer_E3", e3);
            bastRed.SetPositionAndRotation(new Vector3(17.1f, 0f, 29.35f), Quaternion.Euler(0f, 18f, 0f));
            SinSombra(MaterialesBase.Caja("PosteRedI", bastRed, -0.95f, 0.95f, 0f, 0.08f, 1.90f, 0.08f, mr.MaderaOsc, false));
            SinSombra(MaterialesBase.Caja("PosteRedD", bastRed, 0.95f, 0.95f, 0f, 0.08f, 1.90f, 0.08f, mr.MaderaOsc, false));
            SinSombra(MaterialesBase.Caja("BarraRedSup", bastRed, 0f, 1.85f, 0f, 2.04f, 0.07f, 0.07f, mr.Madera, false));
            // Mitad superior tejida con cuadrícula de cuerdas y mitad inferior suelta a medio hacer
            for (int rx = -4; rx <= 4; rx++)
                SinSombra(MaterialesBase.Caja("HiloV_" + rx, bastRed, rx * 0.20f, 1.32f, 0f, 0.02f, 1.02f, 0.02f, mr.Cuerda, false));
            for (int ry = 0; ry < 4; ry++)
                SinSombra(MaterialesBase.Caja("HiloH_" + ry, bastRed, 0f, 1.72f - ry * 0.22f, 0f, 1.78f, 0.02f, 0.02f, mr.Cuerda, false));
            FabricaDeModelos.Red(e3, new Vector3(18.6f, 0f, 25.2f), -42f);

            CrearTaburete(e3, "TabureteRed_E3", new Vector3(18.2f, 0f, 26.15f), 25f, mr.Madera, mr.MaderaOsc, conColision: false);
            FabricaDeModelos.RolloDeSoga(e3, new Vector3(18.2f, 0.48f, 26.15f), 14f, mr.Base);
            FabricaDeModelos.RolloDeSoga(e3, new Vector3(17.5f, 0f, 28.95f), -32f, mr.Base);
            FabricaDeModelos.CestaDeOficio(e3, new Vector3(14.3f, 0f, 24.4f), -18f, mr.Base);
            if (prefJuego.TryGetValue("mercado_balde", out GameObject pBalde))
                ConstruirMercadoEscondites.InstanciarPrefabAux(pBalde, e3, new Vector3(19.8f, 0f, 29.3f), -14f, "CuboBrea_E3", conColision: false);
            for (int c = 0; c < 4; c++)
                SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "FlotadorCorcho_" + c, e3,
                    new Vector3(17.4f + c * 0.16f, 0.07f, 29.65f), new Vector3(0.11f, 0.07f, 0.11f), mr.Barro, false));

            // Pared y techo: SILUETAS DE MANOS RECORTADAS (colgadas girando en cuerda + clavadas en tabique) + boya en el agua!
            Material[] matsMano =
            {
                MaterialGrisallaPintado("Mat_Arte_Mano1", "M1_Arte_mano_1", 0.94f, 0.08f, 0.44f, 3, 0, 0, false),
                MaterialGrisallaPintado("Mat_Arte_Mano2", "M1_Arte_mano_2", 0.94f, 0.08f, 0.44f, 3, 0, 1, false),
                MaterialGrisallaPintado("Mat_Arte_Mano3", "M1_Arte_mano_3", 0.94f, 0.08f, 0.44f, 3, 0, 2, false),
            };
            CrearCuadroEnPared(e3, "ManoRecortadaMuro_1", new Vector3(15.6f, 1.88f, 23.42f), 0f, 0.56f, 0.56f, matsMano[0], mr.Madera, -6f, conMarco: false);
            CrearCuadroEnPared(e3, "ManoRecortadaMuro_2", new Vector3(16.45f, 1.94f, 23.42f), 0f, 0.54f, 0.54f, matsMano[1], mr.Madera, 5f, conMarco: false);
            CrearCuerdaManosRecortadas(e3, new Vector3(16.2f, 2.38f, 29.55f), new Vector3(20.4f, 2.38f, 29.45f), matsMano, mr.Cuerda, mr.MaderaOsc, anim);
            anim.FlotantesAgua.Add(CrearFlotanteAgua(e3, "BoyaFlotante_E3", new Vector3(23.8f, -0.92f, 27.9f), mr));
        }

        static void PoblarRecovecoE4Firma(
            Transform este, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform e4 = MaterialesBase.Contenedor("Recoveco E4 · Carta sin firma", este);

            // Suelo y cintura: barril con la carta abierta sin firma, mesa estrecha de escriba, 3 tinteros con plumas, sobres, cesta de papeles arrugados, silla.
            Material matCarta = MaterialGrisallaPintado("Mat_Arte_CartaSinFirma", "M1_Arte_carta_sin_firma", 0.96f, 0.08f, 0.54f, 3, 0, 1, false);
            Vector3 posBarrilCarta = new(17.85f, 0f, 32.1f);
            if (prefJuego.TryGetValue("mercado_barril", out GameObject pBar))
                ConstruirMercadoEscondites.InstanciarPrefabAux(pBar, e4, posBarrilCarta, 24f, "BarrilDeLaCarta", conColision: true, colTam: new Vector3(0.76f, 1.0f, 0.76f));
            else
                MaterialesBase.Pieza(PrimitiveType.Cylinder, "BarrilDeLaCarta", e4, posBarrilCarta + Vector3.up * 0.5f, new Vector3(0.72f, 0.50f, 0.72f), mr.MaderaOsc, true);

            SinSombra(MaterialesBase.Caja("ApoioCarta", e4, posBarrilCarta.x, 1.04f, posBarrilCarta.z, 0.58f, 0.04f, 0.68f, mr.Madera, false))
                .localRotation = Quaternion.Euler(14f, -38f, 0f);
            Transform carta = SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "CartaAbiertaSinFirma", e4,
                posBarrilCarta + new Vector3(-0.02f, 1.08f, -0.02f), new Vector3(0.54f, 0.64f, 1f), matCarta, false));
            carta.localRotation = Quaternion.Euler(76f, -38f, 0f);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "PiedraPisapapeles", e4, posBarrilCarta + new Vector3(0.14f, 1.12f, 0.14f), new Vector3(0.09f, 0.06f, 0.08f), mr.Piedra, false));

            // Mesa estrecha de escriba junto al muro este/sur con 3 tinteros con plumas, sobres y sellos.
            MaterialesBase.Caja("MesaEscriba_E4", e4, 19.75f, 0.39f, 32.6f, 0.84f, 0.78f, 1.75f, mr.Madera, false);
            CrearTinteroConPluma(e4, new Vector3(19.65f, 0.79f, 32.15f), mr);
            CrearTinteroConPluma(e4, new Vector3(19.82f, 0.79f, 32.45f), mr);
            CrearTinteroConPluma(e4, new Vector3(19.68f, 0.79f, 33.15f), mr);
            for (int s = 0; s < 4; s++)
            {
                Transform sob = SinSombra(MaterialesBase.Caja("SobreMesa_" + s, e4, 19.72f + (s % 2) * 0.12f, 0.80f + s * 0.018f, 32.82f, 0.24f, 0.015f, 0.16f, mr.Base.Papel, false));
                sob.localRotation = Quaternion.Euler(0f, -14f + s * 11f, 0f);
                SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Lacre_" + s, e4, sob.localPosition + Vector3.up * 0.01f, new Vector3(0.045f, 0.008f, 0.045f), mr.ManchaA, false));
            }
            CrearSillaMadera(e4, "SillaEscriba_E4", new Vector3(19.6f, 0f, 31.2f), 28f, mr.Madera, mr.MaderaOsc, conColision: false);
            FabricaDeModelos.CestaDeOficio(e4, new Vector3(18.6f, 0f, 31.1f), 14f, mr.Base);
            for (int b = 0; b < 4; b++)
                SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "PapelArrugado_" + b, e4,
                    new Vector3(18.55f + (b % 2) * 0.18f, 0.12f, 31.05f + (b / 2) * 0.18f), new Vector3(0.11f, 0.09f, 0.12f), mr.Base.Papel, false));
            FabricaDeModelos.Red(e4, new Vector3(19.9f, 0f, 35.8f), 42f);

            // Pared y techo: CUERDA CON POSTES, PAPELES Y SOBRES COLGADOS A SECAR agitándose con el viento + pájaro posado en el borde!
            CrearCuerdaCartasColgadas(e4, new Vector3(16.2f, 2.36f, 34.35f), new Vector3(20.5f, 2.36f, 33.95f), matCarta, mr, anim);
            CrearEstanteConObjetos(e4, new Vector3(15.2f, 1.55f, 36.92f), 180f, 1.85f, mr);
            anim.Pajaros.Add(CrearPajaroPosado(e4, "GaviotaBolardo_E4", new Vector3(20.65f, 0.68f, 33.8f), -100f, prefJuego, mr));
        }

        static void PoblarRecovecoE5Girasol(
            Transform este, MaterialesRecovecos mr, Dictionary<string, GameObject> prefJuego, ContextoAnimacion anim)
        {
            Transform e5 = MaterialesBase.Contenedor("Recoveco E5 · Girasol en maceta", este);

            // Girasol principal alto + 4 MACETAS CON GIRASOLES MIRANDO A SITIOS DISTINTOS (sol, hablante, mar, entrada — todos SIN cara!).
            anim.Girasoles.Add(CrearGirasolEnMaceta(e5, "GirasolPrincipal_E5", new Vector3(18.25f, 0f, 41.25f), -138f, 1.00f, conPedestal: true, mr));
            anim.Girasoles.Add(CrearGirasolEnMaceta(e5, "GirasolHaciaMar_E5", new Vector3(19.55f, 0f, 40.35f), 82f, 0.78f, conPedestal: false, mr));
            anim.Girasoles.Add(CrearGirasolEnMaceta(e5, "GirasolHaciaSol_E5", new Vector3(17.15f, 0f, 42.15f), -18f, 0.84f, conPedestal: false, mr));
            anim.Girasoles.Add(CrearGirasolEnMaceta(e5, "GirasolHaciaEntrada_E5", new Vector3(15.65f, 0f, 40.85f), -86f, 0.68f, conPedestal: false, mr));
            anim.Girasoles.Add(CrearGirasolEnMaceta(e5, "GirasolChico_E5", new Vector3(18.85f, 0f, 42.20f), 165f, 0.60f, conPedestal: false, mr));

            // Suelo y cintura: banco de jardinería con macetas pequeñas, regadera, saco de tierra, cubo de agua, libreta botánica, pila de hielo, red.
            MaterialesBase.Caja("BancoJardineria_E5", e5, 16.0f, 0.36f, 42.55f, 1.75f, 0.72f, 0.68f, mr.Madera, false);
            Mesh maceta = MallasRecovecosMercado.MacetaBarro();
            for (int m = 0; m < 3; m++)
                SinSombra(MaterialesBase.Malla("MacetitaBanco_" + m, e5, maceta,
                    new Vector3(15.45f + m * 0.42f, 0.72f, 42.52f), m * 30f, Vector3.one * 0.48f, mr.Barro));
            CrearLibretaAbierta(e5, new Vector3(16.65f, 0.73f, 42.52f), 185f, mr);
            CrearRegadera(e5, new Vector3(17.45f, 0f, 41.65f), -32f, mr.PiedraClara, mr.Hierro);
            InstanciarPrefabOpcional("Assets/PortSemblant/Modelos/Mundo2/Prefabs/Almacen_SacoCafe.prefab",
                e5, new Vector3(14.55f, 0f, 42.25f), 26f, "SacoTierra_E5", conColision: false, escala: 0.34f);
            if (prefJuego.TryGetValue("mercado_balde", out GameObject pBalde))
                ConstruirMercadoEscondites.InstanciarPrefabAux(pBalde, e5, new Vector3(18.4f, 0f, 39.4f), -18f, "CuboRiego_E5", conColision: false);
            FabricaDeModelos.PilaDeHielo(e5, new Vector3(14.4f, 0f, 40.9f), -16f, mr.Base);
            FabricaDeModelos.Red(e5, new Vector3(20.0f, 0f, 41.6f), -85f);

            // Pared y techo: boceto botánico clavado en tabique + enredadera + pájaro en bolardo norte!
            Material matBot = MaterialGrisallaPintado("Mat_Arte_BocetoGirasol", "M1_Arte_boceto_girasol", 0.94f, 0.10f, 0.52f, 3, 0, 0, false);
            CrearCuadroEnPared(e5, "BocetoBotanico_E5", new Vector3(15.6f, 1.88f, 37.42f), 0f, 0.62f, 0.78f, matBot, mr.Madera, 3.2f, conMarco: false);
            anim.Pajaros.Add(CrearPajaroPosado(e5, "GaviotaBolardo_E5", new Vector3(20.65f, 0.68f, 40.6f), -135f, prefJuego, mr));
        }

        // =========================================================================
        // TABIQUES ROTOS CON VANOS, VENTANAS, ESTANTES, ENREDADERAS Y CARTELES
        // =========================================================================

        /// <summary>
        /// Tabique de obra con zócalo sólido hasta 1,40 m (conserva el aislamiento de línea de paso a y=1,25 m),
        /// vano/ventana abierta de 1,42 a 2,34 m para ver el recoveco siguiente, estantes, carteles rasgados y enredaderas.
        /// </summary>
        static void CrearTabiqueConVano(
            Transform padre, string nombre, Vector3 pos, float ancho, float alto,
            MaterialesRecovecos mr, Material matMuro, bool conManchas, bool conEnredadera,
            bool conEstanteSur, bool conEstanteNorte, ContextoAnimacion anim)
        {
            Transform g = MaterialesBase.Contenedor(nombre, padre);
            g.localPosition = pos;

            // Zócalo inferior completo hasta 1,40 m (colisionador bajo continuo para rodear el tabique).
            MaterialesBase.Caja("ZocaloInferior", g, 0f, 0.70f, 0f, ancho, 1.40f, 0.34f, matMuro, true);

            // Machones laterales a ambos lados de una ventana abierta central de ~1,75 m de ancho.
            float anchoVano = Mathf.Clamp(ancho * 0.34f, 1.45f, 1.95f);
            float altoVano = 0.92f;
            float yBaseVano = 1.40f;
            float yTechoVano = yBaseVano + altoVano;
            float anchoLado = (ancho - anchoVano) * 0.5f;

            MaterialesBase.Caja("MachonIzq", g, -(anchoVano + anchoLado) * 0.5f, yBaseVano + altoVano * 0.5f, 0f, anchoLado, altoVano, 0.34f, matMuro, true);
            MaterialesBase.Caja("MachonDer", g, (anchoVano + anchoLado) * 0.5f, yBaseVano + altoVano * 0.5f, 0f, anchoLado, altoVano, 0.34f, matMuro, true);

            // Dintel superior + remate de madera + marco de ventana con parteluz y contraventana abierta.
            float altoDintel = Mathf.Max(0.28f, alto - yTechoVano);
            MaterialesBase.Caja("DintelSup", g, 0f, yTechoVano + altoDintel * 0.5f, 0f, ancho, altoDintel, 0.34f, matMuro, false);
            SinSombra(MaterialesBase.Caja("Remate", g, 0f, alto + 0.06f, 0f, ancho + 0.12f, 0.14f, 0.44f, mr.MaderaOsc, false));
            SinSombra(MaterialesBase.Caja("AlfeizarVano", g, 0f, yBaseVano + 0.03f, 0f, anchoVano + 0.18f, 0.08f, 0.46f, mr.Madera, false));
            SinSombra(MaterialesBase.Caja("ParteluzVano", g, 0f, yBaseVano + altoVano * 0.5f, 0f, 0.07f, altoVano, 0.10f, mr.MaderaOsc, false));
            Transform hojaAbierta = SinSombra(MaterialesBase.Caja("PostigoVano", g, -anchoVano * 0.5f - 0.16f, yBaseVano + altoVano * 0.5f, -0.20f, 0.44f, altoVano - 0.06f, 0.05f, mr.Madera, false));
            hojaAbierta.localRotation = Quaternion.Euler(0f, 24f, 0f);

            // Maceta pequeña o frasco sobre el alféizar de la ventana para dar vida al vano.
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "TarroAlfeizar", g, new Vector3(anchoVano * 0.24f, yBaseVano + 0.18f, 0f), new Vector3(0.14f, 0.11f, 0.14f), mr.Barro, false));

            if (conEstanteSur)
                CrearEstanteConObjetos(g, new Vector3(-ancho * 0.32f, 1.56f, -0.26f), 180f, Mathf.Min(1.25f, anchoLado - 0.25f), mr);
            if (conEstanteNorte)
                CrearEstanteConObjetos(g, new Vector3(ancho * 0.32f, 1.52f, 0.26f), 0f, Mathf.Min(1.25f, anchoLado - 0.25f), mr);

            CrearCartelRasgado(g, new Vector3(ancho * 0.32f, 1.72f, -0.19f), 180f, 0.54f, 0.68f, mr.CartelRasgado, -4.5f);
            CrearCartelRasgado(g, new Vector3(-ancho * 0.32f, 1.68f, 0.19f), 0f, 0.52f, 0.66f, mr.CartelRasgado, 5.0f);

            if (conEnredadera)
                CrearEnredadera(g, new Vector3(-ancho * 0.14f, alto - 0.05f, -0.20f), 180f, 1.25f, mr.Hoja, mr.MaderaOsc);
            if (conManchas)
                CrearManchaPintura(g, new Vector3(-ancho * 0.28f, 0.88f, -0.19f), 0f, mr.ManchaA, 0.72f);
        }

        /// <summary>
        /// Tabique ligero de tablas y tela con vano abierto de celosía superior para entrever el siguiente recoveco,
        /// repisa lateral, paño móvil y carteles rasgados.
        /// </summary>
        static void CrearTabiqueCelosia(
            Transform padre, string nombre, Vector3 pos, float ancho, float alto,
            MaterialesRecovecos mr, Material matTela, bool conManchas, ContextoAnimacion anim)
        {
            Transform g = MaterialesBase.Contenedor(nombre, padre);
            g.localPosition = pos;

            // Zócalo continuo de tablas hasta 1,35 m (conserva recorrido en zigzag y aislamiento de línea de paso).
            MaterialesBase.Caja("ZocaloTablas", g, 0f, 0.675f, 0f, ancho, 1.35f, 0.28f, mr.Madera, true);
            SinSombra(MaterialesBase.Caja("RepisaZocalo", g, 0f, 1.37f, 0f, ancho + 0.08f, 0.07f, 0.38f, mr.MaderaOsc, false));

            // Tres postes verticales + viga superior: un lado cerrado con tela/estante y el otro abierto en celosía de listones.
            MaterialesBase.Caja("PosteI", g, -ancho * 0.48f, alto * 0.5f, 0f, 0.12f, alto, 0.14f, mr.MaderaOsc, false);
            MaterialesBase.Caja("PosteCentro", g, 0.12f, alto * 0.5f, 0f, 0.10f, alto, 0.14f, mr.MaderaOsc, false);
            MaterialesBase.Caja("PosteD", g, ancho * 0.48f, alto * 0.5f, 0f, 0.12f, alto, 0.14f, mr.MaderaOsc, false);
            MaterialesBase.Caja("VigaSup", g, 0f, alto - 0.06f, 0f, ancho + 0.14f, 0.12f, 0.18f, mr.MaderaOsc, false);

            // Mitad izquierda: tela tensada + cartel rasgado; mitad derecha: vano abierto con 3 listones separados y paño corto móvil.
            float anchoTela = ancho * 0.48f;
            MaterialesBase.Caja("LienzoParcial", g, -ancho * 0.24f, 1.94f, 0f, anchoTela, alto - 1.44f, 0.06f, matTela, false);
            for (int l = 0; l < 3; l++)
                SinSombra(MaterialesBase.Caja("ListonVano_" + l, g, ancho * (0.14f + l * 0.12f), 1.94f, 0f, 0.045f, alto - 1.48f, 0.045f, mr.Madera, false));

            // Cortinilla pequeña arriba del vano que se mece con el aire
            Transform pivCort = MaterialesBase.Contenedor("CortinaVano", g);
            pivCort.localPosition = new Vector3(ancho * 0.26f, alto - 0.12f, 0f);
            SinSombra(MaterialesBase.Caja("PanoCorto", pivCort, 0f, -0.22f, 0f, ancho * 0.38f, 0.44f, 0.03f, mr.TelaToldo, false));
            anim.Telas.Add(pivCort);

            CrearCartelRasgado(g, new Vector3(-ancho * 0.24f, 1.88f, -0.055f), 180f, 0.56f, 0.70f, mr.CartelRasgado, 3.5f);
            CrearCartelRasgado(g, new Vector3(-ancho * 0.24f, 1.84f, 0.055f), 0f, 0.52f, 0.66f, mr.CartelRasgado, -3.5f);
            CrearEnredadera(g, new Vector3(ancho * 0.44f, alto - 0.06f, -0.10f), 180f, 1.15f, mr.Hoja, mr.MaderaOsc);
            if (conManchas)
                CrearManchaPintura(g, new Vector3(-ancho * 0.22f, 0.78f, -0.16f), 0f, mr.ManchaB, 0.65f);

            // Dos botes/botellas sobre la repisa del vano abierto
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "TarroRepisaA", g, new Vector3(ancho * 0.18f, 1.50f, 0f), new Vector3(0.14f, 0.10f, 0.14f), mr.Barro, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "TarroRepisaB", g, new Vector3(ancho * 0.32f, 1.52f, 0.02f), new Vector3(0.11f, 0.12f, 0.11f), mr.PiedraClara, false));
        }

        // =========================================================================
        // CONSTRUCTORES AUXILIARES DE OBJETOS, ARTE Y ELEMENTOS ANIMADOS
        // =========================================================================

        static Transform SinSombra(Transform t)
        {
            if (t && t.TryGetComponent(out Renderer r))
                r.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        static Transform CrearCortinaDeEntrada(Transform padre, string nombre, Vector3 pos, float giroY, Material matTela, Material matMadera)
        {
            Transform raiz = MaterialesBase.Contenedor(nombre, padre);
            raiz.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            SinSombra(MaterialesBase.Caja("PosteTela", raiz, 0f, 1.75f, 0f, 0.08f, 3.50f, 0.08f, matMadera, false));
            SinSombra(MaterialesBase.Caja("BarraTela", raiz, 0.36f, 3.32f, 0f, 0.78f, 0.06f, 0.06f, matMadera, false));
            Transform piv = MaterialesBase.Contenedor("HojaTela", raiz);
            piv.localPosition = new Vector3(0.38f, 3.30f, 0f);
            SinSombra(MaterialesBase.Caja("TelaColgada", piv, 0f, -0.44f, 0f, 0.68f, 0.88f, 0.04f, matTela, false));
            return piv;
        }

        static Transform CrearLamparaEnBrazo(Transform padre, string nombre, Vector3 posMuro, float alcanceX, MaterialesRecovecos mr)
        {
            Transform raiz = MaterialesBase.Contenedor(nombre, padre);
            raiz.localPosition = posMuro;
            SinSombra(MaterialesBase.Caja("PlacaMuro", raiz, 0f, 0f, 0f, 0.08f, 0.24f, 0.14f, mr.Hierro, false));
            SinSombra(MaterialesBase.Caja("BrazoHierro", raiz, alcanceX * 0.5f, 0.04f, 0f, alcanceX, 0.04f, 0.04f, mr.Hierro, false));
            SinSombra(MaterialesBase.Caja("Tornapunta", raiz, alcanceX * 0.30f, -0.14f, 0f, alcanceX * 0.65f, 0.03f, 0.03f, mr.Hierro, false))
                .localRotation = Quaternion.Euler(0f, 0f, 26f);
            Transform pendulo = MaterialesBase.Contenedor("PenduloLampara", raiz);
            pendulo.localPosition = new Vector3(alcanceX, 0.02f, 0f);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Cordon", pendulo, new Vector3(0f, -0.22f, 0f), new Vector3(0.025f, 0.22f, 0.025f), mr.Cuerda, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Pantalla", pendulo, new Vector3(0f, -0.46f, 0f), new Vector3(0.38f, 0.06f, 0.38f), mr.Hierro, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "Bombilla", pendulo, new Vector3(0f, -0.54f, 0f), new Vector3(0.16f, 0.18f, 0.16f), mr.Base.Papel, false));
            return pendulo;
        }

        /// <summary>Maqueta a escala del Mercado de Hierro y su muelle sobre la mesa de planos de W4.</summary>
        static void CrearMaquetaMercado(Transform padre, Vector3 pos, float giroY, MaterialesRecovecos mr)
        {
            Transform m = MaterialesBase.Contenedor("MaquetaDelMercado", padre);
            m.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            // Tablero base de maqueta (0,84 x 1,34 m) con franja de mar al sur y callejón al oeste.
            SinSombra(MaterialesBase.Caja("TableroBase", m, 0f, 0.018f, 0f, 0.84f, 0.036f, 1.34f, mr.MaderaEst, false));
            SinSombra(MaterialesBase.Caja("BandaMarMaqueta", m, 0.24f, 0.038f, 0f, 0.24f, 0.008f, 1.24f, mr.ManchaB, false));
            SinSombra(MaterialesBase.Caja("MuelleMaqueta", m, -0.02f, 0.044f, -0.50f, 0.36f, 0.018f, 0.24f, mr.PiedraClara, false));

            // 5 arcos metálicos en miniatura de la nave central del Mercado de Hierro + cumbrera + dos alas de cubierta.
            for (int i = 0; i < 5; i++)
            {
                float az = -0.34f + i * 0.20f;
                SinSombra(MaterialesBase.Caja("PilarI_" + i, m, -0.22f, 0.17f, az, 0.022f, 0.26f, 0.022f, mr.Hierro, false));
                SinSombra(MaterialesBase.Caja("PilarD_" + i, m, 0.14f, 0.17f, az, 0.022f, 0.26f, 0.022f, mr.Hierro, false));
                SinSombra(MaterialesBase.Caja("ArcoSup_" + i, m, -0.04f, 0.31f, az, 0.38f, 0.024f, 0.022f, mr.Hierro, false));
                SinSombra(MaterialesBase.Caja("ArcoI_" + i, m, -0.17f, 0.29f, az, 0.12f, 0.02f, 0.02f, mr.Hierro, false))
                    .localRotation = Quaternion.Euler(0f, 0f, 24f);
                SinSombra(MaterialesBase.Caja("ArcoD_" + i, m, 0.09f, 0.29f, az, 0.12f, 0.02f, 0.02f, mr.Hierro, false))
                    .localRotation = Quaternion.Euler(0f, 0f, -24f);
            }
            SinSombra(MaterialesBase.Caja("CumbreraMaqueta", m, -0.04f, 0.325f, 0.06f, 0.03f, 0.02f, 0.88f, mr.Hierro, false));
            SinSombra(MaterialesBase.Caja("TechoI", m, -0.15f, 0.29f, 0.06f, 0.18f, 0.012f, 0.84f, mr.Base.Papel, false))
                .localRotation = Quaternion.Euler(0f, 0f, 16f);
            SinSombra(MaterialesBase.Caja("TechoD", m, 0.07f, 0.29f, 0.06f, 0.18f, 0.012f, 0.84f, mr.Base.Papel, false))
                .localRotation = Quaternion.Euler(0f, 0f, -16f);

            // 4 puestecitos diminutos en el interior de la nave + 3 casitas del callejón oeste + barquito en el agua.
            for (int p = 0; p < 4; p++)
            {
                float px = p % 2 == 0 ? -0.13f : 0.05f;
                float pz = p < 2 ? -0.14f : 0.20f;
                SinSombra(MaterialesBase.Caja("MiniPuesto_" + p, m, px, 0.08f, pz, 0.09f, 0.08f, 0.15f, p % 2 == 0 ? mr.Barro : mr.ManchaA, false));
            }
            for (int c = 0; c < 3; c++)
                SinSombra(MaterialesBase.Caja("MiniCasa_" + c, m, -0.34f, 0.14f, -0.26f + c * 0.30f, 0.11f, 0.20f, 0.22f, mr.PiedraClara, false));
            SinSombra(MaterialesBase.Caja("MiniBarco", m, 0.25f, 0.065f, 0.15f, 0.07f, 0.045f, 0.18f, mr.MaderaOsc, false))
                .localRotation = Quaternion.Euler(0f, -14f, 0f);
        }

        static Transform CrearLamparaColgante(Transform padre, string nombre, Vector3 posAncla, MaterialesRecovecos mr)
        {
            Transform raiz = MaterialesBase.Contenedor(nombre, padre);
            raiz.localPosition = posAncla;
            SinSombra(MaterialesBase.Caja("CableSoporte", raiz, 0f, 0.02f, 0f, 6.2f, 0.025f, 0.025f, mr.Cuerda, false));
            SinSombra(MaterialesBase.Caja("SoporteTecho", raiz, 0f, 0.02f, 0f, 0.14f, 0.05f, 0.14f, mr.Hierro, false));
            Transform pendulo = MaterialesBase.Contenedor("PenduloLampara", raiz);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Cordon", pendulo, new Vector3(0f, -0.28f, 0f), new Vector3(0.025f, 0.28f, 0.025f), mr.Cuerda, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Pantalla", pendulo, new Vector3(0f, -0.58f, 0f), new Vector3(0.38f, 0.06f, 0.38f), mr.Hierro, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "Bombilla", pendulo, new Vector3(0f, -0.66f, 0f), new Vector3(0.16f, 0.18f, 0.16f), mr.Base.Papel, false));
            return pendulo;
        }

        static Transform CrearGatoVivo(Transform padre, string nombre, Vector3 pos, float giroY, Dictionary<string, GameObject> prefJuego, MaterialesRecovecos mr)
        {
            Transform raiz = MaterialesBase.Contenedor(nombre, padre);
            raiz.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            if (prefJuego.TryGetValue("mercado_gato", out GameObject pGato))
            {
                ConstruirMercadoEscondites.InstanciarPrefabAux(pGato, raiz, Vector3.zero, 0f, "MallaGato", conColision: false);
            }
            else
            {
                SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "CuerpoGato", raiz, new Vector3(0f, 0.18f, 0f), new Vector3(0.24f, 0.22f, 0.36f), mr.Hierro, false));
                SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "CabezaGato", raiz, new Vector3(0f, 0.34f, 0.14f), new Vector3(0.18f, 0.17f, 0.18f), mr.Hierro, false));
            }
            return raiz;
        }

        static Transform CrearPajaroPosado(Transform padre, string nombre, Vector3 pos, float giroY, Dictionary<string, GameObject> prefJuego, MaterialesRecovecos mr)
        {
            Transform raiz = MaterialesBase.Contenedor(nombre, padre);
            raiz.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            if (prefJuego.TryGetValue("mercado_gaviota", out GameObject pGav))
            {
                ConstruirMercadoEscondites.InstanciarPrefabAux(pGav, raiz, Vector3.zero, 0f, "MallaPajaro", conColision: false);
                raiz.localScale = Vector3.one * 0.78f;
            }
            else
            {
                SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "CuerpoPajaro", raiz, new Vector3(0f, 0.12f, 0f), new Vector3(0.18f, 0.14f, 0.28f), mr.Base.Papel, false));
                SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "CabezaPajaro", raiz, new Vector3(0f, 0.20f, 0.12f), new Vector3(0.11f, 0.11f, 0.11f), mr.Base.Papel, false));
            }
            return raiz;
        }

        static Transform CrearFlotanteAgua(Transform padre, string nombre, Vector3 pos, MaterialesRecovecos mr)
        {
            Transform f = MaterialesBase.Contenedor(nombre, padre);
            f.localPosition = pos;
            SinSombra(MaterialesBase.Caja("TablonBoya", f, 0f, 0.04f, 0f, 0.92f, 0.12f, 0.56f, mr.Madera, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "BoyaCorcho", f, new Vector3(0.18f, 0.16f, 0f), new Vector3(0.28f, 0.26f, 0.28f), mr.ManchaA, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "PaloBoya", f, new Vector3(-0.22f, 0.30f, 0f), new Vector3(0.04f, 0.24f, 0.04f), mr.MaderaOsc, false));
            return f;
        }

        static void CrearCuadroEnPared(
            Transform padre, string nombre, Vector3 pos, float giroY, float ancho, float alto,
            Material matObra, Material matMarco, float giroZ, bool conMarco)
        {
            Transform c = MaterialesBase.Contenedor(nombre, padre);
            c.localPosition = pos;
            c.localRotation = Quaternion.Euler(0f, giroY, giroZ);
            if (conMarco)
                SinSombra(MaterialesBase.Caja("Marco", c, 0f, 0f, -0.025f, ancho + 0.08f, alto + 0.08f, 0.045f, matMarco, false));
            else
                SinSombra(MaterialesBase.Caja("PapelSoporte", c, 0f, 0f, -0.01f, ancho + 0.03f, alto + 0.03f, 0.015f, matMarco, false));
            Transform q = SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "Lienzo", c, new Vector3(0f, 0f, 0.005f), new Vector3(ancho, alto, 1f), matObra, false));
            q.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        static void CrearCuadroLocal(
            Transform padre, string nombre, float x, float y, float w, float h, Material matObra, Material matMarco, bool marcoGrueso, float giroZ)
        {
            Transform c = MaterialesBase.Contenedor(nombre, padre);
            c.localPosition = new Vector3(x, y, -0.02f);
            c.localRotation = Quaternion.Euler(0f, 0f, giroZ);
            float pad = marcoGrueso ? 0.11f : 0.04f;
            float prof = marcoGrueso ? 0.06f : 0.025f;
            SinSombra(MaterialesBase.Caja("Marco", c, 0f, 0f, 0.01f, w + pad, h + pad, prof, matMarco, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "Obra", c, new Vector3(0f, 0f, -prof * 0.5f - 0.004f), new Vector3(w, h, 1f), matObra, false))
                .localRotation = Quaternion.identity;
        }

        static void CrearCartelRasgado(Transform padre, string nombre, Vector3 pos, float giroY, float w, float h, Material matCartel, float giroZ) =>
            CrearCuadroEnPared(padre, nombre, pos, giroY, w, h, matCartel, matCartel, giroZ, conMarco: false);

        static void CrearCartelRasgado(Transform padre, Vector3 pos, float giroY, float w, float h, Material matCartel, float giroZ) =>
            CrearCuadroEnPared(padre, "CartelRasgado", pos, giroY, w, h, matCartel, matCartel, giroZ, conMarco: false);

        static void CrearEstanteConObjetos(Transform padre, Vector3 pos, float giroY, float ancho, MaterialesRecovecos mr)
        {
            Transform e = MaterialesBase.Contenedor("EstantePared", padre);
            e.localPosition = pos;
            e.localRotation = Quaternion.Euler(0f, giroY, 0f);
            SinSombra(MaterialesBase.Caja("Tabla", e, 0f, 0f, 0f, ancho, 0.06f, 0.30f, mr.Madera, false));
            SinSombra(MaterialesBase.Caja("EscuadraI", e, -ancho * 0.38f, -0.10f, -0.06f, 0.06f, 0.16f, 0.18f, mr.MaderaOsc, false));
            SinSombra(MaterialesBase.Caja("EscuadraD", e, ancho * 0.38f, -0.10f, -0.06f, 0.06f, 0.16f, 0.18f, mr.MaderaOsc, false));
            int nObj = Mathf.Clamp(Mathf.RoundToInt(ancho * 2.2f), 2, 4);
            for (int i = 0; i < nObj; i++)
            {
                float ox = -ancho * 0.36f + (nObj > 1 ? i * (ancho * 0.72f / (nObj - 1)) : 0f);
                if (i % 2 == 0)
                    SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Tarro_" + i, e, new Vector3(ox, 0.14f, 0.02f), new Vector3(0.14f, 0.11f, 0.14f), i == 0 ? mr.Barro : mr.ManchaA, false));
                else
                    SinSombra(MaterialesBase.Caja("Cajita_" + i, e, ox, 0.12f, 0.02f, 0.22f, 0.18f, 0.18f, mr.MaderaEst, false))
                        .localRotation = Quaternion.Euler(0f, 12f * i, 0f);
            }
        }

        static void CrearEstanteConRollos(Transform padre, Vector3 pos, float giroY, float ancho, MaterialesRecovecos mr)
        {
            Transform e = MaterialesBase.Contenedor("EstanteRollos", padre);
            e.localPosition = pos;
            e.localRotation = Quaternion.Euler(0f, giroY, 0f);
            SinSombra(MaterialesBase.Caja("Tabla", e, 0f, 0f, 0f, ancho, 0.06f, 0.36f, mr.MaderaOsc, false));
            for (int i = 0; i < 6; i++)
            {
                float rx = -ancho * 0.40f + i * (ancho * 0.16f);
                Transform r = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "RolloAlto_" + i, e, new Vector3(rx, 0.09f, 0.02f), new Vector3(0.08f, 0.26f, 0.08f), mr.Base.Papel, false));
                r.localRotation = Quaternion.Euler(90f, (i % 3 - 1) * 8f, 0f);
            }
        }

        static void CrearEnredadera(Transform padre, Vector3 posAncla, float giroY, float largo, Material matHoja, Material matTallo)
        {
            Transform en = MaterialesBase.Contenedor("Enredadera", padre);
            en.localPosition = posAncla;
            en.localRotation = Quaternion.Euler(0f, giroY, 0f);
            for (int s = 0; s < 6; s++)
            {
                float t = s / 5f;
                float y = -t * largo;
                float x = Mathf.Sin(t * 5.2f) * 0.20f;
                SinSombra(MaterialesBase.Caja("Rama_" + s, en, x, y, 0.02f, 0.036f, largo * 0.26f, 0.03f, matTallo, false))
                    .localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(t * 5.2f) * 20f);
                float esc = Mathf.Lerp(1.10f, 0.72f, t);
                Transform hA = SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "HojaA_" + s, en,
                    new Vector3(x + 0.15f, y - 0.04f, 0.055f), new Vector3(0.30f * esc, 0.12f * esc, 0.07f), matHoja, false));
                hA.localRotation = Quaternion.Euler(14f, -18f, -34f + (s % 2) * 14f);
                Transform hB = SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "HojaB_" + s, en,
                    new Vector3(x - 0.14f, y - 0.13f, 0.05f), new Vector3(0.26f * esc, 0.11f * esc, 0.07f), matHoja, false));
                hB.localRotation = Quaternion.Euler(-12f, 16f, 38f - (s % 2) * 12f);
            }
        }

        static void CrearManchaPintura(Transform padre, Vector3 pos, float giroY, Material matMancha, float escala)
        {
            Transform m = MaterialesBase.Contenedor("ManchaPintura", padre);
            m.localPosition = pos;
            m.localRotation = Quaternion.Euler(0f, giroY, 0f);
            SinSombra(MaterialesBase.Caja("SalpicaduraA", m, 0f, 0f, 0f, 0.44f * escala, 0.34f * escala, 0.02f, matMancha, false))
                .localRotation = Quaternion.Euler(0f, 0f, 18f);
            SinSombra(MaterialesBase.Caja("SalpicaduraB", m, 0.22f * escala, -0.18f * escala, 0f, 0.26f * escala, 0.42f * escala, 0.02f, matMancha, false))
                .localRotation = Quaternion.Euler(0f, 0f, -12f);
            SinSombra(MaterialesBase.Caja("GotaA", m, -0.18f * escala, -0.30f * escala, 0f, 0.10f * escala, 0.36f * escala, 0.02f, matMancha, false));
        }

        static void CrearPaletaPintor(Transform padre, Vector3 pos, float giroY, MaterialesRecovecos mr)
        {
            Transform p = MaterialesBase.Contenedor("PaletaPintor", padre);
            p.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "TablaPaleta", p, Vector3.zero, new Vector3(0.42f, 0.014f, 0.32f), mr.MaderaEst, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "PegoteA", p, new Vector3(-0.10f, 0.018f, 0.05f), new Vector3(0.08f, 0.025f, 0.08f), mr.ManchaA, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "PegoteB", p, new Vector3(0.06f, 0.018f, 0.07f), new Vector3(0.07f, 0.025f, 0.07f), mr.ManchaB, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "PegoteC", p, new Vector3(0.11f, 0.018f, -0.04f), new Vector3(0.07f, 0.025f, 0.07f), mr.Hoja, false));
        }

        static void CrearTaburete(Transform padre, string nombre, Vector3 pos, float giroY, Material madera, Material maderaOsc, bool conColision)
        {
            Transform t = MaterialesBase.Contenedor(nombre, padre);
            t.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Asiento", t, new Vector3(0f, 0.46f, 0f), new Vector3(0.42f, 0.03f, 0.42f), madera, conColision));
            for (int i = 0; i < 3; i++)
            {
                float ang = i * Mathf.PI * 2f / 3f;
                Transform pata = SinSombra(MaterialesBase.Caja("Pata_" + i, t, Mathf.Cos(ang) * 0.14f, 0.23f, Mathf.Sin(ang) * 0.14f, 0.045f, 0.46f, 0.045f, maderaOsc, false));
                pata.localRotation = Quaternion.Euler(Mathf.Sin(ang) * 8f, 0f, -Mathf.Cos(ang) * 8f);
            }
        }

        static void CrearLibretaAbierta(Transform padre, Vector3 pos, float giroY, MaterialesRecovecos mr)
        {
            Transform l = MaterialesBase.Contenedor("LibretaAbierta", padre);
            l.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            SinSombra(MaterialesBase.Caja("Tapa", l, 0f, 0.01f, 0f, 0.42f, 0.02f, 0.30f, mr.MaderaOsc, false));
            SinSombra(MaterialesBase.Caja("HojaI", l, -0.10f, 0.028f, 0f, 0.19f, 0.018f, 0.27f, mr.Base.Papel, false))
                .localRotation = Quaternion.Euler(0f, 0f, 6f);
            SinSombra(MaterialesBase.Caja("HojaD", l, 0.10f, 0.028f, 0f, 0.19f, 0.018f, 0.27f, mr.Base.Papel, false))
                .localRotation = Quaternion.Euler(0f, 0f, -6f);
        }

        static void CrearTinteroConPluma(Transform padre, Vector3 pos, MaterialesRecovecos mr)
        {
            Transform t = MaterialesBase.Contenedor("TinteroPluma", padre);
            t.localPosition = pos;
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "FrascoTinta", t, new Vector3(0f, 0.06f, 0f), new Vector3(0.11f, 0.06f, 0.11f), mr.Hierro, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "CuelloTinta", t, new Vector3(0f, 0.13f, 0f), new Vector3(0.06f, 0.025f, 0.06f), mr.Hierro, false));
            Transform pluma = SinSombra(MaterialesBase.Caja("Pluma", t, 0.04f, 0.24f, 0f, 0.025f, 0.26f, 0.06f, mr.Base.Papel, false));
            pluma.localRotation = Quaternion.Euler(10f, 18f, -22f);
        }

        static void CrearPilaDeLena(Transform padre, Vector3 pos, float giroY, Material corteza, Material madera)
        {
            Transform p = MaterialesBase.Contenedor("PilaDeLena", padre);
            p.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            for (int fila = 0; fila < 3; fila++)
            {
                int n = 4 - fila;
                for (int i = 0; i < n; i++)
                {
                    float x = (i - (n - 1) * 0.5f) * 0.16f;
                    float y = 0.08f + fila * 0.13f;
                    Transform t = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, $"Tronco_{fila}_{i}", p,
                        new Vector3(x, y, 0f), new Vector3(0.14f, 0.34f, 0.14f), (i + fila) % 2 == 0 ? corteza : madera, false));
                    t.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }
        }

        static void CrearCestoDeRollos(Transform padre, Vector3 pos, MaterialesRecovecos mr)
        {
            Transform c = MaterialesBase.Contenedor("CestoDeRollos", padre);
            c.localPosition = pos;
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Cesto", c, new Vector3(0f, 0.30f, 0f), new Vector3(0.46f, 0.30f, 0.46f), mr.Barro, false));
            for (int i = 0; i < 5; i++)
            {
                float ang = i * Mathf.PI * 2f / 5f;
                Transform r = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "RolloCesto_" + i, c,
                    new Vector3(Mathf.Cos(ang) * 0.10f, 0.56f, Mathf.Sin(ang) * 0.10f), new Vector3(0.08f, 0.44f, 0.08f), mr.Base.Papel, false));
                r.localRotation = Quaternion.Euler(Mathf.Sin(ang) * 14f, 0f, -Mathf.Cos(ang) * 14f);
            }
        }

        static void CrearMarcoVacioApoyado(Transform padre, Vector3 pos, float giroY, float w, float h, Material matMarco)
        {
            Transform m = MaterialesBase.Contenedor("MarcoVacioApoyado", padre);
            m.SetPositionAndRotation(pos, Quaternion.Euler(-14f, giroY, 0f));
            SinSombra(MaterialesBase.Caja("Arriba", m, 0f, h, 0f, w, 0.06f, 0.05f, matMarco, false));
            SinSombra(MaterialesBase.Caja("Abajo", m, 0f, 0.03f, 0f, w, 0.06f, 0.05f, matMarco, false));
            SinSombra(MaterialesBase.Caja("Izq", m, -w * 0.47f, h * 0.5f, 0f, 0.06f, h, 0.05f, matMarco, false));
            SinSombra(MaterialesBase.Caja("Der", m, w * 0.47f, h * 0.5f, 0f, 0.06f, h, 0.05f, matMarco, false));
        }

        static void CrearRegadera(Transform padre, Vector3 pos, float giroY, Material matCuerpo, Material matAsa)
        {
            Transform r = MaterialesBase.Contenedor("Regadera", padre);
            r.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Deposito", r, new Vector3(0f, 0.18f, 0f), new Vector3(0.28f, 0.18f, 0.28f), matCuerpo, false));
            Transform pico = SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Pico", r, new Vector3(0.22f, 0.22f, 0f), new Vector3(0.045f, 0.19f, 0.045f), matCuerpo, false));
            pico.localRotation = Quaternion.Euler(0f, 0f, -52f);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Alcachofa", r, new Vector3(0.36f, 0.34f, 0f), new Vector3(0.11f, 0.03f, 0.11f), matAsa, false))
                .localRotation = Quaternion.Euler(0f, 0f, -52f);
            SinSombra(MaterialesBase.Caja("AsaSup", r, -0.02f, 0.40f, 0f, 0.24f, 0.035f, 0.035f, matAsa, false));
            SinSombra(MaterialesBase.Caja("AsaTras", r, -0.17f, 0.22f, 0f, 0.035f, 0.24f, 0.035f, matAsa, false));
        }

        static void CrearCuerdaTelasAnimada(
            Transform padre, string nombre, Vector3 a, Vector3 b, int nPiez, Material matTela, Material matCuerda, ContextoAnimacion anim)
        {
            Transform c = MaterialesBase.Contenedor(nombre, padre);
            Vector3 med = (a + b) * 0.5f;
            Vector3 dir = b - a;
            float largo = dir.magnitude;
            Transform soga = SinSombra(MaterialesBase.Caja("Soga", c, med.x, med.y, med.z, 0.03f, 0.03f, largo, matCuerda, false));
            soga.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            for (int i = 0; i < nPiez; i++)
            {
                float t = (i + 1f) / (nPiez + 1f);
                Vector3 p = Vector3.Lerp(a, b, t);
                Transform piv = MaterialesBase.Contenedor("PanoMovil_" + i, c);
                piv.localPosition = p;
                piv.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                float altoP = 0.52f + (i % 2) * 0.16f;
                SinSombra(MaterialesBase.Caja("Tela", piv, 0f, -altoP * 0.5f, 0f, 0.03f, altoP, 0.54f, matTela, false));
                anim.Telas.Add(piv);
            }
        }

        static void CrearCuerdaRopaTiznada(
            Transform padre, Vector3 a, Vector3 b, MaterialesRecovecos mr, ContextoAnimacion anim)
        {
            Transform c = MaterialesBase.Contenedor("RopaTiznadaCocina", padre);
            Vector3 med = (a + b) * 0.5f;
            Vector3 dir = b - a;
            Transform soga = SinSombra(MaterialesBase.Caja("SogaTizne", c, med.x, med.y, med.z, 0.03f, 0.03f, dir.magnitude, mr.Cuerda, false));
            soga.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            for (int i = 0; i < 4; i++)
            {
                float t = (i + 1f) / 5f;
                Transform piv = MaterialesBase.Contenedor("PrendaTiznada_" + i, c);
                piv.localPosition = Vector3.Lerp(a, b, t);
                piv.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                // Mitad superior clara y mitad inferior manchada de hollín oscuro
                SinSombra(MaterialesBase.Caja("TelaArriba", piv, 0f, -0.18f, 0f, 0.03f, 0.34f, 0.48f, mr.Base.Papel, false));
                SinSombra(MaterialesBase.Caja("TizneAbajo", piv, 0f, -0.46f, 0f, 0.034f, 0.26f, 0.48f, mr.Hierro, false));
                anim.Telas.Add(piv);
            }
        }

        static void CrearCuerdaManosRecortadas(
            Transform padre, Vector3 a, Vector3 b, Material[] matsMano, Material matCuerda, Material matPoste, ContextoAnimacion anim)
        {
            Transform c = MaterialesBase.Contenedor("CuerdaManosRecortadas", padre);
            SinSombra(MaterialesBase.Caja("PosteManosA", c, a.x, a.y * 0.5f + 0.06f, a.z, 0.08f, a.y + 0.12f, 0.08f, matPoste, false));
            SinSombra(MaterialesBase.Caja("PosteManosB", c, b.x, b.y * 0.5f + 0.06f, b.z, 0.08f, b.y + 0.12f, 0.08f, matPoste, false));
            Vector3 med = (a + b) * 0.5f;
            Vector3 dir = b - a;
            Transform soga = SinSombra(MaterialesBase.Caja("SogaManos", c, med.x, med.y, med.z, 0.03f, 0.03f, dir.magnitude, matCuerda, false));
            soga.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            for (int i = 0; i < 4; i++)
            {
                float t = (i + 1f) / 5f;
                Transform piv = MaterialesBase.Contenedor("ManoColgante_" + i, c);
                piv.localPosition = Vector3.Lerp(a, b, t);
                piv.localRotation = Quaternion.Euler(0f, -12f + i * 10f, 0f);
                SinSombra(MaterialesBase.Caja("Cordel", piv, 0f, -0.12f, 0f, 0.015f, 0.24f, 0.015f, matCuerda, false));
                Material mat = matsMano[i % matsMano.Length];
                SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "CaraFrente", piv, new Vector3(0f, -0.40f, 0.008f), new Vector3(0.42f, 0.42f, 1f), mat, false))
                    .localRotation = Quaternion.Euler(0f, 180f, 0f);
                SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "CaraDorso", piv, new Vector3(0f, -0.40f, -0.008f), new Vector3(0.42f, 0.42f, 1f), mat, false))
                    .localRotation = Quaternion.identity;
                anim.Telas.Add(piv);
            }
        }

        static void CrearCuerdaCartasColgadas(
            Transform padre, Vector3 a, Vector3 b, Material matCarta, MaterialesRecovecos mr, ContextoAnimacion anim)
        {
            Transform c = MaterialesBase.Contenedor("PapelesYSobresColgados", padre);
            SinSombra(MaterialesBase.Caja("PosteCartasA", c, a.x, a.y * 0.5f + 0.06f, a.z, 0.08f, a.y + 0.12f, 0.08f, mr.MaderaOsc, false));
            SinSombra(MaterialesBase.Caja("PosteCartasB", c, b.x, b.y * 0.5f + 0.06f, b.z, 0.08f, b.y + 0.12f, 0.08f, mr.MaderaOsc, false));
            Vector3 med = (a + b) * 0.5f;
            Vector3 dir = b - a;
            Transform soga = SinSombra(MaterialesBase.Caja("SogaCartas", c, med.x, med.y, med.z, 0.028f, 0.028f, dir.magnitude, mr.Cuerda, false));
            soga.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            for (int i = 0; i < 6; i++)
            {
                float t = (i + 0.8f) / 6.6f;
                Transform piv = MaterialesBase.Contenedor("PapelColgado_" + i, c);
                piv.localPosition = Vector3.Lerp(a, b, t);
                piv.localRotation = Quaternion.Euler(0f, (i % 2 == 0 ? 8f : -8f), 0f);
                SinSombra(MaterialesBase.Caja("Pinza", piv, 0f, 0.03f, 0f, 0.04f, 0.10f, 0.04f, mr.MaderaOsc, false));
                if (i % 2 == 0)
                {
                    SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "HojaFrente", piv, new Vector3(0f, -0.26f, 0.008f), new Vector3(0.36f, 0.44f, 1f), matCarta, false))
                        .localRotation = Quaternion.Euler(0f, 180f, 0f);
                    SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "HojaDorso", piv, new Vector3(0f, -0.26f, -0.008f), new Vector3(0.36f, 0.44f, 1f), matCarta, false))
                        .localRotation = Quaternion.identity;
                }
                else
                {
                    // Sobre colgado con sello de lacre
                    SinSombra(MaterialesBase.Caja("Sobre", piv, 0f, -0.19f, 0f, 0.34f, 0.24f, 0.018f, mr.Base.Papel, false));
                    SinSombra(MaterialesBase.Pieza(PrimitiveType.Sphere, "Sello", piv, new Vector3(0f, -0.19f, -0.012f), new Vector3(0.06f, 0.06f, 0.02f), mr.ManchaA, false));
                }
                anim.Telas.Add(piv);
            }
        }

        static Transform CrearHojaColganteAnimada(
            Transform padre, string nombre, Vector3 pos, float giroY, float w, float h, Material mat)
        {
            Transform piv = MaterialesBase.Contenedor(nombre, padre);
            piv.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "Frente", piv, new Vector3(0f, -h * 0.5f, 0.006f), new Vector3(w, h, 1f), mat, false))
                .localRotation = Quaternion.Euler(0f, 180f, 0f);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "Dorso", piv, new Vector3(0f, -h * 0.5f, -0.006f), new Vector3(w, h, 1f), mat, false))
                .localRotation = Quaternion.identity;
            return piv;
        }

        static void CrearCaballeteConCuadro(
            Transform padre, string nombre, Vector3 pos, float giroY, float anchoLienzo, float altoLienzo,
            Material matLienzo, Material madera, Material maderaOsc)
        {
            Transform g = MaterialesBase.Contenedor(nombre, padre);
            g.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            MaterialesBase.Caja("PataI", g, -0.32f, 0.90f, -0.08f, 0.06f, 1.82f, 0.06f, maderaOsc, false)
                .localRotation = Quaternion.Euler(-10f, 0f, -9f);
            MaterialesBase.Caja("PataD", g, 0.32f, 0.90f, -0.08f, 0.06f, 1.82f, 0.06f, maderaOsc, false)
                .localRotation = Quaternion.Euler(-10f, 0f, 9f);
            MaterialesBase.Caja("PataTras", g, 0f, 0.86f, 0.36f, 0.06f, 1.80f, 0.06f, maderaOsc, false)
                .localRotation = Quaternion.Euler(22f, 0f, 0f);
            MaterialesBase.Caja("Repisa", g, 0f, 0.86f, -0.10f, anchoLienzo + 0.12f, 0.06f, 0.14f, madera, false);

            Transform bastidor = MaterialesBase.Contenedor("BastidorCuadro", g);
            bastidor.localPosition = new Vector3(0f, 0.89f + altoLienzo * 0.5f, -0.08f);
            bastidor.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            MaterialesBase.Caja("MarcoLienzo", bastidor, 0f, 0f, 0.03f, anchoLienzo + 0.08f, altoLienzo + 0.08f, 0.05f, madera, false);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Quad, "PinturaCaballete", bastidor,
                new Vector3(0f, 0f, -0.004f), new Vector3(anchoLienzo, altoLienzo, 1f), matLienzo, false)).localRotation = Quaternion.identity;

            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.88f, 0.08f);
            col.size = new Vector3(0.95f, 1.76f, 0.72f);
        }

        static Transform CrearSillaMadera(
            Transform padre, string nombre, Vector3 pos, float giroY, Material madera, Material maderaOsc, bool conColision = true)
        {
            Transform s = MaterialesBase.Contenedor(nombre, padre);
            s.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            MaterialesBase.Caja("Asiento", s, 0f, 0.46f, 0f, 0.48f, 0.05f, 0.46f, madera, false);
            foreach (float sx in new[] { -0.20f, 0.20f })
            {
                foreach (float sz in new[] { -0.19f, 0.19f })
                {
                    float alto = sz > 0f ? 0.95f : 0.46f;
                    MaterialesBase.Caja("Pata", s, sx, alto * 0.5f, sz, 0.05f, alto, 0.05f, maderaOsc, false);
                }
            }
            MaterialesBase.Caja("RespaldoSup", s, 0f, 0.87f, 0.19f, 0.44f, 0.10f, 0.04f, madera, false);
            MaterialesBase.Caja("RespaldoMed", s, 0f, 0.67f, 0.19f, 0.42f, 0.07f, 0.035f, madera, false);

            if (conColision)
            {
                var col = s.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.48f, 0f);
                col.size = new Vector3(0.54f, 0.96f, 0.52f);
            }
            return s;
        }

        static void CrearCocinaTrasera(
            Transform padre, Vector3 pos, Material piedra, Material piedraClara, Material hierro, Material maderaOsc, GameObject prefabOlla)
        {
            Transform c = MaterialesBase.Contenedor("CocinaTraseraLoFrie", padre);
            c.SetPositionAndRotation(pos, Quaternion.Euler(0f, -90f, 0f));

            MaterialesBase.Caja("BaseFogon", c, 0f, 0.44f, 0f, 1.40f, 0.88f, 0.88f, piedra, true);
            MaterialesBase.Caja("EncimeraFogon", c, 0f, 0.90f, 0f, 1.48f, 0.08f, 0.94f, piedraClara, false);
            MaterialesBase.Caja("BocaHogar", c, 0f, 0.34f, -0.43f, 0.58f, 0.42f, 0.08f, hierro, false);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "CalderoFrito", c, new Vector3(-0.22f, 1.08f, 0f), new Vector3(0.58f, 0.14f, 0.58f), hierro, false);
            if (prefabOlla)
                ConstruirMercadoEscondites.InstanciarPrefabAux(prefabOlla, c, new Vector3(0.36f, 0.94f, 0.02f), 20f, "OllaDelArroz", conColision: false);
            else
                MaterialesBase.Pieza(PrimitiveType.Cylinder, "OllaDelArroz", c, new Vector3(0.36f, 1.06f, 0.02f), new Vector3(0.36f, 0.12f, 0.36f), maderaOsc, false);

            SinSombra(MaterialesBase.Caja("CucharonMadera", c, 0.46f, 1.24f, 0.06f, 0.04f, 0.42f, 0.04f, maderaOsc, false))
                .localRotation = Quaternion.Euler(14f, 0f, -24f);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "ChimeneaBase", c, new Vector3(0f, 1.65f, 0.30f), new Vector3(0.26f, 0.72f, 0.26f), hierro, false);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "ChimeneaTubo", c, new Vector3(0f, 2.75f, 0.30f), new Vector3(0.20f, 0.58f, 0.20f), hierro, false);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "Sombrerete", c, new Vector3(0f, 3.36f, 0.30f), new Vector3(0.42f, 0.04f, 0.42f), hierro, false);
        }

        /// <summary>Crea un girasol en maceta (estrictamente SIN cara) y devuelve el pivote de la flor para animarlo.</summary>
        static Transform CrearGirasolEnMaceta(
            Transform padre, string nombre, Vector3 pos, float giroY, float escala, bool conPedestal, MaterialesRecovecos mr)
        {
            Transform g = MaterialesBase.Contenedor(nombre, padre);
            g.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));

            float yPlanta = 0f;
            if (conPedestal)
            {
                MaterialesBase.Caja("PedestalGirasol", g, 0f, 0.16f, 0f, 0.62f, 0.32f, 0.62f, mr.MaderaOsc, true);
                yPlanta = 0.32f;
            }

            Transform planta = MaterialesBase.Contenedor("PlantaGirasol", g);
            planta.localPosition = new Vector3(0f, yPlanta, 0f);
            planta.localScale = Vector3.one * escala;

            Mesh maceta = MallasRecovecosMercado.MacetaBarro();
            MaterialesBase.Malla("Maceta", planta, maceta, Vector3.zero, 0f, Vector3.one, mr.Barro);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Tierra", planta, new Vector3(0f, 0.39f, 0f), new Vector3(0.42f, 0.03f, 0.42f), mr.Hierro, false));

            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "TalloA", planta, new Vector3(0f, 0.68f, 0f), new Vector3(0.06f, 0.30f, 0.06f), mr.Hoja, false))
                .localRotation = Quaternion.Euler(0f, 0f, -4f);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "TalloB", planta, new Vector3(0.03f, 1.16f, 0.03f), new Vector3(0.05f, 0.28f, 0.05f), mr.Hoja, false))
                .localRotation = Quaternion.Euler(6f, 0f, -6f);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "TalloC", planta, new Vector3(0.06f, 1.56f, 0.08f), new Vector3(0.045f, 0.20f, 0.045f), mr.Hoja, false))
                .localRotation = Quaternion.Euler(14f, 0f, -3f);

            SinSombra(MaterialesBase.Caja("HojaIzq", planta, -0.18f, 0.86f, 0.02f, 0.34f, 0.035f, 0.16f, mr.Hoja, false))
                .localRotation = Quaternion.Euler(14f, 12f, 24f);
            SinSombra(MaterialesBase.Caja("HojaDer", planta, 0.21f, 1.18f, 0.04f, 0.32f, 0.035f, 0.15f, mr.Hoja, false))
                .localRotation = Quaternion.Euler(-10f, -14f, -26f);

            Transform flor = MaterialesBase.Contenedor("FlorGirasol", planta);
            flor.localPosition = new Vector3(0.07f, 1.72f, 0.16f);
            flor.localRotation = Quaternion.Euler(12f, 0f, 0f);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "DiscoLiso", flor, Vector3.zero, new Vector3(0.38f, 0.04f, 0.38f), mr.Hierro, false))
                .localRotation = Quaternion.Euler(90f, 0f, 0f);
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Caliz", flor, new Vector3(0f, 0f, -0.05f), new Vector3(0.28f, 0.04f, 0.28f), mr.Hoja, false))
                .localRotation = Quaternion.Euler(90f, 0f, 0f);

            const int nPet = 16;
            for (int i = 0; i < nPet; i++)
            {
                float ang = i * Mathf.PI * 2f / nPet;
                Transform pet = SinSombra(MaterialesBase.Caja("Petalo_" + i, flor,
                    Mathf.Cos(ang) * 0.27f, Mathf.Sin(ang) * 0.27f, 0.01f, 0.20f, 0.078f, 0.022f, mr.ManchaA, false));
                pet.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
            }
            return flor;
        }

        static void CrearEscaleraDeMano(Transform padre, string nombre, Vector3 pos, float giroY, Material madera, Material maderaOsc)
        {
            Transform e = MaterialesBase.Contenedor(nombre, padre);
            e.SetPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            Transform incl = MaterialesBase.Contenedor("TramoEscalera", e);
            incl.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            SinSombra(MaterialesBase.Caja("LargueroI", incl, -0.24f, 1.45f, 0f, 0.06f, 2.90f, 0.08f, maderaOsc, false));
            SinSombra(MaterialesBase.Caja("LargueroD", incl, 0.24f, 1.45f, 0f, 0.06f, 2.90f, 0.08f, maderaOsc, false));
            for (int i = 0; i < 8; i++)
                SinSombra(MaterialesBase.Caja("Peldano_" + i, incl, 0f, 0.32f + i * 0.33f, 0f, 0.48f, 0.05f, 0.05f, madera, false));
        }

        static void CrearBotePintura(Transform padre, string nombre, Vector3 pos, Material lata, Material pintura, Material pincel)
        {
            Transform b = MaterialesBase.Contenedor(nombre, padre);
            b.localPosition = pos;
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Lata", b, new Vector3(0f, 0.16f, 0f), new Vector3(0.24f, 0.16f, 0.24f), lata, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Color", b, new Vector3(0f, 0.31f, 0f), new Vector3(0.21f, 0.02f, 0.21f), pintura, false));
            SinSombra(MaterialesBase.Pieza(PrimitiveType.Cylinder, "Pincel", b, new Vector3(0.04f, 0.42f, 0.02f), new Vector3(0.03f, 0.18f, 0.03f), pincel, false))
                .localRotation = Quaternion.Euler(18f, 0f, -18f);
        }

        static void InstanciarPrefabOpcional(
            string ruta, Transform padre, Vector3 pos, float giroY, string nombre, bool conColision, float escala = 1f)
        {
            GameObject pref = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (!pref) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, giroY, 0f));
            go.transform.localScale = Vector3.one * escala;
            if (!conColision)
                foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                if (escala < 0.8f) r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
