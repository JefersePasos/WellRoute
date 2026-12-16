using Microsoft.EntityFrameworkCore;
using WellRoute.DataAccess.Context;
using WellRoute.Models.Entities;

namespace WellRoute.Arquitecture.Security;

public static class SesionesUsuario
{
    public static void Invalidar(Usuario usuario)
    {
        usuario.SelloSeguridad = Guid.NewGuid().ToString();
    }

    public static async Task InvalidarUsuariosDelRolAsync(
        WellRouteDbContext db,
        int rolId,
        CancellationToken ct)
    {
        var usuarios = await db.Usuarios
            .Where(u =>
                u.UsuarioRoles.Any(ur => ur.RolID == rolId))
            .ToListAsync(ct);

        foreach (var usuario in usuarios)
            Invalidar(usuario);

        // Aquí no se llama SaveChanges:
        // el servicio guarda estos sellos junto con el cambio del rol.
    }
}
