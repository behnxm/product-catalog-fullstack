<script setup lang="ts">
import type {
  CategoryTreeNodeResponse,
  OptionSelectionType,
  PriceAdjustmentType,
  ProductDetailResponse,
  ProductFormPayload,
  ProductOptionGroupInput,
  ProductOptionInput
} from '~/types/catalog'
import { flattenCategoryTree } from '~/composables/useCategories'
import { formatCurrency } from '~/utils/formatters'
import { computeEditorPriceRange } from '~/utils/pricing'

interface EditableOption extends ProductOptionInput {
  _key: string
}

interface EditableOptionGroup extends Omit<ProductOptionGroupInput, 'options'> {
  _key: string
  options: EditableOption[]
}

const props = defineProps<{
  initialProduct?: ProductDetailResponse | null
  submitting?: boolean
  serverError?: string | null
}>()

const emit = defineEmits<{
  submit: [payload: ProductFormPayload]
}>()

const { fetchTree } = useCategories()

const { data: categoryTree, pending: categoriesLoading } = await useAsyncData(
  'admin-product-editor-categories',
  () => fetchTree(true),
  { default: () => [] as CategoryTreeNodeResponse[] }
)

const categoryOptions = computed(() =>
  flattenCategoryTree(categoryTree.value ?? []).map(c => ({
    label: c.isActive ? c.label : `${c.label} (Inactive)`,
    value: c.id
  }))
)

let keyCounter = 0
function nextKey(prefix: string): string {
  keyCounter += 1
  return `${prefix}-${keyCounter}-${Date.now()}`
}

const formState = reactive({
  title: '',
  description: '',
  basePrice: 0,
  currency: 'USD',
  categoryId: '',
  isActive: true,
  optionGroups: [] as EditableOptionGroup[]
})

function hydrateFromProduct(product?: ProductDetailResponse | null) {
  if (!product) {
    formState.title = ''
    formState.description = ''
    formState.basePrice = 0
    formState.currency = 'USD'
    formState.categoryId = categoryOptions.value[0]?.value ?? ''
    formState.isActive = true
    formState.optionGroups = []
    return
  }

  formState.title = product.title
  formState.description = product.description
  formState.basePrice = product.basePrice
  formState.currency = product.currency
  formState.categoryId = product.categoryId
  formState.isActive = product.isActive
  formState.optionGroups = product.optionGroups.map(g => ({
    _key: nextKey('grp'),
    id: g.id,
    name: g.name,
    selectionType: g.selectionType,
    isRequired: g.isRequired,
    displayOrder: g.displayOrder,
    isActive: g.isActive,
    options: g.options.map(o => ({
      _key: nextKey('opt'),
      id: o.id,
      name: o.name,
      priceAdjustmentType: o.priceAdjustmentType,
      priceAdjustmentAmount: o.priceAdjustmentAmount,
      isDefault: o.isDefault,
      displayOrder: o.displayOrder,
      isActive: o.isActive
    }))
  }))
}

hydrateFromProduct(props.initialProduct)

watch(
  () => props.initialProduct,
  (val) => {
    hydrateFromProduct(val)
  }
)

watch(
  categoryOptions,
  (opts) => {
    if (!formState.categoryId && opts.length > 0) {
      formState.categoryId = opts[0]!.value
    }
  },
  { immediate: true }
)

const selectionTypeItems: { label: string; value: OptionSelectionType }[] = [
  { label: 'Single Select (Radio)', value: 'SingleSelect' },
  { label: 'Multi Select (Checkboxes)', value: 'MultiSelect' }
]

const adjustmentTypeItems: { label: string; value: PriceAdjustmentType }[] = [
  { label: 'Fixed Amount ($)', value: 'FixedAmount' },
  { label: 'Percentage (%)', value: 'Percentage' }
]

function addOptionGroup() {
  const order = formState.optionGroups.length + 1
  formState.optionGroups.push({
    _key: nextKey('grp'),
    id: null,
    name: '',
    selectionType: 'SingleSelect',
    isRequired: true,
    displayOrder: order,
    isActive: true,
    options: [
      {
        _key: nextKey('opt'),
        id: null,
        name: '',
        priceAdjustmentType: 'FixedAmount',
        priceAdjustmentAmount: 0,
        isDefault: true,
        displayOrder: 1,
        isActive: true
      }
    ]
  })
}

