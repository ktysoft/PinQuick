---
title: "Dosya sistemi kontrolleri UI iş parçacığında yapılmaz, yoksa açılışta pencere boş kalır"
author: Kutay
date: 2026-12-17
branch: master
cost: { minutes: 5, tokens: 135787 }
id: l-f388a7a1
scope: repo
status: active
src: agent
---

## Decided
İkon çözme (kısayol, File/Directory.Exists, küçük resim) ve bozuk pin kontrolü arka planda (Task.Run) yapılır. Kart bağlaması dosya sistemine dokunmaz. Liste ikonlar için en çok 300 ms bekler, geç gelen ikonlar sonra oturur.

## Watch out
Ağ yolu ya da takılı olmayan sürücü içeren bir pin, bu kontroller UI iş parçacığında yapılırsa ilk kareyi engeller. Kullanıcı yalnız saydam, içi boş bir pencere çerçevesi görür. Microsoft.Data.Sqlite "async" çağrıları da aslında eşzamanlıdır.

In the code: MainViewModel.ApplyFilterAsync, PinItemViewModel.LoadIconImageAsync / SetBroken, App.OnLaunched (hata olursa günlük + mesaj + çıkış).
