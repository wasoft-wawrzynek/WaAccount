interface ShowMoreButtonProps {
  label: string;
  onClick: () => void;
}

interface ShowLessButtonProps {
  label: string;
  onClick: () => void;
}

const showMoreClass =
  'w-full py-3 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-500 dark:text-slate-500 bg-slate-50/30 dark:bg-slate-900/30 hover:bg-slate-100/60 dark:hover:bg-slate-800/50 transition-all rounded-xl border border-dashed border-slate-300/60 dark:border-slate-700/60 hover:border-slate-400/80 dark:hover:border-slate-600/80';

const showLessClass =
  'w-full py-2 px-4 flex items-center justify-center gap-2 text-sm font-semibold text-slate-600 dark:text-slate-400 hover:text-slate-800 dark:hover:text-slate-300 transition-colors rounded-xl hover:bg-slate-100/40 dark:hover:bg-slate-800/30';

export function ShowMoreButton({ label, onClick }: ShowMoreButtonProps) {
  return (
    <button type="button" onClick={onClick} className={showMoreClass}>
      <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 9l6 6 6-6" />
      </svg>
      {label}
    </button>
  );
}

export function ShowLessButton({ label, onClick }: ShowLessButtonProps) {
  return (
    <button type="button" onClick={onClick} className={showLessClass}>
      <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 15l6-6 6 6" />
      </svg>
      {label}
    </button>
  );
}
