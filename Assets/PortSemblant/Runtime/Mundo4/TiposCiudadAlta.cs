using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Mundo4
{
    /// <summary>
    /// Etapas visibles de progresión en Ciudad Alta («¿Quién le puso ese nombre?»):
    /// Enseñar en el banco, complicar en la grúa con algo de barrios anteriores,
    /// torcer con la Silueta juntando firmas iguales en la plaza (dos grupos sin borrar ninguno)
    /// y abrir el cierre hacia la oficina vacía, el balcón y el Barrio Viejo.
    /// </summary>
    public enum ActoCiudadAlta
    {
        BancoUmbral = 1,
        GruaDesarrollo = 2,
        PlazaDisputa = 3,
        OficinaYBalcon = 4,
    }

    public enum NombreEnDisputa
    {
        Ninguno = 0,
        Banc12 = 1,
        ElMirador = 2,
        Grue407 = 3,
        LaGarua = 4,
        PortSemblant = 5,
        LaOtraOrilla = 6,
        ProduitDeFrance = 7,
        CanaYSal = 8,
    }

    /// <summary>
    /// Cada persona de Ciudad Alta se suma por una razón distinta que hay que atender
    /// caminando con la línea y un solo botón, sin detener el mundo.
    /// </summary>
    public enum RazonDeSuma
    {
        /// <summary>Se suma al invitarla de frente con la línea (caso seguro de enseñanza).</summary>
        InvitacionFranca = 0,

        /// <summary>No camina sola: se suma cuando la figura ya lleva al menos otra voz en la fila.</summary>
        RequiereCompania = 1,

        /// <summary>Tiene un cartel o folleto impreso estorbando; pide tirar de él con la línea primero (Mercado).</summary>
        DespejarCartelImpreso = 2,

        /// <summary>Pide que la figura toque antes con la línea la referencia real del lugar (gancho, placa, atril, caja).</summary>
        TocarReferenciaDelLugar = 3,

        /// <summary>Rechaza las prisas del catálogo: pide acercarse con calma un instante antes de invitar.</summary>
        PasoPausado = 4,

        /// <summary>Solo camina si ya se escuchó o pintó en el suelo el otro nombre, para no borrar a nadie.</summary>
        EscucharOtroNombrePrimero = 5,
    }

    public enum EstadoVozHabitante
    {
        Esperando = 0,
        Siguiendo = 1,
        SosteniendoEnDestino = 2,
    }

    /// <summary>
    /// Cada equivocación produce una escena visible que explica qué pasó, sin derrota ni atasco.
    /// </summary>
    public enum MotivoEscenaError
    {
        Ninguno = 0,
        FaltaCompania = 1,
        EstorbaCartelImpreso = 2,
        FaltaReferenciaDelLugar = 3,
        DemasiadaPrisa = 4,
        FaltaOtroNombreAntes = 5,
        UnaSolaVozNoBasta = 6,
        FirmasRepetidasNoVencenSilueta = 7,
        IntentoBorrarOtroGrupo = 8,
        FaltaDistinguirCajaGemela = 9,
        FaltanLosDosGruposEnPlaza = 10,
    }

    public enum UsoNombreCiudad
    {
        Ninguno = 0,
        Biblioteca = 1,
        Plaza = 2,
    }

    /// <summary>Identificadores fijos de signos y personas del Mundo 4 (nunca alterar).</summary>
    public static class IdsCiudadAlta
    {
        public const string IdMundo = "mundo-4";

        public const string SignoUmbralBanco = "umbral-banco";
        public const string SignoDesarrolloGrua = "desarrollo-grua";
        public const string SignoClaveNombreCiudad = "nombre-ciudad";
        public const string SignoRelecturaCaja = "relectura-sello-caja";

        public const string PersonaRespaldoPlacaBanco = "respaldo-placa-banco";
        public const string PersonaRespaldoNombreBanco = "respaldo-nombre-banco";
        public const string PersonaQuienUsaBanco = "quien-usa-banco";

        public const string PersonaTrabajadorGruaA = "trabajador-grua-a";
        public const string PersonaTrabajadorGruaB = "trabajador-grua-b";
        public const string PersonaQuienMantieneGrua = "quien-mantiene-grua";

        public const string PersonaRespaldoPortSemblant = "respaldo-port-semblant";
        public const string PersonaRespaldoLaOtraOrilla = "respaldo-la-otra-orilla";
        public const string PersonaQuienCuidaBiblioteca = "quien-cuida-biblioteca";
        public const string PersonaQuienCantaPlaza = "quien-canta-plaza";
        public const string PersonaAmbienteLectorBib = "ambiente-lector-bib";
        public const string PersonaAmbienteVecinoQuiosco = "ambiente-vecino-quiosco";
        public const string PersonaAmbienteMandaA = "ambiente-manda-a";
        public const string PersonaAmbienteMandaB = "ambiente-manda-b";

        public const string PersonaRespaldoSelloAduana = "respaldo-sello-aduana";
        public const string PersonaRespaldoSelloCarga = "respaldo-sello-carga";
        public const string PersonaQuienAnotaCaja = "quien-anota-caja";

        public const string IdPaletaBiblioteca = "biblioteca";
        public const string IdPaletaPlaza = "plaza";
        public const string IdFormaDosNombres = "dos-nombres";
        public const string IdFormaPlazaCanto = "plaza-canto";
        public const string IdFormaSaco = "saco";

        public const string RefBancoPlaca = "ref-banco-placa";
        public const string RefGruaGancho = "ref-grua-gancho";
        public const string RefGruaCajaGemela = "ref-grua-caja-gemela";
        public const string RefPlazaAtril = "ref-plaza-atril";
        public const string RefPlazaQuiosco = "ref-plaza-quiosco";
        public const string RefCajaManchas = "ref-caja-manchas";

        public static string IdSignoDeNombre(NombreEnDisputa nombre) => nombre switch
        {
            NombreEnDisputa.Banc12 or NombreEnDisputa.ElMirador => SignoUmbralBanco,
            NombreEnDisputa.Grue407 or NombreEnDisputa.LaGarua => SignoDesarrolloGrua,
            NombreEnDisputa.PortSemblant or NombreEnDisputa.LaOtraOrilla => SignoClaveNombreCiudad,
            NombreEnDisputa.ProduitDeFrance or NombreEnDisputa.CanaYSal => SignoRelecturaCaja,
            _ => string.Empty,
        };

        public static NombreEnDisputa NombreOpuesto(NombreEnDisputa nombre) => nombre switch
        {
            NombreEnDisputa.Banc12 => NombreEnDisputa.ElMirador,
            NombreEnDisputa.ElMirador => NombreEnDisputa.Banc12,
            NombreEnDisputa.Grue407 => NombreEnDisputa.LaGarua,
            NombreEnDisputa.LaGarua => NombreEnDisputa.Grue407,
            NombreEnDisputa.PortSemblant => NombreEnDisputa.LaOtraOrilla,
            NombreEnDisputa.LaOtraOrilla => NombreEnDisputa.PortSemblant,
            NombreEnDisputa.ProduitDeFrance => NombreEnDisputa.CanaYSal,
            NombreEnDisputa.CanaYSal => NombreEnDisputa.ProduitDeFrance,
            _ => NombreEnDisputa.Ninguno,
        };

        public static string TextoVisibleNombre(NombreEnDisputa nombre) => nombre switch
        {
            NombreEnDisputa.Banc12 => "Banc N° 12",
            NombreEnDisputa.ElMirador => "El Mirador",
            NombreEnDisputa.Grue407 => "Grue N° 407",
            NombreEnDisputa.LaGarua => "La Garúa",
            NombreEnDisputa.PortSemblant => "Port-Semblant",
            NombreEnDisputa.LaOtraOrilla => "La Otra Orilla",
            NombreEnDisputa.ProduitDeFrance => "Produit de France",
            NombreEnDisputa.CanaYSal => "Caña y Sal",
            _ => string.Empty,
        };
    }

    [Serializable]
    public sealed class FichaVozCiudadAlta
    {
        public string idPersona;
        public string idSigno;
        public NombreEnDisputa nombreQueDice;
        public RazonDeSuma razon;
        public string idReferenciaAsociada;
        public string idCartelEstorbo;
        public int variantePosicion;
        public bool esOpcionalDeTerritorio;
        public EstadoVozHabitante estado = EstadoVozHabitante.Esperando;
        public bool cartelDespejado;
        public bool pausaCumplida;
        public float tiempoCalmaAcumulado;
    }

    [Serializable]
    public sealed class TrazoSueloCiudadAlta
    {
        public int id;
        public float x;
        public float z;
        public string idSigno;
        public NombreEnDisputa nombre;
        public bool esImpresoSilueta;
        public int vocesDistintasAlPintar;
        public float intensidad = 1f;
    }

    [Serializable]
    public sealed class EscenaErrorCiudadAlta
    {
        public MotivoEscenaError motivo;
        public string idPersona;
        public string idSigno;
        public string claveTexto;
        public float instante;
    }

    [Serializable]
    public sealed class EstadoCiudadAltaGuardado
    {
        public int version = 1;
        public int semilla;
        public bool bancoRehecho;
        public bool gruaRehecha;
        public bool plazaRehecha;
        public bool cajaRehecha;
        public int usoNombreCiudad;
        public bool cajaGemelaDistinguida;
        public bool siluetaActiva;
        public int firmasImpresasSilueta;
        public List<string> referenciasTocadas = new();
        public List<string> cartelesDespejados = new();
        public List<string> vocesSosteniendo = new();
        public List<string> vocesSiguiendo = new();
        public List<TrazoSueloCiudadAlta> trazosSuelo = new();

        public void Normalizar()
        {
            referenciasTocadas ??= new List<string>();
            cartelesDespejados ??= new List<string>();
            vocesSosteniendo ??= new List<string>();
            vocesSiguiendo ??= new List<string>();
            trazosSuelo ??= new List<TrazoSueloCiudadAlta>();
        }
    }
}
