// Copyright (c) 2026 Quetzal Rivera.
// Licensed under the MIT License, See LICENCE in the project root for license information.

using Microsoft.Extensions.FileProviders;

namespace Vite.AspNetCore;

/// <summary>
/// Options for configuring an additional named Vite manifest.
/// </summary>
public record ViteManifestOptions
{
    /// <summary>
    /// The manifest file path relative to <see cref="Base"/> (or the custom file provider root).
    /// Defaults to ".vite/manifest.json".
    /// </summary>
    public string Manifest { get; set; } = ".vite/manifest.json";

    /// <summary>
    /// The URL base path / subfolder where the assets live (e.g., "_content/MyLibrary" or "admin").
    /// When no custom file provider is supplied, this is also prefixed when reading from the web root file provider.
    /// </summary>
    public string? Base { get; set; }

    /// <summary>
    /// Optional factory for creating an <see cref="IFileProvider"/> to read and watch the manifest
    /// (for example, a <c>ManifestEmbeddedFileProvider</c>).
    /// When <see langword="null"/>, <c>IWebHostEnvironment.WebRootFileProvider</c> is used.
    /// If the returned provider implements <see cref="IDisposable"/>, it is disposed with the manifest instance.
    /// </summary>
    public Func<IServiceProvider, IFileProvider>? FileProviderFactory { get; set; }
}
