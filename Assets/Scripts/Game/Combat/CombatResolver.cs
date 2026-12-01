using System;
using System.Collections.Generic;
using System.Linq;
using ImmortalSect.Game.Config;

namespace ImmortalSect.Game.Combat
{
    /// <summary>战斗单位（纯数据）。</summary>
    public sealed class CombatUnit
    {
        public string Name;
        public int Attack;
        public int Defense;
        public int Hp;
        public int MaxHp;
        public int Speed;
        public string Element; // 金木水火土
        public int Formation;  // 0=前 1=中 2=后（前排优先承伤）
    }

    /// <summary>战斗结算结果。</summary>
    public sealed class CombatResult
    {
        public bool AllyWin;
        public int Rounds;
        public List<string> Log = new List<string>();
        public List<CombatUnit> AllySurvivors = new List<CombatUnit>();
    }

    /// <summary>
    /// 自动结算：按速度降序回合制，伤害 = max(1, 攻-防) × 五行克制修正（克制 1.3~1.5x，被克 0.7x）。
    /// 每回合单位攻击敌方血量最低者，直到一方全灭（或 100 回合上限）。
    /// </summary>
    public static class CombatResolver
    {
        public static CombatResult Resolve(List<CombatUnit> allies, List<CombatUnit> enemies, CombatConfig config)
        {
            var a = allies.Select(Clone).ToList();
            var e = enemies.Select(Clone).ToList();
            var result = new CombatResult();
            int rounds = 0;

            while (a.Any(u => u.Hp > 0) && e.Any(u => u.Hp > 0) && rounds < 100)
            {
                rounds++;
                var order = a.Concat(e).Where(u => u.Hp > 0).OrderByDescending(u => u.Speed).ToList();
                foreach (var attacker in order)
                {
                    if (attacker.Hp <= 0)
                        continue;
                    var targets = (a.Contains(attacker) ? e : a).Where(u => u.Hp > 0)
                        .OrderBy(u => u.Formation).ThenBy(u => u.Hp).ToList();
                    if (targets.Count == 0)
                        break;
                    var target = targets[0];
                    int dmg = Damage(attacker, target, config);
                    target.Hp -= dmg;
                    result.Log.Add($"{attacker.Name}→{target.Name} {dmg}");
                }
            }

            result.Rounds = rounds;
            result.AllyWin = a.Any(u => u.Hp > 0) && e.All(u => u.Hp <= 0);
            result.AllySurvivors = a.Where(u => u.Hp > 0).ToList();
            return result;
        }

        private static int Damage(CombatUnit attacker, CombatUnit target, CombatConfig config)
        {
            float mod = 1f;
            if (config.Counter.TryGetValue(attacker.Element, out var c) && c == target.Element)
                mod = config.Bonus.TryGetValue(attacker.Element, out var b) ? b : 1.4f;
            else if (config.Counter.TryGetValue(target.Element, out var c2) && c2 == attacker.Element)
                mod = config.CounteredBonus;

            int baseDmg = Math.Max(1, attacker.Attack - target.Defense);
            return Math.Max(1, (int)(baseDmg * mod));
        }

        private static CombatUnit Clone(CombatUnit u) => new CombatUnit
        {
            Name = u.Name,
            Attack = u.Attack,
            Defense = u.Defense,
            Hp = u.Hp,
            MaxHp = u.MaxHp,
            Speed = u.Speed,
            Element = u.Element,
            Formation = u.Formation,
        };
    }
}
