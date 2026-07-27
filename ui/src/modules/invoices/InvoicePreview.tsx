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

      {/* Amount table: title / net / gross */}
      <div className="text-sm space-y-1">
        <div className="grid grid-cols-3 gap-4 pb-1 border-b border-light-300/50 dark:border-dark-600/50">
          <span></span>
          <span className="text-dark-400 dark:text-gray-500 text-xs font-semibold uppercase tracking-wider text-right">{t('invoices.status.net')}</span>
          <span className="text-dark-400 dark:text-gray-500 text-xs font-semibold uppercase tracking-wider text-right">{t('invoices.status.gross')}</span>
        </div>
        <AmountRow label={t('invoices.status.management')} net={invoice.managementNet} gross={invoice.managementGross} />
        <AmountRow label={t('invoices.status.coding')} net={invoice.codingNet} gross={invoice.codingGross} />
        <div className="grid grid-cols-3 gap-4 py-1 border-t border-light-300/50 dark:border-dark-600/50">
          <span className="font-bold text-dark-900 dark:text-white">{t('invoices.status.total')}</span>
          <span className="font-bold text-dark-900 dark:text-white text-right">{formatPln(invoice.totalNet)}</span>
          <span className="font-black text-primary-600 dark:text-primary-400 text-right">{formatPln(invoice.totalGross)}</span>
        </div>
      </div>

      {/* Holiday Fund info */}
      {invoice.holidayFund && (
        <div className="pt-4 border-t-2 border-primary-600/20 dark:border-primary-500/20">
          <h3 className="font-bold text-dark-900 dark:text-white mb-2">{t('invoices.status.holidayFund.title')}</h3>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm">
            <InfoBlock label={t('invoices.status.holidayFund.expected')} value={formatPln(invoice.holidayFund.expectedNetIncome)} />
            <InfoBlock label={t('invoices.status.holidayFund.actual')} value={formatPln(invoice.holidayFund.actualNetIncome)} />
          </div>
          <div className="mt-3 p-3 rounded-lg bg-primary-50/50 dark:bg-primary-900/10 border border-primary-200 dark:border-primary-800">
            <div className="flex items-center justify-between">
              <span className="font-medium text-dark-700 dark:text-gray-300">
                {invoice.holidayFund.fundActionAmount >= 0 
                  ? t('invoices.status.holidayFund.actionDeposit') 
                  : t('invoices.status.holidayFund.actionWithdraw')}
              </span>
              <span className={`font-bold ${invoice.holidayFund.fundActionAmount >= 0 ? 'text-green-600 dark:text-green-400' : 'text-amber-600 dark:text-amber-400'}`}>
                {formatPln(Math.abs(invoice.holidayFund.fundActionAmount))}
              </span>
            </div>
          </div>
        </div>
      )}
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
    <div className="grid grid-cols-3 gap-4 py-1">
      <span className="text-dark-500 dark:text-gray-400">{label}</span>
      <span className="font-bold text-dark-900 dark:text-white text-right">{formatPln(net)}</span>
      <span className="font-bold text-dark-900 dark:text-white text-right">{formatPln(gross)}</span>
    </div>
  );
}
