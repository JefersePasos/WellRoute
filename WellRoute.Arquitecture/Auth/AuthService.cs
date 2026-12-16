using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WellRoute.Arquitecture.Auditoria;
using WellRoute.Arquitecture.Roles;
using WellRoute.Arquitecture.Security;
using WellRoute.DataAccess.Context;
using WellRoute.Models.Dtos;
using WellRoute.Models.Entities;

namespace WellRoute.Arquitecture.Auth
{
	public interface IAuthService
	{
		Task<LoginResult> LoginAsync(LoginRequest request);
		Task<LoginResult> LoginGoogleAsync(string idToken, CancellationToken ct);
        Task<EstadoCambioContrasena> CambiarContrasenaTemporalAsync(
			int usuarioId,
			CambiarContrasenaTemporalRequest solicitud,
			CancellationToken ct);
    }

	public class AuthService : IAuthService
	{
		// Se calcula una sola vez. Sirve para que el login tarde igual cuando el correo no existe
		private static readonly (string Hash, string Salt) HashRelleno = new PasswordHasher().Hashear("relleno");

		private readonly WellRouteDbContext _context;
		private readonly IPasswordHasher _hasher;
		private readonly ITokenService _tokenService;
		private readonly AuthOptions _opciones;
		private readonly IAuditoriaService _auditoria;
		private readonly IGoogleTokenValidator _google;

		public AuthService(
			WellRouteDbContext context,
			IPasswordHasher hasher,
			ITokenService tokenService,
			IOptions<AuthOptions> opciones,
			IAuditoriaService auditoria,
			IGoogleTokenValidator google)
		{
			_context = context;
			_hasher = hasher;
			_tokenService = tokenService;
			_opciones = opciones.Value;
			_auditoria = auditoria;
			_google = google;
		}

		public async Task<LoginResult> LoginAsync(LoginRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
			{
				return CredencialesInvalidas();
			}

			var ahora = DateTime.UtcNow;
			var email = request.Email.Trim();

			var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

			if (usuario == null)
			{
				_hasher.Verificar(request.Password, HashRelleno.Hash, HashRelleno.Salt);
				await _auditoria.RegistrarAccesoAsync(TipoAcceso.LoginFallido, null, email);
				return CredencialesInvalidas();
			}

			if (usuario.FechaBloqueoHasta.HasValue && usuario.FechaBloqueoHasta.Value > ahora)
			{
				await _auditoria.RegistrarAccesoAsync(TipoAcceso.CuentaBloqueada, usuario.UsuarioID, email);
				return CuentaBloqueada(usuario.FechaBloqueoHasta.Value, ahora);
			}

			if (usuario.FechaBloqueoHasta.HasValue)
			{
				usuario.FechaBloqueoHasta = null;
				usuario.IntentosFallidos = 0;
			}

			if (!_hasher.Verificar(request.Password, usuario.PasswordHash, usuario.PasswordSalt))
			{
				var fallo = await RegistrarIntentoFallidoAsync(usuario, ahora);

				await _auditoria.RegistrarAccesoAsync(
					fallo.Resultado == ResultadoLogin.CuentaBloqueada ? TipoAcceso.CuentaBloqueada : TipoAcceso.LoginFallido,
					usuario.UsuarioID,
					email);

				return fallo;
			}

			if (!usuario.Activo)
			{
				await _auditoria.RegistrarAccesoAsync(TipoAcceso.CuentaInactiva, usuario.UsuarioID, email);
				return new LoginResult
				{
					Resultado = ResultadoLogin.CuentaInactiva,
					Mensaje = "La cuenta está desactivada. Contacta a un administrador."
				};
			}

			return await EmitirSesionAsync(usuario, ahora);
		}
		public async Task<LoginResult> LoginGoogleAsync(string idToken, CancellationToken ct)
		{
			if (!_google.Configurado)
			{
				return new LoginResult
				{
					Resultado = ResultadoLogin.NoDisponible,
					Mensaje = "El acceso con Google no está disponible por ahora."
				};
			}

			var perfil = await _google.ValidarAsync(idToken, ct);

			if (perfil is null || !perfil.EmailVerificado)
			{
				await _auditoria.RegistrarAccesoAsync(TipoAcceso.LoginFallido, null, perfil?.Email);
				return new LoginResult
				{
					Resultado = ResultadoLogin.CredencialesInvalidas,
					Mensaje = "No se pudo verificar la cuenta de Google."
				};
			}

			var ahora = DateTime.UtcNow;
			var email = perfil.Email.Trim();

			var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email, ct);

			// Primera vez con esta cuenta: se crea un usuario estándar. Google ya comprobó el correo.
			usuario ??= await CrearUsuarioDeGoogleAsync(perfil, email, ahora, ct);

