import { z } from 'zod';

export const orderFormSchema = z
    .object({
        patient: z.string().nonempty({
            error: 'Le patient doit être sélectionné.',
        }),
        membre: z.string({
            error: (issue) => issue.input === undefined ? 'Un membre doit être sélectionné.' : undefined,
        }),
        side: z.string().optional(),
        orthosisModel: z.string().nonempty(),
        scanFile: z.object({
            blobName: z.string().optional(),
            fileName: z.string().optional(),
        }).optional(),
        measurements: z.array(z.object({ key: z.string().nonempty(), value: z.string().nonempty() })),
    })
    .refine((data) => !data.membre || Boolean(data.side), {
        error: 'Sélectionner un côté.',
        path: ['side'],
    });

export type OrderFormData = z.infer<typeof orderFormSchema>;
