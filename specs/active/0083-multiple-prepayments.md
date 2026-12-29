# Spec 0083 — Birden fazla ek ödeme (mini)

- Status: Draft
- Mode: lite
- Plan: `specs/plans/0083-plan.md`
- Self-critique: pending (açık sorular Q-1..Q-8 kullanıcıdan yanıt bekliyor; yanıtlanana kadar spec Approved olamaz)
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-29): "hepsine başla"; öneri F: "birden fazla ek ödeme" (borç senaryosu kaydetme E ayrı spec)
- Supersedes: yok (spec 0051 CB-1..CB-5 tek ek ödemeyi tanımlar ve aynen çalışır; `specs/done/` değişmez)
- Depends on: spec 0051 (`LoanEngine.Prepay`, BR-13), 0058 (basit faiz erken ödemeyi desteklemez, BR-17), 0074 (ek ödemeli plan CSV), 0080 (yazdırma girdi özeti)
- Sensitive area: Finansal hesaplama motoru (bağımsız yeniden hesap gerekir, bkz. test stratejisi)

## Intent
Bugün planın yalnızca **bir** ayında **bir** ek ödeme girilebiliyor. Kullanıcı birkaç ayda (ör. her yıl bir ikramiye) ek ödeme yaparsa kalan planın ve toplam faizin nasıl değiştiğini görmek ister. Ek ödemeler sırayla uygulanır: her ek ödeme, önceki ek ödemelerden sonraki plana uygulanır. Hesap motorda yapılır, ekran gösterir. Tek ek ödeme girildiğinde sonuç bugünküyle **birebir** aynıdır.

## Mevcut davranış (analiz bulguları, kod okumasından)
- Motor: `src/Twin.Simulation/LoanEngine.Prepayment.cs:9` `Prepay(LoanInput, int extraMonth, decimal extraTry, PrepaymentEffect)`; hesap `Prepaid` (`:84`) özgün planın satırlarını (`original.Rows`) kullanır. Ek ödemeden sonraki kuyruk (`:116-130`) kalan borç ve ay sayısıyla döner; "korunan" taksit/anapara payı **özgün planın ilk satırından** gelir (`:107-108`), kalan ay sayısı `vade − extraMonth`'tır (`:88`). Bu iki nokta zincirleme ek ödemede genelleştirilmelidir: ikinci ek ödeme, birinci ek ödemeden sonraki plana (güncel taksit ve güncel bitiş ayı) uygulanır.
- Doğrulama (`:25-66`): ay 1..vade−1, tutar > 0, en çok 6 ondalık, tutar o ay sonundaki kalanı en çok yarım kuruş (`Tolerance = 0,005`) aşabilir, kalan yarım kuruşun altında kalırsa borç kapanır ve gösterilen ek ödeme kalanın kendisidir (`:101-102`). Basit faiz `unsupportedInterestKind` (`:16-19`, BR-17), tek ödemeli borçta `shortenTerm` `unsupportedEffect` (`:43-47`).
- Çıktı (`LoanPrepayment.cs:20-28`): satırlar (ek ödeme ayında `ExtraPaymentTry`), `MonthsSaved`, özgün ve yeni toplamlar, `InterestDifferenceTry` (özgün − yeni; toplam ödeme ek ödemeyi içerir: `:133`).
- Uygulama: `LoanPrepaymentUseCase.cs:10-20` düz alanlar `ExtraMonth`, `ExtraTry`, `Effect`; hata ayıklama kuralları `:52-62`. API `POST /api/loan/prepayment` (`ApiEndpoints.cs:54`), DTO `Contracts.cs:75-79,127-139`, hata metinleri `ErrorMessages.cs:38-41` (alan adı `extraMonth`, `extraTry`).
- Ekran: `web/src/components/LoanPrepaymentPanel.tsx` tek `month`, `amount`, `chosen` durumu; `wire()` tek istek (`:73-79`); sonuç yalnızca istek anahtarı (`key`) formla eşleşirken gösterilir (`:80-81`).
- CSV (`web/src/lib/loanCsv.ts:149-175`): "Ek ödeme ayı (ay sonu)" ve "Ek ödeme tutarı (TRY)" tek çift satır; yazdırma özeti (`web/src/lib/printSummary.ts`, spec 0080) ay, tutar, etki.
- Korunan testler: `tests/Twin.Simulation.Tests/LoanPrepaymentTests.cs` (298 satır), `tests/Twin.Web.IntegrationTests/LoanPrepaymentApiTests.cs`, `web/src/pages/LoanPrepaymentPanel.test.tsx` ve etiketlere bağlı testler (`getByLabelText('Ek ödeme tutarı (TRY)')`: `LoanPrepaymentPanel.test.tsx`, `PrintView.test.tsx:85,195`, `PrintInputSummary.test.tsx:212,224`, `TableScrollHint.test.tsx:48`; `compareCsv.test.ts:127`). Bunlar tek ek ödemenin aynen çalıştığının regresyon kanıtıdır ve **değişmez**.

