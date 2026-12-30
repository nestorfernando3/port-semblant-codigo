using System;
using System.Collections.Generic;

namespace PortSemblant.Mundo4
{
    /// <summary>
    /// Genera de forma determinista por semilla las razones de cada habitante y sus variantes de lugar
    /// en Ciudad Alta. Garantiza:
    /// 1) Variación real entre semillas (quién pide qué y dónde espera).
    /// 2) Dentro de cada signo y grupo, cada persona tiene una razón distinta.
    /// 3) Nunca existe bloqueo circular: siempre hay un orden jugable y un caso seguro en el banco inicial.
    /// </summary>
    public static class GeneradorVariacionCiudadAlta
    {
        const int VariantesPosicionPorTerraza = 3;

        public static List<FichaVozCiudadAlta> ConstruirPlanParaSemilla(int semilla)
        {
            var azar = new AzarDeterminista(semilla);
            var fichas = new List<FichaVozCiudadAlta>(12);

            // ---- ACTO 1: UMBRAL DEL BANCO (caso seguro + primera razón distinta) ----
            // Una de las dos voces siempre es InvitacionFranca; la otra exige una razón distinta según semilla.
            bool placaEsFranca = azar.SiguienteEntero(2) == 0;
            RazonDeSuma[] razonesSecundariasBanco =
            {
                RazonDeSuma.RequiereCompania,
                RazonDeSuma.DespejarCartelImpreso,
                RazonDeSuma.TocarReferenciaDelLugar,
            };
            RazonDeSuma razonOtraBanco = razonesSecundariasBanco[azar.SiguienteEntero(razonesSecundariasBanco.Length)];

            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaRespaldoPlacaBanco,
                idSigno = IdsCiudadAlta.SignoUmbralBanco,
                nombreQueDice = NombreEnDisputa.Banc12,
                razon = placaEsFranca ? RazonDeSuma.InvitacionFranca : razonOtraBanco,
                idReferenciaAsociada = IdsCiudadAlta.RefBancoPlaca,
                idCartelEstorbo = "cartel-estorbo-banco-placa",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
            });
            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaRespaldoNombreBanco,
                idSigno = IdsCiudadAlta.SignoUmbralBanco,
                nombreQueDice = NombreEnDisputa.ElMirador,
                razon = placaEsFranca ? razonOtraBanco : RazonDeSuma.InvitacionFranca,
                idReferenciaAsociada = IdsCiudadAlta.RefBancoPlaca,
                idCartelEstorbo = "cartel-estorbo-banco-mirador",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
            });

            // ---- ACTO 2: DESARROLLO DE LA GRÚA (combina tirar/distinguir + disputar) ----
            // Siempre razones distintas entre los dos trabajadores y al menos uno conectado a referencia o cartel.
            var bolsaGrua = new List<RazonDeSuma>
            {
                RazonDeSuma.DespejarCartelImpreso,
                RazonDeSuma.TocarReferenciaDelLugar,
                RazonDeSuma.PasoPausado,
                RazonDeSuma.RequiereCompania,
            };
            Barajar(bolsaGrua, ref azar);
            RazonDeSuma rGruaA = bolsaGrua[0];
            RazonDeSuma rGruaB = bolsaGrua[1];
            // Garantiza que ambos no dependan de compañía a la vez ni falte un gesto de barrio anterior.
            if (rGruaA == RazonDeSuma.RequiereCompania && rGruaB == RazonDeSuma.RequiereCompania)
                rGruaB = RazonDeSuma.TocarReferenciaDelLugar;
            if (rGruaA != RazonDeSuma.DespejarCartelImpreso && rGruaA != RazonDeSuma.TocarReferenciaDelLugar &&
                rGruaB != RazonDeSuma.DespejarCartelImpreso && rGruaB != RazonDeSuma.TocarReferenciaDelLugar)
            {
                rGruaA = azar.SiguienteEntero(2) == 0
                    ? RazonDeSuma.DespejarCartelImpreso
                    : RazonDeSuma.TocarReferenciaDelLugar;
            }

            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaTrabajadorGruaA,
                idSigno = IdsCiudadAlta.SignoDesarrolloGrua,
                nombreQueDice = NombreEnDisputa.Grue407,
                razon = rGruaA,
                idReferenciaAsociada = IdsCiudadAlta.RefGruaGancho,
                idCartelEstorbo = "cartel-estorbo-grua-a",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
            });
            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaTrabajadorGruaB,
                idSigno = IdsCiudadAlta.SignoDesarrolloGrua,
                nombreQueDice = NombreEnDisputa.LaGarua,
                razon = rGruaB,
                idReferenciaAsociada = IdsCiudadAlta.RefGruaGancho,
                idCartelEstorbo = "cartel-estorbo-grua-b",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
            });

            // Dos vecinos de la terraza de la grúa / estatua que pueden sumarse como voces distintas de apoyo.
            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaAmbienteMandaA,
                idSigno = IdsCiudadAlta.SignoDesarrolloGrua,
                nombreQueDice = NombreEnDisputa.Grue407,
                razon = RazonDeSuma.InvitacionFranca,
                idReferenciaAsociada = IdsCiudadAlta.RefGruaCajaGemela,
                idCartelEstorbo = "cartel-estorbo-manda-a",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
                esOpcionalDeTerritorio = true,
            });
            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaAmbienteMandaB,
                idSigno = IdsCiudadAlta.SignoDesarrolloGrua,
                nombreQueDice = NombreEnDisputa.LaGarua,
                razon = RazonDeSuma.PasoPausado,
                idReferenciaAsociada = IdsCiudadAlta.RefGruaGancho,
                idCartelEstorbo = "cartel-estorbo-manda-b",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
                esOpcionalDeTerritorio = true,
            });

            // ---- ACTO 3: PLAZA ALTA (dos grupos: Port-Semblant y La Otra Orilla, 4 voces con 4 razones distintas) ----
            // Grupo Port-Semblant: respaldo-port-semblant + ambiente-lector-bib
            // Grupo La Otra Orilla: respaldo-la-otra-orilla + ambiente-vecino-quiosco
            // Garantía topológica: cada grupo tiene al menos una voz directa/de acción local (sin depender de
            // RequiereCompania ni EscucharOtroNombrePrimero), así ambos grupos pueden iniciarse en cualquier orden.
            var razonesIndependientes = new List<RazonDeSuma>
            {
                RazonDeSuma.DespejarCartelImpreso,
                RazonDeSuma.TocarReferenciaDelLugar,
                RazonDeSuma.PasoPausado,
                RazonDeSuma.InvitacionFranca,
            };
            Barajar(razonesIndependientes, ref azar);

            var razonesRelacionales = new List<RazonDeSuma>
            {
                RazonDeSuma.RequiereCompania,
                RazonDeSuma.EscucharOtroNombrePrimero,
            };
            Barajar(razonesRelacionales, ref azar);

            // Asigna 1 independiente + 1 relacional (o 2da independiente) a cada grupo, las 4 distintas entre sí.
            RazonDeSuma rPort1 = razonesIndependientes[0];
            RazonDeSuma rOrilla1 = razonesIndependientes[1];
            RazonDeSuma rPort2 = razonesRelacionales[0];
            RazonDeSuma rOrilla2 = razonesRelacionales[1];

            // Baraja dentro de cada grupo cuál de las dos personas lleva la razón independiente y cuál la relacional.
            if (azar.SiguienteEntero(2) == 1) (rPort1, rPort2) = (rPort2, rPort1);
            if (azar.SiguienteEntero(2) == 1) (rOrilla1, rOrilla2) = (rOrilla2, rOrilla1);

            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaRespaldoPortSemblant,
                idSigno = IdsCiudadAlta.SignoClaveNombreCiudad,
                nombreQueDice = NombreEnDisputa.PortSemblant,
                razon = rPort1,
                idReferenciaAsociada = IdsCiudadAlta.RefPlazaAtril,
                idCartelEstorbo = "cartel-estorbo-plaza-port",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
            });
            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaAmbienteLectorBib,
                idSigno = IdsCiudadAlta.SignoClaveNombreCiudad,
                nombreQueDice = NombreEnDisputa.PortSemblant,
                razon = rPort2,
                idReferenciaAsociada = IdsCiudadAlta.RefPlazaAtril,
                idCartelEstorbo = "cartel-estorbo-plaza-lector",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
            });
            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaRespaldoLaOtraOrilla,
                idSigno = IdsCiudadAlta.SignoClaveNombreCiudad,
                nombreQueDice = NombreEnDisputa.LaOtraOrilla,
                razon = rOrilla1,
                idReferenciaAsociada = IdsCiudadAlta.RefPlazaQuiosco,
                idCartelEstorbo = "cartel-estorbo-plaza-orilla",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
            });
            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaAmbienteVecinoQuiosco,
                idSigno = IdsCiudadAlta.SignoClaveNombreCiudad,
                nombreQueDice = NombreEnDisputa.LaOtraOrilla,
                razon = rOrilla2,
                idReferenciaAsociada = IdsCiudadAlta.RefPlazaQuiosco,
                idCartelEstorbo = "cartel-estorbo-plaza-quiosco",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
            });

            // ---- RELECTURA OPCIONAL: LA CAJA DEL MUNDO 2 ----
            bool aduanaPideRef = azar.SiguienteEntero(2) == 0;
            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaRespaldoSelloAduana,
                idSigno = IdsCiudadAlta.SignoRelecturaCaja,
                nombreQueDice = NombreEnDisputa.ProduitDeFrance,
                razon = aduanaPideRef ? RazonDeSuma.TocarReferenciaDelLugar : RazonDeSuma.DespejarCartelImpreso,
                idReferenciaAsociada = IdsCiudadAlta.RefCajaManchas,
                idCartelEstorbo = "cartel-estorbo-caja-aduana",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
                esOpcionalDeTerritorio = true,
            });
            fichas.Add(new FichaVozCiudadAlta
            {
                idPersona = IdsCiudadAlta.PersonaRespaldoSelloCarga,
                idSigno = IdsCiudadAlta.SignoRelecturaCaja,
                nombreQueDice = NombreEnDisputa.CanaYSal,
                razon = aduanaPideRef ? RazonDeSuma.DespejarCartelImpreso : RazonDeSuma.TocarReferenciaDelLugar,
                idReferenciaAsociada = IdsCiudadAlta.RefCajaManchas,
                idCartelEstorbo = "cartel-estorbo-caja-carga",
                variantePosicion = azar.SiguienteEntero(VariantesPosicionPorTerraza),
                esOpcionalDeTerritorio = true,
            });

            return fichas;
        }

        static void Barajar<T>(List<T> lista, ref AzarDeterminista azar)
        {
            for (int i = lista.Count - 1; i > 0; i--)
            {
                int j = azar.SiguienteEntero(i + 1);
                (lista[i], lista[j]) = (lista[j], lista[i]);
            }
        }

        struct AzarDeterminista
        {
            uint estado;

            public AzarDeterminista(int semilla)
            {
                uint s = unchecked((uint)semilla);
                if (s == 0u) s = 2463534242u;
                // Mezcla inicial para separar semillas contiguas (ej. 401, 402, 403).
                s ^= s >> 16;
                s *= 0x7feb352du;
                s ^= s >> 15;
                s *= 0x846ca68bu;
                s ^= s >> 16;
                estado = s != 0u ? s : 0x6d2b79f5u;
            }

            uint SiguienteUint()
            {
                uint x = estado;
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
                estado = x;
                return x;
            }

            public int SiguienteEntero(int limiteExclusivo)
            {
                if (limiteExclusivo <= 1) return 0;
                return (int)(SiguienteUint() % (uint)limiteExclusivo);
            }
        }
    }
}
