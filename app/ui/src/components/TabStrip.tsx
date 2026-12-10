interface TabOption<T extends string> {
  value: T;
  label: string;
}

interface TabStripProps<T extends string> {
  value: T;
  onChange: (value: T) => void;
  options: TabOption<T>[];
  className?: string;
}

/**
 * Horizontal underline-style tab navigation strip.
 * Scrolls horizontally when tabs overflow; scrollbar is hidden on all platforms.
 * Suitable for top-level workspace navigation and section switching.
 */
export function TabStrip<T extends string>({ value, onChange, options, className = '' }: TabStripProps<T>) {
  return (
    <div
      className={`flex overflow-x-auto overflow-y-hidden border-b border-light-200 dark:border-gray-700 [&::-webkit-scrollbar]:hidden ${className}`.trim()}
      style={{ scrollbarWidth: 'none' }}
    >
      {options.map((option) => {
        const isActive = option.value === value;
        return (
          <button
            key={option.value}
            type="button"
            onClick={() => onChange(option.value)}
            className={[
              'px-3 sm:px-4 py-2.5 text-sm font-semibold whitespace-nowrap border-b-2 -mb-px flex-shrink-0 transition-colors duration-150',
              isActive
                ? 'border-primary-600 text-primary-600 dark:border-primary-400 dark:text-primary-400'
                : 'border-transparent text-dark-500 dark:text-gray-400 hover:text-dark-800 dark:hover:text-gray-200',
            ].join(' ')}
          >
            {option.label}
          </button>
        );
      })}
    </div>
  );
}
