import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { SegmentedSwitcher } from '../../../components/SegmentedSwitcher';
import { DisbursementsView } from './disbursements/DisbursementsView';
import { OverpaymentsView } from './overpayments/OverpaymentsView';
import { RateChangesView } from './rateChanges/RateChangesView';

export type MortgageDetailsTab = 'disbursements' | 'rateChanges' | 'overpayments';

interface Props {
  mortgageId: number;
  initialTab?: MortgageDetailsTab;
  onTabChange?: (tab: MortgageDetailsTab) => void;
}

export function MortgageDetailsView({ mortgageId, initialTab = 'disbursements', onTabChange }: Props) {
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
      <SegmentedSwitcher value={activeTab} onChange={handleTabChange} options={tabs} />

      {activeTab === 'disbursements' && (
        <DisbursementsView mortgageId={mortgageId} onBack={() => {}} onSuccess={() => {}} hideBackButton />
      )}
      {activeTab === 'rateChanges' && (
        <RateChangesView mortgageId={mortgageId} onBack={() => {}} onSuccess={() => {}} hideBackButton />
      )}
      {activeTab === 'overpayments' && (
        <OverpaymentsView mortgageId={mortgageId} onBack={() => {}} onSuccess={() => {}} hideBackButton />
      )}
    </div>
  );
}
