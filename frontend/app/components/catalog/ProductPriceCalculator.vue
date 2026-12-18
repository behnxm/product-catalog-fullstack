<script setup lang="ts">
import type {
  CalculateProductPriceResponse,
  ProductDetailResponse,
  ProductOptionGroupResponse,
  ProductOptionResponse
} from '~/types/catalog'
import { formatCurrency, formatSignedCurrency } from '~/utils/formatters'
import { calculateLocalPrice, computeOptionDelta } from '~/utils/pricing'

const props = defineProps<{
  product: ProductDetailResponse
}>()

const { calculatePrice } = useProducts()
const { extractApiError } = useApi()

const activeGroups = computed<ProductOptionGroupResponse[]>(() =>
  props.product.optionGroups
    .filter(g => g.isActive)
    .map(g => ({
      ...g,
      options: g.options
        .filter(o => o.isActive)
        .slice()
        .sort((a, b) => a.displayOrder - b.displayOrder || a.name.localeCompare(b.name))
    }))
    .filter(g => g.options.length > 0)
    .sort((a, b) => a.displayOrder - b.displayOrder || a.name.localeCompare(b.name))
)

const selectedOptionIds = ref<string[]>([...props.product.defaultOptionIds])

watch(
  () => props.product.id,
  () => {
    selectedOptionIds.value = [...props.product.defaultOptionIds]
  }
)

const selectedSet = computed(() => new Set(selectedOptionIds.value))

function isOptionSelected(optionId: string): boolean {
  return selectedSet.value.has(optionId)
}

function selectOption(group: ProductOptionGroupResponse, option: ProductOptionResponse) {
  const current = new Set(selectedOptionIds.value)
  const groupOptionIds = new Set(group.options.map(o => o.id))

  if (group.selectionType === 'SingleSelect') {
    const alreadySelected = current.has(option.id)
    for (const id of groupOptionIds) {
      current.delete(id)
    }
    if (!alreadySelected || group.isRequired) {
      current.add(option.id)
    }
  } else {
    if (current.has(option.id)) {
      current.delete(option.id)
    } else {
      current.add(option.id)
    }
  }

  selectedOptionIds.value = Array.from(current)
}

function resetToDefaults() {
  selectedOptionIds.value = [...props.product.defaultOptionIds]
}

function formatOptionDeltaBadge(option: ProductOptionResponse): string {
  const delta = computeOptionDelta(
    props.product.basePrice,
    option.priceAdjustmentType,
    option.priceAdjustmentAmount
  )

  if (option.priceAdjustmentType === 'Percentage') {
    const pctSign = option.priceAdjustmentAmount > 0 ? '+' : ''
    const pctText = `${pctSign}${option.priceAdjustmentAmount}%`
    return `${pctText} (${formatSignedCurrency(delta, props.product.currency)})`
  }

  return formatSignedCurrency(delta, props.product.currency)
}

function deltaBadgeColor(option: ProductOptionResponse): 'neutral' | 'success' | 'primary' {
  if (option.priceAdjustmentAmount === 0) return 'neutral'
  return option.priceAdjustmentAmount < 0 ? 'success' : 'primary'
}

// Compute an instant local preview on every click while debouncing the backend
// /calculate-price call so server-side invariants remain the source of truth.
const localPricing = computed<CalculateProductPriceResponse>(() =>
  calculateLocalPrice(
    props.product.id,
    props.product.basePrice,
    props.product.currency,
    activeGroups.value,
    selectedOptionIds.value
  )
)

const serverPricing = ref<CalculateProductPriceResponse | null>(props.product.defaultCalculatedPrice)
const verifying = ref(false)
const verificationError = ref<string | null>(null)
let verifyTimer: ReturnType<typeof setTimeout> | null = null

watch(
  selectedOptionIds,
  (ids) => {
    if (verifyTimer) {
      clearTimeout(verifyTimer)
    }
    verificationError.value = null
    verifying.value = true

    verifyTimer = setTimeout(async () => {
      try {
        serverPricing.value = await calculatePrice(props.product.id, ids)
      } catch (err) {
        serverPricing.value = null
        verificationError.value = extractApiError(err, 'Unable to verify pricing.')
      } finally {
        verifying.value = false
      }
    }, 180)
  },
  { deep: true }
)

