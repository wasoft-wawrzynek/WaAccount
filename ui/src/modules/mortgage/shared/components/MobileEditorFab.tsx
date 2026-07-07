import { createPortal } from 'react-dom';
import { useTranslation } from 'react-i18next';

interface Props {
  isEditMode: boolean;
  saving: boolean;
  hasUnsavedChanges: boolean;
  onEnterEditMode: () => void;
  onDiscard: () => void;
  onSave: () => void;
  onAdd?: () => void;
  addAriaLabel?: string;
}

export function MobileEditorFab({
  isEditMode,
  saving,
  hasUnsavedChanges,
  onEnterEditMode,
  onDiscard,
  onSave,
  onAdd,
  addAriaLabel,
}: Props) {
  const { t } = useTranslation();

  return createPortal(
    <div className="fixed bottom-6 right-4 z-[9999] md:hidden flex flex-row items-center gap-3">
      {isEditMode ? (
        <>
          <button
            type="button"
            onClick={onDiscard}
            disabled={saving}
            className="h-12 w-12 inline-flex items-center justify-center rounded-2xl bg-white/80 dark:bg-dark-800/90 backdrop-blur-xl border border-red-500/20 dark:border-red-400/20 shadow-xl shadow-black/20 text-red-600 dark:text-red-400 hover:bg-red-50 dark:hover:bg-red-500/10 active:scale-95 transition-all disabled:opacity-40"
            aria-label={t('common.discard')}
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
          <button
            type="button"
            onClick={onSave}
            disabled={saving || !hasUnsavedChanges}
            className="h-12 w-12 inline-flex items-center justify-center rounded-2xl bg-green-600 dark:bg-green-500 shadow-xl shadow-green-600/30 dark:shadow-green-500/30 text-white active:scale-95 transition-all disabled:opacity-40"
            aria-label={t('common.save')}
          >
            {saving ? (
              <svg className="animate-spin w-5 h-5" fill="none" viewBox="0 0 24 24">
                <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
              </svg>
            ) : (
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M5 13l4 4L19 7" />
              </svg>
            )}
          </button>
        </>
      ) : (
        <>
          <button
            type="button"
            onClick={onEnterEditMode}
            className="h-12 w-12 inline-flex items-center justify-center rounded-2xl bg-white/80 dark:bg-dark-800/90 backdrop-blur-xl border border-primary-600/20 dark:border-primary-500/20 shadow-xl shadow-black/20 text-primary-700 dark:text-primary-400 hover:bg-primary-600/10 dark:hover:bg-primary-500/10 active:scale-95 transition-all"
            aria-label={t('common.edit')}
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M16.862 3.487a2.25 2.25 0 113.182 3.182L8.25 18.463 3 21l2.537-5.25L16.862 3.487z" />
            </svg>
          </button>
          {onAdd && (
            <button
              type="button"
              onClick={onAdd}
              className="h-12 w-12 inline-flex items-center justify-center rounded-2xl bg-primary-600 dark:bg-primary-500 shadow-xl shadow-primary-600/30 dark:shadow-primary-500/30 text-black active:scale-95 transition-all"
              aria-label={addAriaLabel ?? t('common.add')}
              title={addAriaLabel ?? t('common.add')}
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
              </svg>
            </button>
          )}
        </>
      )}
    </div>,
    document.body
  );
}
