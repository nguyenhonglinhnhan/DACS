#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class ThanhXaPlayModeTest
{
    [UnityTest]
    public IEnumerator CheckCombatAndAdaptation()
    {
        var scene = EditorSceneManager.LoadSceneInPlayMode("Assets/JadeSerpent/Editor/Tests/ThanhXaCombatCheck.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!scene.isLoaded) yield return null;
        yield return null;
        var run = RunCheck("Run");
        while (run.MoveNext()) yield return run.Current;
    }

    [UnityTest]
    public IEnumerator CheckTestSceneIntegration()
    {
        var scene = EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/TestScene.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!scene.isLoaded) yield return null;
        yield return null;
        var run = RunCheck("RunTestScene");
        while (run.MoveNext()) yield return run.Current;
    }

    private static IEnumerator RunCheck(string method)
    {
        var type = Type.GetType("JadeSerpentGame.Editor.JadeSerpentCombatCheck, Assembly-CSharp-Editor");
        Assert.IsNotNull(type);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        type.GetField("step", flags).SetValue(null, "Play Mode");
        type.GetField("passed", flags).SetValue(null, 0);
        var run = (IEnumerator)type.GetMethod(method, flags).Invoke(null, null);
        while (run.MoveNext()) yield return run.Current;
    }

    [UnityTest]
    public IEnumerator CheckPursuitInTestScene()
    {
        var scene = EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/TestScene.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!scene.isLoaded) yield return null;
        yield return null;
        var type = Type.GetType("JadeSerpentGame.Editor.JadeSerpentPursuitCheck, Assembly-CSharp-Editor");
        Assert.IsNotNull(type);
        var run = (IEnumerator)type.GetMethod("Run").Invoke(null, null);
        while (run.MoveNext()) yield return run.Current;
    }

    [UnityTest]
    public IEnumerator CheckPatrolInTestScene()
    {
        var scene = EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/TestScene.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!scene.isLoaded) yield return null;
        yield return null;
        var run = RunPatrolCheck("RunTestScene");
        while (run.MoveNext()) yield return run.Current;
    }

    [UnityTest]
    public IEnumerator CheckPatrolWallsAndEdges()
    {
        var scene = EditorSceneManager.LoadSceneInPlayMode("Assets/JadeSerpent/Editor/Tests/ThanhXaCombatCheck.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!scene.isLoaded) yield return null;
        yield return null;
        var run = RunPatrolCheck("RunObstacles");
        while (run.MoveNext()) yield return run.Current;
    }

    private static IEnumerator RunPatrolCheck(string method)
    {
        var type = Type.GetType("JadeSerpentGame.Editor.JadeSerpentPatrolCheck, Assembly-CSharp-Editor");
        Assert.IsNotNull(type);
        var run = (IEnumerator)type.GetMethod(method).Invoke(null, null);
        while (run.MoveNext()) yield return run.Current;
    }
}
#endif
