import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import {
  getImportDegiroCsvStatus,
  startImportDegiroCsv,
  type ImportDegiroCsvStatusResponse,
} from "../../../api";
import { clearHistoryCache } from "../history/historyCache";
import { ImportProgressCard } from "./ImportProgressCard";
import { ImportErrorCard, ImportSuccessCard } from "./ImportResultCards";

type ImportViewProps = {
  onBack: () => void;
};

export function ImportView({ onBack }: ImportViewProps) {
  const { t } = useTranslation();
  const [file, setFile] = useState<File | null>(null);
  const [importLoading, setImportLoading] = useState(false);
  const [importResult, setImportResult] = useState("");
  const [error, setError] = useState("");
  const [importJobId, setImportJobId] = useState<string | null>(null);
  const [importStatus, setImportStatus] = useState<ImportDegiroCsvStatusResponse | null>(null);

  useEffect(() => {
    if (!importJobId) return;
    let canceled = false;

    const pollStatus = async () => {
      try {
        const status = await getImportDegiroCsvStatus(importJobId);
        if (canceled) return;
        setImportStatus(status);

        if (status.status === "completed") {
          setImportLoading(false);
          setImportJobId(null);
          clearHistoryCache();
          if (!status.result) { setError(t("common.error")); return; }
          if (status.result.errors.length > 0) { setError(status.result.errors[0]); return; }
          setImportResult(t("degiro.import.summary", {
            transactionsImported: status.result.transactionsImported,
            purchaseLotsCreated: status.result.purchaseLotsCreated,
            lotAllocationsCreated: status.result.lotAllocationsCreated,
            duplicatesSkipped: status.result.duplicatesSkipped,
          }));
          return;
        }

        if (status.status === "failed") {
          setImportLoading(false);
          setImportJobId(null);
          setError(status.error || t("common.error"));
        }
      } catch (err) {
        if (canceled) return;
        setImportLoading(false);
        setImportJobId(null);
        setError(err instanceof Error && err.message ? err.message : t("common.error"));
      }
    };

    void pollStatus();
    const intervalId = window.setInterval(() => { void pollStatus(); }, 1000);
    return () => { canceled = true; window.clearInterval(intervalId); };
  }, [importJobId, t]);

  const handleImport = async () => {
    if (!file) { setError(t("degiro.import.fileRequired")); return; }
    setImportLoading(true);
    setError("");
    setImportResult("");
    setImportStatus(null);
    setImportJobId(null);

    try {
      const startResult = await startImportDegiroCsv({ file });
      setImportJobId(startResult.jobId);
    } catch (err) {
      setError(err instanceof Error && err.message ? err.message : t("common.error"));
      setImportLoading(false);
    }
  };

  const hasAfterStateContent = !!error || !!importResult;
  const viewState: "before" | "during" | "after" = importLoading ? "during" : hasAfterStateContent ? "after" : "before";

  return (
    <div className="space-y-6" aria-busy={importLoading}>
      <div className="flex items-start sm:items-center justify-between gap-3">
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t("degiro.import.title")}
        </h2>
        <button
          type="button"
          onClick={onBack}
          disabled={importLoading}
          aria-label={t("degiro.common.backToHistory")}
          className="shrink-0 inline-flex items-center justify-center gap-2 h-10 px-3 sm:px-4 rounded-lg border border-light-400/80 dark:border-dark-500 text-dark-700 dark:text-gray-200 bg-white/80 dark:bg-dark-800/80 hover:bg-light-100 dark:hover:bg-dark-700 transition-colors disabled:opacity-50"
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
          </svg>
          <span className="hidden sm:inline text-sm font-bold">{t("degiro.common.backToHistory")}</span>
        </button>
      </div>

      {viewState === "before" && (
        <>
          <p className="text-sm text-light-700 dark:text-gray-400">{t("degiro.import.hint")}</p>
          <div className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 p-5 bg-white/70 dark:bg-dark-900/60">
            <div className="flex flex-col sm:flex-row gap-4 sm:items-center">
              <input
                type="file"
                accept=".csv,text/csv"
                disabled={importLoading}
                onChange={(e) => { setFile(e.target.files?.[0] ?? null); setError(""); }}
                className="block w-full text-sm text-dark-700 dark:text-gray-300 file:mr-4 file:py-3 file:px-4 file:rounded-lg file:border-0 file:bg-light-200 dark:file:bg-dark-700 file:text-dark-800 dark:file:text-gray-200 file:font-semibold hover:file:bg-light-300 dark:hover:file:bg-dark-600"
              />
              <button
                type="button"
                onClick={handleImport}
                disabled={importLoading || !file}
                className="px-6 py-3 rounded-xl bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-bold shadow-xl shadow-primary-500/30 disabled:opacity-50"
              >
                {t("degiro.import.button")}
              </button>
            </div>
          </div>
        </>
      )}

      {viewState === "during" && <ImportProgressCard importStatus={importStatus} />}

      {viewState === "after" && error && <ImportErrorCard error={error} />}
      {viewState === "after" && !error && importResult && (
        <ImportSuccessCard importResult={importResult} onBack={onBack} />
      )}
    </div>
  );
}
