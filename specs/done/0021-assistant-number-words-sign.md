# Spec 0021 — Asistan sayı denetimi: sayının işareti ve sözcükle yazılmış sayılar (B-18, ilk yarı)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0021-plan.md`
- Self-critique: done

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
- R-1 — Açıkça işaretli sayı: bir sayının ilk rakamına bitişik yazılmış eksi işareti (`-`, `−` U+2212, tam genişlikli `－` U+FF0D ya da küçük `﹣` U+FE63; A-5) o sayının eksi,
  artı işareti (`+`) artı olduğunu söyler. İşaretli bir sayı yalnızca motorun ya da girdinin tuttuğu, aynı işarete sahip bir
  değere eşitse geçer: eksi işaretli sayı yalnızca eksi bir değere, artı işaretli sayı yalnızca artı bir değere eşit olabilir.
  Sıfırın işareti yoktur: `-0` ve `+0` sıfıra eşit sayılır.
- R-2 — İşaretsiz sayı bugünkü gibi mutlak değeriyle karşılaştırılır: saklanan değer eksi olsa bile "50.000.000 TRY eksik"
  gibi bir cümle geçer; yön sözcükle anlatılır ve niteliksel iddialar denetlenmez (kapsam dışı).
- R-3 — Rakama bitişik bir eksi ya da artı işareti, solunda harf ya da rakam yoksa işaret sayılır: solunda boşluk, satır başı,
  noktalama ya da simge (`:`, `=`, `*`, `|`, `(`, tırnak) olan `-50.000.000`, `Fark:-50.000.000`, `**-50.000.000**` işaretlidir
  (A-3). Solunda harf ya da rakam olan (`Q3-2026`, `yıl-3`) ya da sağında boşluk olan (`- 50.000.000`, madde işareti) tire
  işaret değildir ve o sayının davranışı bugünküyle aynı kalır. Orta çizgi (en dash, `–` U+2013), tire ve rakam çizgisi (U+2010 ile U+2012) işaret sayılmaz (bilinen sınır). Bugünkü "iki sayı
  arasındaki işlem işareti" kuralı aynen geçerlidir ve bu spec onu değiştirmez (spec 0022'nin konusu).
