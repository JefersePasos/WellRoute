using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
using WellRoute.Models.Entities;

namespace WellRoute.DataAccess.Context
{
    public class WellRouteDbContext : DbContext
    {
        public WellRouteDbContext(DbContextOptions<WellRouteDbContext> options)
            : base(options)
        {
        }

        // DbSets para cada entidad
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Rol> Roles { get; set; }
        public DbSet<Permiso> Permisos { get; set; }
        public DbSet<Usuario_Rol> UsuarioRoles { get; set; }
        public DbSet<Rol_Permiso> RolPermisos { get; set; }
        public DbSet<Historial_Acceso> HistorialAccesos { get; set; }
        public DbSet<Bitacora> Bitacoras { get; set; }
        public DbSet<Destino> Destinos { get; set; }
        public DbSet<Favorito> Favoritos { get; set; }
        public DbSet<Viaje> Viajes { get; set; }
        public DbSet<Gasto> Gastos { get; set; }
        public DbSet<PaisVisitado> PaisesVisitados { get; set; }
        public DbSet<ExperienciaBucket> ExperienciasBucket { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            var fechaSeed = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
            // ==================== CONFIGURACIÓN USUARIO ====================
            modelBuilder.Entity<Usuario>(entity =>
            {
                entity.HasKey(e => e.UsuarioID);

                entity.Property(e => e.Nombre)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Email)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.HasIndex(e => e.Email)
                    .IsUnique();

                entity.Property(e => e.PasswordHash)
                    .IsRequired();

                entity.Property(e => e.PasswordSalt)
                    .IsRequired();

                entity.Property(e => e.Telefono)
                    .HasMaxLength(20);

                entity.Property(e => e.FotoPerfil)
                    .HasMaxLength(500);

                entity.Property(e => e.Activo)
                    .HasDefaultValue(true);

                entity.Property(e => e.FechaCreacion)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(e => e.SelloSeguridad)
                    .IsRequired()
                    .HasMaxLength(36)
                    .HasDefaultValueSql("CONVERT(nvarchar(36), NEWID())");

                // Relación: Un Usuario → Muchos Usuario_Rol
                entity.HasMany(u => u.UsuarioRoles)
                    .WithOne(ur => ur.Usuario)
                    .HasForeignKey(ur => ur.UsuarioID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ==================== CONFIGURACIÓN ROL ====================
            modelBuilder.Entity<Rol>(entity =>
            {
                entity.HasKey(e => e.RolID);

                entity.Property(e => e.Nombre)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.HasIndex(e => e.Nombre)
                    .IsUnique();

                entity.Property(e => e.Descripcion)
                    .HasMaxLength(255);

                entity.Property(e => e.Activo)
                    .HasDefaultValue(true);

                entity.Property(e => e.FechaCreacion)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Relación: Un Rol → Muchos Usuario_Rol
                entity.HasMany(r => r.UsuarioRoles)
                    .WithOne(ur => ur.Rol)
                    .HasForeignKey(ur => ur.RolID)
                    .OnDelete(DeleteBehavior.Cascade);

                // Relación: Un Rol → Muchos Rol_Permiso
                entity.HasMany(r => r.RolPermisos)
                    .WithOne(rp => rp.Rol)
                    .HasForeignKey(rp => rp.RolID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ==================== CONFIGURACIÓN PERMISO ====================
            modelBuilder.Entity<Permiso>(entity =>
            {
                entity.HasKey(e => e.PermisoID);

                entity.Property(e => e.Nombre)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Descripcion)
                    .HasMaxLength(255);

                entity.Property(e => e.Codigo)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.HasIndex(e => e.Codigo)
                    .IsUnique();

                entity.Property(e => e.FechaCreacion)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Relación: Un Permiso → Muchos Rol_Permiso
                entity.HasMany(p => p.RolPermisos)
                    .WithOne(rp => rp.Permiso)
                    .HasForeignKey(rp => rp.PermisoID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ==================== CONFIGURACIÓN USUARIO_ROL ====================
            modelBuilder.Entity<Usuario_Rol>(entity =>
            {
                entity.HasKey(e => new { e.UsuarioID, e.RolID });

                entity.Property(e => e.FechaAsignacion)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            // ==================== CONFIGURACIÓN ROL_PERMISO ====================
            modelBuilder.Entity<Rol_Permiso>(entity =>
            {
                entity.HasKey(e => new { e.RolID, e.PermisoID });

                entity.Property(e => e.FechaAsignacion)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            // ==================== CONFIGURACIÓN HISTORIAL_ACCESOS ====================
            modelBuilder.Entity<Historial_Acceso>(entity =>
            {
                entity.ToTable("Historial_Accesos");

                entity.HasKey(e => e.HistorialAccesoID);

                // Se guarda el nombre del evento (LoginExitoso, Logout...) para que sea legible en SQL
                entity.Property(e => e.Evento)
                    .IsRequired()
                    .HasMaxLength(30);

                entity.Property(e => e.EmailIntentado)
                    .HasMaxLength(100);

                entity.Property(e => e.DireccionIP)
                    .HasMaxLength(45);

                entity.Property(e => e.UserAgent)
                    .HasMaxLength(300);

                entity.Property(e => e.Fecha)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Restrict: el historial no se borra si se borra el usuario
                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioID)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.UsuarioID);
                entity.HasIndex(e => e.Fecha);
            });

            // ==================== CONFIGURACIÓN BITACORA ====================
            modelBuilder.Entity<Bitacora>(entity =>
            {
                entity.ToTable("Bitacora");

                entity.HasKey(e => e.BitacoraID);

                entity.Property(e => e.Modulo)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.Accion)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.Entidad)
                    .HasMaxLength(50);

                entity.Property(e => e.EntidadID)
                    .HasMaxLength(50);

                entity.Property(e => e.Descripcion)
                    .HasMaxLength(500);

                entity.Property(e => e.DireccionIP)
                    .HasMaxLength(45);

                entity.Property(e => e.Fecha)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioID)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.UsuarioID);
                entity.HasIndex(e => e.Fecha);
                entity.HasIndex(e => new { e.Modulo, e.Accion });
            });

            // ==================== CONFIGURACIÓN DESTINO ====================
            modelBuilder.Entity<Destino>(entity =>
            {
                entity.ToTable("Destinos");

                entity.HasKey(e => e.DestinoID);

                entity.Property(e => e.Nombre)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(e => e.Pais)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Categoria)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.Descripcion)
                    .IsRequired()
                    .HasMaxLength(2000);

                entity.Property(e => e.ImagenUrl)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(e => e.VideoUrl)
                    .HasMaxLength(500);

                entity.Property(e => e.Activo)
                    .HasDefaultValue(true);

                entity.Property(e => e.FechaCreacion)
                    .HasDefaultValueSql("GETUTCDATE()");

                // No puede haber dos destinos con el mismo nombre en el mismo país
                entity.HasIndex(e => new { e.Nombre, e.Pais })
                    .IsUnique();

                entity.HasIndex(e => e.Activo);
            });

            // ==================== CONFIGURACIÓN FAVORITO ====================
            modelBuilder.Entity<Favorito>(entity =>
            {
                entity.ToTable("Favoritos");

                entity.HasKey(e => new { e.UsuarioID, e.DestinoID });

                entity.Property(e => e.FechaCreacion)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Si se borra el usuario o el destino, sus favoritos ya no tienen sentido
                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioID)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Destino)
                    .WithMany()
                    .HasForeignKey(e => e.DestinoID)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.DestinoID);
            });

            // ==================== CONFIGURACIÓN VIAJE ====================
            modelBuilder.Entity<Viaje>(entity =>
            {
                entity.ToTable("Viajes");

                entity.HasKey(e => e.ViajeID);

                entity.Property(e => e.Nombre)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(e => e.Moneda)
                    .IsRequired()
                    .HasMaxLength(3);

                entity.Property(e => e.PresupuestoMaximo)
                    .HasColumnType("decimal(18,2)");

                entity.Property(e => e.Personas)
                    .HasDefaultValue(1);

                entity.Property(e => e.FechaCreacion)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Si se borra el usuario, sus viajes y gastos ya no tienen sentido
                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioID)
                    .OnDelete(DeleteBehavior.Cascade);

                // Si se borra el destino, el viaje se queda sin enlace pero no se pierde
                entity.HasOne(e => e.Destino)
                    .WithMany()
                    .HasForeignKey(e => e.DestinoID)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.UsuarioID);
            });

