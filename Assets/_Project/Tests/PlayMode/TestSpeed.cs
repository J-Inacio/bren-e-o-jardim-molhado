#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

// One physics step per frame, as fast as the CPU allows. The step stays at 0.02 s, so physics matches the game.
[SetUpFixture]
public class TestSpeed
{
    int vSync, frameRate;

    [OneTimeSetUp]
    public void Unlock()
    {
        vSync = QualitySettings.vSyncCount;
        frameRate = Application.targetFrameRate;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        Time.captureDeltaTime = Time.fixedDeltaTime;
    }

    [OneTimeTearDown]
    public void Restore()
    {
        QualitySettings.vSyncCount = vSync;
        Application.targetFrameRate = frameRate;
        Time.captureDeltaTime = 0f;
    }
}
#endif
