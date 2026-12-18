<script setup lang="ts">
import type { ProductFormPayload } from '~/types/catalog'

definePageMeta({ layout: 'admin' })

const router = useRouter()
const toast = useToast()
const { createProduct } = useProducts()
const { extractApiError } = useApi()

const submitting = ref(false)
const serverError = ref<string | null>(null)

async function handleCreate(payload: ProductFormPayload) {
  submitting.value = true
  serverError.value = null
  try {
    const created = await createProduct(payload)
    toast.add({
      title: 'Product created',
      description: `"${created.title}" has been added to the catalog.`,
      color: 'success'
    })
    await router.push('/admin/products')
  } catch (err) {
    const msg = extractApiError(err, 'Failed to create product.')
    serverError.value = msg
    toast.add({
      title: 'Create failed',
      description: msg,
      color: 'error'
    })
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="flex items-center justify-between gap-4">
      <div>
        <h2 class="text-xl font-bold tracking-tight">Create Product</h2>
        <p class="text-sm text-muted mt-0.5">
          Define base pricing, category assignment, and configurable option groups.
        </p>
      </div>

      <UButton
        to="/admin/products"
        icon="i-lucide-arrow-left"
        label="Back to Products"
        variant="ghost"
        color="neutral"
      />
    </div>

    <AdminProductEditorForm
      :submitting="submitting"
      :server-error="serverError"
      @submit="handleCreate"
    />
  </div>
</template>
