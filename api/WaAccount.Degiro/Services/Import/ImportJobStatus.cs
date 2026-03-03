using WaAccount.Degiro.Dto;

namespace WaAccount.Degiro.Services.Import;

public sealed record ImportJobStatus(
    Guid JobId,
    string Status,
    int ProcessedRows,
    int TotalRows,
    int Percentage,
    ImportResult? Result,
    string? Error,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);
