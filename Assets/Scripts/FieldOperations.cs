using System.IO;

// Optional reliable channel. The ordinary crew snapshot stays readable by
// older clients. A joining client enables these fixtures on first full frame.
public sealed partial class Contract
{
    const int OperationsMagic=0x3153504F;
    public bool fieldOps=true;
    internal bool fieldDirty;
    internal bool FieldRunning=>band.Live||band.jam>0||band.lockout>0||culture.Ticking||sluice.Running;
    void WriteOperations(BinaryWriter w){
        w.Write((byte)3);band.Write(w);culture.Write(w);sluice.Write(w);
    }
    void ReadOperations(BinaryReader r,bool frame=false){
        int version=r.ReadByte();
        if(version<1||version>3)throw new InvalidDataException("Версия полевой смены");
        var sheet=new CallSheet();
        sheet.Read(r);
        var specimen=new Culture();
        if(version>=2)specimen.Read(r);
        var gates=new Sluice();
        if(version>=3)gates.Read(r);
        if(frame&&r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Лишние данные в эфире");
        band=sheet;culture=specimen;sluice=gates;fieldOps=true;
        if(frame)Outposts.SyncField(this);
    }
    public byte[] FieldFrame(){
        using var buffer=new MemoryStream(128);
        using var w=new BinaryWriter(buffer);
        w.Write((byte)6);WriteOperations(w);fieldDirty=false;
        return buffer.ToArray();
    }
    public void ReadFieldFrame(BinaryReader r)=>ReadOperations(r,true);
}
