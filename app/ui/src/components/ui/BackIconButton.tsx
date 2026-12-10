interface Props {
  onClick: () => void;
  label: string;
}

export function BackIconButton({ onClick, label }: Props) {
  return (
    <button
      type="button"
      onClick={onClick}
      aria-label={label}
      title={label}
      className="w-10 h-10 rounded-xl bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 flex items-center justify-center transition-all"
    >
      <svg className="w-4 h-4 text-dark-700 dark:text-gray-300" fill="none" viewBox="0 0 24 24" stroke="currentColor">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
      </svg>
    </button>
  );
}