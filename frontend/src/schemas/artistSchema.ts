import z from "zod";

export const createArtistSchema = z.object({
  name: z.string().trim().min(1, "Artist name is required"),
});

export type CreateArtistFormValues = z.infer<typeof createArtistSchema>;
