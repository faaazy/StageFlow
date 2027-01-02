import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { createOrder } from "../api/ordersApi";
import type { PublicTicketType } from "../api/publicFestivalsApi";
import { StatusAlert } from "./StatusAlert";

type Props = { festivalId: string; ticketTypes: PublicTicketType[] };

export function TicketPurchase({ festivalId, ticketTypes }: Props) {
  const queryClient = useQueryClient();
  const [quantities, setQuantities] = useState<Record<string, number>>({});

  const items = Object.entries(quantities)
    .filter((i) => i[1] > 0)
    .map((i) => {
      return {
        ticketTypeId: i[0],
        quantity: i[1],
      };
    });

  const mutation = useMutation({
    mutationFn: () => createOrder(festivalId, items),
    onSuccess: () => {
      setQuantities({});
      queryClient.invalidateQueries({
        queryKey: ["publicFestivals", festivalId, "ticketTypes"],
      });
    },
  });

  return (
    <div className="space-y-4">
      <ul className="divide-y divide-border rounded-[6px] border border-border bg-surface">
        {ticketTypes.map((type) => (
          <li
            key={type.id}
            className="flex items-center justify-between gap-4 px-5 py-4"
          >
            <div>
              <h3 className="font-semibold text-text">{type.name}</h3>
              <p className="text-[14px] text-muted">
                ${type.price.toFixed(2)} ·{" "}
                {type.available === 0 ? "Sold out" : `${type.available} left`}
              </p>
            </div>
            <input
              type="number"
              aria-label={`Quantity for ${type.name}`}
              min={0}
              max={Math.min(type.available, 10)}
              disabled={type.available === 0}
              value={quantities[type.id] ?? 0}
              onChange={(e) => {
                setQuantities((prev) => ({
                  ...prev,
                  [type.id]: Number(e.target.value),
                }));
              }}
              className="w-20 rounded-[6px] border border-border bg-surface px-3 py-2 text-text"
            />
          </li>
        ))}
      </ul>

      <button
        type="button"
        disabled={items.length === 0 || mutation.isPending}
        onClick={() => mutation.mutate()}
        className="rounded-[6px] border border-border px-4 py-2 text-text disabled:opacity-50"
      >
        Reserve tickets
      </button>

      {mutation.isError && (
        <StatusAlert tone="error" title="Error">
          {mutation.error.message}
        </StatusAlert>
      )}

      {mutation.isSuccess && (
        <p className="text-text">
          Reserved for 10 minutes. Total: {mutation.data.totalPrice.toFixed(2)}
        </p>
      )}
    </div>
  );
}
