import { useTranslation } from 'react-i18next';
import { BackIconButton } from '../../../components/ui/BackIconButton';

interface Props {
  title: string;
  subtitle: string;
  balance: string;
  /** Secondary balance line, e.g. the approximate value in the main currency. */
  balanceHint?: string | null;
  onBack: () => void;
}

export function DetailsHeader({ title, subtitle, balance, balanceHint, onBack }: Props) {
  const { t } = useTranslation();

  return (
    <div className="flex items-center justify-between gap-3 flex-wrap">
      <div className="min-w-0 flex items-start gap-2">
        <BackIconButton onClick={onBack} label={t('investments.detail.backToList')} />
        <div className="min-w-0">
          <h3 className="text-xl font-black text-dark-900 dark:text-white truncate">{title}</h3>
          <p className="text-xs text-light-600 dark:text-gray-400">{subtitle}</p>
        </div>
      </div>
      <div className="text-right">
        <p className="text-2xl font-black text-dark-900 dark:text-primary-300">{balance}</p>
        {balanceHint ? (
          <p className="text-xs font-semibold text-light-600 dark:text-gray-400">{balanceHint}</p>
        ) : null}
      </div>
    </div>
  );
}
