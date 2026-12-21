# Spec 0049 — Borç yöntem karşılaştırması: üç yöntem yan yana (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0049-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-21): "4 spec daha aç, önerinle en iyi hale getir"; öneri: aynı borcu Eşit anapara / Eşit taksit / Tek ödemeli yöntemlerle kıyaslamak ("hangisinde ne öderim?").
- Supersedes: yok
- Depends on: spec 0044 (`/api/loan/schedule`, main'de), 0045 (ekran, main'de), 0048 (para girişi okuma; bu dal 0048'in üstüne kuruludur, sıra 0048 → 0049 → 0050)
- Sensitive area: yok

## Intent
Kullanıcı aynı borç, faiz ve vade için üç geri ödeme yönteminin **toplam faiz, toplam ödeme, ilk ve son taksit** farkını tek bakışta görmek ister. Yeni hesap yazılmaz: mevcut `POST /api/loan/schedule` üç kez (her yöntem için) çağrılır; arayüz yalnızca API'nin döndürdüğü metinleri gösterir.

## Changed behavior
- [x] CB-1 — Borçlanma ekranına **Yöntemleri karşılaştır** bölümü/düğmesi: form alanları (tutar, oran, dönem, vade, taraf) olduğu gibi kullanılır; düğmeye basılınca üç yöntem için `/api/loan/schedule` çağrılır. Sonuç yalnızca bu düğmeyle görünür (0046'daki gibi; karşılaştırmanın girdisi olan alan (tutar, oran, dönem, vade, taraf) değişince sonuç **silinir**; plan formundaki "Geri ödeme yöntemi" karşılaştırmanın girdisi değildir (üç yöntem de istenir), değişince sonuç silinmez. Düzenleme sırasında bekleyen istek varsa düğme hemen açılır ve eski yanıt kullanılmaz).
- [x] CB-2 — Sonuç tablosu: satırlar Eşit taksit, Eşit anapara, Tek ödemeli; sütunlar ilk taksit, son taksit, toplam faiz, toplam ödeme (hepsi API metni, `format.ts` ile TRY biçimli). Arayüz **toplama/çıkarma/yüzde yapmaz** (PB-2); fark satırı/sütunu **yok**, kullanıcı rakamları kendisi karşılaştırır.
- [x] CB-3 — Tarafsızlık (spec 0002): "en iyi", "en ucuz", "en pahalı", renkle iyi/kötü işaretleme **yok**; yöntem kimliği için sabit sıra ve nötr renk/şekil. Başlık "Yöntem karşılaştırması"; "ÖRNEK VERİ" ve "varsayıma dayalı" ibareleri durur.
- [x] CB-4 — Hata: bir çağrı hata dönerse sunucunun Türkçe `errors` metni gösterilir (0045 ile aynı; üç yanıt aynı girdiyi paylaştığından yöntem dışındaki hata alanları aynıdır, tekrarlanmaz). Üç çağrı birlikte beklenir; kısmi sonuç gösterilmez.
- [x] CB-5 — Erişilebilirlik: tablo başlıkları `scope`, sonuç `aria-live="polite"`, klavye ile erişilir; mobilde (390 px) yatay kaydırma kartın içinde, sayfa taşmaz.
- [x] CB-6 — Yeni API yok, motor/`domain.md` değişmez (yalnızca `domain.md`'ye bir cümle: "Yöntem karşılaştırması üç ayrı planın yan yana gösterimidir, yeni bir hesap değildir" gerekirse; plana yazılır).

## Preserved behavior
- [x] PB-1 — 0044–0046 ve 0048 davranışı ve testleri aynen kalır; mevcut ekran akışı (plan hesapla, yaşlandırma) bozulmaz.
- [x] PB-2 — Arayüz finansal sayı üretmez; tüm tutarlar API'den gelir.
- [x] PB-3 — `scripts/check` yeşil; `fakeServer.ts` gerçek sözleşmenin alanlarını taklit eder; yöntem başına toplamlar ve ilk/son taksit tutarları farklıdır (satır içerikleri tam tutarlı değildir, testler yalnızca bu alanları okur).

## Out of scope
- Yöntemler arası fark/tasarruf hesabı, öneri ("şunu seçin"), grafik karşılaştırması, kaydetme, dışa aktarma (0050).

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
