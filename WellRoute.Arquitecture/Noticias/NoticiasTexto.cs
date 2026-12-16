using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WellRoute.Arquitecture.Noticias;

// Funciones compartidas por los clientes de noticias.
internal static class NoticiasTexto
{
    private static readonly Regex EtiquetasHtml = new(
        "<[^>]*>",
        RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(100));

    public static string QuitarTildes(string valor)
    {
        var descompuesto = valor.Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(descompuesto.Length);

        foreach (var caracter in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) !=
                UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(caracter);
            }
        }

        return resultado.ToString().Normalize(NormalizationForm.FormC);
    }

    // Sirve para armar claves de caché: sin tildes, sin espacios repetidos, en mayúsculas.
    public static string Normalizar(string valor)
    {
        return string.Join(
                " ",
                QuitarTildes(valor).Split(
                    (char[]?)null,
                    StringSplitOptions.RemoveEmptyEntries))
            .ToUpperInvariant();
    }

    // "París" => "París" OR "Paris", para encontrar noticias escritas con o sin tilde.
    public static string ConstruirConsulta(string destino)
    {
        var limpio = string.Join(
            " ",
            destino.Replace("\"", " ").Split(
                (char[]?)null,
                StringSplitOptions.RemoveEmptyEntries));

        var sinTildes = QuitarTildes(limpio);

        return string.Equals(limpio, sinTildes, StringComparison.Ordinal)
            ? $"\"{limpio}\""
            : $"\"{limpio}\" OR \"{sinTildes}\"";
    }

    // Quita etiquetas HTML, decodifica entidades y recorta el texto.
    public static string? Limpiar(string? valor, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        var sinHtml = WebUtility.HtmlDecode(
            EtiquetasHtml.Replace(valor, " "));

        var texto = string.Join(
            " ",
            sinHtml.Split(
                (char[]?)null,
                StringSplitOptions.RemoveEmptyEntries));

        if (texto.Length == 0)
        {
            return null;
        }

        return texto.Length <= maximo
            ? texto
            : texto[..(maximo - 1)].TrimEnd() + "…";
    }

    // Solo se aceptan enlaces https para no mostrar esquemas peligrosos (javascript:, etc.).
    public static string? ObtenerUrlHttps(string? valor)
    {
        return Uri.TryCreate(valor, UriKind.Absolute, out var uri) &&
               uri.Scheme == Uri.UriSchemeHttps
            ? uri.AbsoluteUri
            : null;
    }

    public static DateTimeOffset? LeerFecha(string? valor)
    {
        return DateTimeOffset.TryParse(
            valor,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var fecha)
            ? fecha
            : null;
    }

    public static string? LeerTexto(JsonElement elemento, string propiedad)
    {
        return elemento.ValueKind == JsonValueKind.Object &&
               elemento.TryGetProperty(propiedad, out var valor) &&
               valor.ValueKind == JsonValueKind.String
            ? valor.GetString()
            : null;
    }

    public static string? LeerTexto(
        JsonElement elemento,
        string propiedad,
        string subpropiedad)
    {
        return elemento.ValueKind == JsonValueKind.Object &&
               elemento.TryGetProperty(propiedad, out var interno)
            ? LeerTexto(interno, subpropiedad)
            : null;
    }
}
