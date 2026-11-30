import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import { BackIconButton } from '../../../components/ui/BackIconButton';
import { ErrorBanner } from '../../../components/ui/ErrorBanner';

interface Props {
  error: ApiError;
  onBack: () => void;
  onRetry: () => void;
}

/** Shown when an account or loan cannot be loaded; retrying is pointless when it does not exist. */
export function DetailsLoadError({ error, onBack, onRetry }: Props) {
  const { t } = useTranslation();
  const notFound = error.status === 404;

  return (
    <section className="space-y-3">
      <BackIconButton onClick={onBack} label={t('investments.detail.backToList')} />
      <ErrorBanner
        message={notFound ? t('investments.detail.notFound') : error.message}
        onRetry={notFound ? undefined : onRetry}
      />
    </section>
  );
}
