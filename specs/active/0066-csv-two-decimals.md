# Spec 0066 — CSV para değerleri 2 ondalıkla yazılır (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0066-plan.md`
- Self-critique: done
- Source: Canlı doğrulama bulgusu (2026-12-24, main) ve kullanıcı kararı (Nilay Cezik, 2026-12-24): "CSV'de para 2 ondalık yeter".
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
Canlı doğrulamada ödeme planı CSV'sinin para hücrelerinin sunucudan geldiği gibi 25 basamaklı yazıldığı görüldü (`974,8712698833794019153070517`), ekran ise 974,87 gösteriyor. Üç CSV'nin (ödeme planı, yaşlandırma, yıllık özet) para hücreleri ekrandaki gibi **2 ondalığa** yuvarlanarak yazılır. Kullanıcı kararı: "2 ondalık yeter".

## Changed behavior
- [ ] CB-1 — `web/src/lib/loanCsv.ts`: üç CSV'deki **para** hücreleri (taksit, faiz, anapara, kalan borç, toplamlar, gecikme faizi ve toplamları, yıllık faiz/anapara/ödeme/dönem sonu kalan, yaşlandırma tutarları) tam 2 ondalıkla yazılır: ekrandaki `formatMoney` ile **aynı yuvarlama** (tam ortada çifte yuvarlama, yani en yakın çift kuruş; diğer durumlarda en yakın), **metin üzerinde** (`formatMoney`'in kullandığı yuvarlama mantığı; ortak bir yardımcıya çıkarılır, `double`/`Number` yok), **binlik ayracı yok**, ondalık ayırıcı virgül, işaret korunur (`-` ASCII, ekrandaki `−` değil; formül koruması `cell()` ile aynen). Örnek: `974.8712698833794019153070517` → `974,87`; `1000` → `1000,00`; `0.005` → `0,00`; `0.015` → `0,02`; `0.006` → `0,01`; `100.0000000001` → `100,00`. (Spec ilk yazıldığında örnek yarım-yukarı kuralına göre `0.005` → `0,01` idi; kullanıcı kararı "ekranla aynı 2 ondalık" olduğundan ve ekran tam ortada çifte yuvarladığından, dosya ekranla birebir aynı olsun diye inceleme sonrası (2026-12-24) bu satır koda göre düzeltildi.)
- [ ] CB-2 — Para **olmayan** hücreler değişmez: ay/yıl numaraları, taksit/ay sayıları, aylık oran ve efektif yıllık faiz oranı (ondalık oran metni olduğu gibi, yüzde/oran hassasiyeti kaybolmaz), tarihler, etiketler.
- [ ] CB-3 — Hangi hücrenin para sayıldığı sütun/satır etiketine göre değil, `loanCsv.ts`'te **açık** bir para-hücresi işaretiyle belirlenir (örn. `money(text)` sarmalayıcısı); plan, her sütun ve satırı listeleyip para/para-olmayan ayrımını yazar. Para olup biçim dışı kalan (sayı gibi görünmeyen) metin olduğu gibi kalır.
- [ ] CB-4 — Bilinen sonuç, plana ve `docs/domain.md`'ye bir cümleyle yazılır: CSV'deki satır değerleri 2 ondalığa yuvarlandığından satırların toplamı yazılan toplamdan bir kuruş fark edebilir (ekrandaki tablolarda da aynı); hesap hassasiyeti API'de korunur, CSV bir gösterim dosyasıdır.
- [ ] CB-5 — **Kullanıcı kararıyla (2026-12-24) güncellenen testler:** tam hassasiyet bekleyen mevcut CSV doğrulamaları (örn. `100,0000000001`, 25 basamaklı değerler) yeni davranışa çevrilir. **Yalnızca** CSV para değerinin hassasiyetini sınayan doğrulamalar değişir; her biri planın Build notes'unda "dosya:satır, eski → yeni, neden" olarak sayılır, bağımsız review hepsini main ile karşılaştırır. Başka hiçbir assert değişmez; şüphede DURULUR ve sorulur.

## Preserved behavior
- [ ] PB-1 — CSV yapısı (satır/sütun sırası, başlıklar, BOM, noktalı virgül, formül koruması, dosya adları, bilgi satırları) ve para olmayan hücreler aynı kalır; CB-5 dışında hiçbir mevcut test değişmez.
- [ ] PB-2 — API sözleşmesi, hesaplar ve ekrandaki biçimlendirme değişmez; arayüz finansal sayı üretmez (yalnızca metin yuvarlama, BR-1 yaklaşımı).
- [ ] PB-3 — Tarafsızlık (spec 0002), BR-8 ibaresi; `scripts/check` yeşil.

## Out of scope
- Sunucu tarafında yuvarlama, CSV'ye bin ayracı, tam hassasiyet seçeneği, başka CSV'ler (Simülasyon vb. varsa).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
