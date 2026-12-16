using System.Text.Json;

namespace WellRoute.Arquitecture.MiMundo;

public sealed class PaisCatalogo
{
    public string Codigo { get; init; } = string.Empty;

    public int CodigoNumerico { get; init; }

    public string Nombre { get; init; } = string.Empty;

    public string Continente { get; init; } = string.Empty;

    public double Latitud { get; init; }

    public double Longitud { get; init; }
}

public interface ICatalogoPaises
{
    IReadOnlyList<PaisCatalogo> Todos { get; }

    PaisCatalogo? Buscar(string? codigo);
}

public sealed class CatalogoPaises : ICatalogoPaises
{
    private readonly Dictionary<string, PaisCatalogo> _porCodigo;

    public IReadOnlyList<PaisCatalogo> Todos { get; }

    public CatalogoPaises(string ruta)
    {
        if (!File.Exists(ruta))
        {
            throw new InvalidOperationException(
                $"No existe el catálogo de países: {ruta}");
        }

        var contenido = File.ReadAllText(ruta);

        var paises = JsonSerializer.Deserialize<List<PaisCatalogo>>(
            contenido,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException(
                "No se pudo leer el catálogo de países.");

        var continentes = new HashSet<string>(StringComparer.Ordinal)
        {
            "África",
            "América",
            "Asia",
            "Europa",
            "Oceanía"
        };

        var hayDatosInvalidos = paises.Any(p =>
            p.Codigo.Length != 2 ||
            !p.Codigo.All(char.IsAsciiLetterUpper) ||
            p.CodigoNumerico <= 0 ||
            string.IsNullOrWhiteSpace(p.Nombre) ||
            !continentes.Contains(p.Continente) ||
            !double.IsFinite(p.Latitud) ||
            !double.IsFinite(p.Longitud) ||
            p.Latitud is < -90 or > 90 ||
            p.Longitud is < -180 or > 180);

        if (paises.Count != 195 ||
            hayDatosInvalidos ||
            paises.Select(p => p.Codigo).Distinct().Count() != 195 ||
            paises.Select(p => p.CodigoNumerico).Distinct().Count() != 195)
        {
            throw new InvalidOperationException(
                "El catálogo debe contener 195 países válidos y sin duplicados.");
        }

        Todos = paises
            .OrderBy(p => p.Nombre)
            .ToList()
            .AsReadOnly();

        _porCodigo = Todos.ToDictionary(
            p => p.Codigo,
            StringComparer.Ordinal);
    }

    public PaisCatalogo? Buscar(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            return null;

        var normalizado = codigo.Trim().ToUpperInvariant();

        return _porCodigo.GetValueOrDefault(normalizado);
    }
}
