<script setup lang="ts">
import type { CategoryTreeNodeResponse } from '~/types/catalog'

const props = defineProps<{
  node: CategoryTreeNodeResponse
  selectedCategoryId: string | null
  depth?: number
}>()

const emit = defineEmits<{
  select: [categoryId: string]
}>()

const depth = computed(() => props.depth ?? 0)
const isSelected = computed(() => props.selectedCategoryId === props.node.id)
const hasChildren = computed(() => props.node.children.length > 0)
const isExpanded = ref(true)

function containsSelected(node: CategoryTreeNodeResponse, targetId: string | null): boolean {
  if (!targetId) return false
  if (node.id === targetId) return true
  return node.children.some(child => containsSelected(child, targetId))
}

watch(
  () => props.selectedCategoryId,
  (newId) => {
    if (containsSelected(props.node, newId)) {
      isExpanded.value = true
    }
  },
  { immediate: true }
)
</script>

<template>
  <div>
    <div
      class="flex items-center gap-1 rounded-lg transition-colors"
      :style="{ paddingLeft: `${depth * 14}px` }"
    >
      <button
        v-if="hasChildren"
        type="button"
        class="p-1 rounded-md text-muted hover:text-default hover:bg-elevated transition-colors shrink-0"
        :aria-label="isExpanded ? `Collapse ${node.name}` : `Expand ${node.name}`"
        @click.stop="isExpanded = !isExpanded"
      >
        <UIcon
          :name="isExpanded ? 'i-lucide-chevron-down' : 'i-lucide-chevron-right'"
          class="size-3.5"
        />
      </button>
      <span v-else class="w-5.5 shrink-0" />

      <button
        type="button"
        class="flex-1 flex items-center justify-between gap-2 px-2.5 py-1.5 rounded-lg text-sm text-left transition-colors min-w-0"
        :class="
          isSelected
            ? 'bg-primary/10 text-primary font-medium'
            : 'text-default hover:bg-elevated'
        "
        @click="emit('select', node.id)"
      >
        <span class="truncate">{{ node.name }}</span>
        <UBadge
          :label="String(node.totalProductCount)"
          size="xs"
          :color="isSelected ? 'primary' : 'neutral'"
          :variant="isSelected ? 'soft' : 'subtle'"
        />
      </button>
    </div>

    <div v-if="hasChildren && isExpanded" class="mt-0.5 space-y-0.5">
      <CatalogCategoryTreeNode
        v-for="child in node.children"
        :key="child.id"
        :node="child"
        :selected-category-id="selectedCategoryId"
        :depth="depth + 1"
        @select="emit('select', $event)"
      />
    </div>
  </div>
</template>
