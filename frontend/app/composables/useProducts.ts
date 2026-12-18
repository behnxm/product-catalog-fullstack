import type {
  CalculateProductPriceResponse,
  PagedResult,
  ProductDetailResponse,
  ProductFormPayload,
  ProductListItemResponse,
  ProductQueryParams
} from '~/types/catalog'

export function useProducts() {
  const { request } = useApi()

  const fetchPaged = (params: ProductQueryParams = {}) => {
    const query: Record<string, string | number | boolean> = {
      includeSubCategories: params.includeSubCategories ?? true,
      onlyActive: params.onlyActive ?? true,
      sortBy: params.sortBy ?? 'newest',
      page: params.page ?? 1,
      pageSize: params.pageSize ?? 12
    }

    if (params.search && params.search.trim().length > 0) {
      query.search = params.search.trim()
    }
    if (params.categoryId) {
      query.categoryId = params.categoryId
    }
    if (params.minPrice !== null && params.minPrice !== undefined && !Number.isNaN(params.minPrice)) {
      query.minPrice = params.minPrice
    }
    if (params.maxPrice !== null && params.maxPrice !== undefined && !Number.isNaN(params.maxPrice)) {
      query.maxPrice = params.maxPrice
    }
    if (params.isActive !== null && params.isActive !== undefined) {
      query.isActive = params.isActive
    }

    return request<PagedResult<ProductListItemResponse>>('/products', { query })
  }

  const fetchById = (id: string) =>
    request<ProductDetailResponse>(`/products/${id}`)

  const calculatePrice = (id: string, selectedOptionIds: string[]) =>
    request<CalculateProductPriceResponse>(`/products/${id}/calculate-price`, {
      method: 'POST',
      body: { selectedOptionIds }
    })

  const createProduct = (payload: ProductFormPayload) =>
    request<ProductDetailResponse>('/products', {
      method: 'POST',
      body: payload
    })

  const updateProduct = (id: string, payload: ProductFormPayload) =>
    request<ProductDetailResponse>(`/products/${id}`, {
      method: 'PUT',
      body: payload
    })

  const toggleProductStatus = (id: string, isActive: boolean) =>
    request<void>(`/products/${id}/status`, {
      method: 'PATCH',
      body: { isActive }
    })

  const deleteProduct = (id: string) =>
    request<void>(`/products/${id}`, {
      method: 'DELETE'
    })

  return {
    fetchPaged,
    fetchById,
    calculatePrice,
    createProduct,
    updateProduct,
    toggleProductStatus,
    deleteProduct
  }
}
