#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GasSafari.Characters;
using GasSafari.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // Muestreo visual de los clips de los avatares montados en los asientos más cercanos.
    public class AvatarClippingEvidenceTests
    {
        private static readonly string[][] Crews =
        {
            new[] { "Gloria", "Alex", "Melman", "Marty" }, new[] { "Julien", "Gloria", "Marty", "Alex" }
        };
        private static readonly float[] Seats = { 135f, 180f, 225f, 270f };
        private static readonly float[] Samples = { 0.15f, 0.5f, 0.85f };

        private sealed class Actor
        {
            public Animator Animator;
            public Dictionary<string, AnimationClip> Clips;
        }

        private readonly RaftTestRig[] rigs = new RaftTestRig[Crews.Length];
        private GameObject cameraObject, keyLight;

        [UnityTest]
        public IEnumerator CaptureBaseAnimationsAndShopCelebrations()
        {
            var crews = new Actor[rigs.Length][];
            var catalog = GameCatalog.Instance;
            var allClips = new SortedSet<string>();
            for (int group = 0; group < rigs.Length; group++)
            {
                var rig = rigs[group] = new RaftTestRig(new Vector3(400f * (group + 1), 4f, 400f));
                rig.Get<Rigidbody>().isKinematic = true;
                rig.Water.SetActive(false);
                crews[group] = new Actor[Seats.Length];
                for (int i = 0; i < Seats.Length; i++)
                {
                    string id = Crews[group][i];
                    var avatar = rig.AddAvatar(Seats[i], id);
                    avatar.GetComponent<CharacterAnimator>().enabled = false;
                    var animator = avatar.GetComponentInChildren<Animator>();
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.applyRootMotion = false;
                    var controller = animator.runtimeAnimatorController as AnimatorOverrideController;
                    Assert.IsNotNull(controller, id);
                    var slots = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                    controller.GetOverrides(slots);
                    var clips = slots.ToDictionary(slot => slot.Key.name, slot => slot.Value != null ? slot.Value : slot.Key);
                    foreach (var item in catalog.cosmetics.Where(item => item.category == CosmeticCategory.Celebration))
                    {
                        var clip = item.clips.FirstOrDefault(candidate => string.Equals(candidate.character, id, System.StringComparison.OrdinalIgnoreCase)).clip;
                        Assert.IsNotNull(clip, $"{id}/{item.id}");
                        clips.Add(item.id, clip);
                    }
                    allClips.UnionWith(clips.Keys);
                    animator.runtimeAnimatorController = null;
                    crews[group][i] = new Actor { Animator = animator, Clips = clips };
                }
            }

            cameraObject = new GameObject("AvatarEvidenceCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.11f, 0.16f, 0.23f);
            camera.farClipPlane = 25f;
            camera.fieldOfView = 39f;
            keyLight = new GameObject("AvatarEvidenceLight", typeof(Light));
            var light = keyLight.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.transform.rotation = Quaternion.Euler(45f, -40f, 0f);
            yield return null;

            foreach (string key in allClips)
            {
                Record(camera, crews, key);
                yield return null;
            }
            Assert.GreaterOrEqual(allClips.Count, 24, "18 acciones base y 6 celebraciones de la tienda");
            Debug.Log($"M9-09 animaciones: {allClips.Count} hojas, 2 tripulaciones por hoja y 3 tiempos de cada clip");
        }

        private void Record(Camera camera, Actor[][] crews, string key)
        {
            const int width = 640, height = 360;
            var image = new Texture2D(width * Samples.Length, height * crews.Length, TextureFormat.RGB24, false);
            try
            {
                for (int group = 0; group < rigs.Length; group++)
                {
                    var focus = rigs[group].Raft.transform.position + Vector3.up * 0.9f;
                    camera.transform.position = focus + new Vector3(group == 0 ? -4f : 4f, 3f, -6f);
                    camera.transform.LookAt(focus);
                    for (int frame = 0; frame < Samples.Length; frame++)
                    {
                        var graphs = new List<PlayableGraph>(crews[group].Length);
                        try
                        {
                            foreach (var actor in crews[group])
                            {
                                Assert.IsTrue(actor.Clips.TryGetValue(key, out var clip), $"{actor.Animator.name}/{key}");
                                AnimationPlayableUtilities.PlayClip(actor.Animator, clip, out var graph);
                                graphs.Add(graph);
                                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                                graph.GetOutput(0).GetSourcePlayable().SetTime(Samples[frame] * clip.length);
                                graph.Evaluate(0f);
                            }
                            ClippingEvidence.Draw(camera, image, frame * width, (crews.Length - 1 - group) * height, width, height);
                        }
                        finally
                        {
                            foreach (var graph in graphs)
                                graph.Destroy();
                        }
                    }
                }
                ClippingEvidence.Write(image, "avatares-" + key);
            }
            finally { Object.Destroy(image); }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var rig in rigs)
                rig?.Destroy();
            if (cameraObject != null) Object.Destroy(cameraObject);
            if (keyLight != null) Object.Destroy(keyLight);
        }
    }
}
#endif
