using Microsoft.EntityFrameworkCore;
using WellRoute.Arquitecture.Auditoria;
using WellRoute.Arquitecture.Externas;
using WellRoute.DataAccess.Context;
using WellRoute.Models.Dtos;
using WellRoute.Models.Entities;

namespace WellRoute.Arquitecture.Presupuestos;

public interface IPresupuestoService
{
    // Viajes del usuario, del más reciente al más antiguo.
    Task<List<ViajeListaDto>> ListarViajesAsync(int usuarioId, CancellationToken ct);

    // El viaje con sus gastos, totales y distribución por categoría, en la moneda del viaje.
    Task<ResultadoOperacion<PresupuestoDto>> ObtenerAsync(int usuarioId, int viajeId, CancellationToken ct);

    Task<ResultadoOperacion<ViajeListaDto>> CrearViajeAsync(int usuarioId, GuardarViajeRequest solicitud, CancellationToken ct);

    Task<ResultadoOperacion<ViajeListaDto>> ActualizarViajeAsync(
        int usuarioId, int viajeId, GuardarViajeRequest solicitud, CancellationToken ct);

    Task<ResultadoOperacion<bool>> EliminarViajeAsync(int usuarioId, int viajeId, CancellationToken ct);

    Task<ResultadoOperacion<bool>> AgregarGastoAsync(
        int usuarioId, int viajeId, GuardarGastoRequest solicitud, CancellationToken ct);

    Task<ResultadoOperacion<bool>> ActualizarGastoAsync(
        int usuarioId, int viajeId, int gastoId, GuardarGastoRequest solicitud, CancellationToken ct);

    Task<ResultadoOperacion<bool>> EliminarGastoAsync(int usuarioId, int viajeId, int gastoId, CancellationToken ct);
}

