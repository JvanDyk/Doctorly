# Doctorly Queue Message Reader Client

A standalone console application for monitoring and retrieving queue messages from the Doctorly API.

## Overview

This client connects to the Doctorly API to retrieve and display queue message statistics and pending messages. It provides real-time monitoring of the queue system with automatic API availability detection.

## Features

- **API-based Queue Monitoring**: Retrieves queue data via REST API endpoints
- **Automatic Availability Detection**: Polls the API every 30 seconds to detect when it becomes available
- **Queue Statistics**: Displays counts of pending, processing, completed, and failed messages
- **Pending Message Details**: Shows detailed information about pending messages including payload and retry counts
- **Interactive Console**: Press ENTER to refresh, 'Q' to quit

## Prerequisites

- .NET 5.0 SDK or runtime
- Doctorly API running on `http://localhost:5000`

## Building

```bash
dotnet build client/Doctorly.Client.csproj
```

## Running

```bash
dotnet run --project client/Doctorly.Client.csproj
```

Or run the compiled executable:

```bash
./client/bin/Debug/net5.0/Doctorly.Client.exe
```

## API Endpoints Used

The client uses the following API endpoints:

- `GET /api/queue/statistics` - Get queue statistics (pending, processing, completed, failed counts)
- `GET /api/queue/pending` - Get list of pending queue messages

## Configuration

The API base URL is hardcoded to `http://localhost:5000`. To change this, modify the `ApiBaseUrl` constant in `Program.cs`:

```csharp
private const string ApiBaseUrl = "http://localhost:5000";
```

## Usage

1. Start the Doctorly API:
   ```bash
   dotnet run --project src/Doctorly.API/Doctorly.API.csproj
   ```

2. Run the client:
   ```bash
   dotnet run --project client/Doctorly.Client.csproj
   ```

3. The client will display:
   ```
   ===========================================
      Doctorly Queue Message Reader
   ===========================================

   Connecting to API at http://localhost:5000...
   ```

4. Wait for the API to become available (you'll see a dot printed for each polling attempt):
   ```
   ✅ API is now available!
   Press ENTER to read queue messages
   Press 'Q' to quit
   ```

5. Press ENTER to view queue statistics and pending messages
6. Press 'Q' to exit

## Solution File

A separate solution file is provided for the client:

```bash
dotnet build client/Doctorly.Client.sln
dotnet run --project client/Doctorly.Client.sln
```

This allows the client to be built and run independently from the main Doctorly solution.

## Architecture

The client is a standalone .NET 5.0 console application with minimal dependencies:
- `System.Net.Http.Json` - For JSON serialization of API responses

It does not depend on the Doctorly.Infrastructure or other domain projects, making it truly independent and deployable separately.
