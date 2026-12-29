# Domain

> Bootstrap 2026-11-26 röportajıyla dolduruldu. Terim burada yoksa, yapay zeka kendi anlamını uydurur.

## Ubiquitous language
Kodda İngilizce karşılık kullanılır (`docs/conventions.md`); anlam her yerde aynıdır.

| Term | Code name | Meaning | Notes / not to be confused with |
|---|---|---|---|
| Sandık | `Fund` | POLSAN'ın kendisi; simüle edilen kurum | Yatırım "fonu" ile karıştırılmamalı |
| Üye | `Member` | Aidat ödeyen aktif kişi | Yeni kazanım ve ayrılma ayrı değişkenlerdir |
| Aidat | `Dues` | Üye başına aylık katkı (TRY) | Artış yüzdesi ayrı bir parametredir |
| Fon büyüklüğü | `FundSize` | Nakit rezervi + yatırım portföyü | Yükümlülükler dahil değildir (kapsam dışı) |
| Nakit rezervi | `CashReserve` | Yatırıma çevrilmemiş likit varlık | |
| Yatırım portföyü | `InvestmentPortfolio` | Varlık sınıfına (dağılım) bölünmüş yatırımlar | |
| Senaryo | `Scenario` | İsimli, kaydedilebilir, değişmez bir varsayım kümesi | Örn. mevcut durum, iyimser, kötümser |
| Projeksiyon | `Projection` | Senaryodan çıkan 1/3/5/10 yıllık hesap | **Tahmin değil**, varsayıma dayalı projeksiyon |
| Sentetik veri | `Synthetic` | Örnek veri; gerçek POLSAN verisi değildir | Veri kaynağı alanı: `Synthetic` \| `Real` |
| Borç | `Loan` | Sandık'ın verdiği ya da aldığı tek bir borç; tutar, faiz, vade ve geri ödeme yöntemiyle tanımlanır | Sandık'ın fon büyüklüğü projeksiyonundan bağımsızdır (BR-10) |
| Taraf | `Side` | Sandık'ın borçtaki konumu: borç veren (`lender`) ya da borç alan (`borrower`) | Yalnızca etiketleri belirler, hiçbir rakamı değiştirmez. Arayüzde yalnızca borç veren taraf vardır (spec 0057, kullanıcı kararı 2026-12-23: "Sandık borç alıyor" ve Taraf alanı kaldırıldı); API ve motor iki değeri de kabul etmeyi sürdürür |
| Anapara | `Principal` | Verilen ya da alınan tutar (TRY) | Faiz hariçtir |
| Faiz oranı | `Rate` | Anaparaya uygulanan oran, oran biçiminde (%3 → `0.03`), aylık ya da yıllık | Yıllık oran nominaldir (BR-11) |
| Vade | `Term` | Taksit sayısı, ay cinsinden (1 ile 360) | |
| Taksit | `Installment` | Bir ayda ödenen tutar: faiz payı + anapara payı | |
| Efektif yıllık faiz | `EffectiveAnnualRate` | Aylık oranın bir yıl boyunca bileşikleşmesiyle oluşan yıllık oran: (1 + aylık oran)^12 − 1 | Nominal yıllık orandan farklıdır (BR-11, BR-15); komisyon ve masraf içermez |
| Ödeme planı | `RepaymentSchedule` | Her ay için taksit, faiz payı, anapara payı ve kalan borç; toplamlarıyla | Geri ödeme yöntemi: eşit taksit (`Annuity`), eşit anapara (`EqualPrincipal`), tek ödemeli (`Bullet`) |
| Gecikme (yaşlandırma) | `Aging` | Vadesi gelmiş ve ödenmemiş taksitlerin, kaç ay geç kaldığına göre dilimlere ayrılmış dökümü: Güncel, 1–30, 31–60, 61–90, 90+ gün | Gecikme faizi/cezası değildir; yalnızca ödenmemiş taksit tutarını gösterir (gecikme faizi ayrı bir terimdir, isteğe bağlıdır) |
| Gecikme faizi | `LateInterest` | Vadesi geçmiş, ödenmemiş taksit tutarı üzerinden, kullanıcı isteğe bağlı bir oran girerse işleyen basit faiz | Ceza ya da yeniden yapılandırma değildir; oran girilmezse hesaplanmaz (BR-14) |
| Ek ödeme | `Prepayment` | Planın bir ayında, o ayın taksidinden sonra yapılan fazladan anapara ödemesi; ya vadeyi kısaltır ya taksiti düşürür | Toplam ödemeye dahildir (BR-13) |
| Vade tarihi | `DueDate` | Bir taksidin ödeneceği gün; yalnızca borcun başlangıç tarihi girilmişse vardır (başlangıç tarihi + k ay) | Başlangıç tarihi isteğe bağlıdır; girilmezse her ay 30 gün sayılır (BR-12, BR-16) |
| Faiz türü | `InterestKind` | Faizin nasıl işlediği: **bileşik** (varsayılan, bugünkü plan: her ay kalan borç üzerinden) ya da **basit** (düz faiz: her ay ilk anapara üzerinden, faize faiz yok) | Faiz oranının dönemi (aylık/yıllık) değildir; o `RatePeriod`'dır |
| Kayıtlı borç | `LoanScenario` | Bir kullanıcıya ait, adlandırılmış, değişmez borç girdileri kümesi (anapara, oran, dönem, vade, yöntem, faiz türü, isteğe bağlı başlangıç tarihi); **sonuç saklanmaz**, açılınca plan mevcut motorla yeniden hesaplanır (spec 0082) | Simülasyon `Scenario`'sundan farklı: sahibi vardır, silinebilir, anlık görüntü değil girdidir; kullanıcı başına en çok 50, ad kullanıcı başına benzersiz |

