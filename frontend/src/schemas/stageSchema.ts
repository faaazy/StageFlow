import * as z from "zod";

export const createStageSchema = z.object({
  name: z.string().trim().min(1, "Stage name is required"),
});

export type CreateStageFormValues = z.infer<typeof createStageSchema>;
