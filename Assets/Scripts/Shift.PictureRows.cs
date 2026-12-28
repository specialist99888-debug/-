using System;
using UnityEngine;

// The same rows drive pointer hit testing, keyboard input, drawing and the
// hidden player's layout tests. Numeric ranges are in displayed units.
public sealed partial class Shift
{
    sealed class PictureRow
    {
        public readonly string title,hint,suffix,blocked;
        public readonly Func<int> read;
        public readonly Action<int> set;
        public readonly Func<bool> enabled;
        public readonly string[] labels;
        public readonly int min,max,step;
        public readonly bool toggle;
        public bool Available=>enabled==null||enabled();
        public bool Slider=>labels==null;
        public float Fraction=>Mathf.InverseLerp(min,max,read());
        public string Value=>Slider?(min<0&&read()>0?"+":"")+read()+suffix:labels[read()];
        public PictureRow(string title,string hint,Func<int> read,Action<int> set,int min,int max,int step,
            string suffix,string[] labels,bool toggle,Func<bool> enabled,string blocked)
        {
            this.title=title;this.hint=hint;this.read=read;this.set=set;this.min=min;this.max=max;
            this.step=step;this.suffix=suffix;this.labels=labels;this.toggle=toggle;
            this.enabled=enabled;this.blocked=blocked;
        }
        public bool Change(int delta,float slider=-1){
            if(!Available)return false;
            int old=read(),now=old+delta*step;
            if(Slider){
                if(slider>=0)now=min+step*Mathf.RoundToInt((max-min)*Mathf.Clamp01(slider)/step);
                now=Mathf.Clamp(now,min,max);
            }else now=now>max?min:now<min?max:now;
            if(now==old)return false;
            set(now);
            return true;
        }
    }

    static readonly string[] Levels={"Низкая","Средняя","Высокая","Ультра"};
    static readonly string[] DisabledLevels={"Выкл","Средние","Высокие"};
    static readonly string[] Intensity={"Низкое","Среднее","Высокое"};
    static readonly string[] OnOff={"Выкл","Вкл"};
    const string NeedEffects="Включите постобработку на вкладке «Свет».";
    static PictureRow ListRow(string name,string hint,Func<int> read,Action<int> set,string[] labels,Func<bool> when=null,string blocked="")=>
        new(name,hint,read,set,0,labels.Length-1,1,"",labels,false,when,blocked);
    static PictureRow RangeRow(string name,string hint,Func<int> read,Action<int> set,int min,int max,int step=1,
        string suffix="",Func<bool> when=null,string blocked=NeedEffects)=>
        new(name,hint,read,set,min,max,step,suffix,null,false,when,blocked);
    static PictureRow SwitchRow(string name,string hint,Func<bool> read,Action<bool> set,Func<bool> when=null,string blocked=NeedEffects)=>
        new(name,hint,()=>read()?1:0,n=>set(n==1),0,1,1,"",OnOff,true,when,blocked);

