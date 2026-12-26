using System;

// A newer walk command replaces an older one. Button presses and equipment
// changes still use FishNet's reliable, ordered channel. Sequence numbers are
// inside the authenticated envelope and are reset when a seat changes owner.
public static class MovementWire
{
    public const int Bytes=15;
    public static bool Event(byte[] packet)=>packet[7]!=255||packet[8]!=0;
    public static bool Later(uint a,uint b)=>unchecked((int)(a-b))>0;
    public static byte[] Wrap(byte[] command,uint sequence){
        if(command?.Length!=11)throw new ArgumentException("Expected 11 input bytes");
        var packet=new byte[Bytes];
        Buffer.BlockCopy(command,0,packet,0,11);
        packet[11]=(byte)sequence;packet[12]=(byte)(sequence>>8);
        packet[13]=(byte)(sequence>>16);packet[14]=(byte)(sequence>>24);
        return packet;
    }
    public static uint Sequence(byte[] data)=>BitConverter.ToUInt32(data,11);
}
