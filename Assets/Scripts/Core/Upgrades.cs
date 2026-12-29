using System;
using System.Collections.Generic;

namespace CoverShooter.Core
{
    public class UpgradeOption
    {
        public string Id;
        public string Title;
        public string Description;
    }

    /// <summary>強化的內容與出現條件。要新增強化，在 All 加一筆即可。</summary>
    public static class Upgrades
    {
        public const int OfferCount = 3;

        private const float Epsilon = 1e-4f;

        private static readonly Definition[] All =
        {
            new Definition("damage", "強化彈頭",
                b => $"傷害 +{Percent(b.damageMultiplier - 1f)}%",
                (b, w, d) => true,
                (b, w, d) => w.Damage *= b.damageMultiplier),
            new Definition("fireRate", "高速扳機",
                b => $"射速 +{Percent(b.fireRateMultiplier - 1f)}%",
                (b, w, d) => true,
                (b, w, d) => w.FireRate *= b.fireRateMultiplier),
            new Definition("magazine", "加大彈匣",
                b => $"彈匣 +{b.magazineBonus} 發",
                (b, w, d) => true,
                (b, w, d) => w.MagazineSize += b.magazineBonus),
            new Definition("reload", "快速換彈",
                b => $"換彈時間 -{Percent(1f - b.reloadMultiplier)}%",
                (b, w, d) => w.ReloadSeconds > b.minReloadSeconds + Epsilon,
                (b, w, d) => w.ReloadSeconds = Math.Max(b.minReloadSeconds, w.ReloadSeconds * b.reloadMultiplier)),
            new Definition("pierce", "穿透彈",
                b => $"多貫穿 {b.pierceBonus} 個敵人",
                (b, w, d) => w.Pierce < b.maxPierce,
                (b, w, d) => w.Pierce = Math.Min(b.maxPierce, w.Pierce + b.pierceBonus)),
            new Definition("repair", "修好賭桌",
                b => $"賭桌 +{b.repairAmount:0}",
                (b, w, d) => d.Cover < d.MaxCover,
                (b, w, d) => d.RepairCover(b.repairAmount)),
            new Definition("heal", "急救包",
                b => $"生命 +{b.healAmount:0}",
                (b, w, d) => d.Health < d.MaxHealth,
                (b, w, d) => d.Heal(b.healAmount)),
        };

        /// <summary>每一種強化的 Id。</summary>
        public static IEnumerable<string> Ids
        {
            get
            {
                foreach (Definition definition in All)
                    yield return definition.Id;
            }
        }

        /// <summary>隨機抽三個不重複、而且現在選了有效果的強化。</summary>
        public static List<UpgradeOption> CreateOffers(UpgradeBalance b, Weapon weapon, Defender defender, Random random)
        {
            var pool = new List<Definition>();
            foreach (Definition definition in All)
            {
                if (definition.IsUseful(b, weapon, defender))
                    pool.Add(definition);
            }

            var offers = new List<UpgradeOption>();
            while (offers.Count < OfferCount && pool.Count > 0)
            {
                int index = random.Next(pool.Count);
                Definition picked = pool[index];
                pool.RemoveAt(index);
                offers.Add(new UpgradeOption { Id = picked.Id, Title = picked.Title, Description = picked.Describe(b) });
            }
            return offers;
        }

        public static void Apply(string id, UpgradeBalance b, Weapon weapon, Defender defender)
        {
            foreach (Definition definition in All)
            {
                if (definition.Id == id)
                {
                    definition.Apply(b, weapon, defender);
                    return;
                }
            }
            throw new ArgumentException($"沒有這種強化：{id}", nameof(id));
        }

        private static int Percent(float ratio) => (int)Math.Round(ratio * 100f);

        private sealed class Definition
        {
            public readonly string Id;
            public readonly string Title;
            public readonly Func<UpgradeBalance, string> Describe;
            public readonly Func<UpgradeBalance, Weapon, Defender, bool> IsUseful;
            public readonly Action<UpgradeBalance, Weapon, Defender> Apply;

            public Definition(string id, string title, Func<UpgradeBalance, string> describe,
                Func<UpgradeBalance, Weapon, Defender, bool> isUseful, Action<UpgradeBalance, Weapon, Defender> apply)
            {
                Id = id;
                Title = title;
                Describe = describe;
                IsUseful = isUseful;
                Apply = apply;
            }
        }
    }
}
