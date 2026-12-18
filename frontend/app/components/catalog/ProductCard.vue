<script setup lang="ts">
import type { ProductListItemResponse } from '~/types/catalog'
import { formatCurrency } from '~/utils/formatters'

const props = defineProps<{
  product: ProductListItemResponse
}>()

const hasPriceSpread = computed(
  () => props.product.minPrice !== props.product.maxPrice
)

const priceRangeText = computed(() =>
  `${formatCurrency(props.product.minPrice, props.product.currency)} – ${formatCurrency(props.product.maxPrice, props.product.currency)}`
)
</script>

<template>
  <UCard
    class="flex flex-col h-full transition-all duration-150 hover:ring-1 hover:ring-primary/40"
    :ui="{ body: 'flex-1 flex flex-col justify-between gap-4' }"
  >
    <div class="space-y-3">
      <div class="flex items-start justify-between gap-2">
        <UBadge
          :label="product.categoryName"
          color="primary"
          variant="soft"
          size="sm"
        />
        <UBadge
          v-if="product.optionGroupCount > 0"
          :label="`${product.optionGroupCount} ${product.optionGroupCount === 1 ? 'Option Group' : 'Option Groups'}`"
          color="neutral"
          variant="subtle"
          size="xs"
        />
      </div>

      <div>
        <NuxtLink
          :to="`/products/${product.id}`"
          class="font-semibold text-base text-default hover:text-primary transition-colors line-clamp-2"
        >
          {{ product.title }}
        </NuxtLink>
        <p class="mt-1.5 text-sm text-muted line-clamp-3">
          {{ product.description }}
        </p>
      </div>
    </div>

    <div class="pt-3 border-t border-default space-y-3">
      <div class="flex items-baseline justify-between gap-2">
        <div>
          <span class="text-xs text-muted block">Base Price</span>
          <span class="text-lg font-bold tracking-tight">
            {{ formatCurrency(product.basePrice, product.currency) }}
          </span>
        </div>

        <div v-if="hasPriceSpread" class="text-right">
          <span class="text-[11px] text-muted block">Configured Range</span>
          <UBadge
            :label="priceRangeText"
            color="neutral"
            variant="outline"
            size="xs"
          />
        </div>
      </div>

      <UButton
        :to="`/products/${product.id}`"
        label="Configure & View"
        icon="i-lucide-sliders"
        trailing-icon="i-lucide-arrow-right"
        block
        color="primary"
        variant="soft"
      />
    </div>
  </UCard>
</template>
