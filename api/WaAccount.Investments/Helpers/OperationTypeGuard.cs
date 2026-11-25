using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Helpers;

internal static class OperationTypeGuard
{
    /// <summary>
    /// Typed update endpoints may only edit operations of their own type; an update must never convert
    /// e.g. a year-end interest accrual into a transfer.
    /// </summary>
    public static void EnsureType(Operation operation, OperationType expectedType)
    {
        if (operation.Type != expectedType)
        {
            throw new InvalidOperationException(
                $"Operation {operation.Id} is of type {operation.Type} and cannot be updated as {expectedType}.");
        }
    }
}
