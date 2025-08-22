using EveOnline.Industry.Infrastructure.Local;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateDefaultBuilder(args);

builder.ConfigureServices(services =>
{
    services.AddLocalDatabase("./fake-do-not-use.db");
});

var app = builder.Build();

await app.RunAsync();