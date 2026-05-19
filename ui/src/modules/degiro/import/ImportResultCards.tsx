import { useTranslation } from 'react-i18next';
import { AppButton } from '../../../components/ui/AppButton';

interface ErrorCardProps {
  error: string;
}

export function ImportErrorCard({ error }: ErrorCardProps) {
  const { t } = useTranslation();

  return (
    <div className="p-4 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-xl">
      <div className="flex items-start gap-3">
        <svg className="w-5 h-5 text-red-600 dark:text-red-400 flex-shrink-0 mt-0.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
        </svg>
        <div className="space-y-1">
          <p className="text-sm font-bold text-red-800 dark:text-red-300">{t('common.error')}</p>
          <p className="text-sm text-red-700 dark:text-red-300 font-medium">{error}</p>
        </div>
      </div>
    </div>
  );
}

interface SuccessCardProps {
  importResult: string;
  onBack: () => void;
}

export function ImportSuccessCard({ importResult, onBack }: SuccessCardProps) {
  const { t } = useTranslation();

  return (
    <div className="space-y-4">
      <div className="p-4 bg-green-100/60 dark:bg-green-500/10 border-2 border-green-400/50 dark:border-green-500/50 rounded-xl text-green-800 dark:text-green-300 font-semibold">
        {importResult}
      </div>
      <div className="flex justify-end">
        <AppButton variant="primary" size="lg" onClick={onBack}>
          {t('degiro.import.goToHistory')}
        </AppButton>
      </div>
    </div>
  );
}
