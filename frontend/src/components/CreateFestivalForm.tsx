import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useState, type SubmitEvent } from "react";
import { createFestival } from "../api/festivalsApi";
import { StatusAlert } from "./StatusAlert";
import {
  inputClassName,
  labelClassName,
  primaryButtonInlineClassName,
  textareaClassName,
} from "./formStyles";

export function CreateFestivalForm() {
  const [name, setName] = useState<string>("");
  const [location, setLocation] = useState<string>("");
  const [description, setDescription] = useState<string>("");
  const [startDate, setStartDate] = useState<string>("");
  const [endDate, setEndDate] = useState<string>("");
  const [timeZone, setTimeZone] = useState<string>("Europe/Tallinn");

  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: createFestival,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["festivals"] }),
  });

  const createFestivalFormHandler = (e: SubmitEvent<HTMLFormElement>) => {
    e.preventDefault();

    mutation.mutate(
      {
        name,
        description: description.trim() === "" ? null : description,
        startDate: `${startDate}T00:00:00Z`,
        endDate: `${endDate}T23:59:59Z`,
        location,
        timeZone,
      },
      {
        onSuccess: () => {
          setName("");
          setLocation("");
          setDescription("");
          setStartDate("");
          setEndDate("");
        },
      },
    );
  };

  return (
    <div className="rounded-[6px] border border-border bg-surface p-5 sm:p-6">
      <h2 className="text-[18px] font-semibold text-text">New festival</h2>
      <p className="mt-1 text-[13px] text-muted">
        Create a festival to start building its schedule.
      </p>

      <form
        onSubmit={createFestivalFormHandler}
        className="mt-5 grid gap-4 sm:grid-cols-2"
      >
        <div className="min-w-0">
          <label htmlFor="name" className={labelClassName}>
            Name
          </label>
          <input
            required
            type="text"
            id="name"
            className={inputClassName}
            value={name}
            onChange={(e) => setName(e.target.value)}
          />
        </div>

        <div className="min-w-0">
          <label htmlFor="location" className={labelClassName}>
            Location
          </label>
          <input
            type="text"
            id="location"
            required
            className={inputClassName}
            value={location}
            onChange={(e) => setLocation(e.target.value)}
          />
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
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </div>

        <div className="min-w-0">
          <label htmlFor="startDate" className={labelClassName}>
            Start date
          </label>
          <input
            required
            type="date"
            id="startDate"
            placeholder="2027-01-01"
            className={`${inputClassName} scheme-light dark:scheme-dark`}
            value={startDate}
            onChange={(e) => setStartDate(e.target.value)}
          />
        </div>

        <div className="min-w-0">
          <label htmlFor="endDate" className={labelClassName}>
            End date
          </label>
          <input
            required
            type="date"
            id="endDate"
            placeholder="2027-01-01"
            className={`${inputClassName} scheme-light dark:scheme-dark`}
            value={endDate}
            onChange={(e) => setEndDate(e.target.value)}
          />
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
            value={timeZone}
            onChange={(e) => setTimeZone(e.target.value)}
          />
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
