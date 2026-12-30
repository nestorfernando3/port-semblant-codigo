using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Mercado;
using UnityEngine;

namespace PortSemblant.Azoteas
{
    public readonly struct TurnoDialogoAzotea
    {
        public readonly string ClaveTexto;
        public readonly bool HablanteEsB;

        public TurnoDialogoAzotea(string claveTexto, bool hablanteEsB)
        {
            ClaveTexto = claveTexto ?? string.Empty;
            HablanteEsB = hablanteEsB;
        }
    }

    public readonly struct DialogoAzoteaElegido
    {
        public readonly string IdAzotea;
        public readonly bool EsVidaCotidiana;
        public readonly string IdOficio;
        public readonly string IdBusqueda;
        public readonly int IndiceEscondite;
        public readonly bool TieneVisionDirecta;
        public readonly TurnoDialogoAzotea[] Turnos;

        public DialogoAzoteaElegido(
            string idAzotea,
            bool esVidaCotidiana,
            string idOficio,
            string idBusqueda,
            int indiceEscondite,
            bool tieneVisionDirecta,
            TurnoDialogoAzotea[] turnos)
        {
            IdAzotea = idAzotea ?? string.Empty;
            EsVidaCotidiana = esVidaCotidiana;
            IdOficio = idOficio ?? string.Empty;
            IdBusqueda = idBusqueda ?? string.Empty;
            IndiceEscondite = indiceEscondite;
            TieneVisionDirecta = tieneVisionDirecta;
            Turnos = turnos ?? Array.Empty<TurnoDialogoAzotea>();
        }
    }

    public struct FotoMercadoAzotea
    {
        public int Semilla;
        public EstadoProgresoMercado Progreso;

        public bool GaviotaActiva;
        public bool GaviotaResuelta;
        public int IndiceGaviota;
        public bool VeGaviota;

        public bool SartenActiva;
        public bool SartenResuelta;
        public int IndiceSarten;
        public bool VeSarten;

        public bool HieloActiva;
        public bool HieloResuelta;
        public int IndiceLona;
        public bool VeLona;

        public bool AguaActiva;
        public bool AguaResuelta;
        public int IndiceBalde;
        public bool VeBalde;

        public bool ToldosActiva;
        public bool ToldosResuelta;
        public int IndiceToldo;
        public bool VeToldo;

        public string UltimoIdAyudaCalle;

        public readonly bool TodoResuelto => Progreso.Terminado;
    }

    /// <summary>
    /// Memoria de lo aprendido arriba en las dos azoteas del Mercado durante la partida actual:
    /// evita repeticiones entre azoteas y con la ayuda/charla de la calle, y se guarda sin contar como avance.
    /// </summary>
    public sealed class MemoriaPistasAzotea
    {
        readonly HashSet<string> oficiosContados = new(StringComparer.Ordinal);
        readonly HashSet<string> pistasContadas = new(StringComparer.Ordinal);
        readonly Dictionary<string, string> oficioPorAzotea = new(StringComparer.Ordinal);
        readonly Dictionary<string, string> pistaPorAzotea = new(StringComparer.Ordinal);
        int semillaActual;

        public int SemillaActual => semillaActual;
        public IReadOnlyCollection<string> OficiosContados => oficiosContados;
        public IReadOnlyCollection<string> PistasContadas => pistasContadas;

        public void Limpiar(int nuevaSemilla = 0)
        {
            semillaActual = nuevaSemilla;
            oficiosContados.Clear();
            pistasContadas.Clear();
            oficioPorAzotea.Clear();
            pistaPorAzotea.Clear();
        }

        public bool SincronizarSemilla(int semilla)
        {
            if (semilla == 0 || semilla == semillaActual) return false;
            Limpiar(semilla);
            return true;
        }

        public bool YaContoOficio(string idOficio) =>
            !string.IsNullOrEmpty(idOficio) && oficiosContados.Contains(idOficio);

        public bool YaContoPista(string idBusqueda) =>
            !string.IsNullOrEmpty(idBusqueda) && pistasContadas.Contains(idBusqueda);

        public bool AzoteaYaHabloPista(string idAzotea, out string idBusqueda) =>
            pistaPorAzotea.TryGetValue(idAzotea ?? string.Empty, out idBusqueda) && !string.IsNullOrEmpty(idBusqueda);

