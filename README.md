# EventHub: event management and registration platform

Organizations sign up, create an event, design its landing page and registration form without code, publish it at a readable link such as `/event/techfest-2027`, and manage the people who register. All registrations are free.

## Tech stack and why

| Part | Choice | Reason |
|---|---|---|
| Web | ASP.NET Core MVC (.NET 10), Razor | Server-rendered forms suit an app that is mostly forms. Validation and access control stay on the server, and there is no separate front end to build or deploy. |
| Database | SQL Server, EF Core | The data is strongly related (event → fields → answers, event → tickets → registrations). Seat limits need transactions and constraints, which a relational database provides. Tables can be browsed in SSMS. |
| Sign-in | Cookie authentication, ASP.NET Core `PasswordHasher` | Salted PBKDF2 hashes. Full ASP.NET Identity would add many tables this app does not need. |
| UI | Bootstrap 5, plain JavaScript | Responsive, with no build step. |
| Email | MailKit (any SMTP provider) | Without SMTP settings, emails are saved as `.eml` files instead, so nothing needs to be configured to try the app. |
| Files | Local disk | Images are public. Files uploaded by participants are kept private. |
| QR codes | QRCoder | |

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and SQL Server (the free Express edition is fine).

```powershell
copy .env.example .env
dotnet run --project src/EventPlatform.Web --launch-profile http
```

Open <http://localhost:5066>. The first start creates the `EventPlatform` database, its tables, the test accounts and a sample event.

- **SQL Server is not at `.\SQLEXPRESS`?** Change `ConnectionStrings__Default` in `.env`.
- **Prefer to create the tables in SSMS?** Create an `EventPlatform` database and run [database/schema.sql](database/schema.sql) in it.
- **Emails** are saved in `src/EventPlatform.Web/App_Data/outbox` until you fill in `Smtp__Host`. Any mail program opens them.

Run the tests (no SQL Server needed) with `dotnet test`.

## Test accounts

| Who | Log in at | Email | Password |
|---|---|---|---|
| Organization | `/account/login` | `demo@eventhub.test` | `Demo@12345` |
| Platform admin | `/admin/login` | `admin@eventhub.test` | `Admin@12345` |

These come from `.env.example` and are for local use. Change them in `.env` before putting the app online.

## Database

```mermaid
erDiagram
    Organizations ||--o{ Events : owns
    Events ||--|| LandingPages : has
    Events ||--o{ LandingSections : shows
    LandingSections ||--o{ SectionItems : lists
    Events ||--o{ FormFields : asks
    FormFields ||--o{ FormFieldOption : offers
    Events ||--o{ TicketCategories : offers
    Events ||--o{ Registrations : receives
    TicketCategories ||--o{ Registrations : "is chosen in"
    Registrations ||--o{ RegistrationAnswers : contains
    FormFields ||--o{ RegistrationAnswers : "is answered by"

    Organizations { int Id PK
        string Email UK
        string PasswordHash
        bool IsActive }
    Events { int Id PK
        int OrganizationId FK
        string Slug UK
        string Status
        int MaxRegistrations
        int RegisteredCount
        datetime RegistrationOpensAt
        datetime RegistrationClosesAt }
    LandingPages { int EventId PK
        string Template
        string Headline
        string PrimaryColor
        string Font }
    LandingSections { int Id PK
        string Type
        string Title
        int SortOrder }
    SectionItems { int Id PK
        string Title
        string Subtitle
        string ImagePath }
    FormFields { int Id PK
        string Label
        string Type
        string SystemField
        bool IsRequired
        bool IsArchived }
    TicketCategories { int Id PK
        string Name
        int Quantity
        int RegisteredCount }
    Registrations { int Id PK
        string Code UK
        string Email "unique per event"
        datetime CreatedAtUtc }
    RegistrationAnswers { int Id PK
        string FieldLabel
        string Value
        string StoredFileName }
```

`AdminUsers` stands alone. Some columns are left out; [database/schema.sql](database/schema.sql) has them all.

## How the important parts work

**Keeping organizations apart.** Every organizer controller inherits `OrganizerController` and loads events through `FindEventAsync`, which filters by the signed-in organization. Sections, fields, tickets and participants are only reached through that event. Anything else answers 404. `AccessControlTests` checks this.

**No overbooking.** Checking for seats and then saving leaves a gap in which two visitors can take the same seat. `RegistrationService.TakeSeatAsync` instead checks and increments in one SQL `UPDATE ... WHERE RegisteredCount < Quantity`, inside a transaction with the new registration. If no row changes, the seat was gone. Database `CHECK` constraints back this up.

**Dynamic forms.** Questions are rows in `FormFields`, and each answer is a row in `RegistrationAnswers`, so organizers can change a form without a schema change. `RegistrationFormReader` validates answers on the server; the browser runs similar checks first. Name, email and phone are also copied onto the registration to make search simple.

**Landing pages.** A page is an ordered list of sections. Colors and fonts are validated, stored, and applied as CSS variables. Organizers never enter HTML and all text is encoded, so a page cannot carry scripts.

**Other protection.** CSRF tokens on every POST, limits on log-in and registration attempts, uploads checked by size, extension and (for images) content, and CSV cells that Excel would run as formulas made harmless.

## Project layout

```
src/EventPlatform.Web
  Controllers/     one per area of the app
  Models/          Entities (tables) and ViewModels (forms and pages)
  Data/            EF Core context, migrations, sample data
  Services/        registration, form validation, files, email, CSV, QR
  Infrastructure/  sign-in, time zone, rate limits
  Views/           Razor pages
tests/EventPlatform.Tests
```

## Features

**Core:** all nine modules are complete.

**Bonus, done:** admin panel, QR ticket (print or save as PDF), two templates, drag-and-drop ordering, promotional video, photo gallery, file-upload fields, length and number rules, registrations chart, automated tests.

**Skipped:** password reset, editing the organization profile, check-in by scanning tickets, letting participants cancel.

**Known issues**
- Emails are sent while the visitor waits. A slow mail server delays the confirmation page by up to a few seconds; a failing one does not lose the registration. A background queue would be the next step.
- Uploads are on local disk. A host that wipes its disk on deploy needs cloud storage instead.
- When a small builder form is refused, what was typed in it is lost. Browser checks prevent most of these cases.
- Organizers are not told why an admin took an event down.

## Assumptions

- One login per organization, with no email verification.
- All dates and times are Indian time (`App:TimeZone` in `appsettings.json`). An event starts and ends on the same day.
- An email address can register once per event. Name and email are always asked, because the confirmation needs them.
- Without a closing date, registration closes when the event starts.
- Events with participants can be cancelled but not deleted, so their records are not lost. Cancelling is final. Participants are not emailed about it.
- Removing a question that people have answered hides it from the form, but keeps the answers and the CSV column.
- The public link stays the same when an event is renamed, so shared links keep working.
