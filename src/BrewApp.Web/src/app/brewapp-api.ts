import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, switchMap } from 'rxjs';
import { CreateBrewSessionRequest } from './brewday';

export interface RecipeSummary {
  id: string;
  name: string;
  versions: { versionNumber: number; frozenAt: string }[];
}

export interface RecipeVersion {
  recipeId: string;
  versionNumber: number;
  frozenAt: string;
  recipe: {
    name: string;
    batchSizeL: number;
    boilTimeMin: number;
    targetOgPlato: number;
    targetIbu: number;
    systemProfileId: string | null;
    sourceWaterProfileId: string | null;
    targetWaterProfileId: string | null;
    mashProfileId: string | null;
    mashFermentables: { name: string; percentage: number }[];
    boilHops: { name: string; ibuPercentage: number; boilTimeMin: number }[];
    dryHops: { name: string; gramsPerLiter: number; contactTimeDays: number }[];
    saltSelections: { ionName: string; saltName: string }[];
  };
}

export interface RecipeCalculation {
  volumes: {
    volumeIntoFermenterL: number;
    postBoilVolumeL: number;
    boilOffL: number;
    preBoilVolumeL: number;
    preBoilOgPlato: number;
  };
  mashMaltBill: {
    totalAmountKg: number;
    items: { name: string; percentage: number; amountKg: number }[];
  };
  boilHops: { name: string; ibuPercentage: number; boilTimeMin: number; amountG: number }[];
  dryHops: { name: string; gramsPerLiter: number; contactTimeDays: number; amountG: number }[];
  totalWaterL: number;
  saltAdditions: { ionName: string; saltName: string; amountG: number }[];
}

export interface BrewSessionSummary {
  id: string;
  recipeId: string;
  recipeVersionNumber: number;
  brewedAt: string;
}

export interface TastingNoteRequest {
  finalGravityPlato: number | null;
  ph: number | null;
  aroma: string | null;
  flavour: string | null;
  colourAndAppearance: string | null;
  nextRecipeChanges: string | null;
}

export interface TastingNote extends TastingNoteRequest {
  id: string;
  brewSessionId: string;
  createdAt: string;
  updatedAt: string;
}

@Injectable({ providedIn: 'root' })
export class BrewAppApi {
  private readonly http = inject(HttpClient);

  getAntiforgeryToken(): Observable<{ requestToken: string }> {
    return this.http.get<{ requestToken: string }>('/bff/antiforgery');
  }

  getAuthenticationStatus(): Observable<{ authenticated: boolean }> {
    return this.http.get<{ authenticated: boolean }>('/bff/auth/status');
  }

  register(request: { name: string; email: string; password: string }): Observable<void> {
    return this.withAntiforgeryToken((headers) =>
      this.http.post<void>('/bff/auth/register', request, { headers }),
    );
  }

  login(request: { email: string; password: string }): Observable<void> {
    return this.withAntiforgeryToken((headers) =>
      this.http.post<void>('/bff/auth/login', request, { headers }),
    );
  }

  logout(): Observable<void> {
    return this.withAntiforgeryToken((headers) =>
      this.http.post<void>('/bff/auth/logout', {}, { headers }),
    );
  }

  getRecipes(): Observable<RecipeSummary[]> {
    return this.http.get<RecipeSummary[]>('/bff/recipes');
  }

  getRecipeVersion(recipeId: string, version: number): Observable<RecipeVersion> {
    return this.http.get<RecipeVersion>(`/bff/recipes/${recipeId}/versions/${version}`);
  }

  calculateRecipe(recipe: RecipeVersion['recipe']): Observable<RecipeCalculation> {
    return this.withAntiforgeryToken((headers) =>
      this.http.post<RecipeCalculation>('/bff/recipe-calculations', { recipe }, { headers }),
    );
  }

  createBrewSession(request: CreateBrewSessionRequest): Observable<unknown> {
    return this.withAntiforgeryToken((headers) =>
      this.http.post('/bff/brew-sessions', request, { headers }),
    );
  }

  getBrewSessions(): Observable<BrewSessionSummary[]> {
    return this.http.get<BrewSessionSummary[]>('/bff/brew-sessions');
  }

  getTastingNote(brewSessionId: string): Observable<TastingNote> {
    return this.http.get<TastingNote>(`/bff/brew-sessions/${brewSessionId}/tasting-note`);
  }

  createTastingNote(brewSessionId: string, request: TastingNoteRequest): Observable<TastingNote> {
    return this.withAntiforgeryToken((headers) =>
      this.http.post<TastingNote>(
        `/bff/brew-sessions/${brewSessionId}/tasting-note`,
        request,
        { headers },
      ),
    );
  }

  updateTastingNote(brewSessionId: string, request: TastingNoteRequest): Observable<TastingNote> {
    return this.withAntiforgeryToken((headers) =>
      this.http.put<TastingNote>(
        `/bff/brew-sessions/${brewSessionId}/tasting-note`,
        request,
        { headers },
      ),
    );
  }

  private withAntiforgeryToken<T>(send: (headers: HttpHeaders) => Observable<T>): Observable<T> {
    return this.http.get<{ requestToken: string }>('/bff/antiforgery').pipe(
      switchMap(({ requestToken }) =>
        send(new HttpHeaders({ 'X-XSRF-TOKEN': requestToken })),
      ),
    );
  }
}
