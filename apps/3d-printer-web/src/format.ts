// The API documents 64-bit integers as number or string.
export function formatBytes(size: number | string): string {
  const bytes = Number(size)
  if (bytes < 1024) {
    return `${bytes} B`
  }

  const units = ['KB', 'MB', 'GB']
  let value = bytes / 1024
  let unit = 0
  while (value >= 1024 && unit < units.length - 1) {
    value /= 1024
    unit++
  }

  return `${value.toFixed(value < 10 ? 1 : 0)} ${units[unit]}`
}

export function formatDate(iso: string): string {
  return new Date(iso).toLocaleString()
}
