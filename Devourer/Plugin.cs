using BepInEx;
using R2API;
using RoR2;
using UnityEngine;

namespace Devourer
{
    [BepInDependency(PrefabAPI.PluginGUID)]
    [BepInDependency("com.bepis.r2api.content_management")]
    [BepInDependency(LanguageAPI.PluginGUID)]
    [BepInPlugin("dfgdfhndfb.Devourer", "The Devourer", "0.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            LanguageAPI.Add("DEVOURER_NAME", "The Devourer");
            LanguageAPI.Add("DEVOURER_NAME", "Пожирательница", "ru");
            LanguageAPI.Add("DEVOURER_SUBTITLE", "Biological hunter");
            LanguageAPI.Add("DEVOURER_SUBTITLE", "Биологическая охотница", "ru");
            LanguageAPI.Add("DEVOURER_DESC", "A hunter bound to a living weapon.");
            LanguageAPI.Add("DEVOURER_DESC", "Охотница, связанная с живым оружием.", "ru");
            LanguageAPI.Add("DEVOURER_OUTRO", "And so she left, carrying the living arc.");
            LanguageAPI.Add("DEVOURER_FAILURE", "And so her signal faded.");
            var source = LegacyResourcesAPI.Load<GameObject>("Prefabs/CharacterBodies/HuntressBody");
            var displaySource = LegacyResourcesAPI.Load<GameObject>("Prefabs/CharacterDisplays/HuntressDisplay");
            if (!source || !displaySource) { Logger.LogError("Huntress resources not found."); return; }
            var bodyPrefab = PrefabAPI.InstantiateClone(source, "DevourerBody", true);
            var body = bodyPrefab.GetComponent<CharacterBody>();
            var locator = bodyPrefab.GetComponent<ModelLocator>();
            if (!body || !locator || !locator.modelTransform) { Logger.LogError("Model missing."); return; }
            body.baseNameToken = "DEVOURER_NAME";
            body.subtitleNameToken = "DEVOURER_SUBTITLE";
            body.baseMaxHealth = 110;
            body.levelMaxHealth = 33;
            body.baseArmor = 10;
            body.portraitIcon = AnimeAppearance.Portrait();
            locator.modelTransform.gameObject.AddComponent<AnimeAppearance>();
            var display = PrefabAPI.InstantiateClone(displaySource, "DevourerDisplay", false);
            display.AddComponent<AnimeAppearance>();
            var survivor = ScriptableObject.CreateInstance<SurvivorDef>();
            survivor.cachedName = "Devourer";
            survivor.bodyPrefab = bodyPrefab;
            survivor.displayPrefab = display;
            survivor.displayNameToken = "DEVOURER_NAME";
            survivor.descriptionToken = "DEVOURER_DESC";
            survivor.outroFlavorToken = "DEVOURER_OUTRO";
            survivor.mainEndingEscapeFailureFlavorToken = "DEVOURER_FAILURE";
            survivor.primaryColor = new Color(0.72f, 0.13f, 0.20f);
            survivor.desiredSortPosition = 110;
            ContentAddition.AddBody(bodyPrefab);
            ContentAddition.AddSurvivorDef(survivor);
            Logger.LogInfo("Devourer 0.2.0 registered with native Huntress animation rig.");
        }
    }
}