function addQualityGradePreset() {
  const order = formState.optionGroups.length + 1
  formState.optionGroups.push({
    _key: nextKey('grp'),
    id: null,
    name: 'Quality Grade',
    selectionType: 'SingleSelect',
    isRequired: true,
    displayOrder: order,
    isActive: true,
    options: [
      {
        _key: nextKey('opt'),
        id: null,
        name: 'Grade 1 — Factory Prime',
        priceAdjustmentType: 'FixedAmount',
        priceAdjustmentAmount: 0,
        isDefault: true,
        displayOrder: 1,
        isActive: true
      },
      {
        _key: nextKey('opt'),
        id: null,
        name: 'Grade 2 — Open Box / Minor Cosmetic',
        priceAdjustmentType: 'FixedAmount',
        priceAdjustmentAmount: -50,
        isDefault: false,
        displayOrder: 2,
        isActive: true
      }
    ]
  })
}

function addWarrantyPreset() {
  const order = formState.optionGroups.length + 1
  formState.optionGroups.push({
    _key: nextKey('grp'),
    id: null,
    name: 'Warranty',
    selectionType: 'SingleSelect',
    isRequired: true,
    displayOrder: order,
    isActive: true,
    options: [
      {
        _key: nextKey('opt'),
        id: null,
        name: 'No Extended Warranty',
        priceAdjustmentType: 'FixedAmount',
        priceAdjustmentAmount: 0,
        isDefault: true,
        displayOrder: 1,
        isActive: true
      },
      {
        _key: nextKey('opt'),
        id: null,
        name: '12-Month Standard Warranty',
        priceAdjustmentType: 'FixedAmount',
        priceAdjustmentAmount: 35,
        isDefault: false,
        displayOrder: 2,
        isActive: true
      },
      {
        _key: nextKey('opt'),
        id: null,
        name: '24-Month Gold Replacement Warranty',
        priceAdjustmentType: 'FixedAmount',
        priceAdjustmentAmount: 75,
        isDefault: false,
        displayOrder: 3,
        isActive: true
      }
    ]
  })
}

function removeOptionGroup(index: number) {
  formState.optionGroups.splice(index, 1)
}

function moveOptionGroup(index: number, delta: number) {
  const targetIndex = index + delta
  if (targetIndex < 0 || targetIndex >= formState.optionGroups.length) return
  const [moved] = formState.optionGroups.splice(index, 1)
  if (!moved) return
  formState.optionGroups.splice(targetIndex, 0, moved)
  formState.optionGroups.forEach((grp, idx) => {
    grp.displayOrder = idx + 1
  })
}

function addOption(group: EditableOptionGroup) {
  const order = group.options.length + 1
  group.options.push({
    _key: nextKey('opt'),
    id: null,
    name: '',
    priceAdjustmentType: 'FixedAmount',
    priceAdjustmentAmount: 0,
    isDefault: false,
    displayOrder: order,
    isActive: true
  })
}

function removeOption(group: EditableOptionGroup, optionIndex: number) {
  group.options.splice(optionIndex, 1)
}

function onToggleDefaultOption(
  group: EditableOptionGroup,
  targetOption: EditableOption,
  value: boolean
) {
  if (group.selectionType === 'SingleSelect' && value) {
    for (const opt of group.options) {
      opt.isDefault = opt._key === targetOption._key
    }
  } else {
    targetOption.isDefault = value
  }
}

function onChangeSelectionType(group: EditableOptionGroup, newType: OptionSelectionType) {
  group.selectionType = newType
  if (newType === 'SingleSelect') {
    let foundFirstDefault = false
    for (const opt of group.options) {
      if (opt.isActive && opt.isDefault) {
        if (!foundFirstDefault) {
          foundFirstDefault = true
        } else {
          opt.isDefault = false
        }
      }
    }
  }
}

const pricePreview = computed(() =>
  computeEditorPriceRange(Number(formState.basePrice) || 0, formState.optionGroups)
)

const validationError = ref<string | null>(null)

