using Api.Endpoints;
using Core.Abstractions;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var rawConnectionString = builder.Configuration.GetConnectionString("AppDb")
    ?? "Data Source=data/app.db";

var connectionStringBuilder = new SqliteConnectionStringBuilder(rawConnectionString);
if (!Path.IsPathRooted(connectionStringBuilder.DataSource))
{
    var fullPath = Path.Combine(builder.Environment.ContentRootPath, connectionStringBuilder.DataSource);
    var directory = Path.GetDirectoryName(fullPath);
    if (!string.IsNullOrWhiteSpace(directory))
    {
        Directory.CreateDirectory(directory);
    }

    connectionStringBuilder.DataSource = fullPath;
}

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionStringBuilder.ConnectionString));
builder.Services.AddScoped<ICatalogStore, EfCatalogStore>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapProductEndpoints();

app.Run();