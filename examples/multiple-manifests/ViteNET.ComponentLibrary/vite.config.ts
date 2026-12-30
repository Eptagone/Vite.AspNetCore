/**
 * Name: vite.config.ts
 * Description: Vite configuration file for the component library.
 */

import path from 'node:path';
import { defineConfig } from 'vite';

// Pattern for CSS files
const cssPattern = /\.css$/;
// Pattern for image files
const imagePattern = /\.(png|jpe?g|gif|svg|webp|avif)$/;

export default defineConfig({
    appType: 'custom',
    root: path.resolve(import.meta.dirname, 'Assets'),
    publicDir: false,
    build: {
        // Output manifest.json at wwwroot/manifest.json because ASP.NET Core RCL
        // Static Web Assets excludes dot-directories such as ".vite/" by default.
        manifest: 'manifest.json',
        emptyOutDir: true,
        outDir: path.resolve(import.meta.dirname, 'wwwroot'),
        assetsDir: '',
        rollupOptions: {
            input: path.resolve(import.meta.dirname, 'Assets/src/widget.ts'),
            output: {
                entryFileNames: 'js/[name].js',
                chunkFileNames: 'js/[name]-chunk.js',
                assetFileNames: (info) => {
                    const name = info.names?.[0] ?? '';
                    if (cssPattern.test(name)) {
                        return 'css/[name][extname]';
                    }
                    if (imagePattern.test(name)) {
                        return 'images/[name][extname]';
                    }
                    return 'assets/[name][extname]';
                },
            },
        },
    },
});
