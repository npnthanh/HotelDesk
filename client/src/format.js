const money = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND', maximumFractionDigits: 0 })

export const formatMoney = (value) => money.format(value ?? 0)

/** "2026-12-01" hoặc ISO datetime → "01/12/2026" */
export function formatDate(value) {
  if (!value) return ''
  const [y, m, d] = String(value).slice(0, 10).split('-')
  return `${d}/${m}/${y}`
}

export function formatDateTime(value) {
  if (!value) return ''
  const date = new Date(value)
  return `${formatDate(value)} ${String(date.getHours()).padStart(2, '0')}:${String(date.getMinutes()).padStart(2, '0')}`
}

/** Ngày theo giờ máy (không dùng toISOString vì lệch múi giờ UTC). */
export function isoDate(offsetDays = 0) {
  const d = new Date()
  d.setDate(d.getDate() + offsetDays)
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`
}

export const nightsBetween = (from, to) => Math.round((new Date(to) - new Date(from)) / 86_400_000)

export const roomStatus = {
  Available: { label: 'Trống', css: 'available' },
  Occupied: { label: 'Có khách', css: 'occupied' },
  Cleaning: { label: 'Đang dọn', css: 'cleaning' },
  Maintenance: { label: 'Bảo trì', css: 'maintenance' }
}

export const bookingStatus = {
  Reserved: { label: 'Đã đặt', css: 'reserved' },
  CheckedIn: { label: 'Đang ở', css: 'checked-in' },
  CheckedOut: { label: 'Đã trả phòng', css: 'checked-out' },
  Cancelled: { label: 'Đã hủy', css: 'cancelled' }
}

export const paymentMethods = { Cash: 'Tiền mặt', BankTransfer: 'Chuyển khoản', Card: 'Thẻ' }
