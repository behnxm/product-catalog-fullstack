export default defineNuxtConfig({
  compatibilityDate: '2026-01-01',
  devtools: { enabled: true },
  modules: ['@nuxt/ui'],
  css: ['~/assets/css/main.css'],
  runtimeConfig: {
    public: {
      apiBase: process.env.NUXT_PUBLIC_API_BASE || 'http://localhost:5050/api/v1'
    }
  },
  typescript: {
    strict: true
  },
  app: {
    head: {
      title: 'Product Catalog',
      meta: [
        {
          name: 'description',
          content: 'Configurable Product Catalog with Dynamic Pricing & Hierarchical Categories'
        }
      ]
    }
  }
})
