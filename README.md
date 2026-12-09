A recipe has the following parts:

name: Denny Conn imperial porter
version: 1 # Assigned automatically when the draft is frozen
batch_size_l: 9.2 # Target volume into the fermenter
boil_time_min: 120
target_og_plato: 20.5
target_ibu: 35

mash_fermentables:
  - name: Best a-xl
    percent: 62
  - name: Brunmalt
    percent: 9
  - name: Munich I
    percent: 14
  - name: Simpson T50
    percent: 3
  - name: Crisp 240
    percent: 5.5
  - name: Low color chocolate malt
    percent: 7

fermentor_fermentables:
 
boil_hops:
  - name: Magnum
    percent: 85
    boil_time_min: 60

  - name: Styrian golding
    percent: 15
    boil_time_min: 15

ions:
  - name: Chloride
    salt_name: Calcium chloride
    amount_mg_per_l: 60.0
  - name: Sulfate
    salt_name: Calcium sulfate
    amount_mg_per_l: 50.0

comments:
  - ""

Platform requirement: The application must run on Linux (Ubuntu).
Development environment: Use a Docker Dev Container so the .NET SDK and development tools do not need to be installed on each host machine.
Architecture requirement: Keep calculation logic in small, single-purpose classes with clear interfaces; the application entry point and controllers should only orchestrate.
Testing requirement: Core calculation logic and business rules must have unit tests.
Recipe validation: Malt percentages must sum to exactly 100%; the Denny Conn example currently totals 100.5% and must be corrected before it is valid.
Initial calculation behavior: `batch_size_l` is the target volume into the fermenter. The volume calculator adds trub loss and boil-off to work back to pre-boil volume and gravity. The malt calculator iterates until grain absorption is accounted for and the total malt amount changes by no more than 0.1 kg. It interprets percentages as shares of total grain weight, uses catalog extract potentials and a mash-efficiency estimate supplied from outside the calculator, and currently uses 0.8 L/kg grain absorption from the existing Python calculation. The water-volume calculation assumes all water is added at the start and adds grain absorption to pre-boil volume. Boil-hop percentages divide the target IBU and must sum to 100%; the calculator uses Tinseth utilization, hop alpha-acid data, wort gravity and boil time to calculate addition weights. Dry hops are calculated separately as g/L multiplied by the target volume into the fermenter. Salt additions use source and target water profiles. Only calcium chloride and calcium sulfate are supported; each ion target is calculated independently, without optimizing cross-ion effects of combined salts.
Recipe versioning: Drafts are editable. Explicitly freezing a draft assigns the next sequential integer version (1, 2, ...); frozen versions are immutable. Freezing does not require a brew. Later edits create a new draft, and each brew session references a frozen version.
Brew history: A committed recipe version can have multiple brew sessions, each with its own measurements. Multiple tasting notes can be recorded for a brew session; the session links them to the recipe version used.

UC1: Add new recipe:
A. Create recipe: with own system and adding all parts in a recipe, see above

UC2: Add mash profile, used by recipe:
A. Add temp and time per step


UC3: When creating a recipe, select mash profile

UC4: Create a system profile:
    min_mash_volume_l: float = 10.0       # praktisk minsta vätskemängd i kärlet
    max_grain_per_mash_kg: float = 2,6    # max malt i kort maltpipa
    boil_off_l_per_hour: float = 3.0      # kokförlust per timme
    trub_loss_l: float = 1.2              # kon + humle + dödutrymme
    mash_efficiency: float = 0.8
    boiler_diameter_mm: float = 348          # diameter på kokkärl
    system_weight_kg: float = 15.0                # vikt på systemet (kg), används för att beräkna energibehov


UC5: When ceating a recipe, select system profile

UC6: When viewing/editing a recipe, view resulting malt bill and hops, water, salts

UC7: Add own water profile
A. Add sulfat ions, ppm
B. Add chloride ions, ppm

UC8: When creating a new recipe, select a target water profile
A. Add sulfat ions, ppm
B. Add chloride ions, ppm

UC9: Add a SHBF style guide:

UC10: When viewing editing a recipe, compare parameters with a selected style

