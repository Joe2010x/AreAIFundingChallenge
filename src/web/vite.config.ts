import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// GitHub Pages serves the app from https://<user>.github.io/<repo>/ — a subpath.
// Vite needs that path as `base`, otherwise asset URLs resolve to the domain root
// and the page loads blank. Local dev and a root deployment both want `/`.
//
// The Pages workflow sets GITHUB_PAGES_BASE=/AreAIFundingChallenge/ at build time.
const pagesBase = process.env.GITHUB_PAGES_BASE

export default defineConfig({
  base: pagesBase ?? '/',
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:5080',
        changeOrigin: true,
      },
    },
  },
})
