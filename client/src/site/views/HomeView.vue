<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import api from '../../api'
import { formatVnd } from '../../format'
import { hotel } from '../hotel'
import { notify } from '../notice'
import { introReady, reducedMotion, vParallax, vReveal } from '../motion'
import BookingBar from '../BookingBar.vue'
import CountUp from '../CountUp.vue'
import RoomPhoto from '../RoomPhoto.vue'

const router = useRouter()

// ---------- Hero: tiêu đề hiện từng chữ, ảnh nền trôi chậm và nội dung mờ dần khi cuộn ----------
const titleWords = ['Nơi', 'sự', 'tinh', 'tế', 'bắt', 'đầu']
const goldWords = ['từ', 'ngưỡng', 'cửa']
const heroMedia = ref()
const heroContent = ref()
let heroTicking = false
function heroScroll() {
  if (heroTicking) return
  heroTicking = true
  requestAnimationFrame(() => {
    heroTicking = false
    const y = window.scrollY
    if (y > window.innerHeight * 1.2) return
    if (heroMedia.value) heroMedia.value.style.translate = `0 ${(y * 0.35).toFixed(1)}px`
    if (heroContent.value) {
      heroContent.value.style.translate = `0 ${(y * 0.18).toFixed(1)}px`
      heroContent.value.style.opacity = Math.max(0, 1 - y / 520).toFixed(3)
    }
  })
}
onMounted(() => {
  if (reducedMotion) return
  window.addEventListener('scroll', heroScroll, { passive: true })
  heroScroll()
})
onBeforeUnmount(() => window.removeEventListener('scroll', heroScroll))

// Dải chữ chạy ngang giữa các mục.
const marquee = ['Tinh tế', 'Riêng tư', 'Tận tâm', 'Ấm cúng', 'Đẳng cấp', 'Bình yên']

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
const viewingIndex = ref(-1)
const viewing = computed(() => gallery[viewingIndex.value] ?? null)
function openPhoto(index) {
  viewingIndex.value = index
  lightbox.value?.showModal()
}
const closePhoto = () => lightbox.value?.close()
const stepPhoto = (delta) => (viewingIndex.value = (viewingIndex.value + delta + gallery.length) % gallery.length)
function lightboxKey(e) {
  if (e.key === 'ArrowRight') stepPhoto(1)
  else if (e.key === 'ArrowLeft') stepPhoto(-1)
}
const pad2 = (n) => String(n).padStart(2, '0')

