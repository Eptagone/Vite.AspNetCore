# Examples

This directory contains examples of using the `Vite.AspNetCore` package.

## Available Examples

### Examples with the .NET frameworks

All of these projects implement the same website using different .NET frameworks. The site is based on the Vite templates and looks like this:

![ViteNET](../docs/vitenet.png)

- [ViteNET.RazorPages](net/ViteNET.RazorPages/README.md) - An example of using `Vite.AspNetCore` with Razor Pages.
- [ViteNET.MVC](net/ViteNET.MVC/README.md) - An example of using `Vite.AspNetCore` with MVC.
- [ViteNET.BlazorServer](net/ViteNET.BlazorServer/README.md) - An example of using `Vite.AspNetCore` with Blazor Server.

### Examples with JS libraries

- [ViteNET.React](libraries/ViteNET.React/README.md) - An example of using `Vite.AspNetCore` with React.
- [ViteNET.Solid](libraries/ViteNET.Solid/README.md) - An example of using `Vite.AspNetCore` with SolidJS.
- [ViteNET.TailwindCSS](libraries/ViteNET.Tailwind/README.md) - An example of using `Vite.AspNetCore` with Tailwind CSS.

### Multiple manifests

- [ViteNET.MultipleManifests](multiple-manifests/ViteNET.MultipleManifests/README.md) - Demonstrates loading the main manifest alongside an additional manifest from the same project and a manifest from a Razor Class Library (`ViteNET.ComponentLibrary`).
