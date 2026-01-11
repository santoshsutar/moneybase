using CapacityManager.Models;
using CapacityManager.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// In-memory stores (singleton)
builder.Services.AddSingleton<ConcurrentDictionary<Guid, SessionState>>(sp => new());
builder.Services.AddSingleton<ConcurrentDictionary<Guid, AgentState>>(sp => new());
builder.Services.AddSingleton<Queues>();
builder.Services.AddSingleton<Queues>();

// Cache
builder.Services.AddMemoryCache();

// Background services
builder.Services.AddHostedService<CoordinatorService>();
builder.Services.AddHostedService<MonitorService>();
builder.Services.AddHostedService<CapacityRefreshService>();

var app = builder.Build();
// After builder.Build()
var agentStore = app.Services.GetRequiredService<ConcurrentDictionary<Guid, AgentState>>();
var config = app.Services.GetRequiredService<IConfiguration>();

SeedAgents(agentStore, config);


void SeedAgents(ConcurrentDictionary<Guid, AgentState> agents, IConfiguration config)
{
    var maxChatsConfig = config.GetSection("MaxChats");
    var teamsConfig = config.GetSection("Teams");

    var teamConfigs = teamsConfig.GetChildren();
    foreach (var team in teamConfigs)
    {
        var teamId = team.Key;
        var seniorities = team.Get<string[]>()!;

        foreach (var seniorityStr in seniorities)
        {
            var agent = new AgentState
            {
                AgentId = Guid.NewGuid(),
                Seniority = Enum.Parse<Seniority>(seniorityStr),
                MaxChats = Convert.ToInt16( maxChatsConfig[seniorityStr]),
                ShiftStartHour = teamId switch
                {
                    "A" => 0,
                    "B" => 8,
                    "C" => 16,
                    "Overflow" => 0,
                    _ => 0
                },
                TeamId = teamId,
                Status = AgentStatus.Offline,
                CurrentChats = 0
            };
            agents[agent.AgentId] = agent;
        }
    }
}


// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.MapControllers();
app.Run();
