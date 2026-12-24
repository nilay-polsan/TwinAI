# Spec 0065 — Küçük düzeltmeler: tarihli gecikme faizi ipucu, 1440 px etiket hizası, telefonda üst çubuk (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0065-plan.md`
- Self-critique: done
- Source: Canlı doğrulama bulguları (2026-12-24, main) ve kullanıcı onayı (Nilay Cezik): bulgular için küçük düzeltme spec'leri açılması.
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
Canlı doğrulamanın üç küçük bulgusu: (1) tarih girilince yaşlandırma gün sayımı gerçek takvim günü ve gecikme faizi gün/30 ile hesaplanıyor (BR-14, BR-16) ama gecikme faizi ipucu hâlâ yalnızca "gecikmiş ay sayısıyla" diyor; (2) 1440 px genişlikte Finansal Simülasyon'un ilk alan etiketi ("Başlangıç sandık gelir büyüklüğü (TRY)") iki satıra kırılıp ilk kutuyu diğerlerinden aşağı itiyor; (3) telefonda kaydırınca üst çubuk (kullanıcı adı / Çıkış) formun üstüne biniyor.

## Changed behavior
- [ ] CB-1 — Gecikme faizi ipucu, tarih girildiğinde gün sayımının gerçek takvim günüyle (gün / 30) yapıldığını da söyler; tarih girilmediğinde mevcut ay-sayısı cümlesi kalır (ipucu, tarihli/tarihsiz moda göre seçilir; kesin cümleyi plan yazar, doğruluğu BR-14/BR-16 ile eşleştirilir).
- [ ] CB-2 — 1440 px'te Simülasyon form alanları aynı hizada başlar: etiket kırılsa da kutular aynı satırda hizalı kalır (ızgara hizası; etiketi kısaltmak yerine yerleşim düzeltilir, çünkü etiket metni kullanıcı kararıdır, spec 0055).
- [ ] CB-3 — Telefonda (390 px) üst çubuk kaydırınca içeriğin üstüne binmez: ya normal akışta kalır ya da opak zeminle ve doğru `z-index` ile üstte kalıp içeriğe yer bırakır; kök neden BUILD'de ekran görüntüsüyle tespit edilir.
- [ ] CB-4 — Üç düzeltme için önce/sonra ekran görüntüsü (1440 ve 390 px) plana yazılır; BUILD kendi uygulamasını ayrı porta ve kendi Postgres konteynerine kurar, kullanıcının `twinai-db-1`, minio ve 5080/5432 kaynaklarına dokunmaz.

## Preserved behavior
- [ ] PB-1 — Mevcut testlerin assert'leri aynen geçer; hiçbiri değiştirilmez, silinmez ya da atlanmaz (değişmesi gereken bir test çıkarsa DURULUR, plana yazılır ve kullanıcıya sorulur).
- [ ] PB-2 — Hesaplar, API ve para biçimlendirme değişmez; yalnızca yerleşim ve metin.
- [ ] PB-3 — Stil kuralları: metin >= slate-700, hata metni >= rose-900, beyaz/opak kartlar, satır içi `<style>` yok (CSP `style-src` tanımsız), SVG gradyanları `userSpaceOnUse`; tarafsızlık (spec 0002), BR-8 ibaresi durur; `scripts/check` yeşil.

## Out of scope
- Etiket metinlerini değiştirmek, menü yeniden tasarımı, gecikme faizi hesabı.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
