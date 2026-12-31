using System.IO;

// Optional reliable channel. The ordinary crew snapshot stays readable by
// older clients. A joining client enables these fixtures on first full frame.
public sealed partial class Contract
{
    const int OperationsMagic=0x3153504F;
    public bool fieldOps=true;
    internal bool fieldDirty;
    internal bool FieldRunning=>band.Live||band.jam>0||band.lockout>0;
    void WriteOperations(BinaryWriter w){
        w.Write((byte)1);band.Write(w);
    }
    void ReadOperations(BinaryReader r,bool frame=false){
        if(r.ReadByte()!=1)throw new InvalidDataException("Версия полевой смены");
        var sheet=new CallSheet();
        sheet.Read(r);
        if(frame&&r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Лишние данные в эфире");
        band=sheet;fieldOps=true;
    }
    public byte[] FieldFrame(){
        using var buffer=new MemoryStream(32);
        using var w=new BinaryWriter(buffer);
        w.Write((byte)6);WriteOperations(w);fieldDirty=false;
        return buffer.ToArray();
    }
    public void ReadFieldFrame(BinaryReader r)=>ReadOperations(r,true);
}
