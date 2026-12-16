import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

const api = 'http://localhost:5080'

export default defineConfig({
  plugins: [react()],
  server: { proxy: { '/api': api, '/r/': api, '/hubs': { target: api, ws: true } } },
})
