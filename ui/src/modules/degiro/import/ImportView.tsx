import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import {
  getImportDegiroCsvStatus,
  startImportDegiroCsv,
  type ImportDegiroCsvStatusResponse,
} from "../../../api";
import { clearHistoryCache } from "../history/historyCache";

type ImportViewProps = {
  onBack: () => void;
};

export function ImportView({ onBack }: ImportViewProps) {
  const { t } = useTranslation();
  const [file, setFile] = useState<File | null>(null);
  const [importLoading, setImportLoading] = useState<boolean>(false);
  const [importResult, setImportResult] = useState<string>("");
  const [error, setError] = useState<string>("");
  const [importJobId, setImportJobId] = useState<string | null>(null);
  const [importStatus, setImportStatus] =
    useState<ImportDegiroCsvStatusResponse | null>(null);

  useEffect(() => {
    if (!importJobId) {
      return;
    }

    let canceled = false;

    const pollStatus = async () => {
      try {
        const status = await getImportDegiroCsvStatus(importJobId);
        if (canceled) {
          return;
        }

        setImportStatus(status);

        if (status.status === "completed") {
          setImportLoading(false);
          setImportJobId(null);

          clearHistoryCache();

          if (!status.result) {
            setError(t("common.error"));
            return;
          }

          if (status.result.errors.length > 0) {
            setError(status.result.errors[0]);
            return;
          }

          setImportResult(
            t("degiro.import.summary", {
              transactionsImported: status.result.transactionsImported,
              purchaseLotsCreated: status.result.purchaseLotsCreated,
              lotAllocationsCreated: status.result.lotAllocationsCreated,
              duplicatesSkipped: status.result.duplicatesSkipped,
            }),
          );
          return;
        }

        if (status.status === "failed") {
          setImportLoading(false);
          setImportJobId(null);
          setError(status.error || t("common.error"));
        }
      } catch (err) {
        if (canceled) {
          return;
        }

        setImportLoading(false);
        setImportJobId(null);

        if (err instanceof Error && err.message) {
          setError(err.message);
        } else {
          setError(t("common.error"));
        }
      }
    };

    void pollStatus();
    const intervalId = window.setInterval(() => {
      void pollStatus();
    }, 1000);

    return () => {
      canceled = true;
      window.clearInterval(intervalId);
    };
  }, [importJobId, t]);

  const handleImport = async () => {
    if (!file) {
      setError(t("degiro.import.fileRequired"));
      return;
    }

    setImportLoading(true);
    setError("");
    setImportResult("");
    setImportStatus(null);
    setImportJobId(null);

    try {
      const startResult = await startImportDegiroCsv({ file });
      setImportJobId(startResult.jobId);
    } catch (err) {
      if (err instanceof Error && err.message) {
        setError(err.message);
      } else {
        setError(t("common.error"));
      }
      setImportLoading(false);
    }
  };

  const progressPercent = importStatus?.percentage ?? 0;
  const totalRows = importStatus?.totalRows ?? 0;
  const processedRows = importStatus?.processedRows ?? 0;
  const hasAfterStateContent = !!error || !!importResult;
  const viewState: "before" | "during" | "after" = importLoading
    ? "during"
    : hasAfterStateContent
      ? "after"
      : "before";

  return (
    <div className="space-y-6" aria-busy={importLoading}>
      <div className="flex items-center justify-between gap-3 flex-wrap">
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t("degiro.import.title")}
        </h2>
        <button
          type="button"
          onClick={onBack}
          disabled={importLoading}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg text-sm font-bold text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/60 transition-colors disabled:opacity-50"
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
          </svg>
          {t("degiro.common.backToHistory")}
        </button>
      </div>

      {viewState === "before" && (
        <p className="text-sm text-light-700 dark:text-gray-400">
          {t("degiro.import.hint")}
        </p>
      )}

      {viewState === "before" && (
        <div className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 p-5 bg-white/70 dark:bg-dark-900/60">
          <div className="flex flex-col sm:flex-row gap-4 sm:items-center">
            <input
              type="file"
              accept=".csv,text/csv"
              disabled={importLoading}
              onChange={(e) => {
                setFile(e.target.files?.[0] ?? null);
                setError("");
              }}
              className="block w-full text-sm text-dark-700 dark:text-gray-300 file:mr-4 file:py-3 file:px-4 file:rounded-lg file:border-0 file:bg-light-200 dark:file:bg-dark-700 file:text-dark-800 dark:file:text-gray-200 file:font-semibold hover:file:bg-light-300 dark:hover:file:bg-dark-600"
            />
            <button
              type="button"
              onClick={handleImport}
              disabled={importLoading || !file}
              className="px-6 py-3 rounded-xl bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-bold shadow-xl shadow-primary-500/30 disabled:opacity-50"
            >
              {importLoading ? t("common.processing") : t("degiro.import.button")}
            </button>
          </div>
        </div>
      )}

      {viewState === "during" && (
        <div className="flex items-center gap-3 px-5 py-4 rounded-xl border border-primary-600/30 dark:border-primary-500/30 bg-light-100/60 dark:bg-black/50">
          <span className="relative inline-flex w-6 h-6">
            <span className="absolute inset-0 rounded-full border-2 border-primary-500/30"></span>
            <span className="absolute inset-0 rounded-full border-2 border-transparent border-t-primary-500 border-r-primary-400 animate-spin"></span>
          </span>
          <div className="w-full space-y-2">
            <div className="flex items-center justify-between gap-2">
              <span className="text-sm font-semibold text-dark-900 dark:text-gray-200">
                {t("degiro.import.processingNotice")}
              </span>
              <span className="text-sm font-bold text-dark-900 dark:text-gray-200">
                {progressPercent}%
              </span>
            </div>
            <div className="h-2 w-full rounded-full bg-light-300/80 dark:bg-dark-700/80 overflow-hidden">
              <div
                className="h-full bg-primary-500 transition-all duration-300"
                style={{ width: `${progressPercent}%` }}
              />
            </div>
            <p className="text-xs text-light-700 dark:text-gray-400">
              {totalRows > 0
                ? t("degiro.import.progress", {
                    processedRows,
                    totalRows,
                  })
                : t("degiro.import.progressPreparing")}
            </p>
          </div>
        </div>
      )}

      {viewState === "after" && error && (
        <div className="p-4 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-xl">
          <div className="flex items-start gap-3">
            <svg
              className="w-5 h-5 text-red-600 dark:text-red-400 flex-shrink-0 mt-0.5"
              fill="none"
              viewBox="0 0 24 24"
              stroke="currentColor"
            >
              <path
                strokeLinecap="round"
                strokeLinejoin="round"
                strokeWidth={2}
                d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z"
              />
            </svg>
            <div className="space-y-1">
              <p className="text-sm font-bold text-red-800 dark:text-red-300">
                {t("common.error")}
              </p>
              <p className="text-sm text-red-700 dark:text-red-300 font-medium">
                {error}
              </p>
            </div>
          </div>
        </div>
      )}

      {viewState === "after" && !error && importResult && (
        <div className="space-y-4">
          <div className="p-4 bg-green-100/60 dark:bg-green-500/10 border-2 border-green-400/50 dark:border-green-500/50 rounded-xl text-green-800 dark:text-green-300 font-semibold">
            {importResult}
          </div>
          <button
            type="button"
            onClick={onBack}
            className="w-full px-6 py-3 rounded-xl bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-bold shadow-xl shadow-primary-500/30"
          >
            {t("degiro.import.goToHistory")}
          </button>
        </div>
      )}
    </div>
  );
}
