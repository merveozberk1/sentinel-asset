# Sentinel Asset - Sunum Senaryosu (yaklaşık 7-8 dakika)

Bu dosya senin için bir cep kılavuzu: neyi, hangi sırayla gösterip ne söyleyeceğin yazıyor.
Sayılar ve isimler, **Ayarlar → Örnek Veriyi Sıfırla** yaptıktan sonraki demo verisine göredir.

---

## 0. Sunumdan ÖNCE (30 dakika kala)

| # | Yapılacak | Kontrol |
|---|---|---|
| 1 | Docker Desktop'ı aç | Menü çubuğunda balina simgesi sabit |
| 2 | `docker ps` | `sentinel-postgres` **Up** görünüyor |
| 3 | Container `--restart unless-stopped` ile kurulu mu? `docker inspect -f '{{.HostConfig.RestartPolicy.Name}}' sentinel-postgres` | `unless-stopped` yazar, Docker açılınca container da kalkar |
| 4 | Uygulamayı aç: `dotnet run --project SentinelAsset.App` | Login ekranı gelir |
| 5 | Kendi belirlediğin kullanıcı adı ve şifreyle gir (şifreni sunumdan önce bir yere not et) | Dashboard açılır |
| 6 | **Ayarlar → Örnek Veriyi Sıfırla → Evet, sıfırla** | Temiz demo verisi |
| 7 | **Dashboard**'a dön, sayıları kontrol et | **30 toplam, 13 zimmetli, 12 depoda, 2 bakımda, 3 arızalı** |
| 8 | Ayrı bir terminal penceresi aç, `psql` hazır olsun (aşağıda komut var) | Bağlantı çalışıyor |
| 9 | `docs/er-diyagram.md` dosyasını önceden aç veya bir ekran görüntüsünü hazırla | Diyagram görünüyor |
| 10 | Bir PDF ve bir Excel dosyasını masaüstüne **önceden** aktarıp bırak | Yedek: canlı aktarma çalışmazsa bunları göster |
| 11 | (İsteğe bağlı) Terminalde `dotnet test` çalıştırıp "59 geçti" çıktısını hazır tut | Test kanıtı |

**Yedek plan:** Docker/veritabanı sorun çıkarırsa uygulama çökmez, "Veritabanına bağlanılamadı" ekranı çıkar.
Terminalde `docker start sentinel-postgres` yaz, **Tekrar Dene**'ye bas. Bunu bile bir "özellik" olarak gösterebilirsin.

---

## 1. Açılış (30 sn)

> "Sentinel Asset, bir kurumdaki teknik ekipmanların yaşam döngüsünü takip eden bir otomasyon:
> ekipman kaydı, kimde olduğu, zimmet ve iade geçmişi, bakım ve arıza kayıtları.
> C#, Avalonia UI, Entity Framework Core ve PostgreSQL ile yazdım. PostgreSQL Docker içinde çalışıyor."

---

## 2. Giriş (30 sn)

**Göster:** Önce boş şifreyle **Giriş Yap**, sonra yanlış şifre, sonra doğru giriş. (Kilitleme özelliğini göstermek istersen 5 kez yanlış şifre dene, ama sonra 30 saniye beklemen gerekir.)

> "Şifreler veritabanında düz yazı olarak değil, **PBKDF2 ile hash'lenmiş** saklanıyor. Kodda hiçbir varsayılan şifre yok: ilk açılışta yönetici şifresini kurulumu yapan kişi belirliyor. 5 hatalı denemeden sonra giriş 30 saniye kilitleniyor."

---

## 3. Dashboard (30 sn)

**Göster:** 5 sayı kartı ve Son İşlemler listesi.

> "Bu kartlar tek bir SQL sorgusundan geliyor: `SELECT Status, COUNT(*) ... GROUP BY Status`.
> Son işlemler zimmet, iade ve bakım kayıtlarından birleştiriliyor ve **işlemi yapan kullanıcıyı** da gösteriyor."

---

## 4. Ekipman ve QR (1 dk)

