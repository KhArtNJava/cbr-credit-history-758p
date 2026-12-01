using CbrCreditHistoryApp.Components;
using CbrCreditHistoryApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton<XsdCatalogService>();
builder.Services.AddSingleton<XsdValidator>();
builder.Services.AddSingleton<ApplicationStore>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Выгрузка обращения в XML по схеме ТТ 5.1: одно обращение — один файл (корень Document).
// Если XML не проходит валидацию по XSD — 422 со списком ошибок.
app.MapGet("/api/applications/{id:guid}/xml", (Guid id, ApplicationStore store, XsdValidator validator) =>
{
    var app = store.GetById(id);
    if (app is null)
    {
        return Results.NotFound(new { error = "Обращение не найдено" });
    }

    var xml = ApplicationsXmlExporter.BuildXml(app);
    var (valid, errors) = validator.Validate(xml);
    if (!valid)
    {
        return Results.Json(new { valid = false, errors }, statusCode: StatusCodes.Status422UnprocessableEntity);
    }

    var safeName = System.Text.RegularExpressions.Regex.Replace(app.RegNumberDoc, @"[^A-Za-z0-9_-]", "_");
    var fileName = string.IsNullOrWhiteSpace(safeName) ? $"application-{app.Id:N}.xml" : $"{safeName}.xml";
    var bytes = System.Text.Encoding.UTF8.GetBytes(xml);
    return Results.File(bytes, "application/xml; charset=utf-8", fileName);
});

app.Run();
