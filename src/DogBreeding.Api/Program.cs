using DogBreeding.Application.Interfaces;
using DogBreeding.Application.Interfaces.Repositories;
using DogBreeding.Application.Services;
using DogBreeding.Infrastructure.Persistence;
using DogBreeding.Infrastructure.Repositories;
using DogBreeding.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using DogBreeding.Api.Middleware;
using DogBreeding.Api.Services;
using DogBreeding.Api.Swagger;


var builder = WebApplication.CreateBuilder(args);



// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<BreederIdHeaderFilter>();
    
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
            .WithMethods("GET", "POST", "OPTIONS")
            .WithHeaders("Content-Type", "X-Breeder-Id");
    });
});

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

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IBreederContext, HttpBreederContext>();


var app = builder.Build();

// Автоматичне застосування міграцій при старті.
// TODO: У production так НЕ роблять — накатування міграцій зазвичай виносять
// в окремий, контрольований крок деплою (CI/CD pipeline), оскільки паралельний
// запуск кількох інстансів застосунку може призвести до конфліктів при
// одночасній спробі застосувати одну й ту саму міграцію. Зроблено саме так
// у цьому тестовому завданні свідомо, тому що умова explicitly вимагає
// "Код має успішно білдитися і запускатися" одразу після клонування
// репозиторію, без ручних кроків з боку перевіряючого.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseRouting(); 

app.UseCors("FrontendPolicy");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseMiddleware<BreederContextMiddleware>(); 

app.UseAuthorization();

app.MapControllers();

app.Run();