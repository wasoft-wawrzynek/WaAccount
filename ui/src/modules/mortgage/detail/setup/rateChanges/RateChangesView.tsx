import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getRateChanges, setInterestRates } from '../../../../../api/mortgage/endpoints';
import type { RateChangesResult, InterestRateChange } from '../../../../../api/mortgage/models';
import type { ApiError } from '../../../../../api';
import { EditorViewHeader } from '../../../shared/components/EditorViewHeader';
import { ErrorAlert, LoadingSpinner } from '../../../shared/components/EditorCommon';
import { MobileEditorFab } from '../../../shared/components/MobileEditorFab';
import { toInputDate, fromInputDateToIso } from '../../../shared/helpers';
import { RateChangesTable } from './RateChangesTable';
import { AddRateChangeModal } from './AddRateChangeModal';

interface Props {
  mortgageId: number;
  onBack: () => void;
  onSuccess: () => void;
  hideBackButton?: boolean;
}

interface EditableRateRow {
  key: string;
  ratePercent: string;
  effectiveDate: string | null;
}

const normalizePercent = (value: number): string => (value * 100).toFixed(2);

const inferCadenceInMonths = (rows: EditableRateRow[]): number | null => {
  if (rows.length < 2 || !rows[0].effectiveDate || !rows[1].effectiveDate) return null;
  const first = new Date(rows[0].effectiveDate);
  const second = new Date(rows[1].effectiveDate);
  if (Number.isNaN(first.getTime()) || Number.isNaN(second.getTime())) return null;
  const monthDiff = Math.abs((second.getUTCFullYear() - first.getUTCFullYear()) * 12 + (second.getUTCMonth() - first.getUTCMonth()));
  return monthDiff > 0 ? monthDiff : null;
};

const mapRateChangesToRows = (source: InterestRateChange[]): EditableRateRow[] =>
  [...source]
    .sort((a, b) => new Date(b.effectiveDate).getTime() - new Date(a.effectiveDate).getTime())
    .map((item, index) => ({
      key: `existing-${item.id}-${index}`,
      ratePercent: normalizePercent(item.newWiborRate),
      effectiveDate: toInputDate(item.effectiveDate)
    }));

const toComparableNumber = (value: string): number | null => {
  const parsed = Number.parseFloat(value);
  return Number.isFinite(parsed) ? parsed : null;
};

