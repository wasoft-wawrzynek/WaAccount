import { useTranslation } from 'react-i18next';
import { WorkspaceModeSwitch, type WorkspaceMode } from '../../components/WorkspaceModeSwitch';

export type InvestmentsMode = WorkspaceMode;

interface Props {
  mode: InvestmentsMode;
  onModeChange: (mode: InvestmentsMode) => void;
}

export function WorkspaceHeader({ mode, onModeChange }: Props) {
  const { t } = useTranslation();

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t('investments.title')}
        </h2>
        <WorkspaceModeSwitch
          value={mode}
          onChange={onModeChange}
        />
      </div>
      <p className="text-sm text-light-600 dark:text-gray-400">
        {t('investments.description')}
      </p>
    </div>
  );
}
