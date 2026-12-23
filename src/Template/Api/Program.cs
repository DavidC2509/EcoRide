using ControllerCqrs;
using Template.Api.Endpoints;
using Template.Api.Extensions;
using Template.Command;
using Template.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureResponseCaching();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCqrsExceptionHandling();

var connectionString = builder.Configuration.GetConnectionString("TemplateDatabase")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'TemplateDatabase'.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddApplication();
builder.ConfigureSwagger();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapTemplate();

// Aplicar migraciones solo en Development:
// using (var scope = app.Services.CreateScope())
// {
//     await scope.ServiceProvider.GetRequiredService<DataBaseContext>().Database.MigrateAsync();
// }

app.Run();