**Göster (sırayla):**
1. **Ekipmanlar**: aramaya `dell`, sonra durum filtresi **Zimmetli**.
2. **Kod ile bul** kutusuna `EQ-0027` yaz, Enter → **Ekipman Kartı** açılır.
3. Kartta göster: Panasonic Toughbook, seri no **23891839**, kimde (Mehmet Kaya), QR, zimmet geçmişi (Ali Koç'tan Mehmet Kaya'ya), bakım geçmişi ("Batarya şarj olmuyor", tamamlandı).

> "Her ekipmanın QR kodu benzersiz kodunu içeriyor. QR okuyucu kodu bu kutuya yazıp Enter'a basar ve ekipman kartı açılır.
> Bu kart, 'Bu ekipman kimde, daha önce kimlerde kullanılmış, bakım geçmişi ne?' sorularının hepsini tek ekranda cevaplıyor."

---

## 5. Zimmet ve iade, geçmiş korunuyor (1,5 dk) ⭐ projenin kalbi

**Göster (EQ-0027 kartında):**
1. **İade Al** (mavi kutu) → iade et. Durum **Depoda** olur, geçmişe iade tarihi yazılır.
2. Aynı kartta çıkan **Zimmetle** kutusundan başka bir personel seç (ör. Elif Demir) → **Zimmetle**.
3. Geçmiş tablosunda **üç satır** göster: eski kullanıcı, iade edilen, yeni zimmet.

> "İade edilince kayıt **silinmiyor**, sadece iade tarihi doluyor. Ekipmanın tüm geçmişi korunuyor.
> Devir yapmak için önce iade, sonra yeni zimmet gerekiyor. Böylece her adım geçmişte ayrı satır olarak kalıyor."

**Kuralı göster:** **Zimmet İşlemleri** sayfasında ekipman kutusunu aç: **zimmetli ekipmanlar listede yok**.

> "Aynı ekipman iki kişiye zimmetlenemez. Bu kontrol C# kodunda var, ayrıca **veritabanında kısmi benzersiz indeks** olarak da var: iki kat güvence."

---

## 6. Bakım / arıza (1 dk)

**Göster:**
1. **Bakım / Arıza**: yeni kayıt, ekipman **EQ-0018**, tür **Arıza**, açıklama "Ekran çatlak" → Kaydet.
2. **Zimmet İşlemleri**: EQ-0018 artık yeni zimmet kutusunda **yok** (arızalı).
3. Bakım sayfasında **Bakıma Al**, sonra **Tamamlandı**.

> "Kayıt açılınca ekipmanın durumu otomatik değişiyor: arıza → Arızalı, bakım → Bakımda, tamamlanınca Depoda veya (zimmetliyse) Zimmetli.
> Durum ile kayıtlar birbirinden kopmuyor."

---

## 7. Personel ve Zimmet Tutanağı (1 dk)

**Göster:**
1. **Personeller → Mehmet Kaya → Detay**: üzerindeki ekipmanlar ve geçmiş.
2. **Zimmet Tutanağı (PDF)** → kaydet ve aç. İmza alanlı tutanak.
3. (İsteğe bağlı) **+ Yeni Personel**: geçersiz T.C. kimlik no gir → hata; telefon ülke kodu seçimi.

> "T.C. kimlik numarası sadece 11 hane olarak değil, gerçek **algoritmasıyla** doğrulanıyor. Yabancı uyruklular için pasaport no isteniyor.
> Gerçek kurumlarda zimmet imzalı tutanakla yapılır; sistem bunu otomatik üretiyor."

---

## 8. Raporlar ve SQL (1 dk)

**Göster:** **Raporlar** sayfası, bir kartta **SQL sorgusu** satırını aç. Sonra **Excel'e Aktar** (veya önceden hazırladığın dosyayı).

> "Günlük işlemlerde EF Core kullandım. Raporlarda ise **SQL'i doğrudan kendim yazıp çalıştırdım**, ekranda sorgunun kendisini görebiliyorsunuz:
> GROUP BY, LEFT JOIN, HAVING. Raporlar Excel ve PDF olarak da alınabiliyor."

---

## 9. Terminalde SQL ve ER diyagramı (1 dk)

**Terminalde göster:**

```bash
docker exec -it sentinel-postgres psql -U sentinel -d sentinel_asset
```

`\dt` yaz (tablolar). Sonra bir JOIN sorgusu yapıştır, "şu an hangi ekipman kimde":

