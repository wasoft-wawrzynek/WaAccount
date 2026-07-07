import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { useTranslation } from 'react-i18next';

interface ProcessInvoiceModalProps {
  year: number;
  month: number;
  onConfirm: (invoiceDate: string, saleDate: string) => void;
  onCancel: () => void;
}

function toDateInputValue(date: Date): string {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

function lastDayOfMonth(year: number, month: number): Date {
  return new Date(year, month, 0);
}

export function ProcessInvoiceModal({ year, month, onConfirm, onCancel }: ProcessInvoiceModalProps) {
  const { t } = useTranslation();
  const [invoiceDate, setInvoiceDate] = useState(() => toDateInputValue(new Date()));
  const [saleDate, setSaleDate] = useState(() => toDateInputValue(lastDayOfMonth(year, month)));
  const dialogRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onCancel();
    };
    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  }, [onCancel]);

  const handleBackdropClick = (e: React.MouseEvent) => {
    if (dialogRef.current && !dialogRef.current.contains(e.target as Node)) {
      onCancel();
    }
  };

  const handleConfirm = (e: React.FormEvent) => {
    e.preventDefault();
    onConfirm(invoiceDate, saleDate);
  };

  return createPortal(
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-sm animate-in fade-in duration-200"
      onClick={handleBackdropClick}
      role="dialog"
      aria-modal="true"
      aria-labelledby="process-invoice-modal-title"
    >
      <div
        ref={dialogRef}
        className="w-full max-w-sm mx-4 bg-light-50 dark:bg-dark-900 border-2 border-light-300 dark:border-dark-600 rounded-2xl shadow-2xl animate-in zoom-in-95 duration-200"
      >
        <div className="p-6 border-b border-light-300 dark:border-dark-600">
          <h2
            id="process-invoice-modal-title"
            className="text-lg font-black text-dark-900 dark:text-primary-400 uppercase tracking-wide"
          >
            {t('invoices.modal.title')}
          </h2>
        </div>

        <form onSubmit={handleConfirm}>
          <div className="p-6 space-y-5">
            <DateField
              id="invoiceDate"
              label={t('invoices.modal.invoiceDateLabel')}
              value={invoiceDate}
              onChange={setInvoiceDate}
            />
            <DateField
              id="saleDate"
              label={t('invoices.modal.saleDateLabel')}
              value={saleDate}
              onChange={setSaleDate}
            />
          </div>

          <div className="flex gap-3 p-6 pt-0 justify-end">
            <button
              type="button"
              onClick={onCancel}
              className="px-5 py-2 rounded-xl border-2 border-light-300 dark:border-dark-600 text-dark-700 dark:text-gray-300 font-semibold hover:bg-light-200 dark:hover:bg-dark-700 transition-colors duration-150"
            >
              {t('invoices.modal.cancel')}
            </button>
            <button
              type="submit"
              className="px-5 py-2 rounded-xl bg-primary-500 hover:bg-primary-400 border-2 border-primary-500 hover:border-primary-400 text-black font-bold shadow-md shadow-primary-500/20 hover:shadow-primary-500/40 transition-all duration-150"
            >
              {t('invoices.modal.confirm')}
            </button>
          </div>
        </form>
      </div>
    </div>,
    document.body
  );
}

function DateField({ id, label, value, onChange }: { id: string; label: string; value: string; onChange: (v: string) => void }) {
  return (
    <div className="space-y-2">
      <label htmlFor={id} className="block text-sm font-bold text-dark-900 dark:text-primary-500 uppercase tracking-wide">
        {label}
      </label>
      <input
        id={id}
        type="date"
        required
        value={value}
        onChange={(e) => onChange(e.target.value)}
        className="w-full px-4 py-2.5 bg-white dark:bg-dark-800 border-2 border-light-300 dark:border-dark-600 rounded-xl text-dark-900 dark:text-gray-200 focus:outline-none focus:border-primary-500 dark:focus:border-primary-500 transition-colors duration-150 [color-scheme:light] dark:[color-scheme:dark]"
      />
    </div>
  );
}