public class PresupuestoService(
    WellRouteDbContext db,
    ITasasCambioService tasasCambio,
    IAuditoriaService auditoria) : IPresupuestoService
{
    public async Task<List<ViajeListaDto>> ListarViajesAsync(int usuarioId, CancellationToken ct)
    {
        return await db.Viajes
            .AsNoTracking()
            .Where(v => v.UsuarioID == usuarioId)
            .OrderByDescending(v => v.FechaCreacion)
            .Select(v => new ViajeListaDto
            {
                ViajeID = v.ViajeID,
                Nombre = v.Nombre,
                Moneda = v.Moneda,
                FechaInicio = v.FechaInicio,
                FechaFin = v.FechaFin
            })
            .ToListAsync(ct);
    }

    public async Task<ResultadoOperacion<PresupuestoDto>> ObtenerAsync(int usuarioId, int viajeId, CancellationToken ct)
    {
        var viaje = await db.Viajes
            .AsNoTracking()
            .Include(v => v.Destino)
            .Include(v => v.Gastos)
            .FirstOrDefaultAsync(v => v.ViajeID == viajeId && v.UsuarioID == usuarioId, ct);

        if (viaje is null)
            return ResultadoOperacion<PresupuestoDto>.Fallo(EstadoOperacion.NoEncontrado, "El viaje no existe.");

        // Solo se consulta el tipo de cambio si hay gastos en otra moneda.
        IReadOnlyDictionary<string, decimal>? tasas = null;
        if (viaje.Gastos.Any(g => g.Moneda != viaje.Moneda))
            tasas = await tasasCambio.ObtenerAsync(viaje.Moneda, ct);

        decimal? Convertir(decimal monto, string moneda)
        {
            if (moneda == viaje.Moneda)
                return monto;

            if (tasas is not null && tasas.TryGetValue(moneda, out var tasa) && tasa > 0)
                return Math.Round(monto / tasa, 2);

            return null;
        }

        var gastos = viaje.Gastos
            .OrderBy(g => g.FechaCreacion)
            .ThenBy(g => g.GastoID)
            .Select(g => new GastoDto
            {
                GastoID = g.GastoID,
                Concepto = g.Concepto,
                Detalle = g.Detalle,
                Categoria = g.Categoria,
                Monto = g.Monto,
                Moneda = g.Moneda,
                Estado = g.Estado,
                Deposito = g.Deposito,
                MontoConvertido = Convertir(g.Monto, g.Moneda),
                PagadoConvertido = Convertir(MontoPagado(g), g.Moneda)
            })
            .ToList();

        var total = gastos.Sum(g => g.MontoConvertido ?? 0m);
        var pagado = gastos.Sum(g => g.PagadoConvertido ?? 0m);

        var distribucion = CategoriasGasto.Todas
            .Select(c =>
            {
                var monto = gastos.Where(g => g.Categoria == c).Sum(g => g.MontoConvertido ?? 0m);
                return new DistribucionCategoriaDto
                {
                    Categoria = c,
                    Monto = monto,
                    Porcentaje = total == 0m ? 0m : Math.Round(monto * 100m / total, 1)
                };
            })
            .ToList();

        return ResultadoOperacion<PresupuestoDto>.Ok(new PresupuestoDto
        {
            ViajeID = viaje.ViajeID,
            Nombre = viaje.Nombre,
            DestinoID = viaje.DestinoID,
            DestinoNombre = viaje.Destino?.Nombre,
            FechaInicio = viaje.FechaInicio,
            FechaFin = viaje.FechaFin,
            Personas = viaje.Personas,
            Moneda = viaje.Moneda,
            PresupuestoMaximo = viaje.PresupuestoMaximo,
            Total = total,
            Pagado = pagado,
            Restante = viaje.PresupuestoMaximo - total,
            ConversionCompleta = gastos.All(g => g.MontoConvertido is not null),
            Gastos = gastos,
            Distribucion = distribucion
        });
    }

    public async Task<ResultadoOperacion<ViajeListaDto>> CrearViajeAsync(
        int usuarioId, GuardarViajeRequest solicitud, CancellationToken ct)
    {
        var error = await ValidarViajeAsync(solicitud, ct);
        if (error is not null)
            return ResultadoOperacion<ViajeListaDto>.Fallo(EstadoOperacion.Invalido, error);

        var viaje = new Viaje
        {
            UsuarioID = usuarioId,
            FechaCreacion = DateTime.UtcNow
        };
        Aplicar(viaje, solicitud);

        db.Viajes.Add(viaje);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            ModulosBitacora.Presupuesto, AccionesBitacora.Crear,
            "Viaje", viaje.ViajeID.ToString(), $"Viaje creado: {viaje.Nombre}");

        return ResultadoOperacion<ViajeListaDto>.Ok(ADto(viaje));
    }

    public async Task<ResultadoOperacion<ViajeListaDto>> ActualizarViajeAsync(
        int usuarioId, int viajeId, GuardarViajeRequest solicitud, CancellationToken ct)
    {
        var viaje = await db.Viajes
            .FirstOrDefaultAsync(v => v.ViajeID == viajeId && v.UsuarioID == usuarioId, ct);

        if (viaje is null)
            return ResultadoOperacion<ViajeListaDto>.Fallo(EstadoOperacion.NoEncontrado, "El viaje no existe.");

        var error = await ValidarViajeAsync(solicitud, ct);
        if (error is not null)
            return ResultadoOperacion<ViajeListaDto>.Fallo(EstadoOperacion.Invalido, error);

        Aplicar(viaje, solicitud);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            ModulosBitacora.Presupuesto, AccionesBitacora.Editar,
            "Viaje", viaje.ViajeID.ToString(), $"Viaje actualizado: {viaje.Nombre}");

        return ResultadoOperacion<ViajeListaDto>.Ok(ADto(viaje));
    }

    public async Task<ResultadoOperacion<bool>> EliminarViajeAsync(int usuarioId, int viajeId, CancellationToken ct)
    {
        var viaje = await db.Viajes
            .FirstOrDefaultAsync(v => v.ViajeID == viajeId && v.UsuarioID == usuarioId, ct);

        // Si ya no estaba, el resultado es el mismo que se quería.
        if (viaje is null)
            return ResultadoOperacion<bool>.Ok(true);

        var nombre = viaje.Nombre;

        // Los gastos se borran en cascada.
        db.Viajes.Remove(viaje);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            ModulosBitacora.Presupuesto, AccionesBitacora.Eliminar,
            "Viaje", viajeId.ToString(), $"Viaje eliminado: {nombre}");

        return ResultadoOperacion<bool>.Ok(true);
    }

    public async Task<ResultadoOperacion<bool>> AgregarGastoAsync(
        int usuarioId, int viajeId, GuardarGastoRequest solicitud, CancellationToken ct)
    {
        var existe = await db.Viajes
            .AsNoTracking()
            .AnyAsync(v => v.ViajeID == viajeId && v.UsuarioID == usuarioId, ct);

        if (!existe)
            return ResultadoOperacion<bool>.Fallo(EstadoOperacion.NoEncontrado, "El viaje no existe.");

        var error = ValidarGasto(solicitud);
        if (error is not null)
            return ResultadoOperacion<bool>.Fallo(EstadoOperacion.Invalido, error);

        var gasto = new Gasto
        {
            ViajeID = viajeId,
            FechaCreacion = DateTime.UtcNow
        };
        Aplicar(gasto, solicitud);

        db.Gastos.Add(gasto);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            ModulosBitacora.Presupuesto, AccionesBitacora.Crear,
            "Gasto", gasto.GastoID.ToString(), $"Gasto agregado: {gasto.Concepto}");

        return ResultadoOperacion<bool>.Ok(true);
    }

    public async Task<ResultadoOperacion<bool>> ActualizarGastoAsync(
        int usuarioId, int viajeId, int gastoId, GuardarGastoRequest solicitud, CancellationToken ct)
    {
        var gasto = await db.Gastos
            .FirstOrDefaultAsync(g => g.GastoID == gastoId && g.ViajeID == viajeId && g.Viaje.UsuarioID == usuarioId, ct);

        if (gasto is null)
            return ResultadoOperacion<bool>.Fallo(EstadoOperacion.NoEncontrado, "El gasto no existe.");

        var error = ValidarGasto(solicitud);
        if (error is not null)
            return ResultadoOperacion<bool>.Fallo(EstadoOperacion.Invalido, error);

        Aplicar(gasto, solicitud);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            ModulosBitacora.Presupuesto, AccionesBitacora.Editar,
            "Gasto", gasto.GastoID.ToString(), $"Gasto actualizado: {gasto.Concepto}");

        return ResultadoOperacion<bool>.Ok(true);
    }

    public async Task<ResultadoOperacion<bool>> EliminarGastoAsync(
        int usuarioId, int viajeId, int gastoId, CancellationToken ct)
    {
        var gasto = await db.Gastos
            .FirstOrDefaultAsync(g => g.GastoID == gastoId && g.ViajeID == viajeId && g.Viaje.UsuarioID == usuarioId, ct);

        if (gasto is null)
            return ResultadoOperacion<bool>.Ok(true);

        var concepto = gasto.Concepto;

        db.Gastos.Remove(gasto);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            ModulosBitacora.Presupuesto, AccionesBitacora.Eliminar,
            "Gasto", gastoId.ToString(), $"Gasto eliminado: {concepto}");

        return ResultadoOperacion<bool>.Ok(true);
    }

    // Lo que ya salió del bolsillo: el gasto completo si está pagado, o el depósito si solo está reservado.
    private static decimal MontoPagado(Gasto g) => g.Estado switch
    {
        EstadosGasto.Pagado => g.Monto,
        EstadosGasto.Reservado => g.Deposito ?? 0m,
        _ => 0m
    };

    private async Task<string?> ValidarViajeAsync(GuardarViajeRequest s, CancellationToken ct)
    {
        if (!MonedasPresupuesto.Soportadas.Contains(s.Moneda.Trim().ToUpperInvariant()))
            return "La moneda del viaje no está disponible.";

        if (s.FechaInicio is not null && s.FechaFin is not null && s.FechaFin < s.FechaInicio)
            return "La fecha de regreso no puede ser anterior a la de salida.";

        if (s.DestinoID is int destinoId &&
            !await db.Destinos.AsNoTracking().AnyAsync(d => d.DestinoID == destinoId && d.Activo, ct))
            return "El destino seleccionado no existe.";

        return null;
    }

    private static string? ValidarGasto(GuardarGastoRequest s)
    {
        if (!MonedasPresupuesto.Soportadas.Contains(s.Moneda.Trim().ToUpperInvariant()))
            return "La moneda del gasto no está disponible.";

        if (!CategoriasGasto.Todas.Contains(s.Categoria))
            return "La categoría no es válida.";

        if (!EstadosGasto.Todos.Contains(s.Estado))
            return "El estado no es válido.";

        if (s.Estado == EstadosGasto.Reservado && s.Deposito is decimal deposito && deposito > s.Monto)
            return "El depósito no puede ser mayor que el monto del gasto.";

        return null;
    }

    private static void Aplicar(Viaje viaje, GuardarViajeRequest s)
    {
        viaje.Nombre = s.Nombre.Trim();
        viaje.DestinoID = s.DestinoID;
        viaje.FechaInicio = s.FechaInicio;
        viaje.FechaFin = s.FechaFin;
        viaje.Personas = s.Personas;
        viaje.Moneda = s.Moneda.Trim().ToUpperInvariant();
        viaje.PresupuestoMaximo = s.PresupuestoMaximo;
    }

    private static void Aplicar(Gasto gasto, GuardarGastoRequest s)
    {
        gasto.Concepto = s.Concepto.Trim();
        gasto.Detalle = string.IsNullOrWhiteSpace(s.Detalle) ? null : s.Detalle.Trim();
        gasto.Categoria = s.Categoria;
        gasto.Monto = s.Monto;
        gasto.Moneda = s.Moneda.Trim().ToUpperInvariant();
        gasto.Estado = s.Estado;

        // El depósito solo tiene sentido cuando el gasto está reservado.
        gasto.Deposito = s.Estado == EstadosGasto.Reservado ? s.Deposito : null;
    }

    private static ViajeListaDto ADto(Viaje v) => new()
    {
        ViajeID = v.ViajeID,
        Nombre = v.Nombre,
        Moneda = v.Moneda,
        FechaInicio = v.FechaInicio,
        FechaFin = v.FechaFin
    };
}
