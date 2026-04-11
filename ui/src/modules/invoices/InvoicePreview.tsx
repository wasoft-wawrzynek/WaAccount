import { useTranslation } from 'react-i18next';
import type { InvoicePreview as InvoicePreviewModel } from '../../api/index';
import { formatPln, formatDate } from './helpers';

export function InvoicePreview({ invoice }: { invoice: InvoicePreviewModel }) {
  const { t, i18n } = useTranslation();
  const locale = i18n.language === 'pl' ? 'pl-PL' : 'en-US';

  return (
    <div className="bg-light-100/50 dark:bg-black/40 border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl p-6 space-y-4">
      {/* Header row: invoice number + dates */}
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 text-sm">
        <InfoBlock label={t('invoices.status.invoiceNumber')} value={invoice.invoiceNumber} />
        <InfoBlock label={t('invoices.status.invoiceDate')} value={formatDate(invoice.invoiceDate, locale)} />
        <InfoBlock label={t('invoices.status.paymentDueBy')} value={formatDate(invoice.paymentDueBy, locale)} />
      </div>

      {/* Purchase number */}
      <div className="text-sm">
        <InfoBlock label={t('invoices.status.purchaseNumber')} value={invoice.purchaseNumber} />
      </div>

      <hr className="border-light-300/50 dark:border-dark-600/50" />

      {/* Amount rows */}
      <div className="grid grid-cols-1 sm:grid-cols-2 gap-x-8 gap-y-2 text-sm">
        <AmountRow label={t('invoices.status.managementNet')} net={invoice.managementNet} gross={invoice.managementGross} />
        <AmountRow label={t('invoices.status.codingNet')} net={invoice.codingNet} gross={invoice.codingGross} />
      </div>

      <hr className="border-light-300/50 dark:border-dark-600/50" />

      {/* Totals */}
      <div className="flex flex-wrap gap-x-10 gap-y-2 text-sm">
        <div>
          <span className="text-dark-500 dark:text-gray-400">{t('invoices.status.totalNet')}</span>
          <span className="ml-2 font-bold text-dark-900 dark:text-white">{formatPln(invoice.totalNet)}</span>
        </div>
        <div>
          <span className="text-dark-500 dark:text-gray-400">{t('invoices.status.totalGross')}</span>
          <span className="ml-2 font-black text-primary-600 dark:text-primary-400 text-base">{formatPln(invoice.totalGross)}</span>
        </div>
      </div>
    </div>
  );
}

function InfoBlock({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <span className="text-dark-500 dark:text-gray-400">{label}</span>
      <p className="font-bold text-dark-900 dark:text-white">{value}</p>
    </div>
  );
}

function AmountRow({ label, net, gross }: { label: string; net: number; gross: number }) {
  return (
    <div className="flex justify-between py-1">
      <span className="text-dark-500 dark:text-gray-400">{label}</span>
      <span className="font-bold text-dark-900 dark:text-white">
        {formatPln(net)} / {formatPln(gross)}
      </span>
    </div>
  );
}
