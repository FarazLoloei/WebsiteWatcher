using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Sql;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace WebsiteWatcher;

public class Register(ILogger<Register> logger)
{
    [Function(nameof(Register))]
    [SqlOutput("dbo.Websites", "SqlConnectionString")]
    public async Task<Website> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest req)
    {
        logger.LogInformation("C# HTTP trigger function processed a request.");

        var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        var newWebsite = JsonSerializer.Deserialize<Website>(requestBody, new JsonSerializerOptions()
        {
            PropertyNameCaseInsensitive = true
        });

        newWebsite.Id = Guid.NewGuid();

        return newWebsite;
    }

    public class Website
    {
        public Guid Id { get; set; }

        public string Url { get; set; }

        public string? XPathExpression { get; set; }
    }
}