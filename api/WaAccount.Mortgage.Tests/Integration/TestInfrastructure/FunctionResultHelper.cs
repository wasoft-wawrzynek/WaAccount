using Microsoft.AspNetCore.Mvc;

namespace WaAccount.Mortgage.Tests.Integration;

internal static class FunctionResultHelper
{
    public static async Task<IActionResult> InvokeAsync(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (InvalidOperationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
    }
}