using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;
using Soenneker.Cloudflare.DnsRecords.Abstract;
using Soenneker.Cloudflare.OpenApiClient.Accounts.Item.Pages.Projects;
using Soenneker.Cloudflare.OpenApiClient.Accounts.Item.Pages.Projects.Item;
using Soenneker.Cloudflare.OpenApiClient.Models;
using Soenneker.Cloudflare.Pages.Abstract;
using Soenneker.Cloudflare.Utils.Client.Abstract;
using Soenneker.Cloudflare.Zones.Abstract;
using Soenneker.Extensions.String;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;

namespace Soenneker.Cloudflare.Pages;

/// <inheritdoc cref="ICloudflarePagesUtil" />
public sealed class CloudflarePagesUtil : ICloudflarePagesUtil
{
    private static readonly Action<ILogger, string?, string?, Exception?> _logCreate =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Creating Pages project {Name} in account {AccountId}");

    private static readonly Action<ILogger, string?, Exception?> _logCreateSucceeded =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully created Pages project {Name}");

    private static readonly Action<ILogger, string?, Exception?> _logCreateFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to create Pages project {Name}");

    private static readonly Action<ILogger, string?, string?, string?, Exception?> _logCreateWithGitHub =
        LoggerMessage.Define<string?, string?, string?>(LogLevel.Information, default, "Creating Pages project {ProjectName} with GitHub repository {RepoOwner}/{RepoName}");

    private static readonly Action<ILogger, string?, string?, string?, Exception?> _logCreateWithGitHubSucceeded =
        LoggerMessage.Define<string?, string?, string?>(LogLevel.Information, default, "Successfully created Pages project {ProjectName} with GitHub repository {RepoOwner}/{RepoName}");

    private static readonly Action<ILogger, string?, string?, string?, Exception?> _logCreateWithGitHubFailed =
        LoggerMessage.Define<string?, string?, string?>(LogLevel.Error, default, "Failed to create Pages project {ProjectName} with GitHub repository {RepoOwner}/{RepoName}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logGet =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Getting Pages project {Name} from account {AccountId}");

    private static readonly Action<ILogger, string?, Exception?> _logGetSucceeded =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully retrieved Pages project {Name}");

    private static readonly Action<ILogger, string?, Exception?> _logGetFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to get Pages project {Name}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logUpdate =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Updating Pages project {Name} in account {AccountId}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateSucceeded =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully updated Pages project {Name}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to update Pages project {Name}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logDelete =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Deleting Pages project {Name} from account {AccountId}");

    private static readonly Action<ILogger, string?, Exception?> _logDeleteSucceeded =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully deleted Pages project {Name}");

    private static readonly Action<ILogger, string?, Exception?> _logDeleteFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to delete Pages project {Name}");