function validateForm(): string | null {
  if (!formState.title.trim()) return 'Product title is required.'
  if (formState.title.trim().length > 200) return 'Product title cannot exceed 200 characters.'
  if (!formState.description.trim()) return 'Product description is required.'
  if (formState.description.trim().length > 4000) return 'Description cannot exceed 4000 characters.'
  if (!formState.categoryId) return 'Please select a category.'
  if (Number(formState.basePrice) < 0 || Number.isNaN(Number(formState.basePrice))) {
    return 'Base price must be zero or greater.'
  }
  const currency = formState.currency.trim().toUpperCase()
  if (!/^[A-Z]{3}$/.test(currency)) {
    return 'Currency must be a 3-letter ISO code (e.g., USD).'
  }

  const groupNames = new Set<string>()
  for (let i = 0; i < formState.optionGroups.length; i++) {
    const grp = formState.optionGroups[i]!
    const grpName = grp.name.trim()
    if (!grpName) return `Option group #${i + 1} requires a name.`
    if (groupNames.has(grpName.toLowerCase())) {
      return `Duplicate option group name "${grpName}".`
    }
    groupNames.add(grpName.toLowerCase())

    if (grp.options.length === 0) {
      return `Option group "${grpName}" must have at least one option.`
    }

    const optNames = new Set<string>()
    for (let j = 0; j < grp.options.length; j++) {
      const opt = grp.options[j]!
      const optName = opt.name.trim()
      if (!optName) return `Option #${j + 1} in "${grpName}" requires a name.`
      if (optNames.has(optName.toLowerCase())) {
        return `Duplicate option name "${optName}" inside "${grpName}".`
      }
      optNames.add(optName.toLowerCase())

      if (opt.priceAdjustmentType === 'Percentage' && Number(opt.priceAdjustmentAmount) < -100) {
        return `Option "${optName}" percentage cannot be less than -100%.`
      }
    }
  }

  return null
}

function handleSubmit() {
  validationError.value = validateForm()
  if (validationError.value) {
    return
  }

  const payload: ProductFormPayload = {
    title: formState.title.trim(),
    description: formState.description.trim(),
    basePrice: Number(formState.basePrice),
    currency: formState.currency.trim().toUpperCase(),
    categoryId: formState.categoryId,
    isActive: formState.isActive,
    optionGroups: formState.optionGroups.map(grp => ({
      id: grp.id,
      name: grp.name.trim(),
      selectionType: grp.selectionType,
      isRequired: grp.isRequired,
      displayOrder: Math.max(0, Number(grp.displayOrder) || 0),
      isActive: grp.isActive,
      options: grp.options.map(opt => ({
        id: opt.id,
        name: opt.name.trim(),
        priceAdjustmentType: opt.priceAdjustmentType,
        priceAdjustmentAmount: Number(opt.priceAdjustmentAmount) || 0,
        isDefault: opt.isDefault,
        displayOrder: Math.max(0, Number(opt.displayOrder) || 0),
        isActive: opt.isActive
      }))
    }))
  }

  emit('submit', payload)
}
</script>

