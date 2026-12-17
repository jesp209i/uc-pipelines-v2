WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddComposers()
    .Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();

app.UseHttpsRedirection();

// Deploy start failure test (AB#74916): answer Umbraco Deploy's extraction trigger with an empty TaskId.
// The SiteExtension then returns {"Success":false,"TaskId":null} to the CI/CD executor, without retrying.
// Set to false (or remove this block) to let schema extraction run again.
const bool FailDeployExtractionStart = true;
if (FailDeployExtractionStart)
{
    app.Use(async (context, next) =>
    {
        if (HttpMethods.IsPost(context.Request.Method)
            && context.Request.Path.StartsWithSegments("/umbraco/umbracodeploy/extract/start"))
        {
            app.Logger.LogWarning("Deploy start failure test: answering the extraction trigger with an empty TaskId");
            await context.Response.WriteAsJsonAsync(new { TaskId = Guid.Empty });
            return;
        }

        await next(context);
    });
}

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();

// stay at dotnet10
