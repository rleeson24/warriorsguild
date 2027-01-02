using Aspire.Hosting.ApplicationModel;

var builder = DistributedApplication.CreateBuilder( args );

var sql = builder.AddSqlServer( "sql" )
    .WithDataVolume()
    .WithLifetime( ContainerLifetime.Persistent );

var guildDb = sql.AddDatabase( "DefaultConnection", "WarriorsGuild" );

var storage = builder.AddAzureStorage( "storage" )
    .RunAsEmulator( emulator =>
    {
        emulator.WithDataVolume();
        emulator.WithLifetime( ContainerLifetime.Persistent );
    } );

var blobs = storage.AddBlobs( "blobs" );

storage.AddBlobContainer( "ring-images" );
storage.AddBlobContainer( "rank-images" );
storage.AddBlobContainer( "cross-images" );
storage.AddBlobContainer( "user-profile-photos" );
storage.AddBlobContainer( "user-attachments" );
storage.AddBlobContainer( "guides" );

var mailpit = builder.AddMailPit( "mailpit" );

var smtp = mailpit.GetEndpoint( "smtp" );

builder.AddDotnetProject( "warriorsguild", "../WarriorsGuild/WarriorsGuild.csproj", options =>
    {
        options.LaunchProfileName = "WarriorsGuild";
    } )
    .WithHttpsEndpoint( port: 5000 )
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck( "/health" )
    .WithReference( guildDb )
    .WithReference( blobs )
    .WithReference( mailpit )
    .WithEnvironment( "BlobStorage__ConnectionString", blobs )
    .WithEnvironment( "EmailConfiguration__SmtpServer", smtp.Property( EndpointProperty.Host ) )
    .WithEnvironment( "EmailConfiguration__Port", smtp.Property( EndpointProperty.Port ) )
    .WithEnvironment( "EmailConfiguration__UserName", "" )
    .WithEnvironment( "EmailConfiguration__Password", "" )
    .WaitFor( guildDb )
    .WaitFor( blobs )
    .WaitFor( mailpit );

builder.Build().Run();
