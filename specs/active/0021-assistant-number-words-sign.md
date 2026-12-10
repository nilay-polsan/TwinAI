# Spec 0021 — Asistan sayı denetimi: sayının işareti ve sözcükle yazılmış sayılar (B-18, ilk yarı)

- Status: Draft
- Mode: lite
- Plan: `specs/plans/0021-plan.md`
- Self-critique: pending (Q-1 kullanıcı kararı bekliyor)

## Intent
Yöneticiler asistanın yanıtındaki her sayıya, simülasyon motorunun ürettiği bir değer olarak güvenir (spec 0009 R-2, spec 0016).
Bugün denetim iki yerde delik bırakıyor. Birincisi: sayının işareti yok sayılıyor; saklanan fark `+50.000.000` iken yanıt
`-50.000.000` derse ("fon taban senaryonun 50 milyon altında") sayı denetimi geçer, ama yöneticiye ters yön söylenmiş olur;
karşılaştırmada fark eksi olabildiği için bu gerçek bir risktir. İkincisi: rakamla değil sözcükle yazılmış sayı ("yüz milyon",
"sekiz yüz yirmi milyon") hiç denetlenmiyor; motorda olmayan bir tutar sözcükle yazılarak yanıta girebilir. Başarı: açıkça
işaretli bir sayı yalnızca saklanan değerin işaretiyle uyuşuyorsa geçer ve sözcükle yazılmış bir sayı, ifade ettiği değer
motorda yoksa yanıtı "veri yok" yanıtına çevirir. Bilinçli yapılmayanlar: niteliksel iddialar ("artış", "kazanç"),
işaretsiz sayının yönü, B-18'in ikinci yarısı (ayraçlar, işlem işareti listesi, görünmez ayraçlar; spec 0022) ve gerçek
sağlayıcının yanıt biçimleri (B-1).

## Requirements
- R-1 — Açıkça işaretli sayı: bir sayının ilk rakamına bitişik yazılmış eksi işareti (`-` ya da `−` U+2212) o sayının eksi,
  artı işareti (`+`) artı olduğunu söyler. İşaretli bir sayı yalnızca motorun ya da girdinin tuttuğu, aynı işarete sahip bir
  değere eşitse geçer: eksi işaretli sayı yalnızca eksi bir değere, artı işaretli sayı yalnızca artı bir değere eşit olabilir.
  Sıfırın işareti yoktur: `-0` ve `+0` sıfıra eşit sayılır.
- R-2 — İşaretsiz sayı bugünkü gibi mutlak değeriyle karşılaştırılır: saklanan değer eksi olsa bile "50.000.000 TRY eksik"
  gibi bir cümle geçer; yön sözcükle anlatılır ve niteliksel iddialar denetlenmez (kapsam dışı).
- R-3 — Bir işaret yalnızca rakama bitişikse ve solunda boşluk, satır başı ya da açan bir ayraç (`(`, `[`, tırnak) varsa işaret
  sayılır. Solunda harf ya da rakam olan (`Q3-2026`, `yıl-3`) ya da sağında boşluk olan (`- 50.000.000`, madde işareti) tire
  işaret değildir ve o sayının davranışı bugünküyle aynı kalır. Orta çizgi (en dash, `–` U+2013) işaret sayılmaz. Bugünkü "iki sayı
  arasındaki işlem işareti" kuralı aynen geçerlidir ve bu spec onu değiştirmez (spec 0022'nin konusu).
- R-4 — Sözcükle yazılmış sayı: metinde bir sayı sözcüğü öbeği (ör. "yüz milyon", "sekiz yüz yirmi milyon", "iki bin") bir
  değere çevrilir ve bu değer motorun ya da girdinin tuttuğu bir değere (mutlak değeriyle) eşit değilse yanıt "veri yok"
  yanıtıdır. Öbek şu hâllerde sayılır: büyüklük sözcüğü (`yüz`, `bin`, `milyon`, `milyar`, `trilyon`) içerirse ya da iki ya da
  daha fazla sayı sözcüğünden oluşursa. Sayı sözcükleri: sıfır, bir, iki, üç, dört, beş, altı, yedi, sekiz, dokuz, on, yirmi,
  otuz, kırk, elli, altmış, yetmiş, seksen, doksan, yüz, bin, milyon, milyar, trilyon.
- R-5 — Tek başına duran küçük sayı sözcükleri (`bir`, `altı`, `yedi`, `yirmi`...) bu spec'te denetlenmez: `bir` belirsizlik
  (article) olarak her cümlede geçer, `altı` ve `yedi` başka anlamlara da gelir. Bu bilinen bir sınırdır ve belgelenir.
- R-6 — Sayı sözcüğü olmayan sözcükler etkilenmez: `yüzde` ("yüzde 20"), `yüzünden`, `binlerce` ve çekim eki almış büyüklük
  sözcükleri dışındaki benzer sözcükler öbek sayılmaz. Çekim ekli büyüklük sözcükleri (`milyonu`, `milyondan`, `milyonluk`)
  ve büyük/küçük harf farkı (`YÜZ MİLYON`) sayı sözcüğü olarak okunur.
