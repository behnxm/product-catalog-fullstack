<script setup lang="ts">
import type { TableColumn } from '@nuxt/ui'
import type {
  CategoryTreeNodeResponse,
  PagedResult,
  ProductListItemResponse
} from '~/types/catalog'
import { flattenCategoryTree } from '~/composables/useCategories'
import { formatCurrency, formatDateTime } from '~/utils/formatters'

definePageMeta({ layout: 'admin' })

const ALL_CATEGORIES_SENTINEL = '__ALL__'

const toast = useToast()
const { fetchTree } = useCategories()
const { fetchPaged, toggleProductStatus, deleteProduct } = useProducts()
const { extractApiError } = useApi()

const searchInput = ref('')
const debouncedSearch = ref('')
const categoryFilter = ref(ALL_CATEGORIES_SENTINEL)
const statusFilter = ref<'all' | 'active' | 'inactive'>('all')
const page = ref(1)
const pageSize = 10

let searchTimer: ReturnType<typeof setTimeout> | null = null
watch(searchInput, (val) => {
  if (searchTimer) clearTimeout(searchTimer)
  searchTimer = setTimeout(() => {
    debouncedSearch.value = val.trim()
    page.value = 1
  }, 300)
})

onBeforeUnmount(() => {
  if (searchTimer) clearTimeout(searchTimer)
})

watch([categoryFilter, statusFilter], () => {
  page.value = 1
})

const { data: categoryTree } = await useAsyncData(
  'admin-products-categories',
  () => fetchTree(true),
  { default: () => [] as CategoryTreeNodeResponse[] }
)

const categoryItems = computed(() => [
  { label: 'All Categories', value: ALL_CATEGORIES_SENTINEL },
  ...flattenCategoryTree(categoryTree.value ?? []).map(c => ({
    label: c.isActive ? c.label : `${c.label} (Inactive)`,
    value: c.id
  }))
])

const statusItems = [
  { label: 'All Statuses', value: 'all' },
  { label: 'Active Only', value: 'active' },
  { label: 'Inactive Only', value: 'inactive' }
]

const isActiveQuery = computed<boolean | null>(() => {
  if (statusFilter.value === 'active') return true
  if (statusFilter.value === 'inactive') return false
  return null
})

const {
  data: productsResult,
  pending,
  refresh
} = await useAsyncData(
  'admin-products-table',
  () =>
    fetchPaged({
      search: debouncedSearch.value || undefined,
      categoryId:
        categoryFilter.value === ALL_CATEGORIES_SENTINEL ? null : categoryFilter.value,
      includeSubCategories: true,
      onlyActive: false,
      isActive: isActiveQuery.value,
      sortBy: 'newest',
      page: page.value,
      pageSize
    }),
  {
    watch: [debouncedSearch, categoryFilter, statusFilter, page],
    default: () =>
      ({
        items: [],
        totalCount: 0,
        page: 1,
        pageSize,
        totalPages: 0,
        hasPreviousPage: false,
        hasNextPage: false
      }) as PagedResult<ProductListItemResponse>
  }
)

const columns: TableColumn<ProductListItemResponse>[] = [
  { id: 'title', accessorKey: 'title', header: 'Product' },
  { id: 'categoryName', accessorKey: 'categoryName', header: 'Category' },
  { id: 'pricing', accessorKey: 'basePrice', header: 'Base & Range' },
  { id: 'optionGroupCount', accessorKey: 'optionGroupCount', header: 'Option Groups' },
  { id: 'isActive', accessorKey: 'isActive', header: 'Active' },
  { id: 'updatedAtUtc', accessorKey: 'updatedAtUtc', header: 'Updated' },
  { id: 'actions', header: '' }
]

async function handleToggleStatus(product: ProductListItemResponse, isActive: boolean) {
  try {
    await toggleProductStatus(product.id, isActive)
    toast.add({
      title: 'Status updated',
      description: `"${product.title}" is now ${isActive ? 'Active' : 'Inactive'}.`,
      color: 'success'
    })
    await refresh()
  } catch (err) {
    toast.add({
      title: 'Failed to update status',
      description: extractApiError(err),
      color: 'error'
    })
  }
}

const deleteModalOpen = ref(false)
const deletingProduct = ref<ProductListItemResponse | null>(null)
const deleting = ref(false)

function promptDelete(product: ProductListItemResponse) {
  deletingProduct.value = product
  deleteModalOpen.value = true
}

