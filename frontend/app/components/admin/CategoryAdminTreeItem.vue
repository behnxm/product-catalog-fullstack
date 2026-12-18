<script setup lang="ts">
import type { CategoryTreeNodeResponse } from '~/types/catalog'

const props = defineProps<{
  node: CategoryTreeNodeResponse
  depth?: number
}>()

const emit = defineEmits<{
  addChild: [parentId: string]
  edit: [node: CategoryTreeNodeResponse]
  toggleStatus: [node: CategoryTreeNodeResponse, isActive: boolean]
  delete: [node: CategoryTreeNodeResponse]
}>()

const depth = computed(() => props.depth ?? 0)
const expanded = ref(true)
const hasChildren = computed(() => props.node.children.length > 0)
</script>

<template>
  <div class="space-y-1.5">
    <div
      class="flex flex-col sm:flex-row sm:items-center justify-between gap-3 p-3 rounded-xl border border-default bg-default hover:bg-elevated/40 transition-colors"
      :style="{ marginLeft: `${depth * 24}px` }"
    >
      <div class="flex items-start sm:items-center gap-2.5 min-w-0">
        <button
          v-if="hasChildren"
          type="button"
          class="p-1 rounded-md text-muted hover:text-default hover:bg-elevated shrink-0 mt-0.5 sm:mt-0"
          :aria-label="expanded ? 'Collapse subcategories' : 'Expand subcategories'"
          @click="expanded = !expanded"
        >
          <UIcon
            :name="expanded ? 'i-lucide-chevron-down' : 'i-lucide-chevron-right'"
            class="size-4"
          />
        </button>
        <span v-else class="size-6 flex items-center justify-center text-muted shrink-0">
          <UIcon name="i-lucide-corner-down-right" class="size-3.5" />
        </span>

        <div class="min-w-0">
          <div class="flex items-center gap-2 flex-wrap">
            <span class="font-medium text-sm text-default">{{ node.name }}</span>
            <UBadge
              :label="node.isActive ? 'Active' : 'Inactive'"
              :color="node.isActive ? 'success' : 'neutral'"
              variant="soft"
              size="xs"
            />
            <UBadge
              :label="`${node.productCount} direct`"
              color="primary"
              variant="subtle"
              size="xs"
            />
            <UBadge
              v-if="hasChildren"
              :label="`${node.totalProductCount} total`"
              color="neutral"
              variant="outline"
              size="xs"
            />
            <span class="text-xs text-muted">Order: {{ node.displayOrder }}</span>
          </div>
          <p v-if="node.description" class="text-xs text-muted mt-0.5 line-clamp-1">
            {{ node.description }}
          </p>
        </div>
      </div>

      <div class="flex items-center gap-1.5 shrink-0 self-end sm:self-center">
        <USwitch
          :model-value="node.isActive"
          size="sm"
          aria-label="Toggle active status"
          @update:model-value="emit('toggleStatus', node, $event)"
        />
        <UButton
          icon="i-lucide-folder-plus"
          label="Subcategory"
          size="xs"
          variant="soft"
          color="primary"
          @click="emit('addChild', node.id)"
        />
        <UButton
          icon="i-lucide-pencil"
          size="xs"
          variant="ghost"
          color="neutral"
          aria-label="Edit category"
          @click="emit('edit', node)"
        />
        <UButton
          icon="i-lucide-trash-2"
          size="xs"
          variant="ghost"
          color="error"
          aria-label="Delete category"
          @click="emit('delete', node)"
        />
      </div>
    </div>

    <div v-if="hasChildren && expanded" class="space-y-1.5">
      <AdminCategoryAdminTreeItem
        v-for="child in node.children"
        :key="child.id"
        :node="child"
        :depth="depth + 1"
        @add-child="emit('addChild', $event)"
        @edit="emit('edit', $event)"
        @toggle-status="(n, status) => emit('toggleStatus', n, status)"
        @delete="emit('delete', $event)"
      />
    </div>
  </div>
</template>
