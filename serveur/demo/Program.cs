using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Coop.Demo;
using Coop.Net;
using Coop.Sim;

// Arguments : [url] [code] [arène] [mode]. Code « - » pour créer une salle.
string url = args.Length > 0 ? args[0] : "ws://127.0.0.1:8080";
var online = new Online();
if (args.Length > 1 && args[1] != "-") online.Join(url, args[1]);
else online.Create(url);
var arena = args.Length > 2 ? Enum.Parse<ArenaId>(args[2], true) : ArenaId.Dunes;
var mode = args.Length > 3 ? Enum.Parse<ModeId>(args[3], true) : ModeId.Hunt;

var watch = Stopwatch.StartNew();
double last = 0, shown = 0;
bool ready = false, started = false;
while (true)
{
    Thread.Sleep(15);
    double now = watch.Elapsed.TotalSeconds, dt = now - last;
    last = now;
    Player.Play(online, dt);
    online.Tick(dt);
    Hunt hunt = online.Replica?.Hunt;
    hunt?.Events.Clear();
    if (online.State == LinkState.Lost)
    {
        Console.WriteLine("Perdu : " + online.Error + " " + online.Refusal);
        return 1;
    }
    if (online.State == LinkState.InRoom && !ready)
    {
        RoomInfo room = online.Room;
        Console.WriteLine($"Salle {room.Code}, place {room.Seat + 1}, {room.Seats[room.Seat].Hero}");
        online.Setup(arena, mode);
        online.Ready(true);
        ready = true;
    }
    started |= online.State == LinkState.Hunting;
    if (hunt == null || !online.Replica.Ready || now - shown < 5 && !hunt.Over) continue;
    shown = now;
    string lives = string.Join(" ", hunt.Heroes.Select(h => (int)h.Hp));
    Console.WriteLine($"{hunt.Time,6:0} s  {hunt.Stage,-7} lézard {hunt.Lizard.Life,5:P0}  vies {lives}  ping {online.PingMs} ms");
    if (!started || !hunt.Over) continue;
    Loot loot = hunt.Haul();
    Console.WriteLine($"Fin : {hunt.Stage}, cornes {loot.Horns}, queue {loot.Tail}, machine {loot.Machine}, ferraille {loot.Scrap}");
    online.Leave();
    Thread.Sleep(200);
    return 0;
}
