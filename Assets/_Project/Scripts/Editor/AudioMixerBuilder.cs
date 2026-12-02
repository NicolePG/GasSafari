using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace GasSafari.Editor
{
    public static class AudioMixerBuilder
    {
        private const string Path = "Assets/_Project/Resources/GasSafariMixer.mixer";
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

        [MenuItem("Gas Safari/Setup/Crear mezclador de audio (M9-02)")]
        public static void Create()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(Path) ??
                (AudioMixer)Call(EditorType("AudioMixerController"), null, "CreateMixerControllerAtPath", Path);
            var master = (AudioMixerGroup)Get(mixer, "masterGroup");
            var music = AddGroup(mixer, master, "Music");
            var playback = AddGroup(mixer, music, "MusicPlayback");
            var sfx = AddGroup(mixer, master, "SFX");
            var farts = AddGroup(mixer, sfx, "Farts");
            var world = AddGroup(mixer, sfx, "World");
            var hazards = AddGroup(mixer, sfx, "Hazards");
            var voices = AddGroup(mixer, master, "Voices");
            var ui = AddGroup(mixer, master, "UI");

            var normal = (AudioMixerSnapshot)Get(mixer, "startSnapshot");
            normal.name = "Normal";
            var pause = FindOrCloneSnapshot(mixer, normal, "Pausa");
            var slow = FindOrCloneSnapshot(mixer, normal, "SlowMo");
            Set(mixer, "TargetSnapshot", normal);

            var lowpass = AddEffect(mixer, music, "Lowpass");
            var reverb = AddEffect(mixer, sfx, "SFX Reverb");
            Set(reverb, "enableWetMix", true);
            foreach (var snapshot in new[] { normal, pause, slow })
            {
                Invoke(master, "SetValueForVolume", mixer, snapshot, -10f);
                Invoke(playback, "SetValueForVolume", mixer, snapshot, -10f);
                Invoke(sfx, "SetValueForVolume", mixer, snapshot, -3f);
                Invoke(farts, "SetValueForVolume", mixer, snapshot, -4f);
                Invoke(voices, "SetValueForVolume", mixer, snapshot, -6f);
                Invoke(ui, "SetValueForVolume", mixer, snapshot, -6f);
                Invoke(sfx, "SetValueForPitch", mixer, snapshot, snapshot == slow ? 0.6f : 1f);
                Invoke(lowpass, "SetValueForParameter", mixer, snapshot, "Cutoff freq", snapshot == pause ? 1200f : 22000f);
                Invoke(reverb, "SetValueForMixLevel", mixer, snapshot, snapshot == slow ? -9f : -80f);
                EditorUtility.SetDirty(snapshot);
            }

            Expose(mixer, new[] { master, music, sfx, voices, ui, playback },
                new[] { "vol_master", "vol_music", "vol_sfx", "vol_voices", "vol_ui", "music_duck" });
            CreateGroupView(mixer, new[] { master, music, playback, sfx, farts, world, hazards, voices, ui });
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
        }

        private static AudioMixerGroup AddGroup(AudioMixer mixer, AudioMixerGroup parent, string name)
        {
            foreach (AudioMixerGroup child in (Array)Get(parent, "children"))
                if (child.name == name)
                    return child;
            var group = (AudioMixerGroup)Invoke(mixer, "CreateNewGroup", name, false);
            Invoke(mixer, "AddChildToParent", group, parent);
            EditorUtility.SetDirty(parent);
            return group;
        }

        private static AudioMixerSnapshot FindOrCloneSnapshot(AudioMixer mixer, AudioMixerSnapshot normal, string name)
        {
            var existing = mixer.FindSnapshot(name);
            if (existing != null)
                return existing;
            Set(mixer, "TargetSnapshot", normal);
            Invoke(mixer, "CloneNewSnapshotFromTarget", false);
            var snapshot = (AudioMixerSnapshot)Get(mixer, "TargetSnapshot");
            snapshot.name = name;
            EditorUtility.SetDirty(snapshot);
            return snapshot;
        }

        private static Object AddEffect(AudioMixer mixer, AudioMixerGroup group, string name)
        {
            var effects = (Array)Get(group, "effects");
            foreach (Object current in effects)
                if ((string)Get(current, "effectName") == name)
                    return current;
            var effect = (Object)Activator.CreateInstance(EditorType("AudioMixerEffectController"), name);
            Invoke(effect, "PreallocateGUIDs");
            AssetDatabase.AddObjectToAsset(effect, mixer);
            Invoke(group, "InsertEffect", effect, effects.Length);
            EditorUtility.SetDirty(group);
            return effect;
        }

        private static void Expose(AudioMixer mixer, AudioMixerGroup[] groups, string[] names)
        {
            var type = EditorType("ExposedAudioParameter");
            var parameters = Array.CreateInstance(type, names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                var parameter = Activator.CreateInstance(type);
                type.GetField("name", Members).SetValue(parameter, names[i]);
                type.GetField("guid", Members).SetValue(parameter, Invoke(groups[i], "GetGUIDForVolume"));
                parameters.SetValue(parameter, i);
            }
            Set(mixer, "exposedParameters", parameters);
        }

        private static void CreateGroupView(AudioMixer mixer, AudioMixerGroup[] groups)
        {
            if (((Array)Get(mixer, "views")).Length > 0)
                return;
            var type = EditorType("MixerGroupView");
            var view = Activator.CreateInstance(type);
            var ids = new GUID[groups.Length];
            for (int i = 0; i < groups.Length; i++)
                ids[i] = (GUID)Get(groups[i], "groupID");
            type.GetField("guids", Members).SetValue(view, ids);
            type.GetField("name", Members).SetValue(view, "Gas Safari");
            var views = Array.CreateInstance(type, 1);
            views.SetValue(view, 0);
            Set(mixer, "views", views);
        }

        private static Type EditorType(string name)
        {
            string qualified = "UnityEditor.Audio." + name;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(qualified);
                if (type != null)
                    return type;
            }
            throw new MissingMemberException(qualified);
        }
        private static object Invoke(object target, string name, params object[] args) => Call(target.GetType(), target, name, args);
        private static object Call(Type type, object target, string name, params object[] args) =>
            type.GetMethod(name, Members).Invoke(target, args);
        private static object Get(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
        private static void Set(object target, string name, object value) => target.GetType().GetProperty(name, Members).SetValue(target, value);
    }
}
