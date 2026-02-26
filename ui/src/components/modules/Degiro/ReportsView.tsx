import { useTranslation } from 'react-i18next';

export function ReportsView() {
  const { t } = useTranslation();

  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
        {t('degiro.reports.title')}
      </h2>
      <div className="p-5 bg-light-100/50 dark:bg-black/50 border border-primary-600/20 dark:border-primary-500/20 rounded-xl text-dark-700 dark:text-gray-300 font-medium">
        {t('degiro.reports.empty')}
      </div>
    </div>
  );
}