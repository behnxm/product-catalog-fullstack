<script setup lang="ts">
import type { BreadcrumbItem } from '@nuxt/ui'
import { formatCurrency } from '~/utils/formatters'

const route = useRoute()
const productId = computed(() => String(route.params.id))

const { fetchById } = useProducts()
const { extractApiError } = useApi()

const {
  data: product,
  pending,
  error
} = await useAsyncData(
  () => `product-detail-${productId.value}`,
  () => fetchById(productId.value),
  { watch: [productId] }
)

const breadcrumbs = computed<BreadcrumbItem[]>(() => {
  const items: BreadcrumbItem[] = [
    { label: 'Catalog', to: '/', icon: 'i-lucide-store' }
  ]

  if (product.value) {
    for (const crumb of product.value.categoryBreadcrumbs) {
      items.push({
        label: crumb.name,
        to: `/?categoryId=${crumb.id}`
      })
    }
    items.push({
      label: product.value.title
    })
  }

  return items
})

const errorMessage = computed(() =>
  error.value ? extractApiError(error.value, 'Product could not be loaded.') : null
)
</script>

<template>
  <div class="space-y-6">
    <!-- Loading -->
    <div v-if="pending" class="space-y-5">
      <USkeleton class="h-5 w-72" />
      <USkeleton class="h-28 w-full" />
      <div class="grid grid-cols-1 lg:grid-cols-12 gap-6">
        <USkeleton class="h-80 lg:col-span-7" />
        <USkeleton class="h-80 lg:col-span-5" />
      </div>
    </div>

    <!-- Error / Not Found -->
    <UCard v-else-if="errorMessage || !product">
      <div class="text-center py-12 space-y-3">
        <UIcon name="i-lucide-package-x" class="size-10 text-error mx-auto" />
        <h1 class="text-lg font-semibold">Product Not Found</h1>
        <p class="text-sm text-muted max-w-md mx-auto">
          {{ errorMessage || 'The requested product does not exist or has been removed.' }}
        </p>
        <UButton
          to="/"
          label="Return to Catalog"
          icon="i-lucide-arrow-left"
          variant="soft"
        />
      </div>
    </UCard>

    <!-- Product Detail & Configurator -->
    <template v-else>
      <UBreadcrumb :items="breadcrumbs" />

      <UCard>
        <div class="flex flex-col md:flex-row md:items-start justify-between gap-4">
          <div class="space-y-2 max-w-3xl">
            <div class="flex flex-wrap items-center gap-2">
              <UBadge :label="product.categoryName" color="primary" variant="soft" />
              <UBadge
                :label="product.isActive ? 'Active' : 'Inactive'"
                :color="product.isActive ? 'success' : 'neutral'"
                variant="subtle"
              />
            </div>

            <h1 class="text-2xl sm:text-3xl font-bold tracking-tight">
              {{ product.title }}
            </h1>

            <p class="text-sm sm:text-base text-muted leading-relaxed">
              {{ product.description }}
            </p>
          </div>

          <div class="md:text-right shrink-0 p-3.5 rounded-xl bg-elevated/60 border border-default">
            <span class="text-xs text-muted block">Starting Base Price</span>
            <span class="text-2xl font-bold tracking-tight">
              {{ formatCurrency(product.basePrice, product.currency) }}
            </span>
            <span
              v-if="product.minPrice !== product.maxPrice"
              class="text-xs text-muted block mt-0.5"
            >
              Range: {{ formatCurrency(product.minPrice, product.currency) }} –
              {{ formatCurrency(product.maxPrice, product.currency) }}
            </span>
          </div>
        </div>
      </UCard>

      <CatalogProductPriceCalculator :product="product" />
    </template>
  </div>
</template>
