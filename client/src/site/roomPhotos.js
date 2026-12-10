// Ảnh hạng phòng do quản trị viên tải lên (Hạng phòng & giá). Id lấy từ imageIds / coverImageId của API.
export const roomImageUrl = (id) => `/api/public/room-type-images/${id}`

/** Danh sách ảnh cho PhotoLightbox: ảnh đầu là ảnh bìa. */
export const roomPhotos = (ids = [], name = '') =>
  ids.map((id, i) => ({ src: roomImageUrl(id), alt: `${name} · ảnh ${i + 1}` }))
