# Architecture & Technical Decisions

This document captures the system boundaries, data flow, AI grounding pipeline, real-time messaging design, and key engineering tradeoffs behind **What the Fork** (ASP.NET Core 8.0 MVC).

---

## 1. Migration Context & Constraints

**What the Fork (Part 3)** evolved out of an earlier **ASP.NET Web Forms** restaurant review assignment in Temple University's **CIS 3342** course (Fall 2026). Four real-world constraints shaped the design:

| Constraint | Why It Mattered | Engineering Approach |
| :--- | :--- | :--- |
| **Shared Legacy SQL Server Schema** | Existing tables and rows from earlier project phases (including some unencrypted records) lived on the course SQL Server instance. | Preserved compatibility with the 41 `TP_*` stored procedures via `Microsoft.Data.SqlClient`, and added a graceful legacy-plaintext fallback inside `EncryptionHelper.Decrypt` during the migration to AES-256. |
| **Course-Mandated Stored Procedures & Two-Tier API** | Data mutations had to stay parameterized inside SQL Server, while reviews needed to be exposed and consumed as a standalone Web API. | Kept SQL encapsulated in 7 DB wrapper classes + `DBConnect`, built `ReviewsApiController` (`/api/Reviews`) with 8 JSON/form endpoints, and consumed it from MVC controllers via `ReviewApiClient`. |
| **IIS Virtual Directory Hosting** | The published app runs under a nested sub-path (not `/`), which breaks root-relative `/Chat/Send` or `/chatHub` fetches. | Emitted `<input id="siteBase" type="hidden" value="@Url.Content("~/")" />` in `_Layout.cshtml` so `chat.js`, SignalR hub builders, and rewritten restaurant links resolve relative to the deployment root. `ReviewApiClient` similarly constructs URLs from `Request.Scheme + Request.Host + Request.PathBase`. |
| **Free-Tier External APIs & Unreliable SMTP** | Geoapify enforces rate/credit limits, Anthropic responses cost tokens, and university SMTP may reject or time out outside campus networks. | Cached geocoded coordinates in SQL Server with a `220 ms` throttle, capped Claude replies at `2048` tokens, and wrapped all SMTP sends in non-fatal handlers so reservations always save first. |

---

## 2. AI Recommendation Pipeline (`Microsoft.Extensions.AI` + Anthropic)

Instead of passing a giant restaurant dump into a prompt or letting the LLM invent venues, **What the Fork** uses **server-side tool calling** via `Microsoft.Extensions.AI` (`IChatClient`) wrapped with `.UseFunctionInvocation()`:

```mermaid
sequenceDiagram
    participant U as Browser (chat.js)
    participant H as SignalR (/chatHub)
    participant C as ChatController
    participant S as ChatService (IChatClient)
    participant A as Anthropic API (Claude)
    participant T as RecommandationTools
    participant DB as SQL Server

    U->>C: POST Chat/Send (message, filters, connectionId)
    C->>C: Verify SessionUser & load ChatHistory (max 40)
    C->>S: StreamReplyAsync(messages, userID, firstName, filters)
    S->>A: Send prompt + 4 AIFunction tool schemas
    A-->>S: Tool call: GetUserReviews() / GetUserSearchHistory()
    S->>T: Execute with server-bound userID
    T->>DB: TP_GetReviewsByReviewer / TP_GetRecentSearches
    DB-->>T: User rows
    A-->>S: Tool call: GetSearchOptions() -> SearchRestaurants(...)
    S->>T: Execute search (capped at 10 rows)
    T->>DB: Restaurant search stored procedure
    DB-->>T: Matching rows formatted with (#RestaurantID)
    loop Token chunks (when connectionId present)
        A-->>S: ChatResponseUpdate
        S-->>C: yield update.Text
        C->>H: SendAsync("ReceivePiece", text)
        H-->>U: Append textContent (60 ms pacing)
    end
    C->>C: Trim history (<=40, starts with User) & save to Session
    C-->>U: JSON { reply: finalText }
    U->>U: escapeHtml() then replace (#ID) with /Restaurant/Profile/ID link
```

