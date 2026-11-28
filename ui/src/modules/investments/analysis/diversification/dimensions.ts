import type { TFunction } from 'i18next';
import {
  MarketInfluence,
  type DiversificationCategoryBreakdown,
  type DiversificationSummary,
} from '../../../../api/investments/models';
import { getAccountLiquidityName } from '../../shared/enumLabels';

export interface DimensionCategory {
  id: string;
  label: string;
  breakdown: DiversificationCategoryBreakdown;
}

/** One way of slicing the portfolio (liquidity, currency, market impact), shown as one pie. */
export interface Dimension {
  id: 'availability' | 'currency' | 'market-impact';
  title: string;
  categories: DimensionCategory[];
}

export function buildDimensions(summary: DiversificationSummary, t: TFunction): Dimension[] {
  return [
    {
      id: 'availability',
      title: t('investments.analysis.diversification.dimensions.liquidity'),
      categories: summary.availabilityCategories.map((item) => ({
        id: `availability-${item.liquidity}`,
        label: t(`investments.accountLiquidity.${getAccountLiquidityName(item.liquidity)}`),
        breakdown: item.breakdown,
      })),
    },
    {
      id: 'currency',
      title: t('investments.analysis.diversification.dimensions.currency'),
      categories: summary.currencyCategories.map((item) => ({
        id: `currency-${item.currencyCode}`,
        label: item.currencyCode,
        breakdown: item.breakdown,
      })),
    },
    {
      id: 'market-impact',
      title: t('investments.analysis.diversification.dimensions.marketImpact'),
      categories: summary.marketInfluenceCategories.map((item) => ({
        id: `market-influence-${item.marketInfluence}`,
        label: item.marketInfluence === MarketInfluence.MarketIndexed
          ? t('investments.analysis.diversification.marketImpact.marketIndexed')
          : t('investments.analysis.diversification.marketImpact.interestBased'),
        breakdown: item.breakdown,
      })),
    },
  ];
}
