import { useTranslation } from 'react-i18next';
import type { InvoiceStatusResponse } from '../../api/index';

export function InvoiceStatusCards({ status }: { status: InvoiceStatusResponse }) {
  const { t } = useTranslation();

  return (
    <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
      <StatusCard
        active={status.isTimeLogReady}
        activeLabel={t('invoices.status.timeLogReady')}
        inactiveLabel={t('invoices.status.timeLogNotReady')}
        activeColor="green"
        inactiveColor="amber"
        linkUrl={status.timeLogSheetUrl}
        linkLabel={t('invoices.status.openSheet')}
      />
      <StatusCard
        active={status.isAlreadyGenerated}
        activeLabel={t('invoices.status.alreadyGenerated')}
        inactiveLabel={t('invoices.status.notGenerated')}
        activeColor="blue"
        inactiveColor="neutral"
        linkUrl={status.driveFileUrl}
        linkLabel={t('invoices.status.openInDrive')}
      />
    </div>
  );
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
  blue: {
    container: 'bg-blue-50/60 dark:bg-blue-500/10 border-blue-400/50 dark:border-blue-500/40',
    icon: 'text-blue-600 dark:text-blue-400',
    text: 'text-blue-700 dark:text-blue-300',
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
