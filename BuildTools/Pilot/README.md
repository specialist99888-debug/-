# Мира, пилот рейса 17

Для запуска игры и сборки в Unity нужны только импортированные Pilot17.bytes и Pilot17Colour.jpg в Assets/Resources. Модель собрана из предоставленного для проекта orange-jacket-character.glb. Оригинальный файл в репозиторий не входит.

Чтобы повторить подготовку геометрии, установите Python с numpy, scipy и Pillow, Node.js и npm. Из корня проекта выполните

~~~powershell
npm install --prefix BuildTools/Pilot --no-audit --no-fund --no-package-lock --ignore-scripts
New-Item -ItemType Directory -Force -Path Logs/PilotFit
python BuildTools/Pilot/fit.py "путь/к/orange-jacket-character.glb" Logs/PilotFit
~~~

Скрипт рассчитан на конкретный меш с исходными UV и материалом. SHA-256 исходника `95b5f0be03512e1717f40c1128d3817d11dd25c6b2eb72ae6f01335ffcedcdbf`. Подготовка повторно использует цветовой атлас, убирает части рук из слитной сетки, подгоняет стойку и веса, затем упрощает сетку с учётом швов. Контрольный результат содержит 72 144 вершины и 94 500 треугольников.

После проверки файлов перенесите пару в Assets/Resources, сохранив Unity GUID. Загрузка и скелет находятся в Mira.Crew.cs. Предплечья и кисти строятся отдельно в Mira.Arms.cs. В скрытом Play Mode запустите PilotTests.Run, чтобы проверить опору локтей, движения головы и коллизию стойки.
