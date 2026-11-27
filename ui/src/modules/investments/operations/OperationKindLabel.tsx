import { useTranslation } from 'react-i18next';
import { OPERATION_KINDS, type OperationKind } from './operationKinds';

interface Props {
  kind: OperationKind;
  iconSize?: 'sm' | 'md';
}

/** Kind icon with its short name; on small screens only the icon is visible. */
export function OperationKindLabel({ kind, iconSize = 'sm' }: Props) {
  const { t } = useTranslation();
  const KindIcon = OPERATION_KINDS[kind].icon;
  const fullName = t(`investments.types.${kind}`);

  return (
    <span className="inline-flex items-center gap-1.5 min-w-0">
      <KindIcon className={`${iconSize === 'md' ? 'h-5 w-5' : 'h-4 w-4'} shrink-0`} aria-hidden="true" />
      <span className="hidden sm:inline">{t(`investments.typesShort.${kind}`)}</span>
      <span className="sr-only sm:hidden">{fullName}</span>
    </span>
  );
}
