import { StatsPanel } from './StatsPanel';

interface Props {
  mortgageId: number;
}

export function StatsView({ mortgageId }: Props) {
  return <StatsPanel mortgageId={mortgageId} />;
}
