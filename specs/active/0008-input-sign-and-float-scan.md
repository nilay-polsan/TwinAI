# Spec 0008 — Girdi işareti ve kayan nokta taraması

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0008-plan.md`
- Self-critique: done

## Intent
Yönetici sayıları arayüzden girer ve arayüz `+20` gibi bir yazımı düzgün işler; ama sunucu doğrudan bir API çağrısında `+20`'yi
sessizce kabul ediyor. Gerçek veri ve dış istemci geldiğinde "hangi biçimde sayı kabul edilir" sorusu tek ve belgeli olmalı.
Ayrıca para katmanlarını `float`/`double`'dan koruyan tarama yalnızca `f`/`d` sonekli sabitleri yakalıyor: `0.5`, `2.0`, `1e5`
gibi sabitler ve `Convert.ToDouble`, `Math.Pow` gibi çağrılar bugün kırmızıya düşürmeden geçer, yani bir sayı sessizce ikili
kayan noktaya dönüşüp kuruş farkı yaratabilir. Başarı: sunucunun sayı biçimi tek bir kurala bağlanır ve kayan nokta bu
yollardan para katmanına sızarsa test kırmızıya düşer. Bilinçli olarak yapılmayanlar: arayüz davranışı, Infrastructure ve
Web taraması, yeni giriş biçimleri.

## Requirements
- R-1 — Sunucu, `+` ile başlayan bir sayıyı kabul etmez: dört sayısal alanın hepsinde (başlangıç fonu, üye sayısı, aylık aidat,
  aidat artış oranı), benzetim ve senaryo kaydetme isteklerinde, mevcut "sayı değil" hatasıyla reddedilir. Yeni hata kodu
  eklenmez.
- R-2 — `-` ile başlayan sayı bugünkü gibi ayrıştırılır ve aralık hatasıyla reddedilir. İşaretsiz değerler ve arayüzün
  gönderdiği biçim (`0.20`) bugünkü gibi kabul edilir. Arayüz tek bir şeyi değiştirir (A-2): dört sayı alanında yazılan baştaki
  `+` gönderilmeden önce atılır, böylece `+50000` yazan kullanıcı hata görmez; oran alanı zaten atıyordu.
- R-3 — Para katmanlarının (Simulation, Domain, Application) kaynak kodu taraması şunları kayan nokta sayar: `float`/`double`
  türü, `Single`/`Double` adı, `f`/`d` sonekli sayı sabiti (bugünkü kapsam), soneksiz kesirli ya da üstel sayı sabiti
  (`0.5`, `2.0`, `.5`, `1e5`), `Convert.ToDouble`/`Convert.ToSingle` ve yalnızca `double` ile çalışan `Math` üyeleri
  (`Pow`, `Sqrt`, `Log`, `Exp`, `Sin`, `Cos` ve benzerleri).
- R-4 — Tarama kaynağı gerçekten ayrıştırır: yorum (`//` ve `/* */`) ve dize içindeki metin kırmızıya düşürmez; dize
  enterpolasyonunun `{...}` içindeki kod ise kod sayılır.
- R-5 — `decimal` sabitler ve tamsayılar meşrudur: `0.5m`, `12m`, `12`, `0x1F`; `Math.Round`, `Abs`, `Min`, `Max`, `Floor`,
  `Ceiling`, `Truncate`, `Sign` ve `Convert.ToDecimal` ile `Convert.ToInt32` taramayı kırmızıya düşürmez.
- R-6 — Tarama başarısızlığı dosya, satır ve satırın metnini söyler; tarama üç katmanın dosyalarını gerçekten okur
  (boş küme yeşil sayılmaz).

## User experience
none — no user interface.

## Constraints & out of scope
- Sensitive area: Finansal hesaplama motoru (BR-1, kuruş hassasiyeti) ve girdi doğrulama sözleşmesi.
- Kararlar: `+` önekini sunucu reddeder (Nilay Cezik, 2026-12-08); tarama Roslyn sözdizimi ağacıyla yapılır (yeni test
  bağımlılığı, plan onayında karara bağlanır); çağrı taraması yalnızca `double`'a özgü üyeleri yasaklar, `Math.Round` gibi
  `decimal`'de meşru olanlar serbesttir.
