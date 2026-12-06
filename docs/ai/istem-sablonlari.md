# Yapay zekâ asistanı için hazır istemler

Bu dosya, görevlerde Cursor ya da Antigravity kullanırken kopyalayıp yapıştırabileceğin hazır mesajları içerir. Asistanın uyacağı kurallar repo kökündeki [AGENTS.md](../../AGENTS.md) dosyasındadır; buradaki istemler o kurallara göre yazılmıştır.

## Başlamadan önce

- Repoyu kök klasöründen aç (`esranin-dikis-atolyesi/`). İki araç da kökteki `AGENTS.md` dosyasını kendiliğinden okur.
- `backend/AGENTS.md` ve `frontend/AGENTS.md` her zaman kendiliğinden yüklenmeyebilir (Antigravity repo kökü açıkken alt klasörlerdekini yüklemez). Bu yüzden aşağıdaki başlangıç istemi onları açıkça okutur.
- Göreve başlamadan önce dalını aç ve ClickUp'ta görevi "in progress" yap ([CONTRIBUTING.md](../../CONTRIBUTING.md), "Görev akışı").
- Her görev için yeni bir sohbet aç; önceki görevin sohbetinde devam etme.

## 1. Göreve başlarken

ClickUp kartının tamamını `<KART>` yerine yapıştır.

```
Bu repodaki bir görevi birlikte yapacağız.
Önce AGENTS.md dosyasını, görev backend'deyse backend/AGENTS.md'yi, frontend'deyse frontend/AGENTS.md'yi oku.
Sonra aşağıdaki görev kartını oku. Kod yazmadan önce şunları yaz ve onayımı bekle:
1. Hangi dosyaları oluşturacağın ve değiştireceğin
2. Hangi sırayla ilerleyeceğin
3. Kartta belirsiz gördüğün ya da repoyla çelişen noktalar
Yalnızca kartın kapsamındaki işi yap.

<KART>
```

## 2. Planı onaylarken

```
Planı onaylıyorum. Adım adım ilerle; her adımdan sonra neyi değiştirdiğini kısaca yaz.
Kapsam dışına çıkman gerekirse yapma, bana sor.
```

## 3. Asistan kapsam dışına çıkınca

```
Dur. Bu, kartın kapsamında değil. AGENTS.md'deki "Görevle çalışma kuralları"na dön;
yalnızca kartın "Kapsam içinde" maddelerini yap. Yaptığın kapsam dışı değişiklikleri listele ve geri al.
```

## 4. Asistan paket eklemek ya da sözleşmeyi değiştirmek isteyince

```
Paket ekleme / openapi.yaml'ı değiştirme. Neden gerektiğini, alternatifini ve hangi kartı etkilediğini yaz;
kararı takım lideriyle vereceğim.
```

## 5. Asistan bir sır (şifre, anahtar) istediğinde ya da yazdığında

```
Sırları dosyaya yazma ve benden isteme. Değeri kendi makinemde girmem için
çalıştırmam gereken dotnet user-secrets ya da .env adımını yaz.
```

## 6. PR açmadan önce kontrol

```
Bu dalda main'e göre yaptığım değişiklikleri incele (git diff main...HEAD).
1. Görev kartının kabul kriterlerini tek tek "sağlandı / sağlanmadı" olarak işaretle.
2. AGENTS.md ve ilgili klasördeki AGENTS.md kurallarına aykırı bir şey var mı?
3. Kapsam dışı değişiklik, repoya girmiş bir sır ya da kullanılmayan kod var mı?
4. Çalıştırmam gereken kontrol komutlarını yaz.
Düzeltme önerirsen önce listele, ben onaylamadan değiştirme.
```

## 7. PR açıklamasını yazdırırken

```
.github/pull_request_template.md şablonuna göre bu PR'ın açıklamasını yaz.
Görev ID'si <GÖREV-ID>, ClickUp bağlantısı <BAĞLANTI>.
"Nasıl test edildi" bölümüne yalnızca gerçekten çalıştırdığım komutları yaz: <KOMUTLAR>
```

## 8. İnceleme yorumunu düzeltirken

```
PR'a şu inceleme yorumu geldi: <YORUM>
Yalnızca bu yorumu karşılayan değişikliği yap; başka bir şeyi değiştirme.
```

## 9. Sözleşmeyle uyumsuzluk çıktığında

```
Kod ile docs/api/openapi.yaml arasında şu fark var: <FARK>.
Sözleşmeyi değiştirme. Farkın hangi tarafta düzeltilmesi gerektiğine dair önerini yaz;
sözleşme değişecekse docs/api/README.md'deki değişiklik sürecini hatırlat.
```
