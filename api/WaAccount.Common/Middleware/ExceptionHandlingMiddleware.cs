using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace WaAccount.Common.Middleware;

public class ExceptionHandlingMiddleware(ILogger<ExceptionHandlingMiddleware> logger) : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        logger.LogInformation("Executing function {FunctionName}", context.FunctionDefinition.Name);

        try
        {
            await next(context);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Bad request in function {FunctionName}", context.FunctionDefinition.Name);
            if (!IsHttpTrigger(context)) throw;
            await WriteResponseAsync(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            logger.LogWarning(ex, "Bad request (out of range) in function {FunctionName}", context.FunctionDefinition.Name);
            if (!IsHttpTrigger(context)) throw;
            await WriteResponseAsync(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Invalid request payload in function {FunctionName}", context.FunctionDefinition.Name);
            if (!IsHttpTrigger(context)) throw;
            await WriteResponseAsync(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception in function {FunctionName}", context.FunctionDefinition.Name);
            if (!IsHttpTrigger(context)) throw;
            await WriteResponseAsync(context, HttpStatusCode.InternalServerError);
        }
    }

    private static bool IsHttpTrigger(FunctionContext context) =>
        context.FunctionDefinition.InputBindings.Values.Any(b => b.Type == "httpTrigger");

    private static async Task WriteResponseAsync(FunctionContext context, HttpStatusCode statusCode, string? body = null)
    {
        var request = await context.GetHttpRequestDataAsync();
        if (request == null)
        {
            return;
        }

        var response = request.CreateResponse(statusCode);
        if (body != null)
        {
            await response.WriteAsJsonAsync(body);
        }
        context.GetInvocationResult().Value = response;
    }
}
