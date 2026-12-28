# Spec 0071 — İstek satırı filtresinin geri açılabileceğini belgele (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0071-plan.md`
- Self-critique: done
- Source: backlog B-47 (spec 0027, review round 1 bulgu 1); onay: Nilay Cezik, "altı spec'e de başla", 2026-12-28
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: log gizliliği (docs/security.md)

## Intent
Spec 0027, `Microsoft.AspNetCore.Hosting.Diagnostics` kategorisini kodda `Warning`e çekti (`src/Twin.Web/Program.cs`); böylece istek satırlarındaki senaryo kimliği Console'a düşmüyor. Bu filtre sağlayıcıdan bağımsızdır; `Logging__Console__LogLevel__…=Information` gibi sağlayıcıya özgü bir kural onu geçip kimlikli satırları geri açar. Bu bilinen sınır belgelenir ki dağıtımda kimse bu kategoriyi yükseltmesin. **Yalnızca belge; kod ve test değişmez.**

## Changed behavior
- [ ] CB-1 — `docs/security.md` günlük kuralının yanına, filtrenin ne yaptığını, sağlayıcıya özgü yapılandırmanın onu geri açtığını (ve sağlayıcıdan bağımsız ayarın açmadığını), bu kategorinin dağıtımda yükseltilmemesi gerektiğini ve kimliksiz erişim günlüğünün ayrı iş (B-48) olduğunu yazan bir madde eklenir. İddialar kodla ve çalıştırılarak doğrulanmıştır (plan, Build evidence).

## Preserved behavior
- [ ] PB-1 — Kod, test ve yapılandırma dosyaları değişmez; `docs/security.md`'nin diğer maddeleri aynen kalır; `scripts/check` yeşil.

## Out of scope
- Filtreyi sağlayıcıdan bağımsız kılmak ya da sağlayıcıya özgü kuralı engellemek (kod); kimliksiz erişim günlüğü (B-48).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
