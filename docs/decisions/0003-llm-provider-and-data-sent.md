# ADR 0003 — AI asistanın LLM sağlayıcısı ve sağlayıcıya gidebilecek veri

- Status: Accepted
- Date: 2026-12-08

## Context
AI asistan sayı üretmez: motoru (`Application` üzerinden) salt okunur çalıştırır ve çıktısını yorumlar;
veri yoksa sonuç uydurmaz, her yanıt motor çıktısına referans verir (docs/domain.md, docs/architecture.md).
Kullanıcı metni talimat sayılmaz (prompt injection varsayımı) ve LLM'e kişisel veri hiçbir zaman gitmez
(docs/security.md). Asistan için bir port `Application`'da, sağlayıcı uyarlayıcısı `Infrastructure`'da
duracak; testlerde sahte istemci kullanılır.
Bugün veri yalnızca sentetiktir. Gerçek veriyle motor çıktısı gerçek fon rakamları olur ve bunların dış bir
servise gitmesi ayrı bir veri kararıdır; POLSAN'ın onayına ve (ADR 0002 gibi) KVKK görüşüne bağlıdır.
Bilmediklerimiz: POLSAN'ın dış bulut AI politikası, bütçe, veri konumu (yurt içi / AB) şartı, sözleşme.
Bu yüzden sağlayıcının ürün adı bu ADR'da seçilmedi.

## Decision
Asistan bir `Application` portu arkasında çalışır ve tek sağlayıcıya kilitlenmez; ilk gerçek uyarlayıcı
bir bulut LLM API'sidir (ürün adı spec aşamasında POLSAN ile netleşir). LLM'e yalnızca `Synthetic`
etiketli senaryo parametreleri ve motor çıktısı gider; `Real` etiketli veri hiçbir sağlayıcıya gitmez ve
bunu bir test kanıtlar (veri kaynağı etiketi LLM çağrısından önce denetlenir). Kişisel veri her aşamada
yasaktır. Gerçek veriyi bir sağlayıcıya göndermek ayrı bir ADR ve POLSAN onayı ister.

## Consequences
- (+) Gerçek veri sağlayıcıya yapısal olarak gidemez: sızıntı riski bu aşamada sıfıra yakındır ve test
  bunu kanıtlar.
- (+) Port sayesinde sağlayıcı değişimi (ya da şirket içi modele dönüş) `Infrastructure` içinde kalır,
  mimari etkilenmez. Testler sahte istemciyle sağlayıcıdan bağımsızdır.
- (+) Sentetik aşamada AI asistan spec'i hemen başlayabilir; POLSAN sözleşmesini beklemez.
- (−) Gerçek veri geldiğinde asistan o veride çalışmaz; kullanıcı `Real` senaryoda yanıt alamayacağını
  görür (bu davranış spec'te tasarlanmalı). Ayrı bir ADR gelene kadar asistanın gerçek değeri sınırlıdır.
- (−) Port, sağlayıcıya özgü özellikleri (istem önbelleği, araç şeması farkları) saklayamaz; bunlar
  uyarlayıcıda ya da kayıp olarak çözülür.
- (−) Sağlayıcı ürünü, fiyat ve veri konumu hâlâ açık; bir sonraki spec bunu POLSAN'dan öğrenmek zorundadır.
- (−) Sentetik veride bile dış servis çağrısı maliyet, gecikme ve kesinti bağımlılığı getirir; kota ve
  hata durumları spec'te ele alınmalıdır.
- (−) Prompt injection tamamen çözülmez: salt okunur araç erişimi ve etiket denetimi hasarı sınırlar,
  yanıtın yanlış yorum içermesini engellemez.

## Alternatives considered
- **Şirket içi / kendi barındırılan model:** veri dışarı çıkmaz, ama donanım ve işletme yükü küçük ekip için
  ağır; araç çağırma ve yorum kalitesi genelde düşük. POLSAN dış bulutu yasaklarsa yeniden açılır.
- **Sağlayıcıyı şimdi seçip tek ürüne bağlanmak:** sözleşme, veri konumu ve fiyat bilinmeden seçim
  tahmine dayanır; geri dönüşü pahalıdır. Port zaten seçimi geciktirmenin bedelini küçültür.
- **Parametre ve motor çıktısı gerçek veride de gitsin:** gerçek veride asistanı açar, ama gerçek fon
  rakamları POLSAN onayı olmadan dış servise çıkar. Hassas alan sınırını aşar; ayrı ADR'a bırakıldı.
- **Kararı ertele:** AI asistan spec'ini bloklar ve sağlayıcı sorusunu spec içinde, baskı altında çözdürür.

## Revisit triggers
- POLSAN gerçek fon rakamlarının onaylı bir sağlayıcıya gitmesine izin verirse: gerçek veri için yeni ADR.
- POLSAN dış bulutu hiç yasaklarsa: şirket içi modele dönülür, maliyet ve işletme yükü yeniden hesaplanır.
- Veri konumu şartı (yurt içi / AB) çıkarsa: sağlayıcı havuzu daralır.
- Asistanın araç erişimi salt okunurdan genişlerse (örneğin senaryo kaydetme): yetki ve denetim ADR 0002 ile
  birlikte yeniden değerlendirilir.
- Sağlayıcı ürünü seçilince: ürün adı ve sözleşme koşulları bir izleyen ADR ya da spec ile kaydedilir.
