public enum Grade { S, A, B, C }

public static class ResultGrades
{
    public const int MaxStars = 3;

    public static Grade ForFireflies(int caught, int total)
    {
        if (total <= 0) return Grade.C;
        if (caught >= total) return Grade.S;
        if (caught * 4 >= total * 3) return Grade.A;
        return caught * 2 >= total ? Grade.B : Grade.C;
    }

    // Whoever did not finish gets a C; otherwise dying early would earn an S.
    public static Grade ForTime(float seconds, float reference, bool finished)
    {
        if (!finished || reference <= 0f) return Grade.C;
        float ratio = seconds / reference;
        if (ratio <= 1.15f) return Grade.S;
        if (ratio <= 1.4f) return Grade.A;
        return ratio <= 1.8f ? Grade.B : Grade.C;
    }

    public static int Stars(Grade grade) => MaxStars - (int)grade;

    public static string FormatTime(float seconds)
    {
        int whole = seconds > 0f ? (int)seconds : 0;
        return (whole / 60) + ":" + (whole % 60).ToString("00");
    }
}
