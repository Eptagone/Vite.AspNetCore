// Copyright (c) 2026 Quetzal Rivera.
// Licensed under the MIT License, See LICENCE in the project root for license information.

using Vite.AspNetCore;
using ViteNET.ComponentLibrary;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// 1. Main project manifest (uses the Vite dev server in Development).
builder.Services.AddViteServices(options =>
{
    options.Server.AutoRun = true;
    options.Server.Https = true;
});

// 2. Additional manifest from the SAME project (wwwroot/secondary/manifest.json).
// Always read from its manifest file even when the main project runs a Vite dev server.
builder.Services.AddViteManifest(
    "secondary",
    options =>
    {
        options.Base = "secondary";
        options.Manifest = "manifest.json";
    }
);

// 3. Additional manifest from ANOTHER project (a Razor Class Library).
builder.Services.AddViteComponentLibrary();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapRazorPages();

if (app.Environment.IsDevelopment())
{
    app.UseWebSockets();
    // Use Vite Dev Server as middleware for the main project manifest.
    app.UseViteDevelopmentServer(true);
}

app.Run();
