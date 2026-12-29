using BepInEx;
using HarmonyLib;
using R2API;
using R2API.Networking;
using R2API.Networking.Interfaces;
using RoR2;
using RoR2.UI;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Networking;

namespace FrostRelay
{
    [BepInDependency(ItemAPI.PluginGUID)]
    [BepInDependency(LanguageAPI.PluginGUID)]
    [BepInDependency(NetworkingAPI.PluginGUID)]
    [BepInPlugin(Guid, "Frost Relay", "1.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "dfgdfhndfb.FrostRelay";
        internal static ItemDef Fridge;
        private static Plugin instance;
        private GameObject display;
        private FridgePulse pulse;
        private float nextCheck;
        private Harmony harmony;

        private void Awake()
        {
            instance = this;
            NetworkingAPI.RegisterMessageType<FridgePulseMessage>();
            LanguageAPI.Add("FROSTRELAY_NAME", "Frost Relay");
            LanguageAPI.Add("FROSTRELAY_PICKUP", "Kills charge the teleporter.");
            LanguageAPI.Add("FROSTRELAY_DESC", "While the teleporter is charging, kills grant <style=cIsUtility>2% teleporter charge</style> <style=cStack>(+2% per stack)</style>.");
            LanguageAPI.Add("FROSTRELAY_LORE", "A compact refrigeration unit with an unusually strong connection to the local teleporter.");
            LanguageAPI.Add("FROSTRELAY_NAME", "Криореле", "ru");
            LanguageAPI.Add("FROSTRELAY_PICKUP", "Убийства заряжают телепорт.", "ru");
            LanguageAPI.Add("FROSTRELAY_DESC", "Во время зарядки телепорта убийства добавляют <style=cIsUtility>2% заряда</style> <style=cStack>(+2% за каждый предмет)</style>.", "ru");
            LanguageAPI.Add("FROSTRELAY_LORE", "Компактный холодильник, подключённый к местному телепорту.", "ru");

            var model = FridgeArt.MakeModel();
            model.name = "FrostRelayPickup";
            DontDestroyOnLoad(model);
            model.transform.position = new Vector3(0, -10000, 0);
            var item = new CustomItem(
                "FROSTRELAY", "FROSTRELAY_NAME", "FROSTRELAY_DESC",
                "FROSTRELAY_LORE", "FROSTRELAY_PICKUP",
                FridgeArt.MakeIcon(), model, ItemTier.Tier2,
                new[] { ItemTag.Utility, ItemTag.OnKillEffect },
                true, false, null, new ItemDisplayRuleDict(null));
            Fridge = item.ItemDef;
            ItemAPI.Add(item);
            harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            GlobalEventManager.onCharacterDeathGlobal += OnDeath;
            Logger.LogInfo("Frost Relay loaded.");
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            GlobalEventManager.onCharacterDeathGlobal -= OnDeath;
            harmony?.UnpatchSelf();
            if (display) Destroy(display);
        }

        [HarmonyPatch]
        private static class ItemGlow
        {
            private static readonly FieldInfo IndexField = AccessTools.Field(typeof(ItemIcon), "_itemIndex");

            private static IEnumerable<MethodBase> TargetMethods() =>
                AccessTools.GetDeclaredMethods(typeof(ItemIcon)).Where(m => m.Name == "SetItemIndex");

            private static void Postfix(ItemIcon __instance)
            {
                if (Fridge && Fridge.itemIndex != ItemIndex.None && IndexField != null &&
                    (ItemIndex)IndexField.GetValue(__instance) == Fridge.itemIndex && __instance.glowImage)
                    __instance.glowImage.color = new Color(0.28f, 1f, 0.34f, 0.85f);
            }
        }

        private static void OnDeath(DamageReport report)
        {
            if (!NetworkServer.active || !report.attackerBody || !report.attackerBody.isPlayerControlled ||
                !report.attackerBody.inventory || report.victimTeamIndex == TeamIndex.Player ||
                report.victimTeamIndex == TeamIndex.Neutral) return;
            var teleporter = TeleporterInteraction.instance;
            if (!teleporter || !teleporter.holdoutZoneController) return;
            var zone = teleporter.holdoutZoneController;
            if (zone.charge <= 0f || zone.charge >= 1f) return;
            int stacks = report.attackerBody.inventory.GetItemCountEffective(Fridge);
            if (stacks > 0)
            {
                float before = zone.charge;
                zone.RaiseCharge(zone.charge + 0.02f * stacks);
                float percent = (zone.charge - before) * 100f;
                if (percent > 0.001f)
                {
                    NotifyPulse(percent);
                    new FridgePulseMessage(percent).Send(NetworkDestination.Clients);
                }
            }
        }

        internal static void NotifyPulse(float percent)
        {
            if (!instance || !TeleporterInteraction.instance) return;
            instance.EnsureDisplay(TeleporterInteraction.instance);
            if (instance.pulse) instance.pulse.Trigger(percent);
        }

        private void EnsureDisplay(TeleporterInteraction teleporter)
        {
            if (display && display.transform.parent == teleporter.transform) return;
            if (display) Destroy(display);
            display = FridgeArt.MakeModel();
            display.name = "FrostRelayTeleporterDisplay";
            display.transform.SetParent(teleporter.transform, false);
            display.transform.localPosition = new Vector3(0, 3.2f, 0);
            pulse = display.AddComponent<FridgePulse>();
        }

        private void Update()
        {
            if (display)
            {
                float t = Time.time;
                display.transform.localPosition = new Vector3(0, 3.2f + 0.22f * Mathf.Sin(t * 1.8f), 0);
                display.transform.localRotation = Quaternion.Euler(
                    5f * Mathf.Sin(t * 1.3f), t * 42f + (pulse ? pulse.SpinAngle : 0), 7f * Mathf.Sin(t * 1.6f));
            }
            // Test shortcut for a solo run.
            if (Input.GetKeyDown(KeyCode.F8) && NetworkServer.active && Run.instance &&
                PlayerCharacterMasterController.instances.Count == 1)
            {
                var player = PlayerCharacterMasterController.instances[0];
                if (player && player.master && player.master.inventory)
                {
                    player.master.inventory.GiveItemPermanent(Fridge);
                    Logger.LogInfo("Frost Relay granted for testing.");
                }
            }
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.5f;
            var teleporter = TeleporterInteraction.instance;
            bool show = false;
            if (teleporter && Fridge)
            {
                foreach (var player in PlayerCharacterMasterController.instances)
                {
                    if (player && player.master && player.master.inventory &&
                        player.master.inventory.GetItemCountEffective(Fridge) > 0)
                    {
                        show = true;
                        break;
                    }
                }
            }
            if (!show)
            {
                if (display) Destroy(display);
                display = null;
                return;
            }
            EnsureDisplay(teleporter);
        }
    }
}
