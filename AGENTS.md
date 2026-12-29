# PINE & PANIC  Участок 17

Используй этот проект в его текущей папке. Открой README.md, Docs/Design.md и HANDOFF.md, сверь текущее состояние с Git. Не подменяй исходники из ZIP со сборкой.

## Карта проекта

- Unity 6000.3.24f1, URP 17.3.0, Mono, Windows x64, встроенный Input Manager. Главная сцена Assets/Scenes/District17.unity. Точка входа Shift.Awake. Сцена собирается при запуске.
- В Assets/Scripts лежат Shift.cs (ввод, сессия и представление), ShiftMenus.cs, ShiftHud.cs, ShiftFieldUI.cs и Journal.cs (меню, индикация и схема), Contract.cs, Expedition.cs, FieldJobs.cs, Fort.cs, PredatorControl.cs, BearHunt.cs и Horrors.cs (правила хоста), ContractWire.cs (обмен командами и состоянием), FishSession.cs, FishGate.cs и RoomEnvelope.cs (FishNet, прямой UDP 37117), RelayBridge.cs и BuildTools/Gateway (необязательная пересылка UDP 37118), ShiftOnline.cs и ResinNet.cs (приглашения и выбор адаптера), CrewVoice.cs, PushToTalk.cs, MicPipe.cs, BuildTools/Voice/ResinMic.cpp, VoiceLine.cs, ForestEcho.cs и SpeechCodec.cs (голос, Opus, Подражатель), PineAudio.cs и Assets/Resources/FieldAudio (звуки и пространственное микширование, источники в Docs/AudioCredits.md), District.cs (рельеф и дороги), ResinField.cs и ForestArt.cs (потоковая загрузка), Outposts*.cs, ShiftDetail.cs, Trails.cs, TrailArt.cs и LostArt.cs (объекты и стоянки), Geo.cs, Actors*.cs, EquipmentModels.cs, Impacts.cs, HorrorsArt.cs, HorrorsBestiary.cs и Structures*.cs (геометрия и анимация).
- В Assets/Scripts также есть HandActions.cs, HandsWork.cs и HandProps.cs (захват, передача вещей и положения кистей), GunTiming.cs, AmmoArt.cs, Ballistics.cs и FireFX.cs (оружие), LastBreath.cs и Spatters.cs (гибель), Footing.cs (поверхность шага) и Felling.cs (валка).
- Интернет по коду реализован в InternetRoom.cs и BuildTools/Online с Pion WebRTC. В сборку входит Assets/StreamingAssets/ResinOnline.exe. После правок Go собери через PowerShell 7 и `./Checks/BuildOnline.ps1` с Go для Windows x64, затем обнови импорт Unity. Лицензии собирает тот же скрипт. Передача голосовых данных и правила игры остаются в FishNet.
- Протокол 9 использует MovementWire.cs, GuestTravel.cs, CrewLatency.cs и TriggerFeedback в GunTiming.cs. Груз и сигналы находятся в Freight.cs, FreightArt.cs и FreightView.cs.
- Помощь раненым, страховка и выпавший груз находятся в Rescue.cs и RescueView.cs. Обрыв связи и возврат в живой контракт обрабатывает Rejoin.cs. Лимиты и цены боезапаса лежат в Supplies.cs. Логику охоты ищи в BearSenses.cs, BearRoute.cs, BearRoom.cs и BearTrail.cs, блокировку проходов в Fort.cs. Переход квот находится в Ledger.cs, Daybreak.cs и Voyage.cs. Полки и доставка на весы находятся в Porter.cs, Shift.Port.cs и Structures.Port.cs. Проверяй их через VoyageTests и Checks/VoyageViews.txt. План этапов описан в Docs/Voyage.md. QuotaFile.cs сохраняет только начало следующей квоты. Файлы PineSolo.dat и PineCrew.dat находятся в Application.persistentDataPath. Проверяй их только в отдельном тестовом каталоге Logs, как в QuotaTests. В пакетном режиме загрузка и запись игровых слотов отключены.
- Планшет и выбор рейса находятся в ShiftTablet.cs, TabletScreen.cs и TabletPages.cs. Приборы находятся в FieldSignals.cs, SignalTools.cs, SignalLight.cs, FieldInstruments.cs и PanelDisplay.cs. Исходные данные Миры подключены через Mira.Crew.cs. Инструменты конвертации описаны в BuildTools/Pilot.
- В Assets/Resources находятся Woodcut.shader, Ink.shader и сетевая заготовка Brigade.prefab. В Assets/Settings лежит конфигурация URP.
- Проверки вне Assets находятся в AgentScripts и Checks. Выходные файлы в Builds, логи в Logs. В Git хранить исходники с .meta и документацию.

