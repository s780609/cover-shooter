namespace CoverShooter.Core
{
    /// <summary>逐格動畫現在該播第幾格。durations 是每一格停留的秒數。</summary>
    public static class FrameClock
    {
        /// <summary>循環播放。</summary>
        public static int Looping(float[] durations, float seconds)
        {
            float total = Total(durations);
            if (total <= 0f)
                return 0;
            float time = seconds % total;
            return At(durations, time < 0f ? time + total : time);
        }

        /// <summary>只播一次，把整段動畫平均攤在 progress 的 0 到 1 上。</summary>
        public static int Once(float[] durations, float progress)
        {
            float total = Total(durations);
            if (total <= 0f)
                return 0;
            float clamped = progress < 0f ? 0f : progress > 1f ? 1f : progress;
            return At(durations, clamped * total);
        }

        private static float Total(float[] durations)
        {
            float total = 0f;
            if (durations != null)
            {
                foreach (float duration in durations)
                    total += duration > 0f ? duration : 0f;
            }
            return total;
        }

        private static int At(float[] durations, float time)
        {
            int last = 0;
            for (int i = 0; i < durations.Length; i++)
            {
                if (durations[i] <= 0f)
                    continue;
                last = i;
                if (time < durations[i])
                    return i;
                time -= durations[i];
            }
            return last;
        }
    }
}
