using System;
using UnityEngine;
namespace TaotieBoss {
    [Serializable] public class TaotieSkillData {
        public TaotieAction action;
        [Min(0)] public float minRange, maxRange, maxHeight=2.5f;
        [Min(0)] public float damageMultiplier, cooldown, warningBase, warningRed, recoveryBase, recoveryRed;
        public TaotieSkillData(TaotieAction a,float min,float max,float dmg,float cd,float wb,float wr,float rb,float rr) {
            action=a; minRange=min; maxRange=max; damageMultiplier=dmg; cooldown=cd;
            warningBase=wb; warningRed=wr; recoveryBase=rb; recoveryRed=rr;
        }
        public float Warning(bool red)=>red?warningRed:warningBase;
        public float Recovery(bool red)=>red?recoveryRed:recoveryBase;
        public float Cooldown(bool red)=>cooldown*(red ? .8f : 1f);
        public float Range(bool red)=>action==TaotieAction.Devour && red?7f:maxRange;
    }
}
