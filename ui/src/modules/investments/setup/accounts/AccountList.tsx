import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getAccounts } from '../../../../api/investments/endpoints';
import type { AccountDto } from '../../../../api/investments/models';
import { formatPln, ACCOUNT_TYPE_LABELS } from '../../shared/helpers';

interface Props {
	onSelectAccount: (account: AccountDto) => void;
	onCreateNew?: () => void;
	refreshKey?: number;
	isConfigMode?: boolean;
}

export function AccountList({ onSelectAccount, onCreateNew, refreshKey }: Props) {
	const { t } = useTranslation();
	const [accounts, setAccounts] = useState<AccountDto[]>([]);
	const [loading, setLoading] = useState(true);
	const [error, setError] = useState<string | null>(null);

	const load = useCallback(async () => {
		try {
			setLoading(true);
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
			<div className="flex flex-wrap items-center justify-between gap-3">
				<h2 className="text-xl font-black text-dark-900 dark:text-white">{t('investments.accounts.title')}</h2>
				{onCreateNew && (
					<button
						type="button"
						onClick={onCreateNew}
						className="flex items-center gap-2 rounded-xl bg-dark-900 px-4 py-2 text-sm font-bold text-white dark:bg-primary-500 dark:text-black"
					>
						<svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
							<path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
						</svg>
						{t('investments.accounts.addNew')}
					</button>
				)}
			</div>

			{loading && <p className="text-sm text-light-500">{t('common.processing')}</p>}
			{error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}

			{active.length > 0 && (
				<div className="space-y-1">
					{active.map(account => (
						<div key={account.id} className="flex items-center gap-4 rounded-xl border border-light-200 bg-white/50 px-4 py-3 dark:border-dark-700 dark:bg-dark-900/50">
							<div className="flex-1 min-w-0">
								<p className="font-bold text-dark-900 dark:text-white truncate">{account.name}</p>
								<p className="text-xs text-light-500 dark:text-gray-500">{ACCOUNT_TYPE_LABELS[account.accountType] ?? account.accountType} · {account.currency}</p>
							</div>
							<p className="text-sm font-bold tabular-nums text-dark-900 dark:text-white">{formatPln(account.currentValuePln)}</p>
							<button
								type="button"
								onClick={() => onSelectAccount(account)}
								className="rounded-lg px-3 py-1.5 text-xs font-bold text-primary-600 hover:bg-primary-50 dark:text-primary-400 dark:hover:bg-primary-900/20"
							>
								{t('common.edit')}
							</button>
						</div>
					))}
				</div>
			)}

			{inactive.length > 0 && (
				<details>
					<summary className="cursor-pointer text-sm font-bold text-light-500 hover:text-dark-700 dark:text-gray-500 dark:hover:text-gray-300">
						{t('investments.accounts.showInactive', { count: inactive.length })}
					</summary>
					<div className="mt-3 space-y-1">
						{inactive.map(account => (
							<div key={account.id} className="flex items-center gap-4 rounded-xl border border-light-200 bg-light-50/30 px-4 py-3 opacity-50 dark:border-dark-700 dark:bg-dark-900/30">
								<div className="flex-1">
									<p className="font-bold text-dark-700 dark:text-gray-300">{account.name}</p>
									<p className="text-xs text-light-500">{ACCOUNT_TYPE_LABELS[account.accountType]} · {account.currency}</p>
								</div>
							</div>
						))}
					</div>
				</details>
			)}

			{!loading && active.length === 0 && (
				<p className="text-sm text-light-500 dark:text-gray-400">{t('investments.accounts.empty')}</p>
			)}
		</div>
	);
}
