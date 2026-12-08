# krapka
Developer Tools

## Prerelease libraries

| Package | Responsibility |
| --- | --- |
| [KrapkaNet.EntityFramework.Migrations](src/Net/EntityFramework/KrapkaNet.EntityFramework.Migrations/README.md) | Apply migrations and check schema readiness for a registered EF Core context. |
| [KrapkaNet.Handling.Abstractions](src/Net/Handling/KrapkaNet.Handling.Abstractions/README.md) | Typed handlers and their execution context. |
| [KrapkaNet.Handling.Commands](src/Net/Handling/KrapkaNet.Handling.Commands/README.md) | Dispatch commands and handle acceptance and execution. |
| [KrapkaNet.Handling.Requests.Abstractions](src/Net/Handling/KrapkaNet.Handling.Requests.Abstractions/README.md) | Declare request handlers, HTTP verbs, route aliases and resource IDs. |
| [KrapkaNet.Handling.Requests.AspNetCore](src/Net/Handling/KrapkaNet.Handling.Requests.AspNetCore/README.md) | Discover handlers and bind HTTP requests to Minimal API endpoints. |
| [KrapkaNet.Messaging.Abstractions](src/Net/Messaging/KrapkaNet.Messaging.Abstractions/README.md) | Contracts for bus clients, workers, publishers and message routing. |
| [KrapkaNet.Messaging.RabbitMq](src/Net/Messaging/KrapkaNet.Messaging.RabbitMq/README.md) | Manage RabbitMQ connections, confirmed publishing and consumer acknowledgements. |
| [KrapkaNet.Workers.Hosting](src/Net/Workers/KrapkaNet.Workers.Hosting/README.md) | Run background workers with readiness checks and a dependency injection scope for each delivery. |

Declare GET and POST independently. Add `IByIdRequest` when the request identifies a resource in the URL. The ASP.NET Core mapper combines the route ID with the JSON body for an item POST. [Request handler examples](src/Net/Handling/KrapkaNet.Handling.Requests.AspNetCore/README.md)

## Preview packages

The Build workflow tests each pull request from this repository, tags its validated commit, and uploads a `packages-<tag>` artifact. Attach its NuGet packages and symbols to a draft GitHub prerelease on the same tag, or run **Prepare GitHub prerelease** from the default branch with the validated PR tag to build and attach its packages automatically. Publishing the draft triggers **Release to NuGet**, which verifies the attached packages and pushes them to NuGet.org using trusted publishing.

To publish an existing GitHub prerelease or retry an interrupted upload, run **Release to NuGet** and enter its tag. The workflow reuses the attached files. Consumers can select **Include prerelease** in NuGet Package Manager or specify the exact version in a package reference.
