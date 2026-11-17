using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace WaAccount.Common.Extensions;

public static class ValidationExtensions
{
    public static async Task<(T? data, string[]? errors)> ReadAndValidateAsync<T>(
        this HttpRequest request, 
        IValidator<T> validator) where T : class
    {
        var data = await request.ReadFromJsonAsync<T>();
        if (data is null)
        {
            return (null, ["Invalid request body."]);
        }

        var validationResult = await validator.ValidateAsync(data);
        if (!validationResult.IsValid)
        {
            return (null, validationResult.Errors.Select(e => e.ErrorMessage).ToArray());
        }

        return (data, null);
    }
}
