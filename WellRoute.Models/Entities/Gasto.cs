namespace WellRoute.Models.Entities
{
	// Un gasto del viaje. El monto se guarda en su moneda original y se convierte al mostrar.
	public class Gasto
	{
		public int GastoID { get; set; }

		public int ViajeID { get; set; }

		public string Concepto { get; set; } = string.Empty;

		public string? Detalle { get; set; }

		public string Categoria { get; set; } = string.Empty;

		public decimal Monto { get; set; }

		// Código ISO 4217 de la moneda en la que se pagó o se pagará.
		public string Moneda { get; set; } = "USD";

		// Pagado, Reservado o Estimado.
		public string Estado { get; set; } = string.Empty;

		// Solo aplica a Reservado: lo que ya se adelantó, en la moneda del gasto.
		public decimal? Deposito { get; set; }

		public DateTime FechaCreacion { get; set; }

		public Viaje Viaje { get; set; } = null!;
	}
}