### Key Design Details
- **Server-Bound Identity:** `ChatService.BuildOptions` instantiates `new RecommandationTools(userID)` using the authenticated `SessionUser.UserID`. The model's exposed tool schemas (`GetUserReviews()`, `GetUserSearchHistory()`) take **no user ID parameter**, eliminating prompt-injection cross-user data reads at the interface boundary.
- **Session Turn-Order Invariant:** `ChatHistory.Save` caps stored messages at `40` and removes leading items until the first entry has `Role == ChatRole.User`. Because Anthropic requires conversations to begin with a user turn (and not an orphaned `tool_result` or `assistant` message after truncation), this prevents API 400 errors on long chats.
- **XSS-Safe Inline Linking:** The prompt asks for plain text with `(#ID)` tags (e.g., `Zahav (#12)`). While streaming, `chat.js` renders chunks via `textContent`. When the final response arrives, `linkRestaurants()` runs `escapeHtml()` first and only then substitutes the strict numeric regex `/\(#(\d+)\)/g` with an anchor tag to `Restaurant/Profile/$1`.
- **Graceful Streaming Fallback:** If SignalR fails to connect (`connection.connectionId` is empty), `ChatController.Send` switches transparently from `StreamReplyAsync` to `GetReplyAsync` and delivers the complete reply in the POST JSON response.

---

## 3. Real-Time Reservation Lifecycle (`RestaurantHub`)

```mermaid
stateDiagram-v2
    [*] --> Pending: Diner submits MakeReservation
    Pending --> Pending: Rep edits details (EditReservation)
    Pending --> Confirmed: Rep confirms (ConfirmReservation)
    Confirmed --> Confirmed: Rep edits details (EditReservation)
    Pending --> Cancelled: Rep cancels (DeleteReservation)
    Confirmed --> Cancelled: Rep cancels (DeleteReservation)
    Cancelled --> [*]
```

