export type OptionSelectionType = 'SingleSelect' | 'MultiSelect'

export type PriceAdjustmentType = 'FixedAmount' | 'Percentage'

export type ProductSortBy = 'newest' | 'price_asc' | 'price_desc' | 'title_asc'

export interface PagedResult<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
  hasPreviousPage: boolean
  hasNextPage: boolean
}

export interface ApiProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  instance?: string
  errors?: Record<string, string[]>
}

export interface CategoryResponse {
  id: string
  name: string
  slug: string
  description: string | null
  displayOrder: number
  parentCategoryId: string | null
  parentCategoryName: string | null
  isActive: boolean
  productCount: number
  createdAtUtc: string
  updatedAtUtc: string
}

export interface CategoryTreeNodeResponse {
  id: string
  name: string
  slug: string
  description: string | null
  displayOrder: number
  parentCategoryId: string | null
  isActive: boolean
  productCount: number
  totalProductCount: number
  children: CategoryTreeNodeResponse[]
}

export interface CategoryBreadcrumbResponse {
  id: string
  name: string
  slug: string
}

export interface CategoryFormPayload {
  name: string
  description: string | null
  parentCategoryId: string | null
  displayOrder: number
  isActive: boolean
}

export interface ProductOptionInput {
  id: string | null
  name: string
  priceAdjustmentType: PriceAdjustmentType
  priceAdjustmentAmount: number
  isDefault: boolean
  displayOrder: number
  isActive: boolean
}

export interface ProductOptionGroupInput {
  id: string | null
  name: string
  selectionType: OptionSelectionType
  isRequired: boolean
  displayOrder: number
  isActive: boolean
  options: ProductOptionInput[]
}

export interface ProductOptionResponse {
  id: string
  name: string
  priceAdjustmentType: PriceAdjustmentType
  priceAdjustmentAmount: number
  isDefault: boolean
  displayOrder: number
  isActive: boolean
}

export interface ProductOptionGroupResponse {
  id: string
  name: string
  selectionType: OptionSelectionType
  isRequired: boolean
  displayOrder: number
  isActive: boolean
  options: ProductOptionResponse[]
}

export interface ProductListItemResponse {
  id: string
  title: string
  slug: string
  description: string
  basePrice: number
  currency: string
  minPrice: number
  maxPrice: number
  categoryId: string
  categoryName: string
  optionGroupCount: number
  isActive: boolean
  createdAtUtc: string
  updatedAtUtc: string
}

export interface AppliedOptionAdjustmentResponse {
  groupId: string
  groupName: string
  optionId: string
  optionName: string
  adjustmentType: PriceAdjustmentType
  adjustmentAmount: number
  computedDelta: number
}

export interface CalculateProductPriceResponse {
  productId: string
  basePrice: number
  currency: string
  appliedOptions: AppliedOptionAdjustmentResponse[]
  totalAdjustment: number
  finalPrice: number
}

export interface ProductDetailResponse {
  id: string
  title: string
  slug: string
  description: string
  basePrice: number
  currency: string
  minPrice: number
  maxPrice: number
  categoryId: string
  categoryName: string
  categoryBreadcrumbs: CategoryBreadcrumbResponse[]
  optionGroups: ProductOptionGroupResponse[]
  defaultOptionIds: string[]
  defaultCalculatedPrice: CalculateProductPriceResponse
  isActive: boolean
  createdAtUtc: string
  updatedAtUtc: string
}

export interface ProductFormPayload {
  title: string
  description: string
  basePrice: number
  currency: string
  categoryId: string
  isActive: boolean
  optionGroups: ProductOptionGroupInput[]
}

export interface ProductQueryParams {
  search?: string
  categoryId?: string | null
  includeSubCategories?: boolean
  minPrice?: number | null
  maxPrice?: number | null
  onlyActive?: boolean
  isActive?: boolean | null
  sortBy?: ProductSortBy
  page?: number
  pageSize?: number
}
