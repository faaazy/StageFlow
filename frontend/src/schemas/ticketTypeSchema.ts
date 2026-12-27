import z from "zod";

export const createTicketTypeSchema = z.object({
  name: z.string().trim().min(1, "Ticket type name is required"),
  price: z
    .number({ error: "Price is required" })
    .min(0, "Price cannot be negative"),
  totalQuantity: z
    .number({ error: "Total quantity is required" })
    .int("Total quantity must be a whole number")
    .min(1, "Total quantity of tickets must be more than zero"),
});

export type CreateTicketTypeFormValues = z.infer<typeof createTicketTypeSchema>;
