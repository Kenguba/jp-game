using UnityEditor;

namespace JpGame.Editor
{
    /// <summary>
    /// Import rules for the CC0 model packs under Resources/Models.
    /// The KayKit characters, skeletons and the shared Rig_Medium
    /// animation files are Humanoid (one rig family — clips retarget
    /// across all of them); Quaternius monsters keep their own Generic
    /// rigs; Kenney environment models are static. Locomotion and idle
    /// clips are forced to loop here so the runtime PlayableGraph
    /// driver never has to fight per-file import settings.
    /// </summary>
    public class ModelImportSetup : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            var importer = assetImporter as ModelImporter;
            if (importer == null) return;
            var path = importer.assetPath.Replace('\\', '/');

            if (path.Contains("/Models/Characters/") ||
                path.Contains("/Models/Animations/") ||
                path.Contains("/Models/Monsters/KayKit/"))
            {
                importer.animationType = ModelImporterAnimationType.Humanoid;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
            }
            else if (path.Contains("/Models/Monsters/Quaternius/"))
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
            }
            else if (path.Contains("/Models/Environment/"))
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                return;
            }
            else
            {
                return;
            }

            // Loop the clips the runtime driver treats as continuous.
            var clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            var changed = false;
            for (var i = 0; i < clips.Length; i++)
            {
                var name = clips[i].name;
                if (name.Contains("Idle") || name.Contains("Walk") || name.Contains("Run"))
                {
                    clips[i].loopTime = true;
                    changed = true;
                }
            }
            if (changed) importer.clipAnimations = clips;
        }
    }
}
