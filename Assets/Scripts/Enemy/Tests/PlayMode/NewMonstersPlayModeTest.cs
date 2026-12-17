using System.Collections;
using System.Reflection;
using UnityEngine.TestTools;

public class NewMonstersPlayModeTest
{
    [UnityTest]
    public IEnumerator CombatAndHealth()
    {
        var type = System.Type.GetType("NewMonstersCheck, Assembly-CSharp-Editor", true);
        var routine = (IEnumerator)type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
        while (routine.MoveNext()) yield return routine.Current;
    }
}
