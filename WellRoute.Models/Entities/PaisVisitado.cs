namespace WellRoute.Models.Entities;

public sealed class PaisVisitado
{
    public int UsuarioID { get; set; }

    // Código ISO de dos letras: CR, ES, JP...
    public string CodigoPais { get; set; } = string.Empty;

    // Momento en que se registró la marca.
    public DateTime FechaRegistroUtc { get; set; }

    public Usuario Usuario { get; set; } = null!;
}
