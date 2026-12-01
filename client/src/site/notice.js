import { reactive } from 'vue'

/** Thông báo nổi góc trên (đặt phòng thành công, đăng nhập...), hiển thị bởi SiteLayout. */
export const notice = reactive({ type: 'success', message: '', id: 0 })

let timer
export function notify(message, type = 'success') {
  Object.assign(notice, { message, type, id: notice.id + 1 })
  clearTimeout(timer)
  timer = setTimeout(() => (notice.message = ''), 5000)
}

export const dismissNotice = () => (notice.message = '')
