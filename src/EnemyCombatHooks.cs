using System;
using HarmonyLib;

namespace WSMenuMod
{
    internal static class EnemyCombatHooks
    {
        public static void Install()
        {
            var harmony = new Harmony(PluginInfo.Guid + ".enemy-stats");
            Patch(harmony, typeof(EnemyBasic), nameof(EnemyBasic.BattleStart),
                Type.EmptyTypes, postfix: nameof(AfterBattleSetup));
            Patch(harmony, typeof(Panel_EnemyStatus), nameof(Panel_EnemyStatus.AddEnemyBar),
                new[] { typeof(string), typeof(int), typeof(string), typeof(int), typeof(int), typeof(EnemyBasic), typeof(int) },
                prefix: nameof(BeforeAddingBar));
            Patch(harmony, typeof(EnemyBasic), nameof(EnemyBasic.SetHpByDamageAndShowNum),
                new[] { typeof(int), typeof(SkillType), typeof(bool) }, prefix: nameof(BeforeDamage));
            Patch(harmony, typeof(FrogBoss), nameof(FrogBoss.JumpSkillDamage),
                Type.EmptyTypes, prefix: nameof(BeforeFrogSkillDamage));
            Patch(harmony, typeof(FrogBoss), nameof(FrogBoss.SkillAttackDamage),
                Type.EmptyTypes, prefix: nameof(BeforeFrogSkillDamage));
        }

        private static void Patch(Harmony harmony, Type type, string name, Type[] arguments,
            string prefix = null, string postfix = null)
        {
            try
            {
                var target = AccessTools.DeclaredMethod(type, name, arguments);
                if (target == null) throw new MissingMethodException(type.Name, name);
                harmony.Patch(target, prefix == null ? null : new HarmonyMethod(typeof(EnemyCombatHooks), prefix),
                    postfix == null ? null : new HarmonyMethod(typeof(EnemyCombatHooks), postfix));
                Plugin.LogSource?.LogInfo("[敌人] 已接入 " + type.Name + "." + name);
            }
            catch (Exception e)
            {
                Plugin.LogSource?.LogWarning("[敌人] 无法接入 " + type.Name + "." + name + ": " + e.Message);
            }
        }

        private static void AfterBattleSetup(EnemyBasic __instance) => SyncHealth(__instance);

        private static void BeforeDamage(EnemyBasic __instance) => SyncHealth(__instance);

        // Both giant frog skills read status.power immediately before dealing damage.
        private static void BeforeFrogSkillDamage(FrogBoss __instance)
        {
            try { Game.SyncFrogSkillStrength(__instance); }
            catch (Exception e) { Plugin.LogSource?.LogWarning("[敌人] 巨型青蛙力量同步失败: " + e.Message); }
        }

        private static void BeforeAddingBar(ref int maxHP, EnemyBasic eb)
        {
            try
            {
                if (Game.SyncEnemyHealth(eb, false)) maxHP = eb.status.maxHP;
            }
            catch (Exception e) { Plugin.LogSource?.LogWarning("[敌人] 血条初始化同步失败: " + e.Message); }
        }

        private static void SyncHealth(EnemyBasic enemy)
        {
            try { Game.SyncEnemyHealth(enemy, true); }
            catch (Exception e) { Plugin.LogSource?.LogWarning("[敌人] 战斗生命同步失败: " + e.Message); }
        }
    }
}
