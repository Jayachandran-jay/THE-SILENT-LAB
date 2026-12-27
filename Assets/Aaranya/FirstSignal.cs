// Story-only terminal. No sockets, shell execution or system credentials.
internal sealed class FirstSignal
{
    public bool Read { get; private set; }
    public bool Complete { get; private set; }
    public bool Remote { get; private set; }
    public bool HatchOpen { get; set; }
    public bool Linked { get; private set; }
    public bool LeadFound { get; private set; }
    public bool PingedR23 { get; private set; }
    public bool TracedR23 { get; private set; }
    public bool SocketsChecked { get; private set; }
    public bool BeaconConfirmed => LeadFound && PingedR23 && TracedR23 && SocketsChecked;
    public bool Located => Linked && logs==7;
    public bool ReadyForHatch => Located && BeaconConfirmed;
    int logs;
    public int Progress=>logs|(Read?8:0)|(Complete?16:0)|(Linked?32:0)|(LeadFound?64:0)|(PingedR23?128:0)|(TracedR23?256:0)|(SocketsChecked?512:0);
    public void Restore(int progress){
        logs=progress&7;Read=(progress&8)!=0;Complete=(progress&16)!=0;
        Linked=(progress&32)!=0;LeadFound=(progress&64)!=0;PingedR23=(progress&128)!=0;
        TracedR23=(progress&256)!=0;SocketsChecked=(progress&512)!=0;Remote=false;
    }
    public void Inspect()=>Read=true;
    public void PowerOff(){Remote=false;Linked=false;PingedR23=false;TracedR23=false;SocketsChecked=false;}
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
                if(!BeaconConfirmed)return new[]{"FIELD-03   /   AARANYA   /   VERIFY B2 BEACON",
                    (LeadFound?"[x] ":"[ ] ")+"grep traffic.log for active leads",
                    (PingedR23?"[x] ":"[ ] ")+"ping -c 3 R23",
                    (TracedR23?"[x] ":"[ ] ")+"traceroute R23",
                    (SocketsChecked?"[x] ":"[ ] ")+"ss -tulnp  (or netstat -an)",
                    "Run these on SEC-01 before opening H-02."};
                return new[]{"FIELD-03   /   AARANYA   /   BEACON CONFIRMED",
                "R23 / B2-07 ACTIVE ON AUX-7 RESERVE",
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
    static readonly string[] RouteLog={
        "17 MAR   SEC-01 to ARCHIVE   /   recorded paths",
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
        "03:06:12  R23 still recording locally. See traffic.log"
    };
    static readonly string[] TrafficLog={
        "17 MAR  IST / Consolidated after power recovery",
        "TIME      FROM     TO       SIZE      EVENT",
        "02:57:00  CAM-01   SEC-01   1.2 MB    Gate video",
        "02:57:15  R04      ARCHIVE    2 KB    Keepalive OK",
        "02:57:30  CAM-02   SEC-01   1.1 MB    Hall video",
        "02:57:45  UPS-A    SEC-01   128 B     Mains OK",
        "02:58:00  CAM-01   SEC-01   1.2 MB    Gate video",
        "02:58:15  R01      R04        1 KB    Sync OK",
        "02:58:30  CAM-02   SEC-01   1.1 MB    Hall video",
        "02:58:45  R04      ARCHIVE    2 KB    Keepalive OK",
        "02:59:00  R04      ARCHIVE    2 KB    Health report",
        "02:59:15  CAM-01   SEC-01   1.2 MB    Gate video",
        "02:59:30  CAM-01   SEC-01   1.2 MB    Gate video",
        "02:59:45  CAM-02   SEC-01   1.1 MB    Hall video",
        "03:00:00  BADGE    ARCHIVE    4 KB    Shift closed",
        "03:00:30  R04      ARCHIVE    2 KB    Keepalive OK",
        "03:00:58  R18      R23       64 B     Wake request",
        "03:01:00  UPS-A    SEC-01   128 B     Mains lost",
        "03:01:02  CAM-02   SEC-01     0 B     Feed lost",
        "03:01:05  CAM-01   SEC-01     0 B     Feed lost",
        "03:01:08  R09      SEC-01   256 B     Backup path up",
        "03:01:12  B2-07    R23       48 MB    Unscheduled copy",
        "03:01:42  B2-07    R23       48 MB    Unscheduled copy",
        "03:02:12  B2-07    R23       48 MB    Unscheduled copy",
        "03:02:42  B2-07    R23       48 MB    Unscheduled copy",
        "03:03:00  H-02     R18       96 B     Inside release",
        "03:03:04  H-02     R18       96 B     Seal engaged",
        "03:04:00  R04      ARCHIVE    2 KB    Keepalive OK",
        "03:05:59  UPS-B    R09      128 B     Battery depleted",
        "03:06:00  R09      SEC-01     0 B     Link lost",
        "03:06:12  B2-07    R23       48 MB    AUX-7 local copy",
        "03:06:45  R04      ARCHIVE    2 KB    Keepalive OK",
        "03:07:10  UPS-A    SEC-01   128 B     Standby idle",
        "Noisy log. Filter with grep  |  PgUp / PgDn to scroll"
    };
    static readonly string[] PowerLog={
        "03:01  Utility supply lost. UPS engaged.",
        "03:06  UPS-B depleted. Standby relays latched off.",
        "03:06  AUX-7 still feeding B2-07 and R23.",
        "Generator reset supplies power only.",
        "Shift lead: run ./activate_netwrk.sh from home."
    };
    static readonly string[] FacilitiesLog={
        "R18   Basement B2  /  Underground research wing",
        "R17   Lift shaft   /  Field radio uplink",
        "H-02  Steel hatch  /  Right of security camera wall",
        "Look down inside the brick recess.",
        "AUX-7  Cold storage / isolated battery reserve."
    };
    string[] RunGrep(string cmd){
        var tokens=new System.Collections.Generic.List<string>();
        int i=4;
        while(i<cmd.Length){
            while(i<cmd.Length&&char.IsWhiteSpace(cmd[i]))i++;
            if(i>=cmd.Length)break;
            if(cmd[i]=='"'||cmd[i]=='\''){
                char q=cmd[i++];int start=i;
                while(i<cmd.Length&&cmd[i]!=q)i++;
                tokens.Add(cmd.Substring(start,i-start));
                if(i<cmd.Length)i++;
            }else{
                int start=i;
                while(i<cmd.Length&&!char.IsWhiteSpace(cmd[i]))i++;
                tokens.Add(cmd.Substring(start,i-start));
            }
        }
        bool ignoreCase=false,countOnly=false,lineNums=false;
        var args=new System.Collections.Generic.List<string>();
        foreach(var t in tokens){
            if(t.StartsWith("-")&&t.Length>1&&args.Count==0){
                if(t=="--help")return new[]{"Usage: grep [-i] [-c] [-n] <pattern> <file>"};
                for(int j=1;j<t.Length;j++){
                    if(t[j]=='i')ignoreCase=true;
                    else if(t[j]=='c')countOnly=true;
                    else if(t[j]=='n')lineNums=true;
                    else return new[]{"grep: invalid option -- '"+t[j]+"'","Usage: grep [-i] [-c] [-n] <pattern> <file>"};
                }
            }else args.Add(t);
        }
        if(args.Count<2)return new[]{"Usage: grep [-i] [-c] [-n] <pattern> <file>","Example: grep \"B2-07\" traffic.log"};
        string pattern=args[0],file=args[1];
        string[] source=file switch{
            "traffic.log"=>TrafficLog,
            "route.log"=>RouteLog,
            "power.log"=>PowerLog,
            "facilities.log"=>FacilitiesLog,
            _=>null
        };
        if(source==null)return new[]{"grep: "+file+": No such file or directory"};
        var cmp=ignoreCase?System.StringComparison.OrdinalIgnoreCase:System.StringComparison.Ordinal;
        var hits=new System.Collections.Generic.List<string>();
        int count=0;
        for(int idx=0;idx<source.Length;idx++){
            if(source[idx].IndexOf(pattern,cmp)>=0){
                count++;
                if(!countOnly)hits.Add((lineNums?(idx+1)+":":"")+source[idx]);
            }
        }
        if(count==0)return new[]{"grep: no matches for '"+pattern+"' in "+file};
        if(countOnly)hits.Add(count.ToString());
        if(file=="traffic.log"){
            string p=pattern.ToLowerInvariant();
            if(p.Contains("b2-07")||p.Contains("r23")||p.Contains("h-02")||p.Contains("aux-7")||p.Contains("48")||p.Contains("unscheduled")||p.Contains("release")||p.Contains("seal")){
                LeadFound=true;
                hits.Add(Linked?"LEAD CONFIRMED: check beacon -> ping -c 3 R23":"LEAD NOTED: run ./activate_netwrk.sh to probe R23");
            }
        }
        return hits.ToArray();
    }
    string[] RunPing(string cmd){
        if(!Linked)return new[]{"ping: Network is unreachable. Run ./activate_netwrk.sh."};
        var parts=cmd.Split(' ');
        string target=null;
        for(int i=1;i<parts.Length;i++){
            if(parts[i]=="-c"){i++;continue;}
            if(parts[i].StartsWith("-c"))continue;
            if(!parts[i].StartsWith("-"))target=parts[i];
        }
        if(string.IsNullOrEmpty(target))return new[]{"Usage: ping [-c count] <host>","Example: ping -c 3 R23"};
        string host=target.ToUpperInvariant();
        if(host=="R23"||host=="10.23.0.23"){
            PingedR23=true;
            var lines=new System.Collections.Generic.List<string>{
                "PING R23 (10.23.0.23) 56(84) bytes of data.",
                "64 bytes from 10.23.0.23: icmp_seq=1 ttl=59 time=19.2 ms",
                "64 bytes from 10.23.0.23: icmp_seq=2 ttl=59 time=24.8 ms",
                "64 bytes from 10.23.0.23: icmp_seq=3 ttl=59 time=31.4 ms",
                "--- R23 ping statistics ---",
                "3 packets transmitted, 3 received, 0% packet loss",
                "rtt min/avg/max = 19.2/25.1/31.4 ms",
                "R23 (AUX-7) is alive. Next: traceroute R23"
            };
            if(!LeadFound)lines.Add("Tip: filter traffic.log with grep for the full lead.");
            return lines.ToArray();
        }
        return host switch{
            "R01"=>new[]{"PING R01 (10.0.1.1): 3 packets, 0% loss, avg 1.1 ms"},
            "R04"=>new[]{"PING R04 (10.0.4.1): 3 packets, 0% loss, avg 3.2 ms"},
            "R09"=>new[]{"PING R09 (10.0.9.1): 3 packets, 0% loss, avg 6.4 ms"},
            "R17"=>new[]{"PING R17 (10.0.17.1): 3 packets, 0% loss, avg 11.8 ms"},
            "R18"=>new[]{"PING R18 (10.0.18.1): 3 packets, 0% loss, avg 48.6 ms [HIGH]"},
            "B2-07" or "10.23.0.7"=>new[]{"PING B2-07 (10.23.0.7): 3 packets, 0% loss, avg 62.0 ms [AUX-7]"},
            _=>new[]{"ping: "+target+": Name or service not known"}
        };
    }
    string[] RunTraceroute(string cmd){
        if(!Linked)return new[]{"traceroute: Network is unreachable. Run ./activate_netwrk.sh."};
        var parts=cmd.Split(' ');
        if(parts.Length<2)return new[]{"Usage: traceroute <host>","Example: traceroute R23"};
        string host=parts[parts.Length-1].ToUpperInvariant();
        if(host!="R23"&&host!="10.23.0.23"&&host!="B2-07"&&host!="10.23.0.7")
            return new[]{"traceroute to "+parts[parts.Length-1]+": unknown site relay."};
        TracedR23=true;
        return new[]{
            "traceroute to R23 (10.23.0.23), 8 hops max",
            " 1  R01 (10.0.1.1)     1.1 ms  [UPS-A] Security desk",
            " 2  R04 (10.0.4.1)     3.2 ms  [UPS-A] Records dist.",
            " 3  R09 (10.0.9.1)     6.4 ms  [UPS-B] Service riser",
            " 4  R17 (10.0.17.1)   11.8 ms  [UPS-B] Lift radio",
            " 5  R18 (10.0.18.1)   48.6 ms  [UPS-B] B2 wing   [!]",
            " 6  R23 (10.23.0.23) 142.3 ms  [AUX-7] Cold stor [!]",
            "Latency spike on R18/R23 (heavy load on AUX-7).",
            "Next: ss -tulnp  (or netstat -an)"
        };
    }
    string[] RunSockets(){
        if(!Linked)return new[]{"No relay link. Run ./activate_netwrk.sh first."};
        SocketsChecked=true;
        return new[]{
            "State   Local Address:Port   Peer / Process",
            "LISTEN  192.0.2.0:22         sshd (staff)",
            "LISTEN  192.0.2.0:443        archive-3.4",
            "LISTEN  10.23.0.7:4702       b2-07-sync  [ACTIVE]",
            "ESTAB   10.23.0.7:4702       -> 10.23.0.23:8443",
            "ALERT: B2-07 still listening after 03:00 close.",
            BeaconConfirmed
                ?"ALL CHECKS COMPLETE: B2 live. Proceed to H-02."
                :"Still needed: finish grep / ping / traceroute."
        };
    }
    string[] Archive(string cmd){
        if(cmd=="grep"||cmd.StartsWith("grep "))return RunGrep(cmd);
        if(cmd=="ping"||cmd.StartsWith("ping "))return RunPing(cmd);
        if(cmd=="traceroute"||cmd.StartsWith("traceroute ")||cmd=="tracepath"||cmd.StartsWith("tracepath "))return RunTraceroute(cmd);
        if(cmd=="ss"||cmd.StartsWith("ss ")||cmd=="netstat"||cmd.StartsWith("netstat "))return RunSockets();
        switch(cmd){
            case "clear":return null;
            case "exit":Disconnect();return new[]{"Archive session closed."};
            case "whoami":return new[]{"shiftlead"};
            case "hostname":return new[]{"archive"};
            case "pwd":return new[]{"/home/shiftlead"};
            case "help":return new[]{"ls   cat <file>   grep   ping   traceroute   ss",
                "netstat   whoami   hostname   pwd   clear   exit",
                "Start standby network: ./activate_netwrk.sh"};
            case "ls":return new[]{"route.log   power.log   facilities.log   traffic.log","activate_netwrk.sh"};
            case "cat route.log":
                logs|=1;
                return RouteLog;
            case "cat traffic.log":
                return TrafficLog;
            case "cat power.log":
                logs|=2;
                return PowerLog;
            case "cat facilities.log":
                logs|=4;
                return FacilitiesLog;
        }
        if(cmd=="./activate_netwrk.sh"||cmd=="sh activate_netwrk.sh"){
            if(Linked)return new[]{"Standby path already online."};
            Linked=true;
            return new[]{"R01 / R04   Security and records   ONLINE",
                "R09   Service riser    ONLINE",
                "R17   Lift shaft       ONLINE",
                "R18   Basement B2      ONLINE",
                "R23   Cold storage     ONLINE",
                "FIELD-03 connected. Verify R23 before H-02:",
                "1) grep \"B2-07\" traffic.log",
                "2) ping -c 3 R23   3) traceroute R23   4) ss -tulnp"};
        }
        return new[]{"Unavailable in staff session. Type help."};
    }
}
