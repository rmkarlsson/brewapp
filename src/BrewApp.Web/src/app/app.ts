import { HttpErrorResponse } from '@angular/common/http';
import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { map, switchMap } from 'rxjs';
import {
  BrewAppApi,
  BrewSessionSummary,
  RecipeCalculation,
  RecipeSummary,
  RecipeVersion,
  TastingNote,
  TastingNoteRequest,
} from './brewapp-api';
import { BrewdayDraft, createBrewdayDraft, toCreateBrewSessionRequest } from './brewday';

interface TastingNoteDraft {
  finalGravityPlato: number | null;
  ph: number | null;
  aroma: string;
  flavour: string;
  colourAndAppearance: string;
  nextRecipeChanges: string;
}

@Component({
  imports: [CommonModule, FormsModule],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly api = inject(BrewAppApi);
  private readonly changeDetector = inject(ChangeDetectorRef);

  readonly authenticated = signal(false);
  readonly loading = signal(true);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');
  readonly busy = signal(false);
  activeView: 'brewday' | 'tasting' = 'brewday';
  registering = false;
  credentials = { name: '', email: '', password: '' };
  recipes: RecipeSummary[] = [];
  selectedRecipeId = '';
  selectedVersionNumber: number | null = null;
  version: RecipeVersion | null = null;
  calculation: RecipeCalculation | null = null;
  draft: BrewdayDraft | null = null;
  brewSessions: BrewSessionSummary[] = [];
  selectedBrewSessionId = '';
  tastingNoteDraft: TastingNoteDraft | null = null;
  hasTastingNote = false;

  ngOnInit(): void {
    this.api
      .getAntiforgeryToken()
      .pipe(switchMap(() => this.api.getAuthenticationStatus()))
      .subscribe({
        next: (status) => {
          this.authenticated.set(status.authenticated);
          this.loading.set(false);
          if (status.authenticated) {
            this.loadRecipes();
            this.loadBrewSessions();
          }
        },
        error: (error: unknown) => {
          this.loading.set(false);
          this.errorMessage.set(this.describeError(error, 'Kunde inte ansluta till BrewApp.'));
        },
      });
  }

  authenticate(): void {
    this.busy.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    if (!this.registering) {
      this.login();
      return;
    }

    this.api.register(this.credentials).subscribe({
      next: () => this.login(),
      error: (error: unknown) => this.authenticationFailed(error),
    });
  }

  toggleRegistration(): void {
    this.registering = !this.registering;
    this.errorMessage.set('');
  }

  signOut(): void {
    this.api.logout().subscribe({
      next: () => {
        this.authenticated.set(false);
        this.recipes = [];
        this.brewSessions = [];
        this.selectedBrewSessionId = '';
        this.tastingNoteDraft = null;
        this.hasTastingNote = false;
        this.clearBrewday();
      },
      error: (error: unknown) => {
        this.errorMessage.set(this.describeError(error, 'Kunde inte logga ut.'));
      },
    });
  }

  selectedRecipe(): RecipeSummary | undefined {
    return this.recipes.find((recipe) => recipe.id === this.selectedRecipeId);
  }

  selectRecipe(recipeId: string): void {
    this.selectedRecipeId = recipeId;
    const firstVersion = this.selectedRecipe()?.versions[0];
    this.selectedVersionNumber = firstVersion?.versionNumber ?? null;
    this.loadSelectedVersion();
  }

  selectVersion(value: number | string | null): void {
    const versionNumber = typeof value === 'number' ? value : Number(value);
    this.selectedVersionNumber = Number.isInteger(versionNumber) ? versionNumber : null;
    this.loadSelectedVersion();
  }

  startBrew(): void {
    if (!this.version || !this.calculation) {
      return;
    }
    this.errorMessage.set('');
    this.successMessage.set('');
    this.draft = createBrewdayDraft();
  }

  addPhMeasurement(): void {
    this.draft?.phMeasurements.push({
      ph: null,
      phase: 'mash',
      minutesIntoPhase: 0,
      acidAddedMl: null,
    });
  }

  removePhMeasurement(index: number): void {
    this.draft?.phMeasurements.splice(index, 1);
  }

  completeBrew(): void {
    if (!this.draft || !this.version) {
      return;
    }

    let request;
    try {
      request = toCreateBrewSessionRequest(
        this.version.recipeId,
        this.version.versionNumber,
        this.draft,
      );
    } catch (error: unknown) {
      this.errorMessage.set(
        error instanceof Error ? error.message : 'Kontrollera bryggdagens mätvärden.',
      );
      return;
    }

    this.busy.set(true);
    this.errorMessage.set('');
    this.api.createBrewSession(request).subscribe({
      next: () => {
        this.busy.set(false);
        this.clearBrewday();
        this.successMessage.set('Bryggningen sparades.');
        this.loadBrewSessions();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errorMessage.set(this.describeError(error, 'Kunde inte spara bryggningen.'));
      },
    });
  }

  abandonBrew(): void {
    this.clearBrewday();
    this.errorMessage.set('');
    this.successMessage.set('Den osparade bryggloggen kastades.');
  }

  setView(view: 'brewday' | 'tasting'): void {
    this.activeView = view;
    this.errorMessage.set('');
    this.successMessage.set('');
  }

  sessionLabel(session: BrewSessionSummary): string {
    const recipeName = this.recipes.find((recipe) => recipe.id === session.recipeId)?.name
      ?? 'Recept';
    const date = new Date(session.brewedAt).toLocaleDateString();
    return `${recipeName} · version ${session.recipeVersionNumber} · ${date}`;
  }

  selectBrewSession(brewSessionId: string): void {
    this.selectedBrewSessionId = brewSessionId;
    this.tastingNoteDraft = null;
    this.hasTastingNote = false;
    if (!brewSessionId) {
      return;
    }

    this.busy.set(true);
    this.errorMessage.set('');
    this.api.getTastingNote(brewSessionId).subscribe({
      next: (note) => {
        this.tastingNoteDraft = this.toTastingNoteDraft(note);
        this.hasTastingNote = true;
        this.busy.set(false);
        this.changeDetector.markForCheck();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        if (error instanceof HttpErrorResponse && error.status === 404) {
          this.tastingNoteDraft = this.emptyTastingNoteDraft();
          this.changeDetector.markForCheck();
          return;
        }
        this.errorMessage.set(this.describeError(error, 'Kunde inte läsa provningsanteckningen.'));
        this.changeDetector.markForCheck();
      },
    });
  }

  saveTastingNote(): void {
    if (!this.selectedBrewSessionId || !this.tastingNoteDraft) {
      return;
    }

    const request = this.toTastingNoteRequest(this.tastingNoteDraft);
    const save = this.hasTastingNote
      ? this.api.updateTastingNote(this.selectedBrewSessionId, request)
      : this.api.createTastingNote(this.selectedBrewSessionId, request);
    this.busy.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    save.subscribe({
      next: (note) => {
        this.tastingNoteDraft = this.toTastingNoteDraft(note);
        this.hasTastingNote = true;
        this.busy.set(false);
        this.successMessage.set('Provningsanteckningen sparades.');
        this.changeDetector.markForCheck();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errorMessage.set(
          this.describeError(error, 'Kunde inte spara provningsanteckningen.'),
        );
        this.changeDetector.markForCheck();
      },
    });
  }

  private login(): void {
    this.api.login(this.credentials).subscribe({
      next: () => {
        this.busy.set(false);
        this.authenticated.set(true);
        this.loadRecipes();
        this.loadBrewSessions();
      },
      error: (error: unknown) => this.authenticationFailed(error),
    });
  }

  private authenticationFailed(error: unknown): void {
    this.busy.set(false);
    this.errorMessage.set(this.describeError(error, 'Inloggningen misslyckades.'));
  }

  private loadRecipes(): void {
    this.api.getRecipes().subscribe({
      next: (recipes) => {
        this.recipes = recipes;
        this.changeDetector.markForCheck();
        if (recipes.length > 0) {
          this.selectRecipe(recipes[0].id);
        }
      },
      error: (error: unknown) => {
        this.errorMessage.set(this.describeError(error, 'Kunde inte läsa recepten.'));
        this.changeDetector.markForCheck();
      },
    });
  }

  private loadBrewSessions(): void {
    this.api.getBrewSessions().subscribe({
      next: (sessions) => {
        this.brewSessions = sessions;
        if (
          this.selectedBrewSessionId
          && !sessions.some((session) => session.id === this.selectedBrewSessionId)
        ) {
          this.selectedBrewSessionId = '';
          this.tastingNoteDraft = null;
          this.hasTastingNote = false;
        }
        this.changeDetector.markForCheck();
        if (!this.selectedBrewSessionId && sessions.length > 0) {
          this.selectBrewSession(sessions[0].id);
        }
      },
      error: (error: unknown) => {
        this.errorMessage.set(this.describeError(error, 'Kunde inte läsa bryggningarna.'));
        this.changeDetector.markForCheck();
      },
    });
  }

  private loadSelectedVersion(): void {
    this.version = null;
    this.calculation = null;
    if (!this.selectedRecipeId || this.selectedVersionNumber === null) {
      return;
    }

    this.busy.set(true);
    this.api
      .getRecipeVersion(this.selectedRecipeId, this.selectedVersionNumber)
      .pipe(
        switchMap((version) =>
          this.api
            .calculateRecipe(version.recipe)
            .pipe(map((calculation) => ({ version, calculation }))),
        ),
      )
      .subscribe({
        next: ({ version, calculation }) => {
          this.version = version;
          this.calculation = calculation;
          this.busy.set(false);
          this.changeDetector.markForCheck();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errorMessage.set(this.describeError(error, 'Kunde inte läsa receptversionen.'));
          this.changeDetector.markForCheck();
        },
      });
  }

  private clearBrewday(): void {
    this.draft = null;
  }

  private emptyTastingNoteDraft(): TastingNoteDraft {
    return {
      finalGravityPlato: null,
      ph: null,
      aroma: '',
      flavour: '',
      colourAndAppearance: '',
      nextRecipeChanges: '',
    };
  }

  private toTastingNoteDraft(note: TastingNote): TastingNoteDraft {
    return {
      finalGravityPlato: note.finalGravityPlato,
      ph: note.ph,
      aroma: note.aroma ?? '',
      flavour: note.flavour ?? '',
      colourAndAppearance: note.colourAndAppearance ?? '',
      nextRecipeChanges: note.nextRecipeChanges ?? '',
    };
  }

  private toTastingNoteRequest(draft: TastingNoteDraft): TastingNoteRequest {
    return {
      finalGravityPlato: draft.finalGravityPlato,
      ph: draft.ph,
      aroma: draft.aroma.trim() || null,
      flavour: draft.flavour.trim() || null,
      colourAndAppearance: draft.colourAndAppearance.trim() || null,
      nextRecipeChanges: draft.nextRecipeChanges.trim() || null,
    };
  }

  private describeError(error: unknown, fallback: string): string {
    if (error instanceof HttpErrorResponse && error.status === 0) {
      return 'Kontakt med servern misslyckades.';
    }
    return fallback;
  }
}
