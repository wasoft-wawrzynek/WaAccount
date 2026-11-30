import { IconPencil, IconTrash } from '@tabler/icons-react';
import { useTranslation } from 'react-i18next';
import type { OperationItem } from '../../../api/investments/models';
import { IconButton } from '../../../components/ui/IconButton';
import { OperationRow } from './OperationRow';
import { getOperationKind } from './operationKinds';

interface Props {
  operations: OperationItem[];
  canManage: boolean;
  busy: boolean;
  onEditOperation: (operation: OperationItem) => void;
  onDeleteOperation: (operation: OperationItem) => void;
}

export function OperationsTable({ operations, canManage, busy, onEditOperation, onDeleteOperation }: Props) {
  const { t } = useTranslation();

  if (operations.length === 0) {
    return <p className="text-sm text-light-600 dark:text-gray-400 italic">{t('investments.detail.noOperations')}</p>;
  }

  return (
    <div className="divide-y divide-primary-600/10 dark:divide-primary-500/10">
      {operations.map((operation) => (
        <OperationRow
          key={operation.id}
          kind={getOperationKind(operation)}
          operation={operation}
          actions={canManage ? (
            <div className="flex items-center gap-2">
              <IconButton
                variant="default"
                size="sm"
                onClick={() => onEditOperation(operation)}
                aria-label={t('common.edit')}
                title={t('common.edit')}
              >
                <IconPencil className="w-4 h-4" aria-hidden="true" />
              </IconButton>
              <IconButton
                variant="danger"
                size="sm"
                onClick={() => onDeleteOperation(operation)}
                disabled={busy}
                aria-label={t('common.delete')}
                title={t('common.delete')}
              >
                <IconTrash className="w-4 h-4" aria-hidden="true" />
              </IconButton>
            </div>
          ) : null}
        />
      ))}
    </div>
  );
}