export function RateChangesView({ mortgageId, onBack, onSuccess, hideBackButton = false }: Props) {
  const { t } = useTranslation();
  const [rateChangesResult, setRateChangesResult] = useState<RateChangesResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [isEditMode, setIsEditMode] = useState(false);
  const [showAddModal, setShowAddModal] = useState(false);
  const [error, setError] = useState('');
  const [draftRows, setDraftRows] = useState<EditableRateRow[]>([]);
  const [draftFirstDate, setDraftFirstDate] = useState('');
  const [baselineRows, setBaselineRows] = useState<EditableRateRow[]>([]);
  const [baselineFirstDate, setBaselineFirstDate] = useState('');

  const load = async () => {
    setLoading(true);
    setError('');
    try {
      const data = await getRateChanges(mortgageId);
      setRateChangesResult(data);
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let isActive = true;
    const loadInitial = async () => {
      setLoading(true);
      setError('');
      try {
        const data = await getRateChanges(mortgageId);
        if (isActive) setRateChangesResult(data);
      } catch (err) {
        if (isActive) setError((err as ApiError).message || t('common.error'));
      } finally {
        if (isActive) setLoading(false);
      }
    };
    void loadInitial();
    return () => { isActive = false; };
  }, [mortgageId, t]);

  useEffect(() => {
    if (!rateChangesResult) return;
    const rows = mapRateChangesToRows(rateChangesResult.rateChanges);
    const firstDate = rows[0]?.effectiveDate ?? '';
    setBaselineRows(rows);
    setBaselineFirstDate(firstDate);
    setDraftRows(rows);
    setDraftFirstDate(firstDate);
    setIsEditMode(false);
  }, [rateChangesResult]);

  const cadenceInMonths = useMemo(() => inferCadenceInMonths(baselineRows), [baselineRows]);
  const bankMargin = useMemo(() => rateChangesResult?.bankMargin ?? null, [rateChangesResult]);

  const hasUnsavedChanges = useMemo(() => {
    if (draftFirstDate !== baselineFirstDate) return true;
    if (draftRows.length !== baselineRows.length) return true;
    return draftRows.some((row, index) => {
      const baselineRow = baselineRows[index];
      return !baselineRow || toComparableNumber(row.ratePercent) !== toComparableNumber(baselineRow.ratePercent);
    });
  }, [baselineFirstDate, baselineRows, draftFirstDate, draftRows]);

  const handleRemoveRow = (rowKey: string) => {
    setDraftRows((prev) => prev.filter((row) => row.key !== rowKey));
  };

  const handleRateChange = (rowKey: string, value: string) => {
    setDraftRows((prev) => prev.map((row) => (row.key === rowKey ? { ...row, ratePercent: value } : row)));
  };

  const handleRateBlur = (rowKey: string) => {
    setDraftRows((prev) => prev.map((row) => {
      if (row.key !== rowKey) return row;
      const parsed = Number.parseFloat(row.ratePercent);
      return Number.isFinite(parsed) ? { ...row, ratePercent: parsed.toFixed(2) } : row;
    }));
  };

  const handleDiscardChanges = () => {
    setDraftRows(baselineRows);
    setDraftFirstDate(baselineFirstDate);
    setError('');
    setIsEditMode(false);
  };

  const handleEnterEditMode = () => {
    setError('');
    setIsEditMode(true);
  };

  const handleSave = async () => {
    if (draftRows.length === 0) { setError(t('mortgage.rateChange.atLeastOneRate')); return; }
    if (!draftFirstDate) { setError(t('mortgage.rateChange.firstRateDateRequired')); return; }

    const parsedRates: number[] = [];
    for (const row of draftRows) {
      const parsedPercent = Number.parseFloat(row.ratePercent);
      if (!Number.isFinite(parsedPercent) || parsedPercent < 0) { setError(t('mortgage.rateChange.invalidRate')); return; }
      parsedRates.push(parsedPercent / 100);
    }

    setSaving(true);
    setError('');
    try {
      await setInterestRates(mortgageId, { firstRateDate: fromInputDateToIso(draftFirstDate), rates: parsedRates });
      await load();
      onSuccess();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className={`space-y-6${isEditMode ? ' pb-24 md:pb-0' : ''}`}>
      <EditorViewHeader
        title={t('mortgage.rateChange.title')}
        onBack={onBack}
        hideBackButton={hideBackButton}
        isEditMode={isEditMode}
        saving={saving}
        hasUnsavedChanges={hasUnsavedChanges}
        onEnterEditMode={handleEnterEditMode}
        onDiscard={handleDiscardChanges}
        onSave={handleSave}
        onQuickAdd={() => setShowAddModal(true)}
      />
      {loading ? (
        <LoadingSpinner />
      ) : (
        <RateChangesTable
          draftRows={draftRows}
          draftFirstDate={draftFirstDate}
          cadenceInMonths={cadenceInMonths}
          bankMargin={bankMargin}
          isEditMode={isEditMode}
          onFirstDateChange={setDraftFirstDate}
          onRateChange={handleRateChange}
          onRateBlur={handleRateBlur}
          onRemoveRow={handleRemoveRow}
        />
      )}
      <ErrorAlert message={error} />

      {!loading && (
        <MobileEditorFab
          isEditMode={isEditMode}
          saving={saving}
          hasUnsavedChanges={hasUnsavedChanges}
          onEnterEditMode={handleEnterEditMode}
          onDiscard={handleDiscardChanges}
          onSave={handleSave}
          onAdd={() => setShowAddModal(true)}
          addAriaLabel={t('mortgage.rateChange.addModal.title')}
        />
      )}

      {showAddModal && rateChangesResult && (
        <AddRateChangeModal
          mortgageId={mortgageId}
          existingRateChanges={rateChangesResult.rateChanges}
          cadenceInMonths={cadenceInMonths}
          onSuccess={() => { setShowAddModal(false); load(); onSuccess(); }}
          onCancel={() => setShowAddModal(false)}
        />
      )}
    </div>
  );
}
