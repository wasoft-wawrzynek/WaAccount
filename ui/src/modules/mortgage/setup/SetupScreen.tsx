import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { TabStrip } from '../../../components/TabStrip';
import { DisbursementsView } from './disbursements/DisbursementsView';
import { RateChangesView } from './rateChanges/RateChangesView';
import { OverpaymentsView } from './overpayments/OverpaymentsView';

type SetupTab = 'disbursements' | 'rateChanges' | 'overpayments';

interface Props {
  mortgageId: number;
}

export function SetupScreen({ mortgageId }: Props) {
  const { t } = useTranslation();
  const [activeTab, setActiveTab] = useState<SetupTab>('disbursements');

  const tabs = [
    { value: 'disbursements' as SetupTab, label: t('mortgage.workspace.sections.disbursements') },
    { value: 'rateChanges' as SetupTab, label: t('mortgage.workspace.sections.rateChanges') },
    { value: 'overpayments' as SetupTab, label: t('mortgage.workspace.sections.overpayments') },
  ];

  return (
    <div className="space-y-6">
      <TabStrip value={activeTab} onChange={setActiveTab} options={tabs} />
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
