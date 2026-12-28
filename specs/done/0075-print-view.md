# Spec 0075 — Borçlanma ekranı için yazdırma görünümü (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0075-plan.md`
- Self-critique: done
- Source: Kullanıcı isteği (Nilay Cezik, 2026-12-28): "küçükleri önce başlat"; önerilen küçük özelliklerden B, yazdırma görünümü.
- Supersedes: yok
- Depends on: yok (`main` 0d9255b)
- Sensitive area: yok

## Intent
Borçlanma ekranındaki hesap sonucunu (ödeme planı, yıllık özet, karşılaştırma, yaşlandırma, ek ödemeli plan) kâğıda ya da PDF'e almak için bir "Yazdır" düğmesi ve yazıcı stili eklenir. Yazdırmada menü, üst çubuk, form girişleri, düğmeler ve kaydırma ipuçları basılmaz; sonuçlar beyaz zeminde, koyu metinle ve sayfaya sığacak biçimde çıkar. Yalnızca sunum değişir: hesaplar, API ve metinlerin anlamı aynı.

## Changed behavior
- [x] CB-1 — Sonuç kartının başlık satırında, yalnızca bir hesap sonucu gösterilirken, "Yazdır" düğmesi vardır; tıklanınca `window.print()` bir kez çağrılır. Sonuç yokken (hesaplanmadı ya da form değişti) düğme yoktur.
- [x] CB-2 — Yazdırmada basılmaması gereken her öğe `print:hidden` taşır: yan menü, üst çubuk ve çıkış hatası, aurora zemini, Borçlanma formu, her CSV düğmesi, yöntem karşılaştırma düğmesi, yaşlandırma ve ek ödeme formları, kaydırma ipuçları, "Yazdır" düğmesinin kendisi, kartların dekoratif üst çizgisi.
- [x] CB-3 — Yazdırmada okunurluk: sayfa başlığı ile özet kutuları (gradyan zemin, beyaz yazı) yazdırmada gradyansız beyaz zemin ve `slate-900` yazı alır (`print:bg-none print:text-slate-900`); arka plan grafikleri yazdırılmasa da metin kaybolmaz. Kartlar yazdırmada gölgesiz, bulanıksız, `overflow-visible`. "varsayıma dayalı projeksiyon" ibaresi (BR-8) yazdırmada da görünür (en az `slate-700`).
- [x] CB-4 — Yazdırmada tablolar sayfaya sığar ve bölünür: kaydırma kutuları `print:overflow-visible print:max-h-none`, satırlar `print:break-inside-avoid`, başlık satırı her sayfada tekrarlanır (`thead` tarayıcıda `table-header-group`). Yazdırma yerleşimi gerçek tarayıcıda (Playwright `emulateMedia({ media: 'print' })`) ölçülür: hiçbir öğe sayfa genişliğini aşmaz, gizlenecek öğelerin hesaplanmış `display` değeri `none`dır.
- [x] CB-5 — Hesap sonucu olmayan yöntem karşılaştırma, yaşlandırma ve ek ödeme bölümleri (boş giriş formu kâğıda çıkmasın diye) yazdırmada gizlenir (`print:hidden`); sonuç gösterilirken bu bölümler ve tabloları yazdırmada görünür. (Review round 1 M-1: bu davranış koddaydı ama spec'te yazılı ve testle korunmuş değildi; spec'e ve teste eklendi.)

## Preserved behavior
- [x] PB-1 — Ekran (screen) görünümü değişmez: `print:` değişkenleri yalnızca yazdırma ortamında etkilidir; mevcut testlerin hiçbir assert'i değişmez, silinmez ya da atlanmaz (değişmesi gereken bir test çıkarsa DURULUR ve kullanıcıya sorulur).
- [x] PB-2 — Hesaplar, API, para biçimlendirme ve metin içerikleri değişmez; ön yüz finansal hesap yapmaz. Tarafsızlık (spec 0002) ve BR-8 ibaresi durur. Stil kuralları: metin >= slate-700, satır içi `<style>` yok (CSP `style-src` tanımsız), yalnızca Tailwind `print:` yardımcıları ve `index.css` içinde `@page` kuralı.

## Out of scope
- Basılacak sayfaya girdi özeti (anapara, oran, vade) eklemek, sayfa üst/alt bilgisi, PDF üretimi (tarayıcı yazdırma iletişim kutusu kullanılır), Simülasyon ve Karşılaştırma sayfalarının yazdırma görünümü, CSV düğmelerinin değişikliği (spec 0074).

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
