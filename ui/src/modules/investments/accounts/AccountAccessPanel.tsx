import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getAccountAccess, grantAccountAccess, revokeAccountAccess } from '../../../api/investments/endpoints';
import type { AccountAccessDto } from '../../../api/investments/models';
import { inputClass, labelClass } from '../shared/helpers';

interface Props {
  accountId: number;
}

export function AccountAccessPanel({ accountId }: Props) {
  const { t } = useTranslation();
  const [accesses, setAccesses] = useState<AccountAccessDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [newUserId, setNewUserId] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const data = await getAccountAccess(accountId);
      setAccesses(data);
    } catch {
      setError(t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [accountId, t]);

  useEffect(() => { load(); }, [load]);

  const handleGrant = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newUserId.trim()) return;
    setSaving(true);
    setError(null);
    try {
      await grantAccountAccess(accountId, { sharedWithUserId: newUserId.trim() });
      setNewUserId('');
      await load();
    } catch {
      setError(t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  const handleRevoke = async (accessId: number) => {
    if (!window.confirm(t('investments.access.confirmRevoke'))) return;
    try {
      await revokeAccountAccess(accountId, accessId);
      await load();
    } catch {
      setError(t('common.error'));
    }
  };

  return (
    <div className="space-y-5">
      <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.access.hint')}</p>

      {loading && <p className="text-sm text-light-500">{t('common.processing')}</p>}

      {accesses.length > 0 && (
        <ul className="divide-y divide-light-100 rounded-xl border border-light-200 dark:divide-dark-700 dark:border-dark-700">
          {accesses.map(a => (
            <li key={a.id} className="flex items-center justify-between gap-3 px-4 py-3">
              <span className="font-mono text-sm text-dark-700 dark:text-gray-300">{a.sharedWithUserId}</span>
              <button
                type="button"
                onClick={() => handleRevoke(a.id)}
                className="rounded-lg px-3 py-1.5 text-xs font-bold text-red-600 hover:bg-red-50 dark:text-red-400 dark:hover:bg-red-900/20"
              >
                {t('investments.access.revoke')}
              </button>
            </li>
          ))}
        </ul>
      )}

      {!loading && accesses.length === 0 && (
        <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.access.empty')}</p>
      )}

      <form onSubmit={handleGrant} className="flex gap-3">
        <div className="flex-1">
          <label className={labelClass}>{t('investments.access.addUser')}</label>
          <input
            className={inputClass}
            value={newUserId}
            onChange={e => setNewUserId(e.target.value)}
            placeholder={t('investments.access.userIdPlaceholder')}
            required
          />
        </div>
        <div className="flex items-end">
          <button
            type="submit"
            disabled={saving || !newUserId.trim()}
            className="rounded-xl bg-dark-900 px-5 py-3 text-sm font-bold text-white disabled:opacity-40 dark:bg-primary-500 dark:text-black"
          >
            {saving ? t('common.saving') : t('investments.access.grant')}
          </button>
        </div>
      </form>

      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}
    </div>
  );
}
