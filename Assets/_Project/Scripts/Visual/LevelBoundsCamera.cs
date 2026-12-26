using Unity.Cinemachine;
using UnityEngine;

public class LevelBoundsCamera : CinemachineExtension
{
    [SerializeField] float minX;
    [SerializeField] float maxX;

    public float MinX => minX;
    public float MaxX => maxX;

    // Last stage: the composer sets the position after Aim, and CinemachinePixelPerfect fixes the size there too.
    protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
    {
        if (stage != CinemachineCore.Stage.Finalize) return;
        float x = state.GetCorrectedPosition().x;
        float half = state.Lens.OrthographicSize * state.Lens.Aspect;
        state.PositionCorrection += new Vector3(CameraBoundsMath.Clamp(x, half, minX, maxX) - x, 0f, 0f);
    }
}
