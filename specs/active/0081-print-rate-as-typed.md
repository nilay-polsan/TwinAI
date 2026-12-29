# Spec 0081 — Yazdırma girdi özetinde oran yazıldığı gibi gösterilir (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0081-plan.md`
- Self-critique: done
- Source: Spec 0080 review Düşük bulgu 1 (2026-12-29): özet `formatRatioAsPercent` ile oranı 2 ondalığa yuvarlıyor, `12,345` yazan kullanıcının çıktısında `%12,34` görünüyor; kullanıcı onayı (Nilay Cezik, 2026-12-29: "hepsine başla").
- Supersedes: yok (spec 0080 teslim edilmiş, dokunulmaz; bu spec onun CB-4'ünün yuvarlama ayrıntısını daraltır)
- Depends on: yok (`main`)
- Sensitive area: yok (yalnızca yazdırma özetinin metni; hesap yok)

## Intent
Yazdırmadaki "Girdi özeti" hesabın hangi girdilerle yapıldığını söyler. Faiz oranı ve gecikme faizi oranı bu yüzden ekrandaki gibi 2 ondalığa yuvarlanmaz, yazıldığı gibi gösterilir: `12,345` yazan kullanıcının kâğıdında `%12,345` çıkar. Ondalık noktası oran metninde iki basamak kaydırılır, kayan noktalı sayıya hiç dönüşülmez.

## Changed behavior
- [ ] CB-1 — Yazdırma özetinde ana sonuç kartının "Faiz oranı" satırı ve yaşlandırma bölümünün "Gecikme faizi oranı" satırı, yazılan her ondalığı korur ve en az iki ondalık gösterir (`%12,345`, `%18,75`, `%30,00`, `%12,3456789`); hiçbir ondalık yuvarlanmaz.
- [ ] CB-2 — Yeni `formatRatioAsTypedPercent` (`web/src/lib/format.ts`): oran metninin ondalık noktasını iki basamak kaydırır (`shiftRatioToPercentText`, spec 0053/0077 ile aynı kaydırma), rakamları `formatExact` ile gruplar; sayı olmayan metni aynen döndürür.

## Preserved behavior
- [ ] PB-1 — İki ondalığı olan oranlar eskisiyle aynı görünür (`%2,00`, `%12,50`, `%30,00`): `PrintInputSummary.test.tsx` aynen geçer, hiçbir mevcut assert değişmez.
- [ ] PB-2 — Ekrandaki gösterim (`formatRatioAsPercent`, ipucu satırı, efektif oran kutusu) ve CSV'ler (`roundRatioAsPercentText`) değişmez.
- [ ] PB-3 — Özetin kaynağı (spec 0080: `shown.wire`, bölümlerde aynı `wire()`), blokların yalnızca yazdırmada görünmesi ve tutarların yuvarlanmadan yazılması aynen kalır.

## Out of scope
- Ekrandaki ya da CSV'deki oranların biçimi.
- Efektif yıllık faiz (hesaplanmış bir sonuçtur, girdi değildir; yuvarlaması doğrudur).

## Acceptance criteria
- [ ] AC-1 — `formatRatioAsTypedPercent('0.12345')` = `%12,345`; `0.1875` → `%18,75`; `0.3` → `%30,00`; `0.123456789` → `%12,3456789`; `0` → `%0,00`; `1` → `%100,00`; 25 haneli uzun kuyruk yuvarlanmadan aynen; sayı olmayan metin ve `1e-3` aynen döner; negatif işaret önde.
- [ ] AC-2 — Ekranda `12,345` yazılan faiz oranı, hesaplanınca özet bloğunda `%12,345`; yaşlandırmada `30,125` gecikme faizi oranı `%30,125` çıkar.
- [ ] AC-3 — Mevcut `PrintInputSummary.test.tsx` ve `format*.test.ts` testleri değişmeden geçer.

## Definition of Done
- [ ] Her kriter bir teste bağlı
- [ ] `scripts/check` yeşil
- [ ] Bağımsız review yapıldı
- [ ] Spec `specs/done/`'a taşındı

## Scorecard
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
