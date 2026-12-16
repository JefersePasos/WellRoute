using WellRoute.Models.Dtos;

namespace WellRoute.Web.Models;

// Portada: collage con buscador y filtro de categoría.
public sealed class PortadaViewModel
{
    public List<DestinoListaDto> Destinos { get; set; } = new();

    public string? Buscar { get; set; }

    public string? Categoria { get; set; }

    public string[] Categorias { get; } = CategoriasDestino.Todas;

    // Destinos que el usuario autenticado ya guardó.
    public HashSet<int> FavoritosIds { get; set; } = new();

    // Solo se muestran los corazones si hay sesión y la API respondió bien.
    public bool PuedeFavoritos { get; set; }

    public string? Error { get; set; }

    public bool HayFiltros =>
        !string.IsNullOrWhiteSpace(Buscar) || !string.IsNullOrWhiteSpace(Categoria);
}

// Una tarjeta del collage (se usa en la portada y en Mis favoritos).
public sealed class TarjetaDestinoViewModel
{
    public DestinoListaDto Destino { get; init; } = new();

    public bool MostrarFavorito { get; init; }

    public bool EsFavorito { get; init; }

    // Página a la que se vuelve después de marcar o quitar el favorito.
    public string ReturnUrl { get; init; } = "/";
}

public sealed class DestinoFichaViewModel
{
    public DestinoDetalleDto Destino { get; init; } = new();

    // null = el clima no se pudo obtener (la ficha sigue funcionando sin esa sección).
    public ClimaDto? Clima { get; init; }

    // null = los lugares cercanos no se pudieron obtener. Lista vacía = no hay lugares cerca.
    public List<LugarDto>? Lugares { get; init; }

    // Más datos externos de la ficha. Cada uno es null si su API no respondió o falta su llave;
    // la ficha oculta o avisa esa sección y sigue funcionando.
    public CuandoIrDto? CuandoIr { get; init; }

    public FeriadosDto? Feriados { get; init; }

    public SismosDto? Sismos { get; init; }

    public List<LugarEmblematicoDto>? Emblematicos { get; init; }

    public List<FotoDestinoDto>? Fotos { get; init; }

    public List<VideoDestinoDto>? Videos { get; init; }

    public bool PuedeFavoritos { get; init; }

    public bool EsFavorito { get; init; }

    // Será null cuando no se pueda obtener la información externa.
    public PaisInfoDto? Pais { get; init; }

    public string? ErrorPais { get; init; }

    // Será null cuando no se puedan obtener las noticias.
    public NoticiasDestinoDto? Noticias { get; init; }

    public string? ErrorNoticias { get; init; }
}
