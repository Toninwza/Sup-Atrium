using System.Text;
using System.Text.Json;
using SupalaiPavilions.Api.Models;

namespace SupalaiPavilions.Api.Services;

public class SemaphoreClient(IHttpClientFactory httpClientFactory, IConfiguration config, ILogger<SemaphoreClient> logger)
{
    private readonly string _baseUrl = config["Semaphore:BaseUrl"] ?? "http://localhost:3000";
    private readonly string _apiKey = config["Semaphore:ApiKey"] ?? "";

    public async Task<bool> TriggerProvisioningAsync(ProvisionRequest request)
    {
        try
        {
            var client = httpClientFactory.CreateClient("Semaphore");
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");

            var extraVars = BuildExtraVars(request);

            var payload = new
            {
                template_id = GetTemplateId(request.InfraType),
                debug = false,
                dry_run = false,
                environment = "",
                extra_vars = JsonSerializer.Serialize(extraVars)
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync($"{_baseUrl}/api/project/1/tasks", content);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                logger.LogWarning("Semaphore trigger failed: {Status} {Body}", response.StatusCode, body);
                return false;
            }

            logger.LogInformation("Semaphore task triggered for request {RequestCode}", request.RequestCode);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to trigger Semaphore for {RequestCode}", request.RequestCode);
            return false;
        }
    }

    private object BuildExtraVars(ProvisionRequest request)
    {
        if (request.InfraType == InfraType.Cloud)
        {
            return new
            {
                hostname = request.Hostname,
                instance_size = request.InstanceSize,
                region = request.Region ?? "ap-southeast-1",
                install_docker = request.InstallDocker,
                install_nginx = request.InstallNginx,
                install_jenkins = request.InstallJenkins,
                cloud_provider = "aws" // Terraform mandate
            };
        }

        return new
        {
            hostname = request.Hostname,
            target_host = request.TargetHost,
            instance_size = request.InstanceSize,
            install_docker = request.InstallDocker,
            install_nginx = request.InstallNginx,
            install_jenkins = request.InstallJenkins
        };
    }

    private static int GetTemplateId(InfraType infraType) => infraType == InfraType.Cloud ? 1 : 2;
}
