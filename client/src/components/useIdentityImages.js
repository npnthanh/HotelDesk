import { reactive } from 'vue'
import api from '../api'

export const ID_SIDES = [
  { key: 'Front', label: 'Mặt trước' },
  { key: 'Back', label: 'Mặt sau' }
]


/**
 * Thu nhỏ ảnh trước khi tải lên (mặc định cạnh dài tối đa 1600px, JPEG): ảnh điện thoại 3–8 MB còn khoảng 200–400 KB,
 * database nhẹ hơn và tải lên nhanh qua 4G. Trình duyệt không đọc được ảnh (ví dụ HEIC) thì gửi nguyên file,
 * máy chủ sẽ báo lỗi định dạng.
 */
export async function compressImage(file, maxSide = 1600, quality = 0.85) {
  try {
    const bitmap = await createImageBitmap(file)
    const scale = Math.min(1, maxSide / Math.max(bitmap.width, bitmap.height))
    const canvas = document.createElement('canvas')
    canvas.width = Math.round(bitmap.width * scale)
    canvas.height = Math.round(bitmap.height * scale)
    canvas.getContext('2d').drawImage(bitmap, 0, 0, canvas.width, canvas.height)
    bitmap.close?.()
    const blob = await new Promise((resolve) => canvas.toBlob(resolve, 'image/jpeg', quality))
    return blob ?? file
  } catch {
    return file
  }
}

/**
 * Trạng thái ảnh CCCD (mặt trước, mặt sau) của một khách.
 * base: '/customers/{id}/identity-images' (nhân viên) hoặc '/guest/identity-images' (khách tự quản lý).
 * Chưa có base (đang tạo khách mới / đang đăng ký) thì ảnh được giữ tạm, gọi flush(base) sau khi tạo xong.
 * Ảnh tải về bằng api (kèm token) rồi hiển thị qua object URL, vì <img src> không gửi được header Authorization.
 */
export function useIdentityImages() {
  const state = reactive({
    base: null,
    preview: { Front: null, Back: null },
    pending: { Front: null, Back: null },
    busy: { Front: false, Back: false },
    error: ''
  })

  function setPreview(side, url) {
    if (state.preview[side]) URL.revokeObjectURL(state.preview[side])
    state.preview[side] = url
  }

  function clear() {
    for (const { key } of ID_SIDES) {
      setPreview(key, null)
      state.pending[key] = null
      state.busy[key] = false
    }
    state.base = null
    state.error = ''
  }

  async function load(base) {
    clear()
    state.base = base
    try {
      const status = await api.get(base)
      await Promise.all(ID_SIDES.map(async ({ key }) => {
        if (!status[`${key.toLowerCase()}UploadedAt`]) return
        const blob = await api.get(`${base}/${key}`, { responseType: 'blob' })
        if (state.base === base) setPreview(key, URL.createObjectURL(blob))
      }))
    } catch (e) {
      state.error = e.message
    }
  }

  async function upload(side, blob) {
    const body = new FormData()
    body.append('file', blob, `cccd-${side.toLowerCase()}.jpg`)
    await api.put(`${state.base}/${side}`, body)
  }

  async function pick(side, file) {
    state.error = ''
    const blob = await compressImage(file)
    if (!state.base) {
      state.pending[side] = blob
      setPreview(side, URL.createObjectURL(blob))
      return
    }
    state.busy[side] = true
    try {
      await upload(side, blob)
      setPreview(side, URL.createObjectURL(blob))
    } catch (e) {
      state.error = e.message
    } finally {
      state.busy[side] = false
    }
  }

  async function remove(side) {
    state.error = ''
    if (state.pending[side] || !state.base) {
      state.pending[side] = null
      setPreview(side, null)
      return
    }
    state.busy[side] = true
    try {
      await api.delete(`${state.base}/${side}`)
      setPreview(side, null)
    } catch (e) {
      state.error = e.message
    } finally {
      state.busy[side] = false
    }
  }

  /** Tải các ảnh đang giữ tạm lên sau khi đã tạo khách. Trả về false nếu có ảnh chưa lưu được. */
  async function flush(base) {
    state.base = base
    let ok = true
    for (const { key } of ID_SIDES) {
      if (!state.pending[key]) continue
      try {
        await upload(key, state.pending[key])
        state.pending[key] = null
      } catch (e) {
        state.error = e.message
        ok = false
      }
    }
    return ok
  }

  return { state, load, pick, remove, flush, clear }
}
