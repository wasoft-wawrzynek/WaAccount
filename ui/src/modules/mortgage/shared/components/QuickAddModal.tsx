import { useEffect, type ReactNode } from 'react';
import { createPortal } from 'react-dom';
import { useTranslation } from 'react-i18next';
import { AppButton } from '../../../../components/ui/AppButton';
import { ErrorAlert } from './EditorCommon';

interface Props {
  title: string;
  confirmLabel?: string;
  onCancel: () => void;
  onConfirm: () => void;
  isSaving: boolean;
  error: string;
  children: ReactNode;
}

export function QuickAddModal({ title, confirmLabel, onCancel, onConfirm, isSaving, error, children }: Props) {
  const { t } = useTranslation();

  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onCancel();
    };
    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  }, [onCancel]);

  return createPortal(
    <div
      className="fixed inset-0 z-[10000] flex items-end sm:items-center justify-center p-4 sm:p-6"
      role="dialog"
      aria-modal="true"
      aria-labelledby="quick-add-modal-title"
    >
      {/* Backdrop */}
      <div
        className="absolute inset-0 bg-black/50 backdrop-blur-sm"
        onClick={onCancel}
        aria-hidden="true"
      />
      {/* Panel */}
      <div className="relative w-full max-w-sm rounded-2xl bg-white dark:bg-dark-900 shadow-2xl border border-light-200 dark:border-dark-700 p-6 space-y-5">
        <h3 id="quick-add-modal-title" className="text-lg font-black text-dark-900 dark:text-white">
          {title}
        </h3>
        <div className="space-y-4">
          {children}
        </div>
        {error && <ErrorAlert message={error} />}
        <div className="flex justify-end gap-3 pt-1">
          <AppButton variant="secondary" onClick={onCancel} disabled={isSaving}>
            {t('common.cancel')}
          </AppButton>
          <AppButton variant="primary" onClick={onConfirm} isLoading={isSaving} disabled={isSaving}>
            {confirmLabel ?? t('common.add')}
          </AppButton>
        </div>
      </div>
    </div>,
    document.body
  );
}