// ---------- Trải nghiệm ----------
const experiences = [
  { image: '/images/dining.jpg', alt: 'Ẩm thực tại khách sạn', tag: 'Ẩm thực', title: 'Đồ ăn ngon nhất', text: 'Thực đơn đa dạng với các món ăn truyền thống và hiện đại, được chế biến bởi đầu bếp chuyên nghiệp.' },
  { image: '/images/pool.jpg', alt: 'Hồ bơi', tag: 'Thư giãn', title: 'Tiệc bể bơi', text: 'Không gian tiệc bể bơi sang trọng, lý tưởng cho các sự kiện đặc biệt và buổi tiệc ngoài trời.' },
  { image: '/images/bar.jpg', alt: 'Quầy bar', tag: 'Thức uống', title: 'Thức ăn & đồ uống', text: 'Quầy bar ấm cúng cho buổi tối thư thả sau một ngày dài.' }
]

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
    notify('Cảm ơn bạn! Lễ tân sẽ phản hồi sớm qua email hoặc điện thoại.', { title: 'Đã gửi lời nhắn' })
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
  <div class="home">
    <!-- ============ HERO ============ -->
    <section class="hero" :class="{ 'is-ready': introReady }" aria-label="Giới thiệu khách sạn">
      <div ref="heroMedia" class="hero__media">
        <img src="/images/facade-night.webp" alt="" class="hero__bg" fetchpriority="high">
      </div>
      <div class="hero__shade" aria-hidden="true"></div>
      <div class="hero__vignette" aria-hidden="true"></div>
      <div ref="heroContent" class="hero__content">
        <span class="vt-eyebrow vt-eyebrow--center hero__eyebrow">{{ hotel.city }}</span>
        <h1 class="vt-display hero__title">
          <span v-for="(w, i) in titleWords" :key="w" class="hw"><span class="hw__in" :style="{ '--i': i }">{{ w }}</span></span>
          <br class="hero__break">
          <span v-for="(w, i) in goldWords" :key="w" class="hw"><span class="hw__in vt-gold" :style="{ '--i': i + titleWords.length }">{{ w }}</span></span>
        </h1>
        <p class="hero__lead">Phòng nghỉ ấm cúng, ẩm thực tinh tế và đội ngũ tận tâm. Chọn ngày, chọn hạng phòng, xác nhận ngay.</p>
        <span class="hero__cue" aria-hidden="true"><i></i></span>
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
          <span v-reveal="{ variant: 'fade', delay: 500 }" class="intro__frame" aria-hidden="true"></span>
          <div v-reveal="'mask'" class="vt-zoom intro__photo-a"><img v-parallax="0.08" src="/images/lobby.jpg" alt="Sảnh khách sạn"></div>
          <div v-reveal="{ variant: 'mask', delay: 250 }" class="vt-zoom intro__photo-b"><img v-parallax="0.14" src="/images/reception-staff.jpg" alt="Nhân viên lễ tân"></div>
        </div>
        <div class="vt-stack" style="flex: 1 1 400px; gap: 28px">
          <span v-reveal="'up'" class="vt-eyebrow vt-eyebrow--line">Chào mừng</span>
          <h2 v-reveal="{ delay: 100 }" class="vt-title">Một nơi nghỉ chân <em>được chăm chút</em> trong từng chi tiết</h2>
          <p v-reveal="{ delay: 200 }" class="vt-lead" style="max-width: 520px">Đội ngũ nhân viên chuyên nghiệp, thân thiện và nhiệt tình phục vụ khách hàng. Thực đơn đa dạng với các món ăn truyền thống và hiện đại, được chế biến bởi đầu bếp chuyên nghiệp.</p>
          <dl v-reveal="{ delay: 300 }" class="stats">
            <div v-if="totalRooms"><dt>Phòng nghỉ</dt><dd><CountUp :value="totalRooms" /></dd></div>
            <div v-if="roomTypes.length"><dt>Hạng phòng</dt><dd><CountUp :value="roomTypes.length" /></dd></div>
            <div><dt>Đặt cọc khi đặt online</dt><dd>0₫</dd></div>
          </dl>
        </div>
      </div>
    </section>

    <!-- ============ DẢI CHỮ CHẠY ============ -->
    <div class="marquee" aria-hidden="true">
      <div class="marquee__track">
        <template v-for="n in 2" :key="n">
          <span v-for="(word, i) in marquee" :key="`${n}-${word}`" class="marquee__item" :class="{ 'is-outline': i % 2 === 1 }">{{ word }}<i class="marquee__gem"></i></span>
        </template>
      </div>
    </div>

    <!-- ============ PHÒNG NGHỈ ============ -->
    <section id="rooms" class="vt-section">
      <div class="vt-container vt-stack" style="gap: 64px">
        <div class="vt-section-head">
          <div>
            <span v-reveal="'up'" class="vt-eyebrow vt-eyebrow--line">Phòng nghỉ</span>
            <h2 v-reveal="{ delay: 100 }" class="vt-title">
              <template v-if="roomTypes.length">{{ roomTypes.length }} hạng phòng, <em>một chuẩn mực</em></template>
              <template v-else>Phòng nghỉ</template>
            </h2>
          </div>
          <RouterLink v-reveal="{ delay: 200 }" to="/book" class="vt-link vt-link--caps vt-link--accent">Xem phòng trống theo ngày <span class="vt-arrow">→</span></RouterLink>
        </div>
        <div class="room-grid">
          <article v-for="(t, i) in roomTypes" :key="t.id" v-reveal="{ delay: i * 120 }" class="room">
            <RouterLink :to="{ path: '/book', query: { roomTypeId: t.id, guests: Math.min(2, t.capacity) } }" class="vt-zoom room__media" data-cursor="Đặt phòng" :aria-label="`Đặt phòng ${t.name}`">
              <RoomPhoto :name="t.name" position="60% 50%" />
              <span class="room__shade" aria-hidden="true"></span>
              <span class="room__index" aria-hidden="true">{{ pad2(i + 1) }}</span>
              <span class="room__frame" aria-hidden="true"></span>
              <span class="room__price" aria-hidden="true">Từ {{ formatVnd(t.pricePerNight) }}</span>
            </RouterLink>
            <div class="room__head">
              <h3 class="vt-display room__name">{{ t.name }}</h3>
              <span class="vt-small-caps" style="color: var(--muted)">{{ t.capacity }} khách</span>
            </div>
            <p class="vt-muted" style="margin: 0; font-size: 15px; min-height: 48px">{{ t.description || 'Phòng tiện nghi, sạch sẽ.' }}</p>
            <div class="room__foot">
              <span style="font-size: 14px"><strong class="room__amount">{{ formatVnd(t.pricePerNight) }}</strong> / đêm</span>
              <RouterLink :to="{ path: '/book', query: { roomTypeId: t.id, guests: Math.min(2, t.capacity) } }" class="vt-link vt-link--caps vt-link--accent">Đặt phòng</RouterLink>
            </div>
          </article>
        </div>
      </div>
    </section>

    <!-- ============ TRẢI NGHIỆM ============ -->
    <section id="experience" class="vt-section vt-ivory">
      <div class="vt-container vt-stack" style="gap: 72px">
        <div class="vt-stack" style="align-items: center; text-align: center; gap: 22px">
          <span v-reveal="'up'" class="vt-ornament"><i></i></span>
          <span v-reveal="{ delay: 80 }" class="vt-eyebrow">Trải nghiệm</span>
          <h2 v-reveal="{ delay: 160 }" class="vt-title" style="max-width: 820px">Hơn cả một chỗ ngủ: <em>những khoảnh khắc đáng nhớ</em></h2>
        </div>
        <div class="experience-grid">
          <article v-for="(x, i) in experiences" :key="x.title" class="vt-stack experience" :class="{ 'experience-offset': i === 1 }">
            <div v-reveal="{ variant: 'mask', delay: i * 180 }" class="vt-zoom" style="aspect-ratio: 4 / 5"><img v-parallax="0.06" :src="x.image" :alt="x.alt" loading="lazy"></div>
            <div v-reveal="{ delay: 200 + i * 180 }" class="vt-stack experience__text">
              <span class="experience__num" aria-hidden="true">{{ pad2(i + 1) }}</span>
              <span class="vt-eyebrow">{{ x.tag }}</span>
              <h3 class="vt-display" style="font-size: 28px; font-weight: 400">{{ x.title }}</h3>
              <p class="vt-muted" style="margin: 0; font-size: 15px">{{ x.text }}</p>
            </div>
          </article>
        </div>
      </div>
    </section>

    <!-- ============ DỊCH VỤ & BẢNG GIÁ ============ -->
    <section v-if="services.length" class="vt-section vt-section--tight">
      <div class="vt-container" style="display: flex; flex-wrap: wrap; gap: 72px">
        <div class="vt-stack" style="flex: 1 1 340px; gap: 22px">
          <span v-reveal="'up'" class="vt-eyebrow vt-eyebrow--line">Dịch vụ</span>
          <h2 v-reveal="{ delay: 100 }" class="vt-title" style="font-size: clamp(32px, 3.4vw, 48px)">Tiện ích trong <em>thời gian lưu trú</em></h2>
          <p v-reveal="{ delay: 200 }" class="vt-muted" style="margin: 0; font-size: 15px; max-width: 380px">Gọi lễ tân bất cứ lúc nào. Chi phí được cộng vào hóa đơn khi trả phòng, giá niêm yết rõ ràng.</p>
        </div>
        <dl class="price-list">
          <div v-for="(s, i) in services" :key="s.id" v-reveal="{ delay: i * 70 }">
            <dt>{{ s.name }}</dt>
            <span class="price-list__dots" aria-hidden="true"></span>
            <dd>{{ formatVnd(s.price) }}</dd>
          </div>
        </dl>
      </div>
    </section>

    <!-- ============ THƯ VIỆN ẢNH ============ -->
    <section id="gallery" class="vt-section vt-ivory">
      <div class="vt-container vt-stack" style="gap: 56px">
        <div class="vt-section-head">
          <div>
            <span v-reveal="'up'" class="vt-eyebrow vt-eyebrow--line">Thư viện ảnh</span>
            <h2 v-reveal="{ delay: 100 }" class="vt-title">Khung cảnh <em>{{ hotel.shortName }}</em></h2>
          </div>
        </div>
        <div class="gallery">
          <button v-for="(p, i) in gallery" :key="p.src" v-reveal="{ variant: 'mask', delay: (i % 4) * 110 }" type="button" class="vt-zoom gallery__item" :class="p.span" data-cursor="Xem" :aria-label="`Xem ảnh: ${p.alt}`" @click="openPhoto(i)">
            <img :src="p.src" :alt="p.alt" loading="lazy">
            <span class="gallery__caption" aria-hidden="true"><em>{{ p.alt }}</em><span>{{ pad2(i + 1) }}</span></span>
          </button>
        </div>
      </div>
      <dialog ref="lightbox" class="lightbox" aria-label="Xem ảnh" @click.self="closePhoto" @keydown="lightboxKey">
        <figure v-if="viewing" style="margin: 0">
          <Transition name="lightbox-swap" mode="out-in">
            <img :key="viewing.src" :src="viewing.src" :alt="viewing.alt">
          </Transition>
          <figcaption><em>{{ viewing.alt }}</em><span>{{ pad2(viewingIndex + 1) }} / {{ pad2(gallery.length) }}</span></figcaption>
        </figure>
        <button type="button" class="lightbox__nav lightbox__nav--prev" aria-label="Ảnh trước" @click="stepPhoto(-1)">
          <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.2"><path d="M15 5l-7 7 7 7" /></svg>
        </button>
        <button type="button" class="lightbox__nav lightbox__nav--next" aria-label="Ảnh sau" @click="stepPhoto(1)">
          <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.2"><path d="M9 5l7 7-7 7" /></svg>
        </button>
        <button type="button" class="vt-icon-btn lightbox__close" aria-label="Đóng ảnh" @click="closePhoto">
          <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.2"><path d="M5 5l14 14M19 5L5 19" /></svg>
        </button>
      </dialog>
    </section>

    <!-- ============ ĐÁNH GIÁ (chỉ hiện khi có đánh giá thật trong hotel.js) ============ -->
    <section v-if="hotel.testimonials.length" class="vt-section">
      <figure v-reveal="'up'" class="vt-container vt-stack" style="max-width: 880px; align-items: center; text-align: center; gap: 30px; margin: 0 auto">
        <span class="quote-mark" aria-hidden="true">“</span>
        <span class="vt-eyebrow">Khách nói về chúng tôi</span>
        <blockquote class="vt-display" style="margin: 0; font-style: italic; font-weight: 300; font-size: clamp(26px, 2.8vw, 38px); line-height: 1.35">{{ hotel.testimonials[0].quote }}</blockquote>
        <span class="vt-ornament"><i></i></span>
        <figcaption class="vt-stack" style="gap: 4px; font-size: 13px">
          <span style="letter-spacing: 0.2em; text-transform: uppercase">{{ hotel.testimonials[0].author }}</span>
          <span class="vt-muted">{{ hotel.testimonials[0].detail }}</span>
        </figcaption>
      </figure>
    </section>

    <!-- ============ HỎI ĐÁP + LIÊN HỆ ============ -->
    <section id="contact" class="vt-section vt-ivory">
      <div class="vt-container" style="display: flex; flex-wrap: wrap; gap: 88px">
        <div class="vt-stack" style="flex: 1 1 420px; gap: 18px">
          <span v-reveal="'up'" class="vt-eyebrow vt-eyebrow--line">Hỏi đáp</span>
          <h2 v-reveal="{ delay: 100 }" class="vt-title" style="font-size: clamp(32px, 3.4vw, 48px); margin-bottom: 20px">Câu hỏi <em>thường gặp</em></h2>
          <details v-for="(f, i) in faqs" :key="f.q" v-reveal="{ delay: 150 + i * 70 }" class="faq" :open="i === 0">
            <summary>{{ f.q }}<span class="faq__plus" aria-hidden="true"></span></summary>
            <p>{{ f.a }}</p>
          </details>
        </div>

        <form v-reveal="{ variant: 'up', delay: 200 }" class="contact-form" aria-labelledby="contact-title" @submit.prevent="sendContact">
          <div class="vt-stack" style="gap: 12px">
            <span class="vt-eyebrow">Liên hệ</span>
            <h2 id="contact-title" class="vt-display" style="font-size: 36px; font-weight: 300; line-height: 1.1">Gửi lời nhắn <em class="vt-gold">cho chúng tôi</em></h2>
          </div>
          <div v-if="contactState.sent" class="vt-alert vt-alert--success">Cảm ơn bạn! Lễ tân sẽ phản hồi sớm qua email hoặc điện thoại.</div>
          <div v-if="contactState.error" class="vt-alert vt-alert--error">{{ contactState.error }}</div>
          <label class="vt-field">Họ và tên<input v-model.trim="contact.fullName" required maxlength="100" autocomplete="name" placeholder="Nguyễn Văn A"></label>
          <div style="display: flex; flex-wrap: wrap; gap: 26px">
            <label class="vt-field" style="flex: 1 1 200px">Email<input v-model.trim="contact.email" type="email" required maxlength="100" autocomplete="email" placeholder="ban@email.com"></label>
            <label class="vt-field" style="flex: 1 1 200px">Số điện thoại (không bắt buộc)<input v-model.trim="contact.phone" type="tel" autocomplete="tel" placeholder="0912 345 678"></label>
          </div>
          <label class="vt-field">Lời nhắn<textarea v-model.trim="contact.message" rows="4" required maxlength="2000" placeholder="Bạn cần chúng tôi hỗ trợ điều gì?"></textarea></label>
          <button type="submit" class="vt-btn vt-btn--dark" style="align-self: flex-start" :disabled="contactState.sending">{{ contactState.sending ? 'Đang gửi...' : 'Gửi lời nhắn' }} <span class="vt-arrow" aria-hidden="true">→</span></button>
        </form>
      </div>
    </section>
  </div>
