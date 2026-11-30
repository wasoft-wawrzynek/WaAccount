import { useTranslation } from 'react-i18next';
import { useLocation, useNavigate } from 'react-router-dom';
import { WorkspaceModeSwitch } from '../../components/WorkspaceModeSwitch';
import { getModeFromPath, switchModePath } from './routes';

export function WorkspaceHeader() {
  const { t } = useTranslation();
  const { pathname } = useLocation();
  const navigate = useNavigate();

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t('investments.title')}
        </h2>
        <WorkspaceModeSwitch
          value={getModeFromPath(pathname)}
          onChange={(nextMode) => navigate(switchModePath(pathname, nextMode), { replace: true })}
        />
      </div>
    </div>
  );
}
