import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { formatDate } from '../shared/helpers';
import { OperationAmount } from './OperationAmount';
import { OperationKindLabel } from './OperationKindLabel';
import { OPERATION_KINDS, getSignedAmount, type OperationKind, type OperationLike } from './operationKinds';

interface Props {
  kind: OperationKind;
  operation: OperationLike & { date: string };
  /** E.g. edit/delete buttons, shown after the amount. */
  actions?: ReactNode;
}

export function OperationRow({ kind, operation, actions }: Props) {
  const { t } = useTranslation();

  return (
    <article className="py-3.5">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0 space-y-1.5">
          <div className="flex items-center gap-2 flex-wrap">
            <span
              className={`px-2 py-0.5 rounded-full text-[11px] font-bold tracking-wide ${getBadgeClass(getSignedAmount(kind, operation.amount))}`}
              title={t(`investments.types.${kind}`)}
            >
              <OperationKindLabel kind={kind} />
            </span>
            <span className="text-xs font-semibold text-light-600 dark:text-gray-400">{formatDate(operation.date)}</span>
          </div>

          <OperationAccounts kind={kind} operation={operation} />
        </div>

        <div className="shrink-0 text-right flex items-start gap-2">
          <p className="text-base font-black whitespace-nowrap text-light-700 dark:text-gray-300">
            <OperationAmount kind={kind} operation={operation} />
          </p>
          {actions}
        </div>
      </div>
    </article>
  );
}

function OperationAccounts({ kind, operation }: { kind: OperationKind; operation: OperationLike }) {
  const sourceName = operation.sourceAccount?.name ?? '—';
  const destinationName = operation.destinationAccount?.name ?? '—';

  return (
    <p className="text-sm text-light-700 dark:text-gray-300">
      {OPERATION_KINDS[kind].accounts === 'both' ? (
        <>
          {sourceName}
          <span className="mx-2 text-light-500 dark:text-gray-500">→</span>
          {destinationName}
        </>
      ) : OPERATION_KINDS[kind].accounts === 'source' ? sourceName : destinationName}
    </p>
  );
}

function getBadgeClass(signedAmount: number): string {
  if (signedAmount > 0) {
    return 'bg-primary-100 dark:bg-primary-900/40 text-primary-800 dark:text-primary-300';
  }

  if (signedAmount < 0) {
    return 'bg-red-100 dark:bg-red-950/45 text-red-800 dark:text-red-300';
  }

  return 'bg-dark-200/70 dark:bg-dark-800/80 text-dark-700 dark:text-gray-200';
}
