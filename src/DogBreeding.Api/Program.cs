using DogBreeding.Application.Interfaces;
using DogBreeding.Application.Interfaces.Repositories;
using DogBreeding.Application.Services;
using DogBreeding.Infrastructure.Persistence;
using DogBreeding.Infrastructure.Repositories;
using DogBreeding.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using DogBreeding.Api.Middleware;



var builder = WebApplication.CreateBuilder(args);



// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// --- Infrastructure: DbContext ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- Infrastructure: Repositories & UnitOfWork ---
builder.Services.AddScoped<ILitterRepository, LitterRepository>();
builder.Services.AddScoped<IBreederBenefitRepository, BreederBenefitRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// --- Infrastructure: External services ---
builder.Services.AddScoped<INotificationService, ConsoleNotificationService>();

// --- Application: Services ---
builder.Services.AddScoped<ILitterPublishService, LitterPublishService>();

builder.Services.AddScoped<ILitterQueryService, LitterQueryService>();

// TODO: при розростанні застосунку варто винести реєстрацію кожного шару
// в окремі extension-методи (AddApplication() в Application-проєкті,
// AddInfrastructure() в Infrastructure-проєкті), щоб Program.cs не перетворювався
// на звалище реєстрацій з десятків сервісів і не порушував межі шарів
// (Api не мав би напряму знати про конкретні реалізації репозиторіїв).

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();