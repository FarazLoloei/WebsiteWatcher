using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Sql;
using Microsoft.Extensions.Logging;
using PuppeteerSharp;
using static WebsiteWatcher.Register;

namespace WebsiteWatcher;

public class PdfCreator(ILogger<PdfCreator> logger)
{
    [Function(nameof(PdfCreator))]
    public async Task Run( //Task<byte[]?> Run(
        [SqlTrigger("[dbo].[Websites]", "SqlConnectionString")] SqlChange<Website>[] changes,
            FunctionContext context)
    {
        //byte[]? buffer = null;
        foreach (var change in changes)
        {
            if (change.Operation == SqlChangeOperation.Insert)
            {
                var pdfStream = await ConvertPageToPdfAsync(change.Item.Url);
                //buffer = new byte[pdfStream.Length];
                //await pdfStream.ReadAsync(buffer, 0, buffer.Length);
                logger.LogInformation($"PDF created for website: {change.Item.Url} with size: {pdfStream.Length} bytes");

                var connectionString = Environment.GetEnvironmentVariable("AzureWebJobsStorage");
                var blobClient = new BlobClient(connectionString, "pdfs", $"{change.Item.Id}.pdf");
                await blobClient.UploadAsync(pdfStream, overwrite: true);
            }
        }
        //return buffer;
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