<script setup lang="ts">
const route = useRoute()
const colorMode = useColorMode()

const isDark = computed({
  get: () => colorMode.value === 'dark',
  set: (value: boolean) => {
    colorMode.preference = value ? 'dark' : 'light'
  }
})
</script>

<template>
  <div class="min-h-screen flex flex-col bg-default text-default">
    <header class="sticky top-0 z-40 border-b border-default bg-default/85 backdrop-blur-md">
      <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between gap-4">
        <NuxtLink to="/" class="flex items-center gap-2.5 group">
          <div class="size-9 rounded-lg bg-primary/10 border border-primary/20 flex items-center justify-center text-primary transition-colors group-hover:bg-primary group-hover:text-inverted">
            <UIcon name="i-lucide-layers" class="size-5" />
          </div>
          <div class="flex flex-col">
            <span class="font-semibold tracking-tight text-base leading-none">
              Product Catalog
            </span>
            <span class="text-xs text-muted mt-0.5 hidden sm:inline">
              Configurable Storefront
            </span>
          </div>
        </NuxtLink>

        <nav class="flex items-center gap-2">
          <UButton
            to="/"
            icon="i-lucide-store"
            label="Storefront"
            :variant="route.path === '/' || route.path.startsWith('/products') ? 'soft' : 'ghost'"
            :color="route.path === '/' || route.path.startsWith('/products') ? 'primary' : 'neutral'"
            size="sm"
          />
          <UButton
            to="/admin"
            icon="i-lucide-sliders-horizontal"
            label="Admin Panel"
            :variant="route.path.startsWith('/admin') ? 'soft' : 'ghost'"
            :color="route.path.startsWith('/admin') ? 'primary' : 'neutral'"
            size="sm"
          />

          <ClientOnly>
            <UButton
              :icon="isDark ? 'i-lucide-sun' : 'i-lucide-moon'"
              color="neutral"
              variant="ghost"
              size="sm"
              aria-label="Toggle color mode"
              @click="isDark = !isDark"
            />
            <template #fallback>
              <UButton
                icon="i-lucide-moon"
                color="neutral"
                variant="ghost"
                size="sm"
                aria-label="Toggle color mode"
              />
            </template>
          </ClientOnly>
        </nav>
      </div>
    </header>

    <main class="flex-1 w-full max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-6 sm:py-8">
      <slot />
    </main>

    <footer class="border-t border-default bg-elevated/40">
      <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-5 flex flex-col sm:flex-row items-center justify-between gap-2 text-xs text-muted">
        <p>Product Catalog &middot; Dynamic Pricing &amp; Hierarchical Categories</p>
        <div class="flex items-center gap-4">
          <NuxtLink to="/" class="hover:text-default transition-colors">
            Catalog
          </NuxtLink>
          <NuxtLink to="/admin/products" class="hover:text-default transition-colors">
            Manage Products
          </NuxtLink>
          <NuxtLink to="/admin/categories" class="hover:text-default transition-colors">
            Manage Categories
          </NuxtLink>
        </div>
      </div>
    </footer>
  </div>
</template>
