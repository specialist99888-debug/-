public sealed partial class CrewVoice
{
    // Consent expires together with this connection. The server owns the
    // short-lived snippet and sends an erase message when consent is revoked.
    public bool Echoing=>echo.Playing;
    public bool CanRepeat=>permitted;
    bool permitted;
    public void PermitEcho(bool on){
        if(local<0||!net.Ready)return;
        permitted=on;
        if(!on)Erase(local);
        net.Speak(new byte[]{Permission,(byte)local,(byte)(on?1:0)});
    }
    void Erase(int id){
        if(echo.Talker==id)echo.Clear();
    }
}