    private static readonly Action<ILogger, string?, Exception?> _logList =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Listing Pages projects in account {AccountId}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logAddCustomDomain =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Adding custom domain {DomainName} to Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logAddCustomDomainSucceeded =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Successfully added custom domain {DomainName} to Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logAddCustomDomainFailed =
        LoggerMessage.Define<string?, string?>(LogLevel.Error, default, "Failed to add custom domain {DomainName} to Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logRemoveCustomDomain =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Removing custom domain {DomainName} from Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logRemoveCustomDomainSucceeded =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Successfully removed custom domain {DomainName} from Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logRemoveCustomDomainFailed =
        LoggerMessage.Define<string?, string?>(LogLevel.Error, default, "Failed to remove custom domain {DomainName} from Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, Exception?> _logListCustomDomains =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Listing custom domains for Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, Exception?> _logListCustomDomainsSucceeded =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully listed custom domains for Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, Exception?> _logListCustomDomainsFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to list custom domains for Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateGitHubConfig =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Updating GitHub configuration for Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateGitHubConfigSucceeded =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully updated GitHub configuration for Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, Exception?> _logUpdateGitHubConfigFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to update GitHub configuration for Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, Exception?> _logGetGitHubConfig =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting GitHub configuration for Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, Exception?> _logGetGitHubConfigSucceeded =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully retrieved GitHub configuration for Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, Exception?> _logGetGitHubConfigFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to get GitHub configuration for Pages project {ProjectName}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logCreateDeployment =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Creating deployment for Pages project {ProjectName} from branch {Branch}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logCreateDeploymentSucceeded =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Successfully created deployment for Pages project {ProjectName} from branch {Branch}");

    private static readonly Action<ILogger, string?, string?, Exception?> _logCreateDeploymentFailed =
        LoggerMessage.Define<string?, string?>(LogLevel.Error, default, "Failed to create deployment for Pages project {ProjectName} from branch {Branch}");

    private readonly ICloudflareClientUtil _client;
    private readonly ICloudflareDnsRecordsUtil _dnsRecordsUtil;
    private readonly ICloudflareZonesUtil _zonesUtil;
    private readonly ILogger<CloudflarePagesUtil> _logger;

    public CloudflarePagesUtil(ICloudflareClientUtil client, ILogger<CloudflarePagesUtil> logger,
        ICloudflareDnsRecordsUtil dnsRecordsUtil, ICloudflareZonesUtil zonesUtil)
    {
        _client = client;
        _logger = logger;
        _dnsRecordsUtil = dnsRecordsUtil;
        _zonesUtil = zonesUtil;
    }

    public async ValueTask<PagesProject> Create(string accountId, string projectName, string productionBranch,
        string? buildCommand, string? buildOutputDir, bool deployNow = false,
        CancellationToken cancellationToken = default)
    {
        _logCreate(_logger, projectName, accountId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();

        try
        {
            var project = new PagesProjectCreateProjectRequest
            {
                Name = projectName,
                ProductionBranch = productionBranch
            };

            if (buildCommand.HasContent() || buildOutputDir.HasContent())
            {
                project.BuildConfig = new PagesProjectCreateProjectRequestBuildConfig
                {
                    BuildCommand = buildCommand,
                    DestinationDir = buildOutputDir
                };
            }

            var result = await BuildProjects(adapter, accountId).PostAsync(project, null, cancellationToken)
                                     .NoSync();
            _logCreateSucceeded(_logger, projectName, null);

            if (deployNow)
            {
                await CreateDeployment(accountId, projectName, productionBranch, cancellationToken).NoSync();
            }

            return result?.Result ?? throw new InvalidOperationException("Failed to create project: result is null");
        }
        catch (Exception ex)
        {
            _logCreateFailed(_logger, projectName, ex);
            throw;
        }
    }

    public async ValueTask<PagesProject> CreateWithGitHub(string accountId, string projectName, string repoOwner,
        string repoName, string productionBranch, bool deployNow = false, string? buildCommand = null,
        string? buildOutputDir = null, CancellationToken cancellationToken = default)
    {
        _logCreateWithGitHub(_logger, projectName, repoOwner, repoName, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var project = new PagesProjectCreateProjectRequest
            {
                Name = projectName,
                ProductionBranch = productionBranch,
                Source = new PagesProjectCreateProjectRequestSource
                {
                    Type = PagesProjectCreateProjectRequestSourceType.Github,
                    Config = new PagesProjectCreateProjectRequestSourceConfig
                    {
                        Owner = repoOwner,
                        RepoName = repoName,
                        ProductionBranch = productionBranch,
                        ProductionDeploymentsEnabled = true
                    }
                }
            };

            if (buildCommand.HasContent() || buildOutputDir.HasContent())
            {
                project.BuildConfig = new PagesProjectCreateProjectRequestBuildConfig
                {
                    BuildCommand = buildCommand,
                    DestinationDir = buildOutputDir
                };
            }

            PagesProjectCreateProject200Response? result = await BuildProjects(adapter, accountId)
                                                               .PostAsync(project, null, cancellationToken).NoSync();
            _logCreateWithGitHubSucceeded(_logger, projectName, repoOwner, repoName, null);

            if (deployNow)
            {
                await CreateDeployment(accountId, projectName, productionBranch, cancellationToken).NoSync();
            }

            return result?.Result ?? throw new InvalidOperationException("Failed to create project: result is null");
        }
        catch (Exception ex)
        {
            _logCreateWithGitHubFailed(_logger, projectName, repoOwner, repoName, ex);
            throw;
        }
    }

    public async ValueTask<PagesProject> Get(string accountId, string name,
        CancellationToken cancellationToken = default)
    {
        _logGet(_logger, name, accountId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();

        try
        {
            PagesProjectGetProject200Response? result = await BuildProject(adapter, accountId, name)
                                                            .GetAsync(null, cancellationToken).NoSync();
            _logGetSucceeded(_logger, name, null);
            return result?.Result ?? throw new InvalidOperationException("Failed to get project: result is null");
        }
        catch (Exception ex)
        {
            _logGetFailed(_logger, name, ex);
            throw;
        }
    }

    public async ValueTask<PagesProject> Update(string accountId, string name, string productionBranch,
        CancellationToken cancellationToken = default)
    {
        _logUpdate(_logger, name, accountId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var project = new PagesProjectUpdateProjectRequest
            {
                ProductionBranch = productionBranch
            };

            PagesProjectUpdateProject200Response? result = await BuildProject(adapter, accountId, name)
                                                               .PatchAsync(project, null, cancellationToken).NoSync();
            _logUpdateSucceeded(_logger, name, null);
            return result?.Result ?? throw new InvalidOperationException("Failed to update project: result is null");
        }
        catch (Exception ex)
        {
            _logUpdateFailed(_logger, name, ex);
            throw;
        }
    }

    public async ValueTask Delete(string accountId, string name, string zoneDomain,
        CancellationToken cancellationToken = default)
    {
        _logDelete(_logger, name, accountId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            // First, get all custom domains for the project
            List<PagesDomain> domains = await ListCustomDomains(accountId, name, cancellationToken).NoSync();

            // Delete each custom domain if any exist
            if (domains.Count > 0)
            {
                foreach (PagesDomain domain in domains)
                {
                    string domainName = domain.Name ??
                                        throw new InvalidOperationException("Cloudflare returned a Pages domain without a name");

                    await RemoveCustomDomain(accountId, name, zoneDomain, domainName, cancellationToken).NoSync();
                }
            }

            // Now delete the Pages project
            await BuildProject(adapter, accountId, name).DeleteAsync(null, cancellationToken).NoSync();
            _logDeleteSucceeded(_logger, name, null);
        }
        catch (Exception ex)
        {
            _logDeleteFailed(_logger, name, ex);
            throw;
        }
    }

    public async ValueTask<List<PagesProject>> List(string accountId, CancellationToken cancellationToken = default)
    {
        _logList(_logger, accountId, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            List<PagesProject>? projects = null;
            var endpoint = BuildProjects(adapter, accountId);
            var page = 1;

            while (true)
            {
                PagesProjectGetProjects200Response? result = await endpoint.GetAsync(config =>
                {
                    config.QueryParameters.Page = page;
                    config.QueryParameters.PerPage = 100;
                }, cancellationToken).NoSync();

                if (result?.Result is not { Count: > 0 } pageProjects)
                    break;

                if (projects == null) projects = pageProjects;
                else projects.AddRange(pageProjects);

                double? totalPages = result.ResultInfo?.TotalPages;

                if (totalPages.HasValue ? page >= totalPages.Value : pageProjects.Count < 100)
                    break;

                page++;
            }

            _logger.LogInformation("Successfully listed Pages projects");
            return projects ?? [];
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list Pages projects");
            throw;
        }
    }

    public async ValueTask<PagesDomain> AddCustomDomain(string accountId, string projectName, string zoneDomain,
        string customDomain, CancellationToken cancellationToken = default)
    {
        _logAddCustomDomain(_logger, customDomain, projectName, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var domain = new PagesDomainsAddDomainRequest
            {
                Name = customDomain
            };

            PagesDomainsAddDomain200Response? result = await BuildProject(adapter, accountId, projectName).Domains
                                                           .PostAsync(domain, null, cancellationToken).NoSync();

            string zoneId = await _zonesUtil.GetId(zoneDomain, cancellationToken).NoSync() ??
                            throw new InvalidOperationException($"Cloudflare zone '{zoneDomain}' was not found");

            await _dnsRecordsUtil
                  .AddCnameRecord(zoneId, customDomain, $"{projectName}.pages.dev", 1, true, cancellationToken)
                  .NoSync();

            _logAddCustomDomainSucceeded(_logger, customDomain, projectName, null);
            return result?.Result ?? throw new InvalidOperationException("Failed to add domain: result is null");
        }
        catch (Exception ex)
        {
            _logAddCustomDomainFailed(_logger, customDomain, projectName, ex);
            throw;
        }
    }

    public async ValueTask RemoveCustomDomain(string accountId, string projectName, string zoneDomain,
        string customDomain, CancellationToken cancellationToken = default)
    {
        _logRemoveCustomDomain(_logger, customDomain, projectName, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();

        try
        {
            await BuildProject(adapter, accountId, projectName).Domains[customDomain]
                        .DeleteAsync(null, cancellationToken).NoSync();

            string zoneId = await _zonesUtil.GetId(zoneDomain, cancellationToken).NoSync() ??
                            throw new InvalidOperationException($"Cloudflare zone '{zoneDomain}' was not found");

            await _dnsRecordsUtil.RemoveCnameRecord(zoneId, customDomain, cancellationToken).NoSync();

            _logRemoveCustomDomainSucceeded(_logger, customDomain, projectName, null);
        }
        catch (Exception ex)
        {
            _logRemoveCustomDomainFailed(_logger, customDomain, projectName, ex);
            throw;
        }
    }

    public async ValueTask<List<PagesDomain>> ListCustomDomains(string accountId, string projectName,
        CancellationToken cancellationToken = default)
    {
        _logListCustomDomains(_logger, projectName, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            PagesDomainsGetDomains200Response? result = await BuildProject(adapter, accountId, projectName).Domains
                                                            .GetAsync(null, cancellationToken).NoSync();
            _logListCustomDomainsSucceeded(_logger, projectName, null);
            return result?.Result ?? [];
        }
        catch (Exception ex)
        {
            _logListCustomDomainsFailed(_logger, projectName, ex);
            throw;
        }
    }


    public async ValueTask<PagesProject> UpdateGitHubConfig(string accountId, string projectName, string repoOwner,
        string repoName, string productionBranch, string? buildCommand = null, string? buildOutputDir = null,
        CancellationToken cancellationToken = default)
    {
        _logUpdateGitHubConfig(_logger, projectName, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var project = new PagesProjectUpdateProjectRequest
            {
                ProductionBranch = productionBranch,
                Source = new PagesProjectUpdateProjectRequestSource
                {
                    Type = PagesProjectUpdateProjectRequestSourceType.Github,
                    Config = new PagesProjectUpdateProjectRequestSourceConfig
                    {
                        Owner = repoOwner,
                        RepoName = repoName,
                        ProductionBranch = productionBranch,
                        ProductionDeploymentsEnabled = true
                    }
                }
            };

            if (!string.IsNullOrEmpty(buildCommand) || !string.IsNullOrEmpty(buildOutputDir))
            {
                project.BuildConfig = new PagesProjectUpdateProjectRequestBuildConfig
                {
                    BuildCommand = buildCommand,
                    DestinationDir = buildOutputDir
                };
            }

            PagesProjectUpdateProject200Response? result = await BuildProject(adapter, accountId, projectName)
                                                               .PatchAsync(project, null, cancellationToken).NoSync();
            _logUpdateGitHubConfigSucceeded(_logger, projectName, null);
            return result?.Result ?? throw new InvalidOperationException("Failed to update project: result is null");
        }
        catch (Exception ex)
        {
            _logUpdateGitHubConfigFailed(_logger, projectName, ex);
            throw;
        }
    }

    public async ValueTask<PagesSource?> GetGitHubConfig(string accountId, string projectName,
        CancellationToken cancellationToken = default)
    {
        _logGetGitHubConfig(_logger, projectName, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var result = await BuildProject(adapter, accountId, projectName).GetAsync(null, cancellationToken)
                                     .NoSync();
            _logGetGitHubConfigSucceeded(_logger, projectName, null);
            return result?.Result?.Source;
        }
        catch (Exception ex)
        {
            _logGetGitHubConfigFailed(_logger, projectName, ex);
            throw;
        }
    }

    public async ValueTask<PagesDeployment> CreateDeployment(string accountId, string projectName, string branch,
        CancellationToken cancellationToken = default)
    {
        _logCreateDeployment(_logger, projectName, branch, null);
        IRequestAdapter adapter = await _client.GetRequestAdapter(cancellationToken).NoSync();
        try
        {
            var deployment = new MultipartBody();
            deployment.AddOrReplacePart("branch", "text/plain", branch);

            PagesDeploymentCreateDeployment200Response? result = await BuildProject(adapter, accountId, projectName)
                                                                     .Deployments.PostAsync(deployment, null,
                                                                         cancellationToken).NoSync();
            _logCreateDeploymentSucceeded(_logger, projectName, branch, null);
            return result?.Result ?? throw new InvalidOperationException("Failed to create deployment: result is null");
        }
        catch (Exception ex)
        {
            _logCreateDeploymentFailed(_logger, projectName, branch, ex);
            throw;
        }
    }

    internal static ProjectsRequestBuilder BuildProjects(IRequestAdapter adapter, string accountId)
    {
        string baseUrl = adapter.BaseUrl ?? throw new InvalidOperationException("The Cloudflare request adapter has no base URL.");
        return new ProjectsRequestBuilder(new Dictionary<string, object> { ["baseurl"] = baseUrl, ["accountId"] = accountId }, adapter);
    }

    internal static WithProjectNameItemRequestBuilder BuildProject(IRequestAdapter adapter, string accountId, string projectName)
    {
        string baseUrl = adapter.BaseUrl ?? throw new InvalidOperationException("The Cloudflare request adapter has no base URL.");
        return new WithProjectNameItemRequestBuilder(new Dictionary<string, object> { ["baseurl"] = baseUrl, ["accountId"] = accountId, ["projectName"] = projectName }, adapter);
    }
}
