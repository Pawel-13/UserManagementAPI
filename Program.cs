using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Collections.Generic;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UserManagementAPI.Models;
using UserManagementAPI.Repositories;
using UserManagementAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JsonOptions>(opts =>
{
    opts.SerializerOptions.PropertyNamingPolicy = null;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();

var app = builder.Build();

// Add comprehensive error handling middleware (should be first in pipeline)
app.UseMiddleware<ErrorHandlingMiddleware>();

// Add token validation middleware for authentication
app.UseMiddleware<TokenValidationMiddleware>();

// Add HTTP request/response logging middleware (as last middleware)
app.UseMiddleware<HttpLoggingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => Results.Ok(new { Service = "UserManagementAPI", Version = "1.0" }));

app.MapGet("/users", async (IUserRepository repo, int? page, int? pageSize) =>
{
    var users = await repo.GetAllAsync();
    if (page.HasValue && pageSize.HasValue)
    {
        var p = page.Value < 1 ? 1 : page.Value;
        var ps = Math.Clamp(pageSize.Value, 1, 100);
        var skip = (p - 1) * ps;
        var paged = users.Skip(skip).Take(ps);
        return Results.Ok(paged);
    }
    return Results.Ok(users);
});

app.MapGet("/users/{id:guid}", async (IUserRepository repo, Guid id) =>
{
    var user = await repo.GetByIdAsync(id);
    return user is not null ? Results.Ok(user) : Results.NotFound();
});

app.MapPost("/users", async (IUserRepository repo, CreateUserRequest req) =>
{
    var validation = Validate(req);
    if (validation is not null) return validation;

    var user = new User
    {
        Id = Guid.NewGuid(),
        FirstName = req.FirstName,
        LastName = req.LastName,
        Email = req.Email,
        CreatedAt = DateTime.UtcNow
    };

    var created = await repo.CreateAsync(user);
    return Results.Created($"/users/{created.Id}", created);
});

app.MapPut("/users/{id:guid}", async (IUserRepository repo, Guid id, UpdateUserRequest req) =>
{
    var validation = Validate(req);
    if (validation is not null) return validation;

    var existing = await repo.GetByIdAsync(id);
    if (existing is null) return Results.NotFound();

    existing.FirstName = req.FirstName;
    existing.LastName = req.LastName;
    existing.Email = req.Email;

    var updated = await repo.UpdateAsync(existing);
    return updated ? Results.Ok(existing) : Results.StatusCode(500);
});

app.MapDelete("/users/{id:guid}", async (IUserRepository repo, Guid id) =>
{
    var deleted = await repo.DeleteAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound();
});

app.Run();

static IResult? Validate<T>(T model)
{
    var validationContext = new ValidationContext(model!);
    var validationResults = new List<ValidationResult>();
    if (!Validator.TryValidateObject(model!, validationContext, validationResults, true))
    {
        var errors = validationResults
            .SelectMany(r => r.MemberNames.Select(m => new { Field = m, Error = r.ErrorMessage }))
            .GroupBy(x => x.Field)
            .ToDictionary(g => g.Key ?? "", g => g.Select(x => x.Error).Where(s => s != null).ToArray());

        return Results.BadRequest(new { Errors = errors });
    }

    return null;
}

public partial class Program { }


