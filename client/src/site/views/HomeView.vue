<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import api from '../../api'
import { formatVnd } from '../../format'
import { hotel } from '../hotel'
import { notify } from '../notice'
import BookingBar from '../BookingBar.vue'
import RoomPhoto from '../RoomPhoto.vue'

const router = useRouter()

const roomTypes = ref([])
const services = ref([])
const loadError = ref('')

const totalRooms = computed(() => roomTypes.value.reduce((sum, t) => sum + t.roomCount, 0))

function search(query) {
  router.push({ path: '/book', query })
}

// ---------- Thư viện ảnh ----------
const gallery = [
  { src: '/images/lobby.jpg', alt: 'Sảnh chính', span: 'wide-tall' },
  { src: '/images/pool-sunset.webp', alt: 'Hồ bơi lúc hoàng hôn' },
  { src: '/images/reception-staff.jpg', alt: 'Lễ tân', span: 'tall' },
  { src: '/images/restaurant.webp', alt: 'Nhà hàng' },
  { src: '/images/room-standard.webp', alt: 'Phòng ngủ' },
  { src: '/images/front-desk.webp', alt: 'Quầy lễ tân', span: 'wide' },
  { src: '/images/bar.jpg', alt: 'Quầy bar' }
]
const lightbox = ref(null)
const viewing = ref(null)
function openPhoto(photo) {
  viewing.value = photo
  lightbox.value?.showModal()
}
const closePhoto = () => lightbox.value?.close()

// ---------- Hỏi đáp ----------
const faqs = [
  { q: 'Hủy đặt phòng thế nào?', a: 'Vào mục Lịch sử đặt phòng và bấm "Hủy đặt phòng", bất cứ lúc nào trước khi nhận phòng. Sau khi đã nhận phòng, vui lòng liên hệ lễ tân.' },
  { q: 'Có phòng trống không?', a: 'Chọn ngày ở thanh đặt phòng đầu trang để xem số phòng còn trống của từng hạng phòng.' },
  { q: 'Đặt phòng trực tuyến có cần đặt cọc?', a: 'Không. Đơn đặt trên trang web không thu cọc; bạn thanh toán tiền phòng và dịch vụ đã dùng khi trả phòng.' },
  { q: 'Phương thức thanh toán?', a: 'Tiền mặt, chuyển khoản hoặc thẻ tại quầy lễ tân khi trả phòng.' },
  { q: 'Độ tuổi tối thiểu?', a: 'Khách hàng từ 18 tuổi trở lên mới có thể đặt phòng. Nếu bạn dưới 18 tuổi, cần có sự đồng ý của người giám hộ.' }
]

// ---------- Liên hệ ----------
const contact = reactive({ fullName: '', email: '', phone: '', message: '' })
const contactState = reactive({ sending: false, sent: false, error: '' })

async function sendContact() {
  contactState.error = ''
  contactState.sending = true
  try {
    await api.post('/public/contact', { ...contact, phone: contact.phone.replace(/\s/g, '') || null })
    Object.assign(contact, { fullName: '', email: '', phone: '', message: '' })
    contactState.sent = true
    notify('Cảm ơn bạn! Lễ tân sẽ phản hồi sớm.')
  } catch (e) {
    contactState.error = e.message
  } finally {
    contactState.sending = false
  }
}

onMounted(async () => {
  try {
    ;[roomTypes.value, services.value] = await Promise.all([api.get('/public/room-types'), api.get('/public/services')])
  } catch (e) {
    loadError.value = e.message
  }
})
</script>