Every state transition performs three ordered actions:
1. **Persist** the change via a parameterized SQL Server stored procedure (`TP_AddReservation`, `TP_ConfirmReservation`, `TP_UpdateReservation`, `TP_DeleteReservation`).
2. **Broadcast** `ReservationUpdate` (`New`, `Confirmed`, `Changed`, `Deleted`) to `RestaurantHub.GroupName(restaurantID)` (`restaurant-{id}`). Representatives join their group through `POST Reservation/JoinLiveUpdates`, which calls `LoadRepRestaurant()` server-side to prevent unauthorized clients from subscribing to another restaurant's stream.
3. **Notify** via HTML-encoded SMTP email (`ReservationEmail`). If SMTP fails, the UI displays an advisory note (including the diner's phone number for reps) without rolling back or hiding the saved booking.

---

## 4. Reviews REST API Contract

`ReviewsApiController` (`/api/Reviews`) exposes 8 endpoints returning JSON. Both `POST` and `PUT` accept either `application/json` or `application/x-www-form-urlencoded` (`/Form`), satisfying both API clients and standard HTML-form-style consumers.

- **Shared Validation:** All writes pass through `ReviewValidator.CheckReview` (checking 1–5 ratings for Food, Service, Atmosphere, and Price, valid visit date/time, and required title/text).
- **Ownership Scoping:** Single-review reads (`GET {id}/{reviewerID}`) and deletes (`DELETE {id}/{reviewerID}`) require the matching `reviewerID` and pass it directly to the stored procedure.
- **Self-Consuming MVC Layer:** `ReviewApiClient` dynamically resolves `{Scheme}://{Host}{PathBase}/api/reviews/` from the incoming `HttpRequest` so `ReviewController`, `RestaurantController`, and `DashboardController` route through the same API contract whether running on `localhost` or under an IIS virtual directory.
- **Verification:** The 8 endpoints were verified against a 10-step Requestly API collection covering listing, JSON/form creation, JSON/form updates, invalid-payload rejection (`false`), cross-reviewer delete rejection (`false`), and cleanup deletion.

---

## 5. Geospatial Pipeline (Geoapify)

`GeoapifyClient` and `MapHelper` encapsulate all location features:
1. **Lazy Geocoding with SQL Cache:** When a restaurant profile renders, `MapHelper.GetRestaurantLocation` returns stored `Latitude`/`Longitude` if present. On a cache miss, it queries `https://api.geoapify.com/v1/geocode/search` (filtered to `countrycode:us`, `limit=1`), persists the coordinates via `MapDB.SaveLocation`, and sleeps `220 ms` to avoid bursting past free-tier RPS limits. Editing an address in `ManageRestaurant` refreshes the cached coordinates automatically.
2. **Server-Side Static Map Proxy:** `GetMapImage` fetches a Retina-scaled (`scaleFactor=2`) `osm-bright` JPEG from `https://maps.geoapify.com/v1/staticmap` on the server and converts it to a `data:image/jpeg;base64,...` URI. The Geoapify API key never leaves the server.
3. **Travel Time & Distance:** `GetTravelTimes` calls `/v1/routematrix` for multi-target travel distances (miles) and durations (minutes), paired with a deterministic Haversine formula (`GetStraightMiles`) when straight-line fallback is needed.

---

## 6. Security Model & Database Summary

- **Database Schema:** Built on 16 SQL Server tables (12 core relational tables — `TP_UserAccount`, `TP_Reviewer`, `TP_Restaurants`, `TP_Cuisines`, `TP_RestaurantHours`, `TP_RestaurantPhoto`, `TP_RestaurantSocialLink`, `TP_SocialMediaPlatform`, `TP_Review`, `TP_Reservation`, `TP_SavedSearch`, `TP_SearchLog` — plus 4 serialization tables `TP_Ser*`) accessed through **41 stored procedures** (`TP_*`).
- **Passwords & Security Questions:** Hashed with `BCrypt.Net.BCrypt.HashPassword` (salted adaptive hashing). Security answers are normalized via `SecurityQuestionChecks.CleanResponse` before hashing and comparison; registration enforces **3 distinct questions**.
- **Symmetric Encryption at Rest & in Cookies:** `EncryptionHelper` uses AES-256 (`Aes.Create()`) with a fresh random 16-byte IV prepended to every ciphertext payload before Base64 encoding. Used for `TP_UserAccount.Email` and the optional 60-day `WTF_LoginID` cookie.
- **Email Verification:** New accounts receive a generated verification token emailed to `/api/Verification/{id}/{code}`. Login blocks unverified accounts and offers a resend endpoint that returns a uniform message regardless of whether the account exists (mitigating username enumeration).

---

## 7. Known Gaps & Production-Hardening Roadmap

Because this repository originated as a time-boxed semester capstone, several concrete improvements are intentionally tracked for a production-grade release:

1. **Configuration & DI Refactor:** Move `DBConnect`, `EncryptionHelper`, `GeoapifyClient`, and the email helpers onto ASP.NET Core dependency injection (`IConfiguration` / `IOptions<T>`) instead of constructing `ConfigurationBuilder` directly.
2. **API Authentication & `IHttpClientFactory`:** Protect mutating `/api/Reviews` endpoints with authenticated session/JWT middleware and derive `reviewerID` from the verified principal; replace `new HttpClient()` instances in `ReviewApiClient` and `GeoapifyClient` with injected, pooled `HttpClient` instances (and async/await instead of `.Result`).
3. **Complete Password-Reset Flow & Cookie Flags:** Replace legacy `EncryptionHelper.Decrypt` plaintext pass-through once all rows are encrypted, add `HttpOnly` / `Secure` / `SameSite` flags to `WTF_LoginID`, and implement time-limited, emailed password-reset tokens (the sanitized `GetPasswordController` already blocks displaying BCrypt hashes).
4. **Wire Remaining `mel` Branch Features & Review Responses:** Implement a dedicated `Review/RestaurantReviews` response action, and finish merging the client-side SignalR reservation script (`liveReservation.js`), diner-to-restaurant reservation chat, and nearby map search (`MapController`) from the development branch.
5. **Versioned SQL Migrations & Automated Tests:** Add sanitized `01_Tables.sql` / `02_Procedures.sql` scripts, replace `SmtpClient` with a transactional email SDK (or `MailKit`), and add xUnit tests + a GitHub Actions `dotnet build && dotnet test` workflow.
