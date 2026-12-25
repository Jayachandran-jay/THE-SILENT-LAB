// Story-only terminal. No sockets, shell execution or system credentials.
internal sealed class FirstSignal
{
    public bool Read { get; private set; }
    public bool Complete { get; private set; }
    public bool Remote { get; private set; }
    public bool HatchOpen { get; set; }
    public bool Linked { get; private set; }
    public bool Located => Linked && logs==7;
    int logs;
    public int Progress=>logs|(Read?8:0)|(Complete?16:0)|(Linked?32:0);
    public void Restore(int progress){
        logs=progress&7;Read=(progress&8)!=0;Complete=(progress&16)!=0;
        Linked=(progress&32)!=0;Remote=false;
    }
    public void Inspect()=>Read=true;
    public void PowerOff(){Remote=false;Linked=false;}
    public void Disconnect()=>Remote=false;

    public string[] Field(string cmd){
        if(!Linked)return null;
        switch(cmd){
            case "ls":return new[]{"notes.txt  site.status"};
            case "cat notes.txt":return new[]{"Site relay connected. See site.status."};
            case "cat site.status":
                if(!Located)return new[]{"FIELD-03   /   AARANYA   /   LINK UP",
                    "R01 > R04 > R09 > R17 > R18 > R23   ONLINE",
                    "Review route, power and facilities logs on SEC-01."};
                return new[]{"FIELD-03   /   AARANYA   /   LINK UP",
                "R01 > R04 > R09 > R17 > R18 > R23   ONLINE",
                "B2 access: H-02, right of the camera wall.",
                "Look down inside the brick recess.",
                HatchOpen?"Hatch sensor: OPEN":"Hatch sensor: SEALED"};
            case "nmap":return new[]{"Field link restricted to site telemetry."};
            default:return cmd.StartsWith("nmap ")?new[]{"Field link restricted to site telemetry."}:null;
        }
    }
    public string[] Input(string text){
        string cmd=string.Join(" ",text.Split(new[]{' ','\t'},System.StringSplitOptions.RemoveEmptyEntries));
        if(Remote)return Archive(cmd);
        if(cmd=="cat notes.txt"&&Read)return new[]{"Night shift / Archive maintenance",
            "Use the address on the work order.",
            "Staff ID on the handover slip.",
            "The archive trusts this desk's staff key."};
        if(cmd=="ssh"||cmd.StartsWith("ssh ")){
            if(!Complete)return new[]{"No service report loaded. See notes.txt."};
            if(cmd!="ssh shiftlead@192.0.2.0")return new[]{"No matching staff session. Check the handover slip."};
            Remote=true;
            return new[]{"AARANYA   /   ARCHIVE   /   SSH",
                "SECURITY-01 staff key accepted. Signed in as shiftlead.",
                "Permissions: read logs, restore standby relays",
                "Review the shift files with ls. Type help for controls."};
        }
        if(cmd=="nmap"||cmd=="nmap --help"||cmd=="nmap -h")
            return new[]{"Usage: nmap [Scan Type(s)] [Options] {target specification}"};
        if(!cmd.StartsWith("nmap ",System.StringComparison.Ordinal))return null;
        if(!Read||cmd!="nmap 192.0.2.0")return new[]{"No matching capture on security-01."};
        Complete=true;
        return new[]{"Starting Nmap 7.96 ( https://nmap.org ) at 02:14 IST",
            "Nmap scan report for archive (192.0.2.0)",
            "Host is up (0.0040s latency).",
            "Not shown: 998 closed tcp ports (reset)",
            "PORT    STATE SERVICE  VERSION",
            "22/tcp  open  ssh      Aaranya Staff Access",
            "443/tcp open  https    Aaranya Archive 3.4",
            "|_http-title: Night Shift Records",
            "Nmap done: 1 IP address (1 host up) scanned in 0.82 seconds",
            "SEC-01   /   SSH staff ID on night shift handover"};
    }
    string[] Archive(string cmd){
        switch(cmd){
            case "clear":return null;
            case "exit":Disconnect();return new[]{"Archive session closed."};
            case "whoami":return new[]{"shiftlead"};
            case "hostname":return new[]{"archive"};
            case "pwd":return new[]{"/home/shiftlead"};
            case "help":return new[]{"ls   cat <file>   whoami   hostname   pwd   clear   exit",
                "Start standby network: ./activate_netwrk.sh"};
            case "ls":return new[]{"route.log   power.log   facilities.log   traffic.log","activate_netwrk.sh"};
            case "cat route.log":
                logs|=1;
                return new[]{"17 MAR   SEC-01 to ARCHIVE   /   recorded paths",
                    "02:59:58  Normal    R01 > R04   (2 hops)",
                    "03:01:08  Failover  R01 > R04 > R09 > R17 > R18 > R23",
                    "HOP  ID   LOCATION                  RTT     SUPPLY",
                    " 1   R01  Security desk             1 ms    UPS-A",
                    " 2   R04  Records distribution      3 ms    UPS-A",
                    " 3   R09  Service riser             6 ms    UPS-B",
                    " 4   R17  Lift shaft radio         11 ms    UPS-B",
                    " 5   R18  B2 research wing         14 ms    UPS-B",
                    " 6   R23  Cold storage             19 ms    AUX-7",
                    "03:06:00  Lost R09 through R18. Path withdrawn.",
                    "03:06:12  R23 still recording locally. See traffic.log"};
            case "cat traffic.log":
                return new[]{"17 MAR  IST / Consolidated after power recovery",
                    "TIME      FROM     TO       SIZE      EVENT",
                    "02:58:00  CAM-01   SEC-01   1.2 MB    Gate video",
                    "02:58:30  CAM-02   SEC-01   1.1 MB    Hall video",
                    "02:59:00  R04      ARCHIVE    2 KB    Health report",
                    "02:59:30  CAM-01   SEC-01   1.2 MB    Gate video",
                    "03:00:00  BADGE    ARCHIVE    4 KB    Shift closed",
                    "03:00:58  R18      R23       64 B     Wake request",
                    "03:01:00  UPS-A    SEC-01   128 B     Mains lost",
                    "03:01:02  CAM-02   SEC-01     0 B     Feed lost",
                    "03:01:08  R09      SEC-01   256 B     Backup path up",
                    "03:01:12  B2-07    R23       48 MB    Unscheduled copy",
                    "03:01:42  B2-07    R23       48 MB    Unscheduled copy",
                    "03:02:12  B2-07    R23       48 MB    Unscheduled copy",
                    "03:02:42  B2-07    R23       48 MB    Unscheduled copy",
                    "03:03:00  H-02     R18       96 B     Inside release",
                    "03:03:04  H-02     R18       96 B     Seal engaged",
                    "03:05:59  UPS-B    R09      128 B     Battery depleted",
                    "03:06:00  R09      SEC-01     0 B     Link lost",
                    "03:06:12  B2-07    R23       48 MB    AUX-7 local copy",
                    "PgUp / PgDn   Scroll history"};
            case "cat power.log":
                logs|=2;
                return new[]{"03:01  Utility supply lost. UPS engaged.",
                    "03:06  UPS-B depleted. Standby relays latched off.",
                    "03:06  AUX-7 still feeding B2-07 and R23.",
                    "Generator reset supplies power only.",
                    "Shift lead: run ./activate_netwrk.sh from home."};
            case "cat facilities.log":
                logs|=4;
                return new[]{"R18   Basement B2  /  Underground research wing",
                    "R17   Lift shaft   /  Field radio uplink",
                    "H-02  Steel hatch  /  Right of security camera wall",
                    "Look down inside the brick recess.",
                    "AUX-7  Cold storage / isolated battery reserve."};
        }
        if(cmd=="./activate_netwrk.sh"||cmd=="sh activate_netwrk.sh"){
            if(Linked)return new[]{"Standby path already online."};
            Linked=true;
            return new[]{"R01 / R04   Security and records   ONLINE",
                "R09   Service riser    ONLINE",
                "R17   Lift shaft       ONLINE",
                "R18   Basement B2      ONLINE",
                "R23   Cold storage     ONLINE",
                "FIELD-03 connected. Site telemetry available.",
                "On your laptop: cat site.status"};
        }
        return new[]{"Unavailable in staff session. Type help."};
    }
}
