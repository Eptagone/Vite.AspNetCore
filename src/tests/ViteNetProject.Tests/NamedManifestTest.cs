// Copyright (c) 2026 Quetzal Rivera.
// Licensed under the MIT License, See LICENCE in the project root for license information.

using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using Vite.AspNetCore;
using Vite.AspNetCore.TagHelpers;

namespace ViteNetProject.Tests;

/// <summary>
/// Tests for named (additional) Vite manifests registered with AddViteManifest.
/// </summary>
public class NamedManifestTest : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string tempDir;
    private readonly WebApplicationFactory<Program> factory;

    public NamedManifestTest(WebApplicationFactory<Program> factory)
    {
        this.factory = factory;
        this.tempDir = Path.Combine(Path.GetTempPath(), $"vite-named-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(this.tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(this.tempDir))
        {
            Directory.Delete(this.tempDir, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    private string WriteTempManifest(string relativePath, string content)
    {
        var fullPath = Path.Combine(this.tempDir, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
        return fullPath;
    }

    private WebApplicationFactory<Program> CreateFactoryWithServices(
        Action<IServiceCollection> configureServices
    ) => this.factory.WithWebHostBuilder(builder => builder.ConfigureServices(configureServices));

    [Fact]
    public void NamedManifestResolvesViaKeyedServicesAndIsolatesKeys()
    {
        this.WriteTempManifest(
            "manifest.json",
            """
            {
              "src/main.ts": {
                "file": "js/secondary-main.js",
                "isEntry": true,
                "src": "src/main.ts"
              }
            }
            """
        );

        using var customFactory = this.CreateFactoryWithServices(services =>
        {
            services.AddViteManifest(
                "secondary",
                options =>
                {
                    options.Base = "secondary";
                    options.Manifest = "manifest.json";
                    options.FileProviderFactory = _ => new PhysicalFileProvider(this.tempDir);
                }
            );
        });

        var mainManifest = customFactory.Services.GetRequiredService<IViteManifest>();
        var secondaryManifest = customFactory.Services.GetRequiredKeyedService<IViteManifest>(
            "secondary"
        );

        var mainChunk = mainManifest["src/main.ts"];
        var secondaryChunk = secondaryManifest["src/main.ts"];

        Assert.NotNull(mainChunk);
        Assert.NotNull(secondaryChunk);
        Assert.NotEqual(mainChunk.File, secondaryChunk.File);
        Assert.Equal("js/secondary-main.js", secondaryChunk.File);
    }

    [Fact]
    public void NamedManifestIsReadEvenWhenDevServerIsEnabled()
    {
        this.WriteTempManifest(
            "manifest.json",
            """
            {
              "src/widget.ts": {
                "file": "js/widget.123.js",
                "isEntry": true,
                "src": "src/widget.ts"
              }
            }
            """
        );

        using var customFactory = this.CreateFactoryWithServices(services =>
        {
            services.Replace(
                ServiceDescriptor.Singleton<IViteDevServerStatus>(
                    new StubDevServerStatus(isEnabled: true)
                )
            );
            services.AddViteManifest(
                "Lib",
                options =>
                {
                    options.Base = "_content/Lib";
                    options.Manifest = "manifest.json";
                    options.FileProviderFactory = _ => new PhysicalFileProvider(this.tempDir);
                }
            );
        });

        var mainManifest = customFactory.Services.GetRequiredService<IViteManifest>();
        var libManifest = customFactory.Services.GetRequiredKeyedService<IViteManifest>("Lib");

        Assert.Null(mainManifest["src/main.ts"]);
        var widgetChunk = libManifest["src/widget.ts"];
        Assert.NotNull(widgetChunk);
        Assert.Equal("js/widget.123.js", widgetChunk.File);
    }

    [Fact]
    public async Task NamedManifestRefreshesAfterLegacyFallbackWatch()
    {
        // Note: options.Manifest defaults to ".vite/manifest.json", while file is written at "manifest.json"
        var manifestPath = this.WriteTempManifest(
            "manifest.json",
            """
            {
              "src/widget.ts": {
                "file": "js/widget.111.js",
                "isEntry": true,
                "src": "src/widget.ts"
              }
            }
            """
        );

        using var customFactory = this.CreateFactoryWithServices(services =>
        {
            services.AddViteManifest(
                "LegacyLib",
                options =>
                {
                    options.Base = "_content/LegacyLib";
                    options.FileProviderFactory = _ => new PhysicalFileProvider(this.tempDir);
                }
            );
        });

        var manifest = customFactory.Services.GetRequiredKeyedService<IViteManifest>("LegacyLib");
        var initialFile = manifest["src/widget.ts"]?.File;

        await File.WriteAllTextAsync(
            manifestPath,
            """
            {
              "src/widget.ts": {
                "file": "js/widget.222.js",
                "isEntry": true,
                "src": "src/widget.ts"
              }
            }
            """
        );

        await Task.Delay(100);

        var updatedFile = manifest["src/widget.ts"]?.File;

        Assert.Equal("js/widget.111.js", initialFile);
        Assert.Equal("js/widget.222.js", updatedFile);
    }

    [Fact]
    public void FileProviderDisposalRespectsOwnership()
    {
        var ownedProvider = new TrackingDisposableFileProvider();
        var sharedProvider = new TrackingDisposableFileProvider();

        var ownedServices = new ServiceCollection();
        ownedServices.AddLogging();
        ownedServices.AddSingleton<IWebHostEnvironment>(
            this.factory.Services.GetRequiredService<IWebHostEnvironment>()
        );
        ownedServices.AddSingleton<IHostApplicationLifetime>(
            this.factory.Services.GetRequiredService<IHostApplicationLifetime>()
        );
        ownedServices.AddViteManifest(
            "Owned",
            options =>
            {
                options.Manifest = "manifest.json";
                options.FileProviderFactory = _ => ownedProvider;
            }
        );

        using (var provider = ownedServices.BuildServiceProvider())
        {
            _ = provider.GetRequiredKeyedService<IViteManifest>("Owned");
        }

        Assert.True(ownedProvider.Disposed);

        var sharedServices = new ServiceCollection();
        sharedServices.AddLogging();
        sharedServices.AddSingleton<IWebHostEnvironment>(
            new StubWebHostEnvironment(
                this.factory.Services.GetRequiredService<IWebHostEnvironment>(),
                sharedProvider
            )
        );
        sharedServices.AddSingleton<IHostApplicationLifetime>(
            this.factory.Services.GetRequiredService<IHostApplicationLifetime>()
        );
        sharedServices.AddViteManifest(
            "Shared",
            options =>
            {
                options.Manifest = "manifest.json";
            }
        );

        using (var provider = sharedServices.BuildServiceProvider())
        {
            _ = provider.GetRequiredKeyedService<IViteManifest>("Shared");
        }

        Assert.False(sharedProvider.Disposed);
    }

    [Fact]
    public void AddViteManifestWorksWithoutAddViteServices()
    {
        this.WriteTempManifest(
            "manifest.json",
            """
            {
              "src/widget.ts": {
                "file": "js/widget.js",
                "isEntry": true
              }
            }
            """
        );

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IWebHostEnvironment>(
            this.factory.Services.GetRequiredService<IWebHostEnvironment>()
        );
        services.AddSingleton<IHostApplicationLifetime>(
            this.factory.Services.GetRequiredService<IHostApplicationLifetime>()
        );
        services.AddSingleton<IUrlHelperFactory, StubUrlHelperFactory>();
        services.AddTransient<ViteTagHelper>();
        services.AddViteManifest(
            "StandaloneLib",
            options =>
            {
                options.Base = "_content/StandaloneLib";
                options.Manifest = "manifest.json";
                options.FileProviderFactory = _ => new PhysicalFileProvider(this.tempDir);
            }
        );

        using var provider = services.BuildServiceProvider();

        var manifest = provider.GetRequiredKeyedService<IViteManifest>("StandaloneLib");
        var status = provider.GetRequiredService<IViteDevServerStatus>();
        var tagHelper = provider.GetRequiredService<ViteTagHelper>();

        Assert.NotNull(manifest["src/widget.ts"]);
        Assert.NotNull(status);
        Assert.NotNull(tagHelper);
    }

    [Fact]
    public void ViteTagHelperRendersNamedManifestWithDevServerEnabled()
    {
        this.WriteTempManifest(
            "manifest.json",
            """
            {
              "src/shared.ts": {
                "file": "js/shared.js",
                "css": ["css/shared.css"]
              },
              "src/widget.ts": {
                "file": "js/widget.999.js",
                "isEntry": true,
                "src": "src/widget.ts",
                "imports": ["src/shared.ts"],
                "css": ["css/widget.css"]
              }
            }
            """
        );

        using var customFactory = this.CreateFactoryWithServices(services =>
        {
            services.Replace(
                ServiceDescriptor.Singleton<IViteDevServerStatus>(
                    new StubDevServerStatus(isEnabled: true)
                )
            );
            services.AddSingleton<IUrlHelperFactory, StubUrlHelperFactory>();
            services.AddViteManifest(
                "MyLib",
                options =>
                {
                    options.Base = "_content/MyLib";
                    options.Manifest = "manifest.json";
                    options.FileProviderFactory = _ => new PhysicalFileProvider(this.tempDir);
                }
            );
        });

        using var scope = customFactory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var tagHelper = ActivatorUtilities.CreateInstance<ViteTagHelper>(sp);
        tagHelper.ViewContext = CreateViewContext(sp);

        // Script tag
        tagHelper.ViteManifestName = "MyLib";
        tagHelper.ViteSrc = "src/widget.ts";
        tagHelper.ViteHref = null;

        var scriptOutput = CreateOutput("script", ("type", "module"));
        tagHelper.Process(CreateContext("script"), scriptOutput);

        Assert.False(scriptOutput.Attributes.ContainsName("vite-manifest"));
        Assert.False(scriptOutput.Attributes.ContainsName("vite-src"));
        Assert.Equal("/_content/MyLib/js/widget.999.js", scriptOutput.Attributes["src"].Value);

        // Link tag with recursive CSS
        tagHelper.ViteSrc = null;
        tagHelper.ViteHref = "src/widget.ts";

        var linkOutput = CreateOutput("link", ("rel", "stylesheet"));
        tagHelper.Process(CreateContext("link"), linkOutput);

        Assert.False(linkOutput.IsContentModified && linkOutput.TagName is null);
        Assert.False(linkOutput.Attributes.ContainsName("vite-manifest"));
        Assert.False(linkOutput.Attributes.ContainsName("vite-href"));

        var preHtml = Render(linkOutput.PreElement);
        Assert.Contains("/_content/MyLib/css/widget.css", preHtml);
        Assert.Equal("/_content/MyLib/css/shared.css", linkOutput.Attributes["href"].Value);

        // Missing named manifest suppresses output
        tagHelper.ViteManifestName = "DoesNotExist";
        tagHelper.ViteSrc = "src/widget.ts";
        var missingOutput = CreateOutput("script", ("type", "module"));
        tagHelper.Process(CreateContext("script"), missingOutput);
        Assert.Null(missingOutput.TagName);
    }

    private static TagHelperContext CreateContext(string tagName) =>
        new(tagName, [], new Dictionary<object, object>(), Guid.NewGuid().ToString("N"));

    private static TagHelperOutput CreateOutput(
        string tagName,
        params (string Name, string Value)[] attributes
    )
    {
        var list = new TagHelperAttributeList();
        foreach (var (name, value) in attributes)
        {
            list.Add(name, value);
        }

        return new TagHelperOutput(
            tagName,
            list,
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
        );
    }

    private static ViewContext CreateViewContext(IServiceProvider serviceProvider)
    {
        var httpContext = new DefaultHttpContext { RequestServices = serviceProvider };
        return new ViewContext(
            new ActionContext(
                httpContext,
                new Microsoft.AspNetCore.Routing.RouteData(),
                new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()
            ),
            new StubView(),
            new ViewDataDictionary(
                new EmptyModelMetadataProvider(),
                new ModelStateDictionary()
            ),
            new TempDataDictionary(httpContext, new StubTempDataProvider()),
            TextWriter.Null,
            new HtmlHelperOptions()
        );
    }

    private static string Render(TagHelperContent content)
    {
        using var writer = new StringWriter();
        content.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }

    private sealed class StubDevServerStatus(bool isEnabled) : IViteDevServerStatus
    {
        public bool IsEnabled => isEnabled;

        public bool IsMiddlewareEnable => false;

        public string ServerUrl => "http://localhost:5173";

        public string ServerUrlWithBasePath => "http://localhost:5173";

        public string BasePath => string.Empty;
    }

    private sealed class StubWebHostEnvironment(
        IWebHostEnvironment inner,
        IFileProvider webRootFileProvider
    ) : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = inner.WebRootPath;

        public IFileProvider WebRootFileProvider { get; set; } = webRootFileProvider;

        public string ApplicationName { get; set; } = inner.ApplicationName;

        public IFileProvider ContentRootFileProvider { get; set; } =
            inner.ContentRootFileProvider;

        public string ContentRootPath { get; set; } = inner.ContentRootPath;

        public string EnvironmentName { get; set; } = inner.EnvironmentName;
    }

    private sealed class TrackingDisposableFileProvider : IFileProvider, IDisposable
    {
        public bool Disposed { get; private set; }

        public IDirectoryContents GetDirectoryContents(string subpath) =>
            NotFoundDirectoryContents.Singleton;

        public IFileInfo GetFileInfo(string subpath) => new NotFoundFileInfo(subpath);

        public IChangeToken Watch(string filter) => NullChangeToken.Singleton;

        public void Dispose() => this.Disposed = true;
    }

    private sealed class StubUrlHelperFactory : IUrlHelperFactory
    {
        public IUrlHelper GetUrlHelper(ActionContext context) => new StubUrlHelper(context);
    }

    private sealed class StubUrlHelper(ActionContext context) : IUrlHelper
    {
        public ActionContext ActionContext => context;

        public string? Action(UrlActionContext actionContext) => null;

        public string? Content(string? contentPath) => contentPath?.TrimStart('~');

        public bool IsLocalUrl(string? url) => true;

        public string? Link(string? routeName, object? values) => null;

        public string? RouteUrl(UrlRouteContext routeContext) => null;
    }

    private sealed class StubView : IView
    {
        public string Path => "/Pages/Test.cshtml";

        public Task RenderAsync(ViewContext context) => Task.CompletedTask;
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) =>
            new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
