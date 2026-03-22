import { useTranslation } from 'react-i18next';
import { EditorModeActions } from './EditorModeActions';

interface Props {
  title: string;
  onBack: () => void;
  isEditMode: boolean;
  saving: boolean;
  hasUnsavedChanges: boolean;
  onEnterEditMode: () => void;
  onDiscard: () => void;
  onSave: () => void;
}

export function EditorViewHeader({
  title,
  onBack,
  isEditMode,
  saving,
  hasUnsavedChanges,
  onEnterEditMode,
  onDiscard,
  onSave
}: Props) {
  const { t } = useTranslation();

  return (
    <div className="flex items-center gap-4 flex-wrap">
      <button
        type="button"
        onClick={onBack}
        className="w-10 h-10 rounded-xl bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 flex items-center justify-center transition-all"
        aria-label={t('mortgage.shared.back')}
      >
        <svg className="w-4 h-4 text-dark-700 dark:text-gray-300" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
        </svg>
      </button>
      <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">{title}</h2>
      <div className="flex-1" />
      <EditorModeActions
        isEditMode={isEditMode}
        saving={saving}
        hasUnsavedChanges={hasUnsavedChanges}
        onEnterEditMode={onEnterEditMode}
        onDiscard={onDiscard}
        onSave={onSave}
      />
    </div>
  );
}