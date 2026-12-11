using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace TaskHandler.Web.Infrastructure.ModelBinding;

public class DecimalModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;

        return type == typeof(decimal) ? new DecimalModelBinder() : null;
    }
}
