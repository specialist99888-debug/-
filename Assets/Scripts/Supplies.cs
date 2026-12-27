using System;
using Op=Contract.ActionId;

public sealed partial class Contract
{
    // Total carried rounds include the chamber and magazine. Older crews
    // may arrive with more; they keep the excess but cannot restock it.
    public const int SaleShells=12,SaleRounds=8,SaleFlash=3;
    public static int ShellRoom(Crew p)=>p.shellGun?Math.Max(0,(p.pack?48:36)-p.ammo):0;
    public static int RifleRoom(Crew p)=>p.longGun?Math.Max(0,(p.pack?30:25)-p.rounds):0;
    public static int FlashRoom(Crew p)=>Math.Max(0,(p.pack?9:6)-p.flashes);
    public static bool CanCraftAmmo(Crew p)=>ShellRoom(p)>=8||RifleRoom(p)>=5;
    static void Refill(Crew p,int loose,int rifle,int flash){
        p.ammo+=Math.Min(ShellRoom(p),loose);
        p.rounds+=Math.Min(RifleRoom(p),rifle);
        p.flashes+=Math.Min(FlashRoom(p),flash);
    }
    public static int Quote(Crew p,Op op,int price){
        if(op==Op.Cells)return Math.Min(SaleFlash,FlashRoom(p))*price/SaleFlash;
        if(op!=Op.Ammo)return price;
        int available=Math.Min(ShellRoom(p),SaleShells)+Math.Min(RifleRoom(p),SaleRounds);
        int pack=(p.shellGun?SaleShells:0)+(p.longGun?SaleRounds:0);
        return pack==0?0:(price*available+pack-1)/pack;
    }
    public static string PackNote(Crew p,Op op,string note){
        if(op==Op.Cells)return "В запасе "+p.flashes+" из "+(p.pack?9:6)+"    /    X  Ослепить";
        if(op!=Op.Ammo||!p.shellGun&&!p.longGun)return note;
        string shell=p.shellGun?"Дробь +"+Math.Min(SaleShells,ShellRoom(p)):"";
        string rifle=p.longGun?"Винтовочные +"+Math.Min(SaleRounds,RifleRoom(p)):"";
        return shell+(p.shellGun&&p.longGun?"     ":"")+rifle;
    }
}
