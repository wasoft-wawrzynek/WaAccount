import { useCallback, useEffect, useRef, useState } from 'react';

export type SelectSize = 'sm' | 'md' | 'lg';

export interface SelectOption {
  value: string | number;
  label: string;
}

interface Props {
  options: SelectOption[];
  value?: string | number;
  size?: SelectSize;
  placeholder?: string;
  fullWidth?: boolean;
  disabled?: boolean;
  required?: boolean;
  id?: string;
  className?: string;
  onChange?: (value: string) => void;
}

const sizeClasses: Record<SelectSize, string> = {
  sm: 'px-3 py-1.5 pr-9 text-sm',
  md: 'px-4 py-2 pr-10 text-base',
  lg: 'px-5 py-2.5 pr-12 text-lg',
};

const chevronSizes: Record<SelectSize, { icon: string; position: string }> = {
  sm: { icon: 'w-4 h-4', position: 'right-2.5' },
  md: { icon: 'w-4 h-4', position: 'right-3' },
  lg: { icon: 'w-5 h-5', position: 'right-4' },
};

const optionSizeClasses: Record<SelectSize, string> = {
  sm: 'px-3 py-1 text-sm',
  md: 'px-4 py-1.5 text-base',
  lg: 'px-5 py-2 text-lg',
};

