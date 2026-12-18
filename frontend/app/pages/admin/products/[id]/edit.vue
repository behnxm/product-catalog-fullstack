<script setup lang="ts">
import type { ProductFormPayload } from '~/types/catalog'

definePageMeta({ layout: 'admin' })

const route = useRoute()
const router = useRouter()
const toast = useToast()
const { fetchById, updateProduct } = useProducts()
const { extractApiError } = useApi()

const productId = computed(() => String(route.params.id))

const {
  data: product,
  pending,
  error
} = await useAsyncData(
  () => `admin-edit-product-${productId.value}`,
  () => fetchById(productId.value),
  { watch: [productId] }
)

const submitting = ref(false)
const serverError = ref<string | null>(null)

async function handleUpdate(payload: ProductFormPayload) {
  submitting.value = true
  serverError.value = null
  try {
    const updated = await updateProduct(productId.value, payload)
    toast.add({
      title: 'Product updated',
      description: `"${updated.title}" has been saved.`,
      color: 'success'
    })
    await router.push('/admin/products')
  } catch (err) {
    const msg = extractApiError(err, 'Failed to update product.')
    serverError.value = msg
    toast.add({
      title: 'Update failed',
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
    <div class="flex flex-wrap items-center justify-between gap-4">
      <div>
        <h2 class="text-xl font-bold tracking-tight">Edit Product</h2>
        <p class="text-sm text-muted mt-0.5">
          Update product attributes, option groups, and dynamic pricing rules.
        </p>
      </div>

      <div class="flex items-center gap-2">
        <UButton
          v-if="product"
          :to="`/products/${product.id}`"
          icon="i-lucide-eye"
          label="Preview in Storefront"
          variant="soft"
          color="neutral"
        />
        <UButton
          to="/admin/products"
          icon="i-lucide-arrow-left"
          label="Back to Products"
          variant="ghost"
          color="neutral"
        />
      </div>
    </div>

    <div v-if="pending" class="space-y-4">
      <USkeleton class="h-48 w-full" />
      <USkeleton class="h-64 w-full" />
    </div>

    <UAlert
      v-else-if="error || !product"
      color="error"
      variant="soft"
      icon="i-lucide-alert-circle"
      title="Product not found"
      :description="error ? extractApiError(error) : 'Unable to load product.'"
    />

    <AdminProductEditorForm
      v-else
      :initial-product="product"
      :submitting="submitting"
      :server-error="serverError"
      @submit="handleUpdate"
    />
  </div>
</template>
