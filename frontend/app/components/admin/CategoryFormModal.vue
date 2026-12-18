<script setup lang="ts">
import { z } from 'zod'
import type {
  CategoryFormPayload,
  CategoryResponse,
  CategoryTreeNodeResponse
} from '~/types/catalog'
import { flattenCategoryTree } from '~/composables/useCategories'

const ROOT_PARENT_SENTINEL = '__ROOT__'

const props = defineProps<{
  open: boolean
  category?: CategoryResponse | null
  defaultParentId?: string | null
  tree: CategoryTreeNodeResponse[]
}>()

const emit = defineEmits<{
  'update:open': [value: boolean]
  saved: [category: CategoryResponse]
}>()

const toast = useToast()
const { createCategory, updateCategory } = useCategories()
const { extractApiError } = useApi()

const isEdit = computed(() => Boolean(props.category?.id))

const schema = z.object({
  name: z.string().trim().min(1, 'Category name is required.').max(150, 'Max 150 characters.'),
  description: z.string().max(500, 'Max 500 characters.').optional().nullable(),
  parentSelection: z.string(),
  displayOrder: z.coerce.number().int('Must be a whole number.').min(0, 'Must be 0 or greater.'),
  isActive: z.boolean()
})

const state = reactive({
  name: '',
  description: '',
  parentSelection: ROOT_PARENT_SENTINEL,
  displayOrder: 0,
  isActive: true
})

const saving = ref(false)
const submitError = ref<string | null>(null)

const parentOptions = computed(() => {
  const flat = flattenCategoryTree(props.tree, 0, props.category?.id ?? null)
  return [
    { label: 'None (Root Category)', value: ROOT_PARENT_SENTINEL },
    ...flat.map(c => ({
      label: c.isActive ? c.label : `${c.label} (Inactive)`,
      value: c.id
    }))
  ]
})

watch(
  () => props.open,
  (isOpen) => {
    if (!isOpen) return
    submitError.value = null
    if (props.category) {
      state.name = props.category.name
      state.description = props.category.description ?? ''
      state.parentSelection = props.category.parentCategoryId ?? ROOT_PARENT_SENTINEL
      state.displayOrder = props.category.displayOrder
      state.isActive = props.category.isActive
    } else {
      state.name = ''
      state.description = ''
      state.parentSelection = props.defaultParentId ?? ROOT_PARENT_SENTINEL
      state.displayOrder = 0
      state.isActive = true
    }
  }
)

async function handleSubmit() {
  submitError.value = null
  const parsed = schema.safeParse(state)
  if (!parsed.success) {
    submitError.value = parsed.error.issues[0]?.message ?? 'Please check the form fields.'
    return
  }

  saving.value = true
  try {
    const payload: CategoryFormPayload = {
      name: parsed.data.name,
      description: parsed.data.description?.trim() ? parsed.data.description.trim() : null,
      parentCategoryId:
        parsed.data.parentSelection === ROOT_PARENT_SENTINEL
          ? null
          : parsed.data.parentSelection,
      displayOrder: parsed.data.displayOrder,
      isActive: parsed.data.isActive
    }

    const result = props.category
      ? await updateCategory(props.category.id, payload)
      : await createCategory(payload)

    toast.add({
      title: props.category ? 'Category updated' : 'Category created',
      description: `"${result.name}" has been saved.`,
      color: 'success'
    })

    emit('saved', result)
    emit('update:open', false)
  } catch (err) {
    submitError.value = extractApiError(err, 'Failed to save category.')
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <UModal
    :open="open"
    :title="isEdit ? 'Edit Category' : 'Create Category'"
    :description="isEdit ? 'Update category metadata, hierarchy placement, or visibility.' : 'Add a new root category or nested subcategory.'"
    @update:open="emit('update:open', $event)"
  >
    <template #body>
      <UForm :schema="schema" :state="state" class="space-y-4" @submit="handleSubmit">
        <UAlert
          v-if="submitError"
          color="error"
          variant="soft"
          icon="i-lucide-alert-circle"
          :description="submitError"
        />

        <UFormField label="Name" name="name" required>
          <UInput
            v-model="state.name"
            placeholder="e.g., Espresso Machines"
            class="w-full"
          />
        </UFormField>

        <UFormField label="Parent Category" name="parentSelection">
          <USelect
            v-model="state.parentSelection"
            :items="parentOptions"
            value-key="value"
            label-key="label"
            class="w-full"
          />
        </UFormField>

        <UFormField label="Description" name="description">
          <UTextarea
            v-model="state.description"
            placeholder="Optional short description for this category"
            :rows="3"
            class="w-full"
          />
        </UFormField>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 items-center">
          <UFormField label="Display Order" name="displayOrder">
            <UInput
              v-model.number="state.displayOrder"
              type="number"
              min="0"
              class="w-full"
            />
          </UFormField>

          <UFormField label="Visibility" name="isActive">
            <div class="pt-1.5">
              <USwitch v-model="state.isActive" label="Active in storefront" />
            </div>
          </UFormField>
        </div>

        <div class="flex justify-end gap-2 pt-3 border-t border-default">
          <UButton
            label="Cancel"
            color="neutral"
            variant="ghost"
            @click="emit('update:open', false)"
          />
          <UButton
            type="submit"
            :label="isEdit ? 'Save Changes' : 'Create Category'"
            icon="i-lucide-check"
            :loading="saving"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
