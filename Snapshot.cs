using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Sql;
using Microsoft.Extensions.Logging;
using static WebsiteWatcher.Register;

namespace WebsiteWatcher;

public class Snapshot(ILogger<Snapshot> logger)
{
    [Function(nameof(Snapshot))]
    public void Run(
        [SqlTrigger("[dbo].[Websites]", "SqlConnectionString")] IReadOnlyList<SqlChange<Website>> changes,
            FunctionContext context)
    {
        foreach (var change in changes)
        {
            logger.LogInformation("Operation detected for website with ID {Id}: {Operation}",
                change.Item.Id, change.Operation);

            logger.LogInformation("Website details: URL={Url}",
                change.Item.Url);
        }
    }
}