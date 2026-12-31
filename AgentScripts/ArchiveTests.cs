using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Flight=FlightBook.Record;

public static class ArchiveTests
{
    // Use real atomic writes to make the fixtures. These files never touch
    // persistentDataPath or contain real tickets.
    public static string Run(){
        if(!Application.isBatchMode||Application.isPlaying)throw new Exception("Hidden Edit only");
        string root=Directory.CreateDirectory(Path.Combine("Logs","Recovery-"+Guid.NewGuid().ToString("N"))).FullName;
        string folder=Path.Combine(root,"Flights"),id=Guid.NewGuid().ToString("N");
        string path=Path.Combine(folder,id+".pine"),bak=path+".bak",tmp=path+".tmp";
        int n=0;
        var errors=new System.Collections.Generic.List<string>();
        void Expect(bool good,string label){if(!good)errors.Add(label);n++;}
        Flight Data(int tick,long stamp=0)=>new Flight(id,"","","Ель",1,1,tick,2,BitConverter.GetBytes(tick),false,stamp);
        var book=new FlightBook(root);
        book.Store(Data(100,100));book.Store(Data(200,200));book.Store(Data(300,300));
        Expect(book.Flush(),"create");
        byte[] current=File.ReadAllBytes(path),previous=File.ReadAllBytes(bak),partial=current.Take(18).ToArray();
        void Copies(byte[] a,byte[] b,byte[] t){
            foreach(var pair in new[]{(path,a),(bak,b),(tmp,t)}){
                if(pair.Item2==null)File.Delete(pair.Item1);
                else File.WriteAllBytes(pair.Item1,pair.Item2);
            }
            book=new FlightBook(root);
        }
        void Check(int seconds,int recovered,string label){
            var r=book.Find(id);
            Expect(r!=null&&r.seconds==seconds&&BitConverter.ToInt32(r.body,0)==seconds&&book.Recovered==recovered&&
                book.Entries.Count==1&&book.Unreadable==0,label);
        }
        Copies(previous,null,current);Check(300,1,"crash before replace");
        Copies(partial,previous,current);Check(300,1,"temporary newer than backup");
        Copies(current,previous,partial);Check(300,0,"partial staging");
        Copies(previous,current,partial);Check(300,1,"rollback of primary");
        Copies(current,null,previous);Check(300,0,"old orphan");
        Copies(null,null,current);Check(300,1,"temp only");
        book.Store(Data(400,400));Expect(book.Flush(),"first write after recovery");
        File.WriteAllBytes(path,partial);book=new FlightBook(root);Check(300,1,"preserve recovered fallback");
        Copies(current,previous,null);book.Close(id);Expect(book.Flush(),"close");
        var closed=File.ReadAllBytes(path);
        File.WriteAllBytes(path,partial);book=new FlightBook(root);
        Expect(book.Find(id)?.ended==true&&book.LatestSolo==null,"do not revive an ended run via backup");
        Copies(previous,null,closed);
        Expect(book.Find(id)?.ended==true,"close during crash");
        Copies(current,previous,null);
        book.Store(Data(401,299));Expect(book.Flush(),"write after clock change");
        book=new FlightBook(root);Check(401,0,"clock correction cannot hide a valid later write");
        Copies(partial,partial,partial);
        Expect(book.Unreadable==1&&book.Entries.Count==0,"one broken ID");
        // A failed save must not look successful because a different slot wrote later.
        Copies(null,null,null);
        Directory.CreateDirectory(path);
        book.Store(Data(500));Expect(!book.Flush(),"destination occupied");
        string other=Guid.NewGuid().ToString("N");
        book.Store(new Flight(other,"","","Чужой рейс",1,1,1,2,new byte[]{7}));
        Expect(!book.Flush()&&book.Fault&&book.Failed(id)&&!book.Failed(other),"independent write errors");
        Directory.Delete(path);
        book.Store(Data(501));Expect(book.Flush()&&!book.Fault,"retry clears only repaired error");
        book=new FlightBook(root);
        Expect(book.Find(id)?.seconds==501&&book.Find(other)?.body[0]==7,"two durable and distinct runs");
        if(errors.Count!=0)return "BUG "+string.Join(", ",errors);
        return "PASS "+n+" file recovery checks, validated staging, backups, closed runs and retry isolation.";
    }
}
