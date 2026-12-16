using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WellRoute.Arquitecture.Auditoria;
using WellRoute.DataAccess.Context;
using WellRoute.Models.Dtos;
using WellRoute.Models.Entities;

namespace WellRoute.Arquitecture.MiMundo;

public interface IMiMundoService
{
    Task<ResumenMundoDto> ObtenerAsync(
        int usuarioId,
        CancellationToken ct);

    Task<ResultadoOperacion<bool>> GuardarAsync(
        int usuarioId,
        string? codigo,
        bool visitado,
        CancellationToken ct);
}

public sealed class MiMundoService(
    WellRouteDbContext db,
    ICatalogoPaises catalogo,
    IAuditoriaService auditoria) : IMiMundoService
{
    public async Task<ResumenMundoDto> ObtenerAsync(
        int usuarioId,
        CancellationToken ct)
    {
        // Solo se consultan las marcas de esta cuenta.
        var codigos = await db.PaisesVisitados
            .AsNoTracking()
            .Where(p => p.UsuarioID == usuarioId)
            .Select(p => p.CodigoPais)
            .ToListAsync(ct);

        var visitados = codigos.ToHashSet(StringComparer.Ordinal);

        var paises = catalogo.Todos
            .Select(p => new PaisMapaDto
            {
                Codigo = p.Codigo,
                CodigoNumerico = p.CodigoNumerico,
                Nombre = p.Nombre,
                Continente = p.Continente,
                Latitud = p.Latitud,
                Longitud = p.Longitud,
                Visitado = visitados.Contains(p.Codigo)
            })
            .ToList();

        var continentes = paises
            .GroupBy(p => p.Continente)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var total = g.Count();
                var cantidadVisitados = g.Count(p => p.Visitado);

                return new ProgresoContinenteDto
                {
                    Nombre = g.Key,
                    Total = total,
                    Visitados = cantidadVisitados,
                    Porcentaje = CalcularPorcentaje(
                        cantidadVisitados,
                        total)
                };
            })
            .ToList();

        var totalVisitados = paises.Count(p => p.Visitado);

        return new ResumenMundoDto
        {
            TotalPaises = paises.Count,
            Visitados = totalVisitados,
            Porcentaje = CalcularPorcentaje(
                totalVisitados,
                paises.Count),
            Paises = paises,
            Continentes = continentes
        };
    }

    public async Task<ResultadoOperacion<bool>> GuardarAsync(
        int usuarioId,
        string? codigo,
        bool visitado,
        CancellationToken ct)
    {
        var pais = catalogo.Buscar(codigo);

        if (pais is null)
        {
            return ResultadoOperacion<bool>.Fallo(
                EstadoOperacion.Invalido,
                "El país seleccionado no pertenece al catálogo.");
        }

        if (visitado)
        {
            var existe = await db.PaisesVisitados
                .AnyAsync(p =>
                    p.UsuarioID == usuarioId &&
                    p.CodigoPais == pais.Codigo,
                    ct);

            // Repetir la misma solicitud no duplica la visita.
            if (existe)
                return ResultadoOperacion<bool>.Ok(true);

            var visita = new PaisVisitado
            {
                UsuarioID = usuarioId,
                CodigoPais = pais.Codigo,
                FechaRegistroUtc = DateTime.UtcNow
            };

            db.PaisesVisitados.Add(visita);

            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException
                {
                    Number: 2601 or 2627
                })
            {
                // Otra petición pudo registrar la misma visita
                // entre la comprobación anterior y el INSERT.
                db.Entry(visita).State = EntityState.Detached;

                var yaRegistrada = await db.PaisesVisitados
                    .AsNoTracking()
                    .AnyAsync(p =>
                        p.UsuarioID == usuarioId &&
                        p.CodigoPais == pais.Codigo,
                        ct);

                if (!yaRegistrada)
                    throw;

                return ResultadoOperacion<bool>.Ok(true);
            }

            await auditoria.RegistrarAsync(
                "MiMundo",
                "MarcarVisitado",
                "PaisVisitado",
                pais.Codigo,
                $"País marcado como visitado: {pais.Nombre}");
        }
        else
        {
            var eliminadas = await db.PaisesVisitados
                .Where(p =>
                    p.UsuarioID == usuarioId &&
                    p.CodigoPais == pais.Codigo)
                .ExecuteDeleteAsync(ct);

            if (eliminadas > 0)
            {
                await auditoria.RegistrarAsync(
                    "MiMundo",
                    "QuitarVisitado",
                    "PaisVisitado",
                    pais.Codigo,
                    $"Visita retirada: {pais.Nombre}");
            }
        }

        return ResultadoOperacion<bool>.Ok(true);
    }

    private static decimal CalcularPorcentaje(
        int visitados,
        int total)
    {
        return total == 0
            ? 0
            : Math.Round(visitados * 100m / total, 1);
    }
}