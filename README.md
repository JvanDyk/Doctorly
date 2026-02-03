# Doctorly Calendar API

A calendar and appointment scheduling API with CQRS architecture and custom persistent queue system.

# 1. Thoughts
After reading all the requirements and spending some time to think about the solution. 

I decided to implement a CLEAN .Net Architecture to handle the complexity of the system and to have layered seperation of concerns to ensure scalability, maintainability, and testability.

The architecture will consist of the following layers:

- Presentation Layer: ASP.NET Core Web API
- Application Layer: CQRS, Commands, Queries, DTOs, application services
- Domain Layer: Entities, Interfaces, and Value Objects
- Infrastructure Layer: Persistence (DBContext), Migration scripts, Repositories, and infrastructure Services

Note:
There are 2 main features in the system that needs to be developed:
1. Booking Events
2. System sending Notifications

I decided to use CQRS pattern to allow for better independent scaling by also leveraging the command pattern, 
it allows the system to capture requests as objects,
that encapsulates all the information of the request into an object,
that can be pass the request as a method argument, delay or queue a request's execution, 
and support undoable operations.

I also decided that to use a SQLite database in this case, perhaps not the best option for production use,
but it's good for a proof of concept and for testing purposes.
Its small file size and ease of use, allows for quick iteration and testing.
And essentially I wanted to create my own custom queueing system, that follows the database ACID principles.
That data being queued is also being persisted in the SQLite database for ensuring:
A - Atomicity - allows for all or nothing transactions
B - Consistency - Transactions completes or previous state is returned
C - Isolation - Transactions are isolated from each other
D - Durability - Completed transactions are saved securely.
This will help us keep the queue system reliable and consistent and always in the correct state even if had stop or shut down unexpectedly.
The idea was also to potentially scale the queue with differnt instances with a load balancer and one of the question that was asked is how could we deal with the updates to this system that occur on the same event entity:
My answer to this question is that with CQRS we could track the events that are being processed to ensure no duplicated process occurs, which could happen if there are multiple instances processing the same event.
The POST request already caters for idempotency by using the EventId as a unique identifier on one service. 
The queue system should also keep the system events history to ensure that we can track the events that are being processed and completed.

Perhaps another considerable idea could be to scale database per user, to manage the user's data or notifcation data seperately. This could potentially help with load on the queue, if you wanted to perhaps create a solution where you only send notifcations to users who are online and for intermittent notifications, then you would also need a mechanism to onload users data on the queue again once they come online.
I know there is also the solution of not using a queue at all and just basically query the user's notification data via fetching the data via an api every 1 hour perhaps. But this is a different solution than to send an email notification.

Attendees of an event should be notified when an event is created, updated or deleted.

I also added some basic validation to the system to ensure that the data is valid and that the system is in a consistent state.
Like user email validation and perhaps phone number validation, event end date validation as well as valid attendees.
I also added a ErrorHandlingMiddleware to the system to handle exceptions and return a consistent error response.

I've implemented the architecture, the database and the custom queueing system.
I created Unit tests as well as Integration tests to ensure the system is working as expected.
I added the nswag generation to create api documentation for the public APIs.
I also created a simple client to test the queue system.

I've also added NX via node.js to have simpler commands for running the different projects and perhaps combination of projects for easy of use.

I was going to provide commit messages, like initialize, Add this and that and testing and the queue and so on, but the instruction at the earlier bullet point clearly stated: 
When you are finished, push your repo to Github etc. or zip it up and 
send it to us. You will need to send us an email with a link to the repo. 

Also did some manual testing like adding users, adding events, testing the with the client, at moment, I left it to not consume the queue.

Later on with a more production ready solution, you can add SMTP server configurations to send emails or create other implementations to handle notification consumption.


# 2. Commands

**Nx (Node.js):**
```bash
npm install
npm run build:api
npm run build:client
npm run build:sdk
npm run start:api
npm run start:client
npm test
```

**Direct .NET:**
```bash
dotnet build src/Doctorly.API/Doctorly.API.csproj
dotnet build client/Doctorly.Client.csproj
dotnet build src/Doctorly.Client.SDK/Doctorly.Client.SDK.csproj
dotnet run --project src/Doctorly.API/Doctorly.API.csproj
dotnet run --project client/Doctorly.Client.csproj
dotnet test tests/Doctorly.Tests/Doctorly.Tests.csproj
```

Swagger: http://localhost:5000/swagger


