<script setup lang="ts">
import type {
  CategoryTreeNodeResponse,
  PagedResult,
  ProductListItemResponse,
  ProductSortBy
} from '~/types/catalog'
import { formatCurrency } from '~/utils/formatters'

const route = useRoute()
const { fetchTree } = useCategories()
const { fetchPaged } = useProducts()

const initialCategoryId = typeof route.query.categoryId === 'string' && route.query.categoryId
  ? route.query.categoryId
  : null

const searchInput = ref('')
const debouncedSearch = ref('')
const selectedCategoryId = ref<string | null>(initialCategoryId)
const includeSubCategories = ref(true)
const minPriceInput = ref<string>('')
const maxPriceInput = ref<string>('')
const sortBy = ref<ProductSortBy>('newest')
const page = ref(1)
const pageSize = 12
const mobileCategoriesOpen = ref(false)

let searchDebounceTimer: ReturnType<typeof setTimeout> | null = null
watch(searchInput, (val) => {
  if (searchDebounceTimer) clearTimeout(searchDebounceTimer)
  searchDebounceTimer = setTimeout(() => {
    debouncedSearch.value = val.trim()
    page.value = 1
  }, 300)
})

onBeforeUnmount(() => {
  if (searchDebounceTimer) clearTimeout(searchDebounceTimer)
})

const parsedMinPrice = computed(() => {
  if (!minPriceInput.value.trim()) return null
  const num = Number(minPriceInput.value)
  return Number.isFinite(num) && num >= 0 ? num : null
})

const parsedMaxPrice = computed(() => {
  if (!maxPriceInput.value.trim()) return null
  const num = Number(maxPriceInput.value)
  return Number.isFinite(num) && num >= 0 ? num : null
})

watch([selectedCategoryId, includeSubCategories, parsedMinPrice, parsedMaxPrice, sortBy], () => {
  page.value = 1
})

const sortItems: { label: string; value: ProductSortBy }[] = [
  { label: 'Newest', value: 'newest' },
  { label: 'Price: Low to High', value: 'price_asc' },
  { label: 'Price: High to Low', value: 'price_desc' },
  { label: 'Title: A–Z', value: 'title_asc' }
]

const { data: categoryTree, pending: categoriesPending } = await useAsyncData(
  'storefront-category-tree',
  () => fetchTree(false),
  { default: () => [] as CategoryTreeNodeResponse[] }
)

