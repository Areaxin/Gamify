# Automatinis testavimas (2.10.3)

## Paleidimas

| Testų rinkinys | Įrankis | Komanda (iš projekto šakninio katalogo) |
|---|---|---|
| Serverio vienetų ir integraciniai testai | xUnit, WebApplicationFactory, SQLite | `dotnet test` |
| Kliento komponentų testai | Vitest, React Testing Library | `cd frontend` → `npm install` → `npm test` |
| E2E (TC-001, TC-015) | Playwright | `cd frontend` → `npx playwright install` → `npm run test:e2e` |
| Našumo (TC-016) | k6 | paleidus API: `k6 run tests/performance/tc016-rekomendacijos.js` |

E2E testams reikia sukurtos duomenų bazės (`dotnet ef database update --project backend/Gamify.Api`). Playwright pats paleidžia API ir kliento serverius. TC-016 kreipiasi į tikrą OpenAI API, todėl `backend/Gamify.Api/.env` turi būti nurodytas raktas ir modelis.

Serverio testai DI ir parduotuvių paslaugas imituoja (`Infrastructure/FakeOpenAiHandler.cs`, `Infrastructure/FakeStoreHandler.cs`), todėl tikras OpenAI raktas jiems nereikalingas.

## Testavimo atvejų ir testų atitikmenys

| TC | Serverio testai (`backend/Gamify.Api.Tests/TestavimoAtvejai`) | Kliento testai (`frontend/tests`) |
|---|---|---|
| TC-001 | – | `e2e/tc001-suderinamumas.spec.js` (Chromium, Firefox, WebKit) |
| TC-002 | `TC002_DuomenuBaze.cs` | – |
| TC-003 | neįgyvendinta sistemoje (nėra HTTPS peradresavimo) | – |
| TC-004 | `TC004_RestJson.cs` | `unit/api.test.js` |
| TC-005 | `TC005_DotNetVersija.cs` | – |
| TC-006 | – | `unit/project.test.js` |
| TC-007 | `TC007_Swagger.cs` | – |
| TC-008, TC-009, TC-010 | `TC008_TC009_TC010_DiKomponentas.cs` | – |
| TC-011 | `TC011_DuomenuIssaugojimas.cs` | – |
| TC-012, TC-027, TC-034 | `TC012_TC027_TC034_IsoriniuPaslauguKlaidos.cs` | `unit/api.test.js`, `unit/Recommendations.test.jsx` |
| TC-013 | `TC013_IvestiesTikrinimas.cs` | `unit/AuthForm.test.jsx`, `unit/Profile.test.jsx`, `unit/api.test.js` |
| TC-014 | `TC014_NeautorizuotaPrieiga.cs` | `unit/App.test.jsx`, `unit/Recommendations.test.jsx` |
| TC-015 | – | `e2e/tc015-puslapio-greitis.spec.js` |
| TC-016 | – | `tests/performance/tc016-rekomendacijos.js` (k6) |
| TC-017, TC-018, TC-020 | `TC017_TC018_TC020_Architektura.cs` | – |
| TC-019, TC-023, TC-025, TC-026 | `TC019_TC023_TC025_TC026_KodoPerziura.cs` | `unit/project.test.js` (TC-023, TC-025) |
| TC-021 | `TC021_Autentifikavimas.cs` | `unit/AuthForm.test.jsx` |
| TC-022 | `TC022_Vaidmenys.cs` | `unit/App.test.jsx` |
| TC-024, TC-045 | `TC024_TC045_AsmensDuomenysIrTrinimas.cs` | `unit/AdminUsers.test.jsx` (TC-045) |
| TC-028 | `TC028_RegistracijaPrisijungimasAtsijungimas.cs` | `unit/AuthForm.test.jsx`, `unit/App.test.jsx` |
| TC-029 | `TC029_ProfilioRedagavimas.cs` | `unit/Profile.test.jsx` |
| TC-030 | `TC030_PlatformosIrKompiuteris.cs` | `unit/Profile.test.jsx` |
| TC-031 | `TC031_AmziausApribojimai.cs` | `unit/Profile.test.jsx` |
| TC-032, TC-033 | `TC032_TC033_LaisvosFormosUzklausa.cs` | `unit/Recommendations.test.jsx` |
| TC-035 | `TC035_PaieskuIstorija.cs` | `unit/QueryHistory.test.jsx` |
| TC-036, TC-043 | `TC036_TC043_ZaidimuKorteles.cs` | `unit/Recommendations.test.jsx` |
| TC-037, TC-038 | `TC037_TC038_IssaugotiSarasai.cs` | `unit/SavedPlaylists.test.jsx`, `unit/Recommendations.test.jsx` |
| TC-039 | `TC039_ParduotuviuNuorodos.cs` | `unit/storeLinks.test.js`, `unit/Recommendations.test.jsx` |
| TC-040, TC-041 | `TC040_TC041_FiltraiIrGrupe.cs` | `unit/SearchFilters.test.js`, `unit/Recommendations.test.jsx` |
| TC-042, TC-044, TC-046, TC-047, TC-048 | neįgyvendinta sistemoje | – |

Kiekvieno testo pavadinimas (xUnit `DisplayName`, Vitest `it`) prasideda TC numeriu, todėl VS Code testų skydelyje juos galima filtruoti pagal „TC-0xx“.