			if (usuario.FechaBloqueoHasta.HasValue && usuario.FechaBloqueoHasta.Value > ahora)
			{
				await _auditoria.RegistrarAccesoAsync(TipoAcceso.CuentaBloqueada, usuario.UsuarioID, email);
				return CuentaBloqueada(usuario.FechaBloqueoHasta.Value, ahora);
			}

			if (!usuario.Activo)
			{
				await _auditoria.RegistrarAccesoAsync(TipoAcceso.CuentaInactiva, usuario.UsuarioID, email);
				return new LoginResult
				{
					Resultado = ResultadoLogin.CuentaInactiva,
					Mensaje = "La cuenta está desactivada. Contacta a un administrador."
				};
			}

			// Una cuenta creada por un administrador debe cambiar su contraseña temporal antes de entrar por otra vía.
			if (usuario.DebeCambiarContrasena)
			{
				await _auditoria.RegistrarAccesoAsync(TipoAcceso.LoginFallido, usuario.UsuarioID, email);
				return new LoginResult
				{
					Resultado = ResultadoLogin.CredencialesInvalidas,
					Mensaje = "Tu cuenta tiene una contraseña temporal pendiente. Inicia sesión con tu correo y contraseña para cambiarla."
				};
			}

			return await EmitirSesionAsync(usuario, ahora);
		}

		private async Task<Usuario> CrearUsuarioDeGoogleAsync(
			PerfilGoogle perfil, string email, DateTime ahora, CancellationToken ct)
		{
			// La contraseña es aleatoria y nadie la conoce: esta cuenta solo entra con Google
			// hasta que un administrador le restablezca una contraseña.
			var (hash, salt) = _hasher.Hashear(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

			var nombre = perfil.Nombre.Trim();
			var foto = perfil.Foto ?? string.Empty;

			var usuario = new Usuario
			{
				Nombre = nombre.Length > 100 ? nombre[..100] : nombre,
				Email = email,
				PasswordHash = hash,
				PasswordSalt = salt,
				Telefono = string.Empty,
				FotoPerfil = foto.Length > 500 ? string.Empty : foto,
				Activo = true,
				FechaCreacion = ahora,
				DebeCambiarContrasena = false
			};

			var rolEstandar = await _context.Roles
				.AsNoTracking()
				.FirstOrDefaultAsync(r => r.Nombre == RolesSistema.Usuario && r.Activo, ct);

			if (rolEstandar is not null)
				usuario.UsuarioRoles.Add(new Usuario_Rol { RolID = rolEstandar.RolID, FechaAsignacion = ahora });

			_context.Usuarios.Add(usuario);

			try
			{
				await _context.SaveChangesAsync(ct);
			}
			catch (DbUpdateException)
			{
				// Otra petición pudo crear la misma cuenta en ese instante: se usa la que ya existe.
				_context.Entry(usuario).State = EntityState.Detached;

				var existente = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email, ct);
				if (existente is null)
					throw;

				return existente;
			}

			await _auditoria.RegistrarAsync(
				ModulosBitacora.Autenticacion,
				AccionesBitacora.Crear,
				"Usuario",
				usuario.UsuarioID.ToString(),
				"Cuenta creada con Google");

			return usuario;
		}

		// Genera el token y registra el acceso. Lo usan el login con contraseña y el de Google.
		private async Task<LoginResult> EmitirSesionAsync(Usuario usuario, DateTime ahora)
		{
			var rolesActivos = _context.UsuarioRoles
				.Where(ur => ur.UsuarioID == usuario.UsuarioID && ur.Rol.Activo);

			var roles = await rolesActivos
				.Select(ur => ur.Rol.Nombre)
				.ToListAsync();

			var permisos = await rolesActivos
				.SelectMany(ur => ur.Rol.RolPermisos.Select(rp => rp.Permiso.Codigo))
				.Distinct()
				.ToListAsync();

			var (token, expira) = _tokenService.Generar(usuario, roles, permisos);

			usuario.IntentosFallidos = 0;
			usuario.FechaBloqueoHasta = null;
			usuario.FechaUltimoLogin = ahora;
			await _context.SaveChangesAsync();

			await _auditoria.RegistrarAccesoAsync(TipoAcceso.LoginExitoso, usuario.UsuarioID);

			return new LoginResult
			{
				Resultado = ResultadoLogin.Exitoso,
				Mensaje = "Inicio de sesión exitoso.",
				Token = token,
				Expira = expira,
				DebeCambiarContrasena = usuario.DebeCambiarContrasena
			};
		}

