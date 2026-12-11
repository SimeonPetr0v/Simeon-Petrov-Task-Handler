using Microsoft.AspNetCore.Mvc;
using TaskHandler.Web.Infrastructure.ModelBinding;

namespace TaskHandler.Web.Infrastructure;

public static class MvcOptionsExtensions
{
    public static void UseBulgarianModelBinding(this MvcOptions options)
    {
        options.ModelBinderProviders.Insert(0, new DecimalModelBinderProvider());

        var messages = options.ModelBindingMessageProvider;
        messages.SetValueMustBeANumberAccessor(field => $"Полето „{field}“ трябва да е число.");
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"Стойността „{value}“ не е валидна за „{field}“.");
        messages.SetValueMustNotBeNullAccessor(value => $"Стойността „{value}“ не е валидна.");
        messages.SetMissingBindRequiredValueAccessor(field => $"Липсва стойност за „{field}“.");
        messages.SetValueIsInvalidAccessor(value => $"Стойността „{value}“ не е валидна.");
        messages.SetMissingKeyOrValueAccessor(() => "Задължителна стойност.");
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Стойността „{value}“ не е валидна.");
        messages.SetNonPropertyValueMustBeANumberAccessor(() => "Полето трябва да е число.");
        messages.SetUnknownValueIsInvalidAccessor(field => $"Подадената стойност за „{field}“ не е валидна.");
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Подадената стойност не е валидна.");
        messages.SetMissingRequestBodyRequiredValueAccessor(() => "Липсва тяло на заявката.");
    }
}
