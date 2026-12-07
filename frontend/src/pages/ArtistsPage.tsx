import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { createArtist, getMyArtists } from "../api/artistsApi";
import { StatusAlert } from "../components/StatusAlert";
import { useForm } from "react-hook-form";
import {
  createArtistSchema,
  type CreateArtistFormValues,
} from "../schemas/artistSchema";
import { zodResolver } from "@hookform/resolvers/zod";
import { inputClassName, labelClassName } from "../components/formStyles";
import { FieldError } from "../components/FieldError";

const skeletonRows = [0, 1, 2];

export function ArtistsPage() {
  const { data, error, isError, isPending } = useQuery({
    queryKey: ["artists", "mine"],
    queryFn: getMyArtists,
  });

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CreateArtistFormValues>({
    resolver: zodResolver(createArtistSchema),
    defaultValues: { name: "" },
  });

  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: createArtist,
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: ["artists", "mine"] }),
  });

  const submitArtist = (values: CreateArtistFormValues) => {
    mutation.mutate({ name: values.name }, { onSuccess: () => reset() });
  };

  const artistsCount = data?.length ?? 0;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-x-6 gap-y-2 border-b border-border pb-4">
        <h1 className="text-[32px] font-semibold tracking-tight text-text">
          Artists
        </h1>
        {artistsCount > 0 && (
          <p className="shrink-0 font-mono text-[13px] text-muted">
            {artistsCount} {artistsCount === 1 ? "artist" : "artists"}
          </p>
        )}
      </div>

      <section
        aria-label="Artists"
        aria-busy={isPending}
        className="overflow-hidden rounded-[6px] border border-border bg-surface"
      >
        {isPending && (
          <ul className="divide-y divide-border">
            {skeletonRows.map((row) => (
              <li key={row} className="px-5 py-4">
                <div className="h-5 w-1/2 animate-pulse rounded bg-border" />
              </li>
            ))}
          </ul>
        )}

        {isError && (
          <div className="p-5">
            <StatusAlert tone="error" title="Error">
              {error.message}
            </StatusAlert>
          </div>
        )}

        {!isPending && !isError && data?.length === 0 && (
          <p className="px-6 py-10 text-center text-[15px] text-muted">
            You have no artists yet.
          </p>
        )}

        {!isPending && !isError && data && artistsCount > 0 && (
          <ul className="divide-y divide-border">
            {data.map((artist) => (
              <li
                key={artist.id}
                className="min-w-0 truncate px-5 py-4 font-semibold text-text transition-colors hover:bg-[color-mix(in_srgb,var(--text)_6%,var(--surface))]"
              >
                {artist.name}
              </li>
            ))}
          </ul>
        )}

        <div className="border-t border-border bg-bg px-5 py-4">
          <form onSubmit={handleSubmit(submitArtist)} noValidate>
            <div className="flex flex-col gap-3 sm:flex-row">
              <div className="min-w-0 flex-1">
                <label htmlFor="artist-name" className={labelClassName}>
                  Name
                </label>
                <input
                  type="text"
                  id="artist-name"
                  className={inputClassName}
                  aria-invalid={errors.name ? "true" : undefined}
                  aria-describedby={
                    errors.name ? "artist-name-error" : undefined
                  }
                  {...register("name")}
                />
                <FieldError
                  id="artist-name-error"
                  message={errors.name?.message}
                />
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
            <div className="mt-3">
              <StatusAlert title="Error" tone="error">
                {mutation.error.message}
              </StatusAlert>
            </div>
          )}
        </div>
      </section>
    </div>
  );
}
