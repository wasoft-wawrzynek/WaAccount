import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import { deleteInvestmentOperation } from '../../../api/investments/endpoints';
import type { OperationItem } from '../../../api/investments/models';
import { ErrorBanner } from '../../../components/ui/ErrorBanner';
import { Panel } from '../../../components/ui/Panel';
import { OperationActionButton } from './OperationActionButton';
import { OperationDialog } from './OperationDialog';
import { createDraftFromOperation, createOperationDraft, type ContextAccount, type OperationDraft } from './operationForm';
import type { OperationKind } from './operationKinds';
import { OperationsTable } from './OperationsTable';

export interface OperationAction {
  kind: OperationKind;
  primary?: boolean;
  /** When set, the action is disabled and this explains why. */
  disabledReason?: string;
}

interface Props {
  operations: OperationItem[];
  /** The account or loan the operations belong to; new operations are pre-filled with it. */
  contextAccount: ContextAccount;
  /** Operations that can be added; omit for read-only views. */
  actions?: OperationAction[];
  onChanged: () => Promise<void>;
}

/** Operations of one account or loan, with adding, editing and deleting when `actions` are given. */
export function OperationsSection({ operations, contextAccount, actions, onChanged }: Props) {
  const { t } = useTranslation();
  const canManage = actions !== undefined;
  const [draft, setDraft] = useState<OperationDraft | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState('');

  const deleteOperation = async (operation: OperationItem) => {
    if (!window.confirm(t('investments.edit.confirmDeleteOperation'))) {
      return;
    }

    try {
      setDeleting(true);
      setDeleteError('');
      await deleteInvestmentOperation(operation.id);
      await onChanged();
    } catch (err) {
      setDeleteError((err as ApiError).message || t('common.error'));
    } finally {
      setDeleting(false);
    }
  };

  return (
    <>
      {actions ? (
        <div className="flex flex-wrap items-center gap-2">
          {actions.map((action) => (
            <OperationActionButton
              key={action.kind}
              {...action}
              onClick={() => setDraft(createOperationDraft(action.kind, contextAccount))}
            />
          ))}
        </div>
      ) : null}

      <ErrorBanner message={deleteError} />

      <Panel title={t('investments.detail.operationsTitle')}>
        <OperationsTable
          operations={operations}
          canManage={canManage}
          busy={deleting}
          onEditOperation={(operation) => setDraft(createDraftFromOperation(operation))}
          onDeleteOperation={deleteOperation}
        />
      </Panel>

      {draft ? (
        <OperationDialog
          initialDraft={draft}
          onClose={() => setDraft(null)}
          onSaved={() => {
            setDraft(null);
            void onChanged();
          }}
        />
      ) : null}
    </>
  );
}
