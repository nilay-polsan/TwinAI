# Spec 0016 — Asistan: karşılaştırma soruları

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0016-plan.md`
- Self-critique: done

## Intent
Yöneticiler 2 ile 5 kayıtlı senaryoyu yan yana karşılaştırırken "hangi senaryo 5. yılda daha yüksek?" ya da "A ile B arasındaki
fark ne kadar?" diye sormak istiyor. Bugün asistan tek bir senaryo hakkında yanıt verebiliyor (spec 0009). Bu spec aynı
asistanı, seçilen senaryoların kendi girdileri, kayıtlı motor sonuçları ve motorun karşılaştırma farkı üzerinden yanıtlar
verecek şekilde genişletir. Kural aynı kalır: asistan sayı üretmez; yanıttaki her sayı seçilen senaryoların ya da
karşılaştırmanın elinde olan bir değere eşit olmak zorundadır, aksi hâlde sabit "bu soruyu yanıtlayacak veri yok" yanıtı gider.
Yalnızca `Synthetic` veri sağlayıcıya gider; seçilen senaryolardan biri `Real` ise hiçbiri gitmez. Sağlayıcı senaryo adlarını
görmez, yalnızca "Senaryo A, B, C…" etiketlerini görür. Bilinçli yapılmayanlar: arayüz (ayrı spec), gerçek sağlayıcı, gerçek
veri, referans senaryoyu seçtirmek, sohbet geçmişi.

## Requirements
- R-1 — Giriş yapmış bir kullanıcı, 2 ile 5 kayıtlı senaryoyu ve tek bir soruyu verir; yanıt alır. Yanıt: metin, dayandığı
  sayıların listesi (hangi senaryo etiketi, hangi yıl, hangi rakam, değer), veri kaynağı etiketi ve sağlayıcının adı. Soru tek
  turdur: önceki sorular hatırlanmaz. Seçilen ilk senaryo karşılaştırmanın referansıdır (spec 0002'deki fark ona göre alınır).
- R-2 — Seçilen senaryolara "Senaryo A", "Senaryo B"… etiketleri seçim sırasıyla verilir (A referanstır). Etiketler yalnızca
  harf içerir. Sağlayıcıya ve yanıta senaryonun adı ya da kimliği gitmez.
- R-3 — İzinli sayılar kümesi, seçilen her senaryonun girdi değerleri (oran yüzde gösterimiyle birlikte) ve kayıtlı sonuçları
  (1, 3 ve 5. yıl için taban, senaryo, taban farkı) ile motorun referansa göre karşılaştırma farklarıdır; yıl numaraları
  olarak yalnızca kayıtlı yıllar (1, 3 ve 5) kabul edilir ("7. yıl" geçersizdir, 0009'daki gibi; A-1). Yanıt metnindeki her sayı bu kümedeki bir değere **değer olarak** eşit olmak zorundadır (0009'daki yazım,
  bin ayracı ve işlem işareti kuralları aynen geçerlidir). Kümede olmayan bir sayı (seçilmemiş bir senaryonun değeri,
  iki senaryo arasında hesaplanmış ama motorun vermediği bir fark, oran, yüzde artış) geçersizdir.
- R-4 — Sağlayıcı her dayanak için hangi senaryonun hangi yılının hangi rakamına dayandığını bildirir; her dayanak o etiketli
  senaryonun kayıtlı sonucuna (ya da referanssız senaryolar için motorun karşılaştırma farkına) eşit olmak zorundadır. Hiç
  dayanak göstermeyen, bilinmeyen bir etiket ya da uyuşmayan bir değer bildiren yanıt geçersizdir.
- R-5 — Geçersiz yanıt yerine kullanıcıya sağlayıcının metni değil, sabit "bu soruyu yanıtlayacak veri yok" yanıtı gider
  (sayı ve referans yok), tıpkı spec 0009'daki gibi.
- R-6 — Seçilen senaryolardan biri `Real` ise istek açık bir ret yanıtıyla reddedilir ve sağlayıcı hiç çağrılmaz; diğerleri
  `Synthetic` olsa da bir kısmı gönderilmez (ADR 0003).
- R-7 — Sağlayıcıya yalnızca soru metni, etiketler, her senaryonun girdi değerleri ve motor sonuçları ile motorun karşılaştırma
  farkları gider. Ad, kimlik, kullanıcı bilgisi ya da başka veri gitmez.
- R-8 — Soru boş ya da yalnızca boşluk olamaz, en çok 500 karakter olabilir. Senaryo seçimi spec 0002'deki kurallara uyar
  (en az 2, en çok 5, tekrar yok, geçerli kimlik); var olmayan senaryo "bulunamadı" yanıtı verir. Anonim erişim yoktur.
- R-9 — Sağlayıcı hata verir ya da zaman aşımına uğrarsa kullanıcı iç ayrıntı içermeyen bir hata yanıtı alır, kısmi yanıt
  gitmez. Çok uzun bir sağlayıcı metni gösterilmez (0009'daki üst sınır).
- R-10 — Asistan salt okunurdur: senaryolar ve karşılaştırma değişmez, hiçbir şey kaydedilmez; soru ve yanıt metni
  veritabanına yazılmaz ve günlüğe girmez.
- R-11 — Bu dilimdeki tek sağlayıcı çevrimdışı sahte (fake) istemcidir ve yanıt hangi sağlayıcıdan geldiğini söyler. Tek
  senaryolu asistan ve mevcut karşılaştırma ucu davranışlarını korur; tek istisna null dayanak sertleştirmesidir (A-2).

## User experience
none — no user interface. (Bu spec yalnızca Application ve API'yi kapsar; karşılaştırma ekranındaki soru kutusu ayrı bir
spec'tir.)

## Constraints & out of scope
- Sensitive area: AI asistan yanıtları (docs/domain.md 3), Sentetik/gerçek veri ayrımı (2), Dış servislere veri gönderimi (5).
- Karar: kapsam Application + kimlik doğrulamalı API ucu (ayrı bir karşılaştırma-sorusu ucu, tek senaryolu uç değişmez);
  referans her zaman seçilen ilk senaryodur, seçtirilmez — varsayılan önerildi (self-critique G-9).
- Kapsam dışı: arayüz; gerçek LLM sağlayıcısı ve ürün seçimi (ADR 0003); `Real` verinin gönderimi; referans senaryoyu
  seçtirme; sohbet geçmişi ve saklama; maliyet, kota ve hız sınırı; yanıt metninin hangi senaryoya hangi sayıyı atfettiğinin
  doğrulanması (G-1); sayı denetiminin bilinen sınırları (specs/backlog.md B-18) bu ucu da kapsar ve aynen sürer.
- Plan'a bırakılan kararlar: yeni uç ve gövde biçimi; sağlayıcı portunun karşılaştırma için genişlemesi (G-7); referanssız
  senaryolar için farkın hangi sınıftan alınacağı (motorun karşılaştırma işlevi, Application'da aritmetik yok).

## Acceptance criteria
- [x] AC-1 — İkisi de `Synthetic` 2 senaryo ve geçerli bir soru için yanıt gelir: metin, dayanak listesi (etiket, yıl, rakam,
  değer), veri kaynağı `Synthetic`, sağlayıcı adı `fake`, `hasData` doğru. Her dayanak değeri o etiketli senaryonun kayıtlı
  sonucuna (ya da referanssız senaryoda motorun karşılaştırma farkına) eşittir. 5 senaryoyla da çalışır.
- [x] AC-2 — Sağlayıcı metninde seçilen senaryolarda bulunmayan bir sayı (ör. `777.777.777`) varsa kullanıcıya sabit "veri yok"
  yanıtı gider (sayı ve referans yok).
- [x] AC-3 — Seçilmemiş ama kayıtlı bir senaryonun değeri, iki senaryo arasında motorun vermediği bir fark (ör. Senaryo B ile
  C'nin farkı) ve bir oran yanıt metninde geçerse "veri yok" yanıtı gider; seçilen herhangi bir senaryonun kayıtlı değeri
  ve motorun referansa göre farkı ise kabul edilir.
- [x] AC-4 — Dayanak göstermeyen yanıt, bilinmeyen bir etiket (`Senaryo Z`) bildiren yanıt ve değeri kayıtlı sonuçla
  uyuşmayan yanıt "veri yok" yanıtına döner.
- [x] AC-5 — Seçilenlerden biri `Real` ise (diğerleri `Synthetic` olsa da) istek açık kodla (`assistantRealData`) reddedilir ve
  sağlayıcı çağrı sayısı sıfırdır.
- [x] AC-6 — Sağlayıcıya giden içerik yalnızca soru, etiketler (A referans, seçim sırasıyla), her senaryonun girdileri ve
  motor sonuçları ile karşılaştırma farklarıdır: senaryo adı, kimlik ya da kullanıcı yoktur, etiketler rakam içermez.
- [x] AC-7 — Boş ya da yalnızca boşluk soru ve 501 karakterlik soru hata verir (alan `question`), tam 500 karakter kabul edilir;
  1 ya da 6 kimlik, tekrarlı kimlik ve geçersiz kimlik spec 0002'deki kodlarla `ids` alanında hata verir; var olmayan
  senaryo "bulunamadı" verir; girişsiz istek 401, CSRF'siz istek 400 alır.
- [x] AC-8 — Sağlayıcı hata verirse ya da zaman aşımına uğrarsa 503 ve kod `assistantUnavailable`, iç ayrıntı içermez, kısmi
  yanıt yoktur; 4000 karakteri aşan sağlayıcı metni "veri yok" yanıtına döner.
- [x] AC-9 — Soru sorulduktan sonra senaryolar ve karşılaştırma değişmez; soru ve yanıt metni günlükte ve depoda bulunmaz.
- [x] AC-10 — Değişmeyenler: tek senaryolu asistan ucu ve karşılaştırma ucu mevcut testlerle yeşil kalır; mevcut hiçbir assert
  değişmez, yalnızca bir yeni test eklenir ve null dayanak davranışı sertleştirilir (A-2).

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 2 (A-1, A-2) |
| Fix rounds | 2 (fix-1 VERIFY round 1; fix-2 review round 2, test only) |
| Review findings: real / noise / deferred | 8 / 11 / 0 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 (not released) |

## Self-critique
- G-1 — Atıf doğrulanmaz. Sayı denetimi kümenin tamamına bakar: sağlayıcı "Senaryo B 820.000.000 TRY'ye ulaşır" derken A'nın
  değerini yazsa sayı kümede olduğu için geçer; hangi senaryoya atfedildiği metinde doğrulanmaz, yalnızca yapılandırılmış
  dayanaklar etiketle birlikte denetlenir. Garanti: "metinde seçilen senaryoların elinde olmayan sayı yok", "hangi sayı hangi
  senaryonun" değil. Kapsam dışına yazıldı; gerçek sağlayıcı spec'inde yapılandırılmış yanıtla (B-18) ele alınır.
- G-2 — Seçilmemiş senaryoların değerleri sızmamalı: izinli küme yalnızca seçilenlerden kurulur (AC-3 seçilmemiş bir kayıtlı
  senaryonun değeriyle sınanır).
- G-3 — Etiketler harf içerir ("Senaryo A"); "Senaryo 1" gibi bir etiket sayı denetimini ve yıl numaralarını karıştırırdı.
  Etiket seçim sırasından türer, aynı istekte tutarlıdır; adlar sağlayıcıya hiç gitmez.
- G-4 — "Fark" iki ayrı şeydir: senaryonun kendi taban farkı (0009'da var) ve motorun referansa göre karşılaştırma farkı
  (spec 0002). İkisi izinlidir; iki referanssız senaryo arasındaki fark ve oranlar motorun çıktısı olmadığı için reddedilir.
  Application'da aritmetik yapılmaz (docs/architecture.md yasak bağımlılık 5): fark motorun karşılaştırma işlevinden gelir.
- G-5 — `Real` içeren karma seçim tümden reddedilir; `Real` olmayanları göndermeye devam etmek yok (AC-5). İstek sırası:
  soru ve seçim kuralları, sonra bulunamadı, sonra `Real`; hiçbir hatada sağlayıcı çağrılmaz.
- G-6 — Dayanak sayısı büyür (5 senaryo × 3 yıl × 4 rakam, artı farklar); istem boyutu küçüktür ama zaman aşımı ve yanıt üst
  sınırı aynı kalır (AC-8).
- G-7 — Sağlayıcı portunun genişlemesi (yeni yöntem ya da ikinci arayüz) mevcut sahte istemci ve test çiftlerini etkiler; bu
  teknik karar plana bırakıldı, davranış spec'te yazılı.
- G-8 — Sahte istemci karşılaştırma için sabit bir Türkçe yanıt verir (her senaryonun son yıl senaryo fonunu etiketiyle
  anar) ve ancak kayıtlı değerleri kullanır; "hangisi yüksek" yorumu yapmaz (hesap gerektirir). Gerçek yorum gerçek
  sağlayıcıyla gelir.
- G-9 — Referans seçtirilmez, ilk seçilen referanstır; arayüz spec'i gerekirse referans alanını ekler (açık karar, spec onayında
  sorulur).
- G-10 — Aynı değere sahip iki senaryo sorun değildir (küme değer bazlı); etiketli dayanaklar ayrı ayrı denetlenir.
