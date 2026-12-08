# CampusMarketplace
A Blazor-based student marketplace for buying, selling, and exchanging campus essentials.

## Marketplace listings API

`GET /api/listings` returns available listings. Anyone can browse without signing in.

| Optional query parameter | Behavior |
| --- | --- |
| `search` | Case-insensitive text search across the name and description, up to 200 characters |
| `category` | `Textbooks`, `Electronics`, `Accessories`, `Furniture`, or `Other`. Omit for all categories |
| `sort` | `newest` (default), `oldest`, `priceAsc`, or `priceDesc` |
| `page` | Page number, starting at 1 |
| `pageSize` | Items per page, from 1 to 100. Defaults to 24 |

Example request

```http
GET /api/listings?search=programming&category=Textbooks&sort=priceAsc&page=1&pageSize=12
```

Example response

```json
{
  "items": [
    {
      "id": 42,
      "name": "Programming Textbook",
      "description": "Includes practice exercises.",
      "price": 25.00,
      "category": "Textbooks",
      "condition": "Good",
      "createdAt": "2026-12-03T09:00:00+00:00",
      "coverImageUrl": "/api/listings/42/image",
      "addToCartUrl": "/cart/add/42"
    }
  ],
  "page": 1,
  "pageSize": 12,
  "totalCount": 1
}
```

`totalCount` counts all matches before pagination. Searches without matches and pages past the end return an empty `items` array. Invalid query values return HTTP 400.

Use `coverImageUrl` as the image source. It can be an absolute HTTPS URL or a path relative to the API origin. It is `null` when a listing has no image. The image endpoint returns HTTP 404 when the image is missing or the listing is no longer available.

Use `addToCartUrl` for a link to add a listing to the cart. The cart at `/cart` supports guests and signed-in buyers. A guest cart is saved in the browser, and available items are carried over when the buyer signs in. The demo checkout at `/checkout` requires sign-in.

CampusMarketplace is a Blazor-based student marketplace designed to help university students buy, sell, and exchange textbooks, furniture, electronics, and other campus essentials. The application provides a central platform where students can connect with other members of their university community, find affordable items, and give used products a second life.

## Project Overview

The goal of CampusMarketplace is to make buying and selling used student items easier, more affordable, and more convenient. Students can create accounts, browse marketplace listings, and connect with other students.

The application is developed using the .NET ecosystem, with C#, ASP.NET Core, and Blazor.

## Features

The project is designed to support the following functionality:

- **User Registration and Login:** Students can create accounts and securely sign in.
- **Authentication and Authorization:** Protects restricted areas and controls access to application features.
- **Marketplace Listings:** Allows users to create, view, edit, and manage items.
- **Browse Listings:** Explore textbooks, furniture, electronics, and other campus essentials.
- **Search and Filtering:** Find items based on relevant listing information and categories.
- **Item Photographs:** Support images associated with marketplace listings.
- **Contact Sellers:** Allow interested buyers to inquire about listed items.
- **Reviews and Ratings:** Help users make informed decisions.
- **Administrator Management:** Support moderation and management of marketplace content.

*Note: Features may be implemented incrementally as development progresses.*

## Technologies Used

| Technology | Purpose |
|---|---|
| C# | Application programming language |
| .NET 10 | Application framework |
| Blazor | Interactive web application interface |
| ASP.NET Core | Web application and server-side functionality |
| Entity Framework Core | Object-relational mapping and database access |
| PostgreSQL | Relational database |
| Neon | Managed PostgreSQL database hosting |
| ASP.NET Core Identity | User registration, login, and authentication |
| NuGet | .NET package management |
| Git and GitHub | Source control and team collaboration |
| Render | Cloud application deployment |
| Visual Studio Code | Development environment |

## Database and Environment

CampusMarketplace uses PostgreSQL as its relational database, hosted through Neon.

Entity Framework Core is used to interact with the database, while ASP.NET Core Identity manages user accounts and authentication.

