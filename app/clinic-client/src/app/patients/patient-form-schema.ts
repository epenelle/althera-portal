import { z } from 'zod';

export const patientFormSchema = z.object({
    firstName: z.string().min(1, {
        error: 'Prénom obligatoire.',
    }),
    lastName: z.string().min(1, {
        error: 'Nom obligatoire.',
    }),
    email: z.email({
        error: 'Adresse courriel invalide.',
    }),
    phone: z.string().optional(),
});

export type PatientFormData = z.infer<typeof patientFormSchema>;
