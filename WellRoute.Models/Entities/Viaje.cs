namespace WellRoute.Models.Entities
{
	// Un viaje con su presupuesto. Pertenece a un usuario y, si quiere, se liga a un destino de WellRoute.
	public class Viaje
	{
		public int ViajeID { get; set; }

		public int UsuarioID { get; set; }

		// Opcional: el viaje puede ser a un lugar que no está en el catálogo.
		public int? DestinoID { get; set; }

		public string Nombre { get; set; } = string.Empty;

		public DateOnly? FechaInicio { get; set; }

		public DateOnly? FechaFin { get; set; }

		public int Personas { get; set; } = 1;

		// Código ISO 4217 (EUR, USD, HNL...). Es la moneda en la que se muestran los totales.
		public string Moneda { get; set; } = "USD";

		public decimal PresupuestoMaximo { get; set; }

		public DateTime FechaCreacion { get; set; }

		public Usuario Usuario { get; set; } = null!;

		public Destino? Destino { get; set; }

		public ICollection<Gasto> Gastos { get; set; } = new List<Gasto>();
	}
}
