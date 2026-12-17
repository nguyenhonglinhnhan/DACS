using UnityEngine;
namespace TaotieBoss {
    // IDs match the approved Animator contract. Negative values are logic-only.
    public enum TaotieState { Dormant=-4, Warning=-3, Recovery=-2, Return=-1,
        Idle=1, Walk=2, Run=3, Turn=4, Jump=5, Landing=6, Attack1=7, Attack2=8,
        Skill2=10, Skill3=11, Skill4=12, Hurt=13, Defense=14, Dodge=15,
        Knockback=16, Stun=17, Roar=18, Enrage=19, Death=20, Spawn=21,
        DevourStart=91, DevourHold=92, DevourEnd=93 }
    public enum TaotieAction { Bite=7, Claw=8, Devour=9, Shockwave=10, Dash=11, Heal=12, Defense=14, Dodge=15 }
    public enum TaotieEffect { Off=0, Bite=22, ClawSlash=23, VortexStart=241,
        VortexHold=242, VortexEnd=243, GroundShockwave=25, ChargeDash=26,
        AbsorbEnergy=27, Healing=28, Impact=29, Warning=30 }
    public enum TaotiePlayerAction { Melee, Ranged, Dodge, Jump, Heal }
    // Implement this interface on a component on your Player root.
    public interface ITaotieTarget {
        bool IsAlive { get; }
        Transform TargetTransform { get; }
        Collider2D Hurtbox { get; }
        // Return true only if damage was actually accepted (not dodged).
        bool ReceiveTaotieHit(int damage, Vector2 knockback);
        // Called in FixedUpdate; player motor combines this with its own movement.
        void ApplyTaotiePull(Vector2 velocity, float fixedDeltaTime);
    }
    public static class TaotieMotion {
        public static string Path(TaotieState s) {
            string group = s==TaotieState.Spawn || s==TaotieState.Enrage || s==TaotieState.Death ? "Lifecycle" :
                (int)s>=1 && (int)s<=6 ? "Locomotion" :
                (int)s>=13 && (int)s<=18 ? "Reaction" : "Combat";
            return "Base Layer."+group+"."+s;
        }
        public static int Hash(TaotieState s) => Animator.StringToHash(Path(s));
    }
}
