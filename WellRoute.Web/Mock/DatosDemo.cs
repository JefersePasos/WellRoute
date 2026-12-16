using System.Linq;

namespace WellRoute.Web.Mock;

// Datos de demostración para las pantallas Mi mundo, Bucket list y Presupuesto.
// No vienen de la API: se reemplazarán cuando backend exponga esos endpoints.

public sealed record PaisVisitado(string Nombre, string Continente, string Fecha, double X, double Y);

public sealed record ContinenteDemo(string Nombre, int Visitados, int Total);

public sealed record MundoDemo(
    IReadOnlyList<PaisVisitado> Visitados,
    IReadOnlyList<string> PorVisitar,
    IReadOnlyList<ContinenteDemo> Continentes)
{
    public int TotalPaises { get; init; } = 195;
}

public sealed record ExperienciaDemo(int Id, string Titulo, string Pais, string Categoria, decimal Costo, bool Cumplida);

public sealed record BucketDemo(
    IReadOnlyList<ExperienciaDemo> Experiencias,
    int Total,
    int Cumplidas,
    string? Siguiente,
    string Categoria,
    string Estado);

public sealed record GastoDemo(
    string Concepto,
    string Detalle,
    string Categoria,
    decimal Monto,
    string Estado,
    decimal? Deposito);

public sealed record PresupuestoDemo(decimal Maximo, IReadOnlyList<GastoDemo> Gastos)
{
    public decimal Total => Gastos.Sum(g => g.Monto);

    public decimal Pagado => Gastos.Sum(g =>
        g.Estado == "Pagado" ? g.Monto :
        g.Estado == "Reservado" ? g.Deposito ?? 0m : 0m);

    public decimal Restante => Maximo - Total;
}

public static class DatosDemo
{
    // Posiciones aproximadas en un mapa rectangular (no es una proyección real).
    public static readonly MundoDemo Mundo = new(
        Visitados: new List<PaisVisitado>
        {
            new("Francia", "Europa", "may 2026", 50.5, 24.0),
            new("Japón", "Asia", "abr 2026", 88.3, 30.0),
            new("Marruecos", "África", "oct 2025", 46.0, 32.2),
            new("Italia", "Europa", "jun 2025", 53.3, 26.7),
            new("Portugal", "Europa", "mar 2025", 45.6, 28.3),
            new("Tailandia", "Asia", "ene 2025", 78.1, 41.7),
            new("México", "América", "ago 2024", 24.4, 36.1),
            new("Alemania", "Europa", "nov 2024", 52.8, 21.7),
            new("Reino Unido", "Europa", "abr 2024", 49.4, 20.0),
            new("Estados Unidos", "América", "dic 2023", 25.6, 28.3),
            new("España", "Europa", "jul 2023", 49.4, 27.8),
            new("Australia", "Oceanía", "feb 2023", 87.2, 69.4),
        },
        PorVisitar: new[] { "Canadá", "Perú", "Nueva Zelanda" },
        Continentes: new[]
        {
            new ContinenteDemo("Europa", 6, 44),
            new ContinenteDemo("América", 2, 35),
            new ContinenteDemo("Asia", 2, 48),
            new ContinenteDemo("África", 1, 54),
            new ContinenteDemo("Oceanía", 1, 14),
        });

    private static readonly List<ExperienciaDemo> Experiencias = new()
    {
        new(1, "Saltar de bungee en Costa Rica", "Costa Rica", "Aventura", 85m, false),
        new(2, "Hacer kayak en el Amazonas", "Brasil", "Naturaleza", 60m, false),
        new(3, "Comprar en Galeries Lafayette", "Francia", "Compras", 150m, false),
        new(4, "Ver la aurora boreal", "Islandia", "Naturaleza", 120m, false),
        new(5, "Ver el amanecer en Machu Picchu", "Perú", "Cultura", 90m, false),
        new(6, "Cenar pasta fresca en Roma", "Italia", "Gastronomía", 35m, true),
        new(7, "Subir a la Torre Eiffel", "Francia", "Cultura", 30m, true),
        new(8, "Ver los cerezos en flor en Kioto", "Japón", "Naturaleza", 40m, true),
    };

    public static BucketDemo Bucket(string? categoria, string? estado)
    {
        var cat = string.IsNullOrWhiteSpace(categoria) ? "Todas" : categoria;
        var est = string.IsNullOrWhiteSpace(estado) ? "Todas" : estado;

        var filtradas = Experiencias
            .Where(b => cat == "Todas" || b.Categoria == cat)
            .Where(b => est == "Todas" || (est == "Pendientes" ? !b.Cumplida : b.Cumplida))
            .ToList();

        var siguiente = Experiencias.FirstOrDefault(b => !b.Cumplida)?.Titulo;

        return new BucketDemo(
            filtradas,
            Experiencias.Count,
            Experiencias.Count(b => b.Cumplida),
            siguiente,
            cat,
            est);
    }

    public static readonly PresupuestoDemo Presupuesto = new(
        Maximo: 2400m,
        Gastos: new List<GastoDemo>
        {
            new("Vuelos Madrid–París", "Air France · 2 personas · 18–22 may 2026", "Vuelos", 780m, "Pagado", null),
            new("Hotel Le Walt", "4 noches · habitación doble · desayuno incluido", "Alojamiento", 560m, "Reservado", 150m),
            new("Torre Eiffel + Louvre", "Entradas para 2 personas · acceso prioritario", "Entradas", 190m, "Pagado", null),
            new("Comidas y cafés", "Estimación diaria para 2 personas", "Comida", 215m, "Estimado", null),
            new("Metro y taxi", "Transporte urbano y llegada al hotel", "Transporte", 120m, "Estimado", null),
            new("Souvenirs y propinas", "Margen para imprevistos y compras menores", "Otros", 75m, "Estimado", null),
        });
}