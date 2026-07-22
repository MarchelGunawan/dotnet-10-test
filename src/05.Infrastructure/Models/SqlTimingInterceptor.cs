using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

public class SqlTimingInterceptor : DbCommandInterceptor
{
    private readonly ILogger<SqlTimingInterceptor> _logger;

    public SqlTimingInterceptor(ILogger<SqlTimingInterceptor> logger)
    {
        _logger = logger;
    }

    public override async ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "SQL executed in {Duration:F2} ms",
            eventData.Duration.TotalMilliseconds);

        return await base.ReaderExecutedAsync(
            command,
            eventData,
            result,
            cancellationToken);
    }
}