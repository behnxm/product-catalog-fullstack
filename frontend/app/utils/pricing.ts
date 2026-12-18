import type {
  AppliedOptionAdjustmentResponse,
  CalculateProductPriceResponse,
  PriceAdjustmentType,
  ProductOptionGroupInput,
  ProductOptionGroupResponse
} from '~/types/catalog'

function roundMoney(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100
}

export function computeOptionDelta(
  basePrice: number,
  adjustmentType: PriceAdjustmentType,
  adjustmentAmount: number
): number {
  if (adjustmentType === 'Percentage') {
    return roundMoney(basePrice * (adjustmentAmount / 100))
  }
  return roundMoney(adjustmentAmount)
}

// Mirrors Product.CalculateFinalPrice on the client for instant UI feedback;
// the backend /calculate-price endpoint remains the authoritative source of truth.
export function calculateLocalPrice(
  productId: string,
  basePrice: number,
  currency: string,
  optionGroups: ProductOptionGroupResponse[],
  selectedOptionIds: string[]
): CalculateProductPriceResponse {
  const selectedSet = new Set(selectedOptionIds)
  const appliedOptions: AppliedOptionAdjustmentResponse[] = []

  const activeGroups = optionGroups
    .filter(g => g.isActive)
    .slice()
    .sort((a, b) => a.displayOrder - b.displayOrder || a.name.localeCompare(b.name))

  for (const group of activeGroups) {
    const activeOptions = group.options
      .filter(o => o.isActive)
      .slice()
      .sort((a, b) => a.displayOrder - b.displayOrder || a.name.localeCompare(b.name))

    for (const option of activeOptions) {
      if (selectedSet.has(option.id)) {
        appliedOptions.push({
          groupId: group.id,
          groupName: group.name,
          optionId: option.id,
          optionName: option.name,
          adjustmentType: option.priceAdjustmentType,
          adjustmentAmount: option.priceAdjustmentAmount,
          computedDelta: computeOptionDelta(
            basePrice,
            option.priceAdjustmentType,
            option.priceAdjustmentAmount
          )
        })
      }
    }
  }

  const totalAdjustment = roundMoney(
    appliedOptions.reduce((sum, item) => sum + item.computedDelta, 0)
  )
  const finalPrice = Math.max(0, roundMoney(basePrice + totalAdjustment))

  return {
    productId,
    basePrice: roundMoney(basePrice),
    currency,
    appliedOptions,
    totalAdjustment,
    finalPrice
  }
}

export function computeEditorPriceRange(
  basePrice: number,
  optionGroups: ProductOptionGroupInput[]
): { minPrice: number; maxPrice: number } {
  let minDelta = 0
  let maxDelta = 0

  for (const group of optionGroups.filter(g => g.isActive)) {
    const deltas = group.options
      .filter(o => o.isActive)
      .map(o => computeOptionDelta(basePrice, o.priceAdjustmentType, Number(o.priceAdjustmentAmount) || 0))

    if (deltas.length === 0) {
      continue
    }

    if (group.selectionType === 'SingleSelect') {
      const groupMin = Math.min(...deltas)
      const groupMax = Math.max(...deltas)
      if (group.isRequired) {
        minDelta += groupMin
        maxDelta += groupMax
      } else {
        minDelta += Math.min(0, groupMin)
        maxDelta += Math.max(0, groupMax)
      }
    } else {
      const negativeSum = deltas.filter(d => d < 0).reduce((a, b) => a + b, 0)
      const positiveSum = deltas.filter(d => d > 0).reduce((a, b) => a + b, 0)

      if (group.isRequired) {
        minDelta += negativeSum < 0 ? negativeSum : Math.min(...deltas)
        maxDelta += positiveSum > 0 ? positiveSum : Math.max(...deltas)
      } else {
        minDelta += negativeSum
        maxDelta += positiveSum
      }
    }
  }

  return {
    minPrice: Math.max(0, roundMoney((Number(basePrice) || 0) + minDelta)),
    maxPrice: Math.max(0, roundMoney((Number(basePrice) || 0) + maxDelta))
  }
}
