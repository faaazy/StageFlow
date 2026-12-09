import * as z from "zod";

export const createPerformanceSchema = z
  .object({
    stageId: z.string().trim().min(1, "Select a stage"),
    artistId: z.string().trim().min(1, "Select an artist"),
    startTime: z.string().trim().min(1, "Start time is required"),
    endTime: z.string().trim().min(1, "End time is required"),
  })
  .refine(
    (perf) => !perf.startTime || !perf.endTime || perf.endTime > perf.startTime,
    {
      error: "End time must be later than start time",
      path: ["endTime"],
    },
  );

export type CreatePerformanceFormValues = z.infer<
  typeof createPerformanceSchema
>;
