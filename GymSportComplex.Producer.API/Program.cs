using GymSportComplex.Producer.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();

// Реєструємо публікатор подій RabbitMQ
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

// Увімкнення статичних файлів для клієнтського UI (wwwroot/index.html)
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthorization();
app.MapControllers();

// Запуск на порту 5106
app.Run(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://localhost:5106");