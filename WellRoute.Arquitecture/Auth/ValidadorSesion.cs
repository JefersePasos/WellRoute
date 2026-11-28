using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WellRoute.DataAccess.Context;

namespace WellRoute.Arquitecture.Auth;

public interface IValidadorSesion
{
    Task<bool> EsValidaAsync(
        ClaimsPrincipal principal,
        CancellationToken ct);
}

public sealed class ValidadorSesion(
    WellRouteDbContext db) : IValidadorSesion
{
    public async Task<bool> EsValidaAsync(
        ClaimsPrincipal principal,
        CancellationToken ct)
    {
        if (principal.Identity?.IsAuthenticated != true)
            return false;

        var usuarioId = principal.ObtenerUsuarioId();

        var selloToken = principal
            .FindFirst(ClaimNombres.SelloSeguridad)?.Value;

        if (usuarioId is not int id ||
            id <= 0 ||
            string.IsNullOrWhiteSpace(selloToken))
        {
            return false;
        }

        // Solo se leen los datos necesarios para comprobar la sesión.
        var usuario = await db.Usuarios
            .AsNoTracking()
            .Where(u => u.UsuarioID == id)
            .Select(u => new
            {
                u.Activo,
                u.SelloSeguridad,
                u.DebeCambiarContrasena
            })
            .SingleOrDefaultAsync(ct);

        if (usuario is null || !usuario.Activo)
            return false;

        if (!string.Equals(
            usuario.SelloSeguridad,
            selloToken,
            StringComparison.Ordinal))
        {
            return false;
        }

        var cambioEnToken = principal
            .FindFirst(ClaimNombres.DebeCambiarContrasena)?.Value;

        var cambioEnBase = usuario.DebeCambiarContrasena
            ? "true"
            : "false";

        if (cambioEnToken != cambioEnBase)
            return false;

        var rolesToken = principal
            .FindAll(ClaimNombres.Rol)
            .Select(c => c.Value)
            .ToHashSet(StringComparer.Ordinal);

        var permisosToken = principal
            .FindAll(ClaimNombres.Permiso)
            .Select(c => c.Value)
            .ToHashSet(StringComparer.Ordinal);

        // Un JWT temporal no debe contener roles ni permisos.
        if (usuario.DebeCambiarContrasena)
        {
            return rolesToken.Count == 0 &&
                   permisosToken.Count == 0;
        }

        var rolesActivos = db.UsuarioRoles
            .AsNoTracking()
            .Where(ur =>
                ur.UsuarioID == id &&
                ur.Rol.Activo);

        var rolesActuales = await rolesActivos
            .Select(ur => ur.Rol.Nombre)
            .Distinct()
            .ToListAsync(ct);

        var permisosActuales = await rolesActivos
            .SelectMany(ur =>
                ur.Rol.RolPermisos.Select(
                    rp => rp.Permiso.Codigo))
            .Distinct()
            .ToListAsync(ct);

        // El token debe representar los roles y permisos actuales.
        return rolesToken.SetEquals(rolesActuales) &&
               permisosToken.SetEquals(permisosActuales);
    }
}