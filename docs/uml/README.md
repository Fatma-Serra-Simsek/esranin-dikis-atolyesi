# UML ve diğer diyagramlar

Diyagramların kaynağı bu klasördeki `.puml` (PlantUML) dosyalarıdır. PNG'ler kaynaktan üretilir ve kaynakla birlikte commit'lenir; PNG elle düzenlenmez.

## Diyagramlar

| Kaynak | PNG | Görev |
| --- | --- | --- |
| [er.puml](er.puml) | [er.png](er.png) | g1-06 |
| [use-case.puml](use-case.puml) | [use-case-genel.png](use-case-genel.png), [use-case-musteri.png](use-case-musteri.png), [use-case-panel.png](use-case-panel.png) | g2-10 |
| [c4-context.puml](c4-context.puml) | [c4-context.png](c4-context.png) | g2-11 |
| [package.puml](package.puml) | [package.png](package.png) | g2-12 |
| [class-domain.puml](class-domain.puml) | [class-domain.png](class-domain.png) | g3-13, g5-16 |
| [seq-checkout.puml](seq-checkout.puml) | [seq-checkout.png](seq-checkout.png) | g5-15 |
| [class-shopping.puml](class-shopping.puml) | [class-shopping.png](class-shopping.png) | g5-16 |
| [state-custom-order.puml](state-custom-order.puml) | [state-custom-order.png](state-custom-order.png) | g6-18 |
| [class-tailoring.puml](class-tailoring.puml) | [class-tailoring.png](class-tailoring.png) | g6-19 |
| [activity-custom-order.puml](activity-custom-order.puml) | [activity-custom-order.png](activity-custom-order.png) | g6-17 |
| [seq-quote.puml](seq-quote.puml) | [seq-quote.png](seq-quote.png) | g7-13 |
| [seq-assistant.puml](seq-assistant.puml) | [seq-assistant.png](seq-assistant.png) | g8-07 |

Bir `.puml` dosyasında birden fazla `@startuml <ad>` bloğu varsa her blok `<ad>.png` adıyla ayrı bir görüntü üretir.

## PNG üretme

PlantUML'in resmi Docker imajı kullanılır; repoya jar ya da araç dosyası eklenmez. C4 kütüphanesi (`!include <C4/C4_Context>`) imajın içinde gelir, internet gerekmez. Herkes aynı sonucu alsın diye sürüm sabittir: `plantuml/plantuml:1.2026.10`.

Repo kökünde, PowerShell'de:

```powershell
docker run --rm -e PLANTUML_LIMIT_SIZE=16384 -v "${PWD}:/work" -w /work plantuml/plantuml:1.2026.10 -tpng -charset UTF-8 -failfast2 docs/uml/use-case.puml
```

Git Bash'te:

```bash
MSYS_NO_PATHCONV=1 docker run --rm -e PLANTUML_LIMIT_SIZE=16384 -v "$(pwd -W):/work" -w /work plantuml/plantuml:1.2026.10 -tpng -charset UTF-8 -failfast2 docs/uml/use-case.puml
```

- Dosya adı yerine `docs/uml/*.puml` yazılırsa bütün diyagramlar yeniden üretilir.
- `-failfast2` sözdizimi hatasında çizmeden durur; komut 0 dışında bir kodla biterse diyagram hatalıdır.
- `PLANTUML_LIMIT_SIZE` büyük diyagramların 4096 pikselde kesilmemesi içindir.
- Sürüm yükseltilecekse bütün PNG'ler yeni sürümle yeniden üretilir ve bu tablo güncellenir.
