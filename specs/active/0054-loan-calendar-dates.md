# Spec 0054 — Gerçek takvim tarihleri: vade tarihleri ve gerçek gün sayımı (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0054-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-22): "4 spec daha aç, önerinle devam et pusha kadar"; öneri: spec 0046'da "takvim yok, ay × 30" diye bırakılan varsayımı isteğe bağlı gerçek tarihlerle değiştirmek.
- Supersedes: yok
- Depends on: spec 0044–0047 (plan, yaşlandırma), 0048–0053 (bu dal 0050'nin üstüne kuruludur; sıra 0048 → 0049 → 0050 → 0051 → 0052 → 0053 → 0054)
- Sensitive area: Finansal hesaplama motoru

## Intent
Kullanıcı bir borcun **başlangıç tarihini** girerse her taksidin **vade tarihini** görür; yaşlandırmada "bugün" bir tarih olarak girilir ve gecikme günü **gerçek takvim günü** olarak sayılır. Tarih girilmezse bugünkü ay × 30 davranışı aynen kalır. Saat yok: tarihler hep girdidir (BR-5).

## Changed behavior
- [ ] CB-1 — `/api/loan/schedule` isteğe bağlı `startDate` (`yyyy-MM-dd`) alır. Verilirse her satıra `dueDate` eklenir: k. taksit = `startDate` + k ay (ay sonuna sıkıştırma: 31 Ocak + 1 ay = 28/29 Şubat; her vade tarihi **başlangıç tarihinden** hesaplanır, zincirleme değil: 31 Ocak + 2 ay = 31 Mart). Verilmezse yanıt **birebir** eskisi gibidir (`dueDate` alanı yok).
- [ ] CB-2 — `/api/loan/aging` isteğe bağlı `startDate` ve `asOfDate` alır (**ikisi birden ya da hiçbiri**, `incompleteDates`). Verilirse `asOfMonth` **yerine** `asOfDate` kullanılır (`asOfMonth` verilirse `conflictingAsOf`): vadesi gelen taksit = `dueDate` ≤ `asOfDate`; gecikme günü = `asOfDate` − `dueDate` (**gerçek gün farkı**); dilimler aynı (Güncel 0, 1–30, 31–60, 61–90, 90+). Planın kalan anaparası, vadesi gelen son taksit sonrasındaki bakiyedir. Ödeme dağıtımı, tolerans (0047) ve 0052 gecikme faizi (varsa: gün / 30 ile) aynı kurallarla çalışır.
- [ ] CB-3 — Doğrulama: tarih biçimi `yyyy-MM-dd` ve geçerli takvim tarihi (`invalidDate`: 2026-02-30 reddedilir), aralık 2000-01-01..2100-12-31 (`outOfRange`), `asOfDate` ≥ `startDate` (`outOfRange`); hepsi bir arada, sessiz düzeltme yok. Ay/gün sıralaması ya da kültüre bağlı ayrıştırma yok (`DateOnly.TryParseExact`, değişmez kültür). Metnin baş ve sonundaki boşluklar kırpılır (`" 2026-01-05 "` kabul edilir); yalnızca boşluktan oluşan metin "tarih yok" sayılır. Tek başına girilen tarih de aralık denetiminden geçer: eksik olan tarihin `incompleteDates` hatasıyla birlikte aralık hatası da aynı yanıtta gelir.
- [ ] CB-4 — Saat yok (BR-5): motor ve use case'ler sistem saatini **hiç** okumaz; "bugün" arayüzde de otomatik doldurulmaz (alan boş başlar). Mimari test/BR-5 taraması geçer.
- [ ] CB-5 — Ekran: plan formuna isteğe bağlı **Başlangıç tarihi** (`input type=date`), doluysa plan tablosunda **Vade tarihi** sütunu (gün.ay.yıl, Türkçe biçim; metin biçimlendirme, tarih aritmetiği yok); yaşlandırma panelinde başlangıç tarihi doluysa "Kaçıncı ay" yerine **Bugünün tarihi** alanı; yardım metni "Tarih girmezseniz her ay 30 gün sayılır." Sonuç yalnızca kendi düğmesiyle, düzenleyince silinir. CSV (0050) vade tarihi doluysa o sütunu da içerir, değilse eskisi gibidir. "ÖRNEK VERİ", "varsayıma dayalı" durur; tarafsız dil.
- [ ] CB-6 — `docs/domain.md`: terim **Vade tarihi** ve **BR-16** (başlangıç tarihinden ay ekleme ve ay sonuna sıkıştırma; gerçek gün farkı; tarih girilmezse BR-12'nin ay × 30 kuralı; tarihler girdidir, sistem saati okunmaz) ve BR-12'ye çapraz not.

## Preserved behavior
- [ ] PB-1 — Tarih verilmediğinde 0044–0053 çıktıları (yanıtlar **birebir**) ve tüm mevcut testler (assert'ler) aynen kalır; `scripts/check` yeşil, BR-1 taraması ve mimari testler geçer.
- [ ] PB-2 — Arayüz finansal sayı ya da tarih aritmetiği üretmez; vade tarihleri ve gün sayıları API'den gelir.
- [ ] PB-3 — Aynı girdi aynı çıktı (determinizm); `DateOnly` dışında tarih türü ve `DateTime.Now/UtcNow` yok.

## Out of scope
- Saat dilimi, hafta sonu/resmî tatil ötelemesi, gün sayım yöntemleri (30/360, Actual/365), başlangıç tarihinin planı kaydırması dışında ödeme takvimi esnekliği, ek ödeme (0051) tarihi, kaydetme.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