The production application is configured to connect to the production database through an environment variable on Render.

**Security:** Database credentials and other sensitive configuration values must never be committed to the GitHub repository. Developers should use local development configuration or .NET User Secrets for sensitive values. Production secrets should be stored in the deployment platform's environment settings.

## Getting Started

### Prerequisites

Before running the application locally, install:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Visual Studio Code](https://code.visualstudio.com/)
- Git
- Access to the project's development database

### Clone the Repository

Open a terminal and run:

```bash
git clone https://github.com/kihernandez/CampusMarketplace.git
cd CampusMarketplace
```

### Restore Dependencies

```bash
dotnet restore
```

### Configure the Database Connection

Configure the database connection using the project's expected connection string configuration key:

`ConnectionStrings:DefaultConnection`

For local development, sensitive connection information should be stored using .NET User Secrets rather than committed to source control.

For example, from the repository root:

```bash
dotnet user-secrets init --project CampusMarketplace.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_DATABASE_CONNECTION_STRING" --project CampusMarketplace.Web
```

Replace the placeholder with an authorized development database connection string. Never share or commit this value publicly.

### Apply Database Migrations

If database migrations are present and need to be applied, run:

```bash
dotnet ef database update --project CampusMarketplace.Web
```

The Entity Framework Core CLI tool may need to be installed separately:

```bash
dotnet tool install --global dotnet-ef
```

### Run the Application

```bash
dotnet run --project CampusMarketplace.Web
```

Open the local URL displayed in the terminal to access the application.

## Authentication and Security

CampusMarketplace uses ASP.NET Core Identity to manage user accounts and authentication.

Users can register and log in through the application's authentication pages. Authorization protects restricted pages, including the dashboard, from unauthenticated access.

Security practices include:

- Secure password handling through ASP.NET Core Identity.
- Authentication checks for protected application areas.
- Authorization controls for restricted functionality.
- Database credentials stored outside source control.
- Validation of user-provided information.

## Deployment

The application is deployed using Render through a Docker-based deployment connected to the project's GitHub repository.

The production application uses a Neon PostgreSQL database.

**Live Application:** https://campusmarketplace-7c4j.onrender.com

The production database connection is configured through Render environment variables. Deployment configuration and credentials should not be committed to the repository.

## Testing and Quality Assurance

The project includes a test project for application quality assurance.

Developers can run the available tests from the repository root:

```bash
dotnet test
```

The application should also be tested for:

- Registration and login functionality.
- Authentication and authorization.
- Database connectivity.
- Listing creation, editing, and deletion.
- Navigation and responsive behavior.
- Input validation and usability.
- Accessibility and performance.

## Project Structure

```text
CampusMarketplace/
├── CampusMarketplace.Test/
│   └── UnitTest1.cs
│
├── CampusMarketplace.Web/
│   ├── Components/
│   │   ├── Layout/
│   │   ├── App.razor
│   │   └── Routes.razor
│   ├── Pages/
│   ├── wwwroot/
│   ├── Properties/
│   ├── Program.cs
│   ├── appsettings.json
│   └── CampusMarketplace.Web.csproj
│
├── Dockerfile
├── .dockerignore
└── README.md
```

## Project Scope

The application focuses on helping students exchange used items within their university community.

The planned scope includes account management, marketplace listings, browsing, searching, filtering, photographs, seller inquiries, reviews, and administrative moderation.

The following features are outside the current project scope:

- Online payments and payment gateway integration.
- Shipping and delivery management.
- Real-time chat and video calls.
- Native Android and iOS applications.
- Automated identity verification.
- Advanced recommendation algorithms.
- Integration with external e-commerce platforms.

## Team Collaboration

The project is managed collaboratively using:

- **GitHub:** Source code management, version control, and collaboration.
- **Trello:** Task organization and project progress tracking.
- **Visual Studio Code:** Shared development environment and coding tools.

Team members should use their authorized development database access and follow the project's GitHub collaboration workflow.

## License

This project was developed as part of a university software development course.
