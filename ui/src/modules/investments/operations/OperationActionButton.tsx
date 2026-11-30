import { useTranslation } from 'react-i18next';
import { AppButton } from '../../../components/ui/AppButton';
import { OperationKindLabel } from './OperationKindLabel';
import { OPERATION_KINDS, type OperationKind } from './operationKinds';

interface Props {
  kind: OperationKind;
  primary?: boolean;
  /** When set, the button is disabled and this explains why. */
  disabledReason?: string;
  onClick: () => void;
}

/** Button that starts creating an operation of the given kind. */
export function OperationActionButton({ kind, primary = false, disabledReason, onClick }: Props) {
  const { t } = useTranslation();
  const label = t(`investments.edit.actions.${OPERATION_KINDS[kind].actionLabelKey}`);

  return (
    <AppButton
      variant={primary ? 'primary' : 'secondary'}
      disabled={disabledReason !== undefined}
      onClick={onClick}
      aria-label={label}
      title={disabledReason ?? label}
    >
      <OperationKindLabel kind={kind} iconSize="md" />
    </AppButton>
  );
}