export function AppSelect({
  options,
  size = 'md',
  placeholder,
  fullWidth = true,
  onChange,
  className = '',
  disabled,
  required,
  id,
  value,
}: Props) {
  const containerRef = useRef<HTMLDivElement>(null);
  const listRef = useRef<HTMLUListElement>(null);
  const [open, setOpen] = useState(false);
  const [highlightIndex, setHighlightIndex] = useState(-1);
  const [touched, setTouched] = useState(false);
  const instanceId = useRef(id ?? `app-select-${Math.random().toString(36).slice(2, 9)}`);
  const listboxId = `${instanceId.current}-listbox`;
  const getOptionId = (index: number) => `${instanceId.current}-option-${index}`;

  const stringValue = value !== undefined ? String(value) : '';
  const hasValue = stringValue !== '';
  const selectedOption = options.find((o) => String(o.value) === stringValue);
  const showInvalid = required && touched && !hasValue;
  const errorId = `${instanceId.current}-error`;

  const close = useCallback(() => {
    setOpen(false);
    setHighlightIndex(-1);
    setTouched(true);
  }, []);

  // close when clicking outside the trigger or the list
  useEffect(() => {
    const handleClickOutside = (e: MouseEvent) => {
      if (!open) return;
      const target = e.target as Node;
      if (containerRef.current && containerRef.current.contains(target)) return;
      if (listRef.current && listRef.current.contains(target)) return;
      close();
    };
    document.addEventListener('mousedown', handleClickOutside);
    return () => document.removeEventListener('mousedown', handleClickOutside);
  }, [open, close]);

  useEffect(() => {
    if (!open || highlightIndex < 0 || !listRef.current) return;
    const item = listRef.current.children[highlightIndex] as HTMLElement | undefined;
    item?.scrollIntoView({ block: 'nearest' });
  }, [open, highlightIndex]);

  // dropdown positioning: compute fixed coordinates so the list is not clipped by modal overflow
  const [dropStyle, setDropStyle] = useState<{ top: number; left: number; minWidth: number; maxWidth: number } | null>(null);

  useEffect(() => {
    if (!open) return;
    const compute = () => {
      const el = containerRef.current;
      if (!el) return setDropStyle(null);
      const rect = el.getBoundingClientRect();
      const left = Math.max(8, rect.left);
      const top = rect.bottom + 8; // small offset
      const minWidth = Math.max(120, rect.width);
      const maxWidth = Math.max(minWidth, window.innerWidth - left - 12);
      setDropStyle({ top, left, minWidth, maxWidth });
    };
    compute();
    window.addEventListener('resize', compute);
    window.addEventListener('scroll', compute, { passive: true });
    return () => {
      window.removeEventListener('resize', compute);
      window.removeEventListener('scroll', compute as EventListenerOrEventListenerObject);
    };
  }, [open]);

  const handleSelect = (opt: SelectOption) => {
    onChange?.(String(opt.value));
    close();
  };

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (disabled) return;

    switch (e.key) {
      case 'Enter':
      case ' ':
        e.preventDefault();
        if (!open) {
          setOpen(true);
          setHighlightIndex(options.findIndex((o) => String(o.value) === stringValue));
        } else if (highlightIndex >= 0 && highlightIndex < options.length) {
          handleSelect(options[highlightIndex]);
        }
        break;
      case 'ArrowDown':
        e.preventDefault();
        if (!open) {
          setOpen(true);
          setHighlightIndex(options.findIndex((o) => String(o.value) === stringValue));
        } else {
          setHighlightIndex((prev) => Math.min(prev + 1, options.length - 1));
        }
        break;
      case 'ArrowUp':
        e.preventDefault();
        if (open) setHighlightIndex((prev) => Math.max(prev - 1, 0));
        break;
      case 'Escape':
      case 'Tab':
        close();
        break;
    }
  };

  return (
    <div ref={containerRef} className={`relative ${fullWidth ? 'w-full' : 'inline-block'}`}>
      <button
        type="button"
        id={id}
        role="combobox"
        aria-expanded={open}
        aria-haspopup="listbox"
        aria-controls={listboxId}
        aria-activedescendant={open && highlightIndex >= 0 ? getOptionId(highlightIndex) : undefined}
        aria-required={required || undefined}
        aria-invalid={showInvalid || undefined}
        aria-describedby={showInvalid ? errorId : undefined}
        disabled={disabled}
        onClick={() => !disabled && setOpen((prev) => !prev)}
        onKeyDown={handleKeyDown}
        className={[
          'w-full text-left cursor-pointer font-medium rounded-xl transition-all duration-200',
          'bg-light-100/50 dark:bg-black/40',
          hasValue ? 'text-dark-900 dark:text-white' : 'text-light-500 dark:text-gray-500',
          open
            ? 'border-2 border-primary-600 dark:border-primary-500 ring-4 ring-primary-600/20 dark:ring-primary-500/30'
            : 'border-2 border-light-300 dark:border-dark-600 hover:border-primary-600/40 dark:hover:border-primary-500/30',
          disabled && 'opacity-50 !cursor-not-allowed',
          sizeClasses[size],
          fullWidth ? 'w-full' : '',
          className,
        ].filter(Boolean).join(' ')}
      >
        {selectedOption?.label ?? placeholder ?? '\u00A0'}
      </button>

      <div className={`pointer-events-none absolute top-1/2 -translate-y-1/2 ${chevronSizes[size].position} ${chevronSizes[size].icon} ${disabled ? 'text-light-400 dark:text-dark-600' : 'text-primary-600 dark:text-primary-500'} transition-transform duration-300 ${open ? 'rotate-180' : ''}`}>
        <svg viewBox="0 0 20 20" fill="currentColor">
          <path fillRule="evenodd" d="M5.23 7.21a.75.75 0 011.06.02L10 11.168l3.71-3.938a.75.75 0 111.08 1.04l-4.25 4.5a.75.75 0 01-1.08 0l-4.25-4.5a.75.75 0 01.02-1.06z" clipRule="evenodd" />
        </svg>
      </div>

      {showInvalid && (
        <span id={errorId} className="block mt-1 text-sm text-red-600 dark:text-red-400">
          This field is required
        </span>
      )}

      {open && dropStyle && (
        <ul
          ref={listRef}
          role="listbox"
          id={listboxId}
          style={{ position: 'fixed', top: dropStyle.top, left: dropStyle.left, minWidth: dropStyle.minWidth, maxWidth: dropStyle.maxWidth }}
          className="z-50 mt-1.5 max-h-64 overflow-y-auto rounded-xl border-2 border-primary-600/20 dark:border-primary-500/20 bg-white/95 dark:bg-dark-800/95 backdrop-blur-xl shadow-2xl shadow-black/20 dark:shadow-black/50 py-1 [scrollbar-width:thin] [scrollbar-color:theme(colors.primary.600)_theme(colors.light.200)] dark:[scrollbar-color:theme(colors.primary.500)_theme(colors.dark.700)] [&::-webkit-scrollbar]:w-2 [&::-webkit-scrollbar-track]:bg-light-200/70 dark:[&::-webkit-scrollbar-track]:bg-dark-700/70 [&::-webkit-scrollbar-track]:rounded-full [&::-webkit-scrollbar-thumb]:bg-primary-600/70 dark:[&::-webkit-scrollbar-thumb]:bg-primary-500/70 [&::-webkit-scrollbar-thumb]:rounded-full hover:[&::-webkit-scrollbar-thumb]:bg-primary-600 dark:hover:[&::-webkit-scrollbar-thumb]:bg-primary-500"
        >
          {options.map((opt, i) => {
            const isSelected = String(opt.value) === stringValue;
            const isHighlighted = i === highlightIndex;

            return (
              <li
                key={opt.value}
                id={getOptionId(i)}
                role="option"
                aria-selected={isSelected}
                onMouseEnter={() => setHighlightIndex(i)}
                onMouseDown={(e) => e.preventDefault()}
                onClick={() => handleSelect(opt)}
                className={[
                  'cursor-pointer font-medium transition-colors duration-100 flex items-center justify-between',
                  optionSizeClasses[size],
                  isSelected && !isHighlighted && 'text-primary-700 dark:text-primary-400 bg-primary-600/10 dark:bg-primary-500/10',
                  isHighlighted && 'bg-primary-600/15 dark:bg-primary-500/15 text-primary-700 dark:text-primary-300',
                  !isSelected && !isHighlighted && 'text-dark-800 dark:text-gray-200 hover:bg-light-200/60 dark:hover:bg-dark-700/60',
                ].filter(Boolean).join(' ')}
              >
                <span>{opt.label}</span>
                {isSelected && (
                  <svg className="w-4 h-4 text-primary-600 dark:text-primary-400 flex-shrink-0 ml-2" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M5 13l4 4L19 7" />
                  </svg>
                )}
              </li>
            );
          })}
        </ul>
      )}
    </div>
  );
}
