# Spec 0011 — Kayan nokta taraması: tür çözümlemesi

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0011-plan.md`
- Self-critique: done

## Intent
Para katmanlarını (Simulation, Domain, Application) `float`/`double`'dan koruyan test bugün yalnızca kaynağın yazılışına
bakıyor: `double` sözcüğü, `Single`/`Double` adı, kesirli sabit ve `Math.Pow` gibi çağrılar yakalanıyor. Tür adı ya da sabit
içermeyen ama `double` üreten ifadeler geçiyor: `var x = decimal.ToDouble(d);`, `var t = TimeSpan.FromSeconds(1).TotalSeconds;`,
`using static System.Math;` ardından `Pow(x, 2)`. Bu yollardan bir sayı sessizce ikili kayan noktaya dönüşüp kuruş farkı yaratabilir
(BR-1). Başarı: bir ifadenin türü derleyicinin gözüyle `float` ya da `double` ise, yazılışı ne olursa olsun, test kırmızıya düşer.
Bilinçli olarak yapılmayanlar: üretim kodunda davranış değişikliği, Infrastructure ve Web taraması, derleyici yan ürünlerinin
(kaynak üreteçlerinin) çıktısı. Kaynak: `specs/backlog.md` B-17.

## Requirements
- R-1 — Tarama, para katmanlarının kaynağını derleyici anlam modeliyle çözümler ve türü `float` ya da `double` olan her ifadeyi
  kayan nokta sayar: tür adı ya da sabit içermeyen çağrı sonuçları (`decimal.ToDouble(d)`, `TimeSpan.TotalSeconds`,
  `Random.NextDouble()`) ve `var` ile bildirilen değişkenler dahil.
- R-2 — `using static System.Math;` / `using static System.Convert;` ardından adsız çağrılan `double`'a özgü üyeler
  (`Pow(x, 2)`, `Sqrt(x)`, `ToDouble(s)`) ve takma adla (`using M = System.Math;` → `M.Pow`) çağrılanlar yakalanır; bugünkü
  sözdizimi kuralları (anahtar sözcük, ad, sabit, `Math.Pow` yazılışı) aynen kalır, anlam çözümlemesi onlara eklenir.
- R-3 — Bir katmandaki kod başka dosyada ya da alt katmanda (Domain, Simulation) tanımlı türleri kullanabilir; tarama bunları
  çözer. Çözülemeyen bir tür ya da üye taramayı sessizce yeşil bırakmaz: kendi başına başarısızlıktır.
- R-4 — `decimal`, tamsayı ve metin üreten ifadeler meşrudur: `Math.Round(a, 2)`, `decimal.Round`, `Math.Abs(decimal)`,
  `items.Count()`, `items.Single()`, `string.Length`, `TimeSpan.FromSeconds(5)` (tamsayı argüman) taramayı kırmızıya düşürmez.
- R-5 — Başarısızlık mesajı bugünkü biçimini korur (`dosya:satır: metin`, satır başına bir kez) ve tarama üç katmanın
  dosyalarını gerçekten okur (boş küme yeşil sayılmaz).
- R-6 — Tarama `scripts/check`'i makul bir süreden fazla uzatmaz: derleme bir test çalıştırmasında bir kez kurulur, her dosya ya da
  her theory satırı için yeniden kurulmaz.

## User experience
none — no user interface.

## Constraints & out of scope
- Sensitive area: Finansal hesaplama motoru (BR-1, kuruş hassasiyeti). Değişiklik yalnızca test ve belge katmanındadır; amaç
  BR-1 korumasını güçlendirmektir.
- Yalnızca `tests/Twin.Architecture.Tests` ve belgeler değişir. Üretim kodu (`src/`) değişmez; yeni paket eklenmez (Roslyn zaten
  test projesinde, `VersionOverride`, spec 0008 A-1). Derleme, testin çalıştığı çalışma zamanının kendi derlemelerine
  başvurur.
- Bir test üretim kodunda gerçek bir `float`/`double` bulursa durulur ve bulgu ayrı iş olarak ele alınır (spec 0008'deki kural);
  tarama, bulguyu gizlemek için gevşetilmez.
- Kapsam dışı: Infrastructure ve Web taraması; kaynak üreteçlerinin ürettiği kod (`[GeneratedRegex]` gibi; üretilen kod para
  hesabı yapmaz, üreteç çalıştırılmaz); `#if` ile kapatılmış bloklar (üretim kaynağında yok); `dynamic` ile çalışma zamanında
  belirlenen türler; `unsafe`/işaretçi kodu.
- Süre bütçesi (R-6): mimari test adımının `scripts/check` içindeki süresi en fazla 10 saniye artar; ölçülen değer plan
  kanıtına yazılır, bütçe aşılırsa plan onayında yeniden konuşulur.
- Docs: `docs/conventions.md` içinde BR-1 taramasını anlatan yer, taramanın artık tür çözümlediğini söyler; `FloatingPointScan`
  üst açıklaması "tür çözümlemesi kapsam dışı" cümlesinden arındırılır. Backlog B-17 ship'te silinir.

## Acceptance criteria
- [ ] AC-1 — Şu parçalar, her biri tek satır ve `double`/`Double` sözcüğü içermeden, yakalanır: `var x = decimal.ToDouble(d);`,
  `var t = TimeSpan.FromSeconds(1).TotalSeconds;`, `var r = Random.Shared.NextDouble();`.
- [ ] AC-2 — `using static System.Math;` ile `var y = Pow(x, 2);`, `using static System.Convert;` ile `ToDouble(s)` ve
  `using M = System.Math;` ile `M.Sqrt(x)` yakalanır; aynı parçalar `decimal` karşılıklarıyla (`Math.Round`, `decimal.Round`)
  yakalanmaz.
- [ ] AC-3 — İki dosyalı bir örnekte (dosya A'da `class Helper { public static decimal Rate() ... }` ve bir `double` döndüren
  üye, dosya B'de `var v = Helper.Raw();`) B'deki kullanım yakalanır; `decimal` döndüren üyeyi kullanan satır yakalanmaz.
- [ ] AC-4 — Çözülemeyen bir tür ya da üye (`var q = Bilinmeyen.Hesapla();`) yeşil sayılmaz: tarama kendi mesajıyla
  (`dosya:satır: çözülemedi: metin`) başarısız olur; bugünkü Simulation, Domain ve Application kaynağında çözülemeyen yoktur.
- [ ] AC-5 — Meşru kod yeşil kalır: `Math.Round(a, 2)`, `decimal.Round(a, 2)`, `Math.Abs(a)` (decimal), `items.Count()`,
  `items.Single()`, `s.Length`, `TimeSpan.FromSeconds(5)`; bugünkü tüm sözdizimi örnek testleri değiştirilmeden geçer.
- [ ] AC-6 — Başarısızlık mesajı bir satır için bir kez `dosya:satır: metin` biçimindedir (aynı satırda hem `double`
  sözcüğü hem `double` türlü ifade varsa tek kayıt); üç katmanın dosyaları gerçekten okunur (boş küme kırmızı).
- [ ] AC-7 — Bugünkü para katmanı kaynağında tarama temizdir (yeşil) ve `src/` altında hiçbir dosya değişmemiştir.
- [ ] AC-8 — Süre: mimari testlerin tamamı bu değişiklikle önceki süreden en fazla 10 saniye uzun sürer (ölçülen önce/sonra
  değerleri plan kanıtında); derleme test çalıştırmasında bir kez kurulur.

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
