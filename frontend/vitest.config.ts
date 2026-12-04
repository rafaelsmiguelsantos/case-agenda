import { fileURLToPath, URL } from 'node:url'
import { defineConfig, mergeConfig } from 'vitest/config'
import viteConfig from './vite.config.ts'

/**
 * Test configuration is kept apart from the build configuration: the build has
 * no business knowing about jsdom, and `vue-tsc` type checks both separately.
 */
export default mergeConfig(
  viteConfig,
  defineConfig({
    resolve: {
      alias: {
        '@': fileURLToPath(new URL('./src', import.meta.url)),
      },
    },
    test: {
      environment: 'jsdom',
      globals: true,
      include: ['src/**/*.spec.ts'],
      setupFiles: ['./src/tests/setup.ts'],
      coverage: {
        provider: 'v8',
        include: ['src/**/*.{ts,vue}'],
        exclude: ['src/tests/**', 'src/main.ts', 'src/router/**', 'src/**/*.spec.ts'],
      },
    },
  }),
)
