using Coop.Sim;

namespace Coop.Net
{
    /// <summary>Un objet d'une liste. Le sens de P, Q, V, Tag et Owner dépend de la liste.</summary>
    public struct Item
    {
        public int Id, Tag, Owner;
        public float X, Z, P, Q, V, W, U;
    }

    public sealed class ItemList
    {
        public readonly Item[] Items;
        public int Count;

        public ItemList(int max) => Items = new Item[max];

        public void Add(in Item item)
        {
            if (Count < Items.Length) Items[Count++] = item;
        }

        public int IndexOf(int id)
        {
            for (int i = 0; i < Count; i++)
                if (Items[i].Id == id) return i;
            return -1;
        }
    }

    public struct HeroData
    {
        public float X, Z, Angle, Hp, Revive, Safe, Cooldown, Swing, Super, Dealt, Healed, Speed, PushX, PushZ, Away, Under, Offer;
        public int Scrap, Raised, Tricks;
        public bool Up, IsBot;
    }

    public struct LizardData
    {
        public float X, Z, Angle, Hp, T, Moving, TailDown, StunFor, Sun, HornHp, TailHp;
        public int State, HornsLeft, Target;
        public bool TailBroken, CoreShown, Attacking, Released, Again;
        public int Kind;
        public float AttackT, Windup, AttackAngle, Reach, Half, Left, Radius, Recover;
    }

    public struct FlowerData
    {
        public int State, Hits;
        public float T;
    }

    public struct BarrelData
    {
        public bool Gone;
        public int Hits;
        public float T;
    }

    public struct DoorData
    {
        public bool Present;
        public int Owner;
        public float X, Z, Angle, Half, Depth, T, Duration, Shade;
    }

    /// <summary>Où se trouve une batterie. <c>Owner</c> est le rang du porteur ou le numéro du chapardeur.</summary>
    public enum CellState { Loose, Held, Stolen, Done }

    /// <summary>Score d'un affrontement.</summary>
    public struct VersusData
    {
        public int Beat, Hold, Round, RoundsA, RoundsB, DownsA, DownsB;
        public float T, ChargeA, ChargeB;
    }

    /// <summary>Mission : tacot, borne ou compte de batteries.</summary>
    public struct QuestData
    {
        public bool Moving, Solid;
        public int Count;
        public float Hp, X, Z, Angle, Progress;
    }

    /// <summary>État affichable d'une chasse à un pas donné.</summary>
    public sealed class SnapshotState
    {
        public const int MaxCritters = 48, MaxMarbles = 24, MaxSpits = 12, MaxPuddles = 24, MaxPaints = 40, MaxScraps = 48, MaxBlows = 32, MaxCells = 24;
        public const int MaxFlowers = 8, MaxBarrels = 16;

        /// <summary>En-tête propre à chaque destinataire.</summary>
        public uint Step, Ack;
        public int InputAge;

        public float Time;
        public Stage Stage;
        public int Wave;
        public int ScrapFound, LogHorns, LogStuns, LogShades, LogDowns, LogBogs, LogBooms, LogCrushed, Cacti, FlowerCount, BarrelCount;
        public bool LogTail, LogMachine;
        public int HeroCount;
        public readonly HeroData[] Heroes = new HeroData[Hunt.MaxHeroes];
        public LizardData Lizard;
        public readonly DoorData[] Doors = new DoorData[Sim.Versus.Sides];
        public bool HasVersus, HasQuest;
        public VersusData Versus;
        public QuestData Quest;
        public readonly FlowerData[] Flowers = new FlowerData[MaxFlowers];
        public readonly BarrelData[] Barrels = new BarrelData[MaxBarrels];
        public readonly ItemList Critters = new ItemList(MaxCritters), Marbles = new ItemList(MaxMarbles), Spits = new ItemList(MaxSpits),
            Puddles = new ItemList(MaxPuddles), Paints = new ItemList(MaxPaints), Scraps = new ItemList(MaxScraps),
            Blows = new ItemList(MaxBlows), Cells = new ItemList(MaxCells);
    }
}
