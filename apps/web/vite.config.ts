import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: { port: 5173, strictPort: true },
  build: {
    rollupOptions: {
      output: {
        manualChunks(id) {
          const modulePath = id.replaceAll('\\', '/');
          // Keep CSS ordering and the existing lazy PDF/3D boundaries intact.
          if (/\.(?:css|scss|sass|less)(?:\?|$)/.test(modulePath)) return;
          if (/\/node_modules\/(?:react|react-dom|scheduler)\//.test(modulePath)) return 'react-vendor';
          if (modulePath.includes('/node_modules/leaflet/')) return 'leaflet';
        },
      },
    },
  },
});
