using System;
using System.Linq;
using Doctorly.API;
using Doctorly.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Doctorly.Tests.IntegrationTests
{
    public class TestWebApplicationFactory : WebApplicationFactory<Startup>
    {
        private static readonly string DoctorlyDbName = $"DoctorlyTestDb_{Guid.NewGuid()}";
        private static readonly string QueueDbName = $"QueueTestDb_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Test");
            
            builder.ConfigureServices(services =>
            {
                var doctorlyDbDescriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<DoctorlyDbContext>));

                if (doctorlyDbDescriptor != null)
                {
                    services.Remove(doctorlyDbDescriptor);
                }

                var queueDbDescriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<QueueDbContext>));

                if (queueDbDescriptor != null)
                {
                    services.Remove(queueDbDescriptor);
                }

                var hostedServiceDescriptor = services.FirstOrDefault(
                    d => d.ServiceType == typeof(IHostedService));

                if (hostedServiceDescriptor != null)
                {
                    services.Remove(hostedServiceDescriptor);
                }

                services.AddDbContext<DoctorlyDbContext>(options =>
                {
                    options.UseInMemoryDatabase(DoctorlyDbName);
                });

                services.AddDbContext<QueueDbContext>(options =>
                {
                    options.UseInMemoryDatabase(QueueDbName);
                });

                var sp = services.BuildServiceProvider();

                using (var scope = sp.CreateScope())
                {
                    var scopedServices = scope.ServiceProvider;
                    var doctorlyDb = scopedServices.GetRequiredService<DoctorlyDbContext>();
                    var queueDb = scopedServices.GetRequiredService<QueueDbContext>();

                    doctorlyDb.Database.EnsureCreated();
                    queueDb.Database.EnsureCreated();
                }

                services.Configure<HostOptions>(opts => opts.ShutdownTimeout = TimeSpan.FromSeconds(5));
            });
        }
    }
}
