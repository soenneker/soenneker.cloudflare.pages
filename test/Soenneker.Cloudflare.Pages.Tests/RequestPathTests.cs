using System;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace Soenneker.Cloudflare.Pages.Tests;

public sealed class RequestPathTests
{
    [Test]
    public void Builders_preserve_the_configured_base_url_and_path_parameters()
    {
        using var adapter = new HttpClientRequestAdapter(new AnonymousAuthenticationProvider()) { BaseUrl = "https://example.invalid/custom" };

        Uri projects = CloudflarePagesUtil.BuildProjects(adapter, "acc").ToGetRequestInformation().URI;
        if (projects.AbsoluteUri != "https://example.invalid/custom/accounts/acc/pages/projects")
            throw new InvalidOperationException($"Unexpected request URI {projects}");

        Uri project = CloudflarePagesUtil.BuildProject(adapter, "acc", "project").ToGetRequestInformation().URI;
        if (project.AbsoluteUri != "https://example.invalid/custom/accounts/acc/pages/projects/project")
            throw new InvalidOperationException($"Unexpected request URI {project}");
    }
}
