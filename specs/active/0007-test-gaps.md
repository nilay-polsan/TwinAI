# Spec 0007 — Test eksikleri: kayan nokta yasağı ve Real etiketi

- Status: In progress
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
- [ ] AC-1 — Simulation, Domain ve Application kaynağında `float` veya `double` türü, `Single`/`Double` adı ya da `f`/`d`
  sonekli sayı sabiti varsa mimari testi kırılır ve çıktı dosya:satır içerir.
- [ ] AC-2 — `doubled`, `floating`, `Doublet` gibi sözcükler ve `//` yorum satırı içindeki `double` taramayı kırmızıya düşürmez.
- [ ] AC-3 — Bugünkü kaynakta tarama temizdir (yeşil); tarama üç katmanın da dosyalarını gerçekten okur (boş küme yeşil sayılmaz).
- [ ] AC-4 — Application: `Real` kaynaklı kayıtlı senaryo `ScenarioQueries` ile açıldığında `Source` `Real` döner.
- [ ] AC-5 — Application: `Real` ve `Synthetic` senaryoyu birlikte karşılaştırınca her senaryo kendi etiketiyle döner.
- [ ] AC-6 — Kalıcılık: `Real` senaryo veritabanına yazılıp yeniden okununca `Real` kalır; `Synthetic` de `Synthetic` kalır.
- [ ] AC-7 — API: `Real` senaryoyu açan yanıt `"source": "Real"` döner.
- [ ] AC-8 — API: karşılaştırma yanıtında `Real` senaryo `"Real"`, `Synthetic` olan `"Synthetic"` etiketiyle gelir.
- [ ] AC-9 — Mevcut `Synthetic` testlerinin hiçbiri değiştirilmeden yeşil kalır (üretim davranışı aynı).

## Definition of Done
- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