- Локальная графика находится в PictureOptions, Shift.Picture*, PineGPU, PineUpscaler, PinePacing, ForestBatches и Resources/PineSky.hlsl. Для масштабирования нужны модули AMD и NVIDIA и определение ENABLE_UPSCALER_FRAMEWORK. Нативный модуль задержки собирается командой `./Checks/BuildLatency.ps1`. При сборке Windows рядом с exe нужны AMDUnityPlugin.dll, NVUnityPlugin.dll и nvngx_dlss.dll. Используй PackWindows, затем SmokeWindows.
- Проверяй PictureTests в Edit Mode, PicturePlayTests в скрытом Play Mode. После ProbeBuild запусти `./Checks/BenchGraphics.ps1 -Quality high -Samples 360 -Crew 6`. Это отдельный тест без вывода звука, с камерой в текстуру, без ограничения FPS. Контрольные ракурсы задают Checks/GraphicsViews.txt, Lighting.txt и PictureMenu.txt.

## Проверка

Пользователь заметил, что во время захвата кадров открывалась Unity и экран двигался в стороны. Береги фокус и мышь пользователя. Для обычных проверок предпочитай скрытый режим -batchmode -nographics. Не переключай виды на рабочем столе ради снимков. Не закрывай другие экземпляры редактора пользователя. Команды Pipeline выполняются в корне проекта.

Пример запуска отдельного фонового редактора для закрытого проекта в PowerShell 7.

~~~powershell
$editor = 'C:/Program Files/Unity/Hub/Editor/6000.3.24f1/Editor/Unity.exe'
Start-Process -FilePath $editor -WindowStyle Hidden -ArgumentList "-batchmode -noaudio -nographics -projectPath `"$PWD`" -logFile `"$PWD/Logs/Build.log`""
unity status --until-ready
unity command editor status
unity command script recompile
unity command script recompile_status
~~~

Дождись завершения компиляции. В свежей пустой сессии выполни Prepare.Run для открытия сохранённой District17 и установки параметров сборки. Если редактор уже открыт с несохранёнными изменениями пользователя, оставь сцену как есть. Для тестов нужна сохранённая сцена в Edit Mode.

~~~powershell
unity command script run --file AgentScripts/Prepare.cs --entry Prepare.Run
unity command script run --file AgentScripts/MenuTests.cs --entry MenuTests.Run
unity command script run --file AgentScripts/ContractTests.cs --entry ContractTests.Run
unity command script run --file AgentScripts/SiteTests.cs --entry SiteTests.Run
unity command script run --file AgentScripts/MonsterTests.cs --entry MonsterTests.Run
unity command script run --file AgentScripts/SiegeTests.cs --entry SiegeTests.Run
unity command script run --file AgentScripts/AudioTests.cs --entry AudioTests.Run
unity command script run --file AgentScripts/SpeechTests.cs --entry SpeechTests.Run
unity command script run --file AgentScripts/WorldTests.cs --entry WorldTests.Run
unity command script run --file AgentScripts/CrewLoopback.cs --entry CrewLoopback.Run
./Checks/TestNetwork.ps1
unity command console status
unity command build run --target StandaloneWindows64 --confirm true --output-path 'Builds/Windows-0.9.0/PINE & PANIC.exe'
~~~

Проверь результат через `unity command build status --id <buildId>`. После успеха запусти `./Checks/PackWindows.ps1`. Скрипт создаёт архив версии 0.9.0 и сверяет хеш каждого файла. Для отдельной проверки камеры в собственной тестовой сессии открой District17 в Play Mode и выполни `unity command script run --file AgentScripts/CameraTests.cs --entry CameraTests.Run`. В собственном фоновом редакторе с -batchmode можно также выполнить `unity command script run --file AgentScripts/FieldSession.cs --entry FieldSession.Run`. Прогони также `unity command script run --file AgentScripts/FrontierTests.cs --entry FrontierTests.Run` для проверки расчётов, находок, помещений и станков. Эти тесты сбрасывают тестовую смену. Затем выйди из Play Mode.

После изменения BuildTools/Voice/ResinMic.cpp запусти `./Checks/BuildMic.ps1` с установленными MSVC x64 и Windows SDK. Обнови импорт Assets/StreamingAssets/ResinMic.exe. `./Checks/TestMic.ps1` проверяет таймауты и отмену на отдельной версии имитатора без доступа к устройствам. Для голосового теста двух клиентов используй `./Checks/ProbeFish.ps1 -Players 2 -MicStall`. Проверка настоящего устройства `./Checks/CheckLocalMic.ps1 -CheckDevice` требует отдельного согласия владельца. Счётчик не сохраняет и не воспроизводит звук, отключается автоматически.

