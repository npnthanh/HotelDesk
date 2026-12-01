// Thông tin hiển thị trên trang khách. Mục để trống (null) sẽ tự ẩn khỏi giao diện.
export const hotel = {
  name: 'Khách sạn Việt Thành',
  shortName: 'Việt Thành',
  city: 'Hà Nội, Việt Nam',
  // TODO: điền thông tin liên hệ chính thức của khách sạn.
  phone: null, // ví dụ '024 1234 5678'
  email: null, // ví dụ 'lienhe@vietthanhhotel.vn'
  address: null,
  social: [
    // { label: 'Facebook', url: 'https://facebook.com/...' }
  ],
  // Đánh giá thật của khách. Mục "Khách nói về chúng tôi" chỉ hiện khi có ít nhất một đánh giá.
  testimonials: [
    // { quote: '...', author: 'Tên khách', detail: 'Phòng Deluxe · 11/2026' }
  ]
}

// Ảnh theo tên hạng phòng (trùng tên trong bảng RoomTypes). Hạng chưa có ảnh hiện khung "Ảnh đang cập nhật".
export const roomImages = {
  Standard: '/images/room-standard.webp',
  Deluxe: '/images/room-deluxe.jpg'
}

export const roomImage = (name) => roomImages[name] ?? null
