using System.Collections.Generic;
using UnityEngine;

namespace FrostRelay
{
    internal sealed class FridgePulse : MonoBehaviour
    {
        private readonly Queue<float> pending = new Queue<float>();
        private Transform hinge;
        private float elapsed = -1f, amount, overflow, spinVelocity;
        private bool slammed;
        internal float SpinAngle { get; private set; }

        private void Awake() => hinge = transform.Find("DoorHinge");

        internal void Trigger(float percent)
        {
            if (pending.Count < 8) pending.Enqueue(percent);
            else overflow += percent;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            SpinAngle = (SpinAngle + spinVelocity * dt) % 360f;
            spinVelocity *= Mathf.Exp(-2.8f * dt);
            if (elapsed < 0)
            {
                if (pending.Count > 0) amount = pending.Dequeue();
                else if (overflow > 0) { amount = overflow; overflow = 0; }
                else return;
                elapsed = 0;
                slammed = false;
            }
            elapsed += dt;
            float open;
            if (elapsed < 0.12f) open = Mathf.SmoothStep(0, 1, elapsed / 0.12f);
            else if (elapsed < 0.19f) open = 1;
            else if (elapsed < 0.27f) open = 1 - Mathf.Pow((elapsed - 0.19f) / 0.08f, 3);
            else if (elapsed < 0.36f) open = -0.035f * Mathf.Sin((elapsed - 0.27f) / 0.09f * Mathf.PI);
            else open = 0;
            if (hinge) hinge.localRotation = Quaternion.Euler(0, -105f * open, 0);
            if (!slammed && elapsed >= 0.27f)
            {
                slammed = true;
                spinVelocity = Mathf.Min(spinVelocity + 430f, 850f);
                FrostBurst.Spawn(transform.TransformPoint(new Vector3(0, 0, 0.49f)), transform.rotation, amount);
            }
            if (elapsed >= 0.40f) elapsed = -1;
        }
    }
}
