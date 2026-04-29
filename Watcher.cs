using Azure.Storage.Blobs;
using HtmlAgilityPack;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Sql;
using Microsoft.Extensions.Logging;
using PuppeteerSharp;
using System.Threading.Channels;

namespace WebsiteWatcher;

public class Watcher(ILogger<Watcher> logger)
{
    private const string sqlInputQuery = @"SELECT w.Id, w.Url, w.XPathExpression, s.Content AS LatestContent
                                           FROM dbo.Websites w
                                           LEFT JOIN dbo.Snapshots s ON w.Id = s.Id
                                           WHERE s.Timestamp = (SELECT MAX(Timestamp) FROM dbo.Snapshots WHERE Id = w.Id)";

    [Function(nameof(Watcher))]
    public async Task Run([TimerTrigger("*/20 * * * * *")] TimerInfo myTimer, [SqlInput(sqlInputQuery, "SqlConnectionString")] IReadOnlyList<WebsiteModel> websiteModels)
    {
        logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.Now);

        foreach (var model in websiteModels)
        {
            HtmlWeb web = new();
            HtmlDocument doc = web.Load(model.Url);

            var divWithContent = doc.DocumentNode.SelectSingleNode(model.XPathExpression);
            var content = divWithContent != null ? divWithContent.InnerText : "No content found at the specified XPath.";

            content = content.Replace("AI", "KI");

            var contentHasChanged = content != model.LatestContent;

            if (contentHasChanged)
            {
                logger.LogInformation("Content has changed for URL: {url}", model.Url);
                var newPdf = await ConvertPageToPdfAsync(model.Url);

                var connectionString = Environment.GetEnvironmentVariable("AzureWebJobsStorage");
                var blobClient = new BlobClient(connectionString, "pdfs", $"{model.Id}-{DateTime.UtcNow:MMddyyyyhhmmss}.pdf");
                await blobClient.UploadAsync(newPdf, overwrite: true);

                logger.LogInformation("New PDF uploaded for URL: {url}", model.Url);
            }
            //else
            //{
            //    logger.LogInformation("No change detected for URL: {url}", model.Url);
            //}
        }
    }

    private async Task<Stream> ConvertPageToPdfAsync(string url)
    {
        var browserFetcher = new BrowserFetcher();
        await browserFetcher.DownloadAsync();
        await using var browser = await Puppeteer.LaunchAsync(new LaunchOptions { Headless = true });
        await using var page = await browser.NewPageAsync();
        await page.GoToAsync(url);
        // wait to all the fonts to be loaded before generating the PDF
        await page.EvaluateExpressionHandleAsync("document.fonts.ready");

        var result = await page.PdfStreamAsync();
        result.Position = 0; // reset the stream position to the beginning

        return result;
    }
}

public class WebsiteModel
{
    public Guid Id { get; set; }

    public string Url { get; set; }

    public string? XPathExpression { get; set; }

    public string? LatestContent { get; set; }
}