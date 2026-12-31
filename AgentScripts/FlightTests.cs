using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.IO.Compression;
using UnityEngine;
using Flight=FlightBook.Record;

public static class FlightTests
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Run(){
        if(!Application.isBatchMode||!Application.isPlaying)throw new Exception("Hidden Play only");
        var shift=UnityEngine.Object.FindFirstObjectByType<Shift>();
        var bookField=typeof(Shift).GetField("book",Hidden);
        if(bookField.GetValue(shift)!=null)throw new Exception("Test must not use a player profile");
        string folder=Directory.CreateDirectory(Path.Combine("Logs","Flights-"+Guid.NewGuid().ToString("N"))).FullName;
        var book=new FlightBook(folder);
        int n=0;
        void Require(bool good,string label){if(!good)throw new Exception(label+" / "+n);n++;}
        object Call(string name,params object[] args)=>typeof(Shift).GetMethod(name,Hidden).Invoke(shift,args);
        void Home()=>Call("Home","");
        void Save()=>Require((bool)Call("SoloSave"),"manual autosave");
        void New(){shift.StartContract(0);Require(shift.game.live,"new contract");}
        try{
            Home();bookField.SetValue(shift,book);
            New();var first=shift.game;var p=first.crew[0];
            p.pack=true;p.shellGun=true;p.tube=4;p.tool=2;p.hp=67;
            p.timber=3;p.load[0]=3;p.cargo=3;p.haul=90;
            first.day=2;first.time=212;first.cash=548;first.gates[1]=3;first.boosted=true;
            first.hits[135]=0;
            Vector3 at=p.p;p.acceptedInput=400;p.holding=true;
            Save();first.time+=4;Home();
            Require(book.Flush()&&book.Entries.Count==1,"flush on exit");
            string id=book.LatestSolo.id;
            New();shift.game.time=3;Save();Home();
            Require(book.Flush()&&book.Entries.Count==2&&book.LatestSolo.id!=id,"independent worlds");
            book=new FlightBook(folder);bookField.SetValue(shift,book);
            var prior=book.Find(id);
            Require(prior!=null&&prior.day==2&&prior.seconds==216,"read middle of shift from disk");
            Call("ResumeRun",prior);
            var saved=shift.game;Require(saved!=null&&saved.live&&!saved.gathering,"restore gameplay");
            var q=saved.crew[0];
            Require(saved.day==2&&saved.time==216&&saved.cash==548&&saved.gates[1]==3&&saved.boosted,"base and time");
            Require(q!=null&&q.p==at&&q.hp==67&&q.pack&&q.shellGun&&q.tube==4&&q.tool==2,"position and kit");
            Require(q.cargo==3&&q.timber==3&&q.haul==90&&q.load[0]==3&&saved.hits[135]==0,"harvest");
            Require(q.acceptedInput==0&&!q.holding&&q.task<0,"no stale commands");
            first=null;
            for(int i=1;i<=12;i++){saved.time=216+i;Save();}
            Require(book.Flush()&&new FlightBook(folder).Find(id).seconds==228,"ordered background writes");
            string path=Path.Combine(folder,"Flights",id+".pine");
            File.WriteAllBytes(path,new byte[9]);
            var backup=new FlightBook(folder);
            Require(backup.Recovered==1&&backup.Find(id).seconds==227&&backup.Entries.Count==2,"backup after torn write");
            File.WriteAllBytes(path+".bak",new byte[7]);
            var bad=new FlightBook(folder);
            Require(bad.Unreadable==1&&bad.Entries.Count==1,"damaged entry does not hide others");
            Save();Require(book.Flush()&&new FlightBook(folder).Find(id)!=null,"repair primary");
            saved.state=Contract.Result.Wiped;Call("FinishQuota");Home();
            Require(book.Flush(),"end run");
            var retired=new FlightBook(folder);
            Require(retired.Find(id).ended&&retired.Find(id).body.Length==0&&retired.LatestSolo.id!=id,"only the completed world retired");
            string code="ABCD23EF",key=Guid.NewGuid().ToString("N"),netId=Guid.NewGuid().ToString("N");
            retired.Store(new Flight(netId,code,key,"Контроль",2,3,111,2,new byte[220]));
            Require(retired.Flush()&&new FlightBook(folder).ByCode(code).pass==key,"resume ticket persisted per run");
            retired.Close(netId);Require(retired.Flush()&&new FlightBook(folder).ByCode(code)==null,"no automatic return to ended crew");
            // A folder occupying the destination reliably forces a failed replace,
            // without altering permissions, exhausting disk space or using real saves.
            New();
            var active=shift.game;active.time=333;
            string flight=(string)typeof(Shift).GetField("flightId",Hidden).GetValue(shift);
            string block=Path.Combine(folder,"Flights",flight+".pine");
            Directory.CreateDirectory(block);
            Call("ExitRun");
            Require(shift.game==active&&!book.Flush(),"failed write keeps active world");
            Call("NetworkTick");Call("FinishQuota");
            Require(shift.game==active&&((string)Call("SaveHint")).Contains("Ошибка"),"retry prompt");
            Directory.Delete(block);
            active.time=354;Call("ExitRun");
            Require(book.Flush()&&shift.game==active,"commit before leaving");
            Call("NetworkTick");
            Require(shift.game==null&&!book.Writing&&new FlightBook(folder).Find(flight)?.seconds==354,"exit once with latest timestamp");
            var baseFrame=Enumerable.Range(0,200).Select(i=>(byte)(i+1)).ToArray();
            using var stream=new MemoryStream();
            stream.Write(new byte[]{1,1,0,0,0,200,0,0},0,8);
            using(var zip=new DeflateStream(stream,CompressionMode.Compress,true))zip.Write(baseFrame,0,baseFrame.Length);
            var picture=NorthSession.Unpack(null,stream.ToArray());
            Require(baseFrame.SequenceEqual(picture),"full frame");
            var change=new byte[]{1,2,0,0,0,200,0,1,7,0,2,45,46,199,0,1,0};
            var next=NorthSession.Unpack(picture,change);
            Require(next[7]==45&&next[8]==46&&next[199]==0&&next[9]==baseFrame[9],"delta frame");
            void Invalid(byte[] source,byte[] message){
                try{NorthSession.Unpack(source,message);}catch(InvalidDataException){n++;return;}
                throw new Exception("malformed frame accepted");
            }
            Invalid(null,change);
            Invalid(next,change.Take(12).ToArray());
            change[13]=200;Invalid(next,change);
            change[13]=8;Invalid(next,change);
            change[7]=19;Invalid(next,change);
            return "PASS "+n+" campaign checks. Mid-shift return, independent slots, inventory, torn-file recovery, tickets, terminal states, full frames and deltas.";
        }finally{
            book.Flush();bookField.SetValue(shift,null);Home();shift.StartContract(0);
        }
    }
}
