# Spec 0013 — Asistan: kaydedilen senaryo için doğrudan soru

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0013-plan.md`
- Self-critique: done

## Intent
Spec 0010 ile yönetici kayıtlı bir senaryoyu "Aç" ile açınca ona soru sorabiliyor. Ama yeni hesapladığı bir senaryoyu
kaydettiği anda soru soramıyor: önce kayıtlı listeden aynı senaryoyu bulup "Aç"ması gerekiyor. Başarı: bir hesabı
kaydeden yönetici, kaydın hemen ardından aynı ekranda o senaryo hakkında soru sorabilir; başka hiçbir şey değişmez.
Bilinçli olarak yapılmayanlar: sunucu davranışında değişiklik, kaydedilmemiş hesaplama için soru, asistanın görünümü ya da
yanıt kuralları (spec 0010 olduğu gibi kalır), kaydetme formunun değişmesi, birden çok senaryo hakkında soru.

Bu spec 0010'un "Constraints & out of scope" satırındaki "yeni kaydedilmiş senaryo için doğrudan soru" dışlamasını kaldırır;
0010'un hiçbir kabul ölçütü değişmez, bu yüzden `Supersedes` yoktur.

## Requirements
- R-1 — Bir hesaplama sonucu gösterilirken "Kaydet" başarılı olursa, sonucun altında "Asistana sor" bölümü (spec 0010'daki
  bölümün aynısı) kaydedilen senaryo için belirir. Sonuç tablosu, kaydetme formu (ad kutusu temizlenmiş) ve "kaydedildi"
  mesajı bugünkü gibi kalır; "Açıldı" bilgi satırı çıkmaz, kaydetme formu gizlenmez.
- R-2 — Bu bölümden sorulan soru, kaydetme isteğinin döndürdüğü senaryo kimliğiyle gider; soru, yanıt, etiketler, hatalar,
  sayaç ve her davranış spec 0010'daki gibidir (yeni bir davranış yoktur).
- R-3 — Kaydetme başarısız olursa (ad hatası, aynı ad, ağ, beklenmeyen hata) ilk kayıtta bölüm görünmez; daha önce başarılı bir kayıt varsa onun bölümü kalır (ekrandaki sonuç hâlâ o kaydedilmiş senaryodur) ve bugünkü hata mesajları
  değişmez.
- R-4 — Bölüm yalnızca kaydedilen senaryonun sonucu ekrandayken görünür: girdiler düzenlenip sonuç gizlenince ya da "Hesapla"
  yeniden basılıp sonuç kaydedilmemiş bir hesaplama haline gelince bölüm kalkar ve soru, yanıt ve hata temizlenir
  (spec 0010 R-1 ve R-7). Aynı sonuç başka bir adla yeniden kaydedilirse bölüm en son kaydedilen senaryoya bağlanır ve boş
  başlar.
- R-5 — Kaydetme yanıtı geç gelirse (girdiler düzenlendi, sonuç değişti ya da başka bir senaryo "Aç" ile açıldı) bölüm bu
  yanıtla açılmaz ve ekrandaki sonucun hangi senaryo hakkında sorulduğu değişmez.

## User experience
- **Akış:** Finansal Simülasyon sayfasında girdiler hesaplanır → sonuç görünür → senaryo adı yazılıp "Kaydet" → "kaydedildi"
  mesajı görünür ve sonucun altında "Asistana sor" bölümü belirir → soru yazılır, "Sor" → yanıt kartı (spec 0010).
- **Durumlar:** (1) kaydedilmemiş hesap: bölüm yok; (2) kaydediliyor: bölüm yok; (3) kaydedildi: boş bölüm ("0 / 500"),
  mesaj ve kaydetme formu görünür; (4) kaydetme hatası: bölüm yok, mevcut hata; (5) girdi düzenlendi ya da yeniden
  hesaplandı: bölüm yok; (6) yeniden kaydedildi: bölüm en son senaryoya bağlı ve boş.
- **Tasarım referansı:** yok — akış tasarımdır; spec 0010'daki bölüm olduğu gibi kullanılır, yeni görsel öğe yoktur.
- **Erişilebilirlik:** spec 0010'dakiyle aynı; odak kaydetme sonrasında taşınmaz, "kaydedildi" durumu bugünkü `status` rolüyle
  duyurulmaya devam eder.

## Constraints & out of scope
- Sensitive area: AI asistan yanıtları (docs/domain.md 3), Sentetik/gerçek veri ayrımı (2). Arayüz yanıtı sunucudan geldiği
  gibi gösterir; etiketler spec 0010'daki gibi her yanıtta görünür.
- Yalnızca `web/` katmanı değişir; sunucu, API sözleşmesi ve veritabanı değişmez.
- Kapsam dışı: kaydedilmemiş hesap için soru, kaydetme sonrası "Açıldı" görünümü ya da kaydetme formunun gizlenmesi,
  kaydetme sonrası odak taşıma, soru geçmişi, birden çok senaryo hakkında soru, yeniden hesaplamada kayıt bağını koruma
  (yeniden hesap kaydedilmemiş bir hesap sayılır).
- Split: önerilmedi; tek yetenek, 6 ölçüt.

## Acceptance criteria
- [x] AC-1 — Kaydetme başarılı olunca sonuç tablosunun altında "Asistana sor" bölümü ("Sorunuz" kutusu, "0 / 500" sayacı,
  "Sor") belirir; sonuç tablosu aynı rakamlarla durur, ad kutusu boşalır, "kaydedildi" mesajı görünür, kaydetme formu hâlâ
  vardır ve "Açıldı" bilgi satırı çıkmaz.
- [x] AC-2 — Bölümden gönderilen soru, kaydetme yanıtındaki kimlikle sunucuya gider (gövdede yalnızca kırpılmış soru, CSRF
  jetonu diğer çağrılardaki gibi); sahte sağlayıcıdan gelen yanıtta spec 0010'daki etiketler ("Sentetik (ÖRNEK VERİ)", "Örnek
  yanıt (sahte sağlayıcı)"), soru, metin ve referanslar görünür.
- [x] AC-3 — Kaydetme başarısızken (400 ad hatası, aynı ad dahil, ağ hatası, 500) ilk kayıtta bölüm görünmez ve bugünkü hata mesajı
  aynen görünür; kaydedilmemiş bir hesaplamada bölüm yoktur.
- [x] AC-4 — Kaydetmeden sonra bir girdi düzenlenince ya da "Hesapla" yeniden basılınca bölüm kalkar; sonuç aynı kayıtlı
  senaryo olarak geri gelmez; daha önce yazılmış soru, yanıt ve hata ekranda kalmaz.
- [x] AC-5 — Aynı sonuç ikinci bir adla kaydedilince bölüm boş başlar ve sorulan soru ikinci kaydın kimliğiyle gider.
- [x] AC-6 — Kaydetme yanıtı geç gelirse (araya girdi düzenlemesi ya da başka bir senaryonun "Aç" ile açılması girmişse)
  bölüm bu yanıt yüzünden açılmaz ve açılmış senaryonun bölümünün kimliği değişmez.
- [x] AC-7 — Değişmeyenler: "Aç" ile açılan kayıtlı senaryoda bölüm bugünkü gibi görünür ve "Açıldı" satırı çıkar; spec 0010'un
  tüm testleri ve mevcut kaydetme testleri değiştirilmeden yeşil kalır; soru ve yanıt kaydetme sonrasında da adres satırına
  ve tarayıcı depolamasına yazılmaz.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 1 after approval (A-1: a same-name or refused save is a 400 field error, not 409; after a successful save a failed second save leaves the first save's section visible) |
| Fix rounds | 2 (fix-1 one line of code and tests, fix-2 test-only) |
| Review findings: real / noise / deferred | 6 / 4 / 0 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |

## Self-critique (hostile reader)
- G-1 (iki kez kaydetme): aynı sonuç iki adla kaydedilirse hangi senaryoya sorulduğu belirsiz kalırdı. Karar: bölüm en
  son kaydedilene bağlanır ve boş başlar (R-4, AC-5). İki kaydın rakamları aynıdır, yani yanıtın içeriği değişmez.
- G-2 (geç kaydetme yanıtı): kaydetme beklenirken girdiler düzenlenir ya da başka bir senaryo açılırsa yanıt yanlış sonuca
  bağlanırdı. Karar: yanıt yalnızca kaydı başlatan girdilerle ekrandaki sonuç aynıysa ve ekranda "Aç" ile açılmış başka bir
  senaryo yoksa kullanılır (R-5, AC-6).
- G-3 (yeniden hesaplama kayıt bağını koparır): "Hesapla" yeni bir kaydedilmemiş hesap üretir; bağı korumak rakamların
  gerçekten kaydedilenle aynı olduğunu ayrıca kanıtlamayı gerektirirdi. Karar: bağ kopar, bölüm kalkar (R-4, AC-4). Tek
  tıkla "Aç" ile geri gelir.
- G-4 (açık karar — kaydetme formu): kaydedilen senaryoyu tam "açılmış" saymak (Açıldı satırı, kaydetme formunun
  gizlenmesi) mevcut kaydetme ve açma davranışını ve testlerini değiştirirdi, tekrar kaydetmeyi de engellerdi. Karar:
  yalnızca asistan bölümü eklenir, kaydetme formu ve mesajlar olduğu gibi kalır (R-1, AC-1, AC-7); onay bekliyor.
- G-5 (kayıt başarılı, liste yenilenemedi): kayıtlı liste yüklenemese bile kayıt yapılmıştır; bölüm listeye değil kaydetme
  yanıtındaki kimliğe bağlıdır ve görünür (R-1).
- G-6 (etiketler ve kaynak): sunucu kaydedilen senaryoyu her zaman `Synthetic` yazar ve etiketler yanıttan gelir; yeni bir
  yol açılmadığı için etiketleri atlamak mümkün değildir, AC-2 etiketleri kaydetme sonrası yolda da sınar.
- G-7 (odak): kaydetme sonrası odağı bölüme taşımak ek bir davranış ve ek ölçüt olurdu; kapsam dışı bırakıldı.

Evidence notes: CHECK GREEN (full, 8 steps, 137 s) at fix-2 @04d3faf (Web 142, Application 133, Architecture 109, Simulation 33, Web integration 95); the commits since are plan docs and a merge of main, which CI checks. The diff is only web/ and specs/. VERIFY broke the page on purpose in a copy outside the repo (panel before the save answer or on a failed save, a wrong id, the epoch counter, each of the three 'another scenario opened' layers alone and in pairs, clearing of the saved id, the panel key, a failed second save, storage and address writes, the labels) and ran nine exploratory scenarios (none bound the wrong id). Two gaps (edit then undo before the late save answer, no section while the first save is pending) were closed in fix-2 with the mutations red. The three 'another scenario opened' layers cover each other: only removing the `!current.openedId` check together with the priority swap is caught; each alone stays green (documented defense in depth). The panel asks the fake provider only; the real provider, comparison questions and real data are separate specs.
