// Copyright (c) 2026 Quetzal Rivera.
// Licensed under the MIT License, See LICENCE in the project root for license information.

using System.ComponentModel;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Vite.AspNetCore.TagHelpers;

/// <summary>
/// This tag helper is used to replace the vite-src and vite-href attributes with the correct file path according to the entry in the "manifest.json" file.
/// </summary>
[HtmlTargetElement("script", Attributes = VITE_SRC_ATTRIBUTE)]
[HtmlTargetElement("link", Attributes = VITE_HREF_ATTRIBUTE)]
[EditorBrowsable(EditorBrowsableState.Never)]
public class ViteTagHelper : TagHelper
{
    private static readonly Regex ScriptRegex =
        new(@"\.(js|ts|jsx|tsx|cjs|cts|mjs|mts)$", RegexOptions.Compiled);

    private const string VITE_HREF_ATTRIBUTE = "vite-href";
    private const string VITE_SRC_ATTRIBUTE = "vite-src";
    private const string VITE_MANIFEST_ATTRIBUTE = "vite-manifest";
    private const string LINK_AS_ATTRIBUTE = "as";
    private const string LINK_AS_STYLE = "style";
    private const string LINK_REL_ATTRIBUTE = "rel";
    private const string LINK_REL_STYLESHEET = "stylesheet";

    private readonly ILogger<ViteTagHelper> logger;
    private readonly IViteManifest? defaultManifest;
    private readonly IViteDevServerStatus devServerStatus;
    private readonly ViteTagHelperMonitor helperService;
    private readonly IUrlHelperFactory urlHelperFactory;
    private readonly string? basePath;
    private readonly bool useReactRefresh;

