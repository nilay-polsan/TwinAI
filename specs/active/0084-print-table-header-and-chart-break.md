# Spec 0084 — Yazdırmada plan tablosu başlığı ve grafik başlığı (mini, hata düzeltme)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0084-plan.md`
- Self-critique: done
- Source: Canlı kontrol turu 3 (2026-12-29): gerçek tarayıcıda A4 PDF çıktısında iki Orta bulgu; kullanıcı kalıcı onayı (PR aşamasına kadar). Spec 0075 (yazdırma görünümü) ve spec 0079 (grafik) işlerinin hatası.
- Supersedes: yok
- Depends on: spec 0075, spec 0079 (`main` f813e03)
- Sensitive area: yok

## Intent
Yazdırmada (PDF) iki kusur var: (1) ödeme planı tablosunun başlık satırı boş basılıyor (Ay, Vade tarihi, Taksit, Faiz, Anapara, Kalan borç adları görünmüyor); (2) "Kalan borç (TRY)" grafik başlığı 1. sayfanın sonunda kalıp grafik 2. sayfaya geçiyor. Yalnızca yazdırma sunumu düzeltilir; ekran görünümü, hesaplar ve metinler aynı kalır.

## Changed behavior
- [x] CB-1 — Ödeme planı tablosunun başlık satırı yazdırmada görünür ve sütun adlarını taşır. Başlık ekranda yapışkan (`sticky`) kalır; yazdırmada normal akışa döner (`print:static`).
- [x] CB-2 — Grafik başlığı ve grafiği (`<figure>`: kalan borç, faiz/anapara ve alacak yaşlandırması grafikleri) yazdırmada aynı sayfada kalır (`print:break-inside-avoid`); başlık tek başına sayfa sonunda kalmaz.

## Preserved behavior
- [x] PB-1 — Ekran görünümü, mevcut testlerin hiçbir assert'i (spec 0075 `PrintView.test.tsx` dahil) ve metinler değişmez; değişmesi gereken bir test çıkarsa DURULUR ve kullanıcıya sorulur.
- [x] PB-2 — Uzun planda (ör. 360 ay) tablo sayfalara bölünebilir (tablo bloğu kırılmaz yapılmaz); satırlar bölünmez (spec 0075), başlık sayfa başlarında tekrarlanır (tarayıcı varsayılanı).
- [x] PB-3 — Hesaplar, API, para biçimlendirme, "varsayıma dayalı" ibaresi (BR-8) ve tarafsızlık (spec 0002) değişmez.

## Out of scope
- Simülasyon sayfasının `ProjectionChart` figure'ı (yazdırma kapsamı dışı; yalnızca raporlandı). Grafiğin sığmadığı sayfada kalan boşluk (grafik bütün olarak sonraki sayfaya geçer; başlık artık onunla gider). Ödeme planı tablosunun grafiklerle aynı sayfaya sıkıştırılması. Safari/Firefox ve gerçek yazıcı doğrulaması.

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
