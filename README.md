
# Recommendation match score

The recommendation API returns a deterministic 0–100 match percentage. It scores only preferences extracted from the query, then divides the weighted score by the total weight of the preferences that were present:

| Preference | Weight | Score |
|---|---:|---|
| Mood | 40 | 100 when the game has that mood, otherwise 0 |
| Budget | 25 | `round(100 × (budget − price) / budget)` to the nearest integer, clamped to 0–100; for a zero budget, free games score 100 and others 0 |
| Player count | 15 | 100 when the game supports the requested number, otherwise 0 |
| Experience | 20 | `max(0, 100 − 50 × abs(game difficulty − target difficulty))`; beginner, intermediate, and experienced map to difficulty 1, 2, and 3 |

The budget and player-count filters are hard constraints; mood and experience are scored preferences. If no scorable preference was extracted, the match score is a neutral 50. Results are ordered by score descending, with title and ID as stable tie-breakers. `backend/Gamify.Api.Tests/RecommendationScoringTests.cs` verifies the weighted formula and its neutral and mismatch cases.

Users can save a generated playlist with a trimmed, required name of up to 100 characters. Saved playlists are private to their owner and keep a snapshot of the game details and match explanations. The authenticated `/api/saved-playlists` endpoints list, create, open, rename, and delete playlists; the profile page provides the corresponding actions.

Games can be removed from an opened saved playlist in the profile. Removal is confirmed, saved to that playlist's snapshot, and does not change games returned by future recommendation searches.

Administrators can manage accounts at `/admin/users`. To grant administrator access, first verify the account out of band, then set its role directly in the database with `UPDATE Users SET Role = 'Administrator' WHERE Id = <trusted-user-id>;` and have the user sign in again. Public registration never grants an administrator role. Account deletion removes the user's related data and sessions in one transaction and records an audit entry containing only administrator ID, account ID, and timestamp. Existing accounts receive the migration date as their registration date because the previous schema did not store that value.

Groups are created and managed from **My Profile**. The creator is automatically included, and each group can contain up to five registered users. Add members by searching their name or email; their saved platforms, PC level, birth date, budget, and experience preferences are used directly, with no manually entered member profiles. Group searches use the intersection of members' platforms, the strictest age rating, the lowest applicable PC level, and every member's saved budget and experience constraints. The search page lets users select one of their saved groups.

## Local AI recommendations from PlayStation history

Install [Ollama](https://ollama.com/download), start it on the API machine, and run `ollama pull qwen3.5:4b`. The API connects to the local service at `127.0.0.1:11434`. In Gamify, open **PSN rekomendacijos**, enter your PSN Online ID exactly as it appears on your profile, and choose **Gauti rekomendacijas**.

Gamify reads up to five games by last-played date from the public [PS Playtime](https://psplaytime.com/) results page. The lookup needs internet access and publicly visible gaming history. The only profile information sent to PS Playtime is the Online ID. Successful lookups are cached for five minutes. Qwen runs locally, infers what play styles and modes are relevant from those games, and ranks up to four similar titles in the bundled PlayStation catalog. Each recommendation names the played game it is based on.

## Local demo registration

The local `http` launch profile enables `Demo__LocalAdminRegistration` for development on a trusted machine. In the Vite development app, click the controller next to **Registracija** five times to create a new administrator. Click the crown to cancel. The gesture is a UI shortcut. Anyone with local access can use this feature repeatedly. Set the flag to `false` on shared machines and never forward the demo ports. Production rejects demo registration.

## Administrator statistics

Apply the migrations with `dotnet ef database update --project backend/Gamify.Api`. Administrators can open `/admin/statistics` to view the last 15 minutes, hour, day or week. The dashboard refreshes every 60 seconds and on demand. HTTP totals cover API and public playlist requests, excluding preflight and statistics requests. HTTP errors include 4xx, 5xx and exceptions. AI statistics count individual Ollama and OpenAI calls, including failed attempts in the average duration. SQLite stores counts and summed durations per second and source. Hourly cleanup removes data older than seven days. The local PSN catalog sync builds the search index from the bundled catalog at API startup.
