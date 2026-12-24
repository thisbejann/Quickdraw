import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react(), tailwindcss()],
  // Each page is its own HTML file, served without the extension. An unknown address is a 404, not the landing page.
  appType: 'mpa',
  build: { rolldownOptions: { input: ['index.html', 'changelog.html', 'help.html'] } },
});