- Kapsam dışı: türü anlam çözümlemesiyle (semantic model) bulmak, yani `var x = SomeMethodReturningDouble();` gibi tür adı ya da
  sabit içermeyen ama `double` üreten ifadeler; Infrastructure ve Web taraması; `+` dışındaki giriş biçimleri (üstel yazım
  `1e5` bugün de reddedilir ve öyle kalır, binlik ayraç, boşluk kuralları); arayüzün diğer her davranışı (yalnızca baştaki
  `+`'nın atılması A-2 ile kapsamdadır).
- Üretim davranışındaki tek değişiklik `+` önekinin reddidir. Bir test üretim kodunda başka bir gerçek hata bulursa durulur
  ve hata ayrı iş olarak ele alınır.
- Kapsam dışı (self-critique G-4): `#if` ile kapatılmış kod blokları; üretim kaynağında yok. Semantik tür çözümlemesi eksikliği
  ship'te backlog'a (B-17) yazılır (G-3).
- Docs: girdi sözleşmesinin yazıldığı yerler (docs/ içinde sayı biçimi) `+` önekinin reddedildiğini söyler.

## Acceptance criteria
- [ ] AC-1 — `+` ile başlayan değer, dört sayısal alanın her birinde hem benzetim hem senaryo kaydetme isteğinde "sayı değil"
  hatası verir (`+20`, `+0.20`, `+50000`); kayıt oluşmaz.
- [ ] AC-2 — Birden çok alanda `+` varsa her alan kendi "sayı değil" hatasını aynı yanıtta verir.
- [ ] AC-3 — `+` tek başına, `+-5`, `-+5` ve baştaki boşlukla `+5` ( ` +5` ) reddedilir; `-5` bugünkü aralık hatasını verir.
- [ ] AC-4 — İşaretsiz değerler ve arayüzün gönderdiği biçim (`100000000`, `50000`, `200`, `0.20`) bugünkü gibi kabul edilir.
- [ ] AC-5 — Tarama soneksiz kesirli ve üstel sabitleri (`0.5`, `2.0`, `.5`, `1e5`, `1E-3`, `1_000.5`) ve bugünkü
  `f`/`d` sonekli sabitleri, `float`/`double` türünü ile `Single`/`Double` adını yakalar.
- [ ] AC-6 — Tarama `Convert.ToDouble`, `Convert.ToSingle`, `Math.Pow`, `Math.Sqrt` ve `Math.Log` çağrılarını yakalar.
- [ ] AC-7 — Tarama şunlara kırmızı vermez: `0.5m`, `12m`, `12`, `0x1F`, `doubled`, `//` ve `/* */` içindeki `double` ya da
  `0.5`, `"double check"` ve `"0.5"` dizesi, `Math.Round`, `Math.Abs`, `Math.Min`, `Math.Max`, LINQ `.Single()`,
  `Convert.ToDecimal`, `Convert.ToInt32`.
- [ ] AC-8 — Dize enterpolasyonunun `{...}` içindeki `0.5` ya da `double` yakalanır.
- [ ] AC-9 — Bugünkü kaynakta tarama temizdir (yeşil), başarısızlık mesajı `dosya:satır: metin` içerir ve tarama üç katmanın
  da dosyalarını gerçekten okur; spec 0007'deki örnek satırların hepsi aynı sonucu (yakalanır / yakalanmaz) verir.
- [ ] AC-10 — Arayüz (A-2): başlangıç fonu, üye sayısı, aylık aidat ve oran alanlarına yazılan `+50000`, `+200`, `+1000`, `+20`
  sunucuya işaretsiz gider (`50000`, `200`, `1000`, `0.20`); `+-5` ve tek `+` olduğu gibi gider (sunucu reddeder).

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
