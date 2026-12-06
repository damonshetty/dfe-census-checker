using CensusChecker.Core;
using CensusChecker.Core.Rules;
using CensusChecker.Core.Validation;
using CensusChecker.Mcp;
using CensusChecker.Rag;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace); // stdout is the MCP channel

var dataDir = DataPaths.FindDataDir();
var catalog = RuleCatalog.Load(dataDir);
var corpus = GuidanceCorpus.Load(dataDir, catalog);
var engine = GuidanceEngine.Create(corpus);
builder.Services.AddSingleton<ICensusValidator>(new CensusValidator(catalog));
builder.Services.AddSingleton(engine);
builder.Services.AddSingleton(new ExplainService(catalog, corpus, engine.Selector, ExplainService.LoadLinks(dataDir)));
builder.Services.AddMcpServer().WithStdioServerTransport().WithTools<CensusTools>();

var app = builder.Build();
app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("CensusChecker.Mcp")
    .LogInformation("Census checker MCP ready: {Rules} rules ({Version} {Source}). Extractive answerer, no API key.",
        catalog.Rules.Count, catalog.RulesVersion, catalog.SourceVersion);
await app.RunAsync();
