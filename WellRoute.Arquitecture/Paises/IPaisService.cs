using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Paises;

// Permite distinguir un país no identificado de una falla del proveedor.
public enum EstadoConsultaPais
{
    Exitoso,
    NoEncontrado,
    NoDisponible
}

public sealed record ConsultaPais(
    EstadoConsultaPais Estado,
    PaisInfoDto? Datos = null
);

public interface IPaisService
{
    Task<ConsultaPais> ObtenerAsync(
        string pais,
        CancellationToken ct);
}
