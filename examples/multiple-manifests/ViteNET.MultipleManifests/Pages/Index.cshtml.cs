// Copyright (c) 2026 Quetzal Rivera.
// Licensed under the MIT License, See LICENCE in the project root for license information.

using Microsoft.AspNetCore.Mvc.RazorPages;
using Vite.AspNetCore;

namespace ViteNET.MultipleManifests.Pages;

public class IndexModel([FromKeyedServices("secondary")] IViteManifest secondaryManifest)
    : PageModel
{
    public string? SecondaryEntryFile { get; private set; }

    public void OnGet()
    {
        // Programmatic access to a named manifest using .NET 8 keyed services
        this.SecondaryEntryFile = secondaryManifest["secondary.ts"]?.File;
    }
}
