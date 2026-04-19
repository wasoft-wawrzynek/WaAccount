interface SegmentedOption<T extends string> {
  value: T;
  label: string;
}

interface SegmentedSwitcherProps<T extends string> {
  value: T;
  onChange: (nextValue: T) => void;
  options: SegmentedOption<T>[];
  className?: string;
  disabled?: boolean;
}

export function SegmentedSwitcher<T extends string>({
  value,
  onChange,
  options,
  className = '',
  disabled = false,
}: SegmentedSwitcherProps<T>) {
  return (
    <div
      className={`inline-flex flex-wrap sm:flex-nowrap p-1 rounded-xl bg-light-100/70 dark:bg-black/50 border border-primary-600/20 dark:border-primary-500/20 w-full sm:w-fit ${disabled ? 'opacity-70' : ''} ${className}`.trim()}
    >
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          disabled={disabled}
          onClick={() => onChange(option.value)}
           className={`px-4 sm:px-5 py-2.5 rounded-lg text-sm font-bold transition-all duration-200 flex-1 sm:flex-none ${
            value === option.value
              ? 'bg-primary-500 text-black shadow-lg shadow-primary-500/30'
              : 'text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/60'
          }`}
        >
          {option.label}
        </button>
      ))}
    </div>
  );
}
