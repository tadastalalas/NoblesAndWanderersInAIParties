using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace WanderersInParties.Models
{
    public class RecruitmentContext
    {
        private readonly Clan _clan;
        private readonly MCMSettings _settings;
        private int _currentWandererCount;
        private readonly int _maxWanderers;

        public RecruitmentContext(Clan clan, MCMSettings settings)
        {
            _clan = clan;
            _settings = settings;
            _currentWandererCount = clan.Heroes.Count(h => h.IsWanderer && h.IsAlive);
            _maxWanderers = settings.MaxWanderersClan + (clan.Tier * settings.MaxWanderersClanTier);
        }

        public bool HasReachedLimit() => _currentWandererCount >= _maxWanderers;

        public void IncrementRecruitedCount() => _currentWandererCount++;

        public bool CanAffordWanderer(Hero wanderer)
        {
            int cost = CalculateRecruitmentCost(wanderer);
            return _clan.Leader.Gold >= cost;
        }

        public int CalculateRecruitmentCost(Hero wanderer)
        {
            int equipmentValue = CalculateEquipmentValue(wanderer.BattleEquipment);
            return (int)(wanderer.Level * equipmentValue * _settings.CostMultiplier);
        }

        private int CalculateEquipmentValue(Equipment equipment)
        {
            int totalValue = 0;
            for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
            {
                var item = equipment[i];
                if (!item.IsEmpty)
                    totalValue += item.ItemValue;
            }
            return totalValue;
        }
    }
}