- R-4 — Sözcükle yazılmış sayı: metinde bir sayı sözcüğü öbeği (ör. "yüz milyon", "sekiz yüz yirmi milyon", "iki bin") bir
  değere çevrilir ve bu değer motorun ya da girdinin tuttuğu bir değere (mutlak değeriyle) eşit değilse yanıt "veri yok"
  yanıtıdır. Öbek şu hâllerde sayılır: büyüklük sözcüğü (`yüz`, `bin`, `milyon`, `milyar`, `trilyon`) içerirse ya da iki ya da
  daha fazla sayı sözcüğünden oluşursa. Sayı sözcükleri: sıfır, bir, iki, üç, dört, beş, altı, yedi, sekiz, dokuz, on, yirmi,
  otuz, kırk, elli, altmış, yetmiş, seksen, doksan, yüz, bin, milyon, milyar, trilyon. Bir değere çevrilemeyen öbek (ör. "iki üç
  ay", "yüz yüz") büyüklük sözcüğü içermiyorsa sayı sayılmaz ve yok sayılır; büyüklük sözcüğü içeriyorsa reddedilir (A-4).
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
  tek spec olarak tutuldu (bkz. Decisions).

## Decisions
- **Q-1 — karar:** seçenek 1. Büyüklük sözcüğü (`yüz`, `bin`, `milyon`, `milyar`, `trilyon`) ya da iki ya da daha fazla sayı
  sözcüğünden oluşan öbek bir değere çevrilip karşılaştırılır; tek başına küçük sayı sözcükleri (`bir`, `altı`, `yedi`)
  denetlenmez (R-4..R-6) — Nilay Cezik, 2026-12-10.
- **Q-2 — karar:** işaretsiz sayı bugünkü gibi mutlak değerle karşılaştırılır (R-2) — Nilay Cezik, 2026-12-10.
- **Q-3 — karar:** orta çizgi (en dash, `–`) eksi işareti sayılmaz (R-3) — Nilay Cezik, 2026-12-10.
- Self-critique G-1..G-6 önerileri olduğu gibi kabul edildi (Nilay Cezik, 2026-12-10, genel onay: PR aşamasına kadar). Split:
  önerilen iki spec; tek spec olarak tutuldu — Nilay Cezik, 2026-12-10, iki kavram aynı dosyada ve aynı test sınıflarında.

## Acceptance criteria
- [x] AC-1 — Saklanan değer eksi iken (ör. fark −50.000.000) yanıtta `-50.000.000` ya da `−50.000.000` (U+2212) geçerse yanıt
  verilir; saklanan değer artı iken (+50.000.000) `+50.000.000` geçerse yanıt verilir.
- [x] AC-2 — Yalnızca artı bir değer tutulurken yanıtta `-820.000.000` (ve `−820.000.000`) geçerse yanıt "veri yok" yanıtıdır;
  yalnızca eksi bir değer tutulurken `+50.000.000` geçerse de aynı. Aynı sonuç, işaretin solunda noktalama ya da simge olduğunda da
  geçerlidir: `**-820.000.000**`, `Fark:-75.000.000`, `| -75.000.000 |`, `=-820.000.000` (A-3).
- [x] AC-3 — İşaretsiz `50.000.000` saklanan değer eksi olduğunda bugünkü gibi geçer ("50.000.000 TRY eksik"); işaret kuralı
  bunu bozmaz.
- [x] AC-4 — İşaret sayılmayan biçimler bugünkü sonucu verir: `yıl-3` ve `Q3-2026` (solunda harf/rakam), `- 50.000.000` (sağında
  boşluk), `2026–2030` (orta çizgi). Sıfır için `-0` ve `+0` işaret denetimine takılmaz.
- [x] AC-5 — Tek senaryolu asistan ve karşılaştırma asistanı AC-1..AC-4 için aynı sonucu verir (iki use case ile ayrı test).
- [x] AC-6 — "Sekiz yüz yirmi milyon" saklanan 820.000.000 değerine eşit olduğunda yanıt verilir; "yüz milyon", "bir milyon",
  "iki bin" ya da "kırk beş" motorda olmayan bir değer olduğunda yanıt "veri yok" yanıtıdır.
- [x] AC-7 — Çekim ekli ve büyük harfli biçimler de okunur: "yüz milyonu", "yüz milyonluk", "YÜZ MİLYON" motorda olmayan
  değerde reddedilir.
- [x] AC-8 — Sıradan cümleler etkilenmez: "yüzde 20", "yüzünden", "binlerce", tek başına "bir", "altı ay", "yedi" yanıtı
  reddetmez (bilinen sınır, R-5; testle sabitlenir).
- [x] AC-9 — `820 milyon` biçimi bugünkü gibi reddedilir (R-7); sözcük denetimi bunu değiştirmez.
- [x] AC-10 — Hiçbir yeni günlük alanı, yanıt alanı ya da sağlayıcıya giden içerik eklenmez; "veri yok" yanıtında sayı ve
  referans bulunmaz (spec 0009 AC-2 aynen).
- [x] AC-11 — Mevcut testlerde hiçbir assert değişmez ya da silinmez; yalnızca yeni testler eklenir (dokunulan mevcut test
  dosyası olursa plan bunu amendment olarak kaydeder).
- [x] AC-12 — `docs/security.md` (ya da asistan sayı denetimini anlatan belge) işaret kuralını, sözcük kuralını ve bilinen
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
- G-5 — AC sayısı 12 (>8–10). Öneri: tek spec (iki kavram aynı dosyada ve aynı test sınıflarında); onaylandı.
- G-6 — Spec 0022 ile aynı dosya. Öneri: build'leri sıraya koy; 0022'nin ayırıcı kuralı `-` ile ilgili olduğundan R-3'ün sınırı
  (bitişik + solda boşluk) 0022 build'inden önce yeniden okunur.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 4 (Draft → Approved, A-3, A-4, A-5) |
| Fix rounds | 4 (fix-1 .. fix-4) |
| Review findings: real / noise / deferred | 14 / 6 / 3 (review round 1-4 ve VERIFY round 1; deferred: B-31) |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 (henüz yayında değil) |
