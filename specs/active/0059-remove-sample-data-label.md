# Spec 0059 — "ÖRNEK VERİ" yazıları her yerden kaldırılır (mini)

- Status: Approved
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
- [ ] CB-1 — Görünen "ÖRNEK VERİ" ibaresi kalkar: `tr.sampleData` ve `Badges.tsx` rozeti, CSV üst satırı (`loanCsv.ts`, `csv.ts`), kaynak satırındaki "Sentetik (ÖRNEK VERİ)" (yerine yalnızca "Sentetik" ya da satırın kendisi kalkar; plan seçer ve gerekçesini yazar), asistan ve karşılaştırma ekranı metinleri. Plan, `grep` ile bulunan **tüm** yerleri listeler.
- [ ] CB-2 — "Varsayıma dayalı projeksiyon" ibaresi (BR-8) **kalır**.
- [ ] CB-3 — `docs/domain.md` BR-7 güncellenir: sentetik/gerçek veri kaynağı alanı sistemde tutulur ve API yanıtında kalır; "ÖRNEK VERİ" etiketi gösterme zorunluluğu kullanıcı kararıyla (2026-12-23) kaldırıldı. Teslim edilmiş `specs/done/*` dosyalarına **dokunulmaz** (değişmez).
- [ ] CB-4 — API sözleşmesi (`source: Synthetic`), veri modeli ve hesaplar değişmez; yalnızca gösterilen yazı kalkar.
- [ ] CB-5 — "ÖRNEK VERİ" yazısını sınayan testler yeni davranışa (yazı yok) çevrilir: eski assert'ler silinmez, **olumsuzlanır** (`queryByText(...)` yok) ve hepsi planın Build notes'ında sayılır.

## Preserved behavior
- [ ] PB-1 — Hesaplar, API ve diğer metinler değişmez.
- [ ] PB-2 — Mevcut testlerin geri kalanı aynen geçer.
- [ ] PB-3 — `scripts/check` yeşil.

## Out of scope
- Veri kaynağı alanını (`Synthetic`/`Real`) kaldırmak, gerçek veri desteği, "varsayıma dayalı" ibaresi.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