## Changed behavior
<!-- Taslak. Açık sorular yanıtlanınca kesinleşir; (Q-n) işareti o soruya bağlı kararı gösterir. -->
- [ ] CB-1 — Motor: `LoanEngine.Prepay(LoanInput, IReadOnlyList<ExtraPayment>, PrepaymentEffect)` (`ExtraPayment(Month, AmountTry)`) ek ödemeleri **ay sırasına göre** art arda uygular: her ek ödeme, önceki ek ödemelerden sonraki planın o ay sonundaki kalanından düşer; BR-13 her adımda aynen geçerlidir (ay sonu, taksitten sonra, yalnızca anaparayı düşürür, faiz kalan anaparadan işler). `shortenTerm`'de taksit (eşit taksit) ya da anapara payı (eşit anapara) tüm adımlar boyunca aynı kalır, `lowerInstallment`'ta her adımdan sonra kalan plan kalan ay sayısı ve yeni kalan anaparayla yeniden hesaplanır (Q-1: etki tüm ek ödemeler için tek). Eski imza `Prepay(input, month, amount, effect)` tek elemanlı liste ile aynı sonucu verir (**bit düzeyinde aynı**, bkz. PB-1).
- [ ] CB-2 — Doğrulama (hepsi bir arada, sessiz düzeltme yok): ay dizisi **kesin artan** olmalı (aynı ay iki kez ya da azalan sıra reddedilir; Q-2); her ay 1..(güncel bitiş ayı − 1); her tutar > 0, en çok 6 ondalık ve o adımdaki kalanı en çok yarım kuruş aşar; borç bir adımda kapanırsa sonraki ek ödeme ayı geçerli aralığın dışında kalır ve `outOfRange` olur (kapanan borca ek ödeme yapılamaz, Q-5); en çok N ek ödeme (Q-3). Hata alan adları satır sırasını taşır: `prepayments[0].month`, `prepayments[1].amount`, ... (tek biçimli; düz alanlar `extraMonth`/`extraTry` eski istekte aynen).
- [ ] CB-3 — Çıktı biçimi **değişmez**: aynı `PrepaymentRow` listesi (her ek ödeme kendi ayında `extraPaymentTry` ile, o ayın sonundaki bakiye), `monthsSaved` (= özgün vade − son ay), `originalTotalInterestTry` ve `originalTotalPaymentTry` (hiç ek ödeme yapılmamış plan), `totalInterestTry`, `totalPaymentTry` (taksitler + **tüm** ek ödemeler), `interestDifferenceTry` = özgün − yeni toplam faiz (Q-8: ek ödeme başına döküm yok).
- [ ] CB-4 — API: `POST /api/loan/prepayment` isteği **geriye uyumlu** genişler: eski düz alanlar (`extraMonth`, `extraTry`, `effect`) tek ek ödeme olarak aynen çalışır; yeni `prepayments: [{ "month": "6", "amount": "2000" }, ...]` dizisi (`effect` ortak, Q-1). İkisi birlikte gönderilirse 400 (`ambiguousPrepayment`, Q-4). Yanıt şekli aynıdır (`rows[]`, `monthsSaved`, `totals`, `effect`); yeni alan yok. Basit faiz `unsupportedInterestKind` olarak kalır (BR-17).
- [ ] CB-5 — Ekran: Ek ödeme bölümü satır listesine döner: her satır "Kaçıncı ayın sonunda" ve "Ek ödeme tutarı (TRY)", "Ek ödeme ekle" ve satır başına "Sil" düğmesi (en az 1 satır). **Tek satır varken DOM ve etiketler bugünküyle birebir aynıdır** (korunan testler etiketle bulur). 2. ve sonraki satırların etiketleri sıra numarası taşır ("2. ek ödeme: kaçıncı ayın sonunda", "2. ek ödeme: tutar (TRY)"). Etki seçimi tek (Q-1). Sunucu hatası ilgili satırın alanına yazılır. Sonuç yalnızca kendi düğmesiyle gösterilir ve herhangi bir satır ya da etki değişince silinir (0051/CB-6 gibi). Tarafsız dil: "tasarruf/kazanç" yok.
- [ ] CB-6 — CSV ve yazdırma: ek ödemeli plan CSV'si (spec 0074) ve yazdırma girdi özeti (spec 0080) her ek ödeme için ay ve tutar çiftini yazar (sırayla; N=1'de bugünkü satırlar bayt bayt aynı); etki bir kez.
- [ ] CB-7 — `docs/domain.md`: yeni **BR-19** "Birden fazla ek ödeme" (sıralı uygulama, kesin artan aylar, kapanan borca ek ödeme yok, etki tek, toplam faiz farkı tanımı); BR-13 tek ek ödeme için aynen kalır.

