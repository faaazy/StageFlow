import { useForm } from "react-hook-form";
import {
  createPerformanceSchema,
  type CreatePerformanceFormValues,
} from "../schemas/performanceSchema";
import { zodResolver } from "@hookform/resolvers/zod";
import { getStages } from "../api/stagesApi";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { getMyArtists } from "../api/artistsApi";
import {
  createPerformance,
  type CreatePerformanceRequest,
} from "../api/scheduleApi";
import { zonedDateTimeToUtcIso } from "../utils/zonedTime";
import { inputClassName, labelClassName } from "./formStyles";
import { StatusAlert } from "./StatusAlert";
import { FieldError } from "./FieldError";

export function PerformanceForm({
  festivalId,
  timeZone,
}: {
  festivalId: string;
  timeZone: string;
}) {
  const { data: stagesData, error: errorStages } = useQuery({
    queryKey: ["festivals", festivalId, "stages"],
    queryFn: () => getStages(festivalId),
  });

  const { data: artistData, error: errorArtists } = useQuery({
    queryKey: ["artists", "mine"],
    queryFn: () => getMyArtists(),
  });

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CreatePerformanceFormValues>({
    resolver: zodResolver(createPerformanceSchema),
    defaultValues: { artistId: "", stageId: "", startTime: "", endTime: "" },
  });

  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: (request: CreatePerformanceRequest) =>
      createPerformance(request),
    onSuccess: () =>
      queryClient.invalidateQueries({
        queryKey: ["festivals", festivalId, "performances"],
      }),
  });

  const submitPerformance = (values: CreatePerformanceFormValues) => {
    mutation.mutate(
      {
        stageId: values.stageId,
        artistId: values.artistId,
        startTime: zonedDateTimeToUtcIso(values.startTime, timeZone),
        endTime: zonedDateTimeToUtcIso(values.endTime, timeZone),
      },
      { onSuccess: () => reset() },
    );
  };

  const stages = stagesData ?? [];
  const artists = artistData ?? [];

  const loadError = errorStages ?? errorArtists;

  return (
    <div className="border-b border-border bg-bg px-5 py-4">
      <h3 className="mb-4 font-heading text-[15px] font-semibold text-text">
        Add performance
      </h3>

      <form onSubmit={handleSubmit(submitPerformance)} noValidate>
        <div className="grid gap-4 sm:grid-cols-2">
          <div className="min-w-0">
            <label htmlFor="performance-stage-name" className={labelClassName}>
              Stage
            </label>
            <select
              id="performance-stage-name"
              className={inputClassName}
              aria-invalid={errors.stageId ? "true" : undefined}
              aria-describedby={
                errors.stageId ? "performance-stage-error" : undefined
              }
              {...register("stageId")}
            >
              <option value="">Select a stage</option>
              {stages.map((stage) => (
                <option key={stage.id} value={stage.id}>
                  {stage.name}
                </option>
              ))}
            </select>

            <FieldError
              id="performance-stage-error"
              message={errors.stageId?.message}
            />
          </div>

          <div className="min-w-0">
            <label htmlFor="performance-artist-name" className={labelClassName}>
              Artist
            </label>
            <select
              id="performance-artist-name"
              className={inputClassName}
              aria-invalid={errors.artistId ? "true" : undefined}
              aria-describedby={
                errors.artistId ? "performance-artist-error" : undefined
              }
              {...register("artistId")}
            >
              <option value="">Select an artist</option>
              {artists.map((artist) => (
                <option key={artist.id} value={artist.id}>
                  {artist.name}
                </option>
              ))}
            </select>

            <FieldError
              id="performance-artist-error"
              message={errors.artistId?.message}
            />
          </div>

          <div className="min-w-0">
            <label htmlFor="performance-start-time" className={labelClassName}>
              Start time
            </label>
            <input
              {...register("startTime")}
              className={`${inputClassName} scheme-light dark:scheme-dark`}
              type="datetime-local"
              id="performance-start-time"
              aria-invalid={errors.startTime ? "true" : undefined}
              aria-describedby={
                errors.startTime ? "performance-start-time-error" : undefined
              }
            />

            <FieldError
              id="performance-start-time-error"
              message={errors.startTime?.message}
            />
          </div>

          <div className="min-w-0">
            <label htmlFor="performance-end-time" className={labelClassName}>
              End time
            </label>
            <input
              {...register("endTime")}
              className={`${inputClassName} scheme-light dark:scheme-dark`}
              type="datetime-local"
              id="performance-end-time"
              aria-invalid={errors.endTime ? "true" : undefined}
              aria-describedby={
                errors.endTime ? "performance-end-time-error" : undefined
              }
            />

            <FieldError
              id="performance-end-time-error"
              message={errors.endTime?.message}
            />
          </div>

          <p className="text-[13px] text-muted sm:col-span-2">
            Times are in {timeZone}
          </p>

          <div className="flex justify-end sm:col-span-2">
            <button
              type="submit"
              disabled={mutation.isPending}
              className="inline-flex h-10 w-full items-center justify-center rounded-[6px] bg-accent px-5 text-[15px] font-semibold text-accent-fg hover:brightness-95 focus-visible:ring-2 focus-visible:ring-accent focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50 sm:w-auto dark:hover:brightness-110"
            >
              Add performance
            </button>
          </div>
        </div>
      </form>

      {mutation.isError && (
        <div className="mt-3">
          <StatusAlert title="Error" tone="error">
            {mutation.error.message}
          </StatusAlert>
        </div>
      )}

      {loadError && (
        <div className="mt-3">
          <StatusAlert title="Error" tone="error">
            {loadError.message}
          </StatusAlert>
        </div>
      )}
    </div>
  );
}
