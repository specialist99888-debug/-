using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PineDistrict {
    internal sealed class Parcel {
        public const string Game="PINE & PANIC.exe";
        public const string Leaf="PineAndPanic";
        private const string Key=@"Software\Pine District\Installer\PineAndPanic";
        public static string Home {
            get {
                using(var reg=Registry.CurrentUser.OpenSubKey(Key)){
                    return reg==null?null:reg.GetValue("Home") as string;
                }
            }
        }
        public static string Version {
            get {using(var reg=Registry.CurrentUser.OpenSubKey(Key)){return reg==null?null:reg.GetValue("Release") as string;}}
        }
        public static string DefaultFolder {
            get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs",Leaf);}
        }
        public static bool WantsLink {
            get {using(var reg=Registry.CurrentUser.OpenSubKey(Key)){return reg==null||reg.GetValue("Shortcut")!=null;}}
        }
        public static string Below(string folder){
            string root=Path.GetFullPath(folder);
            return string.Equals(Path.GetFileName(root.TrimEnd('\\')),Leaf,StringComparison.OrdinalIgnoreCase)?root.TrimEnd('\\'):Path.Combine(root,Leaf);
        }
        public static string Size(long bytes){
            return bytes>1024*1024*1024L?((double)bytes/1073741824).ToString("0.#")+" ГБ":Math.Ceiling((double)bytes/1048576)+" МБ";
        }
        public static void Validate(string folder,string previous){
            if(!Environment.Is64BitOperatingSystem)throw new IOException("Для игры нужна 64-разрядная Windows.");
            if(folder.Length+Payload.Longest+1>=258)throw new IOException("Выбери папку с более коротким путём.");
            if(folder.IndexOfAny(new[]{'"','\r','\n',';'})>=0||!Path.IsPathRooted(folder))throw new IOException("Проверь путь к папке игры.");
            if(Directory.Exists(folder)&&!string.Equals((previous??"").TrimEnd('\\'),folder,StringComparison.OrdinalIgnoreCase)){
                using(var files=Directory.EnumerateFileSystemEntries(folder).GetEnumerator())if(files.MoveNext())
                    throw new IOException("В папке уже есть файлы. Выбери другое место.");
            }
            if(File.Exists(folder))throw new IOException("Такое имя уже занято файлом. Выбери другое место.");
            var disk=new DriveInfo(Path.GetPathRoot(folder));
            if(disk.IsReady&&disk.AvailableFreeSpace<Payload.Bytes+20971520)throw new IOException("Недостаточно места. Выбери другой диск.");
            if(Process.GetProcessesByName("PINE & PANIC").Length>0)throw new IOException("Закрой PINE & PANIC и повтори установку.");
        }

        // Windows Installer owns installation, upgrades, rollback and removal.
        // None of the paths in the MSI point at the Unity save folder.
        public volatile bool Cancel;
        public volatile int Progress;
        public volatile string Phase;
        long total,done,each;
        bool rollback,estimate;
        delegate int Receiver(IntPtr context,uint message,uint record);
        [DllImport("msi.dll")] static extern uint MsiSetInternalUI(uint level,IntPtr window);
        [DllImport("msi.dll")] static extern uint MsiSetExternalUIRecord(Receiver handler,uint filters,IntPtr context,IntPtr prior);
        [DllImport("msi.dll")] static extern int MsiRecordGetInteger(uint record,uint field);
        [DllImport("msi.dll",CharSet=CharSet.Unicode)] static extern uint MsiInstallProduct(string path,string command);
        [DllImport("msi.dll",CharSet=CharSet.Unicode)] static extern int MsiQueryProductState(string product);
        int Observe(IntPtr ctx,uint message,uint record){
            uint kind=message>>24;
            if(kind==10){
                int op=MsiRecordGetInteger(record,1),n=MsiRecordGetInteger(record,2);
                if(op==0){
                    total=n;done=0;each=0;
                    rollback=MsiRecordGetInteger(record,3)==1;
                    estimate=MsiRecordGetInteger(record,4)==1;
                }else if(op==1)each=MsiRecordGetInteger(record,3)==1?n:0;
                else if(op==2)done+=n;
                else if(op==3)total+=n;
            }else if(kind==9)done+=each;
            else return 0;
            if(rollback)Phase="Отменяем изменения";
            else if(total>0&&!estimate)Progress=Math.Max(Progress,(int)(20+65*Math.Min(1.0,done/(double)total)));
            return Cancel&&!rollback?2:1;
        }
        public static string Sha(Stream file){
            using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(file)).Replace("-","");
        }
        static Stream Asset(string name){
            Stream st=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if(st==null)throw new IOException("Нет данных игры. Скачай установщик ещё раз.");
            return st;
        }
        public void Unpack(string output){
            Phase="Проверяем комплект";
            using(var input=Asset("Forest.msi"))
            using(var file=new FileStream(output,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
                var buf=new byte[1048576];int read;
                while((read=input.Read(buf,0,buf.Length))>0){
                    if(Cancel)throw new OperationCanceledException();
                    file.Write(buf,0,read);Progress=(int)(14L*file.Length/input.Length);
                }
                file.Position=0;
                if(Sha(file)!=Payload.Hash)throw new IOException("Комплект повреждён. Скачай установщик ещё раз.");
                Progress=19;
            }
        }
        public void Check(string dir){
            Phase="Сверяем файлы игры";
            using(var reader=new StreamReader(Asset("game.files"))){
                string line;int n=0;
                while((line=reader.ReadLine())!=null){
                    var data=line.Split('~');string path=Path.Combine(dir,data[2]);
                    using(var file=File.OpenRead(path)){
                        if(file.Length!=long.Parse(data[0])||Sha(file)!=data[1])
                            throw new IOException("Не удалось проверить "+Path.GetFileName(path)+". Повтори установку.");
                    }
                    Progress=85+15*++n/Payload.Count;
                }
                if(n!=Payload.Count)throw new IOException("Неполный комплект файлов.");
            }
        }
#if QA
        public void ProbeWindows(){
            Receiver hook=Observe;
            uint old=MsiSetInternalUI(2,IntPtr.Zero);
            try{
                if(MsiSetExternalUIRecord(hook,(1u<<10)|(1u<<9),IntPtr.Zero,IntPtr.Zero)!=0)
                    throw new IOException("Progress hook");
                MsiQueryProductState(Payload.Code);
            }finally{
                MsiSetExternalUIRecord(null,0,IntPtr.Zero,IntPtr.Zero);
                MsiSetInternalUI(old,IntPtr.Zero);
                GC.KeepAlive(hook);
            }
        }
#endif
        public void Run(string dir,bool desktop){
            Validate(dir,Home);
            var tempDrive=new DriveInfo(Path.GetPathRoot(Path.GetTempPath()));
            using(var src=Asset("Forest.msi")){
                if(tempDrive.IsReady&&tempDrive.AvailableFreeSpace<src.Length+20971520+
                    (string.Equals(tempDrive.Name,Path.GetPathRoot(dir),StringComparison.OrdinalIgnoreCase)?Payload.Bytes:0))
                    throw new IOException("На диске с временными файлами недостаточно места.");
            }
            string staging=Path.Combine(Path.GetTempPath(),"PineSetup-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            string package=Path.Combine(staging,"Forest.msi");
            try{
                Unpack(package);
                if(Cancel)throw new OperationCanceledException();
                string args="REBOOT=ReallySuppress INSTALLFOLDER=\""+dir+"\" PPDESKTOP="+(desktop?"1":"0");
                if(MsiQueryProductState(Payload.Code)==5)args+=" REINSTALL=ALL REINSTALLMODE=vaums";
                Phase="Устанавливаем игру";Progress=20;
                uint old=MsiSetInternalUI(2,IntPtr.Zero);
                Receiver hook=Observe;
                uint status;
                try{
                    if(MsiSetExternalUIRecord(hook,(1u<<10)|(1u<<9),IntPtr.Zero,IntPtr.Zero)!=0)
                        throw new IOException("Не запустилась служба установки Windows.");
                    status=MsiInstallProduct(package,args);
                } finally {
                    MsiSetExternalUIRecord(null,0,IntPtr.Zero,IntPtr.Zero);
                    MsiSetInternalUI(old,IntPtr.Zero);
                    GC.KeepAlive(hook);
                }
                if(status==1602)throw new OperationCanceledException();
                if(status==1618)throw new IOException("Windows устанавливает другую программу. Повтори чуть позже.");
                if(status==1638)throw new IOException("Уже есть более новая версия игры.");
                if(status!=0&&status!=3010)throw new IOException("Windows Installer вернул код "+status+". Проверь права на папку и место на диске.");
                Check(dir);
            }finally{
                try {File.Delete(package);Directory.Delete(staging,false);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }

    internal sealed class Trail : Form {
        const int W=970,H=606,L=404;
        readonly Bitmap art;
        readonly Color night=Color.FromArgb(17,34,36),paper=Color.FromArgb(254,238,200),
            orange=Color.FromArgb(255,170,56),cool=Color.FromArgb(165,198,193),slate=Color.FromArgb(37,61,64),
            tint=Color.FromArgb(91,225,182),coral=Color.FromArgb(255,133,108);
        readonly float units;
        readonly string older;
        readonly System.Windows.Forms.Timer clock=new System.Windows.Forms.Timer();
        readonly ToolTip hint=new ToolTip();
        sealed class Surface : Button { protected override void OnPaint(PaintEventArgs e){} }
        sealed class Toggle : CheckBox { protected override void OnPaint(PaintEventArgs e){} }
        readonly Button open=new Surface(),change=new Surface(),next=new Surface(),exit=new Surface(),small=new Surface();
        readonly CheckBox desktop=new Toggle();
        string folder,report="";
        bool busy,finished;
        Parcel job;
        int hover=-1,keyboard=-1;

        static void SetFocusStyle(ButtonBase b,string name){
            b.UseVisualStyleBackColor=false;b.Text=name;b.AccessibleName=name;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
            b.Cursor=Cursors.Hand;b.TabStop=true;b.BackColor=Color.Transparent;
            b.FlatAppearance.MouseOverBackColor=Color.Transparent;b.FlatAppearance.MouseDownBackColor=Color.Transparent;
        }
        void Bind(ButtonBase button,int index,int x,int y,int w,int h,string name){
            // Native focus and automation semantics, one shared visual pass.
            button.Bounds=Rectangle.Round(new RectangleF(x*units,y*units,w*units,h*units));
            button.TabIndex=index;
            SetFocusStyle(button,name);
            button.Text="";
            button.GotFocus+=delegate{keyboard=index;InvalidateAll();};
            button.LostFocus+=delegate{keyboard=-1;InvalidateAll();};
            button.MouseEnter+=delegate{hover=index;InvalidateAll();};
            button.MouseLeave+=delegate{hover=-1;InvalidateAll();};
            Controls.Add(button);
        }
        void InvalidateAll(){
            if(!IsDisposed){Invalidate();foreach(Control c in Controls)c.Invalidate();}
        }
        public Trail(){
            Text="PINE & PANIC  /  Установка";StartPosition=FormStartPosition.CenterScreen;
            BackColor=night;FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;KeyPreview=true;
            Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            float dpi;
            using(Graphics g=Graphics.FromHwnd(IntPtr.Zero)){dpi=g.DpiX/96f;}
            var work=Screen.FromPoint(Cursor.Position).WorkingArea;
            units=Math.Min(Math.Max(1f,dpi),Math.Min((work.Width-24f)/W,(work.Height-24f)/H));
            ClientSize=new Size((int)Math.Round(W*units),(int)Math.Round(H*units));
            using(Stream src=Assembly.GetExecutingAssembly().GetManifestResourceStream("Poster"))
            using(var photo=Image.FromStream(src)){
                art=new Bitmap((int)Math.Ceiling(L*units),(int)Math.Ceiling(H*units));
                using(Graphics g=Graphics.FromImage(art)){
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(photo,new Rectangle(0,0,art.Width,art.Height));
                }
            }
            older=Parcel.Version;
            folder=Parcel.Home;
            if(string.IsNullOrEmpty(folder))folder=Parcel.DefaultFolder;
            folder=folder.TrimEnd('\\');
            desktop.Checked=Parcel.WantsLink;desktop.Appearance=Appearance.Button;
            Bind(next,0,451,479,471,72,"Установить");
            Bind(change,1,451,291,471,54,"Выбрать папку");
            Bind(desktop,2,451,366,468,40,"Ярлык на рабочем столе");
            Bind(open,3,452,560,465,35,"Открыть папку");
            Bind(exit,4,914,15,39,39,"Закрыть");
            Bind(small,5,871,15,38,39,"Свернуть");
            desktop.FlatAppearance.CheckedBackColor=Color.Transparent;
            desktop.CheckedChanged+=delegate{InvalidateAll();};
            next.Click+=delegate{Continue();};
            exit.Click+=delegate{Close();};
            open.Click+=delegate{if(finished)try{Process.Start(new ProcessStartInfo(folder){UseShellExecute=true});}catch(Exception){report="Не удалось открыть папку.";InvalidateAll();}};
            change.Click+=delegate{Pick();};
            small.Click+=delegate{WindowState=FormWindowState.Minimized;};
            clock.Interval=70;
            clock.Tick+=delegate{if(busy){next.Enabled=!job.Cancel&&job.Progress<85;InvalidateAll();}};
            AcceptButton=next;
            RefreshState();
        }
        [DllImport("user32.dll")]static extern bool ReleaseCapture();
        [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr w,IntPtr l);
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Left&&!busy&&(e.Y<79*units||e.X<L*units)){
                ReleaseCapture();SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero);
            }
        }
        protected override void OnKeyDown(KeyEventArgs e){
            if(e.KeyCode==Keys.Escape){Close();e.Handled=true;}
            base.OnKeyDown(e);
        }
        protected override void OnFormClosing(FormClosingEventArgs e){
            if(busy){e.Cancel=true;if(e.CloseReason==CloseReason.UserClosing)Stop();}
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing){
            if(disposing){if(art!=null)art.Dispose();hint.Dispose();clock.Dispose();}
            base.Dispose(disposing);
        }
        void RefreshState(){
            desktop.Visible=!finished&&!busy;
            open.Visible=finished;
            change.Visible=!finished&&!busy&&older==null;
            hint.SetToolTip(change,folder);
            next.AccessibleName=ButtonText();
            next.Enabled=!busy||(!job.Cancel&&job.Progress<85);
            exit.Enabled=!busy;
            if(busy)clock.Start();else clock.Stop();
            InvalidateAll();
        }
        void Pick(){
            using(var dialog=new FolderBrowserDialog()){
                dialog.Description="Куда установить PINE & PANIC? В выбранной папке появится папка PineAndPanic.";
                dialog.SelectedPath=Path.GetDirectoryName(folder);
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                folder=Parcel.Below(dialog.SelectedPath);report="";RefreshState();
            }
        }
        void Stop(){
            if(job.Cancel||job.Progress>=85)return;
            job.Cancel=true;RefreshState();
        }
        string ButtonText(){
            if(finished)return "Играть";
            if(busy)return job.Cancel?"Отмена…":job.Progress>=85?"Проверяем файлы…":"Отменить";
            if(older==Payload.Version)return "Восстановить";
            return older==null?"Установить":"Обновить";
        }
        async void Continue(){
            if(busy){Stop();return;}
            if(finished){
                try{
                    Process.Start(new ProcessStartInfo(Path.Combine(folder,Parcel.Game)){WorkingDirectory=folder,UseShellExecute=false});
                    Close();
                }catch(Exception){report="Не удалось запустить игру. Проверь папку.";InvalidateAll();}
                return;
            }
            report="";job=new Parcel();busy=true;
            string where=folder;bool link=desktop.Checked;
            RefreshState();
            try{
                await System.Threading.Tasks.Task.Run(delegate{job.Run(where,link);});
                finished=true;
            }catch(OperationCanceledException){report="Установка отменена.";}
             catch(IOException e){report=e.Message;}
             catch(UnauthorizedAccessException){report="Нет доступа к папке. Выбери другое место.";}
             catch(Exception){report="Проверь свободное место и доступ к папке игры.";}
            finally{busy=false;RefreshState();}
        }

        static PointF Pt(float x,float y){return new PointF(x,y);}
        static void Line(Graphics g,Color c,float width,float x,float y,float a,float b){
            using(Pen p=new Pen(c,width)){g.DrawLine(p,x,y,a,b);}
        }
        static void Box(Graphics g,Color c,float x,float y,float w,float h,float clip=0){
            using(Brush b=new SolidBrush(c)){
                if(clip<=0)g.FillRectangle(b,x,y,w,h);
                else g.FillPolygon(b,new[]{Pt(x+clip,y),Pt(x+w,y),Pt(x+w,y+h-clip),Pt(x+w-clip,y+h),Pt(x,y+h),Pt(x,y+clip)});
            }
        }
        static void TextAt(Graphics g,string value,string font,float size,Color color,float x,float y,float w,float h,bool bold=false,int align=0,bool path=false,bool wrap=false){
            using(Font f=new Font(font,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(Brush b=new SolidBrush(color))
            using(StringFormat placement=new StringFormat(StringFormat.GenericTypographic)){
                placement.LineAlignment=StringAlignment.Center;
                placement.Alignment=(StringAlignment)align;
                placement.Trimming=path?StringTrimming.EllipsisPath:StringTrimming.EllipsisCharacter;
                placement.FormatFlags=wrap?StringFormatFlags.LineLimit:StringFormatFlags.NoWrap;
                g.DrawString(value,f,b,new RectangleF(x,y,w,h),placement);
            }
        }
        bool Hot(int id){return hover==id||keyboard==id&&ShowFocusCues;}
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;var state=g.Save();g.DrawImageUnscaled(art,0,0);
            g.ScaleTransform(units,units);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            Panel(g);g.Restore(state);
        }
        void Panel(Graphics g){
            const string sans="Segoe UI",title="Impact";
            Box(g,night,L,0,W-L,H);
            for(int j=0;j<3;j++){
                float x=456+13*j;
                Line(g,orange,8,x,49,x+7.6f,28);
            }
            TextAt(g,"С Е В Е Р    /    О Т Д Е Л   С Н А Б Ж Е Н И Я",sans,12.5f,cool,506,17,336,43,true);
            Box(g,Hot(4)?slate:night,914,15,39,39,6);
            Line(g,Hot(4)?orange:paper,2,926,27,941,42);Line(g,Hot(4)?orange:paper,2,941,27,926,42);
            Line(g,Hot(5)?orange:cool,2,883,37,899,37);
            TextAt(g,"PINE",title,86,paper,448,65,161,110);
            TextAt(g,"&",title,77,orange,609,69,67,108);
            TextAt(g,"PANIC",title,86,paper,676,65,245,110);
            string kicker=finished?"ГОТОВО  /  МОЖНО ВЫЛЕТАТЬ":busy?"ПОДГОТОВКА К ВЫЛЕТУ":"УСТАНОВКА ИГРЫ";
            TextAt(g,kicker,sans,14.4f,finished?tint:orange,453,177,329,33,true);
            TextAt(g,"V "+Payload.Version+"   /   WIN64","Consolas",15.5f,cool,697,177,223,33,true,2);
            Box(g,slate,452,224,471,1.8f);
            if(finished){
                TextAt(g,"Бригада в сборе!",sans,34,paper,451,245,470,61,true);
                TextAt(g,"Один рейс длится три смены. Собирай груз и вернись к дирижаблю до взлёта.",sans,19.5f,cool,453,309,469,69,false,0,false,true);
                TextAt(g,"Играть вместе можно через код комнаты.",sans,17.4f,tint,453,378,468,44,true);
                TextAt(g,"Открыть папку игры",sans,16,Hot(3)?orange:cool,453,557,466,37,true,1);
            }else if(busy){
                TextAt(g,job.Phase??"Открываем комплект",sans,23,paper,451,256,378,46,true);
                TextAt(g,job.Progress+"%","Consolas",30,orange,820,245,100,64,true,2);
                for(int j=0;j<29;j++)Box(g,j*100<job.Progress*29?orange:slate,453+j*16.19f,325,13.3f,29);
                TextAt(g,folder,sans,16,cool,452,370,462,33,false,0,true);
                TextAt(g,"Сохранения и настройки останутся на месте.",sans,15.8f,tint,453,416,465,33);
            }else{
                TextAt(g,"Папка игры",sans,18,paper,452,246,186,35,true);
                TextAt(g,"На диске  "+Parcel.Size(Payload.Bytes),sans,16.3f,cool,657,246,264,35,false,2);
                Box(g,Hot(1)?Color.FromArgb(51,83,85):slate,451,291,471,54,6);
                if(older==null){
                    Box(g,Hot(1)?orange:cool,879,308,13,9,2);Box(g,Hot(1)?orange:cool,879,312,26,15,2);
                    Line(g,night,1.3f,880,314,906,314);
                }
                TextAt(g,folder,sans,16.6f,paper,469,292,older==null?388:440,52,false,0,true);
                Box(g,desktop.Checked?orange:slate,453,375,23,23,3);
                if(desktop.Checked){Line(g,night,3,458,386,463,391);Line(g,night,3,462,391,472,381);}
                TextAt(g,"Создать ярлык на рабочем столе",sans,18,Hot(2)?orange:paper,491,366,423,40,true);
                if(report=="")TextAt(g,older==null?"Только для этой учётной записи Windows.":"Квоты и настройки не изменятся.",sans,16.4f,cool,452,414,470,36);
            }
            if(report!="")TextAt(g,report,sans,15.6f,coral,452,413,469,55,true,0,false,true);
            Color bg=busy?slate:Hot(0)?paper:orange;
            Box(g,bg,451,479,471,72,12);
            TextAt(g,ButtonText().ToUpperInvariant(),sans,22.7f,busy?paper:night,479,478,374,73,true);
            if(!busy){
                Line(g,night,3,862,515,891,515);
                Line(g,night,3,879,504,891,516);Line(g,night,3,879,526,891,514);
            }
            if(!finished)TextAt(g,"Справка и лицензии входят в комплект игры",sans,14.5f,cool,451,557,471,33,false,1);
        }

#if QA
        void Photograph(string dir,string name){
            using(var shot=new Bitmap(ClientSize.Width,ClientSize.Height)){
                DrawToBitmap(shot,new Rectangle(Point.Empty,ClientSize));
                shot.Save(Path.Combine(dir,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        internal void Review(string dir,string installed,string finalExe){
            var handle=Handle;
            if(change.Bounds.Width<100||change.AccessibleName==""||next.AccessibleName=="")throw new IOException("Folder button");
            string target=Parcel.Below(dir);
            if(Parcel.Below(target+"\\")!=target||Path.GetDirectoryName(target)!=dir)throw new IOException("Folder selection");
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(target,"Existing.txt"),"Test");
            try{Parcel.Validate(target,null);throw new InvalidOperationException("Replacing unknown installation");}
            catch(IOException e){if(!e.Message.Contains("уже есть файлы"))throw;}
            folder=@"C:\Users\Игрок\AppData\Local\Programs\PineAndPanic";
            Photograph(dir,"Setup");
            desktop.Checked=false;
            folder=@"D:\Игры\Новая папка с очень длинным названием компании Север\Сборки\PineAndPanic";
            report="В папке уже есть файлы. Выбери другое место.";
            Photograph(dir,"Change");
            report="";busy=true;
            job=new Parcel{Phase="Устанавливаем игру",Progress=62};RefreshState();
            Photograph(dir,"Progress");
            job.ProbeWindows();
            job.Unpack(Path.Combine(dir,"Checked.msi"));
            job.Check(installed);
            if(job.Progress!=100)throw new IOException("Progress");
            bool caught=false;
            try{job.Check(target);}catch(IOException){caught=true;}
            if(!caught)throw new IOException("Incomplete installation accepted");
            job.Cancel=true;
            try{job.Unpack(Path.Combine(dir,"Cancelled.tmp"));throw new InvalidOperationException("Missing cancellation");}
            catch(OperationCanceledException){}
            if(!string.IsNullOrEmpty(finalExe)){
                var release=Assembly.ReflectionOnlyLoadFrom(finalExe);
                foreach(var name in new[]{"Forest.msi","game.files","Poster"}){
                    using(var s=release.GetManifestResourceStream(name))
                    using(var test=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
                        if(s==null||test==null||Parcel.Sha(s)!=Parcel.Sha(test))throw new IOException("Different resources in release");
                    }
                }
                using(var ico=System.Drawing.Icon.ExtractAssociatedIcon(finalExe))
                using(var preview=ico.ToBitmap())preview.Save(Path.Combine(dir,"SetupIcon.png"));
                using(var ico=System.Drawing.Icon.ExtractAssociatedIcon(Path.Combine(installed,Parcel.Game)))
                using(var preview=ico.ToBitmap())preview.Save(Path.Combine(dir,"GameIcon.png"));
            }
            busy=false;finished=true;RefreshState();
            Photograph(dir,"Complete");
        }
#endif
    }

    internal static class Program {
        [STAThread] static void Main(string[] args){
            try{
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using(var app=new Trail()){
#if QA
                    app.Review(args[0],args[1],args.Length>2?args[2]:"");
#else
                    Application.Run(app);
#endif
                }
            }catch(Exception e){
#if QA
                if(args.Length>0)File.WriteAllText(Path.Combine(args[0],"Review.txt"),e.ToString());
#else
                MessageBox.Show("Не удалось открыть установщик. Проверь комплект и повтори запуск.\r\n"+e.Message,"PINE & PANIC",MessageBoxButtons.OK,MessageBoxIcon.Error);
#endif
                Environment.ExitCode=1;
            }
        }
    }
}