onBeforeUnmount(() => {
  if (verifyTimer) {
    clearTimeout(verifyTimer)
  }
})

const displayedPricing = computed(() => localPricing.value)
const missingRequiredGroups = computed(() =>
  activeGroups.value.filter(
    g => g.isRequired && !g.options.some(o => selectedSet.value.has(o.id))
  )
)
</script>

<template>
  <div class="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
    <!-- Left: Option Groups Configurator -->
    <div class="lg:col-span-7 space-y-5">
      <UCard v-if="activeGroups.length === 0">
        <div class="text-center py-6 space-y-2">
          <UIcon name="i-lucide-package-check" class="size-8 text-muted mx-auto" />
          <p class="font-medium">Standard Configuration</p>
          <p class="text-sm text-muted">
            This product has no configurable option groups and is priced at its base price.
          </p>
        </div>
      </UCard>

      <UCard v-for="group in activeGroups" :key="group.id">
        <template #header>
          <div class="flex flex-wrap items-center justify-between gap-2">
            <div class="flex items-center gap-2">
              <h3 class="font-semibold text-base">{{ group.name }}</h3>
              <UBadge
                :label="group.isRequired ? 'Required' : 'Optional'"
                :color="group.isRequired ? 'warning' : 'neutral'"
                variant="soft"
                size="xs"
              />
            </div>
            <span class="text-xs text-muted">
              {{ group.selectionType === 'SingleSelect' ? 'Choose one' : 'Select any' }}
            </span>
          </div>
        </template>

        <div class="space-y-2.5" :role="group.selectionType === 'SingleSelect' ? 'radiogroup' : 'group'" :aria-label="group.name">
          <button
            v-for="option in group.options"
            :key="option.id"
            type="button"
            :role="group.selectionType === 'SingleSelect' ? 'radio' : 'checkbox'"
            :aria-checked="isOptionSelected(option.id)"
            class="w-full flex items-center justify-between gap-3 p-3.5 rounded-xl border text-left transition-all cursor-pointer"
            :class="
              isOptionSelected(option.id)
                ? 'border-primary bg-primary/8 ring-1 ring-primary/40'
                : 'border-default bg-default hover:bg-elevated/70'
            "
            @click="selectOption(group, option)"
          >
            <div class="flex items-center gap-3 min-w-0">
              <!-- Visual Radio / Checkbox Indicator -->
              <span
                v-if="group.selectionType === 'SingleSelect'"
                class="size-4.5 rounded-full border-2 flex items-center justify-center shrink-0 transition-colors"
                :class="
                  isOptionSelected(option.id)
                    ? 'border-primary bg-primary'
                    : 'border-muted'
                "
              >
                <span
                  v-if="isOptionSelected(option.id)"
                  class="size-1.5 rounded-full bg-white"
                />
              </span>
              <span
                v-else
                class="size-4.5 rounded-md border-2 flex items-center justify-center shrink-0 transition-colors"
                :class="
                  isOptionSelected(option.id)
                    ? 'border-primary bg-primary text-white'
                    : 'border-muted'
                "
              >
                <UIcon
                  v-if="isOptionSelected(option.id)"
                  name="i-lucide-check"
                  class="size-3"
                />
              </span>

              <div class="min-w-0">
                <div class="flex items-center gap-2 flex-wrap">
                  <span class="font-medium text-sm text-default">
                    {{ option.name }}
                  </span>
                  <UBadge
                    v-if="option.isDefault"
                    label="Default"
                    color="neutral"
                    variant="subtle"
                    size="xs"
                  />
                </div>
              </div>
            </div>

            <UBadge
              :label="formatOptionDeltaBadge(option)"
              :color="deltaBadgeColor(option)"
              variant="soft"
              size="sm"
              class="shrink-0"
            />
          </button>
        </div>
      </UCard>
    </div>

    <!-- Right: Sticky Live Price Summary -->
    <div class="lg:col-span-5 lg:sticky lg:top-22">
      <UCard>
        <template #header>
          <div class="flex items-center justify-between gap-2">
            <div>
              <h3 class="font-semibold text-base">Live Price Summary</h3>
              <p class="text-xs text-muted mt-0.5">
                Instant breakdown with server verification
              </p>
            </div>
            <UButton
              v-if="activeGroups.length > 0"
              label="Reset to Defaults"
              icon="i-lucide-rotate-ccw"
              size="xs"
              variant="ghost"
              color="neutral"
              @click="resetToDefaults"
            />
          </div>
        </template>

        <div class="space-y-4">
          <div class="flex items-center justify-between text-sm">
            <span class="text-muted">Base Price</span>
            <span class="font-medium">
              {{ formatCurrency(displayedPricing.basePrice, displayedPricing.currency) }}
            </span>
          </div>

          <USeparator />

          <div class="space-y-2.5">
            <p class="text-xs font-medium uppercase tracking-wider text-muted">
              Selected Options ({{ displayedPricing.appliedOptions.length }})
            </p>

            <div
              v-if="displayedPricing.appliedOptions.length === 0"
              class="text-xs text-muted italic py-1"
            >
              No option adjustments selected.
            </div>

            <div
              v-for="item in displayedPricing.appliedOptions"
              :key="item.optionId"
              class="flex items-start justify-between gap-3 text-sm"
            >
              <div class="min-w-0">
                <p class="font-medium text-default truncate">{{ item.optionName }}</p>
                <p class="text-xs text-muted">{{ item.groupName }}</p>
              </div>
              <span
                class="font-medium shrink-0"
                :class="
                  item.computedDelta < 0
                    ? 'text-success'
                    : item.computedDelta > 0
                      ? 'text-default'
                      : 'text-muted'
                "
              >
                {{ formatSignedCurrency(item.computedDelta, displayedPricing.currency) }}
              </span>
            </div>
          </div>

          <USeparator />

          <div class="flex items-center justify-between text-sm">
            <span class="text-muted">Total Adjustments</span>
            <span
              class="font-medium"
              :class="
                displayedPricing.totalAdjustment < 0
                  ? 'text-success'
                  : 'text-default'
              "
            >
              {{ formatSignedCurrency(displayedPricing.totalAdjustment, displayedPricing.currency) }}
            </span>
          </div>

          <div class="p-4 rounded-xl bg-primary/10 border border-primary/20 flex items-center justify-between gap-3">
            <div>
              <span class="text-xs font-medium uppercase tracking-wider text-primary block">
                Final Configured Price
              </span>
              <div class="flex items-center gap-1.5 mt-1 text-xs">
                <template v-if="verifying">
                  <UIcon name="i-lucide-loader-2" class="size-3.5 animate-spin text-muted" />
                  <span class="text-muted">Verifying price...</span>
                </template>
                <template v-else-if="verificationError">
                  <UIcon name="i-lucide-alert-circle" class="size-3.5 text-error" />
                  <span class="text-error">Validation failed</span>
                </template>
                <template v-else-if="serverPricing">
                  <UIcon name="i-lucide-shield-check" class="size-3.5 text-success" />
                  <span class="text-success">Verified price</span>
                </template>
              </div>
            </div>

            <span class="text-2xl sm:text-3xl font-bold tracking-tight text-primary">
              {{ formatCurrency(serverPricing && !verifying ? serverPricing.finalPrice : displayedPricing.finalPrice, displayedPricing.currency) }}
            </span>
          </div>

          <UAlert
            v-if="verificationError"
            color="error"
            variant="soft"
            icon="i-lucide-alert-triangle"
            :description="verificationError"
          />

          <UAlert
            v-else-if="missingRequiredGroups.length > 0"
            color="warning"
            variant="soft"
            icon="i-lucide-info"
            :description="`Please choose an option for: ${missingRequiredGroups.map(g => g.name).join(', ')}`"
          />
        </div>

        <template #footer>
          <div class="flex items-center justify-between gap-2">
            <UButton
              to="/"
              label="Back to Catalog"
              icon="i-lucide-arrow-left"
              variant="ghost"
              color="neutral"
              size="sm"
            />
            <UButton
              :to="`/admin/products/${product.id}/edit`"
              label="Edit in Admin"
              icon="i-lucide-pencil"
              variant="outline"
              color="neutral"
              size="sm"
            />
          </div>
        </template>
      </UCard>
    </div>
  </div>
</template>
