# Spec 0007 — Test eksikleri: kayan nokta yasağı ve Real etiketi

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0007-plan.md`
- Self-critique: done

## Intent
Finansal hesap yapan katmanlarda kuruş hassasiyeti `decimal` ile korunuyor; biri araya `float`/`double` sokarsa bugün hiçbir
test kırılmıyor ve yöneticiye kuruş farkı olan bir sayı gidebilir. Ayrıca her sayı veri kaynağını (`Synthetic`/`Real`) taşımak
zorunda (BR-7), ama testlerin tamamı yalnızca `Synthetic` ile koşuyor: kaynak etiketini sabitleyen bir bozma hiçbir testi
kırmıyor, gerçek veri geldiğinde örnek veri gerçek gibi (veya tersi) sunulabilir. Başarı: bu iki bozma, üretim koduna dokunmadan,
otomatik testlerde kırmızıya düşer. Bu spec yalnızca test ekler; üretim davranışı değişmez.

## Requirements
- R-1 — Para hesaplayan ve taşıyan katmanların (Simulation, Domain, Application) kaynak kodunda `float` veya `double` türü
  (anahtar sözcük ya da `Single`/`Double` adı, ve `f`/`d` sonekli sayı sabiti) kullanılırsa mimari testi kırılır ve
  mesajı dosya ve satırı söyler.
- R-2 — Yasak yanlış alarm vermez: `doubled`, `floating` gibi sözcükler ve `//` yorum satırları kırmızıya düşürmez.
- R-3 — Bir senaryonun `Real` kaynağı, okunduğu her yerde `Real` olarak kalır: Application okumaları, veritabanı
  gidiş-dönüşü ve API (açma ve karşılaştırma yanıtları). Bir karşılaştırmada `Synthetic` ve `Real` senaryo karışık olsa
  da her biri kendi etiketini taşır.
- R-4 — Bu testler üretim kodunu değiştirmeden yazılır; `Real` senaryo yalnızca testin içinde, doğrudan depoya yazılarak
  üretilir (hiçbir kullanım senaryosu `Real` üretmez ve bu spec onu eklemez).

## User experience
none — no user interface.

## Constraints & out of scope
- Sensitive area: Finansal hesaplama motoru (BR-1, kuruş hassasiyeti) ve Sentetik/gerçek veri ayrımı (BR-7).
- Kapsam dışı: Infrastructure ve Web katmanlarının `float`/`double` taraması (EF/JSON sınırında ileride meşru kullanım
  çıkabilir); "ÖRNEK VERİ" ekran etiketinin davranışı; `Real` senaryo üreten bir özellik; liste yanıtı (özet kaynak alanı
  taşımıyor).
- Split: proposed 0006 (B-7, B-9) + 0007 (B-8, B-11); 0006 shipped — Nilay Cezik, 2026-12-07.
- Üretim kodu değişmez. Bir test, üretim koduna bakınca gerçek bir hata (ör. `Real` etiketinin sabitlenmesi) bulursa durulur
  ve hata ayrı bir iş olarak ele alınır.

## Acceptance criteria
- [x] AC-1 — Simulation, Domain ve Application kaynağında `float` veya `double` türü, `Single`/`Double` adı ya da `f`/`d`
  sonekli sayı sabiti varsa mimari testi kırılır ve çıktı dosya:satır içerir.
- [x] AC-2 — `doubled`, `floating`, `Doublet` gibi sözcükler ve `//` yorum satırı içindeki `double` taramayı kırmızıya düşürmez.
- [x] AC-3 — Bugünkü kaynakta tarama temizdir (yeşil); tarama üç katmanın da dosyalarını gerçekten okur (boş küme yeşil sayılmaz).
- [x] AC-4 — Application: `Real` kaynaklı kayıtlı senaryo `ScenarioQueries` ile açıldığında `Source` `Real` döner.
- [x] AC-5 — Application: `Real` ve `Synthetic` senaryoyu birlikte karşılaştırınca her senaryo kendi etiketiyle döner.
- [x] AC-6 — Kalıcılık: `Real` senaryo veritabanına yazılıp yeniden okununca `Real` kalır; `Synthetic` de `Synthetic` kalır.
- [x] AC-7 — API: `Real` senaryoyu açan yanıt `"source": "Real"` döner.
- [x] AC-8 — API: karşılaştırma yanıtında `Real` senaryo `"Real"`, `Synthetic` olan `"Synthetic"` etiketiyle gelir.
- [x] AC-9 — Mevcut `Synthetic` testlerinin hiçbiri değiştirilmeden yeşil kalır (üretim davranışı aynı).

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 after approval |
| Fix rounds | 1 (test samples only) |
| Review findings: real / noise / deferred | 1 / 2 / 1 (B-16) |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |

Evidence notes: the spec adds tests only (src/ unchanged), so VERIFY broke production code on purpose in a copy outside the repo: a double planted in each of the three layers, an empty file scan, the Real label pinned to Synthetic in ScenarioQueries, in the compare path, in repository write, in repository read and in the API contract; every break turned the matching test red. AC-2 is a pure-function test proven by its sample lines. The scan misses unsuffixed literals and Convert.ToDouble (B-16).
