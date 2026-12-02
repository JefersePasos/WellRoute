using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Noticias;

// Consulta a todos los proveedores registrados a la vez y junta sus resultados.
public sealed class NoticiasService(
    IEnumerable<INoticiaProveedor> proveedores) : INoticiaService
{
    public async Task<ConsultaNoticiasDestino> ObtenerAsync(
        string destino,
        CancellationToken ct)
    {
        var texto = destino.Trim();

        if (texto.Length is < 2 or > 100)
        {
            return new ConsultaNoticiasDestino(
                EstadoConsultaNoticias.Exitoso,
                new NoticiasDestinoDto
                {
                    FechaConsultaUtc = DateTimeOffset.UtcNow
                });
        }

        var consulta = NoticiasTexto.ConstruirConsulta(texto);
        var lista = proveedores.ToList();

        // Cada proveedor atrapa sus propios errores: aquí solo se espera a todos.
        var resultados = await Task.WhenAll(
            lista.Select(p => p.BuscarAsync(consulta, ct)));

        var noticias = new List<NoticiaDto>();
        var consultados = new List<string>();
        var noDisponibles = new List<string>();

        for (var i = 0; i < lista.Count; i++)
        {
            if (resultados[i].Estado == EstadoConsultaNoticias.Exitoso)
            {
                consultados.Add(lista[i].Nombre);
                noticias.AddRange(resultados[i].Noticias ?? []);
            }
            else
            {
                noDisponibles.Add(lista[i].Nombre);
            }
        }

        // Si ninguno respondió, la sección no puede mostrarse.
        if (consultados.Count == 0)
        {
            return new ConsultaNoticiasDestino(
                EstadoConsultaNoticias.NoDisponible);
        }

        // Sin repetidos por enlace, las más recientes primero.
        var ordenadas = noticias
            .GroupBy(n => n.Url, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderByDescending(n => n.FechaPublicacionUtc ?? DateTimeOffset.MinValue)
            .ToList();

        return new ConsultaNoticiasDestino(
            EstadoConsultaNoticias.Exitoso,
            new NoticiasDestinoDto
            {
                Noticias = ordenadas,
                ProveedoresConsultados = consultados,
                ProveedoresNoDisponibles = noDisponibles,
                FechaConsultaUtc = DateTimeOffset.UtcNow
            });
    }
}
