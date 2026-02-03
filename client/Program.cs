using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Doctorly.Client
{
    class Program
    {
        private static bool _apiAvailable = false;
        private const string ApiBaseUrl = "http://localhost:5000";
        private const int PollingIntervalSeconds = 30;
        private static readonly HttpClient _httpClient = new HttpClient();

        static async Task Main(string[] args)
        {
            Console.WriteLine("===========================================");
            Console.WriteLine("   Doctorly Queue Message Reader");
            Console.WriteLine("===========================================");
            Console.WriteLine();
            Console.WriteLine($"Connecting to API at {ApiBaseUrl}...");
            Console.WriteLine();

            var cts = new CancellationTokenSource();
            var pollingTask = PollApiAvailabilityAsync(cts.Token);

            while (true)
            {
                try
                {
                    var input = Console.Read();
                    var key = (char)input;

                    if (char.ToUpper(key) == 'Q')
                    {
                        Console.WriteLine("Exiting...");
                        cts.Cancel();
                        break;
                    }

                    if (key == '\n' || key == '\r')
                    {
                        if (_apiAvailable)
                        {
                            await ReadQueueMessagesAsync();
                        }
                        else
                        {
                            Console.WriteLine();
                            Console.WriteLine("⚠️  API is not available yet. Waiting for connection...");
                            Console.WriteLine();
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error reading input: {ex.Message}");
                    await Task.Delay(1000);
                }
            }

            try
            {
                await pollingTask;
            }
            catch (OperationCanceledException)
            {
                // Expected when cancellation is requested
            }
        }

        static async Task PollApiAvailabilityAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var response = await _httpClient.GetAsync($"{ApiBaseUrl}/api/queue/statistics", cancellationToken);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        if (!_apiAvailable)
                        {
                            _apiAvailable = true;
                            Console.WriteLine();
                            Console.WriteLine("✅ API is now available!");
                            Console.WriteLine("Press ENTER to read queue messages");
                            Console.WriteLine("Press 'Q' to quit");
                            Console.WriteLine();
                        }
                    }
                    else
                    {
                        throw new HttpRequestException($"API returned status {response.StatusCode}");
                    }
                }
                catch
                {
                    if (_apiAvailable)
                    {
                        _apiAvailable = false;
                        Console.WriteLine();
                        Console.WriteLine("❌ API connection lost. Retrying in 30 seconds...");
                        Console.WriteLine();
                    }
                    else
                    {
                        Console.Write(".");
                    }
                }

                try
                {
                    await Task.Delay(PollingIntervalSeconds * 1000, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        static async Task ReadQueueMessagesAsync()
        {
            try
            {
                Console.WriteLine();
                Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Reading queue messages from API...");
                Console.WriteLine(new string('-', 80));

                // Get queue statistics
                var statsResponse = await _httpClient.GetAsync($"{ApiBaseUrl}/api/queue/statistics");
                if (!statsResponse.IsSuccessStatusCode)
                {
                    throw new HttpRequestException($"Failed to get statistics: {statsResponse.StatusCode}");
                }

                var stats = await statsResponse.Content.ReadFromJsonAsync<QueueStatistics>();

                Console.WriteLine($"📊 QUEUE STATISTICS:");
                Console.WriteLine($"   Pending:    {stats.PendingCount} messages");
                Console.WriteLine($"   Processing: {stats.ProcessingCount} messages");
                Console.WriteLine($"   Completed:  {stats.CompletedCount} messages");
                Console.WriteLine($"   Failed:     {stats.FailedCount} messages");
                Console.WriteLine();

                // Get pending messages
                if (stats.PendingCount > 0)
                {
                    var pendingResponse = await _httpClient.GetAsync($"{ApiBaseUrl}/api/queue/pending");
                    if (pendingResponse.IsSuccessStatusCode)
                    {
                        var pendingMessages = await pendingResponse.Content.ReadFromJsonAsync<List<QueueMessage>>();
                        
                        if (pendingMessages?.Count > 0)
                        {
                            Console.WriteLine("⏳ PENDING MESSAGES:");
                            foreach (var msg in pendingMessages)
                            {
                                Console.WriteLine($"   [{msg.Id}] {msg.MessageType} | Created: {msg.CreatedAt:yyyy-MM-dd HH:mm:ss} | Retry: {msg.RetryCount}/{msg.MaxRetries}");
                                if (msg.Payload?.Length > 100)
                                    Console.WriteLine($"      Payload: {msg.Payload.Substring(0, 100)}...");
                                else
                                    Console.WriteLine($"      Payload: {msg.Payload}");
                            }
                            Console.WriteLine();
                        }
                    }
                }

                Console.WriteLine(new string('-', 80));
                Console.WriteLine("Press ENTER to refresh, 'Q' to quit");
            }
            catch (Exception ex)
            {
                _apiAvailable = false;
                Console.WriteLine();
                Console.WriteLine($"❌ Error reading queue: {ex.Message}");
                Console.WriteLine("Retrying in 30 seconds...");
                Console.WriteLine();
            }
        }

        public class QueueStatistics
        {
            public int PendingCount { get; set; }
            public int ProcessingCount { get; set; }
            public int CompletedCount { get; set; }
            public int FailedCount { get; set; }
        }

        public class QueueMessage
        {
            public Guid Id { get; set; }
            public string MessageType { get; set; }
            public string Payload { get; set; }
            public int Status { get; set; }
            public int RetryCount { get; set; }
            public int MaxRetries { get; set; }
            public string ErrorMessage { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? ScheduledAt { get; set; }
            public DateTime? ProcessedAt { get; set; }
        }
    }
}
