import type { InputHTMLAttributes } from 'react';

type Props = Omit<InputHTMLAttributes<HTMLInputElement>, 'type'>;

export function AppNumberInput({ className = '', ...props }: Props) {
  return (
    <input
      type="number"
      className={[
        '[appearance:textfield] [&::-webkit-outer-spin-button]:appearance-none [&::-webkit-inner-spin-button]:appearance-none',
        className,
      ]
        .filter(Boolean)
        .join(' ')}
      {...props}
    />
  );
}
