import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { BrewAppApi } from './brewapp-api';
import { TastingNote, TastingNoteRequest } from './brewapp-api';
import { CreateBrewSessionRequest, createBrewdayDraft } from './brewday';
import { App } from './app';

describe('App', () => {
  const savedTastingNote: TastingNote = {
    id: 'note-1',
    brewSessionId: 'session-1',
    finalGravityPlato: null,
    ph: null,
    aroma: null,
    flavour: null,
    colourAndAppearance: null,
    nextRecipeChanges: null,
    createdAt: '2026-01-01T00:00:00Z',
    updatedAt: '2026-01-01T00:00:00Z',
  };
  const api = {
    getAntiforgeryToken: vi.fn(() => of({ requestToken: 'csrf-token' })),
    getAuthenticationStatus: vi.fn(() => of({ authenticated: true })),
    getRecipes: vi.fn(() => of([])),
    getBrewSessions: vi.fn(() => of([])),
    getTastingNote: vi.fn((_brewSessionId: string) => of(savedTastingNote)),
    createTastingNote: vi.fn(
      (_brewSessionId: string, _request: TastingNoteRequest) => of(savedTastingNote),
    ),
    updateTastingNote: vi.fn(
      (_brewSessionId: string, _request: TastingNoteRequest) => of(savedTastingNote),
    ),
    createBrewSession: vi.fn((_request: CreateBrewSessionRequest) => of({ id: 'saved-session' })),
  };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [{ provide: BrewAppApi, useValue: api }],
    }).compileComponents();
  });

  it('creates the application', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('keeps the brew log temporary until the brewer completes the brew', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    await fixture.whenStable();

    app.version = {
      recipeId: 'recipe-1',
      versionNumber: 2,
      frozenAt: '2026-01-01T00:00:00Z',
      recipe: {
        name: 'Test recipe',
        batchSizeL: 10,
        boilTimeMin: 60,
        targetOgPlato: 12,
        targetIbu: 20,
        systemProfileId: null,
        sourceWaterProfileId: null,
        targetWaterProfileId: null,
        mashProfileId: null,
        mashFermentables: [],
        boilHops: [],
        dryHops: [],
        saltSelections: [],
      },
    };
    app.calculation = {
      volumes: {
        volumeIntoFermenterL: 10,
        postBoilVolumeL: 11,
        boilOffL: 1,
        preBoilVolumeL: 12,
        preBoilOgPlato: 12,
      },
      mashMaltBill: { totalAmountKg: 2, items: [] },
      boilHops: [],
      dryHops: [],
      totalWaterL: 15,
      saltAdditions: [],
    };

    app.startBrew();
    expect(api.createBrewSession).not.toHaveBeenCalled();

    app.draft!.checklist[0].checked = true;
    app.draft!.phMeasurements.push({
      ph: 5.3,
      phase: 'mash',
      minutesIntoPhase: 0,
      acidAddedMl: null,
    });
    app.completeBrew();

    expect(api.createBrewSession).toHaveBeenCalledOnce();
    expect(api.createBrewSession).toHaveBeenCalledWith(
      expect.objectContaining({
        recipeId: 'recipe-1',
        recipeVersionNumber: 2,
        initialAcidAddedMl: 0,
        phMeasurements: [{ ph: 5.3, phase: 'mash', minutesIntoPhase: 0 }],
      }),
    );
    expect(api.createBrewSession.mock.calls[0][0]).not.toHaveProperty('checklist');
    expect(app.draft).toBeNull();
  });

  it('discards an abandoned brew log without saving it', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    await fixture.whenStable();
    app.draft = createBrewdayDraft();

    app.abandonBrew();

    expect(api.createBrewSession).not.toHaveBeenCalled();
    expect(app.draft).toBeNull();
  });

  it('updates the tasting note attached to the selected brew session', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    await fixture.whenStable();

    app.selectBrewSession('session-1');
    app.tastingNoteDraft!.flavour = 'Rostad malt';
    app.saveTastingNote();

    expect(api.updateTastingNote).toHaveBeenCalledWith(
      'session-1',
      expect.objectContaining({ flavour: 'Rostad malt' }),
    );
    expect(api.createTastingNote).not.toHaveBeenCalled();
    expect(app.hasTastingNote).toBe(true);
  });

  it('creates a tasting note when the selected brew session has none', async () => {
    api.getTastingNote.mockReturnValueOnce(
      throwError(() => new HttpErrorResponse({ status: 404 })),
    );
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    await fixture.whenStable();

    app.selectBrewSession('session-1');
    app.tastingNoteDraft!.aroma = 'Citrus';
    app.saveTastingNote();

    expect(api.createTastingNote).toHaveBeenCalledWith(
      'session-1',
      expect.objectContaining({ aroma: 'Citrus' }),
    );
    expect(api.updateTastingNote).not.toHaveBeenCalled();
  });
});