        public bool AzoteaYaHabloOficio(string idAzotea, out string idOficio) =>
            oficioPorAzotea.TryGetValue(idAzotea ?? string.Empty, out idOficio) && !string.IsNullOrEmpty(idOficio);

        public bool OtraAzoteaContoOficio(string idAzotea, string idOficio)
        {
            if (string.IsNullOrEmpty(idOficio)) return false;
            foreach (KeyValuePair<string, string> kv in oficioPorAzotea)
                if (!string.Equals(kv.Key, idAzotea, StringComparison.Ordinal) &&
                    string.Equals(kv.Value, idOficio, StringComparison.Ordinal))
                    return true;
            return false;
        }

        public bool OtraAzoteaContoPista(string idAzotea, string idBusqueda)
        {
            if (string.IsNullOrEmpty(idBusqueda)) return false;
            foreach (KeyValuePair<string, string> kv in pistaPorAzotea)
                if (!string.Equals(kv.Key, idAzotea, StringComparison.Ordinal) &&
                    string.Equals(kv.Value, idBusqueda, StringComparison.Ordinal))
                    return true;
            return false;
        }

        public bool RegistrarAprendido(in DialogoAzoteaElegido dialogo, DatosDeProgreso progreso)
        {
            if (dialogo.EsVidaCotidiana) return false;
            bool cambioGuardado = false;
            string prefijo = PrefijoSemilla(semillaActual);

            if (!string.IsNullOrEmpty(dialogo.IdOficio))
            {
                oficiosContados.Add(dialogo.IdOficio);
                oficioPorAzotea[dialogo.IdAzotea] = dialogo.IdOficio;
                if (progreso != null && progreso.RegistrarCharlaOida(prefijo + "of." + dialogo.IdOficio))
                    cambioGuardado = true;
            }

            if (!string.IsNullOrEmpty(dialogo.IdBusqueda))
            {
                pistasContadas.Add(dialogo.IdBusqueda);
                pistaPorAzotea[dialogo.IdAzotea] = dialogo.IdBusqueda;
                if (progreso != null && progreso.RegistrarCharlaOida(prefijo + "pi." + dialogo.IdBusqueda))
                    cambioGuardado = true;
            }

            if (progreso != null && (!string.IsNullOrEmpty(dialogo.IdOficio) || !string.IsNullOrEmpty(dialogo.IdBusqueda)))
            {
                string corto = LogicaPistasDeAzotea.NombreCorto(dialogo.IdAzotea);
                string tokenAsig = $"{prefijo}as.{corto}.{dialogo.IdOficio}.{dialogo.IdBusqueda}";
                if (progreso.RegistrarCharlaOida(tokenAsig))
                    cambioGuardado = true;
            }

            return cambioGuardado;
        }

        public void CargarDesdeProgreso(DatosDeProgreso progreso, int semilla)
        {
            Limpiar(semilla);
            if (progreso == null) return;
            progreso.NormalizarListas();
            if (progreso.charlasOidas == null) return;

            string prefijo = PrefijoSemilla(semilla);
            for (int i = 0; i < progreso.charlasOidas.Count; i++)
            {
                string entrada = progreso.charlasOidas[i];
                if (string.IsNullOrEmpty(entrada) || !entrada.StartsWith(prefijo, StringComparison.Ordinal))
                    continue;

                string resto = entrada.Substring(prefijo.Length);
                if (resto.StartsWith("of.", StringComparison.Ordinal))
                {
                    oficiosContados.Add(resto.Substring(3));
                }
                else if (resto.StartsWith("pi.", StringComparison.Ordinal))
                {
                    pistasContadas.Add(resto.Substring(3));
                }
                else if (resto.StartsWith("as.", StringComparison.Ordinal))
                {
                    string[] partes = resto.Substring(3).Split('.');
                    if (partes.Length >= 3)
                    {
                        string idAz = partes[0] == "sabana"
                            ? LogicaPistasDeAzotea.IdAzoteaSabana
                            : LogicaPistasDeAzotea.IdAzoteaTrenzar;
                        if (!string.IsNullOrEmpty(partes[1])) oficioPorAzotea[idAz] = partes[1];
                        if (!string.IsNullOrEmpty(partes[2])) pistaPorAzotea[idAz] = partes[2];
                    }
                }
            }
        }

