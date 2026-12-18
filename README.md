# What the Fork

> Full-stack **ASP.NET Core 8.0 MVC** restaurant discovery, multi-dimensional review, and table reservation platform — featuring a **RESTful Reviews Web API**, **SignalR real-time streaming & reservation notifications**, **server-side proxied Geoapify maps**, and a **tool-calling Claude AI recommendation assistant** built with `Microsoft.Extensions.AI`.

[![CI](https://img.shields.io/badge/CI-GitHub%20Actions-2088FF?logo=githubactions&logoColor=white)](.github/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-8.0%20MVC-512BD4?logo=dotnet&logoColor=white)](WhatTheForkMVC/WhatTheForkMVC.csproj)
[![C#](https://img.shields.io/badge/C%23-12-239120?logo=csharp&logoColor=white)](#repository-layout)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-Stored%20Procs-CC2927?logo=microsoftsqlserver&logoColor=white)](docs/ARCHITECTURE.md)
[![SignalR](https://img.shields.io/badge/Realtime-SignalR-512BD4?logo=dotnet&logoColor=white)](#key-engineering-highlights)
[![Claude AI](https://img.shields.io/badge/AI-Anthropic%20%2B%20M.E.AI-191919?logo=anthropic&logoColor=white)](#where-ai-is-used)
[![Geoapify](https://img.shields.io/badge/Maps-Geoapify-2E7D32)](#key-engineering-highlights)
[![License: MIT](https://img.shields.io/badge/License-MIT-A41E35.svg)](LICENSE)

![What the Fork search interface](docs/assets/what-the-fork-screenshot.png)

---

## Why This Exists

Built as the final capstone (**Part 3**) for **CIS 3342 — Server-Side Web Application Development** at Temple University (Fall 2026), **What the Fork** migrated an earlier two-tier ASP.NET Web Forms restaurant app into a modern, full-stack **ASP.NET Core 8.0 MVC** application.

Rather than stopping at basic CRUD, the platform brings together three distinct user journeys — **anonymous visitors**, **verified reviewers**, and **restaurant representatives** — with an internal REST API, real-time WebSocket updates, cached geospatial services, and an AI concierge strictly grounded in the application's own SQL Server database.

### Core Design Principles

1. **Role-Tailored Workflows:** Visitors can browse and book without an account; reviewers get a 4-dimension rating workspace, saved-search replay, and personalized AI recommendations; representatives manage listings, hours, photos, and live reservation queues.
2. **Strict AI Grounding:** The recommendation assistant can only suggest restaurants returned by live SQL Server tool calls, appends `(#ID)` references for click-through verification, and is scoped to the authenticated user's session ID on the server.
3. **Graceful Degradation:** SignalR token streaming falls back to a standard JSON POST if WebSockets are unavailable; Geoapify routing falls back to Haversine straight-line distance; reservation emails fail non-fatally so bookings are never lost when SMTP is unreachable.
4. **Parameterized Data Access & Defense in Depth:** Core database operations run through **41 SQL Server stored procedures** (`TP_*`), passwords and normalized security answers are hashed with **BCrypt**, and user emails plus "Remember Me" cookies are encrypted with **AES-256** using per-record random IVs.

---

## System Architecture

```mermaid
flowchart LR
    subgraph Client["Browser (Razor Views + Bootstrap 5 Dark)"]
        UI["MVC Pages\n(Search, Profile, Dashboard,\nReviews, Reservations)"]
        ChatJS["chat.js + SignalR\n(Streaming & XSS-Safe Links)"]
    end

    subgraph App["ASP.NET Core 8.0 MVC (WhatTheForkMVC)"]
        MVC["MVC Controllers\n(Account, Dashboard, Restaurant,\nReview, Reservation, Verification)"]
        API["ReviewsApiController\n(/api/Reviews — 8 endpoints)"]
        ApiClient["ReviewApiClient\n(Typed HttpClient wrapper)"]
        ChatCtrl["ChatController & ChatService\n(Microsoft.Extensions.AI)"]
        Tools["RecommandationTools\n(4 user-scoped C# tools)"]
        Hubs["SignalR Hubs\n(/chatHub, /restaurantHub)"]
        Sec["Security Layer\n(BCrypt + AES-256 Helper)"]
        Maps["MapHelper & GeoapifyClient\n(Lazy Cache + Proxy)"]
        Mail["SMTP Email Layer\n(Verification & Reservations)"]
    end

    subgraph Data["Persistence & External Services"]
        SQL["Microsoft SQL Server\n(41 TP_* Stored Procedures)"]
        Claude["Anthropic API\n(Claude via IChatClient)"]
        Geo["Geoapify API\n(Geocode, Route Matrix, Static Map)"]
        SMTP["SMTP Server"]
    end

    UI <--> MVC
    ChatJS <--> ChatCtrl
    Hubs -. "ReceivePiece / ReservationUpdate" .-> ChatJS
    MVC --> ApiClient --> API --> SQL
    MVC --> SQL
    MVC --> Sec
    MVC --> Maps --> Geo
    Maps --> SQL
    MVC --> Mail --> SMTP
    MVC --> Hubs
    ChatCtrl --> ChatService --> Claude
    Claude <--> Tools --> SQL
    ChatCtrl --> Hubs
```

For a deeper technical breakdown (database layer, API contract, AI tool-calling pipeline, streaming fallback, and security decisions), see [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

---

## Repository Layout

| Path | Layer | Description |
| :--- | :--- | :--- |
| `WhatTheForkMVC/Controllers/` | MVC & REST API | `AccountController`, `DashboardController`, `RestaurantController`, `ReviewController`, `ReservationController`, `ChatController`, `Verification`, and `ReviewsApiController` (`/api/Reviews`), plus account-recovery and card/upload controllers. |
| `WhatTheForkMVC/Classes/Chatbot/` | AI Assistant | `ChatService`, `RecommandationTools`, `ToolDescriptions`, `ChatPrompts`, and `ChatHistory` (session-backed 40-message history with turn-order trimming). |
| `WhatTheForkMVC/Classes/Maps/` | Geospatial | `GeoapifyClient`, `MapHelper`, `GeoLocation`, `GeoapifyResults`, and `TravelInfo`. |
| `WhatTheForkMVC/Classes/Reviews/` | API Client & Domain | `Review`, `ReviewApiClient` (JSON + form-encoded HTTP wrapper), and `ReviewValidator`. |
| `WhatTheForkMVC/Classes/Security/` | Cryptography | `PasswordHasher` (`BCrypt.Net-Next`) and `EncryptionHelper` (AES-256 with random 16-byte IV prepended to ciphertext). |
| `WhatTheForkMVC/Classes/Login/` | Auth & Session | `UserAccounts`, `SessionUser`, `LoginCookie` (encrypted 60-day `WTF_LoginID`), `RegisterValidator`, and `SecurityQuestionChecks`. |
| `WhatTheForkMVC/Classes/Reservation/` | Bookings | `Reservation`, `ReservationValidator`, and `ReservationEmail` (new, confirmed, changed, cancelled HTML-encoded notices). |
| `WhatTheForkMVC/Classes/Restaurant/` | Discovery & Listings | `Restaurant`, `RestaurantFormHelper`, `RestaurantValidator`, `SearchCriteria`, and `SearchSerializer` (XML byte-array persistence). |
| `WhatTheForkMVC/Classes/Emails/` | Messaging | `Email`, `VerificationCode`, and `VerificationEmail`. |
| `WhatTheForkMVC/Database/` | Data Access | `DBConnect` (`Connection.cs`) and 7 parameterized stored-procedure wrappers (`AccountDB`, `RestaurantDB`, `ReviewDB`, `ReservationDB`, `MapDB`, `SearchDB`, `SearchLogDB`). |
| `WhatTheForkMVC/Hubs/` | Real-Time | `ChatHub` (`/chatHub`) and `RestaurantHub` (`/restaurantHub`). |
| `WhatTheForkMVC/Views/` | Razor UI | Dark-themed Bootstrap 5 views, shared `_Layout.cshtml`, `_ChatWindow.cshtml` partial, and `_ReviewList.cshtml`. |
| `WhatTheForkMVC/wwwroot/js/chat.js` | Frontend JS | SignalR client, graceful fallback, XSS-safe `(#ID)` restaurant link rewriting, and IIS sub-path (`siteBase`) support. |
| [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) | Documentation | System architecture, API contract, AI guardrails, security notes, and future improvements. |
| [`appsettings.example.json`](appsettings.example.json) | Config Template | Placeholder configuration for SQL Server, Geoapify, AES-256 key, Anthropic API, and SMTP. |

---

## Where AI Is Used

AI is scoped exclusively to the **floating restaurant recommendation assistant** (`_ChatWindow.cshtml`, available to logged-in users). It uses **`Microsoft.Extensions.AI`** (`IChatClient`) backed by the official **`Anthropic`** .NET SDK (`.UseFunctionInvocation()`, capped at `2048` output tokens) so the model calls server-side C# methods rather than guessing from training data.

| Tool / Component | What It Does | Guardrail |
| :--- | :--- | :--- |
| **`GetUserReviews`** | Reads the signed-in user's past 4-dimension reviews (food, service, atmosphere, price). | `userID` is injected in the C# constructor from `HttpContext.Session` — the model cannot supply another user's ID. |
| **`GetUserSearchHistory`** | Fetches the user's 10 most recent logged searches from `TP_SearchLog`. | Scoped strictly to the authenticated `userID`; resolves cuisine IDs to human-readable names server-side. |
| **`GetSearchOptions`** | Lists every valid cuisine ID/name and city/state present in SQL Server. | Prompt instructs the model to call this before searching so filter arguments stay valid. |
| **`SearchRestaurants`** | Executes `RestaurantDB.SearchRestraurants` with cuisine IDs, city/state, and max price. | Caps output at **10 top-rated results** formatted with `(#RestaurantID)` tags. |

**Prompt & rendering guardrails:**
- The system prompt instructs the model to recommend **only** restaurants returned by `SearchRestaurants`, return **at most 3 suggestions**, write **plain text** (no Markdown), anchor to the user's active Search page filters, and stay on-topic for restaurant recommendations.
- In `chat.js`, `escapeHtml()` runs **before** rewriting `(#(\d+))` into clickable `(<a href="...Restaurant/Profile/$1">view</a>)` links — preventing HTML injection from model output.
- A visible privacy notice in `_ChatWindow.cshtml` informs users that their reviews and searches are sent to an AI service to generate suggestions.

> **Intentionally deterministic (no AI):** Authentication, password/security-answer hashing, AES-256 encryption, multi-criteria restaurant search, saved-search XML serialization, review CRUD and validation, helpfulness voting, reservation state transitions, SMTP notifications, and Geoapify geocoding/mapping are 100% deterministic C# and SQL Server code.

---

## Key Engineering Highlights

- **Role-Adaptive Dashboards & Discovery:**
  - Three dynamic card layouts (Visitor, Reviewer, Representative) rendered from `DashboardController`.
  - Multi-cuisine, city/state, and max-price search (`$`–`$$$$`) with session persistence, **XML-serialized "Your Last Search" replay** (`TP_SavedSearch`), and automatic search logging (`TP_SearchLog`) to feed the AI concierge.
  - Full restaurant management suite for representatives: profile details, 7-day open/close/closed-day hours, social media links, and validated BLOB photo uploads (logo, cover, and gallery) stored in SQL Server with inline delete confirmation.
- **Reviews REST API (`/api/Reviews`) & Typed Client:**
  - 8 endpoints (`GET` by restaurant/user/single, `POST` JSON & form-encoded, `PUT` JSON & form-encoded, `DELETE` scoped by `reviewerID`) sharing server-side `ReviewValidator` logic (1–5 ratings across Food, Service, Atmosphere, and Price, visit date validation, and non-empty title/body).
  - Consumed directly by `ReviewController`, `RestaurantController`, and `DashboardController` via `ReviewApiClient`, plus session-gated Helpful / Not Helpful voting on profile pages.
- **Real-Time Streaming & Reservation Lifecycle:**
  - **`ChatHub` (`/chatHub`):** Streams Claude response chunks to the caller's `connectionId` (`ReceivePiece`, 60 ms pacing) while gracefully degrading to a standard JSON response when SignalR cannot connect.
  - **`RestaurantHub` (`/restaurantHub`):** Broadcasts `ReservationUpdate` events (`New`, `Confirmed`, `Changed`, `Deleted`) to restaurant-scoped groups (`restaurant-{id}`); `JoinLiveUpdates` verifies representative ownership server-side before enrolling a connection.
  - Full transactional HTML-encoded SMTP email lifecycle (`ReservationEmail`) with non-fatal error handling and fallback phone-number notices.
- **API-Key-Safe Geoapify Maps & Lazy Caching:**
  - `MapHelper` checks SQL Server for cached latitude/longitude before calling Geoapify `/v1/geocode/search`, saves newly resolved coordinates back to `MapDB`, and throttles consecutive first-time geocodes (`220 ms`) to respect free-tier rate limits.
  - `GeoapifyClient.GetMapImage` fetches `@2x` `osm-bright` static maps **server-side** and returns them as `data:image/jpeg;base64,...` URIs so the Geoapify API key never appears in client-side `<img>` URLs.
  - Includes a Geoapify Route Matrix client (`GetTravelTimes`) plus a Haversine straight-line distance calculator (`GetStraightMiles`).
- **Authentication, Encryption & IIS Sub-Path Compatibility:**
  - Registration validates uniqueness, collects **3 unique security questions**, hashes passwords and normalized answers with **BCrypt**, generates a verification code, and emails a link to `api/Verification/{id}/{code}` (with an enumeration-safe resend flow).
  - `EncryptionHelper` encrypts user emails at rest and the optional 60-day `WTF_LoginID` cookie with AES-256 and a random 16-byte prepended IV, including a fallback for legacy plaintext rows created during earlier project phases.
  - A hidden `#siteBase` input (`@Url.Content("~/")`) in `_Layout.cshtml` ensures `fetch()` calls, SignalR hub URLs, and rewritten restaurant links work reliably when deployed under an IIS virtual directory/sub-path.

---

## Reviews API Overview

| Method | Route | Body / Format | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/Reviews/Restaurant/{restaurantID}` | — | Lists all reviews for a restaurant as JSON. |
| `GET` | `/api/Reviews/User/{userID}` | — | Lists all reviews written by a user (resolved via `ReviewerID`). |
| `GET` | `/api/Reviews/{id}/{reviewerID}` | — | Retrieves a single review owned by `{reviewerID}`. |
| `POST` | `/api/Reviews` | `application/json` | Creates a validated review. Returns `true`/`false`. |
| `POST` | `/api/Reviews/Form` | `application/x-www-form-urlencoded` | Creates a validated review from form fields. |
| `PUT` | `/api/Reviews/{id}` | `application/json` | Updates an existing validated review. |
| `PUT` | `/api/Reviews/Form/{id}` | `application/x-www-form-urlencoded` | Updates an existing validated review from form fields. |
| `DELETE` | `/api/Reviews/{id}/{reviewerID}` | — | Deletes a review only if owned by `{reviewerID}`. |

---

## Quick Start (Local)

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Microsoft SQL Server (with the `TP_*` tables and 41 stored procedures provisioned)
- *(Optional)* [Anthropic API key](https://console.anthropic.com/) for the AI recommendation assistant
- *(Optional)* [Geoapify API key](https://www.geoapify.com/) for restaurant profile maps (maps are skipped cleanly when no key is set)

### Configure & Run

```bash
cd WhatTheForkMVC
cp ../appsettings.example.json appsettings.json
# Fill in your SQL Server connection string, Encryption:Key, and optional API keys
# (or store secrets via .NET User Secrets):
dotnet user-secrets set "Anthropic:ApiKey" "<your-anthropic-api-key>"
dotnet user-secrets set "Geoapify:ApiKey" "<your-geoapify-api-key>"
dotnet user-secrets set "Encryption:Key" "<base64-32-byte-key>"

dotnet restore
dotnet build
dotnet run
```

To generate a fresh Base64-encoded 32-byte AES-256 key locally:

```bash
openssl rand -base64 32
```

---

## Collaboration & My Role

**What the Fork** was built by a two-person student team for **CIS 3342** (Fall 2026). I served as **Lead Developer & Full-Stack Architect** (60 of 96 commits), leading:
- The ASP.NET Core 8.0 MVC project migration, solution plumbing, dark-theme layout, and IIS sub-path deployment fixes
- Authentication, email verification, BCrypt password/security-answer hashing, and AES-256 encryption helpers
- The role-adaptive `DashboardController`, `RestaurantController` (search, XML saved search, profile, CRUD, hours, social links, photo management), and `SearchLogDB`
- The `ReviewsApiController` REST API, `ReviewApiClient`, `ReviewController`, and Requestly API test suite
- The `ReservationController` booking/management lifecycle, transactional emails, and server-side SignalR `RestaurantHub`
- The Geoapify geocoding/caching/static-map integration (`GeoapifyClient`, `MapHelper`, `MapDB`)
- The end-to-end Claude AI recommendation assistant (`Microsoft.Extensions.AI`, `RecommandationTools`, `ChatService`, `ChatController`, `ChatHub`, `chat.js`)

A project partner contributed the account-recovery controllers/views, `ResultCard` and `ImageUpload` modules, and early SQL/serialization work.

---

## Privacy & Sanitization Note

This repository is a **sanitized, fresh-history portfolio mirror** of the CIS 3342 capstone codebase. All hardcoded SQL Server credentials/hostnames, live Geoapify API keys, AES encryption keys, university SMTP addresses, personal student emails/AccessNet IDs, Visual Studio local cache files (`.vs/`), publish profiles, and committed NuGet package folders (`packages/`) have been removed or replaced with configuration lookups backed by [`appsettings.example.json`](appsettings.example.json) and environment variables / `.NET User Secrets`.

---

## License

Released under the [MIT License](LICENSE).
