namespace WellRoute.Models.Entities;

// Una experiencia de la bucket list de un usuario.
// El costo estimado siempre está en USD.
public sealed class ExperienciaBucket
{
    public int ExperienciaID { get; set; }

    public int UsuarioID { get; set; }

    public string Titulo { get; set; } = string.Empty;

    // Código ISO de dos letras del catálogo de Mi mundo: CR, ES, JP...
    public string CodigoPais { get; set; } = string.Empty;

    // Opcional: destino de WellRoute con el que se relaciona la experiencia.
    public int? DestinoID { get; set; }

    public string Categoria { get; set; } = string.Empty;

    public decimal CostoEstimado { get; set; }

    public bool Cumplida { get; set; }

    public DateTime? FechaCumplida { get; set; }

    public DateTime FechaCreacion { get; set; }

    public Usuario Usuario { get; set; } = null!;

    public Destino? Destino { get; set; }
}
