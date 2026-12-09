# BrewApp Web

The Angular frontend talks to the ASP.NET Core BFF only; API bearer tokens are never stored in the browser. The BFF and API must be running before signing in.

From this directory:

```bash
npm ci
npm start
npm test -- --watch=false
npm run build
```

The development server listens on port 4200 and proxies `/bff` requests to `http://localhost:5002`. Brewday form data and checklist state stay in memory and are discarded when the brew is abandoned or the page is left. The client posts a brew session only when "Bryggning klar" is selected. The Provning view lists saved brew sessions and lets the brewer create or update one tasting note per session.
