import { useQuery } from "@tanstack/react-query";
import { getStages } from "../api/stagesApi";
import { StatusAlert } from "./StatusAlert";

export function StagesPanel({ festivalId }: { festivalId: string }) {
  const { data, error, isError, isPending } = useQuery({
    queryKey: ["festivals", festivalId, "stages"],
    queryFn: () => getStages(festivalId),
  });

  return (
    <section className="overflow-hidden rounded-[6px] border border-border bg-surface">
      <div className="border-b border-border bg-bg px-5 py-4">
        <div className="flex items-center justify-between gap-4">
          <h2 className="text-[18px] font-semibold text-text">Stages</h2>

          {!isPending && !isError && data && data.length > 0 && (
            <span className="font-mono text-[13px] text-muted">
              {data.length} {data.length === 1 ? "stage" : "stages"}
            </span>
          )}
        </div>
      </div>

      {isPending && (
        <div aria-busy="true">
          <span className="sr-only">Loading stages…</span>

          {[1, 2, 3].map((item) => (
            <div key={item} className="px-5 py-3">
              <div className="h-5 w-1/2 animate-pulse rounded bg-border" />
            </div>
          ))}
        </div>
      )}

      {isError && (
        <div className="p-5">
          <StatusAlert tone="error">{error.message}</StatusAlert>
        </div>
      )}

      {!isPending && !isError && data && data.length === 0 && (
        <div className="border-t border-dashed border-border py-10 text-center">
          <p className="text-[15px] text-muted">No stages yet.</p>
        </div>
      )}

      {!isPending && !isError && data && data.length > 0 && (
        <ul className="divide-y divide-border">
          {data.map((stage) => (
            <li
              key={stage.id}
              className="px-5 py-3 transition-colors hover:bg-[color-mix(in_srgb,var(--text)_6%,var(--surface))]"
            >
              <span className="text-[15px] font-semibold text-text">
                {stage.name}
              </span>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