## Preserved behavior
- [ ] PB-1 — Tek ek ödemeli istek (eski düz alanlar ya da `prepayments` tek elemanlı) bugünkü yanıtı **birebir** verir; `LoanPrepaymentTests.cs`, `LoanPrepaymentApiTests.cs`, `LoanPrepaymentPanel.test.tsx` ve etiketlere bağlı tüm mevcut testler hiç değişmeden geçer (korunan testler; zayıflatma yok, silme yok, atlama yok).
- [ ] PB-2 — Basit faizde erken ödeme `unsupportedInterestKind` olarak kalır (BR-17, kullanıcı kararı spec 0058/0068), efektif oran, yaşlandırma, takvim tarihleri ve diğer CSV'ler değişmez.
- [ ] PB-3 — Arayüz finansal sayı üretmez (tüm tutarlar API'den), BR-1 (yalnız `decimal`, `Math.Pow` yok), BR-5 (sistem saati yok), nötr dil (spec 0002), BR-8 "varsayıma dayalı" ve erişilebilirlik (axe testleri, spec 0076) bozulmaz; yeni satır denetimleri etiketlidir.

## Out of scope
- Basit faizde erken ödeme (BR-17, kullanıcı kararı), ek ödemeye ceza/komisyon, tarihli ek ödeme (takvim tarihi), satır başına farklı etki (Q-1, ileride), ek ödeme başına faiz tasarrufu dökümü (Q-8), borç senaryosu kaydetme (spec 0082), tekrarlayan ("her yıl") ek ödeme kısayolu.

## Test stratejisi (taslak)
- **Regresyon eşiti:** eski `Prepay` imzası yeni listeye tek eleman verir; tüm mevcut motor/API/ekran testleri değişmeden geçer (bit düzeyinde eşitlik ayrıca bir testle sabitlenir: eski ve yeni yoldan aynı girdi, tüm satırlar ve toplamlar `Assert.Equal`).
- **Çoklu ek ödeme:** tablo vakaları, her biri **Python `Decimal` ile bağımsız yeniden hesaplanır** (önceki planlardaki yöntem; sonuçlar plana yazılır): eşit taksit/eşit anapara × `shortenTerm`/`lowerInstallment` × 2 ve 3 ek ödeme; tek ödemeli borçta `lowerInstallment`; sıfır faiz; ikinci ek ödemenin borcu kapattığı durum ve sonraki ek ödemenin reddi; yarım kuruş sınırı ikinci adımda; vade sonu−1 ay; sıra/yinelenen ay/sınır aşımı hataları (hepsi bir arada); taşma.
- **Tutarlılık özelliği:** her satır için `taksit = faiz + anapara`, kalan = önceki kalan − anapara − ek ödeme, toplam anapara = özgün anapara (mevcut `The_New_Plan_Is_Consistent_Row_By_Row...` kalıbı çoklu için).
- **Ekran:** tek satırda etiketler/DOM aynı; satır ekle/sil, 2. satır etiketleri, sunucu hatasının satıra yazılması, eski sonucun satır değişince silinmesi, CSV ve yazdırma özeti çoklu satır; axe testi satırlı ekranda.

## Riskler
- Motor yeniden düzenlemesi (`Prepaid` güncel taksit ve bitiş ayı ile genelleşir): tek ek ödemede bit düzeyinde aynı sonuç şart; korunan testler ve eşitlik testi bunu yakalar.
- Etiket belirsizliği: çoklu satırda aynı etiket tekrarlanırsa mevcut testler (`getByLabelText`) kırılır; bu yüzden ilk satır etiketleri aynen, sonrakilerde sıra numarası (CB-5).
- Hata alanı adları (`prepayments[0].month`): ön yüz eşlemesi ve `ErrorMessages` yeni biçimi tanımalı; mevcut düz alan hata metinleri aynen kalır.
- Karışık etkilerin belirsizliği (kısalmış vadeden sonra `lowerInstallment` hangi vadeyi sürdürür) Q-1 tek etki kararıyla ortadan kalkar; satır başına etki istenirse ayrı spec.
- Yuvarlama birikimi: her adımda aynı yarım kuruş kuralı; kapanma kuralı (kalan < 0,005) ikinci adımda da geçerli.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)

