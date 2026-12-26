import { useTranslation } from 'react-i18next';
import { EditorModeActions } from './EditorModeActions';
import { BackButton } from './EditorCommon';
import { IconButton } from '../../../../components/ui/IconButton';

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
  onQuickAdd?: () => void;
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
  onSave,
  onQuickAdd,
}: Props) {
  const { t } = useTranslation();

  return (
    <div className="flex items-center gap-4 flex-wrap">
      {!hideBackButton && <BackButton onClick={onBack} label={t('mortgage.shared.back')} />}
      <h2 className="hidden md:block text-2xl font-black text-dark-900 dark:text-primary-400">{title}</h2>
      <div className="flex-1" />
      <div className="hidden md:flex items-center gap-2">
        {!isEditMode && onQuickAdd && (
          <IconButton
            variant="primary"
            onClick={onQuickAdd}
            aria-label={t('common.add')}
            title={t('common.add')}
          >
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
            </svg>
          </IconButton>
        )}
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