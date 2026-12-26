using Microsoft.EntityFrameworkCore;
using service_TODO_list.Data;
using service_TODO_list.Extensions;
using service_TODO_list.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCorrelationId();
builder.Services.AddApiServices(builder.Configuration);
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddDomainServices();
builder.Services.AddMessaging(builder.Configuration, typeof(Program).Assembly);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

using var scope = app.Services.CreateScope();
var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
await dbContext.Database.MigrateAsync();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();