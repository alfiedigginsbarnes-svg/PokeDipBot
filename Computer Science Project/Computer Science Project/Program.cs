
using Computer_Science_Project;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetCord;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;
using NetCord.Hosting.Services;
using NetCord.Hosting.Services.Commands;
using Supabase;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

var builder2 = Host.CreateApplicationBuilder();
var botToken = Environment.GetEnvironmentVariable("DISCORD_TOKEN");
builder2.Services
    .AddDiscordGateway(options =>
    {
        options.Token = botToken;
        options.Intents = GatewayIntents.GuildMessages | GatewayIntents.MessageContent;
    })
    .AddCommands(options =>
    {
        options.Prefix = ".";
    });

var host = builder2.Build();

host.AddModules(typeof(OrderCommand).Assembly);
host.AddModules(typeof(FranceCommands).Assembly);
host.AddModules(typeof(ViewOrdersCommand).Assembly);
host.AddModules(typeof(GMOrdersCommands).Assembly);
host.AddModules(typeof(GMModificationCommands).Assembly);
host.AddModules(typeof(GameInfoCommands).Assembly);
await host.RunAsync();