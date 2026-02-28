using System.Collections.Concurrent;
using WaAccount.Degiro.Dto;

namespace WaAccount.Degiro.Services;

public interface IDegiroImportJobStore
{
    Guid Create(string userId);
    bool TryGet(string userId, Guid jobId, out DegiroImportJobStatus status);
    void MarkProcessing(Guid jobId);
    void ReportProgress(Guid jobId, int processedRows, int totalRows);
    void MarkCompleted(Guid jobId, ImportResult result);
    void MarkFailed(Guid jobId, string errorMessage);
}

public sealed class DegiroImportJobStore : IDegiroImportJobStore
{
    private readonly ConcurrentDictionary<Guid, DegiroImportJobEntry> jobs = new();

    public Guid Create(string userId)
    {
        CleanupExpiredJobs();

        var jobId = Guid.NewGuid();
        var status = new DegiroImportJobStatus(
            jobId,
            DegiroImportJobStates.Queued,
            0,
            0,
            0,
            null,
            null,
            DateTime.UtcNow,
            null);

        jobs[jobId] = new DegiroImportJobEntry(userId, status);
        return jobId;
    }

    public bool TryGet(string userId, Guid jobId, out DegiroImportJobStatus status)
    {
        status = default!;

        if (!jobs.TryGetValue(jobId, out var entry))
        {
            return false;
        }

        if (!string.Equals(entry.UserId, userId, StringComparison.Ordinal))
        {
            return false;
        }

        status = entry.Status;
        return true;
    }

    public void MarkProcessing(Guid jobId)
    {
        UpdateExisting(
            jobId,
            entry =>
            {
                if (IsTerminal(entry.Status.Status))
                {
                    return entry;
                }

                return entry with
                {
                    Status = entry.Status with
                    {
                        Status = DegiroImportJobStates.Processing,
                        Result = null,
                        Error = null,
                        CompletedAtUtc = null
                    }
                };
            });
    }

    public void ReportProgress(Guid jobId, int processedRows, int totalRows)
    {
        var safeTotalRows = Math.Max(totalRows, 0);
        var safeProcessedRows = Math.Max(processedRows, 0);
        var boundedProcessedRows = safeTotalRows > 0 ? Math.Min(safeProcessedRows, safeTotalRows) : safeProcessedRows;
        var percentage = safeTotalRows > 0 ? (int)Math.Round((double)boundedProcessedRows / safeTotalRows * 100) : 0;

        UpdateExisting(
            jobId,
            entry =>
            {
                if (IsTerminal(entry.Status.Status))
                {
                    return entry;
                }

                return entry with
                {
                    Status = entry.Status with
                    {
                        Status = DegiroImportJobStates.Processing,
                        ProcessedRows = boundedProcessedRows,
                        TotalRows = safeTotalRows,
                        Percentage = percentage,
                        Result = null,
                        Error = null
                    }
                };
            });
    }

    public void MarkCompleted(Guid jobId, ImportResult result)
    {
        UpdateExisting(
            jobId,
            entry => entry with
            {
                Status = entry.Status with
                {
                    Status = DegiroImportJobStates.Completed,
                    Percentage = 100,
                    ProcessedRows = entry.Status.TotalRows > 0
                        ? entry.Status.TotalRows
                        : entry.Status.ProcessedRows,
                    Result = result,
                    Error = null,
                    CompletedAtUtc = DateTime.UtcNow
                }
            });
    }

    public void MarkFailed(Guid jobId, string errorMessage)
    {
        UpdateExisting(
            jobId,
            entry => entry with
            {
                Status = entry.Status with
                {
                    Status = DegiroImportJobStates.Failed,
                    Error = errorMessage,
                    CompletedAtUtc = DateTime.UtcNow
                }
            });
    }

    private static bool IsTerminal(string status)
    {
        return string.Equals(status, DegiroImportJobStates.Completed, StringComparison.Ordinal) ||
            string.Equals(status, DegiroImportJobStates.Failed, StringComparison.Ordinal);
    }

    private void UpdateExisting(Guid jobId, Func<DegiroImportJobEntry, DegiroImportJobEntry> update)
    {
        while (jobs.TryGetValue(jobId, out var currentEntry))
        {
            var updatedEntry = update(currentEntry);
            if (jobs.TryUpdate(jobId, updatedEntry, currentEntry))
            {
                return;
            }
        }
    }

    private void CleanupExpiredJobs()
    {
        var expirationThreshold = DateTime.UtcNow.AddHours(-12);

        foreach (var pair in jobs)
        {
            var completedAtUtc = pair.Value.Status.CompletedAtUtc;
            if (completedAtUtc.HasValue && completedAtUtc.Value < expirationThreshold)
            {
                jobs.TryRemove(pair.Key, out _);
            }
        }
    }

    private sealed record DegiroImportJobEntry(string UserId, DegiroImportJobStatus Status);
}

public static class DegiroImportJobStates
{
    public const string Queued = "queued";
    public const string Processing = "processing";
    public const string Completed = "completed";
    public const string Failed = "failed";
}

public sealed record DegiroImportJobStatus(
    Guid JobId,
    string Status,
    int ProcessedRows,
    int TotalRows,
    int Percentage,
    ImportResult? Result,
    string? Error,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);
