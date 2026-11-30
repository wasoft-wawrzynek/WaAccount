import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { IconButton } from './ui/IconButton';
import { LanguageSwitcher } from './LanguageSwitcher';
import { ThemeToggle } from './ThemeToggle';
import { WasoftLogo } from './icons/WasoftLogo';
import { getActiveModule, type AppModule } from '../modules/helpers';

const MODULE_ROUTES: Record<AppModule, string> = {
  mortgage: '/mortgage',
  investments: '/investments',
  degiro: '/degiro',
  invoices: '/invoices',
};

export function MainTopBar() {
  const { t } = useTranslation();
  const { user, logout, hasRole } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [moduleMenuOpen, setModuleMenuOpen] = useState(false);
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const moduleMenuRef = useRef<HTMLDivElement | null>(null);

  const activeModule = getActiveModule(location.pathname);
  const modules = (Object.keys(MODULE_ROUTES) as AppModule[]).filter((m) => hasRole(m));
  const moduleLabel = t(`app.modules.${activeModule}`);
  const userProvider = user?.identityProvider ? user.identityProvider.toUpperCase() : null;

  useEffect(() => {
    const onDocumentClick = (event: MouseEvent) => {
      if (!moduleMenuRef.current) {
        return;
      }

      if (!moduleMenuRef.current.contains(event.target as Node)) {
        setModuleMenuOpen(false);
      }
    };

    document.addEventListener('mousedown', onDocumentClick);

    return () => {
      document.removeEventListener('mousedown', onDocumentClick);
    };
  }, []);

  useEffect(() => {
    if (!mobileMenuOpen) {
      return undefined;
    }

    const originalOverflow = document.body.style.overflow;
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setMobileMenuOpen(false);
      }
    };

    document.body.style.overflow = 'hidden';
    document.addEventListener('keydown', onKeyDown);

    return () => {
      document.body.style.overflow = originalOverflow;
      document.removeEventListener('keydown', onKeyDown);
    };
  }, [mobileMenuOpen]);

  // Close both menus when the route changes (adjusted during render, not in an effect).
  const [menuPathname, setMenuPathname] = useState(location.pathname);
  if (menuPathname !== location.pathname) {
    setMenuPathname(location.pathname);
    setModuleMenuOpen(false);
    setMobileMenuOpen(false);
  }

  const handleModuleChange = (module: AppModule) => {
    navigate(MODULE_ROUTES[module]);
  };

  return (
    <div>
      <div className="sm:hidden mb-6">
        <div className="relative overflow-hidden rounded-[1.75rem] border border-primary-600/20 bg-white/80 px-4 py-3 shadow-[0_24px_80px_-40px_rgba(101,204,0,0.45)] backdrop-blur-xl dark:border-primary-500/20 dark:bg-dark-900/80">
          <div className="pointer-events-none absolute inset-0 bg-[radial-gradient(circle_at_top_right,rgba(132,255,0,0.18),transparent_42%),radial-gradient(circle_at_bottom_left,rgba(0,0,0,0.08),transparent_40%)] dark:bg-[radial-gradient(circle_at_top_right,rgba(132,255,0,0.18),transparent_42%),radial-gradient(circle_at_bottom_left,rgba(255,255,255,0.04),transparent_40%)]" />
          <div className="relative flex items-center justify-between gap-4">
            <div className="flex min-w-0 items-center gap-3">
              <div className="flex h-14 w-14 items-center justify-center rounded-2xl bg-white/70 shadow-lg shadow-primary-500/10 dark:bg-dark-800/80">
                <WasoftLogo />
              </div>
              <div className="min-w-0">
                <p className="truncate text-xl font-black tracking-tight text-dark-900 dark:text-white">WaAccount</p>
                <p className="truncate text-xs font-semibold uppercase tracking-[0.28em] text-light-500 dark:text-gray-400">
                  {moduleLabel}
                </p>
              </div>
            </div>

            <button
              type="button"
              onClick={() => setMobileMenuOpen(true)}
              aria-label={t('app.navigation.openMenu')}
              aria-expanded={mobileMenuOpen}
              className="inline-flex items-center gap-3 rounded-2xl border border-primary-600/20 bg-dark-900 px-4 py-3 text-white shadow-lg shadow-dark-900/20 transition-all duration-300 hover:-translate-y-0.5 hover:border-primary-500/40 hover:bg-dark-800 dark:border-primary-500/30 dark:bg-primary-500 dark:text-black dark:hover:bg-primary-400"
            >
              <span className="text-xs font-black uppercase tracking-[0.24em]">{t('app.navigation.menu')}</span>
              <span className="flex flex-col gap-1">
                <span className="h-0.5 w-5 rounded-full bg-current" />
                <span className="h-0.5 w-5 rounded-full bg-current" />
                <span className="h-0.5 w-3 rounded-full bg-current self-end" />
              </span>
            </button>
          </div>
        </div>
      </div>

      <div className="hidden sm:block mb-5 sm:mb-6 relative z-40">
        <div className="relative overflow-visible rounded-2xl border border-primary-600/20 bg-white/80 px-4 py-3 shadow-lg shadow-dark-900/5 backdrop-blur-xl dark:border-primary-500/20 dark:bg-dark-900/75">
          <div className="pointer-events-none absolute inset-0 rounded-2xl bg-[radial-gradient(circle_at_top_right,rgba(132,255,0,0.12),transparent_45%)] dark:bg-[radial-gradient(circle_at_top_right,rgba(132,255,0,0.12),transparent_45%)]" />
          <div className="relative flex items-center justify-between gap-4">
            <div className="flex items-center gap-3 min-w-0">
              <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-white/70 shadow-md shadow-primary-500/10 dark:bg-dark-800/85">
                <WasoftLogo />
              </div>
              <div className="min-w-0 flex items-center gap-3">
                <p className="truncate text-2xl font-black tracking-tight bg-gradient-to-l from-dark-700 via-dark-900 to-black dark:from-primary-600 dark:via-primary-500 dark:to-primary-300 bg-clip-text text-transparent">WaAccount</p>
                <div className="relative" ref={moduleMenuRef}>
                  <button
                    type="button"
                    onClick={() => setModuleMenuOpen((currentValue) => !currentValue)}
                    className="inline-flex items-center gap-2 rounded-xl border border-primary-600/25 bg-white/75 px-3 py-2 text-sm font-bold text-dark-700 transition-colors hover:border-primary-600/45 hover:text-dark-900 dark:border-primary-500/25 dark:bg-dark-800/75 dark:text-gray-200 dark:hover:border-primary-500/45"
                    aria-expanded={moduleMenuOpen}
                    aria-label={t('app.navigation.modulesLabel')}
                  >
                    <span className="max-w-44 truncate">{moduleLabel}</span>
                    <svg
                      className={`h-4 w-4 transition-transform ${moduleMenuOpen ? 'rotate-180' : ''}`}
                      fill="none"
                      viewBox="0 0 24 24"
                      stroke="currentColor"
                    >
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M19 9l-7 7-7-7" />
                    </svg>
                  </button>

                  {moduleMenuOpen && (
                    <div className="absolute left-0 top-full mt-2 min-w-56 rounded-xl border border-primary-600/30 bg-white/95 p-1.5 shadow-xl backdrop-blur-sm z-50 dark:border-primary-500/30 dark:bg-dark-800/95">
                      {modules.map((module) => (
                        <button
                          key={module}
                          type="button"
                          onClick={() => handleModuleChange(module)}
                          className={`w-full rounded-lg px-3 py-2.5 text-left text-sm font-bold transition-colors ${
                            activeModule === module
                              ? 'bg-primary-500 text-black'
                              : 'text-dark-700 hover:bg-light-200/70 dark:text-gray-300 dark:hover:bg-dark-700/70'
                          }`}
                        >
                          {t(`app.modules.${module}`)}
                        </button>
                      ))}
                    </div>
                  )}
                </div>
              </div>
            </div>

            <div className="flex items-center gap-3 min-w-0">
              <div className="hidden lg:flex items-center gap-3 px-3 py-2 rounded-xl bg-white/55 dark:bg-dark-800/55 border border-primary-600/20 dark:border-primary-500/20 min-w-0">
                <span className="text-sm text-gray-700 dark:text-gray-300 truncate max-w-60">
                  {user?.userDetails}
                </span>
                <button
                  type="button"
                  onClick={logout}
                  className="shrink-0 text-sm font-medium text-red-600 dark:text-red-400 hover:text-red-700 dark:hover:text-red-300"
                >
                  {t('common.logout')}
                </button>
              </div>

              <LanguageSwitcher />
              <ThemeToggle />
            </div>
          </div>
        </div>
      </div>

      <div
        className={`fixed inset-0 z-50 transition-all duration-300 sm:hidden ${
          mobileMenuOpen ? 'pointer-events-auto' : 'pointer-events-none'
        }`}
        aria-hidden={!mobileMenuOpen}
      >
        <button
          type="button"
          onClick={() => setMobileMenuOpen(false)}
          className={`absolute inset-0 bg-black/45 backdrop-blur-sm transition-opacity duration-300 ${
            mobileMenuOpen ? 'opacity-100' : 'opacity-0'
          }`}
          aria-label={t('app.navigation.closeMenu')}
        />

        <aside
          className={`absolute right-0 top-0 flex h-full w-full max-w-[22rem] flex-col overflow-hidden border-l border-primary-600/20 bg-light-50/95 shadow-2xl backdrop-blur-2xl transition-transform duration-300 dark:border-primary-500/20 dark:bg-dark-900/95 ${
            mobileMenuOpen ? 'translate-x-0' : 'translate-x-full'
          }`}
        >
          <div className="relative overflow-hidden border-b border-primary-600/15 px-5 pb-5 pt-6 dark:border-primary-500/15">
            <div className="pointer-events-none absolute inset-0 bg-[radial-gradient(circle_at_top_right,rgba(132,255,0,0.16),transparent_38%),linear-gradient(180deg,rgba(255,255,255,0.8),rgba(255,255,255,0))] dark:bg-[radial-gradient(circle_at_top_right,rgba(132,255,0,0.18),transparent_38%),linear-gradient(180deg,rgba(10,10,10,0.9),rgba(10,10,10,0))]" />
            <div className="relative flex items-start justify-between gap-4">
              <div className="min-w-0">
                <p className="text-xs font-black uppercase tracking-[0.32em] text-light-500 dark:text-gray-500">
                  {t('app.navigation.panelTitle')}
                </p>
                <h2 className="mt-2 text-2xl font-black tracking-tight text-dark-900 dark:text-white">WaAccount</h2>
                <p className="mt-2 inline-flex rounded-full border border-primary-600/20 bg-white/80 px-3 py-1 text-xs font-bold uppercase tracking-[0.2em] text-dark-700 shadow-sm dark:border-primary-500/20 dark:bg-dark-800/80 dark:text-primary-300">
                  {moduleLabel}
                </p>
              </div>

              <IconButton
                variant="primary"
                aria-label={t('app.navigation.closeMenu')}
                onClick={() => setMobileMenuOpen(false)}
                className="rounded-2xl bg-white/70 dark:bg-dark-800/80"
              >
                <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.25} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </IconButton>
            </div>
          </div>

          <div className="flex-1 space-y-6 overflow-y-auto px-5 py-5">
            <section className="rounded-[1.5rem] border border-primary-600/15 bg-white/80 p-4 shadow-lg shadow-dark-900/5 backdrop-blur-xl dark:border-primary-500/15 dark:bg-dark-800/80 dark:shadow-black/20">
              <div className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <p className="text-xs font-black uppercase tracking-[0.28em] text-light-500 dark:text-gray-500">
                    {t('app.navigation.account')}
                  </p>
                  <p className="mt-2 break-all text-sm font-semibold text-dark-800 dark:text-gray-100">
                    {user?.userDetails}
                  </p>
                </div>
                {userProvider ? (
                  <span className="shrink-0 rounded-full border border-primary-600/20 bg-primary-500/10 px-2.5 py-1 text-[11px] font-black uppercase tracking-[0.18em] text-primary-700 dark:border-primary-500/20 dark:text-primary-300">
                    {userProvider}
                  </span>
                ) : null}
              </div>

              <button
                type="button"
                onClick={logout}
                className="mt-4 inline-flex w-full items-center justify-center rounded-2xl border border-red-500/20 bg-red-500/8 px-4 py-3 text-sm font-bold text-red-600 transition-colors hover:bg-red-500/12 dark:border-red-400/20 dark:text-red-300"
              >
                {t('common.logout')}
              </button>
            </section>

            <section>
              <div className="mb-3 flex items-center justify-between">
                <p className="text-xs font-black uppercase tracking-[0.28em] text-light-500 dark:text-gray-500">
                  {t('app.navigation.modulesLabel')}
                </p>
              </div>
              <div className="space-y-2">
                {modules.map((module) => {
                  const isActive = activeModule === module;

                  return (
                    <button
                      key={module}
                      type="button"
                      onClick={() => handleModuleChange(module)}
                      className={`group flex w-full items-center justify-between rounded-[1.35rem] border px-4 py-4 text-left transition-all duration-300 ${
                        isActive
                          ? 'border-primary-500/40 bg-dark-900 text-white shadow-lg shadow-primary-500/10 dark:bg-primary-500 dark:text-black'
                          : 'border-primary-600/15 bg-white/80 text-dark-800 hover:border-primary-600/30 hover:bg-white dark:border-primary-500/15 dark:bg-dark-800/80 dark:text-gray-100 dark:hover:border-primary-500/30 dark:hover:bg-dark-800'
                      }`}
                    >
                      <div>
                        <p className="text-base font-black tracking-tight">{t(`app.modules.${module}`)}</p>
                        <p
                          className={`mt-1 text-[11px] font-bold uppercase tracking-[0.22em] ${
                            isActive
                              ? 'text-white/70 dark:text-black/65'
                              : 'text-light-500 dark:text-gray-500'
                          }`}
                        >
                          {isActive ? t('app.navigation.currentModule') : t('app.navigation.openModule')}
                        </p>
                      </div>
                      <svg
                        className={`h-5 w-5 transition-transform duration-300 ${
                          isActive ? '' : 'group-hover:translate-x-1'
                        }`}
                        viewBox="0 0 24 24"
                        fill="none"
                        stroke="currentColor"
                      >
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.25} d="M9 6l6 6-6 6" />
                      </svg>
                    </button>
                  );
                })}
              </div>
            </section>

            <section className="rounded-[1.5rem] border border-primary-600/15 bg-white/80 p-4 shadow-lg shadow-dark-900/5 backdrop-blur-xl dark:border-primary-500/15 dark:bg-dark-800/80 dark:shadow-black/20">
              <div className="flex items-center justify-between gap-4">
                <div className="min-w-0 flex-1">
                  <p className="text-xs font-black uppercase tracking-[0.28em] text-light-500 dark:text-gray-500">
                    {t('app.navigation.language')}
                  </p>
                  <p className="mt-1 text-sm text-light-600 dark:text-gray-400">{t('app.navigation.languageHint')}</p>
                </div>
                <div className="shrink-0">
                  <LanguageSwitcher />
                </div>
              </div>

              <div className="mt-4 h-px bg-gradient-to-r from-transparent via-primary-600/20 to-transparent dark:via-primary-500/20" />

              <div className="mt-4 flex items-center justify-between gap-4">
                <div className="min-w-0 flex-1">
                  <p className="text-xs font-black uppercase tracking-[0.28em] text-light-500 dark:text-gray-500">
                    {t('app.navigation.theme')}
                  </p>
                  <p className="mt-1 text-sm text-light-600 dark:text-gray-400">{t('app.navigation.themeHint')}</p>
                </div>
                <div className="shrink-0">
                  <ThemeToggle />
                </div>
              </div>
            </section>
          </div>
        </aside>
      </div>
    </div>
  );
}
