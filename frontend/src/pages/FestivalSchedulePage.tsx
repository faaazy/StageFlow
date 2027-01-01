import { useQuery } from "@tanstack/react-query";
import { getFestivalPerformances } from "../api/scheduleApi";
import { useParams } from "react-router-dom";
import { StatusAlert } from "../components/StatusAlert";
import { formatTime } from "../utils/formatTime";
import { Breadcrumbs } from "../components/Breadcrumbs";
import { getFestival } from "../api/festivalsApi";
import { PerformanceForm } from "../components/PerformanceForm";

export function FestivalSchedulePage() {
  const { festivalId } = useParams();

  const { data, error, isError, isPending } = useQuery({
    queryKey: ["festivals", festivalId, "performances"],
    enabled: festivalId !== undefined,
    queryFn: () => getFestivalPerformances(festivalId!),
  });

  const {
    data: festival,
    error: festivalError,
    isError: isFestivalError,
    isPending: isFestivalPending,
  } = useQuery({
    queryKey: ["festivals", festivalId],
    enabled: festivalId !== undefined,
    queryFn: () => getFestival(festivalId!),
  });

  return (
    <div className="space-y-6">
      <Breadcrumbs
        items={[
          { label: "Festivals", to: "/organizer/festivals" },
          {
            label: festival?.name ?? "Festival",
            to: `/organizer/festivals/${festivalId}`,
          },
          { label: "Schedule" },
        ]}
      />

      <section className="overflow-hidden rounded-[6px] border border-border bg-surface">
        <div className="border-b border-border bg-bg px-5 py-4">
          <div className="flex items-center justify-between gap-4">
            <h2 className="text-[18px] font-semibold text-text">Schedule</h2>

            {!isPending && !isError && data && data.length > 0 && (
              <span className="font-mono text-[13px] text-muted">
                {data.length}
                {data.length === 1 ? " performance" : " performances"}
              </span>
            )}
          </div>
        </div>

        {(isPending || isFestivalPending) && (
          <div aria-busy="true">
            <span className="sr-only">Loading schedule...</span>

            {[1, 2, 3].map((item) => (
              <div key={item} className="px-5 py-3">
                <div className="h-5 w-1/2 animate-pulse rounded bg-border" />
              </div>
            ))}
          </div>
        )}

        {isError && (
          <div className="p-5">
            <StatusAlert title="Error" tone="error">
              {error.message}
            </StatusAlert>
          </div>
        )}

        {isFestivalError && (
          <div className="p-5">
            <StatusAlert title="Error" tone="error">
              {festivalError.message}
            </StatusAlert>
          </div>
        )}

        {!isPending &&
          !isFestivalPending &&
          !isError &&
          data &&
          data.length === 0 && (
            <div className="border-t border-dashed border-border py-10 text-center">
              <p className="text-[15px] text-muted">No performances yet.</p>
            </div>
          )}

        {festival && (
          <PerformanceForm
            festivalId={festival.id}
            timeZone={festival.timeZone}
          />
        )}

        {!isPending &&
          !isFestivalPending &&
          !isError &&
          data &&
          data.length > 0 && (
            <ul className="divide-y divide-border">
              {data.map((schedule) => (
                <li
                  key={schedule.id}
                  className="grid grid-cols-[minmax(0,1fr)_auto] items-baseline gap-x-4 gap-y-1 px-5 py-3 transition-colors hover:bg-[color-mix(in_srgb,var(--text)_6%,var(--surface))] sm:grid-cols-[9rem_minmax(0,1fr)_auto]"
                >
                  <span className="col-span-2 font-mono text-[14px] tabular-nums text-muted sm:col-span-1">
                    {formatTime(schedule.startTime, festival?.timeZone)} -{" "}
                    {formatTime(schedule.endTime, festival?.timeZone)}
                  </span>
                  <span className="min-w-0 truncate text-[15px] font-semibold text-text">
                    {schedule.artistName}
                  </span>
                  <span className="rounded-[4px] border border-border px-2 py-[2px] text-[13px] font-medium text-text">
                    {schedule.stageName}
                  </span>
                </li>
              ))}
            </ul>
          )}
      </section>
    </div>
  );
}