</template>

<style scoped>
/* ---------- Hero ---------- */
.hero { position: relative; min-height: max(760px, 100vh); display: flex; flex-direction: column; overflow: hidden; background: #1E0B02; }
.hero__media { position: absolute; inset: 0; will-change: translate; }
.hero__bg { width: 100%; height: 100%; object-fit: cover; scale: 1.18; filter: brightness(.7) saturate(.9); }
.is-ready .hero__bg { animation: hero-kenburns 3.2s var(--ease-lux) forwards; }
@keyframes hero-kenburns { from { scale: 1.18; filter: brightness(.6) saturate(.9); } to { scale: 1.02; filter: brightness(.82) saturate(.95); } }
.hero__shade { position: absolute; inset: 0; background: linear-gradient(180deg, rgba(30, 11, 2, .8) 0%, rgba(30, 11, 2, .5) 40%, rgba(30, 11, 2, .6) 62%, rgba(30, 11, 2, .96) 100%); }
/* Quầng tối mềm ngay sau khối chữ để tiêu đề nổi trên mặt tiền sáng đèn, rồi tối dần ra viền. */
.hero__vignette {
  position: absolute; inset: 0; pointer-events: none;
  background:
    radial-gradient(ellipse 48% 34% at 50% 44%, rgba(20, 8, 2, .55) 0%, rgba(20, 8, 2, .25) 60%, transparent 100%),
    radial-gradient(ellipse 75% 65% at 50% 45%, transparent 40%, rgba(20, 8, 2, .6) 100%);
}
.hero__content { position: relative; flex: 1; display: flex; flex-direction: column; justify-content: center; align-items: center; text-align: center; gap: 28px; padding: 170px 5vw 240px; will-change: opacity, translate; }
.hero__eyebrow { color: #E6CC94; opacity: 0; text-shadow: 0 1px 12px rgba(0, 0, 0, .6); }
.is-ready .hero__eyebrow { animation: hero-fade 1.4s var(--ease-lux) .3s forwards; }
/* Bóng đổ bằng filter (không dùng text-shadow vì chữ vàng tô bằng background-clip sẽ bị bóng đè lên). */
.hero__title { font-size: clamp(44px, 6.4vw, 96px); font-weight: 300; line-height: 1.02; letter-spacing: -0.02em; color: #FBF6EE; max-width: 1100px; filter: drop-shadow(0 2px 2px rgba(10, 4, 1, .45)) drop-shadow(0 8px 30px rgba(10, 4, 1, .55)); }
/* Vàng trên ảnh dùng dải sáng hơn bản thường để không chìm vào tường vàng của mặt tiền. */
.hero .vt-gold { background-image: linear-gradient(100deg, #E2C285 0%, #FFF1CF 28%, #EED6A2 48%, #FFF6DC 62%, #E2C285 82%, #E2C285 100%); }
/* Mỗi chữ trượt lên từ sau một khe hẹp. Khe chừa thêm chỗ cho dấu tiếng Việt phía trên và chân chữ phía dưới. */
.hw { display: inline-block; overflow: hidden; padding: .14em .04em .12em; margin: -.14em 0 -.12em; vertical-align: top; }
.hw__in { display: inline-block; translate: 0 115%; rotate: 4deg; transform-origin: left bottom; }
.is-ready .hw__in { animation: hero-word 1.3s var(--ease-lux) forwards; animation-delay: calc(.45s + var(--i) * .075s); }
.hw + .hw { margin-left: .22em; }
.hero__break + .hw { margin-left: 0; }
.hw__in.vt-gold { font-style: italic; animation: hero-word 1.3s var(--ease-lux) forwards, vt-sheen 9s linear infinite; animation-delay: calc(.45s + var(--i) * .075s), 0s; }
.hero:not(.is-ready) .hw__in.vt-gold { animation: none; }
@keyframes hero-word { to { translate: 0 0; rotate: 0deg; } }
.hero__lead { margin: 0; max-width: 560px; font-size: 18px; font-weight: 400; line-height: 1.75; color: #F6EFE4; opacity: 0; text-shadow: 0 1px 2px rgba(10, 4, 1, .6), 0 2px 18px rgba(10, 4, 1, .7); }
.is-ready .hero__lead { animation: hero-fade 1.4s var(--ease-lux) 1.25s forwards; }
@keyframes hero-fade { from { opacity: 0; translate: 0 20px; filter: blur(6px); } to { opacity: 1; translate: 0 0; filter: blur(0); } }
/* Gợi ý cuộn: giọt vàng chảy dọc một sợi chỉ mảnh. */
.hero__cue { position: relative; width: 1px; height: 56px; margin-top: 8px; background: rgba(220, 198, 156, .22); overflow: hidden; opacity: 0; }
.is-ready .hero__cue { animation: hero-fade 1s ease 1.8s forwards; }
.hero__cue i { position: absolute; left: 0; top: -40%; width: 1px; height: 40%; background: linear-gradient(180deg, transparent, #E6CC94); animation: cue 2.2s var(--ease-curtain) infinite; }
@keyframes cue { to { top: 110%; } }
.hero__bar { position: absolute; left: 5vw; right: 5vw; bottom: 48px; max-width: 1180px; margin: 0 auto; opacity: 0; translate: 0 40px; }
.is-ready .hero__bar { animation: hero-bar 1.4s var(--ease-lux) 1.4s forwards; }
@keyframes hero-bar { to { opacity: 1; translate: 0 0; } }

/* ---------- Giới thiệu ---------- */
.intro { display: flex; flex-wrap: wrap; gap: 96px; align-items: center; }
.intro__photos { flex: 1 1 440px; position: relative; min-height: 600px; }
.intro__frame { position: absolute; left: 28px; top: 28px; width: 72%; height: 460px; border: 1px solid rgba(122, 90, 36, .45); }
.intro__photo-a { position: absolute; left: 0; top: 0; width: 72%; height: 460px; box-shadow: 0 40px 80px -40px rgba(43, 17, 3, .5); }
.intro__photo-b { position: absolute; right: 0; bottom: 0; width: 46%; height: 340px; border: 12px solid var(--bg); box-shadow: 0 40px 80px -30px rgba(43, 17, 3, .45); }
.stats { margin: 12px 0 0; padding-top: 32px; border-top: 1px solid var(--line); display: flex; flex-wrap: wrap; gap: 56px; }
.stats div { display: flex; flex-direction: column-reverse; }
.stats dt { font-size: 11px; letter-spacing: 0.18em; text-transform: uppercase; color: var(--muted); margin-top: 10px; }
.stats dd { margin: 0; font-family: var(--serif); font-size: 56px; line-height: 1; font-weight: 300; color: var(--ink); }

/* ---------- Dải chữ chạy ---------- */
.marquee { overflow: hidden; background: #1E0B02; border-block: 1px solid rgba(201, 169, 110, .22); padding: 34px 0; }
.marquee__track { display: flex; width: max-content; animation: marquee 48s linear infinite; }
.marquee:hover .marquee__track { animation-play-state: paused; }
.marquee__item { display: inline-flex; align-items: center; gap: 56px; padding-right: 56px; font-family: var(--serif); font-style: italic; font-weight: 300; font-size: clamp(36px, 4.6vw, 68px); line-height: 1.15; color: #E6CC94; white-space: nowrap; }
.marquee__item.is-outline { color: transparent; -webkit-text-stroke: 1px rgba(201, 169, 110, .6); }
.marquee__gem { width: 10px; height: 10px; border: 1px solid #C9A96E; rotate: 45deg; flex: none; }
@keyframes marquee { to { translate: -50% 0; } }

/* ---------- Phòng nghỉ ---------- */
.room-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(250px, 1fr)); gap: 32px; }
.room { display: flex; flex-direction: column; gap: 18px; }
.room__media { display: block; aspect-ratio: 3 / 4; text-decoration: none; }
.room__media :deep(img), .room__media :deep(.vt-photo-placeholder) { position: absolute; inset: 0; width: 100%; height: 100%; }
.room__shade { position: absolute; inset: 0; background: linear-gradient(180deg, transparent 45%, rgba(20, 8, 2, .85) 100%); opacity: .55; transition: opacity .8s var(--ease-lux); }
.room__index { position: absolute; left: 24px; top: 20px; font-family: var(--serif); font-style: italic; font-weight: 300; font-size: 22px; color: #F4E6BF; letter-spacing: .04em; }
/* Khung vàng mảnh hiện vào từ mép khi rê chuột. */
.room__frame { position: absolute; inset: 14px; border: 1px solid rgba(230, 204, 148, .8); opacity: 0; scale: 1.06; transition: opacity .8s var(--ease-lux), scale .8s var(--ease-lux); pointer-events: none; }
.room__price {
  position: absolute; left: 28px; right: 28px; bottom: 26px;
  font-size: 11px; letter-spacing: .22em; text-transform: uppercase; color: #F4E6BF;
  opacity: 0; translate: 0 14px; transition: opacity .7s var(--ease-lux), translate .7s var(--ease-lux);
}
.room__media:hover .room__shade { opacity: 1; }
.room__media:hover .room__frame { opacity: 1; scale: 1; }
.room__media:hover .room__price { opacity: 1; translate: 0 0; }
.room__head { display: flex; justify-content: space-between; align-items: baseline; gap: 12px; }
.room__name { font-size: 28px; font-weight: 400; }
.room__foot { display: flex; justify-content: space-between; align-items: center; padding-top: 18px; border-top: 1px solid var(--line); }
.room__amount { font-family: var(--serif); font-weight: 400; font-size: 22px; color: var(--ink); }

/* ---------- Trải nghiệm ---------- */
.experience-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 40px; }
.experience { gap: 28px; }
.experience-offset { padding-top: 96px; }
.experience__text { position: relative; gap: 14px; }
.experience__num { position: absolute; right: 0; top: -14px; font-family: var(--serif); font-style: italic; font-weight: 300; font-size: 76px; line-height: 1; color: transparent; -webkit-text-stroke: 1px rgba(122, 90, 36, .4); }

/* ---------- Bảng giá dịch vụ: kiểu thực đơn, chấm dẫn từ tên tới giá ---------- */
.price-list { flex: 2 1 520px; margin: 0; display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); column-gap: 64px; }
.price-list div { display: flex; align-items: baseline; gap: 14px; padding: 24px 0; border-bottom: 1px solid var(--line); }
.price-list dt { font-family: var(--serif); font-size: 21px; font-weight: 400; color: var(--ink); }
.price-list__dots { flex: 1; min-width: 24px; border-bottom: 1px dotted rgba(201, 169, 110, .45); translate: 0 -5px; }
.price-list dd { margin: 0; font-family: var(--serif); font-style: italic; font-size: 19px; color: var(--accent); white-space: nowrap; }

/* ---------- Thư viện ảnh ---------- */
.gallery { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); grid-auto-rows: 230px; gap: 18px; }
.gallery__item { padding: 0; border: 0; cursor: zoom-in; background: none; }
.gallery__item.wide-tall { grid-column: span 2; grid-row: span 2; }
.gallery__item.tall { grid-row: span 2; }
.gallery__item.wide { grid-column: span 2; }
.gallery__caption {
  position: absolute; inset: 0; display: flex; justify-content: space-between; align-items: flex-end; padding: 22px 24px;
  background: linear-gradient(180deg, transparent 50%, rgba(20, 8, 2, .78) 100%);
  color: #F4E6BF; font-size: 11px; letter-spacing: .2em; text-transform: uppercase; text-align: left;
  opacity: 0; transition: opacity .7s var(--ease-lux);
}
.gallery__caption em { font-family: var(--serif); font-size: 22px; letter-spacing: 0; text-transform: none; font-weight: 300; translate: 0 10px; transition: translate .7s var(--ease-lux); }
.gallery__item:hover .gallery__caption, .gallery__item:focus-visible .gallery__caption { opacity: 1; }
.gallery__item:hover .gallery__caption em { translate: 0 0; }

.lightbox { padding: 0; border: 0; background: transparent; max-width: min(1180px, 88vw); max-height: 92vh; overflow: visible; color: #DCC69C; }
.lightbox[open] { animation: lightbox-in .7s var(--ease-lux); }
.lightbox::backdrop { background: rgba(16, 6, 1, .92); -webkit-backdrop-filter: blur(10px); backdrop-filter: blur(10px); animation: lightbox-fade .5s ease; }
@keyframes lightbox-in { from { opacity: 0; scale: .96; } }
@keyframes lightbox-fade { from { opacity: 0; } }
.lightbox img { max-width: 100%; max-height: 80vh; object-fit: contain; box-shadow: 0 50px 100px rgba(0, 0, 0, .6); }
.lightbox figcaption { display: flex; justify-content: space-between; gap: 24px; padding-top: 18px; font-size: 11px; letter-spacing: .24em; }
.lightbox figcaption em { font-family: var(--serif); font-size: 20px; letter-spacing: 0; font-weight: 300; color: #F1E4CB; }
.lightbox__close { position: absolute; top: -56px; right: -10px; color: #DCC69C; }
.lightbox__nav {
  position: absolute; top: 40%; width: 56px; height: 56px; display: flex; align-items: center; justify-content: center;
  border: 1px solid rgba(201, 169, 110, .45); border-radius: 50%; background: rgba(30, 11, 2, .4); color: #E6CC94; cursor: pointer;
  transition: background-color .4s ease, border-color .4s ease;
}
.lightbox__nav:hover { background: rgba(201, 169, 110, .18); border-color: #E6CC94; }
.lightbox__nav--prev { left: -84px; }
.lightbox__nav--next { right: -84px; }
.lightbox-swap-enter-active, .lightbox-swap-leave-active { transition: opacity .35s ease, scale .5s var(--ease-lux); }
.lightbox-swap-enter-from { opacity: 0; scale: .98; }
.lightbox-swap-leave-to { opacity: 0; }

/* ---------- Đánh giá ---------- */
.quote-mark { font-family: var(--serif); font-size: 140px; line-height: .6; height: 60px; color: var(--accent); opacity: .7; }

/* ---------- Hỏi đáp + liên hệ ---------- */
.faq { border-top: 1px solid var(--line); padding: 24px 0; }
.faq:last-of-type { border-bottom: 1px solid var(--line); }
.faq summary { list-style: none; cursor: pointer; display: flex; justify-content: space-between; align-items: center; gap: 16px; font-family: var(--serif); font-size: 21px; font-weight: 400; color: var(--ink); transition: color .3s ease; }
.faq summary:hover { color: var(--eyebrow); }
.faq summary::-webkit-details-marker { display: none; }
/* Dấu cộng vẽ bằng hai gạch mảnh, xoay thành dấu trừ khi mở. */
.faq__plus { position: relative; flex: none; width: 14px; height: 14px; }
.faq__plus::before, .faq__plus::after { content: ""; position: absolute; left: 0; right: 0; top: 50%; height: 1px; background: var(--eyebrow); transition: rotate .5s var(--ease-lux); }
.faq__plus::after { rotate: 90deg; }
.faq[open] .faq__plus::after { rotate: 0deg; }
.faq p { margin: 14px 0 0; font-size: 15px; line-height: 1.75; color: var(--muted); }
.faq[open] p { animation: faq-open .6s var(--ease-lux); }
@keyframes faq-open { from { opacity: 0; translate: 0 -6px; } }
.contact-form {
  position: relative; flex: 1 1 420px; display: flex; flex-direction: column; gap: 28px; padding: 56px;
  background: linear-gradient(180deg, #FBF7F0, #F3EADB); border: 1px solid var(--line);
  box-shadow: 0 50px 90px -50px rgba(43, 17, 3, .45);
}
.contact-form::before { content: ""; position: absolute; left: -1px; right: -1px; top: -1px; height: 2px; background: var(--gold-fill); }

@media (max-width: 1100px) {
  .lightbox__nav { top: auto; bottom: -76px; }
  .lightbox__nav--prev { left: calc(50% - 68px); }
  .lightbox__nav--next { right: calc(50% - 68px); }
}
@media (max-width: 900px) {
  .hero { min-height: 0; }
  .hero__content { padding: 150px 6vw 48px; }
  .hero__break { display: none; }
  .hero__break + .hw { margin-left: .22em; }
  .hero__bar { position: relative; left: auto; right: auto; bottom: auto; padding: 0 6vw 48px; }
  .intro { gap: 64px; }
  .intro__photos { min-height: 440px; }
  .intro__frame, .intro__photo-a { height: 330px; }
  .intro__photo-b { height: 240px; }
  .experience-offset { padding-top: 0; }
  .gallery { grid-template-columns: repeat(2, minmax(0, 1fr)); grid-auto-rows: 170px; }
  .gallery__caption { opacity: 1; padding: 14px; }
  .gallery__caption em { font-size: 16px; translate: 0 0; }
  .contact-form { padding: 32px; }
  .marquee { padding: 22px 0; }
}
@media (prefers-reduced-motion: reduce) {
  .hero__bg, .hw__in, .hero__eyebrow, .hero__lead, .hero__cue, .hero__bar { scale: 1; translate: none; rotate: none; opacity: 1; filter: none; }
}
</style>
