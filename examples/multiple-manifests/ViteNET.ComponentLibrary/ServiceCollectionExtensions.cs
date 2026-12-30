// Copyright (c) 2026 Quetzal Rivera.
// Licensed under the MIT License, See LICENCE in the project root for license information.

using Microsoft.Extensions.DependencyInjection;
using Vite.AspNetCore;

namespace ViteNET.ComponentLibrary;

public static class ServiceCollectionExtensions
{
    public const string ManifestName = "ComponentLibrary";

    /// <summary>
    /// Registers the Vite manifest for <c>ViteNET.ComponentLibrary</c>.
    /// Its assets are served from <c>_content/ViteNET.ComponentLibrary</c> and always read
    /// from the pre-built manifest even when the host application runs a Vite dev server.
    /// </summary>
    public static IServiceCollection AddViteComponentLibrary(this IServiceCollection services)
    {
        return services.AddViteManifest(
            ManifestName,
            options =>
            {
                options.Base = "_content/ViteNET.ComponentLibrary";
                // Use "manifest.json" at the root of wwwroot because RCL Static Web Assets
                // excludes dot-directories like ".vite/" by default.
                options.Manifest = "manifest.json";
            }
        );
    }
}
