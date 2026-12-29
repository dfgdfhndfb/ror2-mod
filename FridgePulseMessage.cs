using R2API.Networking.Interfaces;
using UnityEngine.Networking;

namespace FrostRelay
{
    public sealed class FridgePulseMessage : INetMessage
    {
        private float percent;

        public FridgePulseMessage() { }
        public FridgePulseMessage(float percent) => this.percent = percent;
        public void Serialize(NetworkWriter writer) => writer.Write(percent);
        public void Deserialize(NetworkReader reader) => percent = reader.ReadSingle();

        public void OnReceived()
        {
            // The host already played the effect when it awarded the charge.
            if (!NetworkServer.active) Plugin.NotifyPulse(percent);
        }
    }
}
