import type {
  CategoryFormPayload,
  CategoryResponse,
  CategoryTreeNodeResponse
} from '~/types/catalog'

export interface FlattenedCategoryOption {
  id: string
  name: string
  label: string
  depth: number
  isActive: boolean
}

export function flattenCategoryTree(
  nodes: CategoryTreeNodeResponse[],
  depth = 0,
  excludeId?: string | null
): FlattenedCategoryOption[] {
  const result: FlattenedCategoryOption[] = []

  for (const node of nodes) {
    if (excludeId && node.id === excludeId) {
      continue
    }

    const prefix = depth > 0 ? `${'— '.repeat(depth)}` : ''
    result.push({
      id: node.id,
      name: node.name,
      label: `${prefix}${node.name}`,
      depth,
      isActive: node.isActive
    })

    if (node.children.length > 0) {
      result.push(...flattenCategoryTree(node.children, depth + 1, excludeId))
    }
  }

  return result
}

export function useCategories() {
  const { request } = useApi()

  const fetchTree = (includeInactive = false) =>
    request<CategoryTreeNodeResponse[]>('/categories/tree', {
      query: { includeInactive }
    })

  const fetchFlat = (includeInactive = false) =>
    request<CategoryResponse[]>('/categories', {
      query: { includeInactive }
    })

  const fetchById = (id: string) =>
    request<CategoryResponse>(`/categories/${id}`)

  const createCategory = (payload: CategoryFormPayload) =>
    request<CategoryResponse>('/categories', {
      method: 'POST',
      body: payload
    })

  const updateCategory = (id: string, payload: CategoryFormPayload) =>
    request<CategoryResponse>(`/categories/${id}`, {
      method: 'PUT',
      body: payload
    })

  const toggleCategoryStatus = (id: string, isActive: boolean) =>
    request<void>(`/categories/${id}/status`, {
      method: 'PATCH',
      body: { isActive }
    })

  const deleteCategory = (id: string) =>
    request<void>(`/categories/${id}`, {
      method: 'DELETE'
    })

  return {
    fetchTree,
    fetchFlat,
    fetchById,
    createCategory,
    updateCategory,
    toggleCategoryStatus,
    deleteCategory
  }
}
