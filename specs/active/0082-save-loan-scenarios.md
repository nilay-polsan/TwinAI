# Spec 0082 — Borç senaryosu kaydetme (Borçlanma girdilerini adlandırıp sunucuda saklama)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0082-plan.md`
- Self-critique: done
- Source: kullanıcı isteği "hepsine başla" (Nilay Cezik, 2026-12-29), öneri "E: borç senaryosunu kaydetme"
- Sensitive area: Üye kişisel verisi (KVKK) — senaryo adı serbest metindir, kişi adı taşıyabilir (docs/domain.md, hassas alan 4); Gerçek veri entegrasyonu: kimlik, yetki ve sahiplik (hassas alan 6)

> Onay: Nilay Cezik, 2026-12-29 (kalıcı onay + 11 açık soruya "önerinle devam"; kararlar aşağıda "Kararlar" bölümünde). Kapsam yalnızca sunucu tarafıdır; ekran ayrı izleyen spec'tir.

## Intent
Borçlanma ekranındaki hesap girdilerini (anapara, oran ve dönemi, vade, yöntem, faiz türü, isteğe bağlı başlangıç tarihi) bir adla kaydedip sonra listeden yeniden açabilmek ve silebilmek. Bugün girdiler yalnızca sekme açıkken hatırlanıyor (spec 0063, `sessionStorage`); sekme kapanınca ya da çıkışta kayboluyor. Başarı: kullanıcı bir borç varsayımını adlandırıp saklar, başka gün/oturumda açar ve aynı planı yeniden hesaplatır; başka kullanıcının kaydını göremez ve silemez. Bilinçli olarak yapılmayan: hesap sonucunun saklanması (girdiler saklanır, sonuç mevcut motorla yeniden hesaplanır), paylaşım, yeniden adlandırma, Simülasyon senaryolarına dokunma.

## Mevcut durumun analizi (koddan okundu)

Simülasyon senaryosu uçtan uca (`mevcut örüntü`):
- Kullanım senaryosu `src/Twin.Application/SaveScenarioUseCase.cs:12-42`: ad `ScenarioNameRules.Normalize` ile doğrulanır (`:16`), sonuç girdiden **sunucuda yeniden hesaplanır** (`:17`, istemciden alınmaz), değişmez bir anlık görüntü olarak saklanır (BR-6, `:6-8`), aynı ad asla üzerine yazılmaz (`:39-41`).
- Ad kuralları `src/Twin.Application/ScenarioNameRules.cs:15-36`: kırp, boş olamaz, en çok 100 karakter, denetim karakteri/eşlenmemiş vekil yok, görünmez biçim karakteri yok (`nameRequired`, `nameTooLong`, `nameInvalidCharacters`, `nameInvisibleCharacters`); sınıf `internal`, aynı derlemedeki yeni kullanım senaryosu yeniden kullanabilir.
- Port `src/Twin.Application/IScenarioRepository.cs:6-17` (`TryAddAsync`, `ListAsync`, `GetAsync`, `GetManyAsync`); **silme, yeniden adlandırma ve sahip yok**.
- Kalıcılık `src/Twin.Infrastructure/Persistence/TwinDbContext.cs:19-40` ve `ScenarioRepository.cs:10-43`: tablo `scenarios`, **`Name` üzerinde genel benzersiz dizin** (`:24`), sahip sütunu yok; benzersizlik ihlali `23505` yakalanıp `false` döner (`ScenarioRepository.cs:38-42`). Tek göç `20261201110443_InitialCreate`. Parasal sütunlar `numeric(38,6)` (`TwinDbContext.cs:11`, "nothing is rounded on save" iddiası motorun en ince sonucuna dayanır).
- Uç noktalar `src/Twin.Web/Api/ApiEndpoints.cs:60-66` (`POST /api/scenarios`, 201), `:68-69` (liste), `:103-109` (aç, 404). **Silme ucu yok.** Hepsi `/api` grubunda: CSRF filtresi tüm durum değiştiren isteklerde (`:18`, `:221-240`), oturum gerekli (`src/Twin.Web/Program.cs:78-79` varsayılan politika `RequireAuthenticatedUser`).
- Kimlik: tek hesap, oturumda sabit `Admin` rolü (`ApiEndpoints.cs:212`); kullanıcı kimliği `ClaimTypes.NameIdentifier` taşıyor (`:211-213`). Senaryolar bugün **tüm girişli kullanıcıya açık** (sahip kavramı yok); tek hesap olduğu için pratikte sorun değil, çok kullanıcılı geçişte (ADR 0002: kurumsal OIDC) sorun olur.
- Ön yüz: `web/src/lib/api.ts:268-270` (`saveScenario`, `listScenarios`, `openScenario`), kayıtlı liste ve kayıt formu Simülasyon sayfasında (`web/src/pages/SimulationPage.tsx:200-267`); Borçlanma'nın hafızası `web/src/lib/loanFormMemory.ts:5-87` (`sessionStorage`, yalnızca yazılan metin; spec 0063; 401'de ve girişte silinir, spec 0067).
- Borç girdileri `src/Twin.Application/LoanRequest.cs:12`: `PrincipalTry`, `Rate` (oran olarak, `"0.03"`), `RatePeriod`, `TermMonths`, `Method`, `Side`, `StartDate?`, `InterestKind?`; hesap `/api/loan/schedule` ile yapılır (`ApiEndpoints.cs:42-46`). `Side` arayüzden kaldırıldı (spec 0057), sabit `lender` gider.
- Güvenlik kuralları: gövde en çok 16 KiB (spec 0012), loglarda finansal parametre ve kullanıcı girdisi yazılmaz, `/api` istek satırı filtresi (`docs/security.md`), sentetik aşamada kişisel veri yok (`docs/security.md`, "Veri ve gizlilik").

