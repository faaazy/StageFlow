import { useMutation, useQueryClient } from "@tanstack/react-query";
import {
  changeFestivalStatus,
  type Festival,
  type FestivalStatus,
} from "../api/festivalsApi";
import { StatusAlert } from "./StatusAlert";

const buttonClassName =
  "inline-flex h-9 items-center justify-center rounded-[6px] border border-border px-4 text-[14px] font-medium text-text transition-colors hover:bg-surface focus-visible:ring-2 focus-visible:ring-accent focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50";

export function FestivalStatusButton({ festival }: { festival: Festival }) {
  const queryClient = useQueryClient();

  const nextStatus: Partial<Record<FestivalStatus, FestivalStatus>> = {
    Draft: "Published",
    Published: "OnSale",
    OnSale: "Live",
    Live: "Finished",
  };

  const next = nextStatus[festival.status];

  const mutation = useMutation({
    mutationFn: () => changeFestivalStatus(festival.id, next!),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["festivals"] }),
  });

  if (!next) return null;

  return (
    <div className="flex flex-col items-start">
      <button
        type="button"
        disabled={mutation.isPending}
        onClick={() => {
          mutation.mutate();
        }}
        className={buttonClassName}
      >
        Move to {next}
      </button>

      {mutation.isError && (
        <div className="mt-2">
          <StatusAlert title="Error" tone="error">
            {mutation.error.message}
          </StatusAlert>
        </div>
      )}
    </div>
  );
}
