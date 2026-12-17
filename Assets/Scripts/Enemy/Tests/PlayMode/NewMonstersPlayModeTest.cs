using System.Collections;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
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

    [UnityTest]
    public IEnumerator CheckKunPengDetectionAndLanding()
    {
        var scene = EditorSceneManager.LoadSceneInPlayMode(
            "Assets/JadeSerpent/Editor/Tests/ThanhXaCombatCheck.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!scene.isLoaded) yield return null;
        var type = System.Type.GetType("KunPengCheck, Assembly-CSharp-Editor", true);
        var routine = (IEnumerator)type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
        while (routine.MoveNext()) yield return routine.Current;
    }
}