<template>
  <!-- ============ HERO ============ -->
  <section class="hero" aria-label="Giới thiệu khách sạn">
    <img src="/images/facade-night.webp" alt="" class="hero__bg">
    <div class="hero__shade" aria-hidden="true"></div>
    <div class="hero__content">
      <span class="vt-eyebrow" style="letter-spacing: 0.12em">{{ hotel.city }}</span>
      <h1 class="vt-display hero__title">Nơi sự tinh tế bắt đầu <em style="color: var(--accent)">từ ngưỡng cửa</em></h1>
      <p class="hero__lead">Phòng nghỉ ấm cúng, ẩm thực tinh tế và đội ngũ tận tâm. Chọn ngày, chọn hạng phòng, xác nhận ngay.</p>
    </div>
    <div class="hero__bar">
      <BookingBar :room-types="roomTypes" @submit="search" />
    </div>
  </section>

  <div v-if="loadError" class="vt-container" style="padding: 24px 5vw 0"><div class="vt-alert vt-alert--error">{{ loadError }}</div></div>

  <!-- ============ GIỚI THIỆU ============ -->
  <section class="vt-section vt-ivory">
    <div class="vt-container intro">
      <div class="intro__photos">
        <div class="vt-zoom intro__photo-a"><img src="/images/lobby.jpg" alt="Sảnh khách sạn"></div>
        <div class="vt-zoom intro__photo-b"><img src="/images/reception-staff.jpg" alt="Nhân viên lễ tân"></div>
      </div>
      <div class="vt-stack" style="flex: 1 1 400px; gap: 24px">
        <span class="vt-eyebrow">Chào mừng</span>
        <h2 class="vt-title">Một nơi nghỉ chân <em>được chăm chút</em> trong từng chi tiết</h2>
        <p class="vt-lead" style="max-width: 520px">Đội ngũ nhân viên chuyên nghiệp, thân thiện và nhiệt tình phục vụ khách hàng. Thực đơn đa dạng với các món ăn truyền thống và hiện đại, được chế biến bởi đầu bếp chuyên nghiệp.</p>
        <dl class="stats">
          <div v-if="totalRooms"><dt>Phòng nghỉ</dt><dd>{{ totalRooms }}</dd></div>
          <div v-if="roomTypes.length"><dt>Hạng phòng</dt><dd>{{ roomTypes.length }}</dd></div>
          <div><dt>Đặt cọc khi đặt online</dt><dd>0₫</dd></div>
        </dl>
      </div>
    </div>
  </section>

  <!-- ============ PHÒNG NGHỈ ============ -->
  <section id="rooms" class="vt-section">
    <div class="vt-container vt-stack" style="gap: 56px">
      <div class="vt-section-head">
        <div>
          <span class="vt-eyebrow">Phòng nghỉ</span>
          <h2 class="vt-title">{{ roomTypes.length ? `${roomTypes.length} hạng phòng, một chuẩn mực` : 'Phòng nghỉ' }}</h2>
        </div>
        <RouterLink to="/book" class="vt-link vt-link--caps">Xem phòng trống theo ngày →</RouterLink>
      </div>
      <div class="room-grid">
        <article v-for="t in roomTypes" :key="t.id" class="vt-stack" style="gap: 18px">
          <div class="vt-zoom" style="aspect-ratio: 3 / 4"><RoomPhoto :name="t.name" position="60% 50%" /></div>
          <div style="display: flex; justify-content: space-between; align-items: baseline; gap: 12px">
            <h3 class="vt-display" style="font-size: 26px; font-weight: 500">{{ t.name }}</h3>
            <span class="vt-small-caps" style="color: var(--muted)">{{ t.capacity }} khách</span>
          </div>
          <p class="vt-muted" style="margin: 0; font-size: 15px; min-height: 48px">{{ t.description || 'Phòng tiện nghi, sạch sẽ.' }}</p>
          <div style="display: flex; justify-content: space-between; align-items: center; padding-top: 16px; border-top: 1px solid var(--line)">
            <span style="font-size: 15px"><strong style="font-weight: 500; font-size: 19px; color: var(--ink)">{{ formatVnd(t.pricePerNight) }}</strong> / đêm</span>
            <RouterLink :to="{ path: '/book', query: { roomTypeId: t.id, guests: Math.min(2, t.capacity) } }" class="vt-link vt-link--caps vt-link--accent">Đặt phòng</RouterLink>
          </div>
        </article>
      </div>
    </div>
  </section>

  <!-- ============ TRẢI NGHIỆM ============ -->
  <section id="experience" class="vt-section vt-ivory">
    <div class="vt-container vt-stack" style="gap: 56px">
      <div class="vt-stack" style="align-items: center; text-align: center; gap: 16px">
        <span class="vt-eyebrow">Trải nghiệm</span>
        <h2 class="vt-title" style="max-width: 760px">Hơn cả một chỗ ngủ: <em>những khoảnh khắc đáng nhớ</em></h2>
      </div>
      <div class="experience-grid">
        <article class="vt-stack" style="gap: 20px">
          <div class="vt-zoom" style="aspect-ratio: 4 / 5"><img src="/images/dining.jpg" alt="Ẩm thực tại khách sạn" loading="lazy"></div>
          <span class="vt-eyebrow" style="letter-spacing: 0.12em">01 · Ẩm thực</span>
          <h3 class="vt-display" style="font-size: 26px; font-weight: 500">Đồ ăn ngon nhất</h3>
          <p class="vt-muted" style="margin: 0; font-size: 15px">Thực đơn đa dạng với các món ăn truyền thống và hiện đại, được chế biến bởi đầu bếp chuyên nghiệp.</p>
        </article>
        <article class="vt-stack experience-offset" style="gap: 20px">
          <div class="vt-zoom" style="aspect-ratio: 4 / 5"><img src="/images/pool.jpg" alt="Hồ bơi" loading="lazy"></div>
          <span class="vt-eyebrow" style="letter-spacing: 0.12em">02 · Thư giãn</span>
          <h3 class="vt-display" style="font-size: 26px; font-weight: 500">Tiệc bể bơi</h3>
          <p class="vt-muted" style="margin: 0; font-size: 15px">Không gian tiệc bể bơi sang trọng, lý tưởng cho các sự kiện đặc biệt và buổi tiệc ngoài trời.</p>
        </article>
        <article class="vt-stack" style="gap: 20px">
          <div class="vt-zoom" style="aspect-ratio: 4 / 5"><img src="/images/bar.jpg" alt="Quầy bar" loading="lazy"></div>
          <span class="vt-eyebrow" style="letter-spacing: 0.12em">03 · Thức uống</span>
          <h3 class="vt-display" style="font-size: 26px; font-weight: 500">Thức ăn &amp; đồ uống</h3>
          <p class="vt-muted" style="margin: 0; font-size: 15px">Quầy bar ấm cúng cho buổi tối thư thả sau một ngày dài.</p>
        </article>
      </div>
    </div>
  </section>

  <!-- ============ DỊCH VỤ & BẢNG GIÁ ============ -->
  <section v-if="services.length" class="vt-section vt-section--tight">
    <div class="vt-container" style="display: flex; flex-wrap: wrap; gap: 64px">
      <div class="vt-stack" style="flex: 1 1 340px; gap: 18px">
        <span class="vt-eyebrow">Dịch vụ</span>
        <h2 class="vt-title" style="font-size: clamp(30px, 3.2vw, 44px)">Tiện ích trong thời gian lưu trú</h2>
        <p class="vt-muted" style="margin: 0; font-size: 15px; max-width: 380px">Gọi lễ tân bất cứ lúc nào. Chi phí được cộng vào hóa đơn khi trả phòng, giá niêm yết rõ ràng.</p>
      </div>
      <dl class="price-list">
        <div v-for="s in services" :key="s.id">
          <dt>{{ s.name }}</dt>
          <dd>{{ formatVnd(s.price) }}</dd>
        </div>
      </dl>
    </div>
  </section>

  <!-- ============ THƯ VIỆN ẢNH ============ -->
  <section id="gallery" class="vt-section vt-ivory">
    <div class="vt-container vt-stack" style="gap: 48px">
      <div class="vt-section-head">
        <div>
          <span class="vt-eyebrow">Thư viện ảnh</span>
          <h2 class="vt-title">Khung cảnh {{ hotel.shortName }}</h2>
        </div>
        <span class="vt-muted" style="font-size: 14px">Bấm vào ảnh để xem cỡ lớn</span>
      </div>
      <div class="gallery">
        <button v-for="p in gallery" :key="p.src" type="button" class="vt-zoom gallery__item" :class="p.span" :aria-label="`Xem ảnh: ${p.alt}`" @click="openPhoto(p)">
          <img :src="p.src" :alt="p.alt" loading="lazy">
        </button>
      </div>
    </div>
    <dialog ref="lightbox" class="lightbox" aria-label="Xem ảnh" @click.self="closePhoto">
      <figure v-if="viewing" style="margin: 0">
        <img :src="viewing.src" :alt="viewing.alt">
        <figcaption>{{ viewing.alt }}</figcaption>
      </figure>
      <button type="button" class="vt-icon-btn lightbox__close" aria-label="Đóng ảnh" @click="closePhoto">✕</button>
    </dialog>
  </section>

  <!-- ============ ĐÁNH GIÁ (chỉ hiện khi có đánh giá thật trong hotel.js) ============ -->
  <section v-if="hotel.testimonials.length" class="vt-section">
    <figure class="vt-container vt-stack" style="max-width: 860px; align-items: center; text-align: center; gap: 28px; margin: 0 auto">
      <span class="vt-eyebrow">Khách nói về chúng tôi</span>
      <blockquote class="vt-display" style="margin: 0; font-style: italic; font-size: clamp(24px, 2.6vw, 34px); line-height: 1.35">“{{ hotel.testimonials[0].quote }}”</blockquote>
      <figcaption class="vt-stack" style="gap: 4px; font-size: 13px">
        <span style="letter-spacing: 0.1em; text-transform: uppercase">{{ hotel.testimonials[0].author }}</span>
        <span class="vt-muted">{{ hotel.testimonials[0].detail }}</span>
      </figcaption>
    </figure>
  </section>

  <!-- ============ HỎI ĐÁP + LIÊN HỆ ============ -->
  <section id="contact" class="vt-section vt-ivory">
    <div class="vt-container" style="display: flex; flex-wrap: wrap; gap: 80px">
      <div class="vt-stack" style="flex: 1 1 420px; gap: 16px">
        <span class="vt-eyebrow">Hỏi đáp</span>
        <h2 class="vt-title" style="font-size: clamp(30px, 3.2vw, 44px); margin-bottom: 16px">Câu hỏi thường gặp</h2>
        <details v-for="(f, i) in faqs" :key="f.q" class="faq" :open="i === 0">
          <summary>{{ f.q }}<span class="faq__plus" aria-hidden="true">+</span></summary>
          <p>{{ f.a }}</p>
        </details>
      </div>

      <form class="contact-form" aria-labelledby="contact-title" @submit.prevent="sendContact">
        <div class="vt-stack" style="gap: 10px">
          <span class="vt-eyebrow">Liên hệ</span>
          <h2 id="contact-title" class="vt-display" style="font-size: 32px; line-height: 1.1">Gửi lời nhắn cho chúng tôi</h2>
        </div>
        <div v-if="contactState.sent" class="vt-alert vt-alert--success">Cảm ơn bạn! Lễ tân sẽ phản hồi sớm qua email hoặc điện thoại.</div>
        <div v-if="contactState.error" class="vt-alert vt-alert--error">{{ contactState.error }}</div>
        <label class="vt-field">Họ và tên<input v-model.trim="contact.fullName" required maxlength="100" autocomplete="name" placeholder="Nguyễn Văn A"></label>
        <div style="display: flex; flex-wrap: wrap; gap: 26px">
          <label class="vt-field" style="flex: 1 1 200px">Email<input v-model.trim="contact.email" type="email" required maxlength="100" autocomplete="email" placeholder="ban@email.com"></label>
          <label class="vt-field" style="flex: 1 1 200px">Số điện thoại (không bắt buộc)<input v-model.trim="contact.phone" type="tel" autocomplete="tel" placeholder="0912 345 678"></label>
        </div>
        <label class="vt-field">Lời nhắn<textarea v-model.trim="contact.message" rows="4" required maxlength="2000" placeholder="Bạn cần chúng tôi hỗ trợ điều gì?"></textarea></label>
        <button type="submit" class="vt-btn vt-btn--dark" style="align-self: flex-start" :disabled="contactState.sending">{{ contactState.sending ? 'Đang gửi...' : 'Gửi lời nhắn' }}</button>
      </form>
    </div>
  </section>
