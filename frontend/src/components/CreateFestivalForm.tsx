import { useMutation, useQueryClient } from "@tanstack/react-query";
import { createFestival } from "../api/festivalsApi";
import { StatusAlert } from "./StatusAlert";
import {
  inputClassName,
  labelClassName,
  primaryButtonInlineClassName,
  textareaClassName,
} from "./formStyles";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  createFestivalSchema,
  type CreateFestivalFormValues,
} from "../schemas/festivalSchema";

export function CreateFestivalForm() {
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CreateFestivalFormValues>({
    resolver: zodResolver(createFestivalSchema),
    defaultValues: {
      name: "",
      description: "",
      location: "",
      startDate: "",
      endDate: "",
      timeZone: "Europe/Tallinn",
    },
  });

  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: createFestival,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["festivals"] }),
  });

  const submitFestival = (values: CreateFestivalFormValues) => {
    mutation.mutate(
      {
        name: values.name,
        description:
          values.description.trim() === "" ? null : values.description,
        startDate: `${values.startDate}T00:00:00Z`,
        endDate: `${values.endDate}T23:59:59Z`,
        location: values.location,
        timeZone: values.timeZone,
      },
      { onSuccess: () => reset() },
    );
  };

  return (
    <div className="rounded-[6px] border border-border bg-surface p-5 sm:p-6">
      <h2 className="text-[18px] font-semibold text-text">New festival</h2>
      <p className="mt-1 text-[13px] text-muted">
        Create a festival to start building its schedule.
      </p>

      <form
        onSubmit={handleSubmit(submitFestival)}
        noValidate
        className="mt-5 grid gap-4 sm:grid-cols-2"
      >
        <div className="min-w-0">
          <label htmlFor="name" className={labelClassName}>
            Name
          </label>
          <input
            type="text"
            id="name"
            className={inputClassName}
            {...register("name")}
          />
          {errors.name && (
            <p className="mt-1 text-[13px] text-conflict">
              {errors.name.message}
            </p>
          )}
        </div>

        <div className="min-w-0">
          <label htmlFor="location" className={labelClassName}>
            Location
          </label>
          <input
            type="text"
            id="location"
            className={inputClassName}
            {...register("location")}
          />
          {errors.location && (
            <p className="mt-1 text-[13px] text-conflict">
              {errors.location.message}
            </p>
          )}
        </div>

        <div className="min-w-0 sm:col-span-2">
          <label htmlFor="description" className={labelClassName}>
            Description{" "}
            <span className="float-right text-[13px] font-normal text-muted/70">
              Optional
            </span>
          </label>
          <textarea
            id="description"
            className={textareaClassName}
            {...register("description")}
          />
        </div>

        <div className="min-w-0">
          <label htmlFor="startDate" className={labelClassName}>
            Start date
          </label>
          <input
            type="date"
            id="startDate"
            placeholder="2027-01-01"
            className={`${inputClassName} scheme-light dark:scheme-dark`}
            {...register("startDate")}
          />
          {errors.startDate && (
            <p className="mt-1 text-[13px] text-conflict">
              {errors.startDate.message}
            </p>
          )}
        </div>

        <div className="min-w-0">
          <label htmlFor="endDate" className={labelClassName}>
            End date
          </label>
          <input
            type="date"
            id="endDate"
            placeholder="2027-01-01"
            className={`${inputClassName} scheme-light dark:scheme-dark`}
            {...register("endDate")}
          />
          {errors.endDate && (
            <p className="mt-1 text-[13px] text-conflict">
              {errors.endDate.message}
            </p>
          )}
        </div>

        <div className="min-w-0">
          <label htmlFor="timeZone" className={labelClassName}>
            Time Zone
          </label>
          <input
            type="text"
            id="timeZone"
            placeholder="Europe/Tallinn"
            className={inputClassName}
            {...register("timeZone")}
          />
          {errors.timeZone && (
            <p className="mt-1 text-[13px] text-conflict">
              {errors.timeZone.message}
            </p>
          )}
        </div>

        <div className="flex min-w-0 justify-end sm:items-end sm:justify-self-end">
          <button
            type="submit"
            disabled={mutation.isPending}
            className={primaryButtonInlineClassName}
          >
            {mutation.isPending ? "Creating…" : "Create"}
          </button>
        </div>
      </form>

      {mutation.isError && (
        <div className="mt-4">
          <StatusAlert tone="error" title="Error">
            {mutation.error.message}
          </StatusAlert>
        </div>
      )}
    </div>
  );
}