## Açık sorular (kullanıcıdan yanıt bekleniyor)
1. **Q-1 Etki seçimi:** Tüm ek ödemeler için **tek** etki mi (Süreyi kısalt ya da Taksiti düşür), yoksa her ek ödemenin kendi etkisi mi? *Öneri: tek etki.* Gerekçe: ekran ve açıklama basit kalır; karışık etkilerde "vade" tanımı belirsizleşir (ör. önce vade kısaltılıp sonra taksit düşürülünce hangi vade sürdürülür); satır başına etki daha sonra ayrı bir spec ile eklenebilir.
2. **Q-2 Aynı ay ve sıra:** Aylar kesin artan mı olsun (aynı ay iki kez ya da azalan sıra 400 ile reddedilsin), yoksa motor sıralasın ve aynı ayı toplasın? *Öneri: reddet.* Gerekçe: "sessiz düzeltme yok" ilkesi (spec 0051 CB-4); aynı aya iki ayrı etki/tutar yazılması niyet belirsizliği yaratır; kullanıcı iki ödemeyi tek satırda toplayabilir.
3. **Q-3 Üst sınır:** En çok kaç ek ödeme? *Öneri: 60.* Gerekçe: en uzun vade 360 ay, yılda bir ikramiye 30 ek ödeme eder; 60 iki katını karşılar, motor maliyeti önemsiz (60 × 360 adım), ekran, CSV ve yazdırma yine okunur. Daha düşük (ör. 12) yıllık düzenli ek ödemeyi engeller.
4. **Q-4 API uyumu:** Yeni `prepayments` dizisi eklenir, eski düz alanlar tek ek ödeme olarak çalışmaya devam eder, ikisi birlikte 400 mü? *Öneri: evet.* Gerekçe: mevcut istemciler ve korunan API testleri değişmez; belirsiz isteği sessizce yorumlamayız.
5. **Q-5 Kapanan borç:** Bir ek ödeme borcu kapatırsa (kalan < 0,005) sonraki ek ödeme satırı `outOfRange` hatası mı olsun (kapanan borca ek ödeme yok)? *Öneri: hata.* Gerekçe: sessizce yok saymak ya da kapanmayı geri almak kullanıcıya yanlış bilgi verir; satır hatası kullanıcıya hangi ödemenin fazla olduğunu gösterir.
6. **Q-6 Ekran biçimi:** Ek ödeme bölümü satır listesi (ay + tutar, "Ek ödeme ekle"/"Sil") ve tek etki seçimi olarak mı çizilsin; 2. ve sonraki satırların etiketleri sıra numarası taşısın (ilk satır etiketleri bugünküyle aynı kalır) mı? *Öneri: evet.* Gerekçe: korunan testler `getByLabelText('Ek ödeme tutarı (TRY)')` ile tek satırı bulur; ilk satırı aynen bırakmak onları değiştirmeden geçirir. (Tek bir metin kutusunda "6:2000; 12:3000" yazımı da mümkündür ama hata mesajını satıra bağlamak ve erişilebilirlik zorlaşır; önerilmez.)
7. **Q-7 CSV ve yazdırma:** Çoklu ek ödemede CSV ve yazdırma özeti her ek ödeme için ay ve tutar çiftini sırayla yazsın, etki bir kez mi? *Öneri: evet.* Gerekçe: tek ek ödemede çıktı bayt bayt aynı kalır; çoklu durumda sade ve okunur.
8. **Q-8 Faiz farkı dökümü:** "Toplam faiz farkı" bugünkü tanımla (özgün − yeni, ek ödemeler toplam ödemeye dahil) tek sayı olarak mı kalsın, yoksa ek ödeme başına ayrı fark da gösterilsin mi? *Öneri: tek sayı.* Gerekçe: ek ödemeler birbirine bağımlı olduğu için "bu ek ödemenin payı" tanımı keyfidir ve yanıltıcı olabilir (tarafsızlık ilkesi, spec 0002); isterseniz ileride "yalnızca ilk ek ödemeyle" karşılaştırma ayrı spec olabilir.

**En büyük riskler:** (1) motor genellemesinin tek ek ödemede bit düzeyinde aynı sonucu vermesi (korunan testler + eşitlik testi + bağımsız Python Decimal doğrulamasıyla kapatılır); (2) etiket ve DOM uyumu nedeniyle korunan ekran testlerinin kırılması (ilk satır aynen); (3) iş kuralı kararları (Q-1, Q-2, Q-5) yanıtlanmadan motorun yazılması: bu yüzden bu aşama yalnızca analizdir.