</template>

<style scoped>
.hero { position: relative; min-height: 860px; display: flex; flex-direction: column; overflow: hidden; }
.hero__bg { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; }
.hero__shade { position: absolute; inset: 0; background: linear-gradient(180deg, rgba(30, 11, 2, .75) 0%, rgba(30, 11, 2, .55) 45%, rgba(30, 11, 2, .94) 100%); }
.hero__content { position: relative; flex: 1; display: flex; flex-direction: column; justify-content: center; align-items: center; text-align: center; gap: 22px; padding: 180px 5vw 220px; }
.hero__title { font-size: clamp(40px, 5.2vw, 76px); line-height: 1.04; color: #F6EFE4; max-width: 980px; }
.hero__lead { margin: 0; max-width: 560px; font-size: 17px; color: #E6D7BD; }
.hero__bar { position: absolute; left: 5vw; right: 5vw; bottom: 48px; max-width: 1180px; margin: 0 auto; }

.intro { display: flex; flex-wrap: wrap; gap: 80px; align-items: center; }
.intro__photos { flex: 1 1 440px; position: relative; min-height: 560px; }
.intro__photo-a { position: absolute; left: 0; top: 0; width: 72%; height: 440px; }
.intro__photo-b { position: absolute; right: 0; bottom: 0; width: 46%; height: 330px; outline: 12px solid var(--bg); }
.stats { margin: 8px 0 0; padding-top: 28px; border-top: 1px solid var(--line); display: flex; flex-wrap: wrap; gap: 48px; }
.stats div { display: flex; flex-direction: column-reverse; }
.stats dt { font-size: 12px; letter-spacing: 0.1em; text-transform: uppercase; color: var(--muted); margin-top: 8px; }
.stats dd { margin: 0; font-family: var(--serif); font-size: 44px; line-height: 1; font-weight: 500; color: var(--ink); }

.room-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(250px, 1fr)); gap: 28px; }
.experience-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 32px; }
.experience-offset { padding-top: 64px; }

