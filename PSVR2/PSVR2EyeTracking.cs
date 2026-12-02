using EyeTracking;
using EyeTracking.TrackingProvider;
using PSVR2Toolkit;
using PSVR2Toolkit.Utilities;

namespace PSVR2.Features;

public class PSVR2EyeTracking : TrackingProvider
{
    private const int NoiseFilterSamples = 8;
    private const uint GazeTimeoutMs = 1000;

    public override string Name => "PSVR2";
    public override bool SupportsEye => true;
    public override bool SupportsFace => false;

    public override bool IsLoaded => isLoaded;

    private bool isLoaded;

    private LowPassFilter _leftEyeFilter;
    private LowPassFilter _rightEyeFilter;
    
    public override void OnStart()
    {
        if (Core.Instance?.ToolkitManager?.Loaded != true)
            throw new InvalidOperationException("PSVR2 Toolkit isn't loaded.");
        
        _leftEyeFilter = new LowPassFilter(NoiseFilterSamples);
        _rightEyeFilter = new LowPassFilter(NoiseFilterSamples);

        Tracking.EyeData.MinDilation = 0f;
        Tracking.EyeData.MaxDilation = 10f;
        
        isLoaded = true;
    }
    
    public override void OnStop()
    {
        _leftEyeFilter = null;
        _rightEyeFilter = null;
        isLoaded = false;
    }
    
    public override void Tick()
    {
        if (Core.Instance?.ToolkitManager?.Loaded != true)
            return;

        var gazeStatus = new hmd2_gaze_status_t();

        if (!PSVR2ToolkitCAPI.GetGazeStatus(ref gazeStatus, GazeTimeoutMs))
            return;

        var eye = Tracking.EyeData;
        var left = gazeStatus.wearable.left;
        var right = gazeStatus.wearable.right;

        if (IsTrue(left.is_blink_valid))
            eye.Left.Openness = _leftEyeFilter.FilterValue(IsTrue(left.blink) ? 0f : 1f);

        if (IsTrue(right.is_blink_valid))
            eye.Right.Openness = _rightEyeFilter.FilterValue(IsTrue(right.blink) ? 0f : 1f);

        if (IsTrue(left.is_gaze_dir_valid))
        {
            eye.Left.GazeX = -left.gaze_dir_norm.x;
            eye.Left.GazeY = left.gaze_dir_norm.y;
        }

        if (IsTrue(right.is_gaze_dir_valid))
        {
            eye.Right.GazeX = -right.gaze_dir_norm.x;
            eye.Right.GazeY = right.gaze_dir_norm.y;
        }

        if (IsTrue(left.is_pupil_dia_valid))
            eye.Left.PupilDiameterMm = left.pupil_dia_mm;

        if (IsTrue(right.is_pupil_dia_valid))
            eye.Right.PupilDiameterMm = right.pupil_dia_mm;
    }

    private static bool IsTrue(hmd2_gaze_bool_t value) => value == hmd2_gaze_bool_t.HMD2_GAZE_BOOL_TRUE;
}