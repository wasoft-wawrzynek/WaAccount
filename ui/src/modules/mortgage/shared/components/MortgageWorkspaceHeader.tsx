import { useTranslation } from 'react-i18next';
import { TabStrip } from '../../../../components/TabStrip';
import { BackButton } from './EditorCommon';

export type MortgageNavSection = 'timeline' | 'disbursements' | 'rateChanges' | 'overpayments' | 'projection' | 'comparison';

interface Props {
  mortgageName: string;
  activeSection: MortgageNavSection;
  onSectionChange: (section: MortgageNavSection) => void;
  onBackToList: () => void;
}

export function MortgageWorkspaceHeader({ mortgageName, activeSection, onSectionChange, onBackToList }: Props) {
  const { t } = useTranslation();

  const tabs: Array<{ value: MortgageNavSection; label: string }> = [
    { value: 'timeline', label: t('mortgage.workspace.sections.timeline') },
    { value: 'disbursements', label: t('mortgage.workspace.sections.disbursements') },
    { value: 'rateChanges', label: t('mortgage.workspace.sections.rateChanges') },
    { value: 'overpayments', label: t('mortgage.workspace.sections.overpayments') },
    { value: 'projection', label: t('mortgage.workspace.sections.projection') },
    { value: 'comparison', label: t('mortgage.workspace.sections.comparison') },
  ];

  return (
    <div>
      <div className="flex items-center gap-3 mb-4">
        <BackButton onClick={onBackToList} />
        <h2 className="text-xl font-black text-dark-900 dark:text-primary-400 truncate min-w-0">
          {mortgageName}
        </h2>
      </div>
      <TabStrip value={activeSection} onChange={onSectionChange} options={tabs} />
    </div>
  );
}