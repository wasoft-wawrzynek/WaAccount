import type { ReactNode } from 'react';

interface PanelProps {
  title?: ReactNode;
  /** Rendered next to the title, e.g. an add button or a chart legend. */
  actions?: ReactNode;
  children: ReactNode;
}

/** Bordered card used for content sections. */
export function Panel({ title, actions, children }: PanelProps) {
  return (
    <section className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-4">
      {title || actions ? (
        <div className="flex items-center justify-between gap-3 flex-wrap">
          {title ? <h3 className="text-base sm:text-lg font-bold text-dark-900 dark:text-white">{title}</h3> : null}
          {actions}
        </div>
      ) : null}
      {children}
    </section>
  );
}
