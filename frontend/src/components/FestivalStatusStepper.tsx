import type { FestivalStatus } from "../api/festivalsApi";

const steps: { status: FestivalStatus; label: string }[] = [
  { status: "Draft", label: "Draft" },
  { status: "Published", label: "Published" },
  { status: "OnSale", label: "On sale" },
  { status: "Live", label: "Live" },
  { status: "Finished", label: "Finished" },
];

export function FestivalStatusStepper({ status }: { status: FestivalStatus }) {
  const currentIndex = steps.findIndex((step) => step.status === status);
  const isCancelled = currentIndex === -1;

  return (
    <ol aria-label="Festival status" className="grid grid-cols-5 gap-2">
      {steps.map((step, index) => {
        const state = isCancelled
          ? "cancelled"
          : index < currentIndex
            ? "done"
            : index === currentIndex
              ? "current"
              : "upcoming";

        const barClassName = {
          done: "bg-cool",
          current: "bg-accent",
          upcoming: "bg-border",
          cancelled: "bg-border",
        }[state];

        const labelClassName = {
          done: "text-muted",
          current: "text-text font-medium",
          upcoming: "text-muted/70",
          cancelled: "text-muted/70",
        }[state];

        return (
          <li
            key={step.status}
            aria-current={state === "current" ? "step" : undefined}
          >
            <span
              aria-hidden="true"
              className={`block h-[2px] rounded-full ${barClassName}`}
            />
            <span
              className={`mt-2 block text-[12px] sm:text-[13px] ${labelClassName}`}
            >
              {step.label}
            </span>
          </li>
        );
      })}
    </ol>
  );
}
