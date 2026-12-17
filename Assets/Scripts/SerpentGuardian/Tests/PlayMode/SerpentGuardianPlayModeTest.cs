#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class SerpentGuardianPlayModeTest
{
    [UnityTest]
    public IEnumerator CheckStandaloneCombat()
    {
        var scene = EditorSceneManager.LoadSceneInPlayMode(
            "Assets/JadeSerpent/Editor/Tests/ThanhXaCombatCheck.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!scene.isLoaded) yield return null;
        var check = Run("RunStandalone");
        while (check.MoveNext()) yield return check.Current;
    }

    [UnityTest]
    public IEnumerator CheckTestSceneIntegration()
    {
        var scene = EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/TestScene.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!scene.isLoaded) yield return null;
        var check = Run("RunInTestScene");
        while (check.MoveNext()) yield return check.Current;
    }

    private static IEnumerator Run(string method)
    {
        var type = Type.GetType("SerpentGuardianDacsCheck, Assembly-CSharp-Editor");
        Assert.IsNotNull(type);
        var iterator = (IEnumerator)type.GetMethod(method, BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, null);
        while (iterator.MoveNext()) yield return iterator.Current;
    }
}
#endif
