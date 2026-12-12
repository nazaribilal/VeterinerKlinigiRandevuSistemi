using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinigiRandevuSistemi.Security;

public sealed partial class EsnekOndalikModelBinder : IModelBinder
{
    [GeneratedRegex(@"^[+-]?\d+([.,]\d+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex OndalikDesen();

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var modelName = bindingContext.ModelName;
        var valueProviderResult = bindingContext.ValueProvider.GetValue(modelName);
        if (valueProviderResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(modelName, valueProviderResult);

        var rawValue = valueProviderResult.FirstValue?.Trim();
        var isNullable = Nullable.GetUnderlyingType(bindingContext.ModelType) is not null;

        if (string.IsNullOrEmpty(rawValue))
        {
            if (isNullable)
            {
                bindingContext.Result = ModelBindingResult.Success(null);
            }

            return Task.CompletedTask;
        }

        // Yalnızca tek ondalık ayırıcılı ('.' veya ',') yalın sayıları kabul et.
        // Böylece tr-TR kültüründe '4.2' değerinin binlik ayırıcı sanılıp '42' olması engellenir.
        if (!OndalikDesen().IsMatch(rawValue))
        {
            bindingContext.ModelState.TryAddModelError(modelName, "Geçerli bir ondalık sayı giriniz.");
            return Task.CompletedTask;
        }

        var normalized = rawValue.Replace(',', '.');
        if (decimal.TryParse(
                normalized,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var parsedValue))
        {
            bindingContext.Result = ModelBindingResult.Success(parsedValue);
            return Task.CompletedTask;
        }

        bindingContext.ModelState.TryAddModelError(modelName, "Geçerli bir ondalık sayı giriniz.");
        return Task.CompletedTask;
    }
}

public sealed class EsnekOndalikModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var modelType = context.Metadata.ModelType;
        if (modelType == typeof(decimal) || modelType == typeof(decimal?))
        {
            return new EsnekOndalikModelBinder();
        }

        return null;
    }
}
