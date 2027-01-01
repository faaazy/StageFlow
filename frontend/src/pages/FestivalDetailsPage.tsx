import { useQuery } from "@tanstack/react-query";
import { Link, useParams } from "react-router-dom";
import { getFestival } from "../api/festivalsApi";
import { FestivalStatusLabel } from "../components/FestivalStatusLabel";
import { FestivalStatusStepper } from "../components/FestivalStatusStepper";
import { StatusAlert } from "../components/StatusAlert";
import { formatDate } from "../utils/formatTime";
import { Breadcrumbs } from "../components/Breadcrumbs";
import { StagesPanel } from "../components/StagesPanel";
import { TicketTypesPanel } from "../components/TicketTypesPanel";
import { FestivalStatusButton } from "../components/FestivalStatusButton";

const skeletonSteps = [0, 1, 2, 3, 4];
const skeletonDetails = [0, 1, 2, 3];

export function FestivalDetailsPage() {
  const { festivalId } = useParams();

  const { data, error, isError, isPending } = useQuery({
    queryKey: ["festivals", festivalId],
    enabled: festivalId !== undefined,
    queryFn: () => getFestival(festivalId as string),
  });

  if (isPending) {
    return (
      <div className="space-y-6" aria-busy="true">
        <p className="sr-only">Loading festival…</p>
        <Breadcrumbs
          items={[
            { label: "Festivals", to: "/organizer/festivals" },
            { label: "Festival" },
          ]}
        />
        <div className="h-9 w-1/2 animate-pulse rounded bg-border" />
        <ol aria-hidden="true" className="mt-6 grid grid-cols-5 gap-2">
          {skeletonSteps.map((step) => (
            <li key={step}>
              <span className="block h-[2px] animate-pulse rounded-full bg-border" />
              <span className="mt-2 block h-4 w-3/4 animate-pulse rounded bg-border sm:w-2/3" />
            </li>
          ))}
        </ol>
        <div className="mt-6 rounded-[6px] border border-border bg-surface p-5 sm:p-6">
          <div className="space-y-5">
            {skeletonDetails.map((block) => (
              <div
                key={block}
                className="h-5 w-2/3 animate-pulse rounded bg-border sm:w-1/2"
              />
            ))}
          </div>
        </div>
      </div>
    );
  }

  if (isError) {
    return (
      <div className="space-y-6">
        <Breadcrumbs
          items={[
            { label: "Festivals", to: "/organizer/festivals" },
            { label: data?.name ?? "Festival" },
          ]}
        />
        <StatusAlert tone="error" title="Error">
          {error.message}
        </StatusAlert>
      </div>
    );
  }

  return (
    <div>
      <Breadcrumbs
        items={[
          { label: "Festivals", to: "/organizer/festivals" },
          { label: data.name },
        ]}
      />

      <div className="mt-3 flex flex-wrap items-center justify-between gap-x-6 gap-y-2 border-b border-border pb-4">
        <h1 className="min-w-0 break-words text-[32px] font-semibold tracking-tight text-text">
          {data.name}
        </h1>
        <div className="flex shrink-0 items-center gap-3">
          <FestivalStatusLabel status={data.status} />

          <FestivalStatusButton festival={data} />

          <Link
            to="schedule"
            className="inline-flex h-9 w-full items-center justify-center rounded-[6px] bg-accent px-5 text-[15px] font-semibold text-accent-fg hover:brightness-95 focus-visible:ring-2 focus-visible:ring-accent focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50 sm:w-auto dark:hover:brightness-110"
          >
            Open Schedule
          </Link>
        </div>
      </div>

      <div className="mt-6">
        <FestivalStatusStepper status={data.status} />
      </div>

      <section
        aria-label="Festival details"
        className="mt-6 rounded-[6px] border border-border bg-surface p-5 sm:p-6"
      >
        <h2 className="mb-5 text-[18px] font-semibold text-text">Details</h2>
        <dl className="grid gap-x-6 gap-y-5 sm:grid-cols-2">
          <div>
            <dt className="mb-1 text-[13px] text-muted">Location</dt>
            <dd className="text-[15px] text-text">{data.location}</dd>
          </div>
          <div>
            <dt className="mb-1 text-[13px] text-muted">Time zone</dt>
            <dd className="font-mono text-[14px] text-text">{data.timeZone}</dd>
          </div>
          <div>
            <dt className="mb-1 text-[13px] text-muted">Start date</dt>
            <dd className="font-mono text-[14px] tabular-nums text-text">
              {formatDate(data.startDate)}
            </dd>
          </div>
          <div>
            <dt className="mb-1 text-[13px] text-muted">End date</dt>
            <dd className="font-mono text-[14px] tabular-nums text-text">
              {formatDate(data.endDate)}
            </dd>
          </div>
          <div className="sm:col-span-2">
            <dt className="mb-1 text-[13px] text-muted">Description</dt>
            <dd
              className={
                data.description
                  ? "max-w-[65ch] whitespace-pre-line text-[15px] leading-relaxed text-text"
                  : "text-[15px] text-muted"
              }
            >
              {data.description ?? "No description"}
            </dd>
          </div>
        </dl>
      </section>

      <div className="mt-6">
        <StagesPanel festivalId={data.id} />
      </div>

      <div className="mt-6">
        <TicketTypesPanel festivalId={data.id} />
      </div>
    </div>
  );
}
