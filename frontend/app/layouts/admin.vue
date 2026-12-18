<script setup lang="ts">
const route = useRoute()
const colorMode = useColorMode()
const mobileNavOpen = ref(false)

const isDark = computed({
  get: () => colorMode.value === 'dark',
  set: (value: boolean) => {
    colorMode.preference = value ? 'dark' : 'light'
  }
})

const navItems = [
  { label: 'Overview', to: '/admin', icon: 'i-lucide-layout-dashboard', exact: true },
  { label: 'Products', to: '/admin/products', icon: 'i-lucide-package', exact: false },
  { label: 'Categories', to: '/admin/categories', icon: 'i-lucide-folder-tree', exact: false }
]

const sectionTitle = computed(() => {
  if (route.path === '/admin') return 'Overview'
  if (route.path.startsWith('/admin/categories')) return 'Categories'
  if (route.path === '/admin/products/create') return 'Create Product'
  if (route.path.endsWith('/edit')) return 'Edit Product'
  if (route.path.startsWith('/admin/products')) return 'Products'
  return 'Admin Console'
})

function isActiveNav(item: { to: string; exact: boolean }) {
  return item.exact ? route.path === item.to : route.path.startsWith(item.to)
}

watch(() => route.path, () => {
  mobileNavOpen.value = false
})
</script>

<template>
  <div class="min-h-screen flex bg-default text-default">
    <!-- Desktop Sidebar -->
    <aside class="hidden lg:flex lg:w-64 lg:flex-col border-r border-default bg-elevated/40 shrink-0">
      <div class="h-16 px-5 flex items-center gap-2.5 border-b border-default">
        <NuxtLink to="/admin" class="flex items-center gap-2.5">
          <div class="size-8 rounded-lg bg-primary flex items-center justify-center text-inverted">
            <UIcon name="i-lucide-sliders-horizontal" class="size-4" />
          </div>
          <div class="flex flex-col">
            <span class="font-semibold text-sm leading-none">Catalog Admin</span>
            <span class="text-[11px] text-muted mt-0.5">Management Console</span>
          </div>
        </NuxtLink>
      </div>

      <nav class="flex-1 p-3 space-y-1">
        <UButton
          v-for="item in navItems"
          :key="item.to"
          :to="item.to"
          :icon="item.icon"
          :label="item.label"
          :variant="isActiveNav(item) ? 'soft' : 'ghost'"
          :color="isActiveNav(item) ? 'primary' : 'neutral'"
          class="w-full justify-start"
        />
      </nav>

      <div class="p-3 border-t border-default">
        <UButton
          to="/"
          icon="i-lucide-external-link"
          label="View Storefront"
          variant="outline"
          color="neutral"
          class="w-full justify-start"
        />
      </div>
    </aside>

    <!-- Main Column -->
    <div class="flex-1 flex flex-col min-w-0">
      <header class="sticky top-0 z-30 h-16 border-b border-default bg-default/85 backdrop-blur-md px-4 sm:px-6 flex items-center justify-between gap-4">
        <div class="flex items-center gap-3">
          <UButton
            icon="i-lucide-menu"
            color="neutral"
            variant="ghost"
            class="lg:hidden"
            aria-label="Open navigation menu"
            @click="mobileNavOpen = !mobileNavOpen"
          />
          <h1 class="text-lg font-semibold tracking-tight">
            {{ sectionTitle }}
          </h1>
        </div>

        <div class="flex items-center gap-2">
          <UButton
            to="/"
            icon="i-lucide-store"
            label="Storefront"
            variant="ghost"
            color="neutral"
            size="sm"
            class="lg:hidden"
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
        </div>
      </header>

      <!-- Mobile Navigation Drawer/Panel -->
      <div v-if="mobileNavOpen" class="lg:hidden border-b border-default bg-elevated/60 p-3 space-y-1">
        <UButton
          v-for="item in navItems"
          :key="item.to"
          :to="item.to"
          :icon="item.icon"
          :label="item.label"
          :variant="isActiveNav(item) ? 'soft' : 'ghost'"
          :color="isActiveNav(item) ? 'primary' : 'neutral'"
          class="w-full justify-start"
        />
        <UButton
          to="/"
          icon="i-lucide-external-link"
          label="View Storefront"
          variant="outline"
          color="neutral"
          class="w-full justify-start mt-2"
        />
      </div>

      <main class="flex-1 p-4 sm:p-6 lg:p-8 max-w-7xl w-full mx-auto">
        <slot />
      </main>
    </div>
  </div>
</template>
