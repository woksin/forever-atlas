using Cratis.Chronicle.Aspire;
using ForeverAtlas.Composition;

var builder = DistributedApplication.CreateBuilder(args);

// Every database choice runs the Chronicle development image: it creates the development client
// credentials the backend connects with and a self-signed certificate. Do not use it in production.

// Chronicle's SQLite files live in a named volume that only the container opens: a file shared between
// the container and this machine gets corrupted under concurrent use. The backend reads through Chronicle's API.
// This folder holds the application's own files.
var dataFolder = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "chronicle-data"));
Directory.CreateDirectory(dataFolder);
const string chronicleDatabaseName = "chronicle.db";
var chronicle = builder
    .AddCratisChronicle(configure: chronicleBuilder => chronicleBuilder.WithSqlite($"Data Source=/data/{chronicleDatabaseName}"))
    // Pin the development kernel instead of using the floating development tag.
    .WithImageTag("19.237.3-development");

// Stable for this checkout, and different from another checkout's volume.
var chronicleVolume = VolumeNameGenerator.Generate(chronicle, "data");
if (OldChronicleData.Instructions(dataFolder, chronicleVolume) is { } instructions)
{
    // The Aspire CLI wraps long console lines, which breaks a copied command, so the full text goes in a file.
    var instructionsFile = Path.Combine(dataFolder, OldChronicleData.InstructionsFile);
    File.WriteAllText(instructionsFile, instructions);
    Console.Error.WriteLine("Chronicle's data now lives in a Docker volume. Your earlier data has not been changed.");
    Console.Error.WriteLine("To keep it or start empty, follow the steps in this file, then start again:");
    Console.Error.WriteLine(instructionsFile);
    return 1;
}

chronicle.WithVolume(chronicleVolume, "/data");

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
    // These place the application's own files; Chronicle's are not on this machine.
    .WithEnvironment("Storage__ChronicleFilesLocal", "false")
    .WithEnvironment("Storage__ChronicleDatabasePath", Path.Combine(dataFolder, chronicleDatabaseName))
    .WithEnvironment("Storage__DataDirectory", dataFolder)
    .WithEnvironment("ConnectionStrings__Market", $"Data Source={Path.Combine(dataFolder, "market.db")}")
    .WaitFor(chronicle);

builder.Build().Run();
return 0;
