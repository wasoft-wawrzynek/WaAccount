import { useTranslation } from 'react-i18next';
import { EditorModeActions } from './EditorModeActions';
import { BackButton } from './EditorCommon';

interface Props {
  title: string;
  onBack: () => void;
  hideBackButton?: boolean;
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
  hideBackButton = false,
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
      {!hideBackButton && <BackButton onClick={onBack} label={t('mortgage.shared.back')} />}
      <h2 className="hidden md:block text-2xl font-black text-dark-900 dark:text-primary-400">{title}</h2>
      <div className="flex-1" />
      <div className="hidden md:block">
        <EditorModeActions
          isEditMode={isEditMode}
          saving={saving}
          hasUnsavedChanges={hasUnsavedChanges}
          onEnterEditMode={onEnterEditMode}
          onDiscard={onDiscard}
          onSave={onSave}
        />
      </div>
    </div>
  );
}