UC11: Calculate mash efficiency
A. Get malt bill adjusted with mash efficiency based on previous brews recepie + system -> malt bill [g] mash and fermentor, hops [g], water [l], salts [g]

UC12: User account:
A. Create an account with name, email and password
B. Log in with email and password

Brewday view:

The brewday view guides the brewer through one brew using a frozen recipe version:

1. Select the frozen recipe version and open a temporary brew log.
2. Fill the mash water; show the required volume. Add the calculated salts.
3. After filling the mash water, enter the initial acid amount in ml in one dedicated field. This field contains only the amount: no time, phase, or pH measurement.
4. Start heating and mash in.
5. During the mash, record each pH measurement with its pH value, elapsed minutes from mash start, and phase `mash`. Zero minutes is valid. Optionally record acid added in ml with a pH measurement when adjusting pH. If malt is replaced, allow further pH measurements and acid adjustments.
6. Remove the grains and record the measured volume in liters and original gravity in degrees Plato after mashing.
7. During the boil, pH measurements may also be recorded with phase `boil` and elapsed minutes from boil start. Zero minutes is valid. Acid added for an adjustment may be recorded with its pH measurement.
8. Show the planned hop additions for each stage, including hop name and amount. Do not record actual additions. If the brewer manually changes boil time or hop additions, the program does not calculate or track those changes.
9. At the end of the boil, record the measured volume in liters and original gravity in degrees Plato.
10. Provide one free-text comment field for notes such as manual boil-time or hop changes and other deviations.
11. Calculate the total acid added as the initial acid amount plus the acid amounts recorded with pH measurements.
12. Show checklist checkboxes as temporary visual reminders only; do not save their state.
13. Keep all brew-log data temporary until the brewer selects "Bryggning klar". Then save the measurements and comment together as one brew session. If the view is left without selecting it, discard all unsaved brew-log data.

Brewday measurements are separate from later tasting notes.


Tasting view:
UC40: Select a recipe and add tasing notes for future adjustments 
A1. Save colour and appearance notes
A2. Save aroma notes
A3. Save tasting notes
A4. Save notes for changes to next batch

Tasting note:
A. One tasting note belongs to each brew session
B. Save measured final gravity in degrees Plato
C. Save free-text aroma notes
D. Save free-text flavour notes
E. Save free-text colour and appearance notes
F. Save the optional pH of the finished beer
G. Save a free-text comment with changes to make in the next recipe version
H. The tasting note can be created once and then updated and completed over time
I. Tasting never records or adds acid; acid additions belong only to brewday pH measurements

## API and persistence

The API registers named accounts at `POST /api/v1/auth/register` and uses ASP.NET Core Identity API endpoints under `/api/v1/identity` for bearer-token login. Recipe routes require authentication and only return or modify recipes owned by the signed-in user.

- `POST /api/v1/recipes` creates an editable draft.
- `GET /api/v1/recipes` and `GET /api/v1/recipes/{id}` read the user's recipes.
- `PUT /api/v1/recipes/{id}/draft` updates a draft or starts a new one after a freeze.
- `POST /api/v1/recipes/{id}/freeze` assigns the next sequential version and stores an immutable snapshot.
- `GET /api/v1/recipes/{id}/versions/{version}` reads a frozen snapshot.

Each account manages its own system and water profiles. Create profiles with `POST /api/v1/system-profiles` and `POST /api/v1/water-profiles`; both collections also support authenticated `GET` list, `GET /{id}`, and `PUT /{id}` operations. A recipe draft must reference one system profile, a source-water profile, and a target-water profile using their IDs. `POST /api/v1/recipe-calculations` is authenticated and uses those saved profiles rather than accepting inline calculation context. Profiles owned by another user cannot be used.

Each account also manages ordered mash profiles. Create them with `POST /api/v1/mash-profiles`; the collection supports authenticated `GET` list, `GET /{id}`, and `PUT /{id}` operations. A mash profile has a name and at least one step containing Celsius temperature and duration in minutes. Step names and units are not accepted; each step is stored in the supplied order. A recipe draft must reference one mash profile owned by the same account. Editing a mash profile does not change snapshots already frozen with recipe versions; later edits should be made by creating a new mash profile.

