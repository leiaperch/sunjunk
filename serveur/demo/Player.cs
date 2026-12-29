using Coop.Net;
using Coop.Sim;

namespace Coop.Demo
{
    /// <summary>Tient un champion à la place d'une personne, avec la tête d'un bot.</summary>
    public static class Player
    {
        public static void Play(Online online, double dt)
        {
            Replica replica = online.Replica;
            if (online.State != LinkState.Hunting || replica == null || !replica.Ready || replica.Hunt.Over) return;
            Hunt hunt = replica.Hunt;
            // Les bots ne comptent que sur les bots pour la fleur et les relevés ; l'état reçu rétablit ces drapeaux.
            foreach (Hero hero in hunt.Heroes) hero.IsBot = true;
            online.Send(Bots.Think(hunt, hunt.Player, dt));
        }
    }
}
