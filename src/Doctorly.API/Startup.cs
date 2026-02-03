using Doctorly.API.Middleware;
using Doctorly.Application.Services;
using Doctorly.Application.Validators;
using Doctorly.Domain.Repositories;
using Doctorly.Domain.Services;
using Doctorly.Infrastructure.Persistence;
using Doctorly.Infrastructure.Repositories;
using Doctorly.Infrastructure.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;

namespace Doctorly.API
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDbContext<DoctorlyDbContext>(options =>
                options.UseSqlite(Configuration.GetConnectionString("DoctorlyDb") ?? "Data Source=doctorly.db"));

            services.AddDbContext<QueueDbContext>(options =>
                options.UseSqlite(Configuration.GetConnectionString("QueueDb") ?? "Data Source=queue.db"));

            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ICalendarEventRepository, CalendarEventRepository>();
            services.AddScoped<IQueueRepository, QueueRepository>();

            services.AddScoped<INotificationService, EmailNotificationService>();
            services.AddScoped<IQueueService, QueueService>();

            services.AddScoped<UserService>();
            services.AddScoped<EventService>();

            services.AddScoped<CreateUserCommandValidator>();
            services.AddScoped<CreateEventCommandValidator>();
            services.AddScoped<UpdateEventCommandValidator>();
            services.AddScoped<RespondToEventCommandValidator>();

            // Commented out - only client should consume queue messages
            // services.AddHostedService<QueueProcessorService>();

            services.AddControllers();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo 
                { 
                    Title = "Doctorly Calendar API", 
                    Version = "v1",
                    Description = "A professional calendar and appointment scheduling API with CQRS and persistent queue framework",
                    Contact = new OpenApiContact
                    {
                        Name = "Doctorly Team"
                    }
                });
            });

            services.AddCors(options =>
            {
                options.AddDefaultPolicy(builder =>
                {
                    builder.AllowAnyOrigin()
                           .AllowAnyMethod()
                           .AllowAnyHeader();
                });
            });
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            using (var scope = app.ApplicationServices.CreateScope())
            {
                var doctorlyDb = scope.ServiceProvider.GetRequiredService<DoctorlyDbContext>();
                var queueDb = scope.ServiceProvider.GetRequiredService<QueueDbContext>();
                
                if (!env.IsEnvironment("Test"))
                {
                    doctorlyDb.Database.Migrate();
                    queueDb.Database.Migrate();
                }
            }

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(c => 
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Doctorly Calendar API v1");
                });
            }

            app.UseHttpsRedirection();

            app.UseMiddleware<ErrorHandlingMiddleware>();

            app.UseRouting();

            app.UseCors();

            //app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }
    }
}
