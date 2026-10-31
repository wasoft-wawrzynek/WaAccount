import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { InvoiceStatusResponse } from '../../../api/index';

export function InvoiceStatusCards({ status }: { status: InvoiceStatusResponse }) {
  const { t } = useTranslation();

  const timeLogReadiness = status.timeLogReadiness;
  const missingDates = timeLogReadiness?.missingDates ?? [];

  return (
    <div className="space-y-3">
      <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <StatusCard
          active={status.isTimeLogReady}
          activeLabel={t('invoices.status.timeLogReady')}
          inactiveLabel={t('invoices.status.timeLogNotReady')}
          activeColor="green"
          inactiveColor="amber"
          linkUrl={status.timeLogSheetUrl}
          linkLabel={t('invoices.status.open')}
        />
        <StatusCard
          active={status.isAlreadyGenerated}
          activeLabel={t('invoices.status.alreadyGenerated')}
          inactiveLabel={t('invoices.status.notGenerated')}
          activeColor="green"
          inactiveColor="neutral"
          linkUrl={status.driveFileUrl}
          linkLabel={t('invoices.status.open')}
        />
      </div>

      {!status.isTimeLogReady && timeLogReadiness && (
        <TimeLogMissingDatesPanel
          key={`${status.year}-${status.month}`}
          totalBusinessDays={timeLogReadiness.businessDaysTotal}
          completedBusinessDays={timeLogReadiness.businessDaysCompleted}
          missingDates={missingDates}
        />
      )}
    </div>
  );
}

function TimeLogMissingDatesPanel({
  totalBusinessDays,
  completedBusinessDays,
  missingDates,
}: {
  totalBusinessDays: number;
  completedBusinessDays: number;
  missingDates: string[];
}) {
  const { t, i18n } = useTranslation();
  const [isExpanded, setIsExpanded] = useState(false);

  const hasMissingDates = missingDates.length > 0;
  const locale = i18n.language === 'pl' ? 'pl-PL' : 'en-US';

  return (
    <div className="bg-light-100/60 dark:bg-black/40 border border-light-300 dark:border-dark-600 rounded-xl p-4 sm:p-5">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <div className="space-y-1">
          <div className="flex items-center gap-2">
            <span className="inline-block h-2 w-2 rounded-full bg-amber-500" aria-hidden="true"></span>
            <p className="text-sm font-bold text-dark-900 dark:text-white">{t('invoices.status.timeLogMissingDatesTitle')}</p>
            {hasMissingDates && (
              <span className="inline-flex items-center rounded-full border border-amber-400/60 dark:border-amber-500/50 bg-amber-100/70 dark:bg-amber-500/15 px-2 py-0.5 text-xs font-bold text-amber-900 dark:text-amber-200">
                {missingDates.length}
              </span>
            )}
          </div>
          <p className="text-sm text-dark-600 dark:text-gray-300">
            {t('invoices.status.timeLogProgress', {
              completed: completedBusinessDays,
              total: totalBusinessDays,
            })}
          </p>
          <p className="text-sm font-semibold text-dark-800 dark:text-gray-200">
            {t('invoices.status.timeLogMissingDatesSummary', { count: missingDates.length })}
          </p>
        </div>

        {hasMissingDates && (
          <button
            type="button"
            onClick={() => setIsExpanded((current) => !current)}
            className="inline-flex items-center justify-center gap-2 rounded-lg border border-light-400 dark:border-dark-500 px-3 py-1.5 text-sm font-semibold text-dark-700 dark:text-gray-200 hover:bg-light-200/70 dark:hover:bg-dark-700/30 transition-colors"
          >
            <span>{isExpanded ? t('invoices.status.timeLogHideMissingDates') : t('invoices.status.timeLogShowMissingDates', { count: missingDates.length })}</span>
          </button>
        )}
      </div>

      {hasMissingDates && isExpanded && (
        <div className="mt-4 flex flex-wrap gap-2">
          {missingDates.map((date, index) => (
            <span
              key={`${date}-${index}`}
              className="inline-flex items-center rounded-full border border-light-400 dark:border-dark-500 bg-light-200/70 dark:bg-dark-700/40 px-3 py-1 text-xs font-semibold text-dark-800 dark:text-gray-200"
            >
              {formatMissingDate(date, locale)}
            </span>
          ))}
        </div>
      )}

      {!hasMissingDates && (
        <p className="mt-4 text-sm text-dark-700 dark:text-gray-300">{t('invoices.status.timeLogNoMissingDatesHint')}</p>
      )}
    </div>
  );
}

function formatMissingDate(dateString: string, locale: string) {
  const parsedDate = new Date(`${dateString}T00:00:00`);
  if (Number.isNaN(parsedDate.getTime())) {
    return dateString;
  }

  return new Intl.DateTimeFormat(locale, {
    weekday: 'short',
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  }).format(parsedDate);
}

const colorMap = {
  green: {
    container: 'bg-green-50/60 dark:bg-green-500/10 border-green-400/50 dark:border-green-500/40',
    icon: 'text-green-600 dark:text-green-400',
    text: 'text-green-700 dark:text-green-300',
  },
  amber: {
    container: 'bg-amber-50/60 dark:bg-amber-500/10 border-amber-400/50 dark:border-amber-500/40',
    icon: 'text-amber-600 dark:text-amber-400',
    text: 'text-amber-700 dark:text-amber-300',
  },
  neutral: {
    container: 'bg-light-100/50 dark:bg-black/40 border-light-300 dark:border-dark-600',
    icon: 'text-dark-500 dark:text-gray-400',
    text: 'text-dark-600 dark:text-gray-300',
  },
} as const;

type ColorVariant = keyof typeof colorMap;

function StatusCard({ active, activeLabel, inactiveLabel, activeColor, inactiveColor, linkUrl, linkLabel }: {
  active: boolean;
  activeLabel: string;
  inactiveLabel: string;
  activeColor: ColorVariant;
  inactiveColor: ColorVariant;
  linkUrl?: string | null;
  linkLabel?: string;
}) {
  const colors = active ? colorMap[activeColor] : colorMap[inactiveColor];

  return (
    <div className={`flex items-center gap-3 p-4 rounded-xl border-2 ${colors.container}`}>
      <svg className={`w-5 h-5 flex-shrink-0 ${colors.icon}`} fill="none" viewBox="0 0 24 24" stroke="currentColor">
        {active
          ? <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
          : <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
        }
      </svg>
      <span className={`font-semibold ${colors.text}`}>
        {active ? activeLabel : inactiveLabel}
      </span>
      {linkUrl && (
        <a href={linkUrl} target="_blank" rel="noopener noreferrer" className={`ml-auto text-sm font-medium underline underline-offset-2 hover:no-underline ${colors.text}`}>
          {linkLabel}
        </a>
      )}
    </div>
  );
}
