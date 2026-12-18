<script setup lang="ts">
import type { CategoryTreeNodeResponse } from '~/types/catalog'

const props = defineProps<{
  categories: CategoryTreeNodeResponse[]
  selectedCategoryId: string | null
  includeSubCategories: boolean
  loading?: boolean
}>()

const emit = defineEmits<{
  'update:selectedCategoryId': [categoryId: string | null]
  'update:includeSubCategories': [value: boolean]
}>()

const totalProducts = computed(() =>
  props.categories.reduce((sum, node) => sum + node.totalProductCount, 0)
)
</script>

<template>
  <UCard>
    <template #header>
      <div class="flex items-center justify-between gap-2">
        <div class="flex items-center gap-2">
          <UIcon name="i-lucide-folder-tree" class="size-4 text-primary" />
          <h2 class="font-semibold text-sm">Categories</h2>
        </div>
        <UButton
          v-if="selectedCategoryId"
          label="Reset"
          size="xs"
          variant="ghost"
          color="neutral"
          @click="emit('update:selectedCategoryId', null)"
        />
      </div>
    </template>

    <div v-if="loading" class="space-y-2">
      <USkeleton v-for="i in 6" :key="i" class="h-7 w-full" />
    </div>

    <div v-else class="space-y-1">
      <button
        type="button"
        class="w-full flex items-center justify-between gap-2 px-2.5 py-2 rounded-lg text-sm transition-colors"
        :class="
          !selectedCategoryId
            ? 'bg-primary/10 text-primary font-medium'
            : 'text-default hover:bg-elevated'
        "
        @click="emit('update:selectedCategoryId', null)"
      >
        <span class="flex items-center gap-2">
          <UIcon name="i-lucide-layout-grid" class="size-4" />
          <span>All Categories</span>
        </span>
        <UBadge
          :label="String(totalProducts)"
          size="xs"
          :color="!selectedCategoryId ? 'primary' : 'neutral'"
          :variant="!selectedCategoryId ? 'soft' : 'subtle'"
        />
      </button>

      <USeparator class="my-2" />

      <div v-if="categories.length === 0" class="text-xs text-muted py-3 text-center">
        No categories available.
      </div>

      <div v-else class="space-y-0.5">
        <CatalogCategoryTreeNode
          v-for="node in categories"
          :key="node.id"
          :node="node"
          :selected-category-id="selectedCategoryId"
          @select="emit('update:selectedCategoryId', $event)"
        />
      </div>
    </div>

    <template v-if="selectedCategoryId" #footer>
      <div class="flex items-center justify-between gap-2 text-xs">
        <span class="text-muted">Include subcategories</span>
        <USwitch
          :model-value="includeSubCategories"
          size="sm"
          @update:model-value="emit('update:includeSubCategories', $event)"
        />
      </div>
    </template>
  </UCard>
</template>
