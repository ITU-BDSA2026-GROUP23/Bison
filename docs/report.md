---
title: '\Huge Bison Project Report'
subtitle: "ITU BDSA 2026 – Group #23"
author: |
  Nikolai Gallego Patino — ngal@itu.dk — [BlenderGP69](https://github.com/BlenderGP69)  
  Emilia Ødegaard — eoed@itu.dk — [EmiliaOdegaard](https://github.com/EmiliaOdegaard)  
  Patrick Alexander Nørgaard Asmussen — paas@itu.dk — [PatrickAsm](https://github.com/PatrickAsm)  
  Marius Nunn — mnun@itu.dk — [mnun03](https://github.com/mnun03)  
  Marcel Kästel — kaes@itu.dk — (no contributions)
date: "21 December 2026"

papersize: a4
fontsize: 11pt
geometry: margin=2.5cm
documentclass: article
classoption: titlepage

toc: true
toc-depth: 2
numbersections: true

colorlinks: true
linkcolor: black
urlcolor: "blue!45!black"

header-includes: |
  \usepackage{fancyhdr}
  \pagestyle{fancy}
  \fancyhf{}
  \fancyhead[L]{Bison Project Report}
  \fancyhead[R]{ITU BDSA 2026 -- Group 23}
  \fancyfoot[C]{\thepage}
  \setlength{\headheight}{14pt}
  \renewcommand{\headrulewidth}{0.4pt}
  \renewcommand{\footrulewidth}{0.4pt}
  \usepackage{fvextra}
  \fvset{breaklines=true,fontsize=\footnotesize}
  \usepackage{float}
  \floatplacement{figure}{H}
---

**Note:** Marcel Kästel has made no contributions to the project. As instructed by Eduard Kamburjan in an email to Marius Nunn on 19 December 2026, his GitHub handle is replaced by "(no contributions)".

**Repository:** <https://github.com/ITU-BDSA2026-GROUP23/Bison>

\clearpage

# Design and Architecture of Bison

## Domain model

![Domain model](images/Domain%20Model.png){width=95%}

The domain model consists of `Post`, `Observation`, `Comment`, `Proposal`, `Taxon` and `Author`.

`Post` is an abstract class with an ID, a text, a timestamp and an author. `Observation`, `Comment` and `Proposal` inherit from it. Entity Framework uses table-per-hierarchy (TPH) inheritance, storing all three post types in a single `Posts` table and distinguishing them through the `PostType` discriminator column.

- **Observation:** A sighting posted by a user. It can contain an image with an associated license and an optional `Taxon`. An observation can have multiple comments and proposals.
- **Comment:** A text reply that belongs to one observation.
- **Proposal:** A suggestion for what an observation is. It belongs to one observation and refers to one `Taxon`.
- **Taxon:** A taxonomic group identified by a `TaxonId` and a Darwin Core identifier (`dwc_TaxonID`), with optional scientific and vernacular names. A taxon can have zero or one parent and zero or more children, therefore forming a tree structure. The method `isSubTaxon` determines whether a taxon is a strict descendant of another taxon.
- **Author:** The user in the domain model, with a unique name, an email and a list of posts. An author can write many posts, and each post has exactly one author. Not every author has an Identity account tied to them, since seeded and anonymized authors can exist independently.

### ASP.NET Identity

Login uses ASP.NET Identity with GitHub as an external authentication provider. `IdentityUser` is managed through a separate database context (`AuthDBContext`), so it is not part of the domain model itself. Both database contexts use the same SQLite database file. `Author` is linked to it through `IdentityUserID`, which holds the ID of the `IdentityUser`. It is a nullable string and not a foreign key, since the two live in different contexts. `UserService` creates or updates the `Author` when a user chooses a public username.

## Architecture in the small

![Onion architecture](images/Onion.png){width=70%}

The solution follows the onion architecture and is split into three projects. The inner layers do not know about the outer layers, so `Bison.Core` does not depend on either of the other projects.

- **`Bison.Core`** is the centre. It contains the domain models (`Post`, `Observation`, `Comment`, `Proposal`, `Author`, `Taxon`), the DTOs and the interfaces (`IObservationService`, `IPostRepository`, `ITaxonFilterService`, `IUserService`). It has no project references.
- **`Bison.Infrastructure`** implements the interfaces from Core. It holds the services, `PostRepository` and the two database contexts (`BisonDBContext` and `AuthDBContext`). It only references Core.
- **`Bison.Razor`** is the outer layer with the Razor Pages and `Program.cs`. It references both Core and Infrastructure.

Although `Bison.Razor` references Infrastructure, `Program.cs` acts as the composition root, registering concrete implementations through dependency injection. The Razor Page models primarily depend on interfaces defined in Core. For example, `PublicModel` depends on `IObservationService` rather than directly on `ObservationService`. The concrete implementation is registered in `Program.cs` and injected through the constructor.

**Advantages**

- The pages do not depend on the database code, so Infrastructure implementations can be altered without changing the pages themselves, provided that the interfaces remain unchanged.
- Each class has a clear place, which makes it easy to find code and divide work in the group.

**Trade-offs**

- There are more projects, interfaces and DTOs than a small app strictly needs, which means increased implementation and maintenance overhead.
- Both business logic and persistence are implemented in `Bison.Infrastructure`. A stricter architecture could separate the business logic into a dedicated application layer. However, given the scope of Bison, we considered this additional separation unnecessary.
  
## Architecture of the deployed application


![Deployment diagram](images/Deployment%20Diagram.png){width=90%}

Bison follows a client-server architecture and is deployed at: <https://bdsagroup23bison-grevhsh8hmhxdzbt.swedencentral-01.azurewebsites.net/>

The user's web browser acts as the client, sending requests to the server and displaying the HTML pages rendered by the server. Communication between the client and the server takes place over HTTPS, with all HTTP requests redirected to HTTPS.

The server runs an ASP.NET Core application hosted on Azure App Service. The application consists of three projects, `Bison.Razor`, `Bison.Infrastructure` and `Bison.Core`, which all run within the same process. 

Data is stored in a SQLite database file, `bison.db`, and accessed through Entity Framework Core. Since SQLite runs within the application process, a separate database server is unnecessary. On startup, the application applies database migrations and seeds the database with example data if necessary. The environment variable `BISONDBPATH` specifies the location of the database file. If the variable is not set, the database file defaults to the system's temporary directory. 

Bison uses GitHub as an external authentication provider through OAuth. When a user chooses to log in with GitHub, the server redirects the browser to GitHub for authorization. Upon approval, GitHub redirects the browser back to the server with an authorization code. The server then exchanges this code for an access token and uses it to retrieve the user's profile and primary verified email address, if available, through the GitHub API.

## User activities

![User activities](images/Activity%20Diagram.png){width=85%}

Guests are initially presented with the public timeline, which displays observations from all users, with up to 32 observations per page. From the public timeline, a guest can:

- View an observation: Selecting an observation opens a separate page displaying the observation along with its comments and proposals.
- Search: The search bar is available on every page and allows guests to search for taxa, users and observations. Selecting a taxon displays all observations associated with that taxon and its subtaxa.
- View a user timeline: Selecting a username opens the user's timeline, which contains all observations posted by that user.
- Register or log in: Guests can register using a username, email address and password, log in using their email address and password, or authenticate through GitHub.

Guests have read-only access to the publicly available content. Forms for creating posts are only visible to logged-in users. If a guest attempts to access the About Me page, they are redirected to the login page.

After logging in from the public timeline, the user returns to the public timeline. Logged-in users have access to all public browsing and searching functionality and can additionally:

- Post an observation: The observation form is available on both the public timeline and the user's own timeline. A description is required, while specifying a taxon and uploading a picture are optional. If a picture is uploaded, the user must select and accept a license.
- Comment: Users can add comments directly on an observation's page.
- Propose a taxon: On the same page, users can suggest a taxon for the observation and provide an explanation for their suggestion.
- View About Me: This page displays the user's username, email address, observations, comments and proposals. Users can also delete their account by selecting "Forget me!" and choose whether to delete their observations or retain them under the name "deleted user".
- Log out: Logging out returns the user to guest status.

## Sequence of functionality and calls through Bison

![Sequence diagram](images/Sequence%20Diagram.png){width=90%}

The diagram shows what happens when a user who is not logged in sends `GET /` to the application.

1. The browser sends the HTTP request `GET /` to ASP.NET Core. The request is routed to the Razor Page `Public`. The user has no login cookie, so the request is treated as anonymous.

2. ASP.NET Core calls `OnGet(page=1)` on `PublicModel`.

3. `PublicModel` calls `GetTaxons` on `ObservationService`, which calls `GetTaxons` on `PostRepository`. The repository runs a `SELECT` on the `Taxons` table in the SQLite database. The rows are returned to the service, which turns them into taxon DTOs.

4. `PublicModel` then calls `GetObservations(1)`. Since there is no search query or taxon filter, the first page is fetched. `PostRepository` first loads the taxa and then queries the `Posts` table, including the associated authors and taxa. The observations are thereafter ordered by timestamp, and up to 32 are returned. The service then converts them into observation DTOs.

5. `PublicModel` returns a `PageResult` to ASP.NET Core, which renders the view `Public.cshtml`. The view calls `UserManager.GetUserId(User)` to determine who is logged in. For an anonymous user, no ID is returned, so no additional user information is retrieved.

6. The finished HTML is returned to the browser as `200 OK`.

7. The browser then sends additional `GET` requests for static files such as CSS and images, which are served by ASP.NET Core's static file middleware.

The diagram contains three kinds of messages: HTTP requests and responses between the browser and ASP.NET Core, C# method calls and return values between application components, and SQL queries and results exchanged with SQLite through Entity Framework Core.

## Own feature: Search

### Purpose and functionality
For our own feature, we chose to implement a search bar accessible from the shared layout. This allows users to search for specific observations, users and taxa without manually browsing the public timeline, ultimately improving the usability of the application.

Upon searching, three categories of search results can be returned: 

- **Taxa:** Partial and exact matches for display names and scientific names, with Danish vernacular names displayed when available. 
- **Users:** Partial and exact matches for public usernames.
- **Observations:** Partial and exact matches for observation descriptions and author names.

Upon clicking a result, the user is directed to the relevant observation, user timeline or taxon search page. Searching is case-insensitive, as capitalization does not affect the results for this feature.

If the search query exactly matches a unique taxon, the user is redirected to a page displaying observations belonging to that taxon and its subtaxa. The observation results follow the application's existing pagination logic, displaying up to 32 observations per page.

### Implementation and architecture
The search bar feature is distributed across several files, each with its respective responsibilities, whilst maintaining the onion architecture:

- `Search.cshtml`: Displays the search results, navigation links and pagination controls.
- `Search.cshtml.cs`: Contains the `SearchModel` class, which handles search requests and retrieves relevant results through the services.
- `Shared/_Layout.cshtml`: Contains the search bar, sending HTTP GET requests with a query parameter, as well as making searching available throughout the application.
- `IObservationService.cs` and `IUserService.cs`: Interfaces defined within `Bison.Core` and injected into `SearchModel` through constructor injection.
- `ObservationService.cs`: Trims the search query, delegates observation searching to `PostRepository` and converts returned observations into `ObservationDTO` objects.
- `PostRepository.cs`: Retrieves observations through Entity Framework Core, including associated authors and taxa. It then orders them by timestamp and performs case-insensitive substring matching and pagination.
- `UserService.cs`: Searches the `Authors` table through `SearchUsers()`, normalizing the query for case-insensitivity and returning matching results.
- `TaxonFilterService.cs`: Implements `ITaxonFilterService` and uses C# code generated from Dafny to filter observations belonging to a selected taxon or its subtaxa.
  
To uphold the onion architecture, separation was maintained between the presentation, infrastructure and core layers. Here dependency inversion through interfaces defined in Core prevented the presentation layer from directly depending on the concrete infrastructure implementations. Furthermore, we attempted to reuse existing services and repositories, avoiding the need for a separate database or search engine, as well as using DTOs to prevent complete domain entities from being exposed directly to the presentation layer.

### Design decisions and limitations
One of the main design considerations was the integration of taxon searching due to the possibility of exact matches, partial matches and subtaxa. We therefore chose to automatically redirect users if the search parameter is a unique exact match. This reduces unnecessary navigation, while also retaining the general search page for partial or ambiguous matches, providing greater flexibility.

Another design decision was the ability to search by both Danish vernacular and scientific names. To maintain consistency throughout the application, Danish vernacular names are displayed wherever available, with scientific names used as a fallback, therefore accommodating users with various levels of taxonomic knowledge.

A performance limitation, however, is that `PostRepository.cs` uses `AsEnumerable()` before performing observation text matching. This means that filtering occurs in memory instead of directly in the database. While this is suitable for the current dataset, as Bison grows, this approach could become inefficient. Therefore, a future improvement could be database-side filtering or a full-text search implementation.

### Development and testing
The feature was incrementally integrated into the application through short-lived feature branches and pull requests, following a trunk-based approach. Firstly, initial searching was implemented in [PR #61](https://github.com/ITU-BDSA2026-GROUP23/Bison/pull/61), followed by username searching in [PR #66](https://github.com/ITU-BDSA2026-GROUP23/Bison/pull/66), taxon searching and pagination in [PR #90](https://github.com/ITU-BDSA2026-GROUP23/Bison/pull/90), and automated tests in [PR #104](https://github.com/ITU-BDSA2026-GROUP23/Bison/pull/104). This approach allowed us to gradually implement the feature whilst maintaining a stable `main` branch.

The feature was tested at several levels:

- **Repository testing:** `SearchObservations_DifferentCase_ReturnsSameResults` verifies that capitalization does not affect the returned observations.
- **HTTP integration testing:**  
  `SearchPage_ScientificTaxonName_ShowsMatchingObservations` verifies that searching by scientific name returns the expected observations.
- **End-to-end testing:** `Search_ObservationResult_OpensObservationDetails` uses Playwright to verify that users can search for an observation and navigate to its page.

Testing at these levels helps identify whether a potential failure comes from the persistence layer, application layer or the user interface itself.

Merging the branch containing testing into `main` triggered the [GitHub Actions workflow](https://github.com/ITU-BDSA2026-GROUP23/Bison/actions/runs/50662053418) as defined in `main_bdsagroup23bison.yml`, which verified Dafny, built the solution and executed the automated tests. Following the success of these steps, the application was automatically deployed to Azure, with a final HTTP request to verify that the deployed application responded successfully.

\clearpage

# Process

## Build, test, release, and deployment

![GitHub Actions workflows](images/Activity%20Diagram%20Workflows.png){width=100%}

Bison uses GitHub Actions to automate the build, testing, release and deployment processes. The diagram illustrates four workflows. The first two relate to the Razor Pages application on `main`, while the remaining two relate to the earlier command-line application on the `bison_cli` branch.

Build and deploy (`main_bdsagroup23bison.yml`) is triggered by pushes and pull requests to `main`, as well as manual execution through `workflow_dispatch`. The workflow consists of two jobs:

- Build: The workflow first verifies the taxon filter written in Dafny and generates the corresponding C# code. It then builds the solution, installs a browser for Playwright and runs the entire test suite, including the end-to-end tests. Finally, the application is published for Linux and uploaded as a build artifact. If any of these steps fail, the application is not deployed.
- Deploy: This job runs exclusively for the `main` branch following a successful build. It downloads the build artifact, authenticates with Azure and deploys the application to Azure App Service. By reusing the published artifact rather than rebuilding the application, the deployed version corresponds to the version that has passed the automated tests. Once deployed, the workflow uses `curl` to verify that the website responds successfully. An unsuccessful response causes the job to fail.

Consequently, every push to `main`, including merged pull requests, results in an automatic deployment provided that the build and tests pass. 

Verify and build Dafny (`dafny.yml`) runs on pull requests and pushes to any branch containing the workflow file, as well as supporting manual execution. It verifies the Dafny filter, generates the corresponding C# code and builds the Razor Pages application. This allows developers to identify verification and build errors on their feature branches before opening a pull request. 

The earlier CLI release workflow (`release.yml`) is triggered when a tag prefixed with `v` is pushed. The workflow builds the solution, runs `dotnet test` and publishes the command-line application for Windows, Linux and macOS. Each platform-specific version is compressed into a ZIP file and attached to a GitHub release. The latest release is `v1.0.3`. As the Razor Pages application is deployed directly using Azure, it has no GitHub releases. 

The `bison_cli` branch contains an additional workflow, `build_and_test.yml`, which builds the solution and runs the test suite on every push to a branch containing the workflow file, as well as on pull requests targeting `main`. 

## Team work
In terms of teamwork in the development process, GitHub Issues were mainly used to divide the project requirements into smaller development tasks. These issues were then organized on the project board, allowing the group to track progress and coordinate development tasks.

![Teamwork workflow](images/Team%20Work-flow.png){width=35%}

The development followed a trunk-based approach using short-lived feature branches to keep `main` consistently up to date, while ensuring new implementations are properly integrated. Incremental commits were therefore performed on these branches, rather than directly modifying `main`, ensuring a functional `main` branch. Pull requests were then used to merge aforementioned branches into `main`, where changes were reviewed and automatically tested before doing so. GitHub Actions supported continuous integration by automatically building and testing changes, while successful merges into `main` triggered automatic deployment to Azure.

An example of this development process was the implementation of the Forget Me (account deletion) feature originally described in [issue #73](https://github.com/ITU-BDSA2026-GROUP23/Bison/issues/73): 

1. The issue contained a user story describing the user's right to delete their account and personal information, alongside acceptance criteria describing how these functions should be handled.
2. After creation, the GitHub issue was assigned to a group member, and upon starting to work on this issue, it was moved to the In progress section of the project board.
3. The initial implementation of the feature was then developed on the branch `forget_me` and later merged into the application through [PR #87](https://github.com/ITU-BDSA2026-GROUP23/Bison/pull/87).
4. Repository and end-to-end tests, including tests covering account deletion, were implemented through [PR #97](https://github.com/ITU-BDSA2026-GROUP23/Bison/pull/97).
5. An anonymization bug involving multiple deleted users was thereafter addressed through [PR #98](https://github.com/ITU-BDSA2026-GROUP23/Bison/pull/98), alongside regression tests verifying the correct anonymization and preservation of other users' posts.
6. Following successful verification, the corrections were merged into `main` and automatically deployed to Azure.

This example demonstrates how the incremental development and automated testing allowed functionality to be introduced, evaluated and improved throughout the project.

![Project board](images/ProjectBoard.png){width=95%}

Throughout the development process, the weekly requirements were divided up into individual issues. At the time of submission, the project board contains 54 completed tasks, with no outstanding tasks in the ToDo or In progress columns.

## How to make Bison work locally

### Prerequisites
The following prerequisites are required to run Bison locally:

- **Git:** Required to clone the repository.
- **.NET 8 SDK:** Required to build and run the application.
- **Internet connection:** Required to restore NuGet dependencies.

No separate database server is required, as Bison uses SQLite. A separate Dafny installation is also unnecessary as the generated C# code is already included in the repository.

### Razor Pages application
Clone the repository and restore the dependencies:

```bash
git clone https://github.com/ITU-BDSA2026-GROUP23/Bison.git
cd Bison
git switch main
dotnet restore
```

Configure local authentication:

```bash
dotnet user-secrets set "Authentication:GitHub:ClientId" "local-test-id" --project Bison.Razor
dotnet user-secrets set "Authentication:GitHub:ClientSecret" "local-test-secret" --project Bison.Razor
```

These placeholder credentials allow the application to be configured without real GitHub credentials. Local registration and login through ASP.NET Identity remain functional, and valid credentials are required to authenticate through GitHub OAuth.

If the HTTPS development certificate is not trusted, run:

```bash
dotnet dev-certs https --trust
```

Thereafter start the application:

```bash
cd Bison.Razor
dotnet run --launch-profile https
```

On first startup, EF Core automatically applies the database migrations, and `DbInitializer` seeds the initial data if necessary. By default, Bison stores the database in the operating system's temporary directory. However, this can be overridden using the `BISONDBPATH` environment variable. 

The application is then accessible at <https://localhost:7102>, where upon opening, the public timeline containing seeded observations will be shown. To access authenticated functionality on a fresh local installation, users must first register an account.

### CLI application
The earlier CLI implementation is instead located on the `bison_cli` branch. If the Razor Pages application is still running, stop it using `Ctrl+C`. If you are still inside the `Bison.Razor` directory, return to the
repository root using `cd ..`.

From the repository root, execute:

```bash
git switch bison_cli
dotnet restore
```

Thereafter you can start the CSV database service:

```bash
cd src/Bison.CSVDBService
dotnet run --launch-profile http
```

In order to interact with the CLI, you must open a second terminal at the repository root and execute:

```bash
dotnet run --project src/Bison.CLI -- read
```

During all interactions with the CLI, the database service must remain running on the original terminal. The CLI communicates with the service through HTTP on port 5090, and in this example, the `read` command displays all stored observations.

## How to run the test suite locally

### Razor Pages tests
All tests for the Razor Pages implementation of Bison are located on the `main` branch, where `Bison.Razor.Tests` uses xUnit, whereas `Bison.Razor.E2ETests` uses NUnit and Playwright. Additionally, Chromium and PowerShell 7 (`pwsh`) are required for browser testing. After the repository has been cloned, run these commands in the terminal from the repository root to prepare the test suite and program.

```bash
git switch main
dotnet restore
dotnet build
```

Install Chromium to run the Playwright tests:

```bash
pwsh test/Bison.Razor.E2ETests/bin/Debug/net8.0/playwright.ps1 install chromium
```

Additionally, Linux users may need to install Playwright's system dependencies:

```bash
pwsh test/Bison.Razor.E2ETests/bin/Debug/net8.0/playwright.ps1 install --with-deps chromium
```

Finally, run the entire test suite:

```bash
dotnet test
```

For the tests to run the application does not need to be started manually, as `BisonServer` automatically starts and stops an application instance using a temporary SQLite database for the end-to-end tests.

### Testing strategy
To test different levels of abstraction and cover a wide range of functionalities and edge cases, several types of testing were implemented:

- `ObservationServiceTests` (Unit): Covering the business logic and input validation using a repository stub.
- `TaxonFilterServiceTests` (Unit / component): Filtering observations by taxa and subtaxa.
- `PostRepositoryTests` (Integration): Database operations, persistence, pagination, searching and account deletion.
- `ApiTests` (HTTP integration): Routing, HTTP responses, authorization and search functionality.
- `EndToEndTests` (UI and end-to-end): Registration, login, posting, commenting, licensing and navigation.

Several testing techniques were applied in order to most accurately test specific cases:

- **Boundary value analysis:** Observation descriptions containing 2,000 and 2,001 characters.
- **Equivalence partitioning:** Valid, empty and whitespace-only descriptions.
- **Security testing:** SQL injection, XSS and unauthorized requests.
- **Accessibility testing:** Axe checks on authenticated and unauthenticated public timelines.
- **Test isolation:** In-memory and temporary SQLite databases prevent tests from interfering with actual application data.
- **Regression testing:** Tests introduced to ensure previously identified bugs do not reappear.

### CLI and fuzz testing
The tests for the earlier CLI application are located on the `bison_cli` branch, where both `Bison.CLI.Tests` and `SimpleDB.Tests` use xUnit. These tests mainly test CLI commands, argument parsing, the HTTP database service and CSV persistence.

From the repository root, execute:

```bash
git switch bison_cli
dotnet restore
dotnet test
```

Any manually started CSV database service should be stopped before running the CLI tests to avoid port conflicts.

Additionally, fuzz testing is implemented in `FuzzTests.cs`, where 100 randomized operations involving observations, comments and proposals are generated. These operations include both valid and invalid taxon identifiers, with a fixed random seed of 42 for reproducibility, while a test oracle allows the comparison of expected results with the actual results. Ultimately, fuzz testing covers combinations of operations that may not be covered by individually written tests.

### Test results
A successful execution of the aforementioned test suites produces a test summary with zero failed or skipped tests. The Razor Pages application has 83 tests, while the CLI and SimpleDB have 24 tests, giving a total of 107 tests across both implementations. Both test suites are also executed by their respective GitHub Actions workflows.

### Testing limitations

- **Test coverage:** Passing all the automated tests does not guarantee that every edge case has been accounted for.
- **Fuzz testing:** Using a fixed random seed provides reproducibility but limits the variety of randomized operation sequences explored. Therefore, multiple seeds could increase this coverage.
- **External authentication:** Local automated tests do not verify the complete GitHub OAuth authentication process.
- **Accessibility:** Axe testing covers authenticated and unauthenticated public timelines, but could also be extended to cover other pages.

\clearpage

# Ethics

## License

The Bison source code is licensed under the MIT License (see `LICENSE` in the repository root).

## LLMs, ChatGPT, Copilot, and others

### Usage and validation
Various AI tools were used during the course of this project, including ChatGPT, Copilot and Claude. These tools were used as aids for various processes, including:

- **Debugging compilation and runtime errors:** Following attempts to manually fix errors, AI was used to create an overview or aid in debugging.
- **Suggesting test cases and edge cases:** Given the size of the project and the number of potential edge cases, AI was used to suggest possible tests.
- **Implementation inspiration:** AI proposed possible implementation methods, as well as providing an overview of how these methods could be incorporated into the current model.
- **Understanding unfamiliar frameworks:** AI was prompted to explain how new and complex frameworks function to gain a better understanding.
- **Helping structure diagrams and documentation:** To understand how to construct appropriate diagrams, how to structure relevant documents and proofread the project report.

In order to validate the correctness of AI-generated materials, they were first reviewed against the existing codebase, assessing logical correctness and suitability. We thereafter ensured that any generated materials to be implemented were fully understood before integration. Changes made to code were validated through compilation, manual testing and automated testing. GitHub Actions provided additional verification by verifying the Dafny specification, generating corresponding C# code, building the solution and running the automated test suite. If throughout this verification, suggestions were seen as incorrect or unsuitable, they were either modified or discarded.

An example of this was when merging licensing and testing branches introduced merge conflicts. Here AI assisted in identifying the affected interfaces, services and tests. The proposed changes were thereafter reviewed according to previous specifications, adapted if necessary, and thereafter compiled and tested to verify the resulting implementation.

### Evaluation of usage
The use of AI came with advantages such as:

- Reduced time spent debugging.
- Identification of additional edge cases.
- Faster understanding of unfamiliar frameworks.

However, it also came with certain disadvantages:

- Some suggestions did not match existing implementations.
- Some solutions introduced additional errors or required substantial rework.
- Reviewing generated materials still required time and technical understanding.

Overall, AI accelerated our development through its ability to provide an overview, aid in understanding and quickly identify potential problems within our program. Nonetheless, human oversight remained especially important to maintain the integrity of the project and assess the correctness of proposed solutions.