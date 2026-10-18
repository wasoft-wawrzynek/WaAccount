import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getAccounts } from '../../../../api/investments/endpoints';
import type { AccountDto } from '../../../../api/investments/models';
import { formatPln, formatForeign, ACCOUNT_TYPE_LABELS, LIQUIDITY_TYPE_LABELS } from '../../shared/helpers';

interface Props {
  onSelectAccount: (account: AccountDto) => void;
  refreshKey?: number;
}

export function AccountList({ onSelectAccount, refreshKey }: Props) {
	const { t } = useTranslation();
	const [accounts, setAccounts] = useState<AccountDto[]>([]);
	const [loading, setLoading] = useState(true);
	const [error, setError] = useState<string | null>(null);

	const load = useCallback(async () => {
		try {
			setLoading(true);
			setError(null);
			const data = await getAccounts();
			setAccounts(data);
		} catch {
			setError(t('common.error'));
		} finally {
			setLoading(false);
		}
	}, [t]);

	useEffect(() => { load(); }, [load, refreshKey]);

	const active = accounts.filter(a => a.isActive);
	const inactive = accounts.filter(a => !a.isActive);

	return (
		<div className="space-y-6">

			{loading && <p className="text-sm text-light-500 dark:text-gray-400">{t('common.processing')}</p>}
			{error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}
			{!loading && active.length === 0 && <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.accounts.empty')}</p>}

			<div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
				{active.map(account => (
					<button
						key={account.id}
						type="button"
						onClick={() => onSelectAccount(account)}
						className="group relative overflow-hidden rounded-xl border border-primary-600/20 bg-white/30 p-5 text-left transition-colors hover:border-primary-600/35 dark:border-primary-500/20 dark:bg-dark-900/25"
					>
						<div className="flex items-start justify-between gap-3">
							<div className="min-w-0">
								<p className="truncate text-base font-black text-dark-900 dark:text-white">{account.name}</p>
								<p className="mt-0.5 text-xs font-semibold uppercase tracking-wide text-light-500 dark:text-gray-500">
									{ACCOUNT_TYPE_LABELS[account.accountType] ?? account.accountType} · {account.currency}
								</p>
							</div>
							<span className="shrink-0 rounded-lg bg-light-100 px-2 py-1 text-[11px] font-bold uppercase tracking-wide text-light-600 dark:bg-dark-700 dark:text-gray-400">
								{LIQUIDITY_TYPE_LABELS[account.liquidityType] ?? account.liquidityType}
							</span>
						</div>
						<div className="mt-4">
							<p className="text-2xl font-black tabular-nums text-dark-900 dark:text-white">
								{formatPln(account.currentValuePln)}
							</p>
							{account.currentValueForeign !== null && account.currentValueForeign !== undefined && (
								<p className="mt-0.5 text-sm text-light-500 dark:text-gray-400">
									{formatForeign(account.currentValueForeign, account.currency)}
								</p>
							)}
						</div>
						{account.isReadOnly && (
							<span className="absolute right-3 top-3 rounded-full bg-light-200 px-2 py-0.5 text-[10px] font-bold dark:bg-dark-700 dark:text-gray-400">
								RO
							</span>
						)}
					</button>
				))}
			</div>

			{inactive.length > 0 && (
				<details className="group">
					<summary className="cursor-pointer text-sm font-bold text-light-500 dark:text-gray-500 hover:text-dark-700 dark:hover:text-gray-300">
						{t('investments.accounts.showInactive', { count: inactive.length })}
					</summary>
					<div className="mt-3 grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
						{inactive.map(account => (
							<div key={account.id} className="rounded-xl border border-light-200 bg-light-50/30 p-4 opacity-60 dark:border-dark-700 dark:bg-dark-900/30">
								<p className="font-bold text-dark-700 dark:text-gray-300">{account.name}</p>
								<p className="text-xs text-light-500 dark:text-gray-500">{ACCOUNT_TYPE_LABELS[account.accountType]} · {account.currency}</p>
							</div>
						))}
					</div>
				</details>
			)}
		</div>
	);
}
