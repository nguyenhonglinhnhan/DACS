
using UnityEngine;

public class MonsterAdaptiveAI : MonoBehaviour
{
    public float dodgeChance = 0.2f;
    public float counterChance = 0.3f;
    public float attackChance = 0.5f;

    private int knightAttackCount = 0;

    public void ObserveKnightAttack()
    {
        knightAttackCount++;

        if (knightAttackCount >= 3)
        {
            dodgeChance = 0.7f;
            counterChance = 0.8f;
            attackChance = 0.3f;
        }
    }

    public bool ShouldDodge()
    {
        return Random.value < dodgeChance;
    }

    public bool ShouldCounter()
    {
        return Random.value < counterChance;
    }

    public bool ShouldAttack()
    {
        return Random.value < attackChance;
    }

    public void ResetAdaptation()
    {
        knightAttackCount = 0;

        dodgeChance = 0.2f;
        counterChance = 0.3f;
        attackChance = 0.5f;
    }
}