.price-list { flex: 2 1 520px; margin: 0; display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); column-gap: 56px; }
.price-list div { display: flex; justify-content: space-between; gap: 16px; padding: 22px 0; border-bottom: 1px solid var(--line); }
.price-list dt { font-family: var(--serif); font-size: 20px; color: var(--ink); }
.price-list dd { margin: 0; align-self: center; }

.gallery { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); grid-auto-rows: 220px; gap: 16px; }
.gallery__item { padding: 0; border: 0; cursor: zoom-in; background: none; }
.gallery__item.wide-tall { grid-column: span 2; grid-row: span 2; }
.gallery__item.tall { grid-row: span 2; }
.gallery__item.wide { grid-column: span 2; }
.lightbox { padding: 0; border: 0; background: transparent; max-width: min(1100px, 92vw); max-height: 90vh; overflow: visible; }
.lightbox::backdrop { background: rgba(20, 8, 2, .88); }
.lightbox img { max-width: 100%; max-height: 80vh; object-fit: contain; }
.lightbox figcaption { color: #DCC69C; text-align: center; padding-top: 12px; font-size: 14px; letter-spacing: 0.1em; }
.lightbox__close { position: absolute; top: -48px; right: -8px; color: #DCC69C; font-size: 20px; }

.faq { border-top: 1px solid var(--line); padding: 22px 0; }
.faq:last-of-type { border-bottom: 1px solid var(--line); }
.faq summary { list-style: none; cursor: pointer; display: flex; justify-content: space-between; gap: 16px; font-family: var(--serif); font-size: 20px; font-weight: 500; color: var(--ink); }
.faq summary::-webkit-details-marker { display: none; }
.faq__plus { font-family: var(--sans); font-weight: 300; color: var(--eyebrow); transition: transform .25s ease; }
.faq[open] .faq__plus { transform: rotate(45deg); }
.faq p { margin: 12px 0 0; font-size: 15px; color: var(--muted); }
.contact-form { flex: 1 1 420px; display: flex; flex-direction: column; gap: 26px; padding: 48px; border: 1px solid var(--line); }

@media (max-width: 900px) {
  .hero { min-height: 0; }
  .hero__content { padding: 150px 6vw 48px; }
  .hero__bar { position: relative; left: auto; right: auto; bottom: auto; padding: 0 6vw 48px; }
  .intro__photos { min-height: 420px; }
  .intro__photo-a { height: 320px; }
  .intro__photo-b { height: 230px; }
  .experience-offset { padding-top: 0; }
  .gallery { grid-template-columns: repeat(2, minmax(0, 1fr)); grid-auto-rows: 160px; }
  .contact-form { padding: 28px; }
}
@media (prefers-reduced-motion: reduce) { .faq__plus { transition: none; } }
</style>
