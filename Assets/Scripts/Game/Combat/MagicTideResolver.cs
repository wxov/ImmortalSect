using System;
using System.Collections.Generic;
using System.Linq;
using ImmortalSect.Game.Config;

namespace ImmortalSect.Game.Combat
{
    /// <summary>多波次魔潮结果。</summary>
    public sealed class MagicTideResult
    {
        public bool Survived;
        public int WavesCleared;
        public List<CombatResult> WaveResults = new List<CombatResult>();
    }

    /// <summary>
    /// 抵御魔族：多波次战斗（逐波增强），防守方单位跨波保留，波间恢复 30% 生命。
    /// </summary>
    public static class MagicTideResolver
    {
        public static MagicTideResult Resolve(List<CombatUnit> defenders, List<List<CombatUnit>> waves, CombatConfig config)
        {
            var result = new MagicTideResult();
            var team = defenders;

            foreach (var wave in waves)
            {
                var combat = CombatResolver.Resolve(team, wave, config);
                result.WaveResults.Add(combat);

                if (!combat.AllyWin)
                {
                    result.Survived = false;
                    return result;
                }

                result.WavesCleared++;
                // 波间恢复 30% 生命（上限 MaxHp）
                team = combat.AllySurvivors.Select(u =>
                {
                    u.Hp = Math.Min(u.MaxHp, u.Hp + u.MaxHp * 3 / 10);
                    return u;
                }).ToList();
            }

            result.Survived = true;
            return result;
        }
    }
}
