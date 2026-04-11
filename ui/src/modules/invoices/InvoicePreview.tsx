import { useTranslation } from 'react-i18next';
import type { InvoicePreview as InvoicePreviewModel } from '../../api/index';
import { formatPln } from './helpers';

export function InvoicePreview({ invoice }: { invoice: InvoicePreviewModel }) {
  const { t } = useTranslation();

  const rows: { label: string; value: string; highlight?: boolean }[] = [
    { label: t('invoices.status.invoiceNumber'), value: invoice.invoiceNumber },
    { label: t('invoices.status.purchaseNumber'), value: invoice.purchaseNumber },
    { label: t('invoices.status.baseAmountNet'), value: formatPln(invoice.baseAmountNet) },
    { label: t('invoices.status.managementNet'), value: formatPln(invoice.managementNet) },
    { label: t('invoices.status.codingNet'), value: formatPln(invoice.codingNet) },
    ...(invoice.additionalServicesNet != null
      ? [{ label: t('invoices.status.additionalServicesNet'), value: formatPln(invoice.additionalServicesNet) }]
      : []),
    { label: t('invoices.status.totalNet'), value: formatPln(invoice.totalNet) },
    { label: t('invoices.status.totalGross'), value: formatPln(invoice.totalGross), highlight: true },
  ];

  return (
    <div className="bg-light-100/50 dark:bg-black/40 border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl p-6 space-y-3">
      <div className="grid grid-cols-1 sm:grid-cols-2 gap-x-8 gap-y-2 text-sm">
        {rows.map((row, i) => (
          <div key={row.label} className={`flex justify-between py-1.5 ${i < rows.length - 1 ? 'border-b border-light-300/50 dark:border-dark-600/50' : ''}`}>
            <span className="text-dark-500 dark:text-gray-400">{row.label}</span>
            <span className={row.highlight ? 'font-black text-primary-600 dark:text-primary-400 text-base' : 'font-bold text-dark-900 dark:text-white'}>
              {row.value}
            </span>
          </div>
        ))}
      </div>
    </div>
  );
}
