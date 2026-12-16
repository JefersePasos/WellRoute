using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace WellRoute.Web.Binding;

// Lee montos escritos con punto o con coma sin depender de la cultura del servidor.
// Sin esto, en un equipo en español "12.50" se leería como 1250.
public sealed class DecimalInvarianteBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext contexto)
    {
        var valor = contexto.ValueProvider.GetValue(contexto.ModelName);
        if (valor == ValueProviderResult.None)
            return Task.CompletedTask;

        contexto.ModelState.SetModelValue(contexto.ModelName, valor);

        var texto = valor.FirstValue?.Trim();
        var admiteNulo = Nullable.GetUnderlyingType(contexto.ModelType) is not null;

        if (string.IsNullOrEmpty(texto))
        {
            if (admiteNulo)
                contexto.Result = ModelBindingResult.Success(null);
            else
                contexto.ModelState.TryAddModelError(contexto.ModelName, "Escribe un número válido.");

            return Task.CompletedTask;
        }

        if (decimal.TryParse(texto.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var numero))
            contexto.Result = ModelBindingResult.Success(numero);
        else
            contexto.ModelState.TryAddModelError(contexto.ModelName, "Escribe un número válido.");

        return Task.CompletedTask;
    }
}
