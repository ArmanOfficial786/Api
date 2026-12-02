using jsreport.AspNetCore;
using jsreport.Binary;
using jsreport.Local;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using NexgenCosysReport.DbContext;
using NexgenCosysReport.Dtos.ReportDtos;
using NexgenCosysReport.Extensions;
using NexgenCosysReport.Inteface.ReportInterface;
using NexgenCosysReport.Middleware;
using NexgenCosysReport.Services;
using NexgenCosysReport.Services.ReportService;
using NexgenCosysReport.Utils.Caching;
using NexgenCosysReport.Utils.Report;
using Serilog;
using System.Text;

Log.Logger = LoggingExtensions.CreateFileLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    // jsreport runtime folder is one level above the app folder
    ILocalWebServerReportingService? jsreportServer = null;
    try
    {
        var jsReportRuntime = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "jsreport-runtime"));

        Directory.CreateDirectory(jsReportRuntime);

        jsreportServer = new LocalReporting()
            .UseBinary(JsReportBinary.GetBinary())
            .TempDirectory(jsReportRuntime)
            .KillRunningJsReportProcesses()
            .Configure(cfg =>
            {
                cfg.DoTrustUserCode();
                return cfg;
            })
            .AsWebServer()
            .Create();

        jsreportServer.StartAsync().GetAwaiter().GetResult();
    }
    catch (Exception ex)
    {
        Log.Error(ex, "jsreport initialization failed");
        jsreportServer = null;
    }

    if (jsreportServer != null)
    {
        builder.Services.AddJsReport(jsreportServer);
    }

    builder.Services
        .AddHealthChecks()
        .AddCheck<JsReportHealthCheck>("jsreport");

    builder.Services.AddControllersWithViews();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddHttpContextAccessor();

    // Names that need a namespace prefix because they are duplicated
    var duplicateTypeNames = AppDomain.CurrentDomain.GetAssemblies()
        .SelectMany(a =>
        {
            try { return a.GetTypes(); }
            catch { return Array.Empty<Type>(); }
        })
        .Where(t => t.Namespace != null && t.Namespace.StartsWith("NexgenCosysReport"))
        .GroupBy(t => t.Name)
        .Where(g => g.Count() > 1)
        .Select(g => g.Key)
        .ToHashSet();

    var duplicateControllerNames = typeof(Program).Assembly
        .GetTypes()
        .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
        .Select(t => t.Name.EndsWith("Controller") ? t.Name[..^"Controller".Length] : t.Name)
        .GroupBy(n => n, StringComparer.OrdinalIgnoreCase)
        .Where(g => g.Count() > 1)
        .Select(g => g.Key)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo { Title = "NexgenCosysReport API", Version = "v1" });

        options.CustomSchemaIds(type => GetSchemaId(type, duplicateTypeNames));

        options.TagActionsBy(apiDesc =>
        {
            var cad = apiDesc.ActionDescriptor as ControllerActionDescriptor;
            if (cad == null) return new[] { "Other" };

            var ns = cad.ControllerTypeInfo.Namespace ?? "";
            const string prefix = "NexgenCosysReport.Controllers.";
            var relative = ns.StartsWith(prefix) ? ns[prefix.Length..] : ns;

            var tag = string.IsNullOrEmpty(relative) ? "Root" : relative.Replace('.', '/');
            return new[] { tag };
        });

        options.CustomOperationIds(apiDesc =>
        {
            var cad = apiDesc.ActionDescriptor as ControllerActionDescriptor;
            if (cad == null) return null;

            var controllerName = cad.ControllerName;
            var actionName = cad.ActionName;

            if (!duplicateControllerNames.Contains(controllerName))
            {
                return null;
            }

            var ns = cad.ControllerTypeInfo.Namespace ?? "";
            const string prefix = "NexgenCosysReport.Controllers.";
            var relative = ns.StartsWith(prefix) ? ns[prefix.Length..] : ns;
            var group = (string.IsNullOrEmpty(relative) ? "Root" : relative).Replace('.', '_');

            return $"{group}_{controllerName}_{actionName}";
        });

        options.DocInclusionPredicate((docName, apiDesc) => true);

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT token. Bearer prefix is added automatically."
        });

        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
    });

    // CORS
    //var allowedOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
    //    ?? new[] { "http://localhost:3000", "http://localhost" };

    //builder.Services.AddCors(options =>
    //{
    //    options.AddPolicy("AllowReactApp", policy =>
    //    {
    //        policy.WithOrigins(allowedOrigins)
    //              .AllowAnyHeader()
    //              .AllowAnyMethod()
    //              .AllowCredentials()
    //              .WithExposedHeaders(
    //                  "X-Pagination",
    //                  "X-Message",
    //                  "X-IsValid",
    //                  "X-StatusCode",
    //                  "Content-Disposition",
    //                  "X-Pages-Ready",
    //                  "X-Is-Complete",
    //                  "X-Total-Chunks",
    //                  "X-Completed-Chunks",
    //                  "X-Size-Bytes");
    //    });
    //});

    // CORS: allow any port on the listed hostnames
    var allowedHosts = builder.Configuration.GetSection("Cors:Hosts").Get<string[]>()
        ?? new[] { "localhost", "127.0.0.1" };

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowReactApp", policy =>
        {
            policy.SetIsOriginAllowed(origin =>
                      Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                      && allowedHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase))
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials()
                  .WithExposedHeaders(
                      "X-Pagination",
                      "X-Message",
                      "X-IsValid",
                      "X-StatusCode",
                      "Content-Disposition",
                      "X-Pages-Ready",
                      "X-Is-Complete",
                      "X-Total-Chunks",
                      "X-Completed-Chunks",
                      "X-Size-Bytes");
        });
    });

    // Authentication
    var jwtKey = builder.Configuration["Jwt:Key"]
        ?? throw new InvalidOperationException("Jwt:Key is not configured.");

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(jwtKey))
            };
        });

    builder.Services.AddAuthorization();

    // Database
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(
            builder.Configuration.GetConnectionString("DatabaseConnectionString")));

    // ReportSettings
    builder.Services.Configure<ReportSettings>(
        builder.Configuration.GetSection(ReportSettings.SectionName));

    var settingsCheck = builder.Configuration
        .GetSection(ReportSettings.SectionName)
        .Get<ReportSettings>();
    Log.Information("WebRootPath = {WebRootPath}", settingsCheck?.WebRootPath);

    // Services
    builder.Services.AddHttpClient();
    builder.Services.AddMemoryCache();
    builder.Services.AddSingleton<IReportDataCache, ReportDataCache>();
    builder.Services.AddScoped<IReportHeaderProvider, ReportHeaderProvider>();
    builder.Services.AddScoped<CustomHeaderResponse>();
    builder.Services.AddHostedService<ProgressiveTempCleanupService>();
    builder.Services.AddHostedService<JsReportMonitorService>();

    builder.Services.AddRepositoriesAndServices(typeof(Program).Assembly);

    builder.Services.AddControllers()
        .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter()));

    var app = builder.Build();

    // Logs each request; 5xx responses are logged as errors
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();

    if (jsreportServer != null)
    {
        var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
        lifetime.ApplicationStopping.Register(() =>
        {
            try
            {
                Log.Information("Stopping jsreport server");
                jsreportServer.KillAsync().GetAwaiter().GetResult();
                Log.Information("jsreport server stopped");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error stopping jsreport");
            }
        });
    }

    app.UseSwagger();
    if (app.Environment.IsDevelopment())
    {
        app.UseSwaggerUI();
    }
    else
    {
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "NexgenCosysReport API v1");
            c.RoutePrefix = "api-docs";
        });
    }

    app.UseCors("AllowReactApp");

    if (!app.Environment.IsDevelopment()
       && builder.Configuration.GetValue<bool>("HttpsRedirection:Enabled", true))
    {
        app.UseHttpsRedirection();
    }

    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();

    DapperTypeMaps.Register();

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = async (context, report) =>
        {
            context.Response.ContentType = "application/json";

            var result = System.Text.Json.JsonSerializer.Serialize(new
            {
                status = report.Status.ToString(),
                checks = report.Entries.Select(e => new
                {
                    name = e.Key,
                    status = e.Value.Status.ToString(),
                    description = e.Value.Description,
                    error = e.Value.Exception?.Message
                })
            });

            await context.Response.WriteAsync(result);
        }
    });

    app.MapControllers();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "API failed to start or stopped unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// Collision-safe schema ID for Swagger
static string GetSchemaId(Type type, HashSet<string> duplicateTypeNames)
{
    if (type.IsGenericType)
    {
        var genericTypeName = type.Name.Split('`')[0];
        var argNames = type.GetGenericArguments()
            .Select(arg => GetSchemaId(arg, duplicateTypeNames));
        return $"{genericTypeName}Of{string.Join("And", argNames)}";
    }

    if (type.IsGenericParameter)
    {
        return type.Name;
    }

    if (duplicateTypeNames.Contains(type.Name))
    {
        var ns = type.Namespace?.Replace("NexgenCosysReport.Dtos.RequestDtos.", "")
                                 .Replace("NexgenCosysReport.Dtos.", "")
                                 .Replace("NexgenCosysReport.", "")
                                 .Replace(".", "_");
        return $"{ns}_{type.Name}";
    }

    return type.Name;
}