async function confirmDelete() {
  if (!deletingProduct.value) return
  deleting.value = true
  try {
    const title = deletingProduct.value.title
    await deleteProduct(deletingProduct.value.id)
    toast.add({
      title: 'Product deleted',
      description: `"${title}" has been removed.`,
      color: 'success'
    })
    deleteModalOpen.value = false
    deletingProduct.value = null
    await refresh()
  } catch (err) {
    toast.add({
      title: 'Failed to delete product',
      description: extractApiError(err),
      color: 'error'
    })
  } finally {
    deleting.value = false
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
      <div>
        <h2 class="text-xl font-bold tracking-tight">Products</h2>
        <p class="text-sm text-muted mt-0.5">
          Create, edit, configure option pricing groups, and manage product availability.
        </p>
      </div>

      <UButton
        to="/admin/products/create"
        icon="i-lucide-plus"
        label="Create Product"
        color="primary"
      />
    </div>

    <!-- Filters -->
    <UCard :ui="{ body: 'p-4' }">
      <div class="grid grid-cols-1 sm:grid-cols-12 gap-3 items-end">
        <UFormField label="Search" class="sm:col-span-5">
          <UInput
            v-model="searchInput"
            icon="i-lucide-search"
            placeholder="Search by title or description..."
            class="w-full"
          />
        </UFormField>

        <UFormField label="Category" class="sm:col-span-4">
          <USelect
            v-model="categoryFilter"
            :items="categoryItems"
            value-key="value"
            label-key="label"
            class="w-full"
          />
        </UFormField>

        <UFormField label="Status" class="sm:col-span-3">
          <USelect
            v-model="statusFilter"
            :items="statusItems"
            value-key="value"
            label-key="label"
            class="w-full"
          />
        </UFormField>
      </div>
    </UCard>

    <!-- Table -->
    <UCard>
      <UTable
        :data="productsResult?.items ?? []"
        :columns="columns"
        :loading="pending"
        empty="No products match your filters."
      >
        <template #title-cell="{ row }">
          <div class="min-w-0 max-w-xs">
            <p class="font-medium text-sm truncate">{{ row.original.title }}</p>
            <p class="text-xs text-muted truncate">{{ row.original.slug }}</p>
          </div>
        </template>

        <template #categoryName-cell="{ row }">
          <UBadge :label="row.original.categoryName" color="primary" variant="soft" size="xs" />
        </template>

        <template #pricing-cell="{ row }">
          <div>
            <p class="font-semibold text-sm">
              {{ formatCurrency(row.original.basePrice, row.original.currency) }}
            </p>
            <p
              v-if="row.original.minPrice !== row.original.maxPrice"
              class="text-xs text-muted"
            >
              {{ formatCurrency(row.original.minPrice, row.original.currency) }} –
              {{ formatCurrency(row.original.maxPrice, row.original.currency) }}
            </p>
          </div>
        </template>

        <template #optionGroupCount-cell="{ row }">
          <UBadge
            :label="`${row.original.optionGroupCount} ${row.original.optionGroupCount === 1 ? 'group' : 'groups'}`"
            color="neutral"
            variant="subtle"
            size="xs"
          />
        </template>

        <template #isActive-cell="{ row }">
          <USwitch
            :model-value="row.original.isActive"
            size="sm"
            aria-label="Toggle product active status"
            @update:model-value="handleToggleStatus(row.original, $event)"
          />
        </template>

        <template #updatedAtUtc-cell="{ row }">
          <span class="text-xs text-muted whitespace-nowrap">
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
              aria-label="View in storefront"
            />
            <UButton
              :to="`/admin/products/${row.original.id}/edit`"
              icon="i-lucide-pencil"
              size="xs"
              variant="ghost"
              color="primary"
              aria-label="Edit product"
            />
            <UButton
              icon="i-lucide-trash-2"
              size="xs"
              variant="ghost"
              color="error"
              aria-label="Delete product"
              @click="promptDelete(row.original)"
            />
          </div>
        </template>
      </UTable>

      <template
        v-if="productsResult && productsResult.totalCount > productsResult.pageSize"
        #footer
      >
        <div class="flex flex-col sm:flex-row items-center justify-between gap-3">
          <p class="text-xs text-muted">
            Page {{ productsResult.page }} of {{ productsResult.totalPages }}
            ({{ productsResult.totalCount }} total)
          </p>
          <UPagination
            v-model:page="page"
            :total="productsResult.totalCount"
            :items-per-page="productsResult.pageSize"
          />
        </div>
      </template>
    </UCard>

    <UModal
      v-model:open="deleteModalOpen"
      title="Delete Product"
      :description="`Are you sure you want to delete '${deletingProduct?.title ?? ''}'?`"
    >
      <template #body>
        <p class="text-sm text-muted">
          This performs a soft delete and hides the product and its option groups from the catalog.
        </p>
      </template>
      <template #footer>
        <div class="flex justify-end gap-2 w-full">
          <UButton
            label="Cancel"
            variant="ghost"
            color="neutral"
            @click="deleteModalOpen = false"
          />
          <UButton
            label="Delete Product"
            color="error"
            icon="i-lucide-trash-2"
            :loading="deleting"
            @click="confirmDelete"
          />
        </div>
      </template>
    </UModal>
  </div>
</template>
