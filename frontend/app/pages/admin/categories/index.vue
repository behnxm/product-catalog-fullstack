<script setup lang="ts">
import type { CategoryResponse, CategoryTreeNodeResponse } from '~/types/catalog'

definePageMeta({ layout: 'admin' })

const toast = useToast()
const { fetchTree, fetchById, toggleCategoryStatus, deleteCategory } = useCategories()
const { extractApiError } = useApi()

const {
  data: categoryTree,
  pending,
  refresh
} = await useAsyncData(
  'admin-category-tree',
  () => fetchTree(true),
  { default: () => [] as CategoryTreeNodeResponse[] }
)

const formModalOpen = ref(false)
const editingCategory = ref<CategoryResponse | null>(null)
const defaultParentId = ref<string | null>(null)

const deleteModalOpen = ref(false)
const deletingCategory = ref<CategoryTreeNodeResponse | null>(null)
const deleting = ref(false)

function openCreateRootModal() {
  editingCategory.value = null
  defaultParentId.value = null
  formModalOpen.value = true
}

function openCreateChildModal(parentId: string) {
  editingCategory.value = null
  defaultParentId.value = parentId
  formModalOpen.value = true
}

async function openEditModal(node: CategoryTreeNodeResponse) {
  try {
    const full = await fetchById(node.id)
    editingCategory.value = full
    defaultParentId.value = null
    formModalOpen.value = true
  } catch (err) {
    toast.add({
      title: 'Failed to load category',
      description: extractApiError(err),
      color: 'error'
    })
  }
}

async function handleToggleStatus(node: CategoryTreeNodeResponse, isActive: boolean) {
  try {
    await toggleCategoryStatus(node.id, isActive)
    toast.add({
      title: 'Status updated',
      description: `"${node.name}" is now ${isActive ? 'Active' : 'Inactive'}.`,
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

function promptDelete(node: CategoryTreeNodeResponse) {
  deletingCategory.value = node
  deleteModalOpen.value = true
}

async function confirmDelete() {
  if (!deletingCategory.value) return
  deleting.value = true
  try {
    const name = deletingCategory.value.name
    await deleteCategory(deletingCategory.value.id)
    toast.add({
      title: 'Category deleted',
      description: `"${name}" has been removed.`,
      color: 'success'
    })
    deleteModalOpen.value = false
    deletingCategory.value = null
    await refresh()
  } catch (err) {
    toast.add({
      title: 'Cannot delete category',
      description: extractApiError(err, 'Category could not be deleted.'),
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
        <h2 class="text-xl font-bold tracking-tight">Category Hierarchy</h2>
        <p class="text-sm text-muted mt-0.5">
          Organize unlimited nested categories. Circular references and non-empty deletions are guarded.
        </p>
      </div>

      <UButton
        icon="i-lucide-folder-plus"
        label="Add Root Category"
        color="primary"
        @click="openCreateRootModal"
      />
    </div>

    <UCard>
      <div v-if="pending" class="space-y-3">
        <USkeleton v-for="i in 6" :key="i" class="h-14 w-full" />
      </div>

      <div
        v-else-if="!categoryTree || categoryTree.length === 0"
        class="text-center py-12 space-y-3"
      >
        <UIcon name="i-lucide-folder-tree" class="size-10 text-muted mx-auto" />
        <h3 class="font-semibold text-base">No categories yet</h3>
        <p class="text-sm text-muted">
          Create your first root category to begin organizing products.
        </p>
        <UButton
          icon="i-lucide-plus"
          label="Add Root Category"
          variant="soft"
          @click="openCreateRootModal"
        />
      </div>

      <div v-else class="space-y-2">
        <AdminCategoryAdminTreeItem
          v-for="node in categoryTree"
          :key="node.id"
          :node="node"
          @add-child="openCreateChildModal"
          @edit="openEditModal"
          @toggle-status="handleToggleStatus"
          @delete="promptDelete"
        />
      </div>
    </UCard>

    <AdminCategoryFormModal
      v-model:open="formModalOpen"
      :category="editingCategory"
      :default-parent-id="defaultParentId"
      :tree="categoryTree ?? []"
      @saved="refresh()"
    />

    <UModal
      v-model:open="deleteModalOpen"
      title="Delete Category"
      :description="`Are you sure you want to delete '${deletingCategory?.name ?? ''}'?`"
    >
      <template #body>
        <p class="text-sm text-muted">
          Categories with active subcategories or assigned products cannot be deleted until their children and products are moved or removed.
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
            label="Delete Category"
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
