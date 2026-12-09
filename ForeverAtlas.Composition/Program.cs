using Cratis.Chronicle.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

// Every database choice runs the Chronicle development image: it creates the development client
// credentials the backend connects with and a self-signed certificate. Do not use it in production.

// Chronicle writes its SQLite files to a folder on this machine, so the backend can read the
// read models Chronicle projects into chronicle+<event store>.db.
var dataFolder = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "chronicle-data"));
Directory.CreateDirectory(dataFolder);
const string chronicleDatabaseName = "chronicle.db";
var chronicle = builder
    .AddCratisChronicle(configure: chronicleBuilder => chronicleBuilder.WithSqlite($"Data Source=/data/{chronicleDatabaseName}"))
    // Match the app's Chronicle client (19.208.0); the package's floating development tag pulls
    // newer servers that reject this client's calls.
    .WithImageTag("19.208.0-development")
    .WithBindMount(dataFolder, "/data");

// The Chronicle client reads Cratis:Chronicle:ConnectionString rather than Aspire's ConnectionStrings,
// so hand it the address Aspire assigned, with the development client credentials.
var chronicleGrpc = chronicle.GetEndpoint("grpc");

// This AppHost always uses the development Chronicle image and supports the local Vite proxy.
builder.AddProject<Projects.ForeverAtlas>("backend")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(chronicle)
    .WithEnvironment(
        "Cratis__Chronicle__ConnectionString",
        ReferenceExpression.Create($"chronicle://chronicle-dev-client:chronicle-dev-secret@{chronicleGrpc.Property(EndpointProperty.Host)}:{chronicleGrpc.Property(EndpointProperty.Port)}"))
    .WithEnvironment("ConnectionStrings__Cratis", $"Data Source={Path.Combine(dataFolder, "chronicle+ForeverAtlas.db")}")
    .WithEnvironment("Storage__ChronicleDatabasePath", Path.Combine(dataFolder, chronicleDatabaseName))
    .WithEnvironment("Storage__DataDirectory", dataFolder)
    .WithEnvironment("ConnectionStrings__Market", $"Data Source={Path.Combine(dataFolder, "market.db")}")
    .WaitFor(chronicle);

builder.Build().Run();