В том же скрытом Play Mode нужны MovementTests.Run, FreightTests.Run, KitTests.Run, TransferTests.Run, CutterTests.Run и TreadTests.Run. Для проверки готового игрока используй `./Checks/SmokeWindows.ps1 -Graphics`. Старые CrewLoopback и TestNetwork.ps1 проверяют только тестовый TCP. Для проверки сети игры в остановленном фоновом редакторе собери отдельный игрок с RESIN_TEST_DRIVER.

~~~powershell
unity command script run --file AgentScripts/ProbeBuild.cs --entry ProbeBuild.Run
Get-Content Logs/ProbeBuild.txt
~~~

Дождись Succeeded в Logs/ProbeBuild.txt. Для сборки шлюза нужен .NET 10 SDK. Кадры и звук пишутся из самого тестового игрока в Logs. Для клипа потребуется около 5 ГБ свободного места и ffmpeg с libass. Укажи каталог из вывода Reel.ps1. Сценарий снижает здоровье противников только в тестовых сценах последнего удара. В обычной сборке отсутствуют все тестовые режимы.

~~~powershell
./Checks/PackRelay.ps1 -Publish
./Checks/ProbeFish.ps1 -Players 6 -Cycle -Reject -MicStall
./Checks/ProbeFish.ps1 -Players 2 -DelayMs 200 -DropPercent 5 -JitterMs 30 -MicStall
./Checks/ProbeFish.ps1 -Players 2 -DelayMs 500 -DropPercent 3 -JitterMs 15 -MicStall
./Checks/ProbeFish.ps1 -Players 6 -Cycle -Online -MicStall
./Checks/ProbeFish.ps1 -Players 6 -Cycle -Reject -Relay -MicStall -GatewayPath Builds/Relay-0.4/win-x64/ResinRelay.exe
./Checks/ProbeViews.ps1 -InputFile Checks/Lighting.txt -Width 2560 -Height 1351 -DefaultAPI
./Checks/Reel.ps1 -InputFile Checks/Takes.txt -Width 1280
./Checks/EncodeReel.ps1 -Directory Logs/Reel-<номер>
~~~

Не выводи звук тестов на наушники или динамики. Проверяй голос в памяти с имитатором. Системную громкость не трогай. Не открывай настоящий микрофон повторно без явного согласия пользователя. В NetProbe все варианты используют вымышленный голос. Режим -Online обращается к публичному PeerServer и STUN с одноразовой комнатой. Другие сетевые прогоны используют локальную сеть или loopback. Для искусственной задержки нужен Python 3. Проверка главного меню выполняется в фоновом редакторе измерением шрифтов.

Совместимость по сети требует одинакового детерминированного порядка ресурсов и одинаковой версии протокола. Не меняй порядок данных без обновления чтения и тестовых снимков. Перед релизом проверь путь к смоле, продажу, питание, обе покупки оружия, ослепление Хозяина, помощь упавшему игроку, поражение и посадку. Прогони подключение с отдельного ПК при наличии второго устройства. Не публикуй артефакты и не меняй настройки сети Windows без запроса пользователя.

В скрытом Play Mode дополнительно выполни сценарии AgentScripts через команду `unity command script run --file AgentScripts/QuotaTests.cs --entry QuotaTests.Run`, подставляя имена QuotaTests, FreightTests, MovementTests, KitTests, TransferTests, CutterTests, TreadTests, CameraTests, FieldSession, FrontierTests, YardTests, TabletTests, PilotTests, SignalTests, HuntTests, RescueTests, RejoinTests, ReachTests, ReplayTests, ShelterTests, VoyageTests, MillTests, PitTests, PierTests, StrokeTests, FieldOverlayTests и OpeningTests. После проверок верни редактор в Edit Mode. Команда `python BuildTools/Audio/hunt.py --check` анализирует новые эффекты без звукового выхода.

Входное меню находится в Shift.FirstLight и Shift.Projector. Фильм Assets/StreamingAssets/Briefing.mp4 входит в сборку. Проверки ProbeViews с режимом cinema открывают локальный фильм без аудиовыхода и проверяют перемотку, паузу и возврат. Режим film и сценарии Checks/BriefingShots.txt и Checks/TrailerShots.txt работают только в сборке ProbeBuild. После проверки обычной сборки и ZIP запусти `./Checks/BuildInstaller.ps1`. Он собирает EXE, проверяет содержимое через административное извлечение MSI в Logs и сохраняет снимки мастера без установки на ПК.

## Документация

Записывай состояние, исправления, проведённые проверки и известные ограничения в HANDOFF.md. Обновляй README.md при изменении управления. Идеи для следующих контрактов держи в Docs/Design.md отдельно от работающих правил.