Çıkarımlar (spec'e yön verdi):
1. Simülasyon örüntüsü **sahipsizdir ve silmesizdir**. Aynen kopyalamak yeni tabloyu da sahipsiz yapar; çok kullanıcılı geçişte göç ve sızıntı riski doğar (IDOR).
2. `numeric(38,6)` oran ve para sütunu için **yuvarlama tuzağıdır**: borç oranı oran olarak çok ondalıklı olabilir (`"0.0123456789…"`); sütun 6 ondalığa yuvarlarsa kayıt değişir. Girdiler **metin** olarak saklanırsa gidiş-dönüş birebir olur.
3. Kullanıcı başına kayıt sınırı yok; borç kaydı serbest bırakılırsa tablo sınırsız büyür.

## Requirements
- Giriş yapmış kullanıcı geçerli bir borç girdisini bir adla kaydedebilir; sunucu girdiyi mevcut borç doğrulamasıyla (spec 0044/0045/0054/0058 kuralları) denetler, geçersizse hiçbir şey saklamaz.
- Kullanıcı kendi kayıtlarını listeleyebilir (ad, oluşturulma zamanı; en yeni önce), birini açıp girdilerini aynen geri alabilir ve silebilir.
- Başka kullanıcının kaydı görünmez, açılamaz, silinemez; varlığı bile sızmaz.
- Hesap sonucu saklanmaz: kayıt açılınca plan mevcut motorla yeniden hesaplanır (ön yüz hesap yapmaz).
- Ad kuralları Simülasyon senaryo adıyla aynıdır.

## User experience
none — bu spec yalnızca sunucu tarafı (API, kalıcılık, yetki). Ekran ayrı bir izleyen spec'tir (bkz. açık soru 9). İzleyen spec'in taslağı (bu spec onaylanırsa yazılacak):
- Flow: Borçlanma'da sonuç gösterilirken "Kaydet" alanı (ad + düğme); altında "Kayıtlı borçlar" listesi (ad, tarih, "Aç", "Sil"). "Aç" formu kayıtlı girdilerle doldurur ve planı mevcut `/api/loan/schedule` ile hesaplatır; sessionStorage hafızası (spec 0063) açılan girdilerle güncellenir.
- States: liste boş, yükleniyor, liste hatası, kayıt başarılı, ad dolu, sınır doldu, doğrulama hatası, açılan kayıt silinmiş (404), silme onayı.
- Accessibility: etiketli ad alanı, listede düğmelerin erişilebilir adları (hangi kaydın "Aç/Sil"i), axe testleri (spec 0076) yeni durumları da tarar, metin ≥ slate-700.
- Design reference: none — Simülasyon'daki kayıtlı senaryo akışı tasarımdır.

## Constraints & out of scope
- Mimari: Domain yalnızca ilkel değer taşır (docs/architecture.md); yeni kayıt `Twin.Domain` + `IXRepository` portu + `Twin.Infrastructure` + `Twin.Web` uç noktası, mevcut senaryo katmanlamasıyla aynı. BR-1 (yalnız `decimal`, metinden ayrıştırma), BR-5 (sistem saati yalnızca `TimeProvider` ile, `CreatedUtc` için).
- Gövde sınırı 16 KiB geçerli (kayıt gövdesi 1 KiB'ı geçmez).
- Loglarda ad ve girdi değerleri yazılmaz.
- **Kapsam dışı:** hesap sonucu/plan anlık görüntüsü saklama; yaşlandırma, ek ödeme, gecikme faizi girdilerinin kaydı (V1 yalnızca 7 plan girdisi, bkz. soru 2); yeniden adlandırma; paylaşım ve dışa aktarma dosyası; Simülasyon senaryolarına sahip ekleme/silme (ayrı iş, bkz. riskler); denetim izi (ADR 0002 gerçek veri aşaması); toplu içe aktarma; arayüz (ayrı spec).

## Mimari ve veri modeli taslağı (plan bunu kesinleştirir; burada yalnızca karar noktaları)
- **Tablo `loan_scenarios`:** `Id` (uuid, PK), `OwnerId` (metin; `AspNetUsers.Id` ile aynı tip; **zorunlu**), `Name` (≤100), `CreatedUtc` (timestamptz), `Source` (`Synthetic`), `PrincipalTry`, `Rate`, `RatePeriod`, `TermMonths`, `Method`, `InterestKind`, `StartDate?`. Tutar/oran/vade **metin sütunlarıdır** (`varchar(64)`; doğrulanmış girdinin kanonik değer metni: değer birebir, sondaki sıfırlar atılır, yuvarlama yok; ham metin saklanmaz çünkü baştaki sıfırlarla uzunluğu sınırsızdır). Benzersiz dizin `(OwnerId, Name)`; sıralama için dizin `(OwnerId, CreatedUtc)`.
- **Göç:** `AddLoanScenarios` (ikinci göç; yalnızca yeni tablo ekler, mevcut tablolara dokunmaz), `TwinDbContextModelSnapshot` güncellenir; açılışta `Database:MigrateOnStartup` ile uygulanır; mevcut veritabanında geri alınabilir (`Down`).
- **Uç noktalar** (hepsi `/api` grubunda: oturum + CSRF):
  - `POST /api/loan-scenarios` gövde `{ name, input }`, `input` = `LoanRequest` biçimi (`principalTry`, `rate`, `ratePeriod`, `termMonths`, `method`, `interestKind?`, `startDate?`; `side` alınmaz) → `201` + `{ id, name, createdUtc, source, input }`.
  - `GET /api/loan-scenarios` → `200` `[{ id, name, createdUtc }]`, yalnızca çağıranın kayıtları, en yeni önce.
  - `GET /api/loan-scenarios/{id}` → `200` aynı kayıt, ya da `404` (yok **ya da başkasının**: ayırt edilemez).
  - `DELETE /api/loan-scenarios/{id}` → `204`, ya da `404` (yok ya da başkasının).
- **Kullanım senaryoları:** `SaveLoanScenarioUseCase` (ad kuralı + `LoanScheduleUseCase` doğrulaması + sınır + `TryAdd`), `LoanScenarioQueries` (liste, aç), silme; sahip kimliği uç noktada `ClaimTypes.NameIdentifier`'dan okunur ve kullanım senaryosuna parametre olarak verilir (kimlik istek gövdesinden **asla** gelmez).
- **Hata kodları** (`InputErrorCodes`, 400 doğrulama biçimi; Simülasyon senaryo kaydındaki gibi): `nameRequired`, `nameTooLong`, `nameInvalidCharacters`, `nameInvisibleCharacters`, `nameTaken`, girdi alanı hataları (mevcut borç kodları), yeni `loanScenarioLimit` (alan `name`) sınır dolduğunda; `404` için mevcut `notFound`.
- **Eşzamanlılık:** aynı ad yarışı benzersiz dizin ihlali (`23505`) ile `nameTaken`; sınır denetimi sayım + ekleme arasında yarışabilir (sınırı bir iki kayıt aşmak kabul mü, yoksa işlem içinde sayım mı: plan kararı, bkz. riskler).

## Alternatifler ve maliyetleri
| Seçenek | Ne | Artı | Eksi | Tahmini boyut |
|---|---|---|---|---|
| **A. Yalnızca tarayıcı (`localStorage`)** | Ad + girdiler tarayıcıda; sunucu yok | Sunucu, göç ve yetki işi yok; kişisel veri sunucuya gitmez | Cihaza/tarayıcıya bağlı, önbellek silinince gider, ortak bilgisayarda sonraki kullanıcı görür (çıkışta temizleme gerekir), cihazlar arası yok, XSS ile okunur | Küçük (yalnızca ön yüz) |
| **B. Sunucuya kayıt (bu spec)** | Yeni tablo, 4 uç nokta, sahip denetimi | Cihazlar arası, oturum sonrası, merkezi sınır ve silme, yetki sunucuda | Göç, yetki/IDOR yüzeyi, kişisel veri sorusu, KVKK, daha çok test | Orta-büyük: backend (bu spec) + arayüz (ayrı spec) |
| **C. JSON dosyası dışa/içe aktarma** | İndirilen `.json` dosyası, geri yükleme | Sunucu yok, KVKK yok, kullanıcı kontrolünde | Dosya yönetimi kullanıcıda, doğrulama/enjeksiyon riski içe aktarmada | Küçük (ön yüz); B'yi tamamlayabilir |

Öneri: **B**, gerekirse **C** sonradan ayrı küçük spec.

## Acceptance criteria
Yalnızca bu spec'in (sunucu tarafı) kriterleri. Sayı 8-10'u aştığı için **arayüz ayrı spec'e bölünür** (bkz. soru 9).

- [ ] AC-1 — `POST /api/loan-scenarios` geçerli ad ve geçerli borç girdisiyle `201` döner; yanıt `id`, `name` (kırpılmış), `createdUtc`, `source` (`Synthetic`) ve kaydedilen girdiyi taşır; plan/sonuç alanı yoktur.
- [ ] AC-2 — Geçersiz borç girdisi (aralık dışı, bilinmeyen yöntem/dönem/faiz türü, bozuk tarih) `400` ile, `/api/loan/schedule`'ın verdiği alan hata kodlarıyla reddedilir; hiçbir şey saklanmaz.
- [ ] AC-3 — Ad kuralları Simülasyon senaryo adıyla aynıdır (kırpma, boş, > 100, denetim karakteri, görünmez biçim karakteri) ve ad temizlenmez, reddedilir.
- [ ] AC-4 — Aynı kullanıcıda aynı ad ikinci kez `nameTaken` ile reddedilir ve ilk kaydın üzerine yazılmaz; **başka kullanıcı** aynı adı kullanabilir.
- [ ] AC-5 — `GET /api/loan-scenarios` yalnızca çağıranın kayıtlarını, en yeni önce, `{ id, name, createdUtc }` olarak verir; başka kullanıcının kaydı listede yoktur.
- [ ] AC-6 — `GET /api/loan-scenarios/{id}` kaydedilen girdiyi **değer olarak birebir, metin olarak** döner (ör. oran `"0.123456"` 6 ondalık yuvarlanmaz, `"0.0300"` `"0.03"` okunur, `startDate` aynı); 6 ondalıktan fazla oran motor tarafından reddedilir ve hiçbir şey saklanmaz; yeniden başlatma sonrasında da aynıdır.
- [ ] AC-7 — Başka kullanıcının kaydını açmak ya da silmek `404` verir (var olmayan kimlikle aynı yanıt); kayıt değişmez.
- [ ] AC-8 — `DELETE /api/loan-scenarios/{id}` kendi kaydını siler (`204`), sonra aç `404`, liste kaydı içermez; aynı adla yeniden kaydetmek mümkündür.
- [ ] AC-9 — Kullanıcı başına kayıt sınırı (50) dolunca `loanScenarioLimit` ile reddedilir; silince yeniden kaydedilebilir.
- [ ] AC-10 — Tüm uç noktalar oturum ister (anonim 401) ve `POST`/`DELETE` geçerli CSRF belirteci ister; ad ve girdi değerleri hiçbir günlük satırında yazılmaz.
- [ ] AC-11 — `PB`: Simülasyon senaryo uçları (`/api/scenarios*`), `/api/loan/*` uçları ve gövde sınırı davranışı değişmez; mevcut testlerin hiçbir assert'i değişmez.

## Definition of Done
- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done (hassas alan: **her düzeltme diff'i** yeniden review); real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated: `docs/security.md` (yeni uçlar, sahiplik, sınır, kişisel veri notu), `docs/domain.md` (yeni terim ve BR), `docs/architecture.md` gerekiyorsa
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## En büyük riskler
1. **Sahiplik/IDOR:** Simülasyon örüntüsü sahipsiz; yeni tabloyu da sahipsiz kopyalamak çok kullanıcılı geçişte (ADR 0002) kimlik sızıntısı ve zor bir göç demektir. Öneri: `OwnerId` baştan zorunlu, her okuma/silme sahibe göre süzülür, başkasının kaydı `404`. Test: iki gerçek kullanıcı (Identity) ile.
2. **Yuvarlama tuzağı:** `numeric(38,6)` (mevcut senaryo sütunları) oranı sessizce 6 ondalığa yuvarlar. Öneri: girdileri **metin** sakla; AC-6 bunu sabitler.
3. **Kişisel veri (KVKK, hassas alan 4):** ad serbest metin; "Ahmet Yılmaz kredisi" gibi bir ad kişi verisi olur. Borç parametreleri tek başına kişi taşımaz, ama ad taşıyabilir. Sentetik aşamada kişisel veri yok kuralı (`docs/security.md`) ile gerilim: arayüzde "Ada kişisel veri yazmayın" uyarısı ve loglara yazmama ile hafifletilir; gerçek veri aşamasında KVKK sorumlusu görüşü ADR 0002'nin tetikleyicisidir.
4. **Sınır yarışı:** sayım + ekleme atomik değilse sınır 1-2 kayıt aşılabilir; işlemde sayım ya da kabul edilen yumuşak sınır plan kararıdır.
5. **Boyut:** backend + arayüz tek spec'e sığmaz (AC > 10, iki katman, hassas alan). Bölme önerisi soru 9.
6. **Göç:** ilk gerçek ikinci göç; `MigrateOnStartup` ile yürür, `Down` ve model anlık görüntüsü testlenmeli (`PersistenceTests`).
7. **Tutarsızlık:** Simülasyon senaryoları sahipsiz ve silinemez kalırsa iki farklı model yaşar; ayrı bir backlog girdisi önerilir (yazılmadı, karar sizin).

## Kararlar
Nilay Cezik, 2026-12-29, "önerinle devam": taslaktaki 11 açık sorunun hepsi spec'te yazılı öneriyle karara bağlandı.

1. **Sunucuya kayıt** (tarayıcı ve dosya seçilmedi; dosya sonradan küçük ek olabilir).
2. **Yalnızca 7 plan girdisi** (anapara, oran, dönem, vade, yöntem, faiz türü, başlangıç tarihi); yaşlandırma ve ek ödeme girdileri kaydedilmez.
3. **Yalnızca girdiler**, sonuç saklanmaz; açılınca mevcut motorla yeniden hesaplanır (Simülasyon anlık görüntüsünden bu fark kabul edildi).
4. **`OwnerId` zorunlu**, kullanıcı başına benzersiz ad, başkasının kaydı `404`. Mevcut Simülasyon senaryolarına sahip ekleme bu spec'te yok; backlog girdisi **yazılmadı**, ayrı karar bekliyor.
5. **Kullanıcı başına 50 kayıt**, ad en çok 100 karakter.
6. **Kullanıcı başına benzersiz ad**, üzerine yazma ve yeniden adlandırma yok.
7. **Silme var ve kalıcı** (yumuşak silme yok).
8. **KVKK:** arayüzde "Ada kişisel veri yazmayın" uyarısı (arayüz spec'inde), loglara ad ve girdi yazılmaz, `docs/security.md`'ye not; KVKK onayı beklenmez.
9. **Bölme:** bu spec yalnızca sunucu tarafı (API, kalıcılık, yetki); arayüz ayrı izleyen spec.
10. **`Source = Synthetic`** saklanır.
11. **Açma davranışı** (doldur + otomatik hesapla, uyarısız) arayüz spec'inde.

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
