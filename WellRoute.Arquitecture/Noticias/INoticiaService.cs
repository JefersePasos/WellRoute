using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Noticias;

public sealed record ConsultaNoticiasDestino(
    EstadoConsultaNoticias Estado,
    NoticiasDestinoDto? Datos = null
);

public interface INoticiaService
{
    Task<ConsultaNoticiasDestino> ObtenerAsync(
        string destino,
        CancellationToken ct);
}
