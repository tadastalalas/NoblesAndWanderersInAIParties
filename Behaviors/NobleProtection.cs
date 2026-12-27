using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using WanderersInParties.Compat;

namespace WanderersInParties.Behaviors;

// Nobles of one clan the mod never moves, neither into nor out of a party. The clan's first heir is looked up once per pass and
// only when needed (GetHeirApparents is not free; Bellum Civile patches it).
internal sealed class NobleProtection
{
    private readonly Clan _clan;
    private bool _heirResolved;
    private Hero? _firstHeir;

    internal NobleProtection(Clan clan) => _clan = clan;

    internal bool IsProtected(Hero h) =>
        h.IsClanLeader || h.GovernorOf != null || h.IsPregnant || h.IsChild || h == FirstHeir || BellumCompat.IsHostage(h);

    private Hero? FirstHeir
    {
        get
        {
            if (_heirResolved) return _firstHeir;
            _heirResolved = true;
            if (_clan.Leader == null) return null;
            int best = int.MinValue;
            foreach (KeyValuePair<Hero, int> pair in _clan.GetHeirApparents())
            {
                if (pair.Key != null && pair.Value > best)
                {
                    best = pair.Value;
                    _firstHeir = pair.Key;
                }
            }
            return _firstHeir;
        }
    }
}