- R-7 — Rakamla yazılmış sayıdan sonra gelen büyüklük sözcüğü (`820 milyon`) bu spec'te değişmez: `820` bugün olduğu gibi
  kendi başına karşılaştırılır ve bulunmadığı için yanıt "veri yok" olur. Bu, gerçek sağlayıcı spec'inin konusudur (B-1).
- R-8 — Tek senaryolu asistan (spec 0009) ve karşılaştırma asistanı (spec 0016) aynı denetimi kullanır; ikisi de aynı sonucu
  verir. Yeni bir günlük alanı, yanıt alanı ya da sağlayıcıya giden içerik eklenmez.

## User experience
none — no user interface. (Denetim yanıt metnini yalnızca "veri yok" yanıtına çevirebilir; yeni bir ekran ya da durum yok.
Arayüz zaten sabit "veri yok" yanıtını gösteriyor, spec 0010.)

## Constraints & out of scope
- Sensitive area: AI asistan yanıtları (docs/domain.md 3). Dış servislere veri gönderimi (5) ve gerçek/sentetik ayrımı (2)
  değişmez.
- Kapsam dışı: niteliksel iddialar ("artış", "kazanç", "açık") denetimi (R-2); işaretsiz sayının yönü; ondalık/yüzde sözcükleri
  ("yüzde yirmi", "iki buçuk"); muhasebe gösterimi (`(50.000.000)` eksi sayılmaz); `820 milyon` biçimini değere çevirmek (R-7);
  B-18'in ikinci yarısı: `:` ve `-` ayırıcıları, işlem işareti listesi, görünmez ayraçlar, `3 200` birleşmesi, `Console`
  günlüğü testi (spec 0022, aynı dosyada paralel bir dal); gerçek sağlayıcının yanıt biçimleri (B-1).
- Kalan sınırlar ship'te B-18'in daraltılmış kaydına ve gerekirse yeni B-30 (niteliksel iddia ve işaretsiz yön) ile B-31 (tek
  başına küçük sayı sözcükleri) kayıtlarına yazılır; B-18 bu spec'in dönemi boyunca düzenlenmez.
- Çakışma uyarısı: spec 0022 aynı `AssistantNumbers.cs` dosyasını değiştirir; ikisi birlikte build edilmez, biri bitince diğeri
  `main`'i birleştirerek başlar (işaret kuralı R-3 ile 0022'nin ayırıcı kuralı arasındaki sınır orada tekrar okunur).
- Split: önerilen — işaret (AC-1..AC-6) ve sözcükle sayılar (AC-7..AC-11) iki ayrı spec olabilir (AC sayısı 12, tek dosya);
  kullanıcı Q-1'de karar verir. Bugünkü hâliyle tek spec olarak yazıldı (öneri: tek spec, aynı dosya ve aynı test sınıfları).

## Open questions
- **Q-1 (karar gerekli, kapıyı bu bekletir) — Sözcükle yazılmış sayılar nasıl ele alınsın?** Seçenekler:
  1. **Büyüklük sözcüğü ya da öbek ise değere çevir ve karşılaştır (R-4..R-6, önerilen).** Para tutarını sızdıran asıl yol
     budur (yüz, bin, milyon, milyar); tek başına küçük sözcükler ("bir", "altı") dışarıda kalır. Gerekçe: R-2 "motorda olmayan
     sayı kullanıcıya gitmez" der; yanlış ret (false refusal) riski yalnızca "yüz/bin/milyon" geçen cümlelerde.
  2. **Yalnızca işaret bu spec'te; sözcükle sayılar belgelenmiş sınır olarak kalır (B-30).** Gerekçe: sahte istemci sözcükle sayı
     üretmiyor, gerçek sağlayıcı yok; çözüm Türkçe sayı ayrıştırıcısı ister. Risk: gerçek sağlayıcı gelince delik açık.
  3. **Her sayı sözcüğü, tek başına olsa bile, değere çevrilsin.** Gerekçe: en sıkı denetim. Risk: "bir fark", "altı ay" gibi
     sıradan cümleler yanlış reddedilir; önerilmez.
- **Q-2 (öneriyle birlikte, karar gerekli değil ama onayla) — İşaretsiz sayı (R-2) bugünkü gibi mutlak değerle mi?** Öneri: evet.
  Gerekçe: Türkçede yön sözcükle söylenir ("50 milyon eksik"); işareti zorunlu kılmak doğru cümleleri reddeder.
- **Q-3 (öneriyle birlikte) — Orta çizgi (`–`) eksi işareti sayılsın mı?** Öneri: hayır (R-3). Gerekçe: aralık ve ayırıcı olarak
  kullanılır (`2026–2030`); ayırıcı kuralı spec 0022'ye ait.

