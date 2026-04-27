using HtmlAgilityPack;
using Microsoft.AspNetCore.Components;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Sql;
using Microsoft.Extensions.Logging;
using static WebsiteWatcher.Register;

namespace WebsiteWatcher;

public class Snapshot(ILogger<Snapshot> logger)
{
    [Function(nameof(Snapshot))]
    [SqlOutput("[dbo].[Snapshots]", "SqlConnectionString")]
    public SnapshotRecord? Run(
        [SqlTrigger("[dbo].[Websites]", "SqlConnectionString")] IReadOnlyList<SqlChange<Website>> changes,
            FunctionContext context)
    {
        SnapshotRecord? snapshotRecord = null;
        foreach (var change in changes)
        {
            logger.LogInformation("Operation detected for website with ID {Id}: {Operation}",
                change.Item.Id, change.Operation);

            logger.LogInformation("Website details: URL={Url}",
                change.Item.Url);

            if (change.Operation != SqlChangeOperation.Insert) { continue; }

            HtmlWeb web = new();
            HtmlDocument doc = web.Load(change.Item.Url);

            var divWithContent = doc.DocumentNode.SelectSingleNode(change.Item.XPathExpression);
            var content = divWithContent != null ? divWithContent.InnerText : "No content found at the specified XPath.";

            logger.LogInformation("Content extracted from the website: {Content}", content);

            snapshotRecord = new SnapshotRecord(change.Item.Id, content);
        }

        return snapshotRecord;
    }
}

public record SnapshotRecord(Guid Id, string Content);