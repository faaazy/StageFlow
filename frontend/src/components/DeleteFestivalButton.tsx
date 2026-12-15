import { useMutation, useQueryClient } from "@tanstack/react-query";
import { deleteFestival, type Festival } from "../api/festivalsApi";
import { StatusAlert } from "./StatusAlert";

export function DeleteFestivalButton({ festival }: { festival: Festival }) {
  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: deleteFestival,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["festivals"] }),
  });

  if (festival.status !== "Draft") return null;

  return (
    <div className="flex flex-col items-start">
      <button
        type="button"
        disabled={mutation.isPending}
        onClick={() => {
          if (window.confirm(`Delete festival «${festival.name}»?`)) {
            mutation.mutate(festival.id);
          }
        }}
        className="inline-flex h-9 items-center justify-center rounded-[6px] border border-border px-4 text-[14px] font-medium text-conflict transition-colors hover:bg-surface focus-visible:ring-2 focus-visible:ring-accent focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50"
      >
        Delete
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