        static string PrefijoSemilla(int semilla) => $"azotea.s{(semilla == 0 ? 4201 : semilla)}.";
    }

    /// <summary>
    /// Selección pura y determinista de lo que conversan las parejas de <c>azotea-mercado-sabana</c>
    /// y <c>azotea-mercado-trenzar</c> según el estado real del Mercado, la semilla y la línea de visión real.
    /// </summary>
    public static class LogicaPistasDeAzotea
    {
        public const string IdAzoteaSabana = "azotea-mercado-sabana";
        public const string IdAzoteaTrenzar = "azotea-mercado-trenzar";

        static readonly string[] OrdenOficiosSabana = { "seco", "hielo", "frito", "vivo", "umbral-cestas" };
        static readonly string[] OrdenOficiosTrenzar = { "frito", "vivo", "seco", "hielo", "umbral-cestas" };

        static readonly string[] OrdenBusquedasSabana = { "gaviota", "toldos-seco", "hielo", "sarten", "pescado-en-agua" };
        static readonly string[] OrdenBusquedasTrenzar = { "gaviota", "hielo", "pescado-en-agua", "sarten", "toldos-seco" };

        public static bool EsAzoteaDelMercado(string idAzotea) =>
            string.Equals(idAzotea, IdAzoteaSabana, StringComparison.Ordinal) ||
            string.Equals(idAzotea, IdAzoteaTrenzar, StringComparison.Ordinal);

        public static string NombreCorto(string idAzotea) =>
            string.Equals(idAzotea, IdAzoteaSabana, StringComparison.Ordinal) ? "sabana" : "trenzar";

        public static DialogoAzoteaElegido ElegirDialogo(
            string idAzotea,
            in FotoMercadoAzotea foto,
            MemoriaPistasAzotea memoria)
        {
            string corto = NombreCorto(idAzotea);
            if (foto.TodoResuelto)
                return ConstruirDialogoVida(idAzotea, corto);

            string idOficio = ElegirOficio(idAzotea, in foto, memoria);
            string idBusqueda = ElegirBusqueda(idAzotea, foto, memoria, out int indiceEscondite, out bool conVision);

            // Si esta azotea ya contó su oficio y su pista y no queda nada nuevo sin contar, conversan de su vida.
            if (string.IsNullOrEmpty(idOficio) && string.IsNullOrEmpty(idBusqueda))
                return ConstruirDialogoVida(idAzotea, corto);

            var turnos = new List<TurnoDialogoAzotea>(4);

            if (!string.IsNullOrEmpty(idOficio))
            {
                string claveOf = ClaveOficioBase(corto, idOficio);
                turnos.Add(new TurnoDialogoAzotea(claveOf + ".0", hablanteEsB: false));
                turnos.Add(new TurnoDialogoAzotea(claveOf + ".1", hablanteEsB: true));
            }

            if (!string.IsNullOrEmpty(idBusqueda))
            {
                string clavePista = ClavePistaParaEscondite(idBusqueda, indiceEscondite);
                string claveResp = ClaveRespuestaParaBusqueda(corto, idBusqueda);
                if (!string.IsNullOrEmpty(clavePista))
                    turnos.Add(new TurnoDialogoAzotea(clavePista, hablanteEsB: false));
                if (!string.IsNullOrEmpty(claveResp))
                    turnos.Add(new TurnoDialogoAzotea(claveResp, hablanteEsB: true));
            }

            if (turnos.Count == 0)
                return ConstruirDialogoVida(idAzotea, corto);

            return new DialogoAzoteaElegido(
                idAzotea,
                esVidaCotidiana: false,
                idOficio: idOficio,
                idBusqueda: idBusqueda,
                indiceEscondite: indiceEscondite,
                tieneVisionDirecta: conVision,
                turnos: turnos.ToArray());
        }

