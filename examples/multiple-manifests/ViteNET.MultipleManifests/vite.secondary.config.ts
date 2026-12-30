/**
 * Name: vite.secondary.config.ts
 * Description: Vite configuration file for the secondary same-project manifest.
 */

import path from 'node:path';
import { defineConfig } from 'vite';

// Pattern for CSS files
const cssPattern = /\.css$/;
// Pattern for image files
const imagePattern = /\.(png|jpe?g|gif|svg|webp|avif)$/;

export default defineConfig({
    appType: 'custom',
    root: path.resolve(import.meta.dirname, 'Assets/secondary'),
    publicDir: false,
    build: {
        manifest: 'manifest.json',
        emptyOutDir: true,
        outDir: path.resolve(import.meta.dirname, 'wwwroot/secondary'),
        assetsDir: '',
        rollupOptions: {
            input: path.resolve(import.meta.dirname, 'Assets/secondary/secondary.ts'),
            output: {
                entryFileNames: 'js/[name].[hash].js',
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
