import type { ApiProblemDetails } from '~/types/catalog'

export function extractApiError(error: unknown, fallback = 'An unexpected error occurred.'): string {
  if (!error || typeof error !== 'object') {
    return fallback
  }

  const errObj = error as {
    data?: ApiProblemDetails
    response?: { _data?: ApiProblemDetails }
    message?: string
  }

  const problem = errObj.data ?? errObj.response?._data
  if (problem && typeof problem === 'object') {
    if (problem.errors && typeof problem.errors === 'object') {
      const messages = Object.values(problem.errors)
        .flat()
        .filter((m): m is string => typeof m === 'string' && m.trim().length > 0)
      if (messages.length > 0) {
        return messages.join(' ')
      }
    }

    if (typeof problem.detail === 'string' && problem.detail.trim().length > 0) {
      return problem.detail
    }

    if (typeof problem.title === 'string' && problem.title.trim().length > 0) {
      return problem.title
    }
  }

  if (typeof errObj.message === 'string' && errObj.message.trim().length > 0) {
    return errObj.message
  }

  return fallback
}

export function useApi() {
  const config = useRuntimeConfig()
  const baseURL = config.public.apiBase

  async function request<T>(
    path: string,
    options?: Parameters<typeof $fetch<T>>[1]
  ): Promise<T> {
    return await $fetch<T>(path, {
      baseURL,
      ...options
    })
  }

  return {
    baseURL,
    request,
    extractApiError
  }
}
