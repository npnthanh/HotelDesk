import { reactive } from 'vue'

/**
 * Thông báo nổi (đặt phòng thành công, đăng nhập...), hiển thị bởi SiteToast trong SiteLayout.
 * notify('Mã đơn BK-001.', { title: 'Đặt phòng thành công' })  ·  notify('...', { type: 'error' })
 * type: success | error | info. Rê chuột vào thông báo thì tạm dừng đếm giờ.
 */
const defaultTitles = { success: 'Hoàn tất', error: 'Chưa thực hiện được', info: 'Thông báo' }
const defaultDurations = { success: 5000, error: 8000, info: 5000 }

export const notice = reactive({ type: 'success', title: '', message: '', id: 0, duration: 5000, paused: false })

let timer
let endsAt = 0
let remaining = 0

function schedule(ms) {
  clearTimeout(timer)
  remaining = ms
  endsAt = Date.now() + ms
  timer = setTimeout(dismissNotice, ms)
}

export function notify(message, options = {}) {
  const opts = typeof options === 'string' ? { type: options } : options
  const type = opts.type ?? 'success'
  Object.assign(notice, {
    message,
    type,
    title: opts.title ?? defaultTitles[type],
    duration: opts.duration ?? defaultDurations[type],
    paused: false,
    id: notice.id + 1
  })
  schedule(notice.duration)
}

export function pauseNotice() {
  if (!notice.message || notice.paused) return
  clearTimeout(timer)
  remaining = Math.max(0, endsAt - Date.now())
  notice.paused = true
}

export function resumeNotice() {
  if (!notice.paused) return
  notice.paused = false
  schedule(remaining)
}

export function dismissNotice() {
  clearTimeout(timer)
  notice.message = ''
}
