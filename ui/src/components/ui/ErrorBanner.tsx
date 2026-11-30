import { useTranslation } from 'react-i18next';

interface ErrorBannerProps {
  /** Nothing is rendered when empty, so forms can pass their error state directly. */
  message: string | null | undefined;
  onRetry?: () => void;
}

export function ErrorBanner({ message, onRetry }: ErrorBannerProps) {
  const { t } = useTranslation();

  if (!message) {
    return null;
  }

  return (
    <div
      role="alert"
      className="flex items-center gap-3 rounded-xl border border-red-400/40 bg-red-500/10 px-4 py-3 text-sm text-red-700 dark:text-red-300"
    >
      <p className="min-w-0">{message}</p>
      {onRetry ? (
        <button
          type="button"
          onClick={onRetry}
          className="ml-auto shrink-0 font-semibold underline underline-offset-2 hover:text-red-800 dark:hover:text-red-200"
        >
          {t('common.retry')}
        </button>
      ) : null}
    </div>
  );
}
