using System;
using HarmonyLib;
using UnityEngine;

namespace Boltgun
{
    internal static class Patches
    {
        internal static void Apply(Harmony h)
        {
            Patch(h, nameof(BasicBullet.Init), nameof(Init_Pre), nameof(Init_Post));
            Patch(h, nameof(BasicBullet.HitCharacter), nameof(HitCharacter_Pre), nameof(HitCharacter_Post));
            Patch(h, nameof(BasicBullet.OnHit), null, nameof(OnHit_Post));

            try
            {
                var loadAll = AccessTools.Method(typeof(ModLoader), nameof(ModLoader.LoadAll));
                if (loadAll == null) PLog.Warn("ModLoader.LoadAll not found: bundled items can't load.");
                else h.Patch(loadAll, postfix: new HarmonyMethod(typeof(Patches), nameof(LoadAll_Post)));
            }
            catch (Exception e) { PLog.Error("Patching ModLoader.LoadAll failed", e); }

            try
            {
                var sync = AccessTools.Method(typeof(ModLoader), nameof(ModLoader.SyncRuntimeMods));
                if (sync != null) h.Patch(sync, postfix: new HarmonyMethod(typeof(Patches), nameof(SyncMods_Post)));
            }
            catch (Exception e) { PLog.Error("Patching ModLoader.SyncRuntimeMods failed", e); }

            try
            {
                var reload = AccessTools.Method(typeof(BasicRangedWeapon), nameof(BasicRangedWeapon.Reload));
                if (reload != null) h.Patch(reload, prefix: new HarmonyMethod(typeof(Patches), nameof(Reload_Pre)));
            }
            catch (Exception e) { PLog.Error("Patching BasicRangedWeapon.Reload failed", e); }

            try
            {
                var late = AccessTools.Method(typeof(LaserPointerEffect), nameof(LaserPointerEffect.LateUpdate));
                if (late != null) h.Patch(late, postfix: new HarmonyMethod(typeof(Patches), nameof(Laser_Post)));
            }
            catch (Exception e) { PLog.Error("Patching LaserPointerEffect.LateUpdate failed", e); }

            try
            {
                var spawn = AccessTools.Method(typeof(ZedZone.Net.NetProjectileSync), nameof(ZedZone.Net.NetProjectileSync.SpawnVisualBullet));
                if (spawn == null) PLog.Warn("NetProjectileSync.SpawnVisualBullet not found: other players' bolts look like plain bullets.");
                else h.Patch(spawn, new HarmonyMethod(typeof(Patches), nameof(Spawn_Pre)), new HarmonyMethod(typeof(Patches), nameof(Spawn_Post)));
            }
            catch (Exception e) { PLog.Error("Patching NetProjectileSync.SpawnVisualBullet failed", e); }
        }

        static void LoadAll_Post()
        {
            try { Bundled.LoadMissing(); } catch (Exception e) { PLog.Error("Loading bundled items failed", e); }
            try { Mags.Check(); } catch (Exception e) { PLog.Error("Magazine check failed", e); }
            try { Casings.Check(); } catch (Exception e) { PLog.Error("Casing check failed", e); }
            try { Parts.Check(); } catch (Exception e) { PLog.Error("Attachment check failed", e); }
            try { LootTable.Refresh("mods loaded", OurGuids); } catch (Exception e) { PLog.Error("Loot table refresh failed", e); }
        }

        static readonly string[] OurGuids =
        {
            "f5fc9e37-40ad-46b3-ad71-6be84c155ae4", "bac356ff-83fd-47f1-a864-1a33e3c7ba5c",
            "cfe0eb6a-4ba6-46f6-b7fc-0476d0a6cd2e", "8c0b9189-f401-48b1-8273-18bf8ed4f4ad",
            "a9462c6d-1c5f-4cfe-b1d7-87bf808df939",
        };

        static void SyncMods_Post()
        {
            try { LootTable.Refresh("mod list changed", OurGuids); } catch (Exception e) { PLog.Error("Loot table refresh failed", e); }
        }

        static void Reload_Pre(BasicRangedWeapon __instance)
        {
            try { Mags.OnReload(__instance); } catch (Exception e) { PLog.Debug("Reload log failed: " + e.Message); }
        }

        static void Laser_Post(LaserPointerEffect __instance)
        {
            try { Laser.After(__instance); } catch (Exception e) { PLog.Debug("Laser fix failed: " + e.Message); }
        }

        static void Spawn_Pre(ZedZone.Net.MsgProjectileFire msg)
        {
            try { Remote.Before(msg); } catch (Exception e) { PLog.Error("Remote shot hook (pre) failed", e); }
        }

        static void Spawn_Post(Transform parent)
        {
            try { Remote.After(parent); } catch (Exception e) { PLog.Error("Remote shot hook failed", e); }
        }

        static void Patch(Harmony h, string method, string pre, string post)
        {
            try
            {
                var target = AccessTools.Method(typeof(BasicBullet), method);
                if (target == null) { PLog.Error($"BasicBullet.{method} not found; that part of the mod is off."); return; }
                h.Patch(target, pre == null ? null : new HarmonyMethod(typeof(Patches), pre),
                                post == null ? null : new HarmonyMethod(typeof(Patches), post));
            }
            catch (Exception e) { PLog.Error($"Patching BasicBullet.{method} failed", e); }
        }

        static void Init_Pre(BasicBullet __instance, out float __state)
        {
            __state = 0f;
            try { __state = __instance.bulletSpeed; } catch { }
        }

        static void Init_Post(BasicBullet __instance, float __state)
        {
            try { Flight.OnFired(__instance, __state); } catch (Exception e) { PLog.Error("Fire hook failed", e); }
        }

        static void HitCharacter_Pre(BasicBullet __instance)
        {
            try { Impact.BeforeCharacter(__instance); } catch (Exception e) { PLog.Error("Hit hook (pre) failed", e); }
        }

        static void HitCharacter_Post(BasicBullet __instance, RaycastHit2D hit2D, bool __result)
        {
            try { Impact.AfterCharacter(__instance, hit2D, __result); } catch (Exception e) { PLog.Error("Hit hook failed", e); }
        }

        static void OnHit_Post(BasicBullet __instance, RaycastHit2D hit, bool __result)
        {
            try { Impact.AfterAnyHit(__instance, hit, __result); } catch (Exception e) { PLog.Error("Impact hook failed", e); }
        }
    }
}
