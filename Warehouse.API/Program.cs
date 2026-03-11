
using Hangfire;
using Hangfire.Dashboard;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using System.Security.Claims;
using System.Text;
using Warehouse.Domain.Entities;
using Warehouse.Infrastructure;
using Warehouse.Infrastructure.BackgroundJobs;
using Warehouse.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();


builder.Services.AddSwaggerGen(c => {
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "WareStack 3PL WMS API",
        Version = "v1",
        Description = "3PL Warehouse Management System — Dhaka, Bangladesh"
    });
    c.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "JWT Authorization header using the Bearer scheme."
    });
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("bearer", document)] = []
    });
});

builder.Services.AddDbContext<WmsDbContext>(opts =>
    opts.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.CommandTimeout(120)
            .EnableRetryOnFailure(3)
    )
);



// ── CORS ──────────────────────────────────────────────────────────
builder.Services.AddCors(opts =>
    opts.AddPolicy("WMSPolicy", p => p
        .WithOrigins(
            "http://localhost:3000",  // React dev
            "http://localhost:5173",  // Vite dev
            "https://yourdomain.com"
        )
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()
    )
);

var webRootPath = builder.Environment.WebRootPath;
if (string.IsNullOrEmpty(webRootPath))
{
    webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
}
if (!Directory.Exists(webRootPath))
{
    Directory.CreateDirectory(webRootPath);
}

builder.Services.AddInfrastructure(builder.Configuration, webRootPath);



builder.Services.AddMemoryCache();
builder.Services.AddResponseCompression();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    //app.MapOpenApi();
    //app.MapScalarApiReference(options =>
    //{
    //    options.Title = "WareFlow API";
    //});

    app.UseSwagger();
    app.UseSwaggerUI(c => {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "WareStack 3PL WMS v1");
        c.RoutePrefix = "swagger";
        c.DisplayRequestDuration();
    });
}
app.UseHttpsRedirection();
app.UseCors("WMSPolicy");
app.UseAuthorization();
//app.UseAuthentication();

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireAuthFilter() }

});
// ── Register recurring CRON jobs ─────────────────────────────────
WMSScheduledJobs.RegisterRecurringJobs();

// ── Auto-migrate on startup ───────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WmsDbContext>();
    await db.Database.MigrateAsync();

    // Seed default admin user if not exists
    if (!await db.Users.AnyAsync())
    {
        db.Users.Add(new User()
        {
            Username = "admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@1234"),
            FullName = "System Administrator",
            Email = "admin@warehouse.com",
            Role = "SuperAdmin"
        });
        await db.SaveChangesAsync();
        Console.WriteLine("✅ Default admin created: admin / Admin@1234");
    }
}



app.MapControllers();

app.Run();

// ── Hangfire auth filter ──────────────────────────────────────────
public class HangfireAuthFilter : Hangfire.Dashboard.IDashboardAuthorizationFilter
{
    public bool Authorize(Hangfire.Dashboard.DashboardContext ctx)
    {
        var http = ctx.GetHttpContext();
        return http.User.Identity?.IsAuthenticated == true &&
               http.User.IsInRole("SuperAdmin");
    }
}