<template>
  <form class="space-y-6" @submit.prevent="handleSubmit">
    <UAlert
      v-if="validationError || serverError"
      color="error"
      variant="soft"
      icon="i-lucide-alert-circle"
      :description="validationError || serverError || ''"
    />

    <div class="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
      <div class="lg:col-span-8 space-y-6">
        <!-- Section 1: Core Product Information -->
        <UCard>
          <template #header>
            <div class="flex items-center gap-2">
              <UIcon name="i-lucide-package" class="size-4 text-primary" />
              <h2 class="font-semibold text-base">Core Product Information</h2>
            </div>
          </template>

          <div class="space-y-4">
            <UFormField label="Product Title" required>
              <UInput
                v-model="formState.title"
                placeholder="e.g., ProBook Studio 16 Workstation"
                class="w-full"
              />
            </UFormField>

            <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <UFormField label="Category" required class="sm:col-span-1">
                <USelect
                  v-model="formState.categoryId"
                  :items="categoryOptions"
                  value-key="value"
                  label-key="label"
                  :loading="categoriesLoading"
                  placeholder="Select category"
                  class="w-full"
                />
              </UFormField>

              <UFormField label="Base Price" required>
                <UInput
                  v-model.number="formState.basePrice"
                  type="number"
                  step="0.01"
                  min="0"
                  class="w-full"
                />
              </UFormField>

              <UFormField label="Currency (ISO)" required>
                <UInput
                  v-model="formState.currency"
                  maxlength="3"
                  placeholder="USD"
                  class="w-full uppercase"
                />
              </UFormField>
            </div>

            <UFormField label="Description" required>
              <UTextarea
                v-model="formState.description"
                placeholder="Describe technical specs, build quality, and included components..."
                :rows="4"
                class="w-full"
              />
            </UFormField>

            <USwitch
              v-model="formState.isActive"
              label="Active in storefront"
              description="Inactive products are hidden from customers on the public catalog."
            />
          </div>
        </UCard>

        <!-- Section 2: Dynamic Option Groups & Options -->
        <UCard>
          <template #header>
            <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
              <div class="flex items-center gap-2">
                <UIcon name="i-lucide-sliders" class="size-4 text-primary" />
                <h2 class="font-semibold text-base">
                  Option Groups &amp; Dynamic Pricing
                </h2>
              </div>

              <div class="flex flex-wrap items-center gap-2">
                <UButton
                  label="+ Quality Grade Preset"
                  size="xs"
                  variant="soft"
                  color="neutral"
                  @click="addQualityGradePreset"
                />
                <UButton
                  label="+ Warranty Preset"
                  size="xs"
                  variant="soft"
                  color="neutral"
                  @click="addWarrantyPreset"
                />
                <UButton
                  label="Add Option Group"
                  icon="i-lucide-plus"
                  size="xs"
                  color="primary"
                  @click="addOptionGroup"
                />
              </div>
            </div>
          </template>

          <div
            v-if="formState.optionGroups.length === 0"
            class="text-center py-8 border border-dashed border-default rounded-xl space-y-2"
          >
            <UIcon name="i-lucide-layers" class="size-8 text-muted mx-auto" />
            <p class="text-sm font-medium">No option groups configured</p>
            <p class="text-xs text-muted max-w-md mx-auto">
              Add custom option groups like Quality Grade, Warranty, or Add-ons with fixed or percentage price adjustments.
            </p>
            <div class="pt-2">
              <UButton
                label="Add First Option Group"
                icon="i-lucide-plus"
                size="sm"
                variant="soft"
                @click="addOptionGroup"
              />
            </div>
          </div>

          <div v-else class="space-y-5">
            <div
              v-for="(group, gIdx) in formState.optionGroups"
              :key="group._key"
              class="rounded-xl border border-default bg-elevated/30 p-4 space-y-4"
            >
              <!-- Group Header Controls -->
              <div class="flex flex-wrap items-center justify-between gap-2 pb-3 border-b border-default">
                <div class="flex items-center gap-2">
                  <UBadge :label="`Group ${gIdx + 1}`" color="primary" variant="soft" size="xs" />
                  <span class="font-medium text-sm">
                    {{ group.name.trim() || 'Untitled Option Group' }}
                  </span>
                </div>

                <div class="flex items-center gap-1">
                  <UButton
                    icon="i-lucide-arrow-up"
                    size="xs"
                    variant="ghost"
                    color="neutral"
                    :disabled="gIdx === 0"
                    aria-label="Move group up"
                    @click="moveOptionGroup(gIdx, -1)"
                  />
                  <UButton
                    icon="i-lucide-arrow-down"
                    size="xs"
                    variant="ghost"
                    color="neutral"
                    :disabled="gIdx === formState.optionGroups.length - 1"
                    aria-label="Move group down"
                    @click="moveOptionGroup(gIdx, 1)"
                  />
                  <UButton
                    icon="i-lucide-trash-2"
                    size="xs"
                    variant="ghost"
                    color="error"
                    aria-label="Remove option group"
                    @click="removeOptionGroup(gIdx)"
                  />
                </div>
              </div>

              <div class="grid grid-cols-1 sm:grid-cols-12 gap-3 items-end">
                <UFormField label="Group Name" required class="sm:col-span-5">
                  <UInput
                    v-model="group.name"
                    placeholder="e.g., Quality Grade, Warranty"
                    class="w-full"
                  />
                </UFormField>

                <UFormField label="Selection Type" class="sm:col-span-4">
                  <USelect
                    :model-value="group.selectionType"
                    :items="selectionTypeItems"
                    value-key="value"
                    label-key="label"
                    class="w-full"
                    @update:model-value="onChangeSelectionType(group, $event as OptionSelectionType)"
                  />
                </UFormField>

                <UFormField label="Order" class="sm:col-span-3">
                  <UInput
                    v-model.number="group.displayOrder"
                    type="number"
                    min="0"
                    class="w-full"
                  />
                </UFormField>
              </div>

              <div class="flex flex-wrap items-center gap-6">
                <USwitch v-model="group.isRequired" label="Required selection" size="sm" />
                <USwitch v-model="group.isActive" label="Group active" size="sm" />
              </div>

              <!-- Nested Options -->
              <div class="space-y-2.5 pt-2">
                <div class="flex items-center justify-between">
                  <span class="text-xs font-medium uppercase tracking-wider text-muted">
                    Options ({{ group.options.length }})
                  </span>
                  <UButton
                    label="Add Option"
                    icon="i-lucide-plus"
                    size="xs"
                    variant="soft"
                    color="primary"
                    @click="addOption(group)"
                  />
                </div>

                <div
                  v-for="(option, oIdx) in group.options"
                  :key="option._key"
                  class="rounded-lg border border-default bg-default p-3 space-y-3"
                >
                  <div class="grid grid-cols-1 sm:grid-cols-12 gap-3 items-end">
                    <UFormField label="Option Name" required class="sm:col-span-4">
                      <UInput
                        v-model="option.name"
                        placeholder="e.g., Grade 1"
                        size="sm"
                        class="w-full"
                      />
                    </UFormField>

                    <UFormField label="Adjustment Type" class="sm:col-span-3">
                      <USelect
                        v-model="option.priceAdjustmentType"
                        :items="adjustmentTypeItems"
                        value-key="value"
                        label-key="label"
                        size="sm"
                        class="w-full"
                      />
                    </UFormField>

                    <UFormField label="Amount (+/-)" class="sm:col-span-3">
                      <UInput
                        v-model.number="option.priceAdjustmentAmount"
                        type="number"
                        step="0.01"
                        size="sm"
                        class="w-full"
                      />
                    </UFormField>

                    <UFormField label="Order" class="sm:col-span-2">
                      <UInput
                        v-model.number="option.displayOrder"
                        type="number"
                        min="0"
                        size="sm"
                        class="w-full"
                      />
                    </UFormField>
                  </div>

                  <div class="flex items-center justify-between gap-2 pt-1">
                    <div class="flex items-center gap-5">
                      <USwitch
                        :model-value="option.isDefault"
                        label="Default"
                        size="xs"
                        @update:model-value="onToggleDefaultOption(group, option, $event)"
                      />
                      <USwitch
                        v-model="option.isActive"
                        label="Active"
                        size="xs"
                      />
                    </div>

                    <UButton
                      icon="i-lucide-x"
                      label="Remove"
                      size="xs"
                      variant="ghost"
                      color="error"
                      :disabled="group.options.length <= 1"
                      @click="removeOption(group, oIdx)"
                    />
                  </div>
                </div>
              </div>
            </div>
          </div>
        </UCard>
      </div>

      <!-- Section 3: Live Pricing Preview & Save Actions -->
      <div class="lg:col-span-4 lg:sticky lg:top-22 space-y-5">
        <UCard>
          <template #header>
            <div class="flex items-center gap-2">
              <UIcon name="i-lucide-calculator" class="size-4 text-primary" />
              <h2 class="font-semibold text-base">Live Pricing Preview</h2>
            </div>
          </template>

          <div class="space-y-3 text-sm">
            <div class="flex items-center justify-between">
              <span class="text-muted">Base Price</span>
              <span class="font-semibold">
                {{ formatCurrency(Number(formState.basePrice) || 0, formState.currency || 'USD') }}
              </span>
            </div>

            <div class="flex items-center justify-between">
              <span class="text-muted">Active Option Groups</span>
              <span class="font-medium">
                {{ formState.optionGroups.filter(g => g.isActive).length }}
              </span>
            </div>

            <USeparator />

            <div class="grid grid-cols-2 gap-3 pt-1">
              <div class="p-3 rounded-lg bg-elevated/60 border border-default">
                <span class="text-[11px] uppercase tracking-wider text-muted block">
                  Minimum Price
                </span>
                <span class="text-base font-bold text-default mt-0.5 block">
                  {{ formatCurrency(pricePreview.minPrice, formState.currency || 'USD') }}
                </span>
              </div>

              <div class="p-3 rounded-lg bg-primary/10 border border-primary/20">
                <span class="text-[11px] uppercase tracking-wider text-primary block">
                  Maximum Price
                </span>
                <span class="text-base font-bold text-primary mt-0.5 block">
                  {{ formatCurrency(pricePreview.maxPrice, formState.currency || 'USD') }}
                </span>
              </div>
            </div>
          </div>

          <template #footer>
            <div class="flex flex-col gap-2">
              <UButton
                type="submit"
                :label="initialProduct ? 'Save Product Changes' : 'Create Product'"
                icon="i-lucide-save"
                block
                size="md"
                :loading="submitting"
              />
              <UButton
                to="/admin/products"
                label="Cancel"
                variant="outline"
                color="neutral"
                block
                size="sm"
              />
            </div>
          </template>
        </UCard>
      </div>
    </div>
  </form>
</template>