## Business rules
- **BR-1:** Para birimi TRY; parasal değerler `decimal`, `double`/`float` yasak.
- **BR-2:** Hesap adımı aylıktır, raporlama yıllıktır; bileşik getiri aylık hesaplanır.
- **BR-3:** Enflasyon, yatırım getirisi, aidat artışı, yeni üye kazanımı ve üye ayrılma oranı **ayrı değişkenlerdir**; hiçbiri diğerine gömülmez.
- **BR-4:** Sonuçlar **nominal** ve **reel (enflasyondan arındırılmış)** olarak iki biçimde sunulur.
- **BR-5:** Hesaplama motoru deterministiktir: aynı girdi → aynı çıktı; rastgelelik ve sistem saati yok.
- **BR-6:** Bir senaryo kaydedildikten sonra girdileri değişmez; değişiklik yeni bir senaryodur.
- **BR-7:** Her sunulan sayı, veri kaynağını (`Synthetic`/`Real`) taşır; kaynak API yanıtında ve veri modelinde tutulur. Eskiden sentetik veri her ekranda ve raporda "ÖRNEK VERİ" olarak etiketleniyordu; bu etiket kullanıcı kararıyla (Nilay Cezik, 2026-12-23, spec 0059) kaldırıldı. Karşılaştırma tablosundaki "Veri kaynağı" satırı kaynağı ("Sentetik"/"Gerçek") yazmaya devam eder.
- **BR-8:** Finansal çıktılar "varsayıma dayalı projeksiyon"dur ve arayüz/raporda bu şekilde belirtilir.
- **BR-9:** Karşılaştırma modülü en az üç senaryoyu aynı anda gösterir.
- **BR-10:** Borçlanma hesaplayıcısı bağımsızdır: tek bir borcun ödeme planını hesaplar, kaydedilmez ve Sandık'ın fon büyüklüğü projeksiyonuna karışmaz (yükümlülükler hâlâ kapsam dışıdır, `docs/architecture.md`).
- **BR-11:** Yıllık faiz oranı nominaldir: aylık oran = yıllık oran / 12 (bileşik eşdeğer değil). Aylık oran girilirse olduğu gibi kullanılır. Sıfır faiz geçerlidir.
- **BR-12:** Yaşlandırmada "bugün" bir girdidir (kaçıncı ayın sonu; sistem saati yok, BR-5). Bir ay 30 gün sayılır, takvim yoktur: bir taksidin gecikme günü = (bugünün ayı − taksit ayı) × 30. Ödemeler taksitlere en eskiden başlayarak dağıtılır, kısmi ödeme mümkündür. Ceza hesaplanmaz; gecikme faizi yalnızca kullanıcı bir oran girerse hesaplanır (BR-14). Ekran para tutarını 2 ondalıkla gösterdiği, plan ise daha fazla ondalık taşıdığı için (11.347,1515 → 11.347,15) ödeme planına **yarım kuruş (0,005 TRY)** tolerans uygulanır: planın toplam eksiği 0,005 TRY'den küçükse ödenmiş sayılır (0,005 ve üstü gecikmiş görünür), planın toplamını en çok 0,005 TRY aşan ödeme kabul edilir (fazla kısım yok sayılır). Bağışlanan, taksit başına değil **planın toplamında** en çok yarım kuruştur; bu yüzden dilim tutarları + vadesi gelmemiş tutar ile (plan toplamı − ödenen) arasındaki fark en çok 0,005 TRY olur. Bu aynı zamanda decimal'in 28 basamaktan doğan ~1e-24 kalıntısını da kapsar. Başlangıç tarihi girilmişse gün sayımı BR-16'dır.
- **BR-13:** Ek ödeme, seçilen ayın sonunda, o ayın taksidinden sonra yapılır ve yalnızca anaparayı düşürür; faiz kalan anaparadan işler. **Vadeyi kısalt**: taksit (eşit taksit) ya da anapara payı (eşit anapara) aynı kalır, kalan ay sayısı en küçük tam sayıya yuvarlanır ve son taksit kalanı kapatacak kadar küçük olur. **Taksiti düşür**: vade aynı kalır, kalan plan yeni anaparayla yeniden hesaplanır. Tek ödemeli borçta yalnızca taksiti düşürmek mümkündür (vade kısalmaz). Ek ödeme toplam ödemeye dahildir; toplam faiz farkı = özgün toplam faiz − yeni toplam faiz. Kalan anapara 28 basamaklı, ödeme en çok 6 ondalıklı olduğundan ek ödeme kalan anaparayı en çok yarım kuruş (0,005 TRY) aşabilir ve kalanın yarım kuruşun altında kaldığı ödeme borcu kapatır (gösterilen ek ödeme o zaman kalan anaparanın kendisidir). Kalan yarım kuruşun üstündeyse (ör. 0,006 TRY) faizi çok küçük bir artık ay doğar; bu bilinçlidir.
- **BR-14:** Gecikme faizi isteğe bağlıdır: oran (aylık ya da nominal yıllık; yıllık oran 12'ye bölünür, BR-11) girilmezse hesaplanmaz ve yaşlandırma çıktısı değişmez. Girilirse **basit faiz** işler, bileşik değil, faize faiz yok: bir taksidin ödenmemiş kısmı × aylık gecikme oranı × (gecikme günü / 30); gecikme günü BR-12'deki gündür (ay farkı × 30), yani sonuç ödenmemiş × aylık oran × gecikmiş ay sayısıdır. Güncel dilim (0 gün) faiz taşımaz. BR-12'de bağışlanan yarım kuruş eksik faiz işletmez. Faiz ödenmemiş tutara eklenmez, ayrı raporlanır; "ödenmemiş + gecikme faizi" ayrı bir toplamdır. Oran 0..1 oranıdır, en çok 6 ondalık; oran ve dönem ya birlikte verilir ya hiç.
- **BR-15:** Ödeme planı bir **efektif yıllık faiz** taşır: (1 + aylık oran)^12 − 1, on iki `decimal` çarpmayla (`Math.Pow` yok, BR-1); yıllık nominal girişte aylık oran = yıllık oran / 12 (BR-11), bu yüzden aylık %2 ile yıllık nominal %24 aynı efektif orana (%26,82) varır. Plan ayrıca **yıllık özet** taşır: 12 aylık bloklar (son blok 12 aydan kısa olabilir), her blokta faiz, anapara, ödeme toplamı ve blok sonundaki kalan borç. Yıllık faiz ve ödeme toplamları planın toplamlarına tam eşittir (deneysel olarak doğrulandı; anapara toplamı planda bulunmadığından ~1e-27 sapabilir) (bloklar koşan toplamlardan alınır, her blok kendi satırlarının toplamına 1e-24 altında eşittir: decimal 28 basamaktır). Efektif oran komisyon ya da masraf içermez.
- **BR-16:** Tarihler isteğe bağlı **girdidir**, sistem saati okunmaz (BR-5). Başlangıç tarihi verilirse k. taksidin vade tarihi başlangıç tarihine k ay eklenerek bulunur; her tarih **başlangıç tarihinden** hesaplanır (zincirleme değil) ve kısa bir ayın son gününe sıkıştırılır (31 Ocak → 28/29 Şubat → 31 Mart). Yaşlandırmada başlangıç ve "bugünün tarihi" birlikte verilirse (kaçıncı ay yerine) vadesi bugüne dek gelen taksitler gecikmedir ve gecikme günü **gerçek takvim günü farkıdır**; dilimler BR-12'deki gibidir, ödeme dağıtımı ve yarım kuruş toleransı değişmez. Tarih verilmezse BR-12'nin ay × 30 kuralı aynen geçerlidir. Tarih aralığı 2000-01-01 ile 2100-12-31, "bugün" başlangıçtan önce olamaz.
- **BR-17:** Faiz türü isteğe bağlıdır, verilmezse **bileşik**tir ve plan eskisiyle birebir aynıdır. **Basit faizde** her ayın faizi `ilk anapara × aylık oran`dır (yıllık oran nominal, ÷12, BR-11), kalan borca bakılmaz; toplam faiz `vade × ilk anapara × aylık oran`dır. Eşit taksit ve eşit anapara basit faizde **aynı düz planı** verir (anapara payı = anapara ÷ vade, son ay kalanı öder; taksit sabit). Tek ödemeli plan faizi zaten ilk anaparaya işlettiğinden basit ve bileşik **aynı sonucu** verir. Basit faizde efektif yıllık faiz (BR-15) tanımsızdır ve gösterilmez, erken ödeme (BR-13) hesaplanmaz (`unsupportedInterestKind`); yaşlandırma (BR-12, BR-14, BR-16), yıllık özet ve CSV plan satırlarından türediği için aynen çalışır. Yalnız `decimal`, sistem saati yok (BR-1, BR-5).
- **BR-18:** İndirilen CSV dosyalarında (ödeme planı, yaşlandırma, yıllık özet) **para** değerleri ekrandaki gibi 2 ondalığa yuvarlanarak yazılır (metin üzerinde, tam ortada çifte yuvarlama, binlik ayracı yok, ondalık ayırıcı virgül); aylık oran, ay/yıl ve taksit sayıları ile tarihler yuvarlanmaz. Yıllık özetteki **efektif yıllık faiz** ham oran olarak değil, ekrandaki gibi **yüzde** olarak ve 2 ondalığa yuvarlanarak yazılır (`Efektif yıllık faiz (%);26,82`: ondalık noktası metin üzerinde iki basamak kaydırılır, tam ortada çifte yuvarlama, `%` işareti yok; kullanıcı kararı 2026-12-28, spec 0077). Satırlar tek tek yuvarlandığından satırların toplamı yazılan toplamdan bir kuruş fark edebilir (ekrandaki tablolarda da aynı); hesabın hassasiyeti API'de korunur, CSV bir gösterim dosyasıdır (kullanıcı kararı 2026-12-24, spec 0066).
- **BR-19:** Kayıtlı borç (spec 0082) yalnızca **girdileri** saklar, sonucu değil: kayıt açılınca plan mevcut motorla yeniden hesaplanır (formül değişirse eski kayıt yeni sonucu verir; Simülasyon senaryosunun anlık görüntüsünden bilinçli fark). Girdiler doğrulanmış değerin kanonik metnidir (sondaki sıfırlar atılır, değer değişmez, yuvarlama yok: BR-1). Kayıt sahibine aittir; başkasının kaydı yok sayılır (404). Kullanıcı başına en çok 50 kayıt, ad kullanıcı başına benzersiz, üzerine yazma ve yeniden adlandırma yok, silme kalıcıdır. Kaynak her zaman `Synthetic`.

## Key domain invariants
- Frontend ve AI asistan finansal sayı **üretmez**; yalnızca `Twin.Simulation` çıktısı gösterilir/yorumlanır.
- Sentetik veri hiçbir yerde gerçek veri gibi sunulmaz.
- Geçersiz parametre (ör. negatif üye sayısı, oran sınır dışı) sessizce düzeltilmez; `Result<T>` hatasıyla reddedilir.

## Sensitive areas
Bir spec bunlara dokunuyorsa Constraints'te `Sensitive area: <ad>` yazar.

1. **Finansal hesaplama motoru** — yanlış formül yöneticiyi yanlış karara götürür.
2. **Sentetik/gerçek veri ayrımı** — örnek veri gerçek gibi sunulamaz.
3. **AI asistan yanıtları** — veri olmadan kesin sonuç uydurmamalı; her yanıt motor çıktısına referans verir.
4. **Üye kişisel verisi (KVKK)** — sentetik aşamada yalnızca toplu veri; bireysel kayıt yok.
5. **Dış servislere veri gönderimi** — AI sağlayıcısına yalnızca `Synthetic` veri gidebilir, `Real` veri gidemez ([ADR 0003](decisions/0003-llm-provider-and-data-sent.md)); gerçek veri göndermek ayrı ADR ister.
6. **Gerçek veri entegrasyonu** — kimlik doğrulama, yetki ve denetim izi (karar ertelendi, ADR gerekir).
