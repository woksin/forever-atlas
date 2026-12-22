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
    // Pin the development kernel instead of using the floating development tag.
    .WithImageTag("19.237.3-development")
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
    // Read-only is required, not a preference. With Docker Desktop, Chronicle runs in a virtual machine and SQLite on
    // this machine cannot see its locks. A read-write connection that closes last would checkpoint and delete the
    // write-ahead log Chronicle is still using, and everything Chronicle writes after that would be lost.
    .WithEnvironment("ConnectionStrings__Cratis", $"Data Source={Path.Combine(dataFolder, "chronicle+ForeverAtlas.db")};Mode=ReadOnly")
    .WithEnvironment("Storage__ChronicleDatabasePath", Path.Combine(dataFolder, chronicleDatabaseName))
    .WithEnvironment("Storage__DataDirectory", dataFolder)
    .WithEnvironment("ConnectionStrings__Market", $"Data Source={Path.Combine(dataFolder, "market.db")}")
    .WaitFor(chronicle);

builder.Build().Run();
