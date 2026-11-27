import type { ReactNode } from 'react';
import { IconChevronRight, IconPencil, IconPlus, type Icon } from '@tabler/icons-react';
import { useTranslation } from 'react-i18next';
import { IconButton } from '../../../components/ui/IconButton';
import { Panel } from '../../../components/ui/Panel';
import { DetailsLink } from '../shared/DetailsLink';

interface SectionProps {
  title: string;
  addLabel: string;
  emptyText: string;
  isEmpty: boolean;
  /** Disables adding while a list action is running. */
  busy: boolean;
  onAdd: () => void;
  /** `EditableListRow`s */
  children: ReactNode;
}

/** Panel listing accounts or loans with add/edit/remove actions. */
export function EditableListSection({ title, addLabel, emptyText, isEmpty, busy, onAdd, children }: SectionProps) {
  return (
    <Panel
      title={title}
      actions={(
        <IconButton variant="primary" size="sm" onClick={onAdd} disabled={busy} aria-label={addLabel} title={addLabel}>
          <IconPlus className="w-4 h-4" aria-hidden="true" />
        </IconButton>
      )}
    >
      {isEmpty ? (
        <p className="text-sm text-light-600 dark:text-gray-400">{emptyText}</p>
      ) : (
        <div className="divide-y divide-primary-600/10 dark:divide-primary-500/10">{children}</div>
      )}
    </Panel>
  );
}

interface RowProps {
  detailsPath: string;
  title: string;
  subtitle: string;
  amount: string;
  amountHint?: string | null;
  removeLabel: string;
  removeIcon: Icon;
  /** Disables removing while a list action is running. */
  busy: boolean;
  onEdit: () => void;
  onRemove: () => void;
}

export function EditableListRow({
  detailsPath,
  title,
  subtitle,
  amount,
  amountHint,
  removeLabel,
  removeIcon: RemoveIcon,
  busy,
  onEdit,
  onRemove,
}: RowProps) {
  const { t } = useTranslation();

  return (
    <div className="flex flex-wrap items-center justify-between gap-3 py-3">
      <DetailsLink
        to={detailsPath}
        className="group text-left min-w-0 flex-1 rounded-lg px-1 py-1 -mx-1 transition-colors hover:bg-primary-100/40 dark:hover:bg-primary-900/20"
      >
        <div className="flex items-center gap-2 min-w-0">
          <p className="font-semibold text-dark-900 dark:text-white truncate">{title}</p>
          <IconChevronRight
            className="w-4 h-4 shrink-0 text-light-500 dark:text-gray-500 transition-transform group-hover:translate-x-0.5"
            aria-hidden="true"
          />
        </div>
        <p className="text-xs text-light-600 dark:text-gray-400 truncate">{subtitle}</p>
      </DetailsLink>

      <div className="flex items-center gap-2">
        <div className="text-right whitespace-nowrap">
          <span className="font-bold block text-dark-900 dark:text-light-300">{amount}</span>
          {amountHint ? (
            <span className="text-xs font-semibold block text-light-600 dark:text-gray-400">{amountHint}</span>
          ) : null}
        </div>

        <IconButton variant="default" size="sm" onClick={onEdit} aria-label={t('common.edit')} title={t('common.edit')}>
          <IconPencil className="w-4 h-4" aria-hidden="true" />
        </IconButton>
        <IconButton variant="danger" size="sm" onClick={onRemove} disabled={busy} aria-label={removeLabel} title={removeLabel}>
          <RemoveIcon className="w-4 h-4" aria-hidden="true" />
        </IconButton>
      </div>
    </div>
  );
}
