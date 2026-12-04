namespace Qlock.Models;

public class LapModel
{
    public int Number { get; set; }
    public string LapTime { get; set; } = "00:00:00.00";
    public string TotalTime { get; set; } = "00:00:00.00";

    public TimeSpan LapDelta { get; set; }
    public TimeSpan TotalAtLap { get; set; }
}
