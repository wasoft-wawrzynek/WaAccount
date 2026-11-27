using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Context.Features;
using Microsoft.Azure.Functions.Worker.Middleware;

namespace WaAccount.Common.Middleware;

/// <summary>
/// Validates HTTP function inputs (e.g. <c>[FromBody]</c> request DTOs) with their registered FluentValidation validators
/// and rejects invalid requests with 400 before the function runs. Functions without validated inputs are left untouched.
/// </summary>
public class RequestValidationMiddleware : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var validators = GetValidators(context);
        if (validators.Count > 0)
        {
            var errors = await ValidateAsync(context, validators);
            if (errors.Length > 0)
            {
                context.GetInvocationResult().Value = new BadRequestObjectResult(new { errors });
                return;
            }
        }

        await next(context);
    }

    private static Dictionary<int, IValidator> GetValidators(FunctionContext context)
    {
        var validators = new Dictionary<int, IValidator>();
        if (!context.FunctionDefinition.InputBindings.Values.Any(binding => binding.Type == "httpTrigger"))
        {
            return validators;
        }

        var parameters = context.FunctionDefinition.Parameters;
        for (var index = 0; index < parameters.Length; index++)
        {
            var validatorType = typeof(IValidator<>).MakeGenericType(parameters[index].Type);
            if (context.InstanceServices.GetService(validatorType) is IValidator validator)
            {
                validators[index] = validator;
            }
        }

        return validators;
    }

    private static async Task<string[]> ValidateAsync(FunctionContext context, Dictionary<int, IValidator> validators)
    {
        // Bound inputs are cached, so the function receives the same instances without reading the body again.
        var bindingFeature = context.Features.Get<IFunctionInputBindingFeature>()
            ?? throw new InvalidOperationException("Function input binding feature is not available.");
        var inputs = await bindingFeature.BindFunctionInputAsync(context);
        var errors = new List<string>();

        foreach (var (index, validator) in validators)
        {
            var value = inputs.Values[index];
            if (value is null)
            {
                errors.Add("Invalid request body.");
                continue;
            }

            var result = await validator.ValidateAsync(new ValidationContext<object>(value), context.CancellationToken);
            errors.AddRange(result.Errors.Select(error => error.ErrorMessage));
        }

        return [.. errors];
    }
}
