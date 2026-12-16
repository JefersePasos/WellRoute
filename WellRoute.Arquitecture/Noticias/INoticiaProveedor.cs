using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Noticias;

public enum EstadoConsultaNoticias
{
    Exitoso,
    NoDisponible
}

// Exitoso con lista vacía significa "el proveedor respondió, pero no hay noticias".
public sealed record ConsultaNoticias(
    EstadoConsultaNoticias Estado,
    IReadOnlyList<NoticiaDto>? Noticias = null
);

// Un proveedor externo de noticias (NewsData.io, The Guardian, ...).
// Para agregar otro basta con implementar esta interfaz y registrarla en Program.cs.
public interface INoticiaProveedor
{
    string Nombre { get; }

    Task<ConsultaNoticias> BuscarAsync(
        string consulta,
        CancellationToken ct);
}
