# Spec 0059 — "ÖRNEK VERİ" yazıları her yerden kaldırılır (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0059-plan.md`
- Self-critique: done
- Source: Kullanıcı isteği (Nilay Cezik, 2026-12-23): canlı ekranı gördükten sonra istenen düzeltme.
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: İş kuralı değişikliği (BR-7): kullanıcı onayı bu spec'in kaynağıdır.

## Intent
Kullanıcı "ÖRNEK VERİ" yazılarının kaldırılmasını istedi (kapsam: her yer, soru-cevapla doğrulandı). BR-7 şu an sentetik verinin her ekranda ve raporda "ÖRNEK VERİ" etiketlenmesini zorunlu kılıyor; bu kural kullanıcı kararıyla değişiyor.

## Changed behavior
- [x] CB-1 — Görünen "ÖRNEK VERİ" ibaresi kalkar: `tr.sampleData` ve `Badges.tsx` rozeti, CSV üst satırı (`loanCsv.ts`, `csv.ts`), kaynak satırındaki "Sentetik (ÖRNEK VERİ)" (yerine yalnızca "Sentetik" ya da satırın kendisi kalkar; plan seçer ve gerekçesini yazar), asistan ve karşılaştırma ekranı metinleri. Plan, `grep` ile bulunan **tüm** yerleri listeler.
- [x] CB-2 — "Varsayıma dayalı projeksiyon" ibaresi (BR-8) **kalır**.
- [x] CB-3 — `docs/domain.md` BR-7 güncellenir: sentetik/gerçek veri kaynağı alanı sistemde tutulur ve API yanıtında kalır; "ÖRNEK VERİ" etiketi gösterme zorunluluğu kullanıcı kararıyla (2026-12-23) kaldırıldı. Teslim edilmiş `specs/done/*` dosyalarına **dokunulmaz** (değişmez).
- [x] CB-4 — API sözleşmesi (`source: Synthetic`), veri modeli ve hesaplar değişmez; yalnızca gösterilen yazı kalkar.
- [x] CB-5 — "ÖRNEK VERİ" yazısını sınayan testler yeni davranışa (yazı yok) çevrilir: eski assert'ler silinmez, **olumsuzlanır** (`queryByText(...)` yok) ve hepsi planın Build notes'ında sayılır.

## Preserved behavior
- [x] PB-1 — Hesaplar, API ve diğer metinler değişmez.
- [x] PB-2 — Mevcut testlerin geri kalanı aynen geçer.
- [x] PB-3 — `scripts/check` yeşil.

## Out of scope
- Veri kaynağı alanını (`Synthetic`/`Real`) kaldırmak, gerçek veri desteği, "varsayıma dayalı" ibaresi.

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
