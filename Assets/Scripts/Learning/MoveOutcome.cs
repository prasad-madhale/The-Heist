// What happened between one decision and the next
public readonly struct MoveOutcome
{
    public readonly int GoldGained;
    public readonly int CameraHits;
    public readonly bool Caught; // the time ran out before the thief got away

    public MoveOutcome(int goldGained, int cameraHits, bool caught)
    {
        GoldGained = goldGained;
        CameraHits = cameraHits;
        Caught = caught;
    }
}
