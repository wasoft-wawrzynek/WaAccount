type Props = {
  title: string;
  field: string;
  value: string;
};

export function PitFieldBox({ title, field, value }: Props) {
  return (
    <div className="p-4 border-l-4 border-primary-500 bg-primary-500/5">
      <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-300">
        {title}
      </p>
      <p className="text-sm text-light-700 dark:text-gray-300 mt-1">
        {field}
      </p>
      <p className="text-lg font-black text-dark-900 dark:text-white mt-2">
        {value}
      </p>
    </div>
  );
}