Drafts and frozen recipe snapshots store ingredient shares and recipe targets as JSONB; calculated quantities are not persisted. Each frozen version also stores a JSONB snapshot of the system, source-water, and target-water profile values used at freeze time, so later profile edits do not change historical versions. Older recipe versions without profile snapshots remain readable. The API applies EF Core migrations when it starts. In the Dev Container, run the API from `/workspaces` with `dotnet run --project src/BrewApp.Api`; `src/BrewApp.Api/BrewApp.Api.http` contains example authentication, profile, recipe, and calculation requests. Run all tests with `dotnet test BrewApp.sln`.

Brew sessions are separate from tasting notes:

- `POST /api/v1/brew-sessions` creates a session for a frozen recipe version.
- `GET /api/v1/brew-sessions` lists the current user's sessions.
- `GET /api/v1/brew-sessions/{id}` reads one owned session.
- `PUT /api/v1/brew-sessions/{id}` updates brewday measurements.

The brewday use case above describes the intended behavior. The API persists a session when `POST /api/v1/brew-sessions` is called; the client must keep the form temporary and call this endpoint only after "Bryggning klar". Each session stores the initial acid amount in ml entered after mash-water fill and one free-text brewday comment. A pH measurement contains `ph`, `phase` (`mash` or `boil`), `minutesIntoPhase` (zero is valid), and optional `acidAddedMl`. The response's `totalAcidAddedMl` is calculated from the initial amount and all pH-linked acid additions. The session also stores optional post-mash and post-boil volume in liters and measured original gravity in degrees Plato. No temperature correction is used or stored for these measurements.

One tasting note belongs to each brew session:

- `GET /api/v1/brew-sessions/{brewSessionId}/tasting-note` reads the tasting note.
- `POST /api/v1/brew-sessions/{brewSessionId}/tasting-note` creates it.
- `PUT /api/v1/brew-sessions/{brewSessionId}/tasting-note` updates it.

The tasting note stores optional final gravity in degrees Plato, optional pH for the finished beer, aroma, flavour, colour and appearance, and next-recipe changes. There is no acid or other brewday measurement in tasting. A tasting note can be updated and completed over time.

The shared ingredient catalog is seeded from the project's Python malt and hop data. It includes fermentables (extract fraction and EBC color) and hops (alpha-acid fraction and optional note). Read access is public; adding entries requires authentication:

- `GET /api/v1/ingredients/fermentables` and `GET /api/v1/ingredients/hops` list the catalog.
- `POST /api/v1/ingredients/fermentables` and `POST /api/v1/ingredients/hops` add shared entries; duplicate names are rejected.
- Recipe previews and saved drafts use the database catalog rather than client-supplied ingredient properties.

Identity data-protection keys are container-local in development, so rebuilding the container invalidates issued tokens. A production deployment must persist and protect these keys.

## Frontend and BFF

The Angular application is in `src/BrewApp.Web`; the ASP.NET Core BFF is in `src/BrewApp.Bff`. The browser communicates only with the BFF. The BFF keeps API access and refresh tokens in its server-side ticket store and sends the browser an HttpOnly authentication cookie. Mutating BFF requests require an antiforgery token. Brewday fields and checklist state live only in Angular memory; the BFF receives a brew-session request only after the brewer selects "Bryggning klar". The Provning view lists saved brew sessions and creates or updates the tasting note attached to the selected session.

The Dev Container installs Node.js 22 alongside the .NET SDK. Rebuild the Dev Container after pulling the configuration change. Then run the application in separate terminals:

1. `dotnet run --project src/BrewApp.Api --launch-profile http` (API at `http://localhost:5077`).
2. `dotnet run --project src/BrewApp.Bff --launch-profile http` (BFF at `http://localhost:5002`).
3. `cd src/BrewApp.Web && npm ci && npm start` (Angular at `http://localhost:4200`; `/bff` calls are proxied to the BFF).

Run the frontend unit tests with `cd src/BrewApp.Web && npm test -- --watch=false`. Run BFF and API tests with `dotnet test BrewApp.sln`.

The BFF currently uses an in-memory distributed cache for its server-side authentication tickets, appropriate only for local development and a single application instance. It refuses to start outside Development/Testing until a secured production cache is configured. A production deployment also requires HTTPS and persistent protected ASP.NET Core Data Protection keys.



