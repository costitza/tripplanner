# Trip Planner

**Trip Planner** is a collaborative web application for planning group trips. A user creates a trip, invites friends, breaks the trip down into activities with photos or videos, assigns each activity to someone, follows its progress, discusses it in comments and, with one click, gets an AI-generated summary of the whole itinerary.

The project was built for the **Web Application Development** course (*Dezvoltarea Aplicațiilor Web*, Lect. Cezara Benegui) by a two-person team working in an Agile way, with four sprints planned on Trello.

| | |
|---|---|
| **Team** | Raul Ababei (Developer 1) · Dragos Iosub (Developer 2, group 243) |
| **Stack** | ASP.NET Core 10 MVC · Entity Framework Core 10 · ASP.NET Core Identity · SQL Server 2022 (Docker) · Bootstrap 5.3 · Google Gemini API |
| **Interface language** | Romanian |
| **Planning board** | [Trello – Trip Planner](https://trello.com/b/vypOKR0g/trip-planner) |

---

## Table of contents

1. [What the application does](#what-the-application-does)
2. [User roles and permissions](#user-roles-and-permissions)
3. [Features in detail](#features-in-detail)
4. [Course requirements coverage](#course-requirements-coverage)
5. [Architecture](#architecture)
6. [Data model](#data-model)
7. [The AI component](#the-ai-component)
8. [Security](#security)
9. [Project structure](#project-structure)
10. [Getting started](#getting-started)
11. [Seed data and demo accounts](#seed-data-and-demo-accounts)
12. [Suggested demo walkthrough](#suggested-demo-walkthrough)
13. [Troubleshooting](#troubleshooting)
14. [How we worked](#how-we-worked)

---

## What the application does

Planning a trip with friends usually happens across chat groups, spreadsheets and shared notes, and nobody knows who is responsible for what. Trip Planner keeps everything in one place:

- **Trips** have a title, a destination, a description and a date range. The user who creates a trip automatically becomes its **organizer**.
- **Participants** are added by the organizer using their e-mail address. Only the organizer and the participants can see a trip.
- **Activities** are the building blocks of a trip: a hike, a dinner reservation, a museum visit. Each one has a status (*To do*, *In progress*, *Done*), a start and end time, and a mandatory media item: an uploaded image, an uploaded video, or a YouTube / Vimeo link.
- **Assignment**: every activity can be assigned to a member of the trip, who becomes responsible for it and can update its status.
- **Comments** let the group discuss each activity directly where it was planned.
- **Personal dashboard**: each user sees their upcoming trips, the activities assigned to them grouped by status, and the deadlines coming up in the next 7 days.
- **AI itinerary summary**: the organizer can ask Google Gemini for a short day-by-day report of the trip: what is done, what is still left, what is overdue and who is responsible for the next steps.
- **Administration**: an administrator can manage every user account, promote or demote administrators, lock accounts, and edit or delete any content on the platform.

---

## User roles and permissions

The application distinguishes between two **Identity roles** (`Admin`, `Member`) and two **per-trip roles** (organizer, participant), which are computed from the data rather than stored as roles.

| Action | Visitor | Member (participant) | Organizer | Admin |
|---|:-:|:-:|:-:|:-:|
| See the presentation page | ✓ | ✓ | ✓ | ✓ |
| Register / log in | ✓ | | | |
| Create a trip | | ✓ | ✓ | ✓ |
| View a trip and its activities | | ✓ | ✓ | ✓ |
| Edit / delete a trip | | | ✓ | ✓ |
| Add / remove participants | | | ✓ | ✓ |
| Create / edit / delete activities | | | ✓ | ✓ |
| Assign an activity to a member | | | ✓ | ✓ |
| Change the status of an activity | only if assigned to them | | ✓ | ✓ |
| Comment on an activity | | ✓ | ✓ | ✓ |
| Edit own comment | | ✓ | ✓ | ✓ |
| Delete a comment | own only | own only | own only | any |
| Generate the AI summary | | | ✓ | ✓ |
| Manage users (roles, lock, delete) | | | | ✓ |

New accounts receive the **Member** role on registration. The first **Admin** account is created automatically at start-up by the seed (see [Seed data](#seed-data-and-demo-accounts)).

Every rule is enforced on the server, not only by hiding buttons. A user who is not a member of a trip is sent to the *Access denied* page (403) when they open the trip by URL, and receives **404 Not Found** for its activities, comments and AI summary actions.

---

## Features in detail

### Presentation page (`Home/Index`)
A public landing page for visitors: a hero section, the platform's advantages, examples of planned trips, a "how it works" section, testimonials and calls to action. Logged-in users get shortcuts to their trips instead of the register / login buttons.

### Accounts (ASP.NET Core Identity)
- `ApplicationUser` extends `IdentityUser` with `FirstName` and `LastName`; the scaffolded **Register** page asks for both.
- The scaffolded **Manage account** pages are restyled to match the rest of the site.
- Administrators can lock an account; a locked user can no longer log in.

### Trips (`TripsController`)
- `Index`: the trips where the current user is the organizer or a participant.
- `Details/{id}`: the trip page, with participants, the AI summary and the list of activities ordered by start date.
- `Create`, `Edit`, `Delete` with server-side validation, including a model-level rule (`IValidatableObject`) that the end date cannot be before the start date.
- `AddParticipant` (by e-mail) and `RemoveParticipant`, with checks that the user exists, is not already a participant and is not the organizer.

### Activities (`ActivitiesController`)
- `New`, `Edit`, `Delete` for the organizer or an admin.
- `Details/{id}`: a dedicated page with the media, the description, the assignee and the comment thread.
- `Mine`: all activities assigned to the current user.
- `ChangeStatus`: a small form that lets the assignee (or the organizer) move an activity between *De făcut*, *În desfășurare* and *Finalizată*.
- Validation: every field is required and the end must be after the start.
- The assignee drop-down only lists the organizer and the participants of that trip.

### Media for activities
Each activity has a `MediaType` (`Image`, `Video`, `Embed`) and a `MediaUrl`.

| Type | Accepted input | Limit |
|---|---|---|
| Image | `.jpg`, `.jpeg`, `.png`, `.webp` upload | 5 MB |
| Video | `.mp4`, `.webm` upload | 50 MB |
| Embed | YouTube (`watch`, `youtu.be`, `shorts`) or Vimeo link | – |

- Uploads are stored in `wwwroot/uploads/` under a **random GUID file name**, so a user can never overwrite another file or choose the path.
- The request size limit is raised to 60 MB only on the two actions that accept files (`[RequestSizeLimit]`).
- YouTube and Vimeo links are converted to their official embed URLs by `Helpers/EmbedLink.cs`, which validates the video ID with a regular expression; any other link is rejected.
- When an activity's media is replaced or the activity is deleted, the old uploaded file is deleted from disk.
- `wwwroot/uploads/` is ignored by Git; the seed images live in `wwwroot/images/seed/` instead.

### Comments (`CommentsController`)
- Shown in chronological order on the activity page, with the author and the date.
- Only members of the trip can comment; each user edits and deletes only their own comments, while an admin can delete any comment.
- The content is required, cannot be blank and is limited to 1000 characters. Line breaks are preserved when the comment is displayed.

### Personal dashboard (`DashboardController`)
- Upcoming trips (organized or joined) that have not ended yet.
- The activities assigned to the user, grouped by status, with a status filter in the query string (`?status=...`).
- A "due soon" section with unfinished activities whose deadline falls within the next 7 days.

### Administration (`UsersController`, admin only)
- A list of all users with their roles and lock state.
- Promote to / demote from **Admin** and lock / unlock an account; an admin cannot change their own role or lock themselves out.
- Delete a user in a single **database transaction**: their comments are removed first, then the trips they organize (because `Trip → Organizer` is `Restrict`), then the account itself.

### AI itinerary summary (`TripSummariesController`)
Described in its own section: [The AI component](#the-ai-component).

---

## Course requirements coverage

| # | Requirement | Where it lives | Owner |
|---|---|---|---|
| 1 | User roles (visitor, member, admin) | Identity, `SeedData`, `[Authorize]`, `TripAccess` | Raul |
| 2 | Presentation page for visitors | `Views/Home/Index.cshtml` | Dragos |
| 3 | Create and manage trips | `TripsController`, `Views/Trips` | Raul |
| 4 | Manage participants | `TripsController.AddParticipant/RemoveParticipant`, `_Participants` | Raul |
| 5 | Activities with media (image, video, embed) | `ActivitiesController`, `_ActivityMedia`, `EmbedLink` | Dragos |
| 6 | Assign activities and change their status | `AssignedUserId`, `ChangeStatus`, `Activities/Mine` | Raul |
| 7 | Comment system | `CommentsController`, `_Comments` | Dragos |
| 8 | Personal dashboard | `DashboardController`, `DashboardViewModel` | Raul |
| 9 | AI component: itinerary summary | `Services/TripSummaryService.cs`, `TripSummariesController`, `TripSummary` | Dragos |
| 10 | Platform administration | `UsersController`, `Views/Users` | Raul |

Shared work: the common Bootstrap layout and navigation (Dragos), the database setup in Docker (Raul), the ER diagram, the seed data, testing and the final report (both).

---

## Architecture

The application follows the classic **Model–View–Controller** pattern of ASP.NET Core:

```
Browser ──HTTP──▶ Routing ({controller=Home}/{action=Index}/{id?})
                     │
                     ▼
               Controller ──▶ ApplicationDbContext (EF Core) ──▶ SQL Server (Docker)
                     │   └──▶ ITripSummaryService ──HTTPS──▶ Google Gemini API
                     ▼
               Razor View (+ _Layout, partials, tag helpers) ──▶ HTML + Bootstrap
```

Key decisions:

- **Thin controllers with primary constructors.** Dependencies (`ApplicationDbContext`, `UserManager<ApplicationUser>`, `IWebHostEnvironment`, `ITripSummaryService`) are injected through C# 12 primary constructors.
- **Shared access rules in one place.** `Helpers/TripAccess.cs` exposes `IsOrganizer(trip, userId)` and `IsMember(trip, userId)`, so trips, activities, comments and the AI summary all apply exactly the same rule.
- **Partials for reusable UI.** `_ActivitiesList`, `_ActivityMedia`, `_ActivityStatusForm`, `_Participants`, `_TripSummary`, `_Comments` and `_Alerts` are reused across pages.
- **Flash messages.** Every controller reports the outcome of an action through `TempData["Success" | "Error" | "Info"]`, rendered by a single `_Alerts` partial as Bootstrap alerts.
- **Enum display names.** Statuses and media types carry `[Display(Name = "...")]` attributes; `Helpers/EnumExtensions.GetDisplayName()` shows the Romanian label everywhere.
- **The AI provider sits behind an interface.** Controllers depend on `ITripSummaryService`; switching from Gemini to another provider means writing one new class and changing one line in `Program.cs`.
- **Secrets never enter Git.** The connection string, the admin and demo passwords and the Gemini key are read from **.NET user-secrets**; the SQL Server password for Docker comes from a git-ignored `.env` file.
- **Custom theme.** `wwwroot/css/site.css` overrides Bootstrap's CSS variables (`--bs-primary`, `--bs-link-color`, …) with the Trip Planner palette (cream, lime, olive, coral, purple, amber) instead of fighting Bootstrap with `!important`.

---

## Data model

The full entity–relationship diagram is in [`docs/diagrama-er.png`](docs/diagrama-er.png) (source: `docs/diagrama-er.dot`).

| Entity | Main fields | Relationships |
|---|---|---|
| `ApplicationUser` | Identity fields, `FirstName`, `LastName` | organizes many trips, joins many trips, is assigned many activities, writes many comments |
| `Trip` | `Title`, `Destination`, `Description`, `StartDate`, `EndDate`, `CreatedAt`, `OrganizerId` | 1 organizer, N participants, N activities, 0..1 summary |
| `TripParticipant` | `TripId`, `UserId`, `JoinedAt` | join table for the **N:M** relationship between users and trips (composite key) |
| `Activity` | `Title`, `Description`, `Status`, `StartDate`, `EndDate`, `MediaType`, `MediaUrl`, `CreatedAt`, `TripId`, `AssignedUserId` | belongs to a trip, optionally assigned to a user, has N comments |
| `Comment` | `Content`, `CreatedAt`, `UpdatedAt`, `ActivityId`, `UserId` | belongs to an activity and to its author |
| `TripSummary` | `Content`, `GeneratedAt`, `SourceHash`, `TripId` | **1:1** with a trip (unique index on `TripId`) |

### Delete behaviour

SQL Server does not allow multiple cascade paths to the same table, so every foreign key was configured explicitly in `ApplicationDbContext.OnModelCreating`:

| Relationship | On delete | Why |
|---|---|---|
| Trip → Organizer | `Restrict` | a user who still organizes trips cannot be deleted by accident |
| TripParticipant → Trip | `Cascade` | deleting a trip removes its participant list |
| TripParticipant → User | `Cascade` | deleting a user removes them from every trip |
| Activity → Trip | `Cascade` | deleting a trip deletes its activities |
| Activity → AssignedUser | `SetNull` | the activity stays, it just becomes unassigned |
| Comment → Activity | `Cascade` | deleting an activity deletes its comments |
| Comment → User | `Restrict` | avoids a second cascade path to `Comments`; the admin delete handles comments first |
| TripSummary → Trip | `Cascade` | the summary has no meaning without its trip |

### Migrations

| Migration | What it adds |
|---|---|
| `InitialCreate` | Identity tables |
| `AddApplicationUserAndRoles` | `FirstName`, `LastName` |
| `AddTripsAndParticipants` | `Trips`, `TripParticipants` |
| `AddActivities` | `Activities` |
| `AddActivityMedia` | `MediaType`, `MediaUrl` |
| `AddActivityAssignment` | `AssignedUserId` |
| `AddComments` | `Comments` |
| `AddTripSummaries` | `TripSummaries` |

---

## The AI component

The organizer of a trip (or an admin) presses **"Generează rezumatul"** on the trip page and receives a short, plain-text report of the itinerary, saved in the database and shown to every member of the trip.

### How a summary is generated

1. **`TripSummariesController.Generate`** (POST, anti-forgery protected) loads the trip with its activities, their assignees and the existing summary.
2. It checks that the user is the organizer or an admin; anyone else gets 404.
3. If the trip has no activities, it stops with a message instead of calling the API.
4. It computes a **SHA-256 fingerprint** of the activities (id, title, description, status, dates, assignee). If the fingerprint equals the one stored with the last summary, nothing changed, so it shows *"Nu există actualizări recente pentru această călătorie."* and **does not call the API at all**, which saves quota and answers instantly.
5. Otherwise it calls **`ITripSummaryService.GenerateSummaryAsync(trip)`**.
6. On success it creates or updates the single `TripSummary` row (`??=`), stores the text, the generation time (UTC) and the new fingerprint, and redirects back to `#rezumat`.

### The service (`Services/TripSummaryService.cs`)

- `GeminiTripSummaryService` implements `ITripSummaryService` and is registered with **`AddHttpClient<ITripSummaryService, GeminiTripSummaryService>()`**, so it receives an `HttpClient` from `IHttpClientFactory` (connection reuse, no socket exhaustion).
- Endpoint: `POST https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent`.
- The API key is sent in the **`x-goog-api-key` header**, never in the URL, and is read from user-secrets (`GoogleAI:ApiKey`).
- 20-second timeout and a 2048-token output limit.
- **Prompt engineering:** the prompt gives the model today's date, the trip details, a progress line computed in C# (*"X of Y activities done, Z in progress"*, since language models are unreliable at counting) and one line per activity with its time, status, assignee and description. It asks for a Romanian report grouped by day, mentioning only days that have activities, flagging overdue and unassigned activities, ending with a *"Ce urmează:"* paragraph, and **never inventing** activities, times or people.
- The response is parsed from `candidates[0].content.parts[0].text`, and any stray Markdown bold markers are removed.
- **Graceful failure:** a missing key, an HTTP error (400, 401, 429 rate limit…), an empty answer, a timeout or a network error all become a friendly message in a red alert; the technical details go to the log, the previous summary stays untouched and the application never crashes because of the AI.

### Quota

The project runs on the Gemini API **free tier**, whose limits are applied per Google Cloud project (for `gemini-3.5-flash-lite` on our project: 15 requests per minute, 250K input tokens per minute and 500 requests per day). Each team member uses their own key. The fingerprint check keeps repeated clicks from consuming quota.

---

## Security

- **Authentication and authorization:** `[Authorize]` on every controller except `Home`; `[Authorize(Roles = "Admin")]` on `UsersController`; per-trip checks through `TripAccess` on every action, on the server, never only in the view.
- **CSRF:** every state-changing action is `[HttpPost]` with `[ValidateAntiForgeryToken]`; the form tag helpers add the token automatically. Deletes are never reachable through GET links.
- **Over-posting:** forms bind only the fields they need (`[Bind]` or explicit parameters), so a user cannot set `OrganizerId`, `TripId` or `UserId` by editing the HTML.
- **XSS:** Razor HTML-encodes all output, including comments and AI-generated text.
- **Access checks on every request:** non-members get 403 (*Access denied*) for other people's trips and 404 for their activities, comments and summaries.
- **Uploads:** extension whitelist, size limits, GUID file names, `Path.GetFileName` when deleting, and only files inside `/uploads/` can ever be deleted.
- **Secrets:** user-secrets for every password and key, `.env` for Docker, both kept out of Git.

---

## Project structure

```
tripplanner/
├── docker-compose.yml          SQL Server 2022 container (port 1433, persistent volume)
├── .env                        SA_PASSWORD for the container (git-ignored, create it yourself)
├── docs/                       ER diagram (.dot source and .png)
└── TripPlanner/
    ├── Program.cs              services, Identity, HttpClient for Gemini, seed, routing
    ├── Areas/Identity/         scaffolded Register and Manage pages
    ├── Controllers/            Home, Trips, Activities, Comments, Dashboard,
    │                           TripSummaries, Users
    ├── Data/
    │   ├── ApplicationDbContext.cs   DbSets and relationship configuration
    │   └── SeedData.cs               roles, admin account and demo data
    ├── Helpers/                TripAccess, EnumExtensions, EmbedLink
    ├── Migrations/             EF Core migrations
    ├── Models/                 entities, enums and ViewModels
    ├── Services/               ITripSummaryService and the Gemini implementation
    ├── Views/                  Razor views and shared partials
    └── wwwroot/
        ├── css/site.css        Trip Planner theme on top of Bootstrap 5.3
        ├── images/             logo and seed images (images/seed)
        └── uploads/            user uploads (git-ignored)
```

---

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), running
- The EF Core CLI: `dotnet tool install --global dotnet-ef`
- Optional: a Google AI Studio API key for the AI summary

### 1. Clone the repository

```bash
git clone https://github.com/costitza/tripplanner.git
cd tripplanner
```

### 2. Start SQL Server in Docker

Create a `.env` file next to `docker-compose.yml`:

```
SA_PASSWORD=YourStrong_Password123!
```

The password must satisfy SQL Server's complexity rules (upper and lower case letters, digits and symbols, at least 8 characters). Then:

```bash
docker compose up -d
docker ps          # tripplanner-db should be "Up"
```

### 3. Configure user-secrets

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=TripPlanner;User Id=sa;Password=YourStrong_Password123!;TrustServerCertificate=True" --project TripPlanner
dotnet user-secrets set "AdminUser:Password" "YourAdminPassword1!" --project TripPlanner
dotnet user-secrets set "DemoUsers:Password" "Demo123!" --project TripPlanner
dotnet user-secrets set "GoogleAI:ApiKey" "YOUR_GEMINI_KEY" --project TripPlanner
```

| Key | Required | Purpose |
|---|:-:|---|
| `ConnectionStrings:DefaultConnection` | ✓ | connection to the SQL Server container |
| `AdminUser:Password` | ✓ | password of `admin@tripplanner.ro`; the app refuses to start without it |
| `DemoUsers:Password` | | password of the demo accounts; without it the demo data is simply not created |
| `GoogleAI:ApiKey` | | Gemini key; without it the summary button shows "Serviciul AI nu este configurat." |
| `AdminUser:Email` | | overrides the default admin e-mail |

Never put these values in `appsettings.json` or commit them.

### 4. Create the database and run

```bash
dotnet ef database update --project TripPlanner
dotnet run --project TripPlanner
```

Open the URL printed in the console (by default `https://localhost:7xxx` or `http://localhost:5211`). On the first start the seed creates the roles, the admin account and, if `DemoUsers:Password` is set, the demo data.

---

## Seed data and demo accounts

`Data/SeedData.cs` runs at every start-up and is **idempotent**: roles and the admin are created only if they are missing, and the demo data is created only if the first demo user does not exist yet.

### Accounts

| Name | E-mail | Password | Role | Organizer of | Participant in |
|---|---|---|---|---|---|
| Admin TripPlanner | `admin@tripplanner.ro` | value of `AdminUser:Password` | Admin | – | – |
| Andrei Popescu | `andrei.popescu@tripplanner.ro` | value of `DemoUsers:Password` (e.g. `Demo123!`) | Member | Weekend la Brașov | City break în Cluj, Aventură în Delta Dunării |
| Ioana Marin | `ioana.marin@tripplanner.ro` | value of `DemoUsers:Password` | Member | City break în Cluj | Weekend la Brașov, Aventură în Delta Dunării |
| Mihai Dumitrescu | `mihai.dumitrescu@tripplanner.ro` | value of `DemoUsers:Password` | Member | Aventură în Delta Dunării | Weekend la Brașov |
| Elena Stan | `elena.stan@tripplanner.ro` | value of `DemoUsers:Password` | Member | – | City break în Cluj, Aventură în Delta Dunării |
| Radu Georgescu | `radu.georgescu@tripplanner.ro` | value of `DemoUsers:Password` | Member | – | Weekend la Brașov |

These accounts exist only in your local database; they are for development and demonstrations, not for a public deployment.

### Trips and activities

All dates are **relative to the day the seed runs** (`DateTime.Today.AddDays(...)`), so every demo shows past, ongoing and future activities.

| Trip | When | Activities (assignee, status) |
|---|---|---|
| **Weekend la Brașov** | in 3–5 days | Drumeție pe Tâmpa (Ioana, to do) · Cină în Centrul Vechi (Andrei, to do) · Vizită la Castelul Bran (Mihai, in progress) · Rezervarea cazării (Andrei, done) |
| **City break în Cluj** | started 2 days ago, ends tomorrow | Tur ghidat prin centrul istoric (Ioana, done) · Grădina Botanică (Andrei, done) · Excursie la Salina Turda (Andrei, to do, **overdue**) |
| **Aventură în Delta Dunării** | in 20–24 days | Rezervarea pensiunii (Ioana, in progress, **due tomorrow**) · Lista de bagaje (Elena, to do) · Plimbare cu barca pe canale (Mihai, to do) |

Every activity has its own image from `wwwroot/images/seed/`, and every activity has a discussion of 3–5 comments between the members of its trip (42 comments in total).

### Resetting the demo data

The seed does not run again once the demo users exist. To start from a clean database:

```bash
dotnet ef database drop --project TripPlanner
dotnet ef database update --project TripPlanner
dotnet run --project TripPlanner
```

This deletes **all** local data, including accounts you created by hand.

---

## Suggested demo walkthrough

1. As a **visitor**, open the presentation page, then register a new account.
2. Log in as **Andrei**: the dashboard shows his upcoming trips, his activities by status and the deadlines in the next 7 days.
3. Open **Weekend la Brașov** (Andrei is the organizer): add a participant, create an activity with an image or a YouTube link, assign it to Ioana.
4. Log in as **Ioana**: change the status of the activity assigned to her and add a comment.
5. Log in as **Ioana**, open **City break în Cluj** and generate the **AI summary**: it should flag *Salina Turda* as overdue. Press the button again: *"Nu există actualizări recente…"*. Change a status and generate again.
6. Log in as **Radu**: he can see Brașov but has no edit buttons, and opening the Cluj trip by URL shows *Access denied*.
7. Log in as **admin**: open **Administrare**, promote or lock a user, and delete any comment.

---

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `SqlException ... error 258` / "The wait operation timed out" at start-up | the SQL Server container is not running | start Docker Desktop, `docker compose up -d`, wait 10–15 s |
| `failed to connect to the docker API` | Docker Desktop is closed | start it; enable "Start Docker Desktop when you sign in" |
| `Parola de admin lipsește` | `AdminUser:Password` not set | set it with `dotnet user-secrets` |
| "Invalid login attempt" with a demo account | `DemoUsers:Password` was not set when the app first started | set it and restart; the demo data is created on the next start |
| `PendingModelChangesWarning` on `database update` | the model changed but no migration was added | `dotnet ef migrations add <Name> --project TripPlanner` first |
| "Serviciul AI nu este configurat." | no Gemini key | set `GoogleAI:ApiKey` and restart |
| "Serviciul AI a răspuns cu eroarea 429." | free-tier rate limit reached | wait a minute (RPM) or until the daily reset (RPD) |
| Upload fails for a large video | over 50 MB | use a smaller file or a YouTube / Vimeo link |

---

## How we worked

- **Methodology:** Agile with four short sprints, planned with the help of an AI "Scrum Master" prompt and tracked on Trello with the lists *TODO / BACKLOG → IN PROGRESS → TESTING → DONE*, plus *BUGS*.
- **Balanced split:** each developer owned complete vertical features (model, migration, controller and views), so both of us worked on the backend and the frontend. Labels on every card show the owner and the sprint.
- **Git workflow:** one branch per card (`feature/...`), small focused commits, a pull request for every feature and a review by the other team member before merging into `main`.
- **Coordination on shared files:** model classes that the other developer depended on (`ApplicationUser`, `Trip`) were merged first in small pull requests, and migrations were created in an agreed order to avoid conflicts in the model snapshot.
- **Communication:** a daily stand-up on WhatsApp and a weekly meeting.

The full process, with screenshots of the board at the end of each sprint, is documented in the final report.
