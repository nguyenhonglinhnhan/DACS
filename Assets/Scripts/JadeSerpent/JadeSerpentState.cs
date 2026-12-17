using System;
using UnityEngine;

namespace JadeSerpentGame
{
    public enum JadeSerpentState { Spawn, Idle, Patrol, Detect, Chase, Decision, Crawl,
        Dash, Bite, PoisonSkill, Hurt, Knockback, Recovery, Return, Death }
    public enum JadeAction { Bite, Projectile, Dash, Crawl, Wait }
    public static class JadeMotion
    {
        public static int Id(JadeSerpentState s)
        {
            switch (s)
            {
                case JadeSerpentState.Spawn: return 9;
                case JadeSerpentState.Patrol: case JadeSerpentState.Chase:
                case JadeSerpentState.Crawl: case JadeSerpentState.Return: return 2;
                case JadeSerpentState.Dash: return 3;
                case JadeSerpentState.Bite: return 4;
                case JadeSerpentState.PoisonSkill: return 5;
                case JadeSerpentState.Hurt: return 6;
                case JadeSerpentState.Knockback: return 7;
                case JadeSerpentState.Death: return 8;
                default: return 1;
            }
        }
        private static readonly string[] Names = {"", "Idle","Crawl","Dash","Attack","Skill","Hurt","Knockback","Death","Spawn"};
        public static string Name(int id) => Names[id];
        public static float Duration(JadeSerpentState s)
        {
            switch (s) {
                case JadeSerpentState.Spawn: return .6f;
                case JadeSerpentState.Dash: return .5f;
                case JadeSerpentState.Bite: case JadeSerpentState.Death: return 8f/12f;
                case JadeSerpentState.PoisonSkill: return 8f/12f/.8f;
                case JadeSerpentState.Hurt: case JadeSerpentState.Knockback: return 4f/12f;
                default: return 0;
            }
        }
    }
}
