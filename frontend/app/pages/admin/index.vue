<script setup lang="ts">
import type { TableColumn } from '@nuxt/ui'
import type { CategoryResponse, ProductListItemResponse } from '~/types/catalog'
import { formatCurrency, formatDateTime } from '~/utils/formatters'

definePageMeta({ layout: 'admin' })

const { fetchFlat } = useCategories()
const { fetchPaged } = useProducts()

const { data: categories, pending: categoriesPending } = await useAsyncData(
  'admin-overview-categories',
  () => fetchFlat(true),
  { default: () => [] as CategoryResponse[] }
)

const { data: allProducts, pending: productsPending } = await useAsyncData(
  'admin-overview-all-products',
  () => fetchPaged({ onlyActive: false, page: 1, pageSize: 5, sortBy: 'newest' })
)

const { data: activeProducts } = await useAsyncData(
  'admin-overview-active-products',
  () => fetchPaged({ onlyActive: true, isActive: true, page: 1, pageSize: 1 })
)

const totalCategories = computed(() => categories.value?.length ?? 0)
const activeCategories = computed(
  () => categories.value?.filter(c => c.isActive).length ?? 0
)
const totalProducts = computed(() => allProducts.value?.totalCount ?? 0)
const activeProductsCount = computed(() => activeProducts.value?.totalCount ?? 0)

const columns: TableColumn<ProductListItemResponse>[] = [
  { id: 'title', accessorKey: 'title', header: 'Product' },
  { id: 'categoryName', accessorKey: 'categoryName', header: 'Category' },
  { id: 'basePrice', accessorKey: 'basePrice', header: 'Base Price' },
  { id: 'optionGroupCount', accessorKey: 'optionGroupCount', header: 'Options' },
  { id: 'isActive', accessorKey: 'isActive', header: 'Status' },
  { id: 'updatedAtUtc', accessorKey: 'updatedAtUtc', header: 'Updated' },
  { id: 'actions', header: '' }
]
</script>

<template>
  <div class="space-y-6">
    <!-- Quick Actions -->
    <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
      <div>
        <h2 class="text-xl font-bold tracking-tight">Catalog Dashboard</h2>
        <p class="text-sm text-muted mt-0.5">
          Manage your category hierarchy, configurable products, and option pricing rules.
        </p>
      </div>

      <div class="flex flex-wrap items-center gap-2">
        <UButton
          to="/admin/products/create"
          icon="i-lucide-plus"
          label="Add New Product"
          color="primary"
        />
        <UButton
          to="/admin/categories"
          icon="i-lucide-folder-tree"
          label="Manage Categories"
          variant="soft"
          color="neutral"
        />
        <UButton
          to="/"
          icon="i-lucide-store"
          label="Open Storefront"
          variant="outline"
          color="neutral"
        />
      </div>
    </div>

    <!-- KPI Cards -->
    <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
      <UCard>
        <div class="flex items-center justify-between">
          <div>
            <p class="text-xs font-medium uppercase tracking-wider text-muted">
              Total Categories
            </p>
            <p class="text-2xl font-bold mt-1">
              {{ categoriesPending ? '—' : totalCategories }}
            </p>
          </div>
          <div class="size-10 rounded-xl bg-primary/10 text-primary flex items-center justify-center">
            <UIcon name="i-lucide-folder-tree" class="size-5" />
          </div>
        </div>
      </UCard>

      <UCard>
        <div class="flex items-center justify-between">
          <div>
            <p class="text-xs font-medium uppercase tracking-wider text-muted">
              Active Categories
            </p>
            <p class="text-2xl font-bold mt-1">
              {{ categoriesPending ? '—' : activeCategories }}
            </p>
          </div>
          <div class="size-10 rounded-xl bg-success/10 text-success flex items-center justify-center">
            <UIcon name="i-lucide-check-circle-2" class="size-5" />
          </div>
        </div>
      </UCard>

      <UCard>
        <div class="flex items-center justify-between">
          <div>
            <p class="text-xs font-medium uppercase tracking-wider text-muted">
              Total Products
            </p>
            <p class="text-2xl font-bold mt-1">
              {{ productsPending ? '—' : totalProducts }}
            </p>
          </div>
          <div class="size-10 rounded-xl bg-primary/10 text-primary flex items-center justify-center">
            <UIcon name="i-lucide-package" class="size-5" />
          </div>
        </div>
      </UCard>

      <UCard>
        <div class="flex items-center justify-between">
          <div>
            <p class="text-xs font-medium uppercase tracking-wider text-muted">
              Active Products
            </p>
            <p class="text-2xl font-bold mt-1">
              {{ productsPending ? '—' : activeProductsCount }}
            </p>
          </div>
          <div class="size-10 rounded-xl bg-success/10 text-success flex items-center justify-center">
            <UIcon name="i-lucide-sparkles" class="size-5" />
          </div>
        </div>
      </UCard>
    </div>

    <!-- Recent Products Table -->
    <UCard>
      <template #header>
        <div class="flex items-center justify-between gap-2">
          <div class="flex items-center gap-2">
            <UIcon name="i-lucide-clock" class="size-4 text-primary" />
            <h3 class="font-semibold text-base">Recent Products</h3>
          </div>
          <UButton
            to="/admin/products"
            label="View All Products"
            trailing-icon="i-lucide-arrow-right"
            variant="ghost"
            color="primary"
            size="xs"
          />
        </div>
      </template>

      <UTable
        :data="allProducts?.items ?? []"
        :columns="columns"
        :loading="productsPending"
        empty="No products created yet."
      >
        <template #title-cell="{ row }">
          <div class="min-w-0">
            <p class="font-medium text-sm truncate">{{ row.original.title }}</p>
            <p class="text-xs text-muted truncate">{{ row.original.slug }}</p>
          </div>
        </template>

        <template #categoryName-cell="{ row }">
          <UBadge :label="row.original.categoryName" color="primary" variant="soft" size="xs" />
        </template>

        <template #basePrice-cell="{ row }">
          <span class="font-medium text-sm">
            {{ formatCurrency(row.original.basePrice, row.original.currency) }}
          </span>
        </template>

        <template #optionGroupCount-cell="{ row }">
          <UBadge
            :label="`${row.original.optionGroupCount} groups`"
            color="neutral"
            variant="subtle"
            size="xs"
          />
        </template>

        <template #isActive-cell="{ row }">
          <UBadge
            :label="row.original.isActive ? 'Active' : 'Inactive'"
            :color="row.original.isActive ? 'success' : 'neutral'"
            variant="soft"
            size="xs"
          />
        </template>

        <template #updatedAtUtc-cell="{ row }">
          <span class="text-xs text-muted">
            {{ formatDateTime(row.original.updatedAtUtc) }}
          </span>
        </template>

        <template #actions-cell="{ row }">
          <div class="flex justify-end gap-1">
            <UButton
              :to="`/products/${row.original.id}`"
              icon="i-lucide-eye"
              size="xs"
              variant="ghost"
              color="neutral"
              aria-label="View product"
            />
            <UButton
              :to="`/admin/products/${row.original.id}/edit`"
              icon="i-lucide-pencil"
              size="xs"
              variant="ghost"
              color="primary"
              aria-label="Edit product"
            />
          </div>
        </template>
      </UTable>
    </UCard>
  </div>
</template>
