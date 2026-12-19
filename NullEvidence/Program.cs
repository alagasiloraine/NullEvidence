using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using NullEvidence.Data;
using NullEvidence.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<GameService>();
builder.Services.AddScoped<InvestigatorProfileService>();
builder.Services.AddScoped<CaseScope>();
builder.Services.AddScoped<CaseProgressionService>();
builder.Services.AddScoped<CaseService>();
builder.Services.AddScoped<InvestigationService>();
builder.Services.AddScoped<NullEvidence.Services.Query.CaseQueryReader>();
builder.Services.AddScoped<QueryExecutionService>();
builder.Services.AddScoped<EvidenceService>();
builder.Services.AddScoped<StoryEventService>();
builder.Services.AddScoped<AccusationService>();
var paths = new DatabasePaths(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddSingleton(paths);
builder.Services.AddDbContext<GameDbContext>(options => options.UseSqlite(paths.GameConnectionString));
builder.Services.AddScoped<GameDatabaseInitializer>();
builder.Services.AddScoped<CaseDatabaseInitializer>();
builder.Services.AddScoped<CaseConnectionFactory>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<GameDatabaseInitializer>().InitializeAsync();
    await scope.ServiceProvider.GetRequiredService<CaseDatabaseInitializer>().InitializeAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.Use(async (context, next) =>
{
    var controller = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>()?.ControllerName;
    if (controller is "Investigation" or "Query" or "Evidence" or "Story" or "Accusation")
    {
        var caseId = context.Request.RouteValues["caseId"] as string ?? CaseCatalog.First;
        var cases = context.RequestServices.GetRequiredService<CaseService>();
        var scope = context.RequestServices.GetRequiredService<CaseScope>();
        if (!await cases.SelectAsync(caseId, context.RequestAborted) ||
            (scope.Content.Preview && controller is not ("Investigation" or "Query" or "Evidence" or "Story")))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
    }
    await next(context);
});

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "investigation",
    pattern: "play/{caseId}/{controller}/{action=Index}/{id?}",
    constraints: new { controller = "Investigation|Evidence|Query|Story|Accusation" })
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
