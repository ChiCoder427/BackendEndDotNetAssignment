using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using BackEndActivity1.Models;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
	errorApp.Run(async context =>
	{
		context.Response.StatusCode = StatusCodes.Status500InternalServerError;
		context.Response.ContentType = "application/json";
		await context.Response.WriteAsJsonAsync(new { Error = "An unexpected error occurred." });
	});
});

app.Use(async (context, next) =>
{
	if (!context.Request.Headers.TryGetValue("X-TEST-TOKEN", out var token) || token != "TEST-TOKEN")
	{
		context.Response.StatusCode = StatusCodes.Status401Unauthorized;
		context.Response.ContentType = "application/json";
		await context.Response.WriteAsJsonAsync(new { Error = "Missing or invalid X-TEST-TOKEN." });
		return;
	}

	await next();
});

app.Use(async (context, next) =>
{
	var method = context.Request.Method;
	var path = context.Request.Path;

	await next();

	var statusCode = context.Response.StatusCode;
	app.Logger.LogInformation("{Method} {Path} responded {StatusCode}", method, path, statusCode);
});

// In-memory store for users
var users = new ConcurrentDictionary<int, User>();
var nextId = 0;

app.MapGet("/users", () => Results.Ok(users.Values));

app.MapGet("/users/{id:int}", (int id) =>
{
	return users.TryGetValue(id, out var user) ? Results.Ok(user) : Results.NotFound();
});

app.MapPost("/users", (CreateUserDto dto) =>
{
	if (string.IsNullOrWhiteSpace(dto.Name))
	{
		return Results.BadRequest(new { Error = "Name is required." });
	}

	if (!IsValidEmail(dto.Email))
	{
		return Results.BadRequest(new { Error = "Email is invalid." });
	}

	var id = Interlocked.Increment(ref nextId);
	var user = new User(id, dto.Name, dto.Email);
	users[id] = user;
	return Results.Created($"/users/{id}", user);
});

app.MapPut("/users/{id:int}", (int id, CreateUserDto dto) =>
{
	if (!users.ContainsKey(id)) return Results.NotFound();

	if (string.IsNullOrWhiteSpace(dto.Name))
	{
		return Results.BadRequest(new { Error = "Name is required." });
	}

	if (!IsValidEmail(dto.Email))
	{
		return Results.BadRequest(new { Error = "Email is invalid." });
	}

	var updated = new User(id, dto.Name, dto.Email);
	users[id] = updated;
	return Results.Ok(updated);
});

app.MapDelete("/users/{id:int}", (int id) =>
{
	return users.TryRemove(id, out var removed) ? Results.Ok(removed) : Results.NotFound();
});

static bool IsValidEmail(string? email)
{
	return !string.IsNullOrWhiteSpace(email) && new EmailAddressAttribute().IsValid(email);
}

app.Run();
