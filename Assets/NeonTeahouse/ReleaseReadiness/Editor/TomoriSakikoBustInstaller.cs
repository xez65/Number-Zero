using System;
using NeonTeahouse.UI;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.ReleaseReadiness.Editor
{
    /// <summary>Explicit identity-checked profile assignment after the reviewed native assets have been imported.</summary>
    public static class TomoriSakikoBustInstaller
    {
        public static void Install()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
            var registry=AssetDatabase.LoadAssetAtPath<CharacterModelRegistry>("Assets/NeonTeahouse/Characters/CharacterModelRegistry.asset");
            if(registry==null)throw new InvalidOperationException("找不到正式角色注册表。");
            // Validate both identities and their required native resources before changing either profile.
            var tomori=Validate(registry,"tomori","tomori-bust-candidate",new[]{"Idle","Script_hand_tremble","PaperTableIdle"});
            var sakiko=Validate(registry,"sakiko","sakiko-bust-candidate",new[]{"Idle","Contact_raise_hands","RaisedHandsIdle","Script_hand_tremble","Script_breath_catch_RaisedHands","Script_cup_tremble","CupTableIdle","Script_guilt","HoldCup"});
            Assign(tomori,"tomori-bust-candidate");Assign(sakiko,"sakiko-bust-candidate");AssetDatabase.SaveAssets();
        }
        private static CharacterModelProfile Validate(CharacterModelRegistry registry,string character,string outfit,string[] actions)
        {
            var path="Assets/NeonTeahouse/ProductionCharacters/"+character+"-casual/CharacterModelProfile.asset";
            var profile=AssetDatabase.LoadAssetAtPath<CharacterModelProfile>(path);
            if(profile==null||profile.characterId!=character||profile.outfitId!="casual"||registry.FindCharacter(character,"casual")!=profile)
                throw new InvalidOperationException("角色或服装身份与注册表不一致："+path);
            if(!string.IsNullOrEmpty(profile.pixelPortraitOutfit)&&profile.pixelPortraitOutfit!=outfit)
                throw new InvalidOperationException("角色已指向另一套像素素材，请先核对："+profile.pixelPortraitOutfit);
            var text=Resources.Load<TextAsset>("PixelCharacters/"+outfit+"/catalog");
            if(text==null)throw new InvalidOperationException("请先导入已审查的原生图集："+outfit);
            var catalog=JsonUtility.FromJson<PixelCharacterCatalog>(text.text);
            if(catalog==null||catalog.characterId!=character)throw new InvalidOperationException("原生图集身份不一致："+outfit);
            foreach(var action in actions)
            {
                var clipPath=catalog.Find("front",action);var clipAsset=string.IsNullOrEmpty(clipPath)?null:Resources.Load<TextAsset>(clipPath);
                if(clipAsset==null)throw new InvalidOperationException(outfit+" 缺少动作 "+action);
                var clip=JsonUtility.FromJson<PixelCharacterClip>(clipAsset.text);
                if(clip==null||clip.action!=action||clip.frames==null||clip.frames.Length==0||
                    Resources.Load<Texture2D>(clip.bodyTexture)==null||Resources.Load<Texture2D>(clip.overlayTexture)==null)
                    throw new InvalidOperationException(outfit+" 动作或纹理无法解析："+action);
            }
            return profile;
        }
        private static void Assign(CharacterModelProfile profile,string outfit)
        {
            if(profile.pixelPortraitOutfit==outfit)return;
            Undo.RecordObject(profile,"Assign reviewed native dialogue bust");
            var serialized=new SerializedObject(profile);serialized.FindProperty("pixelPortraitOutfit").stringValue=outfit;
            serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(profile);
        }
    }
}