        public static string ClavePistaParaEscondite(string idBusqueda, int indiceEscondite)
        {
            switch (idBusqueda)
            {
                case "gaviota":
                    return "mercado.azotea.pista.gaviota." + Mathf.Clamp(indiceEscondite, 0, 4);
                case "sarten":
                    return "mercado.azotea.pista.sarten." + Mathf.Clamp(indiceEscondite / 2, 0, 3);
                case "hielo":
                    return "mercado.azotea.pista.hielo." + Mathf.Clamp(indiceEscondite, 0, 6);
                case "pescado-en-agua":
                    return "mercado.azotea.pista.agua." + Mathf.Clamp(indiceEscondite, 0, 5);
                case "toldos-seco":
                    return "mercado.azotea.pista.toldos." + Mathf.Clamp(indiceEscondite, 0, 4);
                default:
                    return string.Empty;
            }
        }

        public static string ClaveRespuestaParaBusqueda(string cortoAzotea, string idBusqueda) => idBusqueda switch
        {
            "gaviota" => $"mercado.azotea.{cortoAzotea}.resp.gaviota",
            "sarten" => $"mercado.azotea.{cortoAzotea}.resp.sarten",
            "hielo" => $"mercado.azotea.{cortoAzotea}.resp.hielo",
            "pescado-en-agua" => $"mercado.azotea.{cortoAzotea}.resp.agua",
            "toldos-seco" => $"mercado.azotea.{cortoAzotea}.resp.toldos",
            _ => string.Empty,
        };

        public static string ClaveOficioBase(string cortoAzotea, string idOficio) => idOficio switch
        {
            "seco" => $"mercado.azotea.{cortoAzotea}.oficio.seco",
            "frito" => $"mercado.azotea.{cortoAzotea}.oficio.frito",
            "hielo" => $"mercado.azotea.{cortoAzotea}.oficio.hielo",
            "vivo" => $"mercado.azotea.{cortoAzotea}.oficio.vivo",
            "umbral-cestas" => $"mercado.azotea.{cortoAzotea}.oficio.cestas",
            _ => string.Empty,
        };

        public static DialogoAzoteaElegido ConstruirDialogoVida(string idAzotea, string cortoAzotea) =>
            new(
                idAzotea,
                esVidaCotidiana: true,
                idOficio: string.Empty,
                idBusqueda: string.Empty,
                indiceEscondite: -1,
                tieneVisionDirecta: false,
                turnos: new[]
                {
                    new TurnoDialogoAzotea($"mercado.azotea.{cortoAzotea}.vida.0", hablanteEsB: false),
                    new TurnoDialogoAzotea($"mercado.azotea.{cortoAzotea}.vida.1", hablanteEsB: true),
                    new TurnoDialogoAzotea($"mercado.azotea.{cortoAzotea}.vida.2", hablanteEsB: false),
                });

        static string ElegirOficio(string idAzotea, in FotoMercadoAzotea foto, MemoriaPistasAzotea memoria)
        {
            bool esSabana = string.Equals(idAzotea, IdAzoteaSabana, StringComparison.Ordinal);
            string[] baseOrden = esSabana ? OrdenOficiosSabana : OrdenOficiosTrenzar;

            var sinResolver = new List<string>(5);
            if (!foto.Progreso.UmbralHecho)
            {
                // En acto 1, Sábana prioriza las cestas de la entrada; Trenzar cuenta un oficio de la nave.
                if (esSabana) sinResolver.Add("umbral-cestas");
                for (int i = 0; i < baseOrden.Length; i++)
                {
                    string of = baseOrden[i];
                    if (of == "umbral-cestas") continue;
                    if (!foto.Progreso.EstaPuestoPrincipalHecho(of)) sinResolver.Add(of);
                }
                if (!esSabana) sinResolver.Add("umbral-cestas");
            }
            else
            {
                int desplazamiento = Mathf.Abs(foto.Semilla) % 4;
                for (int k = 0; k < 4; k++)
                {
                    string of = baseOrden[(k + desplazamiento) % 4];
                    if (!foto.Progreso.EstaPuestoPrincipalHecho(of))
                        sinResolver.Add(of);
                }
            }

            if (sinResolver.Count == 0) return string.Empty;

            // 1. Oficio sin resolver que todavía nadie ha contado arriba.
            for (int i = 0; i < sinResolver.Count; i++)
            {
                string cand = sinResolver[i];
                if (memoria == null || (!memoria.YaContoOficio(cand) && !memoria.OtraAzoteaContoOficio(idAzotea, cand)))
                    return cand;
            }

            // 2. Si esta azotea aún no ha hablado y la otra ya contó el único oficio que queda,
            //    esta azotea puede dar su propia mirada (redacción distinta) sin repetirse a sí misma.
            if (memoria != null && !memoria.AzoteaYaHabloOficio(idAzotea, out _))
            {
                for (int i = 0; i < sinResolver.Count; i++)
                    if (!memoria.OtraAzoteaContoOficio(idAzotea, sinResolver[i]))
                        return sinResolver[i];
                return sinResolver[0];
            }

            // 3. Si esta azotea ya habló antes, nunca se repite.
            return string.Empty;
        }

