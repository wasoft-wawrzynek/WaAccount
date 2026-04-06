import { useEffect, useMemo, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import {
  getMortgageTimeline,
  getOverpaymentStats,
  getProjectedSchedule,
} from "../../../api/mortgage/endpoints";
import type {
  OverpaymentStats,
  ProjectedScheduleResult,
} from "../../../api/mortgage/models";
import type { ApiError } from "../../../api";
import {
  BackButton,
  ErrorAlert,
  LoadingSpinner,
} from "../shared/components/EditorCommon";
import { ProjectionPaymentForm } from "./ProjectionPaymentForm";
import { ProjectionStatsSection } from "./ProjectionStatsSection";
import { ProjectionSummaryCards } from "./ProjectionSummaryCards";
import { ProjectionTimelineTable } from "./ProjectionTimelineTable";
import {
  buildCurrentBaselineSummary,
  buildProjectionTimeline,
  type CurrentBaselineSummary,
} from "./types";

interface Props {
  mortgageId: number;
  onBack: () => void;
}

export function OverpaymentProjectionView({ mortgageId, onBack }: Props) {
  const { t } = useTranslation();
  const tRef = useRef(t);
  tRef.current = t;

  const [stats, setStats] = useState<OverpaymentStats | null>(null);
  const [currentBaseline, setCurrentBaseline] =
    useState<CurrentBaselineSummary | null>(null);
  const [statsLoading, setStatsLoading] = useState(true);
  const [statsError, setStatsError] = useState("");

  const [monthlyPayment, setMonthlyPayment] = useState("");
  const [generating, setGenerating] = useState(false);
  const [generateError, setGenerateError] = useState("");
  const [result, setResult] = useState<ProjectedScheduleResult | null>(null);

  const [showAll, setShowAll] = useState(false);
  const VISIBLE_ROWS = 12;

  useEffect(() => {
    let active = true;
    const load = async () => {
      setStatsLoading(true);
      setStatsError("");
      try {
        const [statsData, timelineData] = await Promise.all([
          getOverpaymentStats(mortgageId),
          getMortgageTimeline(mortgageId),
        ]);
        if (!active) return;
        setStats(statsData);
        setCurrentBaseline(buildCurrentBaselineSummary(timelineData));
      } catch (err) {
        if (active)
          setStatsError(
            (err as ApiError).message || tRef.current("common.error"),
          );
      } finally {
        if (active) setStatsLoading(false);
      }
    };
    void load();
    return () => {
      active = false;
    };
  }, [mortgageId]);

  const handleSetPayment = (value: number) => {
    setMonthlyPayment(Math.round(value).toString());
  };

  const handleGenerate = async () => {
    const amount = parseFloat(monthlyPayment);
    if (!amount || amount <= 0) return;
    setGenerating(true);
    setGenerateError("");
    try {
      const data = await getProjectedSchedule(mortgageId, {
        monthlyPayment: amount,
      });
      setResult(data);
      setShowAll(false);
    } catch (err) {
      setGenerateError(
        (err as ApiError).message || tRef.current("common.error"),
      );
    } finally {
      setGenerating(false);
    }
  };

  const timeline = useMemo(() => buildProjectionTimeline(result), [result]);

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex items-center gap-3">
        <BackButton onClick={onBack} />
        <h2 className="text-xl sm:text-2xl font-black text-dark-900 dark:text-primary-400">
          {t("mortgage.projection.title")}
        </h2>
      </div>

      {/* Stats section */}
      {statsLoading && <LoadingSpinner />}
      {statsError && <ErrorAlert message={statsError} />}
      {stats && !statsLoading && (
        <>
          <ProjectionStatsSection stats={stats} onUseTotal={handleSetPayment} />

          <ProjectionPaymentForm
            monthlyPayment={monthlyPayment}
            generating={generating}
            generateError={generateError}
            onChange={setMonthlyPayment}
            onGenerate={() => {
              void handleGenerate();
            }}
          />
        </>
      )}

      {/* Result */}
      {result && (
        <div className="space-y-4">
          <ProjectionSummaryCards result={result} baseline={currentBaseline} />
          <ProjectionTimelineTable
            timeline={timeline}
            showAll={showAll}
            onToggleShowAll={() => setShowAll((value) => !value)}
            visibleRows={VISIBLE_ROWS}
          />
        </div>
      )}
    </div>
  );
}
