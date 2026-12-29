using System.Collections.Generic;
using RoR2;
using UnityEngine;

namespace Devourer
{
    internal sealed class Locomotion : MonoBehaviour
    {
        internal CharacterBody body;
        private Animation anim;
        private string current;
        private static readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        private static readonly string[] joints = {
            "Hips", "Hips/Chest", "Hips/Chest/Head",
            "Hips/Chest/ArmL", "Hips/Chest/ArmR",
            "Hips/Chest/ArmL/ForeL", "Hips/Chest/ArmR/ForeR",
            "Hips/LegL", "Hips/LegR", "Hips/LegL/KneeL", "Hips/LegR/KneeR"
        };
        private static readonly string[] motions = { "Idle", "Walk", "Run", "Jump", "Fall", "Death" };

        private static Vector3 Pose(string motion, int joint, float phase)
        {
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            if (motion == "Walk" || motion == "Run")
            {
                float stride = motion == "Run" ? 58 : 31;
                switch (joint)
                {
                    case 0: return new Vector3(0, 5 * s, 2 * c);
                    case 1: return new Vector3(motion == "Run" ? 15 : 4, -6 * s, 0);
                    case 2: return new Vector3(-4, 3 * s, 0);
                    case 3: return new Vector3(stride * s, 0, -8);
                    case 4: return new Vector3(-stride * s, 0, 8);
                    case 5: case 6: return new Vector3(-20, 0, 0);
                    case 7: return new Vector3(-stride * s, 0, 0);
                    case 8: return new Vector3(stride * s, 0, 0);
                    case 9: return new Vector3(42 * Mathf.Max(0, c), 0, 0);
                    case 10: return new Vector3(42 * Mathf.Max(0, -c), 0, 0);
                }
            }
            if (motion == "Jump" || motion == "Fall")
            {
                bool jump = motion == "Jump";
                switch (joint)
                {
                    case 1: return new Vector3(jump ? -8 : 8, 0, 0);
                    case 3: return new Vector3(jump ? -25 : 12, 0, -18);
                    case 4: return new Vector3(jump ? -25 : 12, 0, 18);
                    case 5: case 6: return new Vector3(-22, 0, 0);
                    case 7: return new Vector3(jump ? -26 : 12, 0, 0);
                    case 8: return new Vector3(jump ? 8 : -12, 0, 0);
                    case 9: case 10: return new Vector3(jump ? 30 : 12, 0, 0);
                }
            }
            if (motion == "Death")
            {
                float fall = Mathf.SmoothStep(0, 1, phase / (2 * Mathf.PI));
                if (joint == 0) return new Vector3(85 * fall, 0, 12 * fall);
                if (joint == 3 || joint == 4) return new Vector3(25 * fall, 0, 0);
                if (joint == 9 || joint == 10) return new Vector3(35 * fall, 0, 0);
                return Vector3.zero;
            }
            switch (joint)
            {
                case 1: return new Vector3(2 * s, 0, 0);
                case 2: return new Vector3(0, 3 * s, 0);
                case 3: return new Vector3(0, 0, -8 - s);
                case 4: return new Vector3(0, 0, 8 + s);
                case 5: case 6: return new Vector3(-12, 0, 0);
                default: return Vector3.zero;
            }
        }

        private static AnimationClip Bake(string motion)
        {
            bool loop = motion == "Idle" || motion == "Walk" || motion == "Run";
            float duration = motion == "Run" ? 0.55f : motion == "Walk" ? 0.85f : motion == "Idle" ? 2.4f : 0.55f;
            var clip = new AnimationClip { name = motion, legacy = true, frameRate = 30,
                wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever };
            const int samples = 24;
            for (int joint = 0; joint < joints.Length; joint++)
            {
                var curves = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                Quaternion previous = Quaternion.identity;
                for (int i = 0; i <= samples; i++)
                {
                    float f = i / (float)samples;
                    Quaternion q = Quaternion.Euler(Pose(motion, joint, f * 2 * Mathf.PI));
                    if (i > 0 && Quaternion.Dot(previous, q) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    previous = q;
                    float[] v = { q.x, q.y, q.z, q.w };
                    for (int k = 0; k < 4; k++) curves[k].AddKey(f * duration, v[k]);
                }
                string[] axes = { "x", "y", "z", "w" };
                for (int k = 0; k < 4; k++)
                    clip.SetCurve(joints[joint], typeof(Transform), "localRotation." + axes[k], curves[k]);
            }
            clip.EnsureQuaternionContinuity();
            return clip;
        }

        private void Start()
        {
            anim = gameObject.AddComponent<Animation>();
            foreach (string motion in motions)
            {
                if (!clips.TryGetValue(motion, out var clip) || !clip) clips[motion] = clip = Bake(motion);
                anim.AddClip(clip, motion);
            }
            anim.playAutomatically = false;
        }

        private void Update()
        {
            if (!anim || !body) return;
            string next = "Idle";
            if (body.healthComponent && !body.healthComponent.alive) next = "Death";
            else if (body.characterMotor)
            {
                var velocity = body.characterMotor.velocity;
                if (!body.characterMotor.isGrounded) next = velocity.y > 0 ? "Jump" : "Fall";
                else if (new Vector2(velocity.x, velocity.z).sqrMagnitude > 0.5f)
                    next = body.isSprinting ? "Run" : "Walk";
            }
            if (next == current) return;
            current = next;
            anim.CrossFade(next, 0.14f);
        }
    }
}
