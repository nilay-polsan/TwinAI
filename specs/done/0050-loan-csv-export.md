# Spec 0050 — Borç ödeme planı ve yaşlandırma: CSV dışa aktarma (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0050-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-21): "4 spec daha aç, önerinle en iyi hale getir"; öneri: sonucu Excel'e alabilmek.
- Supersedes: yok
- Depends on: spec 0044/0045/0046 (main'de), 0048, 0049 (bu dal 0049'un üstüne kuruludur, sıra 0048 → 0049 → 0050)
- Sensitive area: yok

## Intent
Kullanıcı hesapladığı ödeme planını ve yaşlandırma tablosunu Excel'de açabileceği bir dosya olarak indirmek ister. İstemci tarafında, mevcut ekrandaki **API metinlerinden** dosya üretilir; sunucu ya da hesap değişmez, hiçbir şey kaydedilmez.

## Changed behavior
- [x] CB-1 — Ödeme planı tablosunun yanında **CSV indir** düğmesi (yalnızca plan gösteriliyorken). Dosya: `odeme-plani.csv`; sütunlar ay, taksit, faiz, anapara, kalan (TRY) ve en alta toplam faiz / toplam ödeme satırları.
- [x] CB-2 — Yaşlandırma sonucunun yanında **CSV indir** (yalnızca sonuç gösteriliyorken): `yaslandirma.csv`; dilim adı, tutar, taksit sayısı, toplam gecikmiş / vadesi gelmemiş / kalan anapara satırları.
- [x] CB-3 — Biçim Türkiye'de Excel'in açtığı biçimdir: ayırıcı `;`, UTF-8 + BOM, ondalık **virgül** (API'nin `1234.50` metni `1234,50` olur: yalnızca metindeki noktanın virgüle çevrilmesi, aritmetik yok), CRLF satır sonu, başlıklar Türkçe. Hücre `;`, `"`, satır sonu içerirse tırnaklanır (yöntem adları gibi sabit metinlerde yok ama kural koşulsuz uygulanır). Hücre `=`, `+`, `-`, `@` ile **başlayan metin** ise başına `'` konur (formül enjeksiyonu), ama sayı hücreleri (eksi işaretli olanlar dahil) bundan etkilenmez; tablo testi ikisini de sınar.
- [x] CB-4 — İndirme istemcidedir: `Blob` + geçici `a[download]`; CSP'ye (`Program.cs`) dokunulmaz, `blob:` indirmesi çalışmıyorsa bu **plana yazılır ve sorulur** (CSP'yi gevşetmeyiz). Dosyada "ÖRNEK VERİ" ve "varsayıma dayalı" notu ilk satırlarda yer alır (BR-7/BR-8).
- [x] CB-5 — CSV üretimi saf bir işlevdir (`web/src/lib/csv.ts`: `toCsv(rows)`), kendi tablo testi var; bileşen testi dosya içeriğini `Blob` üzerinden okur.
- [x] CB-6 — Erişilebilirlik: düğme adı "Ödeme planını CSV olarak indir" / "Yaşlandırmayı CSV olarak indir"; klavye ile çalışır; indirme sonrası duyuru (`aria-live`) "Dosya indirildi".

## Preserved behavior
- [x] PB-1 — 0044–0049 davranışı ve tüm mevcut testler (assert'ler) aynen kalır.
- [x] PB-2 — Arayüz finansal sayı üretmez, yalnızca metni biçimlendirir; sunucuya yeni istek yoktur.
- [x] PB-3 — `scripts/check` yeşil; tarafsızlık ve ibareler durur.

## Out of scope
- XLSX/PDF, yöntem karşılaştırma dışa aktarma, e-posta, sunucuda dosya, kaydetme.

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
