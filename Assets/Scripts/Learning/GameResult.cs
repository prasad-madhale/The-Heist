public readonly struct GameResult
{
    public readonly int Gold;
    public readonly bool Escaped;
    public readonly float TimeLeft;
    public readonly int CameraHits;

    public GameResult(int gold, bool escaped, float timeLeft, int cameraHits)
    {
        Gold = gold;
        Escaped = escaped;
        TimeLeft = timeLeft;
        CameraHits = cameraHits;
    }
}
