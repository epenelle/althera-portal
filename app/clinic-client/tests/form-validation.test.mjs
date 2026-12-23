import assert from 'node:assert/strict';
import test from 'node:test';
import { zodResolver } from '@hookform/resolvers/zod';
import { orderFormSchema } from '../src/components/forms/order-form-schema.ts';
import { patientFormSchema } from '../src/app/patients/patient-form-schema.ts';

const options = { fields: {}, shouldUseNativeValidation: false };
const order = { patient: 'test-patient', orthosisModel: 'wrist', measurements: [] };

test('order validation reports a missing limb and a missing side on their respective fields', async () => {
    const validate = zodResolver(orderFormSchema);
    const missingLimb = await validate(order, undefined, options);
    assert.equal(missingLimb.errors.membre?.message, 'Un membre doit être sélectionné.');

    const orderWithLimb = { ...order, membre: 'wrist' };
    const missingSide = await validate(orderWithLimb, undefined, options);
    assert.equal(missingSide.errors.side?.message, 'Sélectionner un côté.');

    const completeOrder = { ...orderWithLimb, side: 'left' };
    assert.deepEqual(await validate(completeOrder, undefined, options), { errors: {}, values: completeOrder });
});

test('patient validation reports an invalid email and accepts a valid email', async () => {
    const validate = zodResolver(patientFormSchema);
    const patient = { firstName: 'Test', lastName: 'Patient', email: 'invalid' };
    const invalid = await validate(patient, undefined, options);
    assert.equal(invalid.errors.email?.message, 'Adresse courriel invalide.');

    const valid = { ...patient, email: 'test@example.invalid' };
    assert.deepEqual(await validate(valid, undefined, options), { errors: {}, values: valid });
});
