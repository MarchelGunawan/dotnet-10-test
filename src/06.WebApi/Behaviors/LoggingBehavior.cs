using MediatR;

namespace TodoApi.WebApi.Behaviors;

public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(IHttpContextAccessor httpContextAccessor, ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var endpoint = _httpContextAccessor.HttpContext?.Request.Path.Value;

        using (_logger.BeginScope(new Dictionary<string, object?>
        {
            ["Endpoint"] = endpoint,
            ["Request"] = typeof(TRequest).Name
        }))
        {
            return await next();
        }
    }
}
