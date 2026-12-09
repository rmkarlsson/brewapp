export type BrewPhase = 'mash' | 'boil';

export interface BrewdayDraft {
  initialAcidAddedMl: number;
  phMeasurements: PhMeasurementDraft[];
  postMashVolumeL: number | null;
  postMashOgPlato: number | null;
  postBoilVolumeL: number | null;
  postBoilOgPlato: number | null;
  brewdayComment: string;
  checklist: { label: string; checked: boolean }[];
}

export interface PhMeasurementDraft {
  ph: number | null;
  phase: BrewPhase;
  minutesIntoPhase: number | null;
  acidAddedMl: number | null;
}

export interface CreateBrewSessionRequest {
  recipeId: string;
  recipeVersionNumber: number;
  brewedAt: string;
  initialAcidAddedMl: number;
  brewdayComment: string | null;
  phMeasurements: {
    ph: number;
    phase: BrewPhase;
    minutesIntoPhase: number;
    acidAddedMl?: number;
  }[];
  postMash?: { volumeL: number; ogPlato: number };
  postBoil?: { volumeL: number; ogPlato: number };
}

export function createBrewdayDraft(): BrewdayDraft {
  return {
    initialAcidAddedMl: 0,
    phMeasurements: [],
    postMashVolumeL: null,
    postMashOgPlato: null,
    postBoilVolumeL: null,
    postBoilOgPlato: null,
    brewdayComment: '',
    checklist: [
      { label: 'Mäskvatten påfyllt', checked: false },
      { label: 'Salter tillsatta', checked: false },
      { label: 'Mäskning klar', checked: false },
      { label: 'Kokning klar', checked: false },
    ],
  };
}

export function toCreateBrewSessionRequest(
  recipeId: string,
  recipeVersionNumber: number,
  draft: BrewdayDraft,
  brewedAt = new Date(),
): CreateBrewSessionRequest {
  const postMash = optionalMeasurement(
    draft.postMashVolumeL,
    draft.postMashOgPlato,
    'Efter mäskning',
  );
  const postBoil = optionalMeasurement(
    draft.postBoilVolumeL,
    draft.postBoilOgPlato,
    'Efter kokning',
  );

  const request: CreateBrewSessionRequest = {
    recipeId,
    recipeVersionNumber,
    brewedAt: brewedAt.toISOString(),
    initialAcidAddedMl: draft.initialAcidAddedMl,
    brewdayComment: draft.brewdayComment.trim() || null,
    phMeasurements: draft.phMeasurements.map((measurement) => {
      if (measurement.ph === null || measurement.minutesIntoPhase === null) {
        throw new Error('Fyll i pH och minuter för varje pH-mätning.');
      }

      return {
        ph: measurement.ph,
        phase: measurement.phase,
        minutesIntoPhase: measurement.minutesIntoPhase,
        ...(measurement.acidAddedMl === null ? {} : { acidAddedMl: measurement.acidAddedMl }),
      };
    }),
  };

  if (postMash) {
    request.postMash = postMash;
  }
  if (postBoil) {
    request.postBoil = postBoil;
  }

  return request;
}

function optionalMeasurement(
  volumeL: number | null,
  ogPlato: number | null,
  label: string,
): { volumeL: number; ogPlato: number } | undefined {
  if (volumeL === null && ogPlato === null) {
    return undefined;
  }
  if (volumeL === null || ogPlato === null) {
    throw new Error(`Fyll i både volym och OG ${label.toLowerCase()}.`);
  }
  return { volumeL, ogPlato };
}
