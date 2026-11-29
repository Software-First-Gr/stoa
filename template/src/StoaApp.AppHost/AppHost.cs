var builder = DistributedApplication.CreateBuilder(args);

var db = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("db");

builder.AddDotnetProject("api", "../StoaApp.Api/StoaApp.Api.csproj")
    .WithReference(db)
    .WaitFor(db);

builder.Build().Run();
