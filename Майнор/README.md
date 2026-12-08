# Майнор - лабораторные по AR и VR

| Работа | Что показать | Файлы |
|---|---|---|
| ЛР1 | Размещение ротонды на столе или полу | [README](<1 - LABA/README.md>) · [APK](<1 - LABA/Lab1AR.apk>) |
| ЛР2 | Распознавание маркера и поворот головы манекена к камере | [README](Lab02/README.md) · [APK](Lab02/Lab2AR.apk) |
| ЛР3 | Вращение и масштабирование манекена жестами | [README](Lab03/README.md) · [APK](Lab03/Lab3AR.apk) |
| ЛР4 | Телепортация в VR | [README](Lab04/README.md) |
| ЛР5 | Захват куба и сферы | [README](Lab05/README.md) |
| ЛР6 | Панель управления в VR | [README](Lab06/README.md) |

## ЛР1–3 на Android

Установить нужный APK на телефон с поддержкой ARCore и разрешить доступ к камере. Для ЛР2 и ЛР3 использовать [маркер Northlight](Lab02/Northlight.png). Для печати открыть [PDF](Lab02/Northlight-Print.pdf), выбрать масштаб 100% и проверить, что сторона квадрата равна 15 см.

Исходники находятся в [Projects/Lab1-AR](Projects/Lab1-AR). Проект использует Unity 6000.1.11f1. Для сборки APK нужен Android Build Support. Для сборки под Android распаковать проект по пути из латинских символов, например `C:\UnityProjects\Lab1-AR`.

## ЛР4–6 в Unity

Открыть [Projects/Minor-VR](Projects/Minor-VR) в Unity 6000.1.11f1. После импорта выбрать сцену в папке `Assets/Lab04/Scenes`, `Assets/Lab05/Scenes` или `Assets/Lab06/Scenes` и нажать **Play**. Для показа на Windows используется XR Device Simulator. Клавиши для каждой сцены указаны в её README.
