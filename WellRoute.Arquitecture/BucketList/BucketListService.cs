using Microsoft.EntityFrameworkCore;
using WellRoute.Arquitecture.Auditoria;
using WellRoute.Arquitecture.MiMundo;
using WellRoute.Arquitecture.Presupuestos;
using WellRoute.DataAccess.Context;
using WellRoute.Models.Dtos;
using WellRoute.Models.Entities;

namespace WellRoute.Arquitecture.BucketList;

public interface IBucketListService
{
    // Países del catálogo de Mi mundo, para el selector del formulario.
    IReadOnlyList<PaisOpcionDto> ListarPaises();

    Task<BucketListDto> ListarAsync(int usuarioId, string? categoria, string? estado, CancellationToken ct);

    Task<ResultadoOperacion<ExperienciaBucketDto>> ObtenerAsync(int usuarioId, int experienciaId, CancellationToken ct);

    Task<ResultadoOperacion<ExperienciaBucketDto>> CrearAsync(
        int usuarioId, GuardarExperienciaRequest solicitud, CancellationToken ct);

    Task<ResultadoOperacion<ExperienciaBucketDto>> ActualizarAsync(
        int usuarioId, int experienciaId, GuardarExperienciaRequest solicitud, CancellationToken ct);

    Task<ResultadoOperacion<bool>> EliminarAsync(int usuarioId, int experienciaId, CancellationToken ct);

    // Al marcarla como cumplida, el país también queda como visitado en Mi mundo.
    Task<ResultadoOperacion<bool>> MarcarAsync(int usuarioId, int experienciaId, bool cumplida, CancellationToken ct);

    // Crea un gasto estimado en el viaje elegido con el costo de la experiencia.
    Task<ResultadoOperacion<bool>> AgregarAlPresupuestoAsync(
        int usuarioId, int experienciaId, int viajeId, CancellationToken ct);
}

