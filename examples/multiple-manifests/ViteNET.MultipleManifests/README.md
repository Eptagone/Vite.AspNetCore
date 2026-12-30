# ViteNET.MultipleManifests

This is an example project to show how to use multiple Vite manifests. It loads a secondary manifest from the same project (`secondary`) and another one from a Class Library (`ViteNET.ComponentLibrary`).

## How to run

Build the Vite assets from `examples/` (`npm install && npm run build --workspace=vitenet-multiple-component-library --workspace=vitenet-multiple-manifests`), then run the ASP.NET application with `dotnet run` or press `F5` in Visual Studio.
