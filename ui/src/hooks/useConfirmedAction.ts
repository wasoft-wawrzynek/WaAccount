import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../api';

/**
 * Runs destructive list actions (delete, archive) after a confirmation, then `onDone` (usually a reload).
 * Tracks whether an action is running and the error of the last one, for a banner next to the list.
 */
export function useConfirmedAction(onDone: () => Promise<void>) {
  const { t } = useTranslation();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  const run = async (confirmMessage: string, action: () => Promise<unknown>) => {
    if (!window.confirm(confirmMessage)) {
      return;
    }

    try {
      setBusy(true);
      setError('');
      await action();
      await onDone();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setBusy(false);
    }
  };

  return { busy, error, run };
}
