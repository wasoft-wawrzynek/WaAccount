import { useTranslation } from 'react-i18next';

interface LoadingCardProps {
  /** Defaults to the generic "Loading..." text. */
  message?: string;
}

export function LoadingCard({ message }: LoadingCardProps) {
  const { t } = useTranslation();

  return (
    <div className="p-5 bg-light-100/50 dark:bg-black/50 border border-primary-600/20 dark:border-primary-500/20 rounded-xl text-dark-700 dark:text-gray-300">
      <div className="flex items-center justify-center gap-3 min-h-12">
        <span className="relative inline-flex w-6 h-6">
          <span className="absolute inset-0 rounded-full border-2 border-primary-500/30"></span>
          <span className="absolute inset-0 rounded-full border-2 border-transparent border-t-primary-500 border-r-primary-400 animate-spin"></span>
        </span>
        <span className="text-sm font-semibold">{message ?? t('common.loading')}</span>
      </div>
    </div>
  );
}
