export function formatCurrency(amount: number, currency = 'USD'): string {
  try {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: currency || 'USD',
      minimumFractionDigits: 2,
      maximumFractionDigits: 2
    }).format(amount)
  } catch {
    return `${amount.toFixed(2)} ${currency}`
  }
}

export function formatSignedCurrency(amount: number, currency = 'USD'): string {
  if (amount === 0) {
    return 'Included'
  }
  const formatted = formatCurrency(Math.abs(amount), currency)
  return amount > 0 ? `+${formatted}` : `-${formatted}`
}

export function formatDateTime(isoDate: string): string {
  if (!isoDate) {
    return '—'
  }
  const date = new Date(isoDate)
  if (Number.isNaN(date.getTime())) {
    return '—'
  }
  return new Intl.DateTimeFormat('en-US', {
    dateStyle: 'medium',
    timeStyle: 'short'
  }).format(date)
}
