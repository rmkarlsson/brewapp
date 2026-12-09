import { describe, expect, it } from 'vitest';
import { createBrewdayDraft, toCreateBrewSessionRequest } from './brewday';

describe('brewday request mapping', () => {
  it('keeps zero-minute pH readings and excludes temporary checklist state', () => {
    const draft = createBrewdayDraft();
    draft.initialAcidAddedMl = 3;
    draft.checklist[0].checked = true;
    draft.phMeasurements.push(
      { ph: 5.2, phase: 'mash', minutesIntoPhase: 0, acidAddedMl: null },
      { ph: 5.1, phase: 'boil', minutesIntoPhase: 0, acidAddedMl: 2 },
    );

    const request = toCreateBrewSessionRequest(
      'recipe-id',
      4,
      draft,
      new Date('2026-01-02T03:04:05.000Z'),
    );

    expect(request).toMatchObject({
      recipeId: 'recipe-id',
      recipeVersionNumber: 4,
      brewedAt: '2026-01-02T03:04:05.000Z',
      initialAcidAddedMl: 3,
      phMeasurements: [
        { ph: 5.2, phase: 'mash', minutesIntoPhase: 0 },
        { ph: 5.1, phase: 'boil', minutesIntoPhase: 0, acidAddedMl: 2 },
      ],
    });
    expect(request.phMeasurements[0]).not.toHaveProperty('acidAddedMl');
    expect(request).not.toHaveProperty('checklist');
  });

  it('rejects partially entered volume and OG measurements', () => {
    const draft = createBrewdayDraft();
    draft.postMashVolumeL = 8;

    expect(() => toCreateBrewSessionRequest('recipe-id', 1, draft)).toThrow(
      'Fyll i både volym och OG efter mäskning.',
    );
  });
});
