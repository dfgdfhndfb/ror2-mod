using BepInEx;
using R2API;
using RoR2;
using UnityEngine;

namespace Devourer
{
    [BepInDependency(PrefabAPI.PluginGUID)]
    [BepInDependency("com.bepis.r2api.content_management")]
    [BepInDependency(LanguageAPI.PluginGUID)]
    [BepInPlugin("dfgdfhndfb.Devourer", "The Devourer", "0.1.1")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            LanguageAPI.Add("DEVOURER_NAME", "The Devourer");
            LanguageAPI.Add("DEVOURER_SUBTITLE", "Biological hunter");
            LanguageAPI.Add("DEVOURER_SKIN_DEFAULT", "Fenrir Recruit");
            LanguageAPI.Add("DEVOURER_DESC", "A hunter bound to a living weapon.");
            LanguageAPI.Add("DEVOURER_OUTRO", "And so it left, carrying the living arc.");
            LanguageAPI.Add("DEVOURER_FAILURE", "And so it vanished, its signal fading.");
            LanguageAPI.Add("DEVOURER_NAME", "Пожиратель", "ru");
            LanguageAPI.Add("DEVOURER_SUBTITLE", "Биологический охотник", "ru");
            LanguageAPI.Add("DEVOURER_DESC", "Охотник, связанный с живым оружием.", "ru");

            var source = LegacyResourcesAPI.Load<GameObject>("Prefabs/CharacterBodies/CommandoBody");
            if (!source) { Logger.LogError("Commando body not found."); return; }
            var bodyPrefab = PrefabAPI.InstantiateClone(source, "DevourerBody", true);
            var body = bodyPrefab.GetComponent<CharacterBody>();
            var locator = bodyPrefab.GetComponent<ModelLocator>();
            if (!body || !locator || !locator.modelTransform)
            {
                Logger.LogError("Unable to locate the cloned body model.");
                return;
            }
            body.baseNameToken = "DEVOURER_NAME";
            body.subtitleNameToken = "DEVOURER_SUBTITLE";
            body.baseMaxHealth = 110;
            body.levelMaxHealth = 33;
            body.baseArmor = 10;
            var portrait = DevourerRig.Portrait();
            body.portraitIcon = portrait;
            var model = locator.modelTransform;
            var characterModel = model.GetComponent<CharacterModel>();
            if (!characterModel) { Logger.LogError("CharacterModel missing."); return; }
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            foreach (var particles in model.GetComponentsInChildren<ParticleSystem>(true))
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var skins = model.GetComponent<ModelSkinController>();
            if (skins) DestroyImmediate(skins);
            var rig = DevourerRig.Create(model);
            characterModel.baseRendererInfos = DevourerRig.RendererInfos(rig);
            characterModel.baseLightInfos = new CharacterModel.LightInfo[0];
            characterModel.autoPopulateLightInfos = false;
            InstallBaseSkin(model.gameObject, characterModel.baseRendererInfos, portrait);
            rig.AddComponent<Locomotion>().body = body;

            var display = PrefabAPI.CreateEmptyPrefab("DevourerDisplay", false);
            var displayRig = DevourerRig.Create(display.transform);
            var displayModel = display.AddComponent<CharacterModel>();
            displayModel.baseRendererInfos = DevourerRig.RendererInfos(displayRig);
            displayModel.autoPopulateLightInfos = false;
            InstallBaseSkin(display, displayModel.baseRendererInfos, portrait);
            displayRig.AddComponent<Locomotion>().enabled = false;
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
            Logger.LogInfo("The Devourer 0.1.1 registered.");
        }

        private static void InstallBaseSkin(GameObject root, CharacterModel.RendererInfo[] renderers, Texture2D portrait)
        {
            var skin = ScriptableObject.CreateInstance<SkinDef>();
            skin.name = root.name + "DefaultSkin";
            skin.nameToken = "DEVOURER_SKIN_DEFAULT";
            skin.rootObject = root;
            skin.skinDefParams = ScriptableObject.CreateInstance<SkinDefParams>();
            skin.skinDefParams.rendererInfos = renderers;
            skin.icon = Sprite.Create(portrait, new Rect(0, 0, portrait.width, portrait.height), new Vector2(0.5f, 0.5f));
            var bake = skin.BakeAsync();
            while (bake.MoveNext()) { }
            root.AddComponent<ModelSkinController>().skins = new[] { skin };
        }
    }
}
