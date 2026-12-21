# Чёрная смола • Участок 17

Используй этот проект в его текущей папке. Открой README.md, Docs/Design.md и HANDOFF.md, сверь текущее состояние с Git. Не подменяй исходники из ZIP со сборкой.

## Карта проекта

- Unity 6000.3.24f1, URP 17.3.0, Mono, Windows x64, встроенный Input Manager. Главная сцена Assets/Scenes/District17.unity. Точка входа Shift.Awake. Сцена собирается при запуске.
- В Assets/Scripts лежат Shift.cs (ввод, сессия и представление), ShiftMenus.cs, ShiftHud.cs, ShiftFieldUI.cs и Journal.cs (меню, индикация и схема), Contract.cs, Expedition.cs, FieldJobs.cs, Fort.cs, PredatorControl.cs, BearHunt.cs и Horrors.cs (правила хоста), ContractWire.cs (обмен командами и состоянием), ResinNet.cs (LAN TCP 37117), PineAudio.cs и Assets/Resources/FieldAudio (звуки и пространственное микширование, источники в Docs/AudioCredits.md), District.cs (рельеф и дороги), ResinField.cs и ForestArt.cs (потоковая загрузка), Outposts*.cs, ShiftDetail.cs, Trails.cs, TrailArt.cs и LostArt.cs (объекты и стоянки), Geo.cs, Actors*.cs, EquipmentModels.cs, Impacts.cs, HorrorsArt.cs, HorrorsBestiary.cs и Structures*.cs (геометрия и анимация).
- В Assets/Resources находятся Woodcut.shader и Ink.shader. В Assets/Settings лежит конфигурация URP.
- Проверки вне Assets находятся в AgentScripts и Checks. Выходные файлы в Builds, логи в Logs. В Git хранить исходники с .meta и документацию.

## Проверка

Пользователь заметил, что во время захвата кадров открывалась Unity и экран двигался в стороны. Береги фокус и мышь пользователя. Для обычных проверок предпочитай скрытый режим -batchmode -nographics. Не переключай виды на рабочем столе ради снимков. Не закрывай другие экземпляры редактора пользователя. Команды Pipeline выполняются в корне проекта.

Пример запуска отдельного фонового редактора для закрытого проекта в PowerShell 7.

~~~powershell
$editor = 'C:/Program Files/Unity/Hub/Editor/6000.3.24f1/Editor/Unity.exe'
Start-Process -FilePath $editor -WindowStyle Hidden -ArgumentList "-batchmode -nographics -projectPath `"$PWD`" -logFile `"$PWD/Logs/Build.log`""
unity status --until-ready
unity command editor status
unity command script recompile
unity command script recompile_status
~~~

Дождись завершения компиляции. В свежей пустой сессии выполни Prepare.Run для открытия сохранённой District17 и установки параметров сборки. Если редактор уже открыт с несохранёнными изменениями пользователя, оставь сцену как есть. Для тестов нужна сохранённая сцена в Edit Mode.

~~~powershell
unity command script run --file AgentScripts/Prepare.cs --entry Prepare.Run
unity command script run --file AgentScripts/ContractTests.cs --entry ContractTests.Run
unity command script run --file AgentScripts/SiteTests.cs --entry SiteTests.Run
unity command script run --file AgentScripts/MonsterTests.cs --entry MonsterTests.Run
unity command script run --file AgentScripts/SiegeTests.cs --entry SiegeTests.Run
unity command script run --file AgentScripts/AudioTests.cs --entry AudioTests.Run
unity command script run --file AgentScripts/WorldTests.cs --entry WorldTests.Run
unity command script run --file AgentScripts/CrewLoopback.cs --entry CrewLoopback.Run
./Checks/TestNetwork.ps1
unity command console status
unity command build run --target StandaloneWindows64 --confirm true --output-path Builds/Windows-0.3/BlackResin.exe
~~~

Проверь результат через `unity command build status --id <buildId>`. После успеха запусти `./Checks/PackWindows.ps1`. Скрипт создаёт архив версии 0.3 и сверяет хеш каждого файла. Для отдельной проверки камеры в собственной тестовой сессии открой District17 в Play Mode и выполни `unity command script run --file AgentScripts/CameraTests.cs --entry CameraTests.Run`. В собственном фоновом редакторе с -batchmode можно также выполнить `unity command script run --file AgentScripts/FieldSession.cs --entry FieldSession.Run`. Прогони также `unity command script run --file AgentScripts/FrontierTests.cs --entry FrontierTests.Run` для проверки расчётов, находок, помещений и станков. Эти тесты сбрасывают тестовую смену. Затем выйди из Play Mode.

Совместимость по сети требует одинакового детерминированного порядка ресурсов и одинаковой версии протокола. Не меняй порядок данных без обновления чтения и тестовых снимков. Перед релизом проверь путь к смоле, продажу, питание, обе покупки оружия, ослепление Хозяина, помощь упавшему игроку, поражение и посадку. Прогони подключение с отдельного ПК при наличии второго устройства. Не публикуй артефакты и не меняй настройки сети Windows без запроса пользователя.

## Документация

Записывай состояние, исправления, проведённые проверки и известные ограничения в HANDOFF.md. Обновляй README.md при изменении управления. Идеи для следующих контрактов держи в Docs/Design.md отдельно от работающих правил.
