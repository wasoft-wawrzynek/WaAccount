import { BackButton } from '../shared/components/EditorCommon';
import { WorkspaceModeSwitch } from '../../../components/WorkspaceModeSwitch';

export type MortgageMode = 'analysis' | 'setup';

interface Props {
  mortgageName: string;
  activeMode: MortgageMode;
  onModeChange: (mode: MortgageMode) => void;
  onBackToList: () => void;
}

export function MortgageDetailHeader({ mortgageName, activeMode, onModeChange, onBackToList }: Props) {
  const switchMode = activeMode === 'setup' ? 'edit' : 'analysis';

  return (
    <div>
      <div className="flex items-center gap-3 mb-4">
        <BackButton onClick={onBackToList} />
        <h2 className="text-xl font-black text-dark-900 dark:text-primary-400 truncate min-w-0 flex-1">
          {mortgageName}
        </h2>
        <WorkspaceModeSwitch
          value={switchMode}
          onChange={(mode) => onModeChange(mode === 'edit' ? 'setup' : 'analysis')}
        />
      </div>
    </div>
  );
}
