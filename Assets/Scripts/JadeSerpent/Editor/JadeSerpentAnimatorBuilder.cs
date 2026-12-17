using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace JadeSerpentGame.Editor
{
    // Không thay đổi scene. Chỉ tạo các tài nguyên còn thiếu trong thư mục Thanh Xà.
    public static class JadeSerpentAnimatorBuilder
    {
        private const string Root = "Assets/JadeSerpent";
        private const string Output = Root + "/Animations";
        private static readonly EditorCurveBinding SpriteBinding =
            EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");

        private sealed class Motion
        {
            internal readonly int Id, Count, Fps;
            internal readonly string State;
            internal readonly bool Loop;
            internal readonly (int frame, string callback)[] Signals;
            internal bool Fx => Id == 0 || Id >= 10;
            internal string Folder => Fx ? "VFX" : "Body";
            internal string ClipName => Id == 0 ? "JadeSerpent_VFX_Off" :
                $"JadeSerpent_{Id:00}_" + (Fx ? "VFX_" : "") + State;
            internal string Path => $"{Output}/{Folder}/{ClipName}.anim";

            internal Motion(int id, string state, int count, int fps, bool loop,
                params (int frame, string callback)[] signals)
            {
                Id = id;
                State = state;
                Count = count;
                Fps = fps;
                Loop = loop;
                Signals = signals;
            }

            internal ObjectReferenceKeyframe[] Keys()
            {
                if (Id == 0) return new[] { new ObjectReferenceKeyframe { time = 0f, value = null } };
                var sprites = AssetDatabase.LoadAllAssetsAtPath($"{Root}/Sprites/{Folder}/{ClipName}.png")
                    .OfType<Sprite>().ToDictionary(s => s.name);
                return Enumerable.Range(0, Count).Select(i => new ObjectReferenceKeyframe
                {
                    time = (float)i / Fps,
                    value = sprites[$"{ClipName}_{i + 1:00}"]
                }).ToArray();
            }

            internal AnimationEvent[] Events() => Signals.Select(signal => new AnimationEvent
            {
                time = (float)(signal.frame - 1) / Fps,
                functionName = signal.callback,
                messageOptions = SendMessageOptions.RequireReceiver
            }).ToArray();
        }

        // Số khung tính từ 1, thời gian sự kiện tính từ 0. AI kiểm tra cả tên clip và thời điểm.
        // Skill vẫn lấy mẫu 12 FPS, hệ số 0,8 do AI đặt vào ActionSpeed khi vào trạng thái.
        private static readonly Motion[] Motions =
        {
            new Motion(1, "Idle", 8, 8, true),
            new Motion(2, "Crawl", 8, 12, true),
            new Motion(3, "Dash", 8, 16, false,
                (3, "AE_StartDash"), (7, "AE_StopDash"), (8, "AE_FinishAction")),
            new Motion(4, "Attack", 8, 12, false, (5, "AE_BiteHit"), (8, "AE_FinishAction")),
            new Motion(5, "Skill", 8, 12, false, (5, "AE_FirePoison"), (8, "AE_FinishAction")),
            new Motion(6, "Hurt", 4, 12, false, (4, "AE_FinishHurt")),
            new Motion(7, "Knockback", 4, 12, false, (4, "AE_FinishKnockback")),
            new Motion(8, "Death", 8, 12, false, (8, "AE_FinishDeath")),
            new Motion(9, "Spawn", 6, 10, false, (6, "AE_FinishSpawn")),
            new Motion(0, "Off", 1, 12, false),
            new Motion(10, "Bite", 6, 16, false),
            new Motion(11, "PoisonProjectile", 8, 16, true),
            new Motion(12, "PoisonImpact", 8, 16, false),
            new Motion(13, "PoisonMist", 8, 12, true),
            new Motion(14, "PoisonStatus", 8, 12, true)
        };

        [MenuItem("Tools/Thanh Xà/02 - Tạo 15 clip và 2 Animator")]
        public static void Build()
        {
            JadeSerpentSpriteImporter.Verify();
            EnsureFolder(Output);
            EnsureFolder(Output + "/Body");
            EnsureFolder(Output + "/VFX");

            foreach (var motion in Motions)
            {
                if (File.Exists(motion.Path)) continue;
                var clip = new AnimationClip { name = motion.ClipName, frameRate = motion.Fps };
                AnimationUtility.SetObjectReferenceCurve(clip, SpriteBinding, motion.Keys());
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = motion.Loop;
                settings.startTime = 0f;
                settings.stopTime = (float)motion.Count / motion.Fps;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AnimationUtility.SetAnimationEvents(clip, motion.Events());
                AssetDatabase.CreateAsset(clip, motion.Path);
                AssetDatabase.SaveAssetIfDirty(clip);
            }
            BuildController(false);
            BuildController(true);
            Verify();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1))))
                throw new IOException("Không tạo được " + path);
        }

        private static string ControllerPath(bool fx) =>
            Output + (fx ? "/JadeSerpent_VFX.controller" : "/JadeSerpent_Body.controller");

        private static AnimatorControllerParameter[] Parameters(bool fx)
        {
            if (fx) return new[]
            {
                new AnimatorControllerParameter { name = "Effect", type = AnimatorControllerParameterType.Int },
                new AnimatorControllerParameter { name = "FxSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f }
            };
            return new[]
            {
                new AnimatorControllerParameter { name = "Motion", type = AnimatorControllerParameterType.Int, defaultInt = 9 },
                new AnimatorControllerParameter { name = "MoveSpeed", type = AnimatorControllerParameterType.Float },
                new AnimatorControllerParameter { name = "ActionSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f },
                new AnimatorControllerParameter { name = "IsDead", type = AnimatorControllerParameterType.Bool },
                new AnimatorControllerParameter { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true }
            };
        }

        private static void BuildController(bool fx)
        {
            var path = ControllerPath(fx);
            if (File.Exists(path)) return;
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.parameters = Parameters(fx);
            var graph = ctrl.layers[0].stateMachine;
            graph.anyStatePosition = new Vector3(10, 215);
            graph.entryPosition = new Vector3(10, 40);
            graph.exitPosition = new Vector3(10, 420);
            var motions = Motions.Where(m => m.Fx == fx).OrderBy(m => m.Id == 9 ? -1 : m.Id).ToArray();
            for (int i = 0; i < motions.Length; i++)
            {
                var m = motions[i];
                var state = graph.AddState(m.State, new Vector3(340 + (i % 2) * 275, 30 + (i / 2) * 104));
                state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(m.Path);
                state.speed = 1f;
                state.speedParameter = fx ? "FxSpeed" : "ActionSpeed";
                state.speedParameterActive = true;
                state.writeDefaultValues = false;
                if (i == 0) graph.defaultState = state;

                // AI quyết định thời điểm thoát trạng thái và có thể phát lại cùng một đòn.
                var t = graph.AddAnyStateTransition(state);
                t.canTransitionToSelf = false;
                t.hasExitTime = false;
                t.hasFixedDuration = true;
                t.duration = 0;
                t.offset = 0;
                t.interruptionSource = TransitionInterruptionSource.None;
                t.AddCondition(AnimatorConditionMode.Equals, m.Id, fx ? "Effect" : "Motion");
                if (!fx) t.AddCondition(m.Id == 8 ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "IsDead");
                EditorUtility.SetDirty(state);
                EditorUtility.SetDirty(t);
            }
            EditorUtility.SetDirty(graph);
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssetIfDirty(ctrl);
        }

        private static void Require(bool valid, string name)
        {
            if (!valid) throw new InvalidDataException("Kiểm tra Animator Thanh Xà thất bại ở " + name);
        }

        [MenuItem("Tools/Thanh Xà/Kiểm tra clip và Animator")]
        public static void Verify()
        {
            int frames = 0, events = 0;
            foreach (var m in Motions)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(m.Path);
                Require(clip && clip.name == m.ClipName && Mathf.Approximately(clip.frameRate, m.Fps), m.Path);
                Require(AnimationUtility.GetAnimationClipSettings(clip).loopTime == m.Loop, m.State + " loop");
                if (m.Id != 0)
                    Require(Mathf.Abs(clip.length - (float)m.Count / m.Fps) < .001f, m.State + " duration " + clip.length);
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, SpriteBinding);
                var expected = m.Keys();
                Require(keys != null && keys.Length == expected.Length, m.State + " sprite count");
                for (int i = 0; i < expected.Length; i++)
                {
                    Require(keys[i].value == expected[i].value && Mathf.Abs(keys[i].time - expected[i].time) < .001f, m.State + " key " + i);
                    if (keys[i].value) frames++;
                }
                var signals = AnimationUtility.GetAnimationEvents(clip);
                var expectedEvents = m.Events();
                Require(signals.Length == expectedEvents.Length, m.State + " event count");
                for (int i = 0; i < signals.Length; i++)
                {
                    Require(signals[i].functionName == expectedEvents[i].functionName &&
                        Mathf.Abs(signals[i].time - expectedEvents[i].time) < .001f, m.State + " event " + i);
                    events++;
                }
            }

            foreach (bool fx in new[] { false, true })
            {
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath(fx));
                Require(ctrl && ctrl.layers.Length == 1 && ctrl.layers[0].name == "Base Layer", ControllerPath(fx));
                var graph = ctrl.layers[0].stateMachine;
                var set = Motions.Where(m => m.Fx == fx).ToArray();
                Require(graph.defaultState.name == (fx ? "Off" : "Spawn") &&
                        graph.states.Length == set.Length && graph.anyStateTransitions.Length == set.Length, ctrl.name);
                foreach (var p in Parameters(fx))
                    Require(ctrl.parameters.Any(a => a.name == p.name && a.type == p.type &&
                        a.defaultInt == p.defaultInt && a.defaultBool == p.defaultBool &&
                        Mathf.Approximately(a.defaultFloat, p.defaultFloat)), p.name);
                foreach (var m in set)
                {
                    var state = graph.states.Single(child => child.state.name == m.State).state;
                    Require(state.motion == AssetDatabase.LoadAssetAtPath<AnimationClip>(m.Path) &&
                        state.speedParameterActive && state.speedParameter == (fx ? "FxSpeed" : "ActionSpeed"), m.State);
                    var t = graph.anyStateTransitions.Single(edge => edge.destinationState == state);
                    Require(!t.canTransitionToSelf && !t.hasExitTime && t.duration == 0f &&
                        t.conditions.Any(c => c.parameter == (fx ? "Effect" : "Motion") &&
                        c.mode == AnimatorConditionMode.Equals && c.threshold == m.Id), m.State + " transition");
                    if (!fx) Require(t.conditions.Any(c => c.parameter == "IsDead" &&
                        c.mode == (m.Id == 8 ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot)), m.State + " IsDead");
                }
            }
            Require(frames == 100 && events == 11, "số sprite và sự kiện");
            Debug.Log("Thanh Xà Animator OK | 15 clips | 2 controllers | 100 sprites | 11 events");
        }
    }
}
