using Microsoft.EntityFrameworkCore;
using CarParkManager.Data;
using CarParkManager.Models;
using CarParkManager.Services;

var builder = WebApplication.CreateBuilder(args);

// add services to container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// add entity framework with in-memory database
builder.Services.AddDbContext<ParkingContext>(options =>
    options.UseInMemoryDatabase("ParkingDb"));

// add application services
builder.Services.AddScoped<IParkingService, ParkingService>();

var app = builder.Build();

// configure http request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// initialize the in-memory database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ParkingContext>();
    await context.Database.EnsureCreatedAsync();
}

app.Run();
