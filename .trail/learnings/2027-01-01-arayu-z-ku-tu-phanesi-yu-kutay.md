---
title: "Arayüz kütüphanesi yükseltilmedi: yeni sürüm yakalanan hatalarda da uygulamayı çökertiyor"
author: Kutay
date: 2027-01-01
branch: master
cost: { minutes: 30, tokens: 80569 }
id: l-7e17eae5
scope: repo
status: active
src: agent
---

## Decided
WindowsAppSDK 2.4.0'da kaldı. Veritabanı yedeği dosya kopyasıyla değil SQLite'ın çevrimiçi yedekleme arayüzüyle alınır ve geri yüklenir.

## Tried and ruled out
WindowsAppSDK 2.7.2 denendi. Zaman uyumsuz olay işleyicisinden çıkan hata, UnhandledException içinde Handled = true denmesine rağmen süreci 0xc000027b ile kapattı ve günlüğe yazılmadı. Aynı kod 2.4.0'da hatayı yalnız günlüğe yazdı. Üç denemede de sonuç aynıydı.

Güncelleme panelinde işlemi Unloaded olayıyla iptal etmek denendi. ContentDialog açılırken bu olay da tetiklendiği için denetim hemen iptal oldu; iptal pencerenin Closed olayına bağlandı.

## Watch out
Bağlantı havuzu pins.db dosyasını açık tutar; dosya düzeyinde kopyalama ve üzerine yazma "dosya kullanımda" hatası verir.
Process.Start klasör, web adresi ve ms-settings için null dönebilir; bu hata değildir.
SDK yeniden yükseltilecekse önce bir ContentDialog açıkken ikincisini açtırıp çökme denenmeli.

In the code: MainPage.ShowDialogAsync, UpdatePanel.Cancel, DatabaseBackup, ProcessLauncher.Start, PinQuick.App.csproj.