    /// <summary>
    /// Initializes a new instance of the <see cref="ViteTagHelper"/> class.
    /// </summary>
    [ActivatorUtilitiesConstructor]
    public ViteTagHelper(
        ILogger<ViteTagHelper> logger,
        IViteDevServerStatus devServerStatus,
        ViteTagHelperMonitor helperService,
        IOptions<ViteOptions> viteOptions,
        IUrlHelperFactory urlHelperFactory
    )
    {
        this.logger = logger;
        this.devServerStatus = devServerStatus;
        this.helperService = helperService;
        this.urlHelperFactory = urlHelperFactory;
        this.basePath = viteOptions.Value.Base?.Replace('\\', '/').Trim('/');
        this.useReactRefresh = viteOptions.Value.Server.UseReactRefresh ?? false;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ViteTagHelper"/> class with an explicit default manifest.
    /// </summary>
    public ViteTagHelper(
        ILogger<ViteTagHelper> logger,
        IViteManifest manifest,
        IViteDevServerStatus devServerStatus,
        ViteTagHelperMonitor helperService,
        IOptions<ViteOptions> viteOptions,
        IUrlHelperFactory urlHelperFactory
    )
        : this(logger, devServerStatus, helperService, viteOptions, urlHelperFactory)
    {
        this.defaultManifest = manifest;
    }

    /// <summary>
    /// The entry name in the manifest file.
    /// The manifest can only be accessed after building the assets with 'npm run build'.
    /// </summary>
    [HtmlAttributeName(VITE_SRC_ATTRIBUTE)]
    public string? ViteSrc { get; set; }

    /// <summary>
    /// The entry name in the manifest file.
    /// The manifest can only be accessed after building the assets with 'npm run build'.
    /// </summary>
    [HtmlAttributeName(VITE_HREF_ATTRIBUTE)]
    public string? ViteHref { get; set; }

    /// <summary>
    /// The key of a named manifest registered via <see cref="ServiceCollectionExtensions.AddViteManifest(IServiceCollection, string, Action{ViteManifestOptions}?, ServiceLifetime)"/>.
    /// When omitted, the main application manifest (and dev server, if enabled) is used.
    /// </summary>
    [HtmlAttributeName(VITE_MANIFEST_ATTRIBUTE)]
    public string? ViteManifestName { get; set; }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    // Set the Order property to int.MinValue to ensure this tag helper is executed before any other tag helpers with a higher Order value
    public override int Order => int.MinValue;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        // because some people might shout their tag names like SCRIPT and LINK!
        var tagName = output.TagName.ToLowerInvariant();

        var (attribute, value) = tagName switch
        {
            "script" => (attribute: "src", value: this.ViteSrc),
            "link" => (attribute: "href", value: this.ViteHref),
            _ => throw new NotImplementedException("This case should never happen"),
        };

        // Remove the vite attributes from the output
        output.Attributes.RemoveAll($"vite-{attribute}");
        output.Attributes.RemoveAll(VITE_MANIFEST_ATTRIBUTE);

        // If the value is empty or null, we don't need to do anything
        if (string.IsNullOrWhiteSpace(value))
        {
            this.logger.LogViteAttributeMissing(attribute, this.ViewContext.View.Path);
            return;
        }

        var isNamedManifest = !string.IsNullOrWhiteSpace(this.ViteManifestName);
        var useDevServer = !isNamedManifest && this.devServerStatus.IsEnabled;
        string? resolvedBasePath = this.basePath;
        IViteManifest? manifest = null;

        if (isNamedManifest)
        {
            var manifestName = this.ViteManifestName!.Trim();
            var requestServices = this.ViewContext.HttpContext.RequestServices;
            manifest = requestServices.GetKeyedService<IViteManifest>(manifestName);

            if (manifest is null)
            {
                this.logger.LogViteNamedManifestNotFound(
                    manifestName,
                    this.ViewContext.View.Path
                );
                output.SuppressOutput();
                return;
            }

            var namedOptions = requestServices
                .GetRequiredService<IOptionsMonitor<ViteManifestOptions>>()
                .Get(manifestName);
            resolvedBasePath = namedOptions.Base?.Replace('\\', '/').Trim('/');
        }
        else if (!useDevServer)
        {
            manifest =
                this.defaultManifest
                ?? this.ViewContext.HttpContext.RequestServices.GetRequiredService<IViteManifest>();
        }

        // Removes the leading '~/' from the value. This is needed because the manifest file doesn't contain the leading '~/' or '/'.
        value = value.TrimStart('~', '/');
        // If the base path is not null, remove it from the value.
        if (
            !string.IsNullOrEmpty(resolvedBasePath)
            && (
                value.Equals(resolvedBasePath, StringComparison.OrdinalIgnoreCase)
                || value.StartsWith(
                    $"{resolvedBasePath}/",
                    StringComparison.OrdinalIgnoreCase
                )
            )
        )
        {
            value = value[resolvedBasePath.Length..].TrimStart('/');
        }

        var urlHelper = this.urlHelperFactory.GetUrlHelper(this.ViewContext);
        string file;

        // If the Vite development server is enabled (only applies to the main manifest), don't load the files from the manifest.
        if (useDevServer)
        {
            // If the tagName is a link and the file is a script, destroy the element.
            if (tagName == "link" && ScriptRegex.IsMatch(value))
            {
                output.SuppressOutput();
                return;
            }

            var devBasePath = this.devServerStatus.ServerUrlWithBasePath;

            // If the Vite script was not inserted, it will be prepended to the current element tag.
            if (!this.helperService.IsDevScriptInjected)
            {
                var viteClientUrl = devBasePath + "/@vite/client";

                // Add the script tag to the output

                if (this.useReactRefresh)
                {
                    var viteReactRefreshUrl = devBasePath + "/@react-refresh";

                    output.PreElement.AppendHtml(
                        "<script type=\"module\">\n"
                            + "    import RefreshRuntime from \""
                            + viteReactRefreshUrl
                            + "\";\n"
                            + "    RefreshRuntime.injectIntoGlobalHook(window);\n"
                            + "    window.$RefreshReg$ = () => { };\n"
                            + "    window.$RefreshSig$ = () => (type) => type;\n"
                            + "    window.__vite_plugin_react_preamble_installed__ = true;\n"
                            + "</script>\n"
                    );
                }

                output.PreElement.AppendHtml(
                    $"<script type=\"module\" src=\"{viteClientUrl}\"></script>"
                );

                // Set the flag to true to avoid adding the script tag multiple times
                this.helperService.IsDevScriptInjected = true;
            }

            // Build the url to the file path.
            file = $"{devBasePath}/{value}";
        }
        else
        {
            // If the entry is not found, log an error and return
            if (!manifest!.ContainsKey(value))
            {
                this.logger.LogViteManifestKeyNotFound(value, this.ViewContext.View.Path);
                output.SuppressOutput();
                return;
            }

            // If the entry name looks like a script and the tagName is a 'link' of kind 'stylesheet', render the css file.
            var relAttr = output.Attributes[LINK_REL_ATTRIBUTE]?.Value.ToString();
            var asAttr = output.Attributes[LINK_AS_ATTRIBUTE]?.Value.ToString();
            if (
                tagName == "link"
                && (relAttr == LINK_REL_STYLESHEET || asAttr == LINK_AS_STYLE)
                && ScriptRegex.IsMatch(value)
            )
            {
                // Get the styles from the entry
                IEnumerable<string> cssFiles = manifest
                    .GetRecursiveCssFiles(value)
                    .Reverse()
                    .ToList();
                // Get the number of styles
                var count = cssFiles.Count();
                // If the entrypoint doesn't have css files, destroy it.
                if (count == 0)
                {
                    this.logger.LogEntryDoesntHaveCssChunks(value);
                    output.SuppressOutput();
                    return;
                }

                // Get the file path from the 'manifest.json' file
                file = urlHelper.Content(
                    $"~/{(string.IsNullOrEmpty(resolvedBasePath) ? string.Empty : $"{resolvedBasePath}/")}{cssFiles!.First()}"
                );

                // If there are more of one css file, create clones of the element keeping all attributes
                if (count > 1)
                {
                    cssFiles = cssFiles!.Skip(1).Reverse();
                    var sharedAttributes = new TagHelperAttributeList(output.Attributes);
                    // If the attribute 'id' exists, remove it, otherwise it will be duplicated.
                    var idAttr = sharedAttributes["id"];
                    if (idAttr != null)
                    {
                        sharedAttributes.Remove(idAttr);
                    }

                    foreach (var cssFile in cssFiles)
                    {
                        // Get the file path from the 'manifest.json' file
                        var filePath = urlHelper.Content(
                            $"~/{(string.IsNullOrEmpty(resolvedBasePath) ? string.Empty : $"{resolvedBasePath}/")}{cssFile}"
                        );

                        var linkOutput = new TagHelperOutput(
                            "link",
                            new TagHelperAttributeList(sharedAttributes),
                            (_, _) =>
                                Task.Factory.StartNew<TagHelperContent>(
                                    () => new DefaultTagHelperContent()
                                )
                        );
                        linkOutput.Attributes.SetAttribute("href", filePath);

                        output.PreElement.AppendHtml(linkOutput);
                    }
                }
            }
            else
            {
                var entry = manifest[value]!;
                // Get the real file path from the 'manifest.json' file
                file = urlHelper.Content(
                    $"~/{(string.IsNullOrEmpty(resolvedBasePath) ? string.Empty : $"{resolvedBasePath}/")}{entry.File}"
                );
            }
        }

        // Update the attributes.
        output.Attributes.SetAttribute(
            new TagHelperAttribute(attribute, file, HtmlAttributeValueStyle.DoubleQuotes)
        );
    }
}
