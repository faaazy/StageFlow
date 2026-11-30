import * as z from "zod";

const isValidTimeZone = (tz: string) => {
  try {
    new Intl.DateTimeFormat("en", { timeZone: tz });
    return true;
  } catch {
    return false;
  }
};

export const createFestivalSchema = z
  .object({
    name: z.string().trim().min(1, "Name is required"),
    location: z.string().trim().min(1, "Location is required"),
    description: z.string(),
    startDate: z.string().trim().min(1, "Start date is required"),
    endDate: z.string().trim().min(1, "End date is required"),
    timeZone: z
      .string()
      .trim()
      .min(1, "Time zone is required")
      .refine(isValidTimeZone, "Unknown time zone"),
  })
  .refine(
    (fest) =>
      !fest.startDate || !fest.endDate || fest.endDate >= fest.startDate,
    {
      error: "End date must not be before start date",
      path: ["endDate"],
    },
  );

export type CreateFestivalFormValues = z.infer<typeof createFestivalSchema>;