        public async Task<EstadoCambioContrasena> CambiarContrasenaTemporalAsync(
			int usuarioId,
			CambiarContrasenaTemporalRequest solicitud,
			CancellationToken ct)
        {
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.UsuarioID == usuarioId, ct);

            if (usuario is null || !usuario.Activo)
                return EstadoCambioContrasena.CuentaNoDisponible;

            if (!usuario.DebeCambiarContrasena)
                return EstadoCambioContrasena.CambioNoPendiente;

            var ahora = DateTime.UtcNow;

            if (usuario.FechaBloqueoHasta is DateTime bloqueadaHasta &&
                bloqueadaHasta > ahora)
            {
                return EstadoCambioContrasena.CuentaBloqueada;
            }

            // Si el bloqueo venció, el contador de intentos vuelve a empezar.
            if (usuario.FechaBloqueoHasta.HasValue)
            {
                usuario.FechaBloqueoHasta = null;
                usuario.IntentosFallidos = 0;
            }

            if (!_hasher.Verificar(
                solicitud.ContrasenaActual,
                usuario.PasswordHash,
                usuario.PasswordSalt))
            {
                var fallo = await RegistrarIntentoFallidoAsync(usuario, ahora);

                return fallo.Resultado == ResultadoLogin.CuentaBloqueada
                    ? EstadoCambioContrasena.CuentaBloqueada
                    : EstadoCambioContrasena.DatosInvalidos;
            }

            if (string.Equals(
                solicitud.ContrasenaActual,
                solicitud.ContrasenaNueva,
                StringComparison.Ordinal))
            {
                return EstadoCambioContrasena.DatosInvalidos;
            }

            var hashAnterior = usuario.PasswordHash;
            var saltAnterior = usuario.PasswordSalt;
            var selloAnterior = usuario.SelloSeguridad;

            var (hashNuevo, saltNuevo) =
                _hasher.Hashear(solicitud.ContrasenaNueva);

            var selloNuevo = Guid.NewGuid().ToString();

            // Guarda solo si la cuenta sigue en el estado que verificamos.
            var filas = await _context.Usuarios
                .Where(u =>
                    u.UsuarioID == usuarioId &&
                    u.Activo &&
                    u.DebeCambiarContrasena &&
                    u.SelloSeguridad == selloAnterior &&
                    u.PasswordHash == hashAnterior &&
                    u.PasswordSalt == saltAnterior &&
                    (u.FechaBloqueoHasta == null ||
                     u.FechaBloqueoHasta <= ahora))
                .ExecuteUpdateAsync(cambios => cambios
                    .SetProperty(u => u.PasswordHash, hashNuevo)
                    .SetProperty(u => u.PasswordSalt, saltNuevo)
                    .SetProperty(u => u.SelloSeguridad, selloNuevo)
                    .SetProperty(u => u.DebeCambiarContrasena, false)
                    .SetProperty(u => u.IntentosFallidos, 0)
                    .SetProperty(u => u.FechaBloqueoHasta, (DateTime?)null)
                    .SetProperty(u => u.FechaActualizacion, (DateTime?)ahora),
                    ct);

            if (filas != 1)
                return EstadoCambioContrasena.CambioNoPendiente;

            await _auditoria.RegistrarAsync(
                ModulosBitacora.Autenticacion,
                AccionesBitacora.CambiarContrasena,
                "Usuario",
                usuarioId.ToString(),
                "Cambio de contraseña temporal");

            return EstadoCambioContrasena.Exitoso;
        }

        private async Task<LoginResult> RegistrarIntentoFallidoAsync(Usuario usuario, DateTime ahora)
		{
			usuario.IntentosFallidos++;

			if (usuario.IntentosFallidos >= _opciones.MaximoIntentos)
			{
				usuario.FechaBloqueoHasta = ahora.AddMinutes(_opciones.MinutosBloqueo);
				await _context.SaveChangesAsync();
				return CuentaBloqueada(usuario.FechaBloqueoHasta.Value, ahora);
			}

			await _context.SaveChangesAsync();
			return CredencialesInvalidas();
		}

		private static LoginResult CredencialesInvalidas()
		{
			return new LoginResult
			{
				Resultado = ResultadoLogin.CredencialesInvalidas,
				Mensaje = "Correo o contraseña incorrectos."
			};
		}

		private static LoginResult CuentaBloqueada(DateTime hasta, DateTime ahora)
		{
			var minutos = (int)Math.Ceiling((hasta - ahora).TotalMinutes);

			return new LoginResult
			{
				Resultado = ResultadoLogin.CuentaBloqueada,
				Mensaje = $"La cuenta está bloqueada temporalmente. Intenta de nuevo en {minutos} minuto(s).",
				BloqueadaHasta = hasta
			};
		}
	}
}