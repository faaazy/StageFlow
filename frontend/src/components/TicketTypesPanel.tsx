import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { StatusAlert } from "./StatusAlert";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { FieldError } from "./FieldError";
import { labelClassName, inputClassName } from "./formStyles";
import {
  createTicketType,
  getTicketTypes,
  type CreateTicketTypeRequest,
} from "../api/ticketTypesApi";
import {
  createTicketTypeSchema,
  type CreateTicketTypeFormValues,
} from "../schemas/ticketTypeSchema";

export function TicketTypesPanel({ festivalId }: { festivalId: string }) {
  const { data, error, isError, isPending } = useQuery({
    queryKey: ["festivals", festivalId, "ticket-types"],
    queryFn: () => getTicketTypes(festivalId),
  });

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CreateTicketTypeFormValues>({
    resolver: zodResolver(createTicketTypeSchema),
    defaultValues: { name: "" },
  });

  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: (request: CreateTicketTypeRequest) =>
      createTicketType(festivalId, request),
    onSuccess: () =>
      queryClient.invalidateQueries({
        queryKey: ["festivals", festivalId, "ticket-types"],
      }),
  });

  const submitTicketType = (values: CreateTicketTypeFormValues) => {
    mutation.mutate(
      {
        name: values.name,
        price: values.price,
        totalQuantity: values.totalQuantity,
      },
      { onSuccess: () => reset() },
    );
  };

  return (
    <section className="overflow-hidden rounded-[6px] border border-border bg-surface">
      <div className="border-b border-border bg-bg px-5 py-4">
        <div className="flex items-center justify-between gap-4">
          <h2 className="text-[18px] font-semibold text-text">Ticket types</h2>

          {!isPending && !isError && data && data.length > 0 && (
            <span className="font-mono text-[13px] text-muted">
              {data.length} {data.length === 1 ? "ticket type" : "ticket types"}
            </span>
          )}
        </div>
      </div>

      {isPending && (
        <div aria-busy="true">
          <span className="sr-only">Loading ticket types…</span>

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
          <p className="text-[15px] text-muted">No ticket types yet.</p>
        </div>
      )}

      {!isPending && !isError && data && data.length > 0 && (
        <>
          <div className="flex items-center justify-between gap-4 border-b border-border px-5 py-2 text-[12px] uppercase tracking-wide text-muted">
            <span>Name</span>
            <div className="flex gap-6 font-mono">
              <span className="w-20 text-right">Price</span>
              <span className="w-16 text-right">Tickets</span>
            </div>
          </div>

          <ul className="divide-y divide-border">
            {data.map((type) => (
              <li
                key={type.id}
                className="flex items-center justify-between gap-4 px-5 py-3 transition-colors hover:bg-[color-mix(in_srgb,var(--text)_6%,var(--surface))]"
              >
                <span className="text-[15px] font-semibold text-text">
                  {type.name}
                </span>
                <div className="flex items-baseline gap-6 font-mono">
                  <span className="w-20 text-right text-[15px] font-semibold text-text">
                    {type.price.toFixed(2)}
                  </span>
                  <span className="w-16 text-right text-[15px] text-muted">
                    {type.totalQuantity}
                  </span>
                </div>
              </li>
            ))}
          </ul>
        </>
      )}

      <form
        onSubmit={handleSubmit(submitTicketType)}
        noValidate
        className="border-t border-border bg-bg px-5 py-4"
      >
        <div className="flex flex-col gap-3 sm:flex-row">
          <div className="min-w-0 flex-1">
            <label htmlFor="ticket-type-name" className={labelClassName}>
              Name
            </label>
            <input
              type="text"
              id="ticket-type-name"
              className={inputClassName}
              aria-invalid={errors.name ? "true" : undefined}
              aria-describedby={
                errors.name ? "ticket-type-name-error" : undefined
              }
              {...register("name")}
            />
            <FieldError
              id="ticket-type-name-error"
              message={errors.name?.message}
            />
          </div>

          <div className="min-w-0 flex-1">
            <label htmlFor="ticket-type-price" className={labelClassName}>
              Price
            </label>
            <input
              type="number"
              step="0.01"
              min="0"
              id="ticket-type-price"
              className={inputClassName}
              aria-invalid={errors.price ? "true" : undefined}
              aria-describedby={
                errors.price ? "ticket-type-price-error" : undefined
              }
              {...register("price", { valueAsNumber: true })}
            />
            <FieldError
              id="ticket-type-price-error"
              message={errors.price?.message}
            />
          </div>

          <div className="min-w-0 flex-1">
            <label htmlFor="ticket-type-quantity" className={labelClassName}>
              Total quantity
            </label>
            <input
              type="number"
              step="1"
              min="1"
              id="ticket-type-quantity"
              className={inputClassName}
              aria-invalid={errors.totalQuantity ? "true" : undefined}
              aria-describedby={
                errors.totalQuantity ? "ticket-type-quantity-error" : undefined
              }
              {...register("totalQuantity", { valueAsNumber: true })}
            />
            <FieldError
              id="ticket-type-quantity-error"
              message={errors.totalQuantity?.message}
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
        <StatusAlert title="Error" tone="error">
          {mutation.error.message}
        </StatusAlert>
      )}
    </section>
  );
}