const {
  data: productsResult,
  pending: productsPending,
  error: productsError,
  refresh: refreshProducts
} = await useAsyncData(
  'storefront-products',
  () =>
    fetchPaged({
      search: debouncedSearch.value || undefined,
      categoryId: selectedCategoryId.value,
      includeSubCategories: includeSubCategories.value,
      minPrice: parsedMinPrice.value,
      maxPrice: parsedMaxPrice.value,
      onlyActive: true,
      sortBy: sortBy.value,
      page: page.value,
      pageSize
    }),
  {
    watch: [
      debouncedSearch,
      selectedCategoryId,
      includeSubCategories,
      parsedMinPrice,
      parsedMaxPrice,
      sortBy,
      page
    ],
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

function findCategoryName(
  nodes: CategoryTreeNodeResponse[],
  id: string | null
): string | null {
  if (!id) return null
  for (const node of nodes) {
    if (node.id === id) return node.name
    const nested = findCategoryName(node.children, id)
    if (nested) return nested
  }
  return null
}

const selectedCategoryName = computed(() =>
  findCategoryName(categoryTree.value ?? [], selectedCategoryId.value)
)

const hasActiveFilters = computed(() =>
  Boolean(
    debouncedSearch.value ||
    selectedCategoryId.value ||
    parsedMinPrice.value !== null ||
    parsedMaxPrice.value !== null
  )
)

function clearFilters() {
  searchInput.value = ''
  debouncedSearch.value = ''
  selectedCategoryId.value = null
  minPriceInput.value = ''
  maxPriceInput.value = ''
  sortBy.value = 'newest'
  page.value = 1
}

function handleSelectCategory(categoryId: string | null) {
  selectedCategoryId.value = categoryId
  mobileCategoriesOpen.value = false
}
</script>

<template>
  <div class="space-y-6">
    <!-- Hero Header -->
    <div class="flex flex-col sm:flex-row sm:items-end justify-between gap-4 pb-2 border-b border-default">
      <div>
        <h1 class="text-2xl sm:text-3xl font-bold tracking-tight">
          Product Catalog
        </h1>
        <p class="text-sm text-muted mt-1">
          Browse hierarchical categories and configure product options with real-time pricing.
        </p>
      </div>

      <div class="flex items-center gap-2">
        <UButton
          icon="i-lucide-folder-tree"
          :label="selectedCategoryName ? `Category: ${selectedCategoryName}` : 'Categories'"
          color="neutral"
          variant="outline"
          size="sm"
          class="lg:hidden"
          @click="mobileCategoriesOpen = !mobileCategoriesOpen"
        />
        <UBadge
          v-if="productsResult"
          :label="`${productsResult.totalCount} ${productsResult.totalCount === 1 ? 'Product' : 'Products'}`"
          color="primary"
          variant="soft"
          size="md"
        />
      </div>
    </div>

    <!-- Mobile Category Drawer Panel -->
    <div v-if="mobileCategoriesOpen" class="lg:hidden">
      <CatalogCategoryTreeSidebar
        :categories="categoryTree ?? []"
        :selected-category-id="selectedCategoryId"
        :include-sub-categories="includeSubCategories"
        :loading="categoriesPending"
        @update:selected-category-id="handleSelectCategory"
        @update:include-sub-categories="includeSubCategories = $event"
      />
    </div>

    <div class="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
      <!-- Desktop Category Tree Sidebar -->
      <aside class="hidden lg:block lg:col-span-3 lg:sticky lg:top-22">
        <CatalogCategoryTreeSidebar
          :categories="categoryTree ?? []"
          :selected-category-id="selectedCategoryId"
          :include-sub-categories="includeSubCategories"
          :loading="categoriesPending"
          @update:selected-category-id="handleSelectCategory"
          @update:include-sub-categories="includeSubCategories = $event"
        />
      </aside>

      <!-- Main Catalog Area -->
      <section class="lg:col-span-9 space-y-5">
        <!-- Filter Toolbar -->
        <UCard :ui="{ body: 'p-4' }">
          <div class="grid grid-cols-1 sm:grid-cols-12 gap-3 items-end">
            <UFormField label="Search" class="sm:col-span-5">
              <UInput
                v-model="searchInput"
                icon="i-lucide-search"
                placeholder="Search products by title or specs..."
                class="w-full"
              />
            </UFormField>

            <UFormField label="Min Price" class="sm:col-span-2">
              <UInput
                v-model="minPriceInput"
                type="number"
                min="0"
                step="1"
                placeholder="0"
                class="w-full"
              />
            </UFormField>

            <UFormField label="Max Price" class="sm:col-span-2">
              <UInput
                v-model="maxPriceInput"
                type="number"
                min="0"
                step="1"
                placeholder="Any"
                class="w-full"
              />
            </UFormField>

            <UFormField label="Sort By" class="sm:col-span-3">
              <USelect
                v-model="sortBy"
                :items="sortItems"
                value-key="value"
                label-key="label"
                class="w-full"
              />
            </UFormField>
          </div>

          <!-- Active Filter Chips -->
          <div
            v-if="hasActiveFilters"
            class="mt-3 pt-3 border-t border-default flex flex-wrap items-center gap-2"
          >
            <span class="text-xs text-muted">Active filters:</span>

            <UBadge
              v-if="selectedCategoryName"
              color="primary"
              variant="soft"
              size="sm"
              class="gap-1.5"
            >
              <span>Category: {{ selectedCategoryName }}</span>
              <button
                type="button"
                class="hover:opacity-75"
                aria-label="Remove category filter"
                @click="selectedCategoryId = null"
              >
                <UIcon name="i-lucide-x" class="size-3" />
              </button>
            </UBadge>

            <UBadge
              v-if="debouncedSearch"
              color="neutral"
              variant="soft"
              size="sm"
              class="gap-1.5"
            >
              <span>Search: "{{ debouncedSearch }}"</span>
              <button
                type="button"
                class="hover:opacity-75"
                aria-label="Clear search"
                @click="searchInput = ''; debouncedSearch = ''"
              >
                <UIcon name="i-lucide-x" class="size-3" />
              </button>
            </UBadge>

            <UBadge
              v-if="parsedMinPrice !== null"
              color="neutral"
              variant="soft"
              size="sm"
              class="gap-1.5"
            >
              <span>Min: {{ formatCurrency(parsedMinPrice) }}</span>
              <button
                type="button"
                class="hover:opacity-75"
                aria-label="Clear min price"
                @click="minPriceInput = ''"
              >
                <UIcon name="i-lucide-x" class="size-3" />
              </button>
            </UBadge>

            <UBadge
              v-if="parsedMaxPrice !== null"
              color="neutral"
              variant="soft"
              size="sm"
              class="gap-1.5"
            >
              <span>Max: {{ formatCurrency(parsedMaxPrice) }}</span>
              <button
                type="button"
                class="hover:opacity-75"
                aria-label="Clear max price"
                @click="maxPriceInput = ''"
              >
                <UIcon name="i-lucide-x" class="size-3" />
              </button>
            </UBadge>

            <UButton
              label="Clear all"
              size="xs"
              variant="ghost"
              color="neutral"
              @click="clearFilters"
            />
          </div>
        </UCard>

        <!-- Error State -->
        <UAlert
          v-if="productsError"
          color="error"
          variant="soft"
          icon="i-lucide-alert-triangle"
          title="Unable to load products"
          description="Make sure the backend API is running and reachable."
        >
          <template #actions>
            <UButton label="Retry" size="xs" color="error" variant="outline" @click="refreshProducts()" />
          </template>
        </UAlert>

        <!-- Loading Skeletons -->
        <div
          v-else-if="productsPending"
          class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-5"
        >
          <UCard v-for="i in 6" :key="i">
            <div class="space-y-3">
              <USkeleton class="h-5 w-24" />
              <USkeleton class="h-6 w-3/4" />
              <USkeleton class="h-14 w-full" />
              <USkeleton class="h-9 w-full" />
            </div>
          </UCard>
        </div>

        <!-- Empty State -->
        <UCard v-else-if="!productsResult || productsResult.items.length === 0">
          <div class="text-center py-12 space-y-3">
            <UIcon name="i-lucide-search-x" class="size-10 text-muted mx-auto" />
            <h3 class="font-semibold text-base">No matching products found</h3>
            <p class="text-sm text-muted max-w-md mx-auto">
              Try clearing your search or price filters, or select a broader parent category.
            </p>
            <UButton
              v-if="hasActiveFilters"
              label="Clear Filters"
              icon="i-lucide-rotate-ccw"
              variant="soft"
              @click="clearFilters"
            />
          </div>
        </UCard>

        <!-- Product Grid -->
        <template v-else>
          <div class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-5">
            <CatalogProductCard
              v-for="product in productsResult.items"
              :key="product.id"
              :product="product"
            />
          </div>

          <!-- Pagination -->
          <div
            v-if="productsResult.totalCount > productsResult.pageSize"
            class="flex flex-col sm:flex-row items-center justify-between gap-3 pt-2"
          >
            <p class="text-xs text-muted">
              Showing page {{ productsResult.page }} of {{ productsResult.totalPages }}
              ({{ productsResult.totalCount }} total)
            </p>
            <UPagination
              v-model:page="page"
              :total="productsResult.totalCount"
              :items-per-page="productsResult.pageSize"
            />
          </div>
        </template>
      </section>
    </div>
  </div>
</template>
