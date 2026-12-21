using System.Text.Json.Serialization;
using ParkFlow.Presentation.Infrastructure;
using ParkFlow.Presentation.Realtime;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddSignalR().AddJsonProtocol(options =>
    options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ParkFlowExceptionHandler>();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddParkFlow(builder.Configuration);

var app = builder.Build();

await DatabaseInitializer.InitializeAsync(app.Services, app.Configuration);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseDefaultFiles();
// Güncellenen sayfalar tarayıcının önbelleğinde eski kalmasın.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
});
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<OccupancyHub>("/hubs/occupancy");

app.Run();
