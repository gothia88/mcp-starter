namespace McpStarter.SharedKernel;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
