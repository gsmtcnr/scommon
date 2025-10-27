using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using scommon;
using InterviewAI.Contexts;
using InterviewAI.Dependencies;
using InterviewAI.Exceptions;
using InterviewAI.Validations;
using InterviewAI.Auths;
using InterviewAI.Services;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using InterviewAI.Hubs;

var builder = WebApplication.CreateBuilder(args);

var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
var config = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{environment}.json", optional: true)
    .Build();
builder.Services.AddSingleton(config);

builder.Services.Configure<JsonOptions>(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

//Global exception handling
builder.Services.AddGlobalExceptionHandler();

//Mediator & Pipelines
builder.Services.AddMediator(v =>
{
    v.AddPipelineForContextTransaction<InterviewContext>(conf =>
    {
        conf.BeginTransactionOnCommand = false; // InMemory Db için
        conf.BeginTransactionOnEvent = false;
    });

    v.AddPipelineForValidation(validationOptions =>
    {
        validationOptions.ValidateCommand = true;
        validationOptions.ValidateEvent = true;
        validationOptions.ValidateQuery = true;
    });

    v.AddPipelineForLogging(conf =>
    {
        conf.LogCommand = true;
        conf.LogCommandResult = false;
        conf.Level = LogLevel.Information;
        conf.LogEvent = false;
        conf.LogQuery = true;
        conf.LogQueryResult = false;
    });

    v.AddHandlersFromAssemblyOf<Program>();
});

//Dependencies
builder.Services.AddAllDependencies();

//External Services Configuration
builder.Services.AddExternalServices(config);

//Request validations
builder.Services.AddRequestValidators();

//DbContext
builder.Services.AddInMemoryContext();

//Health Check
builder.Services.AddHealthChecks();

//Swagger
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Interview AI System API",
        Version = "v1",
        Description = "AI-powered interview and ATS system"
    });
});

//Auth
builder.Services.LoadCurrentUser();

//Http
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();

//Cors
builder.Services.AddCors();

//SignalR
builder.Services.AddSignalR();

//Controller
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddControllers();

var app = builder.Build();

//Health Check
app.MapHealthChecks("/health");

//CORS
app.UseCors(policyBuilder => policyBuilder
    .AllowAnyOrigin()
    .AllowAnyMethod()
    .AllowAnyHeader());

//Swagger
app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Interview AI v1"));

app.UseRouting();
app.UseHttpsRedirection();
app.UseExceptionHandler();

//SignalR Hub
app.MapHub<InterviewHub>("/hubs/interview");

app.UseEndpoints(endpoints => { endpoints.MapControllers(); });
app.Run();
