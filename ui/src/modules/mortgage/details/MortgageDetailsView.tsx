import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { SegmentedSwitcher } from '../../../components/SegmentedSwitcher';
import { BackButton } from '../shared/components/EditorCommon';
import { DisbursementsView } from './disbursements/DisbursementsView';
import { OverpaymentsView } from './overpayments/OverpaymentsView';
import { RateChangesView } from './rateChanges/RateChangesView';

export type MortgageDetailsTab = 'disbursements' | 'rateChanges' | 'overpayments';

interface Props {
  mortgageId: number;
  initialTab?: MortgageDetailsTab;
  onBack: () => void;
  onTabChange?: (tab: MortgageDetailsTab) => void;
}

export function MortgageDetailsView({ mortgageId, initialTab = 'disbursements', onBack, onTabChange }: Props) {
  const { t } = useTranslation();
  const [activeTab, setActiveTab] = useState<MortgageDetailsTab>(initialTab);

  useEffect(() => {
    setActiveTab(initialTab);
  }, [initialTab]);

  const handleTabChange = (tab: MortgageDetailsTab) => {
    setActiveTab(tab);
    onTabChange?.(tab);
  };

  const tabs: Array<{ value: MortgageDetailsTab; label: string }> = [
    { value: 'disbursements', label: t('mortgage.timeline.navigation.disbursements') },
    { value: 'rateChanges', label: t('mortgage.timeline.navigation.rates') },
    { value: 'overpayments', label: t('mortgage.timeline.navigation.overpayments') }
  ];

  return (
    <div className="space-y-6">
      <div className="space-y-4">
        <div className="flex items-center gap-3">
          <BackButton onClick={onBack} />
          <h2 className="text-xl sm:text-2xl font-black text-dark-900 dark:text-primary-400 min-w-0 truncate">
            {t('mortgage.details.title')}
          </h2>
        </div>

        <SegmentedSwitcher value={activeTab} onChange={handleTabChange} options={tabs} />
      </div>

      {activeTab === 'disbursements' && (
        <DisbursementsView mortgageId={mortgageId} onBack={onBack} onSuccess={() => {}} hideBackButton />
      )}
      {activeTab === 'rateChanges' && (
        <RateChangesView mortgageId={mortgageId} onBack={onBack} onSuccess={() => {}} hideBackButton />
      )}
      {activeTab === 'overpayments' && (
        <OverpaymentsView mortgageId={mortgageId} onBack={onBack} onSuccess={() => {}} hideBackButton />
      )}
    </div>
  );
}
