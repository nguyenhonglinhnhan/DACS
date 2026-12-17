using System.Collections.Generic;
using UnityEngine;

public class DengsheFxBank : MonoBehaviour
{
    [SerializeField] GameObject[] normal = new GameObject[7];
    [SerializeField] GameObject[] red = new GameObject[7];
    [SerializeField] Transform mouth, groundPoint, facing;
    [SerializeField] DengsheCombat combat;
    [SerializeField] float projectileSpeed = 8f;
    GameObject warning, breath, charge;
    readonly List<GameObject> shots = new List<GameObject>();
    public void Spawn(int id, bool enraged, bool atMouth = false)
    {
        var bank = enraged ? red : normal;
        int i = id - 18;
        if (i < 0 || i >= bank.Length || !bank[i] || !mouth || !groundPoint || !facing) return;
        if (id == 24) ClearWarning();
        if (id == 21) ClearBreath();
        if (id == 22 && charge) Destroy(charge);
        bool ground = !atMouth && (id == 20 || id == 23 || id == 24);
        GameObject go;
        if (id == 21)
        {
            go = Instantiate(bank[i], mouth, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            breath = go;
        }
        else
        {
            go = Instantiate(bank[i], ground ? groundPoint.position : mouth.position, Quaternion.identity);
            if (id != 24 && facing.localScale.x < 0)
            { var s = go.transform.localScale; s.x = -s.x; go.transform.localScale = s; }
        }
        if (id == 24) warning = go;
        if (id == 22) charge = go;
        if (id == 19 && combat)
        {
            shots.RemoveAll(x => !x); shots.Add(go);
            var p = go.GetComponent<DengsheProjectile>();
            if (!p) p = go.AddComponent<DengsheProjectile>();
            Vector2 shotDirection = combat.GetWingProjectileDirection();
            // Xoay sprite theo cùng hướng với BoxCast để hình ảnh và quỹ đạo khớp nhau.
            float angle = Vector2.SignedAngle(Vector2.right * combat.Direction, shotDirection);
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            p.Setup(shotDirection, projectileSpeed,
                combat.wingDamage * (enraged ? combat.redMultiplier : 1f), combat.projectileSize, combat.playerMask, 2f);
            return;
        }
        var life = go.GetComponent<DengsheFxLife>();
        if (!life) life = go.AddComponent<DengsheFxLife>();
        float t = id == 24 ? 0f : id == 19 ? 2f : id == 21 ? .55f : id == 22 ? .5f : 8f / 24f;
        life.Setup(t, id == 19 ? Vector3.right * (-Mathf.Sign(facing.localScale.x) * projectileSpeed) : Vector3.zero);
    }
    public void ClearWarning() { if (warning) Destroy(warning); warning = null; }
    public void ClearBreath() { if (breath) Destroy(breath); breath = null; }
    public void ClearHeld() { ClearWarning(); ClearBreath(); if (charge) Destroy(charge); charge = null; }
    public void ClearAll() { ClearHeld(); foreach (var go in shots) if (go) Destroy(go); shots.Clear(); }
    void OnDisable() { ClearAll(); }
}
