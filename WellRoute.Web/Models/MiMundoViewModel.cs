using WellRoute.Models.Dtos;

namespace WellRoute.Web.Models;

public sealed class MiMundoViewModel
{
    public ResumenMundoDto? Mundo { get; init; }

    public string? Error { get; init; }
}