            // ==================== CONFIGURACIÓN GASTO ====================
            modelBuilder.Entity<Gasto>(entity =>
            {
                entity.ToTable("Gastos");

                entity.HasKey(e => e.GastoID);

                entity.Property(e => e.Concepto)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(e => e.Detalle)
                    .HasMaxLength(300);

                entity.Property(e => e.Categoria)
                    .IsRequired()
                    .HasMaxLength(30);

                entity.Property(e => e.Monto)
                    .HasColumnType("decimal(18,2)");

                entity.Property(e => e.Deposito)
                    .HasColumnType("decimal(18,2)");

                entity.Property(e => e.Moneda)
                    .IsRequired()
                    .HasMaxLength(3);

                // Se guarda el nombre (Pagado, Reservado, Estimado) para que sea legible en SQL
                entity.Property(e => e.Estado)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(e => e.FechaCreacion)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(e => e.Viaje)
                    .WithMany(v => v.Gastos)
                    .HasForeignKey(e => e.ViajeID)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.ViajeID);
            });

            // ==================== PAÍSES VISITADOS ====================
            modelBuilder.Entity<PaisVisitado>(entity =>
            {
                entity.ToTable("PaisesVisitados");

                // Impide registrar dos veces el mismo país para un usuario.
                entity.HasKey(p => new
                {
                    p.UsuarioID,
                    p.CodigoPais
                });

                entity.Property(p => p.CodigoPais)
                    .IsRequired()
                    .HasMaxLength(2)
                    .IsUnicode(false);

                entity.Property(p => p.FechaRegistroUtc)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(p => p.Usuario)
                    .WithMany()
                    .HasForeignKey(p => p.UsuarioID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ==================== BUCKET LIST ====================
            modelBuilder.Entity<ExperienciaBucket>(entity =>
            {
                entity.ToTable("ExperienciasBucket");

                entity.HasKey(e => e.ExperienciaID);

                entity.Property(e => e.Titulo)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(e => e.CodigoPais)
                    .IsRequired()
                    .HasMaxLength(2)
                    .IsUnicode(false);

                entity.Property(e => e.Categoria)
                    .IsRequired()
                    .HasMaxLength(30);

                entity.Property(e => e.CostoEstimado)
                    .HasColumnType("decimal(18,2)");

                entity.Property(e => e.FechaCreacion)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Si se borra el usuario, su bucket list ya no tiene sentido
                entity.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioID)
                    .OnDelete(DeleteBehavior.Cascade);

                // Si se borra el destino, la experiencia se queda sin enlace pero no se pierde
                entity.HasOne(e => e.Destino)
                    .WithMany()
                    .HasForeignKey(e => e.DestinoID)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.UsuarioID);
            });

            // ==================== SEED DATA: PERMISOS ====================
            modelBuilder.Entity<Permiso>().HasData(
                new Permiso { PermisoID = 1, Nombre = "Crear Usuario", Codigo = "user.create", Descripcion = "Permiso para crear nuevos usuarios", FechaCreacion = fechaSeed },
                new Permiso { PermisoID = 2, Nombre = "Ver Usuario", Codigo = "user.read", Descripcion = "Permiso para ver información de usuarios", FechaCreacion = fechaSeed },
                new Permiso { PermisoID = 3, Nombre = "Editar Usuario", Codigo = "user.update", Descripcion = "Permiso para editar usuarios", FechaCreacion = fechaSeed },
                new Permiso { PermisoID = 4, Nombre = "Desactivar Usuario", Codigo = "user.deactivate", Descripcion = "Permiso para desactivar usuarios", FechaCreacion = fechaSeed },

                new Permiso { PermisoID = 5, Nombre = "Crear Destino", Codigo = "destino.create", Descripcion = "Permiso para crear destinos", FechaCreacion = fechaSeed },
                new Permiso { PermisoID = 6, Nombre = "Ver Destino", Codigo = "destino.read", Descripcion = "Permiso para ver destinos", FechaCreacion = fechaSeed },
                new Permiso { PermisoID = 7, Nombre = "Editar Destino", Codigo = "destino.update", Descripcion = "Permiso para editar destinos", FechaCreacion = fechaSeed },
                new Permiso { PermisoID = 8, Nombre = "Desactivar Destino", Codigo = "destino.deactivate", Descripcion = "Permiso para desactivar destinos", FechaCreacion = fechaSeed },

                new Permiso { PermisoID = 9, Nombre = "Acceso Admin", Codigo = "admin.access", Descripcion = "Permiso para acceder al panel administrativo", FechaCreacion = fechaSeed }
            );

            // ==================== SEED DATA: ROLES ====================
            modelBuilder.Entity<Rol>().HasData(
                new Rol { RolID = 1, Nombre = "Administrador", Descripcion = "Rol con acceso completo al sistema", Activo = true, FechaCreacion = fechaSeed },
                new Rol { RolID = 2, Nombre = "Editor", Descripcion = "Rol para editar contenido", Activo = true, FechaCreacion = fechaSeed },
                new Rol { RolID = 3, Nombre = "Usuario", Descripcion = "Rol estándar para usuarios regulares", Activo = true, FechaCreacion = fechaSeed }
            );

            // ==================== SEED DATA: ROL_PERMISO ====================
            // Admin: todos los permisos
            modelBuilder.Entity<Rol_Permiso>().HasData(
                new Rol_Permiso { RolID = 1, PermisoID = 1, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 1, PermisoID = 2, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 1, PermisoID = 3, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 1, PermisoID = 4, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 1, PermisoID = 5, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 1, PermisoID = 6, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 1, PermisoID = 7, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 1, PermisoID = 8, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 1, PermisoID = 9, FechaAsignacion = fechaSeed },

                // Editor: permisos de lectura y edición
                new Rol_Permiso { RolID = 2, PermisoID = 2, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 2, PermisoID = 3, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 2, PermisoID = 5, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 2, PermisoID = 6, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 2, PermisoID = 7, FechaAsignacion = fechaSeed },

                // Usuario: solo permisos de lectura
                new Rol_Permiso { RolID = 3, PermisoID = 2, FechaAsignacion = fechaSeed },
                new Rol_Permiso { RolID = 3, PermisoID = 6, FechaAsignacion = fechaSeed }
            );
        }
    }
}