import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  createStage,
  getStages,
  type CreateStageRequest,
} from "../api/stagesApi";
import { StatusAlert } from "./StatusAlert";
import { useForm } from "react-hook-form";
import {
  createStageSchema,
  type CreateStageFormValues,
} from "../schemas/stageSchema";
import { zodResolver } from "@hookform/resolvers/zod";
import { FieldError } from "./FieldError";
import { labelClassName, inputClassName } from "./formStyles";

export function StagesPanel({ festivalId }: { festivalId: string }) {
  const { data, error, isError, isPending } = useQuery({
    queryKey: ["festivals", festivalId, "stages"],
    queryFn: () => getStages(festivalId),
  });

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CreateStageFormValues>({
    resolver: zodResolver(createStageSchema),
    defaultValues: { name: "" },
  });

  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: (request: CreateStageRequest) =>
      createStage(festivalId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({
        queryKey: ["festivals", festivalId, "stages"],
      }),
  });

  const submitStage = (values: CreateStageFormValues) => {
    mutation.mutate({ name: values.name }, { onSuccess: () => reset() });
  };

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
          <StatusAlert title="Error" tone="error">
            {error.message}
          </StatusAlert>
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

      <form
        onSubmit={handleSubmit(submitStage)}
        noValidate
        className="border-t border-border bg-bg px-5 py-4"
      >
        <div className="flex flex-col gap-3 sm:flex-row">
          <div className="min-w-0 flex-1">
            <label htmlFor="stage-name" className={labelClassName}>
              Name
            </label>
            <input
              type="text"
              id="stage-name"
              className={inputClassName}
              aria-invalid={errors.name ? "true" : undefined}
              aria-describedby={errors.name ? "stage-name-error" : undefined}
              {...register("name")}
            />
            <FieldError id="stage-name-error" message={errors.name?.message} />
          </div>

          <button
            type="submit"
            disabled={mutation.isPending}
            className="inline-flex h-10 shrink-0 items-center justify-center self-end rounded-[6px] bg-accent px-5 text-[15px] font-semibold text-accent-fg hover:brightness-95 dark:hover:brightness-110 focus-visible:ring-2 focus-visible:ring-accent focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50"
          >
            Add
          </button>
        </div>
      </form>

      {mutation.isError && (
        <StatusAlert title="Error" tone="error">
          {mutation.error.message}
        </StatusAlert>
      )}
    </section>
  );
}
