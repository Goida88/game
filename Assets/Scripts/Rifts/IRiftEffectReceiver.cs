using UnityEngine;

namespace RiftHunter.Rifts
{
    public interface IRiftEffectReceiver
    {
        void ApplySlow(float multiplier, float duration);
        void ApplyDamage(float amount);
        void ApplyImpulse(Vector3 impulse);
    }
}
