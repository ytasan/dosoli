# Dosoli

Dosya Gezgini’nde seçili dosyaları ve klasörleri klavye kısayoluyla hedef klasöre kopyalayan veya taşıyan Windows tepsi uygulaması.

## Kullanım

1. `dist\dosoli.exe` dosyasını açın.
2. On hedef alanından kullanacaklarınıza klasör yolu yazın veya **Gözat…** düğmesini kullanın. Varsayılan kısayollar `Alt+1` ile `Alt+0` arasındadır. Bir kısayolu değiştirmek için tuş yazan düğmeye tıklayın ve yeni birleşime basın.
3. **Kopyala** veya **Taşı** seçeneğini belirleyin. İsterseniz **Windows açılışında otomatik başlat** kutusunu işaretleyin. **Kaydet** düğmesine tıklayın.
4. Dosya Gezgini’nde bir veya daha fazla öğe seçin ve hedefin kısayoluna basın. Hedef klasör işlem sırasında erişilebilir olmalı. Aynı isimde öğeler varsa Windows kendi çakışma penceresini gösterir.

Ayar penceresini kapatınca Dosoli sistem tepsisinde çalışır. Ayarları yeniden açmak için simgeye çift tıklayın. Uygulamayı durdurmak için simgenin sağ tık menüsündeki **Çıkış** seçeneğini kullanın. Otomatik başlatma açıksa Dosoli oturum açıldığında doğrudan tepsiye geçer.

## Derleme

Windows 10 veya 11’de proje klasöründe şu komutu çalıştırın. Betik Windows’ta bulunan .NET Framework derleyicisini kullanır ve `dist\dosoli.exe` üretir.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```
