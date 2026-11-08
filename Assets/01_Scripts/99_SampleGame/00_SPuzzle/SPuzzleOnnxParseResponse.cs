namespace SampleGame.SPuzzle
{
    public readonly struct SPuzzleOnnxParseResponse
    {
        public SPuzzleOnnxParseResponse(
            string[] actions,
            float confidence,
            bool lowConfidence,
            string error,
            double elapsedMilliseconds)
        {
            Actions = actions;
            Confidence = confidence;
            LowConfidence = lowConfidence;
            Error = error;
            ElapsedMilliseconds = elapsedMilliseconds;
        }

        public string[] Actions { get; }

        public float Confidence { get; }

        public bool LowConfidence { get; }

        public string Error { get; }

        public double ElapsedMilliseconds { get; }
    }
}