        static string ElegirBusqueda(
            string idAzotea,
            FotoMercadoAzotea foto,
            MemoriaPistasAzotea memoria,
            out int indiceEscondite,
            out bool conVision)
        {
            indiceEscondite = -1;
            conVision = false;

            bool esSabana = string.Equals(idAzotea, IdAzoteaSabana, StringComparison.Ordinal);
            string[] baseOrden = esSabana ? OrdenBusquedasSabana : OrdenBusquedasTrenzar;

            var activas = new List<(string id, int idx, bool visible)>(5);
            int rot = foto.Progreso.UmbralHecho ? (Mathf.Abs(foto.Semilla * 3 + (esSabana ? 0 : 2)) % 4) : 0;

            void Evaluar(string id)
            {
                switch (id)
                {
                    case "gaviota":
                        if (foto.GaviotaActiva && !foto.GaviotaResuelta)
                            activas.Add(("gaviota", foto.IndiceGaviota, foto.VeGaviota));
                        break;
                    case "toldos-seco":
                        if (foto.ToldosActiva && !foto.ToldosResuelta)
                            activas.Add(("toldos-seco", foto.IndiceToldo, foto.VeToldo));
                        break;
                    case "hielo":
                        if (foto.HieloActiva && !foto.HieloResuelta)
                            activas.Add(("hielo", foto.IndiceLona, foto.VeLona));
                        break;
                    case "pescado-en-agua":
                        if (foto.AguaActiva && !foto.AguaResuelta)
                            activas.Add(("pescado-en-agua", foto.IndiceBalde, foto.VeBalde));
                        break;
                    case "sarten":
                        if (foto.SartenActiva && !foto.SartenResuelta)
                            activas.Add(("sarten", foto.IndiceSarten, foto.VeSarten));
                        break;
                }
            }

            if (!foto.Progreso.UmbralHecho)
            {
                Evaluar("gaviota");
            }
            else
            {
                // Recorre las 4 búsquedas de la nave en orden rotado distinto por azotea y semilla.
                for (int k = 0; k < 4; k++)
                    Evaluar(baseOrden[1 + ((k + rot) % 4)]);
            }

            if (activas.Count == 0) return string.Empty;

            bool NoContada(string id) =>
                memoria == null || (!memoria.YaContoPista(id) && !memoria.OtraAzoteaContoPista(idAzotea, id));
            bool NoRepetidaConCalle(string id) =>
                string.IsNullOrEmpty(foto.UltimoIdAyudaCalle) ||
                !string.Equals(foto.UltimoIdAyudaCalle, id, StringComparison.Ordinal);

            // Prioridad 1: activa, no contada aún, no repetida con la última ayuda de calle y CON línea de visión real.
            for (int i = 0; i < activas.Count; i++)
            {
                var c = activas[i];
                if (c.visible && NoContada(c.id) && NoRepetidaConCalle(c.id))
                {
                    indiceEscondite = c.idx;
                    conVision = true;
                    return c.id;
                }
            }

            // Prioridad 2: activa, no contada aún y no repetida con la última ayuda de calle.
            for (int i = 0; i < activas.Count; i++)
            {
                var c = activas[i];
                if (NoContada(c.id) && NoRepetidaConCalle(c.id))
                {
                    indiceEscondite = c.idx;
                    conVision = c.visible;
                    return c.id;
                }
            }

            // Prioridad 3: activa, no contada arriba (aunque haya salido en calle antes).
            for (int i = 0; i < activas.Count; i++)
            {
                var c = activas[i];
                if (NoContada(c.id))
                {
                    indiceEscondite = c.idx;
                    conVision = c.visible;
                    return c.id;
                }
            }

            // Todas las búsquedas activas ya fueron contadas arriba -> nunca repetir.
            return string.Empty;
        }
    }
}
