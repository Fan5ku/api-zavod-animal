using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Data;

Env.TraversePath().Load();

var cs = $"Server={Environment.GetEnvironmentVariable("DB_HOST")};"
       + $"Port={Environment.GetEnvironmentVariable("DB_PORT")};"
       + $"Database={Environment.GetEnvironmentVariable("DB_NAME")};"
       + $"User={Environment.GetEnvironmentVariable("DB_USER")};"
       + $"Password={Environment.GetEnvironmentVariable("DB_PASSWORD")};";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt => opt.UseMySQL(cs));
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("VueClient", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

app.UseCors("VueClient");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();