    PictureOptions editPicture;
    PictureRow[][] pictureRows;
    PictureRow[] PageRows=>pictureRows[pictureTab];
    int pictureTab,selectedRow;
    const string FixedScale="Этот режим сам задаёт масштаб. Для ручной настройки выберите линейный фильтр или AMD FSR 1.";
    static string FilterTitle(PineFilter which)=>which switch {
        PineFilter.FSR1=>"AMD FSR 1",PineFilter.FSR2=>"AMD FSR 2",PineFilter.DLSS=>"NVIDIA DLSS",
        PineFilter.STP=>"Unity STP",_=>"Линейный"
    };
    static string DriverTitle(int method)=>method switch {
        1=>"Очередь в 1 кадр",2=>"AMD Anti-Lag 2",3=>"NVIDIA Low Latency",4=>"NVIDIA + Boost",_=>"Стандарт"
    };
    string ModeHelp()=>gpu.Active switch {
        PineFilter.DLSS=>"DLSS восстанавливает детали по нескольким кадрам. DLAA сглаживает без снижения разрешения.",
        PineFilter.FSR2=>"FSR 2 использует движение и глубину. Попробуйте «Качество» для чёткости или «Баланс» для FPS.",
        PineFilter.STP=>"Временное сглаживание Unity. Работает на разных видеокартах. Может смягчить детали при поворотах.",
        PineFilter.FSR1=>"Быстрый фильтр AMD. Понизьте масштаб рендера для прироста FPS. При 100% доступна коррекция резкости.",
        _=>"При 100% мир отрисовывается в полном размере. Снизьте масштаб вручную или выберите FSR, DLSS либо STP."
    };
    string LatencyHelp()=>gpu.Pacing.Effective(editPicture.latency) switch {
        2=>"AMD Anti-Lag 2 согласует работу процессора и видеокарты перед опросом мыши и клавиатуры.",
        3=>"Драйвер NVIDIA сокращает ожидание между вводом и выводом кадра. Работает и без DLSS.",
        4=>"Режим Boost запрашивает высокие частоты GPU даже при слабой нагрузке. Выше нагрев и расход энергии.",
        _=>"Более короткая очередь ускоряет отклик мыши и может снизить FPS. Сетевая задержка не изменится."
    };
    PictureRow[] VideoRows(PictureOptions p,string[] goals){
        var methods=Array.FindAll((PineFilter[])Enum.GetValues(typeof(PineFilter)),gpu.Supports);
        var drivers=Array.FindAll(new[]{0,1,2,3,4},gpu.Pacing.Supports);
        var modes=new[]{"Качество","Баланс","Скорость","Макс. скорость","Родное разрешение"};
        var qualities=Array.FindAll(new[]{0,1,2,3,4},gpu.AllowsQuality);
        var models=gpu.CurrentModels();
        var dlss=ListRow("Модель DLSS","«Авто» доверяет выбор библиотеке NVIDIA. Доступные профили зависят от режима качества и видеокарты.",
            ()=>Math.Max(0,Array.IndexOf(models,gpu.Model)),i=>p.dlssPreset=models[i],
            Array.ConvertAll(models,PineGPU.ModelName),()=>models.Length>1,"В этом режиме модель выбирает NVIDIA.");
        Func<bool> manual=()=>!gpu.Temporal;
        return new[]{
            ListRow("Масштабирование","",()=>Math.Max(0,Array.IndexOf(methods,gpu.Active)),
                i=>p.filter=methods[i],Array.ConvertAll(methods,FilterTitle),()=>methods.Length>1,"Нет поддерживаемых фильтров."),
            ListRow("Режим качества","На максимальной скорости исходное разрешение уменьшается втрое. Для 1080p лучше начать с «Качества».",
                ()=>Math.Max(0,Array.IndexOf(qualities,gpu.Quality)),i=>p.precision=qualities[i],Array.ConvertAll(qualities,i=>modes[i]),()=>gpu.Temporal,"Выберите FSR 2, STP или DLSS. Для FSR 1 масштаб задаётся вручную."),
            gpu.Active==PineFilter.DLSS?dlss:RangeRow("Резкость","Контуры кромок, ветвей и вывесок. Если видны светлые ореолы, уменьшите значение.",
                ()=>p.sharpness,i=>p.sharpness=i,0,100,1,"%",()=>gpu.Active==PineFilter.FSR2||
                gpu.Active==PineFilter.FSR1&&p.scale<=100,"Резкость доступна для AMD FSR 1 при масштабе до 100% и для AMD FSR 2."),
            RangeRow("Масштаб рендера","Влияет на чёткость мира и нагрузку на видеокарту. Меню и HUD сохраняют своё разрешение.",
                ()=>p.scale,i=>p.scale=i,50,125,5,"%",manual,FixedScale),
            ListRow("Автомасштаб","При просадках снижает масштаб на время. Цель ограничена лимитом FPS или частотой монитора.",
                ()=>Array.IndexOf(PictureOptions.Goals,p.adaptive),i=>p.adaptive=PictureOptions.Goals[i],goals,manual,FixedScale),
            ListRow("Задержка ввода","",()=>Math.Max(0,Array.IndexOf(drivers,gpu.Pacing.Effective(p.latency))),
                i=>p.latency=drivers[i],Array.ConvertAll(drivers,DriverTitle),()=>gpu.CanQueue,"Недоступно для этого графического API.")
        };
    }
    void DefineOptions(){
        var p=editPicture;
        Func<bool> post=()=>p.effects;
        string[] sizes=Array.ConvertAll(sizesAvailable,Pixels);
        string[] limits=Array.ConvertAll(PictureOptions.Limits,i=>i<0?"Без лимита":i+" FPS");
        string[] goals=Array.ConvertAll(PictureOptions.Goals,i=>i==0?"Выкл":i+" FPS");
        pictureRows=new[]{
            new[]{
                ListRow("Режим экрана","F11 быстро переключает окно и полный экран. При сохранении будет 15 секунд на проверку.",
                    ()=>wantFull?1:0,i=>wantFull=i==1,new[]{"В окне","Без рамки"},()=>CanResize,"Размер окна доступен в версии для Windows."),
                ListRow("Разрешение","Размер окна в пикселях. В режиме без рамки используется разрешение монитора.",
                    ()=>sizeChoice,i=>sizeChoice=i,sizes,()=>CanResize&&!wantFull,
                    "В режиме без рамки используется разрешение монитора. Для ускорения измените масштаб рендера."),
                SwitchRow("Вертикальная синхронизация","Убирает разрывы изображения. На некоторых мониторах увеличивает задержку управления.",
                    ()=>p.vsync,v=>p.vsync=v),
                ListRow("Лимит кадров","Ограничивает FPS в игре. В главном меню лимит снижается до 60, чтобы видеокарта не грелась.",
                    ()=>Array.IndexOf(PictureOptions.Limits,p.fps),i=>p.fps=PictureOptions.Limits[i],limits,()=>!p.vsync,"Отключите вертикальную синхронизацию, чтобы выбрать свой лимит."),
                SwitchRow("Счётчик FPS","Показывает частоту кадров и текущий масштаб рендера во время смены.",()=>p.showFPS,v=>p.showFPS=v)
            },
            new[]{
                ListRow("Сглаживание","FXAA работает быстро, SMAA сохраняет мелкие детали. TAA уменьшает мерцание движения.",
                    ()=>p.aa,i=>p.aa=i,new[]{"Выкл","FXAA","SMAA","TAA"},()=>!gpu.Temporal,"Выбранный на вкладке GPU режим уже выполняет сглаживание."),
                ListRow("Тени","Дальность и разрешение теней от солнца. Снижайте в первую очередь при просадках в лесу.",
                    ()=>p.shadows,i=>p.shadows=i,new[]{"Выкл","Низкие","Средние","Высокие","Ультра"}),
                ListRow("Дальность прорисовки","Влияет на видимость дальних деревьев и детализацию крон. Условия охоты остаются прежними.",
                    ()=>p.range,i=>p.range=i,Levels),
                ListRow("Густота травы","Меняет плотность травы и радиус зарослей. Новые участки появятся постепенно.",
                    ()=>p.grass,i=>p.grass=i,Levels),
                ListRow("Отражения в воде","Больше шагов трассировки для отражений мостков, деревьев и зданий у берега.",
                    ()=>p.water,i=>p.water=i,new[]{"Выкл","Низкие","Высокие","Ультра"}),
                ListRow("Контактные тени","Добавляет мягкие тени в щелях между досками и там, где предметы касаются земли.",
                    ()=>p.occlusion,i=>p.occlusion=i,DisabledLevels),
                ListRow("Световые лучи","Солнечные лучи сквозь кроны зависят от погоды и времени суток.",
                    ()=>p.shafts,i=>p.shafts=i,new[]{"Выкл","Простые","Детальные","Ультра"},()=>p.shadows>0,"Для лучей сквозь ветви включите тени."),
                ListRow("Плотность дождя","Количество видимых капель. Сила ливня и уровень шума в лесу остаются прежними.",
                    ()=>p.rain,i=>p.rain=i,new[]{"Низкая","Средняя","Высокая"})
            },
            new[]{
                SwitchRow("Постобработка","Общий выключатель свечения, цветокоррекции и эффектов объектива. Сглаживание настраивается отдельно.",
                    ()=>p.effects,v=>p.effects=v),
                RangeRow("Свечение (Bloom)","Мягкий свет вокруг раскалённой смолы, окон и ламп. Внутри помещений эффект заметнее.",
                    ()=>p.glow,i=>p.glow=i,0,100,1,"%",post),
                ListRow("Качество свечения","Высокое качество сглаживает ореолы вокруг мелких источников и дальних огней.",
                    ()=>p.bloomQuality,i=>p.bloomQuality=i,Intensity,()=>p.effects&&p.glow>0,"Включите постобработку и увеличьте свечение."),
                ListRow("Тональная компрессия","Нейтральная смягчает яркие блики. ACES добавляет контраст и сильнее меняет цвета.",
                    ()=>p.tone,i=>p.tone=i,new[]{"Выкл","Нейтральная","ACES"},post,NeedEffects),
                RangeRow("Экспозиция","Поднимите яркость, если в лесу теряются детали. Значение изменяет свет всей сцены.",
                    ()=>p.exposure,i=>p.exposure=i,-75,75,5,"",post),
                RangeRow("Контраст","Разница между светлыми и тёмными участками изображения.",()=>p.contrast,i=>p.contrast=i,-30,30,1,"",post),
                RangeRow("Насыщенность","Сила цвета от приглушённых до насыщенных оттенков.",()=>p.saturation,i=>p.saturation=i,-50,50,1,"",post),
                RangeRow("Температура","Влево для холодных оттенков и вправо для тёплого света.",()=>p.warmth,i=>p.warmth=i,-40,40,1,"",post),
                RangeRow("Виньетка","Затемняет края кадра. Поставьте 0 для равномерной яркости.",()=>p.vignette,i=>p.vignette=i,0,55,1,"%",post)
            },
            new[]{
                RangeRow("Угол обзора","Вертикальный угол обзора в игре. Размер оружия и кратность оптического прицела сохраняются.",
                    ()=>p.fov,i=>p.fov=i,55,90,1,"°"),
                RangeRow("Обводка","Насыщенность линий по границам предметов. Уменьшите для более естественной картинки.",
                    ()=>p.contour,i=>p.contour=i,0,125,1,"%"),
                RangeRow("Размытие в движении","Смазывает изображение при поворотах. Для максимальной чёткости оставьте 0.",
                    ()=>p.blur,i=>p.blur=i,0,100,1,"%",post),
                SwitchRow("Глубина резкости","Дальний план мягче за пределами 27 метров. Отключается при чтении планшета и в прицеле.",
                    ()=>p.focus,v=>p.focus=v,post),
                RangeRow("Зерно плёнки","Добавляет фактуру киноплёнки. Уменьшите для чистой картинки в темноте.",
                    ()=>p.grain,i=>p.grain=i,0,100,1,"%",post),
                RangeRow("Хроматическая аберрация","Лёгкое расхождение цветов у края объектива. При дискомфорте оставьте 0.",
                    ()=>p.fringe,i=>p.fringe=i,0,100,1,"%",post)
            },
            VideoRows(p,goals)
        };
    }
}