public sealed class BucketListService(
    WellRouteDbContext db,
    ICatalogoPaises catalogo,
    IMiMundoService miMundo,
    IPresupuestoService presupuesto,
    IAuditoriaService auditoria) : IBucketListService
{
    public IReadOnlyList<PaisOpcionDto> ListarPaises() =>
        catalogo.Todos
            .Select(p => new PaisOpcionDto { Codigo = p.Codigo, Nombre = p.Nombre })
            .ToList();

    public async Task<BucketListDto> ListarAsync(
        int usuarioId, string? categoria, string? estado, CancellationToken ct)
    {
        var cat = categoria is not null && CategoriasBucket.Todas.Contains(categoria)
            ? categoria
            : FiltrosBucket.Todas;

        var est = estado is not null && FiltrosBucket.Estados.Contains(estado)
            ? estado
            : FiltrosBucket.Todas;

        var todas = await db.ExperienciasBucket
            .AsNoTracking()
            .Include(e => e.Destino)
            .Where(e => e.UsuarioID == usuarioId)
            .OrderBy(e => e.FechaCreacion)
            .ThenBy(e => e.ExperienciaID)
            .ToListAsync(ct);

        var filtradas = todas
            .Where(e => cat == FiltrosBucket.Todas || e.Categoria == cat)
            .Where(e => est == FiltrosBucket.Todas ||
                        (est == FiltrosBucket.Pendientes ? !e.Cumplida : e.Cumplida))
            .Select(ADto)
            .ToList();

        return new BucketListDto
        {
            Experiencias = filtradas,
            Total = todas.Count,
            Cumplidas = todas.Count(e => e.Cumplida),
            Siguiente = todas.FirstOrDefault(e => !e.Cumplida)?.Titulo,
            Categoria = cat,
            Estado = est
        };
    }

    public async Task<ResultadoOperacion<ExperienciaBucketDto>> ObtenerAsync(
        int usuarioId, int experienciaId, CancellationToken ct)
    {
        var experiencia = await db.ExperienciasBucket
            .AsNoTracking()
            .Include(e => e.Destino)
            .FirstOrDefaultAsync(e => e.ExperienciaID == experienciaId && e.UsuarioID == usuarioId, ct);

        return experiencia is null
            ? ResultadoOperacion<ExperienciaBucketDto>.Fallo(EstadoOperacion.NoEncontrado, "La experiencia no existe.")
            : ResultadoOperacion<ExperienciaBucketDto>.Ok(ADto(experiencia));
    }

    public async Task<ResultadoOperacion<ExperienciaBucketDto>> CrearAsync(
        int usuarioId, GuardarExperienciaRequest solicitud, CancellationToken ct)
    {
        var error = await ValidarAsync(solicitud, ct);
        if (error is not null)
            return ResultadoOperacion<ExperienciaBucketDto>.Fallo(EstadoOperacion.Invalido, error);

        var experiencia = new ExperienciaBucket
        {
            UsuarioID = usuarioId,
            FechaCreacion = DateTime.UtcNow
        };
        Aplicar(experiencia, solicitud);

        db.ExperienciasBucket.Add(experiencia);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            ModulosBitacora.BucketList, AccionesBitacora.Crear,
            "ExperienciaBucket", experiencia.ExperienciaID.ToString(),
            $"Experiencia agregada: {experiencia.Titulo}");

        return ResultadoOperacion<ExperienciaBucketDto>.Ok(ADto(experiencia));
    }

    public async Task<ResultadoOperacion<ExperienciaBucketDto>> ActualizarAsync(
        int usuarioId, int experienciaId, GuardarExperienciaRequest solicitud, CancellationToken ct)
    {
        var experiencia = await db.ExperienciasBucket
            .FirstOrDefaultAsync(e => e.ExperienciaID == experienciaId && e.UsuarioID == usuarioId, ct);

        if (experiencia is null)
            return ResultadoOperacion<ExperienciaBucketDto>.Fallo(EstadoOperacion.NoEncontrado, "La experiencia no existe.");

        var error = await ValidarAsync(solicitud, ct);
        if (error is not null)
            return ResultadoOperacion<ExperienciaBucketDto>.Fallo(EstadoOperacion.Invalido, error);

        Aplicar(experiencia, solicitud);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            ModulosBitacora.BucketList, AccionesBitacora.Editar,
            "ExperienciaBucket", experiencia.ExperienciaID.ToString(),
            $"Experiencia actualizada: {experiencia.Titulo}");

        return ResultadoOperacion<ExperienciaBucketDto>.Ok(ADto(experiencia));
    }

    public async Task<ResultadoOperacion<bool>> EliminarAsync(int usuarioId, int experienciaId, CancellationToken ct)
    {
        var experiencia = await db.ExperienciasBucket
            .FirstOrDefaultAsync(e => e.ExperienciaID == experienciaId && e.UsuarioID == usuarioId, ct);

        // Si ya no estaba, el resultado es el mismo que se quería.
        if (experiencia is null)
            return ResultadoOperacion<bool>.Ok(true);

        var titulo = experiencia.Titulo;

        db.ExperienciasBucket.Remove(experiencia);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            ModulosBitacora.BucketList, AccionesBitacora.Eliminar,
            "ExperienciaBucket", experienciaId.ToString(), $"Experiencia eliminada: {titulo}");

        return ResultadoOperacion<bool>.Ok(true);
    }

    public async Task<ResultadoOperacion<bool>> MarcarAsync(
        int usuarioId, int experienciaId, bool cumplida, CancellationToken ct)
    {
        var experiencia = await db.ExperienciasBucket
            .FirstOrDefaultAsync(e => e.ExperienciaID == experienciaId && e.UsuarioID == usuarioId, ct);

        if (experiencia is null)
            return ResultadoOperacion<bool>.Fallo(EstadoOperacion.NoEncontrado, "La experiencia no existe.");

        if (experiencia.Cumplida != cumplida)
        {
            experiencia.Cumplida = cumplida;
            experiencia.FechaCumplida = cumplida ? DateTime.UtcNow : null;
            await db.SaveChangesAsync(ct);

            await auditoria.RegistrarAsync(
                ModulosBitacora.BucketList, AccionesBitacora.Editar,
                "ExperienciaBucket", experiencia.ExperienciaID.ToString(),
                cumplida
                    ? $"Experiencia cumplida: {experiencia.Titulo}"
                    : $"Experiencia reabierta: {experiencia.Titulo}");
        }

        // Cumplir la experiencia marca el país como visitado. Es idempotente, así que se
        // intenta siempre. Al reabrirla no se quita la visita: pudo venir de otro viaje.
        if (cumplida)
            await miMundo.GuardarAsync(usuarioId, experiencia.CodigoPais, true, ct);

        return ResultadoOperacion<bool>.Ok(true);
    }

    public async Task<ResultadoOperacion<bool>> AgregarAlPresupuestoAsync(
        int usuarioId, int experienciaId, int viajeId, CancellationToken ct)
    {
        var experiencia = await db.ExperienciasBucket
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.ExperienciaID == experienciaId && e.UsuarioID == usuarioId, ct);

        if (experiencia is null)
            return ResultadoOperacion<bool>.Fallo(EstadoOperacion.NoEncontrado, "La experiencia no existe.");

        if (experiencia.CostoEstimado <= 0m)
            return ResultadoOperacion<bool>.Fallo(
                EstadoOperacion.Invalido, "Esta experiencia no tiene un costo estimado para agregar al presupuesto.");

        var pais = catalogo.Buscar(experiencia.CodigoPais)?.Nombre ?? experiencia.CodigoPais;

        // El servicio de presupuesto valida que el viaje sea del usuario.
        return await presupuesto.AgregarGastoAsync(usuarioId, viajeId, new GuardarGastoRequest
        {
            Concepto = experiencia.Titulo,
            Detalle = $"Bucket list · {pais}",
            Categoria = CategoriasBucket.ComoCategoriaGasto(experiencia.Categoria),
            Monto = experiencia.CostoEstimado,
            Moneda = MonedaBucket.Codigo,
            Estado = EstadosGasto.Estimado
        }, ct);
    }

    private async Task<string?> ValidarAsync(GuardarExperienciaRequest s, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(s.Titulo))
            return "El título es obligatorio.";

        if (catalogo.Buscar(s.CodigoPais) is null)
            return "El país seleccionado no pertenece al catálogo.";

        if (!CategoriasBucket.Todas.Contains(s.Categoria))
            return "La categoría no es válida.";

        if (s.DestinoID is int destinoId &&
            !await db.Destinos.AsNoTracking().AnyAsync(d => d.DestinoID == destinoId && d.Activo, ct))
            return "El destino seleccionado no existe.";

        return null;
    }

    private void Aplicar(ExperienciaBucket experiencia, GuardarExperienciaRequest s)
    {
        experiencia.Titulo = s.Titulo.Trim();
        experiencia.CodigoPais = catalogo.Buscar(s.CodigoPais)!.Codigo;
        experiencia.DestinoID = s.DestinoID;
        experiencia.Categoria = s.Categoria;
        experiencia.CostoEstimado = s.CostoEstimado;
    }

    private ExperienciaBucketDto ADto(ExperienciaBucket e) => new()
    {
        ExperienciaID = e.ExperienciaID,
        Titulo = e.Titulo,
        CodigoPais = e.CodigoPais,
        Pais = catalogo.Buscar(e.CodigoPais)?.Nombre ?? e.CodigoPais,
        DestinoID = e.DestinoID,
        DestinoNombre = e.Destino?.Nombre,
        Categoria = e.Categoria,
        Costo = e.CostoEstimado,
        Cumplida = e.Cumplida,
        FechaCumplida = e.FechaCumplida
    };
}
