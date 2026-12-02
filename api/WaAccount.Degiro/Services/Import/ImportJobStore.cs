using System.Collections.Concurrent;
using WaAccount.Degiro.Dto;

namespace WaAccount.Degiro.Services.Import;

public interface IImportJobStore
{
    /// <summary>
    /// Registers a new queued import job for the user and returns its id; removes jobs completed more than 12 hours ago.
    /// </summary>
    Guid Create(string userId);

    /// <summary>
    /// Returns the job status if the job exists and belongs to the user.
    /// </summary>
    bool TryGet(string userId, Guid jobId, out ImportJobStatus status);

    /// <summary>
    /// Moves the job to processing; ignored when the job is already completed or failed.
    /// </summary>
    void MarkProcessing(Guid jobId);

    /// <summary>
    /// Updates the processed and total row counts and the derived percentage.
    /// </summary>
    void ReportProgress(Guid jobId, int processedRows, int totalRows);

    /// <summary>
    /// Completes the job with the import result.
    /// </summary>
    void MarkCompleted(Guid jobId, ImportResult result);

    /// <summary>
    /// Fails the job with the error message.
    /// </summary>
    void MarkFailed(Guid jobId, string errorMessage);
}

public sealed class ImportJobStore : IImportJobStore
{
    private readonly ConcurrentDictionary<Guid, DegiroImportJobEntry> jobs = new();

    public Guid Create(string userId)
    {
        CleanupExpiredJobs();

        var jobId = Guid.NewGuid();
        var status = new ImportJobStatus(
            jobId,
            ImportJobStates.Queued,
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

    public bool TryGet(string userId, Guid jobId, out ImportJobStatus status)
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
                        Status = ImportJobStates.Processing,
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
                        Status = ImportJobStates.Processing,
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
                    Status = ImportJobStates.Completed,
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
                    Status = ImportJobStates.Failed,
                    Error = errorMessage,
                    CompletedAtUtc = DateTime.UtcNow
                }
            });
    }

    private static bool IsTerminal(string status)
    {
        return string.Equals(status, ImportJobStates.Completed, StringComparison.Ordinal) ||
            string.Equals(status, ImportJobStates.Failed, StringComparison.Ordinal);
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

    private sealed record DegiroImportJobEntry(string UserId, ImportJobStatus Status);
}