```sql
SELECT e."Code", e."Name", p."FirstName" || ' ' || p."LastName" AS "Personel"
FROM "Assignments" a
JOIN "Equipment" e ON e."Id" = a."EquipmentId"
JOIN "Personnel" p ON p."Id" = a."PersonnelId"
WHERE a."ReturnDate" IS NULL
ORDER BY e."Code";
```

Sonra `\q` ile çık ve **ER diyagramını** göster.

> "6 tablom var. Zincir: Personel → Zimmet → Ekipman → Bakım kaydı. Tüm ilişkiler foreign key ile kurulu ve **ON DELETE RESTRICT**:
> geçmişi olan bir kayıt silinemiyor, böylece geçmiş kaybolmuyor. `sql/` klasöründe tablo scripti ve 26 örnek sorgu var."

---

## 10. Kapanış (30 sn)

> "Özetle: ekipman envanteri, zimmet ve iade geçmişi, bakım takibi, raporlar ve QR kod. Kapsamı bilerek dar tuttum ve çalışan bir v1.0 çıkardım.
> İleride bu sistem, ağdaki cihazları izleyen **Network Sentinel** ile birleştirilip fiziksel varlık ve ağ cihazı takibini tek platformda toplayabilir."

---

## Olası sorular ve kısa cevaplar

| Soru | Cevap |
|---|---|
| Neden Avalonia? | Geliştirme bilgisayarım Mac. WPF/Windows Forms Mac'te çalışmıyor, Avalonia Mac, Windows ve Linux'ta çalışıyor. |
| SQL'i nerede kullandın? | Raporlar sayfası doğrudan SQL çalıştırır. Diğer yerlerde EF Core kullandım, kodda her sorgunun SQL karşılığı yorum olarak yazılı. `sql/02_sorgular.sql` içinde 26 sorgu var. |
| Şifreler nasıl saklanıyor? | PBKDF2 (SHA-256, 600.000 tekrar) ve her şifre için rastgele tuz ile hash'lenmiş. Kodda varsayılan şifre yok, ilk kurulumda belirleniyor. Veritabanı şifresi git'e gönderilmeyen ayar dosyasında. |
| Zimmet geçmişi nasıl korunuyor? | İade edilince kayıt silinmez, `ReturnDate` dolar. Ayrıca foreign key'ler `RESTRICT`: geçmişi olan ekipman/personel silinemez. |
| İki kişi aynı anda aynı ekipmanı zimmetlerse? | İlk kontrol C# kodunda. İkinci güvence veritabanında: açık zimmet için kısmi benzersiz indeks. İkinci kayıt veritabanı tarafından reddedilir. |
| Neden `Users` tablosu var? | Giriş için ve ayrıca hangi kullanıcının hangi zimmet/iade/bakım işlemini yaptığını kaydetmek için (foreign key ile bağlı). |
| QR kod ne işe yarıyor? | Ekipmanın benzersiz kodunu içerir. QR okuyucu kodu uygulamadaki kutuya yazar, ekipman kartı açılır. Kamerayla uygulama içinden okuma ilk sürüm dışı. |
| Veritabanı kapanırsa ne olur? | Uygulama çökmez, bağlantı hatası ekranı ve Tekrar Dene butonu çıkar. |
| Test ettin mi? | Evet, 59 otomatik testim var (`dotnet test`): zimmet ve iade kuralları, bakım yaşam döngüsü, veritabanı kısıtları, T.C. kimlik / telefon doğrulama. Testler ayrı bir test veritabanında çalışır, gerçek veriye dokunmaz. Ayrıca ekrandan da elle uçtan uca denedim. |
| Yetkilendirme var mı? | Yok, tek kullanıcı tipi var. Rol bazlı yetkilendirme sonraki sürüm için. |
| Network Sentinel ile nasıl birleşir? | Ekipman tablosuna IP/MAC gibi alanlar eklenerek fiziksel varlık ile ağdaki cihaz eşleştirilebilir. Yapı buna hazır. |

## Bilerek yapmadıklarım (savunman)

Rol/yetki sistemi, e-posta/bildirim, kamerayla QR okuma, web API, bulut, çoklu kurum. Hepsi 10 günlük ders projesinin kapsamı dışında ve çalışan bir v1.0 için gerekli değildi.