## Acceptance criteria
- [ ] AC-1 — Saklanan değer eksi iken (ör. fark −50.000.000) yanıtta `-50.000.000` ya da `−50.000.000` (U+2212) geçerse yanıt
  verilir; saklanan değer artı iken (+50.000.000) `+50.000.000` geçerse yanıt verilir.
- [ ] AC-2 — Yalnızca artı bir değer tutulurken yanıtta `-820.000.000` (ve `−820.000.000`) geçerse yanıt "veri yok" yanıtıdır;
  yalnızca eksi bir değer tutulurken `+50.000.000` geçerse de aynı.
- [ ] AC-3 — İşaretsiz `50.000.000` saklanan değer eksi olduğunda bugünkü gibi geçer ("50.000.000 TRY eksik"); işaret kuralı
  bunu bozmaz.
- [ ] AC-4 — İşaret sayılmayan biçimler bugünkü sonucu verir: `yıl-3` ve `Q3-2026` (solunda harf/rakam), `- 50.000.000` (sağında
  boşluk), `2026–2030` (orta çizgi). Sıfır için `-0` ve `+0` işaret denetimine takılmaz.
- [ ] AC-5 — Tek senaryolu asistan ve karşılaştırma asistanı AC-1..AC-4 için aynı sonucu verir (iki use case ile ayrı test).
- [ ] AC-6 — "Sekiz yüz yirmi milyon" saklanan 820.000.000 değerine eşit olduğunda yanıt verilir; "yüz milyon", "bir milyon",
  "iki bin" ya da "kırk beş" motorda olmayan bir değer olduğunda yanıt "veri yok" yanıtıdır.
- [ ] AC-7 — Çekim ekli ve büyük harfli biçimler de okunur: "yüz milyonu", "yüz milyonluk", "YÜZ MİLYON" motorda olmayan
  değerde reddedilir.
- [ ] AC-8 — Sıradan cümleler etkilenmez: "yüzde 20", "yüzünden", "binlerce", tek başına "bir", "altı ay", "yedi" yanıtı
  reddetmez (bilinen sınır, R-5; testle sabitlenir).
- [ ] AC-9 — `820 milyon` biçimi bugünkü gibi reddedilir (R-7); sözcük denetimi bunu değiştirmez.
- [ ] AC-10 — Hiçbir yeni günlük alanı, yanıt alanı ya da sağlayıcıya giden içerik eklenmez; "veri yok" yanıtında sayı ve
  referans bulunmaz (spec 0009 AC-2 aynen).
- [ ] AC-11 — Mevcut testlerde hiçbir assert değişmez ya da silinmez; yalnızca yeni testler eklenir (dokunulan mevcut test
  dosyası olursa plan bunu amendment olarak kaydeder).
- [ ] AC-12 — `docs/security.md` (ya da asistan sayı denetimini anlatan belge) işaret kuralını, sözcük kuralını ve bilinen
  sınırları (R-2, R-5, R-7, niteliksel iddialar) açıkça yazar.

## Self-critique (düşmanca okuyucu; bekleyen boşluklar ve önerilerim)
- G-1 — "Sayı sözcüğü öbeği" nerede biter? ("sekiz yüz yirmi milyon üç yüz bin" tek öbek; öbeği bölen bir sözcük ya da noktalama
  ayırır.) Öneri: plan sözcük listesi ve dilbilgisini belirler; spec yalnızca AC-6 örneklerini ve sınır kuralını (sayı sözcüğü
  olmayan her sözcük ya da noktalama öbeği bitirir) taahhüt eder.
- G-2 — `bin` ("bin" emri) ve `yüz` ("yüz" = surat/yüzmek) belirsizliği. Öneri: tek başına `yüz`/`bin` büyüklük sözcüğü olarak
  sayılır (para metninde başka anlamı çok düşük olasılık); yanlış ret görülürse B-31'e yazılır.
- G-3 — Artı işareti (`+`) bugün işlem işareti olarak da geçiyor (`3 + 5`). R-3 yalnızca bitişik ve solunda boşluk olan işareti
  işaret sayar; `+` sonrası boşluk bırakılan biçim bugünkü kurala gider. Öneri: aynen bırak.
- G-4 — Yüzde değeri (`%20` ↔ 0,20) için eksi işareti: oran negatif olamaz; `-%20` yalnızca işaret denetimine takılır. Öneri:
  ek kural yok.
- G-5 — AC sayısı 12 (>8–10). Öneri: tek spec (iki kavram aynı dosyada ve aynı test sınıflarında); kullanıcı isterse Q-1'in 2.
  seçeneğiyle bölünür.
- G-6 — Spec 0022 ile aynı dosya. Öneri: build'leri sıraya koy; 0022'nin ayırıcı kuralı `-` ile ilgili olduğundan R-3'ün sınırı
  (bitişik + solda boşluk) 0022 build'inden önce yeniden okunur.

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
