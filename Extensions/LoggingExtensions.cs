using Serilog;
using Serilog.Events;

namespace NexgenCosysReport.Extensions;

public static class LoggingExtensions
{
    private const string Template =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} " +
        "{Message:lj}{NewLine}{Exception}";

    public static Serilog.ILogger CreateFileLogger()
    {
        var isDevelopment = string.Equals(
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
            "Development",
            StringComparison.OrdinalIgnoreCase);

        var rootDirectory = isDevelopment
            ? Directory.GetCurrentDirectory()
            : AppContext.BaseDirectory;

        var logDirectory = Path.Combine(rootDirectory, "logs");

        return new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .WriteTo.File(
                Path.Combine(logDirectory, "api-.log"),
                outputTemplate: Template,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                shared: true)
            .WriteTo.File(
                Path.Combine(logDirectory, "error-.log"),
                restrictedToMinimumLevel: LogEventLevel.Error,
                outputTemplate: Template,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                shared: true)
            .CreateLogger();
    }
}