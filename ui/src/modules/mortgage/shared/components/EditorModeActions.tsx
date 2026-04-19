import { useTranslation } from 'react-i18next';
import { AppButton } from '../../../../components/ui/AppButton';
import { IconButton } from '../../../../components/ui/IconButton';

interface Props {
  isEditMode: boolean;
  saving: boolean;
  hasUnsavedChanges: boolean;
  onEnterEditMode: () => void;
  onDiscard: () => void;
  onSave: () => void;
}

export function EditorModeActions({
  isEditMode,
  saving,
  hasUnsavedChanges,
  onEnterEditMode,
  onDiscard,
  onSave
}: Props) {
  const { t } = useTranslation();

  if (!isEditMode) {
    return (
      <IconButton
        variant="primary"
        onClick={onEnterEditMode}
        aria-label={t('common.edit')}
        title={t('common.edit')}
      >
        <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M16.862 3.487a2.25 2.25 0 113.182 3.182L8.25 18.463 3 21l2.537-5.25L16.862 3.487z" />
        </svg>
      </IconButton>
    );
  }

  return (
    <div className="flex flex-wrap items-center justify-end gap-2 sm:gap-3">
      <AppButton variant="secondary" onClick={onDiscard} disabled={saving}>
        {t('common.discard')}
      </AppButton>
      <AppButton
        variant="primary"
        onClick={onSave}
        disabled={saving || !hasUnsavedChanges}
        isLoading={saving}
      >
        {saving ? t('common.processing') : t('common.save')}
      </AppButton>
    </div>
  